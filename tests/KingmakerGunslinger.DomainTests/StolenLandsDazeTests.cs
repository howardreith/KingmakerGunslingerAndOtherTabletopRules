using System;
using System.Collections.Generic;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>When the two Daze immunities are joined. That they are, in the game, is shown by the slf-* sessions.</summary>
    internal static class StolenLandsDazeTests
    {
        private static StolenLandsDazeContract Known()
        {
            return new StolenLandsDazeContract { MarkerExists = true, MarkerIsBuff = true, TargetingRefuses = true, ProviderRuns = true,
                Effects = 1, Grants = 1, GuardedGrants = 1 };
        }

        private static string Judge(StolenLandsDazeContract contract, bool published, out string difference) { return contract.Judge(published, out difference); }

        internal static void TheKnownShapeIsJoined()
        {
            string difference;
            Assertions.Equal("shared", Judge(Known(), true, out difference), "both spells");
            Assertions.Equal(null, difference, "nothing to report");
            Assertions.Equal("lillend-only", Judge(Known(), false, out difference), "the native spell is left alone while the summons are not published");
            Assertions.Equal(null, difference, "nothing to report");
        }

        internal static void WithoutTheFixNothingHappens()
        {
            string difference;
            foreach (bool running in new[] { false, true })
                foreach (bool published in new[] { false, true })
                {
                    // Not installed, off at the start, or running with its Daze option off. A wrapped spell of another mod is no reason either.
                    foreach (int effects in new[] { 0, 1, 2 })
                    {
                        Assertions.Equal("absent", Judge(new StolenLandsDazeContract { ProviderRuns = running, Effects = effects }, published, out difference), "running " + running + ", effects " + effects);
                        Assertions.Equal(null, difference, "nothing to report");
                    }
                }
        }

        internal static void EveryOtherShapeIsLeftAloneAndNamed()
        {
            var changes = new Dictionary<string, Action<StolenLandsDazeContract>>
            {
                { "no marker, still checked", value => { value.MarkerExists = value.MarkerIsBuff = false; value.Grants = value.GuardedGrants = 0; } },
                { "marker of another type", value => { value.MarkerIsBuff = false; value.Grants = value.GuardedGrants = 0; } },
                { "marker without a grant", value => value.Grants = value.GuardedGrants = 0 },
                { "marker given twice", value => value.Grants = value.GuardedGrants = 2 },
                { "one of two grants unguarded", value => value.Grants = 2 },
                { "marker given without its check", value => value.GuardedGrants = 0 },
                { "marker not checked when targeting", value => value.TargetingRefuses = false },
                { "no effect", value => { value.Effects = 0; value.Grants = value.GuardedGrants = 0; } },
                { "second effect", value => value.Effects = 2 },
                { "a mod that is not running", value => value.ProviderRuns = false }
            };
            foreach (var change in changes)
                foreach (bool published in new[] { false, true })
                {
                    StolenLandsDazeContract contract = Known();
                    change.Value(contract);
                    string difference;
                    Assertions.Equal("unrecognized", Judge(contract, published, out difference), change.Key);
                    Assertions.True(!string.IsNullOrEmpty(difference), change.Key + " is not named");
                }
        }
    }
}
