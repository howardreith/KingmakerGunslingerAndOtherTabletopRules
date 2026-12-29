using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Frame lengths of one window, with the engine's own frame numbers. Sampled once in each frame. At the sample in frame N the
    /// engine reports how long frame N-1 took, so a row names N-1. The collection count and the managed heap are differences between
    /// the two samples: from somewhere inside frame N-1 to somewhere inside frame N. A collection that lengthened a frame can
    /// therefore stand in that frame's row or in the one before it, and standing there does not show that it was the cause.
    /// A frame that was not sampled makes an interval of several frames; it is flagged and left out of every figure.
    /// </summary>
    internal sealed class FrameRecord
    {
        internal struct Row
        {
            internal int Frame, Skipped, Collections;
            internal double Milliseconds;
            internal long HeapChange;
        }

        private readonly Row[] _rows;
        private int _lastFrame, _collections;
        private long _heap;
        private bool _armed;

        internal FrameRecord(int capacity) { _rows = new Row[capacity]; }

        internal int Count { get; private set; }
        /// <summary>Samples that found no room. A window with any of them is not complete.</summary>
        internal int Overflow { get; private set; }

        internal void Sample(int frame, double previousFrameMilliseconds, int collections, long heap)
        {
            if (_armed && frame == _lastFrame) return;
            if (_armed)
            {
                if (Count == _rows.Length) Overflow++;
                else
                    _rows[Count++] = new Row { Frame = frame - 1, Skipped = frame - _lastFrame - 1, Milliseconds = previousFrameMilliseconds,
                        Collections = collections - _collections, HeapChange = heap - _heap };
            }
            _armed = true;
            _lastFrame = frame;
            _collections = collections;
            _heap = heap;
        }

        internal string Csv()
        {
            var text = new StringBuilder("engine_frame,frame_ms,skipped_before,collections_between_samples,heap_change_bytes\n");
            for (int i = 0; i < Count; i++)
                text.Append(_rows[i].Frame).Append(',').Append(_rows[i].Milliseconds.ToString("0.####", CultureInfo.InvariantCulture)).Append(',').Append(_rows[i].Skipped)
                    .Append(',').Append(_rows[i].Collections).Append(',').Append(_rows[i].HeapChange).Append('\n');
            return text.ToString();
        }

        internal Dictionary<string, object> Summary()
        {
            Row[] kept = _rows.Take(Count).Where(row => row.Skipped == 0).ToArray();
            double[] sorted = kept.Select(row => row.Milliseconds).OrderBy(value => value).ToArray();
            Func<double, double> rank = share => sorted.Length == 0 ? 0 : Math.Round(sorted[Math.Max(0, (int)Math.Ceiling(share * sorted.Length) - 1)], 3);
            var collected = new HashSet<int>(_rows.Take(Count).Where(row => row.Collections != 0).Select(row => row.Frame));
            Row[] slow = kept.Where(row => row.Milliseconds > 50).ToArray();
            Row[] quiet = kept.Where(row => row.Collections == 0).ToArray();
            double seconds = sorted.Sum() / 1000, clock = 0;
            var gaps = new List<double>();
            double last = -1;
            foreach (Row row in kept)
            {
                clock += row.Milliseconds / 1000;
                if (row.Milliseconds <= 50) continue;
                if (last >= 0) gaps.Add(Math.Round(clock - last, 2));
                last = clock;
            }
            return new Dictionary<string, object>
            {
                ["complete"] = Overflow == 0 && kept.Length == Count, ["frames"] = kept.Length, ["samplesWithoutRoom"] = Overflow,
                ["intervalsLeftOut"] = Count - kept.Length, ["framesNotSampled"] = _rows.Take(Count).Sum(row => row.Skipped),
                ["firstFrame"] = Count == 0 ? -1 : _rows[0].Frame, ["lastFrame"] = Count == 0 ? -1 : _rows[Count - 1].Frame,
                ["seconds"] = Math.Round(seconds, 2), ["medianMs"] = rank(0.5), ["p95Ms"] = rank(0.95), ["p99Ms"] = rank(0.99), ["maxMs"] = rank(1),
                ["above33"] = sorted.Count(value => value > 33.3), ["above50"] = slow.Length, ["above100"] = sorted.Count(value => value > 100),
                ["slowFrames"] = string.Join(" ", slow.Select(row => row.Frame + "=" + row.Milliseconds.ToString("0.#", CultureInfo.InvariantCulture))),
                ["secondsBetweenSlowFrames"] = string.Join(" ", gaps.Select(gap => gap.ToString("0.##", CultureInfo.InvariantCulture))),
                ["samplesWithCollections"] = kept.Count(row => row.Collections != 0),
                ["slowWithCollectionInSameSample"] = slow.Count(row => row.Collections != 0),
                ["slowWithCollectionInSameOrPreviousSample"] = slow.Count(row => row.Collections != 0 || collected.Contains(row.Frame - 1)),
                // The heap of the whole process, of every mod and the engine. What a collection took away hides growth, so its intervals are left out.
                ["positiveHeapChangeBytes"] = quiet.Sum(row => Math.Max(0, row.HeapChange)), ["heapIntervals"] = quiet.Length
            };
        }
    }

    /// <summary>
    /// The samples that belong to a window between two times. A sample reports the frame before it, so the first one at or after the end is
    /// taken too, once: it carries the frame that was running at the end, however long that took. The window is as long as its samples say.
    /// What has to match between launches is read in the first and in the last sample, not when the walk around the window happens to end.
    /// </summary>
    internal sealed class TimedWindow
    {
        private readonly double _from, _to;
        private readonly Action _opens, _closes;
        private double _began, _ended;
        private int _lastFrame;

        internal TimedWindow(double from, double to, Action opens = null, Action closes = null) { _from = from; _to = to; _opens = opens; _closes = closes; }

        internal bool Open { get; private set; }
        internal bool Closed { get; private set; }
        internal double Seconds { get { return _ended - _began; } }

        internal bool Take(double now, int frame)
        {
            if (Closed || now < _from || Open && frame == _lastFrame) return false;
            bool first = !Open;
            if (first) _began = now;
            Open = true;
            _ended = now;
            _lastFrame = frame;
            Closed = now >= _to;
            if (first && _opens != null) _opens();
            if (Closed && _closes != null) _closes();
            return true;
        }
    }

    /// <summary>One walker of the long walk: its buffs at both ends of the measured time, and the way it covered in it.</summary>
    internal sealed class WalkerRecord
    {
        internal string[] Before, After;
        internal double Meters;
        internal int Frames, FramesMoving;
    }

    /// <summary>Whether a long walk measured what it is meant to: every frame, six equal walkers, and walking.</summary>
    internal static class LongWalkRules
    {
        internal const double ShareOfTime = 0.95, ShareMoving = 0.8, SlowestMetersPerSecond = 0.5;

        /// <summary>The buffs that a valid walk needs, by name and blueprint. A name that was not found stays in the list, so that no walker can have it.</summary>
        internal static string[] Planned(IEnumerable<string> names, IDictionary<string, string> found)
        {
            return names.Select(name => { string id; return name + " " + (found.TryGetValue(name, out id) ? id : "(not found)"); }).ToArray();
        }

        internal static List<string> Problems(bool complete, double seconds, double planned, string[] buffs, IList<WalkerRecord> walkers)
        {
            var problems = new List<string>();
            if (!complete) problems.Add("the window is not complete: a frame was not sampled, or there was no room for it");
            if (!(seconds >= planned * ShareOfTime)) problems.Add("only " + seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s of " + planned.ToString("0.#", CultureInfo.InvariantCulture) + " s were measured");
            if (walkers.Count != 6) problems.Add(walkers.Count + " walkers instead of six");
            if (buffs.Length == 0) problems.Add("no buffs were planned");
            // What the creatures carry besides the planned buffs may be there, as long as it is the same for all of them all the time.
            string[] same = walkers.Count == 0 || walkers[0].Before == null ? new string[0] : walkers[0].Before.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < walkers.Count; i++)
            {
                WalkerRecord walker = walkers[i];
                foreach (var end in new[] { new KeyValuePair<string, string[]>("before", walker.Before), new KeyValuePair<string, string[]>("after", walker.After) })
                    if (end.Value == null || buffs.Except(end.Value, StringComparer.Ordinal).Any()) problems.Add("walker " + i + " did not have every planned buff " + end.Key + " the measured time");
                    else if (!same.SequenceEqual(end.Value.OrderBy(value => value, StringComparer.Ordinal), StringComparer.Ordinal))
                        problems.Add("walker " + i + " did not have the same buffs as the others " + end.Key + " the measured time");
                if (!(walker.Meters >= seconds * SlowestMetersPerSecond)) problems.Add("walker " + i + " covered only " + walker.Meters.ToString("0.#", CultureInfo.InvariantCulture) + " m");
                if (walker.Frames == 0 || walker.FramesMoving < walker.Frames * ShareMoving) problems.Add("walker " + i + " moved in " + walker.FramesMoving + " of " + walker.Frames + " frames");
            }
            return problems;
        }
    }
}
