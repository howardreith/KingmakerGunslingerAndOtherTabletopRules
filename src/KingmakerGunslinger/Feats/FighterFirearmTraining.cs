using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.BodyguardFeats;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// The Fighter's Weapon Training (Firearms), an ordinary member of the game's weapon training group. The two native
    /// selections offer and advance it, and Gloves of Dueling raise its rank, exactly as they do for the other groups.
    /// Only the question "does this weapon belong?" is ours. Runs once on the first update, after every mod's library work.
    /// The feature is always registered, so a save that holds it always loads. It is a new choice only with the Gunslinger
    /// module on. A character who has it can raise it either way, or the level 9, 13 and 17 advance would be lost.
    /// </summary>
    internal static class FighterFirearmTraining
    {
        internal const string Symbol = "KMG.Feats.FighterWeaponTrainingFirearms";
        internal const string SelectionGuid = "b8cecf4e5e464ad41b79d5b42b76b399";
        internal const string RankUpSelectionGuid = "5f3cc7b9a46b880448275763fe70c0b0";
        internal const string CrossbowsGuid = "9cdfc2a236ee6d349ad6d8a2170477d5";
        private const string TwoHandedTrainingGuid = "88da2a5dfc505054f933bb81014e864f";
        private const string Phase = "fighter-firearms";
        private static ModContext _context;

        internal static string Status { get; private set; } = "pending";
        internal static BlueprintFeature Feature { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "blocked: core blueprint initialization failed";
                return;
            }
            try
            {
                Status = Initialize(BlueprintBootstrap.Library);
                _context.Logger.Info(Phase, "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure(Phase, "initialize.failed",
                    "Weapon Training (Firearms) is not offered. The other weapon groups are unchanged.", exception);
            }
        }

        private static string Initialize(LibraryScriptableObject library)
        {
            var donor = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, CrossbowsGuid, "native Weapon Training (Crossbows)");
            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
            // The game's own groups have no icon; the choice between them has one.
            var selection = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, SelectionGuid, "native Weapon Training selection");
            try { Feature = registry.Register(Symbol, () => Create(donor, selection.Icon)); }
            catch
            {
                registry.RollbackAll();
                throw;
            }
            MethodInfo rank = typeof(UnitPartWeaponTraining).GetMethod("GetWeaponRank", BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.DeclaredOnly, null, new[] { typeof(ItemEntityWeapon) }, null);
            if (rank == null || rank.ReturnType != typeof(int))
                throw new MissingMethodException(typeof(UnitPartWeaponTraining).FullName, "GetWeaponRank");
            // The same answer as the Call of the Wild separation gives, so it does not matter which of the two runs last.
            var last = new HarmonyMethod(typeof(FighterFirearmTraining).GetMethod("AfterGetWeaponRank", BindingFlags.Static | BindingFlags.NonPublic));
            last.prioritiy = Priority.Last;
            _context.Harmony.Patch(rank, null, last, null);
            bool moduleOn = _context.FeatureModules.Active.Gunslinger;
            // The level-up screen then leaves it out for everybody who cannot raise it.
            if (!moduleOn) Feature.HideNotAvailibleInUI = true;
            Publish(library, Feature, moduleOn, null);
            return moduleOn ? "offered" : "registered;module-off;advance-only";
        }

        private static BlueprintFeature Create(BlueprintFeature donor, Sprite icon)
        {
            if (donor.Groups == null || !donor.Groups.Contains(FeatureGroup.WeaponTraining) || donor.Ranks < 2)
                throw new InvalidOperationException("The native weapon training group does not have its known shape.");
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_WeaponTrainingFirearms";
            feature.Ranks = donor.Ranks;
            feature.Groups = donor.Groups.ToArray();
            feature.IsClassFeature = donor.IsClassFeature;
            feature.ReapplyOnLevelUp = donor.ReapplyOnLevelUp;
            feature.HideInUI = donor.HideInUI;
            var bonus = ScriptableObject.CreateInstance<FirearmWeaponTrainingBonus>();
            bonus.name = "$KMG_WeaponTrainingFirearms_Bonus";
            var training = ScriptableObject.CreateInstance<WeaponTraining>();
            training.name = "$KMG_WeaponTrainingFirearms_Training";
            feature.ComponentsArray = new BlueprintComponent[] { bonus, training };
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.Feat.FighterWeaponTrainingFirearms.Name", "Weapon Training (Firearms)"),
                LocalizationService.Create("KMG.Feat.FighterWeaponTrainingFirearms.Description",
                    "You gain your weapon training bonus on attack and damage rolls with pistols, muskets, blunderbusses and both double-barreled firearms. " +
                    "This training grants no proficiency. Firing still requires class grit or Alchemical Ordnance."), icon);
            return feature;
        }

        /// <summary>Adds the choice to the native "new group" and "raise a group" selections, both or neither. With the module
        /// off it goes only to the second, which the game itself limits to groups the character already has.</summary>
        internal static void Publish(LibraryScriptableObject library, BlueprintFeature feature, bool moduleOn, Action<int> beforeWrite)
        {
            BlueprintFeatureSelection[] selections = FirearmWeaponGroupPolicy.Selections(moduleOn, SelectionGuid, RankUpSelectionGuid)
                .Select(guid => BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, guid, "native Weapon Training selection " + guid)).ToArray();
            if (!moduleOn && selections.Any(value => value.Mode != SelectionMode.OnlyRankUp))
                throw new InvalidOperationException("The native advancement selection is no longer limited to groups the character has.");
            BodyguardFeatPublicationTransaction<BlueprintFeature>.Publish(selections.Select(selection =>
                new BodyguardPublicationSurface<BlueprintFeature>("weapon-training." + selection.AssetGuid, () => selection.AllFeatures,
                    value => selection.AllFeatures = value)).ToArray(),
                new[] { feature }, value => value.AssetGuid, value => value.Name ?? string.Empty, beforeWrite);
        }

        internal static bool Covers(ItemEntityWeapon weapon)
        {
            FirearmKind kind;
            bool marked = NativeFirearmFeatIntegration.TryWeaponKind(weapon, out kind);
            return marked && FirearmWeaponGroupPolicy.Covers(true, IsDevelopmentItem(weapon.Blueprint), kind, weapon.Blueprint.IsRanged,
                FirearmCrossbowFeatIsolation.IsMeleeStandIn(weapon.Blueprint));
        }

        /// <summary>The one registered firearm that is only a diagnostic, by its item and by its weapon type.</summary>
        private static bool IsDevelopmentItem(BlueprintItemWeapon blueprint)
        {
            return ReferenceEquals(blueprint, BlueprintBootstrap.TestMusketItem) ||
                blueprint.Type != null && ReferenceEquals(blueprint.Type, BlueprintBootstrap.TestMusketWeaponType);
        }

        /// <summary>The training rank for any firearm, for the game's own query and for Call of the Wild's additions to it.</summary>
        internal static int RankOf(UnitPartWeaponTraining part, ItemEntityWeapon weapon, int found)
        {
            if (part == null || weapon == null || !FirearmCrossbowFeatIsolation.IsFirearm(weapon)) return found;
            Fact own = part.WeaponTrainings.FirstOrDefault(value => value != null && Feature != null && ReferenceEquals(value.Blueprint, Feature));
            Fact club = weapon.Blueprint.IsMelee && weapon.Blueprint.IsTwoHanded
                ? part.Owner.GetFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TwoHandedTrainingGuid)) : null;
            return FirearmWeaponGroupPolicy.Rank(true, Covers(weapon), found, own == null ? 0 : own.GetRank(), club == null ? 0 : club.GetRank());
        }

        private static void AfterGetWeaponRank(UnitPartWeaponTraining __instance, ItemEntityWeapon __0, ref int __result)
        {
            __result = RankOf(__instance, __0, __result);
        }
    }

    /// <summary>+1 attack and weapon damage per rank with a covered firearm, added the way the native group bonuses are.</summary>
    [AllowedOn(typeof(BlueprintUnitFact))]
    internal sealed class FirearmWeaponTrainingBonus : OwnedGameLogicComponent<UnitDescriptor>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>, IInitiatorRulebookHandler<RuleCalculateWeaponStats>
    {
        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            if (FighterFirearmTraining.Covers(evt.Weapon)) evt.AddBonus(Fact.GetRank(), Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (FighterFirearmTraining.Covers(evt.Weapon))
                evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(Fact.GetRank(), this, ModifierDescriptor.None));
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }
}
