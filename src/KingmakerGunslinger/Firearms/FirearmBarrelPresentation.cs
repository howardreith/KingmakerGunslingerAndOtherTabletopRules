using KingmakerGunslinger.Ammunition;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>What the player reads about the two barrels.</summary>
    internal static class FirearmBarrelPresentation
    {
        internal const string Unreadable = "This firearm's load cannot be read. It can't be fired or reloaded. Its record is kept unchanged.";
        internal const string OneChoice = "Load both barrels first.";

        internal static string Load(AmmunitionId ammunition)
        {
            ReloadAmmunitionProfile profile;
            return ammunition == null ? "empty" : ReloadAmmunitionProfileCatalog.TryResolve(ammunition, out profile)
                ? profile.SourceKind == ReloadAmmunitionSourceKind.LooseBasic ? "Black Powder and Lead Ball" : profile.DisplayName : ammunition.Value;
        }

        internal static string Line(FirearmBarrels barrels, int barrel)
        {
            return "Barrel " + (barrel + 1) + ": " + Load(barrels[barrel]) + (barrels.Next == barrel ? " (fires next)" : string.Empty);
        }

        internal static string Switched(FirearmBarrels barrels)
        {
            return "{0} now fires barrel " + (barrels.Next + 1) + " next: " + Load(barrels[barrels.Next]) + ".";
        }
    }
}
