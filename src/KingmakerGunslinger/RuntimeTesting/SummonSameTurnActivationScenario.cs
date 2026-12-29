using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Rest;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Acadamae;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>
    /// Guarded real-spellbook reproduction for the accelerated summon timing
    /// defect. Working-save cases use the loaded-area anchor. Compatibility
    /// cases use a request-local scene so an optional mod cannot block the
    /// test at unrelated save deserialization. The fixture owns only
    /// disposable units and never invokes a direct spawn action; every
    /// observed summon must traverse the native UnitUseAbility ->
    /// RuleCastSpell -> ContextActionSpawnMonster -> RuleSummonUnit chain.
    /// </summary>
    internal static class SummonSameTurnActivationScenario
    {
        private const string EvidenceFileName =
            "summon-same-turn-activation.json";
        private const string WizardGuid =
            "ba34257984f4c41408ce1dc2004e342e";
        private const string SummonMonsterOneGuid =
            "8fd74eddd9b6c224693d9ab241f25e84";
        private const string SummonMonsterThreeGuid =
            "5d61dde0020bbf54ba1521f7ca0229dc";
        private const string SummonMonsterFourGuid =
            "7ed74a3ec8c458d4fb50b192fd7be6ef";
        // The rest of the canonical Summon Monster parents, from
        // planning/EXPANDED-SUMMONING-INVENTORY.md, so the fixture can reach
        // any chartered creature rather than only the three tiers the first
        // ground cases happened to need.
        private const string SummonMonsterTwoGuid =
            "1724061e89c667045a6891179ee2e8e7";
        private const string SummonMonsterFiveGuid =
            "630c8b85d9f07a64f917d79cb5905741";
        private const string SummonMonsterSixGuid =
            "e740afbab0147944dab35d83faa0ae1c";
        private const string SummonMonsterSevenGuid =
            "ab167fd8203c1314bac6568932f1752f";
        private const string SummonMonsterEightGuid =
            "d3ac756a229830243a72e84f3ab050d0";
        private const string SummonMonsterNineGuid =
            "52b5df2a97df18242aec67610616ded0";
        private const string SummonNaturesAllyOneGuid =
            "c6147854641924442a3bb736080cfeb6";
        private const string NativeDogName =
            "KMG_Summoning_Native_SM_Tier1";
        private const string ExpandedEagleMultipleName =
            "KMG_Summoning_Ability_SM_Tier3_Eagle_OneD4PlusOne";
        private static readonly object ActiveGate = new object();
        private static Session _active;

        private enum ScenarioKind
        {
            Quickened,
            Acadamae,
            Multiple,
            NativeControl,
            RtwpControl
        }

        internal static Session Begin(ModContext context,
            RuntimeTestRequest request)
        {
            lock (ActiveGate)
            {
                if (_active != null)
                    throw new InvalidOperationException(
                        "A summon activation scenario is already active.");
                _active = new Session(context, request);
                return _active;
            }
        }

        private static Session Active
        {
            get { lock (ActiveGate) return _active; }
        }

        private static void Release(Session session)
        {
            lock (ActiveGate)
                if (ReferenceEquals(_active, session)) _active = null;
        }

        private static ScenarioKind ResolveKind(string scenario)
        {
            if (scenario == RuntimeTestScenarioCatalog.SummonSameTurnActivation)
                return ScenarioKind.Quickened;
            if (scenario == RuntimeTestScenarioCatalog.SummonSameTurnAcadamae)
                return ScenarioKind.Acadamae;
            if (scenario == RuntimeTestScenarioCatalog.SummonSameTurnMultiple)
                return ScenarioKind.Multiple;
            if (scenario == RuntimeTestScenarioCatalog
                .SummonSameTurnNativeControl)
                return ScenarioKind.NativeControl;
            if (scenario == RuntimeTestScenarioCatalog
                .SummonSameTurnRtwpControl)
                return ScenarioKind.RtwpControl;
            if (scenario == RuntimeTestScenarioCatalog
                .SummonSameTurnCompatibilityQuickened)
                return ScenarioKind.Quickened;
            if (scenario == RuntimeTestScenarioCatalog
                .SummonSameTurnCompatibilityAcadamae)
                return ScenarioKind.Acadamae;
            throw new ArgumentException("Unsupported summon activation scenario: " +
                scenario, "scenario");
        }

        internal sealed class Session
        {
            private readonly ModContext _context;
            private readonly RuntimeTestRequest _request;
            private readonly ScenarioKind _kind;
            private readonly string _flightCreature;
            /// <summary>
            /// The quickened slot level this case actually prepared, set when
            /// the creature's own tier decides it instead of a fixed table.
            /// </summary>
            private int? _caseSpellLevel;
            private readonly bool _requestLocalFixture;
            private readonly DateTime _started = DateTime.UtcNow;
            private readonly Stopwatch _elapsed = Stopwatch.StartNew();
            private readonly List<RuntimeTestAssertion> _assertions =
                new List<RuntimeTestAssertion>();
            private readonly List<string> _diagnostics =
                new List<string>();
            private readonly List<string> _warnings = new List<string>();
            private readonly List<string> _files = new List<string>();
            private readonly Evidence _evidence = new Evidence();
            private readonly List<UnitEntityData> _summons =
                new List<UnitEntityData>();
            private readonly Dictionary<UnitEntityData, RuleSummonUnit>
                _summonRules = new Dictionary<UnitEntityData, RuleSummonUnit>();
            private readonly List<string> _turns = new List<string>();
            private readonly HashSet<TurnController> _preparedSummonTurns =
                new HashSet<TurnController>();
            private readonly HashSet<TurnController>
                _requestLocalStartedTurns = new HashSet<TurnController>();
            private readonly Dictionary<UnitEntityData, bool> _combatBefore =
                new Dictionary<UnitEntityData, bool>();
            private readonly Dictionary<UnitEntityData, int> _sameTurnsByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _sameLawfulByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _nextTurnsByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _nextLawfulByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int>
                _followingTurnsByUnit =
                    new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int>
                _followingLawfulByUnit =
                    new Dictionary<UnitEntityData, int>();
            // Repair R2 LIFE-01: the exact summon commands, kept so their
            // execution and result are read after they ran, not when queued.
            private readonly List<KeyValuePair<int, UnitCommand>>
                _summonCommandObjects =
                    new List<KeyValuePair<int, UnitCommand>>();
            private readonly Dictionary<UnitEntityData, int> _sameCommandsByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _nextCommandsByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _sameAttacksByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly Dictionary<UnitEntityData, int> _flightTargetAttacksByUnit =
                new Dictionary<UnitEntityData, int>();
            private readonly List<string> _flightImpactSamples =
                new List<string>();
            private readonly StingContactVerdict _waspStings =
                new StingContactVerdict();
            private readonly List<float> _stirgeBakedGaps =
                new List<float>();
            private readonly List<bool> _stirgeTipInside =
                new List<bool>();
            private readonly List<float> _stirgeForwardDots =
                new List<float>();
            private int _waspImpactCaptures;
            private bool _stirgeAttackCaptured;
            private readonly List<UnitEntityData> _requestLocalCooldownUnits =
                new List<UnitEntityData>();
            private UnitEntityData _areaAnchor;
            private SceneEntitiesState _fixtureScene;
            private UnitEntityData _caster;
            private UnitEntityData _enemy;
            private BlueprintUnit _casterBlueprint;
            private BlueprintUnit _enemyBlueprint;
            private Spellbook _spellbook;
            private AbilityData _castAbility;
            private UnitUseAbility _castCommand;
            private RuleSummonUnit _summonRule;
            private SpellSlot _castSlot;
            private ActivatableAbility _acadamaeMode;
            private BlueprintUnit _nonSummonBlueprint;
            private UnitEntityData _nonSummonControlUnit;
            private object _levelController;
            private object[] _unitsBefore;
            private object[] _partyBefore;
            private UnitReference[] _partyCharactersBefore;
            private object _requestLocalSceneLoader;
            private PropertyInfo _requestLocalAreaProperty;
            private BlueprintArea _loadedAreaBefore;
            private BlueprintArea _requestLocalArea;
            private bool _requestLocalAreaContextCaptured;
            private bool _requestLocalAreaContextRestored;
            private PropertyInfo _requestLocalCameraProperty;
            private CameraController _cameraControllerBefore;
            private CameraController _requestLocalCameraController;
            private bool _cameraScrollBefore;
            private bool _requestLocalCameraContextCaptured;
            private bool _requestLocalCameraContextRestored;
            private bool _requestLocalCameraInstallObserved;
            private bool _requestLocalEndCompletionObserved;
            private bool _initialPause;
            private bool _initialTurnBasedSetting;
            private bool _stateCaptured;
            private bool _fixtureJoinedCombat;
            private bool _navigationGridBypassObserved;
            private bool _spawnNearestNodeBypassObserved;
            private bool _spawnPlacesBypassObserved;
            private bool _spawnGroundProjectionBypassObserved;
            private Vector3[] _requestLocalSpawnPositions;
            private bool _summonPatchAuditPassed;
            private bool _requestLocalSummonCombatJoinObserved;
            private bool _requestLocalCombatControllerSubscribed;
            private bool _requestLocalCombatControllerUnsubscribed;
            private bool _requestLocalTurnStartObserved;
            private bool _requestLocalTurnDriverObserved;
            private bool _requestLocalCommandDriverObserved;
            private bool _requestLocalPauseScopeObserved;
            private bool _requestLocalPlayerGameTimeCaptured;
            private bool _requestLocalPlayerGameTimeRestored;
            private TimeSpan _requestLocalPlayerGameTimeBefore;
            private GameMode _requestLocalTickMode;
            private RequestLocalCooldownController
                _requestLocalCooldownController;
            private RequestLocalBuffsController _requestLocalBuffsController;
            private UnitActionController _requestLocalActionController;
            private UnitCombatJoinController
                _requestLocalCombatJoinController;
            private UnitCombatPrepareController
                _requestLocalCombatPrepareController;
            private bool _requestLocalCastCooldownApplied;
            private int _stage;
            private int _forcedTurns;
            private int _castRound;
            // Round zero is a real native surprise round; unset is explicit.
            private readonly FirstRoundRecord _firstLawfulSummonTurn =
                new FirstRoundRecord();
            private readonly FirstRoundRecord _firstSummonTurn =
                new FirstRoundRecord();
            private int _sameRoundSummonTurns;
            private int _sameRoundLawfulSummonTurns;
            private int _nextRoundSummonTurns;
            private int _nextRoundLawfulSummonTurns;
            private int _followingRoundSummonTurns;
            private int _followingRoundLawfulSummonTurns;
            private int _postCommandEntityTicks;
            // Repair R2 follow-up: native command boundaries (start/act/end
            // events), each stamped with the round current at that event.
            private readonly Dictionary<UnitCommand, SummonCommandTiming>
                _commandTimings = new Dictionary<UnitCommand, SummonCommandTiming>();
            private int _commandSequence;
            private CommandBoundaryObserver _boundaryObserver;
            private int _lastTimedStage = -1;
            private int _castResolutionPolls;
            private int _castSnapshots;
            // Repair R2 LIFE-01 surprise entry: a real party attack opens
            // combat and the engine alone decides surprise participation.
            private readonly bool _surpriseEntry;
            private UnitEntityData _opener;
            private UnitAttack _openerAttack;
            private bool _surpriseCombatRecorded;
            private Vector3 _surpriseOpenerPosition;
            private bool _surpriseRoundAtCasterTurn;
            private double _surpriseEntryStartedSeconds = -1;
            private int _surpriseRows;
            private int _lastObservedSummonCount = -1;
            private int _stableSummonEntityTicks;
            private readonly FirstRoundRecord _firstSummonCommand =
                new FirstRoundRecord();
            private int _sameRoundSummonCommands;
            private int _nextRoundSummonCommands;
            private readonly FirstRoundRecord _firstSummonAttack =
                new FirstRoundRecord();
            private int _sameRoundSummonAttacks;
            private int _flightRtwpAttackWaitFrames;
            private int _nextRoundSummonAttacks;
            private bool _castCaptureActive;
            private int _acadamaeCompletedBefore;
            private long _acadamaePublicationBefore;
            private TurnController _lastTurn;
            private TurnController _lastForcedTurn;
            private string _lastRequestLocalTurnGate;
            private string _failureStage = "not-started";

            internal Session(ModContext context, RuntimeTestRequest request)
            {
                if (context == null) throw new ArgumentNullException("context");
                if (request == null) throw new ArgumentNullException("request");
                _context = context;
                _request = request;
                _kind = ResolveKind(request.Scenario);
                _flightCreature = (string)request.Parameters?["flightCreature"] ??
                    (string)request.Parameters?["readinessCreature"];
                _surpriseEntry = string.Equals(
                    (string)request.Parameters?["combatEntry"],
                    SummonReadinessAdmissionPolicy.SurpriseEntry,
                    StringComparison.Ordinal);
                _requestLocalFixture = RuntimeTestScenarioCatalog
                    .IsSummonSameTurnCompatibilityScenario(request.Scenario);
                _evidence.Case = _kind.ToString();
            }

            internal bool Complete { get; private set; }
            internal RuntimeTestResult Result { get; private set; }

            internal bool SuppressRequestLocalNavigationGridUpdate()
            {
                if (!_requestLocalFixture) return false;
                if (!_navigationGridBypassObserved)
                {
                    _navigationGridBypassObserved = true;
                    _diagnostics.Add("request-local-navigation-grid=" +
                        "suppressed;reason=no-loaded-area-pathfinding");
                }
                return true;
            }

            internal bool TrySupplyRequestLocalNearestNode(Vector3 position,
                out Pathfinding.NNInfo result)
            {
                result = default(Pathfinding.NNInfo);
                if (!_requestLocalFixture) return false;
                result = new Pathfinding.NNInfo(null) {
                    clampedPosition = position,
                    constClampedPosition = position
                };
                _spawnNearestNodeBypassObserved = true;
                return true;
            }

            internal bool TryPrepareRequestLocalSpawnPlaces(int count,
                float radius, Vector3 aroundPoint)
            {
                if (!_requestLocalFixture) return false;
                if (count <= 0)
                    throw new ArgumentOutOfRangeException("count", count,
                        "A real summon spawn action requested no units.");
                _requestLocalSpawnPositions = new Vector3[count];
                float spacing = Math.Max(radius * 2f, 1f);
                for (int index = 0; index < count; index++)
                {
                    if (index == 0)
                    {
                        _requestLocalSpawnPositions[index] = aroundPoint;
                        continue;
                    }
                    int ringIndex = index - 1;
                    float angle = ringIndex * 2f * Mathf.PI /
                        Math.Max(1, count - 1);
                    _requestLocalSpawnPositions[index] = aroundPoint +
                        new Vector3(Mathf.Cos(angle) * spacing, 0f,
                            Mathf.Sin(angle) * spacing);
                }
                _spawnPlacesBypassObserved = true;
                _diagnostics.Add("request-local-spawn-placement=" +
                    "exact spell target plus deterministic spacing;count=" +
                    count + ";radius=" + radius.ToString("R",
                        CultureInfo.InvariantCulture) +
                    ";reason=no-loaded-area-Astar-graph;" +
                    "scope=guarded-compatibility-fixture-only");
                return true;
            }

            internal bool TryGetRequestLocalSpawnPosition(int index,
                out Vector3 result)
            {
                result = default(Vector3);
                if (!_requestLocalFixture) return false;
                if (_requestLocalSpawnPositions == null || index < 0 ||
                    index >= _requestLocalSpawnPositions.Length)
                    throw new InvalidOperationException(
                        "The real summon action requested a placement index " +
                        "outside its request-local prepared positions: " +
                        index + ".");
                result = _requestLocalSpawnPositions[index];
                _spawnGroundProjectionBypassObserved = true;
                return true;
            }

            private void AuditRequestLocalSummonPatchOrder()
            {
                if (!_requestLocalFixture) return;
                MethodInfo target = typeof(RuleSummonUnit).GetMethod(
                    "OnTrigger", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(RulebookEventContext) }, null);
                if (target == null)
                    throw new MissingMethodException(
                        typeof(RuleSummonUnit).FullName,
                        "OnTrigger(RulebookEventContext)");
                Patches patches = _context.Harmony.GetPatchInfo(target);
                Patch[] postfixes = patches == null ? new Patch[0] :
                    patches.Postfixes.ToArray();
                Patch production = postfixes.SingleOrDefault(value =>
                    value.patch != null && value.patch.DeclaringType ==
                        typeof(SummonSameTurnActivationPatch));
                Patch observer = postfixes.SingleOrDefault(value =>
                    value.patch != null && value.patch.DeclaringType ==
                        typeof(SummonRuleObserverPatch));
                _summonPatchAuditPassed = production != null &&
                    observer != null && observer.priority < production.priority;
                _diagnostics.Add("request-local-summon-patch-order=" +
                    string.Join("|", postfixes.Select((value, index) =>
                        index + ":" + value.owner + "/" + value.priority +
                        "/" + (value.patch == null ||
                            value.patch.DeclaringType == null ? "<missing>" :
                            value.patch.DeclaringType.FullName + "." +
                            value.patch.Name)).ToArray()));
                if (!_summonPatchAuditPassed)
                    throw new InvalidOperationException(
                        "The request-local summon observer is not ordered " +
                        "before the production same-turn activation postfix.");
            }

            private void RunInRequestLocalDefaultMode(Action action)
            {
                if (action == null) throw new ArgumentNullException("action");
                if (!_requestLocalFixture)
                {
                    action();
                    return;
                }
                FieldInfo field = typeof(Game).GetField("m_GameModes",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var modes = field == null ? null : field.GetValue(
                    Game.Instance) as Stack<GameMode>;
                if (modes == null)
                    throw new MissingFieldException(typeof(Game).FullName,
                        "m_GameModes");
                int countBefore = modes.Count;
                GameMode topBefore = countBefore == 0 ? null : modes.Peek();
                if (_requestLocalTickMode == null)
                    _requestLocalTickMode = new GameMode(
                        GameModeType.Default, new IController[0]);
                if (modes.Contains(_requestLocalTickMode))
                    throw new InvalidOperationException(
                        "The request-local Default mode token was already " +
                        "present before the synchronous native-controller tick.");
                modes.Push(_requestLocalTickMode);
                try
                {
                    if (Game.Instance.CurrentMode != GameModeType.Default)
                        throw new InvalidOperationException(
                            "The request-local Default mode scope did not become " +
                            "the exact current mode.");
                    action();
                }
                finally
                {
                    if (modes.Count != countBefore + 1 ||
                        !ReferenceEquals(modes.Peek(), _requestLocalTickMode))
                        throw new InvalidOperationException(
                            "The native controller changed the game-mode stack " +
                            "inside the request-local synchronous scope.");
                    modes.Pop();
                    if (modes.Count != countBefore || countBefore > 0 &&
                        !ReferenceEquals(modes.Peek(), topBefore))
                        throw new InvalidOperationException(
                            "The request-local Default mode scope did not restore " +
                            "the exact pre-existing game-mode stack.");
                }
            }

            private void RunInRequestLocalUnpausedDefaultMode(Action action)
            {
                if (action == null) throw new ArgumentNullException("action");
                if (!_requestLocalFixture)
                {
                    action();
                    return;
                }
                bool pauseBefore = Game.Instance.IsPaused;
                Game.Instance.IsPaused = false;
                try
                {
                    RunInRequestLocalDefaultMode(action);
                }
                finally
                {
                    Game.Instance.IsPaused = pauseBefore;
                    if (Game.Instance.IsPaused != pauseBefore)
                        throw new InvalidOperationException(
                            "The request-local native tick did not restore " +
                            "the exact pre-existing pause state.");
                }
                if (_requestLocalPauseScopeObserved) return;
                _requestLocalPauseScopeObserved = true;
                _diagnostics.Add("request-local-pause-scope=" +
                    "unpaused-per-native-tick;pauseBefore=" + pauseBefore +
                    ";restored=True");
            }

            private void DriveRequestLocalTurnController()
            {
                if (!_requestLocalFixture) return;
                InstallRequestLocalCameraContext();
                try
                {
                    RunInRequestLocalUnpausedDefaultMode(() =>
                    {
                        CombatController controller = Game.Instance
                            .TurnBasedCombatController;
                        if (_requestLocalCooldownController == null)
                            _requestLocalCooldownController =
                                new RequestLocalCooldownController();
                        if (_requestLocalBuffsController == null)
                            _requestLocalBuffsController =
                                new RequestLocalBuffsController();
                        if (_requestLocalCombatJoinController == null)
                            _requestLocalCombatJoinController =
                                new UnitCombatJoinController();
                        if (_requestLocalCombatPrepareController == null)
                            _requestLocalCombatPrepareController =
                                new UnitCombatPrepareController();
                        TimeController time = Game.Instance.TimeController;
                        float deltaBefore = time.DeltaTime;
                        float gameDeltaBefore = time.GameDeltaTime;
                        time.SetDeltaTime(0.25f);
                        time.SetGameDeltaTime(0.25f);
                        try
                        {
                            _requestLocalCombatJoinController.Tick();
                            _requestLocalCombatPrepareController.Tick();
                            controller.Tick();
                            controller.TickTime();
                            foreach (UnitEntityData unit in
                                _requestLocalCooldownUnits.ToArray())
                                if (unit != null && !unit.Destroyed &&
                                    unit.CombatState != null &&
                                    unit.CombatState.IsInCombat)
                                {
                                    _requestLocalCooldownController
                                        .TickExact(unit);
                                    _requestLocalBuffsController.TickExact(unit);
                                }
                            if (!_requestLocalSummonCombatJoinObserved &&
                                _summons.Count > 0 && _summons.All(value =>
                                    value != null && !value.Destroyed &&
                                    value.CombatState != null &&
                                    value.CombatState.IsInCombat &&
                                    value.CombatState.Prepared &&
                                    controller.SortedUnits.Contains(value)))
                            {
                                _requestLocalSummonCombatJoinObserved = true;
                                _diagnostics.Add(
                                    "request-local-summon-enrollment=" +
                                    "UnitCombatJoinController.Tick->" +
                                    "UnitEntityData.JoinCombat->" +
                                    "UnitCombatPrepareController.Tick;" +
                                    "units=" + _summons.Count +
                                    ";nativeReady=True");
                            }
                        }
                        finally
                        {
                            time.SetDeltaTime(deltaBefore);
                            time.SetGameDeltaTime(gameDeltaBefore);
                            if (time.DeltaTime != deltaBefore ||
                                time.GameDeltaTime != gameDeltaBefore)
                                throw new InvalidOperationException(
                                    "The request-local time scope did not " +
                                    "restore its exact delta values.");
                        }
                    });
                }
                finally
                {
                    RestoreRequestLocalCameraContext();
                }
                if (_requestLocalTurnDriverObserved) return;
                _requestLocalTurnDriverObserved = true;
                _diagnostics.Add("request-local-turn-driver=" +
                    "exact UnitCombatJoinController.Tick -> " +
                    "UnitCombatPrepareController.Tick -> " +
                    "CombatController.Tick/TickTime + " +
                    "UnitCombatCooldownsController.TickOnUnit + " +
                    "UnitBuffsController.TickOnUnit;" +
                    "controlledDelta=0.25;timeRestoredPerTick=True;" +
                    "playerGameTime=native-combat-progression-restored-at-" +
                    "fixture-cleanup;" +
                    "ephemeralMode=Default;" +
                    "controllerInstances=request-local-exact-native-types;" +
                    "restoredMode=" + Game.Instance.CurrentMode);
            }

            private void PrepareRequestLocalTurn(TurnController turn)
            {
                if (!_requestLocalFixture || turn == null ||
                    !_requestLocalStartedTurns.Add(turn)) return;
                InstallRequestLocalCameraContext();
                try
                {
                    RunInRequestLocalUnpausedDefaultMode(turn.Prepare);
                }
                finally
                {
                    RestoreRequestLocalCameraContext();
                }
                if (turn.Status == TurnController.TurnStatus.None)
                    throw new InvalidOperationException(
                        "The exact native TurnController.Prepare() did " +
                        "not advance the request-local current turn.");
                _requestLocalTurnStartObserved = true;
                _diagnostics.Add("request-local-turn-prepare=" +
                    "TurnController.Prepare();reason=main-menu-has-no-" +
                    "SelectionManager-for-Start;status=" + turn.Status +
                    ";native-direct-control-boundary=Preparing-until-first-" +
                    "command-then-TurnController.Tick-promotes-to-Acting");
            }

            private sealed class RequestLocalCooldownController :
                UnitCombatCooldownsController
            {
                internal void TickExact(UnitEntityData unit)
                {
                    base.TickOnUnit(unit);
                }
            }

            private sealed class RequestLocalBuffsController :
                UnitBuffsController
            {
                internal void TickExact(UnitEntityData unit)
                {
                    base.TickOnUnit(unit);
                }
            }

            private void DriveRequestLocalCastCommand()
            {
                if (!_requestLocalFixture || _castCommand == null) return;
                RunInRequestLocalUnpausedDefaultMode(() =>
                {
                    if (_requestLocalActionController == null)
                        _requestLocalActionController =
                            new UnitActionController();
                    if (!_castCommand.IsStarted)
                        _castCommand.Start();
                    bool actedBefore = _castCommand.IsActed;
                    if (_castCommand.Animation != null &&
                        !_castCommand.Animation.IsActed)
                        _castCommand.Animation.IsActed = true;
                    if (!_castCommand.IsActed ||
                        _castCommand.ExecutionProcess == null)
                        _castCommand.Tick();
                    if (!actedBefore && _castCommand.IsActed)
                    {
                        if (_requestLocalCastCooldownApplied)
                            throw new InvalidOperationException(
                                "The request-local cast attempted to apply " +
                                "native cooldowns more than once.");
                        _requestLocalActionController.UpdateCooldowns(
                            _castCommand);
                        _requestLocalCastCooldownApplied = true;
                    }
                    if (_castCommand.ExecutionProcess != null)
                        for (int tick = 0; tick < 5000 &&
                            !_castCommand.ExecutionProcess.IsEnded; tick++)
                            _castCommand.ExecutionProcess.Tick();
                    if (_castCommand.ExecutionProcess != null &&
                        _castCommand.ExecutionProcess.IsEnded &&
                        _castCommand.Animation != null &&
                        !_castCommand.Animation.IsFinished)
                        FinishAnimation(_castCommand.Animation);
                    if (_castCommand.ExecutionProcess != null &&
                        _castCommand.ExecutionProcess.IsEnded &&
                        (_castCommand.Animation == null ||
                         _castCommand.Animation.IsFinished) &&
                        !_castCommand.IsFinished)
                        _castCommand.Tick();
                });
                if (_requestLocalCommandDriverObserved) return;
                _requestLocalCommandDriverObserved = true;
                _diagnostics.Add("request-local-command-driver=" +
                    "UnitCommands.Run->UnitUseAbility.Start/Tick->" +
                    "AbilityExecutionProcess.Tick;" +
                    "cooldown=exact public " +
                    "UnitActionController.UpdateCooldowns at single " +
                    "not-acted-to-acted transition;reason=request-local " +
                    "main-menu fixture has no gameplay UnitController");
            }

            private void SetScenarioPause(bool value)
            {
                if (!_requestLocalFixture) Game.Instance.IsPaused = value;
            }

            internal void Poll()
            {
                if (Complete) return;
                try
                {
                    double timeoutSeconds = _requestLocalFixture ?
                        _request.TimeoutSeconds :
                        _request.CompletionTimeoutSeconds;
                    if (_stage != _lastTimedStage)
                    {
                        if (_surpriseEntry && _stage == 4)
                            RecordSurpriseState("summon-enrolled");
                        _lastTimedStage = _stage;
                        _diagnostics.Add("stage-time=stage=" + _stage +
                            ";elapsedSeconds=" + _elapsed.Elapsed.TotalSeconds
                                .ToString("F2") + ";round=" + (Game.Instance ==
                                null ? -1 : Game.Instance.TurnBasedCombatController
                                    .RoundNumber));
                    }
                    if (_elapsed.Elapsed.TotalSeconds > Math.Min(240,
                            timeoutSeconds))
                    {
                        if (_stage == 3) RecordCastCommandSnapshot("timeout");
                        throw new TimeoutException("Summon activation stage " +
                            _stage + " did not complete in time.");
                    }
                    switch (_stage)
                    {
                        case 0:
                            Initialize();
                            _stage = 1;
                            break;
                        case 1:
                            PollUntilCasterTurn();
                            break;
                        case 2:
                            CastSummon();
                            _stage = 3;
                            break;
                        case 3:
                            PollSummonResolution();
                            break;
                        case 4:
                            PollSummonOpportunity();
                            break;
                        case 5:
                            Finish();
                            break;
                        default:
                            throw new InvalidOperationException(
                                "Unknown summon activation stage " + _stage + ".");
                    }
                }
                catch (Exception exception)
                {
                    _diagnostics.Add("exception=" + exception);
                    _diagnostics.Add("failureStage=" + _failureStage);
                    Finish();
                }
            }

            private void Initialize()
            {
                _failureStage = "fixture-initialize";
                _boundaryObserver = new CommandBoundaryObserver(this);
                EventBus.Subscribe(_boundaryObserver);
                SummonAcceleratedInvocationRuntime.ResetDiagnostics();
                if (Game.Instance == null || Game.Instance.Player == null ||
                    Game.Instance.State == null)
                    throw new InvalidOperationException(
                        "No initialized Kingmaker runtime state is available.");
                AuditRequestLocalSummonPatchOrder();
                _initialPause = Game.Instance.IsPaused;
                _initialTurnBasedSetting = SettingsRoot.Instance
                    .EnableTurnBasedMode.CurrentValue;
                _stateCaptured = true;
                if (_requestLocalFixture)
                {
                    _requestLocalPlayerGameTimeBefore =
                        Game.Instance.Player.GameTime;
                    _requestLocalPlayerGameTimeCaptured = true;
                }
                if (Game.Instance.Player.IsInCombat)
                    throw new InvalidOperationException(
                        "The guarded working save unexpectedly began in combat.");
                _unitsBefore = Game.Instance.State.Units.All.Cast<object>()
                    .ToArray();
                _partyBefore = Game.Instance.Player.Party.Cast<object>()
                    .ToArray();
                _partyCharactersBefore = Game.Instance.Player.PartyCharacters
                    .ToArray();
                foreach (UnitEntityData unit in _unitsBefore
                    .OfType<UnitEntityData>())
                    _combatBefore[unit] = unit.CombatState != null &&
                        unit.CombatState.IsInCombat;
                Vector3 casterPosition;
                SceneEntitiesState holdingState;
                if (_requestLocalFixture)
                {
                    _fixtureScene = new SceneEntitiesState(
                        "KMG_Summon_Same_Turn_Compatibility_Fixture");
                    InstallRequestLocalAreaContext();
                    CaptureRequestLocalCameraContext();
                    casterPosition = Vector3.zero;
                    holdingState = _fixtureScene;
                }
                else
                {
                    _areaAnchor = Game.Instance.Player.Party.FirstOrDefault(
                        value => value != null &&
                            value.HoldingState != null && value.IsInState);
                    if (_areaAnchor == null)
                        throw new InvalidOperationException(
                            "The guarded working save has no live party area " +
                            "anchor.");
                    casterPosition = _areaAnchor.Position;
                    if (_flightCreature == "giant-wasp" ||
                        _flightCreature == "stirge")
                    {
                        // The working-save anchor is beside a room opening.
                        // The original +3 m target straddles that wall, so a
                        // strike image there cannot qualify contact geometry.
                        // Survey two connected floor nodes in the same room
                        // for this request-local visual fixture only.
                        if (AstarPath.active == null)
                            throw new InvalidOperationException(
                                "Flying-creature visual fixture has no native navigation graph.");
                        Pathfinding.NNInfo anchor = AstarPath
                            .active.GetNearest(casterPosition);
                        Vector3 requested = anchor.clampedPosition +
                            new Vector3(-5f, 0f, 0f);
                        Pathfinding.NNInfo open = AstarPath
                            .active.GetNearest(requested);
                        Pathfinding.NNInfo target = AstarPath
                            .active.GetNearest(open.clampedPosition +
                                new Vector3(3f, 0f, 0f));
                        var graph = anchor.node == null ? null :
                            AstarPath.active.graphs[
                                (int)anchor.node.GraphIndex] as
                                Pathfinding.IRaycastableGraph;
                        Pathfinding.GraphHitInfo hit;
                        bool valid = anchor.node != null &&
                            open.node != null && target.node != null &&
                            graph != null && open.node.Walkable &&
                            target.node.Walkable &&
                            open.node.Area == anchor.node.Area &&
                            target.node.Area == anchor.node.Area &&
                            open.node.GraphIndex == anchor.node.GraphIndex &&
                            target.node.GraphIndex == anchor.node.GraphIndex &&
                            Vector3.Distance(requested,
                                open.clampedPosition) <= 0.5f &&
                            Vector3.Distance(open.clampedPosition +
                                new Vector3(3f, 0f, 0f),
                                target.clampedPosition) <= 0.5f &&
                            !graph.Linecast(open.clampedPosition,
                                target.clampedPosition, open.node, out hit);
                        if (!valid)
                            throw new InvalidOperationException(
                                "Flying-creature visual fixture has no surveyed open-floor " +
                                "caster and target pair.");
                        casterPosition = open.clampedPosition;
                        _diagnostics.Add(_flightCreature + "-open-floor=caster=" +
                            casterPosition.ToString("F2") + ";target=" +
                            target.clampedPosition.ToString("F2"));
                    }
                    holdingState = _areaAnchor.HoldingState;
                }

                _casterBlueprint = UnityEngine.Object.Instantiate(
                    BlueprintRoot.Instance.DefaultPlayerCharacter);
                _casterBlueprint.name =
                    "KMG_Runtime_SummonSameTurn_Caster";
                _casterBlueprint.IsCheater = false;
                _caster = Game.Instance.EntityCreator.SpawnUnit(
                    _casterBlueprint, casterPosition,
                    Quaternion.identity, holdingState);
                Game.Instance.EntityCreator.Tick();
                RegisterRequestLocalUnit(_caster);
                if (_caster == null || !_caster.IsInState ||
                    _caster.View == null || _caster.View.Data != _caster)
                    throw new InvalidOperationException(
                        "The disposable caster did not enter the live area.");
                if (_requestLocalFixture)
                {
                    UnitReference casterReference = _caster;
                    if (!Game.Instance.Player.PartyCharacters.Contains(
                            casterReference))
                        Game.Instance.Player.PartyCharacters.Add(
                            casterReference);
                    Game.Instance.Player.InvalidateCharacterLists();
                    Game.Instance.Player.UpdateCharacterLists();
                    if (!Game.Instance.Player.Party.Contains(_caster) ||
                        !Game.Instance.Player.ControllableCharacters.Contains(
                            _caster))
                        throw new InvalidOperationException(
                            "The request-local caster did not enter the " +
                            "authoritative party and controllable caches.");
                }
                else if (!Game.Instance.Player.Party.Contains(_caster))
                {
                    Game.Instance.Player.Party.Add(_caster);
                }
                _caster.Descriptor.Stats.HitPoints.BaseValue = 10000;
                _caster.Descriptor.Stats.Intelligence.BaseValue = 30;
                _caster.Descriptor.State.Immortality.Retain();

                BlueprintCharacterClass wizard = BlueprintLibraryLookup
                    .RequireExact<BlueprintCharacterClass>(
                        BlueprintBootstrap.Library, WizardGuid,
                        "native Wizard summon activation spellbook");
                // The Acadamae and ordinary native-control cases use a
                // level-2 Wizard because their baseline is Summon Monster I,
                // and a low caster keeps the fixture honest about slot
                // economy. A named creature changes that: a level-2 Wizard
                // cannot prepare Summon Monster VI at all, and the first
                // ordinary turn-based run for the Shadow Mastiff failed at
                // fixture setup with the spellbook rejecting the preparation.
                // When a creature is named, the caster is the same level 20
                // the other cases use - which is what a player casting a
                // sixth-level summon would be.
                int casterLevels = (_kind == ScenarioKind.Acadamae ||
                    _kind == ScenarioKind.NativeControl) &&
                    _flightCreature == null ? 2 : 20;
                AdvanceSpellcaster(_caster.Descriptor, wizard, casterLevels,
                    ref _levelController);
                _spellbook = _caster.Descriptor.GetSpellbook(wizard);
                if (_spellbook == null)
                    throw new InvalidOperationException(
                        "The disposable caster has no Wizard spellbook.");
                int wizardLevel = _caster.Descriptor.Progression
                    .GetClassLevel(wizard);
                while (_spellbook.CasterLevel < wizardLevel)
                    _spellbook.AddCasterLevel();
                _spellbook.UpdateAllSlotsSize(false);
                _spellbook.Rest();
                _castAbility = PrepareCaseAbility();

                if (_kind == ScenarioKind.Acadamae ||
                    _kind == ScenarioKind.NativeControl)
                    ConfigureAcadamaeMode(_kind == ScenarioKind.Acadamae);

                _enemy = ElvenBranchedSpearCombatScenario
                    .SpawnHostileTarget(_caster, _casterBlueprint,
                        _surpriseEntry ? SurpriseHostilePosition() :
                            _caster.Position + new Vector3(3f, 0f, 0f),
                        _caster.HoldingState, out _enemyBlueprint);
                Game.Instance.EntityCreator.Tick();
                RegisterRequestLocalUnit(_enemy);
                if (_enemy == null || !_enemy.IsInState ||
                    !_enemy.IsEnemy(_caster))
                    throw new InvalidOperationException(
                        "The disposable hostile did not enter the live area.");
                _enemy.Descriptor.Stats.HitPoints.BaseValue = 10000;
                _enemy.Descriptor.State.Immortality.Retain();

                bool turnBased = _kind != ScenarioKind.RtwpControl;
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue =
                    turnBased;
                Game.Instance.TurnBasedCombatController.Activate();
                if (_surpriseEntry)
                    OpenCombatWithNativeSurpriseAttack();
                else
                {
                _caster.JoinCombat();
                _enemy.JoinCombat();
                Game.Instance.Player.UpdateIsInCombat();
                _fixtureJoinedCombat = true;
                if (!Game.Instance.Player.IsInCombat)
                    throw new InvalidOperationException(
                        "The disposable player caster did not establish party combat.");
                if (turnBased)
                    Game.Instance.TurnBasedCombatController
                        .HandlePartyCombatStateChanged(true);
                if (_requestLocalFixture && turnBased)
                {
                    EventBus.Subscribe(Game.Instance.TurnBasedCombatController);
                    _requestLocalCombatControllerSubscribed = true;
                    _diagnostics.Add(
                        "request-local-combat-controller-subscription=" +
                        "EventBus.Subscribe(CombatController);" +
                        "reason=main-menu-Default-mode-has-no-global-" +
                        "controller-subscription");
                }
                if (CombatController.IsInTurnBasedCombat() != turnBased)
                    throw new InvalidOperationException(
                        "The exact combat mode did not match the requested " +
                        _kind + " control.");
                if (turnBased && (!Game.Instance.TurnBasedCombatController
                        .SortedUnits.Contains(_caster) ||
                    !Game.Instance.TurnBasedCombatController.SortedUnits
                        .Contains(_enemy)))
                    throw new InvalidOperationException(
                        "The native turn controller did not enroll both " +
                        "request-local combatants.");
                }
                if (_requestLocalFixture)
                    _diagnostics.Add("request-local-turn-enrollment=" +
                        "caster=" + Game.Instance.TurnBasedCombatController
                            .SortedUnits.Contains(_caster) +
                        "/visible=" + _caster.IsVisibleForPlayer +
                        ";enemy=" + Game.Instance.TurnBasedCombatController
                            .SortedUnits.Contains(_enemy) +
                        "/visible=" + _enemy.IsVisibleForPlayer);
                if (_kind == ScenarioKind.NativeControl)
                    RunNativeNegativeControls();
                SetScenarioPause(false);
                _evidence.Caster = Identity(_caster);
                _evidence.Enemy = Identity(_enemy);
                _evidence.Spellbook = _spellbook.Blueprint.name + ":" +
                    _spellbook.Blueprint.AssetGuid;
                _evidence.Spell = _castAbility.Blueprint.name + ":" +
                    _castAbility.Blueprint.AssetGuid;
                _diagnostics.Add("fixture=" + (_requestLocalFixture ?
                    "request-local" : "working-save") + ";caster=" +
                    _evidence.Caster +
                    ";enemy=" + _evidence.Enemy + ";spellbook=" +
                    _evidence.Spellbook + ";spell=" + _evidence.Spell);
                _failureStage = turnBased ? "wait-caster-turn" :
                    "rtwp-cast-ready";
            }

            private void InstallRequestLocalAreaContext()
            {
                FieldInfo field = typeof(Game).GetField("m_SceneLoader",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                    throw new MissingFieldException(typeof(Game).FullName,
                        "m_SceneLoader");
                _requestLocalSceneLoader = field.GetValue(Game.Instance);
                if (_requestLocalSceneLoader == null)
                    throw new InvalidOperationException(
                        "The request-local fixture has no SceneLoader.");
                _requestLocalAreaProperty = _requestLocalSceneLoader.GetType()
                    .GetProperty("CurrentlyLoadedArea",
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic);
                MethodInfo setter = _requestLocalAreaProperty == null ? null :
                    _requestLocalAreaProperty.GetSetMethod(true);
                if (setter == null ||
                    _requestLocalAreaProperty.PropertyType !=
                        typeof(BlueprintArea))
                    throw new MissingMethodException(
                        "SceneLoader.CurrentlyLoadedArea exact setter");
                _loadedAreaBefore = (BlueprintArea)_requestLocalAreaProperty
                    .GetValue(_requestLocalSceneLoader, null);
                _requestLocalArea = BlueprintRoot.Instance.NewGamePreset == null ?
                    null : BlueprintRoot.Instance.NewGamePreset.Area;
                if (_requestLocalArea == null || _requestLocalArea.IsCapital)
                    throw new InvalidOperationException(
                        "The request-local fixture has no exact non-capital " +
                        "BlueprintRoot.NewGamePreset.Area metadata context.");
                setter.Invoke(_requestLocalSceneLoader,
                    new object[] { _requestLocalArea });
                _requestLocalAreaContextCaptured = true;
                if (!ReferenceEquals(Game.Instance.CurrentlyLoadedArea,
                        _requestLocalArea))
                    throw new InvalidOperationException(
                        "The request-local area metadata context was not " +
                        "installed through the exact SceneLoader property.");
                _diagnostics.Add("request-local-area-context=" +
                    _requestLocalArea.name + ":" +
                    _requestLocalArea.AssetGuid +
                    ";source=BlueprintRoot.NewGamePreset.Area;" +
                    "restoration=pending");
            }

            private void RestoreRequestLocalAreaContext()
            {
                if (!_requestLocalAreaContextCaptured ||
                    _requestLocalSceneLoader == null ||
                    _requestLocalAreaProperty == null) return;
                MethodInfo setter = _requestLocalAreaProperty.GetSetMethod(true);
                if (setter == null)
                    throw new MissingMethodException(
                        "SceneLoader.CurrentlyLoadedArea exact setter");
                setter.Invoke(_requestLocalSceneLoader,
                    new object[] { _loadedAreaBefore });
                _requestLocalAreaContextRestored = ReferenceEquals(
                    Game.Instance.CurrentlyLoadedArea, _loadedAreaBefore);
                if (!_requestLocalAreaContextRestored)
                    throw new InvalidOperationException(
                        "The request-local area metadata context did not " +
                    "restore its exact prior reference.");
            }

            private void RestoreRequestLocalPlayerGameTime()
            {
                if (!_requestLocalPlayerGameTimeCaptured) return;
                Game.Instance.Player.GameTime =
                    _requestLocalPlayerGameTimeBefore;
                _requestLocalPlayerGameTimeRestored =
                    Game.Instance.Player.GameTime ==
                        _requestLocalPlayerGameTimeBefore;
                if (!_requestLocalPlayerGameTimeRestored)
                    throw new InvalidOperationException(
                        "The request-local fixture did not restore the exact " +
                        "player game time.");
            }

            private void CaptureRequestLocalCameraContext()
            {
                _requestLocalCameraProperty = typeof(Game).GetProperty(
                    "CameraController", BindingFlags.Instance |
                        BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo setter = _requestLocalCameraProperty == null ? null :
                    _requestLocalCameraProperty.GetSetMethod(true);
                if (setter == null ||
                    _requestLocalCameraProperty.PropertyType !=
                        typeof(CameraController))
                    throw new MissingMethodException(
                        "Game.CameraController exact setter");
                _cameraControllerBefore = (CameraController)
                    _requestLocalCameraProperty.GetValue(Game.Instance, null);
                _cameraScrollBefore = SettingsRoot.Instance
                    .CameraScrollToCurrentUnit.CurrentValue;
                _requestLocalCameraContextCaptured = true;
            }

            private void InstallRequestLocalCameraContext()
            {
                if (!_requestLocalCameraContextCaptured ||
                    _requestLocalCameraProperty == null)
                    throw new InvalidOperationException(
                        "The request-local camera context was not captured.");
                MethodInfo setter = _requestLocalCameraProperty.GetSetMethod(true);
                if (setter == null)
                    throw new MissingMethodException(
                        "Game.CameraController exact setter");
                _requestLocalCameraController = new CameraController(
                    false, false, false);
                setter.Invoke(Game.Instance, new object[] {
                    _requestLocalCameraController });
                SettingsRoot.Instance.CameraScrollToCurrentUnit.CurrentValue =
                    false;
                if (!ReferenceEquals(Game.Instance.CameraController,
                        _requestLocalCameraController) ||
                    _requestLocalCameraController.Follower == null ||
                    SettingsRoot.Instance.CameraScrollToCurrentUnit.CurrentValue)
                    throw new InvalidOperationException(
                        "The request-local camera metadata context was not " +
                        "installed for native TurnController.Start.");
                if (!_requestLocalCameraInstallObserved)
                {
                    _requestLocalCameraInstallObserved = true;
                    _diagnostics.Add("request-local-camera-context=" +
                        "synchronous temporary " +
                        "CameraController(false,false,false);" +
                        "scrollToCurrentUnit=false;restored-after-each-tick");
                }
            }

            private void RestoreRequestLocalCameraContext()
            {
                if (!_requestLocalCameraContextCaptured ||
                    _requestLocalCameraProperty == null) return;
                MethodInfo setter = _requestLocalCameraProperty.GetSetMethod(true);
                if (setter == null)
                    throw new MissingMethodException(
                        "Game.CameraController exact setter");
                setter.Invoke(Game.Instance,
                    new object[] { _cameraControllerBefore });
                SettingsRoot.Instance.CameraScrollToCurrentUnit.CurrentValue =
                    _cameraScrollBefore;
                _requestLocalCameraContextRestored = ReferenceEquals(
                    Game.Instance.CameraController, _cameraControllerBefore) &&
                    SettingsRoot.Instance.CameraScrollToCurrentUnit.CurrentValue ==
                        _cameraScrollBefore;
                if (!_requestLocalCameraContextRestored)
                    throw new InvalidOperationException(
                        "The request-local camera metadata context did not " +
                        "restore its exact prior state.");
            }

            private void PollUntilCasterTurn()
            {
                DriveRequestLocalTurnController();
                CombatController controller =
                    Game.Instance.TurnBasedCombatController;
                RecordRequestLocalTurnGate(controller);
                if (_kind == ScenarioKind.RtwpControl)
                {
                    if (CombatController.IsInTurnBasedCombat())
                        throw new InvalidOperationException(
                            "The RTwP control unexpectedly entered turn-based combat.");
                    SetScenarioPause(true);
                    _stage = 2;
                    return;
                }
                if (_surpriseEntry && (!CombatController.IsInTurnBasedCombat() ||
                    !controller.Initialized))
                {
                    if (_elapsed.Elapsed.TotalSeconds -
                            _surpriseEntryStartedSeconds > 30d)
                        throw new InvalidOperationException(
                            "The opener's real attack did not start native " +
                            "turn-based combat within 30 seconds; " +
                            DescribeSurprise());
                    return;
                }
                if (!CombatController.IsInTurnBasedCombat() ||
                    !controller.Initialized) return;
                if (_surpriseEntry && !_surpriseCombatRecorded)
                {
                    _surpriseCombatRecorded = true;
                    RecordSurpriseState("combat-start");
                    if (controller.RoundNumber != 0)
                        throw new InvalidOperationException(
                            "Native combat began without a surprise round; " +
                            DescribeSurprise());
                }
                TurnController turn = controller.CurrentTurn;
                if (turn == null) return;
                RecordTurn(turn);
                if (ReferenceEquals(turn.Unit, _caster))
                {
                    if (_requestLocalFixture &&
                        turn.Status == TurnController.TurnStatus.None)
                    {
                        PrepareRequestLocalTurn(turn);
                        return;
                    }
                    // Repair R2 follow-up: native TurnController.Start sets
                    // Scrolling while the camera pans, then Prepare() calls
                    // InterruptCommands(), which interrupts anything queued
                    // during the scroll. A cast issued while Scrolling ended
                    // as Interrupt without starting (R2b Dog control). Both
                    // fixtures wait for the native preparing/acting state.
                    if (turn.Status != TurnController.TurnStatus.Preparing &&
                        turn.Status != TurnController.TurnStatus.Acting)
                        return;
                    if (_surpriseEntry)
                    {
                        RecordSurpriseState("caster-turn");
                        if (controller.RoundNumber != 0)
                            throw new InvalidOperationException(
                                "The caster had no native round-0 surprise turn; " +
                                DescribeSurprise());
                        _surpriseRoundAtCasterTurn =
                            controller.IsSurprising(_caster);
                    }
                    _diagnostics.Add("caster-turn-ready=status=" + turn.Status +
                        ";round=" + controller.RoundNumber + ";elapsedSeconds=" +
                        _elapsed.Elapsed.TotalSeconds.ToString("F2"));
                    _lastForcedTurn = null;
                    SetScenarioPause(true);
                    _stage = 2;
                    return;
                }
                ForceTurnOnce(turn);
            }

            private void RecordRequestLocalTurnGate(
                CombatController controller)
            {
                if (!_requestLocalFixture || controller == null) return;
                FieldInfo nextField = typeof(CombatController).GetField(
                    "m_NextUnit", BindingFlags.Instance |
                        BindingFlags.NonPublic);
                UnitEntityData next = nextField == null ? null :
                    nextField.GetValue(controller) as UnitEntityData;
                TurnController turn = controller.CurrentTurn;
                string state = "initialized=" + controller.Initialized +
                    ";turnBased=" +
                    CombatController.IsInTurnBasedCombat() +
                    ";playerCombat=" + Game.Instance.Player.IsInCombat +
                    ";paused=" + Game.Instance.IsPaused +
                    ";mode=" + Game.Instance.CurrentMode +
                    ";waiting=" + (controller.WaitingForUI == null ?
                        "<null>" : controller.WaitingForUI.Value + "/" +
                            controller.WaitingForUI.GuardCount) +
                    ";passing=" + CombatController.IsPassing() +
                    ";round=" + controller.RoundNumber +
                    ";current=" + (turn == null ? "<null>" :
                        Identity(turn.Unit) + "/" + turn.Status) +
                    ";next=" + Identity(next) +
                    ";order=" + controller.SortedUnits.Count() +
                    ";caster=" + DescribeCombatGate(_caster) +
                    ";enemy=" + DescribeCombatGate(_enemy);
                if (string.Equals(state, _lastRequestLocalTurnGate,
                        StringComparison.Ordinal)) return;
                _lastRequestLocalTurnGate = state;
                _diagnostics.Add("request-local-turn-gate=" + state);
            }

            private static string DescribeCombatGate(UnitEntityData unit)
            {
                if (unit == null) return "<null>";
                return "combat:" + (unit.CombatState != null &&
                    unit.CombatState.IsInCombat) + "/prepared:" +
                    (unit.CombatState != null &&
                        unit.CombatState.Prepared) + "/visible:" +
                    unit.IsVisibleForPlayer;
            }

            private void CastSummon()
            {
                _failureStage = _kind.ToString().ToLowerInvariant() +
                    "-real-player-cast";
                CombatController controller =
                    Game.Instance.TurnBasedCombatController;
                TurnController current = controller.CurrentTurn;
                if (_kind != ScenarioKind.RtwpControl &&
                    (current == null || !ReferenceEquals(current.Unit, _caster)))
                    throw new InvalidOperationException(
                        "The caster lost the current turn before the cast.");
                _castRound = _kind == ScenarioKind.RtwpControl ? 0 :
                    controller.RoundNumber;
                _evidence.CastRound = _castRound;
                _evidence.TurnBasedAtCast =
                    CombatController.IsInTurnBasedCombat();
                _evidence.CurrentActorBefore = current == null ? "<rtwp>" :
                    Identity(current.Unit);
                _evidence.ActionType = _castAbility.ActionType.ToString();
                _evidence.RuntimeActionType =
                    _castAbility.RuntimeActionType.ToString();
                _evidence.RequireFullRoundAction =
                    _castAbility.RequireFullRoundAction;
                _evidence.BlueprintFullRound =
                    _castAbility.Blueprint.IsFullRoundAction;
                _evidence.Metamagic = _castAbility.MetamagicData == null ?
                    "<none>" : _castAbility.MetamagicData.MetamagicMask
                        .ToString();
                CaptureCasterActions(true);
                _summons.Clear();
                _summonRules.Clear();
                _summonRule = null;
                _postCommandEntityTicks = 0;
                _lastObservedSummonCount = -1;
                _stableSummonEntityTicks = 0;
                _castCaptureActive = true;
                var target = new TargetWrapper(_caster.Position +
                    new Vector3(1.5f, 0f, 0f));
                _evidence.CanTarget = _castAbility.CanTarget(target);
                _castCommand = new UnitUseAbility(_castAbility, target);
                _evidence.CommandType = _castCommand.Type.ToString();
                _evidence.CanStart = _castCommand.CanStart;
                if (_kind == ScenarioKind.Acadamae)
                {
                    _acadamaeCompletedBefore = AcadamaeCastingRuntime
                        .CompletedCount;
                    _acadamaePublicationBefore = AcadamaeCastingRuntime
                        .ResolutionPublicationAttemptCount;
                    AcadamaeSavingThrowTestControl.Queue(20);
                }
                if (!_castAbility.IsAvailable || !_evidence.CanTarget ||
                    !_castCommand.CanStart)
                    throw new InvalidOperationException(
                        "The real summon invocation was unavailable: " +
                        "available=" + _castAbility.IsAvailable +
                        ";target=" + _evidence.CanTarget + ";canStart=" +
                        _castCommand.CanStart + ";reason=" +
                        _castAbility.GetUnavailableReason() + ".");
                _caster.Commands.Run(_castCommand);
                SetScenarioPause(false);
                _failureStage = _kind.ToString().ToLowerInvariant() +
                    "-native-command-resolution";
            }

            private void PollSummonResolution()
            {
                CombatController controller =
                    Game.Instance.TurnBasedCombatController;
                if (_castCommand == null)
                    throw new InvalidOperationException(
                        "The native summon command was not retained.");
                DriveRequestLocalCastCommand();
                if (_castResolutionPolls++ % 60 == 0)
                    RecordCastCommandSnapshot("poll");
                if (_castCommand.IsFinished && !_castCommand.IsStarted)
                {
                    RecordCastCommandSnapshot("finished-before-start");
                    throw new InvalidOperationException(
                        "The native summon command ended before it started; result=" +
                        _castCommand.Result + ".");
                }
                if (!_castCommand.IsStarted) return;
                if (_castCommand.Animation != null &&
                    !_castCommand.Animation.IsActed)
                    _castCommand.Animation.IsActed = true;
                if (!_castCommand.IsActed) return;
                if (_castCommand.ExecutionProcess == null)
                    throw new InvalidOperationException(
                        "The native summon command acted without creating " +
                        "an ability execution process.");
                if (!_castCommand.ExecutionProcess.IsEnded) return;
                if (_castCommand.Animation != null &&
                    !_castCommand.Animation.IsFinished)
                {
                    FinishAnimation(_castCommand.Animation);
                    return;
                }
                if (!_castCommand.IsFinished) return;
                Game.Instance.EntityCreator.Tick();
                foreach (UnitEntityData summon in _summons)
                    RegisterRequestLocalUnit(summon);
                _evidence.CommandResult = _castCommand.Result.ToString();
                if (!string.Equals(_evidence.CommandResult, "Success",
                        StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        "The native summon command did not succeed; result=" +
                        _evidence.CommandResult + ".");
                _evidence.RuleSummonCount = _summons.Count;
                int expectedMinimum = _kind == ScenarioKind.Multiple ? 2 : 1;
                int expectedMaximum = _kind == ScenarioKind.Multiple ? 5 : 1;
                _evidence.ExpectedSummonMinimum = expectedMinimum;
                _evidence.ExpectedSummonMaximum = expectedMaximum;
                if (_requestLocalFixture)
                {
                    _postCommandEntityTicks++;
                    if (_summons.Count == _lastObservedSummonCount)
                        _stableSummonEntityTicks++;
                    else
                    {
                        _lastObservedSummonCount = _summons.Count;
                        _stableSummonEntityTicks = 0;
                    }
                    if (_postCommandEntityTicks > 64)
                        throw new InvalidOperationException(
                            "The request-local EntityCreator did not produce a " +
                            "stable real summon count within 64 native ticks; " +
                            "observed=" + _summons.Count + ".");
                    if (_summons.Count < expectedMinimum ||
                        _stableSummonEntityTicks < 2) return;
                    _diagnostics.Add("request-local-entity-creator=" +
                        "ticks=" + _postCommandEntityTicks +
                        ";stableTicks=" + _stableSummonEntityTicks +
                        ";summons=" + _summons.Count);
                }
                _castCaptureActive = false;
                if (_summons.Count < expectedMinimum ||
                    _summons.Count > expectedMaximum || _summonRule == null ||
                    _summonRules.Count != _summons.Count)
                    throw new InvalidOperationException(
                        "Unexpected real RuleSummonUnit result count; expected=" +
                        expectedMinimum + ".." + expectedMaximum + ";rules=" +
                        _summons.Count + ";correlated=" +
                        _summonRules.Count + ".");
                _evidence.Summon = string.Join("|", _summons.Select(Identity)
                    .ToArray());
                _evidence.ContextAbilityReferenceExact = _summons.All(value =>
                {
                    RuleSummonUnit rule = _summonRules[value];
                    return rule.Context != null &&
                        rule.Context.SourceAbilityContext != null &&
                        ReferenceEquals(rule.Context.SourceAbilityContext
                            .Ability, _castAbility);
                });
                _evidence.ExpectedLifecycleSeconds =
                    (_summonRule.Duration.Seconds +
                        _summonRule.BonusDuration.Seconds).TotalSeconds;
                var dispositions = new List<string>();
                var policies = new List<string>();
                var duplicateDispositions = new List<string>();
                bool duplicateNoOp = true;
                _evidence.SummonInCombatAfterSpawn = true;
                _evidence.SummonInTurnOrderAfterSpawn = true;
                _evidence.SummonInCombatAtFirstTurn = true;
                _evidence.SummonInTurnOrderAtFirstTurn = true;
                _evidence.AppearBuffAfterSpawn = true;
                _evidence.LifecycleSecondsAfterSpawn = double.NaN;
                foreach (UnitEntityData summon in _summons)
                {
                    if (_flightCreature == "stirge")
                    {
                        int nativeBab = summon.Descriptor.Stats.BaseAttackBonus
                            .BaseValue;
                        summon.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
                        _diagnostics.Add("stirge-visual-fixture-bab=" +
                            nativeBab + "->" + summon.Descriptor.Stats
                                .BaseAttackBonus.BaseValue +
                            ";scope=request-local-summon");
                    }
                    RuleSummonUnit rule = _summonRules[summon];
                    double expected = (rule.Duration.Seconds +
                        rule.BonusDuration.Seconds).TotalSeconds;
                    if (Math.Abs(expected -
                            _evidence.ExpectedLifecycleSeconds) > 0.001d)
                        throw new InvalidOperationException(
                            "Multi-summon rule durations diverged.");
                    SummonSameTurnActivationRequest activationRequest;
                    SummonSameTurnActivationDecision activationDecision =
                        SummonSameTurnActivationRuntime.Inspect(rule,
                            out activationRequest);
                    dispositions.Add(activationDecision.Disposition.ToString());
                    string policy = DescribeActivationPolicy(
                        activationRequest, activationDecision);
                    policies.Add(Identity(summon) + "=" + policy);
                    _diagnostics.Add("activation-policy=unit=" +
                        Identity(summon) + ";" + policy + ";abilityType=" +
                        _castAbility.Blueprint.Type + ";descriptor=" +
                        _castAbility.Blueprint.SpellDescriptor + ";spellbook=" +
                        (_castAbility.Spellbook != null));
                    bool duplicateAppearBefore = summon.Descriptor.Buffs.GetBuff(
                        BlueprintRoot.Instance.SystemMechanics
                            .SummonedUnitAppearBuff) != null;
                    Buff duplicateLifecycle = summon.Descriptor.Buffs.GetBuff(
                        BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
                    double duplicateDurationBefore = duplicateLifecycle == null ?
                        -1d : duplicateLifecycle.TimeLeft.TotalSeconds;
                    SummonSameTurnActivationDecision duplicateDecision =
                        SummonSameTurnActivationRuntime.TryRepair(rule);
                    bool duplicateAppearAfter = summon.Descriptor.Buffs.GetBuff(
                        BlueprintRoot.Instance.SystemMechanics
                            .SummonedUnitAppearBuff) != null;
                    duplicateLifecycle = summon.Descriptor.Buffs.GetBuff(
                        BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
                    double duplicateDurationAfter = duplicateLifecycle == null ?
                        -1d : duplicateLifecycle.TimeLeft.TotalSeconds;
                    duplicateDispositions.Add(duplicateDecision.Disposition
                        .ToString());
                    duplicateNoOp = duplicateNoOp &&
                        !duplicateDecision.ShouldRepair &&
                        duplicateAppearBefore == duplicateAppearAfter &&
                        Math.Abs(duplicateDurationBefore -
                            duplicateDurationAfter) <= 0.001d;
                    CaptureSummonState("post-spawn", summon);
                }
                _evidence.ActivationDisposition = string.Join(",",
                    dispositions.ToArray());
                _evidence.ActivationPolicy = string.Join("|",
                    policies.ToArray());
                _evidence.DuplicateDisposition = string.Join(",",
                    duplicateDispositions.ToArray());
                _evidence.DuplicateNoOp = duplicateNoOp;
                _evidence.ExactSummonKind = _flightCreature != null ?
                    _summons.All(value => value.Blueprint != null &&
                        value.Blueprint.name ==
                            ExpandedSummoningIdentityCatalog.UnitSymbol(
                                ExpandedSummoningCatalog.All.Single(creature =>
                                    creature.Key == _flightCreature))
                                .Replace('.', '_').Replace('-', '_')) :
                    _kind != ScenarioKind.Multiple ||
                    _summons.All(value => value.Blueprint != null &&
                        value.Blueprint.name == "KMG_Summoning_Unit_Eagle");
                _evidence.AccelerationCorrelationTrace =
                    SummonAcceleratedInvocationRuntime.DiagnosticTrace;
                _diagnostics.Add("acceleration-correlation=" +
                    _evidence.AccelerationCorrelationTrace);
                CaptureAcadamaeEvidence();
                CaptureCasterActions(false);
                _evidence.CurrentActorAfter = controller.CurrentTurn == null ?
                    (_kind == ScenarioKind.RtwpControl ? "<rtwp>" : "<none>") :
                    Identity(controller.CurrentTurn.Unit);
                _evidence.CasterStillOwnsTurn = _kind !=
                    ScenarioKind.RtwpControl && controller.CurrentTurn != null &&
                    ReferenceEquals(controller.CurrentTurn.Unit, _caster);
                _diagnostics.Add(DescribeEvidence());
                if (_kind != ScenarioKind.RtwpControl &&
                    !_evidence.CasterStillOwnsTurn)
                    throw new InvalidOperationException(
                        "The cast changed current-turn ownership before the " +
                        "caster intentionally ended the turn.");
                SetScenarioPause(false);
                if (_kind != ScenarioKind.RtwpControl)
                    ForceTurnOnce(controller.CurrentTurn);
                _failureStage = _kind == ScenarioKind.RtwpControl ?
                    "observe-rtwp-native-activation" :
                    "observe-first-summon-turn";
                _stage = 4;
            }

            private void PollSummonOpportunity()
            {
                DriveRequestLocalTurnController();
                CombatController controller =
                    Game.Instance.TurnBasedCombatController;
                if (_kind == ScenarioKind.RtwpControl)
                {
                    Game.Instance.EntityCreator.Tick();
                    bool live = _summons.All(value => value != null &&
                        !value.Destroyed && value.IsInState &&
                        value.CombatState.IsInCombat);
                    bool active = _summons.All(value =>
                        Count(_sameCommandsByUnit, value) > 0 ||
                        Count(_sameAttacksByUnit, value) > 0);
                    bool appearanceCleared = _summons.All(value =>
                        value.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance
                            .SystemMechanics.SummonedUnitAppearBuff) == null);
                    if (!live || !active || !appearanceCleared) return;
                    if (_flightCreature != null &&
                        !AllUnitsAtLeast(_flightTargetAttacksByUnit,
                            _flightCreature == "giant-wasp" ? 2 : 1) &&
                        _flightRtwpAttackWaitFrames++ < 600) return;
                    _evidence.RtwpNativeActive = true;
                    _evidence.RtwpNativeAppearanceCleared = true;
                    _evidence.RtwpCurrentTurnAbsent =
                        controller.CurrentTurn == null;
                    _evidence.RtwpTurnOrderAbsent = _summons.All(value =>
                        !controller.SortedUnits.Contains(value));
                    FinalizeOpportunityObservations();
                    return;
                }
                TurnController turn = controller.CurrentTurn;
                if (turn == null) return;
                RecordTurn(turn);
                bool allSameLawful = AllUnitsHave(_sameLawfulByUnit, 1);
                bool allNextLawful = AllUnitsHave(_nextLawfulByUnit, 1);
                bool allFollowingLawful = AllUnitsHave(
                    _followingLawfulByUnit, 1);
                bool summonOwnsTurn = _summons.Contains(turn.Unit);
                if (_kind == ScenarioKind.Acadamae && allSameLawful &&
                    allNextLawful)
                {
                    Game.Instance.EntityCreator.Tick();
                    if (_requestLocalFixture)
                    {
                        bool queued = _summons.All(value =>
                            value != null && value.ShouldBeDestroyed &&
                            value.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance
                                .SystemMechanics.SummonedUnitBuff) == null);
                        _evidence.ExpiredAtExpectedBoundary =
                            controller.RoundNumber >= _castRound + 2 && queued;
                        if (_evidence.ExpiredAtExpectedBoundary)
                            _diagnostics.Add(
                                "request-local-summon-expiration=" +
                                "canonical-lifecycle-removed=True;" +
                                "native-ShouldBeDestroyed=True;" +
                                "EntityDestroyer.Tick=deferred-to-fixture-cleanup;" +
                                "reason=no-loaded-area-persistent-state");
                    }
                    else
                    {
                        Game.Instance.EntityDestroyer.Tick();
                        _evidence.ExpiredAtExpectedBoundary =
                            controller.RoundNumber >= _castRound + 2 &&
                            _summons.All(IsExpired);
                    }
                    if (_evidence.ExpiredAtExpectedBoundary)
                    {
                        FinalizeOpportunityObservations();
                        return;
                    }
                    if (controller.RoundNumber > _castRound + 2)
                    {
                        FinalizeOpportunityObservations();
                        return;
                    }
                }
                else if (_kind == ScenarioKind.NativeControl)
                {
                    if (allFollowingLawful && !summonOwnsTurn)
                    {
                        FinalizeOpportunityObservations();
                        return;
                    }
                    if (controller.RoundNumber > _castRound + 2)
                    {
                        FinalizeOpportunityObservations();
                        return;
                    }
                }
                else if (allNextLawful && !summonOwnsTurn)
                {
                    FinalizeOpportunityObservations();
                    return;
                }
                else if (_kind != ScenarioKind.Acadamae ?
                    controller.RoundNumber > _castRound + 1 :
                    _flightCreature != null &&
                        controller.RoundNumber > _castRound + 2)
                {
                    FinalizeOpportunityObservations();
                    return;
                }
                if (!summonOwnsTurn || _requestLocalFixture &&
                    _preparedSummonTurns.Contains(turn))
                    ForceTurnOnce(turn);
            }

            /// <summary>
            /// The creature's own signature ability, read on its own turn
            /// through the engine's own calculation rather than from the
            /// blueprint.
            ///
            /// <para>For the Shadow Mastiff that is shadow blend: the game
            /// turns the activatable on by itself, so what is measured is
            /// whether the concealment an attacker would consult is actually
            /// there while the creature is taking its turn. Bay is not
            /// exercised here on purpose - its printed spread reaches every
            /// creature in range that is not an evil outsider, which in this
            /// fixture is the party the turn order is built from, so panicking
            /// them would measure the fixture collapsing rather than the
            /// creature behaving. Bay's own rules are qualified by the Sprint
            /// 13 rules gate against the victim list its howl really
            /// produces.</para>
            /// </summary>
            private void ObserveSignatureAbilityOnOwnTurn(
                UnitEntityData summon, int round)
            {
                if (_flightCreature != "shadow-mastiff" ||
                    _evidence.SignatureAbilityObservations.Count >= 4) return;
                ActivatableAbility blend = summon.Descriptor
                    .ActivatableAbilities.Enumerable.FirstOrDefault(value =>
                        value != null && value.Blueprint != null &&
                        value.Blueprint.name ==
                            "KMG_Summoning_Special_ShadowMastiff_ShadowBlend");
                UnitPartConcealment part = summon.Get<UnitPartConcealment>();
                Concealment concealment = _enemy == null ? Concealment.None :
                    UnitPartConcealment.Calculate(_enemy, summon, true);
                bool active = blend != null && blend.IsOn &&
                    concealment == Concealment.Total;
                string observation = "round=" + round + ";blend=" +
                    (blend == null ? "<absent>" : blend.IsOn ? "on" : "off") +
                    ";concealmentPart=" + (part != null) +
                    ";attackerConcealment=" + concealment +
                    ";attacker=" + (_enemy == null ? "<none>" :
                        Identity(_enemy));
                _evidence.SignatureAbilityObservations.Add(observation);
                _diagnostics.Add("signature-ability=" + observation);
                if (active) _evidence.SignatureAbilityActive = true;
            }

            internal void ObserveTurnPrepared(TurnController turn)
            {
                if (turn == null || turn.Unit == null ||
                    !_summons.Contains(turn.Unit) ||
                    !_preparedSummonTurns.Add(turn)) return;
                UnitEntityData summon = turn.Unit;
                int round = Game.Instance.TurnBasedCombatController
                    .RoundNumber;
                Buff appear = summon.Descriptor.Buffs.GetBuff(BlueprintRoot
                    .Instance.SystemMechanics.SummonedUnitAppearBuff);
                bool lawful = summon.CombatState.CanActInCombat &&
                    appear == null && !turn.IsEnding && !turn.IsActed();
                string observation = "round=" + round + ";status=" +
                    turn.Status + ";acted=" + turn.IsActed() +
                    ";canAct=" + summon.CombatState.CanActInCombat +
                    ";able=" + summon.IsAbleToAct() + ";appear=" +
                    (appear != null) + ";standard=" +
                    summon.HasStandardAction() + ";move=" +
                    summon.HasMoveAction() + ";swift=" +
                    summon.HasSwiftAction() + ";lawful=" + lawful;
                _evidence.SummonTurnObservations.Add(observation);
                _diagnostics.Add("summon-turn-prepared=" + observation);
                ObserveSignatureAbilityOnOwnTurn(summon, round);
                bool firstForUnit = Count(_sameTurnsByUnit, summon) == 0 &&
                    Count(_nextTurnsByUnit, summon) == 0;
                _firstSummonTurn.Observe(round);
                _evidence.FirstSummonTurnRound = _firstSummonTurn.OrUnset;
                if (firstForUnit)
                {
                    _evidence.SummonInCombatAtFirstTurn =
                        _evidence.SummonInCombatAtFirstTurn &&
                        summon.CombatState.IsInCombat;
                    _evidence.SummonInTurnOrderAtFirstTurn =
                        _evidence.SummonInTurnOrderAtFirstTurn && Game.Instance
                            .TurnBasedCombatController.SortedUnits.Contains(summon);
                }
                if (lawful) _firstLawfulSummonTurn.Observe(round);
                if (round == _castRound)
                {
                    _sameRoundSummonTurns++;
                    Increment(_sameTurnsByUnit, summon);
                    if (lawful)
                    {
                        _sameRoundLawfulSummonTurns++;
                        Increment(_sameLawfulByUnit, summon);
                    }
                }
                else if (round == _castRound + 1)
                {
                    _nextRoundSummonTurns++;
                    Increment(_nextTurnsByUnit, summon);
                    if (lawful)
                    {
                        _nextRoundLawfulSummonTurns++;
                        Increment(_nextLawfulByUnit, summon);
                    }
                }
                else if (_kind == ScenarioKind.NativeControl &&
                    round == _castRound + 2)
                {
                    _followingRoundSummonTurns++;
                    Increment(_followingTurnsByUnit, summon);
                    if (lawful)
                    {
                        _followingRoundLawfulSummonTurns++;
                        Increment(_followingLawfulByUnit, summon);
                    }
                }
            }

            internal void ObserveSummonCommand(UnitCommand command)
            {
                if (command == null || command.Executor == null ||
                    !_summons.Contains(command.Executor)) return;
                CombatController controller = Game.Instance == null ? null :
                    Game.Instance.TurnBasedCombatController;
                bool rtwp = _kind == ScenarioKind.RtwpControl;
                if (controller == null || !rtwp &&
                    (controller.CurrentTurn == null ||
                     !ReferenceEquals(controller.CurrentTurn.Unit,
                        command.Executor))) return;
                int round = rtwp ? 0 : controller.RoundNumber;
                _firstSummonCommand.Observe(rtwp ? -1 : round);
                if (round == _castRound)
                {
                    _sameRoundSummonCommands++;
                    Increment(_sameCommandsByUnit, command.Executor);
                }
                else if (round == _castRound + 1)
                {
                    _nextRoundSummonCommands++;
                    Increment(_nextCommandsByUnit, command.Executor);
                }
                _summonCommandObjects.Add(
                    new KeyValuePair<int, UnitCommand>(round, command));
                TimingFor(command).QueuedRound = round;
                var useAbility = command as UnitUseAbility;
                string observation = "round=" + round + ";type=" +
                    command.Type + ";command=" + command.GetType().FullName +
                    ";ability=" + (useAbility == null || useAbility.Spell == null ?
                        "<none>" : useAbility.Spell.Blueprint.name);
                _evidence.SummonCommands.Add(observation);
                _diagnostics.Add("summon-command=" + observation);
            }

            internal void ObserveSummonAttack(RuleAttackWithWeapon attack)
            {
                if (attack == null || attack.Initiator == null ||
                    !_summons.Contains(attack.Initiator)) return;
                CombatController controller = Game.Instance == null ? null :
                    Game.Instance.TurnBasedCombatController;
                bool rtwp = _kind == ScenarioKind.RtwpControl;
                if (controller == null || !rtwp &&
                    (controller.CurrentTurn == null ||
                     !ReferenceEquals(controller.CurrentTurn.Unit,
                        attack.Initiator))) return;
                int round = rtwp ? 0 : controller.RoundNumber;
                _firstSummonAttack.Observe(rtwp ? -1 : round);
                if (round == _castRound)
                {
                    _sameRoundSummonAttacks++;
                    Increment(_sameAttacksByUnit, attack.Initiator);
                }
                else if (round == _castRound + 1)
                    _nextRoundSummonAttacks++;
                if (_flightCreature != null && ReferenceEquals(
                    attack.Target, _enemy) && attack.Weapon != null)
                {
                    Increment(_flightTargetAttacksByUnit, attack.Initiator);
                    ObserveFlightImpactGeometry(attack);
                }
                _diagnostics.Add("summon-attack=round=" + round +
                    ";target=" + Identity(attack.Target) +
                    ";weapon=" + (attack.Weapon == null ? "<none>" :
                        attack.Weapon.Blueprint.name) +
                    ";hit=" + (attack.AttackRoll != null && attack.AttackRoll.IsHit));
            }

            // Every resolved sting gets its own entry here, before anything
            // about the picture can make the rest of the observer give up.
            private void ObserveWaspSting(RuleAttackWithWeapon attack)
            {
                bool isSting = GiantWaspVisualSting.IsSting(attack);
                try
                {
                    UnitEntityView source = attack.Initiator.View;
                    GiantWaspVisualSting sting = source == null ? null :
                        source.GetComponent<GiantWaspVisualSting>();
                    string missing = source == null ? "no-wasp-view" :
                        attack.Target.View == null ? "no-target-view" :
                        sting == null || !sting.isActiveAndEnabled ?
                            "no-active-pose" : null;
                    _waspStings.Resolved(isSting, missing, attack,
                        missing == null ? sting.ImpactOf : null,
                        () => sting.MeasureBakedGap());
                }
                catch (Exception exception)
                { if (isSting) _waspStings.NotMeasured(exception.GetType().Name); }
            }

            private void ObserveFlightImpactGeometry(RuleAttackWithWeapon attack)
            {
                if (_flightCreature == "giant-wasp") ObserveWaspSting(attack);
                if (_flightImpactSamples.Count >= 8) return;
                UnitEntityView source = attack.Initiator.View;
                UnitEntityView target = attack.Target.View;
                SkinnedMeshRenderer mesh = source == null ? null : source
                    .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .FirstOrDefault(value => value != null &&
                        value.sharedMesh != null);
                SkinnedMeshRenderer targetRenderer = target == null ? null :
                    target.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(value => value != null && value.enabled &&
                        value.sharedMesh != null &&
                        value.sharedMesh.vertexCount >= 100 &&
                        value.bones != null && value.bones.Length >= 8)
                    .OrderByDescending(value => value.bones.Length)
                    .ThenByDescending(value => value.bounds.size.sqrMagnitude)
                    .FirstOrDefault();
                string weapon = attack.Weapon.Blueprint == null ? "<null>" :
                    attack.Weapon.Blueprint.name;
                if (mesh == null || targetRenderer == null)
                {
                    _flightImpactSamples.Add("weapon=" + weapon +
                        ";sourceView=" + (source != null) +
                        ";targetView=" + (target != null) +
                        ";sourceMesh=" + (mesh != null) +
                        ";targetRenderer=" + (targetRenderer != null));
                    return;
                }
                Bounds targetBounds = targetRenderer.bounds;
                string[] anchors = _flightCreature == "giant-wasp" ?
                    new[] { "Tail" } : _flightCreature == "stirge" ?
                    new[] { "Head" } :
                    new[] { "Jaw", "Head", "L_Foot0", "R_Foot0" };
                string distances = string.Join(",", anchors.Select(name =>
                {
                    Transform bone = (mesh.bones ?? Array.Empty<Transform>())
                        .FirstOrDefault(value => value != null &&
                            value.name == name);
                    return name + "=" + (bone == null ? "missing" :
                        Vector3.Distance(bone.position,
                            targetBounds.ClosestPoint(bone.position))
                            .ToString("0.###", CultureInfo.InvariantCulture));
                }).ToArray());
                string weightedSurface = DescribeFlightWeightedSurface(
                    mesh, targetBounds, anchors);
                EagleAttackVisualLunge lunge = source
                    .GetComponent<EagleAttackVisualLunge>();
                GiantWaspVisualSting waspSting = source
                    .GetComponent<GiantWaspVisualSting>();
                StirgeVisualTouch stirgeTouch = source
                    .GetComponent<StirgeVisualTouch>();
                if (_flightCreature == "stirge")
                {
                    _stirgeBakedGaps.Add(stirgeTouch == null ?
                        float.PositiveInfinity : stirgeTouch.BakedGap);
                    _stirgeTipInside.Add(stirgeTouch == null ||
                        stirgeTouch.TipInside);
                    _stirgeForwardDots.Add(stirgeTouch == null ? -1f :
                        stirgeTouch.ModelForwardDot);
                }
                Vector3 toward = targetBounds.center - source.transform.position;
                toward.y = 0f;
                Vector3 facing = source.transform.forward;
                facing.y = 0f;
                float facingDot = toward.sqrMagnitude < 0.0001f ||
                    facing.sqrMagnitude < 0.0001f ? 0f :
                    Vector3.Dot(toward.normalized, facing.normalized);
                _flightImpactSamples.Add("weapon=" + weapon +
                    ";mesh=" + mesh.sharedMesh.name +
                    ";sourceBounds=" + mesh.bounds.center.ToString("F2") +
                    "/" + mesh.bounds.size.ToString("F2") +
                    ";rendererScale=" + mesh.transform.lossyScale.ToString("F2") +
                    ";eagleLunge=" + (lunge == null ? "<none>" :
                        lunge.Describe()) +
                    ";waspSting=" + (waspSting == null ? "<none>" :
                        waspSting.Describe(attack)) +
                    ";stirgeTouch=" + (stirgeTouch == null ? "<none>" :
                        stirgeTouch.Describe()) +
                    ";viewForwardDot=" + facingDot.ToString("0.###",
                        CultureInfo.InvariantCulture) +
                    ";targetRenderer=" + targetRenderer.name +
                    ";targetMesh=" + targetRenderer.sharedMesh.name +
                    ";targetBones=" + targetRenderer.bones.Length +
                    ";targetSize=" + targetBounds.size.ToString("F2") +
                    ";target=" + targetBounds.center.ToString("F2") +
                    ";source=" + source.transform.position.ToString("F2") +
                    ";distances=" + distances +
                    ";weightedSurface=" + weightedSurface);
                _diagnostics.Add("flight-impact-geometry=" +
                    _flightImpactSamples[_flightImpactSamples.Count - 1]);
                if (_flightCreature == "stirge" &&
                    !_stirgeAttackCaptured && attack.AttackRoll != null &&
                    attack.AttackRoll.IsHit)
                {
                    _stirgeAttackCaptured = true;
                    string fileName = "stirge-native-attack-overhead.png";
                    string capture = RuntimeTestRunner
                        .WriteExpandedSummoningOverheadStrikeCapture(
                            attack.Initiator, attack.Target,
                            _request.EvidenceDirectory, fileName);
                    StirgeAttachComponent attach = StirgeAttachComponent.Find(
                        attack.Initiator);
                    bool primaryExact = attach != null &&
                        ReferenceEquals(attach.TouchWeapon,
                            attack.Weapon.Blueprint) &&
                        ReferenceEquals(attack.Initiator.Body.PrimaryHand
                            .MaybeWeapon, attack.Weapon);
                    bool initiatorBusy = attack.Initiator.Get<Kingmaker.UnitLogic
                        .Parts.UnitPartGrappleInitiator>() != null;
                    bool targetBusy = attack.Target.Get<Kingmaker.UnitLogic
                        .Parts.UnitPartGrappleTarget>() != null;
                    _diagnostics.Add("stirge-native-attack-overhead=" +
                        capture + ";touch=" +
                        (attack.AttackRoll != null &&
                            attack.AttackRoll.AttackType == AttackType.Touch) +
                        ";hit=" + (attack.AttackRoll != null &&
                            attack.AttackRoll.IsHit) + ";attached=" +
                        ReferenceEquals(StirgeHoldComponent.AttachedTarget(
                            attack.Initiator), attack.Target) +
                        ";attachComponent=" + (attach != null) +
                        ";nativeEventCalls=" + (attach == null ? -1 :
                            attach.NativeEventCalls) +
                        ";nativeFallbackCalls=" + (attach == null ? -1 :
                            attach.NativeFallbackCalls) +
                        ";primaryExact=" + primaryExact +
                        ";initiatorPart=" + initiatorBusy +
                        ";targetPart=" + targetBusy +
                        ";targetDead=" + attack.Target.Descriptor.State.IsDead);
                    if (capture.StartsWith("png=" + fileName + ";",
                            StringComparison.Ordinal))
                        _files.Add(Path.Combine(_request.EvidenceDirectory,
                            fileName));
                }
                if (_flightCreature == "giant-wasp" &&
                    _waspImpactCaptures < 2)
                {
                    string fileName = "giant-wasp-" +
                        (_kind == ScenarioKind.RtwpControl ? "rtwp" :
                            "turn-based") + "-impact-" +
                        (_waspImpactCaptures + 1) + ".png";
                    _waspImpactCaptures++;
                    try
                    {
                        string capture = RuntimeTestRunner
                            .WriteExpandedSummoningPartyCameraCapture(
                                attack.Initiator, _request.EvidenceDirectory,
                                fileName);
                        _diagnostics.Add("wasp-impact-camera=" + capture);
                        if (capture.StartsWith("png=" + fileName + ";",
                                StringComparison.Ordinal))
                            _files.Add(Path.Combine(_request.EvidenceDirectory,
                                fileName));
                        string overheadName = fileName.Replace(".png",
                            "-overhead.png");
                        string overhead = RuntimeTestRunner
                            .WriteExpandedSummoningOverheadStrikeCapture(
                                attack.Initiator, attack.Target,
                                _request.EvidenceDirectory, overheadName);
                        _diagnostics.Add("wasp-impact-overhead=" + overhead);
                        if (overhead.StartsWith("png=" + overheadName + ";",
                                StringComparison.Ordinal))
                            _files.Add(Path.Combine(_request.EvidenceDirectory,
                                overheadName));
                        string tailName = fileName.Replace(".png",
                            "-tail-aim.png");
                        _diagnostics.Add("wasp-tail-aim-probe=" +
                            ProbeWaspTailAim(attack, mesh, targetBounds,
                                tailName));
                        string frameName = fileName.Replace(".png",
                            "-tail-frame.png");
                        WaspTailAimFrameProbe frameProbe = source.gameObject
                            .AddComponent<WaspTailAimFrameProbe>();
                        frameProbe.Begin(mesh, targetBounds, attack.Initiator,
                            attack.Target, _request.EvidenceDirectory,
                            frameName, result =>
                            {
                                _diagnostics.Add("wasp-tail-frame-probe=" +
                                    result);
                                if (result.Contains("png=" + frameName + ";"))
                                    _files.Add(Path.Combine(
                                        _request.EvidenceDirectory,
                                        frameName));
                            });
                    }
                    catch (Exception error)
                    {
                        _diagnostics.Add("wasp-impact-camera=unavailable:" +
                            error.GetType().Name);
                    }
                }
            }

            private string ProbeWaspTailAim(RuleAttackWithWeapon attack,
                SkinnedMeshRenderer renderer, Bounds targetBounds,
                string fileName)
            {
                Transform[] bones = renderer.bones;
                int tailIndex = Array.FindIndex(bones, value => value != null &&
                    value.name == "Tail");
                BoneWeight[] weights = renderer.sharedMesh.boneWeights;
                if (tailIndex < 0 || weights == null || weights.Length == 0)
                    return "unavailable:tail-bone-or-weights";
                Transform tail = bones[tailIndex];
                Quaternion native = tail.rotation;
                Mesh baked = new Mesh();
                try
                {
                    renderer.BakeMesh(baked);
                    Vector3[] vertices = baked.vertices;
                    if (vertices == null || vertices.Length != weights.Length)
                        return "unavailable:baked-weight-count";
                    int tipIndex = -1;
                    float longest = -1f;
                    for (int index = 0; index < vertices.Length; index++)
                    {
                        BoneWeight weight = weights[index];
                        bool tailOwned =
                            (weight.boneIndex0 == tailIndex &&
                                weight.weight0 >= 0.75f) ||
                            (weight.boneIndex1 == tailIndex &&
                                weight.weight1 >= 0.75f) ||
                            (weight.boneIndex2 == tailIndex &&
                                weight.weight2 >= 0.75f) ||
                            (weight.boneIndex3 == tailIndex &&
                                weight.weight3 >= 0.75f);
                        if (!tailOwned) continue;
                        Vector3 point = BakedFlightVertexWorld(renderer,
                            vertices[index]);
                        float length = (point - tail.position).sqrMagnitude;
                        if (length <= longest) continue;
                        longest = length;
                        tipIndex = index;
                    }
                    if (tipIndex < 0) return "unavailable:no-tail-tip";
                    Vector3 before = BakedFlightVertexWorld(renderer,
                        vertices[tipIndex]);
                    Vector3 target = targetBounds.ClosestPoint(tail.position);
                    Vector3 currentDirection = before - tail.position;
                    Vector3 targetDirection = target - tail.position;
                    if (currentDirection.sqrMagnitude < 0.001f ||
                        targetDirection.sqrMagnitude < 0.001f)
                        return "unavailable:degenerate-aim";
                    float beforeGap = Vector3.Distance(before,
                        targetBounds.ClosestPoint(before));
                    tail.rotation = Quaternion.FromToRotation(
                        currentDirection, targetDirection) * native;
                    renderer.BakeMesh(baked);
                    Vector3 after = BakedFlightVertexWorld(renderer,
                        baked.vertices[tipIndex]);
                    float afterGap = Vector3.Distance(after,
                        targetBounds.ClosestPoint(after));
                    string capture = RuntimeTestRunner
                        .WriteExpandedSummoningOverheadStrikeCapture(
                            attack.Initiator, attack.Target,
                            _request.EvidenceDirectory, fileName);
                    if (capture.StartsWith("png=" + fileName + ";",
                            StringComparison.Ordinal))
                        _files.Add(Path.Combine(_request.EvidenceDirectory,
                            fileName));
                    return "tipVertex=" + tipIndex + ";pivot=" +
                        tail.position.ToString("F2") + ";before=" +
                        before.ToString("F2") + ";after=" +
                        after.ToString("F2") + ";target=" +
                        targetBounds.center.ToString("F2") + ";angle=" +
                        Quaternion.Angle(native, tail.rotation).ToString("0.#",
                            CultureInfo.InvariantCulture) + ";gap=" +
                        beforeGap.ToString("0.###", CultureInfo.InvariantCulture) +
                        "->" + afterGap.ToString("0.###",
                            CultureInfo.InvariantCulture) + ";inside=" +
                        targetBounds.Contains(after) + ";" + capture;
                }
                catch (Exception error)
                { return "unavailable:" + error.GetType().Name; }
                finally
                {
                    tail.rotation = native;
                    UnityEngine.Object.Destroy(baked);
                }
            }

            private static string DescribeFlightWeightedSurface(
                SkinnedMeshRenderer renderer, Bounds targetBounds,
                string[] anchors)
            {
                Mesh baked = new Mesh();
                try
                {
                    renderer.BakeMesh(baked);
                    Vector3[] vertices = baked.vertices;
                    BoneWeight[] weights = renderer.sharedMesh.boneWeights;
                    Transform[] bones = renderer.bones;
                    if (vertices == null || weights == null ||
                        vertices.Length != weights.Length)
                        return "unavailable:vertex-weight-count";
                    Vector3 minimum = new Vector3(float.MaxValue,
                        float.MaxValue, float.MaxValue);
                    Vector3 maximum = new Vector3(float.MinValue,
                        float.MinValue, float.MinValue);
                    for (int index = 0; index < vertices.Length; index++)
                    {
                        Vector3 world = BakedFlightVertexWorld(renderer,
                            vertices[index]);
                        minimum = Vector3.Min(minimum, world);
                        maximum = Vector3.Max(maximum, world);
                    }
                    string surfaces = string.Join(",", anchors.Select(name =>
                    {
                        int bone = Array.FindIndex(bones, value =>
                            value != null && value.name == name);
                        if (bone < 0) return name + "=missing";
                        int count = 0;
                        float nearest = float.MaxValue;
                        Vector3 nearestPoint = Vector3.zero;
                        for (int index = 0; index < vertices.Length; index++)
                        {
                            BoneWeight weight = weights[index];
                            bool influenced =
                                (weight.boneIndex0 == bone && weight.weight0 >= 0.25f) ||
                                (weight.boneIndex1 == bone && weight.weight1 >= 0.25f) ||
                                (weight.boneIndex2 == bone && weight.weight2 >= 0.25f) ||
                                (weight.boneIndex3 == bone && weight.weight3 >= 0.25f);
                            if (!influenced) continue;
                            Vector3 point = BakedFlightVertexWorld(renderer,
                                vertices[index]);
                            float distance = Vector3.Distance(point,
                                targetBounds.ClosestPoint(point));
                            if (distance < nearest)
                            {
                                nearest = distance;
                                nearestPoint = point;
                            }
                            count++;
                        }
                        return name + "=" + count + "/" +
                            (count == 0 ? "none" : nearest.ToString("0.###",
                                CultureInfo.InvariantCulture) + "@" +
                                nearestPoint.ToString("F2"));
                    }).ToArray());
                    return "bakedBounds=" + ((minimum + maximum) * 0.5f)
                        .ToString("F2") + "/" + (maximum - minimum)
                        .ToString("F2") + ";tips=" + surfaces;
                }
                catch (Exception error)
                {
                    return "unavailable:" + error.GetType().Name;
                }
                finally
                {
                    UnityEngine.Object.Destroy(baked);
                }
            }

            private static Vector3 BakedFlightVertexWorld(
                SkinnedMeshRenderer renderer, Vector3 vertex)
            {
                // Unity's BakeMesh has already applied the renderer's scale.
                // TransformPoint would apply the 0.30 Eagle view scale again.
                return renderer.transform.position +
                    renderer.transform.rotation * vertex;
            }

            private void ForceTurnOnce(TurnController turn)
            {
                if (ReferenceEquals(turn, _lastForcedTurn)) return;
                if (_forcedTurns >= 48)
                    throw new InvalidOperationException(
                        "The native turn loop did not reach the expected " +
                        "summon opportunity within 48 turns.");
                SetScenarioPause(false);
                turn.ForceToEnd(true);
                if (_requestLocalFixture)
                    CompleteRequestLocalTurnEnd(turn);
                _lastForcedTurn = turn;
                _forcedTurns++;
            }

            private void CompleteRequestLocalTurnEnd(TurnController turn)
            {
                MethodInfo end = typeof(TurnController).GetMethods(
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .SingleOrDefault(method => method.Name == "End" &&
                        method.ReturnType == typeof(void) &&
                        method.GetParameters().Length == 0);
                if (end == null)
                    throw new MissingMethodException(
                        "TurnController exact End() method");
                string before = turn.Status.ToString();
                end.Invoke(turn, null);
                string after = turn.Status.ToString();
                if (turn.Status != TurnController.TurnStatus.Ended)
                    throw new InvalidOperationException(
                        "The exact native TurnController.End method did not " +
                        "finish the request-local turn; status=" + after + ".");
                if (!_requestLocalEndCompletionObserved)
                {
                    _requestLocalEndCompletionObserved = true;
                    _diagnostics.Add("request-local-end-completion=" +
                        "native ForceToEnd then exact TurnController.End;" +
                        "status=" + before + "->" + after + ";" +
                        "CombatController remains actor/round owner");
                }
            }

            private void RecordTurn(TurnController turn)
            {
                if (ReferenceEquals(turn, _lastTurn)) return;
                _lastTurn = turn;
                string value = "round=" + Game.Instance
                    .TurnBasedCombatController.RoundNumber + ";unit=" +
                    Identity(turn == null ? null : turn.Unit) + ";status=" +
                    (turn == null ? "<none>" : turn.Status.ToString()) +
                    ";acted=" + (turn != null && turn.IsActed());
                _turns.Add(value);
                _diagnostics.Add("turn=" + value);
                if (_surpriseEntry && Game.Instance.TurnBasedCombatController
                        .RoundNumber <= 1)
                    RecordSurpriseState("turn");
            }

            private void CaptureCasterActions(bool before)
            {
                var cooldown = _caster.CombatState.Cooldown;
                if (before)
                {
                    _evidence.CasterSwiftBefore = cooldown.SwiftAction;
                    _evidence.CasterStandardBefore = cooldown.StandardAction;
                    _evidence.CasterMoveBefore = cooldown.MoveAction;
                    _evidence.CasterHasSwiftBefore = _caster.HasSwiftAction();
                    _evidence.CasterHasStandardBefore =
                        _caster.HasStandardAction();
                    _evidence.CasterHasMoveBefore = _caster.HasMoveAction();
                }
                else
                {
                    _evidence.CasterSwiftAfter = cooldown.SwiftAction;
                    _evidence.CasterStandardAfter = cooldown.StandardAction;
                    _evidence.CasterMoveAfter = cooldown.MoveAction;
                    _evidence.CasterHasSwiftAfter = _caster.HasSwiftAction();
                    _evidence.CasterHasStandardAfter =
                        _caster.HasStandardAction();
                    _evidence.CasterHasMoveAfter = _caster.HasMoveAction();
                }
            }

            private void CaptureSummonState(string stage,
                UnitEntityData summon)
            {
                Buff appear = summon.Descriptor.Buffs.GetBuff(BlueprintRoot
                    .Instance.SystemMechanics.SummonedUnitAppearBuff);
                Buff lifecycle = summon.Descriptor.Buffs.GetBuff(BlueprintRoot
                    .Instance.SystemMechanics.SummonedUnitBuff);
                CombatController controller = Game.Instance
                    .TurnBasedCombatController;
                string row = "stage=" + stage + ";unit=" + Identity(summon) +
                    ";live=" + (!summon.Destroyed && summon.IsInState) +
                    ";inCombat=" + summon.CombatState.IsInCombat +
                    ";initiative=" + summon.CombatState.Initiative +
                    ";initiativeCooldown=" + summon.CombatState.Cooldown
                        .Initiative.ToString("R", CultureInfo.InvariantCulture) +
                    ";canAct=" + summon.CombatState.CanActInCombat +
                    ";appear=" + (appear != null) + ";appearTime=" +
                    (appear == null ? "<none>" : appear.TimeLeft.ToString()) +
                    ";lifecycle=" + (lifecycle == null ? "<none>" :
                        lifecycle.TimeLeft.ToString()) + ";turnOrder=" +
                    controller.SortedUnits.Contains(summon) + ";round=" +
                    controller.RoundNumber + ";current=" +
                    (controller.CurrentTurn == null ? "<none>" :
                        Identity(controller.CurrentTurn.Unit));
                _evidence.SummonStates.Add(row);
                _diagnostics.Add("summon-state=" + row);
                if (stage == "post-spawn")
                {
                    _evidence.SummonInCombatAfterSpawn =
                        _evidence.SummonInCombatAfterSpawn &&
                        summon.CombatState.IsInCombat;
                    _evidence.SummonInTurnOrderAfterSpawn =
                        _evidence.SummonInTurnOrderAfterSpawn &&
                        controller.SortedUnits.Contains(summon);
                    _evidence.AppearBuffAfterSpawn =
                        _evidence.AppearBuffAfterSpawn && appear != null;
                    double seconds = lifecycle == null ? -1d :
                        lifecycle.TimeLeft.TotalSeconds;
                    _evidence.LifecycleSecondsBySummon.Add(Identity(summon) +
                        "=" + seconds.ToString("R",
                            CultureInfo.InvariantCulture));
                    _evidence.LifecycleSecondsAfterSpawn = double.IsNaN(
                        _evidence.LifecycleSecondsAfterSpawn) ? seconds :
                        Math.Min(_evidence.LifecycleSecondsAfterSpawn, seconds);
                }
            }

            private void CaptureAcadamaeEvidence()
            {
                _evidence.SlotAvailableAfter = _castSlot != null &&
                    _castSlot.Available;
                if (_kind != ScenarioKind.Acadamae) return;
                _evidence.AcadamaeModeOn = _acadamaeMode != null &&
                    _acadamaeMode.IsOn;
                _evidence.AcadamaeCompletedDelta =
                    AcadamaeCastingRuntime.CompletedCount -
                    _acadamaeCompletedBefore;
                _evidence.AcadamaePublicationDelta =
                    AcadamaeCastingRuntime.ResolutionPublicationAttemptCount -
                    _acadamaePublicationBefore;
                _evidence.AcadamaeSavePassed =
                    AcadamaeCastingRuntime.LastSavePassed;
                _evidence.AcadamaeNaturalRoll =
                    AcadamaeCastingRuntime.LastNaturalRoll;
                _evidence.AcadamaeDifficultyClass =
                    AcadamaeCastingRuntime.LastDifficultyClass;
                _evidence.AcadamaeFatigueDisposition =
                    AcadamaeCastingRuntime.LastFatigueDisposition;
                _evidence.CasterFatigued = _caster.Descriptor.State
                    .HasCondition(UnitCondition.Fatigued);
                _evidence.CasterExhausted = _caster.Descriptor.State
                    .HasCondition(UnitCondition.Exhausted);
            }

            private void FinalizeOpportunityObservations()
            {
                _evidence.AccelerationCorrelationTrace =
                    SummonAcceleratedInvocationRuntime.DiagnosticTrace;
                _diagnostics.Add("acceleration-correlation-final=" +
                    _evidence.AccelerationCorrelationTrace);
                _evidence.FirstLawfulSummonTurnRound =
                    _firstLawfulSummonTurn.OrUnset;
                _evidence.SameRoundSummonTurns = _sameRoundSummonTurns;
                _evidence.SameRoundLawfulSummonTurns =
                    _sameRoundLawfulSummonTurns;
                _evidence.NextRoundSummonTurns = _nextRoundSummonTurns;
                _evidence.NextRoundLawfulSummonTurns =
                    _nextRoundLawfulSummonTurns;
                _evidence.FollowingRoundSummonTurns =
                    _followingRoundSummonTurns;
                _evidence.FollowingRoundLawfulSummonTurns =
                    _followingRoundLawfulSummonTurns;
                _evidence.FirstSummonCommandRound =
                    _firstSummonCommand.OrUnset;
                _evidence.SameRoundSummonCommands =
                    _sameRoundSummonCommands;
                _evidence.NextRoundSummonCommands =
                    _nextRoundSummonCommands;
                _evidence.FirstSummonAttackRound =
                    _firstSummonAttack.OrUnset;
                _evidence.SameRoundSummonAttacks =
                    _sameRoundSummonAttacks;
                _evidence.NextRoundSummonAttacks =
                    _nextRoundSummonAttacks;
                _evidence.Turns = _turns.ToArray();
                foreach (KeyValuePair<int, UnitCommand> entry in
                    _summonCommandObjects)
                {
                    UnitCommand command = entry.Value;
                    var useAbility = command as UnitUseAbility;
                    string executed = "round=" + entry.Key + ";unit=" +
                        Identity(command.Executor) + ";type=" + command.Type +
                        ";command=" + command.GetType().Name + ";ability=" +
                        (useAbility == null || useAbility.Spell == null ?
                            "<none>" : useAbility.Spell.Blueprint.name) +
                        ";started=" + command.IsStarted + ";acted=" +
                        command.IsActed + ";finished=" + command.IsFinished +
                        ";result=" + command.Result;
                    _evidence.SummonCommands.Add("final-state:queueRound-" + executed);
                    _diagnostics.Add("summon-command-final-state=queueRound-" + executed);
                }
                foreach (UnitEntityData summon in _summons)
                {
                    KeyValuePair<UnitCommand, SummonCommandTiming>[] own =
                        _commandTimings.Where(entry => ReferenceEquals(
                            entry.Key.Executor, summon)).ToArray();
                    SummonFirstActionDisposition disposition =
                        SummonActionTimingPolicy.Classify(
                            own.Select(entry => entry.Value), _castRound);
                    SummonCommandTiming first = SummonActionTimingPolicy
                        .FirstAction(own.Select(entry => entry.Value));
                    UnitCommand firstCommand = first == null ? null :
                        own.First(entry => ReferenceEquals(entry.Value, first)).Key;
                    string firstAction = "first-action:unit=" +
                        Identity(summon) + ";castRound=" + _castRound +
                        ";disposition=" + disposition + (firstCommand == null ?
                            "" : ";actedRound=" + first.ActedRound +
                            ";queuedRound=" + first.QueuedRound +
                            ";gameSeconds=" + (first.ActedGameSeconds ?? -1)
                                .ToString("F2") + ";cost=" + firstCommand.Type +
                            ";command=" + firstCommand.GetType().Name +
                            ";ability=" + CommandAbilityName(firstCommand) +
                            ";result=" + first.ResultAtAct);
                    _evidence.SummonCommands.Add(firstAction);
                    _diagnostics.Add(firstAction);
                    _evidence.UnitOpportunities.Add(Identity(summon) +
                        ";same=" + Count(_sameTurnsByUnit, summon) + "/" +
                        Count(_sameLawfulByUnit, summon) + ";next=" +
                        Count(_nextTurnsByUnit, summon) + "/" +
                        Count(_nextLawfulByUnit, summon) + ";following=" +
                        Count(_followingTurnsByUnit, summon) + "/" +
                        Count(_followingLawfulByUnit, summon) +
                        ";commands=" +
                        Count(_sameCommandsByUnit, summon) + "/" +
                        Count(_nextCommandsByUnit, summon) + ";attacks=" +
                        Count(_sameAttacksByUnit, summon));
                    if (!IsExpired(summon))
                        CaptureSummonState("observation-end", summon);
                    else
                    {
                        string row = "stage=observation-end;unit=" +
                            Identity(summon) + ";expired=true;destroyed=" +
                            summon.Destroyed + ";inState=" + summon.IsInState;
                        _evidence.SummonStates.Add(row);
                        _diagnostics.Add("summon-state=" + row);
                    }
                }
                AddAssertions();
                _stage = 5;
            }

            private bool AllUnitsHave(
                IDictionary<UnitEntityData, int> values, int expected)
            {
                return _summons.Count > 0 && _summons.All(value =>
                    Count(values, value) == expected);
            }

            private static int Count(
                IDictionary<UnitEntityData, int> values,
                UnitEntityData unit)
            {
                int result;
                return values.TryGetValue(unit, out result) ? result : 0;
            }

            private static int CountOccurrences(string value, string token)
            {
                if (string.IsNullOrEmpty(value) ||
                    string.IsNullOrEmpty(token)) return 0;
                int count = 0;
                int offset = 0;
                while ((offset = value.IndexOf(token, offset,
                    StringComparison.Ordinal)) >= 0)
                {
                    count++;
                    offset += token.Length;
                }
                return count;
            }

            private static void Increment(
                IDictionary<UnitEntityData, int> values,
                UnitEntityData unit)
            {
                values[unit] = Count(values, unit) + 1;
            }

            private static bool IsExpired(UnitEntityData unit)
            {
                return unit == null || unit.Destroyed || !unit.IsInState ||
                    Game.Instance == null || Game.Instance.State == null ||
                    !Game.Instance.State.Units.All.Contains(unit);
            }

            private void AddAssertions()
            {
                string path = "action=" + _evidence.ActionType +
                    ";runtime=" + _evidence.RuntimeActionType +
                    ";fullRound=" + _evidence.RequireFullRoundAction +
                    ";blueprintFullRound=" + _evidence.BlueprintFullRound +
                    ";metamagic=" + _evidence.Metamagic + ";ruleCast=" +
                    _evidence.RuleCastCount + ";spawn=" +
                    _evidence.SpawnActionCount + ";summon=" +
                    _evidence.RuleSummonCount + ";slot=" +
                    _evidence.SlotAvailableBefore + "->" +
                    _evidence.SlotAvailableAfter;
                bool realPath = _evidence.CommandResult == "Success" &&
                    _evidence.RuleCastCount == 1 &&
                    _evidence.SpawnActionCount == 1 &&
                    _evidence.RuleSummonCount >=
                        _evidence.ExpectedSummonMinimum &&
                    _evidence.RuleSummonCount <=
                        _evidence.ExpectedSummonMaximum &&
                    _evidence.ContextAbilityReferenceExact &&
                    _evidence.SlotAvailableBefore &&
                    !_evidence.SlotAvailableAfter;
                Add(_kind == ScenarioKind.Quickened ?
                        "quickened-real-player-path" :
                        "summon-real-player-path",
                    "actual prepared spellbook invocation through UnitUseAbility, RuleCastSpell, ContextActionSpawnMonster, and RuleSummonUnit",
                    path, realPath,
                    "exact installed runtime objects and reference identity");

                if (_flightCreature != null)
                    Add((_flightCreature == "giant-wasp" ||
                            _flightCreature == "stirge" ? "sprint10-flight-" :
                            "sprint9-flight-") + _flightCreature + "-" +
                            (_kind == ScenarioKind.RtwpControl ? "rtwp" :
                                _kind == ScenarioKind.NativeControl ?
                                    "ordinary-turn-based" : "turn-based"),
                        "the exact flying creature is summoned through its own-tier parent and lands the required native weapon rules on the exact hostile in the requested combat mode",
                        "creature=" + _flightCreature + ";exact=" +
                            _evidence.ExactSummonKind + ";turnBased=" +
                            _evidence.TurnBasedAtCast + ";targetAttacks=" +
                            string.Join(",", _summons.Select(value =>
                                Count(_flightTargetAttacksByUnit, value))
                                .ToArray()) + ";rtwpWaitFrames=" +
                            _flightRtwpAttackWaitFrames,
                        _summons.Count == 1 && _evidence.ExactSummonKind &&
                            _evidence.TurnBasedAtCast ==
                                (_kind != ScenarioKind.RtwpControl) &&
                            AllUnitsAtLeast(_flightTargetAttacksByUnit,
                                _flightCreature == "giant-wasp" ? 2 : 1),
                        "RuleSummonUnit, native combat mode and correlated RuleAttackWithWeapon target identity");

                if (_flightCreature == "shadow-mastiff" &&
                    _kind == ScenarioKind.NativeControl)
                    Add("sprint13-shadow-mastiff-ordinary-turn-based-signature",
                        "shadow blend is active on the creature's own turn, and the concealment an attacker's rule would consult reads Total",
                        "observations[" + string.Join("|",
                            _evidence.SignatureAbilityObservations.ToArray()) +
                            "]",
                        _evidence.SignatureAbilityObservations.Count > 0 &&
                            _evidence.SignatureAbilityActive,
                        "the live activatable and the engine's own UnitPartConcealment.Calculate against the exact hostile");

                if (_flightCreature == "giant-wasp")
                    Add("sprint10-giant-wasp-visible-sting-" +
                            (_kind == ScenarioKind.RtwpControl ? "rtwp" :
                                "turn-based"),
                        "both native sting hits place the baked original stinger within 0.25 m of the hostile renderer in the same weapon event",
                        _waspStings.Describe(), _waspStings.Passed,
                        "instance-local pose sampled in each native RuleAttackWithWeapon.OnTrigger, not a cached prior attack");

                if (_flightCreature == "stirge")
                    Add("sprint10-stirge-visible-contact",
                        "the original proboscis reaches within 0.20 m of the hostile renderer without entering its bounds on a native touch attack",
                        "bakedGaps=" + string.Join(",",
                            _stirgeBakedGaps.Select(value => value.ToString(
                                "0.###", CultureInfo.InvariantCulture))
                                .ToArray()) + ";inside=" +
                            string.Join(",", _stirgeTipInside.Select(value =>
                                value.ToString()).ToArray()) +
                            ";modelForwardDots=" + string.Join(",",
                                _stirgeForwardDots.Select(value =>
                                    value.ToString("0.###",
                                        CultureInfo.InvariantCulture))
                                    .ToArray()),
                        _stirgeBakedGaps.Count >= 1 &&
                            _stirgeBakedGaps.Count == _stirgeTipInside.Count &&
                            _stirgeBakedGaps.Count == _stirgeForwardDots.Count &&
                            _stirgeBakedGaps.All(value =>
                                value >= 0f && value <= 0.20f) &&
                            _stirgeTipInside.All(value => !value) &&
                            _stirgeForwardDots.All(value => value >= 0.80f),
                        "instance-local baked mesh sampled in the exact native RuleAttackWithWeapon event");

                if (_flightCreature == "stirge")
                    Add("sprint10-stirge-native-attack-overhead",
                        "one native touch attack against the exact hostile has a live overhead visual capture",
                        string.Join("|", _diagnostics.Where(value =>
                            value.StartsWith("stirge-native-attack-overhead=",
                                StringComparison.Ordinal)).ToArray()),
                        _files.Any(value => Path.GetFileName(value) ==
                            "stirge-native-attack-overhead.png") &&
                            _diagnostics.Any(value => value.Contains(
                                ";touch=True;hit=True;attached=True")),
                        "native RuleAttackWithWeapon, Stirge session attachment and read-only camera capture; art image requires visual inspection");

                if (_kind == ScenarioKind.RtwpControl)
                {
                    Add("rtwp-native-summon-activation",
                        "RTwP remains native: its appearance completes, no TB state is created, and native summon AI activates",
                        "turnBased=" + _evidence.TurnBasedAtCast +
                            ";decision=" + _evidence.ActivationDisposition +
                            ";appear=" + _evidence.AppearBuffAfterSpawn +
                            "->" +
                            _evidence.RtwpNativeAppearanceCleared +
                            ";currentTurnAbsent=" +
                            _evidence.RtwpCurrentTurnAbsent +
                            ";turnOrderAbsent=" +
                            _evidence.RtwpTurnOrderAbsent +
                            ";active=" + _evidence.RtwpNativeActive +
                            ";commands=" + _sameRoundSummonCommands,
                        !_evidence.TurnBasedAtCast &&
                        AllDispositions(_evidence.ActivationDisposition,
                            SummonSameTurnActivationDisposition
                                .RealTimeWithPause) &&
                        _evidence.AppearBuffAfterSpawn &&
                        _evidence.RtwpNativeAppearanceCleared &&
                        _evidence.RtwpCurrentTurnAbsent &&
                        _evidence.RtwpTurnOrderAbsent &&
                        _evidence.RtwpNativeActive &&
                        _sameRoundSummonCommands > 0 && _forcedTurns == 0,
                        "native combat state and UnitCommands.Run; no artificial CurrentTurn");
                    Add("rtwp-duration-native",
                        "RTwP lifecycle remains exact native duration",
                        DurationObserved(), AcceleratedDurationExact(),
                        "canonical SummonedUnitBuff");
                    Add("rtwp-duplicate-observation",
                        "repeat observation changes no canonical buff",
                        _evidence.DuplicateDisposition + ";noOp=" +
                            _evidence.DuplicateNoOp,
                        AllDispositions(_evidence.DuplicateDisposition,
                            SummonSameTurnActivationDisposition
                                .RealTimeWithPause) &&
                        _evidence.DuplicateNoOp,
                        "production RTwP fail-closed policy");
                }
                else if (_kind == ScenarioKind.NativeControl)
                {
                    Add("ordinary-native-and-acadamae-off",
                        "mode OFF remains native Full-Round and receives no Acadamae consequence",
                        path + ";mode=" + _evidence.AcadamaeModeOn +
                            ";acadamaeDelta=" +
                            _evidence.AcadamaeCompletedDelta,
                        _evidence.RequireFullRoundAction &&
                        _evidence.BlueprintFullRound &&
                        !_evidence.AcadamaeModeOn &&
                        _evidence.AcadamaeCompletedDelta == 0 &&
                        AllDispositions(_evidence.ActivationDisposition,
                            SummonSameTurnActivationDisposition
                                .NativeFullRoundInvocation),
                        "actual Acadamae feat/toggle OFF plus native AbilityData");
                    Add("ordinary-native-scheduling",
                        "native appearance lock blocks any cast-round entry and the next-round entry; the first lawful opportunity is castRound+2",
                        OpportunitiesObserved(),
                        _summons.All(value =>
                            Count(_sameTurnsByUnit, value) <= 1) &&
                        AllUnitsHave(_sameLawfulByUnit, 0) &&
                        AllUnitsHave(_nextTurnsByUnit, 1) &&
                        AllUnitsHave(_nextLawfulByUnit, 0) &&
                        AllUnitsHave(_followingTurnsByUnit, 1) &&
                        AllUnitsHave(_followingLawfulByUnit, 1) &&
                        _evidence.FirstLawfulSummonTurnRound ==
                            _castRound + 2,
                        "unmodified native appearance lock and TurnController");
                    Add("ordinary-native-duration",
                        "native Full-Round grace remains exactly six seconds",
                        DurationObserved(),
                        _evidence.AppearBuffAfterSpawn &&
                        Math.Abs(_evidence.LifecycleSecondsAfterSpawn -
                            (_evidence.ExpectedLifecycleSeconds +
                             SummonSameTurnActivationPolicy
                                .NativeGraceSeconds)) <= 1d,
                        "canonical native appearance and lifecycle buffs");
                    Add("cancelled-summon-no-activation",
                        "real prepared command rejected before range creates no rule, unit, or slot spend",
                        _evidence.CancelledControlDetails,
                        _evidence.CancelledControlPassed,
                        "actual AbilityData and UnitUseAbility pre-run cancellation boundary");
                    Add("non-summon-spawn-unaffected",
                        "ordinary EntityCreator unit receives no summon lifecycle or activation handling",
                        _evidence.NonSummonControlDetails,
                        _evidence.NonSummonControlPassed,
                        "live non-summon BlueprintUnit control");
                }
                else
                {
                    UnitCommand.CommandType expectedAction =
                        _kind == ScenarioKind.Acadamae ?
                            UnitCommand.CommandType.Standard :
                            UnitCommand.CommandType.Swift;
                    if (!_surpriseEntry)
                    Add(_kind == ScenarioKind.Acadamae ?
                            "acadamae-caster-actions-preserved" :
                            "quickened-caster-actions-preserved",
                        expectedAction + " spent; all lawful remaining caster actions and current-turn ownership preserved",
                        CasterActionsObserved(),
                        _evidence.CasterStillOwnsTurn &&
                        (_kind == ScenarioKind.Acadamae ?
                            _evidence.CasterStandardAfter >= 5.999f &&
                            _evidence.CasterMoveAfter >= 2.999f &&
                            _evidence.CasterMoveAfter <= 3.001f &&
                            !_evidence.CasterHasStandardAfter &&
                            _evidence.CasterHasSwiftAfter &&
                            !_evidence.CasterHasMoveAfter :
                            _evidence.CasterSwiftAfter >= 5.999f &&
                            !_evidence.CasterHasSwiftAfter &&
                            _evidence.CasterHasStandardAfter &&
                            _evidence.CasterHasMoveAfter) &&
                        _evidence.ActionType == expectedAction.ToString() &&
                        _evidence.RuntimeActionType ==
                            expectedAction.ToString() &&
                        !_evidence.RequireFullRoundAction &&
                        _evidence.BlueprintFullRound,
                        "native UnitCombatState cooldowns and CurrentTurn");
                    Add("accelerated-summon-enrollment",
                        "every genuine summon reaches native combat, initiative, and turn-order readiness before the caster turn is released",
                        "postSpawn=" + _evidence.SummonInCombatAfterSpawn +
                            "/" + _evidence.SummonInTurnOrderAfterSpawn +
                            ";firstTurn=" +
                            _evidence.SummonInCombatAtFirstTurn + "/" +
                            _evidence.SummonInTurnOrderAtFirstTurn +
                            ";nativeJoin=" + CountOccurrences(
                                _evidence.AccelerationCorrelationTrace,
                                "enrollment-native-join=joined:True") +
                            ";trace=" +
                            _evidence.AccelerationCorrelationTrace,
                        _evidence.SummonInCombatAtFirstTurn &&
                        _evidence.SummonInTurnOrderAtFirstTurn &&
                        _evidence.AccelerationCorrelationTrace.Contains(
                            "enrollment-turn-tick=NativeReady") &&
                        !_evidence.AccelerationCorrelationTrace.Contains(
                            "enrollment-turn-tick=TimedOut") &&
                        !_evidence.AccelerationCorrelationTrace.Contains(
                            "enrollment-native-join=failed-open") &&
                        CountOccurrences(
                            _evidence.AccelerationCorrelationTrace,
                            "enrollment-native-join=joined:True") ==
                            _summons.Count,
                        "RuleSummonUnit, UnitEntityData.JoinCombat, UnitCombatPrepareController, and SortedUnits");
                    if (!_surpriseEntry)
                    Add("accelerated-summon-current-round-opportunity",
                        "every spawned unit receives exactly one lawful cast-round opportunity",
                        OpportunitiesObserved(),
                        AllUnitsHave(_sameTurnsByUnit, 1) &&
                        AllUnitsHave(_sameLawfulByUnit, 1) &&
                        _firstLawfulSummonTurn.Is(_castRound),
                        "spawned-unit identity plus exact round-correlated turns");
                    if (!_surpriseEntry)
                    Add("accelerated-summon-next-round-normal",
                        "every surviving spawned unit receives exactly one normal following-round opportunity",
                        OpportunitiesObserved(),
                        AllUnitsHave(_nextTurnsByUnit, 1) &&
                        AllUnitsHave(_nextLawfulByUnit, 1),
                        "same unit identities in castRound+1");
                    if (_requestLocalFixture)
                        Add("compatibility-native-turn-driver",
                            "save-free compatibility qualification drives only the exact native combat controller and spell command inside a synchronously restored Default-mode scope",
                            "turnDriver=" +
                                _requestLocalTurnDriverObserved +
                                ";commandDriver=" +
                                _requestLocalCommandDriverObserved +
                                ";restoredMode=" +
                                Game.Instance.CurrentMode,
                            _requestLocalTurnDriverObserved &&
                            _requestLocalCommandDriverObserved &&
                            _summonPatchAuditPassed &&
                            _requestLocalCombatControllerSubscribed &&
                            _requestLocalSummonCombatJoinObserved &&
                            _requestLocalTurnStartObserved,
                            "CombatController.Tick, UnitCommands.Run, UnitUseAbility, and AbilityExecutionProcess");
                    if (_requestLocalFixture)
                        Add("compatibility-request-local-spawn-placement",
                            "only unavailable main-menu navigation and ground projection are supplied while the real summon graph remains native",
                            "nearest=" +
                                _spawnNearestNodeBypassObserved +
                                ";places=" +
                                _spawnPlacesBypassObserved +
                                ";ground=" +
                                _spawnGroundProjectionBypassObserved,
                            _spawnNearestNodeBypassObserved &&
                            _spawnPlacesBypassObserved &&
                            _spawnGroundProjectionBypassObserved,
                            "ObstacleAnalyzer and FreePlaceSelector request-local Harmony prefixes; ContextActionSpawnMonster and RuleSummonUnit remain native");
                    else
                    {
                        if (!_surpriseEntry)
                        Add("accelerated-summon-native-ai",
                            "every summon issues native commands in current and following lawful turns",
                            string.Join(" | ", _evidence.UnitOpportunities
                                .ToArray()),
                            AllUnitsAtLeast(_sameCommandsByUnit, 1) &&
                            AllUnitsAtLeast(_nextCommandsByUnit, 1),
                            "UnitCommands.Run correlated to exact summon and CurrentTurn");
                        if (_kind == ScenarioKind.Quickened &&
                            _flightCreature == null)
                            Add("accelerated-summon-single-action",
                                "tier-one dog resolves exactly one weapon rule in its one cast-round opportunity",
                                "first=" + _firstSummonAttack.OrUnset +
                                    ";current=" + _sameRoundSummonAttacks,
                                _firstSummonAttack.Is(_castRound) &&
                                _sameRoundSummonAttacks == 1,
                                "RuleAttackWithWeapon correlated to summon CurrentTurn");
                    }
                    Add("accelerated-summon-duration",
                        "lifecycle equals RuleSummonUnit duration without Full-Round grace",
                        DurationObserved(), AcceleratedDurationExact(),
                        "canonical SummonedUnitBuff and exact rule durations");
                    Add("accelerated-summon-duplicate-callback",
                        "every repeated exact-unit callback is AlreadyEligible and changes no canonical buff",
                        _evidence.DuplicateDisposition + ";noOp=" +
                            _evidence.DuplicateNoOp,
                        AllDispositions(_evidence.DuplicateDisposition,
                            SummonSameTurnActivationDisposition
                                .AlreadyEligible) &&
                        _evidence.DuplicateNoOp,
                        "stateless per-unit canonical-state normalization");
                    if (_surpriseEntry)
                    {
                        string rows = string.Join(" | ", _diagnostics.Where(
                            value => value.StartsWith("surprise-", StringComparison.Ordinal) ||
                                value.StartsWith("first-action:", StringComparison.Ordinal))
                            .ToArray());
                        Add("surprise-native-round-zero",
                            "a real party attack opened combat, the engine formed a surprise round, and the caster cast in its own round-0 turn while Surprising",
                            rows, _castRound == 0 && _surpriseRoundAtCasterTurn,
                            "CombatController.IsSurprising/IsSurprised/RoundNumber at the native caster turn");
                        Add("surprise-summon-first-action-observed",
                            "the summon's first legal native action is recorded at its act boundary (round reported, not asserted)",
                            rows, _summons.Count > 0 && _summons.All(summon =>
                                SummonActionTimingPolicy.FirstAction(
                                    _commandTimings.Where(entry => ReferenceEquals(
                                        entry.Key.Executor, summon)).Select(entry =>
                                            entry.Value)) != null),
                            "IUnitCommandActHandler boundary with the round current at the act");
                    }
                    if (_kind == ScenarioKind.Acadamae)
                    {
                        Add("acadamae-standard-save-and-slot",
                            "ON cast is Standard, spends one slot, resolves exactly one successful Fortitude save, and applies no fatigue",
                            "mode=" + _evidence.AcadamaeModeOn +
                                ";completed=" +
                                _evidence.AcadamaeCompletedDelta +
                                ";published=" +
                                _evidence.AcadamaePublicationDelta +
                                ";save=" + _evidence.AcadamaeSavePassed +
                                ";roll=" + _evidence.AcadamaeNaturalRoll +
                                ";dc=" + _evidence.AcadamaeDifficultyClass +
                                ";fatigue=" +
                                _evidence.AcadamaeFatigueDisposition,
                            _evidence.AcadamaeModeOn &&
                            _evidence.AcadamaeCompletedDelta == 1 &&
                            _evidence.AcadamaePublicationDelta == 1 &&
                            _evidence.AcadamaeSavePassed &&
                            _evidence.AcadamaeNaturalRoll == 20 &&
                            !_evidence.CasterFatigued &&
                            !_evidence.CasterExhausted,
                            "existing Acadamae command/rule correlation and native save");
                        if (_flightCreature != null && !_surpriseEntry)
                            Add("acadamae-named-creature-cast-round-action",
                                "the named creature's first legal native action reaches its act boundary in the round its Acadamae cast resolved",
                                string.Join(" | ", _evidence.SummonCommands
                                    .Where(value => value.StartsWith(
                                        "first-action:", StringComparison.Ordinal) ||
                                        value.StartsWith("boundary:",
                                            StringComparison.Ordinal))
                                    .ToArray()),
                                _summons.Count > 0 && _summons.All(summon =>
                                    SummonActionTimingPolicy.Classify(
                                        _commandTimings.Where(entry =>
                                            ReferenceEquals(entry.Key.Executor,
                                                summon)).Select(entry =>
                                                    entry.Value), _castRound) ==
                                    SummonFirstActionDisposition.ActedInCastRound),
                                "IUnitCommandActHandler boundary for the exact summon, stamped with the round current at the act");
                        if (_flightCreature == null)
                        Add("accelerated-summon-expiration",
                            "two-round caster-level duration grants current and next opportunities then reaches native destruction at castRound+2",
                            "duration=" + DurationObserved() +
                                ";expired=" +
                                _evidence.ExpiredAtExpectedBoundary,
                            Math.Abs(_evidence.ExpectedLifecycleSeconds - 12d)
                                <= 0.001d &&
                            _evidence.ExpiredAtExpectedBoundary,
                            _requestLocalFixture ?
                                "canonical SummonedUnitBuff removal and native ShouldBeDestroyed queue; fixture-owned cleanup because no area persistence is loaded" :
                                "canonical SummonedUnitBuff expiration and entity removal");
                    }
                    if (_kind == ScenarioKind.Multiple)
                        Add("multiple-kmg-summon-opportunities",
                            "actual KMG Eagle 1d4+1 creates 2..5 exact units and every unit receives one opportunity exactly once",
                            "count=" + _evidence.RuleSummonCount +
                                ";exact=" + _evidence.ExactSummonKind +
                                ";units=" + string.Join(" | ",
                                    _evidence.UnitOpportunities.ToArray()),
                            _evidence.RuleSummonCount >= 2 &&
                            _evidence.RuleSummonCount <= 5 &&
                            _evidence.ExactSummonKind &&
                            AllUnitsHave(_sameTurnsByUnit, 1) &&
                            AllUnitsHave(_sameLawfulByUnit, 1) &&
                            AllUnitsHave(_nextTurnsByUnit, 1) &&
                            AllUnitsHave(_nextLawfulByUnit, 1),
                            "KMG logical root and per-spawn RuleSummonUnit identity");
                }
                Add("runtime-cleanup-pending", "evaluated during finally",
                    "pending", true,
                    "request-local unit and game-state snapshots");
            }

            private bool AllUnitsAtLeast(
                IDictionary<UnitEntityData, int> values, int minimum)
            {
                return _summons.Count > 0 && _summons.All(value =>
                    Count(values, value) >= minimum);
            }

            private static bool AllDispositions(string value,
                SummonSameTurnActivationDisposition expected)
            {
                if (string.IsNullOrWhiteSpace(value)) return false;
                string expectedValue = expected.ToString();
                string[] values = value.Split(',');
                return values.Length > 0 && values.All(candidate =>
                    string.Equals(candidate, expectedValue,
                        StringComparison.Ordinal));
            }

            private bool AcceleratedDurationExact()
            {
                return _evidence.LifecycleSecondsBySummon.Count ==
                    _summons.Count && Math.Abs(
                        _evidence.LifecycleSecondsAfterSpawn -
                        _evidence.ExpectedLifecycleSeconds) <= 1d;
            }

            private string DurationObserved()
            {
                return "expected=" + _evidence.ExpectedLifecycleSeconds
                    .ToString("0.###", CultureInfo.InvariantCulture) +
                    ";minimumRemaining=" +
                    _evidence.LifecycleSecondsAfterSpawn.ToString("0.###",
                        CultureInfo.InvariantCulture) + ";units=" +
                    string.Join("|", _evidence.LifecycleSecondsBySummon
                        .ToArray());
            }

            private string OpportunitiesObserved()
            {
                return "current=" + _sameRoundSummonTurns + "/" +
                    _sameRoundLawfulSummonTurns + ";next=" +
                    _nextRoundSummonTurns + "/" +
                    _nextRoundLawfulSummonTurns + ";units=" +
                    string.Join(" | ", _evidence.UnitOpportunities.ToArray());
            }

            private string CasterActionsObserved()
            {
                return "swift=" + _evidence.CasterSwiftBefore + "->" +
                    _evidence.CasterSwiftAfter + ";standard=" +
                    _evidence.CasterStandardBefore + "->" +
                    _evidence.CasterStandardAfter + ";move=" +
                    _evidence.CasterMoveBefore + "->" +
                    _evidence.CasterMoveAfter + ";has=" +
                    _evidence.CasterHasSwiftBefore + "/" +
                    _evidence.CasterHasStandardBefore + "/" +
                    _evidence.CasterHasMoveBefore + "->" +
                    _evidence.CasterHasSwiftAfter + "/" +
                    _evidence.CasterHasStandardAfter + "/" +
                    _evidence.CasterHasMoveAfter + ";current=" +
                    _evidence.CasterStillOwnsTurn;
            }

            internal void ObserveRuleCast(RuleCastSpell rule)
            {
                if (rule == null || _caster == null ||
                    !_castCaptureActive ||
                    !ReferenceEquals(rule.Initiator, _caster)) return;
                _evidence.RuleCastCount++;
                _evidence.RuleCastSuccess = rule.Success;
            }

            internal void ObserveSpawnAction(ContextActionSpawnMonster action)
            {
                if (action != null && _caster != null && _castCaptureActive)
                    _evidence.SpawnActionCount++;
            }

            internal void ObserveSummonRule(RuleSummonUnit rule)
            {
                if (rule == null || _caster == null ||
                    !_castCaptureActive ||
                    !ReferenceEquals(rule.Initiator, _caster) ||
                    rule.SummonedUnit == null) return;
                RegisterRequestLocalUnit(rule.SummonedUnit);
                if (_summonRule == null) _summonRule = rule;
                _summonRules[rule.SummonedUnit] = rule;
                if (!_summons.Contains(rule.SummonedUnit))
                    _summons.Add(rule.SummonedUnit);
            }

            internal void ObserveFailure(string boundary, Exception exception)
            {
                _diagnostics.Add("observer-exception=" + boundary + ":" +
                    exception);
            }

            /// <summary>Surveys open floor so the hostile stands beyond its
            /// own native out-of-combat vision (8.5 m) of every party unit
            /// while a party opener 1 m behind the wizard still sees it within
            /// the party's 11.7 m and has a clear native line of sight.</summary>
            private Vector3 SurpriseHostilePosition()
            {
                if (AstarPath.active == null)
                    throw new InvalidOperationException(
                        "Native ambush survey has no navigation graph.");
                Vector3 origin = _caster.Position;
                UnitEntityData[] party = Game.Instance.Player.Party.Where(
                    unit => unit != null && unit.IsInGame).ToArray();
                for (int index = 0; index < 16; index++)
                {
                    float angle = index * 22.5f;
                    Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    Pathfinding.NNInfo hostile = AstarPath.active.GetNearest(
                        origin + direction * 10f);
                    Pathfinding.NNInfo opener = AstarPath.active.GetNearest(
                        origin - direction * 1f);
                    if (hostile.node == null || !hostile.node.Walkable ||
                        opener.node == null || !opener.node.Walkable) continue;
                    Vector3 point = hostile.clampedPosition;
                    Vector3 openerPoint = opener.clampedPosition;
                    if (Vector3.Distance(point, origin + direction * 10f) > 0.75f ||
                        Vector3.Distance(openerPoint, origin - direction * 1f) > 0.75f)
                        continue;
                    float openerDistance = GeometryUtils.Distance2D(openerPoint, point);
                    if (openerDistance < 9.5f || openerDistance > 11.2f) continue;
                    if (!party.All(unit => GeometryUtils.Distance2D(unit.Position,
                            point) >= 9.5f)) continue;
                    if (!_caster.HasLOS(point) || !_caster.HasLOS(point, openerPoint))
                        continue;
                    _surpriseOpenerPosition = openerPoint;
                    _diagnostics.Add("surprise-survey=angle=" + angle.ToString("F1") +
                        ";hostile=" + point.ToString("F2") + ";opener=" +
                        openerPoint.ToString("F2") + ";openerDistance=" +
                        openerDistance.ToString("F2") + ";partyMinDistance=" +
                        party.Min(unit => GeometryUtils.Distance2D(unit.Position,
                            point)).ToString("F2") + ";party=" + party.Length);
                    return point;
                }
                throw new InvalidOperationException(
                    "Native ambush precondition not met: no surveyed open-floor point keeps " +
                    "the hostile beyond 9.5 m of every party unit while the opener sees it.");
            }

            private void OpenCombatWithNativeSurpriseAttack()
            {
                _failureStage = "surprise-native-entry";
                if (_requestLocalFixture)
                    throw new InvalidOperationException(
                        "Native surprise entry needs the loaded working-save area.");
                if (Game.Instance.Player.IsInCombat)
                    throw new InvalidOperationException(
                        "The party was already in combat before the surprise entry.");
                _opener = Game.Instance.EntityCreator.SpawnUnit(_casterBlueprint,
                    _surpriseOpenerPosition, Quaternion.identity,
                    _caster.HoldingState);
                Game.Instance.EntityCreator.Tick();
                if (_opener == null || !_opener.IsInState)
                    throw new InvalidOperationException(
                        "The disposable opener did not enter the live area.");
                if (!Game.Instance.Player.Party.Contains(_opener))
                    Game.Instance.Player.Party.Add(_opener);
                _opener.Descriptor.Stats.HitPoints.BaseValue = 10000;
                _opener.Descriptor.State.Immortality.Retain();
                // A ranged opener: the hostile must stay beyond its own native
                // 8.5 m out-of-combat vision of every party unit until the
                // offensive action, so nobody walks into its detection.
                var crossbow = new Kingmaker.Items.ItemEntityWeapon(
                    BlueprintLibraryLookup.RequireExact<
                        Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>(
                        BlueprintBootstrap.Library,
                        "19a5092244dcf99478dcd73c974828b1",
                        "native light crossbow"));
                if (_opener.Body.PrimaryHand.HasItem)
                    _opener.Body.PrimaryHand.RemoveItem(false);
                _opener.Body.PrimaryHand.InsertItem(crossbow);
                UnitEntityData[] party = Game.Instance.Player.Party.Where(
                    unit => unit != null && unit.IsInGame).ToArray();
                string awareness = string.Join(",", party.Select(unit =>
                    Identity(unit) + ":dist=" + GeometryUtils.Distance2D(
                        unit.Position, _enemy.Position).ToString("F2") +
                    ";hostileSees=" + _enemy.HasLOS(unit.Position) +
                    ";hostileRemembers=" + (_enemy.Memory != null &&
                        _enemy.Memory.Contains(unit)) + ";inCombat=" +
                    unit.IsInCombat).ToArray());
                bool hostileUnaware = party.All(unit => !_enemy.HasLOS(unit.Position) &&
                    (_enemy.Memory == null || !_enemy.Memory.Contains(unit)) &&
                    !unit.IsInCombat) && !_enemy.IsInCombat;
                bool openerSees = _opener.HasLOS(_enemy.Position);
                bool ranged = _opener.Body.PrimaryHand.MaybeWeapon != null &&
                    _opener.Body.PrimaryHand.MaybeWeapon.Blueprint.IsRanged;
                _diagnostics.Add("surprise-preentry=hostile=" + Identity(_enemy) +
                    ";hostileVision=" + _enemy.VisionRangeMeters.ToString("F1") +
                    ";hostileInCombat=" + _enemy.IsInCombat + ";openerSeesHostile=" +
                    openerSees + ";openerVision=" + _opener.VisionRangeMeters
                        .ToString("F1") + ";openerWeapon=" + (_opener.Body.PrimaryHand
                        .MaybeWeapon == null ? "<none>" : _opener.Body.PrimaryHand
                        .MaybeWeapon.Blueprint.name) + ";party=" + awareness);
                if (!hostileUnaware || !openerSees || !ranged)
                    throw new InvalidOperationException(
                        "Native ambush precondition not met: hostileUnaware=" +
                        hostileUnaware + ";openerSees=" + openerSees + ";ranged=" +
                        ranged + ".");
                _openerAttack = new UnitAttack(_enemy);
                _opener.Commands.Run(_openerAttack);
                _fixtureJoinedCombat = true;
                _surpriseEntryStartedSeconds = _elapsed.Elapsed.TotalSeconds;
                _diagnostics.Add("surprise-entry=opener=" + Identity(_opener) +
                    ";command=UnitAttack;target=" + Identity(_enemy) +
                    ";partyInCombat=" + Game.Instance.Player.IsInCombat +
                    ";gameSeconds=" + Game.Instance.TimeController.GameTime
                        .TotalSeconds.ToString("F2"));
            }

            private string SurpriseFlags(CombatController controller,
                UnitEntityData unit)
            {
                if (unit == null) return "<none>";
                return Identity(unit) + ":inCombat=" + unit.IsInCombat +
                    ";ordered=" + controller.SortedUnits.Contains(unit) +
                    ";surprising=" + controller.IsSurprising(unit) +
                    ";surprised=" + controller.IsSurprised(unit) +
                    ";actingSurprise=" + controller.IsActingSurpriseCommands(unit) +
                    ";initiative=" + unit.CombatState.Initiative +
                    ";standard=" + unit.HasStandardAction() +
                    ";move=" + unit.HasMoveAction() +
                    ";sinceSurpriseAction=" + (Game.Instance.TimeController.GameTime -
                        unit.CombatState.LastSurpriseActionTime).TotalSeconds.ToString("F1");
            }

            private string DescribeSurprise()
            {
                CombatController controller = Game.Instance.TurnBasedCombatController;
                return "round=" + controller.RoundNumber + ";initialized=" +
                    controller.Initialized + ";partyInCombat=" +
                    Game.Instance.Player.IsInCombat + ";caster{" +
                    SurpriseFlags(controller, _caster) + "};opener{" +
                    SurpriseFlags(controller, _opener) + "};enemy{" +
                    SurpriseFlags(controller, _enemy) + "};openerAttack=" +
                    (_openerAttack == null ? "<none>" : "started:" +
                        _openerAttack.IsStarted + "/acted:" + _openerAttack.IsActed +
                        "/finished:" + _openerAttack.IsFinished + "/result:" +
                        _openerAttack.Result) + ";summons=" + string.Join(",",
                        _summons.Select(summon => "{" + SurpriseFlags(controller,
                            summon) + "}").ToArray());
            }

            private void RecordSurpriseState(string reason)
            {
                if (_surpriseRows >= 40) return;
                _surpriseRows++;
                CombatController controller = Game.Instance.TurnBasedCombatController;
                string row = "surprise-state:reason=" + reason + ";current=" +
                    (controller.CurrentTurn == null ? "<none>" :
                        Identity(controller.CurrentTurn.Unit) + "/" +
                        controller.CurrentTurn.Status) + ";" + DescribeSurprise();
                _diagnostics.Add(row);
                _evidence.SummonCommands.Add(row);
            }

            private SummonCommandTiming TimingFor(UnitCommand command)
            {
                SummonCommandTiming timing;
                if (!_commandTimings.TryGetValue(command, out timing))
                {
                    timing = new SummonCommandTiming { Sequence = ++_commandSequence,
                        QueuedRound = -1 };
                    _commandTimings[command] = timing;
                }
                return timing;
            }

            private static string CommandAbilityName(UnitCommand command)
            {
                var use = command as UnitUseAbility;
                return use == null || use.Spell == null ? "<none>" :
                    use.Spell.Blueprint.name;
            }

            /// <summary>Native start/act/end boundary for an exact summon's
            /// command or the exact cast command, with the round current at
            /// that event (never the queue round).</summary>
            internal void ObserveCommandBoundary(string kind, UnitCommand command)
            {
                if (command == null || command.Executor == null) return;
                bool cast = ReferenceEquals(command, _castCommand);
                bool opener = _openerAttack != null &&
                    ReferenceEquals(command, _openerAttack);
                if (!cast && !opener && !_summons.Contains(command.Executor)) return;
                CombatController controller = Game.Instance == null ? null :
                    Game.Instance.TurnBasedCombatController;
                int round = controller == null ? -1 : controller.RoundNumber;
                double seconds = Game.Instance.TimeController.GameTime.TotalSeconds;
                SummonCommandTiming timing = TimingFor(command);
                if (kind == "start" && !timing.StartedRound.HasValue)
                    timing.StartedRound = round;
                else if (kind == "act" && !timing.ActedRound.HasValue)
                {
                    timing.ActedRound = round;
                    timing.ActedGameSeconds = seconds;
                    timing.ResultAtAct = command.Result.ToString();
                }
                else if (kind == "end" && !timing.EndedRound.HasValue)
                {
                    timing.EndedRound = round;
                    timing.ResultAtEnd = command.Result.ToString();
                }
                string row = "boundary:" + kind + ";cast=" + cast +
                    (opener ? ";opener=True" : "") + ";unit=" +
                    Identity(command.Executor) + ";round=" + round +
                    ";currentTurn=" + (controller == null || controller.CurrentTurn ==
                        null ? "<none>" : Identity(controller.CurrentTurn.Unit)) +
                    ";gameSeconds=" + seconds.ToString("F2") + ";cost=" +
                    command.Type + ";command=" + command.GetType().Name +
                    ";ability=" + CommandAbilityName(command) + ";result=" +
                    command.Result + ";queuedRound=" + timing.QueuedRound;
                _evidence.SummonCommands.Add(row);
                _diagnostics.Add(row);
            }

            private void RecordCastCommandSnapshot(string reason)
            {
                if (_castCommand == null || _castSnapshots >= 24) return;
                _castSnapshots++;
                CombatController controller = Game.Instance.TurnBasedCombatController;
                TurnController turn = controller.CurrentTurn;
                Spellbook book = _castAbility == null ? null : _castAbility.Spellbook;
                string row = "cast-command-snapshot:reason=" + reason +
                    ";elapsedSeconds=" + _elapsed.Elapsed.TotalSeconds.ToString("F2") +
                    ";round=" + controller.RoundNumber + ";castRound=" + _castRound +
                    ";currentTurn=" + (turn == null ? "<none>" : Identity(turn.Unit) +
                        "/" + turn.Status) +
                    ";running=" + _castCommand.IsRunning +
                    ";started=" + _castCommand.IsStarted + ";acted=" +
                    _castCommand.IsActed + ";finished=" + _castCommand.IsFinished +
                    ";result=" + _castCommand.Result + ";timeSinceStart=" +
                    _castCommand.TimeSinceStart.ToString("F2") + ";execution=" +
                    (_castCommand.ExecutionProcess == null ? "<none>" :
                        "ended:" + _castCommand.ExecutionProcess.IsEnded) +
                    ";animation=" + (_castCommand.Animation == null ? "<none>" :
                        "acted:" + _castCommand.Animation.IsActed + "/finished:" +
                        _castCommand.Animation.IsFinished) +
                    ";casterCanAct=" + _caster.Descriptor.State.CanAct +
                    ";casterInCombat=" + _caster.IsInCombat +
                    ";ability=" + (_castAbility == null ? "<none>" :
                        _castAbility.Blueprint.name) + ";convertedFrom=" +
                    (_castAbility == null || _castAbility.ConvertedFrom == null ?
                        "<none>" : _castAbility.ConvertedFrom.Blueprint.name) +
                    ";paramSpellSlot=" + (_castAbility != null &&
                        _castAbility.ParamSpellSlot != null) +
                    ";slotAvailable=" + (_castSlot != null && _castSlot.Available) +
                    ";slotSpell=" + (_castSlot == null || _castSlot.Spell == null ?
                        "<none>" : _castSlot.Spell.Blueprint.name) +
                    ";canSpend=" + (book != null && _castAbility != null &&
                        book.CanSpend(_castAbility, false)) +
                    ";summons=" + _summons.Count;
                _diagnostics.Add(row);
            }

            private void Finish()
            {
                if (Complete) return;
                if (_boundaryObserver != null)
                {
                    EventBus.Unsubscribe(_boundaryObserver);
                    _boundaryObserver = null;
                }
                bool cleaned = false;
                try
                {
                    Cleanup();
                    object[] unitsAfter = Game.Instance.State.Units.All
                        .Cast<object>().ToArray();
                    object[] partyAfter = Game.Instance.Player.Party
                        .Cast<object>().ToArray();
                    bool partyCharactersRestored = _partyCharactersBefore !=
                        null && Game.Instance.Player.PartyCharacters
                            .SequenceEqual(_partyCharactersBefore);
                    bool areaContextRestored = !_requestLocalAreaContextCaptured ||
                        _requestLocalAreaContextRestored && ReferenceEquals(
                            Game.Instance.CurrentlyLoadedArea,
                            _loadedAreaBefore);
                    bool cameraContextRestored =
                        !_requestLocalCameraContextCaptured ||
                        _requestLocalCameraContextRestored && ReferenceEquals(
                            Game.Instance.CameraController,
                            _cameraControllerBefore) &&
                        SettingsRoot.Instance.CameraScrollToCurrentUnit
                            .CurrentValue == _cameraScrollBefore;
                    bool playerGameTimeRestored =
                        !_requestLocalPlayerGameTimeCaptured ||
                        _requestLocalPlayerGameTimeRestored &&
                        Game.Instance.Player.GameTime ==
                            _requestLocalPlayerGameTimeBefore;
                    bool combatSubscriptionRestored =
                        !_requestLocalCombatControllerSubscribed ||
                        _requestLocalCombatControllerUnsubscribed;
                    _evidence.CleanupDetails = "units=" +
                        DescribeReferenceDifference(_unitsBefore, unitsAfter) +
                        ";party=" + DescribeReferenceDifference(_partyBefore,
                            partyAfter) + ";partyCharactersRestored=" +
                        partyCharactersRestored + ";areaContextRestored=" +
                        areaContextRestored + ";cameraContextRestored=" +
                        cameraContextRestored + ";playerGameTimeRestored=" +
                        playerGameTimeRestored +
                        ";combatSubscriptionRestored=" +
                        combatSubscriptionRestored + ";playerCombat=" +
                        Game.Instance.Player.IsInCombat;
                    _diagnostics.Add("cleanup-state=" +
                        _evidence.CleanupDetails);
                    cleaned = SameReferences(_unitsBefore, unitsAfter) &&
                        SameReferences(_partyBefore, partyAfter) &&
                        partyCharactersRestored && areaContextRestored &&
                        cameraContextRestored && playerGameTimeRestored &&
                        combatSubscriptionRestored &&
                        !Game.Instance.Player.IsInCombat;
                    RuntimeTestAssertion cleanup = _assertions
                        .FirstOrDefault(value => value.Name ==
                            "runtime-cleanup-pending");
                    if (cleanup != null)
                    {
                        cleanup.Name = "summon-activation-cleanup";
                        cleanup.Expected =
                            "unit and party snapshots restored; no combat";
                        cleanup.Observed = "restored=" + cleaned;
                        cleanup.Status = cleaned ? RuntimeTestStatuses.Pass :
                            RuntimeTestStatuses.Fail;
                    }
                    else Add("summon-activation-cleanup",
                        "unit and party snapshots restored; no combat",
                        "restored=" + cleaned, cleaned,
                        "request-local unit and game-state snapshots");
                }
                catch (Exception exception)
                {
                    try { RestoreRequestLocalCameraContext(); }
                    catch (Exception restorationException)
                    {
                        _diagnostics.Add("camera-restoration-exception=" +
                            restorationException);
                    }
                    try { RestoreRequestLocalAreaContext(); }
                    catch (Exception restorationException)
                    {
                        _diagnostics.Add("area-restoration-exception=" +
                            restorationException);
                    }
                    try { RestoreRequestLocalPlayerGameTime(); }
                    catch (Exception restorationException)
                    {
                        _diagnostics.Add("time-restoration-exception=" +
                            restorationException);
                    }
                    _diagnostics.Add("cleanup-exception=" + exception);
                    Add("summon-activation-cleanup",
                        "unit and party snapshots restored; no combat",
                        exception.ToString(), false,
                        "request-local unit and game-state snapshots");
                }
                try
                {
                    _evidence.ForcedTurnCount = _forcedTurns;
                    _evidence.Cleaned = cleaned;
                    string path = Path.Combine(_request.EvidenceDirectory,
                        EvidenceFileName);
                    var settings = new JsonSerializerSettings {
                        Formatting = Formatting.Indented,
                        PreserveReferencesHandling =
                            PreserveReferencesHandling.None,
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                        ContractResolver = new Newtonsoft.Json.Serialization
                            .DefaultContractResolver()
                    };
                    File.WriteAllText(path, JsonConvert.SerializeObject(
                        _evidence, settings));
                    _files.Add(path);
                    _diagnostics.Add("evidence=" + path);
                }
                catch (Exception exception)
                {
                    _diagnostics.Add("evidence-write-exception=" + exception);
                }
                finally
                {
                    Release(this);
                }
                bool pass = _assertions.Count > 0 && _assertions.All(value =>
                    value.Status == RuntimeTestStatuses.Pass) &&
                    !_diagnostics.Any(value => value.StartsWith("exception=",
                        StringComparison.Ordinal) || value.StartsWith(
                        "cleanup-exception=", StringComparison.Ordinal) ||
                        value.StartsWith("observer-exception=",
                            StringComparison.Ordinal) || value.StartsWith(
                        "evidence-write-exception=", StringComparison.Ordinal));
                RuntimeBuildIdentity identity = RuntimeBuildIdentity.Capture(
                    _context.Assembly, _context.ModEntry.Info.Version);
                Result = new RuntimeTestResult {
                    SchemaVersion = 1, RunId = _request.RunId,
                    Scenario = _request.Scenario,
                    Status = pass ? RuntimeTestStatuses.Pass :
                        RuntimeTestStatuses.Fail,
                    LoadedModVersion = _context.ModEntry.Info.Version,
                    RuntimeIdentity = _context.Assembly.FullName + ";pid=" +
                        Process.GetCurrentProcess().Id,
                    GitCommit = identity.GitCommit,
                    GameVersion = Application.version ?? string.Empty,
                    StartUtc = _started.ToString("o"), EndUtc = string.Empty,
                    Assertions = _assertions, Diagnostics = _diagnostics,
                    Warnings = _warnings,
                    ExceptionSummary = _diagnostics.FirstOrDefault(value =>
                        value.StartsWith("exception=", StringComparison.Ordinal))
                        ?? string.Empty,
                    EvidenceFiles = _files,
                    AutomaticExitRequested = _request.ExitAfterCompletion,
                    EvidenceDirectory = _request.EvidenceDirectory
                };
                Complete = true;
            }

            private AbilityData PrepareCaseAbility()
            {
                AbilityData result;
                if (_flightCreature == "stirge")
                {
                    SummonVariantSpec variant = ExpandedSummoningCatalog
                        .GenerateVariants(SummonFamily.NaturesAlly).Single(value =>
                            value.Creature.Key == "stirge" &&
                            value.ParentTier == 1 &&
                            value.Multiplicity == SummonMultiplicity.One);
                    string selected = ExpandedSummoningIdentityCatalog
                        .AbilitySymbol(variant).Replace('.', '_')
                        .Replace('-', '_');
                    result = PrepareQuickenedSummon(_spellbook,
                        SummonNaturesAllyOneGuid, selected, 1, 5,
                        out _castSlot);
                }
                else if (_flightCreature != null)
                {
                    // The creature's own Summon Monster tier, read from the
                    // frozen catalog rather than written down here, so a
                    // chartered ground creature can use this case too.
                    SummonCreatureSpec creature = ExpandedSummoningCatalog.All
                        .Single(value => value.Key == _flightCreature);
                    if (!creature.MonsterTier.HasValue)
                        throw new InvalidOperationException(
                            "The activation case needs a Summon Monster tier: " +
                            _flightCreature + ".");
                    int tier = creature.MonsterTier.Value;
                    SummonVariantSpec variant = ExpandedSummoningCatalog
                        .GenerateVariants(SummonFamily.Monster).Single(value =>
                            value.Creature.Key == _flightCreature &&
                            value.ParentTier == tier &&
                            value.Multiplicity == SummonMultiplicity.One);
                    string selected = ExpandedSummoningIdentityCatalog
                        .AbilitySymbol(variant).Replace('.', '_')
                        .Replace('-', '_');
                    string parent = tier == 1 ? SummonMonsterOneGuid :
                        tier == 2 ? SummonMonsterTwoGuid :
                        tier == 3 ? SummonMonsterThreeGuid :
                        tier == 4 ? SummonMonsterFourGuid :
                        tier == 5 ? SummonMonsterFiveGuid :
                        tier == 6 ? SummonMonsterSixGuid :
                        tier == 7 ? SummonMonsterSevenGuid :
                        tier == 8 ? SummonMonsterEightGuid :
                        tier == 9 ? SummonMonsterNineGuid : null;
                    if (parent == null)
                        throw new InvalidOperationException(
                            "The activation case has no canonical parent for Summon Monster " +
                            tier + ".");
                    // Quicken Spell adds four levels, so a quickened Summon
                    // Monster VI would be a 10th-level spell and the game has
                    // nine. No character can ever quicken one.
                    //
                    // That matters differently for the three cases. The
                    // same-turn case exists to prove a summon acts in the turn
                    // it was cast, which only a quickened swift cast produces,
                    // so it refuses a creature that cannot be quickened rather
                    // than measuring something else and calling it the same
                    // thing - a run that prepared a Shadow Mastiff at its own
                    // level for that case reported eight failures, every one of
                    // them the accelerated-summon machinery correctly declining
                    // a Full-Round cast. The RTWP case has no turn order to act
                    // inside, and the ordinary native-control case is by
                    // definition the unquickened Full-Round cast, so neither
                    // ever quickens a creature this far up the ladder: both
                    // prepare it at its own level, which is the only way a
                    // player can cast it.
                    bool ordinary = _kind == ScenarioKind.RtwpControl ||
                        _kind == ScenarioKind.NativeControl;
                    // Repair R2 LIFE-01: Acadamae Graduate shortens the
                    // creature's own-level prepared spell to a standard
                    // action; nothing is quickened.
                    bool acadamae = _kind == ScenarioKind.Acadamae;
                    if (acadamae)
                    {
                        _caseSpellLevel = tier;
                        result = PrepareAcadamaeSummon(_spellbook, parent,
                            selected, tier, out _castSlot);
                        _diagnostics.Add(_flightCreature + "-preparation=" +
                            "acadamae-own-level;nativeSpellLevel=" + tier);
                        _evidence.SpellLevel = tier;
                        _evidence.SlotAvailableBefore = _castSlot != null &&
                            _castSlot.Available;
                        return result;
                    }
                    bool quickenable = tier + 4 <= 9 && !ordinary;
                    if (tier + 4 > 9 && !ordinary)
                        throw new InvalidOperationException(
                            "Summon Monster " + tier + " cannot be quickened: " +
                            "with Quicken Spell it would be a " + (tier + 4) +
                            "th-level spell and the game has nine. The " +
                            "same-turn activation case does not apply to " +
                            _flightCreature + "; its real-time behaviour is " +
                            "covered by the RTWP control case and its ordinary " +
                            "turn-based behaviour by the native-control case.");
                    _caseSpellLevel = quickenable ? tier + 4 : tier;
                    result = quickenable
                        ? PrepareQuickenedSummon(_spellbook, parent, selected,
                            tier, tier + 4, out _castSlot)
                        : PreparePreparedSummon(_spellbook, parent, selected,
                            tier, out _castSlot);
                    _diagnostics.Add(_flightCreature + "-preparation=" +
                        (quickenable ? "quickened" : "prepared-at-own-level") +
                        ";nativeSpellLevel=" + tier + ";preparedSpellLevel=" +
                        _caseSpellLevel.Value);
                }
                else if (_kind == ScenarioKind.Multiple)
                    result = PrepareQuickenedSummon(_spellbook,
                        SummonMonsterThreeGuid, ExpandedEagleMultipleName,
                        3, 7, out _castSlot);
                else if (_kind == ScenarioKind.Acadamae)
                    result = PrepareAcadamaeSummon(_spellbook,
                        out _castSlot);
                else if (_kind == ScenarioKind.NativeControl)
                    result = PreparePreparedSummon(_spellbook,
                        SummonMonsterOneGuid, NativeDogName, 1,
                        out _castSlot);
                else
                    result = PrepareQuickenedSummon(_spellbook,
                        SummonMonsterOneGuid, NativeDogName, 1, 5,
                        out _castSlot);
                _evidence.SpellLevel = _caseSpellLevel.HasValue ?
                    _caseSpellLevel.Value :
                    _kind == ScenarioKind.Multiple ? 7 :
                    _kind == ScenarioKind.Quickened ||
                    _kind == ScenarioKind.RtwpControl ? 5 : 1;
                _evidence.SlotAvailableBefore = _castSlot != null &&
                    _castSlot.Available;
                return result;
            }

            private void ConfigureAcadamaeMode(bool enabled)
            {
                AcadamaeCastingRuntime.ResetDiagnostics();
                _caster.Descriptor.AddFact(
                    BlueprintBootstrap.AcadamaeGraduate);
                _acadamaeMode = _caster.Descriptor.ActivatableAbilities
                    .Enumerable.Single(value => ReferenceEquals(
                        value.Blueprint,
                        BlueprintBootstrap.AcadamaeGraduateMode.Ability));
                if (enabled)
                {
                    _acadamaeMode.IsOn = true;
                    if (_caster.Descriptor.Buffs.GetBuff(
                            BlueprintBootstrap.AcadamaeGraduateMode.Marker) ==
                        null)
                        throw new InvalidOperationException(
                            "Acadamae ON did not create the exact marker.");
                }
                else
                {
                    _acadamaeMode.IsOn = false;
                    _acadamaeMode.Stop(true);
                    if (_caster.Descriptor.Buffs.GetBuff(
                            BlueprintBootstrap.AcadamaeGraduateMode.Marker) !=
                        null)
                        throw new InvalidOperationException(
                            "Acadamae OFF retained its activation marker.");
                }
                _evidence.AcadamaeModeOn = _acadamaeMode.IsOn;
            }

            private void RunNativeNegativeControls()
            {
                _failureStage = "native-negative-controls";
                int summonRulesBefore = _summonRules.Count;
                bool slotBefore = _castSlot != null && _castSlot.Available;
                var farTarget = new TargetWrapper(_caster.Position +
                    new Vector3(1000f, 0f, 0f));
                var rejected = new UnitUseAbility(_castAbility, farTarget);
                rejected.Init(_caster);
                bool canTarget = _castAbility.CanTarget(farTarget);
                bool canStart = _castAbility.IsAvailable && rejected.CanStart;
                bool withinRange = rejected.IsUnitEnoughClose;
                bool slotAfter = _castSlot != null && _castSlot.Available;
                _evidence.CancelledControlPassed = canTarget && canStart &&
                    !withinRange && slotBefore && slotAfter &&
                    _summonRules.Count == summonRulesBefore &&
                    _summons.Count == 0;
                _evidence.CancelledControlDetails = "canTarget=" + canTarget +
                    ";canStart=" + canStart + ";withinRange=" + withinRange +
                    ";slot=" + slotBefore + "->" + slotAfter +
                    ";summonRules=" + summonRulesBefore + "->" +
                    _summonRules.Count;

                _nonSummonBlueprint = UnityEngine.Object.Instantiate(
                    BlueprintRoot.Instance.DefaultPlayerCharacter);
                _nonSummonBlueprint.name =
                    "KMG_Runtime_SummonSameTurn_NonSummonControl";
                _nonSummonBlueprint.IsCheater = false;
                _nonSummonControlUnit = Game.Instance.EntityCreator.SpawnUnit(
                    _nonSummonBlueprint,
                    _caster.Position + new Vector3(5f, 0f, 0f),
                    Quaternion.identity, _caster.HoldingState);
                Game.Instance.EntityCreator.Tick();
                _nonSummonControlUnit.JoinCombat();
                Buff lifecycle = _nonSummonControlUnit.Descriptor.Buffs.GetBuff(
                    BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff);
                Buff appearance = _nonSummonControlUnit.Descriptor.Buffs
                    .GetBuff(BlueprintRoot.Instance.SystemMechanics
                        .SummonedUnitAppearBuff);
                _evidence.NonSummonControlPassed =
                    _nonSummonControlUnit.IsInState &&
                    _nonSummonControlUnit.CombatState.IsInCombat &&
                    lifecycle == null && appearance == null &&
                    _summonRules.Count == summonRulesBefore &&
                    _summons.Count == 0;
                _evidence.NonSummonControlDetails = "unit=" +
                    Identity(_nonSummonControlUnit) + ";live=" +
                    _nonSummonControlUnit.IsInState + ";combat=" +
                    _nonSummonControlUnit.CombatState.IsInCombat +
                    ";lifecycle=" + (lifecycle != null) + ";appearance=" +
                    (appearance != null) + ";summonRules=" +
                    _summonRules.Count;
                // Keep this live control registered until the authoritative
                // combat reset. Removing a unit that the turn controller can
                // still enumerate leaves native cleanup with a stale entry.
                _failureStage = "wait-caster-turn";
            }

            private void Cleanup()
            {
                _failureStage = "cleanup";
                _castCaptureActive = false;
                SetScenarioPause(true);
                if (_levelController != null)
                {
                    MethodInfo cancel = _levelController.GetType().GetMethod(
                        "Cancel", BindingFlags.Instance | BindingFlags.Public |
                            BindingFlags.NonPublic);
                    if (cancel != null) cancel.Invoke(_levelController, null);
                    _levelController = null;
                }
                if (_acadamaeMode != null)
                {
                    if (_acadamaeMode.IsOn) _acadamaeMode.IsOn = false;
                    _acadamaeMode.Stop(true);
                }
                AcadamaeSavingThrowTestControl.Cancel();
                AcadamaeCastingRuntime.ResetDiagnostics();
                if (_requestLocalCombatControllerSubscribed &&
                    !_requestLocalCombatControllerUnsubscribed)
                {
                    EventBus.Unsubscribe(
                        Game.Instance.TurnBasedCombatController);
                    _requestLocalCombatControllerUnsubscribed = true;
                    _diagnostics.Add(
                        "request-local-combat-controller-subscription=" +
                        "EventBus.Unsubscribe(CombatController);restored=True");
                }
                if (_fixtureJoinedCombat &&
                    _kind != ScenarioKind.RtwpControl)
                    Game.Instance.TurnBasedCombatController
                        .HandlePartyCombatStateChanged(false);
                foreach (KeyValuePair<UnitEntityData, bool> pair in
                    _combatBefore)
                {
                    if (!pair.Value && pair.Key != null &&
                        pair.Key.CombatState != null &&
                        pair.Key.CombatState.IsInCombat)
                        pair.Key.LeaveCombat();
                }
                foreach (UnitEntityData summon in _summons.Where(value =>
                    value != null).ToArray())
                    DisposeUnit(summon);
                if (_nonSummonControlUnit != null)
                    DisposeUnit(_nonSummonControlUnit);
                if (_opener != null)
                {
                    Game.Instance.Player.Party.Remove(_opener);
                    DisposeUnit(_opener);
                }
                if (_enemy != null) DisposeUnit(_enemy);
                if (_caster != null)
                {
                    if (_requestLocalFixture)
                        RestoreRequestLocalPartyCharacters();
                    else
                        Game.Instance.Player.Party.Remove(_caster);
                    DisposeUnit(_caster);
                }
                Game.Instance.EntityCreator.Tick();
                if (!_requestLocalFixture)
                {
                    Game.Instance.EntityDestroyer.Tick();
                    Game.Instance.EntityDestroyer.Tick();
                }
                if (_fixtureJoinedCombat)
                    Game.Instance.Player.UpdateIsInCombat();
                if (_enemyBlueprint != null)
                    UnityEngine.Object.DestroyImmediate(_enemyBlueprint);
                if (_nonSummonBlueprint != null)
                    UnityEngine.Object.DestroyImmediate(_nonSummonBlueprint);
                if (_casterBlueprint != null)
                    UnityEngine.Object.DestroyImmediate(_casterBlueprint);
                if (_fixtureScene != null)
                {
                    _fixtureScene.Dispose();
                    _fixtureScene = null;
                }
                RestoreRequestLocalCameraContext();
                RestoreRequestLocalAreaContext();
                RestoreRequestLocalPlayerGameTime();
                if (_stateCaptured)
                {
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue =
                        _initialTurnBasedSetting;
                    Game.Instance.TurnBasedCombatController.Activate();
                    SetScenarioPause(_initialPause);
                }
            }

            private static void DisposeUnit(UnitEntityData unit)
            {
                if (unit == null) return;
                try
                {
                    if (unit.CombatState != null &&
                        unit.CombatState.IsInCombat) unit.LeaveCombat();
                }
                catch { }
                try { Game.Instance.State.Units.All.Remove(unit); }
                catch { }
                try { unit.Descriptor.State.Immortality.ReleaseAll(); }
                catch { }
                try { unit.Dispose(); }
                catch { }
            }

            private void RegisterRequestLocalUnit(UnitEntityData unit)
            {
                if (!_requestLocalFixture || unit == null) return;
                if (!Game.Instance.State.Units.All.Contains(unit) &&
                    !Game.Instance.State.Units.All.Add(unit))
                    throw new InvalidOperationException(
                        "The request-local summon fixture could not register " +
                        Identity(unit) + " exactly once in live game state.");
                if (!Game.Instance.State.Units.All.Contains(unit))
                    throw new InvalidOperationException(
                        "The request-local summon fixture unit is absent from " +
                        "live game state: " + Identity(unit));
                if (!_requestLocalCooldownUnits.Contains(unit))
                    _requestLocalCooldownUnits.Add(unit);
                unit.IsInGame = true;
                unit.IsInFogOfWar = false;
                if (unit.View != null) unit.View.SetVisible(true, true);
                if (!unit.IsVisibleForPlayer)
                    throw new InvalidOperationException(
                        "The request-local summon fixture unit is not visible " +
                        "to the native turn-order filter: " + Identity(unit));
                if (unit.View != null && unit.View.AgentASP != null)
                    unit.View.AgentASP.AvoidanceDisabled = true;
            }

            private void RestoreRequestLocalPartyCharacters()
            {
                if (!_requestLocalFixture ||
                    _partyCharactersBefore == null) return;
                Game.Instance.Player.PartyCharacters.Clear();
                Game.Instance.Player.PartyCharacters.AddRange(
                    _partyCharactersBefore);
                Game.Instance.Player.InvalidateCharacterLists();
                Game.Instance.Player.UpdateCharacterLists();
            }

            private static AbilityData PrepareQuickenedSummon(
                Spellbook spellbook)
            {
                SpellSlot ignored;
                return PrepareQuickenedSummon(spellbook,
                    SummonMonsterOneGuid, NativeDogName, 1, 5,
                    out ignored);
            }

            private static AbilityData PrepareQuickenedSummon(
                Spellbook spellbook, string parentGuid, string selectedName,
                int nativeSpellLevel, int preparedSpellLevel,
                out SpellSlot slot)
            {
                BlueprintAbility parent = BlueprintLibraryLookup
                    .RequireExact<BlueprintAbility>(
                        BlueprintBootstrap.Library, parentGuid,
                        "native summon parent for Quickened fixture");
                BlueprintAbility selected = BlueprintBootstrap.Library
                    .GetAllBlueprints().OfType<BlueprintAbility>().Single(value =>
                        value.name == selectedName);
                if ((parent.AvailableMetamagic & Metamagic.Quicken) == 0)
                    throw new InvalidOperationException(
                        "The native summon parent does not permit Quicken in " +
                        "the installed engine.");
                spellbook.AddKnown(nativeSpellLevel, parent, true);
                var metamagic = new MetamagicData();
                metamagic.Add(Metamagic.Quicken);
                metamagic.SpellLevelCost = Metamagic.Quicken.DefaultCost();
                var prepared = new AbilityData(parent, spellbook) {
                    MetamagicData = metamagic
                };
                if (!spellbook.Memorize(prepared, null))
                    throw new InvalidOperationException(
                        "The real Wizard spellbook rejected the legitimate " +
                        "Quickened summon preparation.");
                slot = spellbook.GetMemorizedSpellSlots(preparedSpellLevel)
                    .SingleOrDefault(value => value != null &&
                        value.Spell != null &&
                        ReferenceEquals(value.Spell.Blueprint, parent) &&
                        value.Spell.HasMetamagic(Metamagic.Quicken));
                if (slot == null)
                    throw new InvalidOperationException(
                        "Quickened preparation produced no exact level-" +
                        preparedSpellLevel + " slot.");
                slot.Available = true;
                slot.Spell.ParamSpellSlot = slot;
                var result = new AbilityData(slot.Spell, selected) {
                    ParamSpellSlot = slot
                };
                if (!result.HasMetamagic(Metamagic.Quicken) ||
                    result.ActionType != UnitCommand.CommandType.Swift ||
                    result.RequireFullRoundAction)
                    throw new InvalidOperationException(
                        "The installed AbilityData did not preserve legitimate " +
                        "Quicken action semantics.");
                return result;
            }

            private static AbilityData PreparePreparedSummon(
                Spellbook spellbook, string parentGuid, string selectedName,
                int spellLevel, out SpellSlot slot)
            {
                BlueprintAbility parent = BlueprintLibraryLookup
                    .RequireExact<BlueprintAbility>(BlueprintBootstrap.Library,
                        parentGuid, "native prepared summon parent");
                BlueprintAbility selected = BlueprintBootstrap.Library
                    .GetAllBlueprints().OfType<BlueprintAbility>().Single(value =>
                        value.name == selectedName);
                spellbook.AddKnown(spellLevel, parent, true);
                if (!spellbook.Memorize(new AbilityData(parent, spellbook),
                        null))
                    throw new InvalidOperationException(
                        "The Wizard spellbook rejected native summon preparation.");
                slot = spellbook.GetMemorizedSpellSlots(spellLevel)
                    .SingleOrDefault(value => value != null &&
                        value.Spell != null &&
                        ReferenceEquals(value.Spell.Blueprint, parent));
                if (slot == null || slot.Spell == null)
                    throw new InvalidOperationException(
                        "Native summon preparation produced no exact slot.");
                slot.Available = true;
                slot.Spell.ParamSpellSlot = slot;
                return new AbilityData(slot.Spell, selected) {
                    ParamSpellSlot = slot
                };
            }

            private static AbilityData PrepareAcadamaeSummon(
                Spellbook spellbook, out SpellSlot slot)
            {
                return PrepareAcadamaeSummon(spellbook, SummonMonsterOneGuid,
                    NativeDogName, 1, out slot);
            }

            private static AbilityData PrepareAcadamaeSummon(
                Spellbook spellbook, string parentGuid, string selectedName,
                int level, out SpellSlot slot)
            {
                AbilityData invocation = PreparePreparedSummon(spellbook,
                    parentGuid, selectedName, level, out slot);
                if (invocation.ConvertedFrom == null) return invocation;
                BlueprintAbility selected = invocation.Blueprint;
                BlueprintAbility canonical =
                    invocation.ConvertedFrom.Blueprint;
                var detachedCanonical = new AbilityData(canonical, spellbook) {
                    ParamSpellSlot = null
                };
                return new AbilityData(detachedCanonical, selected) {
                    ParamSpellSlot = null
                };
            }

            private static void AdvanceSpellcaster(UnitDescriptor owner,
                BlueprintCharacterClass characterClass, int levels,
                ref object activeController)
            {
                Type type = typeof(Kingmaker.UnitLogic.Class.LevelUp
                    .LevelUpController);
                MethodInfo start = type.GetMethods(BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.Static).Single(value =>
                        value.Name == "StartWithoutAssigningStaticInstance" &&
                        value.GetParameters().Length == 5);
                MethodInfo select = type.GetMethod("SelectClass",
                    BindingFlags.Public | BindingFlags.Instance, null,
                    new[] { typeof(BlueprintCharacterClass), typeof(bool) },
                    null);
                MethodInfo mechanics = type.GetMethod("ApplyClassMechanics",
                    BindingFlags.Public | BindingFlags.Instance);
                MethodInfo apply = type.GetMethod("ApplyLevelup",
                    BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Instance);
                MethodInfo cancel = type.GetMethod("Cancel",
                    BindingFlags.Public | BindingFlags.Instance);
                object charGen = Enum.Parse(start.GetParameters()[4]
                    .ParameterType, "CharGen", false);
                for (int index = 0; index < levels; index++)
                {
                    activeController = start.Invoke(null,
                        new object[] { owner, false, null, null, charGen });
                    if (!(bool)select.Invoke(activeController,
                            new object[] { characterClass, false }))
                        throw new InvalidOperationException(
                            "Disposable Wizard selection failed at level " +
                            (index + 1) + ".");
                    mechanics.Invoke(activeController, null);
                    apply.Invoke(activeController, new object[] { owner });
                    cancel.Invoke(activeController, null);
                    activeController = null;
                }
            }

            private static void FinishAnimation(object handle)
            {
                PropertyInfo property = null;
                for (Type type = handle == null ? null : handle.GetType();
                    type != null && property == null; type = type.BaseType)
                    property = type.GetProperty("IsFinished",
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Instance | BindingFlags.DeclaredOnly);
                MethodInfo setter = property == null ? null :
                    property.GetSetMethod(true);
                if (setter == null) throw new MissingMethodException(
                    handle == null ? "<null>" : handle.GetType().FullName,
                    "set_IsFinished");
                setter.Invoke(handle, new object[] { true });
            }

            private static string Identity(UnitEntityData unit)
            {
                return unit == null ? "<null>" :
                    (unit.UniqueId ?? "<no-id>") + "/" +
                    (unit.CharacterName ?? "<unnamed>") + "#" +
                    RuntimeHelpers.GetHashCode(unit);
            }

            private string DescribeEvidence()
            {
                return "castRound=" + _evidence.CastRound +
                    ";currentBefore=" + _evidence.CurrentActorBefore +
                    ";currentAfter=" + _evidence.CurrentActorAfter +
                    ";action=" + _evidence.ActionType + "/" +
                    _evidence.RuntimeActionType + ";fullRound=actual:" +
                    _evidence.RequireFullRoundAction + ",blueprint:" +
                    _evidence.BlueprintFullRound + ";metamagic=" +
                    _evidence.Metamagic + ";rules=" +
                    _evidence.RuleCastCount + "/" +
                    _evidence.SpawnActionCount + "/" +
                    _evidence.RuleSummonCount + ";appear=" +
                    _evidence.AppearBuffAfterSpawn + ";duration=" +
                    _evidence.LifecycleSecondsAfterSpawn.ToString("R",
                        CultureInfo.InvariantCulture) + ";casterCooldown=" +
                    _evidence.CasterSwiftAfter.ToString("R",
                        CultureInfo.InvariantCulture) + "/" +
                    _evidence.CasterStandardAfter.ToString("R",
                        CultureInfo.InvariantCulture) + "/" +
                    _evidence.CasterMoveAfter.ToString("R",
                        CultureInfo.InvariantCulture);
            }

            private static string DescribeActivationPolicy(
                SummonSameTurnActivationRequest request,
                SummonSameTurnActivationDecision decision)
            {
                return "decision=" + decision.Disposition +
                    ";inCombat=" + request.InCombat +
                    ";turnBased=" + request.TurnBased +
                    ";genuine=" + request.GenuineSummonRule +
                    ";summoningSpell=" + request.SummoningSpell +
                    ";live=" + request.HasLiveSummon +
                    ";casterMatch=" + request.CasterMatchesInvocation +
                    ";casterTurn=" + request.CasterOwnsCurrentTurn +
                    ";acceleratedCommand=" +
                    request.AcceleratedCommandCorrelated +
                    ";actualFullRound=" +
                    request.ActualRequiresFullRound +
                    ";blueprintFullRound=" +
                    request.BlueprintRequiresFullRound +
                    ";acted=" + request.SummonAlreadyActed +
                    ";lifecycle=" + request.HasLifecycle + "/" +
                    request.LifecycleContextMatches +
                    ";appearance=" + request.HasAppearanceLock + "/" +
                    request.AppearanceContextMatches +
                    ";duration=" + request.ObservedLifecycleSeconds
                        .ToString("R", CultureInfo.InvariantCulture) + "/" +
                    request.ExpectedLifecycleSeconds.ToString("R",
                        CultureInfo.InvariantCulture);
            }

            private void Add(string name, string expected, string observed,
                bool passed, string evidence)
            {
                _assertions.Add(new RuntimeTestAssertion { Name = name,
                    Expected = expected, Observed = observed,
                    Status = passed ? RuntimeTestStatuses.Pass :
                        RuntimeTestStatuses.Fail, Evidence = evidence });
            }

            private static bool SameReferences(object[] expected,
                object[] actual)
            {
                if (expected == null || actual == null ||
                    expected.Length != actual.Length) return false;
                var remaining = new List<object>(actual);
                foreach (object value in expected)
                {
                    int index = remaining.FindIndex(candidate =>
                        ReferenceEquals(candidate, value));
                    if (index < 0) return false;
                    remaining.RemoveAt(index);
                }
                return remaining.Count == 0;
            }

            private static string DescribeReferenceDifference(
                object[] expected, object[] actual)
            {
                if (expected == null || actual == null) return "<null>";
                object[] added = actual.Where(value => !expected.Any(
                    candidate => ReferenceEquals(candidate, value))).ToArray();
                object[] missing = expected.Where(value => !actual.Any(
                    candidate => ReferenceEquals(candidate, value))).ToArray();
                return "expected=" + expected.Length + ",actual=" +
                    actual.Length + ",added=[" + string.Join(",",
                        added.Select(DescribeObject).ToArray()) +
                    "],missing=[" + string.Join(",",
                        missing.Select(DescribeObject).ToArray()) + "]";
            }

            private static string DescribeObject(object value)
            {
                var unit = value as UnitEntityData;
                return unit == null ? (value == null ? "<null>" :
                    value.GetType().FullName + "#" +
                    RuntimeHelpers.GetHashCode(value)) : Identity(unit);
            }
        }

        [JsonObject(MemberSerialization.OptOut)]
        public sealed class Evidence
        {
            public Evidence()
            {
                SummonStates = new List<string>();
                SummonTurnObservations = new List<string>();
                SummonCommands = new List<string>();
                SignatureAbilityObservations = new List<string>();
                LifecycleSecondsBySummon = new List<string>();
                UnitOpportunities = new List<string>();
                Turns = new string[0];
            }
            public List<string> SignatureAbilityObservations { get; set; }
            public bool SignatureAbilityActive { get; set; }
            public string Case { get; set; }
            public string Caster { get; set; }
            public string Enemy { get; set; }
            public string Spellbook { get; set; }
            public string Spell { get; set; }
            public int CastRound { get; set; }
            public int SpellLevel { get; set; }
            public bool TurnBasedAtCast { get; set; }
            public string CurrentActorBefore { get; set; }
            public string CurrentActorAfter { get; set; }
            public string ActionType { get; set; }
            public string RuntimeActionType { get; set; }
            public string CommandType { get; set; }
            public string CommandResult { get; set; }
            public string Metamagic { get; set; }
            public bool RequireFullRoundAction { get; set; }
            public bool BlueprintFullRound { get; set; }
            public bool CanTarget { get; set; }
            public bool CanStart { get; set; }
            public int RuleCastCount { get; set; }
            public bool RuleCastSuccess { get; set; }
            public int SpawnActionCount { get; set; }
            public int RuleSummonCount { get; set; }
            public int ExpectedSummonMinimum { get; set; }
            public int ExpectedSummonMaximum { get; set; }
            public bool ExactSummonKind { get; set; }
            public string Summon { get; set; }
            public bool ContextAbilityReferenceExact { get; set; }
            public string ActivationDisposition { get; set; }
            public string ActivationPolicy { get; set; }
            public string AccelerationCorrelationTrace { get; set; }
            public string DuplicateDisposition { get; set; }
            public bool DuplicateNoOp { get; set; }
            public bool SlotAvailableBefore { get; set; }
            public bool SlotAvailableAfter { get; set; }
            public bool AcadamaeModeOn { get; set; }
            public int AcadamaeCompletedDelta { get; set; }
            public long AcadamaePublicationDelta { get; set; }
            public bool AcadamaeSavePassed { get; set; }
            public int AcadamaeNaturalRoll { get; set; }
            public int AcadamaeDifficultyClass { get; set; }
            public string AcadamaeFatigueDisposition { get; set; }
            public bool CasterFatigued { get; set; }
            public bool CasterExhausted { get; set; }
            public bool CancelledControlPassed { get; set; }
            public string CancelledControlDetails { get; set; }
            public bool NonSummonControlPassed { get; set; }
            public string NonSummonControlDetails { get; set; }
            public bool RtwpNativeActive { get; set; }
            public bool RtwpNativeAppearanceCleared { get; set; }
            public bool RtwpCurrentTurnAbsent { get; set; }
            public bool RtwpTurnOrderAbsent { get; set; }
            public bool ExpiredAtExpectedBoundary { get; set; }
            public float CasterSwiftBefore { get; set; }
            public float CasterStandardBefore { get; set; }
            public float CasterMoveBefore { get; set; }
            public float CasterSwiftAfter { get; set; }
            public float CasterStandardAfter { get; set; }
            public float CasterMoveAfter { get; set; }
            public bool CasterHasSwiftBefore { get; set; }
            public bool CasterHasStandardBefore { get; set; }
            public bool CasterHasMoveBefore { get; set; }
            public bool CasterHasSwiftAfter { get; set; }
            public bool CasterHasStandardAfter { get; set; }
            public bool CasterHasMoveAfter { get; set; }
            public bool CasterStillOwnsTurn { get; set; }
            public bool SummonInCombatAfterSpawn { get; set; }
            public bool SummonInTurnOrderAfterSpawn { get; set; }
            public bool SummonInCombatAtFirstTurn { get; set; }
            public bool SummonInTurnOrderAtFirstTurn { get; set; }
            public bool AppearBuffAfterSpawn { get; set; }
            public double ExpectedLifecycleSeconds { get; set; }
            public double LifecycleSecondsAfterSpawn { get; set; }
            public List<string> LifecycleSecondsBySummon { get; private set; }
            public int FirstSummonTurnRound { get; set; }
            public int FirstLawfulSummonTurnRound { get; set; }
            public int SameRoundSummonTurns { get; set; }
            public int SameRoundLawfulSummonTurns { get; set; }
            public int NextRoundSummonTurns { get; set; }
            public int NextRoundLawfulSummonTurns { get; set; }
            public int FollowingRoundSummonTurns { get; set; }
            public int FollowingRoundLawfulSummonTurns { get; set; }
            public int FirstSummonCommandRound { get; set; }
            public int SameRoundSummonCommands { get; set; }
            public int NextRoundSummonCommands { get; set; }
            public int FirstSummonAttackRound { get; set; }
            public int SameRoundSummonAttacks { get; set; }
            public int NextRoundSummonAttacks { get; set; }
            public int ForcedTurnCount { get; set; }
            public string[] Turns { get; set; }
            public List<string> SummonStates { get; private set; }
            public List<string> SummonTurnObservations { get; private set; }
            public List<string> SummonCommands { get; private set; }
            public List<string> UnitOpportunities { get; private set; }
            public string CleanupDetails { get; set; }
            public bool Cleaned { get; set; }
        }

        [HarmonyPatch(typeof(RuleCastSpell), "OnTrigger",
            new[] { typeof(RulebookEventContext) })]
        private static class RuleCastObserverPatch
        {
            private static void Postfix(RuleCastSpell __instance)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveRuleCast(__instance); }
                catch (Exception exception)
                { session.ObserveFailure("RuleCastSpell", exception); }
            }
        }

        /// <summary>
        /// A save-free compatibility fixture has no loaded area and therefore
        /// no Astar grid. Keep Kingmaker's real turn controller active while
        /// suppressing only its pathfinding-grid erosion call for the lifetime
        /// of that guarded request. Normal play and working-save scenarios
        /// always execute the native method.
        /// </summary>
        [HarmonyPatch]
        private static class RequestLocalNavigationGridPatch
        {
            private static MethodBase TargetMethod()
            {
                return typeof(CombatController).GetMethods(
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Single(method => method.Name ==
                        "UpdateNavigationGridTags" &&
                        method.ReturnType == typeof(void) &&
                        method.GetParameters().Length == 0);
            }

            private static bool Prefix()
            {
                Session session = Active;
                return session == null ||
                    !session.SuppressRequestLocalNavigationGridUpdate();
            }
        }

        /// <summary>
        /// The compatibility fixture intentionally runs before a save or area
        /// is loaded, so the singleton Astar graph used only to clamp the
        /// selected spell target does not exist. Supply that exact point only
        /// for the guarded request; working-save and normal-play casts always
        /// call the installed ObstacleAnalyzer implementation.
        /// </summary>
        [HarmonyPatch(typeof(ObstacleAnalyzer), "GetNearestNode",
            new[] { typeof(Vector3) })]
        private static class RequestLocalSpawnNearestNodePatch
        {
            private static bool Prefix(Vector3 pos,
                ref Pathfinding.NNInfo __result)
            {
                Session session = Active;
                Pathfinding.NNInfo supplied;
                if (session == null ||
                    !session.TrySupplyRequestLocalNearestNode(pos,
                        out supplied)) return true;
                __result = supplied;
                return false;
            }
        }

        /// <summary>
        /// Native FreePlaceSelector relaxation requires the same absent Astar
        /// graph. Preserve the exact requested spawn point (and deterministic
        /// spacing for completeness) only in the save-free compatibility
        /// world. ContextActionSpawnMonster still constructs and triggers each
        /// real RuleSummonUnit itself.
        /// </summary>
        [HarmonyPatch(typeof(FreePlaceSelector), "PlaceSpawnPlaces",
            new[] { typeof(int), typeof(float), typeof(Vector3) })]
        private static class RequestLocalSpawnPlacesPatch
        {
            private static bool Prefix(int count, float radius,
                Vector3 aroundPoint)
            {
                Session session = Active;
                return session == null ||
                    !session.TryPrepareRequestLocalSpawnPlaces(count, radius,
                        aroundPoint);
            }
        }

        /// <summary>
        /// Ground projection is scene physics rather than summon behavior.
        /// Return the request-local deterministic point when no area scene is
        /// loaded; all ordinary runtime casts retain native line casting.
        /// </summary>
        [HarmonyPatch(typeof(FreePlaceSelector), "GetRelaxedPosition",
            new[] { typeof(int), typeof(bool) })]
        private static class RequestLocalSpawnGroundProjectionPatch
        {
            private static bool Prefix(int index, ref Vector3 __result)
            {
                Session session = Active;
                Vector3 supplied;
                if (session == null ||
                    !session.TryGetRequestLocalSpawnPosition(index,
                        out supplied)) return true;
                __result = supplied;
                return false;
            }
        }

        [HarmonyPatch(typeof(ContextActionSpawnMonster), "RunAction")]
        private static class SpawnActionObserverPatch
        {
            private static void Prefix(ContextActionSpawnMonster __instance)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveSpawnAction(__instance); }
                catch (Exception exception)
                { session.ObserveFailure("ContextActionSpawnMonster", exception); }
            }
        }

        [HarmonyPatch(typeof(RuleSummonUnit), "OnTrigger",
            new[] { typeof(RulebookEventContext) })]
        private static class SummonRuleObserverPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(RuleSummonUnit __instance)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveSummonRule(__instance); }
                catch (Exception exception)
                { session.ObserveFailure("RuleSummonUnit", exception); }
            }
        }

        [HarmonyPatch(typeof(TurnController), "Prepare", new Type[0])]
        private static class TurnPrepareObserverPatch
        {
            private static void Postfix(TurnController __instance)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveTurnPrepared(__instance); }
                catch (Exception exception)
                { session.ObserveFailure("TurnController.Prepare", exception); }
            }
        }

        [HarmonyPatch(typeof(UnitCommands), "Run",
            new[] { typeof(UnitCommand) })]
        private static class SummonCommandObserverPatch
        {
            private static void Postfix(UnitCommand cmd)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveSummonCommand(cmd); }
                catch (Exception exception)
                { session.ObserveFailure("UnitCommands.Run", exception); }
            }
        }

        [HarmonyPatch(typeof(RuleAttackWithWeapon), "OnTrigger",
            new[] { typeof(RulebookEventContext) })]
        private static class SummonAttackObserverPatch
        {
            private static void Postfix(RuleAttackWithWeapon __instance)
            {
                Session session = Active;
                if (session == null) return;
                try { session.ObserveSummonAttack(__instance); }
                catch (Exception exception)
                { session.ObserveFailure("RuleAttackWithWeapon", exception); }
            }
        }
    }

    /// <summary>Repair R2 follow-up: forwards the installed engine's own
    /// command start/act/end events to the active session.</summary>
    internal sealed class CommandBoundaryObserver : IUnitCommandStartHandler,
        IUnitCommandActHandler, IUnitCommandEndHandler
    {
        private readonly SummonSameTurnActivationScenario.Session _session;
        internal CommandBoundaryObserver(SummonSameTurnActivationScenario.Session session)
        { _session = session; }
        public void HandleUnitCommandDidStart(UnitCommand command)
        { _session.ObserveCommandBoundary("start", command); }
        public void HandleUnitCommandDidAct(UnitCommand command)
        { _session.ObserveCommandBoundary("act", command); }
        public void HandleUnitCommandDidEnd(UnitCommand command)
        { _session.ObserveCommandBoundary("end", command); }
    }

    /// <summary>Guarded fixture only: hold one Tail pose through rendering,
    /// capture after two frames, then restore the animated bone. This never
    /// changes a published Wasp or persists with the summon.</summary>
    [DefaultExecutionOrder(10000)]
    internal sealed class WaspTailAimFrameProbe : MonoBehaviour
    {
        private SkinnedMeshRenderer _renderer;
        private Transform _tail;
        private Vector3 _tipLocal;
        private Bounds _targetBounds;
        private UnitEntityData _attacker;
        private UnitEntityData _target;
        private string _directory;
        private string _fileName;
        private Action<string> _record;
        private Quaternion _native;
        private Quaternion _applied;
        private bool _hasApplied;
        private int _tipIndex = -1;
        private float _beforeGap;

        internal void Begin(SkinnedMeshRenderer renderer, Bounds targetBounds,
            UnitEntityData attacker, UnitEntityData target, string directory,
            string fileName, Action<string> record)
        {
            _renderer = renderer;
            _targetBounds = targetBounds;
            _attacker = attacker;
            _target = target;
            _directory = directory;
            _fileName = fileName;
            _record = record;
            Transform[] bones = renderer.bones;
            int tailIndex = Array.FindIndex(bones, value => value != null &&
                value.name == "Tail");
            if (tailIndex < 0 || renderer.sharedMesh == null)
            {
                Finish("unavailable:tail");
                return;
            }
            _tail = bones[tailIndex];
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            Mesh baked = new Mesh();
            try
            {
                renderer.BakeMesh(baked);
                Vector3[] vertices = baked.vertices;
                if (weights == null || weights.Length != vertices.Length)
                {
                    Finish("unavailable:weights");
                    return;
                }
                float longest = -1f;
                for (int index = 0; index < vertices.Length; index++)
                {
                    BoneWeight weight = weights[index];
                    bool owned =
                        (weight.boneIndex0 == tailIndex && weight.weight0 >= 0.75f) ||
                        (weight.boneIndex1 == tailIndex && weight.weight1 >= 0.75f) ||
                        (weight.boneIndex2 == tailIndex && weight.weight2 >= 0.75f) ||
                        (weight.boneIndex3 == tailIndex && weight.weight3 >= 0.75f);
                    if (!owned) continue;
                    Vector3 point = World(vertices[index]);
                    float length = (point - _tail.position).sqrMagnitude;
                    if (length <= longest) continue;
                    longest = length;
                    _tipIndex = index;
                }
                if (_tipIndex < 0)
                {
                    Finish("unavailable:tip");
                    return;
                }
                Vector3 before = World(vertices[_tipIndex]);
                _tipLocal = _tail.InverseTransformPoint(before);
                _beforeGap = Vector3.Distance(before,
                    targetBounds.ClosestPoint(before));
            }
            finally { UnityEngine.Object.Destroy(baked); }
            StartCoroutine(CaptureAfterFrames());
        }

        private void LateUpdate()
        {
            if (_tail == null || _tipIndex < 0) return;
            Restore();
            _native = _tail.rotation;
            Vector3 tip = _tail.TransformPoint(_tipLocal);
            Vector3 desired = _targetBounds.ClosestPoint(_tail.position) -
                _tail.position;
            Vector3 current = tip - _tail.position;
            if (desired.sqrMagnitude < 0.001f ||
                current.sqrMagnitude < 0.001f) return;
            _applied = Quaternion.FromToRotation(current, desired) * _native;
            _tail.rotation = _applied;
            _hasApplied = true;
        }

        private System.Collections.IEnumerator CaptureAfterFrames()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            string outcome;
            Mesh baked = new Mesh();
            try
            {
                _renderer.BakeMesh(baked);
                Vector3 after = World(baked.vertices[_tipIndex]);
                float gap = Vector3.Distance(after,
                    _targetBounds.ClosestPoint(after));
                string capture = RuntimeTestRunner
                    .WriteExpandedSummoningOverheadStrikeCapture(_attacker,
                        _target, _directory, _fileName);
                outcome = "tipVertex=" + _tipIndex + ";angle=" +
                    Quaternion.Angle(_native, _applied).ToString("0.#",
                        CultureInfo.InvariantCulture) + ";gap=" +
                    _beforeGap.ToString("0.###", CultureInfo.InvariantCulture) +
                    "->" + gap.ToString("0.###", CultureInfo.InvariantCulture) +
                    ";" + capture;
            }
            catch (Exception error)
            { outcome = "unavailable:" + error.GetType().Name; }
            finally { UnityEngine.Object.Destroy(baked); }
            Finish(outcome);
        }

        private Vector3 World(Vector3 bakedVertex)
        { return _renderer.transform.position +
            _renderer.transform.rotation * bakedVertex; }

        private void Finish(string result)
        {
            Restore();
            if (_record != null) _record(result);
            UnityEngine.Object.Destroy(this);
        }

        private void Restore()
        {
            if (!_hasApplied || _tail == null) return;
            if (Quaternion.Angle(_tail.rotation, _applied) <=
                Quaternion.Angle(_tail.rotation, _native))
                _tail.rotation = _native;
            _hasApplied = false;
        }

        private void OnDisable()
        { Restore(); }

        private void OnDestroy()
        { Restore(); }
    }
}
