namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// When a rule that looks only at the weapon's category must pass over the wielded weapon. A firearm reports its donor
    /// crossbow's category, so such a rule would treat it as that crossbow (ADR-0004).
    /// </summary>
    internal static class FirearmCategoryIsolationPolicy
    {
        /// <summary>The exact firearm marker, or the melee stand-in of a firearm, decides; the category never does.</summary>
        internal static bool IsFirearm(bool carriesFirearmMarker, bool isFirearmMeleeStandIn)
        {
            return carriesFirearmMarker || isFirearmMeleeStandIn;
        }

        /// <summary>A rule that names no weapon category applies to every weapon, firearms included.</summary>
        internal static bool Skips(bool firearm, bool ruleComparesCategory)
        {
            return firearm && ruleComparesCategory;
        }
    }
}
