namespace KmgLoaderCompatHarness
{
    internal enum DeadeyeCommandOutcome
    {
        Inconclusive,
        Delivered,
        Refused
    }

    internal enum DeadeyeReplacementTiming
    {
        Inconclusive,
        ReplacedWhileArmed,
        DeliveryAfterExpiry
    }

    internal static class DeadeyeRearmObservation
    {
        internal static DeadeyeCommandOutcome ClassifyCommand(bool finished, string result, bool hasDelivery, bool deliveryEnded)
        {
            if (!finished) return DeadeyeCommandOutcome.Inconclusive;
            if (result == "Success" && hasDelivery && deliveryEnded) return DeadeyeCommandOutcome.Delivered;
            if (result == "Fail" && !hasDelivery && !deliveryEnded) return DeadeyeCommandOutcome.Refused;
            return DeadeyeCommandOutcome.Inconclusive;
        }

        internal static string ClassifyState(int liveCount, bool retainedExactInstance, long? previousDeadline, long? currentDeadline)
        {
            if (liveCount < 1) return "no-live-state";
            if (liveCount > 1) return "duplicated";
            if (!retainedExactInstance) return "replaced";
            if (!previousDeadline.HasValue || !currentDeadline.HasValue) return "unmeasured-lifetime";
            if (currentDeadline.Value > previousDeadline.Value) return "refreshed";
            if (currentDeadline.Value < previousDeadline.Value) return "shortened";
            return "retained";
        }

        internal static bool AttributedTouch(double distanceFeet, int baseFeet, int bonusFeet, string reason)
        {
            return distanceFeet > (double)baseFeet + bonusFeet && reason != null &&
                reason.StartsWith("Firearm: Touch AC with Deadeye", System.StringComparison.Ordinal);
        }

        internal static DeadeyeReplacementTiming ClassifyReplacementTiming(long orderedAt, long originalDeadline,
            long? exactRemovalAt, long? newAdditionAt)
        {
            if (!exactRemovalAt.HasValue || !newAdditionAt.HasValue || orderedAt >= originalDeadline ||
                exactRemovalAt.Value < orderedAt || newAdditionAt.Value < exactRemovalAt.Value)
                return DeadeyeReplacementTiming.Inconclusive;
            if (newAdditionAt.Value > originalDeadline) return DeadeyeReplacementTiming.DeliveryAfterExpiry;
            if (newAdditionAt.Value == originalDeadline || exactRemovalAt.Value != newAdditionAt.Value)
                return DeadeyeReplacementTiming.Inconclusive;
            return DeadeyeReplacementTiming.ReplacedWhileArmed;
        }
    }
}
