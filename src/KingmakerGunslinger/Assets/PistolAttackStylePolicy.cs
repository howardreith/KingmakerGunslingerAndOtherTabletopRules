namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Which native clips a held early pistol uses. The inherited one-handed clips are right for a pistol in the main
    /// hand with nothing fired from the other hand, and for the stance of a pistol held in the off hand alone. Their
    /// off-hand attack does not aim: measured natively at the frame the shot is launched, the off-hand barrel pointed
    /// 40 (Human) to 48 (Small) degrees away from the shot's line. The extended-hand clips (native Fencing) aim the
    /// attacking hand at the target from either hand. Two held pistols use them throughout (stance and attacks); a
    /// pistol held in the off hand without a second pistol uses them for its attack only, so its reviewed stance is
    /// unchanged.
    /// </summary>
    internal static class PistolAttackStylePolicy
    {
        internal static bool UsesExtendedHandStyle(bool heldInOffHand, bool otherHandHoldsEarlyPistol, bool forAttack)
        {
            return otherHandHoldsEarlyPistol || (heldInOffHand && forAttack);
        }
    }
}
