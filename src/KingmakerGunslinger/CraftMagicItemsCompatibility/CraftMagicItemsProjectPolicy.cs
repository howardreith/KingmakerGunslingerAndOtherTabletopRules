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

    internal enum CraftMagicItemsPaymentOutcome
    {
        NothingHappened = 0,
        Completed = 1,
        Undo = 2
    }

    /// <summary>Where a project's stashed input stood when the game was
    /// saved: the same place in the same stash names the live item after a
    /// load.</summary>
    internal sealed class StashedInputClaim
    {
        internal StashedInputClaim(object project, object input, int place,
            int stashCount, string identity)
        {
            Project = project;
            Input = input;
            Place = place;
            StashCount = stashCount;
            Identity = identity;
        }

        internal object Project { get; private set; }
        internal object Input { get; private set; }
        internal int Place { get; private set; }
        internal int StashCount { get; private set; }
        internal string Identity { get; private set; }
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
        /// The game saves the stash apart from the party, so a stashed project
        /// input loads as a copy. What was written down at the save says which
        /// live item it was. Contents alone prove nothing: a dropped bag can
        /// hold the same things. Returns the live item for each claim, or null
        /// where the record does not fit, two claims meet on one item, or
        /// another project already uses it.
        /// </summary>
        internal static object[] ResolveStashedInputs(
            IList<StashedInputClaim> claims, IList<object> live,
            Func<object, string> identity, Func<object, object> projectOf)
        {
            object[] found = claims.Select(claim => claim.StashCount ==
                    live.Count && claim.Place >= 0 && claim.Place <
                    live.Count && claim.Identity != null &&
                    claim.Identity == identity(live[claim.Place]) &&
                    claim.Identity == identity(claim.Input) ?
                    live[claim.Place] : null).ToArray();
            return found.Select((item, index) => item == null ||
                found.Count(value => ReferenceEquals(value, item)) != 1 ||
                projectOf(item) != null && !ReferenceEquals(projectOf(item),
                    claims[index].Project) ? null : item).ToArray();
        }

        /// <summary>
        /// The crafting mod reports nothing, so what is really there decides.
        /// A delivered item or a complete project is what was paid for, also
        /// if an error followed. Anything less is undone.
        /// </summary>
        internal static CraftMagicItemsPaymentOutcome Settle(bool delivered,
            bool queued, bool partlyQueued, bool paid, bool refused)
        {
            return delivered || queued ?
                CraftMagicItemsPaymentOutcome.Completed :
                paid || refused || partlyQueued ?
                CraftMagicItemsPaymentOutcome.Undo :
                CraftMagicItemsPaymentOutcome.NothingHappened;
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
