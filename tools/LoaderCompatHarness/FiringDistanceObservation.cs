using System;

namespace KmgLoaderCompatHarness
{
    internal static class FiringDistanceObservation
    {
        internal static double EdgeMeters(double centerMeters, double shooterCorpulenceMeters, double targetCorpulenceMeters)
        {
            return Math.Max(0d, centerMeters - shooterCorpulenceMeters - targetCorpulenceMeters);
        }
    }
}
