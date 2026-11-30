namespace KmgLoaderCompatHarness
{
    internal static class SuggestionFxAttribution
    {
        internal static bool Matches(object expectedView, object actualView,
            object expectedPrefab, object actualPrefab)
        {
            return expectedView != null && ReferenceEquals(expectedView, actualView) &&
                ReferenceEquals(expectedPrefab, actualPrefab);
        }
    }
}
