using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.Cryptography;
using System.Text;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>One instruction with its operand resolved to a member, string, number, slot or instruction index.</summary>
    internal sealed class ResolvedStep
    {
        internal ResolvedStep(OpCode opcode, object operand)
        {
            OpCode = opcode;
            Operand = operand;
        }

        internal OpCode OpCode { get; private set; }

        /// <summary>A branch holds the target's index in the step list as an <see cref="int"/>, a switch an int array.</summary>
        internal object Operand { get; private set; }
    }

    /// <summary>
    /// Writes what a loaded method does in a form that two builds of the same source share: resolved members instead of
    /// metadata tokens, instruction indices instead of byte offsets, one spelling for short and long opcodes, and no
    /// nops. The compiler numbers its lambdas and closures anew in each build, so those members are numbered here in the
    /// order the code reaches them, and their bodies become part of the text. Strings are compared unless the caller
    /// names the site as display text. It reads only; no provider code runs. Anything it cannot read is a problem, and
    /// a method with a problem matches nothing.
    /// </summary>
    internal sealed class ResolvedMethodText
    {
        private const BindingFlags Declared = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<ushort, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null)).ToDictionary(value => unchecked((ushort)value.Value));

        // Rebuilds and runtimes may name these differently for the same type, for example through a type forward.
        private static readonly string[] Framework = { "mscorlib", "System", "System.Core", "netstandard", "System.Private.CoreLib" };

        private readonly IDictionary<string, Assembly> _providers;
        private readonly Dictionary<Assembly, string> _assemblies = new Dictionary<Assembly, string>();
        private readonly Dictionary<MemberInfo, string> _generated = new Dictionary<MemberInfo, string>();
        private readonly List<MethodBase> _reached = new List<MethodBase>();
        private readonly List<MemberInfo> _providerMembers = new List<MemberInfo>();

        private ResolvedMethodText(IDictionary<string, Assembly> providers)
        {
            _providers = providers ?? new Dictionary<string, Assembly>();
        }

        /// <summary>The readable text, for review tools. The product compares only the digest.</summary>
        internal string Text { get; private set; }
        internal string Digest { get; private set; }

        /// <summary>The digest of the instructions alone, comparable with a list Harmony is about to transform.</summary>
        internal string StepDigest { get; private set; }
        internal string Problem { get; private set; }

        /// <summary>Named provider members the text refers to, so a review can show that every helper is accounted for.</summary>
        internal IEnumerable<MemberInfo> ProviderMembers { get { return _providerMembers; } }

        /// <param name="providers">The one inspected assembly per provider name. A member bound to another copy is a problem.</param>
        /// <param name="displayStrings">Ordinals of this method's string loads that only supply text to show or log.</param>
        internal static ResolvedMethodText Read(MethodBase method, IDictionary<string, Assembly> providers,
            params int[] displayStrings)
        {
            var result = new ResolvedMethodText(providers);
            try
            {
                var text = new StringBuilder();
                IList<ResolvedStep> steps = Steps(method);
                string own = result.Write(steps, displayStrings);
                result.StepDigest = Hash(own);
                text.Append(result.Header(method, true)).Append(own).Append(result.Regions(method));
                // The list grows while the compiler-made members are read.
                for (int index = 0; index < result._reached.Count; index++)
                {
                    MethodBase next = result._reached[index];
                    text.Append(result.Header(next, false)).Append(result.Write(Steps(next), null)).Append(result.Regions(next));
                }
                result.Text = text.ToString();
                result.Digest = Hash(result.Text);
            }
            catch (Exception exception)
            {
                result.Fail(exception.GetType().Name);
            }
            if (result.Problem != null) result.Digest = result.StepDigest = null;
            return result;
        }

        /// <summary>The digest of an instruction list from elsewhere, or null when it cannot be read.</summary>
        internal static string DigestOf(IList<ResolvedStep> steps, IDictionary<string, Assembly> providers)
        {
            var result = new ResolvedMethodText(providers);
            try
            {
                string text = result.Write(steps, null);
                return result.Problem == null ? Hash(text) : null;
            }
            catch (Exception) { return null; }
        }

        private void Fail(string problem)
        {
            if (Problem == null) Problem = problem;
        }

        private string Header(MethodBase method, bool named)
        {
            MethodBody body = method.GetMethodBody();
            return (method.IsStatic ? "static " : "instance ") + (named ? Method(method) : Name(method)) + " names=" +
                (named ? string.Join(",", method.GetParameters().Select(value => value.Name).ToArray()) : string.Empty) +
                " locals=" + string.Join(",", body.LocalVariables.OrderBy(value => value.LocalIndex)
                    .Select(value => Type(value.LocalType) + (value.IsPinned ? " pinned" : string.Empty)).ToArray()) + "\n";
        }

        private string Write(IList<ResolvedStep> steps, int[] displayStrings)
        {
            var positions = new int[steps.Count + 1];
            for (int index = 0; index < steps.Count; index++)
                positions[index + 1] = positions[index] + (steps[index].OpCode == OpCodes.Nop ? 0 : 1);
            var text = new StringBuilder();
            int strings = 0;
            foreach (ResolvedStep step in steps)
            {
                if (step.OpCode == OpCodes.Nop) continue;
                string name = step.OpCode.Name;
                object operand = step.Operand;
                if (step.OpCode.OperandType == OperandType.InlineNone) Shorthand(ref name, ref operand);
                else if (name.EndsWith(".s", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 2);
                text.Append(name);
                if (operand != null)
                {
                    bool display = operand is string && displayStrings != null && displayStrings.Contains(strings);
                    if (operand is string) strings++;
                    text.Append(' ').Append(display ? "<display text>" : Operand(step.OpCode, operand, positions));
                }
                else if (step.OpCode.OperandType != OperandType.InlineNone) Fail("operand-missing:" + name);
                text.Append('\n');
            }
            if (displayStrings != null && displayStrings.Any(value => value >= strings)) Fail("display-site-missing");
            return text.ToString();
        }

        /// <summary>Gives "ldarg.0", "ldloc.3", "ldc.i4.m1" and their long forms one spelling.</summary>
        private static void Shorthand(ref string name, ref object operand)
        {
            string digit = null;
            foreach (string family in new[] { "ldarg.", "ldloc.", "stloc.", "ldc.i4." })
                if (name.StartsWith(family, StringComparison.Ordinal)) digit = name.Substring(family.Length);
            if (digit == null) return;
            int value;
            if (digit == "m1") value = -1;
            else if (!int.TryParse(digit, NumberStyles.None, CultureInfo.InvariantCulture, out value)) return;
            name = name.Substring(0, name.Length - digit.Length - 1);
            operand = value;
        }

        private string Operand(OpCode opcode, object operand, int[] positions)
        {
            if (opcode.OperandType == OperandType.InlineBrTarget || opcode.OperandType == OperandType.ShortInlineBrTarget)
                return "@" + Number(positions[(int)operand]);
            if (opcode.OperandType == OperandType.InlineSwitch)
                return "@" + string.Join(",@", ((int[])operand).Select(value => Number(positions[value])).ToArray());
            var text = operand as string;
            // The length keeps a string that itself contains a line break from reading like further instructions.
            if (text != null) return "\"" + Number(text.Length) + ":" + text + "\"";
            if (operand is float) return "r4:" + Number(BitConverter.ToInt32(BitConverter.GetBytes((float)operand), 0));
            if (operand is double) return "r8:" + Number(BitConverter.DoubleToInt64Bits((double)operand));
            var type = operand as Type;
            if (type != null) return "type " + Type(type);
            var field = operand as FieldInfo;
            if (field != null) return "field " + Field(field);
            var method = operand as MethodBase;
            if (method != null) return "method " + Method(method);
            if (operand is sbyte || operand is byte || operand is short || operand is ushort || operand is int || operand is long)
                return Number(Convert.ToInt64(operand, CultureInfo.InvariantCulture));
            Fail("operand:" + operand.GetType().Name);
            return string.Empty;
        }

        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private string Regions(MethodBase method)
        {
            IList<ExceptionHandlingClause> clauses = method.GetMethodBody().ExceptionHandlingClauses;
            if (clauses.Count == 0) return string.Empty;
            // Offsets are only meaningful next to the instructions they came from, so read them once more with offsets.
            var offsets = new List<int>();
            ReadSteps(method, offsets);
            IList<ResolvedStep> steps = Steps(method);
            Func<int, string> position = offset =>
            {
                int count = 0;
                for (int index = 0; index < offsets.Count && offsets[index] < offset; index++)
                    if (steps[index].OpCode != OpCodes.Nop) count++;
                return Number(count);
            };
            var text = new StringBuilder();
            foreach (ExceptionHandlingClause clause in clauses)
                text.Append("region ").Append(clause.Flags).Append(' ').Append(position(clause.TryOffset)).Append('-')
                    .Append(position(clause.TryOffset + clause.TryLength)).Append(' ').Append(position(clause.HandlerOffset))
                    .Append('-').Append(position(clause.HandlerOffset + clause.HandlerLength)).Append(' ')
                    .Append(clause.Flags == ExceptionHandlingClauseOptions.Clause ? Type(clause.CatchType) :
                        clause.Flags == ExceptionHandlingClauseOptions.Filter ? position(clause.FilterOffset) : string.Empty)
                    .Append('\n');
            return text.ToString();
        }

        private string Type(Type type)
        {
            if (type.IsByRef) return Type(type.GetElementType()) + "&";
            if (type.IsPointer) return Type(type.GetElementType()) + "*";
            if (type.IsArray) return Type(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            if (type.IsGenericParameter)
                return (type.DeclaringMethod != null ? "!!" : "!") + Number(type.GenericParameterPosition);
            Type definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            string name = Owner(definition.Assembly) + TypeName(definition);
            return !type.IsGenericType ? name :
                name + "<" + string.Join(",", type.GetGenericArguments().Select(Type).ToArray()) + ">";
        }

        private string TypeName(Type definition)
        {
            string prefix = definition.DeclaringType != null ? TypeName(definition.DeclaringType) + "+" :
                string.IsNullOrEmpty(definition.Namespace) ? string.Empty : definition.Namespace + ".";
            if (!IsGenerated(definition.Name)) return prefix + definition.Name;
            // Its fields stand for literal bytes this text would not show.
            if (definition.Name.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal)) Fail("literal-data");
            string known;
            if (_generated.TryGetValue(definition, out known)) return prefix + known;
            known = Generated(definition);
            if (IsProvider(definition.Assembly))
            {
                if (definition.TypeInitializer != null) Reach(definition.TypeInitializer);
                // A closure's methods are reached where they are used. Other compiler types, such as iterators, are
                // called through interfaces, so all of their methods belong to the text.
                if (!definition.Name.StartsWith("<>c", StringComparison.Ordinal))
                    foreach (MethodInfo method in definition.GetMethods(Declared).OrderBy(value => value.Name, StringComparer.Ordinal))
                        Reach(method);
            }
            return prefix + known;
        }

        private string Field(FieldInfo field)
        {
            Note(field);
            return Type(field.FieldType) + " " + Type(field.DeclaringType) + "::" +
                (IsGenerated(field.Name) && !field.Name.EndsWith(">k__BackingField", StringComparison.Ordinal) ?
                    Generated(Definition(field)) : field.Name);
        }

        private string Method(MethodBase method)
        {
            Note(method);
            var info = method as MethodInfo;
            string owner = method.DeclaringType == null ? string.Empty : Type(method.DeclaringType);
            return (info == null ? "void" : Type(info.ReturnType)) + " " + owner + "::" + Name(method) +
                (method.IsGenericMethod ? "<" + string.Join(",", method.GetGenericArguments().Select(Type).ToArray()) + ">" :
                    string.Empty) +
                "(" + string.Join(",", method.GetParameters().Select(value => Type(value.ParameterType)).ToArray()) + ")";
        }

        private string Name(MethodBase method)
        {
            bool made = IsGenerated(method.Name);
            bool inside = method.DeclaringType != null && IsGenerated(method.DeclaringType.Name);
            if (!made && !inside) return method.Name;
            MethodBase definition = Definition(method);
            if (method.DeclaringType != null && IsProvider(method.DeclaringType.Assembly)) Reach(definition);
            return made ? Generated(definition) : method.Name;
        }

        private string Generated(MemberInfo member)
        {
            string name;
            if (!_generated.TryGetValue(member, out name))
                _generated.Add(member, name = "generated#" + Number(_generated.Count));
            return name;
        }

        private void Reach(MethodBase method)
        {
            if (!_reached.Contains(method)) _reached.Add(method);
        }

        private void Note(MemberInfo member)
        {
            if (member.DeclaringType != null && IsProvider(member.DeclaringType.Assembly) &&
                !IsGenerated(member.Name) && !IsGenerated(member.DeclaringType.Name))
                _providerMembers.Add(member);
        }

        private static bool IsGenerated(string name)
        {
            return name.IndexOf('<') >= 0;
        }

        private bool IsProvider(Assembly assembly)
        {
            Assembly known;
            return _providers.TryGetValue(Simple(assembly), out known) && ReferenceEquals(known, assembly);
        }

        private string Owner(Assembly assembly)
        {
            string name = Simple(assembly);
            Assembly known;
            if (_providers.TryGetValue(name, out known) && !ReferenceEquals(known, assembly)) Fail("bound-to-another:" + name);
            // Loaders ship the Harmony12 surface under more than one file name.
            return Framework.Contains(name) ? string.Empty :
                name.StartsWith("0Harmony", StringComparison.Ordinal) ? "[0Harmony]" : "[" + name + "]";
        }

        private string Simple(Assembly assembly)
        {
            string name;
            if (!_assemblies.TryGetValue(assembly, out name)) _assemblies.Add(assembly, name = assembly.GetName().Name);
            return name;
        }

        /// <summary>The member as declared, so that uses with different type arguments count as one.</summary>
        private static MethodBase Definition(MethodBase method)
        {
            return method.IsGenericMethod || method.DeclaringType != null && method.DeclaringType.IsGenericType ?
                method.Module.ResolveMethod(method.MetadataToken) : method;
        }

        private static FieldInfo Definition(FieldInfo field)
        {
            return field.DeclaringType != null && field.DeclaringType.IsGenericType ?
                field.Module.ResolveField(field.MetadataToken) : field;
        }

        private static IList<ResolvedStep> Steps(MethodBase method)
        {
            return ReadSteps(method, new List<int>());
        }

        private static IList<ResolvedStep> ReadSteps(MethodBase method, IList<int> offsets)
        {
            MethodBody body = method.GetMethodBody();
            if (body == null) throw new InvalidOperationException("no body");
            byte[] bytes = body.GetILAsByteArray();
            Type[] typeArguments = method.DeclaringType != null && method.DeclaringType.IsGenericType ?
                method.DeclaringType.GetGenericArguments() : null;
            Type[] methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
            var raw = new List<ResolvedStep>();
            int at = 0;
            while (at < bytes.Length)
            {
                offsets.Add(at);
                ushort value = bytes[at++];
                if (value == 0xfe) value = (ushort)(0xfe00 | bytes[at++]);
                OpCode opcode;
                if (!OpCodesByValue.TryGetValue(value, out opcode)) throw new InvalidOperationException("opcode");
                raw.Add(new ResolvedStep(opcode, ReadOperand(method.Module, bytes, ref at, opcode.OperandType,
                    typeArguments, methodArguments)));
            }
            var indices = new Dictionary<int, int>();
            for (int index = 0; index < offsets.Count; index++) indices.Add(offsets[index], index);
            return raw.Select(step =>
                step.OpCode.OperandType == OperandType.InlineBrTarget || step.OpCode.OperandType == OperandType.ShortInlineBrTarget ?
                    new ResolvedStep(step.OpCode, indices[(int)step.Operand]) :
                step.OpCode.OperandType == OperandType.InlineSwitch ?
                    new ResolvedStep(step.OpCode, ((int[])step.Operand).Select(offset => indices[offset]).ToArray()) : step).ToArray();
        }

        private static object ReadOperand(Module module, byte[] bytes, ref int at, OperandType type, Type[] typeArguments,
            Type[] methodArguments)
        {
            int start = at;
            switch (type)
            {
                case OperandType.InlineNone: return null;
                case OperandType.ShortInlineI: at += 1; return unchecked((sbyte)bytes[start]);
                case OperandType.ShortInlineVar: at += 1; return bytes[start];
                case OperandType.InlineVar: at += 2; return BitConverter.ToUInt16(bytes, start);
                case OperandType.InlineI: at += 4; return BitConverter.ToInt32(bytes, start);
                case OperandType.InlineI8: at += 8; return BitConverter.ToInt64(bytes, start);
                case OperandType.ShortInlineR: at += 4; return BitConverter.ToSingle(bytes, start);
                case OperandType.InlineR: at += 8; return BitConverter.ToDouble(bytes, start);
                case OperandType.ShortInlineBrTarget: at += 1; return at + unchecked((sbyte)bytes[start]);
                case OperandType.InlineBrTarget: at += 4; return at + BitConverter.ToInt32(bytes, start);
                case OperandType.InlineSwitch:
                    int count = BitConverter.ToInt32(bytes, start);
                    int end = at = start + 4 + 4 * count;
                    return Enumerable.Range(0, count).Select(index => end + BitConverter.ToInt32(bytes, start + 4 + 4 * index)).ToArray();
                case OperandType.InlineString: at += 4; return module.ResolveString(BitConverter.ToInt32(bytes, start));
                case OperandType.InlineField:
                    at += 4;
                    return module.ResolveField(BitConverter.ToInt32(bytes, start), typeArguments, methodArguments);
                case OperandType.InlineMethod:
                    at += 4;
                    return module.ResolveMethod(BitConverter.ToInt32(bytes, start), typeArguments, methodArguments);
                case OperandType.InlineType:
                    at += 4;
                    return module.ResolveType(BitConverter.ToInt32(bytes, start), typeArguments, methodArguments);
                case OperandType.InlineTok:
                    at += 4;
                    return module.ResolveMember(BitConverter.ToInt32(bytes, start), typeArguments, methodArguments);
                default: throw new InvalidOperationException("operand " + type);
            }
        }

        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
