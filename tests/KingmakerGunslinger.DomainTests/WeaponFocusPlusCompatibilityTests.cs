using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Compatibility;
using KingmakerGunslinger.EasternWeapons;
using KingmakerGunslinger.ElvenBranchedSpear;

namespace KingmakerGunslinger.DomainTests
{
    internal static class WeaponFocusPlusCompatibilityTests
    {
        // The released 1.1.0 groups that matter here, plus an unrelated one.
        private static Dictionary<string, string> Released()
        {
            return new Dictionary<string, string>
            {
                { "Longspear", "Spears" }, { "Spear", "Spears" }, { "Kukri", "Light Blades" },
                { "Longsword", "Heavy Blades" }, { "Greatsword", "Heavy Blades" }, { "Longbow", "Bows" },
                { "LightCrossbow", "Crossbows" }, { "HeavyCrossbow", "Crossbows" }
            };
        }

        internal static void EntriesNameTheExactCategories()
        {
            Assertions.Equal(ElvenBranchedSpearCatalog.WeaponCategoryValue.ToString(),
                WeaponFocusPlusGroupPolicy.Spear.Category, "Elven Branched Spear category");
            var expected = new[] { EasternWeaponFamily.Wakizashi, EasternWeaponFamily.Katana, EasternWeaponFamily.Nodachi };
            for (int index = 0; index < expected.Length; index++)
                Assertions.Equal(EasternWeaponCatalog.RequireCategory(expected[index]).CategoryValue.ToString(),
                    WeaponFocusPlusGroupPolicy.Eastern[index].Category, expected[index] + " category");
            Assertions.Equal(0, WeaponFocusPlusGroupPolicy.Enabled(false, false).Length, "nothing without the modules");
            Assertions.Equal(1, WeaponFocusPlusGroupPolicy.Enabled(true, false).Length, "spear module only");
            Assertions.Equal(3, WeaponFocusPlusGroupPolicy.Enabled(false, true).Length, "eastern module only");
        }

        internal static void AdditionsAreReversible()
        {
            Dictionary<string, string> groups = Released();
            var skipped = new List<string>();
            WeaponFocusPlusEntry[] entries = WeaponFocusPlusGroupPolicy.Enabled(true, true);
            WeaponFocusPlusEntry[] added = WeaponFocusPlusGroupPolicy.Add(groups, entries, skipped);
            Assertions.Equal(4, added.Length, "all four weapons");
            Assertions.Equal(0, skipped.Count, "nothing skipped");
            Assertions.Equal(groups["Longspear"], groups["4934983"], "Elven Branched Spear with Longspear");
            Assertions.Equal(groups["Kukri"], groups["4934984"], "Wakizashi with Kukri");
            Assertions.Equal(groups["Longsword"], groups["4934985"], "Katana with Longsword");
            Assertions.Equal(groups["Greatsword"], groups["4934986"], "Nodachi with Greatsword");
            Assertions.Equal(0, WeaponFocusPlusGroupPolicy.Add(groups, entries, skipped).Length, "a repeat adds nothing");
            Assertions.Equal(0, skipped.Count, "and reports no conflict");
            WeaponFocusPlusGroupPolicy.Remove(groups, added);
            Assertions.True(groups.Count == Released().Count && Released().All(pair => groups[pair.Key] == pair.Value),
                "taking the additions back restores the map exactly");
        }

        internal static void OneFeatCountsOnce()
        {
            const string Katana = "4934985", Nodachi = "4934986";
            var added = new[] { Katana, Nodachi };
            Func<string, string[], string> applying = (weapon, feats) => string.Join(",", Enumerable.Range(0, feats.Length)
                .Where(copy => WeaponFocusPlusGroupPolicy.Applies(feats, copy, weapon, added)).Select(copy => feats[copy]).ToArray());
            Assertions.Equal(Katana, applying(Katana, new[] { "Longsword", Katana }), "both feats, Katana in hand");
            Assertions.Equal("Longsword", applying("Longsword", new[] { "Longsword", Katana }), "both feats, Longsword in hand");
            Assertions.Equal("Longsword", applying("Greatsword", new[] { Katana, "Longsword" }), "a third weapon of the group");
            Assertions.Equal(Katana, applying("Greatsword", new[] { Katana, Nodachi }), "two added weapons: one copy");
            Assertions.Equal("Longsword", applying(Katana, new[] { "Longsword", "Greatsword" }), "no exact copy: still one");
            Assertions.Equal("Longsword", applying(Katana, new[] { "Longsword" }), "a single feat is untouched");
            Assertions.Equal("Longsword,Greatsword", applying("Longsword", new[] { "Longsword", "Greatsword" }),
                "native weapons stay as Weapon Focus Plus has them");
            Assertions.Equal("Longsword,Greatsword", applying("Longsword", new[] { "Longsword", "Greatsword", Nodachi }),
                "an added weapon's feat never lowers what native weapons already had");
        }

        internal static void PlayerGroupsWin()
        {
            Dictionary<string, string> groups = Released();
            groups["4934985"] = "My Swords";
            groups["4934984"] = "Light Blades";
            groups["Greatsword"] = "Big Swords";
            groups.Remove("Longspear");
            var skipped = new List<string>();
            WeaponFocusPlusEntry[] added = WeaponFocusPlusGroupPolicy.Add(groups,
                WeaponFocusPlusGroupPolicy.Enabled(true, true), skipped);
            Assertions.Equal(0, added.Length, "nothing is guessed into a rearranged map");
            Assertions.Equal("My Swords", groups["4934985"], "the player's Katana group stays");
            Assertions.False(groups.ContainsKey("4934986") || groups.ContainsKey("4934983"), "missing groups are skipped");
            Assertions.Equal(3, skipped.Count, "one reason per skipped weapon: " + string.Join(",", skipped.ToArray()));
            WeaponFocusPlusGroupPolicy.Remove(groups, WeaponFocusPlusGroupPolicy.Enabled(true, true)
                .Where(value => added.Contains(value)));
            Assertions.Equal("Light Blades", groups["4934984"], "the player's own identical entry survives removal");
        }

        internal static void OnlyTheLoadedMapChanges()
        {
            string folder = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger", "Compatibility");
            string source = File.ReadAllText(Path.Combine(folder, "WeaponFocusPlusCompatibility.cs"));
            Assertions.True(!source.Contains("File.") && !source.Contains("System.IO"), "the other mod's file is never touched");
            string policy = File.ReadAllText(Path.Combine(folder, "WeaponFocusPlusGroupPolicy.cs"));
            Assertions.True(!policy.Contains("LightCrossbow") && !policy.Contains("HeavyCrossbow"),
                "firearm donor categories are never added");
        }
    }
}
