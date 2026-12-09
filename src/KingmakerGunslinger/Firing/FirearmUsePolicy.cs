namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// The owner's access rule for player firearm use (2026-12-09): a character in the player's party fires this
    /// mod's firearms only while it owns the grit class feature (a Gunslinger level, including the Mysterious
    /// Stranger's alternate grit). Owning the feature counts at zero grit points. Proficiency from any source, a feat,
    /// an item or a leftover grit pool does not grant use on its own. Carrying, equipping, trading and reloading stay
    /// available, so loot and inventory keep working. Characters outside the party are not restricted.
    /// </summary>
    internal static class FirearmUsePolicy
    {
        internal const string Requirement = "firing a firearm requires the grit class feature (a Gunslinger level)";

        /// <summary>Real seconds between repeated warnings for the same character (automatic attacks retry often).</summary>
        internal const double WarningIntervalSeconds = 3d;

        internal static bool MayFire(bool playerParty, bool hasClassGrit)
        {
            return !playerParty || hasClassGrit;
        }

        internal static string DeniedMessage(string characterName, string firearmName)
        {
            return (string.IsNullOrEmpty(characterName) ? "This character" : characterName) + " cannot fire " +
                (string.IsNullOrEmpty(firearmName) ? "a firearm" : firearmName) + ": " + Requirement + ".";
        }

        internal static bool ShouldWarn(double now, double? lastWarned)
        {
            return !lastWarned.HasValue || now < lastWarned.Value || now - lastWarned.Value >= WarningIntervalSeconds;
        }
    }
}
