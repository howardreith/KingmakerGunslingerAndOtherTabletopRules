using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.RuntimeTesting;
using KytonOwnership = KingmakerGunslinger.RuntimeTesting.ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership;

namespace KingmakerGunslinger.DomainTests
{
    internal static class KytonDaylightOwnershipTests
    {
        internal static void MatchedPhasesStopBeforeForeignClockOrPresentation()
        {
            foreach (string phase in ComparisonPhases())
            {
                var effects = new List<string>();
                bool ownsMode = true;
                var ownership = new KytonOwnership(phase, _ => ownsMode);
                Func<bool> advance = () => ownership.Step(
                    () => effects.Add("clock"), () => { effects.Add("pause-camera"); return true; });
                Assertions.True(advance(), "An owned comparison yields after its clock and presentation step.");
                ownsMode = false;
                AssertModeFailure(phase, () => advance());
                Assertions.True(effects.SequenceEqual(new[] { "clock", "pause-camera" }),
                    "A foreign mode between yields suppresses both the next clock pulse and the observer.");

                effects.Clear();
                ownsMode = true;
                ownership = new KytonOwnership(phase, _ => ownsMode);
                AssertModeFailure(phase, () => ownership.Step(() => { effects.Add("clock"); ownsMode = false; },
                    () => { effects.Add("pause-camera"); return true; }));
                Assertions.True(effects.SequenceEqual(new[] { "clock" }),
                    "A clock callback that loses ownership cannot resume the presentation.");
            }
        }

        internal static void RequiresEstablishedNarrative()
        {
            string mansion = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonMansionDialog;
            string foreign = "4ba4fa75bc6a4fde9bbcc9fc4c8acfa3";
            foreach (string phase in ComparisonPhases())
            {
                bool interior = phase == ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase;
                string expected = interior ? mansion : null;
                int effects = 0;
                Action<bool, string, bool> admit = (controller, dialog, overlayAbsent) =>
                {
                    var ownership = new KytonOwnership(phase, _ =>
                        ExpandedSummoningNativeProfilePolicy.KytonNarrativeAdmitted(phase, controller, dialog, overlayAbsent));
                    ownership.Require("intake");
                    effects++;
                };
                admit(true, expected, !interior);
                AssertModeFailure(phase, () => admit(false, expected, !interior));
                AssertModeFailure(phase, () => admit(true, foreign, true));
                AssertModeFailure(phase, () => admit(true, null, false));
                Assertions.True(effects == 1, "Only the established narrative reaches the pause or startup effect.");
            }
        }

        internal static void RefusesDeferredSetupBeforeAnyEffects()
        {
            foreach (string phase in ComparisonPhases())
            {
                var effects = new List<string>();
                bool owns = true;
                var ownership = new KytonOwnership(phase, _ => owns);
                Func<int> setup = () =>
                {
                    effects.AddRange(new[] { "caster", "entity tick", "pause write" });
                    return 1;
                };
                ownership.Require("intake");
                owns = false;
                AssertModeFailure(phase, () => ownership.BeginSetup(setup));
                Assertions.True(ownership.Interruption == "fixture setup" && effects.Count == 0,
                    "The same setup boundary that calls the production constructor records the phase failure before its effects.");
                owns = true;
                AssertModeFailure(phase, () => ownership.BeginSetup(setup));
                Assertions.True(effects.Count == 0, "A refused setup remains terminal after the original mode returns.");
                new KytonOwnership(phase, _ => owns).BeginSetup(setup);
                Assertions.True(effects.SequenceEqual(new[] { "caster", "entity tick", "pause write" }),
                    "The retained fixture reaches exactly one setup.");
            }
        }

