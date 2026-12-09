using System;

namespace KingmakerGunslinger.Grit
{
    /// <summary>
    /// Pure eligibility policy shared by confirmed-critical and killing-blow
    /// runtime adapters. Each native event is evaluated separately so one shot
    /// that satisfies both clauses may restore once for each distinct clause.
    /// </summary>
    internal sealed class GritRecoveryService
    {
        internal GritRecoveryDecision Evaluate(GritRecoveryRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            GritRecoveryStatus status;
            if (!request.QualifyingOutcome)
                status = GritRecoveryStatus.NotQualifyingOutcome;
            else if (!request.IsExactFirearm)
                status = GritRecoveryStatus.NotExactFirearm;
            else if (!request.IsInCombat)
                status = GritRecoveryStatus.NotInCombat;
            else if (!request.IsCreature)
                status = GritRecoveryStatus.InvalidTarget;
            else if (request.IsHelplessOrUnaware)
                status = GritRecoveryStatus.HelplessOrUnawareTarget;
            else if (request.TargetHitDice * 2 < request.CharacterLevel)
                status = GritRecoveryStatus.InsignificantTarget;
            else
                status = GritRecoveryStatus.Eligible;

            return new GritRecoveryDecision(request.EventKind, status);
        }
    }
}

namespace KingmakerGunslinger.Grit
{
    /// <summary>Pure killing-blow boundary for one shot (Pistolero playtest repairs, Sprint 2).</summary>
    internal static class GritRecoveryPolicy
    {
        /// <summary>
        /// The shot took its target from above 0 hit points to 0 or below, whichever of its packets (the weapon damage,
        /// an Up Close and Deadly precision hit or graze) crossed. A target already at 0 or below before the shot never
        /// counts, so a later packet on a downed creature awards nothing.
        /// </summary>
        internal static bool ShotCrossedToZero(int hitPointsBeforeShot, int hitPointsAfterShot)
        {
            return hitPointsBeforeShot > 0 && hitPointsAfterShot <= 0;
        }
    }
}
