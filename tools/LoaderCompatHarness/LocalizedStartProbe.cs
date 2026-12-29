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
    /// The value is "mod:updates", "mod:never" or "mod:owners".
    /// </summary>
    internal static class LocalizedStartFixture
    {
        internal const string Condition = "localizedProviderStart";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Space = "KingmakerGunslinger.";

        internal static readonly Dictionary<string, int> Calls = new Dictionary<string, int>();
        internal static readonly List<string> Looks = new List<string>();
        internal static string Provider, Mode;
        internal static int HeldUpdates;
        internal static bool Holding;
        internal static string TablesAtFirstLook;
        private static UnityModManager.ModEntry _second;

        internal static void Install(HarmonyInstance harmony, string value)
        {
            string[] parts = value.Split(':');
            int updates;
            if (parts.Length != 2 || parts[0] != "ZFavoredClass" && parts[0] != "CallOfTheWild" ||
                parts[1] != "never" && parts[1] != "owners" && (!int.TryParse(parts[1], out updates) || updates < 1))
                throw new InvalidOperationException("unknown provider start " + value);
            Provider = parts[0];
            Mode = parts[1];
            Assembly product = ProductProbes.Entry().Assembly;
            Type coordinator = product.GetType(Space + "FavoredClass.FavoredClassIntegrationCoordinator", true),
                stack = product.GetType(Space + "GunChemist.ToxicantGunChemistStack", true);
            Action<Type, string, string> before = (type, method, mine) => harmony.Patch(type.GetMethod(method, Any),
                new HarmonyMethod(typeof(LocalizedStartFixture).GetMethod(mine, Any)));
            before(coordinator, "TryResolveAndPublish", nameof(Look));
            foreach (var counted in new[] { Tuple.Create(product.GetType(Space + "FavoredClass.FavoredClassPublication", true), "Commit"),
                Tuple.Create(stack, "Register") })
            {
                Calls[counted.Item1.Name + "." + counted.Item2] = 0;
                before(counted.Item1, counted.Item2, nameof(Count));
            }
            // Every mod before this one has started. The product looks for the first time once the game has its library.
            if (Mode != "owners") Started(false);
            // The mod manager walks through its list now, so the second owner comes with the game's own load.
            else harmony.Patch(typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Any, null, Type.EmptyTypes, null),
                new HarmonyMethod(typeof(LocalizedStartFixture).GetMethod(nameof(AddOwner), Any)));
        }

        private static void AddOwner()
        {
            if (_second != null) return;
            _second = SecondOwner(Entry(Provider).Assembly);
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

        private static void Started(bool value)
        {
            Set(Entry(Provider), "mStarted", value);
            Set(Entry(Provider), "mActive", value);
            Holding = !value;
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
            int updates;
            if (TablesAtFirstLook == null) TablesAtFirstLook = HostTables();
            if (Holding && int.TryParse(Mode, out updates) && HeldUpdates == updates) Started(true);
            else if (Holding) HeldUpdates++;
            Looks.Add(Holding ? "not-started" : "running");
        }

        private static void Count(MethodBase __originalMethod) { Calls[__originalMethod.DeclaringType.Name + "." + __originalMethod.Name]++; }

        /// <summary>After the last observation: the mod manager's list as the player has it.</summary>
        internal static void Restore()
        {
            if (Holding) Started(true);
            if (_second != null) UnityModManager.modEntries.Remove(_second);
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> LocalizedProviderStart()
        {
            string stack = (string)ProductStatic(StackType, "Status");
            object coordinator = ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Host");
            Record["provider"] = LocalizedStartFixture.Provider;
            Record["start"] = LocalizedStartFixture.Mode;
            Record["heldUpdates"] = LocalizedStartFixture.HeldUpdates;
            Record["coordinatorLooks"] = LocalizedStartFixture.Looks.Count;
            Record["hostTablesAtFirstLook"] = LocalizedStartFixture.TablesAtFirstLook;
            Record["hostTables"] = LocalizedStartFixture.HostTables();
            Record["calls"] = JObject.FromObject(LocalizedStartFixture.Calls);
            Record["rewards"] = Member(coordinator, "Decision").ToString();
            Record["race"] = Member(coordinator, "RaceDecision").ToString();
            Record["favoredClassStatus"] = Member(ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationStatusRegistry", "Current"), "Availability").ToString();
            Record["published"] = ProductStatic(FavoredClassNamespace + "FavoredClassIntegrationCoordinator", "Publication") != null;
            Record["stack"] = stack;
            Record["stackRows"] = Asset<BlueprintCharacterClass>(AlchemistClassGuid).Archetypes.Count(value => value.AssetGuid == ToxicantPairGuid);
            Record["stackLooks"] = (int)Member(ProductStatic(StackType, "Wait"), "Used");
            Record["urban"] = Member(ProductStatic("KingmakerGunslinger.UrbanBarbarian.UrbanCotwCompatibilityStatusRegistry", "Current"), "Surface").ToString();
            Delegate updates = (Delegate)typeof(UnityModManager.ModEntry).GetField("OnUpdate", Any).GetValue(ProductProbes.Entry());
            string[] left = updates == null ? new string[0] : updates.GetInvocationList().Select(value => value.Method.DeclaringType.Name + "." + value.Method.Name)
                .Where(value => value.StartsWith("FavoredClassIntegrationCoordinator", StringComparison.Ordinal) || value.StartsWith("ToxicantGunChemistStack", StringComparison.Ordinal) ||
                    value.StartsWith("OptionalProvider", StringComparison.Ordinal) || value.StartsWith("<>c__DisplayClass", StringComparison.Ordinal)).ToArray();
            Record["callbacksLeft"] = new JArray(left.Cast<object>().ToArray());
            LocalizedStartFixture.Restore();

            bool works = Id("outcome") == "works";
            int looks = int.Parse(Id("looks")), commits = LocalizedStartFixture.Calls["FavoredClassPublication.Commit"];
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
