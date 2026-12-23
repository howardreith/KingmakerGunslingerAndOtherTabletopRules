namespace KingmakerGunslinger.AidAnotherCompatibility
{
    /// <summary>
    /// The structure Favored Class's halfling Helpful trait must have. Its identity is proven separately by blueprint
    /// GUID and internal name. Its display name is player-facing text that a translation may change, so it is never
    /// read here: requiring the English word blocked every route that shares this contract, including Heirloom Weapon.
    /// </summary>
    internal static class FavoredClassHelpfulPolicy
    {
        internal const string FailurePrefix = "favored-class-helpful-structure";

        /// <summary>The failed structural condition, or null when the trait has the verified structure.</summary>
        internal static string FailedCheck(int ranks, bool hideInUi, bool isClassFeature, int groupCount, bool hasTraitGroup)
        {
            if (ranks != 1) return FailurePrefix + ":ranks";
            if (hideInUi) return FailurePrefix + ":hidden";
            if (isClassFeature) return FailurePrefix + ":class-feature";
            if (groupCount != 1 || !hasTraitGroup) return FailurePrefix + ":trait-group";
            return null;
        }
    }
}
