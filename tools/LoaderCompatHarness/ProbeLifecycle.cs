using System;
using System.Collections.Generic;

namespace KmgLoaderCompatHarness
{
    // Who owns a running probe, how it is ended and what its end amounts to. Nothing here touches the game, so the
    // rules can be exercised without it (tests: loader-compat-probe.* in the domain suite).

    /// <summary>What happened when a probe released what it owned. Every release is attempted; none hides another.</summary>
    internal sealed class CleanupReport
    {
        public readonly List<string> Attempted = new List<string>();
        public readonly List<string> Failures = new List<string>();

        public bool Restored
        {
            get { return Failures.Count == 0; }
        }
    }

    internal static class ProbeCleanup
    {
        /// <summary>Runs every release on its own. A release that throws is recorded and the rest still run.</summary>
        public static CleanupReport RunAll(IEnumerable<KeyValuePair<string, Action>> releases)
        {
            var report = new CleanupReport();
            if (releases == null) return report;
            foreach (KeyValuePair<string, Action> release in releases)
            {
                report.Attempted.Add(release.Key);
                try
                {
                    if (release.Value != null) release.Value();
                }
                catch (Exception exception)
                {
                    report.Failures.Add(release.Key + ": " + exception.GetType().Name + ": " + exception.Message);
                }
            }

            return report;
        }

        /// <summary>
        /// One release for each thing that a script may still own when it is over. A script that is ended by an earlier release of the same
        /// report can give back or remove some of them itself; those are no longer on the list then, and are left alone here.
        /// </summary>
        public static IEnumerable<KeyValuePair<string, Action>> Each<T>(string name, IList<T> owned, Action<T> release)
        {
            var releases = new List<KeyValuePair<string, Action>>();
            for (int index = 0; index < owned.Count; index++)
            {
                T one = owned[index];
                releases.Add(new KeyValuePair<string, Action>(name + " " + (index + 1) + " of " + owned.Count, () => { if (owned.Contains(one)) release(one); }));
            }
            return releases;
        }

        /// <summary>
        /// Ends a script that is still waiting between two of its steps: everything it holds in a using or finally block, also in the scripts
        /// inside it, is given back now, once. For a script that has run to its end, or has thrown, there is nothing left to do. What failed
        /// while such a script ran out is known only for things taken with <see cref="OwnedResources.Hold"/>.
        /// </summary>
        public static void EndScript(ref IEnumerator<object> script)
        {
            IEnumerator<object> ending = script;
            script = null;
            if (ending != null) ending.Dispose();
        }

        /// <summary>
        /// Ends a script that another script runs with an owner of its own. Whatever it could not give back is handed to the enclosing owner,
        /// so the enclosing probe reports it on every way out, also when the script around it is abandoned. One failure whose whole text is
        /// <paramref name="expected"/> is left out; any other, and the same one a second time, is not. Returns what was handed over.
        /// </summary>
        public static List<string> EndNested(ref IEnumerator<object> script, OwnedResources nested, OwnedResources enclosing, string expected, out List<string> failures)
        {
            failures = new List<string>();
            try { EndScript(ref script); }
            catch (Exception exception) { failures.Add("suspended script: " + exception.GetType().Name + ": " + exception.Message); }
            failures.AddRange(nested.ReleaseEach());
            var unexpected = new List<string>(failures);
            if (expected != null) unexpected.Remove(expected);
            foreach (string failure in unexpected) enclosing.Report("a script inside this one: " + failure);
            return unexpected;
        }
    }

    /// <summary>
    /// What one script has taken from the running game, each with its own way back. An entry is added before its
    /// acquisition starts, so a partial acquisition is undone too. Releasing runs newest first, tries every entry,
    /// forgets those that worked and throws once at the end if any did not, so the cleanup report shows it.
    /// </summary>
    internal sealed class OwnedResources
    {
        private readonly List<KeyValuePair<string, Action>> entries = new List<KeyValuePair<string, Action>>();
        private readonly List<string> lost = new List<string>();

