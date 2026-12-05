using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.Buffs;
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
            // The hostile's intake buffs and ability damage: anything a bite adds
            // (venom, Constitution damage) is removed after every creature.
            var hostileBuffs = new HashSet<Buff>(hostile.Descriptor.Buffs.Enumerable);
            var hostileAttributes = hostile.Descriptor.Stats.Attributes.ToDictionary(stat => stat.Type, stat => new[] { stat.Damage, stat.Drain });
            var hostileResets = new JArray(); record["hostileResets"] = hostileResets;
            int priorCapture = Time.captureFramerate;
            bool priorLegacy = SalamanderHumanVisualAttachment.LegacyGaitForReview;
            Func<Vector3, Vector3> ground = value => ObstacleAnalyzer.GetNearestNode(value).clampedPosition;
            var ledger = new S5SummonLedger(fixture.Caster);
            Func<bool> admitted = () => mode.Current && Cleanup2NoNarrativeOverlay();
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
                    foreach (int step in R6Cell("s5-" + current, () => S5LocomotionCell(fixture, current, start, target, hostile, owned, record, admitted))) yield return step;
                    SalamanderHumanVisualAttachment.LegacyGaitForReview = priorLegacy;
                    foreach (UnitEntityData unit in owned.Where(value => !value.Destroyed).ToArray())
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        DisposeExpandedSummoningUnits(fixture.Created, new[] { unit });
                    }
                    // Anything this cell's cast produced but did not register is retired
                    // now (attributable to the fixture's caster); others are left alone.
                    ledger.Settle(fixture, owned, "after-" + current);
                    hostileResets.Add(new JObject { ["after"] = current, ["reset"] = S5ResetHostile(hostile, hostileBuffs, hostileAttributes) });
                    foreach (int step in R6Wait(6)) yield return step;
                    if (!admitted()) throw new InvalidOperationException("The admitted Default context with no narrative overlay was lost; no further creature is cast.");
                }
                foreach (int step in S5AttributionControl(fixture, hostile, "viper", owned, record, ground(start + Vector3.right * 2f), admitted)) yield return step;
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
                restore("hostile", () => { if (!fixture.Hostile.Destroyed) { hostileResets.Add(new JObject { ["after"] = "final", ["reset"] = S5ResetHostile(fixture.Hostile, hostileBuffs, hostileAttributes) });
                    fixture.Hostile.Descriptor.Stats.HitPoints.BaseValue = hostileHitPoints; fixture.Hostile.Descriptor.Damage = 0; PlaceExpandedSummoningUnit(fixture.Hostile, hostileHome); } });
                restore("caster", () => PlaceExpandedSummoningUnit(fixture.Caster, centre));
                restore("summons", () => DisposeExpandedSummoningUnits(fixture.Created, owned.Where(value => !value.Destroyed).ToArray()));
                // Every mod summon created during the phase is settled by attribution:
                // own and attributable retired, foreign preserved, ambiguous recorded.
                restore("summon-ledger", () => ledger.Settle(fixture, owned, "final"));
                JObject summons = ledger.Summary(); record["summonLedger"] = summons;
                // Read the restored state back rather than trusting the attempts.
                UnitEntityData restoredHostile = fixture.Hostile, restoredCaster = fixture.Caster;
                var readback = new JObject {
                    ["hostileLive"] = restoredHostile != null && !restoredHostile.Destroyed,
                    ["hostileHitPoints"] = restoredHostile == null || restoredHostile.Destroyed ? (int?)null : restoredHostile.Descriptor.Stats.HitPoints.BaseValue,
                    ["hostileDamage"] = restoredHostile == null || restoredHostile.Destroyed ? (int?)null : restoredHostile.Descriptor.Damage,
                    ["hostileFromHome"] = restoredHostile == null || restoredHostile.Destroyed ? (float?)null : Vector3.Distance(restoredHostile.Position, hostileHome),
                    ["casterFromHome"] = restoredCaster == null || restoredCaster.Destroyed ? (float?)null : Vector3.Distance(restoredCaster.Position, centre),
                    ["ownedLeft"] = owned.Count(value => !value.Destroyed),
                    ["hostileAddedBuffs"] = restoredHostile == null || restoredHostile.Destroyed ? (int?)null : restoredHostile.Descriptor.Buffs.Enumerable.Count(buff => !hostileBuffs.Contains(buff)),
                    ["hostileAbilityDamageRestored"] = restoredHostile != null && !restoredHostile.Destroyed && restoredHostile.Descriptor.Stats.Attributes.All(stat =>
                        hostileAttributes.ContainsKey(stat.Type) && stat.Damage == hostileAttributes[stat.Type][0] && stat.Drain == hostileAttributes[stat.Type][1]) };
                record["readback"] = readback;
                bool readBack = (bool)readback["hostileLive"] && (int?)readback["hostileHitPoints"] == hostileHitPoints && (int?)readback["hostileDamage"] == 0 &&
                    (float?)readback["hostileFromHome"] < .5f && (float?)readback["casterFromHome"] < .5f && (int)readback["ownedLeft"] == 0 &&
                    (int?)readback["hostileAddedBuffs"] == 0 && (bool)readback["hostileAbilityDamageRestored"];
                bool restored = errors.Count == 0 && ledger.Holds && readBack && Time.captureFramerate == priorCapture &&
                    SalamanderHumanVisualAttachment.LegacyGaitForReview == priorLegacy;
                Sprint25Check("s5-locomotion-owned-state-restored", restored, new JObject { ["errors"] = errors, ["summonLedger"] = summons, ["readback"] = readback },
                    "Read back after cleanup: the hostile is live at home (within 0.5 m) with its hit points, no damage, no buff it did not have at intake and its intake ability damage and drain, the caster is home, every owned summon is destroyed, every summon the phase owns or can attribute to its caster is retired with none surviving, none is ambiguous, and another summoner's summons are left alone, and the capture framerate and the review-only gait toggle are restored.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
        }

        private IEnumerable<int> S5LocomotionCell(ExpandedSummoningCorrectionFixture fixture, string key, Vector3 start, Vector3 target,
            UnitEntityData hostile, List<UnitEntityData> owned, JObject record, Func<bool> admitted)
        {
            var row = new JObject(); record[key] = row;
            var cast = new JObject(); row["cast"] = cast;
            var spawned = new List<UnitEntityData>();
            foreach (int step in S5NaturalSummon(fixture, key, cast, spawned, admitted)) yield return step;
            UnitEntityData unit = spawned[0]; owned.Add(unit);
            Sprint28SetBrainActivePreservingActions(unit, false);
            // The native appearance must be seen running and then end on its own.
            cast["appearanceSeen"] = S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null;
            TimeSpan appearedAt = Game.Instance.Player.GameTime;
            DateTime appearDeadline = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < appearDeadline && S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) != null) yield return 0;
            cast["appearanceEndedAfterSeconds"] = Math.Round((Game.Instance.Player.GameTime - appearedAt).TotalSeconds, 2);
            cast["appearanceEndedNaturally"] = (bool)cast["appearanceSeen"] && S7Buff(unit, BlueprintRoot.Instance.SystemMechanics.SummonedUnitAppearBuff) == null;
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
                foreach (int step in S5Motion(unit, hostile, key, state, start, target, salamander, body, tracked, state != "before", motion, admitted)) yield return step;
            }
            SalamanderHumanVisualAttachment.LegacyGaitForReview = false;
            if (salamander != null) row["gait"] = salamander.DescribeGait();
            row["mechanicsAfter"] = S5Mechanics(unit.Destroyed ? null : unit);
            JObject last = (JObject)row[states.Last()];
            // Arrival, not distance covered (UnitMoveTo approaches to 0.3 m;
            // 0.75 m allows for the agent's stop and the node snap).
            bool moved = states.All(state => (float)row[state]["moveArrival"] <= .75f && (float)row[state]["returnArrival"] <= .75f);
            bool turned = states.All(state => (float)row[state]["turnDegrees"] > 45f);
            // Every frame of every window carries the full sample: the tail as
            // the driver applied it (Salamander) and the tracked coil vertices.
            bool sampled = states.All(state => ((JArray)row[state]["windows"]).Count >= 5 &&
                ((JArray)row[state]["windows"]).OfType<JObject>().All(window => (int)window["incompleteSamples"] == 0));
            bool attacked = states.All(state => (bool)row[state]["attackActed"]);
            // The trail state must blend the native tail slap in and complete it.
            // One slap seen through in order (blended in, past contact, ended, blended out).
            bool slapped = salamander == null || (int)row["after"]["slapsFullCycles"] >= 1;
            bool driven = salamander == null || !salamander.DriverStopped;
            // The trail state's straight reversal: out to the target and back home.
            // The reversal must actually retrace its outbound path, fold the laid
            // trail, and keep the applied tail within the fold bounds.
            JObject turnBack = salamander == null ? null : row["after"]["reversal"] as JObject;
            JObject trailWindows = salamander == null ? null : row["after"]["trailWindows"] as JObject;
            bool travelled = salamander == null || (trailWindows != null && trailWindows.Count == 3 && trailWindows.Properties().All(window =>
                (bool?)window.Value["complete"] == true && (float?)window.Value["worstSegment"] >= S5ReversalWorstSegment && (float?)window.Value["largestPointMove"] <= S5ReversalLargestMove));
            bool reversal = salamander == null || ((bool?)row["after"]["reversalCompleted"] == true &&
                (float?)row["after"]["reversalTurnArrival"] <= .75f && (float?)row["after"]["reversalArrival"] <= .75f &&
                (int)row["after"]["reversalFolds"] >= 1 && turnBack != null && (float?)turnBack["returnDeviation"] <= .75f &&
                (float?)turnBack["worstSegment"] >= S5ReversalWorstSegment && (float?)turnBack["largestPointMove"] <= S5ReversalLargestMove);
            bool died = last["death"] != null && (bool)last["death"]["dead"];
            Sprint25Check("s5-locomotion-" + key, (bool)cast["appearanceEndedNaturally"] && (bool)row["bodyLive"] && tracked.Length > 0 &&
                moved && turned && sampled && attacked && slapped && driven && travelled && reversal && died, new JObject {
                    ["attachment"] = row["attachment"], ["tracked"] = tracked.Length, ["moved"] = moved, ["turned"] = turned,
                    ["sampled"] = sampled, ["attacked"] = attacked, ["slapped"] = slapped, ["driverRunning"] = driven, ["trailWindows"] = travelled, ["reversal"] = reversal, ["died"] = died, ["gait"] = row["gait"] },
                "The published summon (the one unit of the fixture caster's cast, by its native summoner record) is seen in its native appearance, which ends on its own, and keeps its owned body live; in every filmed state it records idle, a 4 m move and the return each arriving within 0.75 m of its destination, a turn of more than 45 degrees, and an attack on the hostile that acted (command result recorded), with every Unity frame of every window carrying the full sample; the Salamander's trail state sees one slap through in order (blended in, past its contact time, ended and blended back out) and its tail driver never stops; the trail state also completes one straight reversal (out to the target and back home, each within 0.75 m, the return within 0.75 m of the outbound path) that folds the laid trail, with no applied tail segment shorter than 0.3 of its authored plan length and no tail point moving more than 0.3 m in one frame, and its move, turn and return windows meet the same two bounds; the last state records the native death.");
        }

        // Thresholds for the native straight reversal (see the C# cadence fixture).
        private const float S5ReversalWorstSegment = .3f, S5ReversalLargestMove = .3f;

        // From the applied tail of every reversal frame: the worst plan chord of a
        // segment over its authored plan length, the largest one-frame plan move
        // of any tail point (and per 10 cm of waist travel), and how far the
        // return leg's waist strays from the outbound leg's path.
        private static JObject S5ReversalMetrics(List<JObject> samples, int turnSample, float[] segments)
        {
            var result = new JObject { ["frames"] = samples.Count, ["turnSample"] = turnSample };
            bool reversal = turnSample >= 0;
            if (segments == null || samples.Count < 2 || (reversal && (turnSample <= 1 || turnSample >= samples.Count - 1))) { result["complete"] = false; return result; }
            Func<JToken, Vector2> plan = value => new Vector2((float)value[0], (float)value[2]);
            float worst = float.MaxValue, move = 0, per10 = 0; int worstFrame = -1, moveFrame = -1;
            for (int t = 0; t < samples.Count; t++)
            {
                var tail = (JArray)samples[t]["tail"];
                for (int i = 1; i < tail.Count; i++)
                {
                    float ratio = (plan(tail[i]) - plan(tail[i - 1])).magnitude / segments[i - 1];
                    if (ratio < worst) { worst = ratio; worstFrame = (int)samples[t]["frame"]; }
                }
                if (t == 0) continue;
                var last = (JArray)samples[t - 1]["tail"];
                float waist = (plan(tail[0]) - plan(last[0])).magnitude;
                for (int i = 0; i < tail.Count; i++)
                {
                    float step = (plan(tail[i]) - plan(last[i])).magnitude;
                    if (step > move) { move = step; moveFrame = (int)samples[t]["frame"]; }
                    if (waist >= .005f) per10 = Math.Max(per10, step * .1f / waist);
                }
            }
            var outbound = reversal ? samples.Take(turnSample).Select(sample => plan(sample["tail"][0])).ToList() : new List<Vector2>();
            float deviation = 0;
            foreach (JObject sample in reversal ? samples.Skip(turnSample) : Enumerable.Empty<JObject>())
            {
                Vector2 point = plan(sample["tail"][0]);
                float nearest = float.MaxValue;
                for (int i = 1; i < outbound.Count; i++)
                {
                    Vector2 a = outbound[i - 1], b = outbound[i], ab = b - a;
                    float u = ab.sqrMagnitude < 1e-8f ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
                    nearest = Math.Min(nearest, (a + ab * u - point).magnitude);
                }
                deviation = Math.Max(deviation, nearest);
            }
            result["complete"] = true; result["worstSegment"] = Math.Round(worst, 3); result["worstSegmentFrame"] = worstFrame;
            result["largestPointMove"] = Math.Round(move, 3); result["largestPointMoveFrame"] = moveFrame; result["largestMovePer10cm"] = Math.Round(per10, 3);
            if (reversal) result["returnDeviation"] = Math.Round(deviation, 3);
            return result;
        }

        private static JObject S5ResetHostile(UnitEntityData hostile, HashSet<Buff> intakeBuffs, Dictionary<StatType, int[]> intakeAttributes)
        {
            var removed = new JArray(); var restored = new JArray();
            foreach (Buff buff in hostile.Descriptor.Buffs.Enumerable.Where(buff => !intakeBuffs.Contains(buff)).ToArray()) { removed.Add(buff.Blueprint.name); buff.Remove(); }
            foreach (ModifiableValueAttributeStat stat in hostile.Descriptor.Stats.Attributes)
            {
                int[] intake;
                if (!intakeAttributes.TryGetValue(stat.Type, out intake)) continue;
                if (stat.Damage != intake[0] || stat.Drain != intake[1]) { restored.Add(stat.Type.ToString()); stat.Damage = intake[0]; stat.Drain = intake[1]; }
            }
            hostile.Descriptor.Damage = 0;
            return new JObject { ["removedBuffs"] = removed, ["restoredAttributes"] = restored };
        }

        private static JObject S5Mechanics(UnitEntityData unit)
        {
            if (unit == null) return null;
            var weapon = unit.Body.PrimaryHand.MaybeWeapon;
            return new JObject { ["speedFeet"] = unit.Descriptor.Stats.Speed.ModifiedValue, ["corpulence"] = unit.View.Corpulence,
                ["size"] = unit.Descriptor.State.Size.ToString(), ["primaryWeapon"] = weapon == null ? null : weapon.Blueprint.name,
                ["primaryReachFeet"] = weapon == null ? (float?)null : weapon.AttackRange.Value };
        }

        // Tail-dominant vertices of the Salamander (at least half their weight on
        // one of the owned tail bones the driver poses, found by name in the
        // renderer's own bone palette), or the Hips_Joints-only ground coil of a
        // snake; evenly thinned.
        private static int[] S5TrackedVertices(SkinnedMeshRenderer body, bool salamander)
        {
            BoneWeight[] weights = body.sharedMesh.boneWeights;
            Transform[] bones = body.bones;
            var tailBones = new HashSet<int>(Enumerable.Range(0, bones.Length).Where(index => bones[index] != null &&
                SalamanderTailAnimationPolicy.TailNames.Contains(bones[index].name)));
            int hips = Array.FindIndex(bones, bone => bone != null && bone.name == "Hips_Joints");
            int[] all = Enumerable.Range(0, weights.Length).Where(index => salamander
                ? tailBones.Contains(weights[index].boneIndex0) && weights[index].weight0 >= .5f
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
                // The tail as the driver's last LateUpdate posed it (what the camera
                // rendered); this observer runs in Update, before this frame's pose.
                Vector3[] points = salamander.AppliedTailWorld();
                row["appliedFrame"] = salamander.AppliedFrame;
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
                // The smallest clearance over every tracked vertex, each against the
                // floor directly under it (the lowest vertex in world height is not
                // the closest to the ground on a slope).
                float best = float.MaxValue; int nearest = -1, floors = 0;
                for (int index = 0; index < world.Length; index++)
                {
                    float? floor = S5Floor(unit, world[index]);
                    if (floor.HasValue) floors++;
                    if (floor.HasValue && world[index].y - floor.Value < best) { best = world[index].y - floor.Value; nearest = index; }
                }
                row["coilFloors"] = floors;
                row["lowestClearance"] = nearest < 0 ? JValue.CreateNull() : (JToken)Math.Round(best, 4);
                row["lowestClearanceVertex"] = nearest;
            }
            return row;
        }

        // One filmed window: a fixed camera over the given area and every Unity
        // frame sampled until the command ends, then `settle` more frames.
        private IEnumerable<int> S5Window(string name, UnitEntityData unit, UnitCommand command, Bounds frame, Vector3 bearing, int limit, int settle,
            SalamanderHumanVisualAttachment salamander, SkinnedMeshRenderer body, int[] tracked, JArray windows, Func<bool> admitted, Func<bool> finished = null)
        {
            if (!admitted()) throw new InvalidOperationException("The admitted Default context with no narrative overlay was lost before window " + name + ".");
            var window = new JObject { ["name"] = name }; var samples = new JArray(); window["samples"] = samples;
            windows.Add(window);
            Func<bool> done = finished ?? (() => command == null || command.IsFinished);
            using (var clip = new R6Clip(_request.EvidenceDirectory, name, () => frame, bearing, Math.Max(frame.extents.magnitude, .9f)))
            {
                int after = 0;
                int incomplete = 0;
                for (int count = 0; count < limit && after <= settle; count++)
                {
                    if (!admitted()) { window["admittedLostAtSample"] = count; break; }
                    JObject sample = S5Sample(unit, salamander, body, tracked);
                    // Complete: the tail as posed by the previous LateUpdate (not a stale
                    // pose), a floor under every tail point, and a floor under every
                    // tracked vertex.
                    bool tailFresh = salamander == null || ((int?)sample["appliedFrame"] >= (int)sample["frame"] - 1 && sample["tail"] != null &&
                        sample["tailFloor"] != null && ((JArray)sample["tailFloor"]).All(value => value.Type != JTokenType.Null));
                    bool coilFull = tracked.Length == 0 || (sample["coil"] != null && (int?)sample["coilFloors"] == tracked.Length);
                    if (!tailFresh || !coilFull) incomplete++;
                    samples.Add(sample);
                    if (count % 2 == 0) clip.Shot(R6AnimationState(unit, command));
                    if (done()) after++;
                    yield return 0;
                }
                window["shots"] = clip.Count; window["outOfFrame"] = clip.OutOfFrame; window["clips"] = R6DistinctClips(clip.Rows);
                window["incompleteSamples"] = incomplete;
            }
            if (window["admittedLostAtSample"] != null)
                throw new InvalidOperationException("The admitted Default context with no narrative overlay was lost during window " + name + ".");
        }

        private IEnumerable<int> S5Motion(UnitEntityData unit, UnitEntityData hostile, string key, string state, Vector3 start, Vector3 target,
            SalamanderHumanVisualAttachment salamander, SkinnedMeshRenderer body, int[] tracked, bool death, JObject row, Func<bool> admitted)
        {
            var windows = new JArray(); row["windows"] = windows;
            string prefix = "s5-" + key + "-" + state + "-";
            PlaceExpandedSummoningUnit(unit, start);
            // Every state starts from the same place and the same facing (toward
            // the move target), so the matched windows compare like with like.
            Vector3 heading = target - start; heading.y = 0;
            unit.Orientation = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
            foreach (int step in R6Wait(20)) yield return step;
            row["startFacing"] = unit.Orientation;
            Vector3 bearing = Quaternion.Euler(0f, 30f, 0f) * new Vector3(.6f, .55f, -.58f).normalized;
            var area = new Bounds((start + target) / 2f + Vector3.up * .6f, new Vector3(5f, 1.5f, 5f));

            foreach (int step in S5Window(prefix + "idle", unit, null, area, bearing, 40, 0, salamander, body, tracked, windows, admitted, () => false)) yield return step;

            var move = new UnitMoveTo(target, .3f); move.Init(unit);
            Vector3 before = unit.Position;
            S5Admit(admitted, prefix + "move");
            if (move.CanStart) unit.Commands.Run(move);
            foreach (int step in S5Window(prefix + "move", unit, move, area, bearing, 240, 24, salamander, body, tracked, windows, admitted)) yield return step;
            row["moveTravel"] = Vector3.Distance(before, unit.Position);
            row["moveArrival"] = Vector3.Distance(target, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();

            float facingBefore = unit.Orientation;
            Vector3 side = Quaternion.Euler(0f, 100f, 0f) * unit.View.transform.forward;
            Vector3 turnTarget = ObstacleAnalyzer.GetNearestNode(unit.Position + side * 2.2f).clampedPosition;
            var turn = new UnitMoveTo(turnTarget, .3f); turn.Init(unit);
            S5Admit(admitted, prefix + "turn");
            if (turn.CanStart) unit.Commands.Run(turn);
            foreach (int step in S5Window(prefix + "turn", unit, turn, area, bearing, 200, 24, salamander, body, tracked, windows, admitted)) yield return step;
            row["turnDegrees"] = Mathf.Abs(Mathf.DeltaAngle(facingBefore, unit.Orientation));
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();

            Vector3 back = unit.Position;
            var home = new UnitMoveTo(start, .3f); home.Init(unit);
            S5Admit(admitted, prefix + "return");
            if (home.CanStart) unit.Commands.Run(home);
            foreach (int step in S5Window(prefix + "return", unit, home, area, bearing, 260, 30, salamander, body, tracked, windows, admitted)) yield return step;
            row["returnTravel"] = Vector3.Distance(back, unit.Position);
            row["returnArrival"] = Vector3.Distance(start, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            if (salamander != null && state == "after")
            {
                // The ordinary travel windows of the trail state, measured like the reversal.
                var trail = new JObject(); row["trailWindows"] = trail;
                float[] segments = salamander.RestPlanSegments();
                foreach (JObject window in windows.OfType<JObject>().Where(window => new[] { "move", "turn", "return" }.Any(suffix => ((string)window["name"]).EndsWith("-" + suffix))))
                    trail[((string)window["name"]).Substring(((string)window["name"]).LastIndexOf('-') + 1)] =
                        S5ReversalMetrics(((JArray)window["samples"]).OfType<JObject>().ToList(), -1, segments);
            }

            if (salamander != null && state == "after")
            {
                // One straight reversal at normal speed: out to the target and, the
                // moment it arrives, straight back over its own trail.
                foreach (int step in R6Wait(8)) yield return step;
                int foldsBefore = salamander.TrailFolds;
                int turnSample = -1;
                var outward = new UnitMoveTo(target, .3f); outward.Init(unit);
                UnitMoveTo backward = null;
                S5Admit(admitted, prefix + "reversal");
                if (outward.CanStart) unit.Commands.Run(outward);
                Func<bool> reversed = () =>
                {
                    if (backward == null && outward.IsFinished)
                    {
                        row["reversalTurnArrival"] = Vector3.Distance(target, unit.Position);
                        if (!admitted()) return true;
                        turnSample = ((JArray)((JObject)windows.Last())["samples"]).Count;
                        backward = new UnitMoveTo(start, .3f); backward.Init(unit);
                        if (backward.CanStart) unit.Commands.Run(backward);
                    }
                    return backward != null && backward.IsFinished;
                };
                foreach (int step in S5Window(prefix + "reversal", unit, outward, area, bearing, 520, 24, salamander, body, tracked, windows, admitted, reversed)) yield return step;
                row["reversalArrival"] = Vector3.Distance(start, unit.Position);
                row["reversalCompleted"] = backward != null && backward.IsFinished;
                row["reversalFolds"] = salamander.TrailFolds - foldsBefore;
                row["reversal"] = S5ReversalMetrics(((JArray)((JObject)windows.Last())["samples"]).OfType<JObject>().ToList(), turnSample, salamander.RestPlanSegments());
                unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            }

            hostile.Descriptor.Damage = 0;
            int slapsBefore = salamander == null ? 0 : salamander.SlapsBlended;
            int completedBefore = salamander == null ? 0 : salamander.SlapsCompleted;
            int cyclesBefore = salamander == null ? 0 : salamander.SlapsFullCycles;
            int blendedOutBefore = salamander == null ? 0 : salamander.SlapsBlendedOut;
            var attack = new UnitAttack(hostile);
            S5Admit(admitted, prefix + "attack");
            unit.Commands.Run(attack);
            var fight = new Bounds((unit.Position + hostile.Position) / 2f + Vector3.up * .6f, new Vector3(4f, 1.5f, 4f));
            foreach (int step in S5Window(prefix + "attack", unit, attack, fight, bearing, 260, 20, salamander, body, tracked, windows, admitted)) yield return step;
            row["attackActed"] = attack.IsActed; row["attackResult"] = attack.Result.ToString();
            row["slapsBlended"] = salamander == null ? 0 : salamander.SlapsBlended - slapsBefore;
            row["slapsCompleted"] = salamander == null ? 0 : salamander.SlapsCompleted - completedBefore;
            row["slapsBlendedOut"] = salamander == null ? 0 : salamander.SlapsBlendedOut - blendedOutBefore;
            row["slapsFullCycles"] = salamander == null ? 0 : salamander.SlapsFullCycles - cyclesBefore;
            row["attackClips"] = ((JObject)windows.Last())["clips"];
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;

            if (!death) yield break;
            var dying = new JObject(); row["death"] = dying;
            Vector3 where = unit.Position;
            S5Admit(admitted, prefix + "death");
            GameHelper.KillUnit(unit, hostile);
            var fall = new Bounds(where + Vector3.up * .6f, new Vector3(4f, 1.5f, 4f));
            foreach (int step in S5Window(prefix + "death", unit, null, fall, bearing, 90, 0, salamander, body, tracked, windows, admitted,
                () => false)) yield return step;
            dying["dead"] = unit.Descriptor.State.IsDead || unit.Destroyed;
        }
    }
}