        internal static void ContactLossStopsLaterCapturesAndPoll()
        {
            string phase = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase;
            foreach (bool keepFixture in new[] { true, false })
            {
                bool fixture = true, nativeDefault = true;
                var ownership = new KytonOwnership(phase, _ => fixture);
                var effects = new List<string>();
                Action contact = () =>
                {
                    if (ownership.AllowNativeDefault("weapon-contact", () => nativeDefault))
                        effects.Add("contact capture");
                };
                contact();
                fixture = keepFixture;
                nativeDefault = !keepFixture;
                contact();
                fixture = nativeDefault = true;
                contact();
                AssertModeFailure(phase, () => ownership.Require("weapon-contact follow-through"));
                AssertModeFailure(phase, () => ownership.Step(
                    () => effects.Add("clock"), () => { effects.Add("later camera"); return true; }));
                Assertions.True(ownership.Interruption == (keepFixture ? "weapon-contact native Default" : "weapon-contact fixture") &&
                    effects.SequenceEqual(new[] { "contact capture" }),
                    "The first loss survives mode recovery, suppresses another callback and follow-through, and reaches the phase failure boundary.");
            }
        }

        internal static void OutdoorOverlayLossStaysTerminal()
        {
            foreach (string phase in ComparisonPhases().Skip(1))
            foreach (string panel in new[] { "book", "interchapter" })
            {
                string visiblePanel = null;
                var ownership = new KytonOwnership(phase, _ =>
                    ExpandedSummoningNativeProfilePolicy.KytonNarrativeAdmitted(phase, true, null, visiblePanel == null));
                ownership.Require("intake");
                ownership.BeginSetup(() => true);
                int clocks = 0, samples = 0;
                Action step = () => ownership.Step(() => clocks++, () => { samples++; return true; });
                step();
                visiblePanel = panel;
                AssertModeFailure(phase, step);
                visiblePanel = null;
                AssertModeFailure(phase, step);
                Assertions.True(clocks == 1 && samples == 1 && ownership.Interruption == "before clock",
                    "A new overlay refuses the next effect even with the established mode and empty dialog. Closing it cannot resume sampling.");
            }
        }

        internal static void TickLeaseObeysTheFirstInterruption()
        {
            foreach (string phase in ComparisonPhases().Skip(1))
            foreach (bool lossFirstSeenByContact in new[] { true, false })
            {
                bool current = true;
                var ownership = new KytonOwnership(phase, _ => true);
                int ticks = 0;
                Action tick = () =>
                {
                    if (ownership.AllowNativeDefault("native tick", () => current)) ticks++;
                };
                tick();
                current = false;
                if (lossFirstSeenByContact)
                    Assertions.True(!ownership.AllowNativeDefault("weapon-contact", () => current), "The contact observes the lost lease.");
                else tick();
                current = true;
                tick();
                AssertModeFailure(phase, () => ownership.Step(() => ticks++, () => true));
                Assertions.True(ticks == 1 && ownership.Interruption ==
                    (lossFirstSeenByContact ? "weapon-contact native Default" : "native tick native Default"),
                    "The real lease predicate retains the original refusal and suppresses a tick before the next guarded poll.");
            }
        }

        internal static void ClockCleanupPreservesReplacement()
        {
            var intake = TimeSpan.FromSeconds(12);
            var admitted = new TestClock { Time = TimeSpan.FromSeconds(18) };
            var replacement = new TestClock { Time = TimeSpan.FromSeconds(89) };
            var active = replacement;
            int hooks = 1;
            Func<bool> dispose = () => ExpandedSummoningNativeProfilePolicy.RestoreFixtureClock(admitted, () => active, intake,
                player => player.Time, (player, value) => player.Time = value, () => hooks--);
            Assertions.True(!dispose() && replacement.Time.TotalSeconds == 89 && admitted.Time.TotalSeconds == 18 && hooks == 0,
                "A different current player prevents a time write and keeps the verdict false, while hook release still runs.");
            active = admitted;
            hooks = 1;
            Assertions.True(dispose() && admitted.Time == intake && replacement.Time.TotalSeconds == 89 && hooks == 0,
                "The exact original player gets its initial clock, with the foreign player and time left alone.");
        }

