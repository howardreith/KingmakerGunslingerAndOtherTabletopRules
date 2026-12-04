using System;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Babau dim-scene readability (Tabletop follow-up Sprint 5, VIS-10).
    ///
    /// <para>The Babau's painted body (sRGB about 0.255, 0.17, 0.16 under a
    /// 0.78-1.0 pattern, luma near 0.19) is the darkest reflectance on its
    /// lizardfolk donor; the Hezrou painted by the same generator reads about
    /// 0.38. In the dim mansion it lost its silhouette and features. The
    /// creature's own cloned material multiplies its albedo by one uniform
    /// gain through <c>_Color</c>, so every channel keeps its ratio: the
    /// palette and painted pattern are unchanged and only the reflectance
    /// rises. No shared shader, global light, emission, albedo file or other
    /// creature changes.</para>
    /// </summary>
    internal static class BabauReadabilityPolicy
    {
        internal const float Gain = 1.6f;

        internal static bool Handles(string visualKey)
        {
            return visualKey == InfernalVisualPolicy36.Babau;
        }

        /// <summary>The uniform albedo multiplier as an RGBA tint (alpha 1).</summary>
        internal static float[] Tint(float gain)
        {
            if (float.IsNaN(gain) || float.IsInfinity(gain) || gain < 1f || gain > 2.5f)
                throw new ArgumentOutOfRangeException("gain", "The Babau albedo gain must lie in [1, 2.5].");
            return new[] { gain, gain, gain, 1f };
        }
    }
}
