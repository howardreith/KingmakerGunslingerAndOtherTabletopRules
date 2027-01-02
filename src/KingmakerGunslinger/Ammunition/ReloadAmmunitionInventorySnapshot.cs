using System;
using System.Globalization;

namespace KingmakerGunslinger.Ammunition
{
    internal sealed class ReloadAmmunitionInventorySnapshot : IEquatable<ReloadAmmunitionInventorySnapshot>
    {
        internal ReloadAmmunitionInventorySnapshot(int powder, int balls, int paperCartridges)
            : this(powder, balls, paperCartridges, 0, 0)
        {
        }

        internal ReloadAmmunitionInventorySnapshot(int powder, int balls, int paperCartridges,
            int flareCartridges, int dragonsBreathCartridges, int ghostbaneBullets = 0)
        {
            if (powder < 0) throw new ArgumentOutOfRangeException("powder");
            if (balls < 0) throw new ArgumentOutOfRangeException("balls");
            if (paperCartridges < 0) throw new ArgumentOutOfRangeException("paperCartridges");
            if (flareCartridges < 0) throw new ArgumentOutOfRangeException("flareCartridges");
            if (dragonsBreathCartridges < 0) throw new ArgumentOutOfRangeException("dragonsBreathCartridges");
            if (ghostbaneBullets < 0) throw new ArgumentOutOfRangeException("ghostbaneBullets");
            BlackPowderCharges = powder; LeadBalls = balls; PaperCartridges = paperCartridges;
            FlareCartridges = flareCartridges; DragonsBreathCartridges = dragonsBreathCartridges;
            GhostbaneBullets = ghostbaneBullets;
        }
        internal int BlackPowderCharges { get; private set; }
        internal int LeadBalls { get; private set; }
        internal int PaperCartridges { get; private set; }
        internal int FlareCartridges { get; private set; }
        internal int DragonsBreathCartridges { get; private set; }
        internal int GhostbaneBullets { get; private set; }
        internal static ReloadAmmunitionInventorySnapshot Capture(IReloadAmmunitionInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException("inventory");
            return new ReloadAmmunitionInventorySnapshot(Read(inventory, ReloadInventoryComponent.BlackPowderCharge),
                Read(inventory, ReloadInventoryComponent.LeadBall), Read(inventory, ReloadInventoryComponent.PaperCartridge),
                Read(inventory, ReloadInventoryComponent.FlareCartridge),
                Read(inventory, ReloadInventoryComponent.DragonsBreathCartridge), Read(inventory, ReloadInventoryComponent.GhostbaneBullet));
        }
        internal int AvailableLoads(ReloadAmmunitionProfile profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            switch (profile.SourceKind)
            {
                case ReloadAmmunitionSourceKind.LooseBasic: return Math.Min(BlackPowderCharges, LeadBalls);
                case ReloadAmmunitionSourceKind.PaperCartridge: return PaperCartridges;
                case ReloadAmmunitionSourceKind.FlareCartridge: return FlareCartridges;
                case ReloadAmmunitionSourceKind.DragonsBreathCartridge: return DragonsBreathCartridges;
                case ReloadAmmunitionSourceKind.GhostbaneBullet: return Math.Min(BlackPowderCharges, GhostbaneBullets);
                default: throw new ArgumentOutOfRangeException("profile");
            }
        }
        internal int Count(ReloadInventoryComponent component)
        {
            switch (component)
            {
                case ReloadInventoryComponent.BlackPowderCharge: return BlackPowderCharges;
                case ReloadInventoryComponent.LeadBall: return LeadBalls;
                case ReloadInventoryComponent.PaperCartridge: return PaperCartridges;
                case ReloadInventoryComponent.FlareCartridge: return FlareCartridges;
                case ReloadInventoryComponent.DragonsBreathCartridge: return DragonsBreathCartridges;
                case ReloadInventoryComponent.GhostbaneBullet: return GhostbaneBullets;
                default: throw new ArgumentOutOfRangeException("component");
            }
        }
        public bool Equals(ReloadAmmunitionInventorySnapshot other)
        {
            return !ReferenceEquals(other, null) && BlackPowderCharges == other.BlackPowderCharges &&
                LeadBalls == other.LeadBalls && PaperCartridges == other.PaperCartridges &&
                FlareCartridges == other.FlareCartridges && DragonsBreathCartridges == other.DragonsBreathCartridges &&
                GhostbaneBullets == other.GhostbaneBullets;
        }
        public override bool Equals(object obj) { return Equals(obj as ReloadAmmunitionInventorySnapshot); }
        public override int GetHashCode()
        {
            unchecked
            {
                return (((((BlackPowderCharges * 397) ^ LeadBalls) * 397 ^ PaperCartridges) * 397 ^ FlareCartridges) * 397 ^
                    DragonsBreathCartridges) * 397 ^ GhostbaneBullets;
            }
        }
        public override string ToString()
        {
            // The two alchemical cartridges are shown only when present, so existing evidence and log text keep their form.
            string text = string.Format(CultureInfo.InvariantCulture,
                "blackPowder={0}; leadBalls={1}; paperCartridges={2}", BlackPowderCharges, LeadBalls, PaperCartridges);
            if (FlareCartridges != 0 || DragonsBreathCartridges != 0)
                text += string.Format(CultureInfo.InvariantCulture, "; flareCartridges={0}; dragonsBreathCartridges={1}",
                    FlareCartridges, DragonsBreathCartridges);
            if (GhostbaneBullets != 0) text += string.Format(CultureInfo.InvariantCulture, "; ghostbaneBullets={0}", GhostbaneBullets);
            return text;
        }
        private static int Read(IReloadAmmunitionInventory inventory, ReloadInventoryComponent component)
        { int count = inventory.Count(component); if (count < 0) throw new InvalidOperationException("Reload inventory returned a negative count for " + component + "."); return count; }
    }
}
