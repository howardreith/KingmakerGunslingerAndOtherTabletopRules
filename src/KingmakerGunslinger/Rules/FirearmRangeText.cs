using System;
using System.Globalization;

namespace KingmakerGunslinger.Rules
{
    /// <summary>What the combat log and the refusals say about a shot's range.</summary>
    internal static class FirearmRangeText
    {
        /// <summary>The distance, the increment and its penalty: "47 ft., range increment 3, –4".</summary>
        internal static string Shot(FirearmRangeBand band)
        {
            if (band == null) throw new ArgumentNullException("band");
            return Feet(band) + " ft., range increment " + band.Number.ToString(CultureInfo.InvariantCulture) +
                (band.AttackPenalty == 0 ? "" : ", –" + (-band.AttackPenalty).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// The distance to a tenth of a foot. One that lies just beyond a boundary is never shown as the boundary itself, because the
        /// shot already belongs to the farther increment.
        /// </summary>
        internal static string Feet(FirearmRangeBand band)
        {
            double near = band.IncrementFeet * (band.Number - 1), shown = Math.Round(band.EdgeFeet, 1, MidpointRounding.AwayFromZero);
            return (band.Number > 1 && shown <= near ? band.EdgeFeet.ToString("0.0#", CultureInfo.InvariantCulture)
                : shown.ToString("0.#", CultureInfo.InvariantCulture));
        }

        internal static string OutOfRange(FirearmRangeBand band)
        {
            if (band == null) throw new ArgumentNullException("band");
            return "The target is out of range. This firearm reaches " + band.MaximumFeet.ToString("0.#", CultureInfo.InvariantCulture) + " feet.";
        }
    }
}
