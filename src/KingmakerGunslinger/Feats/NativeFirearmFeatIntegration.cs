using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    internal static class NativeFirearmFeatIntegration
    {
        private static readonly object Sync = new object();
        private static BlueprintParametrizedFeature[] _native;
        private static BlueprintFeature[] _publishedParameters;
        private static FirearmKind[] _publishedKinds;
        private static BlueprintFeature[] _recognizedParameters;
        private static FirearmKind[] _recognizedKinds;
        private static BlueprintComponent[][] _originalComponents;
        private static BlueprintFeature _fullProficiency;
        private static BlueprintFeature _oneHandedProficiency;
        private static BlueprintFeature _twoHandedProficiency;
        private static bool _publicationEnabled;

        internal static void Configure(BlueprintParametrizedFeature weaponFocus,
            BlueprintParametrizedFeature[] dependent,
            BlueprintFeature[] publishedParameters,
            FirearmKind[] publishedKinds,
            BlueprintFeature[] recognizedParameters,
            FirearmKind[] recognizedKinds,
            BlueprintFeature fullProficiency,
            BlueprintFeature oneHandedProficiency,
            BlueprintFeature twoHandedProficiency,
            bool publicationEnabled)
        {
            if (weaponFocus == null || dependent == null || dependent.Length != FirearmFeatBlueprints.NativeRootCount - 1 ||
                dependent.Any(value => value == null) ||
                publishedParameters == null || publishedKinds == null ||
                publishedParameters.Length != publishedKinds.Length ||
                publishedParameters.Any(value => value == null) ||
                !publishedKinds.SequenceEqual(OfficialFirearmSupport.Kinds) ||
                recognizedParameters == null || recognizedKinds == null ||
                recognizedParameters.Length != recognizedKinds.Length ||
                recognizedParameters.Any(value => value == null) ||
                !recognizedKinds.SequenceEqual(
                    OfficialFirearmSupport.RecognizedKinds) ||
                fullProficiency == null || oneHandedProficiency == null ||
                twoHandedProficiency == null)
                throw new ArgumentException("Native firearm feat integration is incomplete.");
            lock (Sync)
            {
                RollbackLocked();
                _native = new[] { weaponFocus }.Concat(dependent).ToArray();
                _publishedParameters =
                    (BlueprintFeature[])publishedParameters.Clone();
                _publishedKinds = (FirearmKind[])publishedKinds.Clone();
                _recognizedParameters =
                    (BlueprintFeature[])recognizedParameters.Clone();
                _recognizedKinds = (FirearmKind[])recognizedKinds.Clone();
                _fullProficiency = fullProficiency;
                _oneHandedProficiency = oneHandedProficiency;
                _twoHandedProficiency = twoHandedProficiency;
                _publicationEnabled = publicationEnabled;
                _originalComponents = _native.Select(value =>
                    value.ComponentsArray).ToArray();
                FirearmWeaponFeatEffect[] effects = {
                    FirearmWeaponFeatEffect.Attack,
                    FirearmWeaponFeatEffect.Attack,
                    FirearmWeaponFeatEffect.Damage,
                    FirearmWeaponFeatEffect.Damage,
                    FirearmWeaponFeatEffect.DoubleCriticalEdge,
                    FirearmWeaponFeatEffect.FiringDoesNotProvoke };
                for (int index = 0; index < _native.Length; index++)
                    AddAdapter(_native[index], effects[index]);
            }
        }

        internal static void Rollback()
        {
            lock (Sync) RollbackLocked();
        }

        private static void RollbackLocked()
        {
            if (_native != null && _originalComponents != null)
            {
                int count = Math.Min(_native.Length, _originalComponents.Length);
                for (int index = 0; index < count; index++)
                    if (_native[index] != null)
                        _native[index].ComponentsArray = _originalComponents[index];
            }
            _native = null;
            _publishedParameters = null;
            _publishedKinds = null;
            _recognizedParameters = null;
            _recognizedKinds = null;
            _originalComponents = null;
            _fullProficiency = null;
            _oneHandedProficiency = null;
            _twoHandedProficiency = null;
            _publicationEnabled = false;
        }

        private static void AddAdapter(BlueprintParametrizedFeature feature,
            FirearmWeaponFeatEffect effect)
        {
            BlueprintComponent[] source = feature.ComponentsArray ??
                Array.Empty<BlueprintComponent>();
            if (source.OfType<NativeFirearmParametrizedBonus>().Any()) return;
            var adapter = UnityEngine.ScriptableObject.CreateInstance<
                NativeFirearmParametrizedBonus>();
            adapter.Effect = effect;
            feature.ComponentsArray = source.Concat(new BlueprintComponent[]
                { adapter }).ToArray();
        }

        /// <summary>The native Weapon Focus that carries the firearm choices, or null before it is configured.</summary>
        internal static BlueprintParametrizedFeature WeaponFocus
        {
            get { lock (Sync) return _native == null ? null : _native[0]; }
        }

        internal static bool IsIntegrated(BlueprintParametrizedFeature feature)
        {
            lock (Sync) return _native != null && Array.IndexOf(_native, feature) >= 0;
        }

        internal static IEnumerable<FeatureUIData> Append(
            BlueprintParametrizedFeature feature, IEnumerable<FeatureUIData> source,
            UnitDescriptor unit = null)
        {
            FeatureUIData[] existing = (source ?? Enumerable.Empty<FeatureUIData>())
                .ToArray();
            int featIndex;
            BlueprintFeature[] parameters;
            FirearmKind[] kinds;
            lock (Sync)
            {
                if (!_publicationEnabled || _native == null ||
                    Array.IndexOf(_native, feature) < 0)
                    return existing;
                featIndex = Array.IndexOf(_native, feature);
                parameters = (BlueprintFeature[])_publishedParameters.Clone();
                kinds = (FirearmKind[])_publishedKinds.Clone();
            }
            var result = new List<FeatureUIData>(existing);
            for (int index = 0; index < parameters.Length; index++)
            {
                BlueprintFeature parameter = parameters[index];
                if (unit != null && !CanUse(unit, kinds[index])) continue;
                if (existing.Any(value => value != null &&
                    ReferenceEquals(value.Param.Blueprint, parameter))) continue;
                string displayName = DisplayName(kinds[index]);
                // Match the native/eastern selector path. Only this UI entry
                // uses text; the saved blueprint parameter and its sprite stay
                // intact for selected-feature consumers with different contracts.
                result.Add(new FeatureUIData(feature, new FeatureParam(parameter),
                    displayName, FirearmFeatBlueprints.WeaponDescription(featIndex, kinds[index]), null,
                    displayName.Substring(0, 1)));
            }
            return result.OrderBy(value => value == null ? string.Empty : value.Name,
                StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        private static bool CanUse(UnitDescriptor unit, FirearmKind kind)
        {
            BlueprintFeature full, oneHanded, twoHanded;
            lock (Sync)
            {
                full = _fullProficiency;
                oneHanded = _oneHandedProficiency;
                twoHanded = _twoHandedProficiency;
            }
            return unit != null && unit.Progression != null &&
                full != null && oneHanded != null && twoHanded != null &&
                FirearmProficiencyPolicy.CanUse(1, kind,
                    unit.Progression.Features.GetRank(full) > 0,
                    unit.Progression.Features.GetRank(oneHanded) > 0,
                    unit.Progression.Features.GetRank(twoHanded) > 0);
        }

        private static string DisplayName(FirearmKind kind)
        {
            return kind.ToString();
        }

        internal static bool TryKind(FeatureParam parameter, out FirearmKind kind)
        {
            kind = default(FirearmKind);
            BlueprintScriptableObject blueprint = parameter.Blueprint;
            lock (Sync)
            {
                if (_recognizedParameters == null || _recognizedKinds == null)
                    return false;
                int index = Array.IndexOf(_recognizedParameters, blueprint);
                if (index < 0 || index >= _recognizedKinds.Length) return false;
                kind = _recognizedKinds[index];
                return true;
            }
        }

        /// <summary>Whether this character owns this native weapon feat for exactly this firearm.</summary>
        internal static bool Owns(UnitDescriptor unit, BlueprintParametrizedFeature feature, FirearmKind kind)
        {
            return OwnsAny(unit, feature, owned => owned == kind);
        }

        /// <summary>Whether this character owns this native weapon feat for any firearm.</summary>
        internal static bool OwnsAny(UnitDescriptor unit, BlueprintParametrizedFeature feature)
        {
            return OwnsAny(unit, feature, owned => true);
        }

        private static bool OwnsAny(UnitDescriptor unit, BlueprintParametrizedFeature feature, Func<FirearmKind, bool> matches)
        {
            if (unit == null || feature == null || unit.Progression == null) return false;
            return unit.Progression.Features.Enumerable.Any(fact =>
            {
                FirearmKind owned;
                return ReferenceEquals(fact.Blueprint, feature) && !ReferenceEquals(fact.Param, null) &&
                    TryKind(fact.Param, out owned) && matches(owned);
            });
        }

        internal static bool TryWeaponKind(ItemEntityWeapon weapon, out FirearmKind kind)
        {
            return TryWeaponKind(weapon == null ? null : weapon.Blueprint, out kind);
        }

        internal static bool TryWeaponKind(BlueprintItemWeapon weapon, out FirearmKind kind)
        {
            kind = default(FirearmKind);
            if (weapon == null || weapon.Type == null) return false;
            FirearmDefinitionComponent[] markers = weapon.Type.ComponentsArray
                .OfType<FirearmDefinitionComponent>().ToArray();
            if (markers.Length != 1) return false;
            try { kind = markers[0].Definition.Kind; return true; }
            catch (Exception) { return false; }
        }
    }

    internal sealed class NativeFirearmParametrizedBonus :
        ParametrizedFeatureComponent,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>,
        IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public FirearmWeaponFeatEffect Effect;

        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            FirearmKind selected, actual;
            if (Effect != FirearmWeaponFeatEffect.Attack || evt == null ||
                !NativeFirearmFeatIntegration.TryKind(Param, out selected) ||
                !NativeFirearmFeatIntegration.TryWeaponKind(evt.Weapon, out actual) ||
                selected != actual) return;
            evt.AddBonus(1, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            FirearmKind selected, actual;
            if (evt == null || !NativeFirearmFeatIntegration.TryKind(Param, out selected) ||
                !NativeFirearmFeatIntegration.TryWeaponKind(evt.Weapon, out actual) ||
                selected != actual) return;
            if (Effect == FirearmWeaponFeatEffect.Damage)
                evt.AddBonusDamage(2);
            else if (Effect == FirearmWeaponFeatEffect.DoubleCriticalEdge)
                evt.DoubleCriticalEdge = true;
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

        /// <summary>
        /// Point-Blank Master: firing the selected firearm does not provoke. Only the shot's own attack roll is marked;
        /// reloading and holstering provoke through FirearmHandlingProvocation and keep their own rules.
        /// </summary>
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            FirearmKind selected, actual;
            if (Effect != FirearmWeaponFeatEffect.FiringDoesNotProvoke || evt == null ||
                (evt.AttackType != AttackType.Ranged && evt.AttackType != AttackType.RangedTouch) ||
                !NativeFirearmFeatIntegration.TryKind(Param, out selected) ||
                !NativeFirearmFeatIntegration.TryWeaponKind(evt.Weapon, out actual) ||
                selected != actual) return;
            evt.DoNotProvokeAttacksOfOpportunity = true;
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "GetFullSelectionItems")]
    internal static class NativeFirearmFeatFullMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance,
            ref IEnumerable<FeatureUIData> __result)
        {
            __result = NativeFirearmFeatIntegration.Append(__instance, __result);
        }
    }

    [HarmonyPatch(typeof(BlueprintParametrizedFeature), "ExtractSelectionItems")]
    internal static class NativeFirearmFeatLevelUpMenuPatch
    {
        private static void Postfix(BlueprintParametrizedFeature __instance,
            UnitDescriptor beforeLevelUpUnit, UnitDescriptor previewUnit,
            ref IEnumerable<IFeatureSelectionItem> __result)
        {
            // GS-AUD-0034: filter only the entries this project understands
            // and never discard another mod's implementation.
            __result = Compatibility.SelectionBoundaryPreservation.Merge(
                __result,
                value => value is FeatureUIData,
                understood => NativeFirearmFeatIntegration.Append(__instance,
                        understood.Cast<FeatureUIData>(),
                        previewUnit ?? beforeLevelUpUnit)
                    .Cast<IFeatureSelectionItem>().ToArray());
        }
    }
}
