namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Counts the markers of one kind among a blueprint's components, as OfType and Count do, without an iterator or an array.
    /// Nothing is kept: a marker that is added, removed or duplicated shows in the next count.
    /// </summary>
    internal static class MarkerCount
    {
        internal static int Of<TMarker>(object[] components, out TMarker first) where TMarker : class
        {
            first = null;
            if (components == null) return 0;
            int count = 0;
            for (int index = 0; index < components.Length; index++)
            {
                var marker = components[index] as TMarker;
                if (marker == null) continue;
                if (count++ == 0) first = marker;
            }
            return count;
        }
    }
}
