using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;

namespace KingmakerGunslinger.WeaponIdentity
{
    /// <summary>Reads the ability sources of an item's own blueprint for <see cref="NamedWeaponSourcePolicy"/>.</summary>
    internal static class NamedWeaponSource
    {
        internal static bool IsCarriedBy(ItemEntityWeapon weapon, BlueprintItemWeapon canonical,
            BlueprintScriptableObject source)
        {
            BlueprintItemWeapon observed = weapon == null ? null : weapon.Blueprint;
            return NamedWeaponSourcePolicy.Carries(observed, canonical, source,
                observed == null ? null : Sources(observed));
        }

        private static IEnumerable<object> Sources(BlueprintItemWeapon weapon)
        {
            IEnumerable<BlueprintItemEnchantment> enchantments = weapon.Enchantments;
            if (enchantments != null)
                foreach (BlueprintItemEnchantment enchantment in enchantments) yield return enchantment;
            if (weapon.ComponentsArray == null) yield break;
            foreach (BlueprintComponent component in weapon.ComponentsArray)
            {
                var grant = component as AddFactToEquipmentWielder;
                if (grant != null) yield return grant.Fact;
            }
        }
    }
}
