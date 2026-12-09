namespace KingmakerGunslinger.Reloading
{
    internal enum DualReloadHand
    {
        Primary = 0,
        Secondary = 1
    }

    /// <summary>
    /// Which of two held pistols Reload Firearm loads (Pistolero playtest repairs, Sprint 4). An explicit order keeps the
    /// player's choice: the off-hand pistol while "Use Off-Hand Pistol" is on; otherwise the main-hand pistol when it needs
    /// a reload, else the off-hand pistol when only it does. A reload the game generates by itself (auto-use on a click,
    /// the party member's own automatic play) uses whichever pistol needs it: when the choice above would load a pistol that
    /// cannot take a reload and the other one can, the other one is loaded, so a loaded or unusable pistol never strands a
    /// reloadable one.
    /// </summary>
    internal static class DualReloadTargetPolicy
    {
        internal static DualReloadHand Choose(bool prefersOffHand, bool primaryNeeds, bool secondaryNeeds, bool automatic)
        {
            DualReloadHand chosen = prefersOffHand ? DualReloadHand.Secondary
                : primaryNeeds || !secondaryNeeds ? DualReloadHand.Primary : DualReloadHand.Secondary;
            if (!automatic) return chosen;
            bool chosenNeeds = chosen == DualReloadHand.Primary ? primaryNeeds : secondaryNeeds;
            bool otherNeeds = chosen == DualReloadHand.Primary ? secondaryNeeds : primaryNeeds;
            if (chosenNeeds || !otherNeeds) return chosen;
            return chosen == DualReloadHand.Primary ? DualReloadHand.Secondary : DualReloadHand.Primary;
        }
    }
}
