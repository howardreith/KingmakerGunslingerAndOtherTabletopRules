using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Deeds
{
    [Serializable]
    public sealed class StunningShotAbilityLogic : AbilityCustomLogic,
        IAbilityAvailabilityProvider
    {
        public BlueprintBuff ArmedMarker;
        public BlueprintAbilityResource Grit;
        public BlueprintCharacterClass GunslingerClass;

        public bool IsAvailableFor(AbilityData ability)
        {
            if (ability == null || ability.Caster == null || ArmedMarker == null ||
                Grit == null || GunslingerClass == null) return false;
            // The command's own bound pistol when it has one (two pistols), else the current selection.
            ExactEquippedFirearmContext firearm;
            string reason;
            if (!Actions.DualPistolActionBinding.TryResolveFor(ability, out firearm, out reason)) return false;
            FirearmState state = firearm.Firearm.Repository.State;
            TrueGritDecision grit = TrueGritRuntime.Evaluate(ability.Caster,
                TrueGritDeed.StunningShot, 2, false);
            return ability.Caster.Progression.GetClassLevel(GunslingerClass) >= 19 &&
                grit.Available &&
                state.Condition != FirearmCondition.Wrecked && state.LoadedRounds >= 1 &&
                !Actions.DualPistolActionBinding.HasUsableMarker(ability.Caster, ArmedMarker);
        }

        public string GetReason()
        { return "Requires level 19, 2 grit, and one equipped loaded, non-Wrecked firearm."; }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(
            AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.Caster == null || ArmedMarker == null ||
                !IsAvailableFor(context.Ability))
                throw new InvalidOperationException(
                    "Stunning Shot became unavailable before arming.");
            // With two pistols the deed is armed for the pistol chosen when the command was created; if that pistol is no
            // longer held the deed is not armed.
            Kingmaker.Items.ItemEntityWeapon chosen = Actions.DualPistolActionBinding.BoundTo(context.Ability) ??
                Actions.DualPistolActionBinding.Selected(context.Caster.Descriptor);
            if (chosen != null && !ReferenceEquals(context.Caster.Descriptor.Body.PrimaryHand.MaybeWeapon, chosen) &&
                !ReferenceEquals(context.Caster.Descriptor.Body.SecondaryHand.MaybeWeapon, chosen))
            {
                Actions.DualPistolActionBinding.Log("dual.armed-deed-cancelled", "reason=chosen-pistol-not-held;deed=" + ArmedMarker.name);
                yield return new AbilityDeliveryTarget(target);
                yield break;
            }
            // A marker left armed for a pistol no longer held is replaced by this arming.
            Actions.DualPistolActionBinding.RemoveStaleMarkers(context.Caster.Descriptor, ArmedMarker);
            context.Caster.Descriptor.Buffs.AddBuff(ArmedMarker, context, null);
            Actions.DualPistolActionBinding.Persist(System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.OfType<Kingmaker.UnitLogic.Buffs.Buff>(context.Caster.Descriptor.Buffs.RawFacts),
                value => ReferenceEquals(value.Blueprint, ArmedMarker)), chosen);
            if (!context.Caster.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(value =>
                ReferenceEquals(value.Blueprint, ArmedMarker)))
                throw new InvalidOperationException("Stunning Shot marker was rejected.");
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
