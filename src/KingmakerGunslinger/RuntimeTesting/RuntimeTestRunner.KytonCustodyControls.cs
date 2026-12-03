using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Buffs;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private int KytonResetEntries() => _summoningProfileScenes.Events.OfType<JObject>()
            .Count(row => (string)row["event"] == nameof(Game.ResetToMainMenu));

        private void WriteKytonControlRows() => RuntimeTestResultWriter.WriteAtomic(
            Path.Combine(_request.EvidenceDirectory, "sprint32-review.json"), _sprint25Rows.ToString(Newtonsoft.Json.Formatting.Indented));

        private void ObserveKytonBlockedReset(string predicate, Func<bool> unchanged, Action release)
        {
            int polls = 0, initialResets = KytonResetEntries();
            void Observe()
            {
                if (++polls == 1)
                {
                    _kytonAfterBlockedRecoveryPoll = Observe;
                    return;
                }
                try
                {
                    int resets = KytonResetEntries() - initialResets;
                    bool held = unchanged();
                    Sprint25Check(predicate, held && resets == 0, new JObject {
                        ["blockedResetPolls"] = polls, ["nativeResetsBeforeRelease"] = resets,
                        ["foreignInputAndWorldPreserved"] = held },
                        "Two ordinary reset polls preserve the current foreign input and the original world census.");
                    WriteKytonControlRows();
                }
                finally { release(); }
            }
            _kytonAfterBlockedRecoveryPoll = Observe;
        }

        private static void InstallKytonVisibleNarrative(Game game, out Action release, out Func<bool> isVisible,
            Action<CanvasGroup> afterActivation = null)
        {
            release = null;
            isVisible = null;
            var panel = game.UI?.Common?.DialogUIManager?.Dialog;
            var canvas = panel == null ? null : panel.GetComponent<CanvasGroup>();
            if (canvas == null || game.DialogController.Dialog != null || !KytonRecoveryInputAvailable(game))
                throw new InvalidOperationException("The control needs an idle exact native narrative panel.");
            bool active = panel.gameObject.activeSelf;
            float alpha = canvas.alpha;
            bool writingAlpha = false, alphaRestored = false;
            bool Current() => panel != null && canvas != null &&
                ReferenceEquals(game.UI?.Common?.DialogUIManager?.Dialog, panel) &&
                ReferenceEquals(panel.GetComponent<CanvasGroup>(), canvas);
            bool Visible() => Current() && panel.gameObject.activeInHierarchy && Mathf.Approximately(canvas.alpha, 1f);
            release = () =>
            {
                if (!Current() || (!alphaRestored && !(Mathf.Approximately(canvas.alpha, alpha) ||
                    (writingAlpha && Mathf.Approximately(canvas.alpha, 1f)))))
                    throw new InvalidOperationException("The control no longer owns the exact visible panel.");
                if (!alphaRestored)
                {
                    if (writingAlpha && !Mathf.Approximately(canvas.alpha, alpha)) canvas.alpha = alpha;
                    alphaRestored = true;
                }
                if (!Current()) throw new InvalidOperationException("Native panel ownership changed restoring alpha.");
                if (panel.gameObject.activeSelf != active) panel.gameObject.SetActive(active);
                if (!Current() || panel.gameObject.activeSelf != active)
                    throw new InvalidOperationException("Native panel activation did not restore exactly.");
            };
            isVisible = Visible;
            panel.gameObject.SetActive(true);
            afterActivation?.Invoke(canvas);
            if (!Current()) throw new InvalidOperationException("The native narrative surface disappeared after activation.");
            writingAlpha = true;
            canvas.alpha = 1f;
            if (!Visible()) throw new InvalidOperationException("The exact native narrative panel did not become visible.");
        }

        private void InstallKytonSharedStartupNarrativeControl(Game game)
        {
            var player = game.Player;
            var area = game.State.LoadedAreaState;
            var handler = game.SelectedAbilityHandler;
            var stack = KytonModeStack(game).ToArray();
            var actors = game.State.Units.All.ToArray();
            var settings = SettingsRoot.Instance;
            bool mode = settings.EnableTurnBasedMode.CurrentValue;
            bool engagement = settings.PauseOnEngagement.CurrentValue;
            Action release = null;
            _kytonReleaseControlUi = () =>
            {
                release?.Invoke();
                release = null;
                return true;
            };
            InstallKytonVisibleNarrative(game, out release, out var visible);
            ObserveKytonBlockedReset("kyton-shared-startup-narrative-refused", () =>
                visible() && ReferenceEquals(game.Player, player) && ReferenceEquals(game.State.LoadedAreaState, area) &&
                ReferenceEquals(game.SelectedAbilityHandler, handler) && KytonRecoveryInputAvailable(game) &&
                KytonModeStack(game).SequenceEqual(stack) && game.State.Units.All.SequenceEqual(actors) &&
                _sprint25Fixture == null && _kytonSharedIteratorEntries == 0 &&
                settings.EnableTurnBasedMode.CurrentValue == mode && settings.PauseOnEngagement.CurrentValue == engagement,
                () => TryReleaseKytonControlUi());
        }

        private static Action<EntityCreationController> _kytonObserveCreatorTick;
        private static void ObserveKytonCreatorTick(EntityCreationController __instance) => _kytonObserveCreatorTick?.Invoke(__instance);

        private ExpandedSummoningCorrectionFixture ObserveKytonCasterQueueSetup(Func<ExpandedSummoningCorrectionFixture> begin)
        {
            var creator = Game.Instance.EntityCreator;
            var tick = typeof(EntityCreationController).GetMethod(nameof(EntityCreationController.Tick));
            var prefix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonCreatorTick), BindingFlags.Static | BindingFlags.NonPublic);
            var observer = HarmonyInstance.Create("KMG.KytonCreatorControl." + _request.RunId);
            int ticks = 0;
            _kytonObserveCreatorTick = observed => { if (ReferenceEquals(observed, creator)) ticks++; };
            try
            {
                observer.Patch(tick, new HarmonyMethod(prefix), null, null);
                return begin();
            }
            finally
            {
                _kytonObserveCreatorTick = null;
                observer.Unpatch(tick, HarmonyPatchType.Prefix, observer.Id);
                bool released = !(observer.GetPatchInfo(tick)?.Prefixes.Any(patch => patch.owner == observer.Id) ?? false);
                Sprint25Check("kyton-caster-queue-native-creator", ticks == 0 && released,
                    new JObject { ["creatorTicksDuringSetupAndRefusal"] = ticks, ["observerReleased"] = released },
                    "The exact native creator never enters during the refused registration. Its observer releases.");
            }
        }

        private void InstallKytonCasterQueueInputControl(ExpandedSummoningCorrectionFixture fixture)
        {
            var game = fixture.IntakeGame;
            var creator = game.EntityCreator;
            var queue = creator.CreationQueue as IList<EntityCreationController.CreateEntry>;
            if (queue == null || fixture.Caster?.View == null || fixture.Caster.IsInState ||
                !queue.Any(entry => ReferenceEquals(entry.Entity, fixture.Caster) && ReferenceEquals(entry.State, fixture.Scene)))
                throw new InvalidOperationException("The ordinary setup did not reach its real caster queue boundary.");
            var unrelated = new List<UnitEntityData>();
            var original = game.SelectedAbilityHandler;
            var foreign = new ClickWithSelectedAbilityHandler();
            try
            {
                for (int i = 0; i < 2; i++)
                    unrelated.Add(creator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter,
                        fixture.Caster.Position, Quaternion.identity, fixture.Scene));
                if (unrelated.Any(unit => unit == null || unit.IsInState ||
                    !queue.Any(entry => ReferenceEquals(entry.Entity, unit) && ReferenceEquals(entry.State, fixture.Scene))))
                    throw new InvalidOperationException("Both independently observed queue entries must remain unregistered.");
                var expectedQueue = queue.Where(entry => !ReferenceEquals(entry.Entity, fixture.Caster)).ToArray();
                SetExactProperty(game, nameof(Game.SelectedAbilityHandler), foreign);
                fixture.KytonAfterPartialSetupCleanup = () =>
                {
                    try
                    {
                        var cleanup = fixture.CleanupReceipt;
                        bool deferred = ReferenceEquals(_kytonDeferredModeFixture, fixture) &&
                            ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                            !fixture.Caster.Destroyed && !fixture.Caster.IsInState && fixture.Caster.View != null &&
                            queue.SequenceEqual(expectedQueue) &&
                            cleanup["pendingCasterEntriesWithdrawn"]?.Value<int>() == 1 &&
                            cleanup["captureHookReleased"]?.Value<bool>() == true;
                        Sprint25Check("kyton-caster-queue-custody", deferred, new JObject {
                            ["ownedCaster"] = fixture.Caster.UniqueId, ["unrelatedQueue"] = new JArray(unrelated.Select(unit => unit.UniqueId)),
                            ["unrelatedQueueOrderPreserved"] = queue.SequenceEqual(expectedQueue),
                            ["unregisteredViewRetainedForRecovery"] = deferred,
                            ["captureHookReleased"] = cleanup["captureHookReleased"] },
                            "The exact queued caster is detached without native registration. Both independent entries retain their order.");
                    }
                    finally { RemoveUnrelated(); }
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        bool held = ReferenceEquals(game.SelectedAbilityHandler, foreign) &&
                            ReferenceEquals(_kytonDeferredModeFixture, fixture) && !fixture.Caster.IsInState &&
                            !fixture.Caster.Destroyed;
                        Sprint25Check("kyton-caster-queue-held-through-recovery", held, new JObject { ["inputPreserved"] = held },
                            "The ordinary recovery poll leaves the unregistered caster and its view pending in foreign input.");
                        if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                    };
                };
            }
            catch
            {
                RemoveUnrelated();
                if (ReferenceEquals(game.SelectedAbilityHandler, foreign))
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                throw;
            }

            void RemoveUnrelated()
            {
                foreach (var unit in unrelated.Where(unit => unit != null))
                {
                    int removed = ExpandedSummoningNativeProfilePolicy.RemoveOwnedCreation(queue, unit, fixture.Scene,
                        entry => entry.Entity, entry => entry.State);
                    if (removed != 1 || unit.IsInState || !RetireUnregisteredKytonActor(unit))
                        throw new InvalidOperationException("An exact queue control actor did not retire.");
                }
            }
        }


        private void ObserveKytonDaylightNarrativeDisposal(ExpandedSummoningCorrectionFixture fixture)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var stack = KytonModeStack(game).ToArray();
            var summon = fixture.Created.Single(unit => unit != null && !unit.Destroyed);
            var marker = new KytonPendingDestroyControl();
            fixture.Scene.AddEntityData(marker);
            marker.Destroy();
            Action release = null;
            Func<bool> visible = null;
            bool holding = true, handedOff = false;
            Exception initiatingFailure = null;
            FileStream obstructedProgress = null;
            _kytonReleaseControlUi = () =>
            {
                if (holding || !KytonFixtureWorldCurrent(fixture) ||
                    !ReferenceEquals(game.SelectedAbilityHandler, original) ||
                    !KytonModeStack(game).SequenceEqual(stack)) return false;
                Exception panelError = null;
                try { release?.Invoke(); release = null; }
                catch (Exception error) { panelError = error; }
                bool canReleaseMarker = KytonFixtureWorldCurrent(fixture) &&
                    ReferenceEquals(game.SelectedAbilityHandler, original) && KytonModeStack(game).SequenceEqual(stack);
                try
                {
                    if (canReleaseMarker)
                    {
                        if (ContainsReference(fixture.SceneEntities, marker)) fixture.Scene.RemoveEntityData(marker);
                        if (!marker.Destroyed) marker.Dispose();
                    }
                }
                catch (Exception markerError) when (panelError != null)
                { throw new AggregateException(panelError, markerError); }
                if (panelError != null) throw panelError;
                return canReleaseMarker && !ContainsReference(fixture.SceneEntities, marker);
            };
            int ticks = 0;
            try
            {
                InstallKytonVisibleNarrative(game, out release, out visible,
                    KytonCleanupControl == "iterator-narrative-lost-surface"
                        ? (Action<CanvasGroup>)(canvas => UnityEngine.Object.DestroyImmediate(canvas)) : null);
                if (KytonCleanupControl == "iterator-narrative-setup-fault" ||
                    KytonCleanupControl == "iterator-narrative-progress-fault")
                {
                    game.UI.Common.DialogUIManager.Dialog.GetComponent<CanvasGroup>().alpha = 0.35f;
                    if (KytonCleanupControl == "iterator-narrative-progress-fault")
                        obstructedProgress = File.Open(Path.Combine(_request.EvidenceDirectory, "sprint32-review-progress.json"),
                            FileMode.Open, FileAccess.Read, FileShare.None);
                    throw new InvalidOperationException("Controlled observer setup failure after native panel acquisition.");
                }
                WithKytonTeardownObservation(() =>
                {
                    _kytonObserveDestroyerTick = destroyer => { if (ReferenceEquals(destroyer, game.EntityDestroyer)) ticks++; };
                    CleanupSprint25NativeReview();
                    bool held = visible() && ReferenceEquals(original, game.SelectedAbilityHandler) &&
                        KytonModeStack(game).SequenceEqual(stack) && ticks == 0 && !summon.Destroyed &&
                        marker.ShouldBeDestroyed && !marker.Destroyed && ContainsReference(fixture.SceneEntities, marker) &&
                        !Cleanup2NativeDefaultPending && fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true;
                    Sprint25Check("kyton-daylight-narrative-disposal", held, new JObject {
                        ["marksPreserved"] = held, ["destroyerTicks"] = ticks, ["summon"] = summon.UniqueId,
                        ["foreignPanelVisible"] = visible(), ["leaseAndCaptureReleased"] = !Cleanup2NativeDefaultPending &&
                            fixture.CleanupReceipt?["captureHookReleased"]?.Value<bool>() == true },
                        "Actual daylight disposal releases local hooks while preserving the visible panel and pending entity.");
                    _kytonAfterBlockedRecoveryPoll = () =>
                    {
                        bool remained = visible() && ReferenceEquals(_kytonDeferredModeFixture, fixture);
                        Sprint25Check("kyton-daylight-narrative-recovery-held", remained,
                            new JObject { ["foreignPanelVisible"] = visible() }, "The ordinary recovery poll waits for the exact idle narrative state.");
                        holding = false;
                        TryReleaseKytonControlUi();
                    };
                    handedOff = true;
                }, released => Sprint25Check("kyton-daylight-narrative-observer-released", released,
                    new JObject { ["released"] = released }, "Both independent native teardown observers release."));
            }
            catch (Exception error) { initiatingFailure = error; throw; }
            finally
            {
                if (!handedOff)
                {
                    holding = false;
                    bool settled = false;
                    Exception cleanupError = null;
                    try { settled = TryReleaseKytonControlUi(); }
                    catch (Exception error) { cleanupError = error; }
                    Exception evidenceError = null;
                    try
                    {
                        var panel = game.UI?.Common?.DialogUIManager?.Dialog;
                        var canvas = panel == null ? null : panel.GetComponent<CanvasGroup>();
                        bool stillVisible = visible?.Invoke() ?? false;
                        Sprint25Check("kyton-daylight-control-acquisition-unwound",
                            settled && !stillVisible, new JObject {
                                ["independentUiAndMarkerReleased"] = settled, ["panelStillVisible"] = stillVisible,
                                ["markerRetired"] = !ContainsReference(fixture.SceneEntities, marker),
                                ["panelReleasePending"] = release != null, ["nativePanelSurfacePresent"] = canvas != null,
                                ["unownedPanelAlpha"] = canvas == null ? (float?)null : canvas.alpha,
                                ["cleanupError"] = cleanupError?.Message },
                            "The native panel and marker each retain their own cleanup outcome.");
                    }
                    catch (Exception error)
                    {
                        evidenceError = new InvalidOperationException("Kyton unwind evidence publication failed.", error);
                    }
                    finally
                    {
                        try { obstructedProgress?.Dispose(); }
                        catch (Exception error)
                        {
                            evidenceError = evidenceError == null ? error : new AggregateException(evidenceError, error);
                        }
                    }
                    if (cleanupError != null || evidenceError != null)
                        throw new AggregateException("Kyton observer, resource release and diagnostic outcomes.",
                            new[] { initiatingFailure, cleanupError, evidenceError }.Where(error => error != null));
                }
            }
        }

        private static Action _kytonObserveSettingsActivation;
        private static void ObserveKytonSettingsActivation() => _kytonObserveSettingsActivation?.Invoke();

        private void ArmKytonSettingsRecoveryTakeover(ExpandedSummoningCorrectionFixture fixture, Sprint22NativeClock clock)
        {
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var replacement = new ClickWithSelectedAbilityHandler();
            var method = game.TurnBasedCombatController.GetType().GetMethod("Activate", Cleanup2Fields, null, Type.EmptyTypes, null);
            var postfix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonSettingsActivation), BindingFlags.Static | BindingFlags.NonPublic);
            fixture.KytonObserveDeferredSettings = restore =>
            {
                var observer = HarmonyInstance.Create("KMG.KytonSettingsControl." + _request.RunId);
                int activations = 0, writes = clock.KytonFinalClockWrites, pulses = clock.Pulses;
                _kytonObserveSettingsActivation = () =>
                {
                    activations++;
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), replacement);
                };
                try
                {
                    observer.Patch(method, null, new HarmonyMethod(postfix), null);
                    restore();
                }
                finally
                {
                    _kytonObserveSettingsActivation = null;
                    observer.Unpatch(method, HarmonyPatchType.Postfix, observer.Id);
                }
                bool released = !(observer.GetPatchInfo(method)?.Postfixes.Any(patch => patch.owner == observer.Id) ?? false);
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool held = ReferenceEquals(game.SelectedAbilityHandler, replacement) &&
                        ReferenceEquals(_kytonDeferredModeFixture, fixture) && fixture.RestoreSprint32Settings == null &&
                        !fixture.KytonDeferredClockRestored && clock.Pulses == pulses && clock.HooksReleased &&
                        clock.KytonFinalClockWrites == writes;
                    Sprint25Check("kyton-settings-callback-clock-held", held && activations == 1 && released, new JObject {
                        ["settingsActivationReturns"] = activations, ["foreignInputPreserved"] = held,
                        ["ownedClockWrites"] = clock.KytonFinalClockWrites - writes, ["observerReleased"] = released },
                        "The actual native settings callback changed input before the clock write. The failed request remains inert.");
                    if (ReferenceEquals(game.SelectedAbilityHandler, replacement))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            };
        }

        private static Action<EntityDataBase> _kytonObserveActorRetirement;
        private static void ObserveKytonActorRetirement(EntityDataBase __instance) => _kytonObserveActorRetirement?.Invoke(__instance);

        private void ObserveKytonTwoActorRetirement(ExpandedSummoningCorrectionFixture fixture)
        {
            var actors = fixture.Created.Where(unit => unit != null && !unit.Destroyed && !unit.ShouldBeDestroyed).ToArray();
            if (actors.Length != 2 || actors.Any(unit => !unit.IsInState))
                throw new InvalidOperationException("This control needs both actual infernal summons alive in the admitted fixture.");
            var first = actors[0];
            var second = actors[1];
            var game = fixture.IntakeGame;
            var original = game.SelectedAbilityHandler;
            var initial = new ClickWithSelectedAbilityHandler();
            var replacement = new ClickWithSelectedAbilityHandler();
            var right = second.Body.PrimaryHand.MaybeItem;
            var left = second.Body.SecondaryHand.MaybeItem;
            var inventory = second.Descriptor.Inventory.Items.ToArray();
            var marker = BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff;
            var buff = second.Descriptor.Buffs.RawFacts.OfType<Buff>().Single(value => ReferenceEquals(value.Blueprint, marker));
            if (right == null && left == null && inventory.Length == 0)
                throw new InvalidOperationException("The sibling must carry distinguishable native equipment.");
            SetExactProperty(game, nameof(Game.SelectedAbilityHandler), initial);
            _kytonAfterBlockedRecoveryPoll = () =>
            {
                bool retained = ReferenceEquals(game.SelectedAbilityHandler, initial) &&
                    ReferenceEquals(_kytonDeferredModeFixture, fixture) &&
                    !first.Destroyed && !first.ShouldBeDestroyed && !second.Destroyed && !second.ShouldBeDestroyed;
                Sprint25Check("kyton-two-actors-admitted-to-recovery", retained, new JObject {
                    ["first"] = first.UniqueId, ["second"] = second.UniqueId, ["bothStillLive"] = retained },
                    "The ordinary infernal motion disposal defers both exact live summons under foreign input.");
                if (ReferenceEquals(game.SelectedAbilityHandler, initial))
                    SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
            };
            fixture.KytonObserveDeferredRetirement = retire =>
            {
                var destroy = typeof(EntityDataBase).GetMethod(nameof(EntityDataBase.Destroy),
                    Cleanup2Fields | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                var postfix = typeof(RuntimeTestRunner).GetMethod(nameof(ObserveKytonActorRetirement), BindingFlags.Static | BindingFlags.NonPublic);
                var observer = HarmonyInstance.Create("KMG.KytonActorControl." + _request.RunId);
                int firstReturns = 0, secondReturns = 0;
                _kytonObserveActorRetirement = actor =>
                {
                    if (ReferenceEquals(actor, first) && ++firstReturns == 1)
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), replacement);
                    if (ReferenceEquals(actor, second)) secondReturns++;
                };
                bool installed = false;
                try
                {
                    observer.Patch(destroy, null, new HarmonyMethod(postfix), null);
                    installed = observer.GetPatchInfo(destroy)?.Postfixes.Any(patch => patch.owner == observer.Id) == true;
                    if (!installed) throw new InvalidOperationException("The exact native actor destroy observer was not installed.");
                    retire();
                }
                catch (Exception error) when (!installed)
                {
                    _kytonObserveActorRetirement = null;
                    Sprint25Check("kyton-two-actor-destroy-observer-admission", false,
                        new JObject { ["error"] = error.Message }, "The observer could not attach to the declared native method.");
                    retire();
                }
                finally
                {
                    _kytonObserveActorRetirement = null;
                    if (destroy != null) observer.Unpatch(destroy, HarmonyPatchType.Postfix, observer.Id);
                }
                if (!installed) return;
                bool released = !(observer.GetPatchInfo(destroy)?.Postfixes.Any(patch => patch.owner == observer.Id) ?? false);
                _kytonAfterBlockedRecoveryPoll = () =>
                {
                    bool equipment = ReferenceEquals(second.Body.PrimaryHand.MaybeItem, right) &&
                        ReferenceEquals(second.Body.SecondaryHand.MaybeItem, left) &&
                        second.Descriptor.Inventory.Items.SequenceEqual(inventory);
                    bool exactBuff = second.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(value => ReferenceEquals(value, buff));
                    bool held = ReferenceEquals(game.SelectedAbilityHandler, replacement) && !second.Destroyed &&
                        !second.ShouldBeDestroyed && second.IsInState && secondReturns == 0;
                    Sprint25Check("kyton-two-actor-callback-refusal", equipment && exactBuff && held && firstReturns == 1 && released,
                        new JObject { ["firstNativeDestroyReturns"] = firstReturns, ["secondNativeDestroyReturns"] = secondReturns,
                            ["equipmentPreserved"] = equipment, ["sameSummonBuffPreserved"] = exactBuff,
                            ["secondActorPreserved"] = held, ["observerReleased"] = released },
                        "An actual first actor retirement callback cannot authorize retiring its sibling under the new input.");
                    if (ReferenceEquals(game.SelectedAbilityHandler, replacement))
                        SetExactProperty(game, nameof(Game.SelectedAbilityHandler), original);
                };
            };
            CleanupSprint25NativeReview();
        }
    }
}
