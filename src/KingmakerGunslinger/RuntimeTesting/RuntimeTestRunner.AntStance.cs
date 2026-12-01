using System;
using System.IO;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private JArray _antStanceFrames;
        private int[] _antTarsusVertices;

        private bool ObserveAntStance(string key)
        {
            return _request.Scenario == RuntimeTestScenarioCatalog.WorkingSaveExpandedSummoningCreatureReview &&
                VisualRefinementReviewPolicy.AdmitsAntStance(_request.ExitAfterCompletion,
                    (string)_request.Parameters?["creatures"], (bool?)_request.Parameters?["antFootContact"]) &&
                (key == "giant-ant-worker" || key == "giant-ant-soldier" || key == "giant-ant-drone");
        }

        private void SampleAntStance(UnitEntityData unit, string key, string stage, int frame)
        {
            if (!ObserveAntStance(key)) return;
            Vector3 velocity = unit.View.MovementAgent.Velocity;
            var sample = new JObject
            {
                ["stage"] = stage, ["frame"] = frame, ["unityFrame"] = Time.frameCount,
                ["root"] = SurveyVector(unit.Position), ["velocity"] = SurveyVector(velocity)
            };
            _antStanceFrames.Add(sample);

            // The shared visual review accepts the first enabled renderer for
            // camera bounds. Telemetry must identify this ant's original body.
            string exactMesh = "KMG_" + key + "_Original";
            var renderers = unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bodies = renderers.Where(candidate => candidate != null && candidate.enabled &&
                candidate.gameObject.activeInHierarchy && candidate.sharedMesh?.name == exactMesh).ToArray();
            if (bodies.Length != 1)
            {
                sample["observation"] = "exact-active-renderer-unavailable";
                sample["inState"] = unit.IsInState;
                sample["dead"] = unit.Descriptor.State.IsDead;
                sample["renderers"] = new JArray(renderers.Where(candidate => candidate != null)
                    .Select(candidate => new JObject
                    {
                        ["name"] = candidate.name, ["mesh"] = candidate.sharedMesh?.name,
                        ["active"] = candidate.gameObject.activeInHierarchy, ["enabled"] = candidate.enabled
                    }));
                return;
            }

            var renderer = bodies[0];
            sample["renderer"] = renderer.GetInstanceID();
            sample["mesh"] = renderer.sharedMesh.GetInstanceID();
            var mesh = renderer.sharedMesh;
            var bones = renderer.bones;
            string[] footNames = { "L_Foot0", "L_Foot1", "L_Foot2", "R_Foot0", "R_Foot1", "R_Foot2" };
            int[] footBones = footNames.Select(name => Array.FindIndex(bones, bone => bone.name == name)).ToArray();
            if (footBones.Any(index => index < 0))
                throw new InvalidOperationException("The six native spider-rig foot bindings are required.");
            if (_antTarsusVertices == null)
            {
                var weights = mesh.boneWeights;
                var vertices = mesh.vertices;
                var bindposes = mesh.bindposes;
                // Pick one stable distal point per foot in the measured bind
                // frame. Do not re-pick a lowest vertex on each posed frame.
                _antTarsusVertices = footBones.Select(bone => Enumerable.Range(0, vertices.Length)
                    .Where(index => weights[index].boneIndex0 == bone && weights[index].weight0 >= .99f)
                    .OrderByDescending(index => bindposes[bone].MultiplyPoint3x4(vertices[index]).sqrMagnitude)
                    .First()).ToArray();
            }

            var snapshot = new Mesh();
            try
            {
                renderer.BakeMesh(snapshot);
                var vertices = snapshot.vertices;
                Vector3 side = unit.View.transform.right;
                var feet = new JArray();
                for (int i = 0; i < footNames.Length; i++)
                {
                    int index = _antTarsusVertices[i];
                    var foot = bones[footBones[i]];
                    Vector3 point = renderer.transform.TransformPoint(vertices[index]);
                    Vector3 ray = new Vector3(point.x, unit.Position.y, point.z);
                    bool supported = Cleanup2CreatureNativeGroundRoot(unit, ray, out Vector3 root, out JObject ground);
                    feet.Add(new JObject
                    {
                        ["name"] = footNames[i], ["vertex"] = index, ["tarsus"] = SurveyVector(point),
                        ["footBone"] = SurveyVector(foot.position), ["parent"] = SurveyVector(foot.parent.position),
                        ["lateralFromRoot"] = Vector3.Dot(point - unit.Position, side),
                        ["heightAboveGround"] = supported ? (float?)(point.y - (root.y - unit.FlyHeight)) : null,
                        ["ground"] = ground
                    });
                }
                sample["feet"] = feet;
            }
            finally { UnityEngine.Object.DestroyImmediate(snapshot); }
        }

        private bool WriteAntStance(string key)
        {
            if (!ObserveAntStance(key)) return true;
            var frames = _antStanceFrames;
            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, key + "-foot-contact.json"),
                frames.ToString(Formatting.Indented));
            var standing = frames.Where(row => (string)row["stage"] == "standing").ToArray();
            return standing.Length == 1 && MeasuresAntStance(standing[0]) &&
                new[] { "move-out", "move-back" }.All(stage =>
                {
                    var leg = frames.Where(row => (string)row["stage"] == stage).ToArray();
                    var moving = leg.Where(row => row["velocity"].Values<float>()
                        .Sum(value => value * value) > .0025f).ToArray();
                    return leg.Length == RefinementLegFrames / RefinementStride &&
                        moving.Length > 0 && moving.All(MeasuresAntStance);
                });
        }

        private static bool MeasuresAntStance(JToken row)
        {
            return row["feet"] is JArray feet && feet.Count == 6 &&
                feet.All(foot => foot["heightAboveGround"].Type == JTokenType.Float);
        }
    }
}
