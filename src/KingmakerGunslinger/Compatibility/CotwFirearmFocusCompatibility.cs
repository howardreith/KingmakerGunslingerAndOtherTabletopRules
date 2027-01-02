using System;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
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
        private const string RangedStudyGuid = "c1870dbc704644a69ecc2e3bfed180cc";
        // Every ranged Weapon Focus group of the provider lists these; no other Weapon Focus group does.
        private static readonly WeaponCategory[] RangedGroup =
        {
            WeaponCategory.Longbow, WeaponCategory.Shortbow, WeaponCategory.LightCrossbow, WeaponCategory.HeavyCrossbow
        };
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
                string state;
                Assembly provider = OptionalProvider.Find("CallOfTheWild", out state);
                if (provider == null) return state;
                BlueprintFeature study = Feature(provider, InvestigatorType, RangedStudyField, RangedStudyGuid);
                AddAlternative(study, new[] { Feature(provider, InvestigatorType, "studied_combat", null) }, new StatType[0], true);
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

        /// <summary>The provider's own live feature: the one its field holds, registered under its own identity.</summary>
        internal static BlueprintFeature Feature(Assembly provider, string typeName, string fieldName, string guid)
        {
            Type type = provider.GetType(typeName, false);
            FieldInfo field = type == null ? null : type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var feature = field == null ? null : field.GetValue(null) as BlueprintFeature;
            if (feature == null) throw new MissingFieldException(typeName, fieldName);
            if (guid != null && feature.AssetGuid != guid ||
                !ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(feature.AssetGuid), feature))
                throw new InvalidOperationException(feature.name + " is not the registered feature this support was made for.");
            return feature;
        }

        /// <summary>
        /// Adds the firearm alternative beside the feat's own "any of these ranged Weapon Focuses" entries, once. The feat is
        /// refused unless that group is exactly the provider's and every other requirement is still there: the
        /// <paramref name="features"/> and <paramref name="stats"/> it needs and, where expected, an excluded archetype.
        /// </summary>
        internal static void AddAlternative(BlueprintFeature feature, BlueprintFeature[] features, StatType[] stats, bool excludesArchetype)
        {
            BlueprintParametrizedFeature focus = FirearmFeatOwnership.WeaponFocus;
            if (focus == null) throw new InvalidOperationException("Firearm Weapon Focus is not available.");
            BlueprintComponent[] source = feature.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            Prerequisite[] needed = source.OfType<Prerequisite>().Where(value => value.Group == Prerequisite.GroupType.All).ToArray();
            if (!features.All(value => needed.OfType<PrerequisiteFeature>().Any(other => ReferenceEquals(other.Feature, value))) ||
                !stats.All(value => needed.OfType<PrerequisiteStatValue>().Any(other => other.Stat == value)) ||
                excludesArchetype && !needed.OfType<PrerequisiteNoArchetype>().Any())
                throw new InvalidOperationException(feature.name + " no longer has its other requirements.");
            Prerequisite[] any = source.OfType<Prerequisite>().Where(value => value.Group == Prerequisite.GroupType.Any).ToArray();
            int included = any.OfType<PrerequisiteFirearmWeaponFocus>().Count(value => ReferenceEquals(value.Feature, focus));
            PrerequisiteParametrizedFeature[] ranged = any.OfType<PrerequisiteParametrizedFeature>().Where(value =>
                ReferenceEquals(value.Feature, focus) && value.ParameterType == FeatureParameterType.WeaponCategory).ToArray();
            if (ranged.Length + included != any.Length || included > 1)
                throw new InvalidOperationException(feature.name + " has alternatives from elsewhere; another firearm choice could be a duplicate.");
            if (!RangedGroup.All(category => ranged.Any(value => value.WeaponCategory == category)))
                throw new InvalidOperationException(feature.name + " no longer asks for any one of the ranged Weapon Focuses.");
            if (included == 1) return;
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
            return FirearmFeatOwnership.OwnsAny(unit, Feature);
        }

        public override string GetUIText()
        {
            return (Feature == null ? string.Empty : Feature.Name) + " (" + string.Join(", ",
                EarlyFirearmFamily.Playable.Select(kind => EarlyFirearmFamily.DisplayName(kind)).ToArray()) + ")";
        }
    }
}
