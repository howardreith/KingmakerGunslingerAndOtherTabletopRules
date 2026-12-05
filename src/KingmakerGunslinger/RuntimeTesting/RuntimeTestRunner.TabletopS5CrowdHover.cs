using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Tabletop follow-up Sprint 5, VIS-10: crowd hover and targeting. A Huge
    // Nalfeshnee or Glabrezu (published spell, caster level 20, native view
    // scale) stands beside one Medium hostile at four fixed placements relative
    // to the native gameplay camera. For a fixed grid of screen points over both
    // units this phase records, at the same instant:
    //  - which body is actually visible under the point: rays against baked
    //    copies of both rendered meshes on an isolated physics layer;
    //  - which object the game's own cursor resolution chooses
    //    (PointerController.SelectClickObject, the routine its Tick uses for
    //    hover), with no ability selected and with Magic Missile selected; and
    //  - whether that choice is a legal Magic Missile target.
    // A targeting defect is a point where the hostile is the visible body but
    // the cursor resolves to the demon. Nothing here changes hover behaviour.
    internal sealed partial class RuntimeTestRunner
    {
        private const string S5MagicMissileGuid = "4ac47ddb9fa1eaf43a1b6809980cfbd2";
        private const int S5ProbeLayer = 31;
        private const int S5Grid = 7;
        // The layer mask PointerController.SelectClickObject ray-casts (Kingmaker 2.1.7b).
        private const int S5CursorMask = 0x205501;
        private static readonly string[] S5CrowdLarge = { "nalfeshnee", "glabrezu" };
        // Placement of the demon relative to the hostile: camera-right/left
        // and toward/away from the camera, in metres.
        private static readonly KeyValuePair<string, Vector2>[] S5CrowdPlacements =
        {
            new KeyValuePair<string, Vector2>("beside", new Vector2(2.6f, 0f)),
            new KeyValuePair<string, Vector2>("front-near", new Vector2(.9f, -1.8f)),
            new KeyValuePair<string, Vector2>("front", new Vector2(0f, -2.4f)),
            new KeyValuePair<string, Vector2>("behind", new Vector2(.4f, 2.2f)),
        };

        private IEnumerable<int> ReviewTabletopS5CrowdHover(ExpandedSummoningCorrectionFixture fixture, string phase, Cleanup2NativeDefaultScope mode)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveCrowdHoverPhase ||
                fixture.Hostile == null || mode == null || !mode.Current || !Cleanup2NoNarrativeOverlay())
                throw new InvalidOperationException("Exact fresh outdoor crowd-hover fixture with the summoning module enabled required.");
            var record = new JObject { ["phase"] = phase, ["runId"] = _request.RunId, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["limits"] = "Summons cast through the published spell (caster level 20), brains inactive, native view scale. Native party camera after ScrollToImmediately and twelve frames, held for every placement. Cursor resolution is PointerController.SelectClickObject at fixed screen points (the routine Tick uses for hover), not a physical mouse. Visibility is ray-cast against baked copies of the rendered meshes; it ignores transparency and particle effects. Summons are never player-selectable (IsDirectlyControllable=false); 'selectable' here means the cursor resolves to the unit." };
            var owned = new List<UnitEntityData>();
            UnitEntityData hostile = fixture.Hostile, caster = fixture.Caster;
            Vector3 hostileHome = hostile.Position, casterHome = caster.Position;
            BlueprintAbility missile = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(S5MagicMissileGuid);
            Ability grantedMissile = null;
            var handler = Game.Instance.SelectedAbilityHandler;
            var pointer = Game.Instance.DefaultPointerController;
            PointerMode intakePointerMode = pointer == null ? PointerMode.Default : pointer.Mode;
            Func<Vector3, Vector3> ground = value => ObstacleAnalyzer.GetNearestNode(value).clampedPosition;
            var ledger = new S5SummonLedger(fixture.Caster);
            // Every selection object this phase installs; only these are ever released.
            var installed = new List<AbilityData>();
            // Native Default, no narrative overlay, no desktop modal, and no ability
            // selected except one of the selection objects this phase installed.
            Func<bool> admitted = S5Admission(() => mode.Current && Cleanup2NoNarrativeOverlay(), selected => installed.Any(own => ReferenceEquals(own, selected)));
            // The borrowed party camera, as found: restored (target, position,
            // rotation) and read back at the end.
            CameraRig intakeRig = TeleportationCastingCamera();
            bool rigCaptured = intakeRig != null;
            Vector3 rigPosition = rigCaptured ? intakeRig.transform.position : Vector3.zero;
            Quaternion rigRotation = rigCaptured ? intakeRig.transform.rotation : Quaternion.identity;
            Vector3 rigTarget = rigCaptured ? intakeRig.GetPosition() : Vector3.zero;
            // ScrollToImmediately clears the rig's local map area; keep it to restore.
            var mapAreaField = typeof(CameraRig).GetField("m_LocalMapArea", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            object rigMapArea = rigCaptured && mapAreaField != null ? mapAreaField.GetValue(intakeRig) : null;
            record["cameraMapAreaField"] = mapAreaField == null ? "absent" : rigMapArea == null ? "null-at-intake" : "captured";
            // The survey pins the rig's camera in world space; its local pose is restored too.
            Camera intakeCamera = rigCaptured ? intakeRig.Camera : null;
            Vector3 cameraLocalPosition = intakeCamera == null ? Vector3.zero : intakeCamera.transform.localPosition;
            Quaternion cameraLocalRotation = intakeCamera == null ? Quaternion.identity : intakeCamera.transform.localRotation;
            bool foreignSelection = handler != null && handler.Ability != null;
            try
            {
                if (missile == null || pointer == null || handler == null || !rigCaptured)
                    throw new InvalidOperationException("Magic Missile, the default pointer controller, the selected-ability handler or the party camera is unavailable.");
                // A selection this phase did not make is never discarded.
                if (foreignSelection) throw new InvalidOperationException("An ability is already selected; the phase does not discard a selection it does not own.");
                Ability existing = caster.Descriptor.Abilities.GetAbility(missile);
                if (existing == null) grantedMissile = caster.Descriptor.AddFact(missile) as Ability;
                Ability used = existing ?? grantedMissile;
                record["missile"] = new JObject { ["blueprint"] = missile.name, ["granted"] = grantedMissile != null };
                // The encounter: the hostile 6 m ahead of the caster; the camera
                // settles on the hostile once and is held.
                Vector3 spot = ground(casterHome + Vector3.forward * 6f);
                PlaceExpandedSummoningUnit(hostile, spot);
                foreach (int step in R6Wait(10)) yield return step;
                foreach (int step in SummonOverhaulSettlePartyCamera(hostile)) yield return step;
                CameraRig rig = TeleportationCastingCamera();
                Camera camera = rig == null ? null : rig.Camera;
                if (camera == null) throw new InvalidOperationException("Native party camera missing.");
                Vector3 camPosition = camera.transform.position; Quaternion camRotation = camera.transform.rotation;
                record["camera"] = new JObject { ["position"] = SurveyVector(camPosition), ["euler"] = SurveyVector(camRotation.eulerAngles),
                    ["fov"] = camera.fieldOfView, ["pixelWidth"] = camera.pixelWidth, ["pixelHeight"] = camera.pixelHeight };
                Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
                Vector3 away = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                record["alone"] = S5HoverSurvey(hostile, null, camera, used, handler, pointer, "alone", installed);
                // Refusal control: a different selection of Magic Missile from the same
                // caster, which this phase did not install, must survive both the
                // phase's release and a survey start; the control then removes it.
                var otherSelection = new AbilityData(used);
                var control = new JObject(); record["selectionControl"] = control;
                handler.SetAbility(otherSelection);
                bool releasedForeign = S5ReleaseInstalledSelection(handler, pointer, installed);
                bool survivedRelease = ReferenceEquals(handler.Ability, otherSelection);
                bool surveyRefused = false;
                try { S5HoverSurvey(hostile, null, camera, used, handler, pointer, "selection-control", installed); }
                catch (InvalidOperationException) { surveyRefused = true; }
                bool survivedSurvey = ReferenceEquals(handler.Ability, otherSelection);
                if (ReferenceEquals(handler.Ability, otherSelection)) { handler.DropAbility(); pointer.SetPointerMode(PointerMode.Default); }
                bool controlCleared = handler.Ability == null;
                control["releasedByPhase"] = releasedForeign; control["survivedRelease"] = survivedRelease; control["surveyRefused"] = surveyRefused;
                control["survivedSurvey"] = survivedSurvey; control["controlCleared"] = controlCleared;
                Sprint25Check("s5-crowd-hover-foreign-selection-survives", !releasedForeign && survivedRelease && surveyRefused && survivedSurvey && controlCleared,
                    (JObject)control.DeepClone(),
                    "A different Magic Missile selection from the same caster, not installed by the phase, is not released by the phase's release routine, makes a survey start refuse without touching it, and is still the selection afterwards; the control then removes its own selection.");
                foreach (string key in S5CrowdLarge)
                {
                    var row = new JObject(); record[key] = row;
                    var cast = new JObject(); row["cast"] = cast;
                    var spawned = new List<UnitEntityData>();
                    foreach (int step in S5NaturalSummon(fixture, key, cast, spawned, admitted)) yield return step;
                    UnitEntityData large = spawned[0]; owned.Add(large);
                    Sprint28SetBrainActivePreservingActions(large, false);
                    cast["appearanceSeen"] = S7Buff(large, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null;
                    TimeSpan appearedAt = Game.Instance.Player.GameTime;
                    DateTime appear = DateTime.UtcNow.AddSeconds(30);
                    while (DateTime.UtcNow < appear && S7Buff(large, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
                    cast["appearanceEndedNaturally"] = (bool)cast["appearanceSeen"] && S7Buff(large, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null &&
                        (Game.Instance.Player.GameTime - appearedAt).TotalSeconds >= 1.0;
                    foreach (int step in R6Seconds(1f)) yield return step;
                    DateTime settle = DateTime.UtcNow.AddSeconds(15);
                    while (DateTime.UtcNow < settle && S7MaxDissolve(large) > .02f) yield return 0;
                    // Fully drawn before any survey: a still-dissolved demon is not "seen".
                    cast["dissolveSettled"] = S7MaxDissolve(large) <= .02f;
                    row["unit"] = large.Blueprint.name; row["size"] = large.Descriptor.State.Size.ToString();
                    row["viewScale"] = SurveyVector(large.View.transform.localScale);
                    row["selection"] = Sprint22SelectionSurface(large); row["hostileSelection"] = Sprint22SelectionSurface(hostile);
                    foreach (var placement in S5CrowdPlacements)
                    {
                        S5Admit(admitted, "placing " + key + " " + placement.Key);
                        large.Commands.InterruptAll(command => true); large.Commands.RemoveFinishedAndUpdateQueue();
                        PlaceExpandedSummoningUnit(large, ground(spot + right * placement.Value.x + away * placement.Value.y));
                        large.Orientation = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg; // face the camera
                        PlaceExpandedSummoningUnit(hostile, spot);
                        foreach (int step in R6Wait(20)) yield return step;
                        // After the wait, the full context again before the survey writes anything.
                        S5Admit(admitted, "surveying " + key + " " + placement.Key);
                        camera.transform.position = camPosition; camera.transform.rotation = camRotation;
                        JObject survey = S5HoverSurvey(hostile, large, camera, used, handler, pointer, key + "-" + placement.Key, installed);
                        survey["largePosition"] = SurveyVector(large.Position); survey["hostilePosition"] = SurveyVector(hostile.Position);
                        survey["image"] = WriteExpandedSummoningPartyCameraCapture(hostile, _request.EvidenceDirectory, "s5-crowd-" + key + "-" + placement.Key + ".png");
                        row[placement.Key] = survey;
                    }
                    large.Commands.InterruptAll(command => true); large.Commands.RemoveFinishedAndUpdateQueue();
                    // Retirement goes only through the ledger (the demon by its summoner record).
                    ledger.Settle(fixture, owned, "after-" + key);
                    foreach (int step in R6Wait(6)) yield return step;
                }
                record["verdict"] = S5CrowdVerdict(record);
            }
            finally
            {
                var errors = new JArray();
                // Nothing of another world is touched (another area, or the same map reloaded).
                bool sameWorld = ledger.SameWorld;
                if (!sameWorld) errors.Add("world:changed");
                Action<string, Action> restore = (name, action) => { if (!sameWorld) return; try { action(); } catch (Exception error) { errors.Add(name + ":" + error.Message); } };
                // Only a selection object this phase itself installed is released.
                restore("ability", () => { if (!foreignSelection && handler != null) S5ReleaseInstalledSelection(handler, pointer, installed); });
                restore("pointer", () => { if (!foreignSelection && pointer != null && pointer.Mode != intakePointerMode && (handler == null || handler.Ability == null))
                    pointer.SetPointerMode(intakePointerMode); });
                restore("camera", () => {
                    if (!rigCaptured) return;
                    intakeRig.ScrollToImmediately(rigTarget); intakeRig.transform.position = rigPosition; intakeRig.transform.rotation = rigRotation;
                    typeof(CameraRig).GetField("m_TargetPosition", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(intakeRig, rigTarget);
                    if (mapAreaField == null) throw new InvalidOperationException("The camera rig's local map area field was not found; its restoration cannot be verified.");
                    mapAreaField.SetValue(intakeRig, rigMapArea);
                    if (intakeCamera != null) { intakeCamera.transform.localPosition = cameraLocalPosition; intakeCamera.transform.localRotation = cameraLocalRotation; }
                    if (intakeRig.transform.position != rigPosition || intakeRig.transform.rotation != rigRotation || intakeRig.GetPosition() != rigTarget ||
                        !ReferenceEquals(mapAreaField.GetValue(intakeRig), rigMapArea) ||
                        (intakeCamera != null && (intakeCamera.transform.localPosition != cameraLocalPosition || intakeCamera.transform.localRotation != cameraLocalRotation)))
                        throw new InvalidOperationException("The party camera did not return to its intake target, position, rotation, local map area and camera local pose.");
                });
                restore("grant", () => { if (grantedMissile != null) caster.Descriptor.Abilities.RemoveFact(grantedMissile); });
                restore("combat", () => {
                    foreach (UnitEntityData unit in owned.Concat(new[] { hostile, caster }).Where(value => value != null && !value.Destroyed))
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat();
                    }
                });
                restore("positions", () => { PlaceExpandedSummoningUnit(hostile, hostileHome); PlaceExpandedSummoningUnit(caster, casterHome); });
                // Every mod summon created during the phase is settled by attribution:
                // own and attributable retired, foreign preserved, ambiguous recorded.
                restore("summon-ledger", () => ledger.Settle(fixture, owned, "final"));
                JObject summons = ledger.Summary(); record["summonLedger"] = summons;
                int ownedLeft = owned.Count(value => value != null && !value.Destroyed);
                bool probesGone = UnityEngine.Object.FindObjectsOfType<MeshCollider>().All(value => value.gameObject.layer != S5ProbeLayer) &&
                    UnityEngine.Object.FindObjectsOfType<Mesh>().All(value => value.name != S5ProbeMeshName);
                bool positioned = !hostile.Destroyed && Vector3.Distance(hostile.Position, hostileHome) < .5f && !caster.Destroyed && Vector3.Distance(caster.Position, casterHome) < .5f;
                bool grantRemoved = grantedMissile == null || caster.Destroyed || caster.Descriptor.Abilities.GetAbility(missile) == null;
                Sprint25Check("s5-crowd-hover-owned-state-restored", errors.Count == 0 && ledger.Holds && ownedLeft == 0 && probesGone && positioned && grantRemoved && !foreignSelection &&
                    (handler == null || handler.Ability == null) && (pointer == null || pointer.Mode == intakePointerMode),
                    new JObject { ["errors"] = errors, ["summonLedger"] = summons, ["probesRemoved"] = probesGone, ["positioned"] = positioned, ["grantRemoved"] = grantRemoved,
                        ["ownedLeft"] = ownedLeft,
                        ["intakePointerMode"] = intakePointerMode.ToString(), ["pointerMode"] = pointer == null ? null : pointer.Mode.ToString() },
                    "Read back: no ability selected (only a selection object the phase itself installed is ever released), the pointer mode and the party camera (target, position, rotation, local map area, camera local pose) at their intake values, the granted Magic Missile removed, the hostile and caster home, zero owned summons surviving, every summon attributable to the fixture's caster retired with none surviving and none ambiguous (another summoner's summons left alone), and every baked probe collider and mesh destroyed.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
            JObject verdict = (JObject)record["verdict"];
            Sprint25Check("s5-crowd-hover-survey", verdict != null && (bool)verdict["complete"], (JObject)verdict?.DeepClone() ?? new JObject(),
                "Every placement of both Huge demons was surveyed with every query in its intended pointer mode; the hostile-alone baseline shows a visible hostile that the Default hover and Magic Missile both resolve and Magic Missile may target; every placement observes the hostile (visible, or proven hidden by a ray that hits the demon first and the hostile behind it) and sees the demon itself. Findings, as cursor resolution and spell legality: visible-hostile points the hover or Magic Missile resolved to the demon, to something else, or where Magic Missile refused the resolved hostile; proven occlusion between the two baked bodies; large-unit selectability; pass-through (with the native colliders hit).");
        }

        private const string S5ProbeMeshName = "KMG_S5VisibilityProbeMesh";

        // Releases the current selection only if it is one of the exact selection
        // objects this phase installed (and then returns the pointer to Default);
        // any other selection, even of the same spell from the same caster, is
        // left in place. Returns whether it released.
        private static bool S5ReleaseInstalledSelection(Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler handler, PointerController pointer,
            List<AbilityData> installed)
        {
            AbilityData current = handler.Ability;
            if (current == null || !installed.Any(selection => ReferenceEquals(selection, current))) return false;
            handler.DropAbility();
            if (pointer != null && pointer.Mode != PointerMode.Default && handler.Ability == null) pointer.SetPointerMode(PointerMode.Default);
            return true;
        }

        // A baked copy of every enabled skinned body of the unit, as a mesh
        // collider on the isolated probe layer, for visibility rays only. Each
        // probe object is registered in the caller's list before it is
        // configured, and a mesh whose bake fails is destroyed at once, so the
        // caller's cleanup always reaches everything allocated.
        private static void S5BakeProbes(UnitEntityData unit, List<GameObject> probes, List<Mesh> meshes)
        {
            foreach (var skin in unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null))
            {
                var probe = new GameObject("KMG_S5VisibilityProbe") { layer = S5ProbeLayer };
                probes.Add(probe);
                var baked = new Mesh { name = S5ProbeMeshName };
                meshes.Add(baked);
                skin.BakeMesh(baked);
                probe.transform.position = skin.transform.position; probe.transform.rotation = skin.transform.rotation;
                // BakeMesh output already contains the renderer's scale.
                probe.transform.localScale = Vector3.one;
                probe.AddComponent<MeshCollider>().sharedMesh = baked;
            }
        }

        private static void S5DestroyProbes(IEnumerable<GameObject> probes)
        {
            foreach (GameObject probe in probes.Where(value => value != null))
            {
                var collider = probe.GetComponent<MeshCollider>();
                Mesh mesh = collider == null ? null : collider.sharedMesh;
                UnityEngine.Object.DestroyImmediate(probe);
                if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        private static Rect S5ScreenBox(Camera camera, Bounds bounds)
        {
            var corners = new List<Vector3>();
            for (int i = 0; i < 8; i++)
                corners.Add(camera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            float xMin = corners.Min(c => c.x), xMax = corners.Max(c => c.x), yMin = corners.Min(c => c.y), yMax = corners.Max(c => c.y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Bounds S5RenderBounds(UnitEntityData unit)
        {
            Bounds? total = null;
            foreach (var renderer in unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled))
            {
                if (total.HasValue) { Bounds merged = total.Value; merged.Encapsulate(renderer.bounds); total = merged; }
                else total = renderer.bounds;
            }
            return total ?? new Bounds(unit.Position + Vector3.up, Vector3.one * 2f);
        }

        private JObject S5HoverSurvey(UnitEntityData hostile, UnitEntityData large, Camera camera, Ability missile,
            Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler handler, PointerController pointer, string label, List<AbilityData> installed)
        {
            var survey = new JObject { ["label"] = label };
            // A selection made during the waits before this survey is not ours:
            // refuse rather than drop or replace it.
            if (handler.Ability != null) throw new InvalidOperationException("An ability was selected before survey " + label + "; the phase does not discard a selection it does not own.");
            var hostileProbes = new List<GameObject>();
            var largeProbes = new List<GameObject>();
            var probeMeshes = new List<Mesh>();
            try
            {
                S5BakeProbes(hostile, hostileProbes, probeMeshes);
                if (large != null) S5BakeProbes(large, largeProbes, probeMeshes);
                Physics.SyncTransforms();
                // BakeMesh output carries the renderer's scale; the probe must
                // cover the rendered body, so its bounds are recorded beside the
                // renderer's for every unit.
                survey["probeBounds"] = new JArray(hostileProbes.Concat(largeProbes).Select(probe => {
                    var collider = probe.GetComponent<MeshCollider>();
                    return new JObject { ["owner"] = hostileProbes.Contains(probe) ? "hostile" : "large",
                        ["probeSize"] = SurveyVector(collider.bounds.size) };
                }));
                survey["rendererBounds"] = new JObject { ["hostile"] = SurveyVector(S5RenderBounds(hostile).size),
                    ["large"] = large == null ? null : SurveyVector(S5RenderBounds(large).size) };
                var boxes = new List<KeyValuePair<string, Rect>> { new KeyValuePair<string, Rect>("hostile", S5ScreenBox(camera, S5RenderBounds(hostile))) };
                if (large != null) boxes.Add(new KeyValuePair<string, Rect>("large", S5ScreenBox(camera, S5RenderBounds(large))));
                survey["screenBoxes"] = new JObject(boxes.Select(box => new JProperty(box.Key,
                    new JArray(Math.Round(box.Value.xMin, 1), Math.Round(box.Value.yMin, 1), Math.Round(box.Value.xMax, 1), Math.Round(box.Value.yMax, 1)))));
                var points = new JArray(); survey["points"] = points;
                int skipped = 0;
                var abilityData = missile == null ? null : new AbilityData(missile);
                if (abilityData != null) installed.Add(abilityData);
                foreach (var box in boxes)
                    for (int gy = 0; gy < S5Grid; gy++)
                        for (int gx = 0; gx < S5Grid; gx++)
                        {
                            var screen = new Vector2(Mathf.Lerp(box.Value.xMin, box.Value.xMax, (gx + .5f) / S5Grid),
                                Mathf.Lerp(box.Value.yMin, box.Value.yMax, (gy + .5f) / S5Grid));
                            // Only positions a player can point at (inside the viewport).
                            if (screen.x < 0 || screen.y < 0 || screen.x >= camera.pixelWidth || screen.y >= camera.pixelHeight) { skipped++; continue; }
                            var row = new JObject { ["over"] = box.Key, ["gx"] = gx, ["gy"] = gy,
                                ["screen"] = new JArray(Math.Round(screen.x, 1), Math.Round(screen.y, 1)) };
                            Ray ray = camera.ScreenPointToRay(screen);
                            // Every probe body the ray passes through, nearest first:
                            // the first is what is drawn there; a hostile later on the
                            // same ray is a hostile hidden behind it.
                            string[] along = Physics.RaycastAll(ray, camera.farClipPlane, 1 << S5ProbeLayer).OrderBy(hit => hit.distance)
                                .Select(hit => hostileProbes.Contains(hit.collider.gameObject) ? "hostile" : largeProbes.Contains(hit.collider.gameObject) ? "large" : "other")
                                .ToArray();
                            string visible = along.Length == 0 ? "none" : along[0];
                            row["visible"] = visible;
                            row["probeHits"] = new JArray(along.Distinct());
                            row["hostileBehind"] = visible != "hostile" && along.Skip(1).Contains("hostile");
                            // The native cursor colliders the same ray hits (the mask
                            // SelectClickObject casts): which unit, core or soft
                            // ("SecondarySelection") collider, nearest first.
                            row["cursorHits"] = new JArray(Physics.RaycastAll(ray, camera.farClipPlane, S5CursorMask).OrderBy(hit => hit.distance)
                                .Select(hit => {
                                    var view = hit.collider.GetComponentInParent<UnitEntityView>();
                                    UnitEntityData unit = view == null ? null : view.EntityData;
                                    string who = unit == null ? "scenery" : ReferenceEquals(unit, hostile) ? "hostile" : large != null && ReferenceEquals(unit, large) ? "large" : "other-unit";
                                    return who + ":" + (hit.collider.CompareTag("SecondarySelection") ? "soft" : "core");
                                }).Distinct());
                            // Handlers answer only in their own pointer mode, and
                            // DropAbility leaves the Ability mode set: the plain
                            // hover is read in the native Default mode, which
                            // SetPointerMode restores (dropping any ability).
                            // Only this survey's own selection may be dropped to reach Default.
                            if (handler.Ability != null && !ReferenceEquals(handler.Ability, abilityData))
                                throw new InvalidOperationException("A selection this survey did not install appeared during survey " + label + ".");
                            if (pointer.Mode != PointerMode.Default) pointer.SetPointerMode(PointerMode.Default);
                            JObject hover = S5Resolve(pointer, screen, hostile, large, null);
                            hover["mode"] = pointer.Mode.ToString();
                            row["hover"] = hover;
                            if (abilityData != null)
                            {
                                handler.SetAbility(abilityData);
                                JObject aimed = S5Resolve(pointer, screen, hostile, large, abilityData);
                                aimed["mode"] = pointer.Mode.ToString();
                                row["missile"] = aimed;
                                if (!S5ReleaseInstalledSelection(handler, pointer, installed))
                                    throw new InvalidOperationException("The survey's own Magic Missile selection was replaced during survey " + label + ".");
                            }
                            points.Add(row);
                        }
                survey["pointsOutsideViewport"] = skipped;
            }
            finally
            {
                try { S5DestroyProbes(hostileProbes.Concat(largeProbes)); }
                finally
                {
                    foreach (Mesh mesh in probeMeshes) if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
                    // Only a selection object this phase installed is dropped.
                    S5ReleaseInstalledSelection(handler, pointer, installed);
                }
            }
            return survey;
        }

        private static JObject S5Resolve(PointerController pointer, Vector2 screen, UnitEntityData hostile, UnitEntityData large, AbilityData ability)
        {
            GameObject chosen; Vector3 world; IClickEventHandler clickHandler;
            pointer.SelectClickObject(screen, out chosen, out world, out clickHandler);
            UnitEntityView view = chosen == null ? null : chosen.GetComponentInParent<UnitEntityView>();
            UnitEntityData unit = view == null ? null : view.EntityData;
            string who = unit == null ? (chosen == null ? "nothing" : "scenery") : ReferenceEquals(unit, hostile) ? "hostile" :
                large != null && ReferenceEquals(unit, large) ? "large" : "other-unit";
            var row = new JObject { ["unit"] = who, ["object"] = chosen == null ? null : chosen.name,
                ["handler"] = clickHandler == null ? null : clickHandler.GetType().Name };
            if (ability != null && unit != null)
                row["legalTarget"] = ability.CanTarget(new TargetWrapper(unit));
            return row;
        }

        // A visible-hostile point is lost when either mode resolves anything but
        // the hostile there, or Magic Missile may not target it. A hidden hostile
        // counts as reached through the demon only when both modes resolve it
        // and Magic Missile may target it. A hidden-hostile point needs proof: the same ray
        // hits the demon's body first and the hostile's body behind it. The
        // hostile-alone baseline must show a visible hostile that both modes
        // resolve and Magic Missile may target, and every placement must
        // observe the hostile (visible or proven hidden), or the survey is
        // incomplete.
        private static JObject S5CrowdVerdict(JObject record)
        {
            var result = new JObject();
            int surveys = 0, defects = 0, hidden = 0, largeVisible = 0, largeResolved = 0, largeAimed = 0, hostileVisible = 0, hostileHover = 0, hostileMissile = 0;
            int through = 0, throughSoftOnly = 0, throughLargeCore = 0, wrongMode = 0, points = 0, placementsObserved = 0, placementsSeeingLarge = 0;
            int lostToLarge = 0, lostElsewhere = 0, lostIllegal = 0;
            var cases = new JArray();
            Func<JObject, bool> wrong = point => (string)point["hover"]["mode"] != PointerMode.Default.ToString() ||
                point["missile"] == null || (string)point["missile"]["mode"] != PointerMode.Ability.ToString();
            int baselineVisible = 0, baselineResolved = 0;
            var alone = record["alone"] as JObject;
            if (alone != null)
                foreach (JObject point in ((JArray)alone["points"]).OfType<JObject>())
                {
                    points++; if (wrong(point)) wrongMode++;
                    if ((string)point["visible"] != "hostile") continue;
                    baselineVisible++;
                    if ((string)point["hover"]["unit"] == "hostile" && (string)point["missile"]["unit"] == "hostile" && (bool?)point["missile"]["legalTarget"] == true)
                        baselineResolved++;
                }
            foreach (string key in S5CrowdLarge)
            {
                var row = record[key] as JObject;
                if (row == null) continue;
                foreach (var placement in S5CrowdPlacements)
                {
                    var survey = row[placement.Key] as JObject;
                    if (survey == null) continue;
                    surveys++;
                    int caseDefects = 0, caseHidden = 0, caseThrough = 0, caseVisible = 0, caseLarge = 0, caseToLarge = 0, caseElsewhere = 0, caseIllegal = 0;
                    foreach (JObject point in ((JArray)survey["points"]).OfType<JObject>())
                    {
                        points++; if (wrong(point)) wrongMode++;
                        string visible = (string)point["visible"];
                        string hover = (string)point["hover"]["unit"];
                        string aimed = point["missile"] == null ? null : (string)point["missile"]["unit"];
                        bool legal = point["missile"] != null && (bool?)point["missile"]["legalTarget"] == true;
                        if (visible == "hostile")
                        {
                            hostileVisible++; caseVisible++;
                            if (hover == "hostile") hostileHover++;
                            if (aimed == "hostile") hostileMissile++;
                            // Anything but the hostile, legally targetable, in both modes is a
                            // loss; it is attributed to the demon only when a mode resolved
                            // the demon there, otherwise to elsewhere (scenery or nothing) or
                            // to Magic Missile refusing the resolved hostile.
                            if (hover != "hostile" || aimed != "hostile" || !legal)
                            {
                                caseDefects++;
                                if (hover == "large" || aimed == "large") caseToLarge++;
                                else if (hover != "hostile" || aimed != "hostile") caseElsewhere++;
                                else caseIllegal++;
                            }
                        }
                        bool behind = visible == "large" && (bool)point["hostileBehind"];
                        if (behind)
                        {
                            caseHidden++;
                            if (hover == "hostile" && aimed == "hostile" && legal)
                            {
                                caseThrough++;
                                string[] hits = ((JArray)point["cursorHits"]).Select(value => (string)value).ToArray();
                                if (hits.Contains("large:core")) throughLargeCore++;
                                else if (hits.Contains("large:soft")) throughSoftOnly++;
                            }
                        }
                        if (visible == "large")
                        {
                            largeVisible++; caseLarge++;
                            if (hover == "large") largeResolved++;
                            if (aimed == "large") largeAimed++;
                        }
                    }
                    if (caseVisible + caseHidden > 0) placementsObserved++;
                    if (caseLarge > 0) placementsSeeingLarge++;
                    defects += caseDefects; hidden += caseHidden; through += caseThrough;
                    lostToLarge += caseToLarge; lostElsewhere += caseElsewhere; lostIllegal += caseIllegal;
                    cases.Add(new JObject { ["case"] = key + "-" + placement.Key, ["visibleHostilePoints"] = caseVisible, ["visibleLargePoints"] = caseLarge,
                        ["visibleHostileNotResolvedLegally"] = caseDefects, ["lostToLarge"] = caseToLarge, ["lostElsewhere"] = caseElsewhere, ["missileRefusedHostile"] = caseIllegal,
                        ["hostileHiddenBehindLarge"] = caseHidden, ["hiddenHostileReachedThroughLarge"] = caseThrough });
                }
            }
            result["cases"] = cases;
            result["surveys"] = surveys;
            result["baselineVisibleHostilePoints"] = baselineVisible; result["baselineResolvedLegal"] = baselineResolved;
            result["placementsObservingHostile"] = placementsObserved;
            result["placementsSeeingLarge"] = placementsSeeingLarge;
            bool drawn = S5CrowdLarge.All(key => record[key] is JObject && (bool?)record[key]["cast"]["dissolveSettled"] == true &&
                (bool?)record[key]["cast"]["appearanceEndedNaturally"] == true);
            result["demonsFullyDrawn"] = drawn;
            result["complete"] = drawn && surveys == S5CrowdLarge.Length * S5CrowdPlacements.Length && points > 0 && wrongMode == 0 && largeVisible > 0 &&
                baselineVisible > 0 && baselineResolved == baselineVisible && placementsObserved == surveys && placementsSeeingLarge == surveys;
            result["pointsRead"] = points; result["pointsInWrongPointerMode"] = wrongMode;
            result["visibleHostilePoints"] = hostileVisible; result["hostileHoverResolved"] = hostileHover; result["hostileMissileResolved"] = hostileMissile;
            result["visibleHostileNotResolvedLegally"] = defects;
            result["lostToLarge"] = lostToLarge; result["lostElsewhere"] = lostElsewhere; result["missileRefusedHostile"] = lostIllegal;
            result["hostileHiddenBehindLarge"] = hidden;
            result["visibleLargePoints"] = largeVisible; result["largeHoverResolved"] = largeResolved; result["largeMissileResolved"] = largeAimed;
            result["largeSelectable"] = largeResolved > 0;
            result["hiddenHostileReachedThroughLarge"] = through;
            result["throughWithLargeSoftColliderOnly"] = throughSoftOnly;
            result["throughWithLargeCoreCollider"] = throughLargeCore;
            result["outcome"] = lostToLarge > 0 ? "targeting-intercepted-by-large" : defects > 0 ? "targeting-lost-elsewhere" : hidden > 0 ? "visual-occlusion-only" : "no-hiding-or-interception";
            return result;
        }
    }
}
