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
    /// The intent belongs to the full attack that begins while it is armed and ends with that command (completed,
    /// interrupted, denied or cancelled), whether or not it infused a reload (review F15); uses running out switches it off
    /// with one explanation. It and Infuse Next Reload exclude each other (review F16).
    /// </summary>
    internal static class InfuseFullAttackPolicy
    {
        internal static bool InfusesReload(bool armed, bool hasFastOrdnance, bool insideGenuineFullAttack,
            bool beforePlannedLaterAttack)
        {
            return armed && hasFastOrdnance && insideGenuineFullAttack && beforePlannedLaterAttack;
        }

        /// <summary>A backstop only: the two modes are exclusive (review F16), so both are never armed together; if they
        /// ever were, Infuse Next Reload's explicit one-use intent would apply to the very next load.</summary>
        internal static bool UsesFullAttackIntent(bool nextReloadArmed, bool fullAttackApplies)
        {
            return !nextReloadArmed && fullAttackApplies;
        }
    }

    internal enum InfusionMode
    {
        None = 0,
        NextReload = 1,
        FullAttack = 2,
    }

    /// <summary>Infuse Next Reload and Infuse Full Attack are exclusive (mission section 6; review F16): switching either on
    /// switches the other off.</summary>
    internal static class InfusionModePolicy
    {
        internal static InfusionMode OtherModeToSwitchOff(bool switchedOnNextReload, bool switchedOnFullAttack)
        {
            if (switchedOnNextReload && !switchedOnFullAttack) return InfusionMode.FullAttack;
            if (switchedOnFullAttack && !switchedOnNextReload) return InfusionMode.NextReload;
            return InfusionMode.None;
        }
    }
}
