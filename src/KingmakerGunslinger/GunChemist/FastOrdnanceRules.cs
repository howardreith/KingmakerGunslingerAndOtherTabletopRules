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

    internal enum ReloadSignal { Wait, Cancel, Resume, Ignore }

    // One per command-owned ability, never keyed by the slot or by the target.
    // The end and transaction notifications can arrive in either order.
    internal sealed class ReloadCast
    {
        internal readonly object Command, Actor, Item, Spell;
        // Only the origin belongs to the command. The infusion and its modifiers are live preferences.
        internal readonly bool Automatic;
        internal object Context { get; private set; }
        internal bool Ended { get; private set; }
        internal bool Committed { get; private set; }
        internal bool Terminal { get; private set; }
        private bool claimed;
        internal ReloadOccasion Classification { get; private set; } = ReloadOccasion.Cancelled;

        internal ReloadCast(object command, object actor, object item, object spell, bool automatic = false)
        {
            Command = command;
            Actor = actor;
            Item = item;
            Spell = spell;
            Automatic = automatic;
        }

        internal bool Matches(object command, object actual, object supplied, object actor, object spell)
        {
            return supplied != null && command != null && actor != null && spell != null &&
                ReferenceEquals(Command, command) && ReferenceEquals(actual, supplied) &&
                (Context == null || ReferenceEquals(Context, supplied)) &&
                ReferenceEquals(Actor, actor) && ReferenceEquals(Spell, spell);
        }

        // An AI use of the selected reload can have a submission receipt for
        // suppression checks without ever accepting a player attack order.
        // A command created while no plan was available has a private cast
        // but no quoted item. A slot or an inline evaluation has no cast.
        internal static bool MissingQuote(ReloadCast cast, object quotedItem)
        {
            return cast != null && (cast.Item == null || !ReferenceEquals(cast.Item, quotedItem));
        }

        internal static bool OpeningWithdrawn(object pendingActor, object executor, bool stillSelected, bool lostTarget)
        {
            return pendingActor != null && (!ReferenceEquals(pendingActor, executor) || !stillSelected || lostTarget);
        }

        internal static bool BackgroundAllowed(bool ownsOrder, bool selected, bool sameBinding, bool current)
        {
            return !ownsOrder && selected && sameBinding && current;
        }

        // The caller checks any submitted binding before this point. An available slot alone
        // never shows that the game issued the cast through automatic reload.
        internal ReloadOccasion AutoUseStatus(bool selected, bool playerFaction, bool hasBinding, bool aiCommand)
        {
            if (!playerFaction || !(hasBinding || Automatic || aiCommand)) return ReloadOccasion.Background;
            return selected ? ReloadOccasion.AutoUse : ReloadOccasion.Cancelled;
        }

        // A handling step can provoke before the item transaction starts. Inspect
        // the same authority each time without pinning context or spending a claim.
        internal bool CanDeliver(object command, object actual, object supplied, object actor,
            object item, object spell, bool? opening)
        {
            return !Terminal && !claimed && opening != false && item != null && ReferenceEquals(Item, item) &&
                Matches(command, actual, supplied, actor, spell);
        }

        internal ReloadOccasion Claim(object command, object actual, object supplied, object actor, object item,
            object spell, bool player, bool? opening, bool selectedAutoUse = false)
        {
            if (!CanDeliver(command, actual, supplied, actor, item, spell, opening))
                return ReloadOccasion.Cancelled;
            Context = supplied;
            claimed = true;
            Classification = opening == true ? ReloadOccasion.Opening
                : selectedAutoUse ? ReloadOccasion.AutoUse
                : player ? ReloadOccasion.Manual : ReloadOccasion.Background;
            return Classification;
        }

        internal ReloadSignal End(object context, bool success)
        {
            if (Terminal || Ended) return ReloadSignal.Ignore;
            if (!success || context == null || (Context != null && !ReferenceEquals(Context, context)))
                return Finish(false);
            Context = context;
            Ended = true;
            return Committed ? Finish(true) : ReloadSignal.Wait;
        }

        internal ReloadSignal Delivered(object context, object item, bool success)
        {
            if (Terminal || Committed || context == null ||
                Context != null && !ReferenceEquals(Context, context)) return ReloadSignal.Ignore;
            if (!success || !claimed || Classification == ReloadOccasion.Cancelled || !ReferenceEquals(Item, item)) return Finish(false);
            Committed = true;
            return Ended ? Finish(true) : ReloadSignal.Wait;
        }

        private ReloadSignal Finish(bool resume)
        {
            Terminal = true;
            return resume ? ReloadSignal.Resume : ReloadSignal.Cancel;
        }
    }

    internal enum ReloadOccasion { Manual, Opening, Inline, Background, Cancelled, AutoUse }

    // A selected standalone auto-reload prepares the next round just like a manual one.
    // An opening or inline step must be usable now. Only the original sequence can repeat.
    internal static class InfuseFullAttackPolicy
    {
        internal static bool ShouldBuy(InfusionMode mode, ReloadOccasion occasion, bool fast,
            bool originalSequence, bool allowanceSpent, bool canRepeat)
        {
            if (mode == InfusionMode.None || occasion == ReloadOccasion.Background) return false;
            if (mode == InfusionMode.FullAttack && !fast) return false;
            if (occasion == ReloadOccasion.Manual || occasion == ReloadOccasion.AutoUse) return true;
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
