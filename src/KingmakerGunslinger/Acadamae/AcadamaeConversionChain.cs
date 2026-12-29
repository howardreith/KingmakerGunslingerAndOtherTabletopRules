using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Acadamae
{
    internal enum AcadamaeChainState { Complete, Cyclic, Overlong }

    /// <summary>
    /// Collects an ability's conversion chain once, for the rule and its diagnostics alike. Links are compared by reference:
    /// the engine's own equality and hash of an ability follow the same chain, so on a cycle they would never return.
    /// </summary>
    internal static class AcadamaeConversionChain
    {
        internal const int MaximumLinks = 32;

        internal static AcadamaeChainState Collect<T>(T first, Func<T, T> next, List<T> links) where T : class
        {
            for (T current = first; !ReferenceEquals(current, null); current = next(current))
            {
                for (int index = 0; index < links.Count; index++)
                    if (ReferenceEquals(links[index], current)) return AcadamaeChainState.Cyclic;
                if (links.Count == MaximumLinks) return AcadamaeChainState.Overlong;
                links.Add(current);
            }
            return AcadamaeChainState.Complete;
        }
    }
}
