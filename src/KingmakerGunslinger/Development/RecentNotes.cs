using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// What was last noted about each of several others, valid for a short time. The others are held weakly: the holder of these
    /// notes can live for the whole campaign, and the others belong to one area. Nothing has to notice that the area is gone.
    /// A note must not refer to the one it is about.
    /// </summary>
    internal sealed class RecentNotes<TOther, TNote> where TOther : class where TNote : class, new()
    {
        private sealed class Entry
        {
            internal WeakReference About;
            internal TNote Note;
            internal double Time;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        /// <summary>How many notes are kept, valid or not.</summary>
        internal int Kept { get { return _entries.Count; } }

        /// <summary>The note about this one, to be written now. The first about anyone new also clears out the old ones.</summary>
        internal TNote Write(TOther about, double now, double seconds)
        {
            Entry entry = Of(about);
            if (entry == null)
            {
                for (int index = _entries.Count - 1; index >= 0; index--)
                    if (!IsValid(_entries[index], now, seconds) || !_entries[index].About.IsAlive) _entries.RemoveAt(index);
                _entries.Add(entry = new Entry { About = new WeakReference(about), Note = new TNote() });
            }
            entry.Time = now;
            return entry.Note;
        }

        /// <summary>The note about this one, or null when there is none from the last moments.</summary>
        internal TNote Read(TOther about, double now, double seconds)
        {
            Entry entry = Of(about);
            return entry != null && IsValid(entry, now, seconds) ? entry.Note : null;
        }

        // The clock can also stand earlier than a note, after an older save was loaded.
        private static bool IsValid(Entry entry, double now, double seconds) { return Math.Abs(now - entry.Time) <= seconds; }

        private Entry Of(TOther about)
        {
            for (int index = 0; index < _entries.Count; index++)
                if (ReferenceEquals(_entries[index].About.Target, about)) return _entries[index];
            return null;
        }
    }
}
