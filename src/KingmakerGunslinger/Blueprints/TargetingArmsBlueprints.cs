using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Deeds;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    internal sealed class TargetingArmsBlueprintSet
    {
        internal TargetingArmsBlueprintSet(BlueprintFeature feature,
            BlueprintAbility ability)
        { Feature = feature; Ability = ability; }
        internal BlueprintFeature Feature { get; private set; }
        internal BlueprintAbility Ability { get; private set; }
        internal int Count { get { return 2; } }
    }

    internal static class TargetingArmsBlueprints
    {
        internal const string FeatureSymbol = "KMG.Deeds.TargetingArmsFeature";
        internal const string AbilitySymbol = "KMG.Deeds.TargetingArmsAbility";

        internal static TargetingArmsBlueprintSet Register(BlueprintRegistry registry)
        {
            BlueprintAbility ability = registry.Register<BlueprintAbility>(
                AbilitySymbol, CreateAbility);
            BlueprintFeature feature = registry.Register<BlueprintFeature>(
                FeatureSymbol, () => CreateFeature(ability));
            Validate(feature, ability);
            return new TargetingArmsBlueprintSet(feature, ability);
        }

        private static BlueprintAbility CreateAbility()
        {
            var result = ScriptableObject.CreateInstance<BlueprintAbility>();
            result.name = "KMG_TargetingArms_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create("KMG.TargetingArms.Ability.Name",
                    "Targeting — Arms"),
                LocalizationService.Create("KMG.TargetingArms.Ability.Description",
                    "As a full-round action, spend 1 grit to shoot at an enemy’s arm. The shot deals no damage. On a hit, the target cannot use its main-hand item for 1 round. Creatures immune to sneak attacks are unaffected."), null);
            result.Type = AbilityType.Extraordinary;
            result.Range = AbilityRange.Weapon;
            result.CanTargetEnemies = true;
            result.CanTargetSelf = result.CanTargetFriends =
                result.CanTargetPoint = false;
            result.SpellResistance = false;
            result.Hidden = false;
            result.ActionBarAutoFillIgnored = false;
            result.NeedEquipWeapons = true;
            result.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            result.EffectOnAlly = AbilityEffectOnUnit.None;
            result.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Special;
            result.ActionType = UnitCommand.CommandType.Standard;
            result.SetIsFullRoundAction(true);
            result.ResourceAssetIds = Array.Empty<string>();
            var logic = ScriptableObject.CreateInstance<TargetingArmsAbilityLogic>();
            logic.name = "$KMG_TargetingArms_Delivery";
            result.ComponentsArray = new BlueprintComponent[] { logic };
            return result;
        }

        private static BlueprintFeature CreateFeature(BlueprintAbility ability)
        {
            var result = ScriptableObject.CreateInstance<BlueprintFeature>();
            result.name = "KMG_TargetingArms_Feature";
            result.Ranks = 1; result.IsClassFeature = true; result.HideInUI = false;
            var add = ScriptableObject.CreateInstance<AddFacts>();
            add.name = "$KMG_TargetingArms_Grant";
            add.Facts = new BlueprintUnitFact[] { ability };
            add.DoNotRestoreMissingFacts = false;
            result.ComponentsArray = new BlueprintComponent[] { add };
            BlueprintUnitFactAccess.Resolve().Configure(result,
                LocalizationService.Create("KMG.TargetingArms.Feature.Name",
                    "Targeting — Arms"),
                LocalizationService.Create("KMG.TargetingArms.Feature.Description",
                    "Make a no-damage firearm attack that briefly disables the target's main-hand item."), null);
            return result;
        }

        private static void Validate(BlueprintFeature feature,
            BlueprintAbility ability)
        {
            AddFacts grant = feature.ComponentsArray.OfType<AddFacts>().Single();
            if (!ability.IsFullRoundAction || ability.Range != AbilityRange.Weapon ||
                !ability.CanTargetEnemies || grant.Facts.Length != 1 ||
                !ReferenceEquals(grant.Facts[0], ability) ||
                ability.ComponentsArray.OfType<TargetingArmsAbilityLogic>().Count() != 1)
                throw new InvalidOperationException(
                    "Targeting Arms blueprint contract is incomplete.");
        }
    }
}
