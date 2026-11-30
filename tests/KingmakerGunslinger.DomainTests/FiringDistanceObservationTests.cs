using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FiringDistanceObservationTests
    {
        internal static void DistinguishesCenterAndEdge()
        {
            const double thresholdMeters = 10d;
            const double centerMeters = 10.75d;
            double edgeMeters = FiringDistanceObservation.EdgeMeters(centerMeters, 0.5d, 0.75d);
            Assertions.Equal(9.5d, edgeMeters, "Each actor's radius reduces the edge-to-edge distance.");
            Assertions.True(centerMeters > thresholdMeters && edgeMeters < thresholdMeters,
                "The same observed positions can lie on opposite sides of a threshold.");
            Assertions.Equal(0d, FiringDistanceObservation.EdgeMeters(0.25d, 0.5d, 0.75d),
                "Overlapping bodies have zero edge-to-edge separation.");
        }
    }
}
