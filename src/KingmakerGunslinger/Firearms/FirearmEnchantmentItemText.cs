namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Shared player-facing item description sentences for the Reliable and
    /// Seeking firearm weapon properties. One source of truth for the authored
    /// magic items, the merchant catalog and the vendor-progression items.
    /// </summary>
    internal static class FirearmEnchantmentItemText
    {
        internal const string Reliable =
            "This firearm’s misfire value decreases by 1, to a minimum of 0. A natural 1 still misses.";
        internal const string Seeking =
            "Shots from this weapon ignore the miss chance from concealment. You must still be able to target the creature, and its other defenses still apply.";
    }
}
