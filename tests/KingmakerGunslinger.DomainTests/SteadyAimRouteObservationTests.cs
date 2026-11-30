using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SteadyAimRouteObservationTests
    {
        internal static void RejectsSubstitutionAndLateRemoval()
        {
            var absent = new SteadyAimCommandState(true, false, false);
            Assertions.True(SteadyAimRouteObservation.MatchesShot(true, true, true, true, false, absent),
                "The exact weapon consumed the originally watched instance during the roll.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(false, true, true, true, false, absent),
                "An equal-range weapon substitution cannot establish this route.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, false, true, true, absent),
                "An ineligible roll that loses the instance before command completion cannot establish retention.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, true, false, false, absent),
                "The observed roll must start with the exact watched instance.");
        }

        internal static void RequiresFinishedCommandAndItsPreCleanupSnapshot()
        {
            var rolledButPending = new SteadyAimCommandState(false, false, false);
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, true, true, false, rolledButPending),
                "An exact attributable roll cannot establish a pending command's completed state.");
            bool present = true;
            var atCompletion = new SteadyAimCommandState(true, present, present);
            present = false;
            var afterCleanup = new SteadyAimCommandState(true, present, present);
            Assertions.True(SteadyAimRouteObservation.MatchesShot(true, true, false, true, true, atCompletion),
                "Cleanup did not change the captured retained state on the completed command.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, false, true, true, afterCleanup),
                "The later cleanup state cannot replace the completion snapshot.");
            var replacement = new SteadyAimCommandState(true, false, true);
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, true, true, false, replacement),
                "Losing the original instance does not establish absence when a replacement exists.");
        }

        internal static void RejectsAnEdgeOutsideTheComparison()
        {
            Assertions.True(SteadyAimRouteObservation.MatchesBoundary(13, 9.72, 10, true),
                "The center and edge occupy opposite sides of the intended base increment.");
            Assertions.True(!SteadyAimRouteObservation.MatchesBoundary(13, 10.25, 10, true),
                "A center outside the increment alone does not establish the edge comparison.");
            Assertions.True(!SteadyAimRouteObservation.MatchesBoundary(9.75, 6.47, 10, true),
                "A shot that moved inside the center threshold does not establish the outside route.");
        }
    }
}