        public int Count { get { return entries.Count; } }

        public void Own(string name, Action release) { entries.Add(new KeyValuePair<string, Action>(name, release)); }

        /// <summary>
        /// For something a script needs only for a while: a using block gives it back at its end, on every way out. It is released once, there
        /// or by ReleaseAll. A failure does not hide the fault that ended the block, nor is it lost with the script: ReleaseAll reports it.
        /// </summary>
        public IDisposable Hold(string name, Action release)
        {
            var held = new Held { Owner = this, Name = name, Release = release };
            Own(name, held.End);
            return held;
        }

        private sealed class Held : IDisposable
        {
            internal OwnedResources Owner;
            internal string Name;
            internal Action Release;

            internal void End()
            {
                Action release = Release;
                Release = null;
                if (release == null) return;
                try { release(); }
                catch (Exception exception) { Owner.lost.Add(Failure(Name, exception)); }
            }

            public void Dispose()
            {
                Owner.entries.RemoveAll(entry => ReferenceEquals(entry.Value.Target, this));
                End();
            }
        }

        private static string Failure(string name, Exception exception) { return name + ": " + exception.GetType().Name + ": " + exception.Message; }

        /// <summary>Takes over a failure from somewhere else. ReleaseAll reports it like one of its own.</summary>
        public void Report(string failure) { lost.Add(failure); }

        public void ReleaseAll()
        {
            List<string> failures = ReleaseEach();
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("; ", failures.ToArray()));
        }