        internal static void PartialSetupReleasesOwnedResources()
        {
            foreach (bool acquiredCaster in new[] { false, true })
            {
                bool hook = false, capture = false, caster = false;
                int releases = 0;
                var failure = new InvalidOperationException(acquiredCaster ? "missing caster view" : "post-hook setup failure");
                try
                {
                    ExpandedSummoningNativeProfilePolicy.CompleteFixtureSetup<int>(() =>
                    {
                        hook = capture = true;
                        caster = acquiredCaster;
                        throw failure;
                    }, () =>
                    {
                        releases++;
                        hook = capture = false;
                        if (caster) caster = false;
                    });
                    throw new InvalidOperationException("Expected the original setup failure.");
                }
                catch (InvalidOperationException error) when (ReferenceEquals(error, failure))
                {
                    Assertions.True(releases == 1 && !hook && !capture && !caster,
                        "The same constructor failure boundary performs one release and rethrows the original setup error.");
                }
            }
            var setupError = new InvalidOperationException("setup");
            var cleanupError = new InvalidOperationException("cleanup");
            try
            {
                ExpandedSummoningNativeProfilePolicy.CompleteFixtureSetup<int>(() => { throw setupError; }, () => { throw cleanupError; });
                throw new InvalidOperationException("Expected both setup and cleanup errors.");
            }
            catch (AggregateException error)
            {
                Assertions.True(error.InnerExceptions.SequenceEqual(new[] { setupError, cleanupError }),
                    "A cleanup failure is preserved without masking the original setup failure.");
            }
        }

        internal static void WithdrawsOnlyTheQueuedCaster()
        {
            var caster = new object();
            var scene = new object();
            var otherScene = new object();
            var first = Tuple.Create(new object(), scene);
            var last = Tuple.Create(new object(), scene);
            var wrongScene = Tuple.Create(caster, otherScene);
            var pending = new List<Tuple<object, object>> { first, Tuple.Create(caster, scene), wrongScene, last };
            int removed = ExpandedSummoningNativeProfilePolicy.RemoveOwnedCreation(pending, caster, scene,
                entry => entry.Item1, entry => entry.Item2);
            Assertions.True(removed == 1 && pending.SequenceEqual(new[] { first, wrongScene, last }),
                "Only the exact owned actor and scene entry are withdrawn, preserving the order of unrelated creation entries.");
        }

