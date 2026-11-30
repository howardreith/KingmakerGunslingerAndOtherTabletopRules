using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SteadyAimRouteObservationTests
    {
        internal static void RejectsSubstitutionAndLateRemoval()
        {
            Assertions.True(SteadyAimRouteObservation.MatchesShot(true, true, true, true, false, false),
                "The exact weapon consumed the originally watched instance during the roll.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(false, true, true, true, false, false),
                "An equal-range weapon substitution cannot establish this route.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, false, true, true, false),
                "An ineligible roll that loses the instance before command completion cannot establish retention.");
            Assertions.True(!SteadyAimRouteObservation.MatchesShot(true, true, true, false, false, false),
                "The observed roll must start with the exact watched instance.");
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
