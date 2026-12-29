using System;
using System.Collections.Generic;
using System.Reflection;

namespace KingmakerGunslinger.Spells.Teleportation
{
    /// <summary>
    /// Names and fields of the rule handlers the scroll forecast looks at. A
    /// loaded type never changes either, so each answer is worked out once per
    /// type. Only type metadata is held: never a handler, a unit or a field's
    /// value. A missing field is not held and throws every time.
    /// </summary>
    internal static class TeleportHandlerReflection
    {
        private static readonly Dictionary<Type, string> Names = new Dictionary<Type, string>();
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> Fields =
            new Dictionary<Type, Dictionary<string, FieldInfo>>();
        private static Assembly[] _loaded;
        private static string _wanted;
        private static Assembly _found;

        internal static string ContractName(Type type)
        {
            string name;
            if (Names.TryGetValue(type, out name)) return name;
            string assembly = type.Assembly.GetName().Name;
            name = (assembly == "Assembly-CSharp" ? "native" : assembly == "CallOfTheWild" ? "cotw" :
                assembly == "KingmakerGunslinger" ? "kmg" : assembly) + ":" + type.Name;
            Names.Add(type, name);
            return name;
        }

        /// <summary>The field declared nearest to the type itself.</summary>
        internal static FieldInfo Field(Type owner, string name)
        {
            Dictionary<string, FieldInfo> known;
            if (!Fields.TryGetValue(owner, out known))
                Fields.Add(owner, known = new Dictionary<string, FieldInfo>(StringComparer.Ordinal));
            FieldInfo field;
            if (known.TryGetValue(name, out field)) return field;
            for (var type = owner; type != null; type = type.BaseType)
            {
                field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null) continue;
                known.Add(name, field);
                return field;
            }
            throw new MissingFieldException(owner.FullName, name);
        }

        /// <summary>
        /// The one loaded assembly of this name, or null. The answer is kept
        /// only while the process holds exactly the same assemblies, so one
        /// loaded later is seen on the next call. Two of the name throw.
        /// </summary>
        internal static Assembly Loaded(string name)
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            if (string.Equals(_wanted, name, StringComparison.Ordinal) && Same(_loaded, loaded)) return _found;
            Assembly found = null;
            foreach (Assembly value in loaded)
            {
                if (value.GetName().Name != name) continue;
                if (found != null) throw new InvalidOperationException("More than one loaded assembly is named " + name + ".");
                found = value;
            }
            _loaded = loaded; _wanted = name; _found = found;
            return found;
        }

        private static bool Same(Assembly[] left, Assembly[] right)
        {
            if (left == null || left.Length != right.Length) return false;
            for (int index = 0; index < left.Length; index++)
                if (!ReferenceEquals(left[index], right[index])) return false;
            return true;
        }
    }
}
