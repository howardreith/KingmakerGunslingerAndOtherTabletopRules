using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Tabletop follow-up Sprint 5, VIS-08: Vrock wings, Kyton chains and the
    // selected flyer families at normal play speed. Each creature is cast through
    // its published spell (caster level 20), finishes its native appearance and is
    // filmed from one fixed camera per window (idle, move, turn, return, attack)
    // at 30 game frames per second, every second frame a shot (15 fps of game
    // time, normal speed). Every Unity frame also records, in the creature's own
    // frame, the tips of its wing or chain appendages: for each named bone, the
    // vertex weighted wholly to it that lies farthest from it on each side. Their
    // motion relative to the body measures articulation. Observation only.
    internal sealed partial class RuntimeTestRunner
    {
        private static readonly KeyValuePair<string, string[]>[] S5FlyerSubjects =
        {
            new KeyValuePair<string, string[]>("vrock", new[] { "Torso_Upper" }),
            new KeyValuePair<string, string[]>("kyton-chain-devil", new[] { "L_Palm", "R_Palm" }),
            new KeyValuePair<string, string[]>("nalfeshnee", new[] { "Torso_Upper" }),
            new KeyValuePair<string, string[]>("pteranodon", new[] { "Feather", "Palm" }),
            new KeyValuePair<string, string[]>("dire-bat", new[] { "Feather", "Palm" }),
            new KeyValuePair<string, string[]>("stirge", new[] { "Feather", "Palm" }),
        };

        private IEnumerable<int> ReviewTabletopS5Flyers(ExpandedSummoningCorrectionFixture fixture, string phase, Cleanup2NativeDefaultScope mode)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveFlyersPhase ||
                fixture.Hostile == null || mode == null || !mode.Current || !Cleanup2NoNarrativeOverlay())
                throw new InvalidOperationException("Exact fresh outdoor flyer fixture with the summoning module enabled required.");
            var record = new JObject { ["phase"] = phase, ["runId"] = _request.RunId, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["limits"] = "Published spells (caster level 20), native appearance, brains inactive, commanded UnitMoveTo/UnitAttack. Fixed camera per window; 30 game fps capture, every second frame a shot, so clips encoded at 15 fps run at normal speed. Appendage tips are skinned from the live mesh (including any owned per-frame deformation) and expressed in the unit's own frame. Images are presentation evidence; aesthetic approval is the owner's." };
            var owned = new List<UnitEntityData>();
            Vector3 centre = fixture.Caster.Position;
            UnitEntityData hostile = fixture.Hostile;
            Vector3 hostileHome = hostile.Position;
            int hostileHitPoints = hostile.Descriptor.Stats.HitPoints.BaseValue;
            hostile.Descriptor.Stats.HitPoints.BaseValue = 100000;
            int priorCapture = Time.captureFramerate;
            Func<Vector3, Vector3> ground = value => ObstacleAnalyzer.GetNearestNode(value).clampedPosition;
            try
            {
                PlaceExpandedSummoningUnit(hostile, ground(centre + Vector3.forward * 5f + Vector3.left * 2f));
                foreach (int step in R6Wait(10)) yield return step;
                Vector3 start = ground(hostile.Position + Vector3.left * 3.5f);
                Vector3 target = ground(start + Vector3.back * 5f);
                record["start"] = SurveyVector(start); record["target"] = SurveyVector(target);
                Time.captureFramerate = 30;
                foreach (var subject in S5FlyerSubjects)
                {
                    var current = subject;
                    foreach (int step in R6Cell("s5f-" + current.Key, () => S5FlyerCell(fixture, current.Key, current.Value, start, target, hostile, owned, record))) yield return step;
                    foreach (UnitEntityData unit in owned.Where(value => !value.Destroyed).ToArray())
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        DisposeExpandedSummoningUnits(fixture.Created, new[] { unit });
                    }
                    foreach (int step in R6Wait(6)) yield return step;
                }
            }
            finally
            {
                Time.captureFramerate = priorCapture;
                var errors = new JArray();
                Action<string, Action> restore = (name, action) => { try { action(); } catch (Exception error) { errors.Add(name + ":" + error.Message); } };
                restore("combat", () => {
                    foreach (UnitEntityData unit in owned.Concat(new[] { fixture.Hostile, fixture.Caster }).Where(value => value != null && !value.Destroyed))
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat();
                    }
                });
                restore("hostile", () => { if (!fixture.Hostile.Destroyed) { fixture.Hostile.Descriptor.Stats.HitPoints.BaseValue = hostileHitPoints; fixture.Hostile.Descriptor.Damage = 0; PlaceExpandedSummoningUnit(fixture.Hostile, hostileHome); } });
                restore("caster", () => PlaceExpandedSummoningUnit(fixture.Caster, centre));
                restore("summons", () => DisposeExpandedSummoningUnits(fixture.Created, owned.Where(value => !value.Destroyed).ToArray()));
                Sprint25Check("s5-flyers-owned-state-restored", errors.Count == 0 && Time.captureFramerate == priorCapture, new JObject { ["errors"] = errors },
                    "Commands, combat, positions, the hostile's hit points and the capture framerate restore; every summon is disposed.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
        }

        private IEnumerable<int> S5FlyerCell(ExpandedSummoningCorrectionFixture fixture, string key, string[] boneTokens, Vector3 start, Vector3 target,
            UnitEntityData hostile, List<UnitEntityData> owned, JObject record)
        {
            var row = new JObject(); record[key] = row;
            var cast = new JObject(); row["cast"] = cast;
            var spawned = new List<UnitEntityData>();
            foreach (int step in S7NaturalSummon(fixture, key, cast, spawned)) yield return step;
            UnitEntityData unit = spawned[0]; owned.Add(unit);
            Sprint28SetBrainActivePreservingActions(unit, false);
            DateTime appear = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < appear && S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
            cast["appearanceEndedNaturally"] = S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null;
            foreach (int step in R6Seconds(1f)) yield return step;
            DateTime settle = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < settle && S7MaxDissolve(unit) > .02f) yield return 0;
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            PlaceExpandedSummoningUnit(unit, start);
            foreach (int step in R6Wait(30)) yield return step;
            row["unit"] = unit.Blueprint.name;
            SkinnedMeshRenderer body = unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false)
                .Where(value => value.enabled && value.sharedMesh != null).OrderByDescending(value => value.sharedMesh.vertexCount).FirstOrDefault();
            var tips = body == null ? new List<KeyValuePair<string, int>>() : S5FlyerTips(body, boneTokens);
            row["body"] = body == null ? null : body.name; row["bodyVertices"] = body == null ? 0 : body.sharedMesh.vertexCount;
            row["tips"] = new JArray(tips.Select(tip => tip.Key));
            var windows = new JArray(); row["windows"] = windows;
            string prefix = "s5f-" + key + "-";
            Vector3 bearing = Quaternion.Euler(0f, 30f, 0f) * new Vector3(.6f, .55f, -.58f).normalized;
            var area = new Bounds((start + target) / 2f + Vector3.up * 1.2f, new Vector3(6f, 3f, 6f));
            foreach (int step in S5FlyerWindow(prefix + "idle", unit, null, area, bearing, 60, body, tips, windows, () => false)) yield return step;
            var move = new UnitMoveTo(target, .3f); move.Init(unit);
            Vector3 before = unit.Position;
            if (move.CanStart) unit.Commands.Run(move);
            foreach (int step in S5FlyerWindow(prefix + "move", unit, move, area, bearing, 240, body, tips, windows)) yield return step;
            row["moveTravel"] = Vector3.Distance(before, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            float facing = unit.Orientation;
            Vector3 side = Quaternion.Euler(0f, 100f, 0f) * unit.View.transform.forward;
            var turn = new UnitMoveTo(ObstacleAnalyzer.GetNearestNode(unit.Position + side * 2.5f).clampedPosition, .3f); turn.Init(unit);
            if (turn.CanStart) unit.Commands.Run(turn);
            foreach (int step in S5FlyerWindow(prefix + "turn", unit, turn, area, bearing, 200, body, tips, windows)) yield return step;
            row["turnDegrees"] = Mathf.Abs(Mathf.DeltaAngle(facing, unit.Orientation));
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            Vector3 back = unit.Position;
            var home = new UnitMoveTo(start, .3f); home.Init(unit);
            if (home.CanStart) unit.Commands.Run(home);
            foreach (int step in S5FlyerWindow(prefix + "return", unit, home, area, bearing, 260, body, tips, windows)) yield return step;
            row["returnTravel"] = Vector3.Distance(back, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;
            var attack = new UnitAttack(hostile);
            unit.Commands.Run(attack);
            var fight = new Bounds((unit.Position + hostile.Position) / 2f + Vector3.up * 1.2f, new Vector3(5f, 3f, 5f));
            foreach (int step in S5FlyerWindow(prefix + "attack", unit, attack, fight, bearing, 260, body, tips, windows)) yield return step;
            row["attackActed"] = attack.IsActed; row["attackResult"] = attack.Result.ToString();
            row["attackClips"] = ((JObject)windows.Last())["clips"];
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;
            bool moved = (float)row["moveTravel"] > 2f && (float)row["returnTravel"] > 2f;
            Sprint25Check("s5-flyers-" + key, (bool)cast["appearanceEndedNaturally"] && body != null && tips.Count > 0 && moved &&
                (float)row["turnDegrees"] > 45f && (bool)row["attackActed"],
                new JObject { ["tips"] = tips.Count, ["moved"] = moved, ["turnDegrees"] = row["turnDegrees"], ["attackActed"] = row["attackActed"], ["attackClips"] = row["attackClips"] },
                "The published summon finishes its native appearance and, from fixed cameras, completes idle, a 5 m move, a turn of more than 45 degrees, the return and an attack on the hostile, with its appendage tips sampled every Unity frame.");
        }

        // For each bone whose name contains a token: the vertices weighted wholly
        // to it that lie farthest from it on its left and its right.
        private static List<KeyValuePair<string, int>> S5FlyerTips(SkinnedMeshRenderer body, string[] tokens)
        {
            var result = new List<KeyValuePair<string, int>>();
            Mesh mesh = body.sharedMesh; Vector3[] vertices = mesh.vertices; BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] bind = mesh.bindposes; Transform[] bones = body.bones;
            for (int b = 0; b < bones.Length; b++)
            {
                if (bones[b] == null || !tokens.Any(token => bones[b].name.IndexOf(token, StringComparison.Ordinal) >= 0)) continue;
                int left = -1, right = -1; float leftFar = 0, rightFar = 0;
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (weights[i].boneIndex0 != b || weights[i].weight0 < .99f) continue;
                    Vector3 local = bind[b].MultiplyPoint3x4(vertices[i]);
                    float far = local.magnitude;
                    if (local.x < 0 && far > leftFar) { leftFar = far; left = i; }
                    if (local.x >= 0 && far > rightFar) { rightFar = far; right = i; }
                }
                if (left >= 0) result.Add(new KeyValuePair<string, int>(bones[b].name + ":-x", left));
                if (right >= 0) result.Add(new KeyValuePair<string, int>(bones[b].name + ":+x", right));
            }
            return result;
        }

        private static JArray S5FV(Vector3 value)
        { return new JArray(Math.Round(value.x, 4), Math.Round(value.y, 4), Math.Round(value.z, 4)); }

        private IEnumerable<int> S5FlyerWindow(string name, UnitEntityData unit, UnitCommand command, Bounds frame, Vector3 bearing, int limit,
            SkinnedMeshRenderer body, List<KeyValuePair<string, int>> tips, JArray windows, Func<bool> finished = null)
        {
            var window = new JObject { ["name"] = name }; var samples = new JArray(); window["samples"] = samples;
            windows.Add(window);
            Func<bool> done = finished ?? (() => command == null || command.IsFinished);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            using (var clip = new R6Clip(_request.EvidenceDirectory, name, () => frame, bearing, Math.Max(frame.extents.magnitude, .9f)))
            {
                int after = 0;
                for (int count = 0; count < limit && after <= 20; count++)
                {
                    Transform root = unit.View.transform;
                    var sample = new JObject { ["t"] = Math.Round(Game.Instance.Player.GameTime.TotalSeconds, 4), ["frame"] = Time.frameCount,
                        ["root"] = S5FV(root.position), ["yaw"] = Math.Round(root.eulerAngles.y, 2),
                        ["speed"] = Math.Round(unit.View.MovementAgent == null ? 0f : unit.View.MovementAgent.Velocity.magnitude, 4) };
                    if (body != null && tips.Count > 0)
                    {
                        Mesh mesh = body.sharedMesh; Vector3[] vertices = mesh.vertices; BoneWeight[] weights = mesh.boneWeights;
                        Matrix4x4[] bind = mesh.bindposes; Transform[] bones = body.bones;
                        sample["tips"] = new JArray(tips.Select(tip => {
                            BoneWeight w = weights[tip.Value]; Vector3 v = vertices[tip.Value];
                            Vector3 world = (bones[w.boneIndex0].localToWorldMatrix * bind[w.boneIndex0]).MultiplyPoint3x4(v);
                            return S5FV(root.InverseTransformPoint(world));
                        }));
                    }
                    samples.Add(sample);
                    if (count % 2 == 0) clip.Shot(R6AnimationState(unit, command));
                    if (done()) after++;
                    yield return 0;
                }
                window["shots"] = clip.Count; window["outOfFrame"] = clip.OutOfFrame; window["clips"] = R6DistinctClips(clip.Rows);
            }
            window["wallSeconds"] = Math.Round(timer.Elapsed.TotalSeconds, 3);
        }
    }
}
