using System;

namespace KingmakerGunslinger.Ammunition
{
    internal sealed class ReloadAmmunitionTransactionService
    {
        private static readonly ReloadInventoryComponent[] AllComponents = {
            ReloadInventoryComponent.BlackPowderCharge, ReloadInventoryComponent.LeadBall,
            ReloadInventoryComponent.PaperCartridge, ReloadInventoryComponent.FlareCartridge,
            ReloadInventoryComponent.DragonsBreathCartridge, ReloadInventoryComponent.GhostbaneBullet };

        /// <summary>The inventory components one load of this profile debits (one of each).</summary>
        internal static ReloadInventoryComponent[] ComponentsFor(ReloadAmmunitionProfile profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            switch (profile.SourceKind)
            {
                case ReloadAmmunitionSourceKind.LooseBasic:
                    return new[] { ReloadInventoryComponent.BlackPowderCharge, ReloadInventoryComponent.LeadBall };
                case ReloadAmmunitionSourceKind.PaperCartridge:
                    return new[] { ReloadInventoryComponent.PaperCartridge };
                case ReloadAmmunitionSourceKind.FlareCartridge:
                    return new[] { ReloadInventoryComponent.FlareCartridge };
                case ReloadAmmunitionSourceKind.DragonsBreathCartridge:
                    return new[] { ReloadInventoryComponent.DragonsBreathCartridge };
                case ReloadAmmunitionSourceKind.GhostbaneBullet:
                    return new[] { ReloadInventoryComponent.BlackPowderCharge, ReloadInventoryComponent.GhostbaneBullet };
                default:
                    throw new InvalidOperationException("Unknown reload inventory source.");
            }
        }

        internal ReloadAmmunitionInventorySnapshot Consume(IReloadAmmunitionInventory inventory,
            ReloadAmmunitionProfile profile, int loads)
        {
            if (inventory == null) throw new ArgumentNullException("inventory");
            if (profile == null) throw new ArgumentNullException("profile");
            if (loads <= 0) throw new ArgumentOutOfRangeException("loads");
            ReloadAmmunitionInventorySnapshot before = ReloadAmmunitionInventorySnapshot.Capture(inventory);
            if (before.AvailableLoads(profile) < loads) return null;
            try
            {
                foreach (ReloadInventoryComponent component in ComponentsFor(profile))
                    inventory.Remove(component, loads);
                ReloadAmmunitionInventorySnapshot after = ReloadAmmunitionInventorySnapshot.Capture(inventory);
                VerifyDelta(before, after, profile, loads); return after;
            }
            catch { RestoreExact(inventory, before); throw; }
        }
        internal void RestoreExact(IReloadAmmunitionInventory inventory, ReloadAmmunitionInventorySnapshot expected)
        {
            if (inventory == null) throw new ArgumentNullException("inventory");
            if (expected == null) throw new ArgumentNullException("expected");
            foreach (ReloadInventoryComponent component in AllComponents)
                Restore(inventory, component, expected.Count(component));
            if (!expected.Equals(ReloadAmmunitionInventorySnapshot.Capture(inventory)))
                throw new InvalidOperationException("Reload inventory rollback did not restore the exact snapshot.");
        }
        /// <summary>Exactly <paramref name="loads"/> of each component the profile uses, and nothing of any other.</summary>
        internal static void VerifyDelta(ReloadAmmunitionInventorySnapshot before,
            ReloadAmmunitionInventorySnapshot after, ReloadAmmunitionProfile profile, int loads)
        {
            ReloadInventoryComponent[] used = ComponentsFor(profile);
            foreach (ReloadInventoryComponent component in AllComponents)
            {
                int expected = Array.IndexOf(used, component) >= 0 ? loads : 0;
                if (before.Count(component) - after.Count(component) != expected)
                    throw new InvalidOperationException("Reload ammunition consumption did not match the bound profile.");
            }
        }
        private static void Restore(IReloadAmmunitionInventory inventory, ReloadInventoryComponent component, int expected)
        { int current = inventory.Count(component); if (current < expected) inventory.Add(component, expected - current); else if (current > expected) inventory.Remove(component, current - expected); }
    }
}
