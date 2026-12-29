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

        /// <summary>The running copy as the mod manager and the process see it now.</summary>
        internal static LiveProvider Observe(string name)
        {
            return LiveProvider.Judge(name, UnityModManager.modEntries.Where(value => value != null && value.Info != null)
                .Select(value => new LiveProviderEntry { Id = value.Info.Id, Version = value.Info.Version, Enabled = value.Enabled,
                    Loaded = value.Loaded, Active = value.Active, ErrorOnLoading = value.ErrorOnLoading, Assembly = value.Assembly })
                .ToArray(), AppDomain.CurrentDomain.GetAssemblies());
        }

        /// <summary>
        /// Runs <paramref name="use"/> with what is running now. A provider that is installed and has not started yet is
        /// waited for on the next updates, for a bounded time, and then used as it is.
        /// </summary>
        internal static void WhenStarted(UnityModManager.ModEntry owner, string name, Action<LiveProvider> use)
        {
            LiveProvider now = Observe(name);
            if (now.State != LiveProviderState.NotReady || owner == null) { use(now); return; }
            int left = StartUpdates;
            Action<UnityModManager.ModEntry, float> again = null;
            again = (entry, delta) =>
            {
                LiveProvider later = Observe(name);
                if (later.State == LiveProviderState.NotReady && --left > 0) return;
                owner.OnUpdate -= again;
                use(later);
            };
            owner.OnUpdate += again;
        }

        /// <summary>Every mod has started before the first update, so this only covers a start that is spread out.</summary>
        private const int StartUpdates = 60;
    }
}
