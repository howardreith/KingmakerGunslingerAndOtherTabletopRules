using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.UI._ConsoleUI.DialogMessageBox;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Spells.Teleportation;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private Func<bool> _kytonReleaseControlUi;
        private Action _kytonReleaseIntakeDialogAtTerminal;
        private Action _kytonReleaseIdleDialogObserver;
        private Action _kytonReleaseEmptyDialogHold;
        private static Func<object, bool> _kytonAllowEmptyDialogTick;
        private static bool KytonAllowEmptyDialogTick(object __instance) =>
            _kytonAllowEmptyDialogTick?.Invoke(__instance) ?? true;
        private readonly JArray _kytonIdleDialogObservations = new JArray();
        private string _kytonLastIdleDialogObservation;
        private Action _kytonQueueInputRelease;

        private bool TryReleaseKytonControlUi()
        {
            var release = _kytonReleaseControlUi;
            if (release == null) return true;
            if (!release()) return false;
            _kytonReleaseControlUi = null;
            return true;
        }

        private void ObserveKytonSharedIntakeOwnership(JObject row)
        {
            var signature = row.ToString(Newtonsoft.Json.Formatting.None);
            if (signature == _kytonLastIdleDialogObservation) return;
            if (_kytonIdleDialogObservations.Count >= 24) return;
            _kytonLastIdleDialogObservation = signature;
            row["frame"] = Time.frameCount;
            _kytonIdleDialogObservations.Add(row);
            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, "kyton-idle-dialog-admission.json"),
                _kytonIdleDialogObservations.ToString(Newtonsoft.Json.Formatting.Indented));
        }

        private void ArmKytonIdleDialogAtIntake(Game game)
        {
            if (!KytonProfileWorldExact() || game.CurrentMode != GameModeType.Default ||
                !KytonRecoveryInputAvailable(game) || !Cleanup2NoNarrativeOverlay(record: false))
                throw new InvalidOperationException("The idle-Dialog control needs an exact original Default world.");
            var stack = KytonModeStack(game).ToArray();
            game.StartMode(GameModeType.Dialog);
            var dialog = KytonModeStack(game).FirstOrDefault();
            var dialogInput = game.SelectedAbilityHandler;
            if (dialog != null && dialog.Type == GameModeType.Dialog && KytonModeStack(game).Skip(1).SequenceEqual(stack))
                _kytonReleaseIntakeDialogAtTerminal = () =>
                {
                    if (!KytonProfileWorldExact() || KytonModeStack(game).FirstOrDefault() != dialog ||
                        !KytonModeStack(game).Skip(1).SequenceEqual(stack) ||
                        !ReferenceEquals(game.SelectedAbilityHandler, dialogInput) || !KytonRecoveryInputAvailable(game) ||
                        !Cleanup2NoNarrativeOverlay(record: false)) return;
                    game.StopMode(GameModeType.Dialog);
                };
            else throw new InvalidOperationException("The actual native Dialog did not enter from its exact Default context.");
        }

        private void RecordKytonLiveBlueprintAfterTerminal(Game game, Func<bool> interference, Action release = null)
        {
            var originalPlayer = game.Player;
            var originalArea = game.State.LoadedAreaState;
            var originalActor = originalPlayer.MainCharacter.Value;
            var originalStack = KytonModeStack(game).ToArray();
            _kytonAfterTerminalFrame = () =>
            {
                try
                {
                    bool nativeActorLive = originalActor != null && originalActor.Blueprint != null &&
                        _summoningProfileActor != null && ReferenceEquals(originalActor.Blueprint, _summoningProfileActor);
                    bool sameWorld = ReferenceEquals(game.Player, originalPlayer) &&
                        ReferenceEquals(game.State.LoadedAreaState, originalArea) &&
                        ReferenceEquals(originalPlayer.MainCharacter.Value, originalActor) &&
                        KytonModeStack(game).SequenceEqual(originalStack);
                    var row = new JObject {
                        ["originalWorldAndStackPreserved"] = sameWorld, ["privateLiveBlueprintRetained"] = nativeActorLive,
                        ["interferencePreserved"] = interference(), ["terminalAttempts"] = _kytonTerminalAttempts,
                        ["resetContextBound"] = _kytonProfileResetContext != null, ["resetPending"] = _kytonResetPending,
                        ["guardReleased"] = _summoningProfileSaveGuard?.Removed,
                        ["sceneHookReleased"] = _summoningProfileScenes?.Removed,
                        ["nativeResetCount"] = KytonResetEntries(), ["frame"] = Time.frameCount };
                    RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, "kyton-terminal-live-blueprint.json"),
                        row.ToString(Newtonsoft.Json.Formatting.Indented));
                }
                finally { release?.Invoke(); }
            };
        }

        private void ArmKytonMatchedPauseRefusal(Game game)
        {
            if (game.IsPaused || !KytonRecoveryInputAvailable(game) || !Cleanup2NoNarrativeOverlay(record: false))
                throw new InvalidOperationException("A quiet exact outdoor world is required before installing the Pause control.");
            game.IsPaused = true;
            if (!game.IsPaused) throw new InvalidOperationException("The native Pause control did not enter.");
            var stack = KytonModeStack(game).ToArray();
            RecordKytonLiveBlueprintAfterTerminal(game, () => game.IsPaused && KytonRecoveryInputAvailable(game), () =>
            {
                if (KytonProfileWorldExact() && game.IsPaused && KytonModeStack(game).SequenceEqual(stack))
                    game.IsPaused = false;
            });
        }

        private void ArmKytonQueuedTargetInput(ExpandedSummoningCorrectionFixture fixture)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
            _kytonQueueInputRelease = () =>
            {
                if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
            };
        }

        private void RecordKytonDeferredTargetQueue(ExpandedSummoningCorrectionFixture fixture,
            IList<EntityCreationController.CreateEntry> queue, List<UnitEntityData> independentlyQueued)
        {
            var release = _kytonQueueInputRelease;
            _kytonQueueInputRelease = null;
            if (release == null) return;
            var target = fixture.Hostile;
            var report = fixture.CleanupReceipt;
            var actual = queue.Where(entry => independentlyQueued.Any(unit => ReferenceEquals(unit, entry.Entity)))
                .Select(entry => entry.Entity).ToArray();
            bool preserved = actual.SequenceEqual(independentlyQueued.Cast<Kingmaker.EntitySystem.EntityDataBase>());
            bool withdrawn = !queue.Any(entry => ReferenceEquals(entry.Entity, target)) && !target.IsInState &&
                !target.Destroyed && target.View != null && fixture.HostileBlueprint != null && fixture.OwnedHostileFaction != null;
            Sprint25Check("kyton-queued-target-deferred", preserved && withdrawn && report["captureHookReleased"]?.Value<bool>() == true,
                new JObject { ["unrelatedQueueOrderPreserved"] = preserved, ["targetWithdrawnNotRetired"] = withdrawn,
                    ["captureHookReleased"] = report["captureHookReleased"] },
                "Partial teardown preserves the independently queued entries and retains the withdrawn target's exact private dependencies.");
            _kytonAfterBlockedRecoveryPoll = () =>
            {
                bool held = ReferenceEquals(_kytonDeferredModeFixture, fixture) && !target.IsInState &&
                    !target.Destroyed && fixture.HostileBlueprint != null && fixture.OwnedHostileFaction != null;
                Sprint25Check("kyton-queued-target-pending-after-poll", held, new JObject { ["dependenciesHeld"] = held },
                    "The real recovery poll leaves the fixture and target dependencies pending in foreign input.");
                release();
            };
        }

        private static Action _kytonPhaseActivateReturned;
        private static void KytonPhaseActivateReturned() => _kytonPhaseActivateReturned?.Invoke();
        private static Action<Game> _kytonPhasePauseWrite;
        private static void KytonPhasePauseWrite(Game __instance) => _kytonPhasePauseWrite?.Invoke(__instance);
        private static Action<EntityCreationController> _kytonPhaseCreatorEntered;
        private static void KytonPhaseCreatorEntered(EntityCreationController __instance) => _kytonPhaseCreatorEntered?.Invoke(__instance);

        private bool ObserveKytonPhaseActivation(ExpandedSummoningCorrectionFixture fixture, Func<bool> step)
        {
            var game = fixture.IntakeGame;
            var handler = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            var activate = game.TurnBasedCombatController.GetType().GetMethod("Activate", Cleanup2Fields, null, Type.EmptyTypes, null);
            var creatorTick = typeof(EntityCreationController).GetMethod(nameof(EntityCreationController.Tick));
            var pauseSetter = typeof(Game).GetProperty(nameof(Game.IsPaused), Cleanup2Fields).GetSetMethod(true);
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var hook = HarmonyInstance.Create("KMG.KytonPhaseActivation." + _request.RunId);
            GameMode[] stack = null;
            bool capturedPause = false;
            int activations = 0, creatorEntries = 0, pauseWrites = 0;
            _kytonPhaseActivateReturned = () =>
            {
                activations++;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                capturedPause = game.IsPaused;
                stack = KytonModeStack(game).ToArray();
            };
            _kytonPhasePauseWrite = observed => { if (ReferenceEquals(observed, game) && activations > 0) pauseWrites++; };
            _kytonPhaseCreatorEntered = observed => { if (ReferenceEquals(observed, game.EntityCreator)) creatorEntries++; };
            try
            {
                hook.Patch(activate, null, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhaseActivateReturned), flags)), null);
                hook.Patch(creatorTick, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhaseCreatorEntered), flags)), null, null);
                hook.Patch(pauseSetter, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhasePauseWrite), flags)), null, null);
                return step();
            }
            finally
            {
                _kytonPhaseActivateReturned = null;
                _kytonPhaseCreatorEntered = null;
                _kytonPhasePauseWrite = null;
                try { hook.Unpatch(activate, HarmonyPatchType.Postfix, hook.Id); }
                finally
                {
                    try { hook.Unpatch(creatorTick, HarmonyPatchType.Prefix, hook.Id); }
                    finally { hook.Unpatch(pauseSetter, HarmonyPatchType.Prefix, hook.Id); }
                }
                bool held = stack != null && game.IsPaused == capturedPause && KytonModeStack(game).SequenceEqual(stack) &&
                    ReferenceEquals(game.SelectedAbilityHandler, foreign) && fixture.Hostile == null;
                Sprint25Check("kyton-phase-activation-setup-refused", held && activations == 1 && creatorEntries == 0 && pauseWrites == 0,
                    new JObject { ["actualActivationReturns"] = activations, ["creatorEntries"] = creatorEntries,
                        ["pauseSetterCallsAfterActivation"] = pauseWrites, ["foreignInputAndNativePausePreserved"] = held,
                        ["targetNeverAcquired"] = fixture.Hostile == null },
                    "The ordinary phase step makes no native creation or pause write after its activation changes custody.");
                if (stack != null)
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), handler);
                    };
            }
        }

        private static Action<object> _kytonSettingsSetterReturned;
        private static void KytonSettingsSetterReturned(object __instance) => _kytonSettingsSetterReturned?.Invoke(__instance);

        private void ArmKytonEarlySettingsTakeover(ExpandedSummoningCorrectionFixture fixture, Sprint22NativeClock clock)
        {
            var settings = SettingsRoot.Instance;
            var engagement = settings.PauseOnEngagement;
            var turnBased = settings.EnableTurnBasedMode;
            var setter = engagement.GetType().GetProperty("CurrentValue", Cleanup2Fields).GetSetMethod(true);
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            fixture.KytonObserveDeferredSettings = restore =>
            {
                var hook = HarmonyInstance.Create("KMG.KytonEarlySettings." + _request.RunId);
                var postfix = typeof(RuntimeTestRunner).GetMethod(nameof(KytonSettingsSetterReturned), BindingFlags.Static | BindingFlags.NonPublic);
                int returned = 0, laterSettings = 0;
                int writesAtStart = clock.KytonFinalClockWrites;
                _kytonSettingsSetterReturned = observed =>
                {
                    if (ReferenceEquals(observed, turnBased)) laterSettings++;
                    if (!ReferenceEquals(observed, engagement)) return;
                    returned++;
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                };
                try { hook.Patch(setter, null, new HarmonyMethod(postfix), null); restore(); }
                finally
                {
                    _kytonSettingsSetterReturned = null;
                    hook.Unpatch(setter, HarmonyPatchType.Postfix, hook.Id);
                }
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                        fixture.RestoreSprint32Settings != null && clock.KytonFinalClockWrites == writesAtStart;
                    Sprint25Check("kyton-earlier-settings-step-held", held && returned == 1 && laterSettings == 0,
                        new JObject { ["engagementSetterReturns"] = returned, ["laterSettingsSetterReturns"] = laterSettings,
                            ["remainingSettingsPending"] = held, ["clockWrites"] = clock.KytonFinalClockWrites - writesAtStart },
                        "The actual earlier settings callback leaves later settings and clock work pending.");
                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            };
        }


        private void ArmKytonControlIntakeTakeover(ExpandedSummoningCorrectionFixture fixture,
            Sprint22NativeClock clock)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            var turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            var setter = turnBased.GetType().GetProperty("CurrentValue", Cleanup2Fields).GetSetMethod(true);
            var activate = game.TurnBasedCombatController.GetType().GetMethod("Activate", Cleanup2Fields,
                null, Type.EmptyTypes, null);
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            fixture.KytonObserveControlIntake = restore =>
            {
                int setterReturns = 0, activations = 0, writesBefore = clock.KytonFinalClockWrites;
                var hook = HarmonyInstance.Create("KMG.KytonControlIntakeRecovery." + _request.RunId);
                _kytonSettingsSetterReturned = observed =>
                {
                    if (!ReferenceEquals(observed, turnBased)) return;
                    setterReturns++;
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                };
                _kytonPhaseActivateReturned = () => activations++;
                try
                {
                    hook.Patch(setter, null, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonSettingsSetterReturned), flags)), null);
                    hook.Patch(activate, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhaseActivateReturned), flags)), null, null);
                    restore();
                }
                finally
                {
                    _kytonSettingsSetterReturned = null;
                    _kytonPhaseActivateReturned = null;
                    try { hook.Unpatch(setter, HarmonyPatchType.Postfix, hook.Id); }
                    finally { hook.Unpatch(activate, HarmonyPatchType.Prefix, hook.Id); }
                }
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool held = ReferenceEquals(foreign, game.SelectedAbilityHandler) &&
                        fixture.RestoreKytonControlIntake != null && fixture.KytonObservedDistinctControlSettings;
                    int writes = clock.KytonFinalClockWrites - writesBefore;
                    Sprint25Check("kyton-matched-intake-resume-required", held && setterReturns == 1 && activations == 0 && writes == 0,
                        new JObject { ["setterReturns"] = setterReturns, ["laterActivations"] = activations,
                            ["clockWrites"] = writes, ["pendingIntakeRetained"] = held },
                        "The matched control's pre-control restoration stops after the native settings callback until original input returns.");
                    if (held) SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            };
        }

        private void ObserveKytonIdleDialogNativeExit(Game game)
        {
            var method = typeof(Game).GetMethod(nameof(Game.StopMode));
            var callback = typeof(RuntimeTestRunner).GetMethod(nameof(KytonModeCallback), BindingFlags.Static | BindingFlags.NonPublic);
            var hook = HarmonyInstance.Create("KMG.KytonObserveIdleStop." + _request.RunId);
            var exits = new JArray();
            _kytonModeCallback = (seen, mode) =>
            {
                if (!ReferenceEquals(game, seen) || mode != GameModeType.Dialog || exits.Count >= 8) return;
                var callers = new System.Diagnostics.StackTrace().GetFrames().Select(frame => {
                    var member = frame.GetMethod();
                    return member.DeclaringType?.FullName + "." + member.Name;
                });
                exits.Add(new JObject { ["frame"] = Time.frameCount, ["nativeDialogPresent"] = game.DialogController.Dialog != null,
                    ["callers"] = new JArray(callers) });
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, "kyton-idle-dialog-exit.json"),
                    exits.ToString(Newtonsoft.Json.Formatting.Indented));
            };
            _kytonReleaseIdleDialogObserver = () =>
            {
                _kytonModeCallback = null;
                hook.Unpatch(method, HarmonyPatchType.Prefix, hook.Id);
                _kytonReleaseIdleDialogObserver = null;
            };
            hook.Patch(method, new HarmonyMethod(callback), null, null);
        }

        private static Action<Game, GameModeType> _kytonModeCallback;
        private static void KytonModeCallback(Game __instance, GameModeType __0) => _kytonModeCallback?.Invoke(__instance, __0);

        private void HoldKytonEmptyDialogForLeaseControl(Game game)
        {
            ArmKytonIdleDialogAtIntake(game);
            var dialog = game.DialogController;
            var stack = KytonModeStack(game).ToArray();
            var method = dialog.GetType().GetMethod("Tick", Cleanup2Fields, null, Type.EmptyTypes, null);
            var prefix = typeof(RuntimeTestRunner).GetMethod(nameof(KytonAllowEmptyDialogTick),
                BindingFlags.Static | BindingFlags.NonPublic);
            var hook = HarmonyInstance.Create("KMG.KytonEmptyDialogLeaseControl." + _request.RunId);
            // Keep the native test stimulus from expiring across the controlled frames.
            // No lease predicate, handler, or Default mode operation is replaced.
            _kytonAllowEmptyDialogTick = observed => !ReferenceEquals(observed, dialog) ||
                !KytonProfileWorldExact() || game.CurrentMode != GameModeType.Dialog ||
                dialog.Dialog != null || !KytonModeStack(game).SequenceEqual(stack);
            _kytonReleaseEmptyDialogHold = () =>
            {
                _kytonAllowEmptyDialogTick = null;
                hook.Unpatch(method, HarmonyPatchType.Prefix, hook.Id);
                _kytonReleaseEmptyDialogHold = null;
            };
            hook.Patch(method, new HarmonyMethod(prefix), null, null);
        }

        private void ObserveKytonTerminalDialogInput(Game game)
        {
            var originalStack = KytonModeStack(game).ToArray();
            var foreign = new ClickWithSelectedAbilityHandler();
            var release = _kytonReleaseEmptyDialogHold;
            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
            _kytonReleaseEmptyDialogHold = () =>
            {
                try
                {
                    RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, "kyton-terminal-dialog-input.json"),
                        new JObject { ["handlerPreserved"] = ReferenceEquals(game.SelectedAbilityHandler, foreign),
                            ["stackPreserved"] = KytonModeStack(game).SequenceEqual(originalStack),
                            ["nativeResets"] = KytonResetEntries() }.ToString());
                }
                finally { release?.Invoke(); }
            };
        }

        private IEnumerable<int> ReviewKytonNativeLeaseBoundary(ExpandedSummoningCorrectionFixture fixture, string phase)
        {
            var game = fixture.IntakeGame;
            if (game.CurrentMode != GameModeType.Dialog || !CanUseKytonFixtureWorld(fixture))
                throw new InvalidOperationException("The ordinary shared fixture did not bind its exact native Dialog.");
            var dialogStack = KytonModeStack(game).ToArray();
            if (KytonCleanupControl == "overhaul-lease-push-input" || KytonCleanupControl == "overhaul-lease-push-hand-equipment")
            {
                ObserveKytonLeasePush(fixture, phase);
                yield break;
            }
            if (KytonCleanupControl == "overhaul-lease-modal-intake")
            {
                var modal = TeleportationConfirmationSurface.Available();
                var stack = KytonModeStack(game).ToArray();
                Action<DialogMessageBoxBase.BoxButton> owner = _ => { };
                EventBus.RaiseEvent<IDialogMessageBoxUIHandler>(listener => listener.HandleOpen(
                    "Guarded lease intake modal", DialogMessageBoxBase.BoxType.Dialog, owner, "OK", "Cancel", null, null));
                if (modal == null || !modal.Shown || !modal.Owns(owner))
                    throw new InvalidOperationException("The native lease-intake modal did not open on the exact surface.");
                bool readyToRelease = false;
                _kytonReleaseControlUi = () =>
                {
                    if (!readyToRelease) return false;
                    if (modal.Shown && modal.Owns(owner)) modal.Close();
                    return !modal.Shown || !modal.Owns(owner);
                };
                int nativePushes = 0;
                var start = typeof(Game).GetMethod(nameof(Game.StartMode));
                var observe = typeof(RuntimeTestRunner).GetMethod(nameof(KytonModeCallback), BindingFlags.Static | BindingFlags.NonPublic);
                var hook = HarmonyInstance.Create("KMG.KytonLeaseIntake." + _request.RunId);
                _kytonModeCallback = (seen, mode) => { if (ReferenceEquals(seen, game) && mode == GameModeType.Default) nativePushes++; };
                try
                {
                    hook.Patch(start, new HarmonyMethod(observe), null, null);
                    using (var lease = Cleanup2EnterNativeDefault(fixture, phase)) { }
                }
                finally
                {
                    _kytonModeCallback = null;
                    hook.Unpatch(start, HarmonyPatchType.Prefix, hook.Id);
                    try
                    {
                        bool held = modal.Shown && modal.Owns(owner) && KytonModeStack(game).SequenceEqual(dialogStack);
                        Sprint25Check("kyton-lease-modal-before-push", held && nativePushes == 0,
                            new JObject { ["nativePushes"] = nativePushes, ["modalAndStackPreserved"] = held },
                            "The real lease entry refuses an occupied native modal before calling StartMode.");
                    }
                    finally
                    {
                        readyToRelease = true;
                        TryReleaseKytonControlUi();
                    }
                }
                yield break;
            }
            using (var lease = Cleanup2EnterNativeDefault(fixture, phase))
            {
                fixture.KytonIteratorAtCleanupControl = true;
                yield return 0;
                throw new InvalidOperationException("The selected native lease should have been disposed at the modal boundary.");
            }
        }

        private Action _kytonReleaseLeasePushObservers;

        private void ObserveKytonLeasePush(ExpandedSummoningCorrectionFixture fixture, string phase)
        {
            var game = fixture.IntakeGame;
            string propertyName = KytonCleanupControl == "overhaul-lease-push-hand-equipment"
                ? nameof(Game.HandsEquipmentController) : nameof(Game.SelectedAbilityHandler);
            var property = typeof(Game).GetProperty(propertyName, Cleanup2Fields);
            object foreign = propertyName == nameof(Game.HandsEquipmentController)
                ? (object)new Kingmaker.Controllers.Units.UnitHandEquipmentController()
                : new ClickWithSelectedAbilityHandler();
            object native = null;
            var clock = _sprint25Clock;
            JObject gateAtSubstitution = null;
            int pushes = 0, pops = 0, pauseWrites = 0;
            var start = typeof(Game).GetMethod(nameof(Game.StartMode));
            var stop = typeof(Game).GetMethod(nameof(Game.StopMode));
            var pause = typeof(Game).GetProperty(nameof(Game.IsPaused), Cleanup2Fields).GetSetMethod(true);
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var hook = HarmonyInstance.Create("KMG.KytonLeasePushInput." + _request.RunId);
            _kytonObserveLeasePush = (observed, type) =>
            {
                if (!ReferenceEquals(game, observed) || type != GameModeType.Default) return;
                pushes++;
                native = property.GetValue(game, null);
                gateAtSubstitution = clock?.NativeDefaultGateSnapshot();
                SetExactProperty(game, propertyName, foreign);
            };
            bool ForeignHeld() => pushes > 0 && ReferenceEquals(property.GetValue(game, null), foreign);
            _kytonModeCallback = (observed, type) =>
            { if (ReferenceEquals(game, observed) && type == GameModeType.Default && ForeignHeld()) pops++; };
            _kytonPhasePauseWrite = observed => { if (ReferenceEquals(game, observed) && ForeignHeld()) pauseWrites++; };
            _kytonReleaseLeasePushObservers = () =>
            {
                _kytonModeCallback = null;
                _kytonPhasePauseWrite = null;
                _kytonObserveLeasePush = null;
                try { hook.Unpatch(start, HarmonyPatchType.Postfix, hook.Id); }
                finally
                {
                    try { hook.Unpatch(stop, HarmonyPatchType.Prefix, hook.Id); }
                    finally { hook.Unpatch(pause, HarmonyPatchType.Prefix, hook.Id); }
                }
                _kytonReleaseLeasePushObservers = null;
            };
            try
            {
                hook.Patch(start, null, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonOnLeasePush), flags)), null);
                hook.Patch(stop, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonModeCallback), flags)), null, null);
                hook.Patch(pause, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhasePauseWrite), flags)), null, null);
                using (var lease = Cleanup2EnterNativeDefault(fixture, phase)) { }
            }
            finally
            {
                if (!ForeignHeld()) _kytonReleaseLeasePushObservers();
                else
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        try
                        {
                            var lease = _kytonNativeDefaultRecovery;
                            bool held = ForeignHeld() && lease != null && lease.OwnsNativePush &&
                                !lease.OwnedModeWithdrawn && !Cleanup2NativeDefaultPending;
                            var gateAfter = clock?.NativeDefaultGateSnapshot();
                            var tickFields = new[] { "nativeDefaultActions", "nativeDefaultCooldowns", "nativeDefaultExecutions" };
                            bool measured = gateAtSubstitution != null && gateAfter != null;
                            int? admittedTicks = measured ? tickFields.Sum(key =>
                                gateAfter[key].Value<int>() - gateAtSubstitution[key].Value<int>()) : (int?)null;
                            bool Observed(MethodBase method) => hook.GetPatchInfo(method)?.Prefixes.Any(patch => patch.owner == hook.Id) == true;
                            bool fullIntervalObserved = Observed(stop) && Observed(pause);
                            Sprint25Check("kyton-native-push-foreign-handler-refused",
                                held && native != null && pushes == 1 && pops == 0 && pauseWrites == 0 &&
                                    admittedTicks == 0 && fullIntervalObserved,
                                new JObject { ["property"] = propertyName, ["pushes"] = pushes, ["popsHeld"] = pops,
                                    ["pauseWritesHeld"] = pauseWrites, ["requestNativeTicksHeld"] = admittedTicks,
                                    ["fullIntervalObserved"] = fullIntervalObserved,
                                    ["handlerPreservedAndLocalLeaseReleased"] = held },
                                "The factory-owned mode stays pending through the deciding poll while the exact public controller is foreign.");
                        }
                        finally
                        {
                            try
                            {
                                if (ForeignHeld() && native != null) SetExactProperty(game, propertyName, native);
                            }
                            finally { _kytonReleaseLeasePushObservers?.Invoke(); }
                        }
                    };
            }
        }

        private static Action<Game, GameModeType> _kytonObserveLeasePush;
        private static void KytonOnLeasePush(Game __instance, GameModeType __0) =>
            _kytonObserveLeasePush?.Invoke(__instance, __0);

        private void ArmKytonPopReturnInput(ExpandedSummoningCorrectionFixture fixture, Cleanup2NativeDefaultScope mode)
        {
            var game = fixture.IntakeGame;
            var foreign = new ClickWithSelectedAbilityHandler();
            Action restoreInput = null;
            fixture.KytonObserveModeRecovery = recover =>
            {
                var method = typeof(Game).GetMethod(nameof(Game.StopMode));
                var observer = typeof(RuntimeTestRunner).GetMethod(nameof(KytonModeCallback), BindingFlags.Static | BindingFlags.NonPublic);
                var hook = HarmonyInstance.Create("KMG.KytonNativePop." + _request.RunId);
                int returns = 0;
                _kytonModeCallback = (seen, type) =>
                {
                    if (!ReferenceEquals(seen, game) || type != GameModeType.Default || ++returns != 1) return;
                    var intake = game.SelectedAbilityHandler;
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                    restoreInput = () =>
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), intake);
                    };
                };
                try { hook.Patch(method, null, new HarmonyMethod(observer), null); recover(); }
                finally
                {
                    _kytonModeCallback = null;
                    hook.Unpatch(method, HarmonyPatchType.Postfix, hook.Id);
                }
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign) && mode.OwnedModeWithdrawn &&
                        ReferenceEquals(_kytonNativeDefaultRecovery, mode) && game.CurrentMode == GameModeType.Dialog;
                    Sprint25Check("kyton-native-pop-input-held", held && returns == 1 && mode.NativeStopRequests == 1,
                        new JObject { ["nativePopReturns"] = returns, ["nativeStopRequests"] = mode.NativeStopRequests,
                            ["withdrawnWhileInputPending"] = held },
                        "The real native pop occurs once. The changed input remains and the lease stays pending until its exact controllers return.");
                    restoreInput?.Invoke();
                };
            };
        }

        private static Action<object> _kytonCastCommandTick;
        private static Action<object> _kytonCastCommandReturned;
        private static Action<AbilityExecutionProcess, bool> _kytonCastProcessTick;
        private static void KytonCastCommandTick(object __instance) => _kytonCastCommandTick?.Invoke(__instance);
        private static void KytonCastCommandReturned(object __instance) => _kytonCastCommandReturned?.Invoke(__instance);
        private static void KytonCastProcessEntered(AbilityExecutionProcess __instance) => _kytonCastProcessTick?.Invoke(__instance, false);
        private static void KytonCastProcessReturned(AbilityExecutionProcess __instance) => _kytonCastProcessTick?.Invoke(__instance, true);

        private UnitEntityData ObserveKytonCastAcquisition(ExpandedSummoningCorrectionFixture fixture,
            Func<UnitEntityData> cast)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreignInput = new ClickWithSelectedAbilityHandler();
            var creator = game.EntityCreator;
            var queue = creator.CreationQueue as IList<EntityCreationController.CreateEntry>;
            if (queue == null) throw new InvalidOperationException("The native summon queue is missing.");
            var nativeCreatorTick = typeof(EntityCreationController).GetMethod(nameof(EntityCreationController.Tick));
            var nativeCommandTick = typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand).GetMethod("Tick", Cleanup2Fields,
                null, Type.EmptyTypes, null);
            var nativeProcessTick = typeof(AbilityExecutionProcess).GetMethod("Tick", Cleanup2Fields,
                null, Type.EmptyTypes, null);
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var hook = HarmonyInstance.Create("KMG.KytonCapturedSummon." + _request.RunId);
            UnitEntityData owned = null, independent = null;
            UnitUseAbility command = null;
            GameObject ownedView = null;
            int? ownedViewId = null, independentViewId = null, processIdentity = null;
            bool ownedViewLiveAtWithdrawal = false;
            object processContext = null;
            int ticksAfterSubstitution = 0, creatorEntriesAfterSubstitution = 0, lastAdmittedProcessReturn = 0;
            int processesAfterSubstitution = 0;
            fixture.KytonObserveCastCommand = acquired => command = acquired;
            bool substituted = false, foreignQueuePreserved = false, ownedQueued = false, foreignQueued = false;
            bool ownedWithdrawn = false, otherEntriesPreserved = false, foreignViewAtWithdrawal = false;
            int beforeCount = 0, afterCount = 0;
            _kytonCastCommandTick = observed => { if (substituted && ReferenceEquals(observed, command)) ticksAfterSubstitution++; };
            int exactCommandsReturned = 0;
            _kytonCastCommandReturned = observed => { if (ReferenceEquals(observed, command)) exactCommandsReturned++; };
            _kytonCastProcessTick = (process, returned) =>
            {
                if (!ReferenceEquals(process, command?.ExecutionProcess) &&
                    (processContext == null || !ReferenceEquals(process.Context, processContext))) return;
                processIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(process);
                if (returned) lastAdmittedProcessReturn++;
                else if (substituted) processesAfterSubstitution++;
            };
            _kytonPhaseCreatorEntered = observed =>
            { if (ReferenceEquals(observed, creator) && substituted) creatorEntriesAfterSubstitution++; };
            fixture.KytonObserveCapturedSummon = rule =>
            {
                if (owned != null) return;
                owned = rule.SummonedUnit;
                processContext = rule.Context?.SourceAbilityContext;
                var competing = new Kingmaker.RuleSystem.Rules.RuleSummonUnit(fixture.IntakeAnchor, owned.Blueprint,
                    fixture.IntakeAnchor.Position + Vector3.forward * 3, 10.Rounds(), 1)
                    { Context = rule.Context, Reason = rule.Context };
                Kingmaker.RuleSystem.Rulebook.Trigger(competing);
                independent = competing.SummonedUnit;
                if (independent == null || ReferenceEquals(independent, owned) || fixture.Created.Contains(independent))
                    throw new InvalidOperationException("The foreign native summon was not distinguishable from the fixture acquisition.");
                var foreignView = independent.View;
                independentViewId = foreignView == null ? (int?)null : foreignView.gameObject.GetInstanceID();
                fixture.KytonObserveIndependentQueueWithdrawal = (before, expectedOthers, after) =>
                {
                    beforeCount = before.Length;
                    afterCount = after.Length;
                    var view = owned.View;
                    ownedView = view == null ? null : view.gameObject;
                    ownedViewLiveAtWithdrawal = ownedView != null && ReferenceEquals(view.Data, owned);
                    if (ownedViewLiveAtWithdrawal) ownedViewId = ownedView.GetInstanceID();
                    ownedQueued = before.Any(entry => ReferenceEquals(entry.Entity, owned) && ReferenceEquals(entry.State, fixture.Scene));
                    foreignQueued = before.Any(entry => ReferenceEquals(entry.Entity, independent));
                    ownedWithdrawn = !after.Any(entry => ReferenceEquals(entry.Entity, owned));
                    otherEntriesPreserved = expectedOthers.SequenceEqual(after);
                    foreignViewAtWithdrawal = ReferenceEquals(independent.View, foreignView);
                    foreignQueuePreserved = ownedQueued && foreignQueued && ownedWithdrawn && otherEntriesPreserved &&
                        after.Any(entry => ReferenceEquals(entry.Entity, independent)) && foreignViewAtWithdrawal;
                };
                bool observationReported = false;
                fixture.KytonRetireIndependentSummon = () =>
                {
                    var receipt = fixture.CleanupReceipt;
                    bool preserved = foreignQueuePreserved && ReferenceEquals(independent.View, foreignView) &&
                        !independent.Destroyed && !fixture.Created.Contains(independent);
                    bool exactViewDestroyed = ownedViewLiveAtWithdrawal && ownedView == null &&
                        fixture.KytonQueuedSummonViews.TryGetValue(owned, out var trackedView) &&
                        ReferenceEquals(trackedView, ownedView);
                    bool retired = exactViewDestroyed && receipt["withdrawnSummonActorsAndViewsRetired"]?.Value<bool>() == true &&
                        receipt["withdrawnSummonRefs"].Values<string>().Contains(owned.UniqueId);
                    if (!observationReported || (preserved && retired))
                    {
                        observationReported = true;
                        Sprint25Check("kyton-captured-summon-retirement", preserved && retired, new JObject {
                            ["owned"] = owned.UniqueId, ["independent"] = independent.UniqueId,
                            ["independentViewPresent"] = foreignView != null, ["foreignQueueViewAndOrderPreserved"] = preserved,
                            ["ownedViewIdentity"] = ownedViewId, ["independentViewIdentity"] = independentViewId,
                            ["ownedViewLiveAtWithdrawal"] = ownedViewLiveAtWithdrawal,
                            ["exactOwnedViewDestroyed"] = exactViewDestroyed, ["ownedActorAndViewRetired"] = retired },
                            "The exact native cast owns its summon. The same-blueprint independent rule keeps its own queue position and view.");
                    }
                    if (!preserved || !retired) return false;
                    int removed = ExpandedSummoningNativeProfilePolicy.RemoveOwnedCreation(queue, independent,
                        fixture.Scene, entry => entry.Entity, entry => entry.State);
                    if (removed == 1) return RetireUnregisteredKytonActor(independent);
                    if (!independent.IsInState) return false;
                    independent.Destroy();
                    return TryTickKytonFixtureDestroyer(fixture) && independent.Destroyed;
                };
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreignInput);
                substituted = true;
            };
            try
            {
                hook.Patch(nativeCreatorTick, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPhaseCreatorEntered), flags)), null, null);
                hook.Patch(nativeCommandTick,
                    new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonCastCommandTick), flags)),
                    new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonCastCommandReturned), flags)), null);
                hook.Patch(nativeProcessTick,
                    new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonCastProcessEntered), flags)),
                    new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonCastProcessReturned), flags)), null);
                return cast();
            }
            finally
            {
                fixture.KytonObserveCapturedSummon = null;
                fixture.KytonObserveCastCommand = null;
                if (processIdentity == null && command?.ExecutionProcess != null &&
                    ReferenceEquals(command.ExecutionProcess.Context, processContext))
                    processIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command.ExecutionProcess);
                _kytonPhaseCreatorEntered = null;
                _kytonCastCommandTick = null;
                _kytonCastCommandReturned = null;
                _kytonCastProcessTick = null;
                try { hook.Unpatch(nativeCreatorTick, HarmonyPatchType.Prefix, hook.Id); }
                finally
                {
                    try { hook.Unpatch(nativeCommandTick, HarmonyPatchType.All, hook.Id); }
                    finally { hook.Unpatch(nativeProcessTick, HarmonyPatchType.All, hook.Id); }
                }
                if (substituted)
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        try
                        {
                            bool held = foreignQueuePreserved && ReferenceEquals(game.SelectedAbilityHandler, foreignInput) &&
                                fixture.Created.Contains(owned) && !fixture.Created.Contains(independent) &&
                                !owned.IsInState && !queue.Any(entry => ReferenceEquals(entry.Entity, owned));
                            Sprint25Check("kyton-cast-refused-before-registration",
                                held && processIdentity != null && (lastAdmittedProcessReturn > 0 || exactCommandsReturned > 0) &&
                                    ticksAfterSubstitution == 0 &&
                                    processesAfterSubstitution == 0 && creatorEntriesAfterSubstitution == 0,
                                new JObject { ["ownedQueueWithdrawnAndForeignRetained"] = held,
                                    ["exactExecutionProcess"] = processIdentity, ["matchingProcessReturns"] = lastAdmittedProcessReturn,
                                    ["matchingCommandReturns"] = exactCommandsReturned,
                                    ["executionEntriesAfterTakeover"] = processesAfterSubstitution,
                                    ["ownedQueuedBeforeWithdrawal"] = ownedQueued, ["foreignQueuedBeforeWithdrawal"] = foreignQueued,
                                    ["ownedWithdrawn"] = ownedWithdrawn, ["unrelatedQueueOrderPreserved"] = otherEntriesPreserved,
                                    ["foreignViewUnchangedAtWithdrawal"] = foreignViewAtWithdrawal,
                                    ["queueEntriesBefore"] = beforeCount, ["queueEntriesAfter"] = afterCount,
                                    ["commandTicksAfterTakeover"] = ticksAfterSubstitution,
                                    ["creatorEntriesAfterTakeover"] = creatorEntriesAfterSubstitution },
                                "No later request-driven command, exact ability execution, or creator tick advances the cast after native summon input changes.");
                        }
                        finally
                        {
                            if (ReferenceEquals(game.SelectedAbilityHandler, foreignInput))
                                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                        }
                    };
            }
        }

        private Action _kytonReleaseSetupObserver;
        private static Action<UnitEntityData> _kytonSetupActorReturned;
        private static Action<object> _kytonSetupSettingEntered;

        private static void KytonSetupActorReturned(UnitEntityData __instance) => _kytonSetupActorReturned?.Invoke(__instance);
        private static void KytonSetupSettingEntered(object __instance) => _kytonSetupSettingEntered?.Invoke(__instance);

        private UnitEntityData ObserveKytonPlacement(ExpandedSummoningCorrectionFixture fixture, Func<UnitEntityData> cast)
        {
            var area = fixture.IntakeGame.CurrentScene.Area;
            var originalGrid = fixture.KytonPlacementGrid;
            if (originalGrid == null || !ReferenceEquals(area.InteractiveObjectGrid, originalGrid))
                throw new InvalidOperationException("The placement control requires the exact live intake grid.");
            var replacementGrid = new SparseGrid<Kingmaker.EntitySystem.EntityDataBase>(1);
            var gridEntries = replacementGrid.GetType().GetField("m_Entries", Cleanup2Fields);
            var entries = gridEntries?.GetValue(replacementGrid) as System.Collections.IDictionary;
            if (entries == null || entries.Count != 0)
                throw new InvalidOperationException("The replacement grid cannot be measured.");
            var translocate = typeof(UnitEntityData).GetMethod(nameof(UnitEntityData.Translocate),
                new[] { typeof(Vector3), typeof(float?) });
            if (translocate == null) throw new MissingMethodException(nameof(UnitEntityData.Translocate));
            var observer = typeof(RuntimeTestRunner).GetMethod(nameof(KytonSetupActorReturned),
                BindingFlags.Static | BindingFlags.NonPublic);
            var hook = HarmonyInstance.Create("KMG.KytonPlacement." + _request.RunId);
            UnitEntityData acquired = null;
            string refusal = null;
            int expectedCount = -1;

            _kytonSetupActorReturned = actor =>
            {
                if (acquired != null || !fixture.Created.Any(unit => ReferenceEquals(unit, actor)) ||
                    !ReferenceEquals(area.InteractiveObjectGrid, originalGrid)) return;
                acquired = actor;
                expectedCount = entries.Count;
                area.InteractiveObjectGrid = replacementGrid;
            };
            try
            {
                hook.Patch(translocate, null, new HarmonyMethod(observer), null);
                return cast();
            }
            catch (KytonProfileWorldRefused error)
            {
                refusal = error.Message;
                throw;
            }
            finally
            {
                bool replacementHeld = ReferenceEquals(area.InteractiveObjectGrid, replacementGrid);
                try
                {
                    if (replacementHeld) area.InteractiveObjectGrid = originalGrid;
                }
                finally
                {
                    _kytonSetupActorReturned = null;
                    hook.Unpatch(translocate, HarmonyPatchType.Postfix, hook.Id);
                }
                Sprint25Check("kyton-placement-grid-custody",
                    acquired != null && refusal != null && replacementHeld && entries.Count == expectedCount &&
                    !entries.Contains(acquired) && fixture.Created.Any(unit => ReferenceEquals(unit, acquired)),
                    new JObject { ["exactAcquiredActor"] = acquired?.UniqueId, ["replacementStillInstalledAtRefusal"] = replacementHeld,
                        ["replacementEntriesBefore"] = expectedCount, ["replacementEntriesAfter"] = entries.Count,
                        ["actorRetainedForTeardown"] = acquired != null && fixture.Created.Any(unit => ReferenceEquals(unit, acquired)),
                        ["refusal"] = refusal },
                    "A replacement grid installed by the actual Translocate return received no actor entry.");
            }
        }

        private void ObserveKytonControlSettingSetup(ExpandedSummoningCorrectionFixture fixture,
            UnitEntityData anchor, Action setup)
        {
            var game = fixture.IntakeGame;
            var originalInput = game.SelectedAbilityHandler;
            var replacementInput = new ClickWithSelectedAbilityHandler();
            var setting = SettingsRoot.Instance.EnableTurnBasedMode;
            var brain = typeof(UnitEntityData).GetProperty(nameof(UnitEntityData.IsBrainActive), Cleanup2Fields)?.GetSetMethod(true);
            var setter = setting.GetType().GetProperty("CurrentValue", Cleanup2Fields)?.GetSetMethod(true);
            if (brain == null || setter == null) throw new MissingMethodException("Exact Kyton setup observation boundary");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var hook = HarmonyInstance.Create("KMG.KytonControlSettingSetup." + _request.RunId);
            int settingWrites = 0;
            bool held = false;
            bool intakeValue = setting.CurrentValue;
            _kytonReleaseSetupObserver = () =>
            {
                try
                {
                    if (ReferenceEquals(game.SelectedAbilityHandler, replacementInput))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), originalInput);
                }
                finally
                {
                    _kytonSetupSettingEntered = null;
                    hook.Unpatch(setter, HarmonyPatchType.Prefix, hook.Id);
                    _kytonReleaseSetupObserver = null;
                }
            };
            _kytonSetupSettingEntered = observed =>
            {
                if (held && ReferenceEquals(observed, setting)) settingWrites++;
            };
            _kytonSetupActorReturned = actor =>
            {
                if (held || !ReferenceEquals(actor, anchor)) return;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), replacementInput);
                held = true;
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    try
                    {
                        bool stillHeld = ReferenceEquals(game.SelectedAbilityHandler, replacementInput);
                        Sprint25Check("kyton-control-setting-custody",
                            stillHeld && settingWrites == 0 && setting.CurrentValue == intakeValue &&
                            fixture.RestoreKytonControlIntake != null && anchor.IsBrainActive,
                            new JObject { ["heldThroughRecoveryPoll"] = stillHeld, ["foreignSettingWrites"] = settingWrites,
                                ["intakeSettingPreserved"] = setting.CurrentValue == intakeValue, ["acquiredBrainState"] = anchor.IsBrainActive,
                                ["originalIntakeRecoveryRetained"] = fixture.RestoreKytonControlIntake != null },
                            "The actual anchor brain setter changed custody before the next setup setting was written.");
                    }
                    finally { _kytonReleaseSetupObserver?.Invoke(); }
                };
            };
            try
            {
                hook.Patch(setter, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonSetupSettingEntered), flags)), null, null);
                hook.Patch(brain, null, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonSetupActorReturned), flags)), null);
                setup();
            }
            finally
            {
                _kytonSetupActorReturned = null;
                try { hook.Unpatch(brain, HarmonyPatchType.Postfix, hook.Id); }
                finally { if (!held) _kytonReleaseSetupObserver?.Invoke(); }
            }
        }

        private static Action<object> _kytonCombatCommandReturned;
        private static Action<Player> _kytonPlayerCombatUpdated;
        private static void KytonCombatCommandReturned(object __instance) => _kytonCombatCommandReturned?.Invoke(__instance);
        private static void KytonPlayerCombatUpdated(Player __instance) => _kytonPlayerCombatUpdated?.Invoke(__instance);

        private void ObserveKytonCombatDisposal(ExpandedSummoningCorrectionFixture fixture)
        {
            var pair = fixture.Created.Where(unit => unit != null && unit.IsInState && !unit.Destroyed).Take(2).ToArray();
            if (pair.Length != 2) throw new InvalidOperationException("Both native infernal actors must be live.");
            var first = pair[0];
            var second = pair[1];
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            first.JoinCombat();
            second.JoinCombat();
            var move = new UnitMoveTo(second.Position + Vector3.forward * 2, .5f);
            move.Init(second);
            second.Commands.Run(move);
            if (!second.IsInCombat || !second.Commands.Contains(move))
                throw new InvalidOperationException("The sibling requires a real distinguishable command and native combat state.");
            var commandMethod = typeof(UnitCommands).GetMethods(Cleanup2Fields)
                .Single(method => method.Name == nameof(UnitCommands.InterruptAll) &&
                    method.GetParameters().Any(parameter => parameter.ParameterType.IsGenericType));
            var updateCombat = typeof(Player).GetMethod(nameof(Player.UpdateIsInCombat));
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var hook = HarmonyInstance.Create("KMG.KytonCombatCallback." + _request.RunId);
            int firstInterrupts = 0, siblingInterrupts = 0, playerUpdates = 0;
            _kytonCombatCommandReturned = commands =>
            {
                if (ReferenceEquals(commands, first.Commands) && ++firstInterrupts == 1)
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                if (ReferenceEquals(commands, second.Commands)) siblingInterrupts++;
            };
            _kytonPlayerCombatUpdated = player => { if (ReferenceEquals(player, fixture.IntakePlayer)) playerUpdates++; };
            try
            {
                hook.Patch(commandMethod, null, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonCombatCommandReturned), flags)), null);
                hook.Patch(updateCombat, new HarmonyMethod(typeof(RuntimeTestRunner).GetMethod(nameof(KytonPlayerCombatUpdated), flags)), null, null);
                CleanupSprint25NativeReview();
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool siblingHeld = ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                        second.IsInCombat && !second.Destroyed && second.Commands.Contains(move) && !move.IsFinished;
                    Sprint25Check("kyton-combat-sibling-held", siblingHeld && firstInterrupts == 1 &&
                        siblingInterrupts == 0 && playerUpdates == 0, new JObject {
                        ["firstInterrupts"] = firstInterrupts, ["siblingInterrupts"] = siblingInterrupts,
                        ["playerCombatUpdatesUnderForeignInput"] = playerUpdates, ["commandAndCombatPreserved"] = siblingHeld },
                        "The real first interrupt callback does not authorize altering its sibling or updating the Player.");
                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            }
            finally
            {
                _kytonCombatCommandReturned = null;
                _kytonPlayerCombatUpdated = null;
                try { hook.Unpatch(commandMethod, HarmonyPatchType.Postfix, hook.Id); }
                finally { hook.Unpatch(updateCombat, HarmonyPatchType.Prefix, hook.Id); }
            }
        }

        private static Action<Kingmaker.EntitySystem.EntityDataBase> _kytonResidualMarked;
        private static void KytonResidualMarked(Kingmaker.EntitySystem.EntityDataBase __instance) => _kytonResidualMarked?.Invoke(__instance);

        private void ObserveKytonResidualMarkBoundary(ExpandedSummoningCorrectionFixture fixture,
            AreaEffectEntityData first, AreaEffectEntityData second, AreaEffectEntityData unrelated,
            Action releaseBlueprint, UnitEntityData independentCensusUnit = null,
            Action retireIndependentQueueActor = null)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            AreaEffectEntityData marked = null;
            int ownedMarks = 0;
            bool released = false, preservationObserved = false, retirementRequested = false, registrationReleased = false;
            var method = typeof(Kingmaker.EntitySystem.EntityDataBase).GetMethod("Destroy", Cleanup2Fields | BindingFlags.DeclaredOnly);
            var observer = typeof(RuntimeTestRunner).GetMethod(nameof(KytonResidualMarked), BindingFlags.Static | BindingFlags.NonPublic);
            var hook = HarmonyInstance.Create("KMG.KytonResidualMark." + _request.RunId);
            fixture.KytonSettleResidualControl = () =>
            {
                if (!preservationObserved)
                {
                    bool attributableSettled = first.Destroyed && second.Destroyed &&
                        !ContainsReference(fixture.SceneEntities, first) && !ContainsReference(fixture.SceneEntities, second);
                    bool unrelatedSurvived = !unrelated.Destroyed && !unrelated.ShouldBeDestroyed &&
                        ContainsReference(fixture.SceneEntities, unrelated) &&
                        fixture.CleanupReceipt["extraSceneEntityIds"].Values<string>().Contains(unrelated.UniqueId);
                    preservationObserved = attributableSettled && unrelatedSurvived;
                    Sprint25Check("kyton-residual-recovery-ownership-exact", preservationObserved,
                        new JObject { ["bothOwnedRetired"] = attributableSettled, ["unrelatedPreservedAndReported"] = unrelatedSurvived },
                        "Ordinary recovery retires both attributable effects and leaves the unrelated reference in the measured census.");
                    if (!preservationObserved) return false;
                }
                if (!retirementRequested)
                {
                    try { RequestKytonResidualControlRetirement(fixture, unrelated); }
                    finally { retirementRequested = unrelated.ShouldBeDestroyed || unrelated.Destroyed; }
                    if (!retirementRequested) return false;
                }
                if (!CanUseKytonFixtureWorld(fixture)) return false;
                if ((!unrelated.Destroyed || ContainsReference(fixture.SceneEntities, unrelated)) &&
                    (!TryTickKytonFixtureDestroyer(fixture) || !unrelated.Destroyed ||
                        ContainsReference(fixture.SceneEntities, unrelated))) return false;
                if (!registrationReleased)
                {
                    retireIndependentQueueActor?.Invoke();
                    releaseBlueprint();
                    registrationReleased = true;
                    Sprint25Check("kyton-residual-retirement-settled", true,
                        new JObject { ["effectRemoved"] = true, ["exactRegistrationReleased"] = true },
                        "The control-owned residual and its exact temporary registration settled.");
                }
                if (independentCensusUnit != null)
                {
                    bool survives = independentCensusUnit.IsInState && !independentCensusUnit.Destroyed &&
                        ContainsReference(fixture.AllUnits, independentCensusUnit);
                    Sprint25Check("kyton-residual-independent-census-held", survives,
                        new JObject { ["unit"] = independentCensusUnit.UniqueId, ["unrelatedUnitRetained"] = survives,
                            ["independentEffectRetired"] = unrelated.Destroyed },
                        "Retirement of the control effect cannot settle the remaining unit discrepancy.");
                }
                return true;
            };
            _kytonResidualMarked = candidate =>
            {
                if (!ReferenceEquals(candidate, first) && !ReferenceEquals(candidate, second)) return;
                if (++ownedMarks != 1) return;
                marked = (AreaEffectEntityData)candidate;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    try
                    {
                        var sibling = ReferenceEquals(first, marked) ? second : first;
                        bool untouched = !sibling.ShouldBeDestroyed && !sibling.Destroyed &&
                            ContainsReference(fixture.SceneEntities, sibling) && !unrelated.ShouldBeDestroyed && !unrelated.Destroyed;
                        Sprint25Check("kyton-residual-sibling-unmarked", ownedMarks == 1 && untouched && released &&
                            ReferenceEquals(game.SelectedAbilityHandler, foreign),
                            new JObject { ["nativeOwnedMarks"] = ownedMarks, ["siblingAndUnrelatedUnmarked"] = untouched,
                                ["observerReleased"] = released, ["deferredReleaseRetained"] = fixture.KytonSettleResidualControl != null },
                            "A takeover at the first actual residual mark prevents marking the second attributable effect.");
                    }
                    finally
                    {
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    }
                };
            };
            try
            {
                if (KytonCleanupControl == "overhaul-residual-setup-fault")
                    throw new InvalidOperationException("Controlled residual observer failure after native effect and registry acquisition.");
                hook.Patch(method, null, new HarmonyMethod(observer), null);
                CleanupSprint25NativeReview();
                if (KytonCleanupControl == "overhaul-residual-deferred-fault" &&
                    ReferenceEquals(_kytonDeferredModeFixture, fixture))
                    throw new InvalidOperationException("Controlled observer failure after residual recovery accepted custody.");
            }
            finally
            {
                _kytonResidualMarked = null;
                hook.Unpatch(method, HarmonyPatchType.Postfix, hook.Id);
                released = !(hook.GetPatchInfo(method)?.Postfixes.Any(patch => patch.owner == hook.Id) ?? false);
            }
        }

        private Action _kytonReleaseResidualRetirementObserver;

        private void RequestKytonResidualControlRetirement(ExpandedSummoningCorrectionFixture fixture, AreaEffectEntityData effect)
        {
            if (KytonCleanupControl != "overhaul-residual-resume")
            {
                effect.Destroy();
                return;
            }

            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            var destroy = typeof(Kingmaker.EntitySystem.EntityDataBase).GetMethod("Destroy", Cleanup2Fields | BindingFlags.DeclaredOnly);
            var postfix = typeof(RuntimeTestRunner).GetMethod(nameof(KytonResidualMarked), BindingFlags.Static | BindingFlags.NonPublic);
            var tick = typeof(EntityDestructionController).GetMethod(nameof(EntityDestructionController.Tick));
            var tickPrefix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonDestroyerTick), BindingFlags.Static | BindingFlags.NonPublic);
            var hook = HarmonyInstance.Create("KMG.KytonResidualRetirement." + _request.RunId);
            int foreignTicks = 0;
            bool substituted = false;
            _kytonReleaseResidualRetirementObserver = () =>
            {
                try { hook.Unpatch(tick, HarmonyPatchType.Prefix, hook.Id); }
                finally
                {
                    _kytonObserveDestroyerTick = null;
                    if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    _kytonReleaseResidualRetirementObserver = null;
                }
            };
            _kytonObserveDestroyerTick = seen =>
            { if (substituted && ReferenceEquals(game.EntityDestroyer, seen)) foreignTicks++; };
            _kytonResidualMarked = candidate =>
            {
                if (!ReferenceEquals(candidate, effect)) return;
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                substituted = true;
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    try
                    {
                        bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign) && effect.ShouldBeDestroyed &&
                            !effect.Destroyed && ContainsReference(fixture.SceneEntities, effect);
                        Sprint25Check("kyton-independent-residual-mark-pending", held && foreignTicks == 0,
                            new JObject { ["markedEffectRetained"] = held, ["foreignDestroyerTicks"] = foreignTicks },
                            "An actual retirement callback changes input and prevents unauthorized destroyer advancement.");
                    }
                    finally { _kytonReleaseResidualRetirementObserver?.Invoke(); }
                };
            };
            try
            {
                hook.Patch(tick, new HarmonyMethod(tickPrefix), null, null);
                hook.Patch(destroy, null, new HarmonyMethod(postfix), null);
                effect.Destroy();
            }
            finally
            {
                _kytonResidualMarked = null;
                try { hook.Unpatch(destroy, HarmonyPatchType.Postfix, hook.Id); }
                finally
                {
                    if (!substituted) _kytonReleaseResidualRetirementObserver?.Invoke();
                }
            }
        }
    }
}
