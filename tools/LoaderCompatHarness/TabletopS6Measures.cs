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
        /// The first frame at which a commanded unit has left its start by more than the threshold: frames and real seconds
        /// after the command, or null if it never did. Positions are horizontal distances from the start per frame.
        /// </summary>
        internal static int? FirstMotionFrame(IList<double> distances, double threshold)
        {
            if (distances == null) return null;
            for (int i = 0; i < distances.Count; i++) if (distances[i] > threshold) return i;
            return null;
        }

        /// <summary>
        /// Census residue: the names whose counts after a despawn exceed the counts before the summons existed. A census is
        /// name to count; a name missing from a census counts zero.
        /// </summary>
        internal static Dictionary<string, int> Residue(IDictionary<string, int> before, IDictionary<string, int> after)
        {
            var residue = new Dictionary<string, int>(StringComparer.Ordinal);
            if (after == null) return residue;
            foreach (KeyValuePair<string, int> entry in after)
            {
                int prior = before != null && before.TryGetValue(entry.Key, out int value) ? value : 0;
                if (entry.Value > prior) residue[entry.Key] = entry.Value - prior;
            }
            return residue;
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
