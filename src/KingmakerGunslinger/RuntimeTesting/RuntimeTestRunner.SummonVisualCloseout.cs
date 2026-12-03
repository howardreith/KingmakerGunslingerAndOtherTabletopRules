using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using KingmakerGunslinger.Spells.Teleportation;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership CaptureKytonComparisonMode(string phase, bool resetOnly = false)
        {
            if (!ExpandedSummoningNativeProfilePolicy.IsKytonComparison(phase)) return null;
            bool interior = phase == ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase;
            string area = interior ? "0a89ba823d7eab045949d98cf22dcd2c" : "ead426a6c23d39548a670ee515d77df4";
            var expected = interior ? GameModeType.Dialog : GameModeType.Default;
            var game = Game.Instance;
            var player = game.Player;
            var loadedArea = game.State.LoadedAreaState;
            var anchor = player.Party.FirstOrDefault(unit => unit != null && unit.HoldingState != null);
            var scene = anchor?.HoldingState;
            var modesField = typeof(Game).GetField("m_GameModes", Cleanup2Fields);
            var modes = modesField?.GetValue(game) as Stack<GameMode>;
            var before = modes?.ToArray();
            var dialog = game.DialogController;
            var admittedDialog = dialog?.Dialog;
            var targeting = game.SelectedAbilityHandler;
            bool NarrativeReferencesCurrent() => ReferenceEquals(game.DialogController, dialog) &&
                ReferenceEquals(game.DialogController?.Dialog, admittedDialog);
            bool InputCurrent() => ExpandedSummoningNativeProfilePolicy.KytonInputAdmitted(
                ReferenceEquals(game.SelectedAbilityHandler, targeting), game.SelectedAbilityHandler?.Ability != null,
                TeleportationConfirmationSurface.UnrelatedModalShown());
            bool NarrativeCurrent(bool overlayAbsent) => NarrativeReferencesCurrent() &&
                ExpandedSummoningNativeProfilePolicy.KytonNarrativeAdmitted(
                    phase, game.DialogController != null, game.DialogController?.Dialog?.AssetGuid, overlayAbsent);
            if (!resetOnly)
                _kytonPulseInputCurrent = () => InputCurrent() && NarrativeCurrent(interior || Cleanup2NoNarrativeOverlay());
            bool recordedIntake = false, recordedLoss = false;
            var ownership = new ExpandedSummoningNativeProfilePolicy.KytonComparisonOwnership(phase, boundary =>
            {
                bool sameWorld = ReferenceEquals(Game.Instance, game) && ReferenceEquals(game.Player, player) &&
                    loadedArea != null && ReferenceEquals(game.State.LoadedAreaState, loadedArea) && game.CurrentlyLoadedArea?.AssetGuid == area;
                bool sameAnchor = resetOnly ? KytonProfileWorldExact() :
                    anchor != null && !anchor.Destroyed && scene != null && ReferenceEquals(anchor.HoldingState, scene) &&
                    player.Party.Any(unit => ReferenceEquals(unit, anchor)) &&
                    (_sprint25Fixture == null || ReferenceEquals(_sprint25Fixture.Scene, scene));
                bool sameMode = before != null && before.Length > 0 && game.CurrentMode == expected && (interior || !game.IsPaused) &&
                    ReferenceEquals(modesField.GetValue(game), modes) && modes.Count == before.Length &&
                    modes.Zip(before, (actual, prior) => ReferenceEquals(actual, prior)).All(same => same);
                var liveDialog = game.DialogController;
                bool sameNarrative = NarrativeReferencesCurrent();
                bool checkOverlay = !interior;
                bool overlayAbsent = !checkOverlay || (sameWorld && sameMode && sameNarrative && Cleanup2NoNarrativeOverlay());
                bool narrativeAdmitted = ExpandedSummoningNativeProfilePolicy.KytonNarrativeAdmitted(
                    phase, liveDialog != null, liveDialog?.Dialog?.AssetGuid, overlayAbsent);
                bool inputAdmitted = sameWorld && InputCurrent();
                bool owned = sameWorld && sameAnchor && sameMode && sameNarrative && narrativeAdmitted && inputAdmitted;
                if ((!recordedIntake && owned) || (!recordedLoss && !owned))
                {
                    var row = new JObject { ["phase"] = phase, ["boundary"] = boundary, ["frame"] = Time.frameCount, ["actualMode"] = game.CurrentMode.ToString(),
                        ["expectedMode"] = expected.ToString(), ["owned"] = owned, ["sameWorld"] = sameWorld,
                        ["sameAnchorAndScene"] = sameAnchor, ["sameModeStack"] = sameMode, ["sameNarrativeReferences"] = sameNarrative,
                        ["narrativeAdmitted"] = narrativeAdmitted, ["overlayAbsent"] = checkOverlay ? (bool?)overlayAbsent : null,
                        ["inputAdmitted"] = inputAdmitted,
                        ["admittedDialogControllerPresent"] = dialog != null, ["admittedDialog"] = admittedDialog?.AssetGuid,
                        ["liveDialog"] = liveDialog?.Dialog?.AssetGuid, ["fixtureCreated"] = _sprint25Fixture != null };
                    RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory,
                        owned ? "kyton-matched-mode-intake.json" : "kyton-matched-mode-loss.json"), row.ToString(Formatting.Indented));
                    if (owned) recordedIntake = true;
                    else recordedLoss = true;
                }
                return owned;
            });
            if (!resetOnly) ownership.Require("intake");
            return ownership;
        }

        private IEnumerable<int> ReviewTabletopS4KytonDaylightIdle(ExpandedSummoningCorrectionFixture fixture, string phase)
        {
            const string area = "ead426a6c23d39548a670ee515d77df4";
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Caster == null || Game.Instance.CurrentlyLoadedArea?.AssetGuid != area ||
                phase != ExpandedSummoningNativeProfilePolicy.TabletopS4KytonDaylightIdlePhase ||
                !_context.FeatureModules.Active.ExpandedSummoning)
                throw new InvalidOperationException("The selected fresh daylight Kyton fixture is required.");

            var frames = new JArray();
            var record = new JObject { ["phase"] = phase, ["area"] = area, ["frames"] = frames };
            var mode = Cleanup2EnterNativeDefault(fixture, phase);
            try
            {
                UnitEntityData owner = CastExpandedSummoningOwnTier(fixture, InfernalVisualPolicy34.Kyton);
                try
                {
                    Sprint28SetBrainActivePreservingActions(owner, false);
                    owner.Commands.InterruptAll(command => true);
                    owner.Commands.RemoveFinishedAndUpdateQueue();
                    string control = RuntimeTestRequestParser.KytonCleanupControl(_request, phase);
                    if (control != null && control != "iterator-presentation-placement-grid")
                    {
                        fixture.KytonIteratorAtCleanupControl = true;
                        yield return 0;
                        throw new InvalidOperationException("The production Kyton iterator was not disposed at its control boundary.");
                    }
                    // Native summon entry and the first appearance settle before fixture placement.
                    foreach (int frame in WaitPresentation32(mode, () => owner.View != null &&
                        EntityFadedIn(owner) && DissolveAmount(owner) <= MotionReviewIntactDissolve &&
                        owner.Descriptor.State.CanAct && owner.Commands.Empty, 20)) yield return frame;
                    Vector3 start = owner.Position;
                    // Use the already qualified trail origin shared by the earlier native walking lanes.
                    Vector3 priorLaneOrigin = new Vector3(18.747345f, -5.912348f, 21.915474f);
                    if (!Cleanup2CreatureNativeGroundRoot(owner, priorLaneOrigin, out Vector3 point, out JObject floor) ||
                        Vector3.Distance(priorLaneOrigin, point) > .075f)
                        throw new InvalidOperationException("The retained native trail origin has no matching standing support.");
                    if (control == "iterator-presentation-placement-grid")
                        ObserveKytonPlacement(fixture, () =>
                        {
                            PlaceExpandedSummoningUnit(owner, point, fixture);
                            return owner;
                        }, owner);
                    else PlaceExpandedSummoningUnit(owner, point, fixture);
                    const float nativeHeading = 65f;
                    RequireKytonPlacementActor(fixture, owner, "before daylight orientation");
                    owner.Orientation = nativeHeading;
                    RequireKytonPlacementActor(fixture, owner, "after daylight orientation");
                    record["placement"] = new JObject { ["nativeSpawn"] = SurveyVector(start),
                        ["surveyedTrailOrigin"] = SurveyVector(priorLaneOrigin), ["target"] = SurveyVector(point),
                        ["immediatePosition"] = SurveyVector(owner.Position), ["targetHeading"] = nativeHeading,
                        ["immediateHeading"] = owner.Orientation, ["support"] = floor };
                    foreach (int frame in ExpandedSummoningNativeProfilePolicy.AdvanceOwnedKytonDaylight(
                        () => _kytonComparisonMode.Current("daylight capture") && mode.Current,
                        CaptureTabletopS4KytonDaylight(owner, point, nativeHeading, frames))) yield return frame;
                }
                finally
                {
                    try
                    {
                        if (!fixture.KytonIteratorAtCleanupControl)
                            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory,
                                "kyton-s4-daylight-idle.json"), record.ToString(Formatting.Indented));
                    }
                    finally { DisposeKytonFixtureSummons(fixture, new[] { owner }); }
                }
            }
            finally
            {
                bool restorePause = false;
                try { restorePause = _kytonComparisonMode.Current("daylight cleanup"); }
                finally { mode.Release(restorePause); }
            }
        }

        private IEnumerable<int> CaptureTabletopS4KytonDaylight(UnitEntityData owner, Vector3 point,
            float nativeHeading, JArray frames)
        {
            foreach (int frame in SummonOverhaulSettlePartyCamera(owner)) yield return frame;
            var camera = TeleportationCastingCamera()?.Camera;
            if (camera == null) throw new InvalidOperationException("Native party camera missing.");
            float started = Time.realtimeSinceStartup;
            var body = owner.View.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(value =>
                value.name == TheropodVisualPolicy.BodyRendererName &&
                value.sharedMesh?.name == "KMG_kyton-chain-devil_Original");
            foreach (int seconds in new[] { 6, 7, 8 })
            {
                while (Time.realtimeSinceStartup - started < seconds)
                {
                    Game.Instance.IsPaused = false;
                    yield return 0;
                }
                bool visible = body.enabled && body.gameObject.activeInHierarchy && EntityFadedIn(owner) &&
                    DissolveAmount(owner) <= MotionReviewIntactDissolve;
                Vector3 actualFacing = Vector3.ProjectOnPlane(owner.View.transform.forward, Vector3.up).normalized;
                bool commandsEmpty = owner.Commands.Empty;
                float speed = owner.View.MovementAgent.Velocity.magnitude;
                float positionGap = Vector3.Distance(point, owner.Position);
                float headingGap = Mathf.Abs(Mathf.DeltaAngle(nativeHeading, owner.Orientation));
                bool idle = commandsEmpty && speed < .01f && positionGap <= .035f && headingGap <= 2f;
                string capture = visible ? WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                    "kyton-s4-daylight-idle-" + seconds + "s.png", TheropodVisualPolicy.BodyRendererName) : null;
                var row = new JObject { ["sampleSeconds"] = seconds, ["actualSeconds"] = Time.realtimeSinceStartup - started,
                    ["frame"] = Time.frameCount, ["mesh"] = body.sharedMesh.name, ["visible"] = visible, ["idle"] = idle,
                    ["position"] = SurveyVector(owner.Position), ["facing"] = SurveyVector(actualFacing),
                    ["nativeHeading"] = owner.Orientation, ["positionGap"] = positionGap, ["headingGap"] = headingGap,
                    ["commandsEmpty"] = commandsEmpty, ["movementSpeed"] = speed,
                    ["rootScale"] = SurveyVector(owner.View.transform.localScale), ["dissolve"] = DissolveAmount(owner),
                    ["cameraPosition"] = SurveyVector(camera.transform.position), ["cameraForward"] = SurveyVector(camera.transform.forward),
                    ["cameraFieldOfView"] = camera.fieldOfView, ["capture"] = capture };
                frames.Add(row);
                Sprint25Check("kyton-s4-daylight-idle-" + seconds + "s", visible && idle &&
                    capture.Contains("inFrame=true") && capture.Contains("screenLit=true") && capture.Contains("intact=true"),
                    row, "Fixed settled facing and pose under the lit ordinary native party camera.");
            }
        }

        private IEnumerable<int> ReviewTabletopS4KytonInterior(ExpandedSummoningCorrectionFixture fixture)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Caster == null || Game.Instance.CurrentlyLoadedArea?.AssetGuid != "0a89ba823d7eab045949d98cf22dcd2c" ||
                !_context.FeatureModules.Active.ExpandedSummoning)
                throw new InvalidOperationException("The selected fresh interior Kyton fixture is required.");

            UnitEntityData owner = CastExpandedSummoningOwnTier(fixture, InfernalVisualPolicy34.Kyton);
            var frames = new JArray();
            try
            {
                Sprint28SetBrainActivePreservingActions(owner, false);
                owner.Commands.InterruptAll(command => true);
                owner.Commands.RemoveFinishedAndUpdateQueue();
                Vector3 point = ObstacleAnalyzer.GetNearestNode(fixture.Caster.Position - Vector3.forward * 4.5f).clampedPosition;
                PlaceExpandedSummoningUnit(owner, point, fixture);
                if (KytonCleanupControl == "iterator-interior-input")
                    fixture.KytonIteratorAtCleanupControl = true;
                float started = Time.realtimeSinceStartup;
                SkinnedMeshRenderer body = null;
                foreach (int seconds in new[] { 4, 6, 8 })
                {
                    while (Time.realtimeSinceStartup - started < seconds)
                    {
                        Game.Instance.IsPaused = false;
                        yield return 0;
                    }
                    foreach (int frame in SummonOverhaulSettlePartyCamera(owner)) yield return frame;
                    body = owner.View?.GetComponentsInChildren<SkinnedMeshRenderer>(true).SingleOrDefault(value =>
                        value.name == TheropodVisualPolicy.BodyRendererName &&
                        value.sharedMesh?.name == "KMG_kyton-chain-devil_Original");
                    bool visible = body != null && body.enabled && body.gameObject.activeInHierarchy && EntityFadedIn(owner);
                    string capture = visible ? WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                        "kyton-s4-interior-" + seconds + "s.png", TheropodVisualPolicy.BodyRendererName) : null;
                    var row = new JObject { ["sampleSeconds"] = seconds, ["actualSeconds"] = Time.realtimeSinceStartup - started,
                        ["frame"] = Time.frameCount, ["owner"] = owner.UniqueId,
                        ["position"] = SurveyVector(owner.Position),
                        ["rootScale"] = owner.View == null ? null : SurveyVector(owner.View.transform.localScale),
                        ["mesh"] = body?.sharedMesh?.name, ["visible"] = visible,
                        ["dissolve"] = DissolveAmount(owner), ["capture"] = capture };
                    frames.Add(row);
                    Sprint25Check("kyton-s4-interior-" + seconds + "s", visible && capture.Contains("inFrame=true") &&
                        capture.Contains("rendererEnabled=true"), row,
                        "Settled party-camera sample of the exact registered original Kyton renderer and current native lighting.");
                }
            }
            finally
            {
                var receipt = new JObject { ["phase"] = ExpandedSummoningNativeProfilePolicy.TabletopS4KytonInteriorPhase,
                    ["area"] = Game.Instance.CurrentlyLoadedArea?.AssetGuid, ["frames"] = frames };
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory,
                    "kyton-s4-interior.json"), receipt.ToString(Formatting.Indented));
                DisposeKytonFixtureSummons(fixture, new[] { owner });
            }
        }

        // Visual closeout: one save-free observation of a mixed summoned group
        // beside the ordinary humanoid reference in the static interior
        // fixture: per-creature dim-interior close-ups, read-only camera-ray
        // picks (can each body be hovered in the crowd) and a confined group
        // move by ordinary native UnitMoveTo commands to one shared point.
        // Summons are natively AI-driven: the summoning spells' spawn action
        // sets IsDirectlyControllable=false, so the player never selects them.
        // That is recorded per unit, not patched. No material, scale,
        // camera-effect or setting override; usability is observed, not forced.
        private static readonly string[] SummonVisualCloseoutKeys =
        {
            "nalfeshnee", "glabrezu", "vrock", "hezrou", "bone-devil", "kyton-chain-devil",
            "lillend-azata", ShadowOutsiderVisualPolicy.Stalker, ShadowOutsiderVisualPolicy.Demon, "satyr"
        };

        private IEnumerable<int> ReviewSummonVisualCloseout(ExpandedSummoningCorrectionFixture fixture, string phase)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39VisualCloseoutPhase)
                throw new InvalidOperationException("Exact fresh closeout fixture with the summoning module enabled required.");
            const string prefix = "closeout-";
            var owned = new List<UnitEntityData>();
            var keyOf = new Dictionary<UnitEntityData, string>();
            var rows = new JArray();
            var record = new JObject { ["phase"] = phase, ["capital"] = Game.Instance.CurrentlyLoadedArea?.IsCapital, ["bodies"] = rows };
            Vector3 centre = fixture.Caster.Position;
            try
            {
                for (int index = 0; index < SummonVisualCloseoutKeys.Length; index++)
                {
                    string key = SummonVisualCloseoutKeys[index];
                    var owner = CastExpandedSummoningOwnTier(fixture, key);
                    owned.Add(owner); keyOf[owner] = key;
                    Sprint28SetBrainActivePreservingActions(owner, false);
                    owner.Commands.InterruptAll(command => true); owner.Commands.RemoveFinishedAndUpdateQueue();
                    float angle = index * (360f / SummonVisualCloseoutKeys.Length);
                    Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 4.5f;
                    PlaceExpandedSummoningUnit(owner, ObstacleAnalyzer.GetNearestNode(centre + offset).clampedPosition, fixture);
                }
                bool oldWaiting = _sprint25WaitingForUnityAppearance;
                DateTime deadline = DateTime.UtcNow.AddSeconds(20);
                Func<UnitEntityData, bool> ready = owner => owner.View != null && EntityFadedIn(owner) &&
                    owner.Descriptor.State.CanAct && ShadowBodyVisible33(owner, keyOf[owner]);
                try
                {
                    while (DateTime.UtcNow < deadline && !owned.All(ready))
                    {
                        _sprint25WaitingForUnityAppearance = true;
                        Game.Instance.IsPaused = false; yield return 0;
                    }
                }
                finally { _sprint25WaitingForUnityAppearance = oldWaiting; }
                bool appeared = owned.All(ready);
                Sprint25Check(prefix + "group-appeared", appeared, new JObject {
                    ["notReady"] = new JArray(owned.Where(value => !ready(value)).Select(value => keyOf[value])) },
                    "All ten native summons appear with their settled original presentation.");
                if (!appeared) throw new InvalidOperationException("Mixed group did not settle.");
                foreach (int frame in SummonOverhaulSettlePartyCamera(fixture.Caster)) yield return frame;
                var group = new List<UnitEntityData>(owned) { fixture.Caster };
                Func<UnitEntityData, string> name = unit => keyOf.ContainsKey(unit) ? keyOf[unit] : "reference";
                foreach (var owner in owned)
                {
                    rows.Add(new JObject { ["key"] = keyOf[owner], ["unit"] = owner.UniqueId,
                        ["position"] = SurveyVector(owner.Position), ["distanceToReference"] = owner.DistanceTo(fixture.Caster),
                        ["invisible"] = owner.Descriptor.State.HasCondition(UnitCondition.Invisible),
                        ["directlyControllable"] = owner.IsDirectlyControllable,
                        ["selection"] = Sprint22SelectionSurface(owner), ["pick"] = SummonVisualCloseoutPick(owner, group),
                        ["rootScale"] = SurveyVector(owner.View.transform.localScale) });
                }
                record["referenceBlueprint"] = fixture.Caster.Blueprint.name;
                record["referenceDirectlyControllable"] = fixture.Caster.IsDirectlyControllable;
                record["groupImage"] = WriteExpandedSummoningPartyCameraCapture(fixture.Caster,
                    _request.EvidenceDirectory, prefix + "mixed-group.png");
                foreach (var owner in owned)
                {
                    foreach (int frame in SummonOverhaulSettlePartyCamera(owner)) yield return frame;
                    ((JObject)rows.First(row => (string)row["unit"] == owner.UniqueId))["interiorImage"] =
                        WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                            prefix + keyOf[owner] + "-interior.png");
                }

                Vector3 target = Vector3.zero, direction = Vector3.zero; bool found = false;
                for (int step = 0; step < 8 && !found; step++)
                {
                    direction = Quaternion.Euler(0f, step * 45f, 0f) * Vector3.forward;
                    Vector3 candidate = centre + direction * 9f;
                    Vector3 node = ObstacleAnalyzer.GetNearestNode(candidate).clampedPosition;
                    Vector2 horizontal = new Vector2(node.x - candidate.x, node.z - candidate.z);
                    if (horizontal.magnitude < 1f && Math.Abs(node.y - centre.y) < 1.5f) { target = node; found = true; }
                }
                Sprint25Check(prefix + "move-target", found, new JObject { ["centre"] = SurveyVector(centre),
                    ["target"] = found ? SurveyVector(target) : null },
                    "A walkable point nine metres from the group exists on the native nav graph.");
                if (!found) throw new InvalidOperationException("No group-move target.");
                var start = group.ToDictionary(value => value, value => value.Position);
                var peak = group.ToDictionary(value => value, value => 0f);
                // One shared point for every body: the crowding worst case.
                const string route = "UnitMoveTo(shared interior point, 0.3) per unit (summons are natively AI-driven, not player-selectable)";
                foreach (var unit in group)
                {
                    var move = new UnitMoveTo(target, .3f); move.Init(unit);
                    if (move.CanStart) unit.Commands.Run(move);
                }
                var commands = group.ToDictionary(value => value, value => value.Commands.Move as UnitMoveTo);
                bool movingCaptured = false; int quiet = 0;
                DateTime moveStart = DateTime.UtcNow;
                deadline = moveStart.AddSeconds(25);
                while (DateTime.UtcNow < deadline && quiet < 15)
                {
                    Game.Instance.IsPaused = false; yield return 0;
                    foreach (var unit in group)
                        peak[unit] = Math.Max(peak[unit], unit.View.MovementAgent.Velocity.magnitude);
                    if (!movingCaptured && (DateTime.UtcNow - moveStart).TotalSeconds > 2.5)
                    {
                        record["groupMovingImage"] = WriteExpandedSummoningPartyCameraCapture(fixture.Caster,
                            _request.EvidenceDirectory, prefix + "group-moving.png");
                        movingCaptured = true;
                    }
                    bool still = group.All(unit => unit.Commands.Move == null &&
                        unit.View.MovementAgent.Velocity.sqrMagnitude < .0001f);
                    quiet = still ? quiet + 1 : 0;
                }
                foreach (int frame in SummonOverhaulSettlePartyCamera(fixture.Caster)) yield return frame;
                record["groupArrivedImage"] = WriteExpandedSummoningPartyCameraCapture(fixture.Caster,
                    _request.EvidenceDirectory, prefix + "group-arrived.png");
                var moves = new JArray();
                foreach (var unit in group)
                {
                    var command = commands[unit];
                    Vector3? goal = command == null ? (Vector3?)null : command.Target;
                    moves.Add(new JObject { ["key"] = name(unit),
                        ["issued"] = command != null, ["result"] = command?.Result.ToString(),
                        ["start"] = SurveyVector(start[unit]), ["end"] = SurveyVector(unit.Position),
                        ["commandTarget"] = goal.HasValue ? SurveyVector(goal.Value) : null,
                        ["distanceToCommandTarget"] = goal.HasValue ? Vector3.Distance(unit.Position, goal.Value) : (float?)null,
                        ["distanceToClickTarget"] = Vector3.Distance(unit.Position, target),
                        ["travel"] = Vector3.Distance(start[unit], unit.Position), ["peakVelocity"] = peak[unit] });
                }
                record["groupMove"] = new JObject { ["route"] = route,
                    ["target"] = SurveyVector(target), ["seconds"] = (DateTime.UtcNow - moveStart).TotalSeconds,
                    ["settled"] = quiet >= 15, ["units"] = moves };
                // Usable: every unit received the move, travelled and the
                // whole group came to rest (no endless pushing) in 25 s.
                bool usable = quiet >= 15 && moves.All(row => (bool)row["issued"] && (float)row["travel"] > 1f);
                Sprint25Check(prefix + "group-move", usable, (JObject)record["groupMove"].DeepClone(),
                    "Every unit receives the group move, travels and the whole group comes to rest within 25 seconds.");
            }
            finally
            {
                foreach (var owner in owned.Where(value => !value.Destroyed))
                {
                    owner.Commands.InterruptAll(command => true); owner.Commands.RemoveFinishedAndUpdateQueue();
                    if (owner.IsInCombat) owner.LeaveCombat();
                }
                fixture.Caster.Commands.InterruptAll(command => true); fixture.Caster.Commands.RemoveFinishedAndUpdateQueue();
                PlaceExpandedSummoningUnit(fixture.Caster, centre, fixture);
                DisposeExpandedSummoningUnits(fixture.Created, owned.Where(value => !value.Destroyed).ToArray());
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"),
                    record.ToString(Formatting.Indented));
            }
        }

        // Read-only native physics: the first unit collider hit by a camera ray
        // through this unit's soft collider centre. Records whether a neighbour
        // covers it from the party camera; not a synthetic click.
        private static JObject SummonVisualCloseoutPick(UnitEntityData owner, List<UnitEntityData> group)
        {
            var rig = TeleportationCastingCamera();
            var camera = rig == null ? Camera.main : rig.Camera;
            var collider = ReadExpandedSummoningOptionalMember(owner.View, "m_SoftCollider") as Collider;
            if (camera == null || collider == null) return new JObject { ["available"] = false };
            var ray = new Ray(camera.transform.position, collider.bounds.center - camera.transform.position);
            var first = Physics.RaycastAll(ray, 500f).OrderBy(hit => hit.distance)
                .Select(hit => hit.collider.GetComponentInParent<UnitEntityView>())
                .FirstOrDefault(view => view != null && group.Any(unit => ReferenceEquals(unit.View, view)));
            return new JObject { ["available"] = true, ["pickedSelf"] = first != null && ReferenceEquals(first, owner.View),
                ["firstHitUnit"] = first?.EntityData?.UniqueId };
        }
    }
}
