using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KingmakerGunslinger.Compatibility;
using Microsoft.CSharp;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The reader on small compiled providers: rebuilt modules with other tokens, names and offsets, and modules whose
    /// public shape is the same but whose behavior is not. The expectation of each case is written with the case.
    /// </summary>
    internal static class ResolvedMethodTextTests
    {
        private const string Provider = @"
using System; using System.Collections.Generic; using System.Linq;
namespace Provider {
  @PADDING@
  public class Fact { public string Id; public int Rank; public Fact Other; }
  public static class Helper {
    public static string Key(string id) { return id + ""@KEY@""; }
    public static bool Same(Fact a, Fact b) { return object.ReferenceEquals(a, b); }
    public static bool Else(Fact a, Fact b) { return object.ReferenceEquals(a, b); }
    public static bool Any(Fact a, Fact b) { return a != null || b != null; }
  }
  public static class Host {
    public static Dictionary<string, Fact> Map = new Dictionary<string, Fact>();
    public static Fact Add(string id, Fact[] facts, int divisor) {
      var made = new Fact { Id = Helper.Key(id) };
      string label = ""@LABEL@"";
      int limit = divisor * @DIVISOR@;
      Fact found = facts.FirstOrDefault(value => value.Rank @COMPARE@ limit && Helper.@CHECK@(value, made.Other));
      try { Map.Add(""@MAPKEY@"" + made.Id, made); }
      catch (@CAUGHT@) { made.Rank = label.Length; }
      switch (divisor) { case 1: made.Rank = 1; break; case 2: made.Rank = @TWO@; break; case 3: made.Rank = 5; break; }
      if (found != null) made.@FIELD@ = found;
      return made;
    }
  }
}";

        private static readonly Dictionary<string, string> Original = new Dictionary<string, string> {
            { "PADDING", "" }, { "KEY", ".Name" }, { "LABEL", "Favored Class" }, { "DIVISOR", "3" }, { "COMPARE", ">=" },
            { "CHECK", "Same" }, { "MAPKEY", "602ea603" }, { "CAUGHT", "ArgumentException" }, { "TWO", "4" }, { "FIELD", "Other" } };

        private const string Padding = @"public class First { public static Func<int, bool> F = v => v > 1; public string Q = ""padding""; }
  public class Second<T> { public T Value; public static IEnumerable<int> Walk() { yield return 1; } }";

        private static Assembly Build(params string[] changes)
        {
            string source = Provider;
            foreach (KeyValuePair<string, string> part in Original)
            {
                int index = Array.IndexOf(changes, part.Key);
                source = source.Replace("@" + part.Key + "@", index < 0 ? part.Value : changes[index + 1]);
            }
            using (var compiler = new CSharpCodeProvider())
            {
                var options = new CompilerParameters { GenerateInMemory = true, CompilerOptions = "/optimize+" };
                options.ReferencedAssemblies.Add("System.Core.dll");
                CompilerResults built = compiler.CompileAssemblyFromSource(options, source);
                if (built.Errors.HasErrors) throw new InvalidOperationException(built.Errors[0].ToString());
                return built.CompiledAssembly;
            }
        }

        private static ResolvedMethodText Read(Assembly provider, string method, params int[] display)
        {
            Type type = provider.GetType("Provider." + (method == "Add" ? "Host" : "Helper"), true);
            // In-memory compilation gives every assembly its own name, unlike a rebuilt provider.
            var providers = new Dictionary<string, Assembly> { { provider.GetName().Name, provider } };
            return ResolvedMethodText.Read(type.GetMethod(method), providers, display);
        }

        private static string Text(Assembly provider, string method, params int[] display)
        {
            ResolvedMethodText read = Read(provider, method, display);
            Assertions.Equal(null, read.Problem, "the fixture is readable");
            return read.Text.Replace(provider.GetName().Name, "Provider");
        }

        // The label is the method's first string load; the map key is the second.
        private const int Label = 0;

        internal static void RebuiltAndTranslatedCodeReadsTheSame()
        {
            Assembly original = Build(), rebuilt = Build("PADDING", Padding), translated = Build("PADDING", Padding, "LABEL", "天赋职业");
            Assertions.False(original.ManifestModule.ModuleVersionId == rebuilt.ManifestModule.ModuleVersionId, "separate modules");
            MethodInfo first = original.GetType("Provider.Host").GetMethod("Add"), second = rebuilt.GetType("Provider.Host").GetMethod("Add");
            Assertions.False(first.GetMethodBody().GetILAsByteArray().SequenceEqual(second.GetMethodBody().GetILAsByteArray()),
                "the rebuilt module has other tokens in the same method");
            Assertions.Equal(Text(original, "Add"), Text(rebuilt, "Add"), "renumbered tokens and lambdas");
            Assertions.False(Text(original, "Add") == Text(translated, "Add"), "without a display site every string is compared");
            Assertions.Equal(Text(original, "Add", Label), Text(translated, "Add", Label), "translated display text");
            Assertions.True(Read(original, "Add", Label).Digest != Read(original, "Add").Digest, "a display site is part of the reviewed form");
        }

        internal static void ChangedBehaviorReadsDifferently()
        {
            string expected = Text(Build(), "Add", Label);
            foreach (string[] change in new[] {
                new[] { "MAPKEY", "602ea604" }, new[] { "DIVISOR", "2" }, new[] { "COMPARE", "<" },
                new[] { "CHECK", "Else" }, new[] { "CHECK", "Any" }, new[] { "CAUGHT", "Exception" }, new[] { "TWO", "6" } })
            {
                Assembly changed = Build(change);
                Assertions.False(Text(changed, "Add", Label) == expected, change[0] + "=" + change[1] + " is noticed");
            }
            // The redirected call has the same signature, so its method has the same size.
            Assertions.Equal(Build().GetType("Provider.Host").GetMethod("Add").GetMethodBody().GetILAsByteArray().Length,
                Build("CHECK", "Else").GetType("Provider.Host").GetMethod("Add").GetMethodBody().GetILAsByteArray().Length,
                "the redirected member keeps the method's size");
            // A changed helper leaves its caller alone. It is found because the contract lists helpers by themselves.
            Assembly helper = Build("KEY", ".Title");
            Assertions.Equal(expected, Text(helper, "Add", Label), "the caller of a changed helper is unchanged");
            Assertions.False(Text(helper, "Key") == Text(Build(), "Key"), "the changed helper itself is noticed");
            // A translated map key is not display text, even in the same method.
            Assertions.False(Text(Build("MAPKEY", "天赋"), "Add", Label) == expected, "a functional string may not change");
        }

        internal static void UnreadableAndMisboundCodeMatchesNothing()
        {
            Assembly provider = Build();
            ResolvedMethodText missing = Read(provider, "Add", 9);
            Assertions.Equal("display-site-missing", missing.Problem, "a display site must exist");
            Assertions.Equal(null, missing.Digest, "a problem has no digest");
            MethodInfo add = provider.GetType("Provider.Host").GetMethod("Add");
            // Another loaded copy under the provider's name: the members in the text are not the inspected ones.
            ResolvedMethodText stray = ResolvedMethodText.Read(add,
                new Dictionary<string, Assembly> { { provider.GetName().Name, Build() } });
            Assertions.Equal("bound-to-another:" + provider.GetName().Name, stray.Problem, "a second copy is not the inspected provider");
            Assertions.Equal(null, stray.Digest, "a misbound method matches nothing");
            ResolvedMethodText none = ResolvedMethodText.Read(typeof(IDisposable).GetMethod("Dispose"), null);
            Assertions.True(none.Problem != null && none.Digest == null, "a method without a body matches nothing");
            Assertions.Equal(null, ResolvedMethodText.DigestOf(new[] { new ResolvedStep(System.Reflection.Emit.OpCodes.Ldstr, null) }, null),
                "an instruction without its operand has no digest");
        }

        internal static void ContractsRefuseWhatTheyDoNotKnow()
        {
            Assembly stranger = Build();
            foreach (string requirement in new[] { ProviderContract.RaceCheck, ProviderContract.CoreInitialization, ProviderContract.FullRankCheck,
                ProviderContract.AddBonus, ProviderContract.CustomBonus, ProviderContract.CoreLoad, ProviderContract.LoadPostfix,
                ProviderContract.StackLookup, ProviderContract.StackPredicate, ProviderContract.StackHook, ProviderContract.SlotConversion,
                ProviderContract.RageRouting, ProviderContract.RageEnding })
            {
                string problem = ProviderContract.Of(stranger, stranger).Problem(requirement);
                Assertions.True(problem != null && problem != "no-such-requirement", requirement + " has entries and refuses a stranger");
                Assertions.Equal(problem, ProviderContract.Of(stranger, stranger).Problem(requirement), "the answer is stable");
                Assertions.True(ProviderContract.Of(null, null).Problem(requirement) != null, requirement + " refuses a missing provider");
            }
            Assertions.Equal("no-such-requirement", ProviderContract.Of(stranger, stranger).Problem("another"), "an unknown requirement is never met");
            Assertions.Equal(null, ProviderBuild.DuplicateProblem(new[] { stranger, typeof(string).Assembly }, stranger), "one copy");
            Assertions.Equal("assembly-count:" + stranger.GetName().Name + "=2",
                ProviderBuild.DuplicateProblem(new[] { stranger, stranger }, stranger), "two copies");
            Assertions.Equal(ProviderBuild.Unavailable, ProviderBuild.FileSha256(null), "no file");
        }
    }
}
