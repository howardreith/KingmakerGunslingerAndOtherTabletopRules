using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Reloading
{
    internal static class ReloadAbilityPresentation
    {
        private static int _paperModeRevision;

        internal static int PaperModeRevision
        { get { return Interlocked.CompareExchange(ref _paperModeRevision, 0, 0); } }

        internal static void InvalidatePaperMode()
        { Interlocked.Increment(ref _paperModeRevision); }

        internal static bool TryAction(AbilityData ability,
            out EffectiveReloadAction action)
        {
            ReloadTestMusketAvailability availability;
            return TryAction(ability, out action, out availability);
        }

        internal static bool TryAction(AbilityData ability,
            out EffectiveReloadAction action,
            out ReloadTestMusketAvailability availability)
        {
            action = EffectiveReloadAction.Unknown;
            availability = null;
            if (ability == null || ability.Caster == null ||
                !ReferenceEquals(ability.Blueprint,
                    BlueprintBootstrap.ReloadTestMusketAbility)) return false;
            // A queued command answers with the price it was ordered at (its bound plan), whatever is selected now; the
            // action-bar slot (no binding) shows the current evaluation.
            EffectiveReloadAction boundAction;
            if (ReloadQueuedPlanBinding.TryBoundAction(ability, out boundAction))
            {
                Kingmaker.Items.ItemEntityWeapon bound = ReloadQueuedPlanBinding.BoundItem(ability);
                availability = bound == null ? null : ReloadTestMusketRuntime.EvaluateItem(ability.Caster, bound,
                    BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall);
                action = boundAction;
                return action != EffectiveReloadAction.Unknown;
            }
            availability = ReloadTestMusketRuntime.Evaluate(ability.Caster,
                BlueprintBootstrap.ProductionFirearms.Musket.Item,
                BlueprintBootstrap.BasicAmmunition.BlackPowder,
                BlueprintBootstrap.BasicAmmunition.LeadBall);
            if (!availability.IsAvailable || availability.Plan == null)
                return false;
            action = availability.Plan.Action;
            return action != EffectiveReloadAction.Unknown;
        }

        /// <summary>
        /// Whether a queued Reload Firearm's bound plan (its item, ammunition profile and action price) no longer matches
        /// what delivery would commit now. The action-bar slot (no binding) is never repriced here.
        /// </summary>
        internal static bool OrderRepriced(AbilityData ability)
        {
            if (ability == null || ability.Caster == null ||
                !ReferenceEquals(ability.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)) return false;
            Kingmaker.Items.ItemEntityWeapon bound = ReloadQueuedPlanBinding.BoundItem(ability);
            EffectiveReloadAction action;
            if (GunChemist.ReloadCast.MissingQuote(Firing.EmptyFirearmAttackCommandPatch.Cast(ability), bound))
                return true;
            if (bound == null || !ReloadQueuedPlanBinding.TryBoundAction(ability, out action)) return false;
            ReloadTestMusketAvailability now = ReloadTestMusketRuntime.EvaluateItem(ability.Caster, bound,
                BlueprintBootstrap.BasicAmmunition.BlackPowder, BlueprintBootstrap.BasicAmmunition.LeadBall);
            return !now.IsAvailable || now.Plan == null || !ReloadQueuedPlanBinding.IsCurrent(ability, now.Plan);
        }

        internal static UnitCommand.CommandType Command(
            EffectiveReloadAction action)
        {
            return action == EffectiveReloadAction.Free ?
                UnitCommand.CommandType.Free :
                action == EffectiveReloadAction.Move ?
                UnitCommand.CommandType.Move : UnitCommand.CommandType.Standard;
        }
    }

    /// <summary>
    /// Binds the action selected while a reload command is queued. Delivery
    /// cancels rather than mixing action economy and ammunition when the user
    /// changes the paper-cartridge mode before that command executes.
    /// </summary>
    internal static class ReloadQueuedPlanBinding
    {
        private static readonly ConditionalWeakTable<AbilityData, Binding>
            Bindings = new ConditionalWeakTable<AbilityData, Binding>();

        internal static void Bind(AbilityData ability, FirearmReloadPlan plan)
        {
            if (ability == null || plan == null || plan.Profile == null) return;
            Bindings.Remove(ability);
            Bindings.Add(ability, new Binding(plan.Profile, plan.Action,
                ability.Caster, plan.ExactItem));
        }

        internal static bool IsCurrent(AbilityData ability,
            FirearmReloadPlan plan)
        {
            if (ability == null || plan == null || plan.Profile == null)
                return false;
            Binding binding;
            if (!Bindings.TryGetValue(ability, out binding)) return Firing.EmptyFirearmAttackCommandPatch.Cast(ability) == null;
            // The queued reload is bound to its own caster, the exact firearm it targeted (a replacement, even of the
            // same profile, is not the item the player chose), the ammunition profile and the action it was priced at.
            // Another character's paper-cartridge toggle, or a toggle that leaves this caster's profile unchanged, does
            // not invalidate it: its own profile and price are what it checks.
            return ReferenceEquals(binding.Caster, ability.Caster) && ReferenceEquals(binding.Profile,
                    plan.Profile) && binding.Action == plan.Action &&
                (binding.Item == null || ReferenceEquals(binding.Item, plan.ExactItem));
        }

        internal static bool TryBoundAction(AbilityData ability, out EffectiveReloadAction action)
        {
            Binding binding;
            action = EffectiveReloadAction.Unknown;
            if (ability == null || !Bindings.TryGetValue(ability, out binding)) return false;
            action = binding.Action;
            return true;
        }

        /// <summary>The exact pistol this queued reload command was ordered for, or null when it has none bound.</summary>
        internal static Kingmaker.Items.ItemEntityWeapon BoundItem(AbilityData ability)
        {
            Binding binding;
            return ability != null && Bindings.TryGetValue(ability, out binding)
                ? binding.Item as Kingmaker.Items.ItemEntityWeapon : null;
        }

        private sealed class Binding
        {
            internal Binding(object profile, EffectiveReloadAction action,
                object caster, object item)
            {
                Profile = profile;
                Action = action;
                Caster = caster;
                Item = item;
            }

            internal object Profile { get; private set; }
            internal EffectiveReloadAction Action { get; private set; }
            internal object Caster { get; private set; }
            internal object Item { get; private set; }
        }
    }

    // The two-argument convenience constructor chains into this authoritative
    // constructor. Preserve the granted AbilityData and alter only the action
    // argument consumed by UnitUseAbility.
    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class ReloadAbilityCommandTypePatch
    {
        private static void Prefix(ref UnitCommand.CommandType __0, AbilityData __1)
        {
            EffectiveReloadAction action;
            ReloadTestMusketAvailability availability;
            if (ReloadAbilityPresentation.TryAction(__1, out action,
                    out availability))
            {
                __0 = ReloadAbilityPresentation.Command(action);
                ReloadQueuedPlanBinding.Bind(__1, availability.Plan);
            }
        }

        private static void Postfix(UnitUseAbility __instance)
        {
            var spell = __instance.Spell;
            if (spell == null || spell.Blueprint == null) return;
            if (ReferenceEquals(spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility))
                Firing.EmptyFirearmAttackCommandPatch.Register(__instance, ReloadQueuedPlanBinding.BoundItem(spell));
            else if (BlueprintBootstrap.GunslingerClass != null &&
                ReferenceEquals(spell.Blueprint, BlueprintBootstrap.GunslingerClass.LightningReload.Ability))
                Firing.EmptyFirearmAttackCommandPatch.Register(__instance, Deeds.LightningReloadPresentation.PricedItem(spell));
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_ActionType")]
    internal static class ReloadAbilityActionTypePatch
    {
        private static void Postfix(AbilityData __instance,
            ref UnitCommand.CommandType __result)
        {
            EffectiveReloadAction action;
            if (ReloadAbilityPresentation.TryAction(__instance, out action))
                __result = ReloadAbilityPresentation.Command(action);
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_RuntimeActionType")]
    internal static class ReloadAbilityRuntimeActionTypePatch
    {
        private static void Postfix(AbilityData __instance,
            ref UnitCommand.CommandType __result)
        {
            EffectiveReloadAction action;
            if (ReloadAbilityPresentation.TryAction(__instance, out action))
                __result = ReloadAbilityPresentation.Command(action);
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_RequireFullRoundAction")]
    internal static class ReloadAbilityFullRoundPatch
    {
        private static void Postfix(AbilityData __instance, ref bool __result)
        {
            EffectiveReloadAction action;
            if (ReloadAbilityPresentation.TryAction(__instance, out action))
                __result = action == EffectiveReloadAction.FullRound;
        }
    }
}
