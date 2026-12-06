using Kingmaker.Items;
using Kingmaker.UnitLogic;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Live handling capabilities that change draw and holster costs. Each is read from the unit's current facts when the
    /// handling action happens, never cached across actions.
    /// </summary>
    internal static class FirearmHandlingCapabilities
    {
        /// <summary>Quick Draw (the provider's canonical feat, or this mod's fallback): drawing a weapon is free.</summary>
        internal static System.Func<UnitDescriptor, bool> QuickDrawSource { get; set; }

        /// <summary>Gun Twirling's passive benefit: holster a one-handed firearm for free with Quick Draw and 1 grit.</summary>
        internal static System.Func<UnitDescriptor, ItemEntityWeapon, bool> FreeFirearmHolsterSource { get; set; }

        internal static bool HasFreeWeaponDraw(UnitDescriptor unit)
        {
            System.Func<UnitDescriptor, bool> source = QuickDrawSource;
            return unit != null && source != null && source(unit);
        }

        internal static bool HasFreeFirearmHolster(UnitDescriptor unit, ItemEntityWeapon firearm)
        {
            System.Func<UnitDescriptor, ItemEntityWeapon, bool> source = FreeFirearmHolsterSource;
            return unit != null && firearm != null && source != null && source(unit, firearm);
        }
    }
}
