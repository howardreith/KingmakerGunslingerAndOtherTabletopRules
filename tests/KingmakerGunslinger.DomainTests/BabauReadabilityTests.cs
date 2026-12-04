using System;
using System.IO;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class BabauReadabilityTests
    {
        internal static void TheGainIsUniformAndBounded()
        {
            float[] tint = BabauReadabilityPolicy.Tint(BabauReadabilityPolicy.Gain);
            Assertions.True(tint[0] == tint[1] && tint[1] == tint[2] && tint[3] == 1f,
                "One uniform multiplier keeps every albedo channel ratio (the palette) and full opacity.");
            Assertions.True(BabauReadabilityPolicy.Gain > 1f && BabauReadabilityPolicy.Gain <= 2.5f, "The shipped gain lifts, within bounds.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.Tint(.9f), "No darkening.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.Tint(3f), "No unbounded lift.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => BabauReadabilityPolicy.Tint(float.NaN), "Finite only.");
            Assertions.True(BabauReadabilityPolicy.Handles("babau") && !BabauReadabilityPolicy.Handles("hezrou") &&
                !BabauReadabilityPolicy.Handles("glabrezu") && !BabauReadabilityPolicy.Handles(null), "Only the Babau is adjusted.");
        }

        internal static void TheGainIsDressedOnTheOwnedCloneBeforeAdoption()
        {
            string source = File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "src", "KingmakerGunslinger", "Summoning", "ExpandedSummoningPteranodonViewPatch.cs"));
            int clone = source.IndexOf("material = new Material(donorMaterial);", StringComparison.Ordinal);
            int dress = source.IndexOf("dressing += \";\" + DressBabauReadability(material);", StringComparison.Ordinal);
            int adopt = source.IndexOf("string controller = AdoptByMaterialController(view, donor, material);", StringComparison.Ordinal);
            Assertions.True(clone > 0 && dress > clone && adopt > dress,
                "The Babau tint is set on its own cloned material before the material controller adopts that clone's defaults.");
            int method = source.IndexOf("private static string DressBabauReadability(Material material)", StringComparison.Ordinal);
            string body = source.Substring(method, source.IndexOf("private static string DressGorgonMaterial(", method, StringComparison.Ordinal) - method);
            Assertions.False(body.Contains("Shader.") || body.Contains("RenderSettings") || body.Contains("Light") ||
                body.Contains("EnableKeyword") || body.Contains("_EmissionColor") || body.Contains("SetTexture"),
                "Only the clone's _Color changes: no global shader, light, keyword, emission or texture.");
        }
    }
}
