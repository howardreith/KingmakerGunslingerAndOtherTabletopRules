using System;
using System.Collections.Generic;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Rules
{
    /// <summary>One direct shot's place in its firearm's range: the band, its attack penalty and the distances it was measured from.</summary>
    internal sealed class FirearmRangeBand
    {
        internal FirearmRangeBand(int number, double incrementFeet, double centerMeters, double edgeMeters)
        {
            Number = number;
            IncrementFeet = incrementFeet;
            CenterMeters = centerMeters;
            EdgeMeters = edgeMeters;
        }

        /// <summary>1 for the first range increment. Above <see cref="FirearmRangeBandPolicy.MaximumIncrements"/> the target is out of range.</summary>
        internal int Number { get; private set; }
        internal double IncrementFeet { get; private set; }
        internal double CenterMeters { get; private set; }
        internal double EdgeMeters { get; private set; }
        internal double EdgeFeet { get { return EdgeMeters / FirearmArmorClassService.MetersPerFoot; } }
        internal bool InRange { get { return Number <= FirearmRangeBandPolicy.MaximumIncrements; } }
        internal int AttackPenalty { get { return FirearmRangeBandPolicy.PenaltyPerIncrement * (Number - 1); } }
        internal double MaximumFeet { get { return IncrementFeet * FirearmRangeBandPolicy.MaximumIncrements; } }
    }

    /// <summary>
    /// The range of a direct shot with an early firearm: five range increments, measured between the two units' edges, with -2 on
    /// the attack roll for each increment after the first. Start reach, attack roll, armor class, Deadeye and the combat log all use
    /// this one measurement. The increment is the one of this exact shot, with its own bonuses such as Steady Aim's.
    /// A boundary belongs to the nearer increment. The tolerance, 0.0001 m, only absorbs rounding: it is a thirtieth of 0.01 ft.
    /// </summary>
    internal static class FirearmRangeBandPolicy
    {
        internal const int MaximumIncrements = 5;
        internal const int PenaltyPerIncrement = -2;

        /// <summary>Advanced firearms and weapons with a range of their own keep the game's range.</summary>
        internal static bool Applies(FirearmDefinition definition)
        {
            return definition != null && definition.Era == FirearmEra.Early && definition.HasFixedRangeIncrement &&
                definition.RangeIncrementFeet > 0;
        }

        /// <summary>The gap between two units: their center distance less each radius once.</summary>
        internal static double EdgeMeters(double centerMeters, double firstRadius, double secondRadius)
        {
            return Math.Max(0d, centerMeters - firstRadius - secondRadius);
        }

        /// <summary>The farthest gap a shot of this firearm can cross.</summary>
        internal static double ReachMeters(FirearmDefinition definition, int bonusFeet)
        {
            return EffectiveFirearmRangePolicy.IncrementFeet(definition, bonusFeet) * MaximumIncrements * FirearmArmorClassService.MetersPerFoot;
        }

        internal static FirearmRangeBand Measure(FirearmDefinition definition, int bonusFeet, double centerMeters, double firstRadius, double secondRadius)
        {
            double edge = EdgeMeters(centerMeters, firstRadius, secondRadius);
            double increment = EffectiveFirearmRangePolicy.IncrementFeet(definition, bonusFeet);
            return new FirearmRangeBand(Number(edge, increment), increment, centerMeters, edge);
        }

        internal static int Number(double edgeMeters, double incrementFeet)
        {
            return FirearmRangeMath.CalculateIncrement(Math.Max(0d, edgeMeters - FirearmArmorClassService.RangeBoundaryToleranceMeters),
                incrementFeet * FirearmArmorClassService.MetersPerFoot);
        }

        /// <summary>The game's approach radius (both unit radii plus the weapon's own range) with that range replaced by this shot's reach.</summary>
        internal static float ApproachRadius(float nativeRadius, float nativeWeaponRange, float reach)
        {
            return nativeRadius - nativeWeaponRange + reach;
        }

        /// <summary>
        /// The attacks of a full attack that can be made at this distance, by position. An attack that falls short with its own weapon
        /// is left out, so it can't end the order for the ones that reach. When the first attack falls short itself, the order is
        /// unchanged: the unit has to move first, and everything is measured again when the attack starts.
        /// </summary>
        internal static List<int> Reaching(IList<double> reachMeters, double edgeMeters)
        {
            var kept = new List<int>();
            for (int index = 0; index < reachMeters.Count; index++)
                if (Reaches(reachMeters[index], edgeMeters)) kept.Add(index);
            if (kept.Count != 0 && kept[0] == 0) return kept;
            kept.Clear();
            for (int index = 0; index < reachMeters.Count; index++) kept.Add(index);
            return kept;
        }

        internal static bool Reaches(double reachMeters, double edgeMeters)
        {
            return edgeMeters <= reachMeters + FirearmArmorClassService.RangeBoundaryToleranceMeters;
        }
    }
}
