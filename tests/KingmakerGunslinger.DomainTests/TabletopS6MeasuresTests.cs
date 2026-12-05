using System.Collections.Generic;
using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    // Tabletop follow-up Sprint 6 (VER-03): the game-free rules the Sprint 6 harness probes apply.
    internal static class TabletopS6MeasuresTests
    {
        internal static void SummaryUsesNearestRankPercentiles()
        {
            var values = new List<double>();
            for (int i = 1; i <= 100; i++) values.Add(i);
            values.Add(double.NaN);
            values.Add(double.PositiveInfinity);
            TabletopS6Measures.Summary s = TabletopS6Measures.Summarize(values);
            Assertions.Equal(100, s.Count, "Non-finite samples are excluded.");
            Assertions.Equal(50.0, s.Median, "The median is the 50th nearest-rank value.");
            Assertions.Equal(95.0, s.P95, "P95 is the 95th of 100.");
            Assertions.Equal(99.0, s.P99, "P99 is the 99th of 100.");
            Assertions.Equal(100.0, s.Max, "Max is the largest finite sample.");
            Assertions.Equal(50.5, s.Mean, "Mean of 1..100.");
            Assertions.Equal(3.0, TabletopS6Measures.Rank(new[] { 1.0, 2.0, 3.0 }, 0.95), "A small sample's P95 is its largest value.");
            Assertions.Equal(0, TabletopS6Measures.Summarize(null).Count, "An absent sample summarizes as empty.");
        }

        internal static void ExpiryVerdictBoundsTheNativeWindow()
        {
            Assertions.Equal<string>(null, TabletopS6Measures.ExpiryVerdict(30, 30.4, 1, 15), "A removal at the lifetime end fits.");
            Assertions.Equal<string>(null, TabletopS6Measures.ExpiryVerdict(30, 29.0, 1, 15), "One second early is the bound.");
            Assertions.True(TabletopS6Measures.ExpiryVerdict(30, 28.9, 1, 15).Contains("before"), "Earlier than the bound fails.");
            Assertions.True(TabletopS6Measures.ExpiryVerdict(30, 45.1, 1, 15).Contains("after"), "Later than the bound fails.");
            Assertions.Equal("the summon was not removed", TabletopS6Measures.ExpiryVerdict(30, -1, 1, 15), "No removal fails.");
            Assertions.Equal("no native lifetime end was read", TabletopS6Measures.ExpiryVerdict(-1, 10, 1, 15), "No lifetime fails.");
        }

        internal static void FirstMotionAndResidueAreExact()
        {
            Assertions.Equal<int?>(2, TabletopS6Measures.FirstMotionFrame(new[] { 0.0, 0.05, 0.051, 0.2 }, 0.05), "Motion is strictly beyond the threshold.");
            Assertions.Equal<int?>(null, TabletopS6Measures.FirstMotionFrame(new[] { 0.0, 0.01 }, 0.05), "No motion is null.");
            var before = new Dictionary<string, int> { ["Mesh:Mesh"] = 1 };
            var after = new Dictionary<string, int> { ["Mesh:Mesh"] = 1, ["Material:Material"] = 2 };
            Dictionary<string, int> residue = TabletopS6Measures.Residue(before, after);
            Assertions.Equal(1, residue.Count, "Only growth is residue.");
            Assertions.Equal(2, residue["Material:Material"], "A kind absent before counts from zero.");
            Assertions.Equal("Mesh", TabletopS6Measures.OwnedKind("KMG_SalamanderHuman_-12345_Mesh"), "The per-view id is ignored.");
            Assertions.Equal("AnimationSet", TabletopS6Measures.OwnedKind("KMG_SalamanderHuman_99_AnimationSet"), "Animation sets are grouped.");
            Assertions.Equal<string>(null, TabletopS6Measures.OwnedKind("KMG_Babau_Albedo"), "Other product names are not Salamander-owned.");
        }
    }
}
