using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.LevelUp;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Turn Undead native observations on the candidate product (planning/turn-undead/MISSION.md).
    ///
    /// Mode "first-turn" (intermediate checkpoint): a disposable cleric 5 / fighter 2 with Charisma 16 receives its
    /// real positive channel and the product's Turn Undead feat, then uses the product's granted cleric action through
    /// the game's ability command, in real time, against a mixed group placed around it: an ordinary skeleton (mindless)
    /// and a zombie lord (intelligent) whose Will totals are lowered so their genuine saves fail, a zombie lord whose
    /// Will is raised so its save succeeds, an ordinary skeleton beyond 30 feet and a living hostile inside it. The
    /// probe records the cleric's existing channel pool before and after, every RuleSavingThrow and damage/heal rule on
    /// the tracked units, the product's persisted flight state, the native Frightened/panic state and distances over
    /// time, each intelligent round save, a recovery after the zombie lord's Will is raised again, and the mindless
    /// skeleton's unrefreshed one-minute expiry.
    ///
    /// Disclosed setup (fixture, not product logic): Will totals set directly on the spawned undead; the cleric's
    /// positive channel added as the cleric channel selection's choice when the level-up controller leaves it
    /// unselected; the feat added as a fact (normal level-up acquisition is a separate final-checkpoint observation);
    /// brains off on every spawned unit so AI does not issue other commands; tracked units kept alive. A second cleric
    /// with the same build and no feat is the negative control: no Turn action granted and the blueprint refused by its
    /// caster checks while the channel pool is available.
    /// </summary>
    internal sealed partial class TurnUndeadProbe : IOwnedProbe
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string ClericClass = "67819271767a9dd4fbfd4ae700befea0";
        private const string FighterClass = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const string ChannelPositive = "a79013ff4bcd4864cb669622a29ddafb";
        private const string ChannelResource = "5e2bba3e07c37be42909a12945c27de7";
        private const string Skeleton = "e8658c2a211043e4b983a666d3c7068e";
        private const string ZombieLord = "43e731641be4c4d4b906b6ee4f59c3fc";
        private const string UndeadType = "734a29b693e9ec346ba2951b27987e33";

        private readonly string mode;
        private readonly string evidenceDirectory;
        private readonly JObject result = new JObject();
        private readonly List<string> problems = new List<string>();
        private readonly IEnumerator<object> script;
        private readonly List<UnitEntityData> created = new List<UnitEntityData>();
        private readonly List<UnitEntityData> awakeAdded = new List<UnitEntityData>();
        private readonly List<BlueprintUnit> clones = new List<BlueprintUnit>();
        private readonly List<UnitEntityData> silenced = new List<UnitEntityData>();
        private readonly Dictionary<UnitEntityData, string> silencedNames = new Dictionary<UnitEntityData, string>();
        private int interruptedCommands;
        private bool? pausedBefore;
        private readonly Trace trace = new Trace();
        private readonly ColdLoadObservation coldLoad;
        private IDisposable subscription;
        private string verdict;
        private object set;
        private Vector3 origin, forward, right;
        private int unitIndex;
        private string turnSource;

        public TurnUndeadProbe(string mode, string evidenceDirectory = null, ColdLoadObservation coldLoad = null)
        {
            this.mode = mode;
            this.evidenceDirectory = evidenceDirectory;
            this.coldLoad = coldLoad;
            result["mode"] = mode;
            script = Run().GetEnumerator();
        }
        public object Result => result;

        public string Poll()
        {
            if (verdict != null) return verdict;
            bool more;
            try { more = script.MoveNext(); }
            catch (Exception exception) { problems.Add("probe exception: " + exception); more = false; }
            if (more) return null;
            result["trace"] = new JArray(trace.Events.Cast<object>().ToArray());
            result["problems"] = new JArray(problems.Cast<object>().ToArray());
            verdict = problems.Count == 0 ? string.Empty : string.Join(" | ", problems.ToArray());
            return verdict;
        }

        public CleanupReport Release(string testFailure)
        {
            if (interruptedCommands > 0)
                result["cleanupScope"] = interruptedCommands + " pre-existing unit command(s) were interrupted and are not " +
                    "restorable; contained to the disposable loader-compat launch";
            // Each step gives back one kind of owned thing. Per-item steps attempt every item in its own boundary, check
            // its required result afterwards and keep (and report, one entry per item) whatever was not given back.
            var releases = new List<KeyValuePair<string, Action>>
            {
                // Children first, on every exit: still-active child probes and probe slots this probe owns, and a
                // wrapped outcome held but never judged. Every child's completed cleanup report (including those
                // released during normal flow) reaches ours through the ledger.
                new KeyValuePair<string, Action>("child probes", () =>
                {
                    ledger.ForwardUnjudged();
                    foreach (TurnUndeadProbe child in activeChildren.ToArray()) ReleaseChild(child, testFailure);
                    foreach (ProbeSlot slot in childSlots.Where(value => value.IsActive).ToArray())
                        ledger.RecordWrapped(slot.Abandon(testFailure), "abandoned with its owner", null);
                }),
                new KeyValuePair<string, Action>("isolated CotW holders", ClearIsolatedHolders),
                new KeyValuePair<string, Action>("isolated CotW fixture", ReleaseIsolatedFixture),
                new KeyValuePair<string, Action>("live CotW publication unchanged", VerifyLiveCotwUnchanged),
                new KeyValuePair<string, Action>("final turn combat", () => restoreTurnCombat?.Invoke()),
                new KeyValuePair<string, Action>("final presentation", () => restorePresentation?.Invoke()),
                new KeyValuePair<string, Action>("pause flag", () =>
                {
                    if (!pausedBefore.HasValue) return;
                    bool wanted = pausedBefore.Value;
                    Game.Instance.IsPaused = wanted;
                    if (Game.Instance.IsPaused != wanted) throw new InvalidOperationException("the pause flag is " + Game.Instance.IsPaused + " after restoring " + wanted);
                    pausedBefore = null;
                }),
                new KeyValuePair<string, Action>("rule trace", () => TurnUndeadObserverRules.ReleaseHandle(ref subscription)),
                // A silenced area unit the game destroyed meanwhile (run 20261129T012938Z: 10 of 25) holds no brain state
                // left to restore; it is listed by identity in the result rather than dropped silently.
                new KeyValuePair<string, Action>("area brains", () =>
                {
                    var destroyedWhileSilenced = new JArray(silenced.Where(u => u != null && u.Destroyed)
                        .Select(u => (object)(u.UniqueId + " " + (silencedNames.ContainsKey(u) ? silencedNames[u] : "?"))).ToArray());
                    if (destroyedWhileSilenced.Count != 0) result["silencedUnitsDestroyedMeanwhile"] = destroyedWhileSilenced;
                    ledger.ReleaseFailures("area brains", TurnUndeadObserverRules.ReleaseOwned(silenced,
                        u => "brain of " + UnitId(u), u => { if (u != null && !u.Destroyed) u.IsBrainActive = true; },
                        u => u != null && (u.Destroyed || u.IsBrainActive)));
                }),
                new KeyValuePair<string, Action>("awake registrations", () => ledger.ReleaseFailures("awake registrations", TurnUndeadObserverRules.ReleaseOwned(awakeAdded,
                    u => "awake registration of " + UnitId(u), u => Game.Instance.State.AwakeUnits.Remove(u),
                    u => !Game.Instance.State.AwakeUnits.Contains(u)))),
                new KeyValuePair<string, Action>("disposable units", ReleaseUnits),
                new KeyValuePair<string, Action>("unit blueprint clones", () => ledger.ReleaseFailures("unit blueprint clones", TurnUndeadObserverRules.ReleaseOwned(clones,
                    c => Describe(c), c => { if (c != null) UnityEngine.Object.DestroyImmediate(c); }, c => c == null)))
            };
            if (injectedCleanupFailure != null)
                releases.Add(new KeyValuePair<string, Action>(TurnUndeadObserverRules.InjectedStep, () => { throw new InvalidOperationException(injectedCleanupFailure); }));
            return ledger.Release(releases);
        }

        private static string UnitId(UnitEntityData unit) => unit == null ? "(missing unit)" : unit.UniqueId;

        // ---------------------------------------------------------------- unit ownership through confirmed removal

        /// <summary>Units whose destruction this probe requested and has not yet seen completed (still owned).</summary>
        private readonly List<UnitEntityData> pendingUnits = new List<UnitEntityData>();
        /// <summary>Pending units already reported as not removed (still owned; not reported twice).</summary>
        private readonly HashSet<UnitEntityData> reportedUnits = new HashSet<UnitEntityData>();
        /// <summary>
        /// The owner that explicitly takes this probe's still-pending units at Release and confirms their removal after
        /// its own frame wait (an abandon check for its nested probe, a driver for its abandon probe, the recording check
        /// for its driver). Null: nothing waits, so Release reports each unit whose removal it cannot confirm.
        /// </summary>
        private TurnUndeadProbe unitWaiter;
        /// <summary>Restoration failures this probe has observed so far (a recovery check compares counts).</summary>
        private int observations;

        /// <summary>
        /// Requests removal of every unit in <see cref="created"/> (TurnUndeadObserverRules.RequestRemovals): each unit's
        /// tracking and awake registration end and its destruction is requested, each part in its own boundary; a unit
        /// whose request succeeded stays owned as pending until it is seen destroyed. Returns one failure per unit.
        /// </summary>
        private List<string> RequestRemovals()
        {
            created.RemoveAll(u => u == null || u.Destroyed);
            return TurnUndeadObserverRules.RequestRemovals(created, pendingUnits, u => "unit " + UnitId(u), u =>
            {
                trace.Tracked.Remove(u);
                if (!awakeAdded.Contains(u)) return;
                Game.Instance.State.AwakeUnits.Remove(u);
                if (Game.Instance.State.AwakeUnits.Contains(u)) throw new InvalidOperationException("still registered awake");
                awakeAdded.Remove(u);
            }, u => u.Destroy());
        }

        /// <summary>Takes over pending units from a probe that ended before their removal completed.</summary>
        private void AdoptPendingUnits(IEnumerable<UnitEntityData> units)
        {
            foreach (UnitEntityData unit in units)
                if (unit != null && !pendingUnits.Contains(unit)) pendingUnits.Add(unit);
        }

        /// <summary>After a frame wait: removed units leave ownership; each unit still present is observed once and stays owned.</summary>
        private void ConfirmUnitRemoval(string label)
        {
            pendingUnits.RemoveAll(u => u == null || u.Destroyed);
            foreach (UnitEntityData unit in pendingUnits.Where(u => !reportedUnits.Contains(u)).ToArray())
            {
                reportedUnits.Add(unit);
                ObserveRestorationFailure(label + ": spawned unit " + unit.UniqueId + " not removed");
            }
        }

        /// <summary>
        /// Release step: requests removal of every unit still spawned. A pending unit whose removal cannot be confirmed
        /// now (the engine completes it on a later frame) passes to the owner that waits for it, if one was named;
        /// otherwise it is reported, so the slot does not certify isolation while the unit may still exist.
        /// </summary>
        private void ReleaseUnits()
        {
            List<string> failures = RequestRemovals();
            pendingUnits.RemoveAll(u => u == null || u.Destroyed);
            UnitEntityData[] unconfirmed = pendingUnits.Where(u => !reportedUnits.Contains(u)).ToArray();
            if (unconfirmed.Length != 0 && unitWaiter != null)
            {
                unitWaiter.AdoptPendingUnits(unconfirmed);
                foreach (UnitEntityData unit in unconfirmed) pendingUnits.Remove(unit);
                result["unitsHandedToWaitingOwner"] = new JArray(unconfirmed.Select(u => (object)u.UniqueId).ToArray());
            }
            else
                foreach (UnitEntityData unit in unconfirmed) failures.Add(TurnUndeadObserverRules.UnitRemovalUnconfirmed(unit.UniqueId));
            ledger.ReleaseFailures("disposable units", failures);
        }

        // ---------------------------------------------------------------- child ownership

        internal const string InjectedMarker = "injected by abandon-interrupt";
        /// <summary>A test failure the abandon-interrupt driver does not expect: it must treat it as genuine.</summary>
        internal const string DistinctMarker = "distinct test cleanup failure (driver-recording check)";
        private readonly List<TurnUndeadProbe> activeChildren = new List<TurnUndeadProbe>();
        private readonly List<ProbeSlot> childSlots = new List<ProbeSlot>();
        private readonly List<TurnUndeadProbe> retriedChildren = new List<TurnUndeadProbe>();
        internal const string ObservedPrefix = TurnUndeadObserverRules.ObservedPrefix;
        /// <summary>Release-step failures, child and wrapped-slot failures and observed restoration failures this probe forwards.</summary>
        private readonly ProbeFailureLedger ledger = new ProbeFailureLedger();

        /// <summary>
        /// A restoration this probe checked failed (before, during or after an operation, or after a release it owned):
        /// it goes into the cleanup report Release returns (so the enclosing slot reports unrestored isolation and
        /// refuses reuse) and stops any further case or mutation.
        /// </summary>
        private void ObserveRestorationFailure(string failure)
        {
            ledger.Observe(failure);
            problems.Add(failure);
            stoppedOnCleanupFailure = true;
            observations++;
        }

        /// <summary>The child probe currently owned (abandon modes), or null.</summary>
        private TurnUndeadProbe CurrentChild => activeChildren.FirstOrDefault();

        private TurnUndeadProbe AdoptChild(TurnUndeadProbe child)
        {
            activeChildren.Add(child);
            return child;
        }

        /// <summary>Releases an owned child exactly once and keeps its completed cleanup report.</summary>
        private CleanupReport ReleaseChild(TurnUndeadProbe child, string reason)
        {
            if (!activeChildren.Remove(child)) throw new InvalidOperationException("child probe " + child.mode + " is not owned or was already released");
            CleanupReport report;
            try { report = child.Release(reason) ?? new CleanupReport(); }
            catch (Exception exception)
            {
                // The child's release did not complete: it stays owned, so this probe's own Release tries it again.
                report = new CleanupReport();
                report.Failures.Add("release threw: " + exception.GetType().Name + ": " + exception.Message);
                if (!retriedChildren.Contains(child)) { retriedChildren.Add(child); activeChildren.Add(child); }
            }
            ledger.RecordChild(child.mode, report.Failures);
            return report;
        }

        /// <summary>
        /// Holds a wrapped child's final outcome from the moment it exists, so that Release forwards all of it if this
        /// probe ends before judging it. RecordWrappedOutcome releases the hold.
        /// </summary>
        private void HoldWrapped(ProbeOutcome outcome, string how) => ledger.Hold(outcome, how);

        /// <summary>
        /// Records a wrapped child's outcome, consuming at most the one exact failure a verdict accepted (null: none).
        /// Every other failure is kept and reaches this probe's own cleanup report.
        /// </summary>
        private void RecordWrappedOutcome(ProbeOutcome outcome, string how, string consumed) => ledger.RecordWrapped(outcome, how, consumed);

        private void RecordWrappedOutcomeAll(ProbeOutcome outcome, string how, IList<string> consumed) => ledger.RecordWrappedAll(outcome, how, consumed);

        /// <summary>Whether any of the given released probes still holds its rule subscription (its disposal failed).</summary>
        private static bool AnySubscriptionOpen(params TurnUndeadProbe[] released) => released.Any(p => p != null && p.subscription != null);

        private static JToken NullableText(string value) => value == null ? JValue.CreateNull() : (JToken)value;

        /// <summary>A stable description of a live Unity object (type, name, instance id) for observations and verdicts.</summary>
        private static string Describe(UnityEngine.Object value) =>
            value == null ? "(destroyed)" : value.GetType().Name + " " + value.name + " #" + value.GetInstanceID();

        /// <summary>Records a child slot's outcome whole (nothing consumed).</summary>
        private void RecordSlotOutcome(ProbeOutcome outcome, string how) => ledger.RecordWrapped(outcome, how, null);

        private IEnumerable<object> Run()
        {
            Assembly product = ProductProbes.Entry().Assembly;
            Type module = product.GetType("KingmakerGunslinger.TurnUndead.TurnUndeadModule", true);
            result["moduleStatus"] = (string)module.GetProperty("Status", Any).GetValue(null, null);
            set = module.GetProperty("Blueprints", Any).GetValue(null, null);
            if (set == null) { problems.Add("Turn Undead is not registered: " + result["moduleStatus"]); yield break; }
            result["featPublished"] = (bool)module.GetProperty("FeatPublished", Any).GetValue(null, null);
            result["resistanceEvidence"] = new JArray(((IEnumerable<string>)module.GetProperty("ResistanceEvidence", Any).GetValue(null, null)).Cast<object>().ToArray());
            object cotw = module.GetProperty("CotwPublication", Any).GetValue(null, null);
            result["cotw"] = cotw == null ? "failed" : (string)Member(cotw, "Availability");
            result["area"] = Game.Instance.CurrentlyLoadedArea == null ? null : Game.Instance.CurrentlyLoadedArea.name;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            origin = ObstacleAnalyzer.TraceAlongNavmesh(main.Position, main.Position + Quaternion.Euler(0, main.Orientation, 0) * Vector3.forward * 8f);
            forward = Quaternion.Euler(0, main.Orientation, 0) * Vector3.forward;
            right = Quaternion.Euler(0, main.Orientation + 90f, 0) * Vector3.forward;
            subscription = EventBus.Subscribe(trace);
            // The pause flag is restored by Release on every exit, including an abandoned probe.
            pausedBefore = Game.Instance.IsPaused;
            IEnumerable<object> body = mode == "final-turn-based" ? FinalTurnBased() :
                mode == "final-overlap" ? FinalOverlap() :
                mode == "final-cyclops-recovery" ? FinalCyclopsRecovery() :
                mode == "final-resistance-controls" ? FinalResistanceControls() :
                mode == "final-module-off" ? FinalModuleOffer(false) :
                mode == "final-module-on" ? FinalModuleOffer(true) :
                mode == "final-cotw-encounter" ? FinalEncounter(true) :
                mode == "final-encounter" ? FinalEncounter(false) :
                mode == "final-feat-ui" ? FinalFeatPresentation() :
                mode == "final-feat-ui-ineligible" ? FinalFeatPresentation(false) :
                mode == "final-action-ui" ? FinalPresentation() :
                mode == "provider-modified-tooltip" ? FinalPresentation(modifiedCalculator: true) :
                mode == "final-action-ui-reload" ? FinalPresentationReload() :
                mode == "final-respec" ? FinalRespec() :
                (mode == "final-save" || mode == "final-save-unpinned") ? FinalSave() :
                mode == "final-reload" ? FinalReload() :
                mode == "final-wizard" ? FinalWizard() :
                mode == "final-sources" ? FinalSources() :
                mode == "oracle-provider-baseline" ? OracleProvider(false) :
                mode == "oracle-provider" ? OracleProvider(true) :
                mode == "oracle-cast-name-ui" ? OracleProvider(true, castNameUi: true) :
                mode == "provider-payments" ? ProviderPayments() :
                mode == "provider-acquisition" ? ProviderAcquisition() :
                mode == "ravener-acquisition" ? RavenerAcquisition() :
                mode == "provider-extension" ? ProviderExtension() :
                mode == "provider-conditional" ? ProviderConditional() :
                mode == "provider-alias" ? ProviderAlias() :
                mode == "provider-stock-heal" ? ProviderStockHeal() :
                mode == "provider-stock-heal-no-harm" ? ProviderStockHeal(missingHarm: true) :
                mode == "provider-affordable-aliases" ? ProviderAffordableAliases() :
                mode == "provider-external-pools" ? ProviderExternalPools() :
                mode == "provider-extra-heal-without-harm" ? ProviderExtraHealWithoutHarm() :
                mode == "provider-shipped-pool" ? ProviderShippedPool() :
                mode == "provider-conflicting-cleric-text" ? ProviderConflictingClericText() :
                mode == "provider-extra-fixed-two" ? ProviderExtraSecondary(fixedExtraPrice: true) :
                mode == "provider-extra-secondary" ? ProviderExtraSecondary() :
                mode == "provider-extra-broken-ordinary" ? ProviderExtraSecondary(brokenOrdinary: true) :
                mode == "provider-variable-labels" ? ProviderVariableLabels() :
                mode == "provider-wrapper-replaced" ? ProviderWrapperReplacement(false) :
                mode == "provider-wrapper-ambiguous" ? ProviderWrapperReplacement(true) :
                mode == "provider-shared-pin-write" ? ProviderPinWrite(sharedChannel: true) :
                mode == "provider-shared-pin-added" ? ProviderSharedPin(added: true) :
                mode == "provider-shared-pin-removed" ? ProviderSharedPin(added: false) :
                mode == "provider-heal-alias" ? ProviderHealAlias() :
                mode == "provider-late-wrapper" ? ProviderLateWrapper() :
                mode == "provider-visible-alternate" ? ProviderLateWrapper(visibleDenied: true) :
                mode == "provider-alias-ungranted-parent" ? ProviderPinReload(alias: true, displacedParent: true) :
                mode == "provider-alias-second-wrapper" ? ProviderSecondWrapperPin(added: true) :
                mode == "provider-alias-second-removed" ? ProviderSecondWrapperPin(added: false) :
                mode == "provider-paired-registry-reload" ? ProviderPairedRegistryReload() :
                mode == "provider-override-payment" ? ProviderOverriddenPayment() :
                mode == "provider-shipped-cost" ? ProviderShippedCost() :
                mode == "provider-extra-missing-menu" ? ProviderExtraMissingMenu() :
                mode == "provider-shipped-alias" ? ProviderShippedAlias() :
                mode == "provider-empyreal-dc" ? ProviderEmpyrealDc() :
                mode == "provider-ordinary-direct-collision" ? ProviderOrdinaryCollision(wrongType: false) :
                mode == "provider-ordinary-wrong-type-collision" ? ProviderOrdinaryCollision(wrongType: true) :
                mode == "provider-clone-admission" ? ProviderExtension(cloneControl: true) :
                mode == "provider-fallback-localization" ? CotwRegistrationBoundary() :
                mode == "provider-cleric-direct-pin-plain" ? ProviderClericDirectPin(redundant: false) :
                mode == "provider-cleric-direct-pin-redundant" ? ProviderClericDirectPin(redundant: true) :
                mode == "provider-shaman-heal-pin-third" ? ProviderShamanThirdPin() :
                mode == "provider-shaman-heal-pin-write" ? ProviderPairPinWrite(shaman: true) :
                mode == "provider-cleric-direct-pin-write" ? ProviderPairPinWrite(shaman: false) :
                mode.StartsWith("provider-v8-", StringComparison.Ordinal) ? RoundEightProvider() :
                mode.StartsWith("provider-v9-", StringComparison.Ordinal) ? RoundNineProvider() :
                mode.StartsWith("provider-v10-", StringComparison.Ordinal) ? RoundTenProvider() :
                mode.StartsWith("provider-v11-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v12-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v13-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v14-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v15-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v16-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v17-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v18-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v19-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v20-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v21-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v22-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v23-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v24-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v25-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v26-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v27-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v28-", StringComparison.Ordinal) ||
                    mode.StartsWith("provider-v29-", StringComparison.Ordinal) ? RoundElevenProvider() :
                mode == "provider-pin-write" ? ProviderPinWrite() :
                mode == "provider-pin-reload" ? ProviderPinReload() :
                mode == "provider-pin-module-off" ? ProviderPinReload(moduleOff: true) :
                mode == "provider-alias-write" ? ProviderPinWrite(alias: true) :
                mode == "provider-alias-reload" ? ProviderPinReload(alias: true, aliasPresent: true) :
                mode == "provider-alias-removed" ? ProviderPinReload(alias: true) :
                mode == "provider-migration-write" ? ProviderPinWrite(preExpansion: true) :
                mode == "provider-migration-load" ? ProviderMigration() :
                mode == "provider-menu" ? ProviderMenu() :
                (mode == "provider-installed-dc" || mode == "provider-installed-cotw-dc") ? ProviderInstalledDc() :
                mode == "provider-favored-dc" ? ProviderFavoredDc() :
                mode == "provider-antipaladin" ? ProviderAntipaladin() :
                mode == "provider-spirit" ? ProviderSpirit() :
                mode == "final-census" ? FinalCensus() :
                mode == "first-turn" ? FirstTurn() :
                mode == "undead-caster" ? UndeadCaster() :
                mode == "selective" ? Selective() :
                mode == "contracts" ? Contracts() :
                mode == "abandon" ? Abandon() :
                mode == "abandon-interrupt" ? AbandonInterrupt() :
                mode == "cotw-rollback" ? CotwRollback() :
                mode == "cotw-rollback-interrupt" ? CotwRollbackInterrupt() :
                mode == "cotw-gameplay" ? CotwGameplay() :
                mode == "abandon-interrupt-recording" ? AbandonInterruptRecording() :
                mode == "abandon-interrupt-recording-stop" ? AbandonInterruptRecordingStop() :
                mode == "abandon-interrupt-recording-observed-stop" ? AbandonInterruptRecordingObservedStop() :
                mode == "cotw-registration-boundary-stop" ? CotwRegistrationBoundaryStop() :
                mode == "abandon-observed-check" ? AbandonObservedCheck() :
                mode == "fixture-release-targets" ? FixtureReleaseTargets() :
                mode == "fixture-release-fault" ? FixtureReleaseFault() :
                mode == "unit-release-check" ? UnitReleaseCheck() :
                mode == "cotw-rollback-stop" ? CotwRollbackStop() :
                mode == "cotw-registration-boundary" ? CotwRegistrationBoundary() : null;
            if (body == null) { problems.Add("unknown mode " + mode); yield break; }
            // The body runs to its end, an early return or an exception; then this probe removes its own units and waits
            // to see them gone (the engine completes a unit destruction on a later frame, which Release cannot wait for).
            IEnumerator<object> steps = body.GetEnumerator();
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception exception) { problems.Add("probe exception: " + exception); break; }
                if (!more) break;
                yield return steps.Current;
            }
            foreach (object step in RemoveOwnUnits()) yield return step;
        }

        /// <summary>
        /// Removes every unit this probe spawned and waits up to 30 frames (unpaused; Release restores the prior pause
        /// flag) for the engine to complete the destruction; each unit stays owned until it is seen destroyed, and each
        /// still present after the wait is a restoration failure in this probe's cleanup report. An abandoned or
        /// interrupted probe never reaches this point: Release passes its pending units to the owner that waits for
        /// them, or reports them.
        /// </summary>
        private IEnumerable<object> RemoveOwnUnits()
        {
            UnitEntityData[] own = created.Where(u => u != null && !u.Destroyed).ToArray();
            if (own.Length == 0) yield break;
            foreach (string failure in RequestRemovals()) ObserveRestorationFailure("own units: " + failure);
            int frames = 0;
            while (frames < 30 && own.Any(u => !u.Destroyed))
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                frames++;
                yield return null;
            }
            result["ownUnitsRemoved"] = new JObject { ["units"] = own.Length, ["frames"] = frames, ["remaining"] = own.Count(u => !u.Destroyed) };
            ConfirmUnitRemoval("own units");
        }

        // ---------------------------------------------------------------- product identities

        private BlueprintFeature Feat => (BlueprintFeature)Member(set, "Feat");
        private BlueprintBuff Fleeing => (BlueprintBuff)Member(set, "Fleeing");

        private BlueprintAbility Direct(string kind)
        {
            foreach (object source in (Array)Member(set, "Sources"))
                if (Member(Member(source, "Contract"), "Kind").ToString() == kind) return (BlueprintAbility)Member(source, "Direct");
            throw new InvalidOperationException("no Turn Undead source " + kind);
        }

        private static object Member(object instance, string name)
        {
            PropertyInfo property = instance.GetType().GetProperty(name, Any);
            if (property != null) return property.GetValue(instance, null);
            FieldInfo field = instance.GetType().GetField(name, Any);
            if (field != null) return field.GetValue(instance);
            throw new MissingMemberException(instance.GetType().FullName, name);
        }

        private static T Blueprint<T>(string guid) where T : BlueprintScriptableObject
        {
            T value = ResourcesLibrary.TryGetBlueprint<T>(guid);
            if (value == null) throw new InvalidOperationException("missing native blueprint " + guid);
            return value;
        }

        // ---------------------------------------------------------------- fixture

        private void SilenceArea()
        {
            // Fixture: every pre-existing unit (area NPCs and the fixture party) is silenced for the observation and
            // restored on release, so nothing fights the spawned undead (run 20261128T095145Z: an area unit damaged the
            // fleeing skeleton, ending its effect early; run 20261128T095946Z: the party character auto-attacked).
            foreach (UnitEntityData unit in Game.Instance.State.Units.ToArray())
            {
                if (unit == null || unit.Destroyed || !unit.IsBrainActive) continue;
                unit.IsBrainActive = false;
                silenced.Add(unit);
                silencedNames[unit] = unit.Blueprint == null ? "?" : unit.Blueprint.name;
                if (!unit.Commands.Empty) { unit.Commands.InterruptAll(true); interruptedCommands++; }
            }
            result["silencedAreaUnits"] = silenced.Count;
            result["interruptedCommands"] = interruptedCommands;
        }

        private Vector3 Spot(float forwardMeters, float rightMeters) =>
            ObstacleAnalyzer.TraceAlongNavmesh(origin, origin + forward * forwardMeters + right * rightMeters);

        /// <summary>A reachable navmesh point at least <paramref name="minimum"/> metres from the origin, or null.</summary>
        private Vector3? FarSpot(float minimum)
        {
            foreach (float meters in new[] { 16f, 14f, 12f })
                for (int step = 0; step < 16; step++)
                {
                    Vector3 direction = Quaternion.Euler(0, step * 22.5f, 0) * forward;
                    Vector3 point = ObstacleAnalyzer.TraceAlongNavmesh(origin, origin + direction * meters);
                    if (Vector3.Distance(point, origin) >= minimum) return point;
                }
            return null;
        }

        private UnitEntityData Track(UnitEntityData unit, string label)
        {
            if (unit == null) throw new InvalidOperationException("the game did not spawn a " + label);
            created.Add(unit); // owned from the moment it exists, even if it is unusable
            if (unit.View == null) throw new InvalidOperationException("the game did not spawn a live " + label);
            Game.Instance.EntityCreator.Tick();
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            unit.Descriptor.State.Immortality.Retain();
            unit.Wake(900f);
            if (!Game.Instance.State.AwakeUnits.Contains(unit)) { Game.Instance.State.AwakeUnits.Add(unit); awakeAdded.Add(unit); }
            trace.Tracked.Add(unit);
            return unit;
        }

        private UnitEntityData SpawnFriendly(string label, Vector3 at)
        {
            BlueprintUnit clone = UnityEngine.Object.Instantiate(BlueprintRoot.Instance.DefaultPlayerCharacter);
            clone.name = "KmgTurnUndead_" + label + "_" + (++unitIndex);
            clone.IsCheater = false;
            clones.Add(clone);
            return Track(Game.Instance.EntityCreator.SpawnUnit(clone, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState), label);
        }

        private UnitEntityData SpawnNative(string guid, string label, Vector3 at) =>
            Track(Game.Instance.EntityCreator.SpawnUnit(Blueprint<BlueprintUnit>(guid), at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState), label);

        /// <summary>A living copy of the default character under the first loaded faction hostile to the cleric.</summary>
        private UnitEntityData SpawnLivingHostile(UnitEntityData enemyOf, Vector3 at)
        {
            BlueprintUnit source = BlueprintRoot.Instance.DefaultPlayerCharacter;
            var seen = new HashSet<BlueprintFaction>();
            foreach (BlueprintUnit candidate in ResourcesLibrary.GetBlueprints<BlueprintUnit>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
            {
                BlueprintFaction faction = candidate.Faction;
                if (faction == null || ReferenceEquals(faction, source.Faction) || !seen.Add(faction)) continue;
                BlueprintUnit clone = UnityEngine.Object.Instantiate(source);
                clone.name = "KmgTurnUndead_Living_" + (++unitIndex);
                clone.Faction = faction;
                UnitEntityData unit = null;
                try { unit = Game.Instance.EntityCreator.SpawnUnit(clone, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState); }
                catch (Exception) { }
                if (unit != null && unit.IsEnemy(enemyOf)) { clones.Add(clone); return Track(unit, "living hostile"); }
                if (unit != null) unit.Dispose();
                UnityEngine.Object.DestroyImmediate(clone);
            }
            throw new InvalidOperationException("no loaded faction produced a living hostile");
        }

        private static void Level(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            if (apply == null) throw new MissingMethodException("LevelUpController.ApplyLevelup");
            for (int level = 1; level <= levels; level++)
            {
                bool first = unit.Descriptor.Progression.CharacterLevel == 0;
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                    first ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
        }

        private static void FleeContext(UnitEntityData cleric, UnitEntityData undead)
        {
            cleric.CombatState.JoinCombat();
            undead.CombatState.JoinCombat();
            if (!undead.Memory.Contains(cleric)) undead.Memory.Add(cleric);
            if (!cleric.Memory.Contains(undead)) cleric.Memory.Add(undead);
        }

        private static IEnumerable<object> Settle(double gameSeconds, float wallBudget, Func<bool> done)
        {
            TimeSpan start = Game.Instance.TimeController.GameTime;
            float until = Time.realtimeSinceStartup + wallBudget;
            while (Time.realtimeSinceStartup < until)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                if ((Game.Instance.TimeController.GameTime - start).TotalSeconds >= gameSeconds && done()) break;
                yield return null;
            }
            Game.Instance.IsPaused = true;
        }

        private static double Now => Game.Instance.TimeController.GameTime.TotalSeconds;

        // ---------------------------------------------------------------- observation

        private Buff FleeingOn(UnitEntityData unit) =>
            unit == null || unit.Destroyed ? null : unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => ReferenceEquals(b.Blueprint, Fleeing));

        private static JObject State(Buff buff)
        {
            if (buff == null) return null;
            object logic = buff.Components.FirstOrDefault(c => c.GetType().Name == "TurnUndeadFleeingState");
            if (logic == null) return new JObject { ["component"] = false };
            Func<string, object> field = name => logic.GetType().GetField(name, Any).GetValue(logic);
            return new JObject
            {
                ["component"] = true, ["componentName"] = ((UnityEngine.Object)logic).name,
                ["initialized"] = (bool)field("_initialized"), ["mindless"] = (bool)field("_mindless"), ["ownerReview"] = (bool)field("_ownerReview"),
                ["dc"] = (int)field("_dc"), ["rule"] = (string)field("_rule"), ["sourceAbility"] = (string)field("_sourceAbility"),
                ["timeLeftSeconds"] = Math.Round(buff.TimeLeft.TotalSeconds, 2), ["contextDc"] = buff.Context.Params.DC,
                ["contextSourceAbility"] = buff.Context.SourceAbility == null ? null : buff.Context.SourceAbility.AssetGuid
            };
        }

        private JObject Unit(UnitEntityData unit, UnitEntityData from)
        {
            Buff buff = FleeingOn(unit);
            return new JObject
            {
                ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint.AssetGuid, ["name"] = unit.Blueprint.name,
                ["undead"] = unit.Descriptor.HasFact(Blueprint<BlueprintUnitFact>(UndeadType)),
                ["distance"] = Math.Round(Vector3.Distance(unit.Position, from.Position), 2),
                ["frightened"] = unit.Descriptor.State.HasCondition(UnitCondition.Frightened), ["panicked"] = unit.Descriptor.State.IsPanicked,
                ["damage"] = unit.Descriptor.Damage, ["fleeing"] = State(buff),
                ["saveWill"] = unit.Stats.SaveWill.ModifiedValue
            };
        }

        /// <summary>Saves caused by the Turn action (its context or its flight buff); unrelated area saves are excluded.</summary>
        private JArray Saves(UnitEntityData unit, int fromSeq) => new JArray(trace.Events
            .Where(e => (int)e["seq"] > fromSeq && (string)e["what"] == "save" && (string)e["unit"] == unit.UniqueId &&
                (string)e["sourceAbility"] == turnSource).Cast<object>().ToArray());

        private int Seq => trace.Events.Count == 0 ? 0 : (int)trace.Events.Last()["seq"];

        // ---------------------------------------------------------------- first turn

        private IEnumerable<object> FirstTurn()
        {
            BlueprintAbility clericTurn = Direct("Cleric");
            turnSource = clericTurn.AssetGuid;
            result["blueprints"] = new JObject
            {
                ["feat"] = new JObject { ["guid"] = Feat.AssetGuid, ["name"] = Feat.Name, ["icon"] = Feat.Icon == null ? null : Feat.Icon.name, ["groups"] = string.Join(",", Feat.Groups.Select(g => g.ToString()).ToArray()) },
                ["clericAction"] = new JObject { ["guid"] = clericTurn.AssetGuid, ["name"] = clericTurn.Name, ["icon"] = clericTurn.Icon == null ? null : clericTurn.Icon.name,
                    ["type"] = clericTurn.Type.ToString(), ["actionType"] = clericTurn.ActionType.ToString(), ["metamagic"] = clericTurn.AvailableMetamagic.ToString(),
                    ["savingThrowText"] = clericTurn.LocalizedSavingThrow == null ? null : (string)clericTurn.LocalizedSavingThrow,
                    ["durationText"] = clericTurn.LocalizedDuration == null ? null : (string)clericTurn.LocalizedDuration,
                    ["components"] = new JArray(clericTurn.ComponentsArray.Select(c => (object)(c.GetType().Name + ":" + c.name)).ToArray()) },
                ["fleeing"] = new JObject { ["guid"] = Fleeing.AssetGuid, ["name"] = Fleeing.Name, ["icon"] = Fleeing.Icon == null ? null : Fleeing.Icon.name,
                    ["stacking"] = Fleeing.Stacking.ToString(), ["descriptor"] = Fleeing.ComponentsArray.Length }
            };
            Game.Instance.IsPaused = true;
            BlueprintAbilityResource pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            SilenceArea();

            // ---- cleric 5 / fighter 2, Charisma 16
            UnitEntityData cleric = SpawnFriendly("Cleric", origin);
            cleric.Descriptor.Stats.Charisma.BaseValue = 16;
            cleric.Descriptor.Stats.Wisdom.BaseValue = 14;
            Level(cleric, Blueprint<BlueprintCharacterClass>(ClericClass), 5);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);
            bool channelFromLevelUp = cleric.Descriptor.HasFact(channel);
            if (!channelFromLevelUp) cleric.Descriptor.AddFact(channel);
            Level(cleric, Blueprint<BlueprintCharacterClass>(FighterClass), 2);
            yield return null;
            int poolBeforeFeat = cleric.Descriptor.Resources.GetResourceAmount(pool);
            cleric.Descriptor.AddFact(Feat);
            yield return null;
            int poolAfterFeat = cleric.Descriptor.Resources.GetResourceAmount(pool);
            JObject setup = new JObject
            {
                ["clericLevel"] = cleric.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>(ClericClass)),
                ["characterLevel"] = cleric.Descriptor.Progression.CharacterLevel,
                ["charismaBonus"] = cleric.Stats.Charisma.Bonus, ["channelFromLevelUp"] = channelFromLevelUp,
                ["poolBeforeFeat"] = poolBeforeFeat, ["poolAfterFeat"] = poolAfterFeat,
                ["hasFeat"] = cleric.Descriptor.HasFact(Feat),
                ["grantedActions"] = new JArray(new[] { "Cleric", "Paladin", "Hospitaler", "Empyreal" }
                    .Where(k => cleric.Descriptor.Abilities.GetAbility(Direct(k)) != null).Cast<object>().ToArray())
            };
            result["setup"] = setup;
            if (poolAfterFeat != poolBeforeFeat) problems.Add("learning the feat changed the channel pool from " + poolBeforeFeat + " to " + poolAfterFeat);
            if (setup["grantedActions"].Count() != 1 || (string)setup["grantedActions"][0] != "Cleric")
                problems.Add("the feat granted " + setup["grantedActions"] + " instead of exactly the cleric action");
            if (poolBeforeFeat < 1) { problems.Add("the cleric has no channel use to spend"); yield break; }

            // ---- negative control: the same cleric build without the feat
            UnitEntityData control = SpawnFriendly("ControlCleric", Spot(-1f, -3f));
            control.Descriptor.Stats.Charisma.BaseValue = 16;
            Level(control, Blueprint<BlueprintCharacterClass>(ClericClass), 5);
            if (!control.Descriptor.HasFact(channel)) control.Descriptor.AddFact(channel);
            Level(control, Blueprint<BlueprintCharacterClass>(FighterClass), 2);
            yield return null;
            var controlData = new AbilityData(clericTurn, control.Descriptor);
            JObject negative = new JObject
            {
                ["hasFeat"] = control.Descriptor.HasFact(Feat), ["hasPositiveChannel"] = control.Descriptor.HasFact(channel),
                ["channelPool"] = control.Descriptor.Resources.GetResourceAmount(pool),
                ["grantedActions"] = new JArray(new[] { "Cleric", "Paladin", "Hospitaler", "Empyreal" }
                    .Where(k => control.Descriptor.Abilities.GetAbility(Direct(k)) != null).Cast<object>().ToArray()),
                ["blueprintCastableWithoutFeat"] = controlData.IsAvailableForCast,
                ["featHolderCastable"] = new AbilityData(clericTurn, cleric.Descriptor).IsAvailableForCast
            };
            result["negativeControl"] = negative;
            if ((bool)negative["hasFeat"] || negative["grantedActions"].Count() != 0)
                problems.Add("a cleric without the feat holds Turn Undead: " + negative.ToString(Newtonsoft.Json.Formatting.None));
            if ((int)negative["channelPool"] < 1) problems.Add("the control cleric has no channel use, so the negative check is not meaningful");
            if ((bool)negative["blueprintCastableWithoutFeat"]) problems.Add("the Turn action is castable by a cleric without the feat");
            if (!(bool)negative["featHolderCastable"]) problems.Add("the feat holder's Turn action fails its own caster checks");

            // ---- targets
            UnitEntityData skeleton = SpawnNative(Skeleton, "skeleton", Spot(4f, 0f));
            UnitEntityData lord = SpawnNative(ZombieLord, "zombie lord", Spot(3f, 2.5f));
            UnitEntityData strong = SpawnNative(ZombieLord, "strong zombie lord", Spot(3f, -2.5f));
            Vector3? farPoint = FarSpot(11f);
            if (farPoint == null) { problems.Add("fixture: no reachable navmesh point at least 11 m from the cleric for the beyond-30-feet skeleton"); yield break; }
            UnitEntityData far = SpawnNative(Skeleton, "far skeleton", farPoint.Value);
            UnitEntityData living = SpawnLivingHostile(cleric, Spot(-3f, 0f));
            skeleton.Stats.SaveWill.BaseValue = -100;
            lord.Stats.SaveWill.BaseValue = -100;
            strong.Stats.SaveWill.BaseValue = 100;
            foreach (UnitEntityData undead in new[] { skeleton, lord, strong, far }) FleeContext(cleric, undead);
            yield return null;
            var units = new[] { skeleton, lord, strong, far, living };
            result["before"] = new JArray(units.Select(u => (object)Unit(u, cleric)).ToArray());

            // ---- the cast
            Ability fact = cleric.Descriptor.Abilities.GetAbility(clericTurn);
            var data = new AbilityData(fact);
            int expectedDc = 10 + 5 / 2 + cleric.Stats.Charisma.Bonus;
            JObject cast = new JObject
            {
                ["available"] = data.IsAvailable, ["previewDc"] = data.CalculateParams().DC, ["expectedDc"] = expectedDc,
                ["nativeCharacterLevelDcWouldBe"] = 10 + cleric.Descriptor.Progression.CharacterLevel / 2 + cleric.Stats.Charisma.Bonus,
                ["poolBefore"] = cleric.Descriptor.Resources.GetResourceAmount(pool)
            };
            result["cast"] = cast;
            int seqBefore = Seq;
            double castAt = Now;
            cleric.Commands.InterruptAll(true);
            var command = new UnitUseAbility(data, new TargetWrapper(cleric));
            command.IgnoreCooldown(null);
            cleric.Commands.Run(command);
            foreach (object step in Settle(0.0, 30f, () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded))) yield return step;
            cast["commandResult"] = command.Result.ToString();
            cast["poolAfter"] = cleric.Descriptor.Resources.GetResourceAmount(pool);
            cast["gameSecondsToFinish"] = Math.Round(Now - castAt, 2);
            cast["clericSaves"] = Saves(cleric, seqBefore);
            JArray after = new JArray(units.Select(u => (object)Unit(u, cleric)).ToArray());
            result["afterCast"] = after;
            foreach (UnitEntityData u in units) cast["saves." + u.UniqueId] = Saves(u, seqBefore);
            // AbilityData.CalculateParams() does not run ability calculators (ContextCalculateAbilityParamsBasedOnClass is
            // applied to the execution context), so previewDc is the engine's calculator-less value and is recorded only.
            // What a rendered tooltip shows is not observed here (pending UI evidence). The DC asserted is the one rolled.
            cast["previewDcNote"] = "AbilityData.CalculateParams without ability calculators; informational";
            float farDistance = Vector3.Distance(far.Position, cleric.Position);
            cast["farSkeletonDistanceAtCast"] = Math.Round(farDistance, 2);
            if (farDistance <= 9.6f) problems.Add("fixture: the beyond-30-feet skeleton stood " + Math.Round(farDistance, 2) + " m away at the cast");
            if ((int)cast["poolAfter"] != (int)cast["poolBefore"] - 1) problems.Add("the channel pool went from " + cast["poolBefore"] + " to " + cast["poolAfter"] + ", not exactly one use");
            // Every target is judged from the save it actually rolled; the Will adjustments only make the wanted
            // outcome likely. A wanted outcome the dice did not produce is missing coverage, not a product defect.
            string skeletonRoll = Judge("skeleton", skeleton, true, seqBefore, expectedDc);
            string lordRoll = Judge("zombie lord", lord, true, seqBefore, expectedDc);
            string strongRoll = Judge("strong zombie lord", strong, true, seqBefore, expectedDc);
            Judge("the living channeler", cleric, false, seqBefore, expectedDc);
            Judge("the skeleton beyond 30 feet", far, false, seqBefore, expectedDc);
            Judge("the living hostile", living, false, seqBefore, expectedDc);
            Gap("skeleton", "failed", skeletonRoll);
            Gap("zombie lord", "failed", lordRoll);
            Gap("strong zombie lord", "passed", strongRoll);
            result["initialOutcomes"] = new JObject { ["skeleton"] = skeletonRoll, ["zombieLord"] = lordRoll, ["strongZombieLord"] = strongRoll };
            if (skeletonRoll == "failed") ExpectState("skeleton", skeleton, true, expectedDc, clericTurn.AssetGuid, "mindless-family");
            if (lordRoll == "failed") ExpectState("zombie lord", lord, false, expectedDc, clericTurn.AssetGuid, "intelligent-identity-fact");
            if (trace.Events.Any(e => (int)e["seq"] > seqBefore && ((string)e["what"] == "damage" || (string)e["what"] == "heal") && (string)e["initiator"] == cleric.UniqueId))
                problems.Add("Turn Undead dealt damage or healing");

            // ---- flight and rounds (real time)
            int seqRounds = Seq;
            double roundsStart = Now;
            float skeletonStart = Vector3.Distance(skeleton.Position, cleric.Position);
            float lordStart = Vector3.Distance(lord.Position, cleric.Position);
            foreach (object step in Settle(13.0, 60f, () => true)) yield return step;
            JObject rounds = new JObject
            {
                ["gameSeconds"] = Math.Round(Now - roundsStart, 2),
                ["otherSavesDuringRounds"] = trace.Events.Count(e => (int)e["seq"] > seqRounds && (string)e["what"] == "save" && (string)e["sourceAbility"] != turnSource),
                ["skeletonDistance"] = new JArray(Math.Round(skeletonStart, 2), Math.Round(Vector3.Distance(skeleton.Position, cleric.Position), 2)),
                ["lordDistance"] = new JArray(Math.Round(lordStart, 2), Math.Round(Vector3.Distance(lord.Position, cleric.Position), 2)),
                ["skeletonRepeatSaves"] = Saves(skeleton, seqRounds), ["lordRepeatSaves"] = Saves(lord, seqRounds),
                ["skeleton"] = Unit(skeleton, cleric), ["lord"] = Unit(lord, cleric), ["strong"] = Unit(strong, cleric)
            };
            result["rounds"] = rounds;
            if (skeletonRoll == "failed")
            {
                // Movement is sampled over this window only; the effect's lifetime is measured separately below.
                if (Vector3.Distance(skeleton.Position, cleric.Position) - skeletonStart < 2f) problems.Add("the failed mindless skeleton did not move away during the sampled window (native flight not observed)");
                bool unusedMindless;
                problems.AddRange(TurnUndeadObserverRules.JudgeRepeats("the mindless skeleton", false, Records(Saves(skeleton, seqRounds)), FleeingOn(skeleton) != null, out unusedMindless));
            }
            bool lordRecoveredEarly = false;
            if (lordRoll == "failed")
            {
                int lordRounds = Saves(lord, seqRounds).Count;
                if (lordRounds < 1 || lordRounds > 3) problems.Add("the intelligent zombie lord made " + lordRounds + " repeat saves in about two rounds");
                problems.AddRange(TurnUndeadObserverRules.JudgeRepeats("the zombie lord", true, Records(Saves(lord, seqRounds)), FleeingOn(lord) != null, out lordRecoveredEarly));
            }
            rounds["lordRecoveredEarly"] = lordRecoveredEarly;

            // ---- intelligent recovery (already observed if a repeat save succeeded during the rounds)
            if (lordRoll == "failed" && !lordRecoveredEarly)
            {
                lord.Stats.SaveWill.BaseValue = 100;
                int seqRecovery = Seq;
                double recoveryStart = Now;
                foreach (object step in Settle(0.0, 40f, () => FleeingOn(lord) == null)) yield return step;
                JArray recoverySaves = Saves(lord, seqRecovery);
                result["recovery"] = new JObject
                {
                    ["gameSeconds"] = Math.Round(Now - recoveryStart, 2), ["saves"] = recoverySaves, ["lord"] = Unit(lord, cleric),
                    ["skeletonStillFleeing"] = FleeingOn(skeleton) != null
                };
                bool recovered;
                problems.AddRange(TurnUndeadObserverRules.JudgeRepeats("the zombie lord (raised Will)", true, Records(recoverySaves), FleeingOn(lord) != null, out recovered));
                if (!recovered) problems.Add(TurnUndeadObserverRules.CoveragePrefix + "no successful repeat save within the recovery window");
            }
            else if (lordRecoveredEarly)
                result["recovery"] = new JObject { ["observedDuringRounds"] = true, ["lord"] = Unit(lord, cleric), ["skeletonStillFleeing"] = FleeingOn(skeleton) != null };
            if (lordRoll == "failed" && lord.Descriptor.State.HasCondition(UnitCondition.Frightened) && FleeingOn(lord) == null)
                problems.Add("the zombie lord kept Frightened after recovery");
            if (skeletonRoll != "failed") yield break;
            if (FleeingOn(skeleton) == null) problems.Add("the mindless skeleton's effect ended early");

            // ---- unrefreshed one-minute expiry of the mindless effect
            Buff skeletonBuff = FleeingOn(skeleton);
            double expiresIn = skeletonBuff == null ? 0 : skeletonBuff.TimeLeft.TotalSeconds;
            foreach (object step in Settle(0.0, 120f, () => FleeingOn(skeleton) == null)) yield return step;
            result["expiry"] = new JObject
            {
                ["predictedSecondsLeft"] = Math.Round(expiresIn, 2), ["endedAfterCastSeconds"] = Math.Round(Now - castAt, 2),
                ["skeleton"] = Unit(skeleton, cleric), ["skeletonRepeatSavesWholeEffect"] = Saves(skeleton, seqRounds).Count
            };
            double total = Now - castAt;
            if (FleeingOn(skeleton) != null) problems.Add("the mindless skeleton's effect did not expire");
            else if (total < 57 || total > 70) problems.Add("the mindless effect lasted " + Math.Round(total, 1) + " s instead of about one minute");
            if (skeleton.Descriptor.State.HasCondition(UnitCondition.Frightened)) problems.Add("the skeleton kept Frightened after expiry");
            if (trace.Events.Any(e => (string)e["what"] == "damage" && (string)e["initiator"] == cleric.UniqueId)) problems.Add("the cleric dealt damage");
            JObject[] damaged = trace.Events.Where(e => (string)e["what"] == "damage" && (int?)e["damage"] > 0 &&
                units.Any(u => u.UniqueId == (string)e["target"])).ToArray();
            if (damaged.Length != 0)
                problems.Add("fixture: tracked units took damage during the observation, so durations are not attributable: " +
                    string.Join(", ", damaged.Select(e => e.ToString(Newtonsoft.Json.Formatting.None)).ToArray()));
        }

        private static List<TurnSaveRecord> Records(JArray saves) =>
            saves.Select(e => new TurnSaveRecord((string)e["type"], (int)e["dc"], (bool)e["passed"], (int?)e["natural"])).ToList();

        /// <summary>Judges one unit's initial Turn result from its rolled save; returns the outcome.</summary>
        private string Judge(string label, UnitEntityData unit, bool included, int fromSeq, int dc)
        {
            string outcome;
            problems.AddRange(TurnUndeadObserverRules.JudgeInitial(label, included, Records(Saves(unit, fromSeq)), FleeingOn(unit) != null, dc, out outcome));
            return outcome;
        }

        private void Gap(string label, string required, string observed)
        {
            string gap = TurnUndeadObserverRules.CoverageGap(label, required, observed);
            if (gap != null) problems.Add(gap);
        }

        private void ExpectState(string label, UnitEntityData unit, bool mindless, int dc, string source, string rule)
        {
            Buff buff = FleeingOn(unit);
            if (buff == null) { problems.Add(label + " has no Turn Undead flight effect after failing"); return; }
            JObject state = State(buff);
            if (!(bool)state["component"] || !(bool)state["initialized"] || (bool)state["mindless"] != mindless || (int)state["dc"] != dc ||
                (string)state["sourceAbility"] != source || (string)state["rule"] != rule)
                problems.Add(label + " flight state is " + state.ToString(Newtonsoft.Json.Formatting.None));
            if (!unit.Descriptor.State.HasCondition(UnitCondition.Frightened)) problems.Add(label + " is not Frightened");
        }

        // ---------------------------------------------------------------- rule trace (read-only)

        private sealed class Trace : IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleHealDamage>
        {
            internal readonly HashSet<UnitEntityData> Tracked = new HashSet<UnitEntityData>();
            internal readonly List<JObject> Events = new List<JObject>();
            private readonly bool captureAllSaves;
            internal bool Overflow { get; private set; }

            internal Trace(bool captureAllSaves = false) { this.captureAllSaves = captureAllSaves; }

            private void Add(string what, JObject data)
            {
                data["seq"] = Events.Count + 1;
                data["what"] = what;
                data["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2);
                if (Events.Count < 5000) Events.Add(data);
                else Overflow = true;
            }

            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                if (evt?.Initiator == null || (!captureAllSaves && !Tracked.Contains(evt.Initiator))) return;
                string ability, reason;
                MechanicsContextReason(evt, out ability, out reason);
                Add("save", new JObject
                {
                    ["unit"] = evt.Initiator.UniqueId, ["type"] = evt.Type.ToString(), ["dc"] = evt.DifficultyClass,
                    ["natural"] = evt.D20 == null ? (int?)null : evt.D20.Value, ["total"] = evt.RollResult, ["passed"] = evt.IsPassed,
                    ["sourceAbility"] = ability, ["reason"] = reason
                });
            }

            private static void MechanicsContextReason(RuleSavingThrow evt, out string ability, out string reason)
            {
                ability = evt.Reason.Context == null || evt.Reason.Context.SourceAbility == null ? null : evt.Reason.Context.SourceAbility.AssetGuid;
                reason = evt.Reason.Fact != null ? "fact:" + evt.Reason.Fact.Blueprint.AssetGuid : evt.Reason.Context != null ? "context" : "other";
            }

            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt == null || !Tracked.Contains(evt.Target)) return;
                Add("damage", new JObject { ["initiator"] = evt.Initiator?.UniqueId, ["target"] = evt.Target.UniqueId, ["damage"] = evt.Damage });
            }

            public void OnEventAboutToTrigger(RuleHealDamage evt) { }
            public void OnEventDidTrigger(RuleHealDamage evt)
            {
                if (evt == null || !Tracked.Contains(evt.Target)) return;
                Add("heal", new JObject { ["initiator"] = evt.Initiator?.UniqueId, ["target"] = evt.Target.UniqueId, ["value"] = evt.Value });
            }
        }
    }
}
