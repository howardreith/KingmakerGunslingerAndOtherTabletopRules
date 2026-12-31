using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    internal enum CraftMagicItemsProjectDecision
    {
        Proceed = 0,
        HoldMissingInput = 1,
        HoldUnsafeTransfer = 2
    }

    /// <summary>Engine-free rules for which firearm a crafting project may
    /// use and replace.</summary>
    internal static class CraftMagicItemsProjectPolicy
    {
        /// <summary>
        /// A firearm marker alone also exists on unavailable weapons. An
        /// upgrade needs the exact type of a recognized base; a new item needs
        /// the exact type of a creation base.
        /// </summary>
        internal static bool IsFirearmOfType(int firearmMarkerCount,
            object weaponType, IEnumerable<object> allowedTypes)
        {
            return firearmMarkerCount == 1 && weaponType != null &&
                allowedTypes != null && allowedTypes.Any(value =>
                    ReferenceEquals(value, weaponType));
        }

        /// <summary>
        /// The game saves the stash apart from the party. A stashed project
        /// input therefore loads as a copy inside a copy of the whole stash.
        /// Its own place there names the live item, provided every item of both
        /// stashes agrees. Returns that place, or -1.
        /// </summary>
        internal static int FindReloadedPlace<T>(T input, IList<T> savedCopy,
            IList<T> live, Func<T, T, bool> same) where T : class
        {
            if (input == null || savedCopy == null || live == null ||
                same == null || savedCopy.Count != live.Count) return -1;
            int place = -1;
            for (int index = 0; index < live.Count; index++)
            {
                if (!same(savedCopy[index], live[index])) return -1;
                if (ReferenceEquals(savedCopy[index], input)) place = index;
            }
            return place;
        }

        /// <summary>
        /// CMI replaces an unreachable project input with any item of the same
        /// blueprint. A firearm has its own round, condition and origin, so a
        /// look-alike must not pay for it: the project waits instead.
        /// </summary>
        internal static CraftMagicItemsProjectDecision DecideProject(
            bool firearmInput, bool inputReachable, bool lookAlikeAvailable,
            string transferRefusal)
        {
            if (!firearmInput) return CraftMagicItemsProjectDecision.Proceed;
            if (!inputReachable)
                return lookAlikeAvailable
                    ? CraftMagicItemsProjectDecision.HoldMissingInput
                    : CraftMagicItemsProjectDecision.Proceed;
            return string.IsNullOrEmpty(transferRefusal)
                ? CraftMagicItemsProjectDecision.Proceed
                : CraftMagicItemsProjectDecision.HoldUnsafeTransfer;
        }
    }
}
