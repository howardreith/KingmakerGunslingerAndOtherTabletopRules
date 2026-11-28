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
            Assertions.True(TurnUndeadObserverRules.OnlyInjected(new[] { "nested: injected by abandon-interrupt" }, "injected by abandon-interrupt") &&
                !TurnUndeadObserverRules.OnlyInjected(new[] { "nested: injected by abandon-interrupt", "pause flag: InvalidOperationException" }, "injected by abandon-interrupt") &&
                !TurnUndeadObserverRules.OnlyInjected(new string[0], "injected by abandon-interrupt"),
                "Only the harness's own injected failure is separable from a real cleanup failure.");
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
        /// The recording stop check's verdict, applied to the retained 172931Z result: the recorded fields pass,
        /// and the same fields with the first case's distinct failure deleted, or with an unrelated child
        /// assertion added beside the intended stop, fail.
        /// </summary>
        internal static void RetainedStopCheckAndCounterexamples()
        {
            const string Distinct = "distinct test cleanup failure (driver-recording check)";
            const string Separate = "separate test cleanup failure (recording stop check)";
            JObject document = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "docs", "evidence", "turn-undead", "native-runs.json")));
            JToken run = document["runs"].Single(r => ((string)r["sessionId"]).StartsWith("20261128T172931Z", StringComparison.Ordinal));
            JToken stop = run["launches"][0]["probes"]["abandon-interrupt-recording-stop"]["abandonInterruptRecordingStop"];
            JToken first = stop["firstCase"];
            List<string> childProblems = ((string)stop["testFailure"]).Split(new[] { " | " }, StringSplitOptions.None).ToList();
            List<string> firstFailures = first["cleanupFailures"].Select(value => (string)value).ToList();
            List<string> outer = stop["cleanupFailures"].Select(value => (string)value).ToList();
            Func<IList<string>, IList<string>, List<string>> judge = (problems, failures) => TurnUndeadObserverRules.StopCheckProblems(
                (int)stop["outerCasesStarted"], (int)stop["outerCaseRows"], (bool)stop["stoppedOnCleanupFailure"], problems, failures, outer,
                (bool)stop["isolationRestored"], (string)stop["nextProbeRefusal"], (bool)first["interruptedDuringDeferredDestruction"],
                (int)first["pendingDestructionAtInterruption"], (int)first["spawnedRemaining"], Distinct, Separate);
            List<string> retained = judge(childProblems, firstFailures);
            Assertions.True(retained.Count == 0, "The retained 172931Z stop check passes: " + string.Join("; ", retained.ToArray()));
            List<string> withoutDistinct = judge(childProblems, firstFailures.Where(f => f.IndexOf(Distinct, StringComparison.Ordinal) < 0).ToList());
            Assertions.True(withoutDistinct.Any(p => p.Contains("distinct and the separate")),
                "Deleting the first case's distinct failure fails the stop check.");
            List<string> extraAssertion = judge(childProblems.Concat(new[] { "driver-interrupted-during-deferred-destruction: the distinct cleanup failure did not reach the driver's outcome" }).ToList(), firstFailures);
            Assertions.True(extraAssertion.Any(p => p.Contains("other than exactly the intended stop")),
                "An unrelated child assertion beside the intended stop fails the stop check.");
        }

        /// <summary>
        /// The controlled-fault verdict the stop wrappers apply, on the retained 180612Z held-object row and the retained
        /// 180334Z residual-brain row: each passes and consumes exactly its one controlled failure. A donor loss added to
        /// the held-object row, a second residual added to the brain row, or an unrecovered target each fail, and then
        /// nothing is consumed, so every failure is forwarded.
        /// </summary>
        internal static void RetainedControlledFaultsAndCounterexamples()
        {
            JObject document = JObject.Parse(File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "docs", "evidence", "turn-undead", "native-runs.json")));
            Func<string, JToken> launch = id => document["runs"].Single(r => ((string)r["sessionId"]).StartsWith(id, StringComparison.Ordinal))["launches"][0]["probes"];
            JToken held = launch("20261128T180612Z")["cotw-registration-boundary-stop"]["registrationBoundaryStop"];
            JToken brain = launch("20261128T180334Z")["abandon-interrupt-recording-observed-stop"]["abandonInterruptRecordingObservedStop"];
            foreach (var control in new[]
            {
                new { Label = "held object", Failures = held["cleanupFailures"].Select(v => (string)v).ToList(), Recovered = (bool)held["withheldDestroyedByRelease"],
                      Independent = "observed restoration failure: healthy: 1 donor component(s) destroyed" },
                new { Label = "residual brain", Failures = brain["cleanupFailures"].Select(v => (string)v).ToList(), Recovered = (bool)brain["residualBrainActiveAfterRelease"],
                      Independent = "observed restoration failure: driver-interrupted-during-deferred-destruction: spawned unit 00000000-second-residual not removed" },
            })
            {
                Assertions.True(control.Failures.Count == 1 && control.Recovered, control.Label + ": the retained row holds one controlled failure and a recovered target.");
                string expected = control.Failures[0], consumed;
                List<string> clean = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, control.Failures, expected, control.Recovered, out consumed);
                Assertions.True(clean.Count == 0 && consumed == expected, control.Label + ": the retained row passes and consumes exactly its controlled failure: " + string.Join("; ", clean.ToArray()));
                List<string> withIndependent = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label,
                    control.Failures.Concat(new[] { control.Independent }).ToList(), expected, control.Recovered, out consumed);
                Assertions.True(consumed == null && withIndependent.Any(p => p.Contains("independent cleanup failure") && p.Contains(control.Independent)),
                    control.Label + ": an independent failure beside the controlled one fails the verdict and nothing is consumed.");
                List<string> unrecovered = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, control.Failures, expected, false, out consumed);
                Assertions.True(consumed == null && unrecovered.Any(p => p.Contains("not recovered")), control.Label + ": an unrecovered target fails the verdict.");
                List<string> missing = TurnUndeadObserverRules.ControlledFaultVerdict(control.Label, new string[0], expected, control.Recovered, out consumed);
                Assertions.True(consumed == null && missing.Any(p => p.Contains("appears 0 times")), control.Label + ": a missing controlled failure fails the verdict.");
            }
            // The retained held-object row with its combined message rewritten to report a destroyed donor no longer
            // matches the identified controlled failure.
            string original = (string)held["cleanupFailures"][0], rewritten = original.Replace("donor components destroyed 0", "donor components destroyed 1"), none;
            Assertions.True(rewritten != original && TurnUndeadObserverRules.ControlledFaultVerdict("held object", new[] { rewritten }, original, true, out none).Count != 0 && none == null,
                "A held-object failure that also reports a destroyed donor is not the controlled fault.");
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
