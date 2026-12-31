using System;
using System.Collections.Generic;
using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FrameRecordTests
    {
        internal static void NamesTheFrameThatWasSlow()
        {
            var record = new FrameRecord(10);
            // Frame 501 takes 191 ms and collects before its own sample. The engine reports its length in frame 502.
            record.Sample(500, 9, 3, 1000);
            record.Sample(501, 10, 4, 600);
            record.Sample(501, 10, 4, 600);
            record.Sample(502, 191, 4, 700);
            record.Sample(503, 11, 4, 650);
            string[] lines = record.Csv().Trim().Split('\n');
            Assertions.Equal("500,10,0,1,-400", lines[1], "the length of frame 500; the collection of 501 falls between its samples");
            Assertions.Equal("501,191,0,0,100", lines[2], "the slow frame under its own number");
            Dictionary<string, object> summary = record.Summary();
            Assertions.Equal("501=191", (string)summary["slowFrames"], "slow frames by number");
            Assertions.Equal(0, (int)summary["slowWithCollectionInSameSample"], "nothing in the same row");
            Assertions.Equal(1, (int)summary["slowWithCollectionInSameOrPreviousSample"], "the row before it");
            Assertions.Equal(100L, (long)summary["positiveHeapChangeBytes"], "growth only, and not across a collection");
            Assertions.Equal(2, (int)summary["heapIntervals"], "intervals without a collection");
            Assertions.True((bool)summary["complete"], "nothing missing");
        }

        internal static void FlagsWhatItMissed()
        {
            var record = new FrameRecord(3);
            record.Sample(10, 5, 0, 0);
            record.Sample(14, 400, 0, 5000);
            record.Sample(15, 6, 0, 5001);
            Dictionary<string, object> summary = record.Summary();
            Assertions.False((bool)summary["complete"], "frames were not sampled");
            Assertions.Equal(1, (int)summary["intervalsLeftOut"], "one interval of several frames");
            Assertions.Equal(3, (int)summary["framesNotSampled"], "frames 11, 12 and 13");
            Assertions.Equal(1, (int)summary["frames"], "is left out of the figures");
            Assertions.Equal(0, (int)summary["above50"], "and of the slow frames");
            Assertions.Equal(1L, (long)summary["positiveHeapChangeBytes"], "and of the growth");
            record.Sample(16, 6, 0, 5001);
            record.Sample(17, 6, 0, 5001);
            Assertions.Equal(1, (int)record.Summary()["samplesWithoutRoom"], "a full buffer says so");
            Assertions.Equal(3, record.Count, "and keeps what it has");
        }

        internal static void ATimedWindowKeepsTheFrameThatCrossesItsEnd()
        {
            foreach (bool hitch in new[] { false, true })
            {
                string at = hitch ? "a hitch across the end" : "an ordinary end";
                var time = new TimedWindow(30, 150);
                var record = new FrameRecord(20000);
                int taken = 0, walkersFrames = 0;
                double last = 0;
                // 100 frames in each second. The hitch runs from 149.9 to 150.1 s, and the sample after it reports it.
                for (int frame = 0, hundredths = 0; hundredths <= 15500; frame++, hundredths += hitch && hundredths == 14990 ? 20 : 1)
                    for (int look = 0; look < 2; look++)
                    {
                        double now = hundredths / 100.0;
                        bool first = !time.Open;
                        if (!time.Take(now, frame)) continue;
                        taken++;
                        if (!first) walkersFrames++;
                        record.Sample(frame, (now - last) * 1000, 0, 0);
                        last = now;
                    }
                Dictionary<string, object> summary = record.Summary();
                Assertions.True(time.Closed && (bool)summary["complete"], at + ": closed, nothing missing");
                Assertions.Equal(hitch ? 200.0 : 10.0, (double)summary["maxMs"], at + ": the longest frame");
                Assertions.Equal(hitch ? 1 : 0, (int)summary["above50"], at + ": counted once");
                Assertions.Equal(hitch ? 120.1 : 120.0, Math.Round(time.Seconds, 3), at + ": the time it really took");
                Assertions.Equal(Math.Round(time.Seconds, 2), (double)summary["seconds"], at + ": and the frames add up to it");
                Assertions.Equal(hitch ? 11992 : 12001, taken, at + ": each frame once, none after the end");
                Assertions.Equal(record.Count, walkersFrames, at + ": the walkers are judged over the same frames");
            }
            var early = new TimedWindow(30, 150);
            Assertions.False(early.Take(29.99, 1) || early.Open, "the warm-up is not part of it");
            Assertions.True(early.Take(151, 2) && early.Closed && early.Seconds == 0, "a window that never ran has no length, so the walk is refused");
        }

        internal static void ATimedWindowReadsTheSceneAtItsOwnEnds()
        {
            // A leg of the walk lasts from 148 to 156 s; the window closes in the middle of it. A buff ends at 28 s, another at 152 s.
            string carried = "early,bless,late", before = null, after = null;
            int opened = 0, closed = 0;
            var time = new TimedWindow(30, 150, () => { opened++; before = carried; }, () => { closed++; after = carried; });
            for (int second = 0; second <= 156; second++)
            {
                if (second == 28) carried = "bless,late";
                if (second == 152) carried = "bless";
                time.Take(second, second);
                time.Take(second, second);
            }
            Assertions.Equal("bless,late", before, "as it was in the first measured sample");
            Assertions.Equal("bless,late", after, "as it was in the last one, not at the end of the leg");
            Assertions.Equal("1,1", opened + "," + closed, "each read once");
            Assertions.Equal("bless", carried, "it did change before the walk was over");
        }

        private static List<WalkerRecord> Walkers()
        {
            var walkers = new List<WalkerRecord>();
            for (int i = 0; i < 6; i++) walkers.Add(new WalkerRecord { Before = new[] { "b", "a" }, After = new[] { "a", "b" }, Meters = 200, Frames = 1000, FramesMoving = 950 });
            return walkers;
        }

        internal static void ALongWalkNeedsEveryFrameBuffAndStep()
        {
            string[] buffs = { "a", "b" };
            // One of the planned buffs is not in the game's library. All six are equal without it, and move, and no frame is missing.
            string[] names = { "Bless", "Heroism" };
            var found = new Dictionary<string, string> { { "Bless", "1" } };
            List<WalkerRecord> without = Walkers();
            foreach (WalkerRecord walker in without) walker.Before = walker.After = new[] { "Bless 1" };
            List<string> missing = LongWalkRules.Problems(true, 120, 120, LongWalkRules.Planned(names, found), without);
            Assertions.Equal(12, missing.Count, "every walker lacks it at both ends");
            found["Heroism"] = "2";
            foreach (WalkerRecord walker in without) walker.Before = walker.After = new[] { "Bless 1", "Heroism 2" };
            Assertions.Equal(0, LongWalkRules.Problems(true, 120, 120, LongWalkRules.Planned(names, found), without).Count, "with it the walk is valid");
            Assertions.Equal(0, LongWalkRules.Problems(true, 119.9, 120, buffs, Walkers()).Count, "a proper walk");
            // One frame missing in two minutes: neither the time nor the room for samples shows it.
            var record = new FrameRecord(100000);
            for (int frame = 0; frame < 12000; frame++) if (frame != 6000) record.Sample(frame, 10, 0, 0);
            Dictionary<string, object> summary = record.Summary();
            Assertions.True((double)summary["seconds"] > 114 && (int)summary["samplesWithoutRoom"] == 0, "the old conditions are met");
            Assertions.Equal(1, LongWalkRules.Problems((bool)summary["complete"], (double)summary["seconds"], 120, buffs, Walkers()).Count, "and it is not valid");
            Assertions.Equal(1, LongWalkRules.Problems(true, 113, 120, buffs, Walkers()).Count, "too short");
            Assertions.Equal(1, LongWalkRules.Problems(true, 120, 120, buffs, Walkers().GetRange(0, 5)).Count, "five walkers");
            foreach (Action<WalkerRecord> change in new Action<WalkerRecord>[] {
                walker => walker.Before = new[] { "a" }, walker => walker.After = new[] { "a" }, walker => walker.After = null, walker => walker.After = new[] { "a", "c" },
                walker => walker.After = new[] { "a", "b", "b" }, walker => walker.Before = new[] { "a", "b", "c" }, walker => walker.Meters = 10, walker => walker.FramesMoving = 700 })
            {
                List<WalkerRecord> walkers = Walkers();
                change(walkers[4]);
                List<string> problems = LongWalkRules.Problems(true, 120, 120, buffs, walkers);
                Assertions.Equal(1, problems.Count, "one walker differs: " + string.Join("; ", problems));
                Assertions.True(problems[0].StartsWith("walker 4 ", StringComparison.Ordinal), "and is named");
            }
            List<WalkerRecord> alike = Walkers();
            foreach (WalkerRecord walker in alike) walker.Before = walker.After = new[] { "own", "a", "b" };
            Assertions.Equal(0, LongWalkRules.Problems(true, 120, 120, buffs, alike).Count, "one more buff that all have all the time");
            foreach (WalkerRecord walker in alike) walker.Before = walker.After = new[] { "a" };
            Assertions.Equal(12, LongWalkRules.Problems(true, 120, 120, buffs, alike).Count, "all alike without a planned one");
        }
    }
}
