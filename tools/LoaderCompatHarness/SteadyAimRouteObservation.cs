namespace KmgLoaderCompatHarness
{
    internal readonly struct SteadyAimCommandState
    {
        internal readonly bool Finished;
        internal readonly bool HasExactInstance;
        internal readonly bool HasAnyArmedState;

        internal SteadyAimCommandState(bool finished, bool hasExactInstance, bool hasAnyArmedState)
        {
            Finished = finished;
            HasExactInstance = hasExactInstance;
            HasAnyArmedState = hasAnyArmedState;
        }
    }

    internal static class SteadyAimRouteObservation
    {
        internal static bool MatchesShot(bool exactEquippedWeapon, bool hasArmedState, bool consumes,
            bool exactAtStart, bool exactAtEnd, SteadyAimCommandState beforeCleanup)
        {
            bool retained = hasArmedState && !consumes;
            return beforeCleanup.Finished && exactEquippedWeapon && exactAtStart == hasArmedState &&
                exactAtEnd == retained && beforeCleanup.HasExactInstance == retained &&
                beforeCleanup.HasAnyArmedState == retained;
        }

        internal static bool MatchesBoundary(double centerFeet, double edgeFeet, int baseFeet, bool outsideCenter)
        {
            return edgeFeet >= 0d && edgeFeet <= centerFeet && centerFeet < double.PositiveInfinity &&
                (centerFeet > baseFeet) == outsideCenter && edgeFeet <= baseFeet;
        }
    }
}
