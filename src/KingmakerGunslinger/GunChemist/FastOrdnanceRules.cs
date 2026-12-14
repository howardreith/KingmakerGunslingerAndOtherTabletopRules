namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Fast Ordnance (mission section 6, level 8): repeated live discharges within one genuine full attack only. The
    /// first live discharge of a full attack opens a chain bound to that exact command, and only when the wielder's round
    /// allowance was still unused: a prior unrelated infused shot in the same round cannot start one. Later live
    /// discharges of the same command against the same target continue it. The chain closes with the command (end,
    /// interruption, denial or cancellation) and on target loss or a change of attack mode. It grants no extra attack,
    /// reload discount, free hand or second standard action, and each infused reload still costs one use.
    /// </summary>
    internal static class FastOrdnanceRules
    {
        internal const int MinimumAlchemistLevel = 8;

        internal static bool OpensChain(bool hasFastOrdnance, bool genuineFullAttack, bool chainAlreadyOpen,
            bool allowanceUsedBeforeShot)
        {
            return hasFastOrdnance && genuineFullAttack && !chainAlreadyOpen && !allowanceUsedBeforeShot;
        }

        /// <summary>Whether a live discharge the round allowance would withhold may proceed inside an open chain.</summary>
        internal static bool ContinuesChain(bool hasFastOrdnance, bool genuineFullAttack, bool chainOpenForThisCommand,
            bool sameTarget, bool commandStillRunning)
        {
            return hasFastOrdnance && genuineFullAttack && chainOpenForThisCommand && sameTarget && commandStillRunning;
        }
    }

    /// <summary>
    /// Infuse Full Attack: armed for one full attack. It infuses a reload the full attack itself requires (the free
    /// reload made before a planned later iterative attack of the same command), one use each. An already infused first
    /// shot is accepted without a further charge, an ordinary preloaded first round stays ordinary, and a reload outside
    /// a genuine full attack (or a speculative trailing one, which the full attack never makes) is never infused by it.
    /// The arm ends with that full attack; uses running out switches it off with one explanation.
    /// </summary>
    internal static class InfuseFullAttackPolicy
    {
        internal static bool InfusesReload(bool armed, bool hasFastOrdnance, bool insideGenuineFullAttack,
            bool beforePlannedLaterAttack)
        {
            return armed && hasFastOrdnance && insideGenuineFullAttack && beforePlannedLaterAttack;
        }

        /// <summary>Infuse Next Reload takes precedence: it is the explicit one-use intent for the very next load.</summary>
        internal static bool UsesFullAttackIntent(bool nextReloadArmed, bool fullAttackApplies)
        {
            return !nextReloadArmed && fullAttackApplies;
        }
    }
}
