using System;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Evaluates one exact firearm and one current ammunition profile. The
    /// same immutable plan drives availability, command presentation, and the
    /// eventual inventory/state transaction.
    /// </summary>
    internal static class ReloadTestMusketRuntime
    {
        internal static ReloadTestMusketAvailability Evaluate(
            UnitDescriptor caster, BlueprintItemWeapon testMusket,
            BlueprintItem blackPowder, BlueprintItem leadBall)
        {
            if (caster == null) return Unavailable(
                ReloadPlayerFacingReasonPolicy.ForExactFirearmFailure(),
                "No concrete caster descriptor is available.");

            BasicAmmunitionBlueprintSet ammunition = BlueprintBootstrap
                .BasicAmmunition;
            PaperCartridgeModeBlueprintSet mode = BlueprintBootstrap
                .PaperCartridgeMode;
            if (testMusket == null || blackPowder == null || leadBall == null ||
                ammunition == null || ammunition.PaperCartridge == null ||
                mode == null) return Unavailable("Cannot reload now.",
                "Reload blueprint dependencies are not initialized.");

            ExactEquippedFirearmContext context;
            string rejection;
            if (!ExactEquippedFirearmResolver.TryResolve(caster, out context,
                    out rejection))
            {
                ExactEquippedFirearmContext primary, secondary;
                if (ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(caster, out primary, out secondary))
                    return EvaluateContext(caster, SelectDualReloadTarget(primary, secondary),
                        blackPowder, leadBall, true);
                return Unavailable(
                    ReloadPlayerFacingReasonPolicy.ForExactFirearmFailure(),
                    rejection);
            }
            return EvaluateContext(caster, context, blackPowder, leadBall);
        }

        /// <summary>
        /// With two held pistols (each holds one round), Reload Firearm loads the pistol DualReloadTargetPolicy names: an
        /// explicit order follows "Use Off-Hand Pistol" (off hand when on; otherwise the main-hand pistol first, then the
        /// off-hand pistol when only it needs a reload); a reload the game generates itself (AutomaticReloadScope) uses
        /// whichever pistol needs it. Its availability reason names the pistol and hand.
        /// </summary>
        internal static ExactEquippedFirearmContext SelectDualReloadTarget(
            ExactEquippedFirearmContext primary, ExactEquippedFirearmContext secondary)
        {
            bool prefersOff = primary != null && primary.Weapon != null && primary.Weapon.Wielder != null &&
                DualPistolSelection.PrefersOffHand(primary.Weapon.Wielder);
            bool primaryNeeds = NeedsRound(primary.Firearm) &&
                primary.EffectiveCondition != FirearmCondition.Wrecked;
            bool secondaryNeeds = NeedsRound(secondary.Firearm) &&
                secondary.EffectiveCondition != FirearmCondition.Wrecked;
            return DualReloadTargetPolicy.Choose(prefersOff, primaryNeeds, secondaryNeeds, AutomaticReloadScope.Active) ==
                DualReloadHand.Primary ? primary : secondary;
        }

        /// <summary>The player may fill every empty barrel. A reload the game generates itself waits until no round is left.</summary>
        internal static bool NeedsRound(FirearmItemStateSnapshot firearm)
        {
            FirearmState state = firearm.Repository.State;
            return firearm.Definition.HasTwoBarrels && !AutomaticReloadScope.Active
                ? state.LoadedRounds < firearm.Definition.Capacity : state.IsEmpty;
        }

        /// <summary>
        /// Evaluates loading the named held firearm. Two held pistols are never ambiguous here: the caller supplies
        /// the item from its attack or action context.
        /// </summary>
        internal static ReloadTestMusketAvailability EvaluateItem(
            UnitDescriptor caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall)
        {
            return EvaluateItem(caster, item, blackPowder, leadBall, false);
        }

        /// <param name="assumeEmpty">Evaluate the reload this firearm would need once its loaded rounds are fired
        /// (same condition, empty chamber): used to plan a full attack before any shot is made.</param>
        internal static ReloadTestMusketAvailability EvaluateItem(
            UnitDescriptor caster, ItemEntityWeapon item,
            BlueprintItem blackPowder, BlueprintItem leadBall, bool assumeEmpty)
        {
            if (caster == null) return Unavailable(
                ReloadPlayerFacingReasonPolicy.ForExactFirearmFailure(),
                "No concrete caster descriptor is available.");
            if (blackPowder == null || leadBall == null ||
                BlueprintBootstrap.BasicAmmunition == null ||
                BlueprintBootstrap.BasicAmmunition.PaperCartridge == null ||
                BlueprintBootstrap.PaperCartridgeMode == null)
                return Unavailable("Cannot reload now.",
                    "Reload blueprint dependencies are not initialized.");
            ExactEquippedFirearmContext context;
            string rejection;
            // The named firearm is evaluated only in a supported loadout: one marked firearm, or the early-pistol pair. Any
            // other two-firearm combination (two revolvers, a pistol and a musket) stays outside the dual path even for an
            // order bound to one of them.
            ExactEquippedFirearmContext single;
            string ambiguity;
            // One marked firearm is never the pair.
            bool pair = !ExactEquippedFirearmResolver.TryResolve(caster, out single, out ambiguity);
            if (pair && !ExactEquippedFirearmResolver.IsDualEarlyPistols(caster))
                return Unavailable(ReloadPlayerFacingReasonPolicy.ForExactFirearmFailure(), "unsupported-loadout: " + ambiguity);
            // The single firearm was read for this evaluation just now; the same item is not read twice.
            if (!pair && item != null && ReferenceEquals(single.Weapon, item)) context = single;
            else if (!ExactEquippedFirearmResolver.TryResolveItem(caster, item, out context, out rejection))
                return Unavailable(ReloadPlayerFacingReasonPolicy.ForExactFirearmFailure(), rejection);
            return EvaluateContext(caster, context, blackPowder, leadBall, pair, assumeEmpty);
        }

        private static ReloadTestMusketAvailability EvaluateContext(
            UnitDescriptor caster, ExactEquippedFirearmContext context,
            BlueprintItem blackPowder, BlueprintItem leadBall)
        {
            return EvaluateContext(caster, context, blackPowder, leadBall, false);
        }

        private static ReloadTestMusketAvailability EvaluateContext(
            UnitDescriptor caster, ExactEquippedFirearmContext context,
            BlueprintItem blackPowder, BlueprintItem leadBall, bool nameTarget)
        {
            return EvaluateContext(caster, context, blackPowder, leadBall, nameTarget, false);
        }

        private static ReloadTestMusketAvailability EvaluateContext(
            UnitDescriptor caster, ExactEquippedFirearmContext context,
            BlueprintItem blackPowder, BlueprintItem leadBall, bool nameTarget, bool assumeEmpty)
        {
            BasicAmmunitionBlueprintSet ammunition = BlueprintBootstrap
                .BasicAmmunition;
            PaperCartridgeModeBlueprintSet mode = BlueprintBootstrap
                .PaperCartridgeMode;
            ItemEntityWeapon weapon = context.Weapon;
            FirearmItemStateSnapshot firearm = context.Firearm;
            KingmakerReloadAmmunitionInventory inventoryAdapter;
            string inventoryReason;
            if (!TryResolveInventory(caster, blackPowder, leadBall,
                    ammunition.PaperCartridge, out inventoryAdapter,
                    out inventoryReason)) return new ReloadTestMusketAvailability(
                false, "Cannot reload now.", weapon, firearm, null, null,
                inventoryReason);

            ReloadAmmunitionInventorySnapshot inventory =
                ReloadAmmunitionInventorySnapshot.Capture(inventoryAdapter);
            FirearmState actualState = firearm.Repository.State;
            FirearmState state = assumeEmpty
                ? new FirearmState(actualState.SchemaVersion, 0, null, context.EffectiveCondition)
                : context.EffectiveCondition == FirearmCondition.Wrecked && !actualState.IsEmpty
                    ? new FirearmState(actualState.SchemaVersion, 0, null, FirearmCondition.Wrecked)
                    : actualState.WithCondition(context.EffectiveCondition);
            // The selected supply (Paper, Flare, Dragon's Breath or loose) for this future reload; a missing cartridge
            // never switches supply, and an ambiguous selection refuses rather than guessing.
            ReloadAmmunitionProfile profile = GunChemist.AlchemicalCartridgeRuntime.SelectedProfile(caster);
            if (profile == null) return new ReloadTestMusketAvailability(false,
                "Choose one cartridge supply.", weapon, firearm, inventory, null,
                "reload.supply-ambiguous: more than one cartridge supply selector is on");
            FirearmReloadPlan plan = FirearmReloadPlanner.Evaluate(caster,
                weapon, firearm.Definition, state, profile, inventory,
                FastMusketRuntime.IsAvailable(caster), RapidReloadRuntime
                    .HasMatchingChoice(caster, firearm.Definition.Kind),
                firearm.Definition.Reload.RoundsPerAction);
            if (!plan.IsAvailable) return Rejected(plan.Reason, weapon,
                firearm, inventory, plan);
            ReloadHandDecision hand = FirearmReloadHands.Evaluate(caster, context);
            if (hand == ReloadHandDecision.Blocked)
                return new ReloadTestMusketAvailability(false,
                    FirearmReloadHands.BlockedReason(caster), weapon, firearm,
                    inventory, plan, "reload.hand-blocked: " + FirearmReloadHands.BlockedReason(caster));
            string ready = nameTarget
                ? "Ready to reload " + firearm.ItemDisplayName +
                    (context.Hand == FirearmHand.Primary ? " (main hand)." : " (off hand).")
                : "Ready to reload.";
            return new ReloadTestMusketAvailability(true, ready,
                weapon, firearm, inventory, plan, plan.Reason).WithHand(hand, context.Hand, OtherHandItem(caster, context.Hand));
        }

        internal static FirearmReloadResult Execute(UnitDescriptor caster,
            BlueprintItemWeapon testMusket, BlueprintItem blackPowder,
            BlueprintItem leadBall)
        {
            ReloadTestMusketAvailability availability = Evaluate(caster,
                testMusket, blackPowder, leadBall);
            if (!availability.IsAvailable) throw new InvalidOperationException(
                availability.TechnicalReason);
            return Execute(caster, blackPowder, leadBall, availability, true, null, GunChemist.ReloadOccasion.Manual);
        }

        internal static FirearmReloadResult Execute(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            ReloadTestMusketAvailability availability)
        {
            return Execute(caster, blackPowder, leadBall, availability, true);
        }

        /// <param name="reloadProvokes">False only for a verified nonprovoking exception (Lightning Reload).</param>
        internal static FirearmReloadResult Execute(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            ReloadTestMusketAvailability availability, bool reloadProvokes,
            Firing.AttackReload demand = null, GunChemist.ReloadOccasion purpose = GunChemist.ReloadOccasion.Background)
        {
            Validate(caster, availability);
            ProvokeHandling(caster, availability, reloadProvokes, null);
            return Commit(caster, blackPowder, leadBall, availability, ReloadHandling.From(availability), demand, purpose);
        }

        /// <summary>
        /// The provoking handling of this reload: for supported early pistols, holstering the other pistol and loading
        /// each provoke (drawing it back does not). Other firearm families keep their existing behavior. Returns the
        /// ticket a caller can wait on before <see cref="Commit"/>.
        /// </summary>
        /// <summary>Whether this reload must first holster the other pistol (a provoking action of its own).</summary>
        internal static bool NeedsHolster(ReloadTestMusketAvailability availability)
        {
            return ProvokesHandling(availability) && availability.HandDecision == ReloadHandDecision.FreeHolsterAndDraw;
        }

        /// <summary>The holster step alone (resolved before the reload step is provoked).</summary>
        internal static FirearmHandlingTicket ProvokeHolster(UnitDescriptor caster, ReloadTestMusketAvailability availability)
        {
            Validate(caster, availability);
            var ticket = new FirearmHandlingTicket { Actor = caster.Unit };
            if (NeedsHolster(availability))
                FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Holster, ticket);
            return ticket;
        }

        /// <summary>The loading step alone (after any holster reaction resolved and the caster can still act).</summary>
        internal static FirearmHandlingTicket ProvokeReload(UnitDescriptor caster, ReloadTestMusketAvailability availability, bool reloadProvokes)
        {
            Validate(caster, availability);
            var ticket = new FirearmHandlingTicket { Actor = caster.Unit };
            if (ProvokesHandling(availability) && reloadProvokes)
                FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Reload, ticket);
            return ticket;
        }

        internal static FirearmHandlingTicket ProvokeHandling(UnitDescriptor caster,
            ReloadTestMusketAvailability availability, bool reloadProvokes, FirearmHandlingTicket ticket)
        {
            Validate(caster, availability);
            ticket = ticket ?? new FirearmHandlingTicket { Actor = caster.Unit };
            if (!ProvokesHandling(availability)) return ticket;
            if (availability.HandDecision == ReloadHandDecision.FreeHolsterAndDraw)
                FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Holster, ticket);
            if (reloadProvokes)
                FirearmHandlingProvocation.Provoke(caster.Unit, FirearmHandlingAction.Reload, ticket);
            return ticket;
        }

        /// <summary>Whether this reload's handling provokes at all (supported early pistols).</summary>
        internal static bool ProvokesHandling(ReloadTestMusketAvailability availability)
        {
            if (availability == null || availability.Firearm == null) return false;
            FirearmDefinition definition = availability.Firearm.Definition;
            return definition.IsEarlyPistol;
        }

        /// <summary>
        /// Whether the live equipment now needs a handling step the reload was not evaluated (and provoked) with: the
        /// loading hand was free, and now only Gun Twirling's holster could free it (another pistol was drawn into it).
        /// </summary>
        internal static bool HandlingAdded(ReloadTestMusketAvailability provoked, ReloadTestMusketAvailability live)
        {
            return provoked != null && live != null &&
                ReloadHandling.Changed(ReloadHandling.From(provoked), live.HandDecision, live.OtherHandItem);
        }

        /// <summary>The live hand decision and other-hand item for loading this exact held firearm (Blocked when not held).</summary>
        internal static ReloadHandDecision HandsNow(UnitDescriptor caster, ItemEntityWeapon item, out ItemEntity otherHandItem)
        {
            otherHandItem = null;
            ExactEquippedFirearmContext context;
            string reason;
            if (caster == null || item == null || !ExactEquippedFirearmResolver.TryResolveItem(caster, item, out context, out reason))
                return ReloadHandDecision.Blocked;
            otherHandItem = OtherHandItem(caster, context.Hand);
            return FirearmReloadHands.Evaluate(caster, context);
        }

        /// <summary>The exact item in the hand opposite the loading hand.</summary>
        internal static ItemEntity OtherHandItem(UnitDescriptor caster, FirearmHand loadingHand)
        {
            if (caster == null || caster.Body == null) return null;
            return loadingHand == FirearmHand.Primary ? caster.Body.SecondaryHand.MaybeItem : caster.Body.PrimaryHand.MaybeItem;
        }

        /// <summary>
        /// The hand decision the live equipment gives this reload now. Blocked when the item is no longer resolvable.
        /// </summary>
        internal static ReloadHandDecision LiveHand(UnitDescriptor caster, ReloadTestMusketAvailability availability)
        {
            ExactEquippedFirearmContext context;
            string reason;
            if (caster == null || availability == null || availability.Weapon == null ||
                !ExactEquippedFirearmResolver.TryResolveItem(caster, availability.Weapon, out context, out reason))
                return ReloadHandDecision.Blocked;
            return FirearmReloadHands.Evaluate(caster, context);
        }

        /// <summary>
        /// Commits the reload transaction for the exact item, without provoking. Every caller reaches it after any reactions
        /// it waited for, so the hands are checked here against the live equipment: if they are now blocked, or now need the
        /// holster this reload did not perform (a pistol drawn into the loading hand during the wait), nothing is loaded and
        /// nothing is spent (status HandlingNotPerformed).
        /// </summary>
        internal static FirearmReloadResult Commit(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            ReloadTestMusketAvailability availability)
        {
            return Commit(caster, blackPowder, leadBall, availability, ReloadHandling.From(availability));
        }

        /// <param name="performed">The handling performed before the reload waited for reactions (the holster's hand decision
        /// and the exact item it put away); a caller that commits a fresh evaluation passes the record from its provoked one.</param>
        internal static FirearmReloadResult Commit(UnitDescriptor caster,
            BlueprintItem blackPowder, BlueprintItem leadBall,
            ReloadTestMusketAvailability availability, ReloadHandling performed,
            Firing.AttackReload demand = null, GunChemist.ReloadOccasion purpose = GunChemist.ReloadOccasion.Background)
        {
            Validate(caster, availability);
            var inventory = new KingmakerReloadAmmunitionInventory(
                Game.Instance.Player.Inventory, blackPowder, leadBall,
                BlueprintBootstrap.BasicAmmunition.PaperCartridge, caster);
            var stateStore = new FirearmItemReloadStateStore(
                FirearmRuntimeState.Service, availability.Weapon);
            ReloadHandDecision live = LiveHand(caster, availability);
            ItemEntity liveOther = OtherHandItem(caster, availability.Hand);
            if (purpose == GunChemist.ReloadOccasion.Cancelled ||
                demand != null && !demand.Valid(caster.Unit, availability.Weapon) ||
                ReloadHandling.Changed(performed ?? ReloadHandling.From(availability), live, liveOther))
            {
                FirearmState unchanged = stateStore.Read();
                ReloadAmmunitionInventorySnapshot same = ReloadAmmunitionInventorySnapshot.Capture(inventory);
                ModContext modContext;
                if (ModContext.TryGet(out modContext))
                    modContext.Logger.Info("reload", "reload.handling-not-performed", "evaluatedHand=" +
                        (performed == null ? availability.HandDecision : performed.Decision) + ";liveHand=" + live +
                        ";otherHandItemChanged=" + (performed != null && !ReferenceEquals(performed.OtherHandItem, liveOther)) +
                        ";item=" + availability.Weapon.Blueprint.name +
                        ";The order or hands changed during the reload; it did not load and spent nothing.");
                return new FirearmReloadResult(FirearmReloadStatus.HandlingNotPerformed, unchanged, unchanged,
                    availability.Plan.Profile, same, same);
            }
            FirearmStateRules rules = FirearmStateRules.CreateForDefinition(
                availability.Firearm.Definition);
            GunChemist.GunChemistReloadPlan ordnance = GunChemist.GunChemistRuntime.PrepareReload(
                caster, availability.Weapon, stateStore.Read(),
                demand == null ? purpose : demand.Step.Occasion, demand);
            FirearmReloadResult result = null;
            try
            {
                result = new FirearmReloadTransactionService().TryReloadRounds(
                    stateStore, inventory, rules, availability.Plan.Profile,
                    availability.Plan.RoundsLoadable, Graveslinger.GhostbaneReload.Join(ordnance.Attachment,
                        caster, availability.Weapon, stateStore.Read(), availability.Plan.Profile, inventory));
                return result;
            }
            finally
            {
                GunChemist.GunChemistRuntime.AfterReload(ordnance, result);
            }
        }

        private static void Validate(UnitDescriptor caster, ReloadTestMusketAvailability availability)
        {
            if (caster == null || availability == null ||
                !availability.IsAvailable || availability.Plan == null ||
                availability.Weapon == null || availability.Firearm == null)
                throw new InvalidOperationException(
                    "Reload execution received no coherent available plan.");
        }

        private static bool TryResolveInventory(UnitDescriptor caster, BlueprintItem blackPowder,
            BlueprintItem leadBall, BlueprintItem paperCartridge,
            out KingmakerReloadAmmunitionInventory inventory,
            out string reason)
        {
            inventory = null;
            reason = null;
            Game game = Game.Instance;
            if (game == null || game.Player == null ||
                game.Player.Inventory == null)
            {
                reason = "The active campaign has no shared inventory.";
                return false;
            }
            inventory = new KingmakerReloadAmmunitionInventory(
                game.Player.Inventory, blackPowder, leadBall, paperCartridge, caster);
            return true;
        }

        private static ReloadTestMusketAvailability Unavailable(
            string playerReason, string technicalReason)
        {
            return new ReloadTestMusketAvailability(false, playerReason,
                null, null, null, null, technicalReason);
        }

        private static ReloadTestMusketAvailability Rejected(
            string technicalReason, ItemEntityWeapon weapon,
            FirearmItemStateSnapshot firearm,
            ReloadAmmunitionInventorySnapshot inventory,
            FirearmReloadPlan plan)
        {
            return new ReloadTestMusketAvailability(false,
                ReloadPlayerFacingReasonPolicy.ForPlan(plan), weapon, firearm,
                inventory, plan, technicalReason);
        }
    }
}
