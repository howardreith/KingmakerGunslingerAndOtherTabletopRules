using System;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// What Deadeye costs. Arming costs nothing and needs at least 1 grit. The shot itself costs 1 grit for each range increment
    /// after the first, less True Grit and Signature Deed, and is paid once when the shot is made. This is the only place that decides the price, for
    /// the preview, the refusal and the payment. (Before this, arming cost a flat 1 grit, whatever the range.)
    /// </summary>
    internal static class DeadeyeCostPolicy
    {
        /// <summary>While Deadeye is armed another use changes nothing: no second state, no longer time, no price.</summary>
        internal static bool MayArm(int currentGrit, bool armed)
        {
            return currentGrit > 0 && !armed;
        }

        internal static int BaseCost(int rangeIncrement)
        {
            if (rangeIncrement < 1) throw new ArgumentOutOfRangeException("rangeIncrement");
            return rangeIncrement - 1;
        }

        internal static TrueGritDecision Shot(int rangeIncrement, int currentGrit, bool trueGritSelected, bool signatureReady = false)
        {
            return SignatureDeedPolicy.Apply(new TrueGritService().Evaluate(new TrueGritRequest(currentGrit, BaseCost(rangeIncrement),
                trueGritSelected, false)), currentGrit, signatureReady);
        }

        /// <summary>
        /// The price of this shooter's next shot. A target beyond the last range increment is first approached to that increment, and
        /// the shot is priced there.
        /// </summary>
        internal static DeadeyeShotQuote Quote(FirearmRangeBand band, int currentGrit, bool trueGritSelected, bool signatureReady = false)
        {
            if (band == null) throw new ArgumentNullException("band");
            int increment = Math.Min(band.Number, FirearmRangeBandPolicy.MaximumIncrements);
            return new DeadeyeShotQuote(band, increment, currentGrit, Shot(increment, currentGrit, trueGritSelected, signatureReady));
        }
    }

    internal sealed class DeadeyeShotQuote
    {
        internal DeadeyeShotQuote(FirearmRangeBand band, int increment, int grit, TrueGritDecision cost)
        {
            Band = band;
            Increment = increment;
            Grit = grit;
            Cost = cost;
        }

        internal FirearmRangeBand Band { get; private set; }
        /// <summary>The range increment that the shot is priced for.</summary>
        internal int Increment { get; private set; }
        internal int Grit { get; private set; }
        internal TrueGritDecision Cost { get; private set; }
        internal bool AfterMoving { get { return !Band.InRange; } }
        internal bool Affordable { get { return Cost.Available; } }
        /// <summary>The grit the shooter must have. True Grit or Signature Deed can make a shot free, but it still asks for 1 grit in the pool.</summary>
        internal int Needed { get { return Cost.NativeCheckCost; } }
    }

    /// <summary>What the player reads about a shot before it is made, and when Deadeye refuses one.</summary>
    internal static class DeadeyeText
    {
        /// <summary>Two lines at the cursor: where the shot falls, and the defense it targets with Deadeye's price.</summary>
        /// <param name="quote">The price while Deadeye is armed, or null.</param>
        /// <param name="paid">Deadeye was armed and paid for before the price moved to the shot.</param>
        internal static string Preview(FirearmRangeBand band, DeadeyeShotQuote quote, bool paid)
        {
            if (band == null) throw new ArgumentNullException("band");
            string range = band.InRange ? FirearmRangeText.Shot(band) : FirearmRangeText.Feet(band) + " ft., out of range (" +
                band.MaximumFeet.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " ft.)";
            if (quote == null)
                return !band.InRange ? range : range + "\n" + (band.Number == 1 ? "Touch AC"
                    : paid && band.Number <= DeadeyeService.PaidIncrements ? "Touch AC with Deadeye (already paid)" : "Normal AC");
            if (!quote.Affordable) return range + "\nDeadeye needs " + quote.Needed + " grit. You have " + quote.Grit + ".";
            return range + "\n" + (quote.Increment == 1 ? "Touch AC, Deadeye costs 0 grit"
                : "Touch AC with Deadeye, " + quote.Cost.EffectiveCost + " grit") + (quote.AfterMoving ? " after moving closer" : "");
        }

        internal static string Refusal(DeadeyeShotQuote quote)
        {
            if (quote == null) throw new ArgumentNullException("quote");
            return "Deadeye needs " + quote.Needed + " grit for this shot (range increment " + quote.Increment + "). You have " +
                quote.Grit + ". Cancel Deadeye to attack without it.";
        }
    }
}
