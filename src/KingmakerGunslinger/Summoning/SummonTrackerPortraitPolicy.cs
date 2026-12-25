using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>What the game itself shows for a unit in the initiative tracker.</summary>
    internal enum SummonNativePicture
    {
        /// <summary>The creature's own picture, or one that is not known to be wrong.</summary>
        Own,
        /// <summary>No picture: the tracker draws its helmet placeholder.</summary>
        Missing,
        /// <summary>The picture the game gives to a different creature.</summary>
        AnotherCreature
    }

    /// <summary>
    /// The menus offer eleven of the game's own creatures. Seen in the game,
    /// nine show a fitting picture in the initiative tracker. Movanic Deva has
    /// none and Axiomite shows the Mite's. Those two use the art their menu
    /// entry already shows, in the tracker only, and only when the summon came
    /// from one of this mod's entries for that creature.
    /// </summary>
    internal static class SummonTrackerPortraitPolicy
    {
        internal const string MovanicDevaUnit = "afe56099ff6046b40a359b7562c0424e";
        internal const string AxiomiteUnit = "5adafaa653dc4de40b3ac73fa002a2ec";
        /// <summary>The creature whose picture the game gives to the Axiomite.</summary>
        internal const string MiteUnit = "0c433dcdefcaaeb4db78b07c3ebf4c94";

        private static readonly Dictionary<string, string> ArtKeys =
            new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { MovanicDevaUnit, "movanic-deva" }, { AxiomiteUnit, "axiomite" }
        };

        private static readonly Dictionary<string, HashSet<string>> Sources = BuildSources();

        internal static IEnumerable<string> ArtKeysInUse { get { return ArtKeys.Values; } }

        internal static bool IsCandidate(string unitGuid)
        { return unitGuid != null && ArtKeys.ContainsKey(unitGuid); }

        /// <summary>The art key to show instead of the game's picture, or null to leave the game alone.</summary>
        internal static string ArtKeyFor(string unitGuid, bool moduleActive, bool unitHasOwnPortrait,
            string sourceAbilityName, bool sourceSpawnsOnlyThisUnit, SummonNativePicture native)
        {
            if (!moduleActive || unitHasOwnPortrait || !sourceSpawnsOnlyThisUnit || !IsCandidate(unitGuid) ||
                sourceAbilityName == null || !Sources[unitGuid].Contains(sourceAbilityName)) return null;
            SummonNativePicture defect = unitGuid == MovanicDevaUnit
                ? SummonNativePicture.Missing : SummonNativePicture.AnotherCreature;
            return native == defect ? ArtKeys[unitGuid] : null;
        }

        /// <summary>
        /// The exact entries, spell and class, that summon the creature. A
        /// class's preserved original cast is the game's and is not listed.
        /// </summary>
        internal static IEnumerable<string> SourceNames(string unitGuid) { return Sources[unitGuid]; }

        private static Dictionary<string, HashSet<string>> BuildSources()
        {
            return ArtKeys.Keys.ToDictionary(unit => unit, unit => new HashSet<string>(
                SummonNativeExpansionCatalog.All.Where(option => option.UnitGuid == unit).SelectMany(option =>
                    new[] { option.Symbol }.Concat(AlternateSummoningSourceCatalog.Identities
                        .Where(host => host.Family == option.Family && host.Tiers.Contains(option.Tier))
                        .Select(host => AlternateSummoningProjection.NativeOptionSymbol(host.Key, option))))
                .Select(symbol => symbol.Replace('.', '_')), StringComparer.Ordinal), StringComparer.Ordinal);
        }
    }
}
