using System;
using System.Collections.Generic;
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
        private int[][] _antFootVertices;
        private int[][] _antWeightedJointPaths;
        private int[] _antSkinVertices;
        private Vector3[] _antSourceVertices;
        private BoneWeight[] _antWeights;
        private Matrix4x4[] _antBindPoses;
        private Vector3[] _antLocalTuck;
        private Transform[] _antBones;
        private int[] _antFootBones;
        private int[] _antPalette;
        private Dictionary<int, Matrix4x4> _antWorldMatrices;
        private Vector3[] _antWorldPoints;
        private HashSet<string> _antBakedStages;
        private SkinnedMeshRenderer _antRenderer;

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
            var timer = System.Diagnostics.Stopwatch.StartNew();
            Vector3 velocity = unit.View.MovementAgent.Velocity;
            var sample = new JObject
            {
                ["stage"] = stage, ["frame"] = frame, ["unityFrame"] = Time.frameCount,
                ["realtime"] = Time.realtimeSinceStartup,
                ["root"] = SurveyVector(unit.Position), ["velocity"] = SurveyVector(velocity),
                ["viewRight"] = SurveyVector(unit.View.transform.right)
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
                sample["sampleMilliseconds"] = timer.Elapsed.TotalMilliseconds;
                return;
            }

            var renderer = bodies[0];
            sample["renderer"] = renderer.GetInstanceID();
            sample["mesh"] = renderer.sharedMesh.GetInstanceID();
            var mesh = renderer.sharedMesh;
            string[] footNames = { "L_Foot0", "L_Foot1", "L_Foot2", "R_Foot0", "R_Foot1", "R_Foot2" };
            if (_antTarsusVertices == null)
            {
                _antRenderer = renderer;
                _antBones = renderer.bones;
                _antFootBones = footNames.Select(name => Array.FindIndex(_antBones, bone => bone != null && bone.name == name)).ToArray();
                if (_antFootBones.Any(index => index < 0))
                    throw new InvalidOperationException("The six native spider-rig foot bindings are required.");
                _antWeights = mesh.boneWeights;
                _antSourceVertices = mesh.vertices;
                _antBindPoses = mesh.bindposes;
                _antLocalTuck = new Vector3[footNames.Length];
                _antWorldPoints = new Vector3[_antSourceVertices.Length];
                _antBakedStages = new HashSet<string>();
                _antFootVertices = _antFootBones.Select(bone => Enumerable.Range(0, _antSourceVertices.Length)
                    .Where(index => _antWeights[index].boneIndex0 == bone && _antWeights[index].weight0 >= .99f)
                    .ToArray()).ToArray();
                // Stable distal points track the stride. Their position alone
                // does not identify the foot's lowest point in a posed frame.
                _antTarsusVertices = _antFootBones.Select((bone, i) => _antFootVertices[i]
                    .OrderByDescending(index => _antBindPoses[bone].MultiplyPoint3x4(_antSourceVertices[index]).sqrMagnitude)
                    .First()).ToArray();
                _antWeightedJointPaths = FindAntWeightedJointPaths(mesh.triangles);
                _antSkinVertices = _antFootVertices.Concat(_antWeightedJointPaths).SelectMany(region => region)
                    .Distinct().ToArray();
                _antWorldMatrices = new Dictionary<int, Matrix4x4>();
                var diagnostics = new JObject { ["positiveUsedBones"] = new JArray() };
                foreach (int index in _antSkinVertices)
                {
                    BoneWeight weight = _antWeights[index];
                    Cleanup2ValidateSkinInfluence(index, 0, weight.boneIndex0, weight.weight0, unit.View.transform,
                        _antBones, _antBindPoses, _antWorldMatrices, diagnostics);
                    Cleanup2ValidateSkinInfluence(index, 1, weight.boneIndex1, weight.weight1, unit.View.transform,
                        _antBones, _antBindPoses, _antWorldMatrices, diagnostics);
                    Cleanup2ValidateSkinInfluence(index, 2, weight.boneIndex2, weight.weight2, unit.View.transform,
                        _antBones, _antBindPoses, _antWorldMatrices, diagnostics);
                    Cleanup2ValidateSkinInfluence(index, 3, weight.boneIndex3, weight.weight3, unit.View.transform,
                        _antBones, _antBindPoses, _antWorldMatrices, diagnostics);
                }
                _antPalette = _antWorldMatrices.Keys.ToArray();
            }
            if (!ReferenceEquals(_antRenderer, renderer))
                throw new InvalidOperationException("Ant telemetry cannot reuse weights across two renderer instances.");

            foreach (int bone in _antPalette)
            {
                Matrix4x4 matrix = _antBones[bone].localToWorldMatrix * _antBindPoses[bone];
                if (!Cleanup2Finite(matrix)) throw new InvalidOperationException("Non-finite live ant foot matrix.");
                _antWorldMatrices[bone] = matrix;
            }
            foreach (int index in _antSkinVertices)
            {
                Vector3 exact = Cleanup2SkinWorldPoint(_antSourceVertices[index], _antWeights[index], _antWorldMatrices);
                if (!Cleanup2Finite(exact)) throw new InvalidOperationException("Non-finite ant foot skin point.");
                _antWorldPoints[index] = exact;
            }
            sample["rendererScale"] = SurveyVector(renderer.transform.lossyScale);
            if ((stage == "standing" || velocity.sqrMagnitude > .0025f) && _antBakedStages.Add(stage))
                CompareAntBake(renderer, sample);

            RaycastHit actorGround = default(RaycastHit);
            bool actorSupported = !unit.View.IsProne && TryCleanup2StandingGroundHit(unit.Position, true,
                out actorGround, out _);
            RaycastHit? actorFloor = actorSupported ? actorGround : (RaycastHit?)null;
            sample["actorGround"] = NativeAntGroundEvidence(actorFloor);
            Vector3 side = unit.View.transform.right;
            var feet = new JArray();
            for (int i = 0; i < footNames.Length; i++)
            {
                int index = _antTarsusVertices[i], lowest = index;
                var foot = _antBones[_antFootBones[i]];
                Vector3 point = _antWorldPoints[index];
                Vector3 support = point;
                foreach (int candidate in _antFootVertices[i])
                {
                    Vector3 posed = _antWorldPoints[candidate];
                    if (posed.y >= support.y) continue;
                    lowest = candidate;
                    support = posed;
                }
                float lateral = Vector3.Dot(support - unit.Position, side);
                if (stage == "standing")
                    _antLocalTuck[i] = foot.InverseTransformVector(-.10f * lateral * side);
                Vector3 tucked = support + foot.TransformVector(_antLocalTuck[i]);
                int[] path = _antWeightedJointPaths[i];
                var row = new JObject
                {
                    ["name"] = footNames[i], ["vertex"] = index, ["tarsus"] = SurveyVector(point),
                    ["footBone"] = SurveyVector(foot.position), ["parent"] = SurveyVector(foot.parent.position),
                    ["lateralFromRoot"] = Vector3.Dot(point - unit.Position, side),
                    ["tarsusFloor"] = AntSupportSurface(unit.Position.y, point, actorFloor),
                    ["footBoneFloor"] = AntSupportSurface(unit.Position.y, foot.position, actorFloor),
                    ["supportVertex"] = lowest, ["supportPoint"] = SurveyVector(support),
                    ["supportLateralFromRoot"] = lateral,
                    ["supportFloor"] = AntSupportSurface(unit.Position.y, support, actorFloor),
                    ["sameRigTuckPoint"] = SurveyVector(tucked),
                    ["sameRigTuckFloor"] = AntSupportSurface(unit.Position.y, tucked, actorFloor),
                    ["sameRigTuckLateralFromRoot"] = Vector3.Dot(tucked - unit.Position, side),
                    ["lowerLegParentToSupport"] = Vector3.Distance(foot.parent.position, support),
                    ["lowerLegParentToTuck"] = Vector3.Distance(foot.parent.position, tucked),
                    ["weightedJointWorld"] = new JArray(path.Select(vertex => SurveyVector(_antWorldPoints[vertex])))
                };
                if (stage == "standing")
                {
                    int parent = Array.IndexOf(_antBones, foot.parent);
                    row["weightedJointAnchors"] = new JArray(path.Select(vertex => new JObject
                    {
                        ["vertex"] = vertex,
                        ["lowerLegBone"] = foot.parent.name, ["footBone"] = foot.name,
                        ["lowerLegWeight"] = AntBoneWeight(_antWeights[vertex], parent),
                        ["footWeight"] = AntBoneWeight(_antWeights[vertex], _antFootBones[i])
                    }));
                }
                feet.Add(row);
            }
            sample["feet"] = feet;
            sample["sampleMilliseconds"] = timer.Elapsed.TotalMilliseconds;
        }

        private int[][] FindAntWeightedJointPaths(int[] triangles)
        {
            var neighbors = _antSourceVertices.Select(_ => new SortedSet<int>()).ToArray();
            for (int i = 0; i < triangles.Length; i += 3)
                for (int edge = 0; edge < 3; edge++)
                {
                    int a = triangles[i + edge], b = triangles[i + (edge + 1) % 3];
                    neighbors[a].Add(b);
                    neighbors[b].Add(a);
                }

            return _antFootBones.Select(foot =>
            {
                int parent = Array.IndexOf(_antBones, _antBones[foot].parent);
                if (parent < 0) throw new InvalidOperationException("An ant foot has no bound lower-leg parent.");
                // Follow two real mesh edges across a vertex influenced by both bones.
                var candidates = from mixed in Enumerable.Range(0, _antSourceVertices.Length)
                                 where AntBoneWeight(_antWeights[mixed], foot) >= .20f &&
                                     AntBoneWeight(_antWeights[mixed], parent) >= .20f
                                 from lower in neighbors[mixed]
                                 where AntBoneWeight(_antWeights[lower], parent) >= .99f
                                 from distal in neighbors[mixed]
                                 where AntBoneWeight(_antWeights[distal], foot) >= .99f
                                 orderby Vector3.Distance(_antSourceVertices[lower], _antSourceVertices[mixed]) +
                                     Vector3.Distance(_antSourceVertices[mixed], _antSourceVertices[distal]), lower, mixed, distal
                                 select new[] { lower, mixed, distal };
                return candidates.FirstOrDefault() ??
                    throw new InvalidOperationException("No weighted mesh edges join the lower leg and ant foot.");
            }).ToArray();
        }

        private static float AntBoneWeight(BoneWeight weight, int bone)
        {
            return (weight.boneIndex0 == bone ? weight.weight0 : 0f) +
                (weight.boneIndex1 == bone ? weight.weight1 : 0f) +
                (weight.boneIndex2 == bone ? weight.weight2 : 0f) +
                (weight.boneIndex3 == bone ? weight.weight3 : 0f);
        }

        private void CompareAntBake(SkinnedMeshRenderer renderer, JObject sample)
        {
            var snapshot = new Mesh();
            try
            {
                renderer.BakeMesh(snapshot);
                var vertices = snapshot.vertices;
                float transformError = 0f, rotationError = 0f;
                foreach (int index in _antSkinVertices)
                {
                    Vector3 transformed = renderer.transform.TransformPoint(vertices[index]);
                    Vector3 rotated = renderer.transform.position + renderer.transform.rotation * vertices[index];
                    transformError = Mathf.Max(transformError, Vector3.Distance(_antWorldPoints[index], transformed));
                    rotationError = Mathf.Max(rotationError, Vector3.Distance(_antWorldPoints[index], rotated));
                }
                sample["transformPointMaxError"] = transformError;
                sample["rotationOnlyMaxError"] = rotationError;
                sample["skinWorldMaxError"] = Mathf.Min(transformError, rotationError);
                sample["measuredFootVertices"] = _antSkinVertices.Length;
            }
            finally { UnityEngine.Object.DestroyImmediate(snapshot); }
        }

        private static JObject NativeAntGroundEvidence(RaycastHit? floor)
        {
            if (!floor.HasValue || floor.Value.collider == null) return null;
            var hit = floor.Value;
            return new JObject
            {
                ["collider"] = hit.collider.name, ["colliderInstance"] = hit.collider.GetInstanceID(),
                ["groundHit"] = SurveyVector(hit.point), ["groundHitNormal"] = SurveyVector(hit.normal)
            };
        }

        private static JObject AntSupportSurface(float actorHeight, Vector3 point, RaycastHit? actorFloor)
        {
            Vector3 ray = new Vector3(point.x, actorHeight, point.z);
            bool found = TryCleanup2StandingGroundHit(ray, true, out RaycastHit hit, out _) && hit.collider != null &&
                Cleanup2Finite(hit.point);
            bool qualified = found && actorFloor.HasValue && hit.collider == actorFloor.Value.collider &&
                hit.normal.y >= .8f && actorFloor.Value.normal.y >= .8f &&
                Mathf.Abs(hit.point.y - actorFloor.Value.point.y) <= .20f;
            return new JObject
            {
                ["qualified"] = qualified, ["nativeHit"] = NativeAntGroundEvidence(found ? hit : (RaycastHit?)null),
                ["clearance"] = qualified ? (float?)(point.y - hit.point.y) : null
            };
        }

        private bool WriteAntStance(string key)
        {
            if (!ObserveAntStance(key)) return true;
            var frames = _antStanceFrames;
            RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory, key + "-foot-contact.json"),
                frames.ToString(Formatting.Indented));
            var standing = frames.Where(row => (string)row["stage"] == "standing").ToArray();
            return standing.Length == 1 && MeasuresAntStance(standing[0]) && MatchesAntBake(standing[0]) &&
                standing[0]["feet"].All(foot => foot["weightedJointAnchors"] is JArray anchors && anchors.Count == 3) &&
                new[] { "move-out", "move-back" }.All(stage =>
                {
                    var leg = frames.Where(row => (string)row["stage"] == stage).ToArray();
                    var moving = leg.Where(row => row["velocity"].Values<float>()
                        .Sum(value => value * value) > .0025f).ToArray();
                    var visible = moving.Where(row => row["renderer"] != null).ToArray();
                    return leg.Length == RefinementLegFrames && visible.All(MeasuresAntStance) &&
                        visible.Count(MatchesAntBake) == 1;
                });
        }

        private static bool MeasuresAntStance(JToken row)
        {
            return row["feet"] is JArray feet && feet.Count == 6 &&
                feet.All(foot => foot["weightedJointWorld"] is JArray points && points.Count == 3);
        }

        private static bool MatchesAntBake(JToken row) { return (float?)row["skinWorldMaxError"] <= .005f; }
    }
}
