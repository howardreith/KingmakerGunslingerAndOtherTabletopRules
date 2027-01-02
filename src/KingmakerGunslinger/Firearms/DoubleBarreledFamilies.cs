using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Classes;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.GunChemist;
using UnityEngine;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The double-barreled pistol and the double-barreled musket as weapons of their own: item, weapon type, Gun Training,
    /// Weapon Focus and Rapid Reload. Every choice is looked up by its exact kind. They join the released selections after
    /// all ten identities exist, so a failure leaves the three released choices as they are.
    /// </summary>
    internal sealed class DoubleBarreledFamily
    {
        internal FirearmKind Kind;
        internal ProductionFirearmBlueprintEntry Weapon;
        internal BlueprintFeature Training;
        internal BlueprintFeature Focus;
        internal BlueprintFeature RapidReload;
        /// <summary>Ordinary and Reliable +1 to +5.</summary>
        internal ProgressionWeaponBlueprintEntry[] Magic;
        internal BlueprintItemWeapon PlusOne { get { return Magic.Single(value => value.Spec.ActualEnhancement == 1 && !value.Spec.Reliable).Item; } }
    }

    internal static class DoubleBarreledFamilies
    {
        private static DoubleBarreledFamily[] _families = new DoubleBarreledFamily[0];
        private static bool _offered;

        internal static DoubleBarreledFamily[] All { get { return _families; } }

        internal static DoubleBarreledFamily Of(FirearmKind kind) { return _families.SingleOrDefault(value => value.Kind == kind); }

        internal static DoubleBarreledFamily[] Register(BlueprintRegistry registry, LibraryScriptableObject library)
        {
            return DoubleBarreledCatalog.Kinds.Select(kind =>
            {
                DoubleBarreledFamily family = new DoubleBarreledFamily { Kind = kind };
                family.Weapon = ProductionFirearmBlueprints.RegisterDoubleBarreled(registry, library, DoubleBarreledCatalog.Spec(kind),
                    DoubleBarreledCatalog.WeaponTypeSymbol(kind), DoubleBarreledCatalog.ItemSymbol(kind));
                family.Training = registry.Register(DoubleBarreledCatalog.TrainingSymbol(kind), () => CreateTraining(kind));
                family.Focus = registry.Register(DoubleBarreledCatalog.FocusSymbol(kind), () => CreateFocus(kind, family.Weapon));
                family.RapidReload = registry.Register(DoubleBarreledCatalog.RapidReloadSymbol(kind), () => CreateRapidReload(kind, family.Weapon));
                return family;
            }).ToArray();
        }

        /// <summary>Offers the finished families. With the Gunslinger module off they stay known, so a save that holds them
        /// loads, but no list offers them.</summary>
        internal static void Publish(DoubleBarreledFamily[] families, bool offered)
        {
            GunTrainingBlueprintSet training = BlueprintBootstrap.GunslingerClass.GunTraining;
            FirearmFeatBlueprintSet feats = BlueprintBootstrap.FirearmFeats;
            BlueprintFeature[] rapid = families.Select(value => value.RapidReload).ToArray();
            _families = families;
            _offered = offered;
            DoubleBarreledFeats.Configure(offered);
            if (!offered) return;
            Append(training.Selection, families.Select(value => value.Training).ToArray());
            BlueprintUnitFactAccess access = BlueprintUnitFactAccess.Resolve();
            access.SetDescription(training.Selection, LocalizationService.Create("KMG.GunTraining.Selection.Description.FiveKinds", DoubleBarreledCatalog.TrainingText));
            Append(feats.RapidReload, rapid);
            access.SetDescription(feats.RapidReload, LocalizationService.Create("KMG.Feats.Rapid Reload.Description.FiveKinds", DoubleBarreledCatalog.RapidReloadText));
            OfferRepeatFire(GunChemistRuntime.Blueprints);
        }

        /// <summary>Repeat Fire offers the same firearms as Rapid Reload. The Gun Chemist registers after these firearms and asks
        /// again then, so the order of the two does not matter.</summary>
        internal static void OfferRepeatFire(GunChemistBlueprintSet chemist)
        {
            if (chemist == null || _families.Length == 0 || !_offered) return;
            BlueprintFeature[] rapid = _families.Select(value => value.RapidReload)
                .Where(value => !chemist.RepeatFire.AllFeatures.Contains(value)).ToArray();
            if (rapid.Length == 0) return;
            // Before the alternative combat feat, which stays last.
            chemist.RepeatFire.Features = InsertBefore(chemist.RepeatFire.Features, chemist.RepeatFireCombatFeat, rapid);
            chemist.RepeatFire.AllFeatures = InsertBefore(chemist.RepeatFire.AllFeatures, chemist.RepeatFireCombatFeat, rapid);
            foreach (PrerequisiteFeaturesFromList holds in chemist.RepeatFireCombatFeat.ComponentsArray.OfType<PrerequisiteFeaturesFromList>())
                holds.Features = holds.Features.Concat(rapid).ToArray();
        }

        private static void Append(BlueprintFeatureSelection selection, BlueprintFeature[] added)
        {
            selection.Features = selection.Features.Concat(added).ToArray();
            selection.AllFeatures = selection.AllFeatures.Concat(added).ToArray();
        }

        private static BlueprintFeature[] InsertBefore(BlueprintFeature[] source, BlueprintFeature last, BlueprintFeature[] added)
        {
            return source.Where(value => !ReferenceEquals(value, last)).Concat(added).Concat(new[] { last }).ToArray();
        }

        private static BlueprintFeature CreateTraining(FirearmKind kind)
        {
            string name = EarlyFirearmFamily.DisplayName(kind);
            BlueprintFeature feature = Create("KMG_GunTraining_" + kind, true);
            var damage = ScriptableObject.CreateInstance<GunTrainingDamage>();
            damage.name = "$KMG_GunTraining_Damage_" + kind;
            damage.Kind = kind;
            feature.ComponentsArray = new BlueprintComponent[] { damage };
            Configure(feature, "KMG.GunTraining." + kind, "Gun Training: " + name,
                "Add your Dexterity modifier to damage when firing a " + name.ToLowerInvariant() +
                ". While it is Broken, its misfire value increases by 2 instead of 4.");
            return feature;
        }

        /// <summary>The value the game's own weapon feats store for this firearm. No character ever holds it by itself.</summary>
        private static BlueprintFeature CreateFocus(FirearmKind kind, ProductionFirearmBlueprintEntry weapon)
        {
            BlueprintFeature feature = Create("KMG_WeaponFocus_" + kind, false);
            feature.HideInUI = true;
            feature.ComponentsArray = new BlueprintComponent[] { Proficiency(kind, weapon) };
            Configure(feature, "KMG.Feats.WeaponFocus" + kind, "Weapon Focus (" + EarlyFirearmFamily.DisplayName(kind) + ")",
                DoubleBarreledFeats.Describe(0, kind));
            return feature;
        }

        private static BlueprintFeature CreateRapidReload(FirearmKind kind, ProductionFirearmBlueprintEntry weapon)
        {
            string name = EarlyFirearmFamily.DisplayName(kind);
            BlueprintFeature feature = Create("KMG_RapidReload_" + kind, false);
            feature.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
            feature.ComponentsArray = new BlueprintComponent[] { Proficiency(kind, weapon) };
            Configure(feature, "KMG.Feats.RapidReload" + kind, "Rapid Reload (" + name + ")",
                "You can reload one barrel of a " + name.ToLowerInvariant() + " as a " +
                (kind == FirearmKind.DoubleBarreledPistol ? "move" : "standard") + " action.");
            return feature;
        }

        private static BlueprintFeature Create(string name, bool classFeature)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = name;
            feature.Ranks = 1;
            feature.IsClassFeature = classFeature;
            feature.Groups = Array.Empty<FeatureGroup>();
            return feature;
        }

        private static void Configure(BlueprintFeature feature, string key, string name, string description)
        {
            BlueprintUnitFactAccess.Resolve().Configure(feature, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description), null);
        }

        private static PrerequisiteFirearmProficiency Proficiency(FirearmKind kind, ProductionFirearmBlueprintEntry weapon)
        {
            var prerequisite = ScriptableObject.CreateInstance<PrerequisiteFirearmProficiency>();
            prerequisite.name = "$KMG_Proficiency_" + kind;
            prerequisite.FullProficiency = weapon.FirearmProficiency;
            prerequisite.OneHandedProficiency = weapon.OneHandedProficiency;
            prerequisite.TwoHandedProficiency = weapon.TwoHandedProficiency;
            prerequisite.Kind = kind;
            return prerequisite;
        }

        internal static bool IsProficient(UnitDescriptor unit, DoubleBarreledFamily family)
        {
            return family.Focus.ComponentsArray.OfType<PrerequisiteFirearmProficiency>().Single().Check(null, unit, null);
        }
    }
}
