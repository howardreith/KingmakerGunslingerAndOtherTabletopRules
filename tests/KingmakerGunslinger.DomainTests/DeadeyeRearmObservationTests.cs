using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class DeadeyeRearmObservationTests
    {
        internal static void ClassifiesExactInstanceAndLifetime()
        {
            Assertions.Equal("retained", DeadeyeRearmObservation.Classify(1, true, 12d, 12.03d), "The same deadline is retained within observer precision.");
            Assertions.Equal("refreshed", DeadeyeRearmObservation.Classify(1, true, 12d, 13d), "The same instance acquired a later deadline.");
            Assertions.Equal("shortened", DeadeyeRearmObservation.Classify(1, true, 12d, 11d), "The same instance acquired an earlier deadline.");
            Assertions.Equal("replaced", DeadeyeRearmObservation.Classify(1, false, 12d, 12d), "The same deadline does not establish instance identity.");
        }

        internal static void DistinguishesStateCountAndMissingLifetime()
        {
            Assertions.Equal("no-live-state", DeadeyeRearmObservation.Classify(0, false, 12d, double.NaN), "The sole state was removed.");
            Assertions.Equal("duplicated", DeadeyeRearmObservation.Classify(2, true, 12d, 12d), "Two live states are independently observable.");
            Assertions.Equal("unmeasured-lifetime", DeadeyeRearmObservation.Classify(1, true, double.NaN, 12d), "An unavailable original deadline cannot prove retention.");
        }

        internal static void RequiresSuccessfulDelivery()
        {
            Assertions.True(DeadeyeRearmObservation.Executed(true, true), "The successful command completed delivery.");
            Assertions.True(!DeadeyeRearmObservation.Executed(false, false), "The native refusal can mark IsActed yet fail without delivery.");
            Assertions.True(!DeadeyeRearmObservation.Executed(true, false), "A result without completed delivery is insufficient.");
        }
    }
}
