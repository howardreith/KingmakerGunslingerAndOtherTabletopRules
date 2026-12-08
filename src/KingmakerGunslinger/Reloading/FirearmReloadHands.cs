using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Actions;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Reads the loading hand for one exact held firearm from the unit's live hand slots and applies
    /// <see cref="FirearmReloadHandPolicy"/>. Firearms whose reload profile does not require a free hand are unaffected.
    /// </summary>
    internal static class FirearmReloadHands
    {
        internal static ReloadHandDecision Evaluate(UnitDescriptor caster, ExactEquippedFirearmContext context)
        {
            if (caster == null || context == null) return ReloadHandDecision.Blocked;
            if (!context.Definition.Reload.RequiresFreeHand) return ReloadHandDecision.FreeHand;
            ItemEntityWeapon weapon = context.Weapon;
            bool twoHanded = weapon.HoldInTwoHands || (weapon.Blueprint != null && weapon.Blueprint.IsTwoHanded);
            HandSlot other = OtherHand(caster, context.Hand);
            ItemEntityWeapon otherWeapon;
            OtherHandOccupant occupant = Read(other, out otherWeapon);
            return FirearmReloadHandPolicy.Evaluate(
                twoHanded,
                occupant,
                occupant == OtherHandOccupant.OneHandedFirearm &&
                    FirearmHandlingCapabilities.HasFreeFirearmHolster(caster, otherWeapon),
                FirearmHandlingCapabilities.HasFreeWeaponDraw(caster));
        }

        internal static HandSlot OtherHand(UnitDescriptor caster, FirearmHand hand)
        {
            if (caster == null || caster.Body == null) return null;
            return hand == FirearmHand.Primary ? caster.Body.SecondaryHand : caster.Body.PrimaryHand;
        }

        internal static OtherHandOccupant Read(HandSlot slot, out ItemEntityWeapon weapon)
        {
            weapon = null;
            if (slot == null || !slot.HasItem) return OtherHandOccupant.Empty;
            ItemEntityShield shield = slot.MaybeShield;
            if (shield != null)
            {
                BlueprintItemArmor armor = shield.Blueprint == null ? null : shield.Blueprint.ArmorComponent;
                return armor != null && armor.Type != null &&
                    armor.Type.ProficiencyGroup == ArmorProficiencyGroup.Buckler
                    ? OtherHandOccupant.Buckler : OtherHandOccupant.Shield;
            }

            weapon = slot.MaybeItem as ItemEntityWeapon;
            if (weapon == null) return OtherHandOccupant.Weapon;
            return ExactEquippedFirearmResolver.IsMarkedFirearm(weapon) && !weapon.Blueprint.IsTwoHanded
                ? OtherHandOccupant.OneHandedFirearm : OtherHandOccupant.Weapon;
        }
    }
}
