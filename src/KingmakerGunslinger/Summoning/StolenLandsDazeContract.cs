namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// What the finished native Daze says about Stolen Lands Fixes, and what to do about it. Only the whole known shape
    /// is joined: an immunity buff that the spell gives once, behind its own check, and that it refuses when targeting.
    /// </summary>
    internal sealed class StolenLandsDazeContract
    {
        internal const string Absent = "absent";
        internal const string Unrecognized = "unrecognized";
        internal const string LillendOnly = "lillend-only";
        internal const string Shared = "shared";

        internal bool MarkerExists, MarkerIsBuff, TargetingRefuses, ProviderRuns;
        internal int Effects, Grants, GuardedGrants, OtherBuffs;

        /// <summary>The disposition, and for an unrecognized shape the first thing that differs.</summary>
        internal string Judge(bool published, out string difference)
        {
            difference = null;
            // Not installed, switched off at the start, or with its Daze option off: nothing was changed.
            if (!MarkerExists && !TargetingRefuses && Grants == 0 && (!ProviderRuns || OtherBuffs == 0)) return Absent;
            if (!MarkerExists && !TargetingRefuses && Grants == 0) difference = "the spell gives a buff that is not the known immunity";
            else if (!ProviderRuns) difference = "the mod is not running";
            else if (!MarkerIsBuff) difference = "its immunity is not a registered buff";
            else if (Effects != 1) difference = "the spell does not have one effect";
            else if (Grants != 1 || GuardedGrants != 1) difference = "its immunity is not given once, behind its own check";
            else if (!TargetingRefuses) difference = "its immunity is not checked when targeting";
            return difference != null ? Unrecognized : published ? Shared : LillendOnly;
        }
    }
}
