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
            var renderer = RefinementRenderer(unit);
            if (renderer?.sharedMesh == null || renderer.sharedMesh.name != "KMG_" + key + "_Original")
                throw new InvalidOperationException("Exact original ant renderer required for stance evidence.");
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
                _antStanceFrames.Add(new JObject
                {
                    ["stage"] = stage, ["frame"] = frame, ["unityFrame"] = Time.frameCount,
                    ["root"] = SurveyVector(unit.Position), ["velocity"] = SurveyVector(unit.View.MovementAgent.Velocity),
                    ["feet"] = feet
                });
            }
            finally { UnityEngine.Object.DestroyImmediate(snapshot); }
        }

        private bool WriteAntStance(string key)
        {
            if (!ObserveAntStance(key)) return true;
            var frames = _antStanceFrames;
            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, key + "-foot-contact.json"),
                frames.ToString(Formatting.Indented));
            return frames.Count(row => (string)row["stage"] == "standing") == 1 &&
                new[] { "move-out", "move-back" }.All(stage => {
                    var leg = frames.Where(row => (string)row["stage"] == stage).ToArray();
                    return leg.Length == RefinementLegFrames / RefinementStride &&
                        leg.Any(row => row["velocity"].Values<float>().Sum(value => value * value) > .0025f);
                }) &&
                frames.All(row => row["feet"].All(foot => foot["heightAboveGround"].Type == JTokenType.Float));
        }
    }
}
