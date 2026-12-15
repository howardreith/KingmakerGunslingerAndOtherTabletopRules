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
    /// <summary>Why a full attack's sequence against its original target ended (review F18).</summary>
    internal enum SequenceBoundary
    {
        None,
        TargetReplaced,
        TargetGone,
        TargetDead,
        TargetUnconscious,
        TargetOutOfReach
    }

    internal static class FastOrdnanceRules
    {
        internal const int MinimumAlchemistLevel = 8;

        internal static bool LostConsciousness(bool unconsciousAtStart, bool unconsciousNow)
        {
            return unconsciousNow && !unconsciousAtStart;
        }

        internal static bool OpensChain(bool hasFastOrdnance, bool genuineFullAttack, bool chainAlreadyOpen,
            bool allowanceUsedBeforeShot)
        {
            return hasFastOrdnance && genuineFullAttack && !chainAlreadyOpen && !allowanceUsedBeforeShot;
        }

        /// <summary>
        /// Review F18: where a full attack's sequence against its original target ends. The native command can keep running
        /// after it (retargeting a dead or lost target and reloading inline for the new one), but the automatic infusion and
        /// the chain belong to the original target: the first boundary found ends them before another reload is paid.
        /// </summary>
        internal static SequenceBoundary BoundaryOf(bool targetReplaced, bool targetPresent, bool targetDead,
            bool targetNewlyUnconscious, bool targetInReach)
        {
            if (targetReplaced) return SequenceBoundary.TargetReplaced;
            if (!targetPresent) return SequenceBoundary.TargetGone;
            if (targetDead) return SequenceBoundary.TargetDead;
            if (targetNewlyUnconscious) return SequenceBoundary.TargetUnconscious;
            if (!targetInReach) return SequenceBoundary.TargetOutOfReach;
            return SequenceBoundary.None;
        }

        /// <summary>An automatic purchase needs a usable live shot in this exact sequence. A paid preload
        /// still goes through the normal discharge decision. Manual preparation is independent.</summary>
        internal static bool CanInfuseHere(bool activeOriginalTarget, bool allowanceUsed, bool mayRepeat)
        {
            return activeOriginalTarget && (!allowanceUsed || mayRepeat);
        }

        /// <summary>Whether a live discharge the round allowance would withhold may proceed inside an open chain.</summary>
        internal static bool ContinuesChain(bool hasFastOrdnance, bool genuineFullAttack, bool chainOpenForThisCommand,
            bool sameTarget, bool commandStillRunning)
        {
            return hasFastOrdnance && genuineFullAttack && chainOpenForThisCommand && sameTarget && commandStillRunning;
        }
    }

    // Execution may follow command retirement. The execution context is unique
    // to this cast even when the caster reuses an auto-use AbilityData object.
    internal sealed class RetiredReloads
    {
        private sealed class Cast
        {
            internal object Actor, Item, Spell;
            internal bool Player;
            internal System.Func<bool> Opening;
        }

        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Cast> casts =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, Cast>();

        internal void Record(object context, object actor, object item, object spell, bool player,
            System.Func<bool> opening)
        {
            if (context == null || actor == null || item == null || spell == null || (!player && opening == null)) return;
            casts.GetValue(context, _ => new Cast { Actor = actor, Item = item, Spell = spell,
                Player = player, Opening = opening });
        }

        internal ReloadOccasion Take(object context, object actor, object item, object spell)
        {
            Cast cast;
            if (context == null || !casts.TryGetValue(context, out cast)) return ReloadOccasion.Background;
            if (!casts.Remove(context) || !ReferenceEquals(actor, cast.Actor) ||
                !ReferenceEquals(item, cast.Item) || !ReferenceEquals(spell, cast.Spell)) return ReloadOccasion.Cancelled;
            if (cast.Opening != null) return cast.Opening() ? ReloadOccasion.Opening : ReloadOccasion.Cancelled;
            return cast.Player ? ReloadOccasion.Manual : ReloadOccasion.Background;
        }
    }

    internal enum ReloadOccasion { Manual, Opening, Inline, Background, Cancelled }

    // Only a command that began with the enhanced preference can buy an inline
    // infusion. A paid round's use of the chain is independent of this decision.
    internal static class InfuseFullAttackPolicy
    {
        internal static bool ShouldBuy(InfusionMode mode, ReloadOccasion occasion, bool fast,
            bool originalSequence, bool allowanceSpent, bool canRepeat)
        {
            if (mode == InfusionMode.None || occasion == ReloadOccasion.Background) return false;
            if (mode == InfusionMode.FullAttack && !fast) return false;
            if (occasion == ReloadOccasion.Manual) return true;
            if (occasion == ReloadOccasion.Opening) return !allowanceSpent;
            return mode == InfusionMode.FullAttack && occasion == ReloadOccasion.Inline &&
                FastOrdnanceRules.CanInfuseHere(originalSequence, allowanceSpent, canRepeat);
        }
    }

    internal enum InfusionMode
    {
        None = 0,
        NextReload = 1,
        FullAttack = 2,
    }

    /// <summary>Infuse Reloads and Infuse Full Attack are exclusive (mission section 6; review F16): switching either on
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
