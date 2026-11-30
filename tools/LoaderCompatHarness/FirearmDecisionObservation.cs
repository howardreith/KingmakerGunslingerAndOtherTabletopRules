using System.Collections.Generic;
using System.Linq;

namespace KmgLoaderCompatHarness
{
    internal static class FirearmDecisionObservation
    {
        internal static string ResolvedBand(double centerMeters, int baseFeet, int extensionFeet, double toleranceMeters)
        {
            const double metersPerFoot = 0.3048;
            if (double.IsNaN(centerMeters) || double.IsInfinity(centerMeters) || centerMeters < 0d ||
                double.IsNaN(toleranceMeters) || double.IsInfinity(toleranceMeters) || toleranceMeters < 0d)
                return "unmeasured";
            double measured = System.Math.Max(0d, centerMeters - toleranceMeters);
            if (measured <= baseFeet * metersPerFoot) return "base";
            return measured <= (baseFeet + extensionFeet) * metersPerFoot ? "extended" : "beyond-extended";
        }

        internal static bool HasFlightExhibit(IEnumerable<int> observedFrames, IEnumerable<int> captureRequests, IEnumerable<int> displacedFrames)
        {
            var needed = new[] { 0, 1, 2, 3 };
            return needed.All(observedFrames.Contains) && needed.All(captureRequests.Contains) &&
                displacedFrames.Any(frame => observedFrames.Contains(frame) && captureRequests.Contains(frame));
        }
    }
}
