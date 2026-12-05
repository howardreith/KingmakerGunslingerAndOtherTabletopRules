using System;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>How a unit seen during a Tabletop S5 review phase relates to the fixture.</summary>
    internal enum TabletopS5SummonOwnership
    {
        /// <summary>Present before the phase, or not a summon this mod publishes.</summary>
        Unrelated,
        /// <summary>Registered by the fixture's own successful cast and summoned by the fixture's caster.</summary>
        Owned,
        /// <summary>Not registered, but summoned by the fixture's caster during the phase (a cast that produced its unit and then failed).</summary>
        Attributable,
        /// <summary>Summoned during the phase by another, known summoner: never touched.</summary>
        Foreign,
        /// <summary>A mod summon created during the phase whose summoner cannot be established: recorded, fails the check, never deleted.</summary>
        Ambiguous,
    }

    /// <summary>
    /// Ownership of summons in the Tabletop follow-up Sprint 5 review phases. A
    /// phase retires only what it owns or can attribute to its own caster; an
    /// independent actor's summon of the same blueprint is preserved, and a unit
    /// whose summoner is unknown is left alone and fails restoration. Plain
    /// logic, so the domain tests compile it.
    /// </summary>
    internal static class TabletopS5SummonOwnershipPolicy
    {
        internal const string SummonPrefix = "KMG_Summoning_Unit_";

        internal static TabletopS5SummonOwnership Classify(bool presentAtIntake, bool registeredByFixture, string blueprintName,
            bool summonerKnown, bool summonerIsFixtureCaster)
        {
            bool modSummon = blueprintName != null && blueprintName.StartsWith(SummonPrefix, StringComparison.Ordinal);
            if (!registeredByFixture && (presentAtIntake || !modSummon)) return TabletopS5SummonOwnership.Unrelated;
            // Registration alone never proves ownership: the native summoner record decides.
            if (!summonerKnown) return TabletopS5SummonOwnership.Ambiguous;
            if (!summonerIsFixtureCaster) return TabletopS5SummonOwnership.Foreign;
            return registeredByFixture ? TabletopS5SummonOwnership.Owned : TabletopS5SummonOwnership.Attributable;
        }

        /// <summary>Whether the phase disposes the unit: only its own and those attributable to its caster.</summary>
        internal static bool Retires(TabletopS5SummonOwnership ownership)
        {
            return ownership == TabletopS5SummonOwnership.Owned || ownership == TabletopS5SummonOwnership.Attributable;
        }

        /// <summary>Restoration holds only when nothing it should retire survives and nothing was ambiguous.</summary>
        internal static bool RestorationHolds(int retiredSurvivors, int ambiguous)
        {
            return retiredSurvivors == 0 && ambiguous == 0;
        }
    }
}
