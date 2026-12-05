using System;
using System.IO;
using System.IO.Compression;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class BabauReadabilityTests
    {
        internal static void TheGainIsUniformAndBounded()
        {
            Assertions.True(BabauReadabilityPolicy.Gain > 1f && BabauReadabilityPolicy.Gain <= BabauReadabilityPolicy.MaximumGain,
                "The shipped gain lifts, within bounds.");
            var texels = new byte[] { 109, 72, 68, 255, 40, 20, 10, 128, 0, 0, 0, 0, 200, 100, 50, 255 };
            int clipped = BabauReadabilityPolicy.ScaleRgba32(texels, 1.6f);
            Assertions.True(texels[0] == 174 && texels[1] == 115 && texels[2] == 109 && texels[3] == 255,
                "Every colour channel takes the same gain, rounded; alpha is untouched.");
            Assertions.True(texels[4] == 64 && texels[5] == 32 && texels[6] == 16 && texels[7] == 128,
                "Channel ratios (the palette) are kept up to rounding, and partial alpha is untouched.");
            Assertions.True(texels[8] == 0 && texels[9] == 0 && texels[10] == 0, "Black stays black (no added emission or offset).");
            Assertions.True(texels[12] == 255 && texels[13] == 160 && texels[14] == 80 && clipped == 1,
                "A channel past full scale clamps and is counted, so a clipping texture is visible to its caller.");
            var identity = new byte[] { 109, 72, 68, 255 };
            Assertions.True(BabauReadabilityPolicy.ScaleRgba32(identity, 1f) == 0 && identity[0] == 109 && identity[1] == 72 && identity[2] == 68,
                "Gain 1 is the native albedo.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.ScaleChannel(10, .9f), "No darkening.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.ScaleChannel(10, 3f), "No unbounded lift.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.ScaleChannel(10, float.NaN), "Finite only.");
            Assertions.Throws<ArgumentException>(() => BabauReadabilityPolicy.ScaleRgba32(new byte[3], 1.6f), "Whole RGBA32 texels only.");
            Assertions.True(BabauReadabilityPolicy.Handles("babau") && !BabauReadabilityPolicy.Handles("hezrou") &&
                !BabauReadabilityPolicy.Handles("glabrezu") && !BabauReadabilityPolicy.Handles(null), "Only the Babau is adjusted.");
        }

        internal static void TheShippedAlbedoDoesNotClipAtTheShippedGain()
        {
            // Decode the shipped PNG itself, so a repaint that would clip fails here.
            byte[] rgba = DecodeRgba(Path.Combine(Environment.CurrentDirectory, "assets", "sprint36-demons", "babau-albedo.png"));
            int brightest = 0;
            for (int i = 0; i < rgba.Length; i += 4)
                brightest = Math.Max(brightest, Math.Max(rgba[i], Math.Max(rgba[i + 1], rgba[i + 2])));
            int clipped = BabauReadabilityPolicy.ScaleRgba32(rgba, BabauReadabilityPolicy.Gain);
            Assertions.True(clipped == 0 && brightest * (double)BabauReadabilityPolicy.Gain < 255.5,
                "No texel of the shipped Babau albedo clips at the shipped gain (brightest channel " + brightest + ", " + clipped + " clipped).");
            var edge = new byte[] { 146, 0, 0, 255 };
            Assertions.True(BabauReadabilityPolicy.ScaleRgba32(edge, 1.75f) == 1 && edge[0] == 255,
                "A channel landing exactly on 255.5 rounds to 256, clamps, and is counted as clipped.");
        }

        private static int Count(string text, string token)
        {
            int count = 0;
            for (int at = text.IndexOf(token, StringComparison.Ordinal); at >= 0; at = text.IndexOf(token, at + token.Length, StringComparison.Ordinal)) count++;
            return count;
        }

        // Minimal PNG reader for the test: 8-bit RGB or RGBA, non-interlaced,
        // zlib IDAT (2-byte header, deflate body), the five scanline filters.
        private static byte[] DecodeRgba(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            int position = 8, width = 0, height = 0, channels = 0;
            var idat = new MemoryStream();
            while (position < data.Length)
            {
                int length = (data[position] << 24) | (data[position + 1] << 16) | (data[position + 2] << 8) | data[position + 3];
                string kind = System.Text.Encoding.ASCII.GetString(data, position + 4, 4);
                if (kind == "IHDR")
                {
                    width = (data[position + 8] << 24) | (data[position + 9] << 16) | (data[position + 10] << 8) | data[position + 11];
                    height = (data[position + 12] << 24) | (data[position + 13] << 16) | (data[position + 14] << 8) | data[position + 15];
                    if (data[position + 16] != 8 || (data[position + 17] != 2 && data[position + 17] != 6) || data[position + 20] != 0)
                        throw new InvalidDataException("8-bit non-interlaced RGB/RGBA PNG expected.");
                    channels = data[position + 17] == 2 ? 3 : 4;
                }
                else if (kind == "IDAT") idat.Write(data, position + 8, length);
                position += 12 + length;
            }
            byte[] compressed = idat.ToArray();
            var raw = new MemoryStream();
            using (var inflate = new DeflateStream(new MemoryStream(compressed, 2, compressed.Length - 2), CompressionMode.Decompress))
                inflate.CopyTo(raw);
            byte[] scan = raw.ToArray();
            int stride = width * channels;
            var image = new byte[height * stride];
            for (int y = 0; y < height; y++)
            {
                int filter = scan[y * (stride + 1)];
                for (int x = 0; x < stride; x++)
                {
                    int value = scan[y * (stride + 1) + 1 + x];
                    int a = x >= channels ? image[y * stride + x - channels] : 0;
                    int b = y > 0 ? image[(y - 1) * stride + x] : 0;
                    int c = x >= channels && y > 0 ? image[(y - 1) * stride + x - channels] : 0;
                    if (filter == 1) value += a;
                    else if (filter == 2) value += b;
                    else if (filter == 3) value += (a + b) / 2;
                    else if (filter == 4)
                    {
                        int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
                        value += pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
                    }
                    image[y * stride + x] = (byte)value;
                }
            }
            var rgba = new byte[width * height * 4];
            for (int i = 0; i < width * height; i++)
            {
                rgba[i * 4] = image[i * channels]; rgba[i * 4 + 1] = image[i * channels + 1]; rgba[i * 4 + 2] = image[i * channels + 2];
                rgba[i * 4 + 3] = channels == 4 ? image[i * channels + 3] : (byte)255;
            }
            return rgba;
        }

        internal static void TheGainLivesInTheBabausOwnAlbedo()
        {
            string root = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger");
            string loader = File.ReadAllText(Path.Combine(root, "Assets", "PteranodonAssetRuntime.Infernal36.cs")).Replace("\r\n", "\n");
            int load = loader.IndexOf("albedo = LoadAlbedo(Path.GetDirectoryName(path), requirement,", StringComparison.Ordinal);
            int gain = loader.IndexOf("if (BabauReadabilityPolicy.Handles(key))\n                    ApplyBabauReadability(albedo);", StringComparison.Ordinal);
            int publish = loader.IndexOf("visual.Albedo = albedo;", StringComparison.Ordinal);
            Assertions.True(load > 0 && gain > load && publish > gain,
                "The Babau's own decoded albedo takes the gain once, after its verified load and before it is published to any material.");
            Assertions.True(Count(loader, "ApplyBabauReadability(") == 2 && Count(loader, "BabauReadabilityPolicy.Gain") == 1,
                "The loader source has one call site and one definition of ApplyBabauReadability and one use of the shipped gain. (A source check only: that the live texture took the gain exactly once is proven natively, texel for texel, by the Babau phase's sourceProof.)");
            int method = loader.IndexOf("private static void ApplyBabauReadability(Texture2D albedo)", StringComparison.Ordinal);
            string body = loader.Substring(method, loader.IndexOf("private static void ConfigureInfernalVisual36s(", method, StringComparison.Ordinal) - method);
            Assertions.True(body.Contains("BabauReadabilityPolicy.ScaleRgba32(rgba, BabauReadabilityPolicy.Gain)") && body.Contains("albedo.SetPixels32(") &&
                body.Contains("albedo.Apply(true, false)"),
                "The texels are scaled by the policy and the mip chain is rebuilt from them.");
            Assertions.False(body.Contains("Shader.") || body.Contains("RenderSettings") || body.Contains("Light") || body.Contains("Material") ||
                body.Contains("EnableKeyword") || body.Contains("_EmissionColor"),
                "Only the Babau's texels change: no material property, global shader, light, keyword or emission.");
            string view = File.ReadAllText(Path.Combine(root, "Summoning", "ExpandedSummoningPteranodonViewPatch.cs"));
            Assertions.False(view.Contains("BabauReadability"),
                "The shared view dressing is untouched: the donor shader has no _Color and the game drives _TintColor.");
        }
    }
}
