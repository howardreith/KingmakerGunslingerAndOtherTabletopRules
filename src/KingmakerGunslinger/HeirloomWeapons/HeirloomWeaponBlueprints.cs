using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.EasternWeapons;
using KingmakerGunslinger.ElvenBranchedSpear;
using KingmakerGunslinger.FavoredClass;
using UnityEngine;

namespace KingmakerGunslinger.HeirloomWeapons
{
    internal sealed class HeirloomWeaponBlueprintSet
    {
        internal HeirloomWeaponBlueprintSet(string key,
            BlueprintFeatureSelection selection, BlueprintFeature proficiency,
            BlueprintFeature opportunity, BlueprintFeature combatManeuver,
            BlueprintFeature combatManeuverBonus)
        {
            Key = key;
            Selection = selection;
            Proficiency = proficiency;
            Opportunity = opportunity;
            CombatManeuver = combatManeuver;
            CombatManeuverBonus = combatManeuverBonus;
        }

        internal string Key { get; private set; }
        internal BlueprintFeatureSelection Selection { get; private set; }
        internal BlueprintFeature Proficiency { get; private set; }
        internal BlueprintFeature Opportunity { get; private set; }
        internal BlueprintFeature CombatManeuver { get; private set; }
        internal BlueprintFeature CombatManeuverBonus { get; private set; }
    }

    /// <summary>
    /// Heirloom Weapon choices for the two KMG weapons that are martial only
    /// under a condition: the Katana (wielded in two hands) and the Elven
    /// Branched Spear (for elves). Each has the same three benefits as the
    /// Nodachi and Favored Class's own heirlooms. The identities are always
    /// registered for save safety; HeirloomWeaponPublication adds them to the
    /// optional Equipment Trait list.
    /// </summary>
    internal static class HeirloomWeaponBlueprints
    {
        internal const string SymbolPrefix = "KMG.Traits.HeirloomWeapon.";
        /// <summary>
        /// Two weapons with a selection, three choices and a hidden bonus each.
        /// BlueprintBootstrap refuses to start on any other registration total.
        /// </summary>
        internal const int IdentityCount = 2 * 5;
        internal const string KatanaKey = "Katana";
        internal const string ElvenBranchedSpearKey = "ElvenBranchedSpear";

        internal static HeirloomWeaponBlueprintSet RegisterKatana(
            BlueprintRegistry registry, BlueprintItemWeapon masterwork)
        {
            WeaponCategory category = EasternWeaponCategoryRuntime.Category(
                EasternWeaponFamily.Katana);
            // Katana is exotic in one hand, so this choice never grants the
            // category: that would also remove the one-handed penalty.
            HeirloomWeaponBlueprintSet set = Register(registry, new Spec
            {
                Key = KatanaKey,
                DisplayName = "Katana",
                Category = category,
                Masterwork = masterwork,
                Icon = EasternWeaponCategoryRuntime.PresentationEnabled ?
                    ProjectAssetIcons.RequireIcon("katana") :
                    masterwork == null ? null : masterwork.Icon,
                Description = "You inherit a masterwork katana. If you lack proficiency with katanas, you gain it while wielding them in two hands. If you’re already proficient, choose a +1 trait bonus on attacks of opportunity with katanas or a +2 trait bonus on combat maneuver checks while wielding one.",
                ProficiencyDescription = "You gain proficiency with katanas while wielding them in two hands. Wielding one in one hand still requires Weapon Proficiency (Katana).",
                OpportunityDescription = "You gain a +1 trait bonus on attack rolls for attacks of opportunity with katanas.",
                CombatManeuverDescription = "You gain a +2 trait bonus on combat maneuver checks while wielding a katana.",
                Proficient = () => KatanaPrerequisite(true),
                NotProficient = () => KatanaPrerequisite(false)
            });
            EasternWeaponProficiencyRuntime.ConfigureTwoHandedKatana(
                set.Proficiency);
            return set;
        }

        internal static HeirloomWeaponBlueprintSet RegisterElvenBranchedSpear(
            LibraryScriptableObject library, BlueprintRegistry registry,
            BlueprintItemWeapon masterwork)
        {
            WeaponCategory category = ElvenBranchedSpearCategoryRuntime.Category;
            return Register(registry, new Spec
            {
                Key = ElvenBranchedSpearKey,
                DisplayName = "Elven Branched Spear",
                Category = category,
                Masterwork = masterwork,
                Icon = ProjectAssetIcons.RequireIcon("elven-branched-spear"),
                Race = BlueprintLibraryLookup.RequireExact<BlueprintRace>(
                    library, FavoredClassRaceIdentities.ForAncestry(
                        FavoredClassAncestry.Elf).RaceGuid, "native Elf race"),
                Description = "You inherit a masterwork elven branched spear. If you lack proficiency with elven branched spears, you gain it. If you’re already proficient, choose a +1 trait bonus on attacks of opportunity with elven branched spears or a +2 trait bonus on combat maneuver checks while wielding one.",
                ProficiencyDescription = "You gain proficiency with elven branched spears.",
                OpportunityDescription = "You gain a +1 trait bonus on attack rolls for attacks of opportunity with elven branched spears.",
                CombatManeuverDescription = "You gain a +2 trait bonus on combat maneuver checks while wielding an elven branched spear.",
                Proficient = () => CategoryProficient(category),
                NotProficient = () => CategoryNotProficient(category),
                ProficiencyGrant = () => CategoryGrant(category)
            });
        }

