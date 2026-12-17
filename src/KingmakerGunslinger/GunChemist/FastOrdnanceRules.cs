namespace KingmakerGunslinger.GunChemist
{
    // A target boundary invalidates a specific step. The executing command can
    // acquire a new legal step without losing its earned full attack.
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

        // Diagnostic classification only. A stale ticket for A never authorizes B.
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

        /// <summary>Whether a live discharge the round allowance would withhold may proceed inside an open chain.</summary>
        internal static bool ContinuesChain(bool hasFastOrdnance, bool genuineFullAttack, bool chainOpenForThisCommand,
            bool currentTarget, bool commandStillRunning)
        {
            return hasFastOrdnance && genuineFullAttack && chainOpenForThisCommand && currentTarget && commandStillRunning;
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
        private bool fromSlot;

        internal void FromSlot(object command, object actor, object spell)
        {
            if (!Automatic && !claimed && !Ended && !Terminal && ReferenceEquals(Command, command) &&
                ReferenceEquals(Actor, actor) && ReferenceEquals(Spell, spell)) fromSlot = true;
        }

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
                : player || fromSlot ? ReloadOccasion.Manual : ReloadOccasion.Background;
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

    // Purchase is a property of a committed load. The right to discharge it
    // belongs to its wielder and is evaluated independently at each shot.
    internal static class InfuseFullAttackPolicy
    {
        internal static bool ShouldBuy(InfusionMode mode, ReloadOccasion occasion, bool fast,
            bool currentStep, bool purchased)
        {
            switch (occasion)
            {
                case ReloadOccasion.Manual:
                case ReloadOccasion.AutoUse:
                case ReloadOccasion.Opening:
                    break;
                case ReloadOccasion.Inline:
                    if (!currentStep) return false;
                    break;
                default:
                    return false;
            }
            return mode == InfusionMode.FullAttack ? fast :
                mode == InfusionMode.NextReload && !purchased;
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