        /// <summary>The same, with each failure on its own.</summary>
        public List<string> ReleaseEach()
        {
            var failures = new List<string>();
            for (int index = entries.Count - 1; index >= 0; index--)
            {
                try { entries[index].Value(); }
                catch (Exception exception)
                {
                    failures.Add(Failure(entries[index].Key, exception));
                    continue;
                }
                entries.RemoveAt(index);
            }
            failures.AddRange(lost);
            return failures;
        }
    }

    /// <summary>
    /// Takes a script's own units out of the game. A unit that waits to be created and one that is in the area need different ways out, and a
    /// unit that is merely disposed stays registered. So each is removed once, and must then be registered nowhere.
    /// </summary>
    internal static class UnitRemoval
    {
        /// <param name="owned">Every unit the probe answers for. One that is removed here leaves the list first, so nobody else releases it.</param>
        /// <param name="mine">Which of them to remove.</param>
        /// <param name="registrations">Where a unit is still known. If it cannot tell, the removal has failed.</param>
        internal static void Remove<T>(IList<T> owned, Func<T, bool> mine, Action<T> remove, Func<T, ICollection<string>> registrations)
        {
            var failures = new List<string>();
            foreach (T unit in new List<T>(owned))
            {
                if (!mine(unit)) continue;
                owned.Remove(unit);
                try
                {
                    remove(unit);
                    ICollection<string> left = registrations(unit);
                    if (left.Count > 0) failures.Add("a unit is still in " + string.Join(", ", new List<string>(left).ToArray()));
                }
                catch (Exception exception) { failures.Add("a unit was not removed: " + exception.GetType().Name + ": " + exception.Message); }
            }
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("; ", failures.ToArray()));
        }
    }

    /// <summary>Quiets the creatures around a probe one after the other, so that a fault halfway leaves none of them quiet.</summary>
    internal static class Quieting
    {
        /// <param name="quieted">Whoever wakes them again holds this list already. A creature is on it before anything is done to it.</param>
        internal static void Apply<T>(IEnumerable<T> creatures, ICollection<T> quieted, Action<T> quiet)
        {
            foreach (T creature in creatures)
            {
                quieted.Add(creature);
                quiet(creature);
            }
        }

        /// <summary>Wakes each on its own. One that cannot be woken does not keep the others quiet, and is reported.</summary>
        internal static void Undo<T>(IEnumerable<T> quieted, Action<T> wake)
        {
            var failures = new List<string>();
            foreach (T creature in quieted)
            {
                try { wake(creature); }
                catch (Exception exception) { failures.Add(exception.GetType().Name + ": " + exception.Message); }
            }
            if (failures.Count > 0) throw new InvalidOperationException(failures.Count + " still quiet: " + string.Join("; ", failures.ToArray()));
        }
    }

    /// <summary>
    /// What an order cost, read in every frame from the moment it is given. The game books an action when the command acts and then lets the
    /// cooldown run down, so a look at the end alone could miss it.
    /// </summary>
    internal sealed class ActionDebitWatch
    {
        internal int Looks;
        internal double Standard, Move;
        private bool _beganFree;

        internal void Look(double standard, double move)
        {
            if (Looks++ == 0) _beganFree = standard <= 0 && move <= 0;
            Standard = Math.Max(Standard, standard);
            Move = Math.Max(Move, move);
        }

        /// <summary>Nothing was booked at any look. Without a look nothing is known, and that is no pass.</summary>
        internal bool Free { get { return Looks > 0 && Standard <= 0 && Move <= 0; } }
        /// <summary>
        /// A standard action was booked after the first look. The game books six seconds less the time that the command took to act, so the
        /// amount depends on the animation; the first look had to find nothing booked.
        /// </summary>
        internal bool PaidStandard { get { return _beganFree && Standard > 0; } }
    }

    /// <summary>A probe that owns things in the running game and can give them back.</summary>
    internal interface IOwnedProbe
    {
        /// <summary>What the probe recorded, whatever its end.</summary>
        object Result { get; }

        /// <summary>Null while running; otherwise the probe's own verdict, empty when all its checks held. Releases nothing.</summary>
        string Poll();

        /// <summary>Gives back everything the probe owns. The slot calls it exactly once, with the reason the probe ended.</summary>
        CleanupReport Release(string testFailure);
    }

    /// <summary>How one step's probe ended: its own verdict and whether everything it owned was given back.</summary>
    internal sealed class ProbeOutcome
    {
        public ProbeOutcome(string owner, object result, string testFailure, CleanupReport cleanup)
        {
            Owner = owner;
            Result = result;
            TestFailure = testFailure;
            Cleanup = cleanup ?? new CleanupReport();
        }

        /// <summary>The step that started the probe. Its result belongs under this identity and no other.</summary>
        public string Owner { get; private set; }

        public object Result { get; private set; }

        /// <summary>Null or empty when the probe's own checks all held.</summary>
        public string TestFailure { get; private set; }

        public CleanupReport Cleanup { get; private set; }

        public bool IsolationRestored
        {
            get { return Cleanup.Restored; }
        }

        /// <summary>A probe passes only when its checks held and everything it owned was given back.</summary>
        public bool Passed
        {
            get { return string.IsNullOrEmpty(TestFailure) && IsolationRestored; }
        }

        /// <summary>Null when the probe passed; otherwise the probe's own failure followed by every cleanup failure.</summary>
        public string Failure
        {
            get
            {
                if (Passed) return null;
                var parts = new List<string>();
                if (!string.IsNullOrEmpty(TestFailure)) parts.Add(TestFailure);
                foreach (string failure in Cleanup.Failures) parts.Add("cleanup failed: " + failure);
                return string.Join("; ", parts.ToArray());
            }
        }
    }

    internal enum StepContinuation
    {
        Advance,
        StopLaunch
    }

    /// <summary>
    /// The one place a running probe is held. A step starts a probe under its own identity, and only that step may poll
    /// it. However the step ends, the probe is terminated before another step is considered, and its outcome stays with
    /// the step that started it. When a probe could not give back what it owned, no further probe may start.
    /// </summary>
    internal sealed class ProbeSlot
    {
        private IOwnedProbe probe;
        private string owner;
        private ProbeOutcome last;
        private string unrestoredOwner;

        public bool IsActive
        {
            get { return probe != null; }
        }

        public string Owner
        {
            get { return owner; }
        }

        public bool IsolationRestored
        {
            get { return unrestoredOwner == null; }
        }

        public void Begin(string stepIdentity, IOwnedProbe candidate)
        {
            if (string.IsNullOrEmpty(stepIdentity)) throw new ArgumentException("a probe needs the identity of the step that owns it", "stepIdentity");
            if (candidate == null) throw new ArgumentNullException("candidate");
            if (probe != null)
                throw new InvalidOperationException("step " + stepIdentity + " cannot start a probe while the probe of step " + owner + " is still active");
            if (unrestoredOwner != null)
                throw new InvalidOperationException("step " + stepIdentity + " cannot start a probe: isolation was not restored after step " + unrestoredOwner);
            probe = candidate;
            owner = stepIdentity;
        }

        /// <summary>
        /// Polls the probe for the step that owns it. Null while it runs. When the probe reports a verdict, or throws,
        /// it is terminated here and its outcome returned.
        /// </summary>
        public ProbeOutcome Poll(string stepIdentity)
        {
            if (probe == null) throw new InvalidOperationException("step " + stepIdentity + " has no active probe");
            if (!string.Equals(owner, stepIdentity, StringComparison.Ordinal))
                throw new InvalidOperationException("step " + stepIdentity + " asked for the probe of step " + owner);
            string verdict;
            try
            {
                verdict = probe.Poll();
            }
            catch (Exception exception)
            {
                return Terminate(stepIdentity, "the probe threw: " + exception);
            }

            return verdict == null ? null : Terminate(stepIdentity, verdict);
        }

        /// <summary>
        /// Ends the probe the step owns and releases what it holds. Safe to call again: a step whose probe has already
        /// ended gets the same outcome back and nothing is released twice. A step that never owned a probe gets null.
        /// </summary>
        public ProbeOutcome Terminate(string stepIdentity, string testFailure)
        {
            if (probe != null && string.Equals(owner, stepIdentity, StringComparison.Ordinal)) return End(testFailure);
            return last != null && string.Equals(last.Owner, stepIdentity, StringComparison.Ordinal) ? last : null;
        }

        /// <summary>Ends whatever probe is active, whoever owns it. Null when none is.</summary>
        public ProbeOutcome Abandon(string testFailure)
        {
            return probe == null ? null : End(testFailure);
        }

        private ProbeOutcome End(string testFailure)
        {
            IOwnedProbe ending = probe;
            string endingOwner = owner;
            probe = null;
            owner = null;
            CleanupReport report;
            try
            {
                report = ending.Release(testFailure) ?? new CleanupReport();
            }
            catch (Exception exception)
            {
                report = new CleanupReport();
                report.Attempted.Add("release");
                report.Failures.Add("release: " + exception.GetType().Name + ": " + exception.Message);
            }

            object recorded;
            try
            {
                recorded = ending.Result;
            }
            catch (Exception exception)
            {
                recorded = null;
                report.Failures.Add("result: " + exception.GetType().Name + ": " + exception.Message);
            }

            last = new ProbeOutcome(endingOwner, recorded, testFailure, report);
            if (!report.Restored) unrestoredOwner = endingOwner;
            return last;
        }

        /// <summary>
        /// Whether the launch may go on to its next step. A failed step goes on only when it says so, and no step goes
        /// on while something an earlier probe owned is still in the game.
        /// </summary>
        public static StepContinuation Decide(bool stepFailed, bool continueOnFailure, bool isolationRestored)
        {
            if (!isolationRestored) return StepContinuation.StopLaunch;
            return stepFailed && !continueOnFailure ? StepContinuation.StopLaunch : StepContinuation.Advance;
        }
    }
}
