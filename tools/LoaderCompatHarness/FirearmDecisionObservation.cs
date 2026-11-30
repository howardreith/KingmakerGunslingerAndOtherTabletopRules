using System.Collections.Generic;
using System.Linq;

namespace KmgLoaderCompatHarness
{
    internal static class FirearmDecisionObservation
    {
        internal static string ResolvedBand(double centerFeet, int baseFeet, int extensionFeet)
        {
            if (double.IsNaN(centerFeet) || double.IsInfinity(centerFeet) || centerFeet < 0d)
                return "unmeasured";
            if (centerFeet <= baseFeet) return "base";
            return centerFeet <= (double)baseFeet + extensionFeet ? "extended" : "beyond-extended";
        }

        internal static bool HasFlightExhibit(IEnumerable<int> observedFrames, IEnumerable<int> captureRequests, bool viewMoved)
        {
            var needed = new[] { 0, 1, 2, 3 };
            return viewMoved && needed.All(observedFrames.Contains) && needed.All(captureRequests.Contains);
        }
    }
}
