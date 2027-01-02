using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Items;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Graveslinger;

namespace KingmakerGunslinger.Ammunition
{
    internal sealed class KingmakerReloadAmmunitionInventory : IReloadAmmunitionInventory
    {
        private readonly ItemsCollection _inventory;
        private readonly BlueprintItem _powder;
        private readonly BlueprintItem _ball;
        private readonly BlueprintItem _paper;
        private readonly BlueprintItem _flare;
        private readonly BlueprintItem _dragonsBreath;
        private readonly UnitDescriptor _shooter;
        // What this reload took, so that a rollback returns the same bullets and the barrel gets their record.
        private readonly Stack<GhostbaneRecord> _taken = new Stack<GhostbaneRecord>();

        internal KingmakerReloadAmmunitionInventory(ItemsCollection inventory,
            BlueprintItem powder, BlueprintItem ball, BlueprintItem paper)
            : this(inventory, powder, ball, paper, GunChemist.AlchemicalCartridgeRuntime.FlareItem,
                GunChemist.AlchemicalCartridgeRuntime.DragonsBreathItem)
        {
        }

        /// <param name="shooter">Whose own live Ghostbane Bullets count. Everybody else's are not this shooter's ammunition.</param>
        internal KingmakerReloadAmmunitionInventory(ItemsCollection inventory,
            BlueprintItem powder, BlueprintItem ball, BlueprintItem paper, UnitDescriptor shooter)
            : this(inventory, powder, ball, paper)
        {
            _shooter = shooter;
        }

        /// <summary>The record of the Ghostbane Bullet this reload took, or null.</summary>
        internal GhostbaneRecord TakenGhostbane { get { return _taken.Count == 0 ? null : _taken.Peek(); } }

        /// <param name="flare">The craft-only Flare Cartridge item, or null when it is not registered (the source then
        /// reads as none and can never be debited).</param>
        /// <param name="dragonsBreath">The craft-only Dragon's Breath Cartridge item, or null likewise.</param>
        internal KingmakerReloadAmmunitionInventory(ItemsCollection inventory,
            BlueprintItem powder, BlueprintItem ball, BlueprintItem paper,
            BlueprintItem flare, BlueprintItem dragonsBreath)
        {
            _inventory = inventory ?? throw new ArgumentNullException("inventory");
            _powder = powder ?? throw new ArgumentNullException("powder");
            _ball = ball ?? throw new ArgumentNullException("ball");
            _paper = paper ?? throw new ArgumentNullException("paper");
            _flare = flare;
            _dragonsBreath = dragonsBreath;
            BlueprintItem[] all = { _powder, _ball, _paper, _flare, _dragonsBreath };
            for (int left = 0; left < all.Length; left++)
                for (int right = left + 1; right < all.Length; right++)
                    if (all[left] != null && ReferenceEquals(all[left], all[right]))
                        throw new ArgumentException("Reload inventory blueprints must be distinct exact items.");
        }

        public int Count(ReloadInventoryComponent component)
        {
            if (component == ReloadInventoryComponent.GhostbaneBullet) return GhostbaneStock.Count(_inventory, _shooter);
            BlueprintItem item = Resolve(component);
            if (item == null) return 0;
            int count = _inventory.Count(item);
            if (count < 0) throw new InvalidOperationException(
                "Kingmaker returned a negative reload-ammunition count.");
            return count;
        }

        public void Add(ReloadInventoryComponent component, int amount)
        {
            ValidateAmount(amount);
            if (component == ReloadInventoryComponent.GhostbaneBullet)
            {
                if (_taken.Count < amount) throw new InvalidOperationException("Ghostbane Bullets can only be returned by the reload that took them.");
                for (int index = 0; index < amount; index++) GhostbaneStock.Add(_inventory, _taken.Pop(), 1);
                return;
            }
            _inventory.Add(Require(component), amount);
        }

        public void Remove(ReloadInventoryComponent component, int amount)
        {
            ValidateAmount(amount);
            if (Count(component) < amount)
                throw new InvalidOperationException("The bound reload source became unavailable.");
            if (component == ReloadInventoryComponent.GhostbaneBullet)
            {
                for (int index = 0; index < amount; index++) _taken.Push(GhostbaneStock.TakeOne(_inventory, _shooter));
                return;
            }
            _inventory.Remove(Require(component), amount);
        }

        private BlueprintItem Resolve(ReloadInventoryComponent component)
        {
            switch (component)
            {
                case ReloadInventoryComponent.BlackPowderCharge: return _powder;
                case ReloadInventoryComponent.LeadBall: return _ball;
                case ReloadInventoryComponent.PaperCartridge: return _paper;
                case ReloadInventoryComponent.FlareCartridge: return _flare;
                case ReloadInventoryComponent.DragonsBreathCartridge: return _dragonsBreath;
                default: throw new ArgumentOutOfRangeException("component");
            }
        }

        private BlueprintItem Require(ReloadInventoryComponent component)
        {
            BlueprintItem item = Resolve(component);
            if (item == null)
                throw new InvalidOperationException("The " + component + " item is not registered.");
            return item;
        }

        private static void ValidateAmount(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
        }
    }
}
