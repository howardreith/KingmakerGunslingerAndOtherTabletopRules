namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Which native attack clips a held early pistol uses. The inherited one-handed clips are right for a pistol in the
    /// main hand with nothing fired from the other hand. Their off-hand attack does not aim: measured natively, the
    /// off-hand barrel pointed 46 (Human) to 57 (Small) degrees outward at the attack roll. The extended-hand clips
    /// (native Fencing) aim the attacking hand at the target from either hand, so they are used by every pistol held
    /// in the off hand, whatever the main hand holds, and by both of two held pistols.
    /// </summary>
    internal static class PistolAttackStylePolicy
    {
        internal static bool UsesExtendedHandStyle(bool heldInOffHand, bool otherHandHoldsEarlyPistol)
        {
            return heldInOffHand || otherHandHoldsEarlyPistol;
        }
    }
}
