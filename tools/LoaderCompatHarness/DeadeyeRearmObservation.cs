namespace KmgLoaderCompatHarness
{
    internal enum DeadeyeCommandOutcome
    {
        Inconclusive,
        Delivered,
        Refused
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
            return distanceFeet > (double)baseFeet + bonusFeet && reason == "Firearm: Touch AC (Deadeye).";
        }
    }
}
