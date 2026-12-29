using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KingmakerGunslinger.Compatibility
{
    internal enum LiveProviderState
    {
        /// <summary>Neither installed nor loaded.</summary>
        Absent,
        /// <summary>Installed and switched off.</summary>
        Disabled,
        /// <summary>Installed and switched on, and not started yet.</summary>
        NotReady,
        /// <summary>Its own start failed.</summary>
        Failed,
        /// <summary>Not exactly one installed mod with exactly one loaded assembly.</summary>
        Ambiguous,
        /// <summary>Running, but its file cannot be read, so its build is not known.</summary>
        Unreadable,
        Ready
    }

    /// <summary>What the mod manager says about one installed mod.</summary>
    internal sealed class LiveProviderEntry
    {
        internal string Id, Version;
        internal bool Enabled, Loaded, Active, ErrorOnLoading;
        internal Assembly Assembly;
    }

    /// <summary>
    /// The one running copy of an optional provider, whose mod ID and assembly share a name. The assembly that is
    /// inspected is the one the mod manager started and the only loaded one of its name. Nothing is kept, so an early
    /// answer never stands for a later one.
    /// </summary>
    internal sealed class LiveProvider
    {
        /// <summary>
        /// Updates a provider that is installed and has not started is waited for. Every mod has started before the first
        /// update, so this only covers a start that is spread out.
        /// </summary>
        internal const int StartUpdates = 60;

        private LiveProvider(LiveProviderState state, string problem, LiveProviderEntry entry, ProviderBuild build)
        {
            State = state;
            Problem = problem;
            Version = entry == null ? null : entry.Version;
            Build = build;
            Assembly = build == null ? null : entry.Assembly;
        }

        internal LiveProviderState State { get; private set; }

        /// <summary>Null when ready.</summary>
        internal string Problem { get; private set; }

        internal string Version { get; private set; }

        /// <summary>The running assembly: when ready, and also when only its file cannot be read.</summary>
        internal Assembly Assembly { get; private set; }

        internal ProviderBuild Build { get; private set; }

        internal bool IsReady { get { return State == LiveProviderState.Ready; } }

        internal static LiveProvider Judge(string name, IEnumerable<LiveProviderEntry> installed, IEnumerable<Assembly> loaded)
        {
            LiveProviderEntry[] all = installed.ToArray(), entries = all.Where(value => value.Id == name).ToArray();
            Assembly[] matches = loaded.Where(value => value.GetName().Name == name).ToArray();
            if (entries.Length == 0)
                return matches.Length == 0 ? Not(LiveProviderState.Absent, "not-installed", null) :
                    Not(LiveProviderState.Ambiguous, "assembly-without-mod:" + name + "=" + matches.Length, null);
            if (entries.Length != 1) return Not(LiveProviderState.Ambiguous, "mod-count:" + name + "=" + entries.Length, null);
            LiveProviderEntry entry = entries[0];
            if (!entry.Enabled) return Not(LiveProviderState.Disabled, "disabled", entry);
            if (entry.ErrorOnLoading) return Not(LiveProviderState.Failed, "load-failed", entry);
            if (!entry.Loaded || !entry.Active || entry.Assembly == null) return Not(LiveProviderState.NotReady, "not-loaded", entry);
            if (entry.Assembly.GetName().Name != name)
                return Not(LiveProviderState.Ambiguous, "assembly-name:" + entry.Assembly.GetName().Name, entry);
            if (matches.Length != 1 || !ReferenceEquals(matches[0], entry.Assembly))
                return Not(LiveProviderState.Ambiguous, "assembly-count:" + name + "=" + matches.Length, entry);
            // Whatever the other one calls itself: with two owners, nobody knows which of them runs this assembly.
            int owners = all.Count(value => ReferenceEquals(value.Assembly, entry.Assembly));
            if (owners != 1) return Not(LiveProviderState.Ambiguous, "assembly-owners:" + name + "=" + owners, entry);
            ProviderBuild build = ProviderBuild.Of(entry.Assembly);
            return build.Sha256 == ProviderBuild.Unavailable ?
                new LiveProvider(LiveProviderState.Unreadable, "file-unreadable", entry, build) :
                new LiveProvider(LiveProviderState.Ready, null, entry, build);
        }

        /// <summary>The mods or their assemblies could not be listed. Nobody can be named, so nothing is used.</summary>
        internal static LiveProvider Unobservable(string name, Exception exception)
        {
            return Not(LiveProviderState.Ambiguous, "not-observable:" + name + "=" + exception.GetType().Name, null);
        }

        private static LiveProvider Not(LiveProviderState state, string problem, LiveProviderEntry entry)
        {
            return new LiveProvider(state, problem, entry, null);
        }
    }
}
