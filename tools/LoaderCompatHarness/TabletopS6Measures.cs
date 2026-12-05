using System;
using System.Collections.Generic;
using System.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Tabletop follow-up Sprint 6 (VER-03): the game-free rules the Sprint 6 probes apply, so the domain suite can
    /// exercise them (tests: tabletop-s6-measures.*). Nothing here touches the game.
    /// </summary>
    internal static class TabletopS6Measures
    {
        /// <summary>Order statistics of a sample; the percentile is the nearest-rank value (no interpolation).</summary>
        internal sealed class Summary
        {
            public int Count;
            public double Mean, Median, P95, P99, Max, Min;
        }

        internal static Summary Summarize(IEnumerable<double> values)
        {
            double[] sorted = (values ?? Enumerable.Empty<double>()).Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).OrderBy(v => v).ToArray();
            var summary = new Summary { Count = sorted.Length };
            if (sorted.Length == 0) return summary;
            summary.Mean = sorted.Average();
            summary.Median = Rank(sorted, 0.50);
            summary.P95 = Rank(sorted, 0.95);
            summary.P99 = Rank(sorted, 0.99);
            summary.Min = sorted[0];
            summary.Max = sorted[sorted.Length - 1];
            return summary;
        }

        /// <summary>Nearest-rank percentile of an ascending array: the value at ceil(p*n) (1-based).</summary>
        internal static double Rank(double[] ascending, double p)
        {
            if (ascending == null || ascending.Length == 0) throw new ArgumentException("A nonempty sample is required.", "ascending");
            if (p <= 0) return ascending[0];
            int rank = (int)Math.Ceiling(p * ascending.Length);
            return ascending[Math.Min(Math.Max(rank, 1), ascending.Length) - 1];
        }

        /// <summary>
        /// A summon's removal relative to its native lifetime end, both in game seconds from the same origin. Null when the
        /// removal fits the expiry window [end - early, end + late]; otherwise the reason.
        /// </summary>
        internal static string ExpiryVerdict(double lifetimeEnd, double removedAt, double early, double late)
        {
            if (lifetimeEnd < 0) return "no native lifetime end was read";
            if (removedAt < 0) return "the summon was not removed";
            if (removedAt < lifetimeEnd - early) return "removed " + Math.Round(lifetimeEnd - removedAt, 2) + " s before its native lifetime end";
            if (removedAt > lifetimeEnd + late) return "removed " + Math.Round(removedAt - lifetimeEnd, 2) + " s after its native lifetime end";
            return null;
        }

        /// <summary>
        /// Horizontal progress, in metres, of a unit from its start toward its commanded target: the displacement projected on
        /// the start-to-target direction. A body pushed sideways or backwards by a neighbour makes no progress. Zero when the
        /// target is the start.
        /// </summary>
        internal static double ProgressToward(double fromX, double fromZ, double x, double z, double toX, double toZ)
        {
            double dx = toX - fromX, dz = toZ - fromZ, length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 1e-6) return 0;
            return ((x - fromX) * dx + (z - fromZ) * dz) / length;
        }

        /// <summary>
        /// A summon's native lifetime end after a fresh load against the end it had when the save was written, both absolute
        /// game time in ticks (zero when absent, permanent or expired). Null when they agree within the tolerance; otherwise
        /// the reason (a reset or shortened lifetime).
        /// </summary>
        internal static string LifetimeContinuity(long savedEndTicks, long loadedEndTicks, long toleranceTicks)
        {
            if (savedEndTicks <= 0) return "no saved lifetime end";
            if (loadedEndTicks <= 0) return "no lifetime end after the load";
            long difference = loadedEndTicks - savedEndTicks;
            if (Math.Abs(difference) > toleranceTicks) return "lifetime end moved by " + Math.Round(difference / (double)TimeSpan.TicksPerSecond, 2) + " s across the save and load";
            return null;
        }

        /// <summary>A participant name that carries a saved absolute game time in ticks, so a fresh process can compare.</summary>
        internal static string EncodeName(string prefix, long ticks) { return prefix + "|" + ticks.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        internal static bool TryDecodeName(string name, string prefix, out long ticks)
        {
            ticks = 0;
            if (string.IsNullOrEmpty(name) || !name.StartsWith(prefix + "|", StringComparison.Ordinal)) return false;
            return long.TryParse(name.Substring(prefix.Length + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ticks) && ticks > 0;
        }

        /// <summary>
        /// The cycle workload precondition: every summon of the cycle present with at least the minimum native lifetime left
        /// when its movement is commanded. Null when met; otherwise the reason.
        /// </summary>
        internal static string WorkloadVerdict(IList<double?> lifetimes, int expected, double minimumSeconds)
        {
            if (lifetimes == null || lifetimes.Count != expected) return "expected " + expected + " summons, got " + (lifetimes == null ? 0 : lifetimes.Count);
            for (int i = 0; i < lifetimes.Count; i++)
            {
                if (!lifetimes[i].HasValue) return "summon " + i + " has no native lifetime when moved";
                if (lifetimes[i].Value < minimumSeconds) return "summon " + i + " has only " + Math.Round(lifetimes[i].Value, 2) + " s of lifetime when moved";
            }
            return null;
        }

        /// <summary>The per-instance product resource prefix a Salamander view owns (SalamanderHumanVisualAttachment).</summary>
        internal const string SalamanderOwnedPrefix = "KMG_SalamanderHuman_";

        /// <summary>Groups object names by the product-owned Salamander prefix, ignoring the per-view instance id.</summary>
        internal static string OwnedKind(string name)
        {
            if (string.IsNullOrEmpty(name) || !name.StartsWith(SalamanderOwnedPrefix, StringComparison.Ordinal)) return null;
            string rest = name.Substring(SalamanderOwnedPrefix.Length);
            int underscore = rest.IndexOf('_');
            return underscore < 0 ? "view" : rest.Substring(underscore + 1);
        }
    }
}
