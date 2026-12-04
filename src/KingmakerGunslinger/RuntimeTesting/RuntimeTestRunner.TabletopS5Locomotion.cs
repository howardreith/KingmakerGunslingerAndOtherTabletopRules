using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    // Tabletop follow-up Sprint 5, VIS-07: Salamander, Viper and Constrictor
    // locomotion on their existing rigs. Each creature is cast through its
    // published spell (caster level 20), left to finish its native appearance,
    // and then filmed from one fixed camera per window while every Unity frame
    // records the tail/coil points, their floor and the body. The Salamander
    // is filmed twice on the same live view: with the released VIS-029 wave
    // (before) and with the trailing coil (after). Motion is commanded with
    // the brain inactive; mechanics readbacks show what the change preserves.
    // Raw samples only: the verdicts on skating, contact and seams come from
    // the offline analysis of these samples. Aesthetic approval is the owner's.
    internal sealed partial class RuntimeTestRunner
    {
        private static readonly string[] S5LocomotionKeys = { "salamander", "viper", "constrictor-snake" };
        private const int S5CoilSamples = 24;

        private IEnumerable<int> ReviewTabletopS5Locomotion(ExpandedSummoningCorrectionFixture fixture, string phase, Cleanup2NativeDefaultScope mode)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveLocomotionPhase ||
                fixture.Hostile == null || mode == null || !mode.Current || !Cleanup2NoNarrativeOverlay())
                throw new InvalidOperationException("Exact fresh outdoor locomotion fixture with the summoning module enabled required.");
            var record = new JObject { ["phase"] = phase, ["runId"] = _request.RunId, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["limits"] = "Summons are cast through the published spell as native commands (caster level 20) and finish their native appearance on their own. Motion is commanded (UnitMoveTo, UnitAttack) with the brain inactive; death is GameHelper.KillUnit. Each window has one fixed camera. Samples are raw world positions; skating, contact and seam verdicts are computed offline from them. Images are presentation evidence only; aesthetic approval is the owner's." };
            var owned = new List<UnitEntityData>();
            Vector3 centre = fixture.Caster.Position;
            UnitEntityData hostile = fixture.Hostile;
            Vector3 hostileHome = hostile.Position;
            int hostileHitPoints = hostile.Descriptor.Stats.HitPoints.BaseValue;
            hostile.Descriptor.Stats.HitPoints.BaseValue = 100000;
            int priorCapture = Time.captureFramerate;
            bool priorLegacy = SalamanderHumanVisualAttachment.LegacyGaitForReview;
            Func<Vector3, Vector3> ground = value => ObstacleAnalyzer.GetNearestNode(value).clampedPosition;
            try
            {
                PlaceExpandedSummoningUnit(hostile, ground(centre + Vector3.forward * 4f + Vector3.left * 2f));
                foreach (int step in R6Wait(10)) yield return step;
                Vector3 start = ground(hostile.Position + Vector3.left * 3f);
                Vector3 target = ground(start + Vector3.back * 4f);
                record["start"] = SurveyVector(start); record["target"] = SurveyVector(target);
                Time.captureFramerate = 30;
                foreach (string key in S5LocomotionKeys)
                {
                    string current = key;
                    foreach (int step in R6Cell("s5-" + current, () => S5LocomotionCell(fixture, current, start, target, hostile, owned, record))) yield return step;
                    SalamanderHumanVisualAttachment.LegacyGaitForReview = priorLegacy;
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
                SalamanderHumanVisualAttachment.LegacyGaitForReview = priorLegacy;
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
                bool restored = errors.Count == 0 && Time.captureFramerate == priorCapture && SalamanderHumanVisualAttachment.LegacyGaitForReview == priorLegacy;
                Sprint25Check("s5-locomotion-owned-state-restored", restored, new JObject { ["errors"] = errors },
                    "Commands, combat, positions, the hostile's hit points, the capture framerate and the review-only gait toggle restore.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
        }

        private IEnumerable<int> S5LocomotionCell(ExpandedSummoningCorrectionFixture fixture, string key, Vector3 start, Vector3 target,
            UnitEntityData hostile, List<UnitEntityData> owned, JObject record)
        {
            var row = new JObject(); record[key] = row;
            var cast = new JObject(); row["cast"] = cast;
            var spawned = new List<UnitEntityData>();
            foreach (int step in S7NaturalSummon(fixture, key, cast, spawned)) yield return step;
            UnitEntityData unit = spawned[0]; owned.Add(unit);
            Sprint28SetBrainActivePreservingActions(unit, false);
            DateTime appearDeadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < appearDeadline && S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
            cast["appearanceEndedNaturally"] = S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null;
            foreach (int step in R6Seconds(1f)) yield return step;
            DateTime settleDeadline = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < settleDeadline && S7MaxDissolve(unit) > .02f) yield return 0;
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            PlaceExpandedSummoningUnit(unit, start);
            foreach (int step in R6Wait(30)) yield return step;
            row["unit"] = unit.Blueprint.name;
            var salamander = unit.View.GetComponent<SalamanderHumanVisualAttachment>();
            var serpent = unit.View.GetComponent<SerpentineVisualAttachment>();
            SkinnedMeshRenderer body = salamander != null ? salamander.Body : serpent != null ? serpent.Body : null;
            row["attachment"] = salamander != null ? "salamander-human" : serpent != null ? "serpentine" : "none";
            row["bodyLive"] = salamander != null ? salamander.Live : serpent != null && body != null && body.enabled;
            int[] tracked = body == null ? new int[0] : S5TrackedVertices(body, salamander != null);
            row["trackedVertices"] = tracked.Length;
            row["mechanicsBefore"] = S5Mechanics(unit);
            string[] states = salamander != null ? new[] { "before", "after" } : new[] { "current" };
            foreach (string state in states)
            {
                SalamanderHumanVisualAttachment.LegacyGaitForReview = state == "before";
                var motion = new JObject(); row[state] = motion;
                foreach (int step in S5Motion(unit, hostile, key, state, start, target, salamander, body, tracked, state != "before", motion)) yield return step;
            }
            SalamanderHumanVisualAttachment.LegacyGaitForReview = false;
            if (salamander != null) row["gait"] = salamander.DescribeGait();
            row["mechanicsAfter"] = S5Mechanics(unit.Destroyed ? null : unit);
            JObject last = (JObject)row[states.Last()];
            bool moved = states.All(state => (float)row[state]["moveTravel"] > 2f && (float)row[state]["returnTravel"] > 2f);
            bool turned = states.All(state => (float)row[state]["turnDegrees"] > 45f);
            bool sampled = states.All(state => ((JArray)row[state]["windows"]).Count >= 5);
            bool attacked = states.All(state => (bool)row[state]["attackActed"]);
            bool died = last["death"] != null && (bool)last["death"]["dead"];
            Sprint25Check("s5-locomotion-" + key, (bool)cast["appearanceEndedNaturally"] && (bool)row["bodyLive"] && tracked.Length > 0 &&
                moved && turned && sampled && attacked && died, new JObject {
                    ["attachment"] = row["attachment"], ["tracked"] = tracked.Length, ["moved"] = moved, ["turned"] = turned,
                    ["sampled"] = sampled, ["attacked"] = attacked, ["died"] = died, ["gait"] = row["gait"] },
                "The published summon finishes its native appearance, keeps its owned body live, and in every filmed state completes idle, a 4 m move, a turn of more than 45 degrees, the return, a stop and an attack on the hostile, with every Unity frame of the moving windows sampled; the last state also records the native death.");
        }

        private static JObject S5Mechanics(UnitEntityData unit)
        {
            if (unit == null) return null;
            var weapon = unit.Body.PrimaryHand.MaybeWeapon;
            return new JObject { ["speedFeet"] = unit.Descriptor.Stats.Speed.ModifiedValue, ["corpulence"] = unit.View.Corpulence,
                ["size"] = unit.Descriptor.State.Size.ToString(), ["primaryWeapon"] = weapon == null ? null : weapon.Blueprint.name,
                ["primaryReachFeet"] = weapon == null ? (float?)null : weapon.AttackRange.Value };
        }

        // Tail-dominant vertices of the Salamander (weighted at least half to an
        // owned tail bone, which follow the 26 native drivers), or the
        // Hips_Joints-only ground coil of a snake; evenly thinned.
        private static int[] S5TrackedVertices(SkinnedMeshRenderer body, bool salamander)
        {
            BoneWeight[] weights = body.sharedMesh.boneWeights;
            Transform[] bones = body.bones;
            int hips = Array.FindIndex(bones, bone => bone != null && bone.name == "Hips_Joints");
            int[] all = Enumerable.Range(0, weights.Length).Where(index => salamander
                ? weights[index].boneIndex0 >= SalamanderHumanBindingPolicy.NativeNames.Length && weights[index].weight0 >= .5f
                : hips >= 0 && weights[index].boneIndex0 == hips && weights[index].weight0 >= .999f).ToArray();
            if (all.Length <= S5CoilSamples * 4) return all;
            Vector3[] rest = body.sharedMesh.vertices;
            // Prefer the lower half (the ground-contact side), then thin evenly.
            float median = all.Select(index => rest[index].y).OrderBy(value => value).ElementAt(all.Length / 2);
            int[] lower = all.Where(index => rest[index].y <= median).ToArray();
            return Enumerable.Range(0, S5CoilSamples * 4).Select(i => lower[i * lower.Length / (S5CoilSamples * 4)]).Distinct().ToArray();
        }

        private static Vector3 S5Skinned(SkinnedMeshRenderer body, Vector3[] vertices, BoneWeight[] weights, Matrix4x4[] skin, int index)
        {
            BoneWeight w = weights[index]; Vector3 v = vertices[index];
            return skin[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 + skin[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1 +
                skin[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 + skin[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
        }

        private static float? S5Floor(UnitEntityData unit, Vector3 point)
        {
            float? best = null;
            foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * 2f, Vector3.down, 100f, SalamanderHumanVisualAttachment.FloorMask))
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(unit.View.transform)) continue;
                if (!best.HasValue || hit.point.y > best.Value) best = hit.point.y;
            }
            return best;
        }

        private static JArray S5V(Vector3 value)
        { return new JArray(Math.Round(value.x, 4), Math.Round(value.y, 4), Math.Round(value.z, 4)); }

        private static JObject S5Sample(UnitEntityData unit, SalamanderHumanVisualAttachment salamander, SkinnedMeshRenderer body, int[] tracked)
        {
            var row = new JObject { ["t"] = Math.Round(Game.Instance.Player.GameTime.TotalSeconds, 4), ["frame"] = Time.frameCount,
                ["root"] = S5V(unit.View.transform.position), ["yaw"] = Math.Round(unit.View.transform.eulerAngles.y, 2),
                ["speed"] = Math.Round(unit.View.MovementAgent == null ? 0f : unit.View.MovementAgent.Velocity.magnitude, 4) };
            if (salamander != null)
            {
                Vector3[] points = salamander.TailWorldPoints();
                if (points != null)
                {
                    row["tail"] = new JArray(points.Select(S5V));
                    row["tailFloor"] = new JArray(points.Select(point => { float? floor = S5Floor(unit, point); return floor.HasValue ? (JToken)Math.Round(floor.Value, 4) : JValue.CreateNull(); }));
                }
                Transform pelvis = unit.View.transform.FindChildRecursive("Pelvis");
                if (pelvis != null) row["pelvis"] = S5V(pelvis.position);
            }
            if (body != null && tracked.Length > 0)
            {
                Vector3[] vertices = body.sharedMesh.vertices; BoneWeight[] weights = body.sharedMesh.boneWeights;
                Matrix4x4[] bind = body.sharedMesh.bindposes; Transform[] bones = body.bones;
                Matrix4x4[] skin = bones.Select((bone, index) => bone.localToWorldMatrix * bind[index]).ToArray();
                Vector3[] world = tracked.Select(index => S5Skinned(body, vertices, weights, skin, index)).ToArray();
                row["coil"] = new JArray(world.Select(S5V));
                int lowest = Enumerable.Range(0, world.Length).OrderBy(index => world[index].y).First();
                float? floor = S5Floor(unit, world[lowest]);
                row["lowestClearance"] = floor.HasValue ? (JToken)Math.Round(world[lowest].y - floor.Value, 4) : JValue.CreateNull();
            }
            return row;
        }

        // One filmed window: a fixed camera over the given area and every Unity
        // frame sampled until the command ends, then `settle` more frames.
        private IEnumerable<int> S5Window(string name, UnitEntityData unit, UnitCommand command, Bounds frame, Vector3 bearing, int limit, int settle,
            SalamanderHumanVisualAttachment salamander, SkinnedMeshRenderer body, int[] tracked, JArray windows, Func<bool> finished = null)
        {
            var window = new JObject { ["name"] = name }; var samples = new JArray(); window["samples"] = samples;
            windows.Add(window);
            Func<bool> done = finished ?? (() => command == null || command.IsFinished);
            using (var clip = new R6Clip(_request.EvidenceDirectory, name, () => frame, bearing, Math.Max(frame.extents.magnitude, .9f)))
            {
                int after = 0;
                for (int count = 0; count < limit && after <= settle; count++)
                {
                    samples.Add(S5Sample(unit, salamander, body, tracked));
                    if (count % 2 == 0) clip.Shot(R6AnimationState(unit, command));
                    if (done()) after++;
                    yield return 0;
                }
                window["shots"] = clip.Count; window["outOfFrame"] = clip.OutOfFrame; window["clips"] = R6DistinctClips(clip.Rows);
            }
        }

        private IEnumerable<int> S5Motion(UnitEntityData unit, UnitEntityData hostile, string key, string state, Vector3 start, Vector3 target,
            SalamanderHumanVisualAttachment salamander, SkinnedMeshRenderer body, int[] tracked, bool death, JObject row)
        {
            var windows = new JArray(); row["windows"] = windows;
            string prefix = "s5-" + key + "-" + state + "-";
            PlaceExpandedSummoningUnit(unit, start);
            foreach (int step in R6Wait(20)) yield return step;
            Vector3 bearing = Quaternion.Euler(0f, 30f, 0f) * new Vector3(.6f, .55f, -.58f).normalized;
            var area = new Bounds((start + target) / 2f + Vector3.up * .6f, new Vector3(5f, 1.5f, 5f));

            foreach (int step in S5Window(prefix + "idle", unit, null, area, bearing, 40, 0, salamander, body, tracked, windows, () => false)) yield return step;

            var move = new UnitMoveTo(target, .3f); move.Init(unit);
            Vector3 before = unit.Position;
            if (move.CanStart) unit.Commands.Run(move);
            foreach (int step in S5Window(prefix + "move", unit, move, area, bearing, 240, 24, salamander, body, tracked, windows)) yield return step;
            row["moveTravel"] = Vector3.Distance(before, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();

            float facingBefore = unit.Orientation;
            Vector3 side = Quaternion.Euler(0f, 100f, 0f) * unit.View.transform.forward;
            Vector3 turnTarget = ObstacleAnalyzer.GetNearestNode(unit.Position + side * 2.2f).clampedPosition;
            var turn = new UnitMoveTo(turnTarget, .3f); turn.Init(unit);
            if (turn.CanStart) unit.Commands.Run(turn);
            foreach (int step in S5Window(prefix + "turn", unit, turn, area, bearing, 200, 24, salamander, body, tracked, windows)) yield return step;
            row["turnDegrees"] = Mathf.Abs(Mathf.DeltaAngle(facingBefore, unit.Orientation));
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();

            Vector3 back = unit.Position;
            var home = new UnitMoveTo(start, .3f); home.Init(unit);
            if (home.CanStart) unit.Commands.Run(home);
            foreach (int step in S5Window(prefix + "return", unit, home, area, bearing, 260, 30, salamander, body, tracked, windows)) yield return step;
            row["returnTravel"] = Vector3.Distance(back, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();

            hostile.Descriptor.Damage = 0;
            int slapsBefore = salamander == null ? 0 : salamander.SlapsBlended;
            var attack = new UnitAttack(hostile);
            unit.Commands.Run(attack);
            var fight = new Bounds((unit.Position + hostile.Position) / 2f + Vector3.up * .6f, new Vector3(4f, 1.5f, 4f));
            foreach (int step in S5Window(prefix + "attack", unit, attack, fight, bearing, 260, 20, salamander, body, tracked, windows)) yield return step;
            row["attackActed"] = attack.IsActed; row["attackResult"] = attack.Result.ToString();
            row["slapsBlended"] = salamander == null ? 0 : salamander.SlapsBlended - slapsBefore;
            row["attackClips"] = ((JObject)windows.Last())["clips"];
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;

            if (!death) yield break;
            var dying = new JObject(); row["death"] = dying;
            Vector3 where = unit.Position;
            GameHelper.KillUnit(unit, hostile);
            var fall = new Bounds(where + Vector3.up * .6f, new Vector3(4f, 1.5f, 4f));
            foreach (int step in S5Window(prefix + "death", unit, null, fall, bearing, 90, 0, salamander, body, tracked, windows,
                () => false)) yield return step;
            dying["dead"] = unit.Descriptor.State.IsDead || unit.Destroyed;
        }
    }
}
