using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KingmakerGunslinger.BrownFur;
using Newtonsoft.Json.Linq;
using static KmgLoaderCompatHarness.BrownFurCombinationIdentity;

namespace KingmakerGunslinger.DomainTests
{
    internal static class BrownFurIdentityTests
    {
        internal static void CombinationEvidenceRefusesInputAndGrantDrift()
        {
            const string cotw = "CallOfTheWild";
            const string hash = "4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915";
            Assertions.True(KmgLoaderCompatHarness.BrownFurCombinationIdentity.ProviderMatches(cotw, "1.14.4c-2.1", hash, true),
                "The recorded healthy in-process provider must match.");
            Assertions.False(KmgLoaderCompatHarness.BrownFurCombinationIdentity.ProviderMatches(cotw, "1.14.4", hash, true),
                "A different version cannot qualify.");
            Assertions.False(KmgLoaderCompatHarness.BrownFurCombinationIdentity.ProviderMatches(cotw, "1.14.4c-2.1", hash.Substring(1) + "0", true),
                "A version match cannot qualify different bytes.");
            Assertions.False(KmgLoaderCompatHarness.BrownFurCombinationIdentity.ProviderMatches(cotw, "1.14.4c-2.1", hash, false),
                "Loading failure cannot qualify pinned bytes.");
            Assertions.True(KmgLoaderCompatHarness.BrownFurCombinationIdentity.OneConsumeSpells(1, 1, 1),
                "One retained contribution and rank qualify.");
            Assertions.False(KmgLoaderCompatHarness.BrownFurCombinationIdentity.OneConsumeSpells(2, 1, 1),
                "A duplicate contribution cannot hide behind a coalesced rank-one fact.");
            Assertions.False(KmgLoaderCompatHarness.BrownFurCombinationIdentity.OneConsumeSpells(1, 1, 2),
                "A duplicate native rank cannot hide behind one fact object.");
            var ids = KmgLoaderCompatHarness.BrownFurCombinationIdentity.WrapperIds;
            Assertions.True(ids.Values.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(new[]
            {
                "1e94108befebb3728ec03be1a6ee70db",
                "753ccc40ae29f6c71c433293315b4fb6",
                "c152b2a965d9f4f0105d562aeba2ac44"
            }), "Self-consistent generated IDs still must match the historical wrappers.");
            Assertions.True(ConstituentEntriesMatch(BrownFurConstituent, Exploit, 4, 0, 1) &&
                ConstituentEntriesMatch(Specialist, Exploit, 4, 0, 0),
                "Brown-Fur owns the level-four exploit replacement.");
            Assertions.False(ConstituentEntriesMatch(Specialist, Exploit, 4, 0, 1),
                "A second claimant must fail even when the net exploit count remains zero.");
            Assertions.True(ConstituentEntriesMatch(Unlettered, ConsumeSpells, 1, 1, 1),
                "The native Consume Spells removal and re-addition are both required.");
            Assertions.True(ConstituentEntriesMatch(Unlettered, BaseCantrips, 1, 0, 1) &&
                ConstituentEntriesMatch(Specialist, BaseCantrips, 1, 0, 0),
                "Only Unlettered contributes the required level-one cantrip replacement.");
            Assertions.False(ConstituentEntriesMatch(Unlettered, BaseCantrips, 1, 0, 2),
                "Duplicating the Unlettered removal fails even when the native base fact count is zero.");
            Assertions.False(ConstituentEntriesMatch(Specialist, BaseCantrips, 1, 0, 1),
                "A competing specialist claim fails even when the native base fact count is zero.");
            Assertions.True(ChoiceMatches(1, 1), "One selected signature fact and rank qualify.");
            Assertions.False(ChoiceMatches(2, 2), "A duplicate selected signature fact fails.");
            Assertions.False(ChoiceMatches(1, 2), "A coalesced duplicate selected signature rank fails.");
            Assertions.True(PowerfulChangeMatches(true, BullsStrengthSpell, "Strength", 4, 6, "Enhancement", "Enhancement"),
                "The canonical exact control qualifies.");
            Assertions.False(PowerfulChangeMatches(true, BullsStrengthSpell, "Strength", 5, 7, "Enhancement", "Enhancement"),
                "An equal increase with different starting and ending values fails.");
            Assertions.False(PowerfulChangeMatches(true, BullsStrengthSpell, "Strength", 4, 6, "Size", "Size"),
                "An equal increase from the wrong modifier descriptor fails.");
            Assertions.True(PowerfulChangeMatches(false, ReducePersonSpell, "Dexterity", 2, 2, "Size", "Size"),
                "The replacement spell keeps its measured modifier.");
            Assertions.False(PowerfulChangeMatches(false, null, "Dexterity", 2, 2, "Size", "Size"),
                "Either Unlettered wrapper missing its measured spell fails.");
            Assertions.True(ShareTargetingMatches("Owner", "Unit", true, false, true, true, true),
                "The observed Share target anchors qualify.");
            Assertions.False(ShareTargetingMatches("Owner", "Owner", true, false, true, true, true),
                "Ally targetability on a native Owner anchor fails.");
            Assertions.True(ShareRecipientMatches(1, 0), "One owned effect on the ally qualifies.");
            Assertions.False(ShareRecipientMatches(1, 1), "An extra matching effect on the caster fails.");
        }

