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
                WillSave = true, Effects = 1, Grants = 1, GuardedGrants = 1, CompleteGrants = 1, Conditions = 1, CompleteConditions = 1 };
        }

        private static string Judge(StolenLandsDazeContract contract, bool published, out string difference) { return contract.Judge(published, out difference); }

        private static KeyValuePair<string, Action<StolenLandsDazeContract>> Named(string reason, Action<StolenLandsDazeContract> change)
        {
            return new KeyValuePair<string, Action<StolenLandsDazeContract>>(reason, change);
        }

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
            // Without the other mod, a buff that some third mod adds is no business of this check.
            Assertions.Equal("absent", Judge(new StolenLandsDazeContract { Effects = 1, OtherBuffs = 1 }, true, out difference), "a third mod's buff");
            Assertions.Equal(null, difference, "nothing to report");
        }

        internal static void EveryOtherShapeIsLeftAloneAndNamed()
        {
            var changes = new Dictionary<string, KeyValuePair<string, Action<StolenLandsDazeContract>>>
            {
                { "no marker, still checked", Named("not a registered buff", value => { value.MarkerExists = value.MarkerIsBuff = false; value.Grants = value.GuardedGrants = 0; }) },
                { "marker of another type", Named("not a registered buff", value => value.MarkerIsBuff = false) },
                { "another marker", Named("not the known immunity", value => { value.MarkerExists = value.MarkerIsBuff = value.TargetingRefuses = false; value.Grants = value.GuardedGrants = 0; value.OtherBuffs = 1; }) },
                { "marker without a grant", Named("given once", value => value.Grants = value.GuardedGrants = 0) },
                { "marker given twice", Named("given once", value => value.Grants = value.GuardedGrants = 2) },
                { "one of two grants unguarded", Named("given once", value => value.Grants = 2) },
                { "marker given without its check", Named("given once", value => value.GuardedGrants = 0) },
                { "marker on another branch, target or time", Named("failed Will save for one minute", value => value.CompleteGrants = 0) },
                { "another saving throw", Named("failed Will save for one minute", value => value.WillSave = false) },
                { "no condition of its own", Named("together with its immunity", value => value.Conditions = value.CompleteConditions = 0) },
                { "its own condition outside the check", Named("together with its immunity", value => value.CompleteConditions = 0) },
                { "its own condition under other conditions", Named("together with its immunity", value => value.SameConditions = false) },
                { "marker not checked when targeting", Named("when targeting", value => value.TargetingRefuses = false) },
                { "no effect", Named("one effect", value => { value.Effects = 0; value.Grants = value.GuardedGrants = 0; }) },
                { "second effect", Named("one effect", value => value.Effects = 2) },
                { "a mod that is not running", Named("not running", value => value.ProviderRuns = false) }
            };
            foreach (var change in changes)
                foreach (bool published in new[] { false, true })
                {
                    StolenLandsDazeContract contract = Known();
                    change.Value.Value(contract);
                    string difference;
                    Assertions.Equal("unrecognized", Judge(contract, published, out difference), change.Key);
                    Assertions.True(difference != null && difference.Contains(change.Value.Key), change.Key + " is reported as: " + difference);
                }
        }
    }
}
