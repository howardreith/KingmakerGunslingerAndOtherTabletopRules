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
using KingmakerGunslinger.Summoning;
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
        // Key, tip bone tokens, and the body anchor bone the tips are also
        // expressed against (so body bob, lunge and turning are separated from
        // the appendage's own articulation).
        private static readonly Tuple<string, string[], string>[] S5FlyerSubjects =
        {
            Tuple.Create("vrock", new[] { "Torso_Upper" }, "Torso_Lower"),
            Tuple.Create("kyton-chain-devil", new[] { "L_Palm", "R_Palm" }, "Torso_Upper"),
            Tuple.Create("nalfeshnee", new[] { "Torso_Upper" }, "Torso_Lower"),
            Tuple.Create("pteranodon", new[] { "Feather", "Palm" }, "UpperTorso"),
            Tuple.Create("dire-bat", new[] { "Feather", "Palm" }, "UpperTorso"),
            Tuple.Create("stirge", new[] { "Palm" }, "UpperTorso"),
            Tuple.Create("griffon", new[] { "wing" }, "Torso_Upper"),
            Tuple.Create("fire-beetle", new[] { "Leg3" }, "UpperTorso"),
        };

        private IEnumerable<int> ReviewTabletopS5Flyers(ExpandedSummoningCorrectionFixture fixture, string phase, Cleanup2NativeDefaultScope mode)
        {
            if (!IsSprint32Review || !_request.ExitAfterCompletion || !ReferenceEquals(fixture, _sprint25Fixture) ||
                fixture?.Scene == null || fixture.Caster == null || !_context.FeatureModules.Active.ExpandedSummoning ||
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39TabletopFiveFlyersPhase ||
                fixture.Hostile == null || mode == null || !mode.Current || !Cleanup2NoNarrativeOverlay())
                throw new InvalidOperationException("Exact fresh outdoor flyer fixture with the summoning module enabled required.");
            var record = new JObject { ["phase"] = phase, ["runId"] = _request.RunId, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["limits"] = "Published spells (caster level 20), native appearance, brains inactive, commanded UnitMoveTo/UnitAttack. Fixed camera per window; 30 game fps capture, every second frame a shot, so clips encoded at 15 fps run at normal speed. Appendage tips are skinned from the live mesh (including any owned per-frame deformation) and expressed, by rotation and translation only (world metres), in the unit root's frame, in the body anchor bone's frame and in the tip's own skinning bone's frame. wallSeconds is capture throughput (sampling, mesh reads, shots and JPEG writes), not game frame time. Images are presentation evidence; aesthetic approval is the owner's." };
            var owned = new List<UnitEntityData>();
            Vector3 centre = fixture.Caster.Position;
            UnitEntityData hostile = fixture.Hostile;
            Vector3 hostileHome = hostile.Position;
            int hostileHitPoints = hostile.Descriptor.Stats.HitPoints.BaseValue;
            hostile.Descriptor.Stats.HitPoints.BaseValue = 100000;
            int priorCapture = Time.captureFramerate;
            Func<Vector3, Vector3> ground = value => ObstacleAnalyzer.GetNearestNode(value).clampedPosition;
            var ledger = new S5SummonLedger(fixture.Caster);
            // Native Default, no narrative overlay, no desktop modal, no ability selected.
            Func<bool> admitted = S5Admission(() => mode.Current && Cleanup2NoNarrativeOverlay());
            // The hostile's intake buffs and ability damage, restored after every subject.
            var hostileIntake = new S5HostileIntake(hostile);
            var hostileResets = new JArray(); record["hostileResets"] = hostileResets;
            try
            {
                S5Admit(admitted, "placing the hostile");
                PlaceExpandedSummoningUnit(hostile, ground(centre + Vector3.forward * 5f + Vector3.left * 2f));
                foreach (int step in R6Wait(10)) yield return step;
                Vector3 start = ground(hostile.Position + Vector3.left * 3.5f);
                Vector3 target = ground(start + Vector3.back * 5f);
                record["start"] = SurveyVector(start); record["target"] = SurveyVector(target);
                Time.captureFramerate = 30;
                foreach (var subject in S5FlyerSubjects)
                {
                    var current = subject;
                    foreach (int step in R6Cell("s5f-" + current.Item1, () => S5FlyerCell(fixture, current.Item1, current.Item2, current.Item3, start, target, hostile, owned, record, admitted))) yield return step;
                    // A cast that spawned its creature and then failed its own checks
                    // never reached the owned list: retire what is attributable to the
                    // fixture's caster now, before the next subject is cast; another
                    // summoner's units are left alone.
                    // Retirement goes only through the ledger (the subject by its summoner
                    // record; a unit whose summoner cannot be established is recorded and left).
                    foreach (UnitEntityData unit in owned.Where(value => !value.Destroyed).ToArray())
                    { unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue(); }
                    ledger.Settle(fixture, owned, "after-" + current.Item1);
                    // Reset, then read back: the next subject meets the intake hostile.
                    JObject reset = hostileIntake.Reset(), afterReset = hostileIntake.Readback();
                    hostileResets.Add(new JObject { ["after"] = current.Item1, ["reset"] = reset, ["readback"] = afterReset });
                    if (!(bool)afterReset["holds"]) throw new InvalidOperationException("The hostile did not return to its intake state after " + current.Item1 + ".");
                    foreach (int step in R6Wait(6)) yield return step;
                    if (!admitted()) throw new InvalidOperationException("The admitted context was lost; no further subject is cast.");
                }
            }
            finally
            {
                Time.captureFramerate = priorCapture;
                var errors = new JArray();
                // Nothing of another world is touched (another area, or the same map reloaded).
                bool sameWorld = ledger.SameWorld;
                if (!sameWorld) errors.Add("world:changed");
                Action<string, Action> restore = (name, action) => { if (!sameWorld) return; try { action(); } catch (Exception error) { errors.Add(name + ":" + error.Message); } };
                restore("combat", () => {
                    foreach (UnitEntityData unit in owned.Concat(new[] { fixture.Hostile, fixture.Caster }).Where(value => value != null && !value.Destroyed))
                    {
                        unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
                        if (unit.CombatState.IsInCombat) unit.CombatState.LeaveCombat();
                    }
                });
                restore("hostile", () => { if (!fixture.Hostile.Destroyed) { hostileResets.Add(new JObject { ["after"] = "final", ["reset"] = hostileIntake.Reset() });
                    fixture.Hostile.Descriptor.Stats.HitPoints.BaseValue = hostileHitPoints; fixture.Hostile.Descriptor.Damage = 0; PlaceExpandedSummoningUnit(fixture.Hostile, hostileHome); } });
                restore("caster", () => PlaceExpandedSummoningUnit(fixture.Caster, centre));
                restore("summon-ledger", () => ledger.Settle(fixture, owned, "final"));
                JObject summons = ledger.Summary(); record["summonLedger"] = summons;
                JObject hostileState = hostileIntake.Readback();
                var readback = new JObject {
                    ["hostile"] = hostileState,
                    ["hostileHitPoints"] = fixture.Hostile == null || fixture.Hostile.Destroyed ? (int?)null : fixture.Hostile.Descriptor.Stats.HitPoints.BaseValue,
                    ["hostileFromHome"] = fixture.Hostile == null || fixture.Hostile.Destroyed ? (float?)null : Vector3.Distance(fixture.Hostile.Position, hostileHome),
                    ["casterFromHome"] = fixture.Caster == null || fixture.Caster.Destroyed ? (float?)null : Vector3.Distance(fixture.Caster.Position, centre),
                    ["ownedLeft"] = owned.Count(value => !value.Destroyed) };
                record["readback"] = readback;
                bool readBack = (bool)hostileState["holds"] && (int?)readback["hostileHitPoints"] == hostileHitPoints &&
                    (float?)readback["hostileFromHome"] < .5f && (float?)readback["casterFromHome"] < .5f && (int)readback["ownedLeft"] == 0;
                Sprint25Check("s5-flyers-owned-state-restored", errors.Count == 0 && ledger.Holds && readBack && Time.captureFramerate == priorCapture,
                    new JObject { ["errors"] = errors, ["summonLedger"] = summons, ["readback"] = readback },
                    "Read back after every subject (alive, no damage, exactly its intake buffs, its intake ability damage and drain) and after cleanup, in the world the phase started in, also at home (within 0.5 m) with its intake hit points, the caster is home, every owned summon is destroyed, every summon the phase owns or can attribute to its caster is retired after each cell and at the end with none surviving, none is ambiguous, and another summoner's summons are left alone, and the capture framerate is restored.");
                record["restoreErrors"] = errors;
                RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, phase + ".json"), record.ToString(Formatting.Indented));
            }
        }

        private IEnumerable<int> S5FlyerCell(ExpandedSummoningCorrectionFixture fixture, string key, string[] boneTokens, string anchorName, Vector3 start, Vector3 target,
            UnitEntityData hostile, List<UnitEntityData> owned, JObject record, Func<bool> admitted)
        {
            var row = new JObject(); record[key] = row;
            var cast = new JObject(); row["cast"] = cast;
            var spawned = new List<UnitEntityData>();
            foreach (int step in S5NaturalSummon(fixture, key, cast, spawned, admitted)) yield return step;
            UnitEntityData unit = spawned[0]; owned.Add(unit);
            Sprint28SetBrainActivePreservingActions(unit, false);
            // The native appearance seen running and expiring on its own (within 0.25 s
            // of the buff's end time); the dissolve settled on a drawn body.
            foreach (int step in S5AwaitAppearance(unit, cast)) yield return step;
            S5Admit(admitted, "placing " + key);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            PlaceExpandedSummoningUnit(unit, start);
            foreach (int step in R6Wait(30)) yield return step;
            row["unit"] = unit.Blueprint.name;
            SkinnedMeshRenderer body = unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(false)
                .Where(value => value.enabled && value.sharedMesh != null).OrderByDescending(value => value.sharedMesh.vertexCount).FirstOrDefault();
            var tips = body == null ? new List<KeyValuePair<string, int>>() : S5FlyerTips(body, boneTokens);
            Transform anchor = body == null ? null : body.bones.FirstOrDefault(bone => bone != null && bone.name == anchorName);
            row["body"] = body == null ? null : body.name; row["bodyVertices"] = body == null ? 0 : body.sharedMesh.vertexCount;
            row["bones"] = body == null ? null : new JArray(body.bones.Where(bone => bone != null).Select(bone => bone.name));
            row["anchor"] = anchor == null ? null : anchor.name;
            row["rootScale"] = S5FV(unit.View.transform.lossyScale);
            row["tips"] = new JArray(tips.Select(tip => tip.Key));
            var windows = new JArray(); row["windows"] = windows;
            string prefix = "s5f-" + key + "-";
            Vector3 bearing = Quaternion.Euler(0f, 30f, 0f) * new Vector3(.6f, .55f, -.58f).normalized;
            var area = new Bounds((start + target) / 2f + Vector3.up * 1.2f, new Vector3(6f, 3f, 6f));
            foreach (int step in S5FlyerWindow(prefix + "idle", unit, null, area, bearing, 60, body, anchor, tips, windows, admitted, () => false)) yield return step;
            var move = new UnitMoveTo(target, .3f); move.Init(unit);
            Vector3 before = unit.Position;
            S5Admit(admitted, prefix + "move");
            if (move.CanStart) unit.Commands.Run(move);
            foreach (int step in S5FlyerWindow(prefix + "move", unit, move, area, bearing, 240, body, anchor, tips, windows, admitted)) yield return step;
            row["moveTravel"] = Vector3.Distance(before, unit.Position);
            row["moveArrival"] = Vector3.Distance(target, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            float facing = unit.Orientation;
            Vector3 side = Quaternion.Euler(0f, 100f, 0f) * unit.View.transform.forward;
            var turn = new UnitMoveTo(ObstacleAnalyzer.GetNearestNode(unit.Position + side * 2.5f).clampedPosition, .3f); turn.Init(unit);
            S5Admit(admitted, prefix + "turn");
            if (turn.CanStart) unit.Commands.Run(turn);
            foreach (int step in S5FlyerWindow(prefix + "turn", unit, turn, area, bearing, 200, body, anchor, tips, windows, admitted)) yield return step;
            row["turnDegrees"] = Mathf.Abs(Mathf.DeltaAngle(facing, unit.Orientation));
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            Vector3 back = unit.Position;
            var home = new UnitMoveTo(start, .3f); home.Init(unit);
            S5Admit(admitted, prefix + "return");
            if (home.CanStart) unit.Commands.Run(home);
            foreach (int step in S5FlyerWindow(prefix + "return", unit, home, area, bearing, 260, body, anchor, tips, windows, admitted)) yield return step;
            row["returnTravel"] = Vector3.Distance(back, unit.Position);
            row["returnArrival"] = Vector3.Distance(start, unit.Position);
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;
            var attack = new UnitAttack(hostile);
            S5Admit(admitted, prefix + "attack");
            unit.Commands.Run(attack);
            var fight = new Bounds((unit.Position + hostile.Position) / 2f + Vector3.up * 1.2f, new Vector3(5f, 3f, 5f));
            bool retargeted = false, hostileDied = false;
            Func<bool> attackDone = () =>
            {
                if (!ReferenceEquals(attack.Target, hostile)) retargeted = true;
                if (hostile.Descriptor.State.IsDead) hostileDied = true;
                return attack.IsFinished;
            };
            foreach (int step in S5FlyerWindow(prefix + "attack", unit, attack, fight, bearing, 260, body, anchor, tips, windows, admitted, attackDone)) yield return step;
            row["attackActed"] = attack.IsActed; row["attackResult"] = attack.Result.ToString();
            // The attack stayed on the designated hostile, which stayed alive.
            row["attackRetargeted"] = retargeted;
            row["attackHostileDied"] = hostileDied;
            row["attackOnHostile"] = !retargeted && !hostileDied && ReferenceEquals(attack.Target, hostile) && !hostile.Descriptor.State.IsDead;
            row["attackClips"] = ((JObject)windows.Last())["clips"];
            unit.Commands.InterruptAll(command => true); unit.Commands.RemoveFinishedAndUpdateQueue();
            hostile.Descriptor.Damage = 0;
            // Arrival, not distance covered: UnitMoveTo approaches to 0.3 m, so
            // 0.75 m allows for the agent's stopping and the node snap.
            // The outbound move must really cover most of its 5 m (a destination
            // snapped onto the start cannot pass by arrival alone).
            row["moveCommanded"] = Vector3.Distance(start, target);
            bool moved = (float)row["moveArrival"] <= .75f && (float)row["returnArrival"] <= .75f && (float)row["moveTravel"] >= 3.5f && (float)row["returnTravel"] >= 3.5f;
            bool complete = windows.Count == 5 && windows.OfType<JObject>().All(window => (int)window["incompleteSamples"] == 0 && ((JArray)window["samples"]).Count > 0 &&
                (int)window["frameGaps"] == 0 && (bool)window["clockAdvanced"]);
            Sprint25Check("s5-flyers-" + key, (bool)cast["appearanceEndedNaturally"] && (bool)cast["dissolveSettled"] && (bool)row["attackOnHostile"] && body != null && tips.Count > 0 && anchor != null && moved && complete &&
                (float)row["turnDegrees"] > 45f && (bool)row["attackActed"],
                new JObject { ["appearanceSeen"] = cast["appearanceSeen"], ["tips"] = tips.Count, ["anchor"] = row["anchor"], ["moved"] = moved, ["moveTravel"] = row["moveTravel"], ["returnTravel"] = row["returnTravel"], ["completeSamples"] = complete, ["moveArrival"] = row["moveArrival"], ["returnArrival"] = row["returnArrival"],
                    ["turnDegrees"] = row["turnDegrees"], ["attackActed"] = row["attackActed"], ["attackResult"] = row["attackResult"], ["attackClips"] = row["attackClips"] },
                "The published summon (the one unit of the fixture caster's cast, by its native summoner record) is seen in its native appearance, which is gone within 0.25 s of the buff's own end time, and its material dissolve value settles on a drawn body; from fixed cameras it records idle, a 5 m move and the return each covering at least 3.5 m and arriving within 0.75 m of its destination, a turn of more than 45 degrees and an attack that acted and stayed on the designated hostile, alive, in every frame (its command result is recorded, not required), with every consecutive Unity frame of all five windows, the game clock advancing at every frame, carrying every tip in all three frames from the enabled body (renderer enabled and active in the hierarchy).");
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

        // A point in a transform's frame by rotation and translation only, so
        // the result is in world metres whatever the transform's scale.
        private static Vector3 S5FlyerLocal(Transform frame, Vector3 world)
        { return Quaternion.Inverse(frame.rotation) * (world - frame.position); }

        private IEnumerable<int> S5FlyerWindow(string name, UnitEntityData unit, UnitCommand command, Bounds frame, Vector3 bearing, int limit,
            SkinnedMeshRenderer body, Transform anchor, List<KeyValuePair<string, int>> tips, JArray windows, Func<bool> admitted, Func<bool> finished = null)
        {
            if (!admitted()) throw new InvalidOperationException("The admitted Default context with no narrative overlay was lost before window " + name + ".");
            var window = new JObject { ["name"] = name }; var samples = new JArray(); window["samples"] = samples;
            windows.Add(window);
            Func<bool> done = finished ?? (() => command == null || command.IsFinished);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            using (var clip = new R6Clip(_request.EvidenceDirectory, name, () => frame, bearing, Math.Max(frame.extents.magnitude, .9f)))
            {
                int after = 0, sampledFrames = 0, completeFrames = 0, gaps = 0, previousFrame = -1;
                double firstTime = double.NaN, lastTime = double.NaN;
                for (int count = 0; count < limit && after <= 20; count++)
                {
                    if (!admitted()) { window["admittedLostAtSample"] = count; break; }
                    sampledFrames++;
                    Transform root = unit.View.transform;
                    var sample = new JObject { ["t"] = Math.Round(Game.Instance.Player.GameTime.TotalSeconds, 4), ["frame"] = Time.frameCount,
                        ["root"] = S5FV(root.position), ["yaw"] = Math.Round(root.eulerAngles.y, 2),
                        ["speed"] = Math.Round(unit.View.MovementAgent == null ? 0f : unit.View.MovementAgent.Velocity.magnitude, 4) };
                    if (body != null && tips.Count > 0)
                    {
                        Mesh mesh = body.sharedMesh; Vector3[] vertices = mesh.vertices; BoneWeight[] weights = mesh.boneWeights;
                        Matrix4x4[] bind = mesh.bindposes; Transform[] bones = body.bones;
                        var inRoot = new JArray(); var inAnchor = new JArray(); var inOwn = new JArray();
                        foreach (var tip in tips)
                        {
                            BoneWeight w = weights[tip.Value]; Vector3 v = vertices[tip.Value];
                            Transform own = bones[w.boneIndex0];
                            Vector3 world = (own.localToWorldMatrix * bind[w.boneIndex0]).MultiplyPoint3x4(v);
                            inRoot.Add(S5FV(S5FlyerLocal(root, world)));
                            inAnchor.Add(anchor == null ? null : S5FV(S5FlyerLocal(anchor, world)));
                            inOwn.Add(S5FV(S5FlyerLocal(own, world)));
                        }
                        sample["tips"] = inRoot; sample["tipsInAnchor"] = inAnchor; sample["tipsInOwnBone"] = inOwn;
                        if (anchor != null && body.enabled && body.gameObject.activeInHierarchy) completeFrames++;
                    }
                    // Every Unity frame, with the game clock advancing.
                    if (previousFrame >= 0 && Time.frameCount != previousFrame + 1) gaps++;
                    previousFrame = Time.frameCount;
                    double now = (double)sample["t"];
                    if (double.IsNaN(firstTime)) firstTime = now;
                    if (!double.IsNaN(lastTime) && now <= lastTime) gaps++;
                    lastTime = now;
                    samples.Add(sample);
                    if (count % 2 == 0) clip.Shot(R6AnimationState(unit, command));
                    if (done()) after++;
                    yield return 0;
                }
                window["shots"] = clip.Count; window["outOfFrame"] = clip.OutOfFrame; window["clips"] = R6DistinctClips(clip.Rows);
                window["incompleteSamples"] = sampledFrames - completeFrames;
                window["frameGaps"] = gaps;
                window["clockAdvanced"] = !double.IsNaN(firstTime) && lastTime - firstTime >= .05;
            }
            window["wallSeconds"] = Math.Round(timer.Elapsed.TotalSeconds, 3);
            if (window["admittedLostAtSample"] != null)
                throw new InvalidOperationException("The admitted Default context with no narrative overlay was lost during window " + name + ".");
        }
    }
}
