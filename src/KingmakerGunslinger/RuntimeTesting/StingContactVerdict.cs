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

        /// <summary>
        /// One resolved sting. It counts with the gap of the pose that was made for this very attack, or with what was missing for one. The
        /// pose of another sting, in the same frame or inside it, is not a measurement of this one.
        /// </summary>
        internal void Resolved(string missing, object attack, object poseMadeFor, Func<float> gap)
        {
            if (missing != null) NotMeasured(missing);
            else if (attack == null || !ReferenceEquals(attack, poseMadeFor)) NotMeasured(poseMadeFor == null ? "no-pose-for-this-sting" : "pose-of-another-attack");
            else Measured(gap());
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

    /// <summary>
    /// The attacks of a flying creature on its target that its scenario is about, for each summoned unit. For the wasp these are its stings
    /// alone. An attack that is not admitted is neither counted nor waited for, takes no picture and gets no geometry.
    /// </summary>
    internal sealed class FlightAttackLog<TUnit> where TUnit : class
    {
        private const string Wasp = "giant-wasp";
        private readonly string _creature;
        private readonly Dictionary<TUnit, int> _attacks = new Dictionary<TUnit, int>();

        internal FlightAttackLog(string creature) { _creature = creature; }

        internal int Required { get { return _creature == Wasp ? StingContactVerdict.RequiredStings : 1; } }

        internal bool Admit(TUnit unit, bool isSting)
        {
            if (_creature == null || _creature == Wasp && !isSting) return false;
            _attacks[unit] = Count(unit) + 1;
            return true;
        }

        internal int Count(TUnit unit)
        {
            int count;
            return _attacks.TryGetValue(unit, out count) ? count : 0;
        }

        /// <summary>Every unit has made as many as the scenario needs, so it may stop waiting.</summary>
        internal bool Reached(ICollection<TUnit> units) { return units.Count > 0 && units.All(unit => Count(unit) >= Required); }
    }
}
