using System;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Range policy for a shot that was armed and paid for before the price
    /// moved to the shot (an older save). It authorizes only the touch-AC
    /// delta beyond the first range increment. The attack penalty of the
    /// shot's range is FirearmRangeBandPolicy's. It decides no cost.
    /// </summary>
    internal sealed class DeadeyeService
    {
        /// <summary>How many range increments the flat price paid at arming covers.</summary>
        internal const int PaidIncrements = 2;

        internal DeadeyeDecision Evaluate(DeadeyeRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!request.IsArmed)
                return Reject(DeadeyeStatus.NotArmed, 0);
            if (!request.IsExactFirearm || request.MarkerCount != 1)
                return Reject(DeadeyeStatus.NotExactFirearm, 0);
            if (request.Definition == null ||
                !request.Definition.HasFixedRangeIncrement ||
                double.IsNaN(request.DistanceMeters) ||
                double.IsInfinity(request.DistanceMeters) ||
                request.DistanceMeters < 0d)
                return Reject(DeadeyeStatus.UnsupportedRange, 0);

            int increment;
            try
            {
                double tolerantDistance = Math.Max(0d, request.DistanceMeters -
                    FirearmArmorClassService.RangeBoundaryToleranceMeters);
                increment = FirearmRangeMath.CalculateIncrement(tolerantDistance,
                    EffectiveFirearmRangePolicy.IncrementFeet(request.Definition,
                        request.RangeIncrementBonusFeet) *
                        FirearmArmorClassService.MetersPerFoot);
            }
            catch (ArgumentOutOfRangeException)
            {
                return Reject(DeadeyeStatus.UnsupportedRange, 0);
            }
            catch (OverflowException)
            {
                return Reject(DeadeyeStatus.UnsupportedRange, 0);
            }

            if (increment <= 1)
                return Reject(DeadeyeStatus.WithinFirstIncrement, increment);
            return increment > PaidIncrements ? Reject(DeadeyeStatus.BeyondPaidReach, increment)
                : new DeadeyeDecision(DeadeyeStatus.Eligible, increment);
        }

        private static DeadeyeDecision Reject(DeadeyeStatus status, int increment)
        {
            return new DeadeyeDecision(status, increment);
        }
    }
}
