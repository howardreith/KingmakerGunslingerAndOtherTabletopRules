using KingmakerGunslinger.RuntimeTesting;

namespace KingmakerGunslinger.DomainTests
{
    internal static class TabletopS5SummonOwnershipTests
    {
        private const string Viper = "KMG_Summoning_Unit_Viper";

        internal static void MixedOwnersAreSeparated()
        {
            // The fixture's own registered summon.
            Assertions.Equal(TabletopS5SummonOwnership.Owned,
                TabletopS5SummonOwnershipPolicy.Classify(false, true, Viper, true, true), "A registered summon is the fixture's own.");
            // The fixture caster's cast produced a unit and then failed before registering it.
            Assertions.Equal(TabletopS5SummonOwnership.Attributable,
                TabletopS5SummonOwnershipPolicy.Classify(false, false, Viper, true, true), "An unregistered summon of the fixture's caster is attributable.");
            // An independent actor summoned the same blueprint during the phase.
            Assertions.Equal(TabletopS5SummonOwnership.Foreign,
                TabletopS5SummonOwnershipPolicy.Classify(false, false, Viper, true, false), "Another summoner's same-blueprint unit is foreign.");
            // A mod summon with no summoner record.
            Assertions.Equal(TabletopS5SummonOwnership.Ambiguous,
                TabletopS5SummonOwnershipPolicy.Classify(false, false, Viper, false, false), "A mod summon whose summoner is unknown is ambiguous.");
            // Registration never overrides the native summoner record.
            Assertions.Equal(TabletopS5SummonOwnership.Foreign,
                TabletopS5SummonOwnershipPolicy.Classify(false, true, Viper, true, false), "A registered unit another actor summoned stays foreign.");
            Assertions.Equal(TabletopS5SummonOwnership.Ambiguous,
                TabletopS5SummonOwnershipPolicy.Classify(false, true, Viper, false, false), "A registered unit with no summoner record is ambiguous.");
            // Present at intake, or not a mod summon.
            Assertions.Equal(TabletopS5SummonOwnership.Unrelated,
                TabletopS5SummonOwnershipPolicy.Classify(true, false, Viper, true, true), "A unit present at intake is not the phase's.");
            Assertions.Equal(TabletopS5SummonOwnership.Unrelated,
                TabletopS5SummonOwnershipPolicy.Classify(false, false, "Bandit_Hostile", false, false), "A non-summon is not the phase's.");
            Assertions.Equal(TabletopS5SummonOwnership.Unrelated,
                TabletopS5SummonOwnershipPolicy.Classify(false, false, null, false, false), "A unit without a blueprint is not the phase's.");
        }

        internal static void OnlyOwnAndAttributableAreRetired()
        {
            Assertions.True(TabletopS5SummonOwnershipPolicy.Retires(TabletopS5SummonOwnership.Owned) &&
                TabletopS5SummonOwnershipPolicy.Retires(TabletopS5SummonOwnership.Attributable), "Own and attributable summons are retired.");
            Assertions.False(TabletopS5SummonOwnershipPolicy.Retires(TabletopS5SummonOwnership.Foreign), "A foreign summon is never retired.");
            Assertions.False(TabletopS5SummonOwnershipPolicy.Retires(TabletopS5SummonOwnership.Ambiguous), "An ambiguous summon is never deleted.");
            Assertions.False(TabletopS5SummonOwnershipPolicy.Retires(TabletopS5SummonOwnership.Unrelated), "An unrelated unit is never retired.");
            Assertions.True(TabletopS5SummonOwnershipPolicy.RestorationHolds(0, 0), "Restoration holds with nothing left and nothing ambiguous.");
            Assertions.False(TabletopS5SummonOwnershipPolicy.RestorationHolds(1, 0), "A surviving retired summon fails restoration.");
            Assertions.False(TabletopS5SummonOwnershipPolicy.RestorationHolds(0, 1), "Any ambiguous summon fails restoration.");
        }
    }
}
