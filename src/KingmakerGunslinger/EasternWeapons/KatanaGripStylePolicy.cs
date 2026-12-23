namespace KingmakerGunslinger.EasternWeapons
{
    /// <summary>Which grip a Katana shows. Presentation only: damage, proficiency and equipping are decided elsewhere.</summary>
    internal static class KatanaGripStylePolicy
    {
        /// <summary>
        /// A Katana may show a two-handed stance only while both hands are really on it. Anything in the other hand, or a
        /// hand kept free (Spell Combat), means a one-handed stance, in the inventory preview and in the world alike.
        /// </summary>
        internal static bool ShowsOneHanded(bool twoHandedStyle, bool heldInTwoHands, bool otherHandOccupied)
        {
            return twoHandedStyle && (otherHandOccupied || !heldInTwoHands);
        }
    }
}
