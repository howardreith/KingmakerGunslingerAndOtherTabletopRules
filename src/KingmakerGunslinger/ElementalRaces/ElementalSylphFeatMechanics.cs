using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.ElementalRaces
{
    /// <summary>
    /// Project-owned semantic marker for a buff that genuinely requires the
    /// affected creature to breathe. Inner Breath never infers this contract
    /// from an effect's name, Poison descriptor, cloud shape, or visuals.
    /// </summary>
    [Serializable]
    public sealed class ElementalRespirationRequired : BlueprintComponent
    {
    }

    [Serializable]
    public sealed class ElementalAiryStepSaveBonus :
        RuleInitiatorLogicComponent<RuleSavingThrow>
    {
        private static readonly ConditionalWeakTable<RuleSavingThrow, object>
            AppliedRules = new ConditionalWeakTable<RuleSavingThrow, object>();
        private static readonly object AppliedMarker = new object();

        public BlueprintFeature WingsOfAir;

        public override void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt == null || Owner == null || Owner.Stats == null ||
                Fact == null) return;
            SpellDescriptor descriptor = SourceDescriptor(evt);
            bool electricity = (descriptor & SpellDescriptor.Electricity) != 0;
            bool air = IsExactNativeAirEffect(SourceAbility(evt));
            bool electricityDamage = SourceDealsElectricityDamage(evt);
            bool wings = WingsOfAir != null && Owner.HasFact(WingsOfAir);
            int bonus = ElementalFeatPolicy.AiryStepSaveBonus(true, wings,
                air, electricity, electricityDamage);
            if (bonus <= 0) return;

            ModifiableValue stat = Owner.Stats.GetStat(evt.StatType);
            if (stat == null || !TryClaim(evt)) return;
            ModifiableValue.Modifier modifier = stat.AddModifier(bonus, Fact,
                GetType().FullName, ModifierDescriptor.Racial);
            if (modifier == null) return;
            stat.UpdateValue();
            evt.AddTemporaryModifier(modifier);
        }

        public override void OnEventDidTrigger(RuleSavingThrow evt) { }

        private static SpellDescriptor SourceDescriptor(RuleSavingThrow evt)
        {
            SpellDescriptor result = SpellDescriptor.None;
            RuleReason reason = evt == null ? null : evt.Reason;
            MechanicsContext context = reason == null ? null : reason.Context;
            if (context != null) result |= context.SpellDescriptor;
            BlueprintAbility ability = SourceAbility(evt);
            var visited = new HashSet<BlueprintAbility>();
            while (ability != null && visited.Add(ability))
            {
                result |= ability.SpellDescriptor;
                ability = ability.Parent;
            }
            return result;
        }

        private static BlueprintAbility SourceAbility(RuleSavingThrow evt)
        {
            RuleReason reason = evt == null ? null : evt.Reason;
            MechanicsContext context = reason == null ? null : reason.Context;
            return reason != null && reason.Ability != null ?
                reason.Ability.Blueprint : context == null ? null :
                context.SourceAbility;
        }

        private static bool IsExactNativeAirEffect(BlueprintAbility ability)
        {
            var visited = new HashSet<BlueprintAbility>();
            while (ability != null && visited.Add(ability))
            {
                if (ElementalFeatPolicy.IsExactNativeAirEffectGuid(
                        ability.AssetGuid)) return true;
                ability = ability.Parent;
            }
            return false;
        }

        private static bool SourceDealsElectricityDamage(RuleSavingThrow evt)
        {
            RuleReason reason = evt == null ? null : evt.Reason;
            RuleDealDamage damage = reason == null ? null :
                reason.Rule as RuleDealDamage;
            return damage != null && damage.DamageBundle != null &&
                damage.DamageBundle.OfType<EnergyDamage>().Any(value =>
                    value.EnergyType ==
                        Kingmaker.Enums.Damage.DamageEnergyType.Electricity);
        }

        private static bool TryClaim(RuleSavingThrow rule)
        {
            lock (AppliedRules)
            {
                object ignored;
                if (AppliedRules.TryGetValue(rule, out ignored)) return false;
                AppliedRules.Add(rule, AppliedMarker);
                return true;
            }
        }
    }

    internal static class ElementalCloudGazerRuntime
    {
        private static readonly Func<string, bool> IsNativeSource =
            ElementalFeatPolicy.IsExactNativeCloudGazerConcealmentGuid;
        private static readonly Func<ElementalFiresightConcealmentKind, bool> IsProjectSource = kind =>
            kind == ElementalFiresightConcealmentKind.FogMistOrCloud;

        internal static bool ShouldBypass(RuleConcealmentCheck check,
            bool nativeResult)
        {
            // A check that already passed can gain nothing. Every creature but a feat owner leaves before any buff is read.
            if (nativeResult) return false;
            RulebookEventContext context = Rulebook.CurrentContext;
            RuleAttackRoll attack = context == null ? null :
                context.LastEvent<RuleAttackRoll>();
            bool exact = attack != null && check != null &&
                ReferenceEquals(attack.ConcealmentCheck, check) &&
                attack.Initiator != null && attack.Target != null;
            if (!exact) return false;

            ElementalFeatBlueprintSet blueprints =
                BlueprintBootstrap.ElementalFeats;
            BlueprintFeature cloudGazer = blueprints == null ? null :
                blueprints.RequireFeature(ElementalFeatId.CloudGazer);
            UnitEntityData attacker = attack.Initiator;
            if (cloudGazer == null || attacker.Descriptor == null ||
                !attacker.Descriptor.HasFact(cloudGazer) ||
                !ElementalConcealmentSources.CanSee(attacker)) return false;
            ElementalConcealmentTally sources = ElementalConcealmentSources.Read(attack.Target,
                check.Concealment, IsNativeSource, IsProjectSource);
            return ElementalFeatPolicy.CloudGazerCanBypass(true, exact, true, true,
                sources.Invisible, sources.Qualifying, sources.Unrelated);
        }
    }

    [HarmonyPatch(typeof(RuleConcealmentCheck), "get_Success")]
    internal static class ElementalCloudGazerConcealmentPatch
    {
        private static void Postfix(RuleConcealmentCheck __instance,
            ref bool __result)
        {
            try
            {
                if (ElementalCloudGazerRuntime.ShouldBypass(__instance,
                        __result))
                    __result = true;
            }
            catch (Exception)
            {
                // Fail closed to the exact native concealment result.
            }
        }
    }

    [Serializable]
    public sealed class ElementalInnerBreathImmunity :
        RuleInitiatorLogicComponent<RuleApplyBuff>
    {
        public override void OnEventAboutToTrigger(RuleApplyBuff evt)
        {
            if (evt == null || !evt.CanApply || evt.Blueprint == null) return;
            bool exactNative = ElementalFeatPolicy
                .IsExactNativeRespirationRequiredBuffGuid(
                    evt.Blueprint.AssetGuid);
            bool explicitProject = (evt.Blueprint.ComponentsArray ??
                new BlueprintComponent[0])
                .OfType<ElementalRespirationRequired>().Any();
            if (ElementalFeatPolicy.InnerBreathGrantsImmunity(
                    exactNative || explicitProject))
                evt.CanApply = false;
        }

        public override void OnEventDidTrigger(RuleApplyBuff evt) { }
    }
}
