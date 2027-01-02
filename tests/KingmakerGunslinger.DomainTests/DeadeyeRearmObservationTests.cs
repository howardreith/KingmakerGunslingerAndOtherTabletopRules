using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class DeadeyeRearmObservationTests
    {
        internal static void ClassifiesExactInstanceAndLifetime()
        {
            const long deadline = 432374000000L;
            Assertions.Equal("retained", DeadeyeRearmObservation.ClassifyState(1, true, deadline, deadline), "The exact native deadline is retained.");
            Assertions.Equal("refreshed", DeadeyeRearmObservation.ClassifyState(1, true, deadline, deadline + 1), "One forward tick is a changed deadline.");
            Assertions.Equal("shortened", DeadeyeRearmObservation.ClassifyState(1, true, deadline, deadline - 1), "One backward tick is a changed deadline.");
            Assertions.Equal("replaced", DeadeyeRearmObservation.ClassifyState(1, false, deadline, deadline), "The same deadline does not establish instance identity.");
        }

        internal static void DistinguishesStateCountAndMissingLifetime()
        {
            Assertions.Equal("no-live-state", DeadeyeRearmObservation.ClassifyState(0, false, 12L, null), "The sole state was removed.");
            Assertions.Equal("duplicated", DeadeyeRearmObservation.ClassifyState(2, true, 12L, 12L), "Two live states are independently observable.");
            Assertions.Equal("unmeasured-lifetime", DeadeyeRearmObservation.ClassifyState(1, true, null, 12L), "An unavailable original deadline cannot prove retention.");
        }

        internal static void DistinguishesDeliveryRefusalAndInconclusiveOrder()
        {
            Assertions.Equal(DeadeyeCommandOutcome.Delivered, DeadeyeRearmObservation.ClassifyCommand(true, "Success", true, true), "The successful command completed delivery.");
            Assertions.Equal(DeadeyeCommandOutcome.Refused, DeadeyeRearmObservation.ClassifyCommand(true, "Fail", false, false), "The native refusal failed without a delivery.");
            Assertions.Equal(DeadeyeCommandOutcome.Inconclusive, DeadeyeRearmObservation.ClassifyCommand(false, "None", false, false), "An interrupted command did not establish a refusal.");
            Assertions.Equal(DeadeyeCommandOutcome.Inconclusive, DeadeyeRearmObservation.ClassifyCommand(true, "Interrupt", false, false), "A terminal interrupt without a process is inconclusive.");
            Assertions.Equal(DeadeyeCommandOutcome.Inconclusive, DeadeyeRearmObservation.ClassifyCommand(true, "Success", false, false), "Terminal success without a process does not establish delivery.");
            Assertions.Equal(DeadeyeCommandOutcome.Inconclusive, DeadeyeRearmObservation.ClassifyCommand(true, "Success", true, false), "Success alone did not establish delivery.");
            Assertions.Equal(DeadeyeCommandOutcome.Inconclusive, DeadeyeRearmObservation.ClassifyCommand(true, "Fail", true, true), "A failed command with completed delivery is ambiguous.");
        }

        internal static void RequiresExplicitAttributionBeyondEffectiveIncrement()
        {
            const string deadeye = "Firearm: Touch AC with Deadeye (30 ft., range increment 2, –2).";
            Assertions.True(DeadeyeRearmObservation.AttributedTouch(43.07, 40, 0, deadeye), "The observed shot establishes Deadeye penetration.");
            Assertions.True(!DeadeyeRearmObservation.AttributedTouch(43, 40, 10, "Firearm: Touch AC (43 ft.)."),
                "Touch AC within the extended increment can come from ordinary penetration.");
            Assertions.True(!DeadeyeRearmObservation.AttributedTouch(43, 40, 10, deadeye),
                "An inside-increment shot fails the range check even when its reason claims Deadeye.");
            Assertions.True(!DeadeyeRearmObservation.AttributedTouch(43, 40, 0, null), "A distant touch result alone cannot prove ownership of the effect.");
        }

        internal static void RequiresReplacementBeforeOriginalExpiry()
        {
            const long issued = 430;
            const long expiry = 500;
            Assertions.Equal(DeadeyeReplacementTiming.ReplacedWhileArmed,
                DeadeyeRearmObservation.ClassifyReplacementTiming(issued, expiry, 460L, 460L),
                "The exact original was removed and the new state added before expiry.");
            Assertions.Equal(DeadeyeReplacementTiming.DeliveryAfterExpiry,
                DeadeyeRearmObservation.ClassifyReplacementTiming(issued, expiry, 502L, 530L),
                "An order queued while armed can complete after the old instance has expired.");
            Assertions.Equal(DeadeyeReplacementTiming.Inconclusive,
                DeadeyeRearmObservation.ClassifyReplacementTiming(issued, expiry, 440L, 480L),
                "An earlier unrelated removal cannot establish rearming when the new state is added on a later tick.");
            Assertions.Equal(DeadeyeReplacementTiming.Inconclusive,
                DeadeyeRearmObservation.ClassifyReplacementTiming(issued, expiry, expiry, expiry),
                "A transition in the expiry tick does not establish which operation won.");
            Assertions.Equal(DeadeyeReplacementTiming.Inconclusive,
                DeadeyeRearmObservation.ClassifyReplacementTiming(issued, expiry, null, 460L),
                "A new addition alone does not identify how the exact original state went away.");
        }
    }
}
