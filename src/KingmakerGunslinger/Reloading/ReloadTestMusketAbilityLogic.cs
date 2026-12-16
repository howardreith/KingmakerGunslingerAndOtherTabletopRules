using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Reload delivery consumes the exact immutable plan selected at command
    /// creation. A changed paper-cartridge toggle invalidates the queued command
    /// instead of allowing mismatched action economy and ammunition.
    /// </summary>
    [Serializable]
    public sealed class ReloadTestMusketAbilityLogic : AbilityCustomLogic,
        IAbilityAvailabilityProvider
    {
        [SerializeField] private BlueprintItemWeapon m_TestMusket;
        [SerializeField] private BlueprintItem m_BlackPowder;
        [SerializeField] private BlueprintItem m_LeadBall;
        [SerializeField] private EffectiveReloadAction m_Action;
        [SerializeField] private bool m_DynamicAction;

        internal static ReloadTestMusketAbilityLogic Create(
            BlueprintItemWeapon testMusket, BlueprintItem blackPowder,
            BlueprintItem leadBall, EffectiveReloadAction action)
        {
            if (testMusket == null) throw new ArgumentNullException("testMusket");
            if (blackPowder == null) throw new ArgumentNullException("blackPowder");
            if (leadBall == null) throw new ArgumentNullException("leadBall");
            ReloadTestMusketAbilityLogic component = ScriptableObject
                .CreateInstance<ReloadTestMusketAbilityLogic>();
            component.m_TestMusket = testMusket;
            component.m_BlackPowder = blackPowder;
            component.m_LeadBall = leadBall;
            component.m_Action = action;
            component.ValidateConfiguration();
            return component;
        }

        internal static ReloadTestMusketAbilityLogic CreateDynamic(
            BlueprintItemWeapon testMusket, BlueprintItem blackPowder,
            BlueprintItem leadBall)
        {
            ReloadTestMusketAbilityLogic component = Create(testMusket,
                blackPowder, leadBall, EffectiveReloadAction.Standard);
            component.m_DynamicAction = true;
            return component;
        }

        public bool IsAvailableFor(AbilityData ability)
        {
            try
            {
                ValidateConfiguration();
                if (ability == null)
                {
                    ReloadPlayerFacingReasonPolicy.Remember("Cannot reload now.");
                    return false;
                }
                // A queued command evaluates the pistol it was ordered for; the action bar's own slot (no binding)
                // evaluates the current selection.
                Kingmaker.Items.ItemEntityWeapon bound = ReloadQueuedPlanBinding.BoundItem(ability);
                ReloadTestMusketAvailability result = bound != null
                    ? ReloadTestMusketRuntime.EvaluateItem(ability.Caster, bound, m_BlackPowder, m_LeadBall)
                    : ReloadTestMusketRuntime.Evaluate(ability.Caster,
                        m_TestMusket, m_BlackPowder, m_LeadBall);
                if (bound != null && !Actions.DualPistolActionBinding.Holds(ability.Caster, bound))
                {
                    ReloadPlayerFacingReasonPolicy.Remember(ReloadPlayerFacingReasonPolicy.ForQueuedPlanChange());
                    return false;
                }
                bool available = result.IsAvailable && (m_DynamicAction ||
                    result.Plan.Action == m_Action);
                // The available reason names the target pistol when two are held.
                ReloadPlayerFacingReasonPolicy.Remember(available ?
                    result.Reason : result.Reason);
                return available;
            }
            catch
            {
                ReloadPlayerFacingReasonPolicy.Remember("Cannot reload now.");
                return false;
            }
        }

        public string GetReason()
        { return ReloadPlayerFacingReasonPolicy.CurrentOrFallback(); }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(
            AbilityExecutionContext context, TargetWrapper target)
        {
            // Handling provokes first; the reload commits only after the reactions it provoked have resolved and the
            // caster can still act, on the same exact firearm.
            FirearmHandlingTicket ticket = null;
            ReloadTestMusketAvailability availability = null;
            bool committed = false;
            try
            {
                // Holstering the other pistol is its own provoking action: its reactions resolve first, and the loading
                // step is provoked only if the caster can still act afterwards.
                availability = Begin(context, out ticket);
                bool resolved = true;
                if (ticket != null)
                {
                    // Waits for every holster reaction to end. Only a definitive end (taken, refused or declined)
                    // authorizes; a reaction that timed out, or the guard below expiring, fails closed.
                    double guard = GameSeconds() + ReactionGuardSeconds;
                    while (!ticket.Resolved && GameSeconds() < guard && CanStillAct(context))
                        yield return null;
                    resolved = ticket.Resolved && ticket.Authorizes;
                }
                FirearmHandlingTicket loading = null;
                if (availability != null && resolved && CanStillAct(context))
                {
                    // After the holster reactions, loading provokes only if the bound reload is still legal and can begin:
                    // the exact item, the ammunition (an ally may have used the last shared cartridge), the profile and
                    // the action it was priced at. Otherwise the foe keeps that opportunity.
                    ReloadTestMusketAvailability live = Recheck(context, availability);
                    if (live == null) availability = null;
                    else
                    {
                        availability = live;
                        loading = ReloadTestMusketRuntime.ProvokeReload(context.Caster.Descriptor, availability, true);
                        double guard = GameSeconds() + ReactionGuardSeconds;
                        while (!loading.Resolved && GameSeconds() < guard && CanStillAct(context))
                            yield return null;
                        resolved = loading.Resolved && loading.Authorizes;
                    }
                }
                if (availability != null) committed = Finish(context, availability, resolved);
            }
            finally
            {
                if (!committed) Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, availability?.Weapon, false);
            }
            yield return new AbilityDeliveryTarget(target);
        }

        /// <summary>Outer guard only; the provocation's own safety bound ends an unresolved reaction first.</summary>
        private const double ReactionGuardSeconds = 45.0;

        /// <summary>
        /// The bound reload re-evaluated for its exact item now: null (recorded as unavailable) unless it is still legal
        /// with the same ammunition profile and action it was priced at.
        /// </summary>
        private ReloadTestMusketAvailability Recheck(AbilityExecutionContext context, ReloadTestMusketAvailability provoked)
        {
            try
            {
                ReloadTestMusketAvailability now = ReloadTestMusketRuntime.EvaluateItem(
                    context.Caster.Descriptor, provoked.Weapon, m_BlackPowder, m_LeadBall);
                if (!now.IsAvailable)
                {
                    RecordUnavailable(now.Reason, "loading.not-provoked: " + now.TechnicalReason);
                    return null;
                }
                if (!ReferenceEquals(now.Weapon, provoked.Weapon) || now.Plan == null || provoked.Plan == null ||
                    !ReferenceEquals(now.Plan.Profile, provoked.Plan.Profile) || now.Plan.Action != provoked.Plan.Action ||
                    ReloadTestMusketRuntime.HandlingAdded(provoked, now) ||
                    !ReloadQueuedPlanBinding.IsCurrent(context.Ability, now.Plan) ||
                    !Firing.EmptyFirearmAttackCommandPatch.MayDeliver(context, now.Weapon))
                {
                    RecordUnavailable(ReloadPlayerFacingReasonPolicy.ForQueuedPlanChange(),
                        "loading.not-provoked: the reload's item, ammunition or action changed during the holster reactions.");
                    return null;
                }
                return now;
            }
            catch (Exception exception)
            {
                Fault(exception);
                return null;
            }
        }

        private static double GameSeconds()
        {
            var game = Kingmaker.Game.Instance;
            return game == null || game.TimeController == null ? 0 : game.TimeController.GameTime.TotalSeconds;
        }

        private static bool CanStillAct(AbilityExecutionContext context)
        {
            var caster = context == null ? null : context.Caster;
            return caster != null && caster.Descriptor != null && !caster.Descriptor.State.IsDead &&
                caster.Descriptor.State.CanAct;
        }

        private ReloadTestMusketAvailability Begin(AbilityExecutionContext context, out FirearmHandlingTicket ticket)
        {
            ticket = null;
            try
            {
                ValidateConfiguration();
                if (context == null || context.Caster == null || context.Caster.Descriptor == null)
                {
                    RecordUnavailable("Cannot reload now.",
                        "The reload delivery has no concrete caster descriptor.");
                    return null;
                }
                // The command's own pistol, not the current selection: an order keeps the pistol it was given for, and a
                // pistol no longer held cancels it.
                Kingmaker.Items.ItemEntityWeapon bound = ReloadQueuedPlanBinding.BoundItem(context.Ability);
                if (bound != null && !Actions.DualPistolActionBinding.Holds(context.Caster.Descriptor, bound))
                {
                    RecordUnavailable(ReloadPlayerFacingReasonPolicy.ForQueuedPlanChange(),
                        "The pistol this reload was ordered for is no longer held.");
                    return null;
                }
                ReloadTestMusketAvailability availability = bound != null
                    ? ReloadTestMusketRuntime.EvaluateItem(context.Caster.Descriptor, bound, m_BlackPowder, m_LeadBall)
                    : ReloadTestMusketRuntime.Evaluate(context.Caster.Descriptor, m_TestMusket, m_BlackPowder, m_LeadBall);
                if (!availability.IsAvailable)
                {
                    RecordUnavailable(availability.Reason, availability.TechnicalReason);
                    return null;
                }
                if (!ReloadQueuedPlanBinding.IsCurrent(context.Ability, availability.Plan) ||
                    !Firing.EmptyFirearmAttackCommandPatch.MayDeliver(context, availability.Weapon))
                {
                    RecordUnavailable(ReloadPlayerFacingReasonPolicy.ForQueuedPlanChange(),
                        "The queued reload plan no longer matches the current paper-cartridge mode or target firearm.");
                    return null;
                }
                ticket = ReloadTestMusketRuntime.ProvokeHolster(context.Caster.Descriptor, availability);
                return availability;
            }
            catch (Exception exception)
            {
                Fault(exception);
                return null;
            }
        }

        private bool Finish(AbilityExecutionContext context, ReloadTestMusketAvailability provoked, bool reactionsResolved)
        {
            try
            {
                if (!reactionsResolved)
                {
                    // Fail closed: the reload does not commit while a reaction it provoked is still outstanding.
                    RecordUnavailable("Cannot reload now.",
                        "The reactions this reload's handling provoked did not resolve in time.");
                    return false;
                }
                if (!CanStillAct(context))
                {
                    RecordUnavailable("Cannot reload now.",
                        "The caster could no longer act after the reactions its handling provoked.");
                    return false;
                }
                ReloadTestMusketAvailability availability = ReloadTestMusketRuntime.EvaluateItem(
                    context.Caster.Descriptor, provoked.Weapon, m_BlackPowder, m_LeadBall);
                if (!availability.IsAvailable)
                {
                    RecordUnavailable(availability.Reason, availability.TechnicalReason);
                    return false;
                }
                // The command was priced with this item, ammunition profile and action: commit only that plan.
                if (!ReferenceEquals(availability.Weapon, provoked.Weapon) || availability.Plan == null || provoked.Plan == null ||
                    !ReferenceEquals(availability.Plan.Profile, provoked.Plan.Profile) ||
                    availability.Plan.Action != provoked.Plan.Action ||
                    ReloadTestMusketRuntime.HandlingAdded(provoked, availability) ||
                    !ReloadQueuedPlanBinding.IsCurrent(context.Ability, availability.Plan) ||
                    !Firing.EmptyFirearmAttackCommandPatch.MayDeliver(context, availability.Weapon))
                {
                    RecordUnavailable(ReloadPlayerFacingReasonPolicy.ForQueuedPlanChange(),
                        "The reload's item, ammunition or action changed while its reactions resolved.");
                    return false;
                }
                // The record of the handling actually performed comes from the provoked evaluation, not the fresh one.
                FirearmReloadResult result = ReloadTestMusketRuntime.Commit(context.Caster.Descriptor,
                    m_BlackPowder, m_LeadBall, availability, ReloadHandling.From(provoked), null,
                    GunChemist.GunChemistRuntime.Occasion(context.Caster.Descriptor, availability.Weapon, context.Ability, context));
                if (result.Succeeded)
                    Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, availability.Weapon, true);
                ReloadRuntimeDiagnostics.Record(result);
                ModContext modContext;
                if (ModContext.TryGet(out modContext))
                    modContext.Logger.Info("reload", result.Succeeded ? "ability.loaded" : "ability.rejected",
                        result.ToString());
                return result.Succeeded;
            }
            catch (Exception exception)
            {
                Fault(exception);
                return false;
            }
        }

        private static void Fault(Exception exception)
        {
            ReloadRuntimeDiagnostics.RecordFault(exception);
            ModContext modContext;
            // The transaction's own cause (the operation that failed before its rollback) is named in the message.
            Exception cause = exception is FirearmReloadTransactionException
                ? ((FirearmReloadTransactionException)exception).OperationException : exception.InnerException;
            if (ModContext.TryGet(out modContext)) modContext.Logger.Failure(
                "reload", "ability.failed",
                "Reload Firearm failed during delivery; the transaction rolled back its owned state." +
                (cause == null ? "" : " Cause: " + cause.GetType().Name + ": " + cause.Message),
                exception);
        }

        public override void Cleanup(AbilityExecutionContext context)
        { Firing.EmptyFirearmAttackCommandPatch.DeliveryEnded(context, null, false); }

        internal void ValidateConfiguration()
        {
            if (m_TestMusket == null || m_BlackPowder == null ||
                m_LeadBall == null || !Enum.IsDefined(
                    typeof(EffectiveReloadAction), m_Action) ||
                m_Action == EffectiveReloadAction.Unknown)
                throw new InvalidOperationException(
                    "Reload Firearm has incomplete blueprint dependencies.");
            if (ReferenceEquals(m_BlackPowder, m_LeadBall))
                throw new InvalidOperationException(
                    "Reload Firearm requires distinct powder and projectile blueprints.");
        }

        private static void RecordUnavailable(string playerReason,
            string technicalReason)
        {
            ReloadPlayerFacingReasonPolicy.Remember(playerReason);
            ReloadRuntimeDiagnostics.RecordRejected(technicalReason);
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("reload",
                "ability.unavailable", "playerReason=" + playerReason +
                ";technicalReason=" + technicalReason);
        }
    }
}
