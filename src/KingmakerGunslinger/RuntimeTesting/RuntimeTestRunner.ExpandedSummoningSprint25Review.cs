using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI;
using Kingmaker.UI._ConsoleUI.DialogMessageBox;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using TurnBased.Controllers;
using KingmakerGunslinger.Assets;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Summoning;
using KingmakerGunslinger.Spells.Teleportation;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Request-owned first-area observations. Native clocks, rule capture,
    // command stepping and teardown remain the qualified Sprint 22-24 paths.
    internal sealed partial class RuntimeTestRunner
    {
        private ExpandedSummoningCorrectionFixture _sprint25Fixture;
        private Sprint22NativeClock _sprint25Clock;
        private IEnumerator<int> _sprint25Steps;
        private ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership _kytonComparisonMode;
        private bool _sprint25WaitingForUnityAppearance;
        private readonly List<RuntimeTestAssertion> _sprint25Assertions =
            new List<RuntimeTestAssertion>();
        private readonly JArray _sprint25Rows = new JArray();

        private void Sprint25Check(string predicate, bool passed,
            JObject row, string expected)
        {
            row["predicate"] = predicate;
            row["passed"] = passed;
            row["runId"] = _request.RunId;
            _sprint25Rows.Add(row);
            _sprint25Assertions.Add(Assertion((IsSprint32Review ? "sprint32-" : IsSprints30And31Review ? "sprints30-31-" : IsSummonCleanup2Review ? "summon-cleanup2-" : IsSprint29Review ? "sprint29-" : IsSprint28Review ? "sprint28-" : IsSprint27Review ? "sprint27-" : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview ? "sprint26-" : "sprint25-") + predicate,
                expected, row.ToString(Formatting.None), passed,
                "Exact request-owned summons in the native first-area fixture."));
            WriteKytonRecoveryEvidence(Path.Combine(
                _request.EvidenceDirectory, IsSprint32Review ? "sprint32-review-progress.json" : IsSprints30And31Review ? "sprints30-31-review-progress.json" : IsSummonCleanup2Review ? "summon-cleanup2-review-progress.json" : IsSprint29Review ? "sprint29-review-progress.json" : IsSprint28Review ? "sprint28-review-progress.json" : IsSprint27Review ? "sprint27-review-progress.json" : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview ? "sprint26-review-progress.json" : "sprint25-review-progress.json"),
                _sprint25Rows.ToString(Formatting.Indented));
        }

        private ExpandedSummoningCorrectionFixture _kytonQueuedRetirement;
        private int _kytonQueuedRetirementFrame;
        private bool _kytonTargetObservationInterrupted;
        private int _kytonMatchedObserverEntries;
        private int _kytonSharedIteratorEntries;
        private Func<bool> _kytonPulseInputCurrent;
        private ExpandedSummoningCorrectionFixture _kytonDeferredModeFixture;
        private Sprint22NativeClock _kytonDeferredModeClock;
        private ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership _kytonDeferredComparison;
        private Action _kytonAfterBlockedRecoveryPoll;

        private bool PollSprint25NativeReview(bool skipInitialManualPulse = false)
        {
            string phase = null;
            try
            {
                phase = IsSprint32Review ? RuntimeTestRequestParser.Sprint32ReviewPhase(_request) : null;
                string cleanupControl = RuntimeTestRequestParser.KytonCleanupControl(_request, phase);
                bool comparison = ExpandedSummoningNativeProfilePolicy.IsKytonComparison(phase);
                if (comparison && _kytonComparisonMode == null)
                    throw new InvalidOperationException(phase + " has no admitted native fixture ownership.");
                if (!comparison && _sprint25Steps == null && ExpandedSummoningNativeProfilePolicy.UsesKytonFixtureTeardown(phase) &&
                    !(_kytonSharedStartupMode?.Invoke() ?? false))
                    throw new KytonProfileWorldRefused("before shared fixture setup");
                if (cleanupControl == "shared-setup-replacement")
                {
                    RunKytonSharedBoundaryControl(phase, setup: true);
                }
                else if (cleanupControl == "queued-target" || cleanupControl == "queued-target-input" || cleanupControl == "queued-target-dispose-input")
                {
                    if (!PollKytonQueuedTargetControl()) return false;
                }
                else
                {
                    if (AdvanceSprint25Review(phase, skipInitialManualPulse))
                    {
                        if (cleanupControl == null || _sprint25Fixture == null || !_sprint25Fixture.KytonIteratorAtCleanupControl) return false;
                        RunKytonIteratorCleanupControl(cleanupControl);
                    }
                    else if (cleanupControl != null)
                        throw new InvalidOperationException("The Kyton iterator never reached the requested cleanup boundary.");
                }
            }
            catch (Exception error)
            {
                var failure = new JObject { ["exception"] = error.ToString(), ["phase"] = phase,
                    ["fixtureCreated"] = _sprint25Fixture != null, ["kytonInterruption"] = _kytonComparisonMode?.Interruption };
                if ((IsSprint28Review || IsSprint32Review) && _sprint25Clock != null &&
                    error.Message.Contains("native-clock-turn-order-coverage"))
                    failure["turnCoverage"] = _sprint25Clock.DescribeTurnCoverage();
                Sprint25Check("execution", false, failure,
                    "The selected phase completes without setup or observer failure.");
            }
            try { CleanupSprint25NativeReview(); }
            catch (Exception error) when (ExpandedSummoningNativeProfilePolicy.UsesKytonFixtureTeardown(phase))
            {
                Sprint25Check("cleanup", false, new JObject { ["exception"] = error.ToString(), ["phase"] = phase },
                    "The selected fixture's iterator and exact-owned actors are released before native world reset.");
            }
            string report = Path.Combine(_request.EvidenceDirectory,
                IsSprint32Review ? "sprint32-review.json" : IsSprints30And31Review ? "sprints30-31-review.json" : IsSummonCleanup2Review ? "summon-cleanup2-review.json" : IsSprint29Review ? "sprint29-review.json" : IsSprint28Review ? "sprint28-review.json" : IsSprint27Review ? "sprint27-review.json" : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview ? "sprint26-review.json" : "sprint25-review.json");
            RuntimeTestResultWriter.WriteAtomic(report,
                _sprint25Rows.ToString(Formatting.Indented));
            _summoningProfileResult = CreateResult(
                _sprint25Assertions.Count > 1 && _sprint25Assertions.All(
                    value => value.Status == RuntimeTestStatuses.Pass)
                    ? RuntimeTestStatuses.Pass : RuntimeTestStatuses.Fail,
                _sprint25Assertions, null);
            _summoningProfileResult.EvidenceFiles.Add(report);
            if (IsSummonCleanup2Review) AppendCleanup2EvidenceFiles(_summoningProfileResult.EvidenceFiles);
            return true;
        }

        private bool AdvanceSprint25Review(string phase, bool skipInitialManualPulse)
        {
            RequireKytonProfileWorld(_sprint25Steps == null ? "before fixture setup" : "before fixture advance");
            if (_sprint25Steps == null)
            {
                    if (phase == ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase)
                    {
                        if (!_kytonPartialSetupControlsStarted)
                        {
                            _kytonPartialSetupControlsStarted = true;
                            RunKytonPartialSetupControls();
                        }
                        // Begin the main fixture only after the exact partial caster view is observed retired.
                        if (!SettleKytonPartialViewFixture()) return true;
                    }
                    Func<ExpandedSummoningCorrectionFixture> beginFixture = () => BeginExpandedSummoningCorrectionFixture(
                        IsSprint32Review ? "KMG_Runtime_Sprint32_Caster" : IsSprints30And31Review ? "KMG_Runtime_Sprints30And31_Caster" : IsSummonCleanup2Review ? "KMG_Runtime_Cleanup2_Caster" : IsSprint29Review ? "KMG_Runtime_Sprint29_Caster" : IsSprint28Review ? "KMG_Runtime_Sprint28_Caster" : IsSprint27Review ? "KMG_Runtime_Sprint27_Caster" : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview ? "KMG_Runtime_Sprint26_Caster" : "KMG_Runtime_Sprint25_Caster",
                        ownsKytonTeardown: ExpandedSummoningNativeProfilePolicy.UsesKytonFixtureTeardown(phase));
                    _sprint25Fixture = KytonCleanupControl == "overhaul-caster-queue-input"
                        ? ObserveKytonCasterQueueSetup(beginFixture)
                        : _kytonComparisonMode == null ? beginFixture() : _kytonComparisonMode.BeginSetup(beginFixture);
                    _sprint25Clock = new Sprint22NativeClock(_sprint25Fixture,
                        (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprint32Review || IsSprints30And31Review || IsSummonCleanup2Review) ? .05f : .25f,
                        IsSprint32Review ? (Action<UnitEntityData>)Sprint32TickLife :
                        (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprints30And31Review || IsSummonCleanup2Review) ? (Action<UnitEntityData>)Sprint26TickLife : null,
                        (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprint32Review || IsSprints30And31Review || IsSummonCleanup2Review));
                    _sprint25Steps = (IsSprint32Review ? ReviewSprint32(_sprint25Fixture) : IsSprints30And31Review ? ReviewSprints30And31(_sprint25Fixture) : IsSummonCleanup2Review ? ReviewSummonCleanup2(_sprint25Fixture) : IsSprint29Review ? ReviewSprint29(_sprint25Fixture) : IsSprint28Review ? ReviewSprint28(_sprint25Fixture) : IsSprint27Review ? ReviewSprint27(_sprint25Fixture) : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview
                        ? ReviewSprint26(_sprint25Fixture) : ReviewSprint25(_sprint25Fixture)).GetEnumerator();
            }
            // A local appearance wait can finish while a native Default scope still owns time.
            bool manualClock = !skipInitialManualPulse && !_sprint25WaitingForUnityAppearance && !Cleanup2NativeDefaultPending;
            if (_kytonComparisonMode != null)
            {
                bool pulseControl = KytonCleanupControl == "matched-clock-main-replacement" ||
                    KytonCleanupControl == "matched-clock-mode-replacement" ||
                    KytonCleanupControl == "matched-clock-input-replacement" ||
                    KytonCleanupControl == "matched-clock-same-world";
                if (pulseControl && manualClock && !Game.Instance.IsPaused)
                    return ObserveKytonMatchedStep(() => AdvanceKytonMatchedStep(manualClock));
                return AdvanceKytonMatchedStep(manualClock);
            }
            var fixture = _sprint25Fixture;
            bool shared = fixture.OwnedSummonCapture != null;
            bool sharedModeCaptured = fixture.KytonSharedPhaseAdmitted;
            bool firstPulseControl = shared && !sharedModeCaptured && KytonCleanupControl == "overhaul-first-pulse-input";
            if (firstPulseControl) Game.Instance.IsPaused = false;
            bool pulseWanted = manualClock && !Game.Instance.IsPaused;
            bool pulseAdmitted = manualClock && (!shared || sharedModeCaptured);
            if (!sharedModeCaptured && KytonCleanupControl == "overhaul-phase-activation-input")
                return ObserveKytonPhaseActivation(fixture, () => AdvanceSharedSprint25Review(fixture, pulseAdmitted));
            if (fixture.KytonLeaseInputControlReady)
            {
                fixture.KytonLeaseInputControlReady = false;
                return ObserveKytonSharedLeaseInput(fixture, () => AdvanceSharedSprint25Review(fixture, pulseAdmitted));
            }
            if (sharedModeCaptured && fixture.KytonSharedPulseControlReady && pulseWanted)
            {
                fixture.KytonSharedPulseControlReady = false;
                return ObserveKytonMatchedStep(() => AdvanceSharedSprint25Review(fixture, pulseAdmitted), shared: true);
            }
            bool continues = AdvanceSharedSprint25Review(fixture, pulseAdmitted);
            if (firstPulseControl)
            {
                bool enteredWithoutPulse = pulseWanted && !pulseAdmitted && continues &&
                    fixture.KytonSharedPhaseAdmitted && _kytonSharedIteratorEntries == 1 &&
                    _sprint25Clock.Pulses == 0 && _sprint25Clock.ActorTickEntries == 0;
                Sprint25Check("kyton-shared-first-update-admission", enteredWithoutPulse, new JObject {
                    ["firstUpdateWasUnpaused"] = pulseWanted,
                    ["firstUpdateActorEntries"] = _sprint25Clock.ActorTickEntries,
                    ["firstUpdateIteratorEntries"] = _kytonSharedIteratorEntries,
                    ["contextAdmittedByFirstIteratorEntry"] = fixture.KytonSharedPhaseAdmitted },
                    "The first unpaused outer update enters the actual shared iterator while native pulses await admitted context.");
            }
            return continues;
        }

        private bool AdvanceSharedSprint25Review(ExpandedSummoningCorrectionFixture fixture, bool manualClock)
        {
            RequireSharedKytonContext(fixture, "before shared clock");
            if (manualClock)
            {
                if (_kytonProfileRequiresOwnedWorld)
                    _sprint25Clock.Pulse(() => KytonProfileWorldPermitsObservation("manual clock restoration") &&
                        (fixture.SharedRecoveryModeCurrent?.Invoke() ?? true), RequireKytonPulseBoundary);
                else _sprint25Clock.Pulse();
            }
            RequireKytonProfileWorld("after fixture clock");
            RequireSharedKytonContext(fixture, "before shared observer");
            if (fixture.OwnedSummonCapture != null) _kytonSharedIteratorEntries++;
            bool continues = _sprint25Steps.MoveNext();
            RequireKytonProfileWorld("after fixture observer");
            if (continues) RequireSharedKytonContext(fixture, "after shared observer");
            return continues;
        }

        private void RequireSharedKytonContext(ExpandedSummoningCorrectionFixture fixture, string boundary)
        {
            if (fixture.SharedRecoveryModeCurrent == null) return;
            // The active native Default lease already accounts for its own
            // UI work. Outside that lease, use the shared phase's whole context.
            bool current = Cleanup2NativeDefaultPending ? _cleanup2NativeDefaultOwner.Current : CanUseKytonFixtureWorld(fixture);
            if (current) return;
            _kytonObservationRefusal = _kytonObservationRefusal ?? boundary;
            throw new KytonProfileWorldRefused(_kytonObservationRefusal);
        }

        private bool AdvanceKytonMatchedStep(bool manualClock) =>
            _kytonComparisonMode.Step(
                () =>
                {
                    RequireKytonProfileWorld("before matched clock");
                    if (manualClock)
                        _sprint25Clock.Pulse(() => KytonProfileWorldPermitsObservation("matched clock restoration") &&
                            _kytonComparisonMode.Current("clock restoration"), RequireKytonPulseBoundary);
                },
                () =>
                {
                    RequireKytonProfileWorld("after matched clock");
                    _kytonMatchedObserverEntries++;
                    bool advanced = _sprint25Steps.MoveNext();
                    RequireKytonProfileWorld("after matched observer");
                    return advanced;
                });

        private static Action<UnitEntityData> _kytonAfterNativeAction;

        private static void ObserveKytonNativeAction(UnitEntityData __0) => _kytonAfterNativeAction?.Invoke(__0);

        private bool ObserveKytonMatchedStep(Func<bool> step, bool shared = false)
        {
            var fixture = _sprint25Fixture;
            var player = fixture.IntakePlayer;
            var game = fixture.IntakeGame;
            var oldAnchor = player.MainCharacter.Value;
            var main = typeof(Player).GetField("m_MainCharacter", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            if (main?.FieldType != typeof(UnitReference) || _kytonAfterNativeAction != null)
                throw new InvalidOperationException("The native matched-action observation cannot be installed.");
            var prior = (UnitReference)main.GetValue(player);
            bool oldPause = game.IsPaused;
            bool replaceMain = KytonCleanupControl == "matched-clock-main-replacement";
            bool inputOnly = (shared && KytonCleanupControl != "overhaul-interlease-same-context" &&
                KytonCleanupControl != "overhaul-final-census") ||
                KytonCleanupControl == "matched-clock-input-replacement";
            bool substitute = replaceMain || inputOnly || KytonCleanupControl == "matched-clock-mode-replacement";
            var originalInput = game.SelectedAbilityHandler;
            var substituteInput = inputOnly ? new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler() : null;
            int entries = shared ? _kytonSharedIteratorEntries : _kytonMatchedObserverEntries;
            int movement = _sprint25Clock.MovementTicks;
            int actors = _sprint25Clock.ActorTickEntries, actions = _sprint25Clock.ActionsEntered;
            int completedPulses = _sprint25Clock.Pulses;
            bool changed = false, earlyActorHadMovement = false, stepReturned = false;
            int nativeActionReturns = 0;
            var clock = _sprint25Clock;
            var modes = KytonModeStack(game);
            var stackBefore = modes.ToArray();
            Kingmaker.GameModes.GameMode[] foreignStack = null;
            var nativeAction = _sprint25Clock.NativeActionMethod;
            var hook = HarmonyInstance.Create("KMG.KytonMatchedAction." + _request.RunId);
            var postfix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonNativeAction),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            try
            {
                _kytonAfterNativeAction = unit =>
                {
                    if (++nativeActionReturns != 1 || !substitute) return;
                    earlyActorHadMovement = unit.View?.MovementAgent != null;
                    if (replaceMain) main.SetValue(player, (UnitReference)fixture.Caster);
                    if (inputOnly) SetExactProperty(game, nameof(Game.SelectedAbilityHandler), substituteInput);
                    else game.IsPaused = true;
                    foreignStack = modes.Where(mode => !clock.OwnsPulseToken(mode)).ToArray();
                    changed = ReferenceEquals(game.Player, player) &&
                        (inputOnly ? ReferenceEquals(game.SelectedAbilityHandler, substituteInput) : game.IsPaused) &&
                        ReferenceEquals(player.MainCharacter.Value, replaceMain ? fixture.Caster : oldAnchor) &&
                        player.Party.Any(member => ReferenceEquals(member, oldAnchor));
                };
                hook.Patch(nativeAction, null, new HarmonyMethod(postfix), null);
                bool result = step();
                stepReturned = true;
                if (!substitute) fixture.KytonIteratorAtCleanupControl = result;
                return result;
            }
            finally
            {
                var observerEntries = (shared ? _kytonSharedIteratorEntries : _kytonMatchedObserverEntries) - entries;
                var movementTicks = _sprint25Clock.MovementTicks - movement;
                var actorEntries = _sprint25Clock.ActorTickEntries - actors;
                var actionEntries = _sprint25Clock.ActionsEntered - actions;
                bool preservedPause = game.IsPaused;
                bool preservedInput = inputOnly && ReferenceEquals(game.SelectedAbilityHandler, substituteInput) &&
                    modes.SequenceEqual(stackBefore) && ReferenceEquals(player.MainCharacter.Value, oldAnchor);
                _kytonAfterNativeAction = null;
                try { hook.Unpatch(nativeAction, HarmonyPatchType.Postfix, hook.Id); }
                finally
                {
                    if (inputOnly && preservedInput &&
                        (KytonCleanupControl == "overhaul-early-input-return" || KytonCleanupControl == "overhaul-settings-input" ||
                            KytonCleanupControl == "overhaul-settings-early-input"))
                    {
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), originalInput);
                        bool early = clock.PulseModePending && clock.Pulses == completedPulses &&
                            ReferenceEquals(game.SelectedAbilityHandler, originalInput);
                        Sprint25Check("kyton-shared-input-returned-before-disposal", early, new JObject {
                            ["inputReturned"] = early, ["nativeTimeStillPending"] = clock.PulseModePending },
                            "The exact original input returns before iterator disposal, with the refused pulse still pending.");
                        if (KytonCleanupControl == "overhaul-settings-input") ArmKytonSettingsRecoveryTakeover(fixture, clock);
                        else if (KytonCleanupControl == "overhaul-settings-early-input") ArmKytonEarlySettingsTakeover(fixture, clock);
                        else ArmKytonFinalRetirementControl(fixture, clock, completedPulses);
                    }
                    else if (inputOnly && preservedInput)
                    {
                        _kytonAfterBlockedRecoveryPoll = () =>
                        {
                            bool inert = clock.Pulses == completedPulses &&
                                clock.ActorTickEntries == actors + actorEntries &&
                                clock.MovementTicks == movement + movementTicks &&
                                (shared ? _kytonSharedIteratorEntries : _kytonMatchedObserverEntries) == entries + observerEntries;
                            bool held = ReferenceEquals(game.SelectedAbilityHandler, substituteInput) &&
                                modes.SequenceEqual(stackBefore) && ReferenceEquals(player.MainCharacter.Value, oldAnchor) &&
                                clock.PulseModePending && clock.HooksReleased;
                            Sprint25Check("kyton-pulse-input-preserved-through-recovery", held && inert, new JObject {
                                ["originalWorldAndModes"] = held, ["nativeTimeStillPending"] = clock.PulseModePending,
                                ["requestRemainedInert"] = inert },
                                "Ordinary recovery retains the unoccupied replacement input handler and native time.");
                            if (ReferenceEquals(game.SelectedAbilityHandler, substituteInput))
                                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), originalInput);
                        };
                    }
                    else if (substitute && foreignStack != null)
                    {
                        bool exactBeforeUnpause = game.IsPaused && modes.SequenceEqual(foreignStack) &&
                            clock.PulseTokenRetiredUnderForeignMode && clock.PulseModePending;
                        string unpauseError = null;
                        try { game.IsPaused = oldPause; }
                        catch (Exception error) { unpauseError = error.ToString(); }
                        bool exactAfterUnpause = unpauseError == null && !game.IsPaused &&
                            modes.SequenceEqual(stackBefore) &&
                            ReferenceEquals(player.MainCharacter.Value, replaceMain ? fixture.Caster : oldAnchor);
                        Sprint25Check("kyton-native-unpause-before-recovery-poll", exactBeforeUnpause && exactAfterUnpause,
                            new JObject { ["tokenRetiredBeforeUnpause"] = exactBeforeUnpause,
                                ["nativeStackExactAfterUnpause"] = exactAfterUnpause,
                                ["originalMainHeld"] = !replaceMain,
                                ["nativeTimeStillPending"] = clock.PulseModePending,
                                ["nativeUnpauseError"] = unpauseError },
                            "Native unpause runs immediately after the ordinary pulse unwinds, before recovery and before the substituted MainCharacter returns.");
                        if (replaceMain)
                        {
                            _kytonAfterBlockedRecoveryPoll = () =>
                            {
                                bool held = ReferenceEquals(player.MainCharacter.Value, fixture.Caster) &&
                                    modes.SequenceEqual(stackBefore) && !game.IsPaused && clock.HooksReleased &&
                                    clock.PulseModePending && _kytonDeferredModeFixture == fixture;
                                Sprint25Check("kyton-pulse-retained-after-early-unpause", held, new JObject {
                                    ["replacementPreserved"] = held, ["recoveryState"] = clock.PulseModeRecoveryState },
                                    "The real recovery poll preserves the replacement and retains the native time obligation.");
                                if (!held) throw new InvalidOperationException("The first recovery poll changed the substituted world.");
                                // Return the world under the same mode stack with an
                                // unoccupied but different native input handler.
                                var originalHandler = game.SelectedAbilityHandler;
                                var foreignHandler = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
                                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreignHandler);
                                main.SetValue(player, prior);
                                _kytonAfterBlockedRecoveryPoll = () =>
                                {
                                    bool foreignInputStillPresent = ReferenceEquals(game.SelectedAbilityHandler, foreignHandler);
                                    bool deferred = KytonFixtureWorldCurrent(fixture) && modes.SequenceEqual(stackBefore) &&
                                        foreignInputStillPresent && KytonRecoveryInputAvailable(game) && clock.PulseModePending &&
                                        ReferenceEquals(_kytonDeferredModeFixture, fixture);
                                    Sprint25Check("kyton-pulse-deltas-held-in-foreign-comparison-context", deferred,
                                        new JObject { ["worldCurrent"] = KytonFixtureWorldCurrent(fixture),
                                            ["originalStackUnchanged"] = modes.SequenceEqual(stackBefore),
                                            ["unoccupiedForeignHandlerPreserved"] = foreignInputStillPresent && KytonRecoveryInputAvailable(game),
                                            ["pulseDeltasStillPending"] = clock.PulseModePending },
                                        "World and mode have returned. Only the exact comparison's input identity prevents restoration of native time.");
                                    if (foreignInputStillPresent)
                                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), originalHandler);
                            };
                            };
                        }
                    }
                }
                bool released = !(hook.GetPatchInfo(nativeAction)?.Postfixes.Any(patch => patch.owner == hook.Id) ?? false);
                bool success = released && (substitute
                    ? changed && earlyActorHadMovement && !oldPause && (inputOnly ? preservedInput : preservedPause) && !stepReturned &&
                        nativeActionReturns == 1 && actionEntries == 1 && actorEntries == 1 &&
                        _sprint25Clock.LastPulseActorCount > actorEntries && movementTicks == 0 && observerEntries == 0 &&
                        clock.PulseModePending && (inputOnly || clock.PulseTokenRetiredUnderForeignMode) &&
                        _kytonObservationRefusal == (replaceMain ? "after native action tick" :
                            inputOnly ? "after native action tick (manual pulse input)" : "after native action tick (manual pulse mode)")
                    : stepReturned && nativeActionReturns > 0 && actionEntries > 0 && actorEntries > 0 &&
                        movementTicks > 0 && observerEntries == 1);
                Sprint25Check("kyton-ordinary-matched-step", success, new JObject {
                    ["control"] = KytonCleanupControl, ["sharedIterator"] = shared,
                    ["oldAnchorRetained"] = changed, ["replacementMainSelected"] = replaceMain,
                    ["firstActorHadMovement"] = earlyActorHadMovement,
                    ["foreignPausePreserved"] = substitute && preservedPause,
                    ["foreignInputWithOriginalWorldAndStack"] = preservedInput,
                    ["stepReturned"] = stepReturned, ["nativeActionReturns"] = nativeActionReturns,
                    ["actionEntries"] = actionEntries, ["actorEntries"] = actorEntries,
                    ["admittedActors"] = _sprint25Clock.LastPulseActorCount, ["movementTicks"] = movementTicks,
                    ["observerEntries"] = observerEntries, ["hookReleased"] = released,
                    ["firstRefusal"] = _kytonObservationRefusal, ["unwindFailure"] = clock.PulseUnwindFailure },
                    "The ordinary matched step reaches or refuses the actual clock progression and presentation iterator at the observed native boundary.");
            }
        }

        private void RunKytonDelayedDispatchControl(object token, Game game, Player player, BlueprintAreaPreset preset)
        {
            if (!OwnsKytonEntry(token, game, player, preset))
                throw new InvalidOperationException("The normal delayed callback did not reach its exact dispatch boundary.");
            var state = game.State;
            var replacement = new Player();
            bool replacementRefused;
            try
            {
                state.PlayerState = replacement;
                replacementRefused = !TryDispatchKytonLoad(token, game, player, preset) &&
                    ReferenceEquals(game.Player, replacement);
            }
            finally
            {
                if (ReferenceEquals(game.Player, replacement)) state.PlayerState = player;
            }
            var pending = new KytonPendingDestroyControl();
            player.CrossSceneState.AddEntityData(pending);
            bool crossSceneRefused;
            try
            {
                crossSceneRefused = !TryDispatchKytonLoad(token, game, player, preset) &&
                    ReferenceEquals(game.Player, player) && game.State.LoadedAreaState == null &&
                    game.Player.MainCharacter.Value == null &&
                    ContainsReference(player.CrossSceneState.AllEntityData, pending);
            }
            finally
            {
                player.CrossSceneState.RemoveEntityData(pending);
                pending.Dispose();
            }
            bool baseRegistered = (bool)_summoningProfileEvidence["baseRegisteredBeforeWorldLoad"];
            WaitForKytonHandoffDeadline();
            bool expiredRefused = !KytonEntryTimeRemaining() && !TryDispatchKytonLoad(token, game, player, preset);
            _kytonEntryToken = null;
            bool staleRefused = !TryDispatchKytonLoad(token, game, player, preset);
            var row = new JObject {
                ["replacementRefused"] = replacementRefused, ["cancelledTokenRefused"] = staleRefused,
                ["samePlayerCrossSceneEntryPreserved"] = crossSceneRefused, ["crossSceneEntry"] = pending.UniqueId,
                ["baseSceneRegisteredBeforeDelay"] = baseRegistered, ["expiredCallbackRefused"] = expiredRefused,
                ["nativeLoadEntries"] = _summoningProfileScenes.NativeNewGameCalls,
                ["loadDispatched"] = _kytonProfileLoadDispatched,
                ["originalPlayerReturned"] = ReferenceEquals(game.Player, player) };
            _summoningProfileEvidence["kytonDelayedDispatchControl"] = row;
            _summoningProfileResult = CreateResult(RuntimeTestStatuses.Fail, new List<RuntimeTestAssertion> {
                Assertion("kyton-delayed-dispatch-refused", "zero native loads after replacement and cancellation",
                    row.ToString(Formatting.None), replacementRefused && crossSceneRefused && expiredRefused &&
                        baseRegistered && staleRefused && !_kytonProfileLoadDispatched &&
                        _summoningProfileScenes.NativeNewGameCalls == 0 && ReferenceEquals(game.Player, player),
                    "The actual delayed callback invokes the production dispatch boundary with both a replacement player and a cancelled transition.")
            }, null);
            RefuseKytonEntry("delayed native dispatch control");
        }

        private void RunKytonFirstAreaReplacementControl(Game game, bool baseLoaded, bool exactArea,
            bool loadedState, bool mainPresent, bool partyState)
        {
            if (_kytonProfileWorldCurrent != null)
                throw new InvalidOperationException("The initial control requires an unbound native profile.");
            var state = game.State;
            var original = state.LoadedAreaState;
            var originalPlayer = game.Player;
            var replacement = new AreaPersistentState(original.Blueprint);
            var originalAnchor = originalPlayer.MainCharacter.Value;
            var pending = new KytonPendingDestroyControl();
            replacement.MainState.AddEntityData(pending);
            pending.Destroy();
            var row = new JObject();
            bool interrupted = false;
            bool release = false;
            WithKytonTeardownObservation(() =>
            {
                int foreignResets = 0;
                _kytonAllowNativeReset = observed =>
                {
                    if (!ReferenceEquals(observed, game) || !ReferenceEquals(state.LoadedAreaState, replacement))
                        return true;
                    foreignResets++;
                    return false;
                };
                try
                {
                    SetExactProperty(state, "LoadedAreaState", replacement);
                    try { RequireSummoningProfileFirstArea(game, baseLoaded, exactArea, loadedState, mainPresent, partyState); }
                    catch (KytonProfileWorldRefused error) { row["admissionRefusal"] = error.Message; }
                    bool resetRefused = !TryResetSummoningProfileNativeWorld();
                    bool pendingPreserved = pending.ShouldBeDestroyed && !pending.Destroyed &&
                        ReferenceEquals(pending.HoldingState, replacement.MainState) &&
                        ContainsReference(replacement.MainState.AllEntityData, pending);
                    bool replacementCurrent = ReferenceEquals(state.LoadedAreaState, replacement);
                    bool samePlayerAndAnchor = ReferenceEquals(game.Player, originalPlayer) &&
                        ReferenceEquals(game.Player.MainCharacter.Value, originalAnchor);
                    bool sameResolvableArea = replacement.Area != null && ReferenceEquals(replacement.Blueprint, original.Blueprint) &&
                        !ReferenceEquals(_summoningProfileScenes.InstalledKytonArea, replacement);
                    interrupted = row["admissionRefusal"] != null && resetRefused && foreignResets == 0 &&
                        pendingPreserved && replacementCurrent && samePlayerAndAnchor && sameResolvableArea &&
                        _kytonProfileWorldCurrent == null;
                    row["samePlayerAndPrivateAnchor"] = samePlayerAndAnchor;
                    row["replacementHasSameResolvableBlueprint"] = sameResolvableArea;
                    row["pendingEntity"] = pending.UniqueId;
                    row["preservedPending"] = pendingPreserved;
                    row["foreignResetCalls"] = foreignResets;
                    row["resetRefused"] = resetRefused;
                    row["replacementStillCurrent"] = replacementCurrent;
                    row["profileStillUnbound"] = _kytonProfileWorldCurrent == null;
                }
                finally
                {
                    if (ReferenceEquals(state.LoadedAreaState, replacement)) SetExactProperty(state, "LoadedAreaState", original);
                    replacement.MainState.RemoveEntityData(pending);
                    pending.Dispose();
                    replacement.Dispose();
                }
            }, released => release = released);

            // Keep the original native world identifiable while withholding
            // one observer-readiness predicate. Ordinary first-area failure
            // then runs its real reset path on the original only.
            try { RequireSummoningProfileFirstArea(game, false, exactArea, loadedState, mainPresent, partyState); }
            catch (InvalidOperationException failure)
            {
                bool identified = !(failure is KytonProfileWorldRefused) && KytonProfileWorldExact() &&
                    ReferenceEquals(_summoningProfileScenes.InstalledKytonArea, original);
                row["identifiedOriginalWithIncompleteReadiness"] = identified;
                row["temporaryHooksReleased"] = release;
                row["originalAdmissionFailure"] = failure.Message;
                _summoningProfileEvidence["kytonFirstAreaReplacement"] = row;
                _summoningProfileResult = CreateResult(RuntimeTestStatuses.Fail, new List<RuntimeTestAssertion> {
                    Assertion("kyton-first-area-replacement-control",
                        "foreign admission and reset refuse; identifiable partial original can reset",
                        row.ToString(Formatting.None), interrupted && identified && release,
                        "Actual first-area admission and reset guards with the same player and a replacement loaded-area instance.")
                }, null);
                throw;
            }
            throw new InvalidOperationException("The first-area control unexpectedly admitted incomplete readiness.");
        }

        private void RunKytonSharedBoundaryControl(string phase, bool setup)
        {
            RequireKytonProfileWorld("before shared replacement control");
            var game = Game.Instance;
            var state = game.State;
            var original = state.LoadedAreaState;
            var replacement = new AreaPersistentState(original.AreaGuid);
            var anchor = game.Player.MainCharacter.Value;
            var creator = game.EntityCreator;
            var queue = creator.CreationQueue as IList<EntityCreationController.CreateEntry>;
            if (queue == null) throw new InvalidOperationException("The native creation queue is unavailable.");
            var originalQueue = queue.ToArray();
            var originalUnits = SnapshotReferences(game.State.Units.All);
            var fixture = _sprint25Fixture;
            var iterator = _sprint25Steps;
            int? pulses = _sprint25Clock?.Pulses;
            int rows = _sprint25Rows.Count;
            int? ownedActors = fixture?.Created.Count;
            UnitEntityData marker = null;
            KytonProfileWorldRefused refusal = null;
            var row = new JObject { ["initialSetup"] = setup };
            bool boundaryPreserved = false;
            bool markerRetired = false;
            try
            {
                marker = creator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter,
                    anchor.Position, Quaternion.identity, replacement.MainState);
                var withMarker = queue.ToArray();
                if (marker == null || marker.IsInState ||
                    withMarker.Count(entry => ReferenceEquals(entry.Entity, marker) &&
                        ReferenceEquals(entry.State, replacement.MainState)) != 1)
                    throw new InvalidOperationException("The replacement creation control was not pending under its exact state.");

                SetExactProperty(state, "LoadedAreaState", replacement);
                try { AdvanceSprint25Review(phase, skipInitialManualPulse: false); }
                catch (KytonProfileWorldRefused error) { refusal = error; }
                bool queuePreserved = queue.SequenceEqual(withMarker) && !marker.IsInState;
                bool censusPreserved = SameReferences(originalUnits, SnapshotReferences(game.State.Units.All));
                bool observerUnchanged = ReferenceEquals(iterator, _sprint25Steps) && rows == _sprint25Rows.Count &&
                    pulses == _sprint25Clock?.Pulses && ownedActors == _sprint25Fixture?.Created.Count;
                bool fixturePreserved = ReferenceEquals(fixture, _sprint25Fixture) && (fixture == null) == setup;
                bool replacementCurrent = ReferenceEquals(state.LoadedAreaState, replacement);
                boundaryPreserved = refusal != null && queuePreserved && censusPreserved &&
                    observerUnchanged && fixturePreserved && replacementCurrent;
                row["refusal"] = refusal?.Message;
                row["replacementPendingActor"] = marker.UniqueId;
                row["queuePreserved"] = queuePreserved;
                row["unitCensusPreserved"] = censusPreserved;
                row["observerUnchanged"] = observerUnchanged;
                row["fixturePreserved"] = fixturePreserved;
                row["replacementStillCurrent"] = replacementCurrent;
                row["noCasterAtDeferredSetup"] = setup ? (bool?)(_sprint25Fixture == null) : null;
            }
            finally
            {
                if (ReferenceEquals(state.LoadedAreaState, replacement))
                    SetExactProperty(state, "LoadedAreaState", original);
                if (!KytonProfileWorldExact())
                    throw new InvalidOperationException("The shared control's original world did not return.");
                if (marker != null && !marker.IsInState)
                {
                    int removed = ExpandedSummoningNativeProfilePolicy.RemoveOwnedCreation(queue, marker,
                        replacement.MainState, entry => entry.Entity, entry => entry.State);
                    markerRetired = removed == 1 && RetireUnregisteredKytonActor(marker);
                }
            }
            row["exactControlMarkerRetired"] = markerRetired;
            row["originalQueueRestored"] = queue.SequenceEqual(originalQueue);
            Sprint25Check(setup ? "kyton-shared-deferred-setup-refused" : "kyton-shared-later-advance-refused",
                boundaryPreserved && markerRetired && queue.SequenceEqual(originalQueue), row,
                "Shared production polling refuses after world replacement before fixture creation, queue processing, manual clock or iterator advancement.");
            if (refusal == null) throw new InvalidOperationException("The shared phase did not refuse a replaced world.");
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(refusal).Throw();
        }

        private void RunKytonPartialSetupControls()
        {
            _kytonPartialSetupControlsActive = true;
            try
            {
                foreach (var probe in new[] { KytonSetupProbe.AfterHook, KytonSetupProbe.QueuedCaster })
                {
                    try
                    {
                        _kytonComparisonMode.BeginSetup(() =>
                            BeginExpandedSummoningCorrectionFixture("KMG_Runtime_KytonRollback", probe));
                        throw new InvalidOperationException("The selected native rollback probe returned a fixture.");
                    }
                    catch (KytonSetupProbeFailure error)
                    {
                        Sprint25Check("kyton-partial-setup-control-" + probe, true, new JObject { ["originalError"] = error.Message },
                            "The original induced setup exception survives exact request-owned cleanup.");
                    }
                }
            }
            finally { _kytonPartialSetupControlsActive = false; }
        }

        private bool PollKytonQueuedTargetControl()
        {
            if (_kytonQueuedRetirement == null)
            {
                RunKytonQueuedTargetControl();
                return false;
            }

            var fixture = _kytonQueuedRetirement;
            if (!KytonFixtureWorldCurrent(fixture) ||
                !(fixture.ComparisonTeardownModeCurrent?.Invoke() ?? false) ||
                _kytonQueuedRetirementFrame < 0 || Time.frameCount <= _kytonQueuedRetirementFrame) return false;
            if (KytonCleanupControl == "queued-target-input" && !_kytonTargetObservationInterrupted)
            {
                _kytonTargetObservationInterrupted = true;
                var game = fixture.IntakeGame;
                var original = game.SelectedAbilityHandler;
                var foreign = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool retained = ReferenceEquals(_kytonQueuedRetirement, fixture) &&
                        ReferenceEquals(game.SelectedAbilityHandler, foreign) && KytonResetEntries() == 0;
                    Sprint25Check("kyton-queued-target-witness-pending", retained,
                        new JObject { ["retirementStillPending"] = retained, ["nativeResets"] = KytonResetEntries() },
                        "The ordinary reset poll cannot consume the unobserved retirement under replacement input.");
                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            }
            if (!(fixture.ComparisonTeardownModeCurrent?.Invoke() ?? false)) return false;
            bool blueprintRetired = fixture.HostileBlueprint == null;
            bool factionRetired = fixture.OwnedHostileFaction == null;
            bool viewDestroyed = fixture.QueuedHostileView == null;
            if ((!blueprintRetired || !factionRetired || !viewDestroyed) &&
                Time.frameCount <= _kytonQueuedRetirementFrame + 3) return false;
            var receipt = fixture.CleanupReceipt;
            receipt["originalError"] = fixture.KytonQueuedTargetOriginalError;
            receipt["pendingTargetEntriesWithdrawn"] = fixture.KytonQueuedTargetWithdrawals;
            receipt["retirementRequestedFrame"] = _kytonQueuedRetirementFrame;
            receipt["retirementObservedFrame"] = Time.frameCount;
            receipt["targetBlueprintDestroyed"] = blueprintRetired;
            receipt["targetFactionDestroyed"] = factionRetired;
            receipt["exactQueuedTargetViewDestroyed"] = viewDestroyed;
            bool targetRetired = (int)receipt["pendingTargetEntriesWithdrawn"] == 1 &&
                !string.IsNullOrEmpty((string)receipt["targetReference"]) &&
                (bool)receipt["targetDependenciesRetirementRequested"] && blueprintRetired && factionRetired && viewDestroyed;
            if (targetRetired || receipt["retirementRefusalRecorded"]?.Value<bool>() != true)
            {
                receipt["retirementRefusalRecorded"] = !targetRetired;
                Sprint25Check("kyton-queued-outdoor-target", targetRetired, receipt,
                    "The original outdoor failure is retained. Only verified next-frame target, view and dependency retirement permits reset.");
                WriteKytonControlRows();
            }
            if (targetRetired) _kytonQueuedRetirement = null;
            return targetRetired;
        }

        private void RunKytonQueuedTargetControl()
        {
            var fixture = _kytonComparisonMode.BeginSetup(() =>
                BeginExpandedSummoningCorrectionFixture("KMG_Runtime_KytonOutdoorRollback"));
            var creator = fixture.IntakeGame.EntityCreator;
            var queue = creator.CreationQueue as IList<Kingmaker.Controllers.EntityCreationController.CreateEntry>;
            var before = queue?.ToArray();
            var controls = new List<UnitEntityData>();
            var controlEntriesWithdrawn = new HashSet<UnitEntityData>();
            // While input is held, ordinary engine creator ticks can register these
            // control-owned entries in the exact fixture scene. That registration is
            // attributable to the control, not a cleanup loss of an unrelated entry.
            var controlsRegisteredNatively = new HashSet<UnitEntityData>();
            var nativeControlViews = new Dictionary<UnitEntityData, GameObject>();
            var nativeControlViewDestroyRequested = new HashSet<UnitEntityData>();
            bool RegisteredInFixtureScene(UnitEntityData unit) => unit != null && unit.IsInState &&
                ReferenceEquals(unit.HoldingState, fixture.Scene);
            UnitEntityData witnessActor = null;
            GameObject witnessView = null;
            int witnessViewId = 0;
            bool witnessSettled = false;
            var priorKnownRegistration = fixture.KytonKnownControlRegistration;
            fixture.KytonKnownControlRegistration = entry =>
                (priorKnownRegistration?.Invoke(entry) ?? false) ||
                (ReferenceEquals(entry.State, fixture.Scene) && entry.Entity is UnitEntityData unit &&
                    controls.Any(control => ReferenceEquals(control, unit)) && RegisteredInFixtureScene(unit));
            bool SettleQueueControls()
            {
                if (before == null) return false;
                foreach (var control in controls.Where(unit => unit != null).ToArray())
                {
                    if (!CanUseKytonFixtureWorld(fixture)) return false;
                    if (control.IsInState || controlsRegisteredNatively.Contains(control))
                    {
                        if (!controlsRegisteredNatively.Contains(control))
                        {
                            if (!RegisteredInFixtureScene(control) ||
                                queue.Any(entry => ReferenceEquals(entry.Entity, control))) return false;
                            AccountKytonNativeControlRegistration(fixture, control);
                            controlsRegisteredNatively.Add(control);
                        }
                        if (!control.Destroyed && !control.ShouldBeDestroyed)
                        {
                            if (!RegisteredInFixtureScene(control)) return false;
                            // Keep the exact view: Dispose detaches it before Unity destroys it at frame end.
                            var currentView = control.View;
                            if (currentView != null && !ReferenceEquals(currentView.Data, control)) return false;
                            nativeControlViews[control] = currentView == null ? null : currentView.gameObject;
                            if (KytonCleanupControl == "queued-target-input" && witnessActor == null &&
                                currentView != null && currentView.gameObject.activeSelf)
                            {
                                // The native destroyer schedules a still-linked view for end-of-frame destruction.
                                // For this control only, unlink its exact back-reference before native actor removal.
                                witnessActor = control;
                                witnessView = currentView.gameObject;
                                witnessViewId = witnessView.GetInstanceID();
                                ((Kingmaker.View.EntityViewBase)currentView).Data = null;
                                bool exactUnlinked = currentView != null && ReferenceEquals(control.View, currentView) &&
                                    currentView.Data == null && witnessView != null && witnessView.activeSelf;
                                Sprint25Check("kyton-detached-control-view-prepared", exactUnlinked,
                                    new JObject { ["viewInstanceId"] = witnessViewId, ["exactViewUnlinked"] = exactUnlinked },
                                    "The original active native view survives the control's actor removal for guarded retirement.");
                            }
                        }
                        if (!CanUseKytonFixtureWorld(fixture)) return false;
                        if (!control.Destroyed && !control.ShouldBeDestroyed)
                        {
                            if (!RegisteredInFixtureScene(control)) return false;
                            control.Destroy();
                        }
                        if (!CanUseKytonFixtureWorld(fixture)) return false;
                        // Tick the destroyer only until the exact actor is retired.
                        if (!(control.Destroyed && !control.IsInState) && !TryTickKytonFixtureDestroyer(fixture)) return false;
                        if (!control.Destroyed || control.IsInState || ContainsReference(fixture.AllUnits, control) ||
                            control.View != null) return false;
                        nativeControlViews.TryGetValue(control, out var controlView);
                        if (!RetireKytonDetachedView(fixture, control, controlView, nativeControlViewDestroyRequested, () =>
                        {
                            if (!ReferenceEquals(control, witnessActor) || !ReferenceEquals(controlView, witnessView)) return;
                            var game = fixture.IntakeGame;
                            var original = game.SelectedAbilityHandler;
                            var foreign = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                            _kytonAfterBlockedRecoveryPoll = () =>
                            {
                                try
                                {
                                    bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign);
                                    bool exactPending = nativeControlViews.TryGetValue(control, out var pending) &&
                                        ReferenceEquals(pending, witnessView) && pending != null && !pending.activeSelf &&
                                        control.View == null;
                                    int requests = nativeControlViewDestroyRequested.Contains(control) ? 1 : 0;
                                    Sprint25Check("kyton-detached-control-view-held", held && exactPending && requests == 0,
                                        new JObject { ["viewInstanceId"] = witnessViewId, ["foreignInputHeld"] = held,
                                            ["exactViewPending"] = exactPending, ["destructionRequests"] = requests },
                                        "The held recovery poll leaves the same deactivated detached view pending without requesting destruction.");
                                }
                                finally
                                {
                                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                                }
                            };
                        })) return false;
                        if (ReferenceEquals(control, witnessActor))
                        {
                            witnessSettled = ReferenceEquals(controlView, witnessView) && witnessView == null &&
                                nativeControlViewDestroyRequested.Contains(control);
                            Sprint25Check("kyton-detached-control-view-recovered", witnessSettled,
                                new JObject { ["viewInstanceId"] = witnessViewId, ["exactViewDestroyed"] = witnessSettled },
                                "After original custody returns, cleanup requests and verifies retirement of that same view.");
                        }
                        nativeControlViews.Remove(control);
                        controls.Remove(control);
                        continue;
                    }
                    if (!controlEntriesWithdrawn.Contains(control))
                    {
                        var entries = queue.Where(entry => ReferenceEquals(entry.Entity, control) &&
                            ReferenceEquals(entry.State, fixture.Scene)).ToArray();
                        if (entries.Length != 1 || !queue.Remove(entries[0])) return false;
                        controlEntriesWithdrawn.Add(control);
                        AccountKytonControlCreation(fixture, entries[0]);
                    }
                    if (!RetireUnregisteredKytonActor(control, fixture)) return false;
                    controls.Remove(control);
                }
                if (!queue.SequenceEqual(before)) return false;
                if (KytonCleanupControl == "queued-target-input")
                    Sprint25Check("kyton-detached-control-view-control-reached", witnessSettled,
                        new JObject { ["exactRetirementObserved"] = witnessSettled },
                        "The deactivation takeover control reaches verified retirement.");
                Sprint25Check("kyton-queued-outdoor-controls-retired",
                    controlEntriesWithdrawn.Count + controlsRegisteredNatively.Count == 2 &&
                    !controlEntriesWithdrawn.Overlaps(controlsRegisteredNatively), new JObject {
                    ["controlCount"] = controlEntriesWithdrawn.Count + controlsRegisteredNatively.Count,
                    ["withdrawnFromQueue"] = controlEntriesWithdrawn.Count,
                    ["registeredByEngineThenRetired"] = controlsRegisteredNatively.Count, ["intakeQueuePreserved"] = true },
                    "The independently owned queue controls were withdrawn, or retired after native registration, once the outdoor rollback was measured.");
                return true;
            }
            fixture.KytonSettleQueueControls = SettleQueueControls;
            bool teardownAttempted = false;
            try
            {
                if (before == null) throw new InvalidOperationException("Native creation queue is unavailable.");
                bool cleaned = false;
                try
                {
                    ExpandedSummoningNativeProfilePolicy.CompleteFixtureSetup<bool>(() =>
                    {
                        var donor = Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter;
                        for (int index = 0; index < 2; index++)
                            controls.Add(creator.SpawnUnit(donor, fixture.Caster.Position, Quaternion.identity, fixture.Scene));
                        if (controls.Any(unit => unit == null || unit.IsInState ||
                            !queue.Any(entry => ReferenceEquals(entry.Entity, unit) && ReferenceEquals(entry.State, fixture.Scene))))
                            throw new InvalidOperationException("The independent control actors were not queued.");
                        try { CreateSprint32TurnHostile(fixture, KytonSetupProbe.QueuedOutdoorTarget); }
                        catch (KytonSetupProbeFailure)
                        {
                            if (fixture.HostileBlueprint == null || fixture.OwnedHostileFaction == null ||
                                !ReferenceEquals(fixture.Hostile.Blueprint, fixture.HostileBlueprint) ||
                                !ReferenceEquals(fixture.Hostile.Blueprint.Faction, fixture.OwnedHostileFaction))
                                throw new InvalidOperationException("The outdoor target's exact private dependencies were not live at queueing.");
                            fixture.QueuedHostileView = fixture.Hostile.View.gameObject;
                            if (fixture.QueuedHostileView == null)
                                throw new InvalidOperationException("The outdoor target's exact view was not live at queueing.");
                            throw;
                        }
                        throw new InvalidOperationException("The queued outdoor failure did not fire.");
                    }, () =>
                    {
                        teardownAttempted = true;
                        EndExpandedSummoningCorrectionFixture(fixture, out cleaned, partial: true);
                        fixture.KytonQueuedTargetWithdrawals = fixture.CleanupReceipt["pendingTargetEntriesWithdrawn"]?.Value<int>() ?? 0;
                        if (!cleaned && (fixture.DestroyerOwnershipLost || fixture.KytonFixtureViewRetirementPending))
                        {
                            RetainKytonDeferredRecovery(fixture, null, _kytonComparisonMode);
                            RecordKytonDeferredTargetQueue(fixture, queue, controls);
                        }
                        else if (!cleaned) throw new InvalidOperationException("Queued outdoor teardown left an unresolved difference.");
                    });
                }
                catch (KytonSetupProbeFailure error)
                {
                    fixture.KytonQueuedTargetOriginalError = error.Message;
                    fixture.CleanupReceipt["originalError"] = error.Message;
                    fixture.CleanupReceipt["controlActors"] = new JArray(controls.Select(unit => unit.UniqueId));
                    fixture.CleanupReceipt["bothTargetDependenciesLiveAtQueue"] = true;
                    _kytonQueuedRetirement = fixture;
                    _kytonQueuedRetirementFrame = cleaned ? Time.frameCount : -1;
                    if (!cleaned) throw;
                }
            }
            finally
            {
                if (!teardownAttempted) EndExpandedSummoningCorrectionFixture(fixture, out _, partial: true);
                if (SettleQueueControls()) fixture.KytonSettleQueueControls = null;
                else RetainKytonDeferredRecovery(fixture, null, _kytonComparisonMode);
            }
        }

        private void RunKytonIteratorCleanupControl(string control)
        {
            switch (control)
            {
                case "iterator-same-world":
                case "overhaul-idle-dialog-intake":
                case "overhaul-interlease-same-context":
                case "overhaul-final-census":
                case "matched-clock-same-world":
                    var fixture = _sprint25Fixture;
                    CleanupSprint25NativeReview();
                    bool retired = fixture.KytonRetiredSummons.Count == 1 && fixture.KytonRetiredSummons.All(unit => unit.Destroyed);
                    bool released = fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true &&
                        fixture.CleanupReceipt?["captureActive"]?.Value<bool>() == false && !Cleanup2NativeDefaultPending;
                    Sprint25Check("kyton-production-iterator-control", retired && released,
                        new JObject { ["control"] = control, ["iteratorRetiredOwnedSummon"] = retired,
                            ["requestHooksReleased"] = released },
                        "The active daylight iterator retired its summon and released its native Default lease through the ordinary enclosing cleanup.");
                    break;
                case "iterator-interior-input":
                    ObserveKytonInteriorInputDisposal(_sprint25Fixture);
                    break;
                case "iterator-narrative-setup-fault":
                case "iterator-narrative-progress-fault":
                case "iterator-narrative-lost-surface":
                case "iterator-narrative-recovery":
                    ObserveKytonDaylightNarrativeDisposal(_sprint25Fixture);
                    break;
                case "shared-two-actor-retirement":
                    ObserveKytonTwoActorRetirement(_sprint25Fixture);
                    break;
                case "shared-combat-input":
                    ObserveKytonCombatDisposal(_sprint25Fixture);
                    break;
                case "overhaul-lease-pop-input":
                case "overhaul-pushed-modal":
                    ObserveKytonInputRecoveryControl(_sprint25Fixture, modal: true, requirePushedLease: true);
                    break;
                case "iterator-mode-replacement":
                    ObserveKytonModeDisposalControl(_sprint25Fixture);
                    break;
                case "iterator-modal-recovery":
                case "iterator-targeting-recovery":
                    ObserveKytonInputRecoveryControl(_sprint25Fixture, control == "iterator-modal-recovery");
                    break;
                case "iterator-replacement":
                case "motion-replacement":
                    RunKytonReplacementDestroyerControl(_sprint25Fixture, control == "motion-replacement");
                    break;
                case "overhaul-unwind-replacement":
                case "overhaul-interlease-replacement":
                case "overhaul-interlease-mode":
                    RunKytonOverhaulUnwindControl(_sprint25Fixture, control != "overhaul-unwind-replacement",
                        modeOnly: control == "overhaul-interlease-mode");
                    break;
                case "shared-advance-replacement":
                    RunKytonSharedBoundaryControl(RuntimeTestRequestParser.Sprint32ReviewPhase(_request), setup: false);
                    break;
                case "residual-ownership":
                case "shared-residual-ownership":
                case "overhaul-residual-ownership":
                case "overhaul-residual-callback":
                case "overhaul-residual-census":
                case "overhaul-residual-setup-fault":
                case "overhaul-residual-resume":
                case "overhaul-residual-deferred-fault":
                case "overhaul-late-queue":
                case "overhaul-residual-acquisition-input":
                case "overhaul-recovery-write-fault":
                case "overhaul-residual-queue":
                case "overhaul-synchronous-census":
                    RunKytonResidualOwnershipControl(_sprint25Fixture, control);
                    break;
                default: throw new InvalidOperationException("Unexpected Kyton cleanup control.");
            }
        }

        private static Stack<Kingmaker.GameModes.GameMode> KytonModeStack(Game game) =>
            (Stack<Kingmaker.GameModes.GameMode>)typeof(Game).GetField("m_GameModes", Cleanup2Fields).GetValue(game);

        private static AbilityData KytonControlSelection(UnitEntityData actor) => new AbilityData(
            ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("5590652e1c2225c4ca30c4a699ab3649"), actor.Descriptor);

        private bool ObserveKytonSharedStartupInput(Game game, Func<bool> poll)
        {
            var original = game.SelectedAbilityHandler;
            var foreign = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
            var main = game.Player.MainCharacter.Value;
            var selection = KytonControlSelection(main);
            var stack = KytonModeStack(game).ToArray();
            var actors = game.State.Units.All.ToArray();
            var clock = game.Player.GameTime;
            var settings = SettingsRoot.Instance;
            bool turnBased = settings.EnableTurnBasedMode.CurrentValue, engagement = settings.PauseOnEngagement.CurrentValue;
            SetExactProperty(foreign, nameof(foreign.Ability), selection);
            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
            bool recoveryArmed = false;
            try
            {
                bool refused = poll();
                bool exact = refused && !game.IsPaused && _sprint25Fixture == null && _kytonSharedIteratorEntries == 0 &&
                    ReferenceEquals(game.Player.MainCharacter.Value, main) && KytonModeStack(game).SequenceEqual(stack) &&
                    game.State.Units.All.SequenceEqual(actors) && game.Player.GameTime == clock &&
                    turnBased == settings.EnableTurnBasedMode.CurrentValue && engagement == settings.PauseOnEngagement.CurrentValue &&
                    ReferenceEquals(game.SelectedAbilityHandler, foreign) && ReferenceEquals(foreign.Ability, selection) &&
                    _sprint25Rows.OfType<JObject>().Any(row => (string)row["predicate"] == "execution" &&
                        ((string)row["exception"] ?? "").Contains("before shared fixture setup"));
                Sprint25Check("kyton-occupied-shared-startup-refused", exact, new JObject {
                    ["unpaused"] = !game.IsPaused, ["fixtureNeverCreated"] = _sprint25Fixture == null,
                    ["admittedIteratorEntries"] = _kytonSharedIteratorEntries,
                    ["originalClockActorsAndSettingsPreserved"] = exact,
                    ["foreignSelectionPreserved"] = ReferenceEquals(foreign.Ability, selection) },
                    "Ordinary shared entry refuses the occupied replacement before changing native actors, time or settings.");
                var player = game.Player;
                var area = game.State.LoadedAreaState;
                if (KytonCleanupControl == "overhaul-startup-expiry")
                    RecordKytonLiveBlueprintAfterTerminal(game, () => ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                        ReferenceEquals(foreign.Ability, selection), () =>
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    });
                else ObserveKytonBlockedReset("kyton-shared-startup-reset-held", () =>
                    ReferenceEquals(game.Player, player) && ReferenceEquals(game.State.LoadedAreaState, area) &&
                    ReferenceEquals(game.SelectedAbilityHandler, foreign) && ReferenceEquals(foreign.Ability, selection) &&
                    KytonModeStack(game).SequenceEqual(stack) && game.State.Units.All.SequenceEqual(actors), () =>
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    });
                recoveryArmed = true;
                return refused;
            }
            finally
            {
                if (!recoveryArmed && ReferenceEquals(game.SelectedAbilityHandler, foreign))
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                WriteKytonControlRows();
            }
        }

        private bool ObserveKytonSharedLeaseInput(ExpandedSummoningCorrectionFixture fixture, Func<bool> advance)
        {
            var game = fixture.IntakeGame;
            var handler = game.SelectedAbilityHandler;
            var stack = KytonModeStack(game).ToArray();
            var lease = _cleanup2NativeDefaultOwner;
            var clock = _sprint25Clock;
            int entries = _kytonSharedIteratorEntries;
            if (lease == null || !lease.Current || handler == null || handler.Ability != null)
                throw new InvalidOperationException("The active shared movement lease was not admitted.");
            var chosen = KytonControlSelection(fixture.Caster);
            var before = clock.NativeDefaultGateSnapshot();
            bool advanced = false;
            SetExactProperty(handler, nameof(handler.Ability), chosen);
            try
            {
                clock.ObserveExactNativeActionTick(fixture.Caster);
                bool continues = advance();
                advanced = true;
                return continues;
            }
            finally
            {
                var after = clock.NativeDefaultGateSnapshot();
                bool exact = !advanced && _kytonSharedIteratorEntries == entries &&
                    ReferenceEquals(game.SelectedAbilityHandler, handler) && ReferenceEquals(handler.Ability, chosen) &&
                    KytonModeStack(game).SequenceEqual(stack) && KytonFixtureWorldCurrent(fixture) &&
                    (int)after["nativeDefaultActions"] == (int)before["nativeDefaultActions"] &&
                    (int)after["refusedStaleNativeTicks"] > (int)before["refusedStaleNativeTicks"];
                Sprint25Check("kyton-occupied-shared-active-lease-refused", exact, new JObject {
                    ["ordinaryIteratorEntries"] = _kytonSharedIteratorEntries - entries,
                    ["nativeActionEntries"] = (int)after["nativeDefaultActions"] - (int)before["nativeDefaultActions"],
                    ["refusedNativeTicks"] = (int)after["refusedStaleNativeTicks"] - (int)before["refusedStaleNativeTicks"],
                    ["exactForeignSelectionAndStack"] = exact },
                    "The actual native action hook and ordinary shared iterator both refuse the occupied active lease.");
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool held = ReferenceEquals(game.SelectedAbilityHandler, handler) && ReferenceEquals(handler.Ability, chosen) &&
                        KytonModeStack(game).SequenceEqual(stack) && clock.HooksReleased &&
                        _kytonNativeDefaultRecovery == lease && _kytonDeferredModeFixture == fixture;
                    Sprint25Check("kyton-active-shared-selection-retained", held, new JObject {
                        ["selectionAndStackPreserved"] = held, ["localHooksReleased"] = clock.HooksReleased },
                        "The real recovery poll preserves the occupied handler after local release.");
                    if (ReferenceEquals(handler.Ability, chosen)) SetExactProperty(handler, nameof(handler.Ability), null);
                };
            }
        }

        private void ObserveKytonInteriorInputDisposal(ExpandedSummoningCorrectionFixture fixture)
        {
            var game = fixture.IntakeGame;
            var player = fixture.IntakePlayer;
            var original = game.SelectedAbilityHandler;
            var foreign = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
            var stack = KytonModeStack(game).ToArray();
            var area = game.State.LoadedAreaState;
            var summon = fixture.Created.FirstOrDefault(unit => unit != null && !unit.Destroyed &&
                !ReferenceEquals(unit, fixture.Caster) && !ReferenceEquals(unit, fixture.Hostile));
            if (summon == null || !KytonFixtureWorldCurrent(fixture))
                throw new InvalidOperationException("The actual interior iterator must be holding a live summon.");
            var pending = new KytonPendingDestroyControl();
            area.MainState.AddEntityData(pending);
            pending.Destroy();
            int ticks = 0;
            WithKytonTeardownObservation(() =>
            {
                _kytonObserveDestroyerTick = destroyer =>
                {
                    if (ReferenceEquals(destroyer, game.EntityDestroyer)) ticks++;
                };
                var main = player.MainCharacter.Value;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                CleanupSprint25NativeReview();
                bool exact = ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                    ReferenceEquals(player.MainCharacter.Value, main) && KytonModeStack(game).SequenceEqual(stack) &&
                    ticks == 0 && pending.ShouldBeDestroyed && !pending.Destroyed &&
                    ContainsReference(area.MainState.AllEntityData, pending) && !summon.Destroyed &&
                    fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true;
                Sprint25Check("kyton-interior-input-preserved-through-disposal", exact, new JObject {
                    ["foreignInputAndStackPreserved"] = exact, ["foreignDestroyerTicks"] = ticks,
                    ["pendingEntity"] = pending.UniqueId, ["pendingPreserved"] = !pending.Destroyed,
                    ["summonPreserved"] = !summon.Destroyed },
                    "The ordinary interior disposal retains the marked pending entity and live summon under foreign input.");
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    if (ContainsReference(area.MainState.AllEntityData, pending))
                        area.MainState.RemoveEntityData(pending);
                    if (!pending.Destroyed) pending.Dispose();
                };
            }, released => Sprint25Check("kyton-interior-disposal-observer-released", released,
                new JObject { ["requestHookReleased"] = released }, "Release only the independent teardown observation hooks."));
        }

        private void ArmKytonFinalRetirementControl(ExpandedSummoningCorrectionFixture fixture, Sprint22NativeClock clock, int completedPulses)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler();
            fixture.KytonBeforeDeferredDestroyerAdmission = () =>
            {
                var stack = KytonModeStack(game).ToArray();
                bool pause = game.IsPaused;
                int actions = clock.ActionsEntered, movement = clock.MovementTicks, actors = clock.ActorTickEntries;
                bool alreadySettled = ReferenceEquals(game.SelectedAbilityHandler, original) &&
                    fixture.KytonDeferredClockRestored && clock.HooksReleased && !clock.PulseModePending;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                int blockedPolls = 0;
                void ObserveBlockedRecovery()
                {
                    if (++blockedPolls == 1)
                    {
                        _kytonAfterBlockedRecoveryPoll = ObserveBlockedRecovery;
                        return;
                    }
                    try
                    {
                        bool inert = clock.Pulses == completedPulses && actions == clock.ActionsEntered &&
                            movement == clock.MovementTicks && actors == clock.ActorTickEntries &&
                            fixture.KytonDeferredClockRestored && !clock.PulseModePending;
                        bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                            KytonModeStack(game).SequenceEqual(stack) && game.IsPaused == pause &&
                            fixture.DestroyerOwnershipLost;
                        Sprint25Check("kyton-final-retirement-foreign-input-retained",
                            alreadySettled && held && inert, new JObject {
                            ["inputAndModePreserved"] = held, ["clockSettledAndInert"] = alreadySettled && inert,
                            ["blockedRecoveryPolls"] = blockedPolls },
                            "A second takeover at final retirement leaves the settled clock inert through the next recovery update.");
                    }
                    finally
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    }
                }
                _kytonAfterBlockedRecoveryPoll = ObserveBlockedRecovery;
            };
        }

        private void ObserveKytonModeDisposalControl(ExpandedSummoningCorrectionFixture fixture)
        {
            var lease = _cleanup2NativeDefaultOwner;
            var game = fixture.IntakeGame;
            var stack = (Stack<Kingmaker.GameModes.GameMode>)typeof(Game).GetField("m_GameModes", Cleanup2Fields).GetValue(game);
            var originalStack = stack.ToArray();
            bool intakePause = game.IsPaused;
            var settings = SettingsRoot.Instance.EnableTurnBasedMode;
            var grouped = fixture.Sprint32GroupedAnchor;
            if (lease == null || !lease.Current || intakePause || grouped == null ||
                grouped.IsBrainActive || settings.CurrentValue || fixture.RestoreKytonControlIntake == null)
                throw new InvalidOperationException("The production iterator did not reach its exact native lease with distinguishable settings.");

            game.IsPaused = true;
            var replacementStack = stack.ToArray();
            try
            {
                bool replacement = game.IsPaused && !lease.Current &&
                    !replacementStack.SequenceEqual(originalStack) && KytonFixtureWorldCurrent(fixture);
                CleanupSprint25NativeReview();
                bool noLocalLease = !Cleanup2NativeDefaultPending && _sprint25Steps == null &&
                    fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true;
                bool pending = ReferenceEquals(_kytonNativeDefaultRecovery, lease) &&
                    ReferenceEquals(_kytonDeferredModeFixture, fixture) && fixture.RestoreSprint32Settings != null &&
                    !settings.CurrentValue && !grouped.IsBrainActive;
                bool foreignModePreserved = game.IsPaused && stack.SequenceEqual(replacementStack);
                Sprint25Check("kyton-production-mode-disposal", replacement && noLocalLease && pending && foreignModePreserved,
                    new JObject { ["replacementModeActive"] = replacement, ["foreignModeAndPausePreserved"] = foreignModePreserved,
                        ["localLeaseAndHooksReleased"] = noLocalLease, ["settingsPendingAfterDisposal"] = pending,
                        ["modeBefore"] = originalStack.FirstOrDefault()?.Type.ToString(),
                        ["modeDuringDisposal"] = replacementStack.FirstOrDefault()?.Type.ToString() },
                    "The ordinary iterator releases its local lease and hooks while a distinct native mode remains installed.");
            }
            finally
            {
                if (KytonFixtureWorldCurrent(fixture) && game.IsPaused && stack.SequenceEqual(replacementStack))
                    game.IsPaused = intakePause; // remove only this control's independently owned pause
            }
        }

        private void ObserveKytonInputRecoveryControl(ExpandedSummoningCorrectionFixture fixture, bool modal, bool requirePushedLease = false)
        {
            var game = fixture.IntakeGame;
            var handler = game.SelectedAbilityHandler;
            var mode = _cleanup2NativeDefaultOwner;
            var clock = _sprint25Clock;
            var modes = KytonModeStack(game);
            var stack = modes.ToArray();
            var settings = SettingsRoot.Instance;
            bool engagementBefore = settings.PauseOnEngagement.CurrentValue;
            bool turnBasedBefore = settings.EnableTurnBasedMode.CurrentValue;
            if (!KytonFixtureWorldCurrent(fixture) || mode == null || !mode.Current ||
                !KytonRecoveryInputAvailable(game) || handler == null ||
                (requirePushedLease ? !mode.OwnsNativePush : fixture.RestoreKytonControlIntake == null))
                throw new InvalidOperationException("Exact admitted daylight lease, UI and distinguishable settings are required.");
            var surface = modal ? TeleportationConfirmationSurface.Available() : null;
            if (modal && surface == null) throw new InvalidOperationException("A native unopened desktop modal is required.");
            int callbacks = 0;
            Action<DialogMessageBoxBase.BoxButton> foreign = _ => callbacks++;
            var chosen = modal ? null : new AbilityData(fixture.Blueprints.OfType<BlueprintAbility>()
                .First(ability => ability.CanTargetPoint), fixture.Caster.Descriptor);
            bool CurrentSubstitution() => ReferenceEquals(game.SelectedAbilityHandler, handler) && (modal
                ? surface.Shown && surface.Owns(foreign)
                : ReferenceEquals(handler.Ability, chosen));
            void RemoveSubstitution()
            {
                if (!KytonFixtureWorldCurrent(fixture) || !CurrentSubstitution())
                    throw new InvalidOperationException("The input control no longer owns the exact substitution.");
                if (modal) surface.Close();
                else handler.DropAbility();
            }

            if (modal)
                EventBus.RaiseEvent<IDialogMessageBoxUIHandler>(listener => listener.HandleOpen(
                    "Guarded Kyton foreign modal", DialogMessageBoxBase.BoxType.Dialog, foreign, "OK", "Cancel", null, null));
            else handler.SetAbility(chosen);
            if (!CurrentSubstitution() || !modes.SequenceEqual(stack))
            {
                if (CurrentSubstitution()) RemoveSubstitution();
                throw new InvalidOperationException("The guarded UI substitution did not preserve the original native stack.");
            }

            _kytonAfterBlockedRecoveryPoll = () =>
            {
                bool inputPreserved = CurrentSubstitution() && modes.SequenceEqual(stack) && callbacks == 0;
                bool pending = _sprint25Steps == null && ReferenceEquals(_kytonDeferredModeFixture, fixture) &&
                    fixture.RestoreSprint32Settings != null && !Cleanup2NativeDefaultPending;
                bool deferredLease = _kytonNativeDefaultRecovery != null;
                bool hooksReleased = clock.HooksReleased && fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true;
                bool settingsUnchanged = settings.PauseOnEngagement.CurrentValue == engagementBefore &&
                    settings.EnableTurnBasedMode.CurrentValue == turnBasedBefore;
                int resets = _summoningProfileScenes.Events.OfType<JObject>()
                    .Count(row => (string)row["event"] == nameof(Game.ResetToMainMenu));
                Sprint25Check("kyton-input-held-through-recovery-poll",
                    inputPreserved && pending && hooksReleased && settingsUnchanged && resets == 0 &&
                    deferredLease == (!modal || requirePushedLease),
                    new JObject { ["modal"] = modal, ["exactInputAndModeStackPreserved"] = inputPreserved,
                        ["pendingSettings"] = pending, ["nativeDefaultReleaseDeferred"] = deferredLease,
                        ["requestPushedNativeDefault"] = mode.OwnsNativePush,
                        ["localHooksReleased"] = hooksReleased, ["settingsUnchanged"] = settingsUnchanged,
                        ["nativeResetsBeforeInputReturns"] = resets, ["foreignCallbacks"] = callbacks,
                        ["selectedAbility"] = chosen?.Blueprint.AssetGuid },
                    "The real recovery poll leaves foreign input intact and defers all settings and native reset writes.");
                RemoveSubstitution();
                if (requirePushedLease && KytonCleanupControl == "overhaul-lease-pop-input")
                    ArmKytonPopReturnInput(fixture, mode);
            };
            // Use the exact ordinary iterator teardown while the input is still installed.
            CleanupSprint25NativeReview();
        }

        private sealed class KytonPendingDestroyControl : EntityDataBase
        {
            internal KytonPendingDestroyControl() : base("KMG.KytonDestroyControl." + Guid.NewGuid().ToString("N"), false) { }
            protected override Kingmaker.View.EntityViewBase CreateViewForData() => null;
            public override void OnViewAttached() { }
        }

        private static Action<EntityDestructionController> _kytonObserveDestroyerTick;

        private static void ObserveKytonDestroyerTick(EntityDestructionController __instance)
            => _kytonObserveDestroyerTick?.Invoke(__instance);

        private static Func<Game, bool> _kytonAllowNativeReset;

        private static bool ObserveKytonNativeReset(Game __instance)
            => _kytonAllowNativeReset?.Invoke(__instance) ?? true;

        private void RunKytonOverhaulUnwindControl(ExpandedSummoningCorrectionFixture fixture, bool betweenLeases, bool modeOnly)
        {
            if (!KytonFixtureWorldCurrent(fixture) || Cleanup2NativeDefaultPending == betweenLeases ||
                (betweenLeases ? _sprint25Clock.PulseModePending : fixture.KytonOverhaulWoundOwner == null))
                throw new InvalidOperationException("The ordinary overhaul iterator did not retain its active cast and native lease.");
            var game = fixture.IntakeGame;
            var player = fixture.IntakePlayer;
            var anchor = player.MainCharacter.Value;
            var field = typeof(Player).GetField("m_MainCharacter", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            if (field?.FieldType != typeof(UnitReference) || !player.Party.Any(unit => ReferenceEquals(unit, anchor)))
                throw new InvalidOperationException("The original reference and retained party are required.");
            var before = (UnitReference)field.GetValue(player);
            bool originalPause = game.IsPaused;
            var owner = betweenLeases ? fixture.Caster : fixture.KytonOverhaulWoundOwner;
            var clock = _sprint25Clock;
            int beforeDamage = owner.Damage;
            var area = game.State.LoadedAreaState;
            var marker = new KytonPendingDestroyControl();
            area.MainState.AddEntityData(marker);
            marker.Destroy();
            int foreignTicks = 0;
            bool judged = false, hooksReleased = false;
            WithKytonTeardownObservation(() =>
            {
                _kytonObserveDestroyerTick = observed =>
                {
                    if (ReferenceEquals(observed, game.EntityDestroyer) &&
                        (modeOnly ? game.IsPaused : ReferenceEquals(player.MainCharacter.Value, fixture.Caster)))
                        foreignTicks++;
                };
                try
                {
                    if (!modeOnly) field.SetValue(player, (UnitReference)fixture.Caster);
                    game.IsPaused = true;
                    bool replacementActive = ReferenceEquals(player.MainCharacter.Value, modeOnly ? anchor : fixture.Caster) &&
                        player.Party.Any(unit => ReferenceEquals(unit, anchor)) && game.IsPaused;
                    CleanupSprint25NativeReview();
                    var failed = _sprint25Rows.OfType<JObject>().LastOrDefault(row => (string)row["predicate"] == "fixture-restored");
                    bool untouchedDamage = owner.Damage == beforeDamage &&
                        (betweenLeases || (beforeDamage == 5 && fixture.KytonOverhaulDamageIntake != beforeDamage));
                    bool untouchedPause = !originalPause && game.IsPaused;
                    bool pendingPreserved = !marker.Destroyed && marker.ShouldBeDestroyed &&
                        ContainsReference(area.MainState.AllEntityData, marker);
                    bool requestReleased = !Cleanup2NativeDefaultPending &&
                        fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true &&
                        failed?["clockHooksReleased"]?.Value<bool>() == true &&
                        failed?["clockRestored"]?.Value<bool>() == false;
                    judged = replacementActive && foreignTicks == 0 && untouchedDamage && untouchedPause &&
                        pendingPreserved && requestReleased && failed?["passed"]?.Value<bool>() == false;
                    Sprint25Check("kyton-ordinary-overhaul-unwind-guard", judged, new JObject {
                        ["replacementMainWithOriginalParty"] = replacementActive, ["foreignDestroyerTicks"] = foreignTicks,
                        ["betweenNativeLeases"] = betweenLeases, ["pulsePending"] = clock.PulseModePending,
                        ["originalMainCharacterHeld"] = modeOnly && ReferenceEquals(player.MainCharacter.Value, anchor),
                        ["pendingEntity"] = marker.UniqueId, ["pendingPreserved"] = pendingPreserved,
                        ["damageAtCastingIntake"] = fixture.KytonOverhaulDamageIntake,
                        ["damageBefore"] = beforeDamage, ["damageAfter"] = owner.Damage,
                        ["pausedBeforeReplacement"] = originalPause, ["pausedAfter"] = game.IsPaused, ["requestHooksReleased"] = requestReleased,
                        ["failedFixtureVerdictRetained"] = failed?["passed"]?.Value<bool>() == false },
                        "The ordinary overhaul cast and native lease unwind after a main-character substitution in the same player's party.");
                }
                finally
                {
                    if (ReferenceEquals(player.MainCharacter.Value, fixture.Caster)) field.SetValue(player, before);
                    if (!KytonFixtureWorldCurrent(fixture))
                        throw new InvalidOperationException("The exact overhaul original world did not return.");
                    var modes = KytonModeStack(game);
                    var pausedStack = modes.ToArray();
                    var pausedTime = player.GameTime;
                    var settings = SettingsRoot.Instance;
                    bool pausedTurnBased = settings.EnableTurnBasedMode.CurrentValue;
                    bool pausedEngagement = settings.PauseOnEngagement.CurrentValue;
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        int resets = _summoningProfileScenes.Events.OfType<JObject>()
                            .Count(row => (string)row["event"] == nameof(Game.ResetToMainMenu));
                        bool intact = KytonFixtureWorldCurrent(fixture) && game.IsPaused &&
                            modes.SequenceEqual(pausedStack) && player.GameTime == pausedTime &&
                            settings.EnableTurnBasedMode.CurrentValue == pausedTurnBased &&
                            settings.PauseOnEngagement.CurrentValue == pausedEngagement &&
                            ReferenceEquals(_kytonDeferredModeFixture, fixture) &&
                            (_kytonNativeDefaultRecovery == null) == betweenLeases &&
                            !fixture.Caster.Destroyed && owner.Damage == beforeDamage &&
                            !marker.Destroyed && ContainsReference(area.MainState.AllEntityData, marker) && resets == 0;
                        Sprint25Check("kyton-overhaul-original-world-foreign-pause", intact, new JObject {
                            ["boundWorldReturned"] = KytonFixtureWorldCurrent(fixture),
                            ["foreignPauseAndStatePreserved"] = intact,
                            ["nativeResetsBeforeModeReturns"] = resets,
                            ["nativeModeRecoveryRetained"] = _kytonNativeDefaultRecovery != null },
                            "Ordinary recovery must refuse while the original world remains in an unrelated Pause.");
                        area.MainState.RemoveEntityData(marker);
                        marker.Dispose();
                        game.IsPaused = originalPause;
                    };
                }
            }, released => hooksReleased = released);
            Sprint25Check("kyton-overhaul-control-observer-released", hooksReleased,
                new JObject { ["requestHookReleased"] = hooksReleased }, "The bounded control removes only its own native observer prefixes.");
        }

        private void RunKytonReplacementDestroyerControl(ExpandedSummoningCorrectionFixture fixture, bool motion)
        {
            WithKytonTeardownObservation(
                () => ObserveKytonReplacementTeardown(fixture, motion, fixture.IntakeGame.EntityDestroyer),
                released => Sprint25Check("kyton-native-destroyer-observer-released", released, new JObject {
                    ["requestHookReleased"] = released }, "Both temporary native teardown prefixes belong only to this observation."));
        }

        private void WithKytonTeardownObservation(Action observe, Action<bool> reportRelease)
        {
            if (_kytonObserveDestroyerTick != null || _kytonAllowNativeReset != null)
                throw new InvalidOperationException("Another native teardown observation is already installed.");
            var method = typeof(EntityDestructionController).GetMethod(nameof(EntityDestructionController.Tick));
            var prefix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonDestroyerTick),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var resetMethod = typeof(Game).GetMethod(nameof(Game.ResetToMainMenu));
            var resetPrefix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonNativeReset),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var hookId = "KMG.KytonTeardownControl." + Guid.NewGuid().ToString("N");
            var hook = HarmonyInstance.Create(hookId);
            try
            {
                hook.Patch(method, new HarmonyMethod(prefix), null, null);
                hook.Patch(resetMethod, new HarmonyMethod(resetPrefix), null, null);
                if (!(hook.GetPatchInfo(method)?.Prefixes.Any(patch => patch.owner == hookId) ?? false) ||
                    !(hook.GetPatchInfo(resetMethod)?.Prefixes.Any(patch => patch.owner == hookId) ?? false))
                    throw new InvalidOperationException("The exact native destroyer/reset hooks were not installed.");
                observe();
            }
            finally
            {
                _kytonObserveDestroyerTick = null;
                _kytonAllowNativeReset = null;
                try { hook.Unpatch(method, HarmonyPatchType.Prefix, hookId); }
                finally { hook.Unpatch(resetMethod, HarmonyPatchType.Prefix, hookId); }
                bool released = !(hook.GetPatchInfo(method)?.Prefixes.Any(patch => patch.owner == hookId) ?? false) &&
                    !(hook.GetPatchInfo(resetMethod)?.Prefixes.Any(patch => patch.owner == hookId) ?? false);
                reportRelease(released);
            }
        }

        private void ObserveKytonReplacementTeardown(ExpandedSummoningCorrectionFixture fixture, bool motion,
            EntityDestructionController destroyer)
        {
            if (!CanUseKytonFixtureWorld(fixture))
                throw new InvalidOperationException("The admitted daylight world is unavailable for the replacement control.");
            var state = fixture.IntakeGame.State;
            var intake = state.LoadedAreaState;
            var replacement = new AreaPersistentState(intake.AreaGuid);
            var pending = new KytonPendingDestroyControl();
            replacement.MainState.AddEntityData(pending);
            pending.Destroy();
            int foreignTicks = 0, recoveredTicks = 0, attemptedForeignResets = 0;
            // Protect the replacement even if the production reset guard regresses.
            _kytonAllowNativeReset = observed =>
            {
                if (!ReferenceEquals(observed, fixture.IntakeGame) || !ReferenceEquals(state.LoadedAreaState, replacement))
                    return true;
                attemptedForeignResets++;
                return false;
            };
            _kytonObserveDestroyerTick = observed =>
            {
                if (!ReferenceEquals(observed, destroyer)) return;
                if (ReferenceEquals(state.LoadedAreaState, replacement)) foreignTicks++;
                if (ReferenceEquals(state.LoadedAreaState, intake)) recoveredTicks++;
            };
            var grouped = fixture.Sprint32GroupedAnchor;
            var clock = _sprint25Clock;
            var settings = SettingsRoot.Instance.EnableTurnBasedMode;
            bool distinguishableSettingsActive = !motion && grouped != null && !grouped.IsBrainActive &&
                !settings.CurrentValue && fixture.RestoreKytonControlIntake != null;
            var motionCommands = fixture.InfernalMotionOwner?.Commands.Raw.OfType<UnitMoveTo>().ToArray();
            bool? motionCombat = fixture.InfernalMotionOwner?.IsInCombat;
            bool? targetCombat = fixture.Hostile?.IsInCombat;
            if (motion) fixture.Hostile.Descriptor.Damage = fixture.HostileDamage + 1;
            int? targetDamage = fixture.Hostile?.Descriptor.Damage;
            try
            {
                SetExactProperty(state, "LoadedAreaState", replacement);
                if (!ReferenceEquals(state.LoadedAreaState, replacement) || !pending.ShouldBeDestroyed ||
                    pending.Destroyed || !ReferenceEquals(pending.HoldingState, replacement.MainState) ||
                    !ContainsReference(replacement.MainState.AllEntityData, pending))
                    throw new InvalidOperationException("Replacement area or its native pending destruction was not installed.");

                CleanupSprint25NativeReview();
                bool resetRefused = !TryResetSummoningProfileNativeWorld();
                bool pendingPreserved = pending.ShouldBeDestroyed && !pending.Destroyed &&
                    ReferenceEquals(pending.HoldingState, replacement.MainState) &&
                    ContainsReference(replacement.MainState.AllEntityData, pending);
                bool replacementStillCurrent = ReferenceEquals(state.LoadedAreaState, replacement);
                var receipt = fixture.CleanupReceipt;
                var enclosing = _sprint25Rows.OfType<JObject>().LastOrDefault(row => (string)row["predicate"] == "fixture-restored");
                bool released = receipt != null && (bool)receipt["captureHookReleased"] &&
                    !(bool)receipt["captureActive"] && !Cleanup2NativeDefaultPending &&
                    enclosing?["clockHooksReleased"]?.Value<bool>() == true &&
                    enclosing?["clockRestored"]?.Value<bool>() == false;
                bool interrupted = receipt != null && !(bool)receipt["destroyerWorldCurrent"] &&
                    (motion || receipt["iteratorSkippedRetirement"]?.Value<bool>() == true) &&
                    enclosing?["passed"]?.Value<bool>() == false;
                bool settingsDeferred = motion || (distinguishableSettingsActive && !grouped.IsBrainActive &&
                    !settings.CurrentValue && fixture.RestoreSprint32Settings != null);
                bool motionPreserved = !motion ||
                    (motionCommands != null && motionCommands.Length > 0 &&
                    motionCommands.SequenceEqual(fixture.InfernalMotionOwner.Commands.Raw.OfType<UnitMoveTo>()) &&
                    motionCommands.All(command => !command.IsFinished) &&
                    motionCombat == fixture.InfernalMotionOwner.IsInCombat && targetCombat == fixture.Hostile.IsInCombat &&
                    targetDamage == fixture.HostileDamage + 1 && targetDamage == fixture.Hostile.Descriptor.Damage &&
                    !fixture.InfernalMotionCleanupApplied &&
                    !fixture.InfernalBodyCleanupApplied && fixture.InfernalMotionObserverReleased &&
                    fixture.InfernalMotionLeaseReleased);
                Sprint25Check(motion ? "kyton-production-motion-replacement-control" :
                        "kyton-production-iterator-replacement-control",
                    pendingPreserved && released && interrupted && foreignTicks == 0 && resetRefused &&
                        attemptedForeignResets == 0 &&
                        replacementStillCurrent && settingsDeferred && motionPreserved, new JObject {
                        ["pendingReference"] = pending.UniqueId, ["pendingAfterIterator"] = pendingPreserved,
                        ["currentAreaStillReplacement"] = replacementStillCurrent, ["foreignDestroyerTicks"] = foreignTicks,
                        ["productionWorldResetRefused"] = resetRefused,
                        ["foreignNativeResetCalls"] = attemptedForeignResets, ["captureReleased"] = released,
                        ["productionRetirementRefused"] = interrupted, ["settingsWritesDeferred"] = settingsDeferred,
                        ["motionWritesRefusedAndHooksReleased"] = motion ? (bool?)motionPreserved : null,
                        ["motionCommandsBefore"] = motionCommands?.Length, ["targetDamageBefore"] = targetDamage,
                        ["targetDamageAfter"] = fixture.Hostile?.Descriptor.Damage },
                    "Production disposal and reset admission run while the replacement is installed, preserving its pending entry and refusing foreign writes.");
            }
            finally
            {
                if (ReferenceEquals(state.LoadedAreaState, replacement))
                    SetExactProperty(state, "LoadedAreaState", intake);
                if (ContainsReference(replacement.MainState.AllEntityData, pending))
                    replacement.MainState.RemoveEntityData(pending);
                pending.Dispose();

                // The injected selector is synchronous. Clean its original sandbox only
                // after independently re-verifying the original world. Keep the failed
                // enclosing verdict emitted by the interrupted request.
                if (!KytonFixtureWorldCurrent(fixture))
                    throw new InvalidOperationException("The replacement control could not verify its original sandbox identity.");
                if (_sprint25Fixture == null)
                {
                    if (KytonCleanupControl == "iterator-replacement")
                    {
                        ArmKytonEarlySettingsTakeover(fixture, clock);
                        ArmKytonControlIntakeTakeover(fixture, clock);
                    }
                    bool recovered = PollKytonModeRecovery();
                    if (recovered)
                    {
                        fixture.CleanupReceipt["sameWorldDestroyerTicks"] = recoveredTicks;
                        Sprint25Check("kyton-replacement-control-sandbox-recovered", recoveredTicks > 0,
                            fixture.CleanupReceipt, "The ordinary recovery path retires the original sandbox after its exact context returns.");
                    }
                }
            }
        }

        private void RunKytonResidualOwnershipControl(ExpandedSummoningCorrectionFixture fixture, string control)
        {
            var blueprint = ScriptableObject.CreateInstance<BlueprintAbilityAreaEffect>();
            blueprint.name = "KMG_Runtime_KytonInertResidual";
            // Native SpawnFxs loads the link even for an area with no visual.
            blueprint.Fx = new PrefabLink();
            blueprint.Shape = AreaEffectShape.Cylinder;
            blueprint.Size = 1.Feet();
            blueprint.ComponentsArray = Array.Empty<BlueprintComponent>();
            UnitEntityData unrelatedCaster = null;
            AreaEffectEntityData owned = null, unrelated = null, siblingEffect = null;
            Exception initiatingFailure = null;
            var blueprints = BlueprintBootstrap.Library.BlueprintsByAssetId;
            string guid = Guid.NewGuid().ToString("N");
            bool registered = false, blueprintRetired = false;
            UnitEntityData lateQueueActor = null;
            EntityCreationController.CreateEntry lateQueueEntry = default;
            bool removedLateQueueEntry = false, lateQueueActorRetired = false;
            bool ReleaseResidualAcquisition()
            {
                if (!CanUseKytonFixtureWorld(fixture)) return false;
                if (lateQueueActor != null && !lateQueueActorRetired)
                {
                    var lateQueue = (IList<EntityCreationController.CreateEntry>)fixture.IntakeGame.EntityCreator.CreationQueue;
                    if (!removedLateQueueEntry)
                    {
                        bool initiallyPreserved = fixture.CleanupReceipt?["unrelatedCreationsPreserved"]?.Value<bool>() == true;
                        if (!initiallyPreserved || !lateQueue.Remove(lateQueueEntry)) return false;
                        removedLateQueueEntry = true;
                        Sprint25Check("kyton-queue-loss-after-successful-census", true,
                            new JObject { ["initialQueueExact"] = initiallyPreserved, ["removedLater"] = true,
                                ["removedUnit"] = lateQueueActor.UniqueId },
                            "The control removes its unrelated entry after the first successful ordered census.");
                    }
                    if (!RetireUnregisteredKytonActor(lateQueueActor, fixture)) return false;
                    lateQueueActorRetired = true;
                }
                foreach (var effect in new[] { owned, siblingEffect, unrelated })
                {
                    if (effect == null || effect.Destroyed || effect.ShouldBeDestroyed) continue;
                    if (!CanUseKytonFixtureWorld(fixture) || !ReferenceEquals(effect.HoldingState, fixture.Scene)) return false;
                    effect.Destroy();
                }
                var queue = (IList<EntityCreationController.CreateEntry>)fixture.IntakeGame.EntityCreator.CreationQueue;
                if (unrelatedCaster != null && !unrelatedCaster.Destroyed)
                {
                    if (!CanUseKytonFixtureWorld(fixture)) return false;
                    if (unrelatedCaster.IsInState)
                    {
                        if (!ReferenceEquals(unrelatedCaster.HoldingState, fixture.Scene)) return false;
                        AccountKytonNativeControlRegistration(fixture, unrelatedCaster);
                        if (!unrelatedCaster.ShouldBeDestroyed) unrelatedCaster.Destroy();
                    }
                    else
                    {
                        var entries = queue.Where(entry => ReferenceEquals(entry.Entity, unrelatedCaster) &&
                            ReferenceEquals(entry.State, fixture.Scene)).ToArray();
                        if (entries.Length > 1) return false;
                        if (entries.Length == 1)
                        {
                            if (!queue.Remove(entries[0])) return false;
                            AccountKytonControlCreation(fixture, entries[0]);
                        }
                        if (!RetireUnregisteredKytonActor(unrelatedCaster, fixture)) return false;
                    }
                }
                if (!TryTickKytonFixtureDestroyer(fixture) ||
                    new[] { owned, siblingEffect, unrelated }.Any(effect => effect != null &&
                        (!effect.Destroyed || ContainsReference(fixture.SceneEntities, effect))) ||
                    (unrelatedCaster != null && (ContainsReference(fixture.AllUnits, unrelatedCaster) ||
                        queue.Any(entry => ReferenceEquals(entry.Entity, unrelatedCaster)) || unrelatedCaster.View != null))) return false;
                if (!CanUseKytonFixtureWorld(fixture)) return false;
                if (registered)
                {
                    if (!blueprints.TryGetValue(guid, out var published) || !ReferenceEquals(published, blueprint) ||
                        !blueprints.Remove(guid)) return false;
                    registered = false;
                }
                if (!blueprintRetired)
                {
                    UnityEngine.Object.Destroy(blueprint);
                    blueprintRetired = true;
                }
                bool recovered = CanUseKytonFixtureWorld(fixture);
                if (recovered && control == "overhaul-residual-acquisition-input")
                    Sprint25Check("kyton-residual-acquisition-released", !blueprints.ContainsKey(guid),
                        new JObject { ["exactCaster"] = unrelatedCaster?.UniqueId, ["ownedCasterAndViewRemoved"] = true,
                            ["effectsAbsent"] = true, ["registrationRemoved"] = !blueprints.ContainsKey(guid) },
                        "The original context settles the resources retained from the interrupted acquisition.");
                return recovered;
            }
            fixture.KytonSettleResidualControl = ReleaseResidualAcquisition;
            // An ordinary engine creator tick can register this control's own queued
            // caster while input is held. Account only that exact native registration.
            var priorKnownRegistration = fixture.KytonKnownControlRegistration;
            fixture.KytonKnownControlRegistration = entry =>
                (priorKnownRegistration?.Invoke(entry) ?? false) ||
                (unrelatedCaster != null && ReferenceEquals(entry.Entity, unrelatedCaster) &&
                    ReferenceEquals(entry.State, fixture.Scene) && unrelatedCaster.IsInState &&
                    ReferenceEquals(unrelatedCaster.HoldingState, fixture.Scene));
            try
            {
                RequireKytonFixtureSetup(fixture, "before residual registration");
                // AreaEffectView resolves a BlueprintReference by GUID, even
                // when the caller already supplies the blueprint instance.
                bool originalUnresolved = new BlueprintReference(blueprint).Get() == null;
                var assetGuid = typeof(BlueprintScriptableObject).GetField("m_AssetGuid",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (assetGuid == null || assetGuid.FieldType != typeof(string))
                    throw new MissingFieldException(typeof(BlueprintScriptableObject).FullName, "m_AssetGuid");
                assetGuid.SetValue(blueprint, guid);
                blueprints.Add(guid, blueprint);
                registered = true;
                bool nativeResolved = ReferenceEquals(new BlueprintReference(blueprint).Get(), blueprint);
                Sprint25Check("kyton-residual-control-blueprint", originalUnresolved && nativeResolved,
                    new JObject { ["guid"] = guid, ["unpublishedUnresolved"] = originalUnresolved,
                        ["publishedResolvedExact"] = nativeResolved },
                    "The native view resolves this exact inert blueprint only while the disposable request owns its lookup entry.");
                if (!originalUnresolved || !nativeResolved)
                    throw new InvalidOperationException("The temporary Kyton control blueprint did not resolve as owned.");

                RequireKytonFixtureSetup(fixture, "before independent residual caster");
                Func<UnitEntityData> spawnCaster = () => fixture.IntakeGame.EntityCreator.SpawnUnit(
                    BlueprintRoot.Instance.DefaultPlayerCharacter, fixture.Caster.Position, Quaternion.identity, fixture.Scene);
                unrelatedCaster = control == "overhaul-residual-acquisition-input"
                    ? ObserveKytonResidualCasterAcquisition(fixture, spawnCaster, guid, blueprint)
                    : spawnCaster();
                RequireKytonFixtureSetup(fixture, "after independent residual caster");
                fixture.IntakeGame.EntityCreator.Tick();
                RequireKytonFixtureSetup(fixture, "after independent residual registration");
                // Native point effects select CurrentScene.MainState. Target
                // placement selects the already admitted anchor's exact scene.
                owned = SpawnKytonControlEffect(fixture.Caster, fixture.IntakeAnchor, blueprint);
                RequireKytonFixtureSetup(fixture, "after owned residual creation");
                unrelated = SpawnKytonControlEffect(unrelatedCaster, fixture.IntakeAnchor, blueprint);
                RequireKytonFixtureSetup(fixture, "after independent residual creation");
                bool residualControl = control == "overhaul-residual-callback" ||
                    control == "overhaul-residual-census" || control == "overhaul-residual-setup-fault" ||
                    control == "overhaul-residual-resume" || control == "overhaul-residual-deferred-fault" ||
                    control == "overhaul-residual-queue" || control == "overhaul-recovery-write-fault";
                siblingEffect = residualControl ? SpawnKytonControlEffect(fixture.Caster, fixture.IntakeAnchor, blueprint) : null;
                RequireKytonFixtureSetup(fixture, "after sibling residual creation");
                UnitEntityData extra = control == "overhaul-residual-census" || control == "overhaul-synchronous-census"
                    ? fixture.IntakeGame.EntityCreator.SpawnUnit(fixture.IntakeAnchor.Blueprint,
                        fixture.IntakeAnchor.Position + Vector3.right * 4, Quaternion.identity, fixture.Scene)
                    : null;
                RequireKytonFixtureSetup(fixture, "before residual actor registration");
                fixture.IntakeGame.EntityCreator.Tick();
                RequireKytonFixtureSetup(fixture, "after residual actor registration");
                bool ownedInScene = ReferenceEquals(owned.HoldingState, fixture.Scene) &&
                    ContainsReference(fixture.SceneEntities, owned);
                bool unrelatedInScene = ReferenceEquals(unrelated.HoldingState, fixture.Scene) &&
                    ContainsReference(fixture.SceneEntities, unrelated);
                bool ownedCasterExact = ReferenceEquals(owned.Context?.MaybeCaster, fixture.Caster);
                bool unrelatedCasterExact = ReferenceEquals(unrelated.Context?.MaybeCaster, unrelatedCaster);
                bool acquired = ownedInScene && unrelatedInScene && ownedCasterExact && unrelatedCasterExact &&
                    KytonFixtureOwnsEffect(fixture, owned) && !KytonFixtureOwnsEffect(fixture, unrelated);
                Sprint25Check("kyton-residual-control-acquisition", acquired,
                    new JObject { ["ownedInAdmittedScene"] = ownedInScene, ["foreignInAdmittedScene"] = unrelatedInScene,
                        ["ownedCasterExact"] = ownedCasterExact, ["foreignCasterExact"] = unrelatedCasterExact,
                        ["placementAnchor"] = fixture.IntakeAnchor.UniqueId },
                    "Identical inert area effects are in the exact admitted scene, with two distinct native source casters.");
                if (!acquired) throw new InvalidOperationException("The native residual acquisition was not exact.");

                RequireKytonFixtureSetup(fixture, "before independent caster disposal");
                unrelatedCaster.Destroy();
                RequireKytonFixtureSetup(fixture, "after independent caster disposal");
                TryTickKytonFixtureDestroyer(fixture);
                RequireKytonFixtureSetup(fixture, "after disposing independent caster");
                bool foreignSourceDestroyed = unrelatedCaster.Destroyed;
                bool foreignSourceRetained = ReferenceEquals(unrelated.Context?.MaybeCaster, unrelatedCaster);
                bool foreignStillPresent = ContainsReference(fixture.SceneEntities, unrelated);
                bool ownedStillPresent = ContainsReference(fixture.SceneEntities, owned);
                bool stimulus = foreignSourceDestroyed && foreignSourceRetained && foreignStillPresent && ownedStillPresent;
                Sprint25Check("kyton-residual-control-destroyed-source", stimulus,
                    new JObject { ["foreignSourceDestroyed"] = foreignSourceDestroyed,
                        ["foreignSourceReferenceRetained"] = foreignSourceRetained,
                        ["foreignEffectRetained"] = foreignStillPresent, ["ownedEffectRetained"] = ownedStillPresent },
                    "A real scene residual with a destroyed foreign caster remains alongside the owned effect.");
                if (!stimulus) throw new InvalidOperationException("The native residual did not outlive its exact foreign source.");
                if (siblingEffect != null)
                {
                    Func<bool> retireIndependentQueueActor = null;
                    if (control == "overhaul-residual-queue")
                    {
                        var queue = (IList<EntityCreationController.CreateEntry>)fixture.IntakeGame.EntityCreator.CreationQueue;
                        var independent = fixture.IntakeGame.EntityCreator.SpawnUnit(fixture.IntakeAnchor.Blueprint,
                            fixture.IntakeAnchor.Position + Vector3.right * 5, Quaternion.identity, fixture.Scene);
                        var entry = queue.Single(value => ReferenceEquals(value.Entity, independent));
                        bool withdrawnByControl = false;
                        fixture.KytonObserveIndependentQueueWithdrawal = (before, expected, after) =>
                        {
                            if (!expected.Any(value => ReferenceEquals(value.Entity, independent)) ||
                                !after.Any(value => ReferenceEquals(value.Entity, independent)) || !queue.Remove(entry))
                                throw new InvalidOperationException("The independent ordered queue-loss stimulus was not exact.");
                            withdrawnByControl = true;
                            Sprint25Check("kyton-control-induced-queue-loss", true,
                                new JObject { ["independent"] = independent.UniqueId, ["beforeCount"] = before.Length,
                                    ["expectedOrder"] = new JArray(expected.Select(value => value.Entity?.UniqueId)),
                                    ["orderedAfterLoss"] = new JArray(queue.Select(value => value.Entity?.UniqueId)) },
                                "The control removes its own unrelated pending entry after the fixture has captured the expected ordered queue.");
                        };
                        retireIndependentQueueActor = () =>
                        {
                            return withdrawnByControl && !queue.Any(value => ReferenceEquals(value.Entity, independent)) &&
                                RetireUnregisteredKytonActor(independent, fixture);
                        };
                    }
                    ObserveKytonResidualMarkBoundary(fixture, owned, siblingEffect, unrelated, () =>
                    {
                        if (!ReferenceEquals(blueprints[guid], blueprint))
                            throw new InvalidOperationException("The independent control blueprint ownership changed.");
                        if (!blueprints.Remove(guid)) throw new InvalidOperationException("The residual registry did not release.");
                        registered = false;
                        UnityEngine.Object.Destroy(blueprint);
                        blueprintRetired = true;
                    }, extra, retireIndependentQueueActor);
                    if (!ReferenceEquals(_kytonDeferredModeFixture, fixture))
                        throw new InvalidOperationException("Residual control recovery did not accept its fixture.");
                    return;
                }
                if (control == "overhaul-late-queue")
                {
                    RequireKytonFixtureSetup(fixture, "before late queue witness");
                    lateQueueActor = fixture.IntakeGame.EntityCreator.SpawnUnit(fixture.IntakeAnchor.Blueprint,
                        fixture.IntakeAnchor.Position + Vector3.right * 5, Quaternion.identity, fixture.Scene);
                    RequireKytonFixtureSetup(fixture, "after late queue witness");
                    lateQueueEntry = fixture.IntakeGame.EntityCreator.CreationQueue.Single(entry =>
                        ReferenceEquals(entry.Entity, lateQueueActor) && ReferenceEquals(entry.State, fixture.Scene));
                }
                CleanupSprint25NativeReview();
                bool ownedRetired = owned.Destroyed && !ContainsReference(fixture.SceneEntities, owned);
                bool unrelatedSurvived = !unrelated.Destroyed && ContainsReference(fixture.SceneEntities, unrelated);
                var receipt = fixture.CleanupReceipt;
                var enclosing = _sprint25Rows.OfType<JObject>().LastOrDefault(row => (string)row["predicate"] == "fixture-restored");
                bool diagnosed = receipt != null && (bool)receipt["exactSceneCleanupSelected"] &&
                    !(bool)receipt["sceneExact"] &&
                    receipt["extraSceneEntityIds"].Values<string>().Contains(unrelated.UniqueId, StringComparer.Ordinal) &&
                    enclosing?["passed"]?.Value<bool>() == false;
                if (control == "overhaul-synchronous-census")
                {
                    bool actorPreserved = extra != null && !extra.Destroyed &&
                        ContainsReference(fixture.IntakeGame.State.Units, extra);
                    Sprint25Check("kyton-synchronous-census-control",
                        actorPreserved && (bool?)receipt?["unitsExact"] == false && enclosing?["passed"]?.Value<bool>() == false,
                        new JObject { ["independentUnit"] = extra?.UniqueId, ["independentUnitPreserved"] = actorPreserved,
                            ["unitsExact"] = receipt?["unitsExact"] },
                        "An unrelated live actor fails the ordinary synchronous census with original mode and input unchanged.");
                }
                Sprint25Check("kyton-native-residual-ownership-control", ownedRetired && unrelatedSurvived && diagnosed,
                    new JObject { ["owned"] = owned.UniqueId, ["ownedRetired"] = ownedRetired,
                        ["unrelated"] = unrelated.UniqueId, ["unrelatedPreserved"] = unrelatedSurvived,
                        ["reportedInFinalScene"] = diagnosed, ["control"] = control,
                        ["exactSceneCleanupSelected"] = (bool?)receipt?["exactSceneCleanupSelected"] },
                    "Only the fixture-attributable residual is removed by production cleanup. The foreign reference is visible in the enclosing fixture-restored failure.");
            }
            catch (Exception error) { initiatingFailure = error; throw; }
            finally
            {
                // Deferred recovery owns the callback as soon as it accepts the fixture,
                // including when a later observer removal or evidence write throws.
                if (!ReferenceEquals(_kytonDeferredModeFixture, fixture))
                {
                    try
                    {
                        if (!ReleaseResidualAcquisition())
                        {
                            fixture.KytonResidualAcquisitionDeferred = true;
                            if (_sprint25Fixture == null) RetainKytonDeferredRecovery(fixture, null, null);
                        }
                        else
                        {
                            fixture.KytonSettleResidualControl = null;
                            if (_sprint25Fixture == null || control == "overhaul-residual-setup-fault")
                                Sprint25Check("kyton-residual-control-sandbox-recovered",
                                    _sprint25Fixture != null || SameReferences(fixture.KytonSceneBefore, SnapshotReferences(fixture.SceneEntities)),
                                    new JObject { ["independentControlsRetired"] = true, ["controlBlueprintReleased"] = !registered },
                                    "The independent control resources retire after the enclosing failure is captured.");
                            if (_sprint25Fixture == null && fixture.CleanupReceipt != null && CanUseKytonFixtureWorld(fixture))
                            {
                                EndExpandedSummoningCorrectionFixture(fixture, out bool exactCensus);
                                if (!exactCensus || !fixture.KytonSynchronousClockRestored || !SettleKytonPhasePause(fixture))
                                    _kytonUnverifiedFixtures.Add(fixture);
                                if (control == "overhaul-late-queue")
                                    Sprint25Check("kyton-late-queue-verdict", !exactCensus &&
                                        fixture.CleanupReceipt["unrelatedCreationsPreserved"]?.Value<bool>() == false,
                                        (JObject)fixture.CleanupReceipt.DeepClone(), "The second census preserves the earlier ordered queue baseline.");
                            }
                        }
                    }
                    catch (Exception cleanupError)
                    {
                        if (fixture.KytonSettleResidualControl != null)
                        {
                            fixture.KytonResidualAcquisitionDeferred = true;
                            if (_sprint25Fixture == null) RetainKytonDeferredRecovery(fixture, null, null);
                        }
                        if (initiatingFailure != null)
                            throw new AggregateException("The residual control and its local cleanup failed.", initiatingFailure, cleanupError);
                        throw;
                    }
                }
            }
        }

        private static AreaEffectEntityData SpawnKytonControlEffect(UnitEntityData caster,
            UnitEntityData anchor, BlueprintAbilityAreaEffect blueprint)
        {
            var context = new MechanicsContext(caster, caster.Descriptor, BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
            return AreaEffectsController.SpawnAttachedToTarget(context, blueprint, anchor, null);
        }

        private void CleanupSprint25NativeReview()
        {
            // A phase that failed while the interior partial caster view was pending still decides it.
            // (The main fixture begins only after that decision, so no main fixture exists here.)
            _kytonPartialReleaseErrorRecorded = false;
            try { SettleKytonPartialViewFixture(force: true); }
            catch (Exception error)
            {
                // A release that threw inside its census already recorded its own row.
                if (!_kytonPartialReleaseErrorRecorded)
                    Sprint25Check("partial-fixture-release-error", false, new JObject { ["exception"] = error.ToString(),
                        ["stage"] = "forced decision during phase cleanup" },
                        "A partial caster release that throws keeps its obligation for bounded recovery.");
            }
            // Disposing the iterator executes its command/settings finally
            // blocks before the shared exact-owned fixture is dismantled.
            try { _sprint25Steps?.Dispose(); }
            finally
            {
                _sprint25Steps = null;
                var comparison = _kytonComparisonMode;
                _kytonComparisonMode = null;
                _kytonPulseInputCurrent = null;
                _sprint25WaitingForUnityAppearance = false;
                var fixture = _sprint25Fixture;
                var clock = _sprint25Clock;
                _sprint25Fixture = null;
                _sprint25Clock = null;
                if (fixture != null)
                {
                    bool restored = false;
                    try
                    {
                        bool recoveringMode = fixture.OwnedSummonCapture != null &&
                            (_kytonNativeDefaultRecovery != null || fixture.RestoreSprint32Settings != null ||
                                fixture.KytonResidualAcquisitionDeferred || (clock?.PulseModePending ?? false));
                        if (recoveringMode) RetainKytonDeferredRecovery(fixture, clock, comparison);
                        bool cleaned = false, clockRestored = false;
                        JObject cleanupReceipt = null;
                        try
                        {
                            if (!recoveringMode && fixture.RestoreKytonControlIntake != null && KytonFixtureWorldCurrent(fixture) &&
                                fixture.RestoreSprint32Settings == null)
                            {
                                if (!fixture.RestoreKytonControlIntake())
                                    throw new InvalidOperationException("The same-world Kyton control settings did not restore.");
                                fixture.RestoreKytonControlIntake = null;
                            }
                        }
                        finally
                        {
                            try
                            {
                                EndExpandedSummoningCorrectionFixture(fixture, out cleaned);
                                cleanupReceipt = fixture.CleanupReceipt;
                            }
                            finally
                            {
                                if (!recoveringMode && fixture.OwnedSummonCapture != null &&
                                    (cleanupReceipt?["withdrawnSummonViewDestructionPending"]?.Value<bool>() == true ||
                                        !CanUseKytonFixtureWorld(fixture)))
                                {
                                    recoveringMode = true;
                                    RetainKytonDeferredRecovery(fixture, clock, comparison);
                                }
                                if (clock != null)
                                {
                                    clock.Dispose(restoreTime: !recoveringMode);
                                    clockRestored = clock.Restored;
                                }
                            }
                        }
                        if (!recoveringMode && cleaned && clockRestored && fixture.OwnedSummonCapture != null &&
                            !SettleKytonPhasePause(fixture))
                        {
                            recoveringMode = true;
                            fixture.KytonDeferredClockRestored = clockRestored;
                            RetainKytonDeferredRecovery(fixture, clock, comparison);
                        }
                        fixture.KytonSynchronousClockRestored = !recoveringMode && clockRestored;
                        restored = !recoveringMode && cleaned && clockRestored;
                        Sprint25Check("fixture-restored", restored,
                            new JObject { ["referencesRestored"] = cleaned,
                                ["clockRestored"] = clockRestored, ["clockHooksReleased"] = clock?.HooksReleased ?? true,
                                ["cleanup"] = cleanupReceipt },
                            "Original world, party, area references and request-local clock are restored.");
                    }
                    finally
                    {
                        if (!restored && fixture.OwnedSummonCapture != null) _kytonUnverifiedFixtures.Add(fixture);
                    }
                }
                else clock?.Dispose();
            }
        }

        private bool _kytonResidualProgressFaultAttempted;

        private bool PollKytonModeRecovery()
        {
            var fixture = _kytonDeferredModeFixture;
            if (fixture == null || !KytonFixtureWorldCurrent(fixture) ||
                !KytonRecoveryInputAvailable(fixture.IntakeGame)) return false;
            var clock = _kytonDeferredModeClock;
            bool temporaryModeHeld = clock?.PulseModePending ?? false;
            if (clock != null && !clock.TryWithdrawKytonPulseToken()) return false;
            if (_kytonNativeDefaultRecovery != null)
            {
                var mode = _kytonNativeDefaultRecovery;
                bool settled = false;
                var observeMode = fixture.KytonObserveModeRecovery;
                fixture.KytonObserveModeRecovery = null;
                if (observeMode == null) settled = mode.TryRecoverKytonNativeMode();
                else observeMode(() => settled = mode.TryRecoverKytonNativeMode());
                if (!settled) return false;
                _kytonNativeDefaultRecovery = null;
                if (KytonCleanupControl == "overhaul-lease-pop-input" || KytonCleanupControl == "overhaul-lease-push-input" ||
                    KytonCleanupControl == "overhaul-lease-push-hand-equipment" || KytonCleanupControl == "overhaul-pushed-modal" ||
                    KytonCleanupControl == "overhaul-lease-push-throws")
                    Sprint25Check("kyton-native-pop-settled-once", mode.NativeStopRequests == 1 && mode.KytonOriginalContextCurrent,
                        new JObject { ["nativeStopRequests"] = mode.NativeStopRequests, ["originalIntakeCurrent"] = mode.KytonOriginalContextCurrent },
                        "The later exact input settles the same lease without popping its mode again.");
            }
            bool RecoveryContextCurrent() => KytonFixtureWorldCurrent(fixture) &&
                KytonRecoveryInputAvailable(fixture.IntakeGame) &&
                (_kytonDeferredComparison?.ContextCurrentForRecovery() ?? fixture.SharedRecoveryModeCurrent?.Invoke() ?? false);
            if (!TryReleaseKytonControlUi() || !RecoveryContextCurrent()) return false;
            if (clock != null && !clock.TryRestoreKytonPulseDeltas()) return false;

            fixture.DestroyerOwnershipLost = false;
            bool settingsRestored = false;
            var observeSettings = fixture.KytonObserveDeferredSettings;
            fixture.KytonObserveDeferredSettings = null;
            if (observeSettings == null) settingsRestored = RestoreKytonSprint32Settings(fixture);
            else observeSettings(() => settingsRestored = RestoreKytonSprint32Settings(fixture));
            if (!settingsRestored || !RecoveryContextCurrent())
            {
                fixture.DestroyerOwnershipLost = true;
                return false;
            }
            // Remember the completed observation before the resumable control replays its intake.
            // A later interruption can leave one of those final writes already committed.
            fixture.KytonObservedDistinctControlSettings |= fixture.RestoreKytonControlIntake != null &&
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue && fixture.Sprint32GroupedAnchor.IsBrainActive;
            bool distinctControlSettingsRestored = !fixture.KytonDistinctControlIntakeAcquired ||
                fixture.KytonObservedDistinctControlSettings;
            bool controlIntakeRestored = false;
            var observeIntake = fixture.KytonObserveControlIntake;
            fixture.KytonObserveControlIntake = null;
            void RestoreControlIntake() => controlIntakeRestored = fixture.RestoreKytonControlIntake?.Invoke() ?? true;
            if (observeIntake == null) RestoreControlIntake();
            else observeIntake(RestoreControlIntake);
            if (!controlIntakeRestored || !RecoveryContextCurrent()) return false;
            fixture.RestoreKytonControlIntake = null;
            bool clockRestored = fixture.KytonDeferredClockRestored ||
                (_kytonDeferredModeClock?.RecoverExactClockAfterWorldReturns(RecoveryContextCurrent) ?? RecoveryContextCurrent());
            fixture.KytonDeferredClockRestored = clockRestored;
            if (!clockRestored || !RecoveryContextCurrent())
            {
                fixture.DestroyerOwnershipLost = true;
                return false;
            }
            bool cleaned = RetireDeferredKytonFixture(fixture);
            if (!cleaned && (fixture.DestroyerOwnershipLost ||
                fixture.CleanupReceipt?["withdrawnSummonViewDestructionPending"]?.Value<bool>() == true)) return false;
            if (fixture.KytonSettleQueueControls != null)
            {
                if (!RecoveryContextCurrent() || !fixture.KytonSettleQueueControls()) return false;
                fixture.KytonSettleQueueControls = null;
                EndExpandedSummoningCorrectionFixture(fixture, out cleaned);
            }
            if (fixture.KytonSettleResidualControl != null)
            {
                if (!RecoveryContextCurrent()) return false;
                var settleResidual = fixture.KytonSettleResidualControl;
                bool settled;
                if (KytonCleanupControl == "overhaul-recovery-write-fault" &&
                    !_kytonResidualProgressFaultAttempted)
                {
                    _kytonResidualProgressFaultAttempted = true;
                    using (File.Open(Path.Combine(_request.EvidenceDirectory, "sprint32-review-progress.json"),
                        FileMode.Open, FileAccess.Read, FileShare.None))
                        settled = settleResidual();
                }
                else settled = settleResidual();
                if (!settled) return false;
                fixture.KytonSettleResidualControl = null;
                if (!RecoveryContextCurrent()) return false;
                EndExpandedSummoningCorrectionFixture(fixture, out cleaned);
                if (KytonCleanupControl == "overhaul-late-queue")
                    Sprint25Check("kyton-late-queue-verdict", !cleaned &&
                        fixture.CleanupReceipt["unrelatedCreationsPreserved"]?.Value<bool>() == false,
                        (JObject)fixture.CleanupReceipt.DeepClone(), "The second census preserves the earlier ordered queue baseline.");
            }
            if (fixture.KytonRetireIndependentSummon != null)
            {
                if (!RecoveryContextCurrent() || !fixture.KytonRetireIndependentSummon()) return false;
                fixture.KytonRetireIndependentSummon = null;
                if (!RecoveryContextCurrent()) return false;
                EndExpandedSummoningCorrectionFixture(fixture, out cleaned);
            }
            bool recovered = cleaned && settingsRestored && distinctControlSettingsRestored &&
                controlIntakeRestored && clockRestored && RefreshKytonCombatIfOwed(fixture) && SettleKytonPhasePause(fixture);
            if (recovered && ReferenceEquals(_kytonQueuedRetirement, fixture) && _kytonQueuedRetirementFrame < 0)
                _kytonQueuedRetirementFrame = Time.frameCount;
            if (!recovered) _kytonUnverifiedFixtures.Add(fixture);
            if (!recovered && fixture.DestroyerOwnershipLost) return false;
            Sprint25Check("kyton-original-context-recovery", recovered, new JObject {
                ["settingsRestored"] = settingsRestored, ["distinctCapturedSettingsObserved"] = distinctControlSettingsRestored,
                ["beforeControlSettingsRestored"] = controlIntakeRestored, ["clockRestored"] = clockRestored,
                ["referencesRestored"] = cleaned, ["cleanup"] = fixture.CleanupReceipt,
                ["temporaryPulseModeRetired"] = temporaryModeHeld && !clock.PulseModePending,
                ["ownedClockWrites"] = clock?.KytonFinalClockWrites ?? 0,
                ["engagementRestoreWrites"] = fixture.KytonGroupEngagementRestoreWrites,
                ["playerCombatRefreshes"] = fixture.KytonCombatRefreshes },
                "Only after recovery of the original identified world, mode and input are the settings and fixture settled.");
            WriteKytonRecoveryEvidence(Path.Combine(_request.EvidenceDirectory, "sprint32-review.json"),
                _sprint25Rows.ToString(Formatting.Indented));
            if (!recovered)
                throw new InvalidOperationException("The admitted Kyton context returned but its deferred restoration is unverified.");
            _kytonUnverifiedFixtures.Remove(fixture);
            ClearKytonDeferredRecovery(fixture);
            return true;
        }

        private void RetainKytonDeferredRecovery(ExpandedSummoningCorrectionFixture fixture, Sprint22NativeClock clock,
            ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership comparison)
        {
            _kytonDeferredModeFixture = fixture;
            _kytonDeferredModeClock = clock;
            _kytonDeferredComparison = comparison;
            fixture.DestroyerOwnershipLost = true;
        }

        private bool SettleKytonPhasePause(ExpandedSummoningCorrectionFixture fixture)
        {
            if (fixture.KytonRestorePhasePause == null) return true;
            if (!CanUseKytonFixtureWorld(fixture)) return false;
            var restorePause = fixture.KytonRestorePhasePause;
            if (KytonCleanupControl == "overhaul-final-census") ObserveKytonFinalPauseCensus(fixture, restorePause);
            else restorePause();
            fixture.KytonRestorePhasePause = null;
            return CanUseKytonFixtureWorld(fixture);
        }

        private bool RetireDeferredKytonFixture(ExpandedSummoningCorrectionFixture fixture)
        {
            var observeRetirement = fixture.KytonObserveDeferredRetirement;
            fixture.KytonObserveDeferredRetirement = null;
            if (observeRetirement != null)
            {
                bool cleaned = false;
                observeRetirement(() => EndExpandedSummoningCorrectionFixture(fixture, out cleaned));
                return cleaned;
            }
            var observe = fixture.KytonBeforeDeferredDestroyerAdmission;
            fixture.KytonBeforeDeferredDestroyerAdmission = null;
            if (observe == null)
            {
                EndExpandedSummoningCorrectionFixture(fixture, out bool cleaned);
                return cleaned;
            }
            bool result = false, actionReached = false;
            int ticks = 0;
            WithKytonTeardownObservation(() =>
            {
                _kytonObserveDestroyerTick = destroyer =>
                {
                    if (ReferenceEquals(destroyer, fixture.IntakeGame.EntityDestroyer)) ticks++;
                };
                EndExpandedSummoningCorrectionFixture(fixture, out result, beforeDestroyerAdmission: () =>
                {
                    if (actionReached) return;
                    actionReached = true;
                    observe();
                });
                Sprint25Check("kyton-final-destroyer-refused",
                    !result && fixture.DestroyerOwnershipLost && actionReached && ticks == 0,
                    new JObject { ["actionReached"] = actionReached,
                        ["nativeDestroyerTicks"] = ticks, ["ownershipLost"] = fixture.DestroyerOwnershipLost },
                    "The ordinary final destroyer check refuses the new input takeover before ticking native destruction.");
            }, released => Sprint25Check("kyton-final-destroyer-observer-released", released,
                new JObject { ["requestHookReleased"] = released }, "Release only the final teardown observation hooks."));
            return result;
        }

        private void ClearKytonDeferredRecovery(ExpandedSummoningCorrectionFixture fixture)
        {
            if (!ReferenceEquals(_kytonDeferredModeFixture, fixture)) return;
            _kytonDeferredModeFixture = null;
            _kytonDeferredModeClock = null;
            _kytonDeferredComparison = null;
            _kytonNativeDefaultRecovery = null;
        }

        private IEnumerable<int> ReviewSprint25(
            ExpandedSummoningCorrectionFixture fixture)
        {
            bool mode = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            bool pause = Game.Instance.IsPaused;
            string phase = RuntimeTestRequestParser.Sprint25ReviewPhase(_request);
            if (phase == null) throw new InvalidOperationException("Invalid Sprint 25 phase.");
            try
            {
                Sprint25Check("phase", true, new JObject { ["phase"] = phase },
                    "One bounded, validated native review phase is selected.");
                Game.Instance.IsPaused = true;
                CreateExpandedSummoningCorrectionHostile(fixture);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                Game.Instance.TurnBasedCombatController.Activate();
                Game.Instance.IsPaused = false;
                for (int frame = 0; frame < 16; frame++) yield return 0;
                if (phase == "routes") { Sprint25Routes(fixture); yield break; }
                if (phase == "overrun")
                {
                    foreach (int frame in Sprint25Overrun(fixture)) yield return frame;
                    yield break;
                }
                if (phase == "great-cleave")
                {
                    foreach (bool cleaveTurnBased in new[] { false, true })
                        foreach (int frame in Sprint25Cleave(fixture, cleaveTurnBased)) yield return frame;
                    yield break;
                }
                if (phase == "visual-lifecycle")
                {
                    foreach (int frame in Sprint24VisualLifecycle(fixture,
                        new[] { "brachiosaurus", "elephant" }, true,
                        (name, passed, row, expected) => {
                            string id = (string)row["unit"];
                            UnitEntityData actor = fixture.Created.FirstOrDefault(value => value.UniqueId == id && value.View != null);
                            if (actor != null) row["partyCamera"] = WriteExpandedSummoningPartyCameraCapture(
                                actor, _request.EvidenceDirectory, "sprint25-" + name + ".png");
                            Sprint25Check(name, passed, row, expected);
                        }, () => Sprint25VisualSetup(fixture))) yield return frame;
                    yield break;
                }
                if (phase == "rtwp-ai")
                {
                    foreach (string key in new[] { "brachiosaurus", "elephant" })
                        foreach (int frame in Sprint24AiFallback(fixture, key,
                            key == "brachiosaurus" ? 10.5f : 6f,
                            Sprint25Check, true)) yield return frame;
                    yield break;
                }
                bool turnBased = phase == "turn-based-commands";
                foreach (string key in new[] { "brachiosaurus", "elephant" })
                {
                    UnitEntityData owner = CastExpandedSummoningOwnTier(fixture, key);
                    SetExpandedSummoningBrainActive(owner, false);
                    try
                    {
                        foreach (int frame in Sprint25NativeAppearance(owner, key)) yield return frame;
                        if (!turnBased)
                        {
                            foreach (int frame in Sprint22SetPowerAttack(owner, false)) yield return frame;
                            Sprint25Profile(fixture, owner, key);
                            foreach (int frame in Sprint25PowerAttack(owner, key, false)) yield return frame;
                            Sprint25Body(owner, key, "idle");
                            foreach (int frame in Sprint25SignedStrength(fixture, owner, key)) yield return frame;
                        }
                        foreach (int frame in Sprint25OrdinaryAttack(fixture,
                            owner, key, turnBased)) yield return frame;
                    }
                    finally
                    {
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                        Game.Instance.TurnBasedCombatController.Activate();
                        owner.Commands.InterruptAll(true);
                        if (owner.IsInCombat) owner.LeaveCombat();
                        DisposeExpandedSummoningUnits(fixture.Created, new[] { owner });
                    }
                    bool trampleCaptured = false;
                    int trampleContactFrame = -1;
                    string trampleUnit = null;
                    foreach (int frame in Sprint23NativeTrampleCommand(fixture,
                        turnBased, key, key == "brachiosaurus" ? 32 : 25, 2,
                        key == "brachiosaurus" ? DiceType.D6 : DiceType.D8,
                        key == "brachiosaurus" ? 19 : 15, Sprint25Check,
                        (unit, frame) => {
                            Sprint25Body(unit, key, "trample-" + turnBased + "-" + frame);
                            trampleCaptured = true; trampleContactFrame = frame;
                            trampleUnit = unit.UniqueId;
                        }, true)) yield return frame;
                    Sprint25Check("trample-contact-capture-" + key + "-" + turnBased,
                        trampleCaptured, new JObject { ["unit"] = trampleUnit,
                            ["contactFrame"] = trampleContactFrame },
                        "A normal party-camera original-body capture is required at the actual native Trample save/damage contact.");
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                    Game.Instance.TurnBasedCombatController.Activate();
                }
                if (!turnBased) Sprint25TriceratopsControl(fixture);
            }
            finally
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = mode;
                Game.Instance.TurnBasedCombatController.Activate();
                Game.Instance.IsPaused = pause;
            }
        }

        private IEnumerable<int> Sprint25OrdinaryAttack(
            ExpandedSummoningCorrectionFixture fixture, UnitEntityData owner,
            string key, bool turnBased)
        {
            UnitEntityData target = fixture.Hostile;
            UnityEngine.Random.State random = UnityEngine.Random.state;
            int attackBefore = owner.Stats.AdditionalAttackBonus.BaseValue;
            var observer = new Sprint24AttackObserver {
                Owner = owner, Target = target, BeforeRoll = value => {
                    owner.Stats.AdditionalAttackBonus.BaseValue = 100;
                    UnityEngine.Random.InitState(FindNativeD20Seed(18));
                }
            };
            var costRows = new JArray();
            FirearmReviewCosts costs = null;
            EventBus.Subscribe(observer);
            try
            {
                costs = new FirearmReviewCosts(owner, costRows);
                float reach = (key == "brachiosaurus" ? 20 : 10) * .3048f;
                float distanceOffset = owner.Corpulence + target.Corpulence;
                // Mutual sight is 8.5 m for a peaceful hostile, 11.7 m in
                // combat. The 20-foot boundary plus actor radii exceeds the
                // former. Establish combat, not a vision override.
                owner.Commands.InterruptAll(true);
                target.Commands.InterruptAll(true);
                owner.Commands.RemoveFinishedAndUpdateQueue();
                target.Commands.RemoveFinishedAndUpdateQueue();
                owner.JoinCombat(); target.JoinCombat();
                if (turnBased && CombatController.IsInTurnBasedCombat())
                    throw new InvalidOperationException("Survey the giant attack lane before native turn enrollment.");
                Vector3 far; string lane, direction;
                Vector3 origin = Sprint24AiCombatLane(fixture.Caster, owner, target,
                    reach + distanceOffset + .2f, out far, out lane, out direction);
                Vector3 forward = (far - origin).normalized;
                PlaceExpandedSummoningUnit(owner, origin);
                PlaceExpandedSummoningUnit(target, far);
                if (turnBased)
                {
                    // Survey/place before enabling turn-based mode, as the
                    // qualified charge/trample paths do. Preserve that lane
                    // while existing enrollment prepares the exact actor turn.
                    var admission = new JObject { ["legalLaneSurvey"] = lane };
                    foreach (int frame in Sprint22EnrollTurnBasedOwners(
                        new[] { owner }, target, admission)) yield return frame;
                    int waited = 0;
                    while (!Sprint18OwnerIsActing(owner) && waited++ < 500) yield return 0;
                    bool acting = Sprint18OwnerIsActing(owner);
                    admission["acting"] = acting;
                    admission["nativeTurnWaitFrames"] = waited;
                    bool admitted = (bool)admission["admitted"] && acting &&
                        (bool?)admission["turnBasedBefore"] == false;
                    Sprint25Check("ordinary-turn-admission-" + key, admitted, admission,
                        "A surveyed legal lane precedes native enrollment and the exact owner reaches its own turn without initiative/current-turn/cooldown writes.");
                    if (!admitted) throw new InvalidOperationException("Giant owner did not reach its native turn: " + admission);
                }
                var range = new UnitAttack(target);
                range.Init(owner);
                PlaceExpandedSummoningUnit(target, origin + forward *
                    (reach + distanceOffset - .05f));
                float inside = owner.DistanceTo(target);
                bool insideAccepted = range.IsUnitEnoughClose;
                PlaceExpandedSummoningUnit(target, origin + forward *
                    (reach + distanceOffset + .05f));
                float outside = owner.DistanceTo(target);
                bool outsideAccepted = range.IsUnitEnoughClose;
                Sprint25Check("reach-boundary-" + key + "-" + turnBased,
                    Math.Abs(range.ApproachRadius - distanceOffset - reach) < .02f &&
                    Math.Abs(owner.Body.PrimaryHand.MaybeWeapon.AttackRange.Meters - reach) < .02f &&
                    inside < range.ApproachRadius && outside > range.ApproachRadius && insideAccepted && !outsideAccepted,
                    new JObject { ["unit"] = owner.UniqueId,
                        ["target"] = target.UniqueId, ["nativeApproachRadius"] = range.ApproachRadius,
                        ["insideNativeDistance"] = inside, ["outsideNativeDistance"] = outside,
                        ["ownerCorpulence"] = owner.Corpulence, ["targetCorpulence"] = target.Corpulence,
                        ["nativeBodyRadiusAddition"] = distanceOffset,
                        ["legalLaneSurvey"] = lane,
                        ["nativeInsideAccepted"] = insideAccepted, ["nativeOutsideAccepted"] = outsideAccepted,
                        ["weaponRange"] = owner.Body.PrimaryHand.MaybeWeapon.AttackRange.Meters },
                    "The actual UnitAttack approach radius and engine distance convention discriminate the printed reach boundary.");
                PlaceExpandedSummoningUnit(target, origin + forward * 2);
                owner.Memory.Add(target); target.Memory.Add(owner);
                owner.JoinCombat(); target.JoinCombat();
                if (!owner.IsInCombat || !target.IsInCombat)
                    throw new InvalidOperationException("Ordinary attack combat prerequisites are unmet.");
                bool combatThroughout = owner.IsInCombat;
                float standardBefore = owner.CombatState.Cooldown.StandardAction;
                float moveBefore = owner.CombatState.Cooldown.MoveAction;
                float maxStandard = standardBefore, maxMove = moveBefore;
                UnitAttack command = null;
                foreach (int frame in Sprint24RunAttackCommand(fixture, owner,
                    target, true, value => command = value,
                    (unit, step) => Sprint25Body(unit, key, "attack-" + turnBased + "-" + step)))
                {
                    maxStandard = Math.Max(maxStandard, owner.CombatState.Cooldown.StandardAction);
                    maxMove = Math.Max(maxMove, owner.CombatState.Cooldown.MoveAction);
                    combatThroughout &= owner.IsInCombat;
                    yield return frame;
                }
                maxStandard = Math.Max(maxStandard, owner.CombatState.Cooldown.StandardAction);
                maxMove = Math.Max(maxMove, owner.CombatState.Cooldown.MoveAction);
                combatThroughout &= owner.IsInCombat;
                int count = key == "brachiosaurus" ? 1 : 2;
                bool exact = command != null && command.IsFinished &&
                    combatThroughout && costs.Count(command) == 1 && costs.Exact(command, turnBased) &&
                    command.AllAttacks.Count == count && observer.WeaponAttacks.Count == count &&
                    observer.Rolls.Count == count && observer.Rolls.All(value => value.IsHit) &&
                    observer.WeaponAttacks.All(value => !value.IsCharge && !value.IsAttackOfOpportunity);
                Sprint25Check("ordinary-command-" + key + "-" + turnBased,
                    exact, new JObject { ["unit"] = owner.UniqueId, ["target"] = target.UniqueId,
                        ["mode"] = turnBased ? "turn-based" : "rtwp",
                        ["commandFinished"] = command?.IsFinished,
                        ["commandResult"] = command?.Result.ToString(),
                        ["plannedAttacks"] = command?.AllAttacks.Count,
                        ["rolls"] = observer.Rolls.Count,
                        ["weapons"] = new JArray(observer.WeaponAttacks.Select(value => value.Weapon.Blueprint.AssetGuid)),
                        ["damage"] = new JArray(observer.Damage.Select(Sprint16DamageEvent)),
                        ["standardCooldown"] = new JArray(standardBefore, maxStandard, owner.CombatState.Cooldown.StandardAction),
                        ["moveCooldown"] = new JArray(moveBefore, maxMove, owner.CombatState.Cooldown.MoveAction),
                        ["nativeEconomy"] = !command.Cutscene && !command.IsIgnoreCooldown,
                        ["combatThroughout"] = combatThroughout,
                        ["nativeCostApplications"] = costs.Count(command),
                        ["nativeCostExact"] = costs.Exact(command, turnBased),
                        ["nativeCostBoundary"] = costRows },
                    "The real ordinary command executes exactly the frozen routine and crosses the native cost boundary exactly once with the engine's elapsed-time/mode charge, in combat, without a cutscene or cooldown bypass.");
                Sprint25Body(owner, key, "ordinary-attack-" + turnBased);
            }
            finally
            {
                try { costs?.Dispose(); }
                finally
                {
                    EventBus.Unsubscribe(observer);
                    owner.Stats.AdditionalAttackBonus.BaseValue = attackBefore;
                    owner.Commands.InterruptAll(true);
                    owner.Commands.RemoveFinishedAndUpdateQueue();
                    UnityEngine.Random.state = random;
                    ResetExpandedSummoningHostile(fixture);
                }
            }
        }

        private void Sprint25Routes(ExpandedSummoningCorrectionFixture fixture)
        {
            SummonVariantSpec[] routes = ExpandedSummoningCatalog.GenerateVariants(SummonFamily.Monster)
                .Concat(ExpandedSummoningCatalog.GenerateVariants(SummonFamily.NaturesAlly))
                .Where(value => GiantBodyRulesPolicy.IsGiantBody(value.Creature.Key)).ToArray();
            SummonVariantSpec[] brach = routes.Where(value => value.Creature.Key == "brachiosaurus").ToArray();
            bool exact = routes.Length == 11 && brach.Length == 3 &&
                brach.All(value => value.Family == SummonFamily.NaturesAlly) &&
                routes.Count(value => value.Creature.Key == "elephant") == 8 &&
                routes.Where(value => value.Creature.Key == "elephant").All(SummonVisibilityCatalog.IsPublished);
            Sprint25Check("route-census", exact, new JObject { ["routes"] = new JArray(routes.Select(value => value.StableKey)),
                ["published"] = new JArray(routes.Where(SummonVisibilityCatalog.IsPublished).Select(value => value.StableKey)) },
                "Exactly three SNA-only Brachiosaurus and eight unchanged public Elephant roots exist.");
            Sprint25IconConsumers(fixture, routes);
            foreach (SummonVariantSpec route in routes.Where(value => !SummonVisibilityCatalog.IsPublished(value)))
            {
                UnitEntityData[] units = CastExpandedSummoningVariant(fixture.Blueprints,
                    fixture.Caster, route, null, fixture.Evidence);
                fixture.Created.AddRange(units);
                int low = route.Multiplicity == SummonMultiplicity.OneD4PlusOne ? 2 : 1;
                int high = route.Multiplicity == SummonMultiplicity.One ? 1 :
                    route.Multiplicity == SummonMultiplicity.OneD3 ? 3 : 5;
                Sprint25Check("hidden-route-" + route.StableKey,
                    units.Length >= low && units.Length <= high &&
                    units.All(value => value.Blueprint.name == GiantBodyVisualPolicy.BrachiosaurusBlueprintName && Sprint24TemplateCount(value) == 0),
                    new JObject { ["route"] = route.StableKey,
                        ["units"] = new JArray(units.Select(Sprint22UnitReadback)),
                        ["execution"] = _expandedSummoningLastAbilityExecution },
                    "The registered hidden SNA route produces only its exact untemplated unit and legal quantity; public slot/selection proof remains separate.");
                DisposeExpandedSummoningUnits(fixture.Created, units);
            }
            Sprint24PlayerRoutes(fixture, routes.Where(SummonVisibilityCatalog.IsPublished).ToArray(), Sprint25Check, true);
        }

        private void Sprint25Profile(ExpandedSummoningCorrectionFixture fixture,
            UnitEntityData owner, string key)
        {
            bool brach = key == "brachiosaurus";
            ItemEntityWeapon[] limbs = Sprint19Limbs(owner);
            var attacks = new JArray();
            bool exact = limbs.Length == (brach ? 1 : 2);
            for (int index = 0; index < limbs.Length; index++)
            {
                RuleCalculateWeaponStats stats = Rulebook.Trigger(
                    new RuleCalculateWeaponStats(owner, limbs[index], null));
                BaseDamage damage = stats.DamageDescription[0].CreateDamage();
                int attack = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(
                    owner, limbs[index], 0)).Result;
                bool row = !limbs[index].IsSecondary && attack == (brach ? 23 : 16) &&
                    damage.Dice.Rolls == (brach ? 4 : 2) &&
                    damage.Dice.Dice == (brach || index == 1 ? DiceType.D6 : DiceType.D8) &&
                    damage.Bonus == (brach ? 19 : 10);
                exact &= row;
                attacks.Add(new JObject { ["weapon"] = limbs[index].Blueprint.AssetGuid,
                    ["attack"] = attack, ["secondary"] = limbs[index].IsSecondary,
                    ["damage"] = Sprint16DamageLine(damage), ["exact"] = row });
            }
            Sprint14CmdBreakdown ordinary = ProbeCombatManeuverDefenceParts(
                fixture.Hostile, owner, CombatManeuver.Grapple);
            Sprint14CmdBreakdown trip = ProbeCombatManeuverDefenceParts(
                fixture.Hostile, owner, CombatManeuver.Trip);
            string[] elephantFeats = { "54ee847996c25cd4ba8773d7b8555174", "79042cb55f030614ea29956177977c52",
                "b3614622866fe7046b787a548bbd7f59", "175d1577bb6c9a04baf88eec99c66334",
                "9972f33f977fc724c838e59641b2fca5", "f74c6bdf5c5f5374fb9302ecdc1f7d64" };
            string[] granted = owner.Descriptor.Progression.Features.Enumerable.Select(value => value.Blueprint.AssetGuid).ToArray();
            int bullRush = Rulebook.Trigger(new RuleCalculateCMB(owner, fixture.Hostile, CombatManeuver.BullRush)).Result;
            int ordinaryCmb = Rulebook.Trigger(new RuleCalculateCMB(owner, fixture.Hostile, CombatManeuver.Trip)).Result;
            exact &= owner.Stats.Strength.Bonus == (brach ? 13 : 10) &&
                owner.Stats.HitPoints.ModifiedValue == (brach ? 171 : 93) &&
                owner.Descriptor.Progression.CharacterLevel == (brach ? 18 : 11) &&
                limbs.All(value => value.AttackRange.Value == (brach ? 20 : 10)) &&
                owner.Descriptor.State.Size == (brach ? Size.Gargantuan : Size.Huge) &&
                trip.Result - ordinary.Result == 4 &&
                bullRush - ordinaryCmb == 2 &&
                owner.Stats.SaveFortitude.ModifiedValue == (brach ? 18 : 13) &&
                owner.Stats.SaveWill.ModifiedValue == (brach ? 9 : 6) &&
                owner.Stats.SkillPerception.ModifiedValue == (brach ? 28 : 21) &&
                (brach || elephantFeats.All(granted.Contains));
            Sprint25Check("profile-" + key, exact, new JObject {
                ["unit"] = owner.UniqueId, ["blueprint"] = owner.Blueprint.AssetGuid,
                ["strength"] = owner.Stats.Strength.ModifiedValue,
                ["hd"] = owner.Descriptor.Progression.CharacterLevel,
                ["hp"] = owner.Stats.HitPoints.ModifiedValue,
                ["reachFeet"] = owner.Stats.Reach.ModifiedValue,
                ["effectiveWeaponReachFeet"] = new JArray(limbs.Select(value => value.AttackRange.Value)),
                ["reachConvention"] = "Native Reach stat is an intermediate; ItemEntityWeapon reach is measured separately from UnitAttack's added actor radii.",
                ["size"] = owner.Descriptor.State.Size.ToString(), ["attacks"] = attacks,
                ["cmd"] = ordinary.Describe("CMD"), ["tripCmd"] = trip.Describe("trip"),
                ["cmb"] = ordinaryCmb, ["bullRushCmb"] = bullRush,
                ["fortitude"] = owner.Stats.SaveFortitude.ModifiedValue,
                ["will"] = owner.Stats.SaveWill.ModifiedValue,
                ["perception"] = owner.Stats.SkillPerception.ModifiedValue,
                ["perceptionBreakdown"] = DescribeSprint16Skill(owner.Stats.SkillPerception),
                ["difficultyAcContribution"] = owner.Stats.AC.Modifiers
                    .Where(value => value.ModDescriptor == ModifierDescriptor.Difficulty).Sum(value => value.ModValue),
                ["requiredElephantFeatGuids"] = new JArray(elephantFeats),
                ["facts"] = new JArray(owner.Descriptor.Progression.Features.Enumerable
                    .Select(value => value.Blueprint.name)) },
                "The live frozen adult routine, attack roles, Strength, HD, reach and quadruped defense match the selected profile.");
        }

        private IEnumerable<int> Sprint25SignedStrength(ExpandedSummoningCorrectionFixture fixture,
            UnitEntityData owner, string key)
        {
            int before = owner.Stats.Strength.BaseValue;
            int attackBefore = owner.Stats.AdditionalAttackBonus.BaseValue;
            int reflexBefore = fixture.Hostile.Stats.SaveReflex.BaseValue;
            UnityEngine.Random.State random = UnityEngine.Random.state;
            ExpandedSummoningCorrectionFixture rules = _rulesFixture;
            string trampleName = "KMG_Summoning_Special_" +
                (key == "brachiosaurus" ? "Brachiosaurus" : "Elephant") + "_Trample";
            var rows = new JArray();
            bool exact = true;
            var observer = new Sprint24AttackObserver { Owner = owner, Target = fixture.Hostile,
                BeforeRoll = value => UnityEngine.Random.InitState(FindNativeD20Seed(18)) };
            var toggle = owner.Descriptor.ActivatableAbilities.Enumerable.Single(value =>
                value.Blueprint.AssetGuid == "a7b339e4f6ff93a4697df5d7a87ff619");
            EventBus.Subscribe(observer);
            try
            {
                _rulesFixture = fixture;
                owner.Stats.AdditionalAttackBonus.BaseValue = 100;
                // Independent frozen expected table; the production formula is
                // not called to calculate its own expected result.
                foreach (int[] entry in new[] { new[] { 36, 13, 19, 32, 28 },
                    new[] { 32, 11, 16, 30, 26 }, new[] { 10, 0, 0, 19, 15 }, new[] { 4, -3, -3, 16, 12 } })
                {
                    owner.Stats.Strength.BaseValue = entry[0];
                    int modifier = owner.Stats.Strength.Bonus;
                    var limbs = new JArray();
                    foreach (ItemEntityWeapon limb in Sprint19Limbs(owner))
                    {
                        foreach (int frame in Sprint22SetPowerAttack(owner, false)) yield return frame;
                        JObject toggleBefore = Sprint22PowerAttackState(owner, toggle);
                        bool powerAttackAbsentBefore = owner.Descriptor.Buffs.GetBuff(toggle.Blueprint.Buff) == null;
                        var attack = new RuleAttackWithWeapon(owner, fixture.Hostile, limb, 0);
                        RuleCalculateWeaponStats stats = Rulebook.Trigger(
                            new RuleCalculateWeaponStats(owner, limb, attack));
                        BaseDamage damage = stats.DamageDescription[0].CreateDamage();
                        int expected = key == "brachiosaurus" ? entry[2] : entry[1];
                        observer.Clear();
                        Rulebook.Trigger(attack);
                        RuleDealDamage dealtWeapon = observer.Damage.FirstOrDefault();
                        exact &= modifier == entry[1] && damage.Bonus == expected &&
                            powerAttackAbsentBefore &&
                            dealtWeapon != null && dealtWeapon.DamageBundle.First.Bonus == expected;
                        limbs.Add(new JObject { ["weapon"] = limb.Blueprint.AssetGuid,
                            ["expectedBonus"] = expected, ["damage"] = Sprint16DamageLine(damage),
                            ["powerAttackBefore"] = toggleBefore,
                            ["powerAttackAfterActualAttack"] = Sprint22PowerAttackState(owner, toggle),
                            ["actualDamageRule"] = dealtWeapon == null ? null : Sprint16DamageEvent(dealtWeapon) });
                    }
                    PrepareExpandedSummoningTrampleResponsePair(fixture, owner,
                        fixture.Hostile, 0, 1f);
                    fixture.Hostile.Stats.SaveReflex.BaseValue = -100;
                    Game.Instance.Player.GameTime += TimeSpan.FromSeconds(6);
                    ExpandedSummoningTrampleContactResult trample = RunExpandedSummoningTrampleContact(
                        owner, fixture.Hostile, "sprint25-signed-" + entry[1], 10, trampleName);
                    BaseDamage dealt = trample.Damage.Count == 1 ? trample.Damage[0].DamageBundle.First : null;
                    exact &= dealt != null && dealt.Bonus == entry[2] && trample.Saves.Count == 1 &&
                        trample.Saves[0].DifficultyClass == entry[key == "brachiosaurus" ? 3 : 4];
                    rows.Add(new JObject { ["score"] = owner.Stats.Strength.ModifiedValue,
                        ["modifier"] = modifier, ["weapons"] = limbs,
                        ["trample"] = Sprint23TrampleResult(trample), ["expectedTrampleBonus"] = entry[2] });
                }
                owner.Stats.Strength.BaseValue = before;
                BlueprintCharacterClass animal = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(
                    BlueprintBootstrap.Library, "4cd1757a0eea7694ba5c933729a53920", "native animal racial class");
                UnitEntityData growth = CastExpandedSummoningQuietUnit(fixture, key);
                try
                {
                    growth.Descriptor.Progression.AddClassLevel(animal);
                    growth.Descriptor.Progression.AddClassLevel(animal);
                    PrepareExpandedSummoningTrampleResponsePair(fixture, growth, fixture.Hostile, 0, 1f);
                    Game.Instance.Player.GameTime += TimeSpan.FromSeconds(6);
                    var liveHd = RunExpandedSummoningTrampleContact(growth, fixture.Hostile, "sprint25-live-hd", 10, trampleName);
                    bool liveExact = liveHd.Saves.Count == 1 && liveHd.Saves[0].DifficultyClass == (key == "brachiosaurus" ? 33 : 26);
                    exact &= liveExact;
                    rows.Add(new JObject { ["case"] = "two-live-racial-HD-added", ["unit"] = growth.UniqueId,
                        ["hd"] = growth.Descriptor.Progression.CharacterLevel,
                        ["trample"] = Sprint23TrampleResult(liveHd), ["exact"] = liveExact });
                }
                finally { DisposeExpandedSummoningUnits(fixture.Created, new[] { growth }); }
            }
            finally
            {
                owner.Stats.Strength.BaseValue = before;
                owner.Stats.AdditionalAttackBonus.BaseValue = attackBefore;
                fixture.Hostile.Stats.SaveReflex.BaseValue = reflexBefore;
                EventBus.Unsubscribe(observer);
                _rulesFixture = rules;
                UnityEngine.Random.state = random;
                ResetExpandedSummoningHostile(fixture);
            }
            Sprint25Check("signed-strength-" + key, exact, new JObject {
                ["unit"] = owner.UniqueId, ["target"] = fixture.Hostile.UniqueId,
                ["cases"] = rows },
                "Actual native weapon-stat damage and production trample damage match independent odd-positive, zero and penalty Strength rows.");
        }

        private IEnumerable<int> Sprint25Movement(ExpandedSummoningCorrectionFixture fixture)
        {
            foreach (string key in new[] { "brachiosaurus", "elephant" })
            {
                UnitEntityData unit = CastExpandedSummoningQuietUnit(fixture, key);
                try
                {
                    foreach (int frame in Sprint25NativeAppearance(unit, key)) yield return frame;
                    Vector3 destination; string survey, direction;
                    Vector3 origin = Sprint24AiCombatLane(fixture.Caster, unit,
                        fixture.Hostile, 6f, out destination, out survey, out direction);
                    PlaceExpandedSummoningUnit(unit, origin);
                    var move = new UnitMoveTo(destination, .5f);
                    move.Init(unit);
                    if (!move.CanStart) throw new InvalidOperationException("Native giant movement command refused.");
                    unit.Commands.Run(move);
                    float velocity = 0;
                    int contacts = 0, frames = 0;
                    DateTime deadline = DateTime.UtcNow.AddSeconds(25);
                    while (!move.IsFinished && frames++ < 1500 && DateTime.UtcNow < deadline)
                    {
                        velocity = Math.Max(velocity, unit.View.MovementAgent.Velocity.magnitude);
                        contacts = Math.Max(contacts, unit.View.MovementAgent.UnitContacts?.Count ?? 0);
                        if (frames == 6 || frames == 24) Sprint25Body(unit, key, "movement-" + frames);
                        yield return 0;
                    }
                    float travel = Vector3.Distance(origin, unit.Position);
                    float gap = Vector3.Distance(destination, unit.Position);
                    Sprint25Check("movement-" + key, move.IsFinished && travel > 1f && gap <= 1.5f && velocity > .01f,
                        new JObject { ["unit"] = unit.UniqueId, ["survey"] = survey,
                            ["origin"] = SurveyVector(origin), ["destination"] = SurveyVector(destination),
                            ["travel"] = travel, ["gap"] = gap, ["maximumVelocity"] = velocity,
                            ["nativeContacts"] = contacts, ["corpulence"] = unit.Corpulence,
                            ["commandFinished"] = move.IsFinished, ["frames"] = frames },
                        "The original body and native selection navigate a connected real area route with native movement, contacts and command completion.");
                    unit.Commands.InterruptAll(true);
                    unit.Commands.RemoveFinishedAndUpdateQueue();
                    foreach (int frame in Sprint25ConfinedMove(fixture, unit, key)) yield return frame;
                }
                finally
                {
                    unit.Commands.InterruptAll(true);
                    DisposeExpandedSummoningUnits(fixture.Created, new[] { unit });
                }
            }
        }

        private IEnumerable<int> Sprint25ConfinedMove(ExpandedSummoningCorrectionFixture fixture,
            UnitEntityData unit, string key)
        {
            Vector3 from = Vector3.zero, to = Vector3.zero;
            float width = 0;
            bool found = false;
            foreach (float distance in new[] { 0f, 4f, 8f, 12f })
            {
                foreach (Vector3 offset in CompassOffsets)
                {
                    var centre = AstarPath.active.GetNearest(fixture.Caster.Position + offset * distance);
                    if (centre.node == null || !centre.node.Walkable) continue;
                    foreach (Vector3 direction in CompassOffsets)
                    {
                        var leftEnd = AstarPath.active.GetNearest(centre.clampedPosition - direction * 2f);
                        var rightEnd = AstarPath.active.GetNearest(centre.clampedPosition + direction * 2f);
                        if (leftEnd.node == null || rightEnd.node == null || !leftEnd.node.Walkable || !rightEnd.node.Walkable ||
                            leftEnd.node.Area != rightEnd.node.Area || Vector3.Distance(leftEnd.clampedPosition, rightEnd.clampedPosition) < 3f) continue;
                        Vector3 side = Vector3.Cross(direction, Vector3.up);
                        Vector3 left = Kingmaker.View.ObstacleAnalyzer.TraceAlongNavmesh(centre.clampedPosition, centre.clampedPosition + side * 4f);
                        Vector3 right = Kingmaker.View.ObstacleAnalyzer.TraceAlongNavmesh(centre.clampedPosition, centre.clampedPosition - side * 4f);
                        float clearance = Vector3.Distance(left, centre.clampedPosition) + Vector3.Distance(right, centre.clampedPosition);
                        Vector3 line = Kingmaker.View.ObstacleAnalyzer.TraceAlongNavmesh(leftEnd.clampedPosition, rightEnd.clampedPosition);
                        if (clearance < 1f || clearance >= 7.8f || Vector3.Distance(line, rightEnd.clampedPosition) > .25f) continue;
                        from = leftEnd.clampedPosition; to = rightEnd.clampedPosition; width = clearance; found = true; break;
                    }
                    if (found) break;
                }
                if (found) break;
            }
            if (!found)
            {
                Sprint25Check("confined-fixture-" + key, false, new JObject { ["setup"] = "no-measured-confined-native-segment" },
                    "The native first-area graph supplies a measured confined segment; absence is unmet setup, not product proof.");
                yield break;
            }
            PlaceExpandedSummoningUnit(unit, from);
            var command = new UnitMoveTo(to, .5f); command.Init(unit);
            bool canStart = command.CanStart;
            if (canStart) unit.Commands.Run(command);
            DateTime deadline = DateTime.UtcNow.AddSeconds(15);
            while (canStart && !command.IsFinished && !unit.Destroyed && unit.View != null && DateTime.UtcNow < deadline) yield return 0;
            bool finite = !float.IsNaN(unit.Position.x + unit.Position.y + unit.Position.z) &&
                !float.IsInfinity(unit.Position.x + unit.Position.y + unit.Position.z);
            Sprint25Check("confined-movement-" + key, finite && !unit.Destroyed && unit.View != null && (!canStart || command.IsFinished),
                new JObject { ["unit"] = unit.UniqueId, ["nativeClearance"] = width, ["corpulence"] = unit.Corpulence,
                    ["from"] = SurveyVector(from), ["to"] = SurveyVector(to), ["canStart"] = canStart,
                    ["commandFinished"] = command.IsFinished, ["commandResult"] = command.Result.ToString(),
                    ["finalPosition"] = SurveyVector(unit.Position) },
                "In a measured confined native lane, the already-proven mobile unit finishes its command or refuses safely; no invalid placement or command stall is accepted.");
            unit.Commands.InterruptAll(true);
        }

        private IEnumerable<int> Sprint25VisualSetup(ExpandedSummoningCorrectionFixture fixture)
        {
            foreach (int frame in Sprint25Movement(fixture)) yield return frame;
            foreach (string key in new[] { "brachiosaurus", "elephant" })
            {
                Mesh beforeMesh, restoredMesh; string[] beforeBones, restoredBones;
                Texture2D beforePaint, restoredPaint; string beforeStatus, restoredStatus;
                bool loaded = PteranodonAssetRuntime.TryGetGiantBodyVisual(key, out beforeMesh,
                    out beforeBones, out beforePaint, out beforeStatus);
                UnitEntityData failed = null;
                try
                {
                    using (PteranodonAssetRuntime.WithdrawGiantBodyForTest(key))
                        failed = CastExpandedSummoningQuietUnit(fixture, key);
                    foreach (int frame in Sprint25NativeAppearance(failed, key)) yield return frame;
                    var skins = failed.View.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    string outcome = ExpandedSummoningPteranodonViewPatch.DescribeView(failed.View);
                    Sprint25Check("payload-fallback-" + key,
                        loaded && outcome.StartsWith("donor-visual:withdrawn-for-test:", StringComparison.Ordinal) &&
                        skins.Any(value => value.enabled && value.sharedMesh != null && value.sharedMesh.name != "KMG_" + key + "_Original") &&
                        ExpandedSummoningPteranodonViewPatch.CaptureGiantBodyOwnedResources(failed.View).Length == 0,
                        new JObject { ["unit"] = failed.UniqueId, ["outcome"] = outcome },
                        "An unavailable project payload leaves a usable native donor with no private attachment allocation.");
                }
                finally
                {
                    if (failed != null) DisposeExpandedSummoningUnits(fixture.Created, new[] { failed });
                }
                bool restored = PteranodonAssetRuntime.TryGetGiantBodyVisual(key, out restoredMesh,
                    out restoredBones, out restoredPaint, out restoredStatus);
                Sprint25Check("payload-cache-restored-" + key,
                    loaded && restored && ReferenceEquals(beforeMesh, restoredMesh) && ReferenceEquals(beforePaint, restoredPaint) &&
                    beforeBones != null && restoredBones != null && beforeBones.SequenceEqual(restoredBones) && beforeStatus == restoredStatus,
                    new JObject { ["creature"] = key, ["status"] = restoredStatus },
                    "The fault scope restores the exact intended process-cache references and status.");
                var route = ExpandedSummoningOwnTierVariant(key, SummonMultiplicity.OneD4PlusOne);
                UnitEntityData[] group = CastExpandedSummoningVariant(fixture.Blueprints, fixture.Caster, route, null, fixture.Evidence);
                fixture.Created.AddRange(group);
                var resources = new List<UnityEngine.Object>();
                try
                {
                    foreach (UnitEntityData unit in group) SetExpandedSummoningBrainActive(unit, false);
                    foreach (UnitEntityData unit in group)
                        foreach (int frame in Sprint25NativeAppearance(unit, key)) yield return frame;
                    bool quantity = group.Length >= 2 && group.Length <= 5 && group.All(value =>
                        EntityFadedIn(value) && DissolveAmount(value) >= 0f && DissolveAmount(value) <= .02f);
                    for (int index = 0; index < group.Length; index++)
                    {
                        Sprint25Body(group[index], key, "quantity-" + index);
                        resources.AddRange(ExpandedSummoningPteranodonViewPatch.CaptureGiantBodyOwnedResources(group[index].View));
                    }
                    Sprint25Check("quantity-visible-" + key, quantity,
                        new JObject { ["route"] = route.StableKey, ["units"] = new JArray(group.Select(value => value.UniqueId)),
                            ["quantity"] = group.Length, ["allFadedIn"] = group.All(EntityFadedIn) },
                        "A representative real quantity cast produces two to five visible, attached, selectable original bodies.");
                }
                finally { DisposeExpandedSummoningUnits(fixture.Created, group); }
                for (int frame = 0; frame < 60 && resources.Any(value => value != null); frame++)
                { Game.Instance.EntityDestroyer.Tick(); yield return 0; }
                Sprint25Check("quantity-resource-cleanup-" + key, resources.All(value => value == null),
                    new JObject { ["privateCaptured"] = resources.Count, ["privateRemaining"] = resources.Count(value => value != null) },
                    "Native quantity despawn releases every captured private object while the intended shared cache remains owned by the process.");
            }
        }

        private IEnumerable<int> Sprint25PowerAttack(UnitEntityData owner, string key, bool turnBased)
        {
            ItemEntityWeapon[] weapons = Sprint19Limbs(owner);
            foreach (int frame in Sprint22SetPowerAttack(owner, false)) yield return frame;
            int[] attackOff = weapons.Select(value => Rulebook.Trigger(
                new RuleCalculateAttackBonusWithoutTarget(owner, value, 0)).Result).ToArray();
            int[] damageOff = weapons.Select(value => Rulebook.Trigger(
                new RuleCalculateWeaponStats(owner, value, null)).DamageDescription[0].CreateDamage().Bonus).ToArray();
            foreach (int frame in Sprint22SetPowerAttack(owner, true)) yield return frame;
            int[] attackOn = weapons.Select(value => Rulebook.Trigger(
                new RuleCalculateAttackBonusWithoutTarget(owner, value, 0)).Result).ToArray();
            int[] damageOn = weapons.Select(value => Rulebook.Trigger(
                new RuleCalculateWeaponStats(owner, value, null)).DamageDescription[0].CreateDamage().Bonus).ToArray();
            int penalty = key == "brachiosaurus" ? 4 : 3;
            int bonus = key == "brachiosaurus" ? 12 : 6;
            Sprint25Check("power-attack-" + key + "-" + turnBased,
                Enumerable.Range(0, weapons.Length).All(index => attackOn[index] == attackOff[index] - penalty &&
                    damageOn[index] == damageOff[index] + bonus),
                new JObject { ["unit"] = owner.UniqueId, ["attackOff"] = new JArray(attackOff),
                    ["attackOn"] = new JArray(attackOn), ["damageOff"] = new JArray(damageOff),
                    ["damageOn"] = new JArray(damageOn) },
                "The granted native Power Attack toggle changes every primary attack by the frozen adult penalty and appropriate lone/multiple-primary damage benefit.");
            foreach (int frame in Sprint22SetPowerAttack(owner, false)) yield return frame;
        }

        private void Sprint25TriceratopsControl(ExpandedSummoningCorrectionFixture fixture)
        {
            UnitEntityData unit = CastExpandedSummoningQuietUnit(fixture, "triceratops");
            ExpandedSummoningCorrectionFixture previous = _rulesFixture;
            int reflex = fixture.Hostile.Stats.SaveReflex.BaseValue;
            try
            {
                _rulesFixture = fixture;
                var rows = new JArray();
                bool exact = true;
                foreach (int[] entry in new[] { new[] { 32, 16, 28 }, new[] { 4, -3, 14 } })
                {
                    unit.Stats.Strength.BaseValue = entry[0];
                    PrepareExpandedSummoningTrampleResponsePair(fixture, unit, fixture.Hostile, 0, 1f);
                    fixture.Hostile.Stats.SaveReflex.BaseValue = -100;
                    Game.Instance.Player.GameTime += TimeSpan.FromSeconds(6);
                    var result = RunExpandedSummoningTrampleContact(unit, fixture.Hostile, "sprint25-triceratops-control", 10);
                    BaseDamage damage = result.Damage.Count == 1 ? result.Damage[0].DamageBundle.First : null;
                    exact &= damage != null && damage.Dice.Rolls == 1 && damage.Dice.Dice == DiceType.D8 &&
                        damage.Bonus == entry[1] && result.Saves.Count == 1 && result.Saves[0].DifficultyClass == entry[2];
                    rows.Add(new JObject { ["strength"] = unit.Stats.Strength.ModifiedValue,
                        ["modifier"] = unit.Stats.Strength.Bonus, ["result"] = Sprint23TrampleResult(result) });
                }
                string body = ExpandedSummoningPteranodonViewPatch.DescribeView(unit.View);
                exact &= body.StartsWith("visual:attached;", StringComparison.Ordinal) &&
                    ExpandedSummoningPteranodonViewPatch.CaptureArmoredDinosaurOwnedResources(unit.View).Length >= 2;
                Sprint25Check("triceratops-shared-trample-and-body-control", exact,
                    new JObject { ["unit"] = unit.UniqueId, ["cases"] = rows, ["view"] = body },
                    "The affected older d8 trample retains live odd-positive and penalty Strength/DC behavior and its original body still attaches.");
            }
            finally
            {
                _rulesFixture = previous;
                fixture.Hostile.Stats.SaveReflex.BaseValue = reflex;
                DisposeExpandedSummoningUnits(fixture.Created, new[] { unit });
                ResetExpandedSummoningHostile(fixture);
            }
        }

        private void Sprint25IconConsumers(ExpandedSummoningCorrectionFixture fixture, SummonVariantSpec[] routes)
        {
            var rows = new JArray();
            bool exact = ExpandedSummoningProjectIcons.LoadedCount == SummonIconCatalog.All.Count &&
                ExpandedSummoningProjectIcons.FallbackCount == 0;
            foreach (SummonVariantSpec route in routes)
            {
                Sprite icon = ExpandedSummoningProjectIcons.Require(route.Creature.Key);
                BlueprintAbility root = ExpandedSummoningRoot(fixture.Blueprints, route);
                exact &= ReferenceEquals(root.Icon, icon) && icon.rect.width == 128 && icon.rect.height == 128;
                rows.Add(new JObject { ["route"] = route.StableKey, ["ability"] = root.AssetGuid,
                    ["spriteId"] = root.Icon == null ? 0 : root.Icon.GetInstanceID(),
                    ["expectedSpriteId"] = icon.GetInstanceID() });
                if (route.Family == SummonFamily.Monster && route.Creature.MonsterTemplated)
                    foreach (string suffix in new[] { ".Celestial", ".Fiendish" })
                    {
                        BlueprintAbility child = ResolveExpandedSummoningExecution(fixture.Blueprints, route, suffix);
                        exact &= ReferenceEquals(child.Icon, icon);
                        rows.Add(new JObject { ["route"] = route.StableKey + suffix, ["ability"] = child.AssetGuid,
                            ["spriteId"] = child.Icon == null ? 0 : child.Icon.GetInstanceID() });
                    }
            }
            string preview = "sprint25-native-sprites-normal-ui-32px.png";
            RenderTexture prior = RenderTexture.active;
            var target = new RenderTexture(64, 32, 0);
            Texture2D pixels = null;
            bool matrix = false;
            try
            {
                RenderTexture.active = target;
                GL.Clear(true, true, new Color(.10f, .08f, .05f, 1f));
                GL.PushMatrix(); matrix = true;
                GL.LoadPixelMatrix(0, 64, 32, 0);
                Graphics.DrawTexture(new Rect(0, 0, 32, 32), ExpandedSummoningProjectIcons.Require("brachiosaurus").texture);
                Graphics.DrawTexture(new Rect(32, 0, 32, 32), ExpandedSummoningProjectIcons.Require("elephant").texture);
                pixels = new Texture2D(64, 32, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, 64, 32), 0, 0); pixels.Apply(false, false);
                File.WriteAllBytes(Path.Combine(_request.EvidenceDirectory, preview), EncodeExpandedSummoningPng(pixels));
            }
            finally
            {
                if (matrix) GL.PopMatrix();
                RenderTexture.active = prior;
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
            Sprint25Check("icon-consumers", exact, new JObject { ["consumers"] = rows,
                ["loadedIconCount"] = ExpandedSummoningProjectIcons.LoadedCount,
                ["normalSizeNativeSpritePreview"] = preview,
                ["previewMeaning"] = "Actual loaded sprites rendered at 32 UI pixels; supporting readability evidence, not a claim of native menu navigation." },
                "All eleven real roots and existing template children use their exact required loaded 128-pixel sprite, with no fallback or changed source/export pixels.");
        }

        private void Sprint25Body(UnitEntityData owner, string key, string state)
        {
            Mesh cache; string[] bones; Texture2D paint; string status;
            bool loaded = PteranodonAssetRuntime.TryGetGiantBodyVisual(key,
                out cache, out bones, out paint, out status);
            var skins = owner.View.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var original = skins.Where(value => value.sharedMesh != null &&
                value.sharedMesh.name == "KMG_" + key + "_Original").ToArray();
            var owned = ExpandedSummoningPteranodonViewPatch.CaptureGiantBodyOwnedResources(owner.View);
            JObject selection = Sprint22SelectionSurface(owner);
            JObject pose = original.Length == 1 ? Sprint24OriginalBodySample(owner, original[0], key) : null;
            float dissolve = DissolveAmount(owner);
            bool exact = loaded && original.Length == 1 && original[0].enabled &&
                EntityFadedIn(owner) && dissolve >= 0f && dissolve <= .02f &&
                original[0].name == GiantBodyVisualPolicy.BodyRendererName &&
                original[0].sharedMesh != cache && original[0].bones.Length == bones.Length &&
                original[0].sharedMaterial != null &&
                ReferenceEquals(original[0].sharedMaterial.mainTexture, paint) &&
                owned.Any(value => ReferenceEquals(value, original[0].sharedMesh)) &&
                (bool)selection["selectionSurface"] && pose != null &&
                (bool)pose["finite"] && (bool)pose["poseFinite"];
            Sprint25Check("body-" + key + "-" + state, exact, new JObject {
                ["unit"] = owner.UniqueId, ["blueprint"] = owner.Blueprint.AssetGuid,
                ["state"] = state, ["assetStatus"] = status, ["selection"] = selection,
                ["dissolve"] = dissolve, ["fadedIn"] = EntityFadedIn(owner),
                ["pose"] = pose,
                ["partyCamera"] = WriteExpandedSummoningPartyCameraCapture(owner,
                    _request.EvidenceDirectory, "sprint25-" + key + "-" + state + "-party.png"),
                ["supportingFrame"] = original.Length == 1 ?
                    CaptureSprint17OriginalBodyFrame(owner, original[0], "sprint25-" + key + "-" + state) : null,
                ["privateResources"] = new JArray(owned.Select(value => value.GetInstanceID())),
                ["bodyCount"] = original.Length },
                "The original body actually attaches to the exact donor renderer with private mesh ownership, borrowed paint and native selection.");
        }

        private IEnumerable<int> Sprint25NativeAppearance(UnitEntityData unit, string key)
        {
            Vector3 spawnPosition = unit.Position;
            if (AstarPath.active == null) throw new InvalidOperationException("No native appearance placement graph.");
            var ground = AstarPath.active.GetNearest(spawnPosition);
            if (ground.node == null || !ground.node.Walkable)
                throw new InvalidOperationException("No walkable native appearance placement: " + key);
            // The save-free new-game anchor is above the settled floor until
            // ordinary terrain/movement controllers run. Use the real graph
            // for this request-owned idle fixture, not a model transform fix.
            PlaceExpandedSummoningUnit(unit, ground.clampedPosition);
            int frames = 0;
            bool ready = false;
            SkinnedMeshRenderer body = null;
            bool appearanceBuffAbsent = false, canAct = false, canMove = false;
            bool fadedIn = false;
            float dissolve = 1f;
            double before = Game.Instance.Player.GameTime.TotalSeconds;
            DateTime deadline = DateTime.UtcNow.AddSeconds(10);
            bool waitingBefore = _sprint25WaitingForUnityAppearance;
            try
            {
                for (; frames < 1800 && DateTime.UtcNow < deadline; frames++)
                {
                    body = unit.View == null ? null : unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .SingleOrDefault(value => value.name == GiantBodyVisualPolicy.BodyRendererName);
                    dissolve = DissolveAmount(unit);
                    fadedIn = EntityFadedIn(unit);
                    appearanceBuffAbsent = unit.Descriptor.Buffs.GetBuff(
                        Kingmaker.Blueprints.Root.BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null;
                    canAct = unit.Descriptor.State.CanAct;
                    canMove = unit.Descriptor.State.CanMove;
                    ready = body != null && body.enabled && appearanceBuffAbsent &&
                        canAct && canMove && fadedIn && dissolve >= 0f && dissolve <= .02f;
                    if (ready) break;
                    // Native dissolve reads Unity Time.time, not GameTime.
                    // Once gameplay prerequisites settle, wait on Unity frames
                    // without consuming the summon's duration via .25 s pulses.
                    _sprint25WaitingForUnityAppearance = appearanceBuffAbsent && body != null && EntityFadedIn(unit);
                    Game.Instance.IsPaused = false;
                    yield return 0;
                }
            }
            finally { _sprint25WaitingForUnityAppearance = waitingBefore; }
            Sprint25Check("native-appearance-ready-" + key, ready,
                new JObject { ["unit"] = unit.UniqueId, ["frames"] = frames,
                    ["spawnPosition"] = SurveyVector(spawnPosition),
                    ["nativeGroundPosition"] = SurveyVector(ground.clampedPosition),
                    ["gameSecondsDuringWait"] = Game.Instance.Player.GameTime.TotalSeconds - before,
                    ["bodyPresent"] = body != null, ["bodyEnabled"] = body != null && body.enabled,
                    ["appearanceBuffAbsent"] = appearanceBuffAbsent,
                    ["canAct"] = canAct, ["canMove"] = canMove,
                    ["fadedIn"] = fadedIn, ["dissolve"] = dissolve },
                "Native appearance prerequisites and finite intact material dissolve settle near the party before observation or isolated placement; no renderer, fader or material state is forced.");
            if (!ready) throw new InvalidOperationException("Native giant appearance did not settle: " + key);
        }
    }
}
