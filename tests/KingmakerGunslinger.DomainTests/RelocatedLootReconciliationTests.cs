using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Acquisition;

namespace KingmakerGunslinger.DomainTests
{
    // Moonlit Fork moved from the Hodag Lair greatclub pile (former) to the
    // adventurer's body (target) in the same area. The model reproduces the
    // installed 2.1.7b LootPersistentData.UpdateLoot / UpdateLootItem diff
    // (decompiled 0x0600A6C8): a new row is added by count, a withdrawn row is
    // subtracted by blueprint from the end of the collection. The production
    // prefix runs RelocatedLootReconciliationPolicy on each container first.
    internal static class RelocatedLootReconciliationTests
    {
        private const string Fork = "moonlit-fork";
        private sealed class Container
        {
            internal readonly List<string> Loot = new List<string>();
            internal Dictionary<string, int> Known;
            internal RelocatedLootDecision? Decision;
        }
        private sealed class Lair
        {
            internal Container Former = new Container();
            internal Container Target = new Container();
        }

        private static readonly Dictionary<string, int> FormerRows =
            new Dictionary<string, int> { { "greatclub-plus-2", 1 } };
        private static readonly Dictionary<string, int> TargetRows =
            new Dictionary<string, int> { { "shield-of-faith", 2 }, { "heavy-shield", 1 },
                { "chainmail", 1 }, { "gold-ring", 1 }, { "gold", 172 } };

        private static Dictionary<string, int> Rows(Dictionary<string, int> native, bool fork)
        {
            var result = new Dictionary<string, int>(native);
            if (fork) result[Fork] = 1;
            return result;
        }

        private static void Generate(Container container, Dictionary<string, int> rows)
        {
            container.Known = new Dictionary<string, int>(rows);
            foreach (var row in rows)
                for (int index = 0; index < row.Value; index++) container.Loot.Add(row.Key);
        }

        // First area load: both containers are generated in one pass.
        private static Lair Generated(bool forkAtFormer, bool forkAtTarget)
        {
            var lair = new Lair();
            Generate(lair.Former, Rows(FormerRows, forkAtFormer));
            Generate(lair.Target, Rows(TargetRows, forkAtTarget));
            return lair;
        }

        private static void Native(Container container, Dictionary<string, int> published)
        {
            if (container.Known == null) return;
            foreach (string key in published.Keys.Concat(container.Known.Keys).Distinct().ToList())
            {
                int oldCount = container.Known.ContainsKey(key) ? container.Known[key] : 0;
                int newCount = published.ContainsKey(key) ? published[key] : 0;
                if (oldCount == newCount) continue;
                if (oldCount < newCount)
                    for (int index = 0; index < newCount - oldCount; index++) container.Loot.Add(key);
                else
                    for (int count = oldCount - newCount, index = container.Loot.Count - 1;
                        index >= 0 && count > 0; index--)
                        if (container.Loot[index] == key) { container.Loot.RemoveAt(index); count--; }
                container.Known[key] = newCount;
            }
        }

        private static void LoadFormer(Lair lair, bool prefix)
        {
            if (prefix)
            {
                Container former = lair.Former;
                int known = 0;
                if (former.Known != null) former.Known.TryGetValue(Fork, out known);
                former.Decision = RelocatedLootReconciliationPolicy.Former(former.Known != null, known);
                if (former.Decision == RelocatedLootDecision.FormerHistoryRetained) former.Known[Fork] = 0;
            }
            Native(lair.Former, Rows(FormerRows, false));
        }

        private static void LoadTarget(Lair lair, bool prefix, bool formerReadable = true)
        {
            if (prefix)
            {
                Container target = lair.Target;
                bool knows = target.Known != null && target.Known.ContainsKey(Fork);
                bool? issued = target.Known == null || knows || !formerReadable ||
                    lair.Former.Known == null ? (bool?)null : lair.Former.Known.ContainsKey(Fork);
                target.Decision = RelocatedLootReconciliationPolicy.Target(target.Known != null, knows, issued);
                if (RelocatedLootReconciliationPolicy.Suppresses(target.Decision.Value)) target.Known[Fork] = 1;
            }
            Native(lair.Target, Rows(TargetRows, true));
        }

