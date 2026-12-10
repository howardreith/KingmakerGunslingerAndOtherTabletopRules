using KingmakerGunslinger.Spells.MagicCircle;

namespace KingmakerGunslinger.DomainTests
{
    // The startup guard that switches our Magic Circle off beside another mod's ability named like one. A player's
    // installation lost every Magic Circle spell and scroll because another mod registered two encounter abilities
    // with the name. Those two identities are passed over; every other named ability keeps the released outcome.
    internal static class MagicCircleForeignContentTests
    {
        private const string BossSpell = "bb1260811998ec02b9d6003258c34896", Placeholder = "7946d5acca7ba466a2492a131a8bd96c";

        internal static void KnownEncounterAbilitiesArePassedOver()
        {
            Assertions.True(MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell, "KWR_VandianaMagicCircleSpell") &&
                MagicCircleForeignContent.IsKnownEncounterAbility(Placeholder, "KWR_A4Prepared_MagicCircleAgainstGood"),
                "The two identified encounter abilities are passed over.");
        }

        internal static void EveryOtherNamedAbilityStillCounts()
        {
            Assertions.True(!MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell, "KWR_A4Prepared_MagicCircleAgainstGood") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility(Placeholder, "KWR_VandianaMagicCircleSpell"),
                "An identity with the other entry's name is not passed over.");
            Assertions.True(!MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell, "Other_MagicCircleAgainstGood") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell, "kwr_vandianamagiccirclespell") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility("0b1260811998ec02b9d6003258c34896", "KWR_VandianaMagicCircleSpell") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell.ToUpperInvariant(), "KWR_VandianaMagicCircleSpell"),
                "A changed name or a different identity is not passed over.");
            Assertions.True(!MagicCircleForeignContent.IsKnownEncounterAbility(null, "KWR_VandianaMagicCircleSpell") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility(BossSpell, null) &&
                !MagicCircleForeignContent.IsKnownEncounterAbility(string.Empty, string.Empty),
                "Missing identities are not passed over.");
            // The guard counts an ability when it is named like a circle and not passed over: a player spell, a spell
            // granted directly by a feature and an ability on an encounter's private list all keep the released outcome.
            Assertions.True(MagicCircleForeignContent.NamedLikeCircle("AnyMod_MagicCircleAgainstEvil", "Magic Circle against Evil") &&
                !MagicCircleForeignContent.IsKnownEncounterAbility("5d1c0f3a9b7e4c26a84f1e6d2b90c7a3", "AnyMod_MagicCircleAgainstEvil"),
                "Any other named ability still withdraws Magic Circle.");
        }

        internal static void NameRuleIsUnchanged()
        {
            Assertions.True(MagicCircleForeignContent.NamedLikeCircle("KWR_A4Prepared_MagicCircleAgainstGood", "anything") &&
                MagicCircleForeignContent.NamedLikeCircle("KWR_VandianaMagicCircleSpell", "Magic Circle against Good") &&
                MagicCircleForeignContent.NamedLikeCircle("Other_Spell", "Magic Circle From Chaos") &&
                MagicCircleForeignContent.NamedLikeCircle(null, "magic_circle against evil"),
                "Blueprint or display names containing the circle's name are candidates.");
            Assertions.True(!MagicCircleForeignContent.NamedLikeCircle("KWR_VandianaMagicCircleSpell", "Warding Ring") &&
                !MagicCircleForeignContent.NamedLikeCircle("ProtectionFromEvil", "Protection from Evil") &&
                !MagicCircleForeignContent.NamedLikeCircle(null, null),
                "Other names are not candidates.");
        }
    }
}
