using System;
using System.Collections.Generic;
using KmgLoaderCompatHarness;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The harness's last check before a save is loaded.</summary>
    internal static class ExpectedIdentityTests
    {
        private static JObject Expected(string product, string provider)
        {
            return new JObject { ["unityModManager"] = "u", ["harmony2"] = "h2", ["harmony12"] = "h12", ["mods"] = new JObject { ["KingmakerGunslinger"] = product, ["StolenLandsFixes"] = provider } };
        }

        private static JObject Mod(string id, string sha256)
        {
            var mod = new JObject { ["id"] = id, ["active"] = sha256 != null, ["loaded"] = sha256 != null };
            if (sha256 != null) mod["assembly"] = new JObject { ["sha256"] = sha256 };
            return mod;
        }

        private static JObject Loaded(params JObject[] mods)
        {
            return new JObject { ["unityModManager"] = new JObject { ["sha256"] = "u" }, ["harmony12"] = new JObject { ["sha256"] = "h12" },
                ["harmony2"] = new JArray(new JObject { ["sha256"] = "h2" }), ["modEntries"] = new JArray(mods) };
        }

        internal static void TheStagedFilesAreAccepted()
        {
            Assertions.Equal(null, ExpectedIdentity.Difference(null, Loaded()), "nothing expected");
            Assertions.Equal(null, ExpectedIdentity.Difference(Expected("p", "s"), Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", "s"))), "both active");
            Assertions.Equal(null, ExpectedIdentity.Difference(Expected("off", "s"), Loaded(Mod("KingmakerGunslinger", null), Mod("StolenLandsFixes", "s"))), "without this mod");
            Assertions.Equal(null, ExpectedIdentity.Difference(Expected("p", "off"), Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", null))), "provider switched off");
            Assertions.Equal(null, ExpectedIdentity.Difference(Expected("p", "absent"), Loaded(Mod("KingmakerGunslinger", "p"))), "provider absent");
        }

        internal static void EveryDifferenceStopsBeforeTheSave()
        {
            var cases = new Dictionary<string, KeyValuePair<JObject, JObject>>
            {
                { "KingmakerGunslinger is not switched off", new KeyValuePair<JObject, JObject>(Expected("off", "s"), Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", "s"))) },
                { "KingmakerGunslinger is not the staged file, active", new KeyValuePair<JObject, JObject>(Expected("p", "s"), Loaded(Mod("KingmakerGunslinger", null), Mod("StolenLandsFixes", "s"))) },
                { "StolenLandsFixes is not the staged file, active", new KeyValuePair<JObject, JObject>(Expected("p", "s"), Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", "other"))) },
                { "StolenLandsFixes is not there exactly once", new KeyValuePair<JObject, JObject>(Expected("p", "s"), Loaded(Mod("KingmakerGunslinger", "p"))) },
                { "StolenLandsFixes is there", new KeyValuePair<JObject, JObject>(Expected("p", "absent"), Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", null))) }
            };
            foreach (var one in cases) Assertions.Equal(one.Key, ExpectedIdentity.Difference(one.Value.Key, one.Value.Value), one.Key);
            foreach (string part in new[] { "unityModManager", "harmony12", "harmony2" })
            {
                JObject loaded = Loaded(Mod("KingmakerGunslinger", "p"), Mod("StolenLandsFixes", "s"));
                loaded[part] = part == "harmony2" ? (JToken)new JArray() : new JObject { ["sha256"] = "other" };
                Assertions.True(ExpectedIdentity.Difference(Expected("p", "s"), loaded) != null, part);
            }
        }
    }
}
