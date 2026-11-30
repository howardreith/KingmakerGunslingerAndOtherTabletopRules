using System;

namespace KmgLoaderCompatHarness
{
    internal static class DeadeyeRearmObservation
    {
        private const double DeadlineToleranceSeconds = 0.2;

        internal static bool Executed(bool commandSucceeded, bool deliveryEnded)
        {
            return commandSucceeded && deliveryEnded;
        }

        internal static string Classify(int liveCount, bool retainedExactInstance, double previousDeadline, double currentDeadline)
        {
            if (liveCount < 1) return "no-live-state";
            if (liveCount > 1) return "duplicated";
            if (!retainedExactInstance) return "replaced";
            if (double.IsNaN(previousDeadline) || double.IsInfinity(previousDeadline) ||
                double.IsNaN(currentDeadline) || double.IsInfinity(currentDeadline))
                return "unmeasured-lifetime";
            double change = currentDeadline - previousDeadline;
            if (change > DeadlineToleranceSeconds) return "refreshed";
            if (change < -DeadlineToleranceSeconds) return "shortened";
            return "retained";
        }
    }
}
