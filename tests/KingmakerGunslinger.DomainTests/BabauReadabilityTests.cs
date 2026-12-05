using System;
using System.IO;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class BabauReadabilityTests
    {
        internal static void TheGainIsUniformAndBounded()
        {
            Assertions.True(BabauReadabilityPolicy.Gain > 1f && BabauReadabilityPolicy.Gain <= BabauReadabilityPolicy.MaximumGain,
                "The shipped gain lifts, within bounds.");
            // The painted Babau albedo's brightest channel is 109 of 255 (measured on the shipped PNG).
            Assertions.True(109 * BabauReadabilityPolicy.Gain <= 255f, "At the shipped gain no Babau texel clips.");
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

        internal static void TheGainLivesInTheBabausOwnAlbedo()
        {
            string root = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger");
            string loader = File.ReadAllText(Path.Combine(root, "Assets", "PteranodonAssetRuntime.Infernal36.cs")).Replace("\r\n", "\n");
            int load = loader.IndexOf("albedo = LoadAlbedo(Path.GetDirectoryName(path), requirement,", StringComparison.Ordinal);
            int gain = loader.IndexOf("if (BabauReadabilityPolicy.Handles(key))\n                    ApplyBabauReadability(albedo);", StringComparison.Ordinal);
            int publish = loader.IndexOf("visual.Albedo = albedo;", StringComparison.Ordinal);
            Assertions.True(load > 0 && gain > load && publish > gain,
                "The Babau's own decoded albedo takes the gain once, after its verified load and before it is published to any material.");
            int method = loader.IndexOf("private static void ApplyBabauReadability(Texture2D albedo)", StringComparison.Ordinal);
            string body = loader.Substring(method, loader.IndexOf("private static void ConfigureInfernalVisual36s(", method, StringComparison.Ordinal) - method);
            Assertions.True(body.Contains("BabauReadabilityPolicy.ScaleRgba32(rgba, BabauReadabilityPolicy.Gain)") && body.Contains("albedo.Apply(true, false)"),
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
