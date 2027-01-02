using System;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Signature Deed's part of a deed's price. The price is settled in one order: the deed's ordinary cost for this use, then True
    /// Grit, then Signature Deed on whatever is still to be paid.
    /// </summary>
    internal static class SignatureDeedPolicy
    {
        internal const int RequiredGunslingerLevel = 11;

        /// <param name="ready">The actor has Signature Deed for this deed and has not used it this round.</param>
        internal static TrueGritDecision Apply(TrueGritDecision afterTrueGrit, int currentGrit, bool ready)
        {
            if (afterTrueGrit == null) throw new ArgumentNullException("afterTrueGrit");
            if (currentGrit < 0) throw new ArgumentOutOfRangeException("currentGrit");
            // A use that is already free leaves the feat for a later one, and an empty pool can't use the feat.
            if (!ready || currentGrit < 1 || afterTrueGrit.EffectiveCost < 1) return afterTrueGrit;
            int cost = afterTrueGrit.EffectiveCost - 1;
            return new TrueGritDecision(currentGrit >= cost, cost, cost == 0 || afterTrueGrit.RequiresPositiveGrit, true);
        }

        /// <summary>The combat-log line for a use that Signature Deed made cheaper.</summary>
        internal static string LogLine(string actor, string deed, TrueGritDecision paid)
        {
            if (paid == null) throw new ArgumentNullException("paid");
            return (string.IsNullOrWhiteSpace(actor) ? "Gunslinger" : actor.Trim()) + ": Signature Deed, " + deed + " costs " +
                paid.EffectiveCost + " grit instead of " + (paid.EffectiveCost + 1) + ".";
        }

        /// <summary>
        /// Whether the feat can be picked now: it is taken once, for one deed. Two feats picked in one visit count against each other,
        /// also before the first one's deed is chosen.
        /// </summary>
        internal static bool MayTake(bool hasAnyChoice, bool pickedElsewhereInThisVisit)
        {
            return !hasAnyChoice && !pickedElsewhereInThisVisit;
        }

        /// <summary>Turn-based: the actor's own turn starts its next round, whenever in the last round the feat was used.</summary>
        internal static bool TurnStartEndsUse(bool turnBasedCombat, bool ownTurn)
        {
            return turnBasedCombat && ownTurn;
        }
    }
}