        internal static void PermanentLedgerIsExact()
        {
            BrownFurIdentitySpec[] identities = BrownFurIdentityCatalog.All
                .ToArray();
            Assertions.Equal(BrownFurIdentityCatalog.IdentityCount,
                identities.Length, "Brown-Fur identity count changed.");
            Assertions.Equal(identities.Length, identities.Select(value =>
                value.Symbol).Distinct(StringComparer.Ordinal).Count(),
                "Brown-Fur symbols must be unique.");
            Assertions.Equal(identities.Length, identities.Select(value =>
                value.Guid).Distinct(StringComparer.Ordinal).Count(),
                "Brown-Fur GUIDs must be unique.");
            Assertions.True(identities.All(value => Regex.IsMatch(value.Guid,
                    "^[0-9a-f]{32}$")),
                "Every Brown-Fur GUID must be permanent lowercase hex.");
            Assertions.Equal(1, identities.Count(value => value.PlannedType ==
                "BlueprintArchetype"), "Archetype identity count changed.");
            Assertions.Equal(3, identities.Count(value => value.PlannedType ==
                "BlueprintFeature"), "Feature identity count changed.");
            Assertions.Equal(7, identities.Count(value => value.PlannedType ==
                "BlueprintAbility"), "Ability identity count changed.");
            Assertions.Equal(7, identities.Count(value => value.PlannedType ==
                "BlueprintBuff"), "Buff identity count changed.");
            Assertions.Equal(7, identities.Count(value => value.PlannedType ==
                "BlueprintActivatableAbility"),
                "Score and Share activatable identity count changed.");

            foreach (BrownFurAbilityScore score in new[] {
                BrownFurAbilityScore.Strength, BrownFurAbilityScore.Dexterity,
                BrownFurAbilityScore.Constitution,
                BrownFurAbilityScore.Intelligence, BrownFurAbilityScore.Wisdom,
                BrownFurAbilityScore.Charisma })
            {
                Assertions.True(identities.Any(value => value.Symbol ==
                        BrownFurIdentityCatalog.PowerfulAbility(score) &&
                        value.PlannedType == "BlueprintAbility") &&
                    identities.Any(value => value.Symbol ==
                        BrownFurIdentityCatalog.PowerfulBuff(score) &&
                        value.PlannedType == "BlueprintBuff") &&
                    identities.Any(value => value.Symbol ==
                        BrownFurIdentityCatalog.PowerfulActivatable(score) &&
                        value.PlannedType == "BlueprintActivatableAbility"),
                    "Powerful Change identity trio missing for " + score + ".");
            }
        }

        internal static void ManifestActiveEntriesMatchLedger()
        {
            JObject manifest = JObject.Parse(File.ReadAllText(Path.Combine(
                Environment.CurrentDirectory, "blueprints", "blueprints.json")));
            JObject[] rows = ((JArray)manifest["entries"]).Cast<JObject>()
                .Where(value => ((string)value["symbol"]).StartsWith(
                    "KMG.BrownFur.", StringComparison.Ordinal)).ToArray();
            Assertions.Equal(BrownFurIdentityCatalog.IdentityCount, rows.Length,
                "Manifest Brown-Fur active identity count changed.");
            foreach (BrownFurIdentitySpec identity in BrownFurIdentityCatalog.All)
            {
                JObject row = rows.Single(value =>
                    (string)value["symbol"] == identity.Symbol);
                Assertions.True((string)row["guid"] == identity.Guid &&
                    (string)row["plannedType"] == identity.PlannedType &&
                    (string)row["status"] == "active",
                    "Manifest active entry differs from the frozen ledger: " +
                    identity.Symbol);
            }
        }
    }
}