        // One area load after the update, in either container order.
        private static void Load(Lair lair, bool formerFirst, bool prefix = true)
        {
            if (formerFirst) { LoadFormer(lair, prefix); LoadTarget(lair, prefix); }
            else { LoadTarget(lair, prefix); LoadFormer(lair, prefix); }
        }

        private static int Count(Container container, string key)
        { return container.Loot.Count(value => value == key); }

        private static void AssertNativeRows(Lair lair, string scenario)
        {
            foreach (var row in FormerRows)
                Assertions.Equal(row.Value, Count(lair.Former, row.Key), scenario + ": former row " + row.Key);
            foreach (var row in TargetRows)
                Assertions.Equal(row.Value, Count(lair.Target, row.Key), scenario + ": target row " + row.Key);
        }

        internal static void FreshLairIssuesTheForkOnTheBodyOnly()
        {
            foreach (bool formerFirst in new[] { true, false })
            {
                Lair lair = Generated(forkAtFormer: false, forkAtTarget: true);
                Load(lair, formerFirst);
                Assertions.Equal(0, Count(lair.Former, Fork), "A fresh greatclub pile must not hold the Fork.");
                Assertions.Equal(1, Count(lair.Target, Fork), "A fresh body must hold exactly one Fork.");
                Assertions.Equal(RelocatedLootDecision.AlreadyReconciled, lair.Target.Decision.Value, "Fresh body decision.");
                Assertions.Equal(RelocatedLootDecision.NotInHistory, lair.Former.Decision.Value, "Fresh pile decision.");
                AssertNativeRows(lair, "fresh");
            }
        }

        internal static void UntouchedForkStaysInTheGeneratedPile()
        {
            foreach (bool formerFirst in new[] { true, false })
            {
                Lair control = Generated(forkAtFormer: true, forkAtTarget: false);
                Load(control, formerFirst, prefix: false);
                Assertions.Equal(0, Count(control.Former, Fork), "Control: native removes the pile's Fork by blueprint.");
                Assertions.Equal(1, Count(control.Target, Fork), "Control: native adds a Fork to the body.");

                Lair lair = Generated(forkAtFormer: true, forkAtTarget: false);
                Load(lair, formerFirst);
                Assertions.Equal(1, Count(lair.Former, Fork), "The issued Fork must stay in the generated pile.");
                Assertions.Equal(0, Count(lair.Target, Fork), "The body must not receive a second Fork.");
                Assertions.Equal(RelocatedLootDecision.FormerHistoryRetained, lair.Former.Decision.Value, "Pile decision.");
                Assertions.Equal(RelocatedLootDecision.SuppressedIssuedAtFormer, lair.Target.Decision.Value, "Body decision.");
                AssertNativeRows(lair, "untouched");
                Load(lair, !formerFirst);
                Assertions.Equal(1, Count(lair.Former, Fork) + Count(lair.Target, Fork), "A repeat load changed the Fork count.");
                Assertions.Equal(RelocatedLootDecision.AlreadyReconciled, lair.Target.Decision.Value, "Repeat body decision.");
                Assertions.Equal(RelocatedLootDecision.NotInHistory, lair.Former.Decision.Value, "Repeat pile decision.");
            }
        }

        internal static void TakenForkIsNotDuplicatedOnTheBody()
        {
            foreach (bool formerFirst in new[] { true, false })
            {
                Lair control = Generated(forkAtFormer: true, forkAtTarget: false);
                control.Former.Loot.Remove(Fork);
                Load(control, formerFirst, prefix: false);
                Assertions.Equal(1, Count(control.Target, Fork), "Control: native duplicates a taken Fork onto the body.");

                Lair lair = Generated(forkAtFormer: true, forkAtTarget: false);
                lair.Former.Loot.Remove(Fork);
                Load(lair, formerFirst);
                Assertions.Equal(0, Count(lair.Former, Fork) + Count(lair.Target, Fork), "A taken Fork was reissued.");
                AssertNativeRows(lair, "taken");
                Load(lair, formerFirst);
                Assertions.Equal(0, Count(lair.Target, Fork), "A repeat load reissued the Fork.");
            }
        }

