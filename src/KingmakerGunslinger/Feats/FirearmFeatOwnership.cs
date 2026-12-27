using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    /// <summary>Read-only questions about the native weapon feats a character owns for a firearm.</summary>
    internal static class FirearmFeatOwnership
    {
        private const string WeaponFocusGuid = "1e1f627d26ad36f43bbd26cc2bf8ac7e";

        /// <summary>The native Weapon Focus that carries the firearm choices, or null before it is configured.</summary>
        internal static BlueprintParametrizedFeature WeaponFocus
        {
            get
            {
                var focus = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(WeaponFocusGuid);
                return focus != null && NativeFirearmFeatIntegration.IsIntegrated(focus) ? focus : null;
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
                    NativeFirearmFeatIntegration.TryKind(fact.Param, out owned) && matches(owned);
            });
        }

        /// <summary>Whether a weapon blueprint carries exactly one firearm marker.</summary>
        internal static bool IsMarkedFirearm(BlueprintItemWeapon weapon)
        {
            return weapon != null && weapon.Type != null && weapon.Type.ComponentsArray != null &&
                weapon.Type.ComponentsArray.OfType<FirearmDefinitionComponent>().Count() == 1;
        }
    }
}
