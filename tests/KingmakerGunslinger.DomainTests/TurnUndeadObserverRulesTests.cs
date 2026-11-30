using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingmakerGunslinger.TurnUndead;
using KmgLoaderCompatHarness;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The judgments the Turn Undead native probes apply (tools/LoaderCompatHarness/TurnUndeadObserverRules.cs,
    /// linked source), tested against constructed cases and against a retained native trace.
    /// </summary>
    internal static class TurnUndeadObserverRulesTests
    {
        private static TurnSaveRecord Save(bool passed, int natural, int dc = 15) =>
            new TurnSaveRecord("Will", dc, passed, natural);

        internal static void InitialAndRepeatSavesFollowTheRoll()
        {
            string outcome;
            // Eligible failure: the effect is required.
            Assertions.Equal(0, TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(false, 9) }, true, 15, out outcome).Count,
                "A failed save with the effect is correct.");
            Assertions.Equal("failed", outcome, "The outcome is the rolled failure.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(false, 9) }, false, 15, out outcome).Count,
                "A failed save without the effect is a defect.");
            // Eligible success, including a natural 20 against a lowered total: no effect is correct.
            Assertions.Equal(0, TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(true, 20) }, false, 15, out outcome).Count,
                "A natural 20 that saves with no effect is correct, not a failure.");
            Assertions.Equal("passed", outcome, "The outcome is the rolled success.");
            List<string> effectAfterSuccess = TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(true, 20) }, true, 15, out outcome);
            Assertions.True(effectAfterSuccess.Count == 1 && effectAfterSuccess[0].Contains("after a successful save"),
                "An effect after a successful save is rejected.");
            Assertions.True(TurnUndeadObserverRules.CoverageGap("strong zombie lord", "passed", "failed")
                    .StartsWith(TurnUndeadObserverRules.CoveragePrefix, StringComparison.Ordinal) &&
                TurnUndeadObserverRules.CoverageGap("skeleton", "failed", "failed") == null,
                "A wanted outcome the dice did not produce is reported as missing coverage.");
            // Selective exclusion: an excluded unit rolls nothing and gains nothing.
            Assertions.Equal(0, TurnUndeadObserverRules.JudgeInitial("ally", false, new TurnSaveRecord[0], false, 15, out outcome).Count,
                "An excluded ally without a save is correct.");
            Assertions.Equal("excluded", outcome, "The outcome is exclusion.");
            Assertions.Equal(2, TurnUndeadObserverRules.JudgeInitial("ally", false, new[] { Save(false, 3) }, true, 15, out outcome).Count,
                "An excluded unit that rolled and was affected yields both problems.");
            // Wrong DC or a second roll.
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(false, 9, 16) }, true, 15, out outcome).Count,
                "A wrong DC is a defect.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeInitial("skeleton", true, new[] { Save(false, 9), Save(false, 4) }, true, 15, out outcome).Count,
                "Two initial saves are a defect.");

            bool recovered;
            Assertions.True(TurnUndeadObserverRules.JudgeRepeats("lord", true, new[] { Save(false, 9), Save(true, 20) }, false, out recovered).Count == 0 && recovered,
                "An early successful repeat save is recovery.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeRepeats("lord", true, new[] { Save(false, 9), Save(true, 20) }, true, out recovered).Count,
                "An effect kept after a successful repeat save is a defect.");
            Assertions.True(TurnUndeadObserverRules.JudgeRepeats("lord", true, new[] { Save(false, 9), Save(false, 2) }, true, out recovered).Count == 0 && !recovered,
                "Failed repeat saves keep the effect.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeRepeats("lord", true, new[] { Save(false, 9) }, false, out recovered).Count,
                "Losing the effect without a successful save is a defect.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeRepeats("lord", true, new[] { Save(true, 18), Save(false, 2) }, false, out recovered).Count,
                "Saves after recovery are a defect.");
            Assertions.Equal(0, TurnUndeadObserverRules.JudgeRepeats("skeleton", false, new TurnSaveRecord[0], true, out recovered).Count,
                "A mindless unit keeps the effect without repeat saves.");
            Assertions.Equal(1, TurnUndeadObserverRules.JudgeRepeats("skeleton", false, new[] { Save(false, 4) }, true, out recovered).Count,
                "A mindless repeat save is a defect.");
        }

        internal static void MembershipIsExactPerIdentity()
        {
            var expected = new[] { "a", "b", "c" };
            Assertions.Equal(0, TurnUndeadObserverRules.MembershipProblems("list", expected, new[] { "c", "a", "b" }).Count,
                "Every identity once, in any order, passes.");
            List<string> duplicate = TurnUndeadObserverRules.MembershipProblems("list", expected, new[] { "a", "a", "c" });
            Assertions.True(duplicate.Count == 2 && duplicate.Any(p => p.Contains(" a ") && p.Contains("2 time")) &&
                duplicate.Any(p => p.Contains(" b ") && p.Contains("0 time")),
                "A duplicate standing in for a missing identity fails although the total count matches.");
            Assertions.Equal(1, TurnUndeadObserverRules.MembershipProblems("list", expected, new[] { "a", "b", "c", "d" }).Count,
                "An unexpected identity fails.");
            Assertions.Equal(3, TurnUndeadObserverRules.MembershipProblems("list", expected, new string[0]).Count,
                "An empty list fails for every identity.");
            string injected = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(Injected));
            Assertions.True(TurnUndeadObserverRules.ExactOnce(new[] { injected }, injected) == injected &&
                TurnUndeadObserverRules.ExactOnce(new[] { injected, "pause flag: InvalidOperationException: x" }, injected) == injected &&
                TurnUndeadObserverRules.ExactOnce(new[] { injected, injected }, injected) == null &&
                TurnUndeadObserverRules.ExactOnce(new[] { injected + " (and more)" }, injected) == null &&
                TurnUndeadObserverRules.ExactOnce(new[] { "child first-turn: release threw: InvalidOperationException: " + Injected }, injected) == null &&
                TurnUndeadObserverRules.ExactOnce(new string[0], injected) == null && TurnUndeadObserverRules.ExactOnce(new[] { injected }, null) == null,
                "Only the predetermined failure, occurring exactly once, can be consumed; a marker under another origin, extra text or a duplicate cannot.");
        }

        private const string Injected = "injected by abandon-interrupt";
        private const string Distinct = "distinct test cleanup failure (driver-recording check)";
        private const string Separate = "separate test cleanup failure (recording stop check)";
        private const string RecordingFirstOwner = "driver-interrupted-during-deferred-destruction";

        private static JToken Probes(string sessionPrefix)
        {
            JObject document = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "docs", "evidence", "turn-undead", "native-runs.json")));
            return document["runs"].Single(r => ((string)r["sessionId"]).StartsWith(sessionPrefix, StringComparison.Ordinal))["launches"][0]["probes"];
        }

        private static string ExpectedDistinct() => TurnUndeadObserverRules.ChildEntry(
            TurnUndeadObserverRules.WrappedKey(TurnUndeadObserverRules.DriverCaseOwner(true, Distinct, Injected), "interrupted"),
            TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(Distinct)));

        /// <summary>A child probe that ends at once and whose release reports exactly the given failures.</summary>
        private sealed class ReportingProbe : IOwnedProbe
        {
            private readonly string[] failures;
            internal ReportingProbe(IEnumerable<string> failures) { this.failures = failures.ToArray(); }
            public object Result { get { return null; } }
            public string Poll() { return string.Empty; }
            public CleanupReport Release(string testFailure)
            {
                var report = new CleanupReport();
                report.Attempted.Add("child release");
                report.Failures.AddRange(failures);
                return report;
            }
        }

        /// <summary>
        /// A wrapper whose Release is the Turn Undead probes' own forwarding: the "child probes" step forwards a held,
        /// unjudged outcome, then the ledger appends everything it recorded (TurnUndeadProbe.Release does the same).
        /// </summary>
        private sealed class WrapperProbe : IOwnedProbe
        {
            internal readonly ProbeFailureLedger Ledger = new ProbeFailureLedger();
            internal Action<ProbeFailureLedger> FinalRelease;
            public object Result { get { return null; } }
            public string Poll() { return null; }
            public CleanupReport Release(string testFailure)
            {
                var steps = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("child probes", () => Ledger.ForwardUnjudged()) };
                if (FinalRelease != null) steps.Add(new KeyValuePair<string, Action>("isolated CotW fixture", () => FinalRelease(Ledger)));
                return Ledger.Release(steps);
            }
        }

        private static string TryBegin(ProbeSlot slot)
        {
            try
            {
                slot.Begin("next probe", new ReportingProbe(new string[0]));
                slot.Terminate("next probe", "not run");
                return null;
            }
            catch (InvalidOperationException e) { return e.Message; }
        }

        /// <summary>
        /// One wrapped child through real slots: the child's slot ends with <paramref name="childFailures"/>; the wrapper
        /// holds the outcome, chooses what to consume (<paramref name="choose"/>), forwards through the ledger, and its own
        /// slot then ends. Returns the outer outcome; <paramref name="nextRefusal"/> is the outer slot's refusal (null: none).
        /// </summary>
        private static ProbeOutcome ThroughOuterSlot(string owner, string how, IList<string> childFailures,
            Func<IList<string>, string> choose, out string nextRefusal)
        {
            var outer = new ProbeSlot();
            var wrapper = new WrapperProbe();
            outer.Begin("wrapper", wrapper);
            var inner = new ProbeSlot();
            inner.Begin(owner, new ReportingProbe(childFailures));
            ProbeOutcome child = inner.Poll(owner);
            wrapper.Ledger.Hold(child, how);
            wrapper.Ledger.RecordWrapped(child, how, choose(child.Cleanup.Failures));
            ProbeOutcome outcome = outer.Terminate("wrapper", string.Empty);
            nextRefusal = TryBegin(outer);
            return outcome;
        }

        private static bool Refused(string refusal) => refusal != null && refusal.Contains("isolation was not restored");

        /// <summary>
        /// R7-F1: the two mixed-failure controls cross the actual boundary. Child failures (the identified controlled fault
        /// plus an independent one) go through ControlledFaultVerdict and the probes' own forwarding (ProbeFailureLedger)
        /// into the wrapper's returned outer CleanupReport, and the outer ProbeSlot refuses the next probe. Inputs come
        /// from retained rows: the 190344Z residual-brain failure verbatim, and the 190101Z withheld object's identity
        /// (its observation is rebuilt in the current per-object format), so no donor is destroyed and no real brain is
        /// left off. The controlled fault alone, recovered, is consumed and the outer slot
        /// stays reusable; an outcome held but never judged is forwarded whole.
        /// </summary>
        internal static void MixedFailuresReachTheOuterSlot()
        {
            JToken brainRow = Probes("20261128T190344Z")["abandon-interrupt-recording-observed-stop"]["abandonInterruptRecordingObservedStop"];
            JToken heldRow = Probes("20261128T190101Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"]["withheldObject"];
            string unit = (string)brainRow["residualUnit"];
            string brainExpected = TurnUndeadObserverRules.ObservedPrefix + RecordingFirstOwner + ": silenced brain of " + unit + " not restored";
            Assertions.True(brainRow["cleanupFailures"].Count() == 1 && (string)brainRow["cleanupFailures"][0] == brainExpected,
                "The retained 190344Z row carries exactly the identified residual-brain fault built from its unit.");
            string target = (string)heldRow["target"];
            Assertions.True(!string.IsNullOrEmpty(target), "The retained 190101Z row names its withheld object.");
            string heldExpected = TurnUndeadObserverRules.ObservedPrefix + "healthy: " + TurnUndeadObserverRules.NotReleased("private object " + target, null);

            foreach (var control in new[]
            {
                new { Owner = "recording-with-residual-brain", Expected = brainExpected,
                      Independent = TurnUndeadObserverRules.ObservedPrefix + RecordingFirstOwner + ": silenced brain of 00000000-0000-0000-0000-second-residual not restored" },
                new { Owner = "registration-withheldObject", Expected = heldExpected,
                      Independent = TurnUndeadObserverRules.ObservedPrefix + "healthy: 1 donor component(s) destroyed" },
            })
            {
                List<string> verdict = null;
                string consumed = null, refusal;
                Func<IList<string>, string> judge = failures =>
                {
                    verdict = TurnUndeadObserverRules.ControlledFaultVerdict(control.Owner, failures, control.Expected, true, out consumed);
                    return consumed;
                };
                ProbeOutcome mixed = ThroughOuterSlot(control.Owner, control.Owner, new[] { control.Expected, control.Independent }, judge, out refusal);
                string forwardedIndependent = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey(control.Owner, control.Owner), control.Independent);
                string forwardedControlled = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey(control.Owner, control.Owner), control.Expected);
                Assertions.True(consumed == null && verdict.Any(v => v.Contains("independent cleanup failure")) &&
                    mixed.Cleanup.Failures.Count(f => f == forwardedIndependent) == 1 && mixed.Cleanup.Failures.Count(f => f == forwardedControlled) == 1 &&
                    !mixed.IsolationRestored && Refused(refusal),
                    control.Owner + ": the independent failure reaches the outer cleanup report, isolation is unrestored and the outer slot refuses reuse: " +
                    string.Join("; ", mixed.Cleanup.Failures.ToArray()) + " / " + refusal);

                ProbeOutcome clean = ThroughOuterSlot(control.Owner, control.Owner, new[] { control.Expected }, judge, out refusal);
                Assertions.True(consumed == control.Expected && clean.Cleanup.Failures.Count == 0 && clean.IsolationRestored && refusal == null,
                    control.Owner + ": the identified fault alone, recovered, is consumed once and the outer slot stays reusable.");

                var outer = new ProbeSlot();
                var wrapper = new WrapperProbe();
                outer.Begin("wrapper", wrapper);
                var inner = new ProbeSlot();
                inner.Begin(control.Owner, new ReportingProbe(new[] { control.Expected }));
                wrapper.Ledger.Hold(inner.Poll(control.Owner), control.Owner);
                ProbeOutcome unjudged = outer.Terminate("wrapper", "ended before judging its child");
                Assertions.True(unjudged.Cleanup.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey(control.Owner, control.Owner + " (unjudged)"), control.Expected) }) &&
                    Refused(TryBegin(outer)), control.Owner + ": an outcome held but never judged is forwarded whole and the outer slot refuses reuse.");
            }
        }

        /// <summary>
        /// R8-F1: both older drivers consume only their predetermined failure, by exact equality, once. Replayed from the
        /// retained 190344Z injected (abandon-interrupt) and distinct (abandon-interrupt-recording) rows through the
        /// drivers' consumption (ExactOnce), the forwarding ledger and real slots: each original entry is consumed once and
        /// the outer slot stays reusable; the same entry under the "release threw" origin, with extra text, duplicated, or
        /// beside an independent failure survives into the outer report and stops reuse. The failure builders match what
        /// ProbeCleanup.RunAll actually records.
        /// </summary>
        internal static void DriverConsumptionIsExactThroughTheOuterSlot()
        {
            CleanupReport injectedStep = ProbeCleanup.RunAll(new[] { new KeyValuePair<string, Action>(TurnUndeadObserverRules.InjectedStep, () => { throw new InvalidOperationException(Injected); }) });
            Assertions.True(injectedStep.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.InjectedFailure(Injected) }),
                "The injected-failure builder matches ProbeCleanup.RunAll's record of the injected release step.");
            JToken vanilla = Probes("20261128T190344Z");
            string expectedInjected = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(Injected));
            string expectedDistinct = ExpectedDistinct();
            var drivers = new[]
            {
                new { Name = "abandon-interrupt", Expected = expectedInjected, How = "interrupted",
                      Rows = vanilla["abandon-interrupt"]["abandonInterrupt"].Where(r => ((string)r["case"]).EndsWith("-injected", StringComparison.Ordinal)).ToList() },
                new { Name = "abandon-interrupt-recording", Expected = expectedDistinct, How = RecordingFirstOwner,
                      Rows = vanilla["abandon-interrupt-recording"]["abandonInterruptRecording"].ToList() },
            };
            foreach (var driver in drivers)
            {
                Assertions.True(driver.Rows.Count == 2, driver.Name + ": two retained rows.");
                foreach (JToken row in driver.Rows)
                {
                    List<string> retained = row["cleanupFailures"].Select(v => (string)v).ToList();
                    Assertions.True(retained.Count == 1 && retained[0] == driver.Expected,
                        driver.Name + " " + row["case"] + ": the retained entry is exactly the predetermined failure: " + string.Join("; ", retained.ToArray()));
                    Func<IList<string>, string> consume = failures => TurnUndeadObserverRules.ExactOnce(failures, driver.Expected);
                    string refusal;
                    ProbeOutcome original = ThroughOuterSlot("case", driver.How, retained, consume, out refusal);
                    Assertions.True(original.Cleanup.Failures.Count == 0 && original.IsolationRestored && refusal == null,
                        driver.Name + " " + row["case"] + ": the original entry is consumed once and the outer slot stays reusable.");
                    string releaseThrew = retained[0].Replace("injected test failure: ", "release threw: ");
                    Assertions.True(releaseThrew != retained[0], driver.Name + ": the origin replacement applies.");
                    foreach (var variant in new[]
                    {
                        new { Label = "release threw", Failures = new[] { releaseThrew }, Survivors = new[] { releaseThrew } },
                        new { Label = "extra text", Failures = new[] { retained[0] + " (and more)" }, Survivors = new[] { retained[0] + " (and more)" } },
                        new { Label = "duplicated", Failures = new[] { retained[0], retained[0] }, Survivors = new[] { retained[0], retained[0] } },
                        new { Label = "beside an independent failure", Failures = new[] { retained[0], "pause flag: InvalidOperationException: pause not restored" },
                              Survivors = new[] { "pause flag: InvalidOperationException: pause not restored" } },
                    })
                    {
                        ProbeOutcome outcome = ThroughOuterSlot("case", driver.How, variant.Failures, consume, out refusal);
                        List<string> expectedOuter = variant.Survivors.Select(s => TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey("case", driver.How), s)).ToList();
                        Assertions.True(outcome.Cleanup.Failures.SequenceEqual(expectedOuter) && !outcome.IsolationRestored && Refused(refusal),
                            driver.Name + " " + row["case"] + " " + variant.Label + ": the unexpected entry survives into the outer report and stops reuse: " +
                            string.Join("; ", outcome.Cleanup.Failures.ToArray()));
                    }
                }
            }
        }

        /// <summary>
        /// R9-F2: a driver holds its child's outcome across the recovery wait and consumes the predetermined failure only
        /// after verifying recovery. With the retained 190344Z injected row through the ledger and real slots: a driver
        /// ended during the wait forwards the original entry whole (unjudged) and the outer slot refuses reuse; verified
        /// recovery consumes it once and the outer slot stays reusable; an unverified recovery (a surviving unit or brain)
        /// consumes nothing and suppresses the next deliberate fault.
        /// </summary>
        internal static void DriversConsumeOnlyAfterVerifiedRecovery()
        {
            JToken row = Probes("20261128T190344Z")["abandon-interrupt"]["abandonInterrupt"].Single(r => (string)r["case"] == "abandon-interrupted-injected");
            List<string> retained = row["cleanupFailures"].Select(v => (string)v).ToList();
            string expected = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(Injected));
            Assertions.True(retained.Count == 1 && retained[0] == expected, "The retained injected row carries exactly the predetermined failure.");

            var outer = new ProbeSlot();
            var wrapper = new WrapperProbe();
            outer.Begin("driver", wrapper);
            var inner = new ProbeSlot();
            inner.Begin("abandon-interrupted-injected", new ReportingProbe(retained));
            wrapper.Ledger.Hold(inner.Poll("abandon-interrupted-injected"), "interrupted");
            ProbeOutcome endedDuringWait = outer.Terminate("driver", "ended during the recovery wait");
            Assertions.True(endedDuringWait.Cleanup.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey("abandon-interrupted-injected", "interrupted (unjudged)"), expected) }) &&
                !endedDuringWait.IsolationRestored && Refused(TryBegin(outer)),
                "A driver ended during its recovery wait forwards the original entry whole and the outer slot refuses reuse.");

            string refusal;
            ProbeOutcome verified = ThroughOuterSlot("abandon-interrupted-injected", "interrupted", retained,
                failures => TurnUndeadObserverRules.ConsumeAfterRecovery(failures, expected, true), out refusal);
            Assertions.True(verified.Cleanup.Failures.Count == 0 && verified.IsolationRestored && refusal == null,
                "After verified recovery the predetermined entry is consumed once and the outer slot stays reusable.");
            ProbeOutcome unverified = ThroughOuterSlot("abandon-interrupted-injected", "interrupted", retained,
                failures => TurnUndeadObserverRules.ConsumeAfterRecovery(failures, expected, false), out refusal);
            Assertions.True(unverified.Cleanup.Failures.Count == 1 && !unverified.IsolationRestored && Refused(refusal),
                "Without verified recovery nothing is consumed: the entry reaches the outer report and stops reuse.");
            Assertions.True(TurnUndeadObserverRules.MayInjectControlledFault(true, false) && !TurnUndeadObserverRules.MayInjectControlledFault(false, false) &&
                !TurnUndeadObserverRules.MayInjectControlledFault(true, true),
                "A surviving unit or brain (recovery not verified), or a stop, suppresses the next deliberate fault.");
            Assertions.True(TurnUndeadObserverRules.UnitRemovalUnconfirmed("u1") == "unit u1: removal not confirmed at release (destruction requested; no owner waits for it)",
                "A unit whose removal no owner waits to confirm is reported by identity.");
        }

        /// <summary>
        /// R9-F2 (round 10): recovery is decided from the liveness of the units the driver waited for, not from whether a
        /// failure was newly reported. Replay of the retained 190344Z completed-injected case with one surviving unit the
        /// child had already reported (so no new observation and no hand-over): spawnedRemaining 1 makes recovery
        /// unverified, nothing is consumed, and both the injected entry and the survivor failure reach the outer slot,
        /// which refuses reuse. The healthy case (no unit remaining) consumes the injected entry once.
        /// </summary>
        internal static void ReportedSurvivorBlocksConsumption()
        {
            JToken row = Probes("20261128T190344Z")["abandon-interrupt"]["abandonInterrupt"].Single(r => (string)r["case"] == "abandon-completed-injected");
            List<string> retained = row["cleanupFailures"].Select(v => (string)v).ToList();
            string expected = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.NestedMode, TurnUndeadObserverRules.InjectedFailure(Injected));
            Assertions.True(retained.Count == 1 && retained[0] == expected && (int)row["spawnedRemaining"] == 0,
                "The retained completed-injected row carries exactly the injected entry, with no unit remaining.");
            string survivor = TurnUndeadObserverRules.ObservedPrefix + "abandon: spawned unit 00000000-0000-0000-0000-survivor not removed";
            var withSurvivor = new List<string>(retained) { survivor };
            int spawnedRemaining = 1, newObservations = 0;
            bool recovery = TurnUndeadObserverRules.RecoveryVerified(true, 0, false, spawnedRemaining, newObservations);
            Assertions.True(!recovery, "An already-reported surviving unit (spawnedRemaining 1, no new observation) means recovery is not verified.");
            string refusal;
            ProbeOutcome outcome = ThroughOuterSlot("abandon-completed-injected", "completed", withSurvivor,
                failures => TurnUndeadObserverRules.ConsumeAfterRecovery(failures, expected, recovery), out refusal);
            string key = TurnUndeadObserverRules.WrappedKey("abandon-completed-injected", "completed");
            Assertions.True(outcome.Cleanup.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.ChildEntry(key, expected), TurnUndeadObserverRules.ChildEntry(key, survivor) }) &&
                !outcome.IsolationRestored && Refused(refusal),
                "Nothing is consumed; the injected entry and the survivor failure both reach the outer slot, which refuses reuse: " + string.Join("; ", outcome.Cleanup.Failures.ToArray()));
            bool healthy = TurnUndeadObserverRules.RecoveryVerified(true, 0, false, 0, 0);
            ProbeOutcome clean = ThroughOuterSlot("abandon-completed-injected", "completed", retained,
                failures => TurnUndeadObserverRules.ConsumeAfterRecovery(failures, expected, healthy), out refusal);
            Assertions.True(healthy && clean.Cleanup.Failures.Count == 0 && clean.IsolationRestored && refusal == null,
                "With every unit removed the injected entry is consumed once and the outer slot stays reusable.");
            Assertions.True(!TurnUndeadObserverRules.RecoveryVerified(false, 0, false, 0, 0) && !TurnUndeadObserverRules.RecoveryVerified(true, 1, false, 0, 0) &&
                !TurnUndeadObserverRules.RecoveryVerified(true, 0, true, 0, 0) && !TurnUndeadObserverRules.RecoveryVerified(true, 0, false, 0, 1),
                "A pause flag not restored, a brain still off, an open subscription or a new observation each mean not recovered.");
        }

        /// <summary>
        /// R10-F1: unit removal (RequestRemovals, used by every Turn Undead removal path) guards each unit's deregistration
        /// and destruction request separately and keeps going. With two targets whose first deregistration throws, the
        /// first unit's identified failure is kept, its destruction is still requested (it stays owned as pending) and
        /// the second is attempted; with a throwing destruction request the first stays in the spawned list, owned.
        /// Through the ledger and a real slot the identified failure is the probe's cleanup failure and reuse is refused.
        /// </summary>
        internal static void UnitRemovalIsGuardedPerUnit()
        {
            foreach (string part in new[] { "deregistration", "destruction" })
            {
                var first = new Target { Name = "unit A" };
                var second = new Target { Name = "unit B" };
                var spawned = new List<Target> { first, second };
                var pending = new List<Target>();
                var destroyRequested = new List<Target>();
                List<string> failures = null;
                var wrapper = new WrapperProbe { FinalRelease = ledger =>
                {
                    failures = TurnUndeadObserverRules.RequestRemovals(spawned, pending, t => t.Name,
                        t => { if (part == "deregistration" && ReferenceEquals(t, first)) throw new InvalidOperationException("awake deregistration failed"); },
                        t => { if (part == "destruction" && ReferenceEquals(t, first)) throw new InvalidOperationException("destroy refused"); destroyRequested.Add(t); });
                    ledger.ReleaseFailures("disposable units", failures);
                } };
                var slot = new ProbeSlot();
                slot.Begin("units-" + part, wrapper);
                ProbeOutcome outcome = slot.Terminate("units-" + part, string.Empty);
                string expected = part == "deregistration" ? "unit A: deregistration threw InvalidOperationException: awake deregistration failed"
                    : "unit A: destruction request threw InvalidOperationException: destroy refused";
                Assertions.True(failures.SequenceEqual(new[] { expected }) && destroyRequested.Contains(second) && pending.Contains(second),
                    part + ": the first unit's identified failure is kept and the second unit's destruction is still requested.");
                if (part == "deregistration")
                    Assertions.True(destroyRequested.Contains(first) && pending.Contains(first) && spawned.Count == 0,
                        "A failed deregistration does not skip the unit's destruction request; it stays owned as pending.");
                else
                    Assertions.True(!pending.Contains(first) && spawned.Count == 1 && ReferenceEquals(spawned[0], first),
                        "A failed destruction request keeps the unit in the spawned list, still owned.");
                Assertions.True(outcome.Cleanup.Failures.SequenceEqual(new[] { "disposable units: " + expected }) && !outcome.IsolationRestored && Refused(TryBegin(slot)),
                    part + ": the identified failure reaches the cleanup report and the slot refuses reuse.");
            }
        }

        private sealed class ThrowingHandle : IDisposable
        {
            public void Dispose() { throw new InvalidOperationException("trace disposal failed"); }
        }

        /// <summary>
        /// R11-F3: a released probe whose trace disposal throws keeps its handle (ReleaseHandle, the probes' "rule trace"
        /// step) and the step's failure is recorded; the driver judges recovery from that retained handle. Replay of the
        /// retained 190344Z recording row with that failure added: recovery is not verified, nothing is consumed, both
        /// the expected marker and the disposal failure reach the outer slot, which refuses reuse. With every handle
        /// closed, the expected entry is consumed once.
        /// </summary>
        internal static void OpenSubscriptionBlocksConsumption()
        {
            IDisposable handle = new ThrowingHandle();
            CleanupReport trace = ProbeCleanup.RunAll(new[] { new KeyValuePair<string, Action>("rule trace", () => TurnUndeadObserverRules.ReleaseHandle(ref handle)) });
            string disposal = TurnUndeadObserverRules.StepFailure("rule trace", "InvalidOperationException", "trace disposal failed");
            Assertions.True(handle != null && trace.Failures.SequenceEqual(new[] { disposal }),
                "A throwing trace disposal keeps the handle and records the step failure.");
            JToken row = Probes("20261128T190344Z")["abandon-interrupt-recording"]["abandonInterruptRecording"].First();
            List<string> retained = row["cleanupFailures"].Select(v => (string)v).ToList();
            string expected = ExpectedDistinct();
            Assertions.True(retained.Count == 1 && retained[0] == expected, "The retained recording row carries exactly the expected distinct failure.");
            var failures = new List<string>(retained) { disposal };
            bool recovery = TurnUndeadObserverRules.RecoveryVerified(true, 0, handle != null, 0, 0);
            string refusal;
            ProbeOutcome outcome = ThroughOuterSlot("case", RecordingFirstOwner, failures,
                f => TurnUndeadObserverRules.ConsumeAfterRecovery(f, expected, recovery), out refusal);
            string key = TurnUndeadObserverRules.WrappedKey("case", RecordingFirstOwner);
            Assertions.True(!recovery && outcome.Cleanup.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.ChildEntry(key, expected), TurnUndeadObserverRules.ChildEntry(key, disposal) }) &&
                !outcome.IsolationRestored && Refused(refusal),
                "With a retained subscription handle recovery is not verified, nothing is consumed, both failures reach the outer slot and reuse is refused.");
            IDisposable closed = new System.IO.MemoryStream();
            TurnUndeadObserverRules.ReleaseHandle(ref closed);
            ProbeOutcome clean = ThroughOuterSlot("case", RecordingFirstOwner, retained,
                f => TurnUndeadObserverRules.ConsumeAfterRecovery(f, expected, TurnUndeadObserverRules.RecoveryVerified(true, 0, closed != null, 0, 0)), out refusal);
            Assertions.True(closed == null && clean.Cleanup.Failures.Count == 0 && clean.IsolationRestored && refusal == null,
                "With every handle closed the expected entry is consumed once and the outer slot stays reusable.");
        }

        /// <summary>Replay the retained native mixed-failure row through the wrapper's verdict and ledger.</summary>
        internal static void MultipleControlledFaultsAreJudgedTogether()
        {
            const string Owner = "registration-preexistingWithForeignExtra";
            JToken row = Probes("20261129T031618Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"]["preexistingWithForeignExtra"];
            string calculator = (string)row["expectedFault"];
            string[] expected = row["expectedFaults"].Values<string>().ToArray();
            string extra = expected.Single(fault => fault != calculator);
            string[] retained = row["cleanupFailures"].Values<string>().ToArray();
            bool recovered = (bool)row["targetRecovered"] && (bool)row["keptByChild"];
            Assertions.True(recovered && retained.SequenceEqual(expected) &&
                calculator.Contains("entry: calculator instance") && extra.Contains("entry: extra-route object"),
                "The retained result reports both identified faults and verifies recovery.");

            var outer = new ProbeSlot();
            var wrapper = new WrapperProbe();
            outer.Begin("wrapper", wrapper);
            var inner = new ProbeSlot();
            inner.Begin(Owner, new ReportingProbe(retained));
            ProbeOutcome child = inner.Poll(Owner);
            wrapper.Ledger.Hold(child, Owner);
            List<string> firstOnly = TurnUndeadObserverRules.ControlledFaultsVerdict(Owner, child.Cleanup.Failures,
                new[] { calculator }, recovered, out List<string> consumed);
            wrapper.Ledger.RecordWrappedAll(child, Owner, consumed);
            ProbeOutcome forwarded = outer.Terminate("wrapper", string.Empty);
            string key = TurnUndeadObserverRules.WrappedKey(Owner, Owner);
            Assertions.True(consumed.Count == 0 && firstOnly.SequenceEqual(new[] { Owner + ": independent cleanup failure: " + extra }) &&
                forwarded.Cleanup.Failures.SequenceEqual(retained.Select(fault => TurnUndeadObserverRules.ChildEntry(key, fault))) &&
                !forwarded.IsolationRestored && Refused(TryBegin(outer)),
                "The independent foreign object's exact failure reaches the outer cleanup report, and that slot refuses the next probe.");

            var both = TurnUndeadObserverRules.ControlledFaultsVerdict(Owner, retained, expected, recovered, out consumed);
            Assertions.True(both.Count == 0 && consumed.SequenceEqual(expected), "Both identified faults, each once and recovered, can be consumed.");
            var missing = TurnUndeadObserverRules.ControlledFaultsVerdict(Owner, new[] { calculator }, expected, recovered, out consumed);
            Assertions.True(consumed.Count == 0 && missing.Any(problem => problem.Contains("appears 0 times")), "A missing expected fault consumes nothing.");
        }

        internal static void RegistrationLocalizationCollisionsAreRecoveryFailures()
        {
            const string core = "InvalidOperationException: Localization key collision for 'KMG.TurnUndead.Cleric.Name'.";
            const string optional = "drift: InvalidOperationException: Localization key collision for 'KMG.TurnUndead.PaladinExtra.Name'.";
            foreach (string failure in new[] { core, optional })
            {
                string observation = TurnUndeadObserverRules.RegistrationLocalizationCollision("healthy",
                    failure == core ? core : null, failure == optional ? optional : null);
                string expected = "healthy: " + (failure == core ? "core registration " : "paladin extra-route ") + "localization collision: " + failure;
                var probe = new WrapperProbe { FinalRelease = ledger => ledger.Observe(observation) };
                var slot = new ProbeSlot();
                slot.Begin("registration", probe);
                ProbeOutcome outcome = slot.Terminate("registration", string.Empty);
                Assertions.True(observation == expected &&
                    outcome.Cleanup.Failures.SequenceEqual(new[] { TurnUndeadObserverRules.ObservedPrefix + expected }) &&
                    !outcome.IsolationRestored && Refused(TryBegin(slot)),
                    "The core exception and the optional fallback both reach the cleanup report and prevent reuse.");
            }
            const string registryCollision = "InvalidOperationException: Blueprint GUID collision.";
            foreach (string status in new[] { null, "present", "absent", "drift: " + registryCollision })
                Assertions.True(TurnUndeadObserverRules.RegistrationLocalizationCollision("registryCollision", registryCollision, status) == null,
                    "Normal optional-route outcomes and private registry collisions stay distinct from localization collisions.");
        }

        internal static void RetainedPaladinCollisionKeepsIndependentTestFailures()
        {
            JToken row = Probes("20261129T183325Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"]
                ["negativeControls"]["paladinExtraTextCollision"];
            var registration = (JObject)row["registration"];
            string[] cleanup = row["cleanupFailures"].Values<string>().ToArray();
            string observation = "healthy: paladin extra-route localization collision: " + (string)registration["extraRouteStatus"];
            Assertions.True(cleanup.SequenceEqual(new[] { TurnUndeadObserverRules.ObservedPrefix + observation }),
                "The retained optional factory powered the expected single collision report.");
            string[] oldTestProblems = ((string)row["testFailure"]).Split(new[] { " | " }, StringSplitOptions.None);
            var oldRow = (JObject)registration.DeepClone();
            oldRow.Remove("turnObjectsOutsideResult"); // this census was appended after the preserved 183325Z message
            var expected = new[] { observation, "healthy: the extra route was not registered with the paladin route's progression: " +
                oldRow.ToString(Newtonsoft.Json.Formatting.None) };
            Assertions.True(oldTestProblems.SequenceEqual(expected), "The retained child verdict contains only the planned diagnostic and its former duplicate assertion.");
            var actions = ((JObject)registration["coreActions"]).Properties().Select(prop => (string)prop.Value);
            Func<IList<string>, string, List<string>> judge = (testProblems, progression) =>
                TurnUndeadObserverRules.RegistrationCollisionTestFailures(testProblems, expected, true, (string)registration["feat"],
                    (string)registration["fleeing"], actions, progression);
            string recordedProgression = (string)registration["dcSummary"];
            Assertions.True(judge(oldTestProblems, recordedProgression).Count == 0, "The actual retained registration passes.");
            string fallback = recordedProgression.Replace("cleric:progression", "cleric:fallback");
            List<string> independent = judge(oldTestProblems, fallback);
            Assertions.True(independent.Count == 1 && independent[0].Contains("cleric:fallback"),
                "An independent core progression failure reaches the enclosing test verdict with the same cleanup observations.");
            const string other = "an independent child assertion";
            Assertions.True(judge(oldTestProblems.Concat(new[] { other }).ToArray(), recordedProgression).SequenceEqual(new[] { other }),
                "A child assertion outside the planned collision survives the enclosing verdict.");
            var cleanupVerdict = TurnUndeadObserverRules.ControlledFaultsVerdict("retained", cleanup, cleanup, true, out List<string> consumed);
            Assertions.True(cleanupVerdict.Count == 0 && consumed.SequenceEqual(cleanup),
                "The expected cleanup observation can still be consumed separately from test failure.");
        }

        internal static void RetainedLateBaselineKeepsCalculatorAssertion()
        {
            const string owner = "negative-registration-lateUnreadablePack";
            const string key = "KMG.TurnUndead.PaladinExtra.Name";
            const string missing = "healthy: localization baseline CurrentPack is unreadable for " + key;
            const string collision = "healthy: paladin extra-route localization collision: drift: InvalidOperationException: Localization key collision for '" + key + "'.";
            const string calculator = "a healthy cleric donor did not keep its CotW channel progression";
            JToken row = Probes("20261129T185835Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"]
                ["negativeControls"]["lateUnreadablePack"];
            JToken wrapper = row["wrapper"];
            string[] cleanup = row["cleanupFailures"].Values<string>().ToArray();
            string refusal = (string)row["nextProbeRefusal"];
            string[] originalChild = ((string)wrapper["testFailure"]).Split(new[] { " | " }, StringSplitOptions.None);
            string[] originalWrapper = ((string)row["testFailure"]).Split(new[] { " | " }, StringSplitOptions.None);
            string planned = TurnUndeadObserverRules.ObservedPrefix + collision;
            string[] observations = { missing };
            Func<IList<string>, IList<string>, List<string>> judge = (child, enclosing) =>
            {
                var forwarded = TurnUndeadObserverRules.LateBaselineTestFailures(owner, child, observations, planned, false);
                return TurnUndeadObserverRules.LateBaselineTestFailures(owner, enclosing.Concat(forwarded).ToArray(), observations, planned, true);
            };
            Assertions.True(Refused(refusal) && cleanup.Length == 1 && cleanup[0].Contains(missing),
                "The retained cleanup report names the unreadable late pack and refused slot reuse.");
            Assertions.True(judge(originalChild, originalWrapper).Count == 0, "The retained late-baseline row passes.");
            Assertions.True(judge(originalChild.Concat(new[] { calculator }).ToArray(), originalWrapper).SequenceEqual(new[] { calculator }),
                "An independent calculator assertion reaches the enclosing verdict with the same cleanup and refusal.");
            Assertions.True(judge(originalChild, originalWrapper.Concat(new[] { calculator }).ToArray()).SequenceEqual(new[] { calculator }),
                "An independent assertion at the enclosing boundary also survives.");
        }

        private sealed class Target
        {
            internal string Name;
            internal bool Live = true;
        }

        /// <summary>
        /// Rule C: the final release (ReleaseOwned, used by every Turn Undead release step) attempts every owned item,
        /// checks each item's required result afterwards and reports each item still held once, with the exception if its
        /// attempt threw; later items are still attempted. With two targets whose first attempt throws, or returns
        /// leaving it live, the second is released and the first is identified, retained and reported; through the
        /// ledger and a real slot that entry is the probe's cleanup failure and reuse is refused; once recovered, a
        /// second release reports nothing.
        /// </summary>
        internal static void FinalReleaseChecksEveryItem()
        {
            const string Fault = "controlled destroy failure (fixture release check)";
            foreach (string kind in new[] { "throwing", "returning" })
            {
                var first = new Target { Name = "ReleaseFaultFirst" };
                var second = new Target { Name = "ReleaseFaultSecond" };
                var owned = new List<Target> { first, second };
                Action<Target> attempt = t =>
                {
                    if (ReferenceEquals(t, first) && kind == "throwing") throw new InvalidOperationException(Fault);
                    if (ReferenceEquals(t, first)) return;
                    t.Live = false;
                };
                var wrapper = new WrapperProbe { FinalRelease = ledger => ledger.ReleaseFailures("isolated CotW fixture",
                    TurnUndeadObserverRules.ReleaseOwned(owned, t => t.Name, attempt, t => !t.Live)) };
                var slot = new ProbeSlot();
                slot.Begin("fixture-release-" + kind, wrapper);
                ProbeOutcome outcome = slot.Terminate("fixture-release-" + kind, string.Empty);
                string expected = "isolated CotW fixture: " + TurnUndeadObserverRules.NotReleased("ReleaseFaultFirst", kind == "throwing" ? "InvalidOperationException: " + Fault : null);
                Assertions.True(!second.Live && first.Live && owned.Count == 1 && ReferenceEquals(owned[0], first),
                    kind + ": the second target is released after the first one's failed attempt; the first stays owned.");
                Assertions.True(outcome.Cleanup.Failures.SequenceEqual(new[] { expected }) && !outcome.IsolationRestored && Refused(TryBegin(slot)),
                    kind + ": exactly one entry identifies the survivor (with the exception when one was thrown) and the slot refuses reuse: " +
                    string.Join("; ", outcome.Cleanup.Failures.ToArray()));
                first.Live = false; // recovered by its owner
                Assertions.True(TurnUndeadObserverRules.ReleaseOwned(owned, t => t.Name, t => { }, t => !t.Live).Count == 0 && owned.Count == 0,
                    kind + ": after recovery the retained item leaves ownership with nothing reported.");
            }
            // Two survivors, one throwing and one returning: two distinct entries, each naming its own item.
            var a = new Target { Name = "A" };
            var b = new Target { Name = "B" };
            var c = new Target { Name = "C" };
            var three = new List<Target> { a, b, c };
            List<string> two = TurnUndeadObserverRules.ReleaseOwned(three, t => t.Name, t =>
            {
                if (ReferenceEquals(t, a)) throw new InvalidOperationException("a failed");
                if (ReferenceEquals(t, b)) return;
                t.Live = false;
            }, t => !t.Live);
            Assertions.True(two.SequenceEqual(new[] { TurnUndeadObserverRules.NotReleased("A", "InvalidOperationException: a failed"), TurnUndeadObserverRules.NotReleased("B", null) }) &&
                three.Count == 2 && ReferenceEquals(three[0], a) && ReferenceEquals(three[1], b) && !c.Live,
                "Failures concerning different items stay distinct entries; both survivors stay owned and the third is released.");
            var destroyedButThrew = new Target { Name = "DestroyedButThrew" };
            var list = new List<Target> { destroyedButThrew };
            List<string> failures = TurnUndeadObserverRules.ReleaseOwned(list, t => t.Name, t => { t.Live = false; throw new InvalidOperationException("late"); }, t => !t.Live);
            Assertions.True(list.Count == 0 && failures.SequenceEqual(new[] { "DestroyedButThrew: released, but its release threw InvalidOperationException: late" }),
                "An item released despite an exception leaves ownership and its exception is still reported.");
        }

        /// <summary>
        /// Run 20261128T115155Z failed under the old reader because the zombie lord's second repeat save rolled a natural
        /// 20 and correctly ended its effect. Its retained verdict stays FAIL; the current reader judges the same trace as
        /// valid early recovery.
        /// </summary>
        internal static void RetainedEarlyRecoveryTraceIsRecovery()
        {
            JObject document = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "docs", "evidence", "turn-undead", "native-runs.json")));
            JToken run = document["runs"].Single(r => ((string)r["sessionId"]).StartsWith("20261128T115155Z", StringComparison.Ordinal));
            JToken launch = run["launches"][0];
            Assertions.True((string)run["status"] == "FAIL" && (string)launch["verdict"] == "FAIL",
                "The retained verdict of 115155Z stays FAIL.");
            JToken rounds = launch["probes"]["first-turn"]["rounds"];
            List<TurnSaveRecord> repeats = rounds["lordRepeatSaves"].Select(s =>
                new TurnSaveRecord((string)s["type"], (int)s["dc"], (bool)s["passed"], (int?)s["natural"])).ToList();
            bool recovered;
            List<string> problems = TurnUndeadObserverRules.JudgeRepeats("zombie lord", true, repeats, (bool)rounds["lordFleeingAtEnd"], out recovered);
            Assertions.True(problems.Count == 0 && recovered && repeats.Count == 2 && repeats[1].Passed && repeats[1].Natural == 20,
                "The 115155Z repeat saves (a failure, then a natural 20 that ended the effect) are recovery: " + string.Join("; ", problems.ToArray()));
        }

        /// <summary>
        /// The recording stop check's verdict, by exact text built in advance, applied to the retained 172931Z result:
        /// the recorded fields pass; the same fields with the first case's distinct failure deleted or moved under the
        /// "release threw" origin, with an unrelated child assertion beside the intended stop, or with the outer
        /// separate failure carrying extra text, fail.
        /// </summary>
        internal static void RetainedStopCheckAndCounterexamples()
        {
            JToken stop = Probes("20261128T172931Z")["abandon-interrupt-recording-stop"]["abandonInterruptRecordingStop"];
            JToken first = stop["firstCase"];
            string separateInCase = TurnUndeadObserverRules.InjectedFailure(Separate);
            string separateOuter = TurnUndeadObserverRules.ChildEntry(TurnUndeadObserverRules.WrappedKey(RecordingFirstOwner, RecordingFirstOwner), separateInCase);
            List<string> childProblems = ((string)stop["testFailure"]).Split(new[] { " | " }, StringSplitOptions.None).ToList();
            List<string> firstFailures = first["cleanupFailures"].Select(value => (string)value).ToList();
            List<string> outer = stop["cleanupFailures"].Select(value => (string)value).ToList();
            Func<IList<string>, IList<string>, IList<string>, List<string>> judge = (problems, failures, outerFailures) => TurnUndeadObserverRules.StopCheckProblems(
                (int)stop["outerCasesStarted"], (int)stop["outerCaseRows"], (bool)stop["stoppedOnCleanupFailure"], problems, failures, outerFailures,
                (bool)stop["isolationRestored"], (string)stop["nextProbeRefusal"], (bool)first["interruptedDuringDeferredDestruction"],
                (int)first["pendingDestructionAtInterruption"], (int)first["spawnedRemaining"], ExpectedDistinct(), separateInCase, separateOuter);
            List<string> retained = judge(childProblems, firstFailures, outer);
            Assertions.True(retained.Count == 0, "The retained 172931Z stop check passes: " + string.Join("; ", retained.ToArray()));
            List<string> withoutDistinct = judge(childProblems, firstFailures.Where(f => f != ExpectedDistinct()).ToList(), outer);
            Assertions.True(withoutDistinct.Any(p => p.Contains("distinct and the separate")),
                "Deleting the first case's distinct failure fails the stop check.");
            List<string> movedDistinct = judge(childProblems, firstFailures.Select(f => f == ExpectedDistinct() ? f.Replace("injected test failure: ", "release threw: ") : f).ToList(), outer);
            Assertions.True(movedDistinct.Any(p => p.Contains("distinct and the separate")),
                "The distinct marker under the release-threw origin is not the distinct failure.");
            List<string> extraAssertion = judge(childProblems.Concat(new[] { RecordingFirstOwner + ": the distinct cleanup failure did not reach the driver's outcome exactly once" }).ToList(), firstFailures, outer);
            Assertions.True(extraAssertion.Any(p => p.Contains("other than exactly the intended stop")),
                "An unrelated child assertion beside the intended stop fails the stop check.");
            List<string> extraOuterText = judge(childProblems, firstFailures, outer.Select(f => f + " (and more)").ToList());
            Assertions.True(extraOuterText.Any(p => p.Contains("exactly the separate failure")),
                "The separate marker with extra text in the enclosing slot fails the stop check.");
        }

        /// <summary>
        /// The controlled-fault verdict the stop wrappers apply. The expected fault is built the way the wrappers build it,
        /// from the identified unit or object, never taken from the report being judged. The retained 180334Z and 180612Z
        /// rows predate per-unit and per-object observations, so they do not carry the identified fault and the verdict
        /// refuses to consume anything from them. Identified-format reports built from the same unit pass and consume
        /// exactly the controlled failure; a second residual, a donor loss, an unrecovered target or a missing fault each
        /// fail, and then nothing is consumed, so every failure is forwarded.
        /// </summary>
        internal static void RetainedControlledFaultsAndCounterexamples()
        {
            const string Prefix = "observed restoration failure: ";
            JObject document = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "docs", "evidence", "turn-undead", "native-runs.json")));
            Func<string, JToken> probes = id => document["runs"].Single(r => ((string)r["sessionId"]).StartsWith(id, StringComparison.Ordinal))["launches"][0]["probes"];
            JToken brainRow = probes("20261128T180334Z")["abandon-interrupt-recording-observed-stop"]["abandonInterruptRecordingObservedStop"];
            JToken heldRow = probes("20261128T180612Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"];
            string unit = (string)brainRow["residualUnit"];
            Assertions.True(!string.IsNullOrEmpty(unit), "The retained brain row names its residual unit.");
            string brainExpected = Prefix + "driver-interrupted-during-deferred-destruction: silenced brain of " + unit + " not restored";
            string heldExpected = Prefix + "healthy: " + TurnUndeadObserverRules.NotReleased("private object TurnUndeadFleeingState $KMG_TurnUndead_FleeingState #-4242", null);
            string consumed;

            foreach (var retained in new[]
            {
                new { Label = "retained residual brain", Failures = brainRow["cleanupFailures"].Select(v => (string)v).ToList(), Expected = brainExpected, Recovered = (bool)brainRow["residualBrainActiveAfterRelease"] },
                new { Label = "retained held object", Failures = heldRow["cleanupFailures"].Select(v => (string)v).ToList(), Expected = heldExpected, Recovered = (bool)heldRow["withheldDestroyedByRelease"] },
            })
            {
                List<string> verdict = TurnUndeadObserverRules.ControlledFaultVerdict(retained.Label, retained.Failures, retained.Expected, retained.Recovered, out consumed);
                Assertions.True(retained.Failures.Count == 1 && consumed == null && verdict.Any(v => v.Contains("appears 0 times")) && verdict.Any(v => v.Contains("independent cleanup failure")),
                    retained.Label + ": the old combined observation is not the identified fault; nothing is consumed and it is forwarded.");
            }

            foreach (var control in new[]
            {
                new { Label = "residual brain", Expected = brainExpected, Independent = Prefix + "driver-interrupted-during-deferred-destruction: silenced brain of 00000000-0000-0000-0000-second-residual not restored" },
                new { Label = "held object", Expected = heldExpected, Independent = Prefix + "healthy: 1 donor component(s) destroyed" },
            })
            {
                List<string> clean = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new[] { control.Expected }, control.Expected, true, out consumed);
                Assertions.True(clean.Count == 0 && consumed == control.Expected, control.Label + ": the identified fault alone, recovered, is consumed: " + string.Join("; ", clean.ToArray()));
                List<string> withIndependent = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new[] { control.Expected, control.Independent }, control.Expected, true, out consumed);
                Assertions.True(consumed == null && withIndependent.Any(v => v.Contains("independent cleanup failure") && v.Contains(control.Independent)),
                    control.Label + ": an independent failure beside the controlled one fails the verdict and nothing is consumed.");
                List<string> twice = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new[] { control.Expected, control.Expected }, control.Expected, true, out consumed);
                Assertions.True(consumed == null && twice.Any(v => v.Contains("appears 2 times")), control.Label + ": a repeated controlled failure is not consumed.");
                List<string> unrecovered = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new[] { control.Expected }, control.Expected, false, out consumed);
                Assertions.True(consumed == null && unrecovered.Any(v => v.Contains("not recovered")), control.Label + ": an unrecovered target fails the verdict.");
                List<string> missing = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new string[0], control.Expected, true, out consumed);
                Assertions.True(consumed == null && missing.Any(v => v.Contains("appears 0 times")), control.Label + ": a missing controlled failure fails the verdict.");
            }
        }

        internal static void ResolvedIdentitiesClassifyAsTheirCreature()
        {
            var animated = TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord("4050be4512d245f40bf9461074b672f4",
                TurnUndeadClassificationPolicy.SkeletonType, new string[0]));
            Assertions.True(animated.Mind == TurnUndeadMind.Mindless && !animated.OwnerReview,
                "The Animate Dead skeleton is mindless and no longer an owner-review case.");
            var priest = TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord("fe662d20a0272bb4ea66bef675b4b52d",
                "e2fc4028eca4b40448e0339964d93b87", new string[0]));
            Assertions.True(priest.Mind == TurnUndeadMind.Intelligent && !priest.OwnerReview,
                "The spellcasting dread zombie cyclops priest is intelligent by the owner's 2026-11-28 decision.");
            var beast = TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord("f68391521a2175647ab311fc64108574",
                TurnUndeadClassificationPolicy.SkeletonType, new string[0]));
            Assertions.True(beast.Mind == TurnUndeadMind.Intelligent && !beast.OwnerReview,
                "The Bloody Bones Beast is intelligent by the owner's 2026-11-28 decision.");
            var champion = TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord("209f78dd464984c40b1eb43fabdab5a0",
                TurnUndeadClassificationPolicy.SkeletonType, new string[0]));
            Assertions.Equal(TurnUndeadMind.Intelligent, champion.Mind, "The summoned greater skeletal champion stays intelligent.");
            var mage = TurnUndeadClassificationPolicy.Classify(new TurnUndeadUnitRecord("976d4937eb2620c4baf465bb6c7a00a7",
                TurnUndeadClassificationPolicy.SkeletonType, new string[0]));
            Assertions.True(mage.Mind == TurnUndeadMind.Intelligent && !mage.OwnerReview,
                "The Skeleton Mage is intelligent (skeletal mage adaptation) by the owner's 2026-11-28 decision.");
        }
    }
}
