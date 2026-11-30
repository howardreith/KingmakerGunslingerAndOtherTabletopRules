using System;
using System.Collections.Generic;
using System.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>One recorded Turn Undead saving throw (from the rule trace).</summary>
    internal sealed class TurnSaveRecord
    {
        internal TurnSaveRecord(string type, int dc, bool passed, int? natural)
        {
            Type = type;
            Dc = dc;
            Passed = passed;
            Natural = natural;
        }

        internal string Type { get; private set; }
        internal int Dc { get; private set; }
        internal bool Passed { get; private set; }
        internal int? Natural { get; private set; }

        public override string ToString()
        {
            return Type + " DC " + Dc + " " + (Passed ? "passed" : "failed") + (Natural.HasValue ? " (natural " + Natural.Value + ")" : "");
        }
    }

    /// <summary>
    /// Engine-free judgments the Turn Undead probes apply to what they recorded. Shared with the
    /// domain suite (linked source) so the judgments themselves are tested against constructed
    /// cases and retained traces. Fixture choices (lowered or raised Will totals) only make an
    /// outcome likely; the judgments follow the save that was actually rolled.
    /// </summary>
    internal static class TurnUndeadObserverRules
    {
        internal const string CoveragePrefix = "coverage incomplete: ";

        /// <summary>
        /// The initial burst for one unit. An excluded unit rolls nothing and gains nothing. An
        /// included unit rolls exactly one Will save at the expected DC, and has the effect exactly
        /// when that save failed. <paramref name="outcome"/> is "excluded", "failed", "passed" or
        /// null when the roll could not be judged.
        /// </summary>
        internal static List<string> JudgeInitial(string label, bool included, IList<TurnSaveRecord> saves,
            bool hasEffect, int expectedDc, out string outcome)
        {
            var problems = new List<string>();
            outcome = null;
            saves = saves ?? new TurnSaveRecord[0];
            if (!included)
            {
                if (saves.Count != 0) problems.Add(label + " was excluded but rolled " + saves.Count + " Turn save(s)");
                if (hasEffect) problems.Add(label + " was excluded but has the Turn effect");
                if (problems.Count == 0) outcome = "excluded";
                return problems;
            }
            if (saves.Count != 1)
            {
                problems.Add(label + " made " + saves.Count + " initial Turn saves, expected exactly one");
                return problems;
            }
            TurnSaveRecord save = saves[0];
            if (!string.Equals(save.Type, "Will", StringComparison.Ordinal) || save.Dc != expectedDc)
                problems.Add(label + " save was " + save.Type + " DC " + save.Dc + ", expected Will DC " + expectedDc);
            if (save.Passed && hasEffect) problems.Add(label + " has the Turn effect after a successful save (" + save + ")");
            if (!save.Passed && !hasEffect) problems.Add(label + " failed its save (" + save + ") but has no Turn effect");
            outcome = save.Passed ? "passed" : "failed";
            return problems;
        }

        /// <summary>
        /// A required initial outcome the fixture aimed for but the dice did not produce: missing
        /// scenario coverage, reported apart from product behavior.
        /// </summary>
        internal static string CoverageGap(string label, string required, string observed)
        {
            return observed == null || observed == required ? null :
                CoveragePrefix + label + " needed a " + required + " initial save to observe the next behavior; the roll " + observed;
        }

        /// <summary>
        /// Repeat saves after an initial failure. A mindless unit makes none and keeps the effect.
        /// An intelligent unit keeps the effect while every repeat save fails and loses it at its
        /// first success, which must be its last Turn save: an early success (a natural 20 against a
        /// lowered total included) is recovery, not a defect.
        /// </summary>
        internal static List<string> JudgeRepeats(string label, bool intelligent, IList<TurnSaveRecord> repeats,
            bool effectNow, out bool recovered)
        {
            var problems = new List<string>();
            repeats = repeats ?? new TurnSaveRecord[0];
            recovered = false;
            if (!intelligent)
            {
                if (repeats.Count != 0) problems.Add(label + " is mindless but made " + repeats.Count + " repeat save(s)");
                if (!effectNow) problems.Add(label + " lost the effect without a repeat save");
                return problems;
            }
            int first = -1;
            for (int index = 0; index < repeats.Count; index++)
                if (repeats[index].Passed) { first = index; break; }
            if (first < 0)
            {
                if (!effectNow) problems.Add(label + " lost the effect although every repeat save failed (" + Describe(repeats) + ")");
                return problems;
            }
            if (first != repeats.Count - 1)
                problems.Add(label + " kept rolling repeat saves after succeeding (" + Describe(repeats) + ")");
            if (effectNow) problems.Add(label + " kept the effect after a successful repeat save (" + Describe(repeats) + ")");
            recovered = problems.Count == 0;
            return problems;
        }

        /// <summary>
        /// Exact membership of the Turn identities on one modifier list: every expected identity
        /// exactly once, and no other Turn identity. A duplicate standing in for a missing identity
        /// therefore fails even though the total count matches.
        /// </summary>
        internal static List<string> MembershipProblems(string list, IList<string> expected,
            IEnumerable<string> observedTurnIdentities)
        {
            var problems = new List<string>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string guid in observedTurnIdentities ?? new string[0])
            {
                int count;
                counts.TryGetValue(guid, out count);
                counts[guid] = count + 1;
            }
            foreach (string guid in expected)
            {
                int count;
                counts.TryGetValue(guid, out count);
                if (count != 1) problems.Add(list + ": Turn identity " + guid + " appears " + count + " time(s), expected once");
            }
            foreach (string guid in counts.Keys.Where(value => !expected.Contains(value)).OrderBy(value => value, StringComparer.Ordinal))
                problems.Add(list + ": unexpected Turn identity " + guid);
            return problems;
        }

        // ------------------------------------------------------------ failure text, built before a report is read

        /// <summary>The release step a probe adds when it is given a test cleanup failure to throw.</summary>
        internal const string InjectedStep = "injected test failure";
        /// <summary>The child probe an abandon probe nests (and whose release carries the abandon driver's injection).</summary>
        internal const string NestedMode = "first-turn";
        /// <summary>Prefix of a restoration failure a probe observed after a release it owned.</summary>
        internal const string ObservedPrefix = "observed restoration failure: ";

        /// <summary>A release step's failure exactly as <see cref="ProbeCleanup.RunAll"/> records it.</summary>
        internal static string StepFailure(string step, string exceptionType, string message)
        {
            return step + ": " + exceptionType + ": " + message;
        }

        /// <summary>The failure an injected test cleanup failure produces in the injected probe's own report.</summary>
        internal static string InjectedFailure(string marker)
        {
            return StepFailure(InjectedStep, "InvalidOperationException", marker);
        }

        /// <summary>A child's or wrapped slot's failure as the owning probe forwards it into its own report.</summary>
        internal static string ChildEntry(string child, string failure)
        {
            return "child " + child + ": " + failure;
        }

        /// <summary>The child key under which a wrapped slot's outcome is forwarded.</summary>
        internal static string WrappedKey(string owner, string how)
        {
            return "slot " + owner + " (" + how + ")";
        }

        /// <summary>The owner identity of one abandon-interrupt driver case.</summary>
        internal static string DriverCaseOwner(bool interrupt, string inject, string injectedMarker)
        {
            return "abandon-" + (interrupt ? "interrupted" : "completed") +
                (inject == null ? "" : inject == injectedMarker ? "-injected" : "-distinct");
        }

        /// <summary>One owned item a final release could not give back, with any exception its attempt threw.</summary>
        internal static string NotReleased(string description, string thrown)
        {
            return description + (thrown == null ? ": not released (its release returned)" : ": not released (its release threw " + thrown + ")");
        }

        /// <summary>A unit whose destruction a release requested but no owner waits to confirm (the engine completes it later).</summary>
        internal static string UnitRemovalUnconfirmed(string unitId)
        {
            return "unit " + unitId + ": removal not confirmed at release (destruction requested; no owner waits for it)";
        }

        /// <summary>
        /// The one failure a caller may consume after a recovery wait: the predetermined failure, exactly once, and only
        /// when the caller has checked the resulting state and found it recovered; otherwise nothing is consumed.
        /// </summary>
        internal static string ConsumeAfterRecovery(IList<string> failures, string expected, bool recoveryVerified)
        {
            return recoveryVerified ? ExactOnce(failures, expected) : null;
        }

        /// <summary>
        /// Whether the state a driver waited for is actually recovered: the pause flag restored, no silenced brain still
        /// off, the rule subscription closed, none of the units it waited for still present, and no new restoration
        /// observation. Computed from the units' liveness, independently of which failures were already reported, so an
        /// already-reported survivor still means recovery is not verified.
        /// </summary>
        internal static bool RecoveryVerified(bool pauseRestored, int brainsStillOff, bool subscriptionOpen, int unitsRemaining, int newObservations)
        {
            return pauseRestored && brainsStillOff == 0 && !subscriptionOpen && unitsRemaining == 0 && newObservations == 0;
        }

        /// <summary>
        /// Requests removal of each unit in its own boundary. Its deregistration and its destruction request are each
        /// attempted, and each failure is kept (one entry per unit naming every part that failed). A unit whose
        /// destruction was requested moves to <paramref name="pending"/> (owned until it is seen destroyed); one whose
        /// request failed stays in <paramref name="source"/>. Later units are always attempted.
        /// </summary>
        internal static List<string> RequestRemovals<T>(List<T> source, List<T> pending, Func<T, string> describe, Action<T> deregister, Action<T> destroy) where T : class
        {
            var failures = new List<string>();
            foreach (T item in source.ToArray())
            {
                string description;
                try { description = describe(item); }
                catch (Exception e) { description = "(undescribed " + typeof(T).Name + ": " + e.GetType().Name + ")"; }
                var parts = new List<string>();
                try { deregister(item); }
                catch (Exception e) { parts.Add("deregistration threw " + e.GetType().Name + ": " + e.Message); }
                bool requested = false;
                try { destroy(item); requested = true; }
                catch (Exception e) { parts.Add("destruction request threw " + e.GetType().Name + ": " + e.Message); }
                if (requested)
                {
                    int index = source.FindIndex(value => ReferenceEquals(value, item));
                    if (index >= 0) source.RemoveAt(index);
                    if (!pending.Any(value => ReferenceEquals(value, item))) pending.Add(item);
                }
                if (parts.Count != 0) failures.Add(description + ": " + string.Join("; ", parts.ToArray()));
            }
            return failures;
        }

        /// <summary>A deliberate fault may be injected only after the preceding state was verified recovered and nothing has stopped the probe.</summary>
        internal static bool MayInjectControlledFault(bool recoveryVerified, bool stopped)
        {
            return recoveryVerified && !stopped;
        }

        /// <summary>
        /// The one failure a caller may consume from a report: the predetermined <paramref name="expected"/> text when it
        /// occurs exactly once, compared by exact equality; otherwise null, and nothing is consumed. A different origin,
        /// extra text, a duplicate or an independent failure therefore always survives forwarding.
        /// </summary>
        internal static string ExactOnce(IList<string> failures, string expected)
        {
            if (string.IsNullOrEmpty(expected) || failures == null) return null;
            return failures.Count(f => string.Equals(f, expected, StringComparison.Ordinal)) == 1 ? expected : null;
        }

        /// <summary>
        /// Final release of owned items. Every item is attempted in its own boundary, whatever earlier attempts did;
        /// afterwards its required result is checked (<paramref name="released"/>), whether or not the attempt threw.
        /// An item whose result is false stays owned and is reported once, with the attempt's exception if it threw
        /// (one coherent entry per item). An item whose result is true leaves ownership; if its attempt threw anyway,
        /// that exception is reported too. Returns the failures, one per item.
        /// </summary>
        internal static List<string> ReleaseOwned<T>(List<T> owned, Func<T, string> describe, Action<T> attempt, Func<T, bool> released)
        {
            var failures = new List<string>();
            var kept = new List<T>();
            foreach (T item in owned.ToArray())
            {
                string description;
                try { description = describe(item); }
                catch (Exception e) { description = "(undescribed " + typeof(T).Name + ": " + e.GetType().Name + ")"; }
                string thrown = null;
                try { attempt(item); }
                catch (Exception e) { thrown = e.GetType().Name + ": " + e.Message; }
                bool done;
                try { done = released(item); }
                catch (Exception e)
                {
                    done = false;
                    thrown = (thrown == null ? "" : thrown + "; ") + "result check " + e.GetType().Name + ": " + e.Message;
                }
                if (!done)
                {
                    kept.Add(item);
                    failures.Add(NotReleased(description, thrown));
                }
                else if (thrown != null) failures.Add(description + ": released, but its release threw " + thrown);
            }
            owned.Clear();
            owned.AddRange(kept);
            return failures;
        }

        /// <summary>Cleanup failures that are only the harness's own injected test failure.</summary>
        internal const string StopProblemPrefix = "driver-interrupted-during-deferred-destruction: unexpected cleanup failure; no further recording case runs: ";

        /// <summary>
        /// The verdict of the recording stop check, by exact text built in advance. Its single outer case must have
        /// returned exactly two cleanup failures: the expected distinct child failure and the separate failure. The
        /// recording probe must report exactly one assertion, the intended stop naming the separate failure. Exactly the
        /// separate failure, as forwarded, must reach the enclosing slot (the recording probe consumed the distinct one),
        /// isolation must be unrestored, reuse refused, and the case must have interrupted with units pending and seen
        /// them removed.
        /// </summary>
        internal static List<string> StopCheckProblems(int outerCasesStarted, int outerRows, bool stopped,
            IList<string> recordingProblems, IList<string> firstCaseFailures, IList<string> outcomeFailures,
            bool isolationRestored, string nextRefusal, bool interrupted, int pendingAtInterruption,
            int spawnedRemaining, string expectedDistinct, string expectedSeparateInCase, string expectedSeparateOuter)
        {
            var problems = new List<string>();
            Func<IList<string>, string, int> count = (list, text) => list.Count(f => string.Equals(f, text, StringComparison.Ordinal));
            if (outerCasesStarted != 1 || outerRows != 1)
                problems.Add("the recording probe started " + outerCasesStarted + " outer cases (" + outerRows + " rows), expected exactly one");
            if (!stopped) problems.Add("the recording probe did not record its stop");
            IList<string> first = firstCaseFailures ?? new string[0];
            if (first.Count != 2 || count(first, expectedDistinct) != 1 || count(first, expectedSeparateInCase) != 1)
                problems.Add("the first case did not return exactly the distinct and the separate failures: " + string.Join("; ", first.ToArray()));
            IList<string> child = recordingProblems ?? new string[0];
            if (child.Count != 1 || !string.Equals(child[0], StopProblemPrefix + expectedSeparateInCase, StringComparison.Ordinal))
                problems.Add("the recording probe reported other than exactly the intended stop: " + string.Join(" | ", child.ToArray()));
            IList<string> outer = outcomeFailures ?? new string[0];
            if (outer.Count != 1 || !string.Equals(outer[0], expectedSeparateOuter, StringComparison.Ordinal))
                problems.Add("the enclosing slot did not receive exactly the separate failure: " + string.Join("; ", outer.ToArray()));
            if (isolationRestored) problems.Add("the enclosing slot reported restored isolation");
            if (nextRefusal == null || nextRefusal.IndexOf("isolation was not restored", StringComparison.Ordinal) < 0)
                problems.Add("the enclosing slot did not refuse reuse: " + nextRefusal);
            if (!interrupted || pendingAtInterruption <= 0 || spawnedRemaining != 0)
                problems.Add("the single case did not interrupt with units pending and see them removed");
            return problems;
        }

        internal const string RegistrationProgression = "cleric:progression,paladin:progression,hospitaler:progression,empyreal:progression";

        internal static bool RegistrationCoreIntact(string feat, string flight, IEnumerable<string> actions, string progression)
        {
            if (feat != "resolvable" || flight != "resolvable" || progression != RegistrationProgression || actions == null)
                return false;
            string[] resolved = actions.ToArray();
            return resolved.Length == 8 && resolved.All(action => action == "resolvable");
        }

        // Planned cleanup observations and the tested wrapper's resulting refusal diagnostics each belong to a
        // known case. Discount them at their own boundary and keep every independent test assertion.
        internal static List<string> LateBaselineTestFailures(string owner, IList<string> testProblems,
            IList<string> plannedObservations, string plannedCollision, bool enclosing)
        {
            IList<string> expectedProblems = enclosing
                ? ControlledFaultsVerdict(owner, plannedObservations.Select(problem => ObservedPrefix + problem).ToArray(),
                    new[] { plannedCollision }, false, out _)
                : plannedObservations;
            return IndependentRegistrationTestFailures(testProblems, expectedProblems);
        }

        // Remove at most one occurrence of each predetermined test assertion. Cleanup is judged separately.
        internal static List<string> IndependentRegistrationTestFailures(IList<string> childProblems, IList<string> expectedProblems)
        {
            var failures = new List<string>(childProblems);
            foreach (string expected in expectedProblems) failures.Remove(expected);
            return failures;
        }

        internal static List<string> RegistrationCollisionTestFailures(IList<string> childProblems, IList<string> expectedProblems,
            bool checkCore, string feat, string flight, IEnumerable<string> actions, string progression)
        {
            var failures = IndependentRegistrationTestFailures(childProblems, expectedProblems);
            if (checkCore && !RegistrationCoreIntact(feat, flight, actions, progression))
                failures.Add("the optional fallback did not preserve the feat, flight buff, eight actions and native core progression: " + progression);
            return failures;
        }

        // Core factory exceptions escape registration; the optional route returns its diagnostic as drift.
        // A blueprint GUID collision in the private registry stays distinct from a localization failure.
        internal static string RegistrationLocalizationCollision(string kind, string thrown, string extraRouteStatus)
        {
            const string prefix = "InvalidOperationException: Localization key collision for '";
            if (thrown != null && thrown.StartsWith(prefix, StringComparison.Ordinal))
                return kind + ": core registration localization collision: " + thrown;
            return extraRouteStatus != null && extraRouteStatus.StartsWith("drift: " + prefix, StringComparison.Ordinal)
                ? kind + ": paladin extra-route localization collision: " + extraRouteStatus
                : null;
        }

        /// <summary>
        /// The verdict for several controlled faults a wrapper gave its child at once (each built in advance from its
        /// identified object): every expected failure exactly once, recovery verified, and nothing else. Only then are
        /// all of them consumed (each once); otherwise nothing is consumed and every failure is forwarded.
        /// </summary>
        internal static List<string> ControlledFaultsVerdict(string label, IList<string> childFailures, IList<string> expectedFaults,
            bool recovered, out List<string> consumed)
        {
            consumed = new List<string>();
            var problems = new List<string>();
            IList<string> failures = childFailures ?? new string[0];
            IList<string> expected = expectedFaults ?? new string[0];
            if (expected.Count == 0 || expected.Any(string.IsNullOrEmpty) || expected.Distinct(StringComparer.Ordinal).Count() != expected.Count)
                problems.Add(label + ": the expected controlled faults are missing or not distinct");
            foreach (string fault in expected.Where(f => !string.IsNullOrEmpty(f)))
            {
                int matches = failures.Count(f => string.Equals(f, fault, StringComparison.Ordinal));
                if (matches != 1) problems.Add(label + ": the controlled fault appears " + matches + " times in the child's cleanup report (expected once): " + fault);
            }
            if (!recovered) problems.Add(label + ": a controlled fault's object was not recovered");
            foreach (string failure in failures.Where(f => !expected.Contains(f)))
                problems.Add(label + ": independent cleanup failure: " + failure);
            if (problems.Count == 0) consumed.AddRange(expected);
            return problems;
        }

        /// <summary>
        /// Releases a handle and clears it only when its disposal returned; a disposal that throws keeps the handle (still
        /// owned, still open) and the exception reaches the release step's failure.
        /// </summary>
        internal static void ReleaseHandle(ref IDisposable handle)
        {
            if (handle == null) return;
            handle.Dispose();
            handle = null;
        }

        /// <summary>
        /// The verdict of a wrapper that gives its child one controlled cleanup fault on an identified object or unit.
        /// The child's cleanup report must contain that exact failure exactly once, and the wrapper must have verified
        /// the object or unit was recovered by the child's Release. Every other failure is independent: it is a problem
        /// and stays in the report the wrapper forwards. Only when the verdict is clean is the one controlled failure
        /// consumed (returned in <paramref name="consumed"/>); otherwise nothing is consumed.
        /// </summary>
        internal static List<string> ControlledFaultVerdict(string label, IList<string> childFailures, string expectedFault,
            bool recovered, out string consumed)
        {
            consumed = null;
            var problems = new List<string>();
            IList<string> failures = childFailures ?? new string[0];
            int matches = failures.Count(f => string.Equals(f, expectedFault, StringComparison.Ordinal));
            if (string.IsNullOrEmpty(expectedFault) || matches != 1)
                problems.Add(label + ": the controlled fault appears " + matches + " times in the child's cleanup report (expected once): " + expectedFault);
            if (!recovered) problems.Add(label + ": the controlled fault's object or unit was not recovered by the child's release");
            bool skipped = false;
            foreach (string failure in failures)
            {
                if (!skipped && matches == 1 && string.Equals(failure, expectedFault, StringComparison.Ordinal)) { skipped = true; continue; }
                problems.Add(label + ": independent cleanup failure: " + failure);
            }
            if (problems.Count == 0) consumed = expectedFault;
            return problems;
        }

        private static string Describe(IEnumerable<TurnSaveRecord> saves)
        {
            return string.Join(", ", saves.Select(value => value.ToString()).ToArray());
        }
    }

    /// <summary>
    /// Everything a Turn Undead probe forwards into the cleanup report its Release returns besides its own release steps:
    /// the per-item failures of its own final release, the failures of child probes and wrapped slots it owned, and the
    /// restoration failures it observed after a release it owned. A wrapped slot's outcome is held from the moment it
    /// exists, so an unjudged outcome is forwarded whole. Engine-free and shared with the domain suite, so the forwarding
    /// a wrapper performs is exercised through real <see cref="ProbeSlot"/>s.
    /// </summary>
    internal sealed class ProbeFailureLedger
    {
        private readonly List<string> releaseFailures = new List<string>();
        private readonly List<KeyValuePair<string, string>> childFailures = new List<KeyValuePair<string, string>>();
        private readonly List<string> observed = new List<string>();
        private ProbeOutcome held;
        private string heldHow;

        internal bool HoldsUnjudged
        {
            get { return held != null; }
        }

        /// <summary>Holds a wrapped slot's final outcome until it is judged; Release forwards it whole if it never is.</summary>
        internal void Hold(ProbeOutcome outcome, string how)
        {
            held = outcome;
            heldHow = how;
        }

        /// <summary>
        /// Records a wrapped slot's outcome, consuming at most one exact occurrence of <paramref name="consumed"/> (null:
        /// none). Every other failure is forwarded under the slot's identity.
        /// </summary>
        internal void RecordWrapped(ProbeOutcome outcome, string how, string consumed)
        {
            RecordWrappedAll(outcome, how, consumed == null ? new string[0] : new[] { consumed });
        }

        /// <summary>Records a wrapped slot's outcome, consuming at most one exact occurrence of each consumed failure.</summary>
        internal void RecordWrappedAll(ProbeOutcome outcome, string how, IList<string> consumed)
        {
            if (ReferenceEquals(outcome, held)) held = null;
            if (outcome == null) return;
            var remaining = new List<string>(consumed ?? new string[0]);
            var kept = new List<string>();
            foreach (string failure in outcome.Cleanup.Failures)
            {
                int index = remaining.FindIndex(c => string.Equals(c, failure, StringComparison.Ordinal));
                if (index >= 0) { remaining.RemoveAt(index); continue; }
                kept.Add(failure);
            }
            RecordChild(TurnUndeadObserverRules.WrappedKey(outcome.Owner, how), kept);
        }

        internal void RecordChild(string child, IEnumerable<string> failures)
        {
            foreach (string failure in failures) childFailures.Add(new KeyValuePair<string, string>(child, failure));
        }

        /// <summary>A held outcome never judged (the probe ended first): forwarded whole, nothing consumed.</summary>
        internal void ForwardUnjudged()
        {
            if (held != null) RecordWrapped(held, heldHow + " (unjudged)", null);
        }

        internal void Observe(string failure)
        {
            observed.Add(failure);
        }

        internal void ReleaseFailures(string step, IEnumerable<string> failures)
        {
            foreach (string failure in failures) releaseFailures.Add(step + ": " + failure);
        }

        /// <summary>Runs the probe's release steps, then appends everything recorded here, each failure its own entry.</summary>
        internal CleanupReport Release(IEnumerable<KeyValuePair<string, Action>> steps)
        {
            CleanupReport report = ProbeCleanup.RunAll(steps);
            report.Failures.AddRange(releaseFailures);
            foreach (KeyValuePair<string, string> failure in childFailures) report.Failures.Add(TurnUndeadObserverRules.ChildEntry(failure.Key, failure.Value));
            foreach (string failure in observed) report.Failures.Add(TurnUndeadObserverRules.ObservedPrefix + failure);
            releaseFailures.Clear();
            childFailures.Clear();
            observed.Clear();
            return report;
        }
    }
}