        internal static void LairGeneratedBeforeTheHodagPlacementReceivesOneFork()
        {
            foreach (bool formerFirst in new[] { true, false })
            {
                // Lair generated while the Fork was still placed in Candlemere.
                Lair lair = Generated(forkAtFormer: false, forkAtTarget: false);
                Load(lair, formerFirst);
                Assertions.Equal(0, Count(lair.Former, Fork), "The pile never issued the Fork.");
                Assertions.Equal(1, Count(lair.Target, Fork), "The body must receive exactly one Fork.");
                Assertions.Equal(RelocatedLootDecision.AdmittedNative, lair.Target.Decision.Value, "Body decision.");
                AssertNativeRows(lair, "pre-placement");
                Load(lair, formerFirst);
                Assertions.Equal(1, Count(lair.Target, Fork), "A repeat load added another Fork.");
            }
        }

        internal static void MissingOrUnreadableHistoryNeverDuplicates()
        {
            Lair legacy = Generated(forkAtFormer: true, forkAtTarget: false);
            legacy.Former.Known = null; legacy.Target.Known = null;
            Load(legacy, formerFirst: true);
            Assertions.Equal(RelocatedLootDecision.NoHistory, legacy.Former.Decision.Value, "No-history pile decision.");
            Assertions.Equal(RelocatedLootDecision.NoHistory, legacy.Target.Decision.Value, "No-history body decision.");
            Assertions.Equal(1, Count(legacy.Former, Fork) + Count(legacy.Target, Fork), "No-history containers changed.");

            Lair unreadable = Generated(forkAtFormer: false, forkAtTarget: false);
            LoadTarget(unreadable, prefix: true, formerReadable: false);
            Assertions.Equal(RelocatedLootDecision.SuppressedFormerUnknown, unreadable.Target.Decision.Value, "Unreadable former decision.");
            Assertions.Equal(0, Count(unreadable.Target, Fork), "An unreadable former source must not cause an addition.");
            Assertions.Equal(1, unreadable.Target.Known[Fork], "The suppressed row must be recorded as known.");
        }

        internal static void RelocationRecordIsExact()
        {
            string source = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "src",
                "KingmakerGunslinger", "Blueprints", "ElvenBranchedSpearCampaignBlueprints.cs"));
            string loot = source.Substring(source.IndexOf("private static readonly LootSpec[] Loot", StringComparison.Ordinal));
            loot = loot.Substring(0, loot.IndexOf("};", StringComparison.Ordinal));
            Assertions.True(System.Text.RegularExpressions.Regex.IsMatch(loot,
                @"new LootSpec\(NamedSpearKind\.MoonlitFork,\s*""165aba6b1a058c4419cf97d4cd6e1cee"",\s*""Forest_LootBox#2"",\s*""MonsterLairHodag""\)"),
                "Moonlit Fork must be published on the Hodag Lair body (Forest_LootBox#2).");
            Assertions.False(loot.Contains("2aa7aa5c2df96b143bd2fc62a8547c9c"), "The greatclub pile must not stay active.");
            string relocated = source.Substring(source.IndexOf("private static readonly RelocatedLootSource[] RelocatedSources", StringComparison.Ordinal));
            relocated = relocated.Substring(0, relocated.IndexOf("};", StringComparison.Ordinal));
            Assertions.True(System.Text.RegularExpressions.Regex.IsMatch(relocated,
                @"NamedSpearKind\.MoonlitFork,\s*""2aa7aa5c2df96b143bd2fc62a8547c9c"",\s*""Forest_TH_GreatclubBarbarianMagic"",\s*""MonsterLairHodag"",\s*""cea2e12b-eda3-415d-8d2d-18d0f65c0497"""),
                "The former pile and its scene entity must be recorded exactly.");
        }
    }
}
