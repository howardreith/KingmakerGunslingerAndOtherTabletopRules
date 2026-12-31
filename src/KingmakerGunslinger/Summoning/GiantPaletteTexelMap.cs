using System;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// The byte result of <see cref="GiantSummonPalettePolicy.Transform"/> for one giant. It depends on the three colour bytes and
    /// nothing else, and a painted body repeats its colours, so recent results are kept while one texture is recoloured. An entry
    /// is used only when its full colour matches.
    /// </summary>
    internal sealed class GiantPaletteTexelMap
    {
        private const int Bits = 14;
        private readonly string _key;
        private readonly int[] _sources = new int[1 << Bits];
        private readonly int[] _results = new int[1 << Bits];

        internal GiantPaletteTexelMap(string key) { _key = key; }

        internal int Transforms { get; private set; }

        /// <summary>The recoloured texel as 0xRRGGBB.</summary>
        internal int Map(byte red, byte green, byte blue)
        {
            int source = (red << 16) | (green << 8) | blue;
            int slot = (int)(unchecked((uint)source * 2654435761u) >> (32 - Bits));
            // Sources are kept one higher, so an unused slot (0) never matches black.
            if (_sources[slot] == source + 1) return _results[slot];
            GiantPalettePixel pixel = GiantSummonPalettePolicy.Transform(_key,
                new GiantPalettePixel(red / 255f, green / 255f, blue / 255f, 1f));
            int result = (Byte(pixel.Red) << 16) | (Byte(pixel.Green) << 8) | Byte(pixel.Blue);
            Transforms++;
            _sources[slot] = source + 1;
            _results[slot] = result;
            return result;
        }

        // The same rounding as Mathf.RoundToInt, which takes the product as a float: without the cast a runtime may round a more
        // exact one, and a channel close to a half would differ by one step.
        private static int Byte(float channel)
        { return Math.Max(0, Math.Min(255, (int)Math.Round((double)(float)(channel * 255f)))); }
    }
}
