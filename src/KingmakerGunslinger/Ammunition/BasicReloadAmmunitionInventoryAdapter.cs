using System;

namespace KingmakerGunslinger.Ammunition
{
    internal sealed class BasicReloadAmmunitionInventoryAdapter : IReloadAmmunitionInventory
    {
        private readonly IBasicAmmunitionInventory _inner;
        internal BasicReloadAmmunitionInventoryAdapter(IBasicAmmunitionInventory inner)
        { _inner = inner ?? throw new ArgumentNullException("inner"); }
        public int Count(ReloadInventoryComponent component)
        {
            // The legacy basic inventory holds only loose powder and balls; every cartridge reads as none.
            return component == ReloadInventoryComponent.BlackPowderCharge ||
                component == ReloadInventoryComponent.LeadBall ? _inner.Count(Convert(component)) : 0;
        }
        public void Add(ReloadInventoryComponent component, int amount)
        { _inner.Add(Convert(component), amount); }
        public void Remove(ReloadInventoryComponent component, int amount)
        { _inner.Remove(Convert(component), amount); }
        private static BasicAmmunitionComponent Convert(ReloadInventoryComponent component)
        {
            switch (component)
            {
                case ReloadInventoryComponent.BlackPowderCharge: return BasicAmmunitionComponent.BlackPowderCharge;
                case ReloadInventoryComponent.LeadBall: return BasicAmmunitionComponent.LeadBall;
                default: throw new ArgumentOutOfRangeException("component", component,
                    "The basic inventory adapter has no Paper Cartridge source.");
            }
        }
    }
}
