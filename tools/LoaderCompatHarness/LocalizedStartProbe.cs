using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Newtonsoft.Json.Linq;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// A provider that the mod manager reports as installed and not started when the product first looks, or that a second mod
    /// owns too. The product's own discovery, callbacks and registrations then run as they are; this only counts them.
    /// The value is "mod:looks", "mod:never" or "mod:owners"; "mod:looks+mod:looks" holds both, each for its own time.
    /// </summary>
    internal static class LocalizedStartFixture
    {
        internal const string Condition = "localizedProviderStart";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Space = "KingmakerGunslinger.";

        internal static readonly Dictionary<string, int> Calls = new Dictionary<string, int>();
        internal static readonly List<string> Looks = new List<string>();
        internal static string Value;
        internal static bool Owners, StartedBefore;
        /// <summary>The looks at which each held mod has not started; the largest number means never.</summary>
        internal static readonly Dictionary<string, int> Held = new Dictionary<string, int>();
        private static readonly HashSet<string> Holding = new HashSet<string>();
        private static bool _begun;
        internal static string TablesAtFirstLook;
        private static UnityModManager.ModEntry _second;

        internal static void Install(HarmonyInstance harmony, string value)
        {
            Value = value;
            foreach (string one in value.Split('+'))
            {
                string[] parts = one.Split(':');
                int looks = int.MaxValue;
                if (parts.Length != 2 || parts[0] != "ZFavoredClass" && parts[0] != "CallOfTheWild" || Held.ContainsKey(parts[0]) ||
                    parts[1] != "never" && parts[1] != "owners" && (!int.TryParse(parts[1], out looks) || looks < 1))
                    throw new InvalidOperationException("unknown provider start " + value);
                Owners |= parts[1] == "owners";
                Held[parts[0]] = parts[1] == "owners" ? 0 : looks;
            }
            if (Owners && Held.Count != 1) throw new InvalidOperationException("unknown provider start " + value);
            Assembly product = ProductProbes.Entry().Assembly;
            Type coordinator = product.GetType(Space + "FavoredClass.FavoredClassIntegrationCoordinator", true),
                stack = product.GetType(Space + "GunChemist.ToxicantGunChemistStack", true);
            Action<Type, string, string> before = (type, method, mine) => harmony.Patch(type.GetMethod(method, Any),
                new HarmonyMethod(typeof(LocalizedStartFixture).GetMethod(mine, Any)));
            before(coordinator, "TryResolveAndPublish", nameof(Look));
            foreach (var counted in new[] { Tuple.Create(product.GetType(Space + "FavoredClass.FavoredClassHostAdapter", true), "Inspect"), Tuple.Create(product.GetType(Space + "FavoredClass.FavoredClassPublication", true), "Commit"),
                Tuple.Create(stack, "Register") })
            {
                Calls[counted.Item1.Name + "." + counted.Item2] = 0;
                before(counted.Item1, counted.Item2, nameof(Count));
            }
            // The mod manager still walks through its list and starts the mods after this one, Favored Class among them. The
            // game's own load of its library comes after that and before the product's first look.
            harmony.Patch(typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any, null, Type.EmptyTypes, null),
                new HarmonyMethod(typeof(LocalizedStartFixture).GetMethod(nameof(Begin), Any)));
        }

        private static void Begin()
        {
            if (_begun) return;
            _begun = true;
            StartedBefore = Held.Keys.All(value => Entry(value).Started);
            if (!Owners) { foreach (string id in Held.Keys) Started(id, false); return; }
            _second = SecondOwner(Entry(Held.Keys.Single()).Assembly);
            UnityModManager.modEntries.Add(_second);
        }

        /// <summary>The host's class tables, by identity and size. Another scan would replace or extend them.</summary>
        internal static string HostTables()
        {
            Type core = Entry("ZFavoredClass").Assembly.GetType("ZFavoredClass.Core", true);
            return string.Join(";", new[] { "class_guid_progression_map", "class_guid_bonus_selection_map" }.Select(name =>
            {
                var table = (ICollection)core.GetField(name, Any).GetValue(null);
                return name + "=" + RuntimeHelpers.GetHashCode(table).ToString("X8") + ":" + table.Count;
            }).ToArray());
        }

        private static UnityModManager.ModEntry Entry(string id) { return UnityModManager.modEntries.Single(value => value.Info.Id == id); }

        private static void Set(UnityModManager.ModEntry entry, string field, object value) { typeof(UnityModManager.ModEntry).GetField(field, Any).SetValue(entry, value); }

        private static void Started(string id, bool value)
        {
            Set(Entry(id), "mStarted", value);
            Set(Entry(id), "mActive", value);
            if (value) Holding.Remove(id); else Holding.Add(id);
        }

        /// <summary>Another installed mod, with a name of its own, that points at the same assembly.</summary>
        internal static UnityModManager.ModEntry SecondOwner(Assembly assembly)
        {
            var entry = (UnityModManager.ModEntry)FormatterServices.GetUninitializedObject(typeof(UnityModManager.ModEntry));
            var info = (UnityModManager.ModInfo)FormatterServices.GetUninitializedObject(typeof(UnityModManager.ModInfo));
            info.Id = info.DisplayName = "KmgHarnessSecondOwner";
            info.Version = "1.0";
            Set(entry, "Info", info);
            Set(entry, "mAssembly", assembly);
            Set(entry, "Enabled", true);
            Set(entry, "mStarted", true);
            return entry;
        }

        /// <summary>Runs before each look of the coordinator, on the product's own update.</summary>
        private static void Look()
        {
            if (TablesAtFirstLook == null) TablesAtFirstLook = HostTables();
            foreach (string id in Holding.Where(value => Looks.Count >= Held[value]).ToArray()) Started(id, true);
            Looks.Add(Holding.Count == 0 ? "running" : "not started: " + string.Join(" and ", Holding.OrderBy(value => value, StringComparer.Ordinal).ToArray()));
        }

        private static void Count(MethodBase __originalMethod) { Calls[__originalMethod.DeclaringType.Name + "." + __originalMethod.Name]++; }

        /// <summary>After the last observation: the mod manager's list as the player has it.</summary>
        internal static void Restore()
        {
            foreach (string id in Holding.ToArray()) Started(id, true);
            if (_second != null) UnityModManager.modEntries.Remove(_second);
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> LocalizedProviderStart()
        {
            // Whoever still looked at the host would do so on these updates, too.
            Dictionary<string, int> settled = LocalizedStartFixture.Calls.ToDictionary(value => value.Key, value => value.Value);
            int looksBefore = LocalizedStartFixture.Looks.Count, frame = UnityEngine.Time.frameCount;
            while (UnityEngine.Time.frameCount < frame + 200) yield return null;
            string stack = (string)ProductStatic(StackType, "Status");
            object coordinator = ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Host");
            Record["start"] = LocalizedStartFixture.Value;
            Record["startedBeforeTheFixture"] = LocalizedStartFixture.StartedBefore;
            Record["looks"] = new JArray(LocalizedStartFixture.Looks.GroupBy(value => value).Select(value => value.Count() + " " + value.Key).Cast<object>().ToArray());
            Record["hostTablesAtFirstLook"] = LocalizedStartFixture.TablesAtFirstLook;
            Record["hostTables"] = LocalizedStartFixture.HostTables();
            // The game's JSON library writes a dictionary as an array.
            var calls = new JObject();
            foreach (KeyValuePair<string, int> call in LocalizedStartFixture.Calls) calls[call.Key] = call.Value;
            Record["calls"] = calls;
            bool quiet = LocalizedStartFixture.Looks.Count == looksBefore && LocalizedStartFixture.Calls.All(value => value.Value == settled[value.Key]);
            Record["unchangedOver200MoreFrames"] = quiet;
            Record["rewards"] = Member(coordinator, "Decision").ToString();
            Record["race"] = Member(coordinator, "RaceDecision").ToString();
            Record["favoredClassStatus"] = Member(ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationStatusRegistry", "Current"), "Availability").ToString();
            Record["published"] = ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Publication") != null;
            Record["stack"] = stack;
            Record["stackRows"] = Asset<BlueprintCharacterClass>(AlchemistClassGuid).Archetypes.Count(value => value.AssetGuid == ToxicantPairGuid);
            Record["looksGranted"] = (int)Member(ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Wait"), "Used");
            Record["urban"] = Member(ProductStatic("KingmakerGunslinger.UrbanBarbarian.UrbanCotwCompatibilityStatusRegistry", "Current"), "Surface").ToString();
            Delegate updates = (Delegate)typeof(UnityModManager.ModEntry).GetField("OnUpdate", Any).GetValue(ProductProbes.Entry());
            string[] left = updates == null ? new string[0] : updates.GetInvocationList().Select(value => value.Method.DeclaringType.Name + "." + value.Method.Name)
                .Where(value => value.StartsWith("FavoredClassIntegrationCoordinator", StringComparison.Ordinal) || value.StartsWith("ToxicantGunChemistStack", StringComparison.Ordinal) ||
                    value.StartsWith("OptionalProvider", StringComparison.Ordinal) || value.StartsWith("<>c__DisplayClass", StringComparison.Ordinal)).ToArray();
            Record["callbacksLeft"] = new JArray(left.Cast<object>().ToArray());
            LocalizedStartFixture.Restore();

            bool works = Id("outcome") == "works";
            int looks = int.Parse(Id("looks")), commits = LocalizedStartFixture.Calls["FavoredClassPublication.Commit"];
            Expect(LocalizedStartFixture.StartedBefore, "the provider had not started by itself, so the fixture changed nothing");
            Expect(LocalizedStartFixture.Looks.Count(value => value != "running") == (LocalizedStartFixture.Owners ? 0 : works ? looks - 1 : looks), "looks at a provider that has not started");
            Expect((int)Record["looksGranted"] == looks - 1, "the combined archetype used further looks: " + Record["looksGranted"]);
            // The coordinator's looks, then one by the combined archetype and one by its registration.
            Expect(LocalizedStartFixture.Calls["FavoredClassHostAdapter.Inspect"] == looks + 2, "looks at the host by all: " + LocalizedStartFixture.Calls["FavoredClassHostAdapter.Inspect"]);
            Expect(quiet, "somebody still looks at the host after the decisions");
            Expect(LocalizedStartFixture.Looks.Count == looks, "looks of the coordinator: " + LocalizedStartFixture.Looks.Count);
            Expect(commits == (works ? 1 : 0) && (bool)Record["published"] == works, "publications: " + commits);
            Expect(LocalizedStartFixture.Calls["ToxicantGunChemistStack.Register"] == 1, "registrations of the combined archetype");
            Expect((string)Record["hostTables"] == LocalizedStartFixture.TablesAtFirstLook, "the host's classes were scanned again: " + Record["hostTables"]);
            Expect((int)Record["stackRows"] == (works ? 1 : 0) && (stack == "offered") == works, "combined archetype: " + stack);
            foreach (string route in new[] { "rewards", "race" })
                Expect(works ? ((string)Record[route]).StartsWith("Ready", StringComparison.Ordinal) : ((string)Record[route]).Contains(Id("reason")), route + ": " + Record[route]);
            Expect(works || stack.Contains(Id("reason")), "the combined archetype gives the same reason: " + stack);
            Expect((string)Record["favoredClassStatus"] == Id("status"), "status: " + Record["favoredClassStatus"]);
            Expect(left.Length == 0, "callbacks left: " + string.Join(", ", left));
            yield break;
        }
    }
}