        internal static void CleanupControlsRequireMatchingPhaseAndDisposableExit()
        {
            const string scenario = RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint32NativeReview;
            string daylight = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase;
            string outdoor = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase;
            string shared = ExpandedSummoningNativeProfilePolicy.Sprint32InfernalBodiesPhase;
            string overhaul = ExpandedSummoningNativeProfilePolicy.Sprint39OverhaulMotionPhase;
            var phases = new Dictionary<string, string>
            {
                ["iterator-same-world"] = daylight,
                ["iterator-replacement"] = daylight,
                ["residual-ownership"] = daylight,
                ["queued-target"] = outdoor,
                ["motion-replacement"] = outdoor,
                ["shared-residual-ownership"] = shared,
                ["first-area-replacement"] = outdoor,
                ["shared-setup-replacement"] = shared,
                ["shared-advance-replacement"] = shared,
                ["overhaul-residual-ownership"] = overhaul,
                ["delayed-dispatch-replacement"] = outdoor,
                ["shared-lease-contact"] = shared,
                ["overhaul-unwind-replacement"] = overhaul,
                ["overhaul-interlease-replacement"] = overhaul,
                ["overhaul-interlease-mode"] = overhaul,
                ["overhaul-interlease-input"] = overhaul,
                ["overhaul-first-pulse-input"] = overhaul,
                ["overhaul-interlease-same-context"] = overhaul,
                ["overhaul-startup-input"] = overhaul,
                ["overhaul-startup-expiry"] = overhaul,
                ["overhaul-phase-activation-input"] = overhaul,
                ["overhaul-settings-early-input"] = overhaul,
                ["overhaul-lease-modal-intake"] = overhaul,
                ["overhaul-lease-pop-input"] = overhaul,
                ["overhaul-idle-dialog-intake"] = overhaul,
                ["overhaul-residual-callback"] = overhaul,
                ["entry-matched-paused"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase,
                ["queued-target-input"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase,
                ["iterator-narrative-setup-fault"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase,
                ["shared-combat-input"] = ExpandedSummoningNativeProfilePolicy.Sprint32InfernalBodiesPhase,
                ["overhaul-startup-narrative"] = overhaul,
                ["overhaul-caster-queue-input"] = overhaul,
                ["overhaul-settings-input"] = overhaul,
                ["overhaul-pushed-modal"] = overhaul,
                ["iterator-narrative-recovery"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase,
                ["shared-two-actor-retirement"] = ExpandedSummoningNativeProfilePolicy.Sprint32InfernalBodiesPhase,
                ["overhaul-active-lease-input"] = overhaul,
                ["overhaul-early-input-return"] = overhaul,
                ["iterator-interior-input"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["entry-menu-abort"] = outdoor,
                ["entry-poll-expiry"] = outdoor,
                ["entry-handoff-deadline"] = outdoor,
                ["entry-menu-replacement"] = outdoor,
                ["entry-finalization-write-failure"] = outdoor,
                ["entry-waiter-expiry"] = outdoor,
                ["entry-terminal-marker-failure"] = outdoor,
                ["entry-late-receipt-write-failure"] = outdoor,
                ["entry-summary-write-failure"] = outdoor,
                ["entry-before-loader-registration-expiry"] = outdoor,
                ["entry-occupied-summary"] = outdoor,
                ["matched-clock-mode-replacement"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["matched-clock-input-replacement"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["matched-clock-main-replacement"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["matched-clock-same-world"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["iterator-mode-replacement"] = daylight,
                ["iterator-modal-recovery"] = daylight,
                ["iterator-targeting-recovery"] = daylight,
                ["shared-mode-contact"] = shared,
                ["first-area-outdoor-default"] = outdoor,
                ["first-area-outdoor-empty-dialog"] = outdoor,
                ["first-area-interior-dialog"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                ["iterator-narrative-progress-fault"] = daylight,
                ["iterator-control-setting-input"] = daylight,
                ["overhaul-lease-push-hand-equipment"] = overhaul,
                ["overhaul-synchronous-census"] = overhaul,
                ["overhaul-residual-queue"] = overhaul,
                ["overhaul-residual-resume"] = overhaul,
                ["overhaul-residual-deferred-fault"] = overhaul,
                ["overhaul-placement-input"] = overhaul,
                ["queued-target-dispose-input"] = outdoor,
                ["iterator-presentation-placement-grid"] = daylight,
                ["iterator-narrative-lost-surface"] = daylight,
                ["overhaul-late-queue"] = overhaul,
                ["overhaul-final-census"] = overhaul,
                ["overhaul-residual-acquisition-input"] = overhaul,
                ["overhaul-recovery-write-fault"] = overhaul,
                ["overhaul-lease-push-throws"] = overhaul,
                ["overhaul-independent-retirement-takeover"] = overhaul
            };
            foreach (var entry in phases)
            {
                string phase = entry.Value, control = entry.Key;
                Assertions.True(ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(phase, control, true, 2),
                    "The exact disposable cleanup control is admitted with its own phase.");
                foreach (string foreign in new[] { daylight, outdoor, shared, overhaul,
                    ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase }.Where(value => value != phase))
                    Assertions.False(ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(foreign, control, true, 2),
                        "Another phase cannot select this cleanup control.");
                Assertions.False(ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(phase, control, false, 2),
                    "A cleanup control cannot run without the required disposable exit.");
                Assertions.False(ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(phase, control, true, 3),
                    "Additional parameters cannot accompany the exact cleanup control.");
                Assertions.True(ExpandedSummoningNativeProfilePolicy.CanStart(true, scenario, 2, phase,
                        0, 0, 0, false, false, false, false, true, control),
                    "Native first-area admission must accept the exact selected cleanup control.");
                Assertions.False(ExpandedSummoningNativeProfilePolicy.CanStart(true, scenario, 2, phase,
                        0, 0, 0, true, false, false, false, true, control),
                    "An exact cleanup control still requires the native empty menu, not an already loaded area.");
                Assertions.False(ExpandedSummoningNativeProfilePolicy.SaveFreeParameterScope(scenario, 2, phase),
                    "The two-parameter shape alone cannot admit another parameter.");
            }
            Assertions.False(ExpandedSummoningNativeProfilePolicy.KytonCleanupControlAllowed(daylight, "unknown", true, 2),
                "Unknown cleanup controls cannot select a runtime route.");
            Assertions.False(ExpandedSummoningNativeProfilePolicy.SaveFreeParameterScope(
                RuntimeTestScenarioCatalog.DisposableExpandedSummoningNativeProfile, 0, null, "iterator-same-world"),
                "Another save-free scenario cannot borrow a Kyton cleanup control.");
        }

        internal static void ForeignInputDoesNotResumeTheObserver()
        {
            string phase = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase;
            foreach (bool openTargeting in new[] { false, true })
            {
                bool selection = false, modal = false;
                int effects = 0;
                var ownership = new KytonOwnership(phase, _ =>
                    ExpandedSummoningNativeProfilePolicy.KytonInputAdmitted(true, selection, modal));
                Action step = () => ownership.Step(() => effects++, () => { effects++; return true; });
                step();
                selection = openTargeting;
                modal = !openTargeting;
                AssertModeFailure(phase, step);
                Assertions.True(!ownership.AllowNativeDefault("native tick", () => true),
                    "The same exact Default handler cannot authorize an effect while foreign input is showing.");
                selection = modal = false;
                AssertModeFailure(phase, step);
                Assertions.True(effects == 2 && ownership.Interruption == "before clock",
                    "Closing foreign input does not make an interrupted observer resume.");
            }
        }

        private sealed class TestClock
        {
            internal TimeSpan Time;
        }

        private static string[] ComparisonPhases() => new[] {
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase,
            ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase };

        private static void AssertModeFailure(string phase, Action advance)
        {
            try { advance(); }
            catch (InvalidOperationException error)
            {
                Assertions.True(error.Message.Contains(phase + " lost its exact native fixture mode"),
                    "The failure sent to the runner's execution receipt identifies the affected phase.");
                return;
            }
            throw new InvalidOperationException("Expected the exact Kyton phase ownership check to refuse.");
        }

        internal static void StopsBeforeUnownedActions()
        {
            var effects = new List<string>();
            var expected = new[] { "camera", "unpause", "capture" };
            for (int completed = 0; completed < expected.Length; completed++)
            {
                effects.Clear();
                bool ownsMode = true;
                using (var iterator = ExpandedSummoningNativeProfilePolicy.AdvanceOwnedKytonDaylight(
                    () => ownsMode, Observe(effects)).GetEnumerator())
                {
                    for (int i = 0; i < completed; i++)
                        Assertions.True(iterator.MoveNext(), "Owned camera or timer step yields normally.");
                    ownsMode = false;
                    Assertions.Throws<InvalidOperationException>(() => iterator.MoveNext(),
                        "Native Default loss interrupts the selected observer before its next effect.");
                }
                var afterLoss = expected.Take(completed).Concat(completed > 0 ? new[] { "cleanup" } : Array.Empty<string>());
                Assertions.True(effects.SequenceEqual(afterLoss), "No later camera, pause write or capture after loss; entered iterator unwinds.");
            }

            effects.Clear();
            ExpandedSummoningNativeProfilePolicy.AdvanceOwnedKytonDaylight(() => true, Observe(effects)).ToArray();
            Assertions.True(effects.SequenceEqual(expected.Concat(new[] { "cleanup" })), "A retained lease permits the whole observer sequence.");
        }

        private static IEnumerable<int> Observe(List<string> effects)
        {
            try
            {
                effects.Add("camera");
                yield return 0;
                effects.Add("unpause");
                yield return 0;
                effects.Add("capture");
            }
            finally { effects.Add("cleanup"); }
        }
    }
}