        private static HeirloomWeaponBlueprintSet Register(
            BlueprintRegistry registry, Spec spec)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            if (spec.Masterwork == null || spec.Masterwork.Type == null ||
                !spec.Masterwork.Type.Category.Equals(spec.Category) ||
                spec.Icon == null)
                throw new ArgumentException("The masterwork " +
                    spec.DisplayName + " heirloom donor is invalid.");
            string symbol = SymbolPrefix + spec.Key + ".";

            BlueprintFeature hidden = registry.Register<BlueprintFeature>(
                symbol + "CombatManeuverBonus", () =>
                {
                    var bonus = Component<AddStatBonus>(spec, "AdditionalCmb");
                    bonus.Stat = StatType.AdditionalCMB;
                    bonus.Value = 2;
                    bonus.Descriptor = ModifierDescriptor.Trait;
                    BlueprintFeature feature = CreateFeature(spec,
                        "CmbBonusFeature", "CMB Bonus",
                        spec.CombatManeuverDescription, null, bonus);
                    feature.Groups = Array.Empty<FeatureGroup>();
                    feature.HideInUI = true;
                    feature.HideInCharacterSheetAndLevelUp = true;
                    return feature;
                });
            BlueprintFeature proficiency = registry.Register<BlueprintFeature>(
                symbol + "Proficiency", () =>
                {
                    var components = new List<BlueprintComponent>
                        { Named(spec.NotProficient(), spec, "NotProficient") };
                    if (spec.ProficiencyGrant != null)
                        components.Add(Named(spec.ProficiencyGrant(), spec,
                            "ProficiencyGrant"));
                    return CreateFeature(spec, "Proficiency", "Proficiency",
                        spec.ProficiencyDescription, spec.Icon,
                        components.ToArray());
                });
            BlueprintFeature opportunity = registry.Register<BlueprintFeature>(
                symbol + "AttackOfOpportunity", () =>
                {
                    var bonus = Component<HeirloomWeaponOpportunityBonus>(spec,
                        "AooBonus");
                    bonus.Category = spec.Category;
                    return CreateFeature(spec, "AooBonus",
                        "Attacks of Opportunity", spec.OpportunityDescription,
                        spec.Icon, Named(spec.Proficient(), spec,
                            "Aoo_Proficient"), bonus);
                });
            BlueprintFeature combatManeuver = registry.Register<BlueprintFeature>(
                symbol + "CombatManeuver", () =>
                {
                    var carrier = Component<HeirloomWeaponCombatManeuverCarrier>(
                        spec, "CmbCarrier");
                    carrier.Category = spec.Category;
                    carrier.Feature = hidden;
                    return CreateFeature(spec, "CmbBonus", "Combat Maneuvers",
                        spec.CombatManeuverDescription, spec.Icon,
                        Named(spec.Proficient(), spec, "Cmb_Proficient"),
                        carrier);
                });
            BlueprintFeatureSelection selection = registry.Register<
                BlueprintFeatureSelection>(symbol + "Selection", () =>
                    CreateSelection(spec));
            selection.AllFeatures = new[]
                { proficiency, opportunity, combatManeuver };
            var noDuplicate = Component<PrerequisiteNoFeature>(spec,
                "NoDuplicate");
            noDuplicate.Feature = selection;
            noDuplicate.Group = Prerequisite.GroupType.All;
            selection.ComponentsArray = selection.ComponentsArray.Concat(
                new BlueprintComponent[] { noDuplicate }).ToArray();

            var set = new HeirloomWeaponBlueprintSet(spec.Key, selection,
                proficiency, opportunity, combatManeuver, hidden);
            Validate(set, spec);
            return set;
        }

