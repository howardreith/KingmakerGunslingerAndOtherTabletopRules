using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// The double-barreled firearms in the game's own weapon feats, beside the three released firearms: the same menus, the
    /// same saved parameter, the same bonuses, each only for its exact kind.
    /// </summary>
    internal static class DoubleBarreledFeats
    {
        private const string WeaponFocusGuid = "1e1f627d26ad36f43bbd26cc2bf8ac7e";
        private static readonly string[] Dependent = { "09c9e82965fb4334b984a1e9df3bd088", "31470b17e8446ae4ea0dacd6c5817d86",
            "7cf5edc65e785a24f9cf93af987d66b3", "f4201c85a991369408740c6888362e20" };
        private static readonly FirearmWeaponFeatEffect[] Effects = { FirearmWeaponFeatEffect.Attack, FirearmWeaponFeatEffect.Attack,
            FirearmWeaponFeatEffect.Damage, FirearmWeaponFeatEffect.Damage, FirearmWeaponFeatEffect.DoubleCriticalEdge };
        private static BlueprintParametrizedFeature[] _native = new BlueprintParametrizedFeature[0];
        private static bool _offered;

        internal static void Configure(bool offered)
        {
            BlueprintParametrizedFeature[] native = new[] { WeaponFocusGuid }.Concat(Dependent)
                .Select(guid => ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(guid)).ToArray();
            if (native.Any(value => value == null || !NativeFirearmFeatIntegration.IsIntegrated(value)))
                throw new InvalidOperationException("The game's weapon feats do not carry the released firearms.");
            for (int index = 0; index < native.Length; index++)
            {
                if (native[index].ComponentsArray.OfType<DoubleBarreledParametrizedBonus>().Any()) continue;
                var bonus = UnityEngine.ScriptableObject.CreateInstance<DoubleBarreledParametrizedBonus>();
                bonus.name = "$KMG_DoubleBarreledFirearms";
                bonus.Effect = Effects[index];
                native[index].ComponentsArray = native[index].ComponentsArray.Concat(new BlueprintComponent[] { bonus }).ToArray();
            }
            _native = native;
            _offered = offered;
        }

        /// <summary>The firearm a weapon feat was chosen for, released or double-barreled.</summary>
        internal static bool TryKind(FeatureParam parameter, out FirearmKind kind)
        {
            if (!ReferenceEquals(parameter, null) && NativeFirearmFeatIntegration.TryKind(parameter, out kind)) return true;
            return TryDoubleKind(parameter, out kind);
        }

        internal static bool TryDoubleKind(FeatureParam parameter, out FirearmKind kind)
        {
            DoubleBarreledFamily family = ReferenceEquals(parameter, null) || parameter.Blueprint == null ? null
                : DoubleBarreledFamilies.All.SingleOrDefault(value => ReferenceEquals(value.Focus, parameter.Blueprint));
            kind = family == null ? default(FirearmKind) : family.Kind;
            return family != null;
        }

        /// <summary>The released wording of this feat with this firearm's name in it.</summary>
        internal static string Describe(int feat, FirearmKind kind)
        {
            return FirearmFeatBlueprints.WeaponDescription(feat, FirearmKind.Pistol)
                .Replace(FirearmFeatBlueprints.Plural(FirearmKind.Pistol), EarlyFirearmFamily.Plural(kind));
        }

        internal static IEnumerable<FeatureUIData> Append(BlueprintParametrizedFeature feature, IEnumerable<FeatureUIData> source,
            UnitDescriptor unit = null)
        {
            int feat = Array.IndexOf(_native, feature);
            if (!_offered || feat < 0) return source;
            FeatureUIData[] existing = (source ?? Enumerable.Empty<FeatureUIData>()).ToArray();
            var result = new List<FeatureUIData>(existing);
            foreach (DoubleBarreledFamily family in DoubleBarreledFamilies.All)
            {
                if (unit != null && !DoubleBarreledFamilies.IsProficient(unit, family) || existing.Any(value => value != null &&
                        !ReferenceEquals(value.Param, null) && ReferenceEquals(value.Param.Blueprint, family.Focus))) continue;
                string letter;
                FirearmNativeMonogramPolicy.TryLetter(family.Kind, true, false, out letter);
                result.Add(new FeatureUIData(feature, new FeatureParam(family.Focus), EarlyFirearmFamily.DisplayName(family.Kind),
                    Describe(feat, family.Kind), null, letter));
            }
            return result.OrderBy(value => value == null ? string.Empty : value.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
    }

    internal sealed class DoubleBarreledParametrizedBonus : ParametrizedFeatureComponent,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>, IInitiatorRulebookHandler<RuleCalculateWeaponStats>
    {
        public FirearmWeaponFeatEffect Effect;

        private bool Applies(ItemEntityWeapon weapon)
        {
            FirearmKind selected, actual;
            return DoubleBarreledFeats.TryDoubleKind(Param, out selected) &&
                NativeFirearmFeatIntegration.TryWeaponKind(weapon, out actual) && selected == actual;
        }

        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            if (Effect == FirearmWeaponFeatEffect.Attack && evt != null && Applies(evt.Weapon)) evt.AddBonus(1, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || Effect == FirearmWeaponFeatEffect.Attack || !Applies(evt.Weapon)) return;
            if (Effect == FirearmWeaponFeatEffect.Damage) evt.AddBonusDamage(2);
            else if (Effect == FirearmWeaponFeatEffect.DoubleCriticalEdge) evt.DoubleCriticalEdge = true;
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "GetFullSelectionItems")]
    internal static class DoubleBarreledFeatFullMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance, ref IEnumerable<FeatureUIData> __result)
        {
            __result = DoubleBarreledFeats.Append(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "ExtractSelectionItems")]
    internal static class DoubleBarreledFeatLevelUpMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance, UnitDescriptor beforeLevelUpUnit,
            UnitDescriptor previewUnit, ref IEnumerable<IFeatureSelectionItem> __result)
        {
            __result = Compatibility.SelectionBoundaryPreservation.Merge(__result, value => value is FeatureUIData,
                understood => DoubleBarreledFeats.Append(__instance, understood.Cast<FeatureUIData>(), previewUnit ?? beforeLevelUpUnit)
                    .Cast<IFeatureSelectionItem>().ToArray());
        }
    }
}
