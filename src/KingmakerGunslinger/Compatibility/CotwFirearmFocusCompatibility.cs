using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Feats;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Call of the Wild's Ranged Study asks for Weapon Focus with any of its listed ranged weapon categories. A firearm's
    /// Weapon Focus stores the firearm itself instead of a category, so it never matched. One more alternative is added to
    /// that "one of" group; Studied Combat and the Cryptid Scholar exclusion stay required. The feat's own bonuses already
    /// cover every ranged attack and are not touched. Nothing happens without Call of the Wild.
    /// </summary>
    internal static class CotwFirearmFocusCompatibility
    {
        private const string InvestigatorType = "CallOfTheWild.Investigator";
        private const string RangedStudyField = "ranged_study";
        private static ModContext _context;

        internal static string Status { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        // Call of the Wild builds its feats while the library loads, so they exist once this mod's own are ready.
        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            Status = BlueprintBootstrap.IsFailed ? "blocked" :
                !_context.FeatureModules.Active.Gunslinger ? "module-off" : Apply(_context);
        }

        private static string Apply(ModContext context)
        {
            try
            {
                Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(value => value.GetName().Name == "CallOfTheWild").ToArray();
                if (matches.Length == 0) return "absent";
                if (matches.Length != 1) throw new InvalidOperationException("Ambiguous CotW assembly.");
                BlueprintFeature study = Feature(matches[0], InvestigatorType, RangedStudyField);
                AddAlternative(study);
                context.Logger.Info("cotw-firearm-focus", "ranged-study.included", "feat=" + study.name);
                return "ready";
            }
            catch (Exception exception)
            {
                context.Logger.Failure("cotw-firearm-focus", "ranged-study.refused",
                    "Call of the Wild's Ranged Study was left unchanged; a firearm's Weapon Focus does not qualify for it.", exception);
                return "incompatible";
            }
        }

        internal static BlueprintFeature Feature(Assembly provider, string typeName, string fieldName)
        {
            Type type = provider.GetType(typeName, false);
            FieldInfo field = type == null ? null : type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var feature = field == null ? null : field.GetValue(null) as BlueprintFeature;
            if (feature == null) throw new MissingFieldException(typeName, fieldName);
            return feature;
        }

        /// <summary>Adds the firearm alternative beside the feat's own "any of these Weapon Focuses" entries.</summary>
        internal static void AddAlternative(BlueprintFeature feature)
        {
            BlueprintParametrizedFeature focus = NativeFirearmFeatIntegration.WeaponFocus;
            if (focus == null) throw new InvalidOperationException("Firearm Weapon Focus is not available.");
            BlueprintComponent[] source = feature.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            if (source.OfType<PrerequisiteFirearmWeaponFocus>().Any()) return;
            if (!source.OfType<PrerequisiteParametrizedFeature>().Any(value => ReferenceEquals(value.Feature, focus) &&
                    value.ParameterType == FeatureParameterType.WeaponCategory && value.Group == Prerequisite.GroupType.Any))
                throw new InvalidOperationException(feature.name + " no longer asks for any one of several Weapon Focuses.");
            var alternative = ScriptableObject.CreateInstance<PrerequisiteFirearmWeaponFocus>();
            alternative.name = "$KMG_FirearmWeaponFocus_" + feature.name;
            alternative.Feature = focus;
            alternative.Group = Prerequisite.GroupType.Any;
            feature.ComponentsArray = source.Concat(new BlueprintComponent[] { alternative }).ToArray();
        }
    }

    /// <summary>Weapon Focus with any firearm, as one alternative among a feat's Weapon Focus prerequisites.</summary>
    public sealed class PrerequisiteFirearmWeaponFocus : Prerequisite
    {
        public BlueprintParametrizedFeature Feature;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            // Like the game's own weapon prerequisite: a pick nested under this very selection does not count for it.
            if (selectionState != null && selectionState.IsSelectedInChildren(Feature)) return false;
            return NativeFirearmFeatIntegration.OwnsAny(unit, Feature);
        }

        public override string GetUIText()
        {
            return (Feature == null ? string.Empty : Feature.Name) + " (" + string.Join(", ",
                OfficialFirearmSupport.Kinds.Select(kind => kind.ToString()).ToArray()) + ")";
        }
    }
}
