using System;
using System.Linq;
using System.Reflection;
using UnityModManagerNet;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>Another mod's assembly, used only while that mod is switched on.</summary>
    internal static class OptionalProvider
    {
        /// <summary>
        /// The one loaded assembly of this name, or null with <paramref name="state"/> "absent" or "provider-off". An
        /// assembly that is loaded twice, or that no installed mod owns, is refused.
        /// </summary>
        internal static Assembly Find(string name, out string state)
        {
            Assembly[] matches = AppDomain.CurrentDomain.GetAssemblies()
                .Where(value => value.GetName().Name == name).ToArray();
            state = "absent";
            if (matches.Length == 0) return null;
            UnityModManager.ModEntry[] owners = UnityModManager.modEntries
                .Where(value => value != null && value.Assembly != null && matches.Contains(value.Assembly)).ToArray();
            if (matches.Length != 1 || owners.Length != 1)
                throw new InvalidOperationException(name + " is loaded " + matches.Length + " time(s) by " + owners.Length + " mod(s).");
            state = owners[0].Active ? "ready" : "provider-off";
            return owners[0].Active ? matches[0] : null;
        }
    }
}
