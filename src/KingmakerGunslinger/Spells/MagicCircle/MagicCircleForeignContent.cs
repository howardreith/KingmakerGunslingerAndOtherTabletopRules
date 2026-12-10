using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Spells.MagicCircle
{
    // The startup guard withdraws our Magic Circle when another mod's ability
    // is named like one. That decision is unchanged. The only abilities it
    // passes over are the ones listed here: encounter content of another mod
    // that was identified from a player's log and confirmed with that mod's
    // developer to be no player spell. Nothing is inferred about any other
    // ability: whether a player could learn an arbitrary named ability cannot
    // be read reliably from spell lists, features or parent links, so every
    // ability not listed keeps the released outcome.
    internal static class MagicCircleForeignContent
    {
        // Kingmaker Waking Rune, boss encounter (reported with 0.12.4). The
        // first is the boss's own spell, a copy of Protection from Good that
        // her encounter code puts in her spellbook and her AI action casts;
        // the second is a placeholder that can never be cast. Neither is on a
        // spell list or granted by any feature, unit or item. An entry applies
        // only while both the identity and the blueprint name match.
        private static readonly KeyValuePair<string, string>[] KnownEncounterAbilities = {
            new KeyValuePair<string, string>("bb1260811998ec02b9d6003258c34896", "KWR_VandianaMagicCircleSpell"),
            new KeyValuePair<string, string>("7946d5acca7ba466a2492a131a8bd96c", "KWR_A4Prepared_MagicCircleAgainstGood")
        };

        internal static bool NamedLikeCircle(string blueprintName, string displayName)
        {
            string text = ((blueprintName ?? string.Empty) + " " + (displayName ?? string.Empty)).ToLowerInvariant()
                .Replace(" ", string.Empty).Replace("_", string.Empty);
            return text.Contains("magiccircleagainst") || text.Contains("magiccirclefrom");
        }

        internal static bool IsKnownEncounterAbility(string assetGuid, string blueprintName)
        {
            return assetGuid != null && blueprintName != null && KnownEncounterAbilities.Any(known =>
                string.Equals(known.Key, assetGuid, StringComparison.Ordinal) &&
                string.Equals(known.Value, blueprintName, StringComparison.Ordinal));
        }
    }
}
