using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.Spells.MagicCircle
{
    // Another mod's Magic Circle competes with ours only where a player would
    // be offered both: on a class spell list that carries one of our grouped
    // spells. A name alone decides nothing. Story, creature and item abilities
    // of other mods may be called "Magic Circle against ..." without being
    // learnable anywhere, and a clone of a native spell keeps its donor's
    // spell-list metadata without being entered on any list, so neither a name
    // nor inherited metadata may switch our own spells and scrolls off.
    internal static class MagicCircleForeignContent
    {
        internal static bool NamedLikeCircle(string blueprintName, string displayName)
        {
            string text = ((blueprintName ?? string.Empty) + " " + (displayName ?? string.Empty)).ToLowerInvariant()
                .Replace(" ", string.Empty).Replace("_", string.Empty);
            return text.Contains("magiccircleagainst") || text.Contains("magiccirclefrom");
        }

        // named: the other mods' abilities named like a circle.
        // offeredBesideOurs: every entry of each class spell list that carries
        // one of our grouped spells. An ability is offered there as an entry
        // itself, as a variant of an entry, or through its variant parent.
        internal static T[] Competing<T>(IEnumerable<T> named, IEnumerable<T> offeredBesideOurs,
            Func<T, T> parent, Func<T, IEnumerable<T>> variants) where T : class
        {
            if (named == null || offeredBesideOurs == null || parent == null || variants == null) return new T[0];
            T[] entries = offeredBesideOurs.Where(entry => entry != null).ToArray();
            return named.Where(value => value != null && entries.Any(entry => ReferenceEquals(entry, value) ||
                ReferenceEquals(entry, parent(value)) ||
                (variants(entry) ?? Enumerable.Empty<T>()).Any(variant => ReferenceEquals(variant, value)))).ToArray();
        }
    }
}
