using System;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Babau dim-scene readability (Tabletop follow-up Sprint 5, VIS-10).
    ///
    /// <para>The Babau's painted albedo is narrow and low: no channel of any
    /// texel exceeds 109 of 255 (the Hezrou painted by the same generator
    /// reaches 159), so in the dim mansion its silhouette and features sank
    /// into the background. Its own decoded albedo, which only the Babau
    /// uses, is multiplied once by one uniform gain when it is loaded: every
    /// channel of every texel keeps its ratio, so the palette and painted
    /// pattern are unchanged and only the reflectance rises. At the shipped
    /// gain no texel clips. No material property, shared shader, global
    /// light, emission or other creature changes; the game's own hit tint and
    /// dissolves keep driving the material exactly as before.</para>
    ///
    /// <para>The donor shader (PF/StandardDynamic) has no <c>_Color</c>, and its
    /// <c>_TintColor</c> is driven by the game's material effects, so the gain
    /// lives in the texels rather than in a material property.</para>
    /// </summary>
    internal static class BabauReadabilityPolicy
    {
        internal const float Gain = 1.6f;
        internal const float MinimumGain = 1f;
        internal const float MaximumGain = 2.5f;

        internal static bool Handles(string visualKey)
        {
            return visualKey == InfernalVisualPolicy36.Babau;
        }

        /// <summary>One 8-bit colour channel times the gain, rounded and clamped.</summary>
        internal static byte ScaleChannel(byte value, float gain)
        {
            Validate(gain);
            double scaled = Math.Round(value * (double)gain, MidpointRounding.AwayFromZero);
            return scaled >= 255 ? (byte)255 : (byte)scaled;
        }

        /// <summary>
        /// Scales the colour channels of tightly packed RGBA32 texels in place;
        /// alpha is untouched. Returns how many texels had a channel clamped.
        /// </summary>
        internal static int ScaleRgba32(byte[] rgba, float gain)
        {
            if (rgba == null || rgba.Length % 4 != 0) throw new ArgumentException("RGBA32 texels required.", "rgba");
            Validate(gain);
            int clipped = 0;
            for (int i = 0; i < rgba.Length; i += 4)
            {
                bool clip = false;
                for (int c = 0; c < 3; c++)
                {
                    // Math.Round(255.5) is 256 (away from zero): 255.5 already clamps.
                    if (rgba[i + c] * (double)gain >= 255.5) clip = true;
                    rgba[i + c] = ScaleChannel(rgba[i + c], gain);
                }
                if (clip) clipped++;
            }
            return clipped;
        }

        private static void Validate(float gain)
        {
            if (float.IsNaN(gain) || float.IsInfinity(gain) || gain < MinimumGain || gain > MaximumGain)
                throw new ArgumentOutOfRangeException("gain", "The Babau albedo gain must lie in [1, 2.5].");
        }
    }
}
