namespace KmgLoaderCompatHarness
{
    internal static class SteadyAimRouteObservation
    {
        internal static bool MatchesShot(bool exactEquippedWeapon, bool hasArmedState, bool consumes,
            bool exactAtStart, bool exactAtEnd, bool exactAtCompletion)
        {
            bool retained = hasArmedState && !consumes;
            return exactEquippedWeapon && exactAtStart == hasArmedState &&
                exactAtEnd == retained && exactAtCompletion == retained;
        }

        internal static bool MatchesBoundary(double centerFeet, double edgeFeet, int baseFeet, bool outsideCenter)
        {
            return edgeFeet >= 0d && edgeFeet <= centerFeet && centerFeet < double.PositiveInfinity &&
                (centerFeet > baseFeet) == outsideCenter && edgeFeet <= baseFeet;
        }
    }
}
