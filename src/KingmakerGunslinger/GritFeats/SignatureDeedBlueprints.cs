using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Deeds;
using UnityEngine;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// The Signature Deed feat: a selection with one entry for each deed of SignatureDeedCatalog, and the state that shows its use
    /// for the round. GritFeatsModule registers it with the other grit feats and offers it in the same two places.
    /// </summary>
    internal static class SignatureDeedBlueprints
    {
        internal const string SelectionSymbol = "KMG.Feats.SignatureDeed";
        internal const string UsedSymbol = "KMG.Feats.SignatureDeed.Used";

        internal sealed class Set
        {
            internal BlueprintFeatureSelection Selection;
            internal BlueprintFeature[] Choices;
            internal BlueprintBuff Used;
        }

        internal static string ChoiceSymbol(SignatureDeedChoice choice)
        {
            return SelectionSymbol + "." + choice.Key;
        }

        internal static string[] Symbols
        {
            get { return new[] { SelectionSymbol, UsedSymbol }.Concat(SignatureDeedCatalog.Choices.Select(ChoiceSymbol)).ToArray(); }
        }

        internal static Set Register(BlueprintRegistry registry)
        {
            var set = new Set();
            set.Choices = SignatureDeedCatalog.Choices.Select(choice => registry.Register<BlueprintFeature>(ChoiceSymbol(choice), () =>
            {
                var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
                feature.name = "KMG_SignatureDeed_" + choice.Key;
                feature.Ranks = 1;
                feature.IsClassFeature = false;
                feature.HideInUI = false;
                feature.Groups = new[] { FeatureGroup.None };
                feature.ComponentsArray = new BlueprintComponent[0];
                return feature;
            })).ToArray();
            set.Selection = registry.Register<BlueprintFeatureSelection>(SelectionSymbol, () =>
            {
                var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
                selection.name = "KMG_SignatureDeed_Feat";
                selection.Ranks = 1;
                selection.IsClassFeature = false;
                selection.HideInUI = false;
                selection.Groups = new[] { FeatureGroup.Feat };
                selection.Group = FeatureGroup.None;
                selection.Mode = SelectionMode.OnlyNew;
                selection.AllFeatures = (BlueprintFeature[])set.Choices.Clone();
                selection.Features = (BlueprintFeature[])set.Choices.Clone();
                selection.ComponentsArray = new BlueprintComponent[0];
                return selection;
            });
            set.Used = registry.Register<BlueprintBuff>(UsedSymbol, () =>
            {
                var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
                buff.name = "KMG_SignatureDeed_Used";
                BlueprintUnitFactAccess.UseEmptyBuffEffects(buff);
                buff.IsClassFeature = true;
                buff.Stacking = StackingType.Replace;
                buff.ComponentsArray = new BlueprintComponent[] { Component<SignatureDeedRoundMarker>("$KMG_SignatureDeed_RoundEnd") };
                return buff;
            });
            return set;
        }

        internal static void Configure(Set set, GunslingerClassBlueprintSet gunslinger, BlueprintUnitFact[] gritSources,
            PrerequisiteGritFeatRoute route, Sprite fallbackIcon)
        {
            var fields = BlueprintUnitFactAccess.Resolve();
            SignatureDeedChoice[] catalog = SignatureDeedCatalog.Choices;
            for (int index = 0; index < catalog.Length; index++)
            {
                SignatureDeedChoice choice = catalog[index];
                BlueprintFeature feature = set.Choices[index];
                var components = new List<BlueprintComponent>();
                foreach (BlueprintFeature owned in OwnedDeeds(gunslinger, choice))
                {
                    var prerequisite = Component<PrerequisiteFeature>("$KMG_SignatureDeed_Owns_" + owned.name);
                    prerequisite.Feature = owned;
                    // Targeting's four variants are four features; any of them will do.
                    prerequisite.Group = choice.Deeds.Length > 1 ? Prerequisite.GroupType.Any : Prerequisite.GroupType.All;
                    components.Add(prerequisite);
                }
                components.Add(Once("$KMG_SignatureDeed_ChoiceOnce", set, feature));
                feature.ComponentsArray = components.ToArray();
                fields.Configure(feature, LocalizationService.Create("KMG.Feat.SignatureDeed." + choice.Key + ".Name",
                    "Signature Deed: " + choice.DisplayName), LocalizationService.Create("KMG.Feat.SignatureDeed." + choice.Key +
                    ".Description", choice.Description), fallbackIcon);
            }
            var source = Component<PrerequisiteGritSource>("$KMG_SignatureDeed_GritSource");
            source.Sources = gritSources;
            var level = Component<PrerequisiteClassLevel>("$KMG_SignatureDeed_GunslingerLevel");
            level.CharacterClass = gunslinger.CharacterClass;
            level.Level = SignatureDeedPolicy.RequiredGunslingerLevel;
            set.Selection.ComponentsArray = new BlueprintComponent[] { source, level, route,
                Once("$KMG_SignatureDeed_Once", set, null) };
            fields.Configure(set.Selection, LocalizationService.Create("KMG.Feat.SignatureDeed.Name", "Signature Deed"),
                LocalizationService.Create("KMG.Feat.SignatureDeed.Description",
                    "Choose a deed you have that costs grit. Once per round, it costs you 1 less grit, to a minimum of 0. You need at least 1 grit, even when the cost drops to 0.\n\nTrue Grit applies first. If the deed is already free, Signature Deed isn’t used up.\n\nYou can take this feat once. Requires the grit class feature and 11 gunslinger levels."),
                fallbackIcon);
            fields.Configure(set.Used, LocalizationService.Create("KMG.Feat.SignatureDeed.Used.Name", "Signature Deed Used"),
                LocalizationService.Create("KMG.Feat.SignatureDeed.Used.Description",
                    "Your signature deed costs its usual grit until your next round."), fallbackIcon);
        }

        private static BlueprintFeature[] OwnedDeeds(GunslingerClassBlueprintSet set, SignatureDeedChoice choice)
        {
            return choice.Deeds.Select(deed => TrueGritBlueprints.OwnedDeed(set.TrueGrit, deed)).ToArray();
        }

        private static PrerequisiteSignatureDeedOnce Once(string name, Set set, BlueprintFeature self)
        {
            var once = Component<PrerequisiteSignatureDeedOnce>(name);
            once.Selection = set.Selection;
            once.Choices = set.Choices.Where(choice => !ReferenceEquals(choice, self)).ToArray();
            return once;
        }

        private static T Component<T>(string name) where T : BlueprintComponent
        {
            var component = ScriptableObject.CreateInstance<T>();
            component.name = name;
            return component;
        }
    }

    /// <summary>
    /// Signature Deed is taken once, for one deed. The game itself doesn't limit how often a selection is picked, so this counts the
    /// deeds already chosen and a second pick of the feat in the same level-up visit.
    /// </summary>
    public sealed class PrerequisiteSignatureDeedOnce : Prerequisite
    {
        public BlueprintFeatureSelection Selection;
        public BlueprintFeature[] Choices = new BlueprintFeature[0];

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            bool owned = Choices.Any(choice => choice != null && unit.HasFact(choice));
            bool elsewhere = selectionState != null && state != null && !ReferenceEquals(selectionState.Selection, Selection) &&
                state.Selections.Any(other => other != null && other != selectionState && other.SelectedItem != null &&
                    ReferenceEquals(other.SelectedItem.Feature, Selection));
            return SignatureDeedPolicy.MayTake(owned, elsewhere);
        }

        public override string GetUIText()
        {
            return "Doesn’t already have a signature deed";
        }
    }
}
