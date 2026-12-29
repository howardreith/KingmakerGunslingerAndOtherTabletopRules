using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Which looping rim animations one material controller has shown, and how many. The count divides the target brightness and
    /// never goes down, so a creature keeps the brightness it had when an effect ends. The animations themselves are held weakly:
    /// their effects are pooled by the game and may belong to another creature by now.
    /// </summary>
    internal sealed class RimAnimationShares<T> where T : class
    {
        private sealed class Entry
        {
            internal WeakReference Animation;
            internal int Frame;
        }

        private readonly List<Entry> _entries = new List<Entry>(2);

        /// <summary>How many different animations have arrived so far.</summary>
        internal int Arrived { get; private set; }

        /// <summary>
        /// Notes an animation the controller holds now. True when the present animations need the colour written again: this one
        /// is new, or it was not there in the previous frame and may have been written for another creature meanwhile.
        /// </summary>
        internal bool Observe(T animation, int frame)
        {
            for (int index = 0; index < _entries.Count; index++)
            {
                Entry entry = _entries[index];
                if (!ReferenceEquals(entry.Animation.Target, animation)) continue;
                bool returned = entry.Frame != frame && entry.Frame != frame - 1;
                entry.Frame = frame;
                return returned;
            }
            for (int index = _entries.Count - 1; index >= 0; index--)
                if (!_entries[index].Animation.IsAlive) _entries.RemoveAt(index);
            _entries.Add(new Entry { Animation = new WeakReference(animation), Frame = frame });
            Arrived++;
            return true;
        }
    }
}
