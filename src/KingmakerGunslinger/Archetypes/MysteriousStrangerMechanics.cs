using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Diagnostics;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using Kingmaker.Utility;

namespace KingmakerGunslinger.Archetypes
{
    public sealed class FocusedAimDamage : RuleInitiatorLogicComponent<RuleCalculateWeaponStats>
    {
        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator == null || evt.Weapon == null ||
                evt.Weapon.Blueprint == null || evt.Weapon.Blueprint.Type == null ||
                evt.Weapon.Blueprint.Type.ComponentsArray.OfType<
                    FirearmDefinitionComponent>().Count() != 1) return;
            evt.AddBonusDamage(MysteriousStrangerPolicy.FocusedAimBonus(
                evt.Initiator.Stats.Charisma.Bonus,
                Deeds.DeadShotRuntime.FocusedAimMultiplier(evt.AttackWithWeapon)));
        }
        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    [Serializable]
    public sealed class ArmMysteriousStrangerDeed : AbilityCustomLogic,
        IAbilityAvailabilityProvider
    {
        public BlueprintBuff Marker;
        public BlueprintAbilityResource Resource;
        public int Cost;
        public bool SpendOnActivation;
        public bool UsesFocusedAimTrueGrit;

        private TrueGritDecision Decision(UnitDescriptor owner)
        {
            return UsesFocusedAimTrueGrit
                ? TrueGritRuntime.Evaluate(owner, TrueGritDeed.FocusedAim,
                    Cost, false)
                : new TrueGritService().Evaluate(new TrueGritRequest(
                    owner.Resources.GetResourceAmount(Resource), Cost,
                    false, false));
        }

        public bool IsAvailableFor(AbilityData ability)
        {
            return ability != null && ability.Caster != null && Marker != null &&
                Resource != null && ability.Caster.HasFact(ability.Blueprint) &&
                IsAvailable(ability.Caster, Decision(ability.Caster));
        }
        public string GetReason() { return "This deed is unavailable."; }
        public override IEnumerator<AbilityDeliveryTarget> Deliver(
            AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.Caster == null || !IsAvailableFor(context.Ability))
                throw new InvalidOperationException("Mysterious Stranger deed prerequisites changed.");
            Buff marker = context.Caster.Descriptor.Buffs.AddBuff(Marker, context,
                TimeSpan.FromSeconds(6d));
            marker = marker ?? context.Caster.Descriptor.Buffs.RawFacts
                .OfType<Buff>().SingleOrDefault(value =>
                    ReferenceEquals(value.Blueprint, Marker));
            if (marker == null)
                throw new InvalidOperationException(
                    "Mysterious Stranger deed marker was rejected.");
            CommitAfterMarker(context.Caster.Descriptor, marker);
            yield return new AbilityDeliveryTarget(target);
        }
        public override void Cleanup(AbilityExecutionContext context) { }

        internal void CommitAfterMarker(UnitDescriptor owner, Buff marker)
        {
            if (owner == null) throw new ArgumentNullException("owner");
            if (marker == null || !ReferenceEquals(marker.Blueprint, Marker))
                throw new ArgumentException("The exact deed marker is required.",
                    "marker");
            TrueGritDecision decision = Decision(owner);
            int effectiveCost = SpendOnActivation ? decision.EffectiveCost : 0;
            int before = owner.Resources.GetResourceAmount(Resource);
            if (!decision.Available || (SpendOnActivation &&
                !MysteriousStrangerPolicy.CanActivateFocusedAim(before,
                    effectiveCost, true, false)))
            {
                owner.Buffs.RemoveFact(marker);
                throw new InvalidOperationException(
                    "Mysterious Stranger deed resource changed before commit.");
            }
            if (SpendOnActivation && (effectiveCost > 0 || decision.SignatureApplied))
            {
                int expected = MysteriousStrangerPolicy.FocusedAimGritAfter(
                    before, effectiveCost);
                GritPayment payment = GritPayment.Pay(owner, Resource,
                    TrueGritDeed.FocusedAim, decision);
                int actual = owner.Resources.GetResourceAmount(Resource);
                if (actual != expected)
                {
                    payment.Undo();
                    RestoreSnapshot(owner, before,
                        owner.Resources.GetResourceAmount(Resource));
                    owner.Buffs.RemoveFact(marker);
                    throw new InvalidOperationException(
                        "Mysterious Stranger deed resource spend was not exact.");
                }
            }
        }

        private bool IsAvailable(UnitDescriptor owner, TrueGritDecision decision)
        {
            bool armed = owner.Buffs.RawFacts.OfType<Buff>().Any(value =>
                ReferenceEquals(value.Blueprint, Marker));
            if (!SpendOnActivation) return decision.Available && !armed;
            return decision.Available && MysteriousStrangerPolicy
                .CanActivateFocusedAim(owner.Resources.GetResourceAmount(Resource),
                    decision.EffectiveCost, true, armed);
        }

        private void RestoreSnapshot(UnitDescriptor owner, int expected, int actual)
        {
            if (actual < expected) owner.Resources.Restore(Resource, expected - actual);
            else if (actual > expected) owner.Resources.Spend(Resource, actual - expected);
        }
    }

    public sealed class ClippingShotAttackHandler :
        RuleInitiatorLogicComponent<RuleAttackWithWeapon>
    {
        public BlueprintAbilityResource Grit;
        public override void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public override void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (evt == null || evt.AttackRoll == null || evt.AttackRoll.IsHit ||
                evt.Initiator == null || evt.Target == null || evt.Weapon == null ||
                Grit == null || Fact == null ||
                !FirearmMarkerLookup.ReadFromRuleEvent(evt.AttackRoll).IsExactFirearm ||
                Deeds.DeadShotRuntime.ShouldBypassDischarge(evt.AttackRoll) ||
                Owner.Resources.GetResourceAmount(Grit) < 1) return;
            Owner.Resources.Spend(Grit, 1);
            Owner.Buffs.RemoveFact(Fact);
            var dice = evt.WeaponStats.WeaponDamageDiceOverride ?? evt.Weapon.Damage;
            int bonus = evt.WeaponStats.BonusDamage;
            var physical = new PhysicalDamage(dice, PhysicalDamageForm.Piercing);
            var damage = new RuleDealDamage(evt.Initiator, evt.Target,
                new DamageBundle(evt.Weapon, evt.WeaponStats.WeaponSize, physical))
            { Modifier = 0.5f, DisablePrecisionDamage = true };
            if (bonus != 0) damage.DamageBundle.Add(new DirectDamage(
                new DiceFormula(0, DiceType.D6), bonus));
            Rulebook.Trigger(damage);
        }
    }
}
