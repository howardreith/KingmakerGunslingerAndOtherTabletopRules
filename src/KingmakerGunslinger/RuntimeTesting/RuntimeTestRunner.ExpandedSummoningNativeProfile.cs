using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Root;
using Kingmaker.Globalmap.Blueprints;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Persistence.Scenes;
using Kingmaker.PubSubSystem;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityModManagerNet;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private int _summoningProfileStage;
        private Stopwatch _summoningProfileClock;
        private CircleProfileSaveGuard _summoningProfileSaveGuard;
        private SummoningProfileSceneObservation _summoningProfileScenes;
        private BlueprintAreaPreset _summoningProfilePreset, _summoningProfileOriginal;
        private BlueprintUnit _summoningProfileActor;
        private MainMenu _summoningProfileMenu;
        private bool _summoningProfileMenuDetached;
        private bool _summoningProfileEntryCallback;
        private RuntimeTestResult _summoningProfileResult;
        private string _summoningProfileFailure;
        private readonly JObject _summoningProfileEvidence = new JObject();

        // Reduced stacks cannot hydrate the established eleven-mod working
        // save. This fixture loads the real first native area, including its
        // navigation/placement graph, then calls the unchanged mechanics case.
        // It is never a save-backed persistence or terrain-travel claim.
        private Func<bool> _kytonProfileWorldCurrent;
        private Func<bool> _kytonSharedStartupMode;
        private Func<bool> _kytonProfileResetContext;
        private bool _kytonResetPending;
        private double _kytonRecoveryDeadline;
        private Action _kytonAfterTerminalFrame;
        private Func<bool> _kytonSharedStartupInput;
        private bool _kytonProfileRequiresOwnedWorld;
        private Game _kytonProfileLoadGame;
        private bool _kytonProfileLoadDispatched;
        private object _kytonEntryToken;
        private string _kytonObservationRefusal;
        private Func<bool> _kytonIntakeMenuCurrent;
        private Stopwatch _kytonEntryClock;
        private double _kytonEntryDeadline;
        private bool _kytonFinalizing;
        private bool _kytonResultDelivered;
        private int _kytonTerminalAttempts;
        private bool _kytonFallbackDelivered;
        private int _kytonEntryCompletionsAdmitted;
        private Action _kytonHeldEntryCompletion;
        private IEnumerator<object> _kytonHeldBaseWaiter;
        private bool _kytonBaseWaiterHeld;
        private bool _kytonExpiryPollReturned;
        private bool _kytonNativeCompletionRegistered;
        private bool _kytonMenuCallbackHeld;
        private Stopwatch _kytonLateDeliveryWindow;
        private KytonLateNativeLoadObservation _kytonLateLoadObservation;
        private Func<bool> _kytonReplacementPlayerCurrent;

        private string KytonCleanupControl => RuntimeTestRequestParser.KytonCleanupControl(_request,
            RuntimeTestRequestParser.Sprint32ReviewPhase(_request));

        private bool KytonEntryClosed => _kytonFinalizing || _kytonTerminalAttempts != 0 || _kytonProfileLoadDispatched;

        private bool KytonEntryTimeRemaining() =>
            _kytonEntryClock.Elapsed.TotalSeconds < _kytonEntryDeadline;

        private bool KytonEntryAlive(object token) =>
            !KytonEntryClosed && _summoningProfileStage == 3 && token != null && ReferenceEquals(token, _kytonEntryToken);

        private bool KytonNativeDefaultObservationCurrent(string boundary, Func<bool> current)
        {
            if (!KytonProfileWorldPermitsObservation(boundary)) return false;
            bool leaseCurrent = current();
            if (_kytonProfileRequiresOwnedWorld && !leaseCurrent)
                _kytonObservationRefusal = boundary + " (Default lease)";
            return leaseCurrent;
        }

        private bool KytonProfileWorldExact() =>
            !_kytonProfileRequiresOwnedWorld || (_kytonProfileWorldCurrent?.Invoke() ?? false);

        private bool OwnsKytonEntry(object token, Game game, Player player, BlueprintAreaPreset preset)
        {
            return KytonEntryAlive(token) &&
                ReferenceEquals(Game.Instance, game) && ReferenceEquals(game.Player, player) &&
                ReferenceEquals(_summoningProfilePreset, preset) && preset != null &&
                game.State.LoadedAreaState == null && game.CurrentlyLoadedArea == null &&
                game.Player.MainCharacter.Value == null && game.Player.PartyCharacters.Count == 0 &&
                game.Player.CrossSceneState.AllEntityData.Count == 0 && !game.State.Units.All.Any() &&
                Game.ImportSave == null && Game.NewGameUnit == null && KytonEntryTimeRemaining();
        }

        private sealed class KytonProfileWorldRefused : InvalidOperationException
        {
            internal KytonProfileWorldRefused(string boundary) : base("Kyton profile world ownership refused: " + boundary) { }
        }

        private bool TryIdentifyKytonProfileWorld(Game game)
        {
            if (_kytonProfileWorldCurrent != null) return _kytonProfileWorldCurrent();
            var preset = _summoningProfilePreset;
            var actor = _summoningProfileActor;
            var player = game?.Player;
            var anchor = player?.MainCharacter.Value;
            var area = game?.State.LoadedAreaState;
            if (!ReferenceEquals(game, _kytonProfileLoadGame) || preset == null || actor == null ||
                !ReferenceEquals(preset.PlayerCharacter, actor) || area == null || area.Area == null ||
                !ReferenceEquals(_summoningProfileScenes?.InstalledKytonArea, area) ||
                !ReferenceEquals(area.Blueprint, preset.Area) || !ReferenceEquals(game.CurrentlyLoadedArea, preset.Area) ||
                anchor == null || anchor.Destroyed || !ReferenceEquals(anchor.Blueprint, actor))
                return false;

            // Even a partial load can own reset once the native area and the
            // exact private preset actor identify it. Observer admission still
            // requires the ordinary registered-world predicates below.
            var anchorScene = anchor.HoldingState;
            _kytonProfileWorldCurrent = () => ReferenceEquals(Game.Instance, game) &&
                ReferenceEquals(game.Player, player) && ReferenceEquals(game.State.LoadedAreaState, area) &&
                ReferenceEquals(game.CurrentlyLoadedArea, preset.Area) &&
                ReferenceEquals(player.MainCharacter.Value, anchor) && !anchor.Destroyed &&
                ReferenceEquals(anchor.HoldingState, anchorScene);
            return _kytonProfileWorldCurrent();
        }

        private bool KytonProfileWorldPermitsObservation(string boundary)
        {
            if (_kytonObservationRefusal != null) return false;
            if (KytonProfileWorldExact()) return true;
            _kytonObservationRefusal = boundary;
            return false;
        }

        private void RequireKytonProfileWorld(string boundary)
        {
            if (!KytonProfileWorldPermitsObservation(boundary))
                throw new KytonProfileWorldRefused(_kytonObservationRefusal);
        }

        private void RequireKytonPulseBoundary(string boundary, bool pulseModeCurrent)
        {
            RequireKytonProfileWorld(boundary);
            var inputCurrent = _kytonPulseInputCurrent ?? _sprint25Fixture?.SharedPulseInputCurrent;
            if (pulseModeCurrent && (inputCurrent?.Invoke() ?? true)) return;
            _kytonObservationRefusal = boundary + (pulseModeCurrent ? " (manual pulse input)" : " (manual pulse mode)");
            throw new KytonProfileWorldRefused(_kytonObservationRefusal);
        }

        private void RequireSummoningProfileFirstArea(Game game, bool baseLoaded, bool exactArea,
            bool loadedState, bool mainPresent, bool partyState)
        {
            if (_kytonProfileRequiresOwnedWorld && !TryIdentifyKytonProfileWorld(game))
                throw new KytonProfileWorldRefused("native first-area admission");
            if (!ExpandedSummoningNativeProfilePolicy.ReadyForMechanics(baseLoaded, exactArea, loadedState, mainPresent, partyState))
            {
                if (_kytonProfileRequiresOwnedWorld && _kytonProfileResetContext == null)
                {
                    string phase = RuntimeTestRequestParser.Sprint32ReviewPhase(_request);
                    var matched = CaptureKytonComparisonMode(phase, resetOnly: true);
                    Func<bool> reset = matched == null
                        ? Cleanup2NativeDefaultScope.CaptureSharedMode(game,
                            () => Cleanup2NoNarrativeOverlay(record: false), out _)
                        : (Func<bool>)matched.ContextCurrentForRecovery;
                    bool admitted = reset();
                    _summoningProfileEvidence["partialWorldResetAdmitted"] = admitted;
                    _summoningProfileEvidence["partialWorldResetPhase"] = phase;
                    _summoningProfileEvidence["partialWorldResetMode"] = game.CurrentMode.ToString();
                    if (admitted) _kytonProfileResetContext = reset;
                }
                throw new InvalidOperationException("Native first-level world/party was not registered exactly.");
            }
        }

        private bool _kytonNativeProfileDispatch;
        private readonly HashSet<string> _kytonRecoveryErrors = new HashSet<string>(StringComparer.Ordinal);
        private Action _kytonReleaseResidualMarkObserver;

        private void RecordKytonRecoveryError(string resource, Exception failure)
        {
            if (_kytonRecoveryErrors.Add(resource + ": " + failure))
                _summoningProfileFailure += "\n" + resource + ": " + failure;
        }

        private void WriteKytonRecoveryEvidence(string path, string json)
        {
            try { RuntimeTestResultWriter.WriteAtomic(path, json); }
            catch (IOException failure) when (_summoningProfileStage == 7 && _kytonProfileRequiresOwnedWorld)
            { RecordKytonRecoveryError("native recovery evidence", failure); }
            catch (UnauthorizedAccessException failure) when (_summoningProfileStage == 7 && _kytonProfileRequiresOwnedWorld)
            { RecordKytonRecoveryError("native recovery evidence", failure); }
        }

        private void RetryKytonResidualObserverRelease()
        {
            try { _kytonReleaseResidualMarkObserver?.Invoke(); }
            catch (Exception failure) { RecordKytonRecoveryError("residual mark observer release", failure); }
        }

        private void PollExpandedSummoningNativeProfile()
        {
            bool previous = _kytonNativeProfileDispatch;
            _kytonNativeProfileDispatch = true;
            try { PollExpandedSummoningNativeProfileCore(); }
            finally { _kytonNativeProfileDispatch = previous; }
            if (_summoningProfileEvidence["stageThreeExpiryPoll"]?.Value<bool>() == true)
                _kytonExpiryPollReturned = true;
        }

        private void PollExpandedSummoningNativeProfileCore()
        {
            try
            {
                var game = Game.Instance;
                if (_summoningProfileStage == 0)
                {
                    var startup = LoadingProcess.Instance;
                    if (startup.IsLoadingInProcess || startup.IsLoadingScreenActive || startup.IsManualLoadingScreenActive) return;
                    var starters = Resources.FindObjectsOfTypeAll<GameStarter>().Where(value => value != null &&
                        value.gameObject.scene.IsValid() && value.gameObject.scene.isLoaded).ToArray();
                    var progress = starters.Length == 1 ? starters[0].ProgressBar : null;
                    _summoningProfileEvidence["nativeStartupInstances"] = starters.Length;
                    _summoningProfileEvidence["nativeStartupProgressPresent"] = progress != null;
                    _summoningProfileEvidence["nativeStartupProgressActive"] = progress != null && progress.activeSelf;
                    if (!ExpandedSummoningNativeProfilePolicy.StartupComplete(starters.Length,
                        progress != null, progress != null && progress.activeSelf)) return;
                    _summoningProfileMenu = game.UI.MainMenu;
                    // GameStarter's initial scene/input coroutine is independent
                    // of blueprint bootstrap and LoadingProcess readiness.
                    if (_summoningProfileMenu == null || !_summoningProfileMenu.isActiveAndEnabled ||
                        UnityEngine.EventSystems.EventSystem.current == null ||
                        UnityEngine.EventSystems.EventSystem.current.currentInputModule == null) return;
                    if (Runner.LastError != null) throw new InvalidOperationException("Native runner already failed: " + Runner.LastError);
                    var entered = typeof(MainMenu).GetField("m_EnterGameStarted",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    bool idleMenu = _summoningProfileMenu != null && entered != null &&
                        !(bool)entered.GetValue(_summoningProfileMenu) &&
                        EventBus.IsGloballySubscribed(_summoningProfileMenu);
                    string nativeReviewPhase = IsSprint32Review ? RuntimeTestRequestParser.Sprint32ReviewPhase(_request) : IsSprints30And31Review ? RuntimeTestRequestParser.Sprints30And31ReviewPhase(_request) : IsSummonCleanup2Review ? RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) : IsSprint29Review ? RuntimeTestRequestParser.Sprint29ReviewPhase(_request) : IsSprint28Review ? RuntimeTestRequestParser.Sprint28ReviewPhase(_request) : IsSprint27Review ? RuntimeTestRequestParser.Sprint27ReviewPhase(_request) : _request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview
                        ? RuntimeTestRequestParser.Sprint26ReviewPhase(_request)
                        : _request.Scenario ==
                            RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint25NativeReview
                        ? RuntimeTestRequestParser.Sprint25ReviewPhase(_request)
                        : _request.Scenario ==
                            RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint24NativeReview
                        ? RuntimeTestRequestParser.Sprint24ReviewPhase(_request)
                        : _request.Scenario == RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint23NativeReview
                            ? RuntimeTestRequestParser.Sprint23ReviewPhase(_request)
                            : RuntimeTestRequestParser.Sprint22ReviewPhase(_request);
                    string kytonCleanupControl = RuntimeTestRequestParser.KytonCleanupControl(_request, nativeReviewPhase);
                    _kytonProfileRequiresOwnedWorld = IsSprint32Review &&
                        ExpandedSummoningNativeProfilePolicy.UsesKytonFixtureTeardown(nativeReviewPhase);
                    int worldUnits=game.State.Units.All.Count(), partyCharacters=game.Player.PartyCharacters.Count,
                        crossSceneEntities=game.Player.CrossSceneState.AllEntityData.Count;
                    bool loadedArea=game.CurrentlyLoadedArea!=null || game.State.LoadedAreaState!=null,
                        hasMain=game.Player.MainCharacter.Value!=null, hasImport=Game.ImportSave!=null,
                        pendingNewUnit=Game.NewGameUnit!=null;
                    _summoningProfileEvidence["admission"]=new JObject{
                        ["scenario"]=_request.Scenario,["phase"]=nativeReviewPhase,["parameters"]=_request.Parameters?.Count??0,
                        ["kytonCleanupControl"]=kytonCleanupControl,
                        ["parameterScope"]=ExpandedSummoningNativeProfilePolicy.SaveFreeParameterScope(
                            _request.Scenario, _request.Parameters?.Count ?? 0, nativeReviewPhase, kytonCleanupControl),
                        ["automaticExit"]=_request.ExitAfterCompletion,["worldUnits"]=worldUnits,["partyCharacters"]=partyCharacters,
                        ["crossSceneEntities"]=crossSceneEntities,["loadedArea"]=loadedArea,["mainCharacter"]=hasMain,
                        ["importSave"]=hasImport,["pendingNewGameUnit"]=pendingNewUnit,["idleSubscribedMenu"]=idleMenu};
                    if (!ExpandedSummoningNativeProfilePolicy.CanStart(
                        _request.ExitAfterCompletion, _request.Scenario,
                        _request.Parameters?.Count ?? 0, nativeReviewPhase,
                        worldUnits,partyCharacters,crossSceneEntities,loadedArea,hasMain,hasImport,pendingNewUnit,idleMenu,kytonCleanupControl))
                        throw new InvalidOperationException("Native summoning profile requires a fresh empty main-menu process and only its exact save-free fixture parameters.");
                    _summoningProfileOriginal = BlueprintRoot.Instance.NewGamePreset;
                    if (_summoningProfileOriginal == null || _summoningProfileOriginal.Area == null ||
                        _summoningProfileOriginal.EnterPoint == null)
                        throw new InvalidOperationException("Native first-level preset/area/entry is unavailable.");
                    _summoningProfileSaveGuard = new CircleProfileSaveGuard(_request.RunId);
                    _summoningProfileScenes = new SummoningProfileSceneObservation(_request.RunId, _kytonProfileRequiresOwnedWorld);
                    _summoningProfilePreset = UnityEngine.Object.Instantiate(_summoningProfileOriginal);
                    _summoningProfilePreset.name = "KMG_Runtime_Summoning_Native_Profile";
                    _summoningProfilePreset.MakeAutosave = false;
                    if (ExpandedSummoningNativeProfilePolicy.Sprint32NativeDefaultOutdoor(_request.Scenario, nativeReviewPhase) ||
                        ExpandedSummoningNativeProfilePolicy.Sprints30And31Outdoor(_request.Scenario, nativeReviewPhase) ||
                        (IsSprint27Review && RuntimeTestRequestParser.Sprint27ReviewPhase(_request) == "outdoor-locomotion") ||
                        (IsSummonCleanup2Review && (RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "menus" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "tooltips" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "crab-attack" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "bodies" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "gorgon-presentation" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "recovery-bodies" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "creature-commands" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "alternate-console" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "ettin-commands" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-presentation" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-console" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-sources" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-pin" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-learning" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "elementals-off" || RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "menu-adapters" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "ettin-lifecycle" ||
                            RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "cloth-probe"))) {
                        var entry=BlueprintLibraryLookup.RequireExact<BlueprintLocation>(BlueprintBootstrap.Library,
                            "758559f44d15fc844bf30a10a83154d5","established native Oleg outdoor fixture").AreaEntrance;
                        if(entry?.Area==null || entry.Area.AssetGuid!="ead426a6c23d39548a670ee515d77df4")
                            throw new InvalidOperationException("Exact non-DLC outdoor fixture identity unavailable.");
                        _summoningProfilePreset.Area=entry.Area;_summoningProfilePreset.EnterPoint=entry;
                    }
                    if (IsSummonCleanup2Review && (RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "giant-lineup" ||
                        RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "scale-prototype" ||
                        RuntimeTestRequestParser.Cleanup2ReviewPhase(_request) == "production-attacks"))
                    {
                        // The outdoor survey has no eligible common plane;
                        // reuse the exact save-free native mansion fixture
                        // already observed by the Gorgon breath phase. Keep
                        // every ground/contact bound rather than relaxing it.
                        if (_summoningProfilePreset.Area.AssetGuid != "0a89ba823d7eab045949d98cf22dcd2c" ||
                            _summoningProfilePreset.EnterPoint.AssetGuid != "7c5c6a354220164468167323821fd9cb")
                            throw new InvalidOperationException("Exact qualified native mansion fixture identity unavailable.");
                        _summoningProfileEvidence["fixtureReason"] = nativeReviewPhase == "production-attacks" ?
                            "Exact existing mansion RTWP attack fixture; native graph/range/LOS and command rules remain mandatory." :
                            "The bounded outdoor seven-actor survey had no eligible common plane. Exact existing mansion fixture; unchanged native walking, footprint, grade and plane-residual bounds.";
                    }
                    // Request-owned fixture setup omits narrative start actions;
                    // production content and all summon commands remain intact.
                    _summoningProfilePreset.StartGameActions = new ActionList();
                    _summoningProfileActor = UnityEngine.Object.Instantiate(
                        _summoningProfileOriginal.PlayerCharacter ?? BlueprintRoot.Instance.DefaultPlayerCharacter);
                    _summoningProfileActor.name = "KMG_Runtime_Summoning_Profile_Anchor";
                    if (_summoningProfileActor.Race == null)
                        _summoningProfileActor.Race = BlueprintRoot.Instance.Progression.CharacterRaces.Single(
                            race => race.AssetGuid == "0a5d473ead98b0646b94495af250fdc4" && race.name == "HumanRace");
                    _summoningProfilePreset.PlayerCharacter = _summoningProfileActor;
                    if (_kytonProfileRequiresOwnedWorld)
                    {
                        var ui = game.UI;
                        var menu = _summoningProfileMenu;
                        _kytonIntakeMenuCurrent = () => ReferenceEquals(Game.Instance, game) &&
                            ReferenceEquals(game.UI, ui) && menu != null && menu.isActiveAndEnabled &&
                            ReferenceEquals(ui.MainMenu, menu) &&
                            UnityEngine.EventSystems.EventSystem.current?.currentInputModule != null;
                    }
                    EventBus.Unsubscribe(_summoningProfileMenu); _summoningProfileMenuDetached = true;
                    _summoningProfileEvidence["areaGuid"] = _summoningProfilePreset.Area.AssetGuid;
                    _summoningProfileEvidence["entryGuid"] = _summoningProfilePreset.EnterPoint.AssetGuid;
                    _summoningProfileEvidence["scope"] = ExpandedSummoningNativeProfilePolicy.Sprint32NativeDefaultOutdoor(_request.Scenario, nativeReviewPhase) ||
                        ExpandedSummoningNativeProfilePolicy.Sprints30And31Outdoor(_request.Scenario, nativeReviewPhase)
                        ? "established non-DLC Oleg outdoor scene/navigation; unchanged summon mechanics; request-owned anchor; no saved-world load/write"
                        : "real native first-level scene/navigation; unchanged summon mechanics; no saved-world load/write";
                    _summoningProfileClock = Stopwatch.StartNew();
                    if(IsCleanup2ConsoleReview)
                    {
                        _summoningProfileStage=6;
                        WriteLifecycleStage("summoning-profile-native-console-loading-setup");
                        return;
                    }
                    StartSummoningProfileMenuEntry();
                    return;
                }
                if(_summoningProfileStage==6)
                {
                    if(_summoningProfileClock.Elapsed.TotalSeconds>=_request.TimeoutSeconds)
                        throw new TimeoutException("Native console loading setup exceeded the scenario deadline.");
                    if(Cleanup2PrepareConsoleLoading())StartSummoningProfileMenuEntry();
                    return;
                }
                if(_summoningProfileStage==5)
                {
                    if(_summoningProfileClock.Elapsed.TotalSeconds>=_request.TimeoutSeconds)
                        throw new TimeoutException("Native console loading restoration exceeded the scenario deadline.");
                    if(Cleanup2RestoreConsoleLoading())ResetSummoningProfileNativeWorld();
                    return;
                }
                if (_summoningProfileStage == 7)
                {
                    RetryKytonResidualObserverRelease();
                    RetryKytonPlacementAcquisitionRelease();
                    bool ready = (_kytonDeferredModeFixture == null && _kytonNativeDefaultRecovery == null) ||
                        PollKytonModeRecovery();
                    if (ready && _kytonQueuedRetirement != null) ready = PollKytonQueuedTargetControl();
                    if (ready && TryReleaseKytonControlUi() && TryResetSummoningProfileNativeWorld()) return;
                    else
                    {
                        var afterBlockedPoll = _kytonAfterBlockedRecoveryPoll;
                        _kytonAfterBlockedRecoveryPoll = null;
                        try { afterBlockedPoll?.Invoke(); }
                        catch (Exception failure) { RecordKytonRecoveryError("held-input observer", failure); }
                        if (_summoningProfileClock.Elapsed.TotalSeconds >= _kytonRecoveryDeadline)
                        {
                            _summoningProfileEvidence["kytonRecoveryExpired"] = true;
                            _summoningProfileFailure += "\nThe original Kyton context did not return; deferred settings or mode remain unsettled.";
                            FinishSummoningNativeProfile(false);
                        }
                    }
                    return;
                }
                if (_summoningProfileStage == 3)
                {
                    // Runner invokes this callback immediately before Game.Tick.
                    // Keep native LoadingProcess ownership while waiting for the
                    // additive scene; an idle callback lets Tick see no game mode
                    // after EnterGame has disposed the menu and resets the world.
                    var baseScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(SceneName.BaseMechanics);
                    bool registered = baseScene.IsValid() && baseScene.isLoaded;
                    _summoningProfileEvidence["baseEntryCallback"] = _summoningProfileEntryCallback;
                    _summoningProfileEvidence["baseRegisteredBeforeWorldLoad"] = registered;
                    _summoningProfileEvidence["baseSceneName"] = SceneName.BaseMechanics;
                    _summoningProfileEvidence["loadedScenes"] = new JArray(Enumerable.Range(0,
                        UnityEngine.SceneManagement.SceneManager.sceneCount).Select(index => {
                            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(index);
                            return scene.name + ":" + scene.isLoaded;
                        }));
                    if (_kytonProfileRequiresOwnedWorld && !KytonEntryTimeRemaining())
                    {
                        _summoningProfileFailure = "The admitted Kyton new-game callback did not finish before its deadline.";
                        _summoningProfileEvidence["stageThreeExpiryPoll"] = true;
                        _summoningProfileEvidence["entryDeadlineAtExpiryPoll"] = _kytonEntryDeadline;
                        _summoningProfileEvidence["entryElapsedAtExpiryPoll"] = _kytonEntryClock.Elapsed.TotalSeconds;
                        FinishSummoningNativeProfile(false);
                        return;
                    }
                    if (!_summoningProfileEntryCallback || !registered)
                    {
                        if (_summoningProfileClock.Elapsed.TotalSeconds >= _request.TimeoutSeconds)
                            throw new TimeoutException("Native base scene did not register after menu entry.");
                        return;
                    }
                    return;
                }
                if (_summoningProfileStage == 1)
                {
                    var loading = LoadingProcess.Instance;
                    if (loading.IsLoadingInProcess || loading.IsLoadingScreenActive || loading.IsManualLoadingScreenActive)
                    {
                        if (_summoningProfileClock.Elapsed.TotalSeconds >= _request.TimeoutSeconds)
                            throw new TimeoutException("Native first-level load did not complete.");
                        return;
                    }
                    var baseScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(SceneName.BaseMechanics);
                    bool baseLoaded = baseScene.IsValid() && baseScene.isLoaded;
                    bool exactArea = game.CurrentlyLoadedArea == _summoningProfilePreset.Area;
                    bool loadedState = game.State.LoadedAreaState != null;
                    bool mainPresent = game.Player.MainCharacter.Value != null;
                    bool partyState = game.Player.Party.Any(unit => unit != null && unit.HoldingState != null);
                    _summoningProfileEvidence["baseMechanicsLoaded"] = baseLoaded;
                    _summoningProfileEvidence["expectedArea"] = _summoningProfilePreset.Area.AssetGuid;
                    _summoningProfileEvidence["actualArea"] = game.CurrentlyLoadedArea?.AssetGuid;
                    _summoningProfileEvidence["loadedAreaState"] = loadedState;
                    _summoningProfileEvidence["mainCharacterUid"] = game.Player.MainCharacter.Value?.UniqueId;
                    _summoningProfileEvidence["partyWithHoldingState"] = partyState;
                    string reviewPhase = IsSprint32Review ? RuntimeTestRequestParser.Sprint32ReviewPhase(_request) : null;
                    string firstAreaControl = RuntimeTestRequestParser.KytonCleanupControl(_request, reviewPhase);
                    if (firstAreaControl == "first-area-replacement")
                        RunKytonFirstAreaReplacementControl(game, baseLoaded, exactArea, loadedState, mainPresent, partyState);
                    if (firstAreaControl == "first-area-outdoor-empty-dialog" && TryIdentifyKytonProfileWorld(game))
                        HoldKytonEmptyDialogForLeaseControl(game);
                    bool withholdReadiness = firstAreaControl == "first-area-outdoor-empty-dialog" ||
                        firstAreaControl == "first-area-interior-dialog" || firstAreaControl == "first-area-outdoor-default";
                    RequireSummoningProfileFirstArea(game, baseLoaded && !withholdReadiness, exactArea, loadedState, mainPresent, partyState);
                    _summoningProfileEvidence["nativeAreaLoaded"] = true;
                    _summoningProfileEvidence["nativeMode"] = game.CurrentMode.ToString();
                    _summoningProfileEvidence["partyCount"] = game.Player.Party.Count;
                    if (IsSprint32Review)
                    {
                        if (KytonCleanupControl == "entry-matched-paused") ArmKytonMatchedPauseRefusal(game);
                        _kytonComparisonMode = CaptureKytonComparisonMode(reviewPhase);
                        if (_kytonComparisonMode != null)
                            _kytonProfileResetContext = _kytonComparisonMode.ContextCurrentForRecovery;
                        else if (ExpandedSummoningNativeProfilePolicy.UsesKytonFixtureTeardown(reviewPhase))
                        {
                            if (KytonCleanupControl == "overhaul-idle-dialog-intake")
                            {
                                ObserveKytonIdleDialogNativeExit(game);
                                ArmKytonIdleDialogAtIntake(game);
                            }
                            else if (KytonCleanupControl == "overhaul-lease-modal-intake" ||
                                KytonCleanupControl == "overhaul-pushed-modal" ||
                                KytonCleanupControl == "overhaul-lease-pop-input" ||
                                KytonCleanupControl == "overhaul-lease-push-input" ||
                                KytonCleanupControl == "overhaul-lease-push-hand-equipment" || KytonCleanupControl == "overhaul-lease-push-throws" ||
                                KytonCleanupControl == "overhaul-terminal-dialog-input")
                                HoldKytonEmptyDialogForLeaseControl(game);
                            _kytonSharedStartupMode = Cleanup2NativeDefaultScope.CaptureSharedMode(game,
                                () => Cleanup2NoNarrativeOverlay(record: false), out _kytonSharedStartupInput,
                                KytonCleanupControl == "overhaul-idle-dialog-intake" ? ObserveKytonSharedIntakeOwnership : (Action<JObject>)null);
                            _kytonProfileResetContext = _kytonSharedStartupMode;
                            WriteLifecycleStage("summoning-profile-native-mechanics-start");
                            _summoningProfileStage = 4;
                            if (KytonCleanupControl == "overhaul-startup-narrative")
                                InstallKytonSharedStartupNarrativeControl(game);
                            if (KytonCleanupControl == "overhaul-terminal-dialog-input")
                                ObserveKytonTerminalDialogInput(game);
                            if (!_kytonSharedStartupMode())
                                throw new KytonProfileWorldRefused("shared native context admission");
                            bool complete = KytonCleanupControl == "overhaul-startup-input" ||
                                KytonCleanupControl == "overhaul-startup-expiry"
                                ? ObserveKytonSharedStartupInput(game, () => PollSprint25NativeReview())
                                : PollSprint25NativeReview();
                            if (complete) BeginSummoningProfileReset();
                            return;
                        }
                        if (_kytonComparisonMode != null && reviewPhase != ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase)
                        {
                            // Start these phases directly in their admitted Default mode.
                            // The generic startup's IsPaused=true queues a different mode.
                            WriteLifecycleStage("summoning-profile-native-mechanics-start");
                            _summoningProfileStage = 4;
                            if (PollSprint25NativeReview(skipInitialManualPulse: true)) BeginSummoningProfileReset();
                            return;
                        }
                    }
                    game.IsPaused = true;
                    WriteLifecycleStage("summoning-profile-native-mechanics-start");
                    if (_request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint22NativeReview ||
                        _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint23NativeReview ||
                        _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint24NativeReview ||
                        _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint25NativeReview ||
                        (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprint32Review || IsSprints30And31Review || IsSummonCleanup2Review))
                    { _summoningProfileStage=4; return; }
                    _summoningProfileResult = _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableAlternateSummoningPlayerPaths
                        ? RunAlternateSummoningPlayerPaths()
                        : _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableInheritedTemplateCasts
                        ? RunInheritedTemplateCasts()
                        : RunDisposableExpandedSummoning(false);
                    BeginSummoningProfileReset();
                    return;
                }
                if (_summoningProfileStage == 4)
                {
                    if (_summoningProfileClock.Elapsed.TotalSeconds >= _request.TimeoutSeconds)
                        throw new TimeoutException("Expanded Summoning native review exceeded its declared scenario deadline.");
                    bool complete = (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprint32Review || IsSprints30And31Review || IsSummonCleanup2Review)
                        ? PollSprint25NativeReview()
                        : _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint25NativeReview
                        ? PollSprint25NativeReview()
                        : _request.Scenario == RuntimeTestScenarioCatalog
                            .DisposableExpandedSummoningSprint24NativeReview
                        ? PollSprint24NativeReview()
                        : _request.Scenario == RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint23NativeReview
                            ? PollSprint23NativeReview()
                            : PollSprint22NativeReview();
                    if (complete) BeginSummoningProfileReset();
                    return;
                }
                if (_summoningProfileStage == 2)
                {
                    bool idle = !LoadingProcess.Instance.IsLoadingInProcess &&
                        game.CurrentlyLoadedArea == null && game.State.LoadedAreaState == null &&
                        !game.State.Units.All.Any() && game.Player.PartyCharacters.Count == 0 &&
                        !game.Player.CrossSceneState.AllEntityData.Any() && game.Player.MainCharacter.Value == null &&
                        game.UI.MainMenu != null && EventBus.IsGloballySubscribed(game.UI.MainMenu);
                    if (!idle && _summoningProfileClock.Elapsed.TotalSeconds < _request.TimeoutSeconds) return;
                    FinishSummoningNativeProfile(idle);
                }
            }
            catch (Exception exception)
            {
                _summoningProfileFailure = (_summoningProfileFailure ?? "") + "\n" + exception;
                if (_summoningProfileStage == 1 || _summoningProfileStage == 3 || _summoningProfileStage == 4 || _summoningProfileStage==6)
                {
                    try
                    {
                        if (_request.Scenario == RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint25NativeReview ||
                            (_request.Scenario == RuntimeTestScenarioCatalog.DisposableExpandedSummoningSprint26NativeReview || IsSprint27Review || IsSprint28Review || IsSprint29Review || IsSprint32Review || IsSprints30And31Review || IsSummonCleanup2Review))
                            CleanupSprint25NativeReview();
                        else if (_request.Scenario == RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint24NativeReview)
                            CleanupSprint24NativeReview();
                        else if (_request.Scenario == RuntimeTestScenarioCatalog
                                .DisposableExpandedSummoningSprint23NativeReview)
                            CleanupSprint23NativeReview();
                        else CleanupSprint22NativeReview();
                        BeginSummoningProfileReset();
                        return;
                    }
                    catch (Exception resetFailure) { _summoningProfileFailure += "\nreset: " + resetFailure; }
                }
                FinishSummoningNativeProfile(false);
            }
        }

        private void StartSummoningProfileMenuEntry()
        {
            _summoningProfileStage=3;
            var game = Game.Instance;
            var player = game.Player;
            var preset = _summoningProfilePreset;
            object token = _kytonProfileRequiresOwnedWorld ? (_kytonEntryToken = new object()) : null;
            if (token != null)
            {
                _kytonEntryClock = _summoningProfileClock;
                // The boundary controls admit their bounded budget once, at entry.
                bool bounded = KytonHoldsNativeEntry || KytonHoldsMenuCallback || KytonCleanupControl == "entry-handoff-deadline" ||
                    KytonCleanupControl == "entry-waiter-expiry" || KytonCleanupControl == "delayed-dispatch-replacement";
                _kytonEntryDeadline = bounded ? Math.Min(6, _request.TimeoutSeconds) : _request.TimeoutSeconds;
                _summoningProfileEvidence["admittedEntryDeadline"] = _kytonEntryDeadline;
                if (KytonHoldsNativeEntry || KytonHoldsMenuCallback || KytonCleanupControl == "entry-waiter-expiry" ||
                    KytonCleanupControl == "entry-terminal-marker-failure" ||
                    KytonCleanupControl == "entry-finalization-write-failure")
                    _kytonLateLoadObservation = new KytonLateNativeLoadObservation(game, _request.RunId);
                if (KytonCleanupControl == "entry-menu-replacement")
                {
                    RunKytonSurvivingMenuControl(token, game, player, preset);
                    return;
                }
                if (KytonCleanupControl == "entry-menu-abort" || KytonCleanupControl == "entry-finalization-write-failure" ||
                    KytonCleanupControl == "entry-terminal-marker-failure" || KytonCleanupControl == "entry-summary-write-failure" ||
                    KytonCleanupControl == "entry-occupied-summary")
                {
                    Action complete = () => CompleteKytonEntry(() => TryDispatchKytonLoad(token, game, player, preset,
                        () =>
                        {
                            if (KytonCleanupControl == "entry-occupied-summary")
                            {
                                string summary = Path.Combine(_request.EvidenceDirectory, "runtime-summary.txt");
                                using (var stream = new FileStream(summary, FileMode.CreateNew, FileAccess.Write))
                                using (var writer = new StreamWriter(stream))
                                    writer.Write("Kyton pre-existing summary control sentinel");
                            }
                            throw new InvalidOperationException("Controlled native observer setup failure before LoadNewGame.");
                        }));
                    if (_kytonLateLoadObservation != null) _kytonHeldEntryCompletion = complete;
                    complete();
                    return;
                }
            }
            Action beginNativeEntry = () => {
                if (token != null)
                {
                    if (KytonEntryClosed) return;
                    if (!OwnsKytonEntry(token, game, player, preset))
                    {
                        RefuseKytonEntry("native menu entry");
                        return;
                    }
                }
                _summoningProfileEntryCallback=true;
                _summoningProfileEvidence["baseEntryCallback"]=true;
                Action completion = token == null
                    ? (Action)(() =>
                    {
                        _summoningProfileStage = 1;
                        _summoningProfileClock.Restart();
                        Game.Instance.LoadNewGame(_summoningProfilePreset, null);
                        WriteLifecycleStage("summoning-profile-native-area-load-start");
                    })
                    : () => CompleteKytonEntry(() =>
                    {
                        if (!OwnsKytonEntry(token, game, player, preset)) return false;
                        if (KytonCleanupControl == "delayed-dispatch-replacement")
                        {
                            RunKytonDelayedDispatchControl(token, game, player, preset);
                            return true;
                        }
                        return TryDispatchKytonLoad(token, game, player, preset,
                            KytonCleanupControl == "entry-handoff-deadline" ? (Action)WaitForKytonHandoffDeadline : null);
                    });
                var waiter = AwaitSummoningProfileBaseScene(token);
                if (token != null && KytonCleanupControl == "entry-waiter-expiry") _kytonHeldBaseWaiter = waiter;
                Action delivery = token != null && KytonHoldsNativeEntry
                    ? (Action)(() => ObserveKytonEntryAfterTerminal(completion, nativeDelivery: true))
                    : completion;
                LoadingProcess.Instance.StartLoadingProcess(waiter, delivery, LoadingProcessTag.None, 0f);
                if (token != null && KytonHoldsNativeEntry) _kytonNativeCompletionRegistered = true;
            };
            _summoningProfileMenu.EnterGame(() =>
            {
                if (token == null || !KytonHoldsMenuCallback || KytonEntryClosed)
                {
                    beginNativeEntry();
                    return;
                }
                _kytonHeldEntryCompletion = beginNativeEntry;
                _kytonMenuCallbackHeld = true;
                // Keep the disposable menu transition in native loading while
                // holding the runner's actual menu callback before registration.
                LoadingProcess.Instance.StartLoadingProcess(WaitForKytonMenuCallbackRelease(), () => { },
                    LoadingProcessTag.None, 0f);
            });
            WriteLifecycleStage("summoning-profile-native-base-entry-start");
        }

        private void CompleteKytonEntry(Func<bool> complete)
        {
            if (KytonEntryClosed) return;
            _kytonEntryCompletionsAdmitted++;
            try
            {
                if (!complete()) RefuseKytonEntry("delayed new-game dispatch");
            }
            catch (Exception error)
            {
                _summoningProfileFailure = error.ToString();
                if (_kytonProfileLoadDispatched)
                {
                    try
                    {
                        BeginSummoningProfileReset();
                        return;
                    }
                    catch (Exception reset) { _summoningProfileFailure += "\nreset: " + reset; }
                }
                FinishSummoningNativeProfile(false);
            }
        }

        private bool TryDispatchKytonLoad(object token, Game game, Player player, BlueprintAreaPreset preset,
            Action beforeNativeCall = null)
        {
            if (!OwnsKytonEntry(token, game, player, preset)) return false;
            _summoningProfileEvidence["entryDeadlineBeforeObserverSetup"] = _kytonEntryDeadline;
            _summoningProfileEvidence["entryElapsedBeforeObserverSetup"] = _kytonEntryClock.Elapsed.TotalSeconds;
            bool dispatched = _summoningProfileScenes.DispatchKytonLoad(game, preset, () =>
            {
                beforeNativeCall?.Invoke();
                _summoningProfileEvidence["entryDeadlineAtHandoff"] = _kytonEntryDeadline;
                _summoningProfileEvidence["entryElapsedAtHandoff"] = _kytonEntryClock.Elapsed.TotalSeconds;
                if (!OwnsKytonEntry(token, game, player, preset)) return false;
                _kytonEntryToken = null;
                _kytonProfileLoadGame = game;
                _summoningProfileStage = 1;
                _summoningProfileClock = Stopwatch.StartNew();
                _kytonProfileLoadDispatched = true;
                return true;
            });
            if (dispatched) WriteLifecycleStage("summoning-profile-native-area-load-start");
            return dispatched;
        }

        private void WaitForKytonHandoffDeadline()
        {
            var remaining = TimeSpan.FromSeconds(_kytonEntryDeadline - _kytonEntryClock.Elapsed.TotalSeconds);
            if (remaining > TimeSpan.Zero) System.Threading.Thread.Sleep(remaining + TimeSpan.FromMilliseconds(40));
        }

        private bool KytonHoldsNativeEntry => KytonCleanupControl == "entry-poll-expiry" ||
            KytonCleanupControl == "entry-late-receipt-write-failure";

        private bool KytonHoldsMenuCallback => KytonCleanupControl == "entry-before-loader-registration-expiry";

        private IEnumerator<object> WaitForKytonMenuCallbackRelease()
        {
            while (_kytonHeldEntryCompletion != null && _kytonLateLoadObservation != null) yield return null;
        }

        private void ObserveKytonEntryOnNextUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
        {
            if (_kytonLateLoadObservation != null && _kytonNativeCompletionRegistered &&
                _kytonLateDeliveryWindow.Elapsed.TotalSeconds < 3) return;
            modEntry.OnUpdate -= ObserveKytonEntryOnNextUpdate;
            var late = _kytonHeldEntryCompletion;
            _kytonHeldEntryCompletion = null;
            ObserveKytonEntryAfterTerminal(late, nativeDelivery: false);
        }

        private void ObserveKytonEntryAfterTerminal(Action late, bool nativeDelivery)
        {
            var loads = _kytonLateLoadObservation;
            if (loads == null) return;
            _kytonLateLoadObservation = null;
            _context.ModEntry.OnUpdate -= ObserveKytonEntryOnNextUpdate;
            var waiter = _kytonHeldBaseWaiter;
            _kytonHeldBaseWaiter = null;
            var errors = new List<string>();
            void Observe(string operation, Action step)
            {
                try { step(); }
                catch (Exception failure) { errors.Add(operation + ": " + failure); }
            }
            var receipt = new JObject {
                ["control"] = KytonCleanupControl,
                ["expiryPollReturnedBeforeDelivery"] = _kytonExpiryPollReturned,
                ["deliveredByNativeLoadingProcess"] = nativeDelivery,
                ["finalizerReturnedBeforeDelivery"] = !_kytonFinalizing,
                ["terminalResultFlushedBeforeReplay"] = _kytonResultDelivered,
                ["fallbackResultFlushedBeforeReplay"] = _kytonFallbackDelivered,
                ["terminalAttemptsBeforeReplay"] = _kytonTerminalAttempts,
                ["productionGuardsReleasedBeforeReplay"] = (_summoningProfileScenes?.Removed ?? false) &&
                    (_summoningProfileSaveGuard?.Removed ?? false),
                ["registeredWaiterHeld"] = _kytonBaseWaiterHeld,
                ["completionWasOutstanding"] = late != null,
                ["nativeCompletionRegisteredBeforeDelivery"] = _kytonNativeCompletionRegistered,
                ["menuCallbackHeldBeforeRegistration"] = _kytonMenuCallbackHeld,
                ["nativeLoadsBeforeReplay"] = loads.Entries,
                ["entryCompletionsBeforeReplay"] = _kytonEntryCompletionsAdmitted };
            Observe("waiter replay", () =>
            {
                if (waiter == null) return;
                string stageEvidence = _summoningProfileEvidence.ToString(Newtonsoft.Json.Formatting.None);
                receipt["waiterRetired"] = !waiter.MoveNext();
                receipt["evidenceUnchangedByWaiter"] =
                    stageEvidence == _summoningProfileEvidence.ToString(Newtonsoft.Json.Formatting.None);
            });
            string resultPath = Path.Combine(_request.EvidenceDirectory, "runtime-result.json");
            byte[] resultBefore = null;
            Observe("read terminal result before delivery", () => resultBefore = File.ReadAllBytes(resultPath));
            if (KytonHoldsNativeEntry && !nativeDelivery)
                errors.Add(_kytonNativeCompletionRegistered
                    ? "Registered native delivery did not arrive before bounded observer settlement."
                    : "Native delivery was never registered before expiry.");
            Observe("completion delivery", () => late?.Invoke());
            receipt["nativeCompletionRegisteredAfterDelivery"] = _kytonNativeCompletionRegistered;
            receipt["nativeLoadsAfterReplay"] = loads.Entries;
            receipt["entryCompletionsAfterReplay"] = _kytonEntryCompletionsAdmitted;
            receipt["terminalAttemptsAfterReplay"] = _kytonTerminalAttempts;
            Observe("late native observer release", loads.Dispose);
            receipt["lateNativeObserverReleased"] = loads.Removed;
            Observe("verify unchanged terminal result", () => receipt["terminalBytesUnchanged"] =
                resultBefore != null && File.ReadAllBytes(resultPath).SequenceEqual(resultBefore));
            string path = Path.Combine(_request.EvidenceDirectory, "kyton-late-entry.json");
            Observe("late entry receipt", () =>
            {
                bool obstruct = KytonCleanupControl == "entry-late-receipt-write-failure";
                if (obstruct)
                {
                    if (File.Exists(path) || Directory.Exists(path))
                        throw new InvalidOperationException("The late receipt control requires an unused path.");
                    Directory.CreateDirectory(path);
                    receipt["obstructedReceiptLeaf"] = Path.GetFileName(path);
                    receipt["obstructionPresentBeforeWrite"] = Directory.Exists(path);
                }
                try { RuntimeTestResultWriter.WriteAtomic(path, receipt.ToString(Newtonsoft.Json.Formatting.Indented)); }
                finally { if (obstruct) Directory.Delete(path); }
            });
            if (errors.Count != 0)
            {
                receipt["observationErrors"] = new JArray(errors);
                Observe("late entry error receipt", () => RuntimeTestResultWriter.WriteAtomic(
                    Path.Combine(_request.EvidenceDirectory, "kyton-late-entry-error.json"),
                    receipt.ToString(Newtonsoft.Json.Formatting.Indented)));
                _context.Logger.Info("runtime-test", "kyton.late-entry-observation-failed", string.Join("\n", errors));
            }
            if (_kytonResultDelivered && _request.ExitAfterCompletion) Application.Quit();
        }

        private sealed class KytonLateNativeLoadObservation : IDisposable
        {
            private static KytonLateNativeLoadObservation _active;
            private readonly Game _game;
            private readonly HarmonyInstance _hook;
            private readonly MethodInfo _method;
            internal int Entries { get; private set; }
            internal bool Removed { get; private set; }

            internal KytonLateNativeLoadObservation(Game game, string runId)
            {
                if (_active != null) throw new InvalidOperationException("A late native-entry observer is already installed.");
                _game = game;
                _hook = HarmonyInstance.Create("kmg.kyton.late-entry." + runId);
                _method = typeof(Game).GetMethod(nameof(Game.LoadNewGame), new[] { typeof(BlueprintAreaPreset), typeof(SaveInfo) });
                try
                {
                    _hook.Patch(_method, new HarmonyMethod(typeof(KytonLateNativeLoadObservation).GetMethod(nameof(Observe),
                        BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    _active = this;
                }
                catch { Dispose(); throw; }
            }

            private static void Observe(Game __instance)
            {
                if (_active != null && ReferenceEquals(_active._game, __instance)) _active.Entries++;
            }

            public void Dispose()
            {
                try { _hook.Unpatch(_method, HarmonyPatchType.Prefix, _hook.Id); }
                finally
                {
                    if (ReferenceEquals(this, _active)) _active = null;
                    Removed = !(_hook.GetPatchInfo(_method)?.Prefixes.Any(patch => patch.owner == _hook.Id) ?? false);
                }
            }
        }

        private void RunKytonSurvivingMenuControl(object token, Game game, Player original, BlueprintAreaPreset preset)
        {
            var state = game.State;
            var replacement = new Player();
            try
            {
                CompleteKytonEntry(() => TryDispatchKytonLoad(token, game, original, preset, () =>
                {
                    state.PlayerState = replacement;
                    _kytonReplacementPlayerCurrent = () => ReferenceEquals(game.Player, replacement);
                    _summoningProfileEvidence["distinctPlayerWithSurvivingMenu"] =
                        ReferenceEquals(game.Player, replacement) && replacement.MainCharacter.Value == null &&
                        (_kytonIntakeMenuCurrent?.Invoke() ?? false);
                }));
            }
            finally
            {
                // Remove only the control's substitution, after normal terminal cleanup.
                if (ReferenceEquals(state.PlayerState, replacement)) state.PlayerState = original;
            }
        }

        private void RefuseKytonEntry(string boundary)
        {
            if (_summoningProfileStage != 3 || _kytonProfileLoadDispatched) return;
            _kytonEntryToken = null;
            _summoningProfileFailure = new KytonProfileWorldRefused(boundary).Message;
            FinishSummoningNativeProfile(false);
        }

        private IEnumerator<object> AwaitSummoningProfileBaseScene(object token)
        {
            while (true)
            {
                if (token != null)
                {
                    if (!KytonEntryAlive(token)) yield break;
                    // Stage three owns the terminal expiry decision for Kyton.
                    if (!KytonEntryTimeRemaining() || KytonCleanupControl == "entry-waiter-expiry")
                    {
                        if (KytonCleanupControl == "entry-waiter-expiry") _kytonBaseWaiterHeld = true;
                        yield return null;
                        continue;
                    }
                }
                var scene = SceneManager.GetSceneByName(SceneName.BaseMechanics);
                bool ready = ExpandedSummoningNativeProfilePolicy.ReadyForWorldLoad(
                    _summoningProfileEntryCallback, scene.IsValid() && scene.isLoaded,
                    LoadingProcess.Instance.IsLoadingInProcess);
                _summoningProfileEvidence["baseRegisteredBeforeWorldLoad"] = scene.IsValid() && scene.isLoaded;
                _summoningProfileEvidence["baseSceneHandleBeforeWorldLoad"] = scene.handle;
                _summoningProfileEvidence["nativeLoadingOwnsEntry"] = LoadingProcess.Instance.IsLoadingInProcess;
                if (ready)
                {
                    if (token == null || !KytonHoldsNativeEntry) yield break;
                    // Hold the registered callback at the native boundary without
                    // releasing the LoadingProcess while the Stage 3 poll waits.
                    _summoningProfileEvidence["baseReadyWhileCompletionHeld"] = true;
                }
                if (token == null && _summoningProfileClock.Elapsed.TotalSeconds >= _request.TimeoutSeconds)
                    throw new TimeoutException("Native base scene/entry loader ownership was not established.");
                yield return null;
            }
        }

        private void BeginSummoningProfileReset()
        {
            if (_kytonDeferredModeFixture != null || _kytonNativeDefaultRecovery != null ||
                _kytonQueuedRetirement != null || _kytonReleaseControlUi != null)
            {
                WaitForKytonProfileContext();
                return;
            }
            if(_cleanup2OriginalController.HasValue && !_cleanup2ConsoleRestored)
            {
                _summoningProfileStage=5;_summoningProfileClock.Restart();
                WriteLifecycleStage("summoning-profile-native-console-loading-restoration");
                return;
            }
            ResetSummoningProfileNativeWorld();
        }
        private void WaitForKytonProfileContext()
        {
            _kytonResetPending = _kytonProfileLoadDispatched;
            _kytonRecoveryDeadline = KytonCleanupControl == "overhaul-startup-expiry"
                ? Math.Min(_request.TimeoutSeconds, _summoningProfileClock.Elapsed.TotalSeconds + 1.5)
                : KytonCleanupControl == "overhaul-idle-dialog-intake" ||
                    KytonCleanupControl == "overhaul-terminal-dialog-input"
                ? Math.Min(_request.TimeoutSeconds, _summoningProfileClock.Elapsed.TotalSeconds + 3)
                : _request.TimeoutSeconds;
            _summoningProfileStage = 7;
            WriteLifecycleStage("kyton-native-mode-recovery");
        }

        private void ResetSummoningProfileNativeWorld()
        {
            if (TryResetSummoningProfileNativeWorld()) return;
            if (_kytonUnverifiedFixtures.Count != 0 && _kytonDeferredModeFixture == null)
            {
                _summoningProfileFailure += "\nNative world reset refused because fixture restoration remains unverified.";
                FinishSummoningNativeProfile(false);
                return;
            }
            if (_kytonProfileResetContext != null)
            {
                WaitForKytonProfileContext();
                return;
            }
            if (_kytonProfileLoadDispatched)
                _summoningProfileFailure += "\nNative world reset refused because the admitted Kyton world is no longer current.";
            FinishSummoningNativeProfile(false);
        }

        private bool TryResetSummoningProfileNativeWorld()
        {
            if (_kytonProfileRequiresOwnedWorld && (_kytonDeferredModeFixture != null ||
                _kytonNativeDefaultRecovery != null || _kytonQueuedRetirement != null ||
                _kytonUnverifiedFixtures.Count != 0 || _kytonReleaseControlUi != null ||
                _kytonReleaseResidualMarkObserver != null || _kytonReleasePlacementAcquisition != null ||
                !TryIdentifyKytonProfileWorld(Game.Instance) ||
                !(_kytonProfileResetContext?.Invoke() ?? false) || !CheckKytonPreResetCensus()))
            {
                _kytonResetPending = _kytonProfileLoadDispatched;
                return false;
            }
            _summoningProfileStage = 2;
            _summoningProfileClock.Restart();
            // Native teardown owns the entire fresh, unsaved first-level world.
            // The mechanics case already retires its exact units/resources.
            Game.Instance.ResetToMainMenu();
            _kytonResetPending = false;
            WriteLifecycleStage("summoning-profile-native-reset-start");
            return true;
        }

        private void FinishSummoningNativeProfile(bool emptyWorldRestored)
        {
            if (_kytonProfileRequiresOwnedWorld)
            {
                FinishKytonNativeProfile(emptyWorldRestored);
                return;
            }
            _summoningProfileStage = -1;
            emptyWorldRestored=emptyWorldRestored && Cleanup2ConsoleRestorationExact();
            if (_summoningProfileResult == null)
                _summoningProfileResult = CreateResult(RuntimeTestStatuses.Fail, null, _summoningProfileFailure);
            try
            {
                if (_summoningProfileMenuDetached && ReferenceEquals(Game.Instance.UI.MainMenu, _summoningProfileMenu) &&
                    !EventBus.IsGloballySubscribed(_summoningProfileMenu)) EventBus.Subscribe(_summoningProfileMenu);
                _summoningProfileMenuDetached = false;
                if (_summoningProfileActor != null) UnityEngine.Object.Destroy(_summoningProfileActor);
                if (_summoningProfilePreset != null) UnityEngine.Object.Destroy(_summoningProfilePreset);
                _summoningProfileEvidence["retainedPresetAfterWorldInterruption"] = false;
            }
            finally
            {
                _summoningProfileScenes?.Dispose();
                _summoningProfileSaveGuard?.Dispose();
            }
            bool guarded = _summoningProfileSaveGuard != null && _summoningProfileSaveGuard.Removed &&
                _summoningProfileSaveGuard.Blocked == 0;
            bool sceneObserverRemoved = _summoningProfileScenes != null && _summoningProfileScenes.Removed;
            _summoningProfileResult.Assertions.Add(Assertion("expanded-summoning-native-profile-restored",
                "native empty world restored; no save load/write/delete attempted; guards released",
                "emptyWorld=" + emptyWorldRestored + ";blocked=" + _summoningProfileSaveGuard?.Blocked +
                    ";guardRemoved=" + _summoningProfileSaveGuard?.Removed,
                emptyWorldRestored && guarded && sceneObserverRemoved, "native LoadNewGame/ResetToMainMenu with request-owned preset and independent save/load guard"));
            if (_summoningProfileFailure != null)
                _summoningProfileResult.Assertions.Add(Assertion("expanded-summoning-native-profile-execution",
                    "no fixture exception", "failure", false, _summoningProfileFailure));
            _summoningProfileEvidence["emptyWorldRestored"] = emptyWorldRestored;
            _summoningProfileEvidence["blockedSaveOrLoadAttempts"] = _summoningProfileSaveGuard?.Blocked;
            _summoningProfileEvidence["guardRemoved"] = _summoningProfileSaveGuard?.Removed;
            _summoningProfileEvidence["sceneObserverRemoved"] = sceneObserverRemoved;
            _summoningProfileEvidence["sceneHistory"] = _summoningProfileScenes?.Events;
            _summoningProfileEvidence["exception"] = _summoningProfileFailure;
            string report = Path.Combine(_request.EvidenceDirectory, "expanded-summoning-native-profile.json");
            File.WriteAllText(report, BoundaryObservationPolicy.Serialize(_summoningProfileEvidence));
            _summoningProfileResult.EvidenceFiles.Add(report);
            _summoningProfileResult.Status = _summoningProfileResult.Assertions.All(row => row.Status == RuntimeTestStatuses.Pass)
                ? RuntimeTestStatuses.Pass : RuntimeTestStatuses.Fail;
            Complete(_summoningProfileResult);
        }

        private void FinishKytonNativeProfile(bool emptyWorldRestored)
        {
            if (_kytonFinalizing || _kytonTerminalAttempts != 0) return;
            _kytonFinalizing = true;
            _kytonEntryToken = null;
            _summoningProfileStage = -1;
            var errors = new List<string>();
            void Attempt(string resource, Action release)
            {
                try { release(); }
                catch (Exception error) { errors.Add(resource + ": " + error); }
            }

            try
            {
                bool preDispatch = !_kytonProfileLoadDispatched;
                Attempt("control-owned UI", () => TryReleaseKytonControlUi());
                Attempt("control-owned intake Dialog", () => _kytonReleaseIntakeDialogAtTerminal?.Invoke());
                Attempt("idle Dialog observer", () => _kytonReleaseIdleDialogObserver?.Invoke());
                Attempt("empty Dialog control hook", () => _kytonReleaseEmptyDialogHold?.Invoke());
                Attempt("lease push observers", () => _kytonReleaseLeasePushObservers?.Invoke());
                Attempt("cast advancement observers", () => _kytonReleaseCastObservers?.Invoke());
                Attempt("setup custody observer", () => _kytonReleaseSetupObserver?.Invoke());
                Attempt("placement grid control", () => _kytonReleasePlacementGrid?.Invoke());
                Attempt("placement acquisition postfix", () => _kytonReleasePlacementAcquisition?.Invoke());
                Attempt("queued actor disposal observer", () => _kytonReleaseActorDisposeObserver?.Invoke());
                Attempt("residual retirement observer", () => _kytonReleaseResidualRetirementObserver?.Invoke());
                Attempt("residual mark observer", () => _kytonReleaseResidualMarkObserver?.Invoke());
                Attempt("residual acquisition observers", () => _kytonReleaseResidualAcquisitionObservers?.Invoke());
                bool recoveryPending = _kytonResetPending || _kytonUnverifiedFixtures.Count != 0 || _kytonDeferredModeFixture != null ||
                    _kytonNativeDefaultRecovery != null || _kytonQueuedRetirement != null || _kytonReleaseControlUi != null ||
                    _kytonReleaseResidualMarkObserver != null || _kytonReleasePlacementAcquisition != null;
                bool mayRetirePreset = false;
                bool restored = false;
                Attempt("native restoration state", () =>
                {
                    // World identity gives us a positive live borrower, not retirement authority.
                    mayRetirePreset = !recoveryPending && (preDispatch || emptyWorldRestored);
                    restored = !recoveryPending && emptyWorldRestored && Cleanup2ConsoleRestorationExact();
                });
                _summoningProfileEvidence["kytonModeRecoveryPending"] = recoveryPending || _kytonReleaseResidualMarkObserver != null;
                _summoningProfileEvidence["kytonRecoveryErrors"] = new JArray(_kytonRecoveryErrors);
                _summoningProfileEvidence["unverifiedFixtureRestorations"] = new JArray(_kytonUnverifiedFixtures.Select(
                    fixture => fixture.CleanupReceipt == null ? new JObject { ["receiptMissing"] = true } : fixture.CleanupReceipt.DeepClone()));
                _summoningProfileEvidence["kytonResetPending"] = _kytonResetPending;
                _summoningProfileEvidence["kytonResetContextBound"] = _kytonProfileResetContext != null;

                Attempt("intake menu subscription", () =>
                {
                    bool sameMenu = _kytonIntakeMenuCurrent?.Invoke() ?? false;
                    if (_summoningProfileMenuDetached && sameMenu)
                    {
                        if (!EventBus.IsGloballySubscribed(_summoningProfileMenu))
                            EventBus.Subscribe(_summoningProfileMenu);
                        if (!EventBus.IsGloballySubscribed(_summoningProfileMenu))
                            throw new InvalidOperationException("The surviving admitted menu is still detached.");
                        _summoningProfileMenuDetached = false;
                    }
                    else if (_summoningProfileMenu == null)
                        _summoningProfileMenuDetached = false; // the native menu no longer exists
                    _summoningProfileEvidence["originalMenuSubscriptionRestored"] =
                        sameMenu && EventBus.IsGloballySubscribed(_summoningProfileMenu);
                    _summoningProfileEvidence["retainedIntakeMenuObligation"] = _summoningProfileMenuDetached;
                });
                if (mayRetirePreset)
                {
                    Attempt("private actor", () => RetireKytonEntryClone(_summoningProfileActor, preDispatch));
                    Attempt("private preset", () => RetireKytonEntryClone(_summoningProfilePreset, preDispatch));
                }
                if (preDispatch)
                    _summoningProfileEvidence["preDispatchResourcesRetired"] =
                        _summoningProfileActor == null && _summoningProfilePreset == null;

                Attempt("scene observer", () => _summoningProfileScenes?.Dispose());
                Attempt("save guard", () => _summoningProfileSaveGuard?.Dispose());

                if (_summoningProfileResult == null)
                    _summoningProfileResult = CreateResult(RuntimeTestStatuses.Fail, null, _summoningProfileFailure);
                if (_kytonReplacementPlayerCurrent != null)
                    _summoningProfileEvidence["replacementPlayerHeldThroughCleanup"] = _kytonReplacementPlayerCurrent();
                bool guarded = _summoningProfileSaveGuard != null && _summoningProfileSaveGuard.Removed &&
                    _summoningProfileSaveGuard.Blocked == 0;
                bool scenesRemoved = _summoningProfileScenes?.Removed ?? false;
                _summoningProfileEvidence["retainedPresetAfterWorldInterruption"] = !mayRetirePreset;
                _summoningProfileEvidence["emptyWorldRestored"] = restored;
                _summoningProfileEvidence["blockedSaveOrLoadAttempts"] = _summoningProfileSaveGuard?.Blocked;
                _summoningProfileEvidence["guardRemoved"] = _summoningProfileSaveGuard?.Removed;
                _summoningProfileEvidence["sceneObserverRemoved"] = scenesRemoved;
                _summoningProfileEvidence["ownedNativeLoadCalls"] = _summoningProfileScenes?.NativeNewGameCalls;
                _summoningProfileEvidence["observedOwnedAreaRoutine"] = _summoningProfileScenes?.ObservedKytonAreaRoutine;
                _summoningProfileEvidence["firstWorldObservationRefusal"] = _kytonObservationRefusal;
                _summoningProfileEvidence["sceneHistory"] = _summoningProfileScenes?.Events;
                _summoningProfileEvidence["exception"] = _summoningProfileFailure;
                _summoningProfileEvidence["cleanupErrors"] = new JArray(errors);
                _summoningProfileEvidence["terminalDeliveryAttempt"] = _kytonTerminalAttempts + 1;
                _summoningProfileResult.Assertions.Add(Assertion("expanded-summoning-native-profile-restored",
                    "native empty world restored; no save load/write/delete attempted; guards released",
                    "emptyWorld=" + restored + ";blocked=" + _summoningProfileSaveGuard?.Blocked +
                        ";guardRemoved=" + _summoningProfileSaveGuard?.Removed + ";sceneObserverRemoved=" + scenesRemoved,
                    restored && guarded && scenesRemoved && !_summoningProfileMenuDetached,
                    "native LoadNewGame/ResetToMainMenu with request-owned preset and independent save/load guard"));
                if (_summoningProfileFailure != null)
                    _summoningProfileResult.Assertions.Add(Assertion("expanded-summoning-native-profile-execution",
                        "no fixture exception", "failure", false, _summoningProfileFailure));

                string report = Path.Combine(_request.EvidenceDirectory, "expanded-summoning-native-profile.json");
                Attempt("native profile evidence", () => WriteKytonProfileEvidence(report));
                if (errors.Count != 0)
                {
                    _summoningProfileEvidence["cleanupErrors"] = new JArray(errors);
                    _summoningProfileResult.Assertions.Add(Assertion("kyton-terminal-cleanup",
                        "request resources and separate profile evidence settle", "failure", false,
                        _summoningProfileEvidence.ToString(Newtonsoft.Json.Formatting.None)));
                }
                _summoningProfileResult.Status = _summoningProfileResult.Assertions.All(row => row.Status == RuntimeTestStatuses.Pass)
                    ? RuntimeTestStatuses.Pass : RuntimeTestStatuses.Fail;
                _kytonTerminalAttempts++;
                string marker = Path.Combine(_request.EvidenceDirectory, "runtime-stage-final-result-flushed.json");
                bool summaryControl = KytonCleanupControl == "entry-summary-write-failure" ||
                    KytonCleanupControl == "entry-occupied-summary";
                string obstructed = KytonCleanupControl == "entry-terminal-marker-failure" ? marker :
                    summaryControl ? Path.Combine(_request.EvidenceDirectory, "runtime-summary.txt") : null;
                if (obstructed == null) Complete(_summoningProfileResult);
                else RunKytonTerminalWriteControl(obstructed, summaryControl);
                if (_kytonAfterTerminalFrame != null)
                {
                    int frame = Time.frameCount;
                    void ObserveNextFrame(UnityModManager.ModEntry entry, float delta)
                    {
                        if (Time.frameCount <= frame) return;
                        _context.ModEntry.OnUpdate -= ObserveNextFrame;
                        var observe = _kytonAfterTerminalFrame;
                        _kytonAfterTerminalFrame = null;
                        try { observe(); }
                        finally { if (_request.ExitAfterCompletion) Application.Quit(); }
                    }
                    _context.ModEntry.OnUpdate += ObserveNextFrame;
                }
                if (_kytonLateLoadObservation != null)
                {
                    _kytonLateDeliveryWindow = Stopwatch.StartNew();
                    _context.ModEntry.OnUpdate += ObserveKytonEntryOnNextUpdate;
                }
            }
            finally { _kytonFinalizing = false; }
        }

        private void RunKytonTerminalWriteControl(string obstructed, bool summaryControl)
        {
            string resultPath = Path.Combine(_request.EvidenceDirectory, "runtime-result.json");
            bool unusedResult = !File.Exists(resultPath) && !Directory.Exists(resultPath);
            bool ownsObstruction = false;
            Exception setupFailure = null;
            byte[] existingSummary = null;
            try
            {
                if (File.Exists(obstructed) || Directory.Exists(obstructed))
                {
                    if (summaryControl && File.Exists(obstructed)) existingSummary = File.ReadAllBytes(obstructed);
                    throw new IOException("Terminal write control could not acquire the occupied " + Path.GetFileName(obstructed) + ".");
                }
                Directory.CreateDirectory(obstructed);
                ownsObstruction = true;
            }
            catch (Exception error) { setupFailure = error; }
            try
            {
                Complete(_summoningProfileResult, setupFailure, preserveSummary: summaryControl && setupFailure != null);
                try
                {
                    var receipt = new JObject {
                        ["obstructedLeaf"] = Path.GetFileName(obstructed),
                        ["obstructionHeldThroughPublication"] = ownsObstruction && Directory.Exists(obstructed),
                        ["setupFailure"] = setupFailure?.Message,
                        ["occupiedSummaryPreserved"] = existingSummary != null && File.Exists(obstructed) &&
                            File.ReadAllBytes(obstructed).SequenceEqual(existingSummary),
                        ["resultWasAbsent"] = unusedResult,
                        ["structuredResultPresent"] = File.Exists(resultPath),
                        ["fallbackResultFlushed"] = _kytonFallbackDelivered,
                        ["normalResultFlushed"] = _kytonResultDelivered,
                        ["terminalAttempts"] = _kytonTerminalAttempts };
                    RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, "kyton-terminal-write-control.json"),
                        receipt.ToString(Newtonsoft.Json.Formatting.Indented));
                }
                catch (Exception error)
                {
                    _context.Logger.Info("runtime-test", "kyton.terminal-write-observation-failed", error.ToString());
                }
            }
            finally
            {
                if (ownsObstruction)
                {
                    try { Directory.Delete(obstructed); }
                    catch (Exception error)
                    {
                        _context.Logger.Info("runtime-test", "kyton.terminal-write-obstruction-release-failed", error.ToString());
                    }
                }
            }
        }

        private void WriteKytonProfileEvidence(string report)
        {
            bool obstruct = KytonCleanupControl == "entry-finalization-write-failure";
            if (obstruct)
            {
                if (File.Exists(report) || Directory.Exists(report))
                    throw new InvalidOperationException("The bounded profile evidence control needs an unused destination.");
                Directory.CreateDirectory(report);
            }
            try
            {
                File.WriteAllText(report, BoundaryObservationPolicy.Serialize(_summoningProfileEvidence));
                _summoningProfileResult.EvidenceFiles.Add(report);
            }
            finally { if (obstruct) Directory.Delete(report); }
        }

        private static void RetireKytonEntryClone(UnityEngine.Object clone, bool immediate)
        {
            if (clone == null) return;
            if (immediate) UnityEngine.Object.DestroyImmediate(clone);
            else UnityEngine.Object.Destroy(clone);
        }

        // Read-only, request-local diagnostics. Record the native caller and
        // actual scene handles without changing any load/unload decision.
        private sealed class SummoningProfileSceneObservation : IDisposable
        {
            private static SummoningProfileSceneObservation _active;
            private readonly HarmonyInstance _harmony;
            internal readonly JArray Events = new JArray();
            internal bool Removed;
            private BlueprintAreaPreset _dispatchPreset;
            private SceneLoader _dispatchLoader;
            private IEnumerator<object> _kytonAreaRoutine;
            private FieldInfo _kytonAreaField;
            internal int NativeNewGameCalls { get; private set; }
            internal bool ObservedKytonAreaRoutine => _kytonAreaRoutine != null;
            internal AreaPersistentState InstalledKytonArea =>
                _kytonAreaRoutine == null ? null : (AreaPersistentState)_kytonAreaField.GetValue(_kytonAreaRoutine);

            internal SummoningProfileSceneObservation(string runId, bool observeKytonLoad)
            {
                if (_active != null) throw new InvalidOperationException("Native scene observer already owned.");
                _harmony = HarmonyInstance.Create("kmg.summoning.profile.scene." + runId);
                _active = this;
                try
                {
                    foreach (string method in new[] { "LoadScene", "LoadSceneAsync", "UnloadSceneAsync" })
                        _harmony.Patch(typeof(BundledSceneLoader).GetMethod(method, BindingFlags.Public | BindingFlags.Static),
                            new HarmonyMethod(typeof(SummoningProfileSceneObservation).GetMethod(nameof(LoaderCall), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    _harmony.Patch(typeof(Game).GetMethod("ResetToMainMenu", BindingFlags.Public | BindingFlags.Instance),
                        new HarmonyMethod(typeof(SummoningProfileSceneObservation).GetMethod(nameof(ResetCall), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    if (observeKytonLoad)
                        _harmony.Patch(typeof(Game).GetMethod(nameof(Game.LoadNewGame),
                            new[] { typeof(BlueprintAreaPreset), typeof(SaveInfo) }),
                            new HarmonyMethod(typeof(SummoningProfileSceneObservation).GetMethod(nameof(NewGameCall),
                                BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    SceneManager.sceneLoaded += Loaded;
                    SceneManager.sceneUnloaded += Unloaded;
                    Record("observer-start", null, null);
                }
                catch { Dispose(); throw; }
            }
            internal bool DispatchKytonLoad(Game game, BlueprintAreaPreset preset, Func<bool> admitNativeHandoff)
            {
                var factory = typeof(SceneLoader).GetMethod("LoadAreaCoroutine", BindingFlags.Public | BindingFlags.Instance);
                var body = factory?.GetCustomAttribute<System.Runtime.CompilerServices.IteratorStateMachineAttribute>()?.StateMachineType;
                _kytonAreaField = body?.GetField("<state>5__3", BindingFlags.NonPublic | BindingFlags.Instance);
                _dispatchLoader = (SceneLoader)typeof(Game).GetField("m_SceneLoader",
                    BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(game);
                if (factory == null || _kytonAreaField?.FieldType != typeof(AreaPersistentState) || _dispatchLoader == null)
                    throw new InvalidOperationException("The pinned native area load observation is unavailable.");
                _dispatchPreset = preset;
                try
                {
                    _harmony.Patch(factory, null,
                        new HarmonyMethod(typeof(SummoningProfileSceneObservation).GetMethod(nameof(ObserveKytonAreaRoutine),
                            BindingFlags.NonPublic | BindingFlags.Static)), null);
                    if (!admitNativeHandoff()) return false;
                    game.LoadNewGame(preset, null);
                    if (_kytonAreaRoutine == null)
                        throw new InvalidOperationException("The exact native preset did not schedule its expected area coroutine.");
                    return true;
                }
                finally
                {
                    _dispatchPreset = null;
                    _dispatchLoader = null;
                    _harmony.Unpatch(factory, HarmonyPatchType.Postfix, _harmony.Id);
                }
            }

            private static void NewGameCall()
            { if (_active != null) _active.NativeNewGameCalls++; }

            private static void ObserveKytonAreaRoutine(SceneLoader __instance, BlueprintArea area,
                BlueprintAreaEnterPoint enterPoint, IEnumerator<object> __result)
            {
                var observer = _active;
                if (observer?._dispatchPreset == null || !ReferenceEquals(observer._dispatchLoader, __instance) ||
                    !ReferenceEquals(observer._dispatchPreset.Area, area) ||
                    !ReferenceEquals(observer._dispatchPreset.EnterPoint, enterPoint)) return;
                if (observer._kytonAreaRoutine != null || __result == null)
                    throw new InvalidOperationException("The admitted native load generated an ambiguous area coroutine.");
                observer._kytonAreaRoutine = __result;
            }

            private static void LoaderCall(string sceneName, MethodBase __originalMethod)
            {
                _active?.Record(__originalMethod.Name, sceneName, Environment.StackTrace);
            }
            private static void ResetCall(string message)
            {
                _active?.Record("ResetToMainMenu", message, Environment.StackTrace);
            }
            private void Loaded(Scene scene, LoadSceneMode mode) { Record("scene-loaded:" + mode, scene.name, null, scene.handle); }
            private void Unloaded(Scene scene) { Record("scene-unloaded", scene.name, null, scene.handle); }
            private void Record(string name, string target, string caller, int? handle = null)
            {
                Events.Add(new JObject {
                    ["event"] = name, ["target"] = target, ["handle"] = handle,
                    ["frame"] = Time.frameCount, ["caller"] = caller, ["nativeError"] = Runner.LastError?.ToString(),
                    ["scenes"] = new JArray(Enumerable.Range(0, SceneManager.sceneCount).Select(index => {
                        var scene = SceneManager.GetSceneAt(index);
                        return new JObject { ["name"] = scene.name, ["handle"] = scene.handle,
                            ["valid"] = scene.IsValid(), ["loaded"] = scene.isLoaded };
                    }))
                });
            }
            public void Dispose()
            {
                if (Removed) return;
                SceneManager.sceneLoaded -= Loaded;
                SceneManager.sceneUnloaded -= Unloaded;
                _harmony.UnpatchAll(_harmony.Id);
                if (ReferenceEquals(_active, this)) _active = null;
                Removed = true;
            }
        }
    }
}
