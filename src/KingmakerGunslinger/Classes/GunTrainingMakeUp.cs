using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Classes
{
    /// <summary>
    /// The one make-up pick for such a character: an ability outside combat with one entry per double-barreled firearm. Nothing
    /// happens before the player confirms, and the ability goes with the pick. The pick is recorded at the level that lost it,
    /// exactly as a level-up records it, so retraining and later levels treat it like any other.
    /// </summary>
    internal static class GunTrainingMakeUp
    {
        internal static BlueprintAbility Ability { get; private set; }

        internal static BlueprintAbility Register(BlueprintRegistry registry)
        {
            BlueprintAbility root = registry.Register(GunTrainingMakeUpPolicy.Symbol, () => Create(null));
            BlueprintAbility[] choices = DoubleBarreledCatalog.Kinds.Select(kind => registry.Register(GunTrainingMakeUpPolicy.ChoiceSymbol(kind), () => Create(kind))).ToArray();
            var variants = ScriptableObject.CreateInstance<AbilityVariants>();
            variants.name = "$KMG_GunTrainingMakeUp_Choices";
            variants.Variants = choices;
            root.ComponentsArray = new BlueprintComponent[] { variants };
            foreach (BlueprintAbility choice in choices) choice.Parent = root;
            return root;
        }

        internal static void Publish(BlueprintAbility ability) { Ability = ability; }

        private static BlueprintAbility Create(FirearmKind? kind)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = "KMG_GunTrainingMakeUp" + (kind.HasValue ? "_" + kind.Value : string.Empty);
            string key = "KMG.GunTraining.MakeUp" + (kind.HasValue ? "." + kind.Value : string.Empty);
            string name = kind.HasValue ? "Gun Training: " + EarlyFirearmFamily.DisplayName(kind.Value) : "Missed Gun Training";
            BlueprintUnitFactAccess.Resolve().Configure(ability, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", kind.HasValue
                    ? "Use your missed Gun Training choice on the " + EarlyFirearmFamily.DisplayName(kind.Value).ToLowerInvariant() +
                        ". You add your Dexterity modifier to damage with it. If it breaks, its misfire value increases by 2 instead of 4."
                    : "Your last Gun Training choice had no firearm type left to offer. Choose the double-barreled pistol or the double-barreled musket now. You can do this once, outside combat."),
                BlueprintBootstrap.GunslingerClass.GunTraining.Selection.Icon);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.CanTargetPoint = ability.CanTargetEnemies = ability.CanTargetFriends = false;
            ability.SpellResistance = false;
            ability.ActionType = UnitCommand.CommandType.Free;
            ability.SetIsFullRoundAction(false);
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.ResourceAssetIds = Array.Empty<string>();
            ability.LocalizedDuration = LocalizationService.Create(key + ".Duration", "Permanent");
            ability.LocalizedSavingThrow = LocalizationService.Create(key + ".Save", "None");
            ability.ComponentsArray = Array.Empty<BlueprintComponent>();
            if (!kind.HasValue) return ability;
            var logic = ScriptableObject.CreateInstance<GunTrainingMakeUpLogic>();
            logic.name = "$KMG_GunTrainingMakeUp_" + kind.Value;
            logic.Kind = kind.Value;
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return ability;
        }

        /// <summary>The class level whose pick this character lost, or null.</summary>
        internal static int? LostLevel(UnitDescriptor unit)
        {
            GunslingerClassBlueprintSet set = BlueprintBootstrap.GunslingerClass;
            if (unit == null || unit.Progression == null || set == null || set.GunTraining == null || DoubleBarreledFamilies.All.Length == 0) return null;
            ClassData data = unit.Progression.GetClassData(set.CharacterClass);
            if (data == null) return null;
            BlueprintFeatureSelection selection = set.GunTraining.Selection;
            IEnumerable<int> offered = Levels(set.Progression.LevelEntries, selection)
                .Except(data.Archetypes.SelectMany(value => Levels(value.RemoveFeatures, selection)))
                .Concat(data.Archetypes.SelectMany(value => Levels(value.AddFeatures, selection)));
            return GunTrainingMakeUpPolicy.LostLevel(data.Level, offered,
                unit.Progression.GetSelectionData(selection).SelectionsByLevel.SelectMany(entry => entry.Value.Select(
                    choice => new KeyValuePair<int, FirearmKind?>(entry.Key, KindOf(choice)))),
                Choices().Where(choice => unit.Progression.Features.HasFact(choice.Value)).Select(choice => choice.Key));
        }

        private static IEnumerable<int> Levels(LevelEntry[] entries, BlueprintFeatureSelection selection)
        {
            return (entries ?? new LevelEntry[0]).Where(entry => entry.Features.Contains(selection)).Select(entry => entry.Level);
        }

        private static IEnumerable<KeyValuePair<FirearmKind, BlueprintFeature>> Choices()
        {
            GunTrainingBlueprintSet training = BlueprintBootstrap.GunslingerClass.GunTraining;
            return OfficialFirearmSupport.RecognizedKinds.Select(kind => new KeyValuePair<FirearmKind, BlueprintFeature>(kind, training.ChoiceFor(kind)))
                .Concat(DoubleBarreledFamilies.All.Select(family => new KeyValuePair<FirearmKind, BlueprintFeature>(family.Kind, family.Training)));
        }

        private static FirearmKind? KindOf(BlueprintFeature choice)
        {
            return Choices().Where(value => ReferenceEquals(value.Value, choice)).Select(value => (FirearmKind?)value.Key).SingleOrDefault();
        }

        /// <summary>The character has the ability exactly while the pick is missing.</summary>
        internal static void Refresh(UnitDescriptor unit)
        {
            if (unit == null || Ability == null) return;
            bool lost = unit.IsPlayerFaction && LostLevel(unit).HasValue;
            Ability fact = unit.Abilities.RawFacts.OfType<Ability>().FirstOrDefault(value => ReferenceEquals(value.Blueprint, Ability));
            if (lost && fact == null) unit.AddFact(Ability);
            else if (!lost && fact != null) unit.RemoveFact(fact);
        }

        internal static void Ask(UnitDescriptor unit, FirearmKind kind)
        {
            UIUtility.ShowMessageBox("Train " + unit.CharacterName + " in the " + EarlyFirearmFamily.DisplayName(kind).ToLowerInvariant() +
                "? This uses the missed Gun Training choice.", DialogMessageBoxBase.BoxType.Dialog, button =>
                {
                    if (button != DialogMessageBoxBase.BoxButton.Yes) return;
                    try { Accept(unit, kind); }
                    catch (Exception exception)
                    {
                        ModContext mod;
                        if (ModContext.TryGet(out mod)) mod.Logger.Failure("gun-training", "make-up.failed", "The missed Gun Training choice was not used.", exception);
                    }
                });
        }

        /// <summary>Records the pick and trains the character: both or neither. Asks the record again, so a second answer does nothing.</summary>
        internal static bool Accept(UnitDescriptor unit, FirearmKind kind)
        {
            int? level = LostLevel(unit);
            DoubleBarreledFamily family = DoubleBarreledFamilies.Of(kind);
            if (!level.HasValue || family == null) return false;
            GunslingerClassBlueprintSet set = BlueprintBootstrap.GunslingerClass;
            Feature trained = unit.Progression.Features.AddFeature(family.Training, null);
            if (trained == null) throw new InvalidOperationException("The game refused the Gun Training feature.");
            try { unit.Progression.AddSelection(set.GunTraining.Selection, level.Value, family.Training); }
            catch
            {
                unit.Progression.Features.RemoveFact(trained);
                throw;
            }
            trained.Source = set.Progression;
            Refresh(unit);
            return true;
        }
    }

    [Serializable]
    public sealed class GunTrainingMakeUpLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        public FirearmKind Kind;

        public bool IsAvailableFor(AbilityData ability)
        {
            return ability != null && ability.Caster != null && !ability.Caster.Unit.IsInCombat && GunTrainingMakeUp.LostLevel(ability.Caster).HasValue;
        }

        public string GetReason() { return "You can use a missed Gun Training choice once, outside combat."; }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context != null && context.Caster != null) GunTrainingMakeUp.Ask(context.Caster.Descriptor, Kind);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
