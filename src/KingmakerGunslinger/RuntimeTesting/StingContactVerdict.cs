using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>
    /// The visible contact of a creature's stings, one entry for every sting that the game resolved, in order. A sting that could
    /// not be measured is an entry too, with its reason, so a later good one never takes its place.
    /// </summary>
    internal sealed class StingContactVerdict
    {
        internal const int RequiredStings = 2;
        internal const float MaximumGapMeters = 0.25f;

        private struct Entry { internal float Gap; internal string Failure; }

        private readonly List<Entry> _stings = new List<Entry>();

        internal int Stings { get { return _stings.Count; } }

        internal void Measured(float gap)
        {
            bool valid = !float.IsNaN(gap) && !float.IsInfinity(gap) && gap >= 0f;
            _stings.Add(new Entry { Gap = gap, Failure = valid ? null : "no-pose-this-frame" });
        }

        internal void NotMeasured(string reason)
        {
            _stings.Add(new Entry { Gap = -1f, Failure = string.IsNullOrEmpty(reason) ? "unknown" : reason });
        }

        /// <summary>The first two stings were both measured, and each touched within the limit.</summary>
        internal bool Passed
        {
            get { return _stings.Count >= RequiredStings && _stings.Take(RequiredStings).All(sting => sting.Failure == null && sting.Gap <= MaximumGapMeters); }
        }

        internal string Describe()
        {
            return "stings=" + _stings.Count + ";bakedGaps=" + string.Join(",", _stings.Select(sting =>
                sting.Failure ?? sting.Gap.ToString("0.###", CultureInfo.InvariantCulture)).ToArray());
        }
    }
}
