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
            try
            {
                if (missile == null || pointer == null || handler == null)
                    throw new InvalidOperationException("Magic Missile, the default pointer controller or the selected-ability handler is unavailable.");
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
                record["alone"] = S5HoverSurvey(hostile, null, camera, used, handler, pointer, "alone");
                foreach (string key in S5CrowdLarge)
                {
                    var row = new JObject(); record[key] = row;
                    var cast = new JObject(); row["cast"] = cast;
                    var spawned = new List<UnitEntityData>();
                    foreach (int step in S7NaturalSummon(fixture, key, cast, spawned)) yield return step;
                    UnitEntityData large = spawned[0]; owned.Add(large);
                    Sprint28SetBrainActivePreservingActions(large, false);
                    DateTime appear = DateTime.UtcNow.AddSeconds(30);
                    while (DateTime.UtcNow < appear && S7Buff(large, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
                    foreach (int step in R6Seconds(1f)) yield return step;
                    DateTime settle = DateTime.UtcNow.AddSeconds(15);
                    while (DateTime.UtcNow < settle && S7MaxDissolve(large) > .02f) yield return 0;
                    row["unit"] = large.Blueprint.name; row["size"] = large.Descriptor.State.Size.ToString();
                    row["viewScale"] = SurveyVector(large.View.transform.localScale);
                    row["selection"] = Sprint22SelectionSurface(large); row["hostileSelection"] = Sprint22SelectionSurface(hostile);
                    foreach (var placement in S5CrowdPlacements)
                    {
                        large.Commands.InterruptAll(command => true); large.Commands.RemoveFinishedAndUpdateQueue();
                        PlaceExpandedSummoningUnit(large, ground(spot + right * placement.Value.x + away * placement.Value.y));
                        large.Orientation = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg; // face the camera
                        PlaceExpandedSummoningUnit(hostile, spot);
                        foreach (int step in R6Wait(20)) yield return step;
                        camera.transform.position = camPosition; camera.transform.rotation = camRotation;
                        JObject survey = S5HoverSurvey(hostile, large, camera, used, handler, pointer, key + "-" + placement.Key);
                        survey["largePosition"] = SurveyVector(large.Position); survey["hostilePosition"] = SurveyVector(hostile.Position);
                        survey["image"] = WriteExpandedSummoningPartyCameraCapture(hostile, _request.EvidenceDirectory, "s5-crowd-" + key + "-" + placement.Key + ".png");
                        row[placement.Key] = survey;
                    }
                    large.Commands.InterruptAll(command => true); large.Commands.RemoveFinishedAndUpdateQueue();
                    DisposeExpandedSummoningUnits(fixture.Created, new[] { large });
                    foreach (int step in R6Wait(6)) yield return step;
                }
                record["verdict"] = S5CrowdVerdict(record);
            }
            finally
            {
                var errors = new JArray();
                Action<string, Action> restore = (name, action) => { try { action(); } catch (Exception error) { errors.Add(name + ":" + error.Message); } };
                restore("ability", () => { if (handler != null && handler.Ability != null) handler.DropAbility(); });
                restore("pointer", () => { if (pointer != null && pointer.Mode != intakePointerMode) pointer.SetPointerMode(intakePointerMode); });
                restore("grant", () => { if (grantedMissile != null) caster.Descriptor.Abilities.RemoveFact(grantedMissile); });
                restore("combat", () => {
                    foreach (UnitEntityData unit in owned.Concat(new[] { hostile, caster }).Where(value => value != null && !value.Destroyed))
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat();
                    }
                });
                restore("positions", () => { PlaceExpandedSummoningUnit(hostile, hostileHome); PlaceExpandedSummoningUnit(caster, casterHome); });
                restore("summons", () => DisposeExpandedSummoningUnits(fixture.Created, owned.Where(value => !value.Destroyed).ToArray()));
                bool probesGone = UnityEngine.Object.FindObjectsOfType<MeshCollider>().All(value => value.gameObject.layer != S5ProbeLayer);
                Sprint25Check("s5-crowd-hover-owned-state-restored", errors.Count == 0 && probesGone && (handler == null || handler.Ability == null) &&
                    (pointer == null || pointer.Mode == intakePointerMode),
                    new JObject { ["errors"] = errors, ["probeCollidersRemoved"] = probesGone, ["intakePointerMode"] = intakePointerMode.ToString(),
                        ["pointerMode"] = pointer == null ? null : pointer.Mode.ToString() },
                    "The selected ability is dropped, the pointer mode returns to its intake value, the granted Magic Missile removed, commands, combat and positions restored, every summon disposed and every baked probe collider destroyed.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
            JObject verdict = (JObject)record["verdict"];
            Sprint25Check("s5-crowd-hover-survey", verdict != null && (bool)verdict["complete"], (JObject)verdict?.DeepClone() ?? new JObject(),
                "Every placement of both Huge demons was surveyed: visible body, cursor resolution in the native Default pointer mode and with Magic Missile selected (Ability mode), and Magic Missile legality at every grid point over both units; interception, occlusion, large-unit selectability and pass-through counts are findings.");
        }

        // A baked copy of every enabled skinned body of the unit, as a mesh
        // collider on the isolated probe layer, for visibility rays only.
        private static List<GameObject> S5BakeProbes(UnitEntityData unit)
        {
            var probes = new List<GameObject>();
            foreach (var skin in unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null))
            {
                var baked = new Mesh();
                skin.BakeMesh(baked);
                var probe = new GameObject("KMG_S5VisibilityProbe") { layer = S5ProbeLayer };
                probe.transform.position = skin.transform.position; probe.transform.rotation = skin.transform.rotation;
                // BakeMesh output already contains the renderer's scale.
                probe.transform.localScale = Vector3.one;
                probe.AddComponent<MeshCollider>().sharedMesh = baked;
                probes.Add(probe);
            }
            return probes;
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
            Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler handler, PointerController pointer, string label)
        {
            var survey = new JObject { ["label"] = label };
            var hostileProbes = S5BakeProbes(hostile);
            var largeProbes = large == null ? new List<GameObject>() : S5BakeProbes(large);
            try
            {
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
                var abilityData = missile == null ? null : new AbilityData(missile);
                foreach (var box in boxes)
                    for (int gy = 0; gy < S5Grid; gy++)
                        for (int gx = 0; gx < S5Grid; gx++)
                        {
                            var screen = new Vector2(Mathf.Lerp(box.Value.xMin, box.Value.xMax, (gx + .5f) / S5Grid),
                                Mathf.Lerp(box.Value.yMin, box.Value.yMax, (gy + .5f) / S5Grid));
                            var row = new JObject { ["over"] = box.Key, ["gx"] = gx, ["gy"] = gy,
                                ["screen"] = new JArray(Math.Round(screen.x, 1), Math.Round(screen.y, 1)) };
                            Ray ray = camera.ScreenPointToRay(screen);
                            RaycastHit seen;
                            string visible = "none";
                            if (Physics.Raycast(ray, out seen, camera.farClipPlane, 1 << S5ProbeLayer))
                                visible = hostileProbes.Contains(seen.collider.gameObject) ? "hostile" : largeProbes.Contains(seen.collider.gameObject) ? "large" : "other";
                            row["visible"] = visible;
                            // Handlers answer only in their own pointer mode, and
                            // DropAbility leaves the Ability mode set: the plain
                            // hover is read in the native Default mode, which
                            // SetPointerMode restores (dropping any ability).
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
                                pointer.SetPointerMode(PointerMode.Default);
                            }
                            points.Add(row);
                        }
            }
            finally
            {
                if (handler.Ability != null) handler.DropAbility();
                S5DestroyProbes(hostileProbes.Concat(largeProbes));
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

        private static JObject S5CrowdVerdict(JObject record)
        {
            var result = new JObject();
            int surveys = 0, defects = 0, hiddenOnly = 0, largeVisible = 0, largeResolved = 0, largeAimed = 0, hostileVisible = 0, hostileHover = 0, hostileMissile = 0;
            int throughLarge = 0, wrongMode = 0, points = 0;
            var cases = new JArray();
            foreach (string key in S5CrowdLarge)
            {
                var row = record[key] as JObject;
                if (row == null) continue;
                foreach (var placement in S5CrowdPlacements)
                {
                    var survey = row[placement.Key] as JObject;
                    if (survey == null) continue;
                    surveys++;
                    int caseDefects = 0, caseHidden = 0, caseThrough = 0;
                    foreach (JObject point in ((JArray)survey["points"]).OfType<JObject>())
                    {
                        string visible = (string)point["visible"];
                        string hover = (string)point["hover"]["unit"];
                        string aimed = point["missile"] == null ? null : (string)point["missile"]["unit"];
                        points++;
                        if ((string)point["hover"]["mode"] != PointerMode.Default.ToString() ||
                            point["missile"] == null || (string)point["missile"]["mode"] != PointerMode.Ability.ToString()) wrongMode++;
                        if (visible == "hostile")
                        {
                            hostileVisible++;
                            if (hover == "hostile") hostileHover++;
                            if (aimed == "hostile") hostileMissile++;
                            if (hover == "large" || aimed == "large") caseDefects++;
                        }
                        if (point["over"].ToString() == "hostile" && visible == "large") caseHidden++;
                        if (visible == "large")
                        {
                            largeVisible++;
                            if (hover == "large") largeResolved++;
                            if (aimed == "large") largeAimed++;
                            // Only the large body is drawn here, yet the cursor reaches the hostile behind it.
                            if (hover == "hostile" || aimed == "hostile") caseThrough++;
                        }
                    }
                    defects += caseDefects; hiddenOnly += caseHidden; throughLarge += caseThrough;
                    cases.Add(new JObject { ["case"] = key + "-" + placement.Key, ["interceptedVisibleHostilePoints"] = caseDefects,
                        ["hostileBoxPointsHiddenByLarge"] = caseHidden, ["largeBodyPointsResolvingHostile"] = caseThrough });
                }
            }
            result["cases"] = cases;
            result["surveys"] = surveys;
            // Complete: every placement surveyed, every point read with the plain
            // hover in Default mode and Magic Missile in Ability mode. Whether the
            // large unit stays selectable is a finding, reported separately.
            result["complete"] = surveys == S5CrowdLarge.Length * S5CrowdPlacements.Length && points > 0 && wrongMode == 0 && largeVisible > 0;
            result["pointsRead"] = points; result["pointsInWrongPointerMode"] = wrongMode;
            result["visibleHostilePoints"] = hostileVisible; result["hostileHoverResolved"] = hostileHover; result["hostileMissileResolved"] = hostileMissile;
            result["interceptedVisibleHostilePoints"] = defects;
            result["hostileBoxPointsHiddenByLarge"] = hiddenOnly;
            result["visibleLargePoints"] = largeVisible; result["largeHoverResolved"] = largeResolved; result["largeMissileResolved"] = largeAimed;
            result["largeSelectable"] = largeResolved > 0;
            result["largeBodyPointsResolvingHostile"] = throughLarge;
            result["outcome"] = defects > 0 ? "targeting-intercepted" : hiddenOnly > 0 ? "visual-occlusion-only" : "no-hiding-or-interception";
            return result;
        }
    }
}
