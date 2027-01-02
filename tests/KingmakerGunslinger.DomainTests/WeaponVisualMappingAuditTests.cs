using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Assets;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    internal static class WeaponVisualMappingAuditTests
    {
        private const string Sprint32Prefix = "KMG.Summoning.FeyCelestial.";
        private static readonly IDictionary<string, string> Sprint32Weapons =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { Sprint32Prefix + "Satyr.Dagger", "25698949bdea41d2bcbe13ad8783aa4d|b2ba7766959344fb8536d4a3f7281441" },
                { Sprint32Prefix + "Satyr.Horns", "fe9b4722730744dfadbf0ae3b10c07f9|261b62148fec4ebf909792ab4976683c" },
                { Sprint32Prefix + "LillendAzata.Longsword", "f2a606d19b0240abb62255da5e4e1973|7e77d8b4a4284e04a5efb45a99036ed7" },
                { Sprint32Prefix + "LillendAzata.Tail", "50d93d8a75d34b3787183363f7ec25c9|9afa3017d7794fb1b477e2236dbb0568" }
            };

        internal static void CoversEveryActiveCustomWeaponIdentity()
        {
            JObject manifest = Parse("blueprints", "blueprints.json");
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            JToken[] expected = manifest["entries"].Where(value =>
                (string)value["plannedType"] == "BlueprintItemWeapon" &&
                (string)value["status"] == "active").ToArray();
            JToken[] actual = audit["items"].ToArray();
            // 70 pre-existing weapons, the Sprint 8 claw, the Sprint 10 Wasp
            // sting and hidden Stirge carrier, the Sprint 13 Poison Frog
            // flat-1 bite and Shadow Mastiff tail slap, the Sprint 16 Dire
            // Crocodile's 3d6 bite and 4d8 tail slap, the Sprint 18 Ape slam
            // and the Dire Ape's own 1d6 bite and 1d4 claw, which it needs
            // because the shared native weapons scale up a step for a Large
            // wielder, the Sprint 19 Girallon's own 1d6 bite and 1d4 claw for
            // the same reason and the Xill's own 1d4 claw and 1d3 bite, which
            // it owns because its claws carry grab and its bite paralysis,
            // and the Sprint 20 Giant Scorpion's own 1d6 claw and 1d6 sting,
            // which it owns because a shared native 1d6 scales up a step for
            // a Large wielder and because its poison gates on the sting's own
            // weapon type; Sprint 23's gore and spiked tail; Sprint 24's
            // talon and powerful bite; plus 43 Better Vendors variants.
            // The two double-barreled firearms, and their ordinary and Reliable +1 to +5.
            Assertions.Equal(91 + KingmakerGunslinger.Acquisition
                    .ProgressionWeaponCatalog.NewBlueprintCount +
                    TheropodRulesPolicy.AppendedWeaponIdentityCount +
                    GiantBodyRulesPolicy.AppendedWeaponIdentityCount +
                    Sprint26MagicalBeastRules.AppendedWeaponIdentityCount +
                    GiantHumanoidRulesPolicy.AppendedWeaponIdentityCount + 10 +
                    KingmakerGunslinger.Acquisition.ProgressionWeaponCatalog.DoubleBarreled.Length,
                expected.Count(value => !((string)value["symbol"]).StartsWith("KMG.Summoning.Natural.Griffon.", StringComparison.Ordinal) &&
                !((string)value["symbol"]).StartsWith("KMG.Summoning.OutsiderCelestial.", StringComparison.Ordinal) &&
                !Sprint32Weapons.ContainsKey((string)value["symbol"]) &&
                !((string)value["symbol"]).StartsWith("KMG.Summoning.Infernal.", StringComparison.Ordinal) &&
                !((string)value["symbol"]).StartsWith("KMG.Summoning.Demon.", StringComparison.Ordinal)),
                "The released pre-Griffon custom-weapon baseline changed.");
            Assertions.Equal(ExpandedSummoningSprints30And31Tests.RegisteredWeaponIdentityCount,
                expected.Count(value => ((string)value["symbol"]).StartsWith(
                    "KMG.Summoning.OutsiderCelestial.", StringComparison.Ordinal)),
                "The selected batch weapon identity set changed.");
            Assertions.Equal(expected.Length, actual.Length,
                "The visual audit does not cover every active custom weapon.");
            string[] expectedIdentities = expected.Select(value =>
                    (string)value["symbol"] + "|" + (string)value["guid"])
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string[] actualIdentities = actual.Select(value =>
                    (string)value["symbolicIdentity"] + "|" +
                    (string)value["assetGuid"])
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            Assertions.True(expectedIdentities.SequenceEqual(actualIdentities),
                "The machine-readable audit changed or omitted a saved blueprint identity.");
            string[] sprint32Expected = Sprint32Weapons.Select(pair =>
                    pair.Key + "|" + pair.Value.Split('|')[0] + "|" +
                    pair.Key + "Type|" + pair.Value.Split('|')[1] +
                    "|summoning-only exclusion")
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string[] sprint32Actual = actual.Where(value =>
                    ((string)value["symbolicIdentity"]).StartsWith(Sprint32Prefix, StringComparison.Ordinal))
                .Select(value => (string)value["symbolicIdentity"] + "|" +
                    (string)value["assetGuid"] + "|" + (string)value["weaponType"] + "|" +
                    (string)value["weaponTypeAssetGuid"] + "|" + (string)value["mappingScope"])
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            Assertions.True(sprint32Expected.SequenceEqual(sprint32Actual),
                "Sprint 32 weapon identities, private types or summoning-only scope changed.");

            string markdown = Read("docs", "WEAPON-VISUAL-MAPPING-AUDIT.md");
            foreach (string symbol in expected.Select(value =>
                (string)value["symbol"]))
                Assertions.True(markdown.Contains(symbol),
                    "The narrative audit omitted " + symbol + ".");
        }

        internal static void RecordsEveryRequiredVisualContract()
        {
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            string[] required = {
                "symbolicIdentity", "assetGuid", "displayedName",
                "familyOrFirearmKind", "weaponType", "weaponTypeAssetGuid",
                "currentItemLevelVisual", "currentTypeLevelVisual",
                "effectiveEquippedPrefab", "sourceFbx", "sourceBlend",
                "deterministicGenerator", "animationDonorStyle",
                "gripHandednessContract", "currentMaterial", "currentBundle",
                "sourceLicenseProvenance", "currentManyToOneVisualGroup",
                "proposedVisualVariant", "clippingOrientationConcerns", "tier",
                "mappingScope"
            };
            foreach (JToken item in audit["items"])
                foreach (string field in required)
                    Assertions.True(item[field] != null &&
                        !string.IsNullOrWhiteSpace((string)item[field]),
                        (string)item["symbolicIdentity"] +
                        " lacks required audit field " + field + ".");

            Assertions.Equal(60 + KingmakerGunslinger.Acquisition
                    .ProgressionWeaponCatalog.NewBlueprintCount +
                    KingmakerGunslinger.Acquisition.ProgressionWeaponCatalog.DoubleBarreled.Length, audit["items"].Count(value =>
                (string)value["mappingScope"] == "equipped project weapon"),
                "Equipped custom-weapon audit scope changed.");
            Assertions.Equal(2, audit["items"].Count(value =>
                (string)value["mappingScope"] == "mechanics-only exclusion"),
                "Pistol-Whip preserve-only scope changed.");
            // Sprint 13 adds the Poison Frog's printed flat-1 bite and the
            // Shadow Mastiff's 1d6 tail slap; Sprint 14 adds the Giant Ant
            // Soldier's 1d4 sting, which exists so its poison can gate on a
            // weapon type its bite does not share; Sprint 18 adds the Ape's
            // 1d6 slam, which nothing native carries, and the Dire Ape's own
            // 1d6 bite and 1d4 claw, which exist because the shared native
            // ones scale up a step for a Large wielder; and Sprint 19 adds
            // the Girallon's own 1d6 bite and 1d4 claw for that same reason
            // and the Xill's own 1d4 claw and 1d3 bite, which it owns because
            // its claws carry grab and its bite carries paralysis. Sprint 23
            // adds the Triceratops gore and Stegosaurus spiked tail; Sprint 24
            // adds the Deinonychus talon and Tyrannosaurus powerful bite; and
            // Sprint 25 adds the Brachiosaurus 4d6 tail, which no native
            // blueprint carries at twenty-foot reach.
            Assertions.Equal(29 +
                    TheropodRulesPolicy.AppendedWeaponIdentityCount +
                    GiantBodyRulesPolicy.AppendedWeaponIdentityCount +
                    Sprint26MagicalBeastRules.AppendedWeaponIdentityCount +
                    GiantHumanoidRulesPolicy.AppendedWeaponIdentityCount + 10,
                audit["items"].Count(value =>
                (string)value["mappingScope"] == "summoning-only exclusion" &&
                !((string)value["symbolicIdentity"]).StartsWith("KMG.Summoning.Natural.Griffon.", StringComparison.Ordinal) &&
                !((string)value["symbolicIdentity"]).StartsWith("KMG.Summoning.OutsiderCelestial.", StringComparison.Ordinal) &&
                !Sprint32Weapons.ContainsKey((string)value["symbolicIdentity"]) &&
                !((string)value["symbolicIdentity"]).StartsWith("KMG.Summoning.Infernal.", StringComparison.Ordinal) &&
                !((string)value["symbolicIdentity"]).StartsWith("KMG.Summoning.Demon.", StringComparison.Ordinal)),
                "Expanded Summoning weapon scope changed.");
            Assertions.True(audit["items"].Where(value =>
                    (string)value["mappingScope"] == "equipped project weapon")
                .All(value => (string)value["proposedVisualVariant"] !=
                    "not applicable"),
                "An equipped project weapon lacks an explicit proposed variant.");
        }

        internal static void VariantVocabularyIsBoundedAndFamilySafe()
        {
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            JToken[] equipped = audit["items"].Where(value =>
                (string)value["mappingScope"] == "equipped project weapon").ToArray();
            var expectedCounts = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                // Pre-existing counts plus the Better Vendors progression
                // variants (firearms +9 each, melee +4 each).
                { "Pistol", 5 + 9 }, { "Musket", 6 + 9 }, { "Blunderbuss", 3 + 9 },
                { "Rifle", 1 }, { "Revolver", 1 },
                { "DoubleBarreledPistol", 1 + 10 }, { "DoubleBarreledMusket", 1 + 10 },
                { "Elven Branched Spear", 12 + 4 }, { "Wakizashi", 10 + 4 },
                { "Katana", 10 + 4 }, { "Nodachi", 10 + 4 }
            };
            foreach (KeyValuePair<string, int> pair in expectedCounts)
                Assertions.Equal(pair.Value, equipped.Count(value =>
                    (string)value["familyOrFirearmKind"] == pair.Key),
                    "Visual audit family count changed for " + pair.Key + ".");

            foreach (IGrouping<string, JToken> family in equipped.GroupBy(value =>
                (string)value["familyOrFirearmKind"]))
            {
                int variants = family.Select(value =>
                    (string)value["proposedVisualVariant"]).Distinct().Count();
                Assertions.True(variants <= 5,
                    family.Key + " exceeds the bounded five-variant vocabulary.");
                bool isHumanGatedLongGun = family.Key == "Musket" ||
                    family.Key == "Blunderbuss" ||
                    // Generic firearms only, without a named one that would need a look of its own.
                    family.Key.StartsWith("DoubleBarreled", StringComparison.Ordinal);
                if (family.Count() >= 3 && !isHumanGatedLongGun)
                    Assertions.True(variants >= 2,
                        family.Key + " lacks meaningful proposed variety.");
                if (isHumanGatedLongGun)
                    Assertions.Equal(1, variants, family.Key +
                        " variants must remain on the accepted Service model until the fit candidate passes human review.");
                Assertions.True(family.All(value =>
                    ((string)value["proposedVisualVariant"]).StartsWith(
                        family.Key.Replace(" ", string.Empty),
                        StringComparison.Ordinal) ||
                    family.Key == "Elven Branched Spear" &&
                    ((string)value["proposedVisualVariant"]).StartsWith(
                        "ElvenBranchedSpear", StringComparison.Ordinal)),
                    family.Key + " contains a cross-family proposed variant.");
            }
            Assertions.Equal("exact deterministic blueprint identity; no runtime randomness or transient state",
                (string)audit["mappingPolicy"],
                "Deterministic variant authority changed.");
        }

        internal static void RuntimeCatalogMatchesApprovedSpearVariants()
        {
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            JToken[] spears = audit["items"].Where(value =>
                (string)value["familyOrFirearmKind"] ==
                    "Elven Branched Spear").ToArray();
            Assertions.Equal(12 + 4, spears.Length,
                "The approved spear item mapping count changed.");
            foreach (JToken spear in spears)
            {
                string symbol = (string)spear["symbolicIdentity"];
                string variant;
                Assertions.True(WeaponVisualVariantCatalog.TryGet(symbol,
                    out variant), symbol + " lacks a runtime visual mapping.");
                Assertions.Equal((string)spear["proposedVisualVariant"],
                    variant, symbol + " audit/runtime visual mapping diverged.");
            }
            Assertions.Equal(3, spears.Select(value =>
                (string)value["proposedVisualVariant"]).Distinct().Count(),
                "The spear vocabulary must remain bounded to three variants.");
        }

        internal static void RuntimeCatalogMatchesApprovedEasternVariants()
        {
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            string[] families = { "Wakizashi", "Katana", "Nodachi" };
            JToken[] items = audit["items"].Where(value => families.Contains(
                (string)value["familyOrFirearmKind"])).ToArray();
            Assertions.Equal(30 + 12, items.Length,
                "The approved Eastern item mapping count changed.");
            foreach (JToken item in items)
            {
                string symbol = (string)item["symbolicIdentity"];
                string variant;
                Assertions.True(WeaponVisualVariantCatalog.TryGet(symbol,
                    out variant), symbol + " lacks a runtime visual mapping.");
                Assertions.Equal((string)item["proposedVisualVariant"],
                    variant, symbol + " audit/runtime visual mapping diverged.");
                Assertions.True(variant.StartsWith(
                    (string)item["familyOrFirearmKind"] + ".",
                    StringComparison.Ordinal),
                    symbol + " crosses its qualified family boundary.");
            }
            foreach (string family in families)
                Assertions.Equal(4, items.Where(value =>
                    (string)value["familyOrFirearmKind"] == family).Select(
                    value => (string)value["proposedVisualVariant"])
                    .Distinct().Count(), family +
                    " must use exactly four reusable variants.");
        }

        internal static void RuntimeCatalogMatchesApprovedFirearmVariants()
        {
            JObject audit = Parse("docs", "weapon-visual-mapping-audit.json");
            string[] families = { "Pistol", "Musket", "Blunderbuss", "Rifle",
                "Revolver" };
            JToken[] items = audit["items"].Where(value => families.Contains(
                (string)value["familyOrFirearmKind"])).ToArray();
            Assertions.Equal(16 + 27, items.Length,
                "The approved equipped firearm item count changed.");
            foreach (JToken item in items)
            {
                string symbol = (string)item["symbolicIdentity"];
                string variant;
                Assertions.True(WeaponVisualVariantCatalog.TryGet(symbol,
                    out variant), symbol + " lacks a runtime firearm mapping.");
                Assertions.Equal((string)item["proposedVisualVariant"], variant,
                    symbol + " audit/runtime firearm mapping diverged.");
                Assertions.True(variant.StartsWith(
                    (string)item["familyOrFirearmKind"] + ".",
                    StringComparison.Ordinal),
                    symbol + " crosses its firearm family boundary.");
            }
            Assertions.Equal(3, items.Where(value =>
                    (string)value["familyOrFirearmKind"] == "Pistol")
                .Select(value => (string)value["proposedVisualVariant"])
                .Distinct().Count(),
                "Pistol must use exactly three approved reusable variants.");
            Assertions.True(items.Where(value =>
                    (string)value["familyOrFirearmKind"] == "Musket" ||
                    (string)value["familyOrFirearmKind"] == "Blunderbuss")
                .All(value => ((string)value["proposedVisualVariant"])
                    .EndsWith(".Service", StringComparison.Ordinal)),
                "Long-gun named variants must remain gated on fit acceptance.");
        }

        private static JObject Parse(params string[] parts)
        { return JObject.Parse(Read(parts)); }

        private static string Read(params string[] parts)
        {
            string path = Environment.CurrentDirectory;
            for (int index = 0; index < parts.Length; index++)
                path = Path.Combine(path, parts[index]);
            return File.ReadAllText(path);
        }
    }
}
