using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Actions;

namespace KingmakerGunslinger.QuickDraw
{
    /// <summary>
    /// The one effective Quick Draw: the verified provider's canonical feat when it exists, otherwise this mod's
    /// fallback. A fallback holder who later gains the provider is recognized through the provider's own fact (see
    /// <see cref="QuickDrawModule"/>), so drawing behavior, Gun Twirling and the provider's own prerequisites all see
    /// one Quick Draw.
    /// </summary>
    internal static class QuickDrawRuntime
    {
        /// <summary>Proper Flanking 2's QuickDrawFeature (ProperFlanking20/NewFeats.cs createQuickDraw).</summary>
        internal const string ProviderFeatureGuid = "ca0ac04222414763abd00f25c83e0e83";
        internal const string ProviderFeatureName = "QuickDrawFeature";
        internal const string ProviderComponentTypeName = "ProperFlanking20.QuickDraw.QuickDraw";

        private static volatile BlueprintFeature _provider;
        private static volatile BlueprintFeature _fallback;

        internal static BlueprintFeature Provider { get { return _provider; } }
        internal static BlueprintFeature Fallback { get { return _fallback; } }
        internal static QuickDrawProviderMode Mode { get; private set; }

        internal static void Configure(QuickDrawProviderMode mode, BlueprintFeature provider, BlueprintFeature fallback)
        {
            Mode = mode;
            _provider = mode == QuickDrawProviderMode.ProviderCanonical ? provider : null;
            _fallback = fallback;
        }

        /// <summary>Behavior identity, not display text: the expected GUID, internal name and runtime component.</summary>
        internal static bool IsVerifiedProvider(BlueprintFeature feature)
        {
            return feature != null && string.Equals(feature.AssetGuid, ProviderFeatureGuid, StringComparison.Ordinal) &&
                string.Equals(feature.name, ProviderFeatureName, StringComparison.Ordinal) &&
                (feature.ComponentsArray ?? new BlueprintComponent[0]).Any(component =>
                    component != null && component.GetType().FullName == ProviderComponentTypeName);
        }

        internal static bool HasQuickDraw(UnitDescriptor unit)
        {
            if (unit == null) return false;
            BlueprintFeature provider = _provider, fallback = _fallback;
            return (provider != null && unit.HasFact(provider)) || (fallback != null && unit.HasFact(fallback));
        }

        internal static HandItemKind Classify(ItemEntity item)
        {
            if (item == null) return HandItemKind.None;
            if (item is ItemEntityShield) return HandItemKind.Shield;
            var weapon = item as ItemEntityWeapon;
            if (weapon == null) return HandItemKind.OtherItem;
            return ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && weapon.Blueprint != null &&
                !weapon.Blueprint.IsTwoHanded ? HandItemKind.OneHandedFirearm : HandItemKind.Weapon;
        }
    }
}
