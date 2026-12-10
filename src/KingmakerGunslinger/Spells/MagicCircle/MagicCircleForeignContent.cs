using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Spells.MagicCircle
{
    // Another mod's Magic Circle is a duplicate of ours only when a player
    // character can learn it: a spell list that players use offers it, as an
    // entry or as a variant an entry exposes. A name alone decides nothing.
    // Story, creature and item abilities of other mods may be called "Magic
    // Circle against ..." without being learnable anywhere. A copy of a native
    // spell keeps its donor's variant parent and spell-list metadata without
    // being a choice of that parent or an entry of any list, so neither the
    // name, the parent link nor inherited metadata may switch our own spells
    // and scrolls off.
    internal static class MagicCircleForeignContent
    {
        internal static bool NamedLikeCircle(string blueprintName, string displayName)
        {
            string text = ((blueprintName ?? string.Empty) + " " + (displayName ?? string.Empty)).ToLowerInvariant()
                .Replace(" ", string.Empty).Replace("_", string.Empty);
            return text.Contains("magiccircleagainst") || text.Contains("magiccirclefrom");
        }

        // named: the other mods' abilities named like a circle.
        // offeredToPlayers: every entry of each spell list that players use.
        // An ability is offered as an entry itself or as a variant that an
        // entry exposes. Its own parent link is not evidence of either.
        internal static T[] Competing<T>(IEnumerable<T> named, IEnumerable<T> offeredToPlayers,
            Func<T, IEnumerable<T>> variants) where T : class
        {
            if (named == null || offeredToPlayers == null || variants == null) return new T[0];
            T[] entries = offeredToPlayers.Where(entry => entry != null).ToArray();
            return named.Where(value => value != null && entries.Any(entry => ReferenceEquals(entry, value) ||
                (variants(entry) ?? Enumerable.Empty<T>()).Any(variant => ReferenceEquals(variant, value)))).ToArray();
        }
    }
}
