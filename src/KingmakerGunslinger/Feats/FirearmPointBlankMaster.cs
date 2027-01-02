using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// The game's own Point-Blank Master, offered for firearms. A firearm pick is that feat with the firearm's parameter, so
    /// it needs no blueprint of its own. The feat's native Prerequisite is Weapon Specialization, which the game compares with
    /// the same parameter: only a firearm the character is specialized in can be taken. Before that the game asks whether the
    /// feat may be opened at all, which needs Weapon Specialization with some ranged weapon; a specialized firearm counts there.
    /// </summary>
    internal static class FirearmPointBlankMaster
    {
        internal const string NativeGuid = "05a3b543b0a0a0346a5061e90f293f0b";
        private const string WeaponSpecializationGuid = "31470b17e8446ae4ea0dacd6c5817d86";
        private static ModContext _context;
        private static BlueprintParametrizedFeature _native;

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            context.ModEntry.OnUpdate += Update;
        }

        // The firearm parameters exist once this mod's own blueprints are ready, which is before any save can be loaded.
        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            if (BlueprintBootstrap.IsFailed) return;
            try
            {
                var native = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(NativeGuid);
                var specialization = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(WeaponSpecializationGuid);
                if (native == null || specialization == null || !ReferenceEquals(native.Prerequisite, specialization) ||
                    !NativeFirearmFeatIntegration.IsIntegrated(specialization))
                    throw new InvalidOperationException("Point-Blank Master no longer requires Weapon Specialization with the same weapon.");
                BlueprintComponent[] source = native.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                if (!source.OfType<FirearmFiringDoesNotProvoke>().Any())
                {
                    source = source.Select(value => AcceptFirearms(value, specialization)).ToArray();
                    var effect = UnityEngine.ScriptableObject.CreateInstance<FirearmFiringDoesNotProvoke>();
                    effect.name = "$KMG_FirearmPointBlankMaster";
                    native.ComponentsArray = source.Concat(new BlueprintComponent[] { effect }).ToArray();
                }
                _native = native;
            }
            catch (Exception exception)
            {
                _context.Logger.Failure("firearm-feats", "point-blank-master.refused",
                    "Point-Blank Master was left unchanged; it is not offered for firearms.", exception);
            }
        }

        // Only the feat's own "Weapon Specialization with a ranged weapon" is widened. Every other requirement stays as it is.
        private static BlueprintComponent AcceptFirearms(BlueprintComponent component, BlueprintParametrizedFeature specialization)
        {
            var ranged = component as PrerequisiteParametrizedWeaponSubcategory;
            if (ranged == null || ranged.GetType() != typeof(PrerequisiteParametrizedWeaponSubcategory) ||
                !ReferenceEquals(ranged.Feature, specialization) || ranged.SubCategory != WeaponSubCategory.Ranged) return component;
            var widened = UnityEngine.ScriptableObject.CreateInstance<PrerequisiteRangedOrFirearmSpecialization>();
            widened.name = ranged.name;
            widened.Group = ranged.Group;
            widened.HideInUI = ranged.HideInUI;
            widened.Feature = ranged.Feature;
            widened.SubCategory = ranged.SubCategory;
            return widened;
        }

        internal static bool Is(BlueprintParametrizedFeature feature)
        {
            return feature != null && ReferenceEquals(feature, _native);
        }

        /// <summary>Adds the firearms that Weapon Focus offers this character: the same names, letters, proficiency and module rules.</summary>
        internal static IEnumerable<FeatureUIData> Append(BlueprintParametrizedFeature feature, IEnumerable<FeatureUIData> source,
            UnitDescriptor unit = null)
        {
            BlueprintParametrizedFeature focus = Is(feature) ? FirearmFeatOwnership.WeaponFocus : null;
            if (focus == null) return source;
            FeatureUIData[] existing = (source ?? Enumerable.Empty<FeatureUIData>()).ToArray();
            var result = new List<FeatureUIData>(existing);
            foreach (FeatureUIData choice in DoubleBarreledFeats.Append(focus,
                NativeFirearmFeatIntegration.Append(focus, null, unit), unit))
            {
                FirearmKind kind;
                if (!DoubleBarreledFeats.TryKind(choice.Param, out kind) || existing.Any(value => value != null &&
                        !ReferenceEquals(value.Param, null) && ReferenceEquals(value.Param.Blueprint, choice.Param.Blueprint))) continue;
                result.Add(new FeatureUIData(feature, new FeatureParam(choice.Param.Blueprint), choice.Name, Description(kind), null,
                    choice.NameForAcronim));
            }
            return result.OrderBy(value => value == null ? string.Empty : value.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        private static string Description(FirearmKind kind)
        {
            return "Firing " + EarlyFirearmFamily.Plural(kind) +
                " does not provoke attacks of opportunity. Reloading and holstering still provoke as usual.";
        }
    }

    /// <summary>
    /// The game's "this feat with a ranged weapon" requirement, which also accepts it with a firearm. The game sorts weapons
    /// into subcategories by its own weapon categories, and a firearm choice has none.
    /// </summary>
    internal sealed class PrerequisiteRangedOrFirearmSpecialization : PrerequisiteParametrizedWeaponSubcategory
    {
        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (base.Check(selectionState, unit, state)) return true;
            // Like the game's own rule: a pick nested under this very selection does not count for it.
            if (selectionState != null && selectionState.IsSelectedInChildren(Feature)) return false;
            return FirearmFeatOwnership.OwnsAny(unit, Feature as BlueprintParametrizedFeature);
        }
    }

    /// <summary>
    /// Firing the selected firearm does not provoke. Only the shot's own attack roll is marked; reloading and holstering
    /// provoke through FirearmHandlingProvocation and keep their own rules.
    /// </summary>
    internal sealed class FirearmFiringDoesNotProvoke : ParametrizedFeatureComponent, IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            FirearmKind selected, actual;
            if (evt == null || (evt.AttackType != AttackType.Ranged && evt.AttackType != AttackType.RangedTouch) ||
                ReferenceEquals(Param, null) || !DoubleBarreledFeats.TryKind(Param, out selected) ||
                !NativeFirearmFeatIntegration.TryWeaponKind(evt.Weapon, out actual) || selected != actual) return;
            evt.DoNotProvokeAttacksOfOpportunity = true;
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "GetFullSelectionItems")]
    internal static class FirearmPointBlankMasterFullMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance, ref IEnumerable<FeatureUIData> __result)
        {
            __result = FirearmPointBlankMaster.Append(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "ExtractSelectionItems")]
    internal static class FirearmPointBlankMasterLevelUpMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance, UnitDescriptor beforeLevelUpUnit,
            UnitDescriptor previewUnit, ref IEnumerable<IFeatureSelectionItem> __result)
        {
            if (!FirearmPointBlankMaster.Is(__instance)) return;
            // Another mod's own entries stay where they are.
            __result = Compatibility.SelectionBoundaryPreservation.Merge(__result, value => value is FeatureUIData,
                understood => FirearmPointBlankMaster.Append(__instance, understood.Cast<FeatureUIData>(),
                    previewUnit ?? beforeLevelUpUnit).Cast<IFeatureSelectionItem>().ToArray());
        }
    }
}
