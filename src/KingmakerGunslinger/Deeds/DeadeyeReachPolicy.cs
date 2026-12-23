using System;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// The one held firearm an armed shooter would fire, read from the live state before an attack starts. The caller
    /// has already resolved it to a single marked item in the hand that attacks.
    /// </summary>
    internal sealed class DeadeyeReachRequest
    {
        internal bool MayFire, IsCharge, IsRestricted, CanDischarge;
        internal FirearmDefinition Definition;
        internal FirearmCondition Condition;
    }

    /// <summary>
    /// Where an armed Deadeye shot may start (owner-selected Kingmaker adaptation, 2026-12-23): a direct shot with an
    /// early firearm may be made from up to two printed range increments away, measured between the units' edges like
    /// the native attack reach. The printed increment, the first-increment armor class rule and the flat arming cost
    /// (<see cref="DeadeyeCostPolicy"/>) are unchanged. All distances are meters between centers.
    /// </summary>
    internal static class DeadeyeReachPolicy
    {
        internal const int ArmedIncrements = 2;
        internal const int RangePenalty = -2;

        internal static bool Extends(DeadeyeReachRequest request)
        {
            return request != null && request.MayFire && !request.IsCharge && !request.IsRestricted &&
                request.CanDischarge && request.Definition != null && request.Definition.Era == FirearmEra.Early &&
                request.Definition.HasFixedRangeIncrement && request.Definition.RangeIncrementFeet > 0 &&
                (request.Condition == FirearmCondition.Normal || request.Condition == FirearmCondition.Broken);
        }

        /// <summary>The armed reach between the units' edges: two printed increments, whatever the roll's bonuses.</summary>
        internal static int ArmedFeet(FirearmDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            return checked(definition.RangeIncrementFeet * ArmedIncrements);
        }

        /// <summary>
        /// The native approach radius (both unit radii plus the weapon's native range) with the weapon's range replaced
        /// by the armed reach. A longer native reach stays.
        /// </summary>
        internal static float ApproachRadius(float nativeRadius, float nativeWeaponRange, float armedReach)
        {
            return Math.Max(nativeRadius, nativeRadius - nativeWeaponRange + armedReach);
        }

        /// <summary>Whether the target lies outside a native approach radius, so only an armed shot could be made.</summary>
        internal static bool Beyond(double distance, double nativeRadius)
        {
            return distance > nativeRadius + FirearmArmorClassService.RangeBoundaryToleranceMeters;
        }

        /// <summary>
        /// The attack-roll penalty of one resolved shot. Kingmaker applies no range penalty of its own. The shot takes
        /// it once, only when the armed reach made it possible (its own attack command, beyond the native radius) and it
        /// is beyond the effective first increment. A shot the native reach already allowed keeps its unpenalized roll.
        /// </summary>
        internal static int Penalty(bool madeByAttackCommand, bool beyondFirstIncrement, double distance, double nativeRadius)
        {
            return madeByAttackCommand && beyondFirstIncrement && Beyond(distance, nativeRadius) ? RangePenalty : 0;
        }
    }
}
