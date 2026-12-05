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

        internal static void ProgressAndOwnedKindsAreExact()
        {
            Assertions.Equal(2.0, TabletopS6Measures.ProgressToward(0, 0, 2, 0, 10, 0), "Progress along the command direction counts.");
            Assertions.Equal(0.0, TabletopS6Measures.ProgressToward(0, 0, 0, 3, 10, 0), "A sideways push makes no progress.");
            Assertions.True(TabletopS6Measures.ProgressToward(0, 0, -1, 0, 10, 0) < 0, "A backward push is negative progress.");
            Assertions.Equal(0.0, TabletopS6Measures.ProgressToward(1, 1, 5, 5, 1, 1), "A target at the start has no direction.");
            Assertions.Equal("Mesh", TabletopS6Measures.OwnedKind("KMG_SalamanderHuman_-12345_Mesh"), "The per-view id is ignored.");
            Assertions.Equal("AnimationSet", TabletopS6Measures.OwnedKind("KMG_SalamanderHuman_99_AnimationSet"), "Animation sets are grouped.");
            Assertions.Equal<string>(null, TabletopS6Measures.OwnedKind("KMG_Babau_Albedo"), "Other product names are not Salamander-owned.");
        }

        internal static void LifetimeContinuityAndNamesAreExact()
        {
            long second = System.TimeSpan.TicksPerSecond, tolerance = second / 10;
            Assertions.Equal<string>(null, TabletopS6Measures.LifetimeContinuity(1000 * second, 1000 * second + tolerance, tolerance), "Exactly the tolerance passes.");
            Assertions.True(TabletopS6Measures.LifetimeContinuity(1000 * second, 1000 * second + tolerance + 1, tolerance) != null, "One tick beyond the tolerance fails.");
            Assertions.True(TabletopS6Measures.LifetimeContinuity(1000 * second, 1030 * second, tolerance).Contains("moved by 30"), "A reset lifetime fails.");
            Assertions.True(TabletopS6Measures.LifetimeContinuity(1000 * second, 990 * second, tolerance).Contains("moved by -10"), "A shortened lifetime fails.");
            Assertions.Equal("no saved lifetime end", TabletopS6Measures.LifetimeContinuity(0, 10 * second, tolerance), "A missing saved end fails.");
            Assertions.Equal("no lifetime end after the load", TabletopS6Measures.LifetimeContinuity(10 * second, 0, tolerance), "A missing, permanent or expired loaded end fails.");
            string name = TabletopS6Measures.EncodeName("KMG_S6_Salamander", 1234567890123L);
            long ticks;
            Assertions.True(TabletopS6Measures.TryDecodeName(name, "KMG_S6_Salamander", out ticks) && ticks == 1234567890123L, "A name round-trips its ticks.");
            Assertions.False(TabletopS6Measures.TryDecodeName(name, "KMG_S6_Babau", out ticks), "Another participant's prefix does not match.");
            Assertions.False(TabletopS6Measures.TryDecodeName("KMG_S6_Salamander", "KMG_S6_Salamander", out ticks), "A name without ticks does not decode.");
            Assertions.False(TabletopS6Measures.TryDecodeName("KMG_S6_Salamander|-5", "KMG_S6_Salamander", out ticks), "Negative ticks do not decode.");
        }

        internal static void WorkloadRequiresEveryLiveSummon()
        {
            Assertions.Equal<string>(null, TabletopS6Measures.WorkloadVerdict(new double?[] { 12.0, 18.0, 24.0 }, 3, 8), "Three summons with enough lifetime pass.");
            Assertions.True(TabletopS6Measures.WorkloadVerdict(new double?[] { null, 4.0, 10.0 }, 3, 8).Contains("summon 0 has no native lifetime"), "An expired first summon fails.");
            Assertions.True(TabletopS6Measures.WorkloadVerdict(new double?[] { 9.0, 4.0, 10.0 }, 3, 8).Contains("summon 1 has only 4"), "A nearly expired summon fails.");
            Assertions.True(TabletopS6Measures.WorkloadVerdict(new double?[] { 9.0, 10.0 }, 3, 8).Contains("expected 3"), "A missing summon fails.");
        }
    }
}