        private static void Validate(HeirloomWeaponBlueprintSet set, Spec spec)
        {
            BlueprintComponent[] components = set.Selection.ComponentsArray;
            AddStartingEquipment starting = components
                .OfType<AddStartingEquipment>().Single();
            PrerequisiteHeirloomRace[] races = components
                .OfType<PrerequisiteHeirloomRace>().ToArray();
            // FavoredClassTraitResolver requires exactly three choices on
            // every selection in the Equipment Trait list it will join.
            if (set.Selection.AllFeatures.Length != 3 ||
                !set.Selection.Groups.Contains(FeatureGroup.Trait) ||
                !set.Selection.HideInCharacterSheetAndLevelUp ||
                starting.BasicItems.Length != 1 ||
                !ReferenceEquals(starting.BasicItems[0], spec.Masterwork) ||
                races.Length != (spec.Race == null ? 0 : 1) ||
                races.Any(value => !ReferenceEquals(value.Race, spec.Race)) ||
                set.Proficiency.ComponentsArray.OfType<AddProficiencies>()
                    .Count() != (spec.ProficiencyGrant == null ? 0 : 1))
                throw new InvalidOperationException("Heirloom Weapon (" +
                    spec.DisplayName + ") structure is invalid.");
        }

        private static BlueprintFeatureSelection CreateSelection(Spec spec)
        {
            var selection = ScriptableObject.CreateInstance<
                BlueprintFeatureSelection>();
            var starting = Component<AddStartingEquipment>(spec,
                "StartingEquipment");
            starting.BasicItems = new BlueprintItem[] { spec.Masterwork };
            starting.CategoryItems = Array.Empty<WeaponCategory>();
            starting.RestrictedByClass = Array.Empty<BlueprintCharacterClass>();
            var components = new List<BlueprintComponent> { starting };
            if (spec.Race != null)
            {
                var race = Component<PrerequisiteHeirloomRace>(spec, "Race");
                race.Race = spec.Race;
                components.Add(race);
            }
            Configure(selection, spec, "Selection", string.Empty,
                spec.Description, spec.Icon, components.ToArray());
            selection.HideInCharacterSheetAndLevelUp = true;
            selection.Features = Array.Empty<BlueprintFeature>();
            selection.AllFeatures = Array.Empty<BlueprintFeature>();
            return selection;
        }

        private static BlueprintFeature CreateFeature(Spec spec, string suffix,
            string choice, string description, Sprite icon,
            params BlueprintComponent[] components)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            Configure(feature, spec, suffix, " (" + choice + ")", description,
                icon, components);
            return feature;
        }

        private static void Configure(BlueprintFeature feature, Spec spec,
            string suffix, string choice, string description, Sprite icon,
            BlueprintComponent[] components)
        {
            feature.name = "KMG_HeirloomWeapon_" + spec.Key + "_" + suffix;
            feature.Ranks = 1;
            feature.HideInUI = false;
            feature.IsClassFeature = false;
            feature.Groups = new[] { FeatureGroup.Trait };
            feature.ComponentsArray = components;
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create(feature.name + ".Name",
                    "Heirloom Weapon: " + spec.DisplayName + choice),
                LocalizationService.Create(feature.name + ".Description",
                    description), icon);
        }

        private static Prerequisite KatanaPrerequisite(bool proficient)
        {
            var value = ScriptableObject.CreateInstance<
                PrerequisiteHeirloomKatanaProficiency>();
            value.Proficient = proficient;
            return value;
        }

        private static Prerequisite CategoryProficient(WeaponCategory category)
        {
            var value = ScriptableObject.CreateInstance<
                PrerequisiteProficiency>();
            value.WeaponProficiencies = new[] { category };
            value.ArmorProficiencies = Array.Empty<ArmorProficiencyGroup>();
            return value;
        }

        private static Prerequisite CategoryNotProficient(
            WeaponCategory category)
        {
            var value = ScriptableObject.CreateInstance<
                PrerequisiteNotProficient>();
            value.WeaponProficiencies = new[] { category };
            value.ArmorProficiencies = Array.Empty<ArmorProficiencyGroup>();
            return value;
        }

        private static BlueprintComponent CategoryGrant(WeaponCategory category)
        {
            var value = ScriptableObject.CreateInstance<AddProficiencies>();
            value.RaceRestriction = null;
            value.WeaponProficiencies = new[] { category };
            value.ArmorProficiencies = Array.Empty<ArmorProficiencyGroup>();
            return value;
        }

        private static T Component<T>(Spec spec, string suffix)
            where T : BlueprintComponent
        {
            return (T)Named(ScriptableObject.CreateInstance<T>(), spec, suffix);
        }

        private static BlueprintComponent Named(BlueprintComponent component,
            Spec spec, string suffix)
        {
            component.name = "$KMG_Heirloom" + spec.Key + "_" + suffix;
            return component;
        }

        private sealed class Spec
        {
            internal string Key;
            internal string DisplayName;
            internal WeaponCategory Category;
            internal BlueprintItemWeapon Masterwork;
            internal Sprite Icon;
            internal BlueprintRace Race;
            internal string Description;
            internal string ProficiencyDescription;
            internal string OpportunityDescription;
            internal string CombatManeuverDescription;
            internal Func<Prerequisite> Proficient;
            internal Func<Prerequisite> NotProficient;
            /// <summary>Null when the choice itself is the training.</summary>
            internal Func<BlueprintComponent> ProficiencyGrant;
        }
    }
}
