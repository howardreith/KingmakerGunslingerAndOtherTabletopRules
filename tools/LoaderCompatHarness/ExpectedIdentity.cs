using System.Linq;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>Whether the process loaded the files its runner staged. Asked at the main menu, before any save is touched.</summary>
    internal static class ExpectedIdentity
    {
        /// <summary>The first difference, or null. A mod is expected as the digest of its file, "off" or "absent".</summary>
        internal static string Difference(JObject expected, JObject loaded)
        {
            if (expected == null) return null;
            if ((string)loaded["unityModManager"]?["sha256"] != (string)expected["unityModManager"]) return "another mod manager file";
            if ((string)loaded["harmony12"]?["sha256"] != (string)expected["harmony12"]) return "another 0Harmony12 file";
            JToken[] harmony = (loaded["harmony2"] as JArray ?? new JArray()).ToArray();
            if (harmony.Length != 1 || (string)harmony[0]["sha256"] != (string)expected["harmony2"]) return "not exactly the staged 0Harmony file";
            foreach (JProperty mod in ((JObject)expected["mods"]).Properties())
            {
                JToken[] entries = (loaded["modEntries"] as JArray ?? new JArray()).Where(one => (string)one["id"] == mod.Name).ToArray();
                string wanted = (string)mod.Value;
                if (wanted == "absent")
                {
                    if (entries.Length != 0) return mod.Name + " is there";
                    continue;
                }
                if (entries.Length != 1) return mod.Name + " is not there exactly once";
                bool active = (bool?)entries[0]["active"] ?? false, started = (bool?)entries[0]["loaded"] ?? false;
                if (wanted == "off")
                {
                    if (active || started || entries[0]["assembly"] != null) return mod.Name + " is not switched off";
                }
                else if (!active || !started || (string)entries[0]["assembly"]?["sha256"] != wanted) return mod.Name + " is not the staged file, active";
            }
            return null;
        }
    }
}
