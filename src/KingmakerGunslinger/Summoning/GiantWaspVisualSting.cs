using System;
using System.Collections.Generic;
using System.Globalization;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using UnityEngine;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// A visual-only Tail pose on one attached Wasp. The native attack, unit
    /// position, selection and collision remain authoritative. Every frame
    /// starts from the animator's current pose, and teardown restores only
    /// offsets that still belong to this component.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    internal sealed class GiantWaspVisualSting : MonoBehaviour
    {
        private const float MaximumApproachMeters = 0.25f;
        private UnitEntityView _view;
        private SkinnedMeshRenderer _renderer;
        private Transform _tail;
        private Transform _root;
        private readonly StrikeCourse<UnitEntityData> _strike =
            new StrikeCourse<UnitEntityData>(false);
        private Vector3 _tipLocal;
        private int _tipIndex = -1;
        private Mesh _baked;
        private Quaternion _nativeTail;
        private Quaternion _appliedTail;
        private Vector3 _nativeRoot;
        private Vector3 _appliedRoot;
        private bool _poseApplied;
        private float _gapBefore = -1f;
        private float _gapAfter = -1f;
        private float _bakedGapAfter = -1f;
        private bool _bakedGapMeasured;
        private int _appliedFrame = -1;
        // The hit that the pose in place was made for. Only the observers ask.
        private WeakReference _impactOf;
        private Bounds _appliedTarget;
        private readonly StrikeTargetRenderer _targetRenderer =
            new StrikeTargetRenderer();
        private readonly List<Vector3> _bakedVertices = new List<Vector3>();
        private int _begins;
        private int _impacts;

        internal void Configure(UnitEntityView view, SkinnedMeshRenderer renderer)
        {
            if (view == null || renderer == null || renderer.sharedMesh == null ||
                renderer.sharedMesh.name != ExpandedSummoningPteranodonViewPatch
                    .GiantWaspVisualName || renderer.rootBone == null)
                throw new InvalidOperationException(
                    "Wasp sting pose requires one attached original renderer.");
            Transform[] bones = renderer.bones;
            int tailIndex = Array.FindIndex(bones, value => value != null &&
                value.name == "Tail");
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            if (tailIndex < 0 || weights == null || weights.Length == 0)
                throw new InvalidOperationException(
                    "Wasp sting pose requires a weighted Tail bone.");
            Mesh baked = new Mesh();
            baked.name = "KMG_GiantWaspStingProbe";
            try
            {
                renderer.BakeMesh(baked);
                Vector3[] vertices = baked.vertices;
                if (vertices == null || vertices.Length != weights.Length)
                    throw new InvalidOperationException(
                        "Wasp sting pose has no matching baked vertices.");
                Transform tail = bones[tailIndex];
                int tipIndex = -1;
                float longest = -1f;
                for (int index = 0; index < vertices.Length; index++)
                {
                    BoneWeight weight = weights[index];
                    bool tailOwned =
                        weight.boneIndex0 == tailIndex && weight.weight0 >= 0.75f ||
                        weight.boneIndex1 == tailIndex && weight.weight1 >= 0.75f ||
                        weight.boneIndex2 == tailIndex && weight.weight2 >= 0.75f ||
                        weight.boneIndex3 == tailIndex && weight.weight3 >= 0.75f;
                    if (!tailOwned) continue;
                    Vector3 world = renderer.transform.TransformPoint(vertices[index]);
                    float length = (world - tail.position).sqrMagnitude;
                    if (length <= longest) continue;
                    longest = length;
                    tipIndex = index;
                }
                if (tipIndex < 0)
                    throw new InvalidOperationException(
                        "Wasp sting pose found no Tail-owned stinger tip.");
                _tipLocal = tail.InverseTransformPoint(renderer.transform
                    .TransformPoint(vertices[tipIndex]));
                _tipIndex = tipIndex;
                _baked = baked;
                baked = null;
                _tail = tail;
                _root = renderer.rootBone;
                _view = view;
                _renderer = renderer;
            }
            finally
            {
                if (baked != null) UnityEngine.Object.Destroy(baked);
            }
        }

        internal static GiantWaspVisualSting For(UnitAttack command)
        {
            return For(command == null ? null : command.Executor);
        }

        internal static GiantWaspVisualSting For(UnitEntityData owner)
        {
            if (owner == null || owner.Blueprint == null || owner.View == null ||
                owner.Blueprint.name != ExpandedSummoningPteranodonViewPatch
                    .GiantWaspBlueprintName) return null;
            GiantWaspVisualSting pose = owner.View
                .GetComponent<GiantWaspVisualSting>();
            return pose != null && pose.isActiveAndEnabled &&
                pose._renderer != null && pose._renderer.sharedMesh != null &&
                pose._renderer.sharedMesh.name ==
                    ExpandedSummoningPteranodonViewPatch.GiantWaspVisualName
                ? pose : null;
        }

        internal void Begin(UnitEntityData target)
        {
            if (_view == null || _tail == null || target == null ||
                target.View == null) return;
            _targetRenderer.Clear();
            _strike.Begin(target, Time.unscaledTime);
            _begins++;
        }

        internal static bool IsSting(RuleAttackWithWeapon attack)
        {
            return attack != null && attack.Weapon != null &&
                attack.Weapon.Blueprint != null &&
                attack.Weapon.Blueprint.name ==
                    "KMG_Summoning_Natural_WaspSting1d8";
        }

        internal void Impact(RuleAttackWithWeapon attack)
        {
            UnitEntityData target = attack.Target;
            _impactOf = new WeakReference(attack);
            // Whatever an observer reads after this hit belongs to this hit, or
            // is missing: two stings can land in one frame.
            _appliedFrame = -1;
            if (target == null || target.View == null) return;
            // The body is chosen anew for the hit itself, also when its bones
            // have changed under the same mesh since the approach.
            _targetRenderer.Clear();
            if (_strike.Impact(target, Time.unscaledTime)) _begins++;
            _impacts++;
            ApplyAtCurrentTime();
        }

        /// <summary>The hit whose pose is in place now, or null.</summary>
        internal object ImpactOf
        { get { return _impactOf == null ? null : _impactOf.Target; } }

        internal string Describe(object attack)
        {
            return "begins=" + _begins + ";impacts=" + _impacts +
                ";tip=" + _tipIndex +
                ";gap=" + _gapBefore.ToString("0.###",
                    CultureInfo.InvariantCulture) + "->" +
                _gapAfter.ToString("0.###", CultureInfo.InvariantCulture) +
                ";bakedGap=" + (!ReferenceEquals(attack, ImpactOf) ?
                    "of-another-attack" : MeasureBakedGap().ToString("0.###",
                    CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// The distance between the stinger tip as it is skinned now and the
        /// target's bounds, or -1 when no corrected pose is in place. Only
        /// the observers ask, so only they pay for the second bake: it runs
        /// at the call, on the pose this very frame applied. An answer is
        /// kept for that pose alone and never outlives it.
        /// </summary>
        internal float MeasureBakedGap()
        {
            if (!_poseApplied || _appliedFrame != Time.frameCount ||
                _renderer == null || _baked == null) return -1f;
            if (_bakedGapMeasured) return _bakedGapAfter;
            Vector3 bakedTip = BakeTip();
            _bakedGapAfter = Vector3.Distance(bakedTip,
                _appliedTarget.ClosestPoint(bakedTip));
            _bakedGapMeasured = true;
            return _bakedGapAfter;
        }

        // One vertex is wanted, but the engine hands out all of them. They are
        // copied into the same list every time instead of into a new array.
        private Vector3 BakeTip()
        {
            _renderer.BakeMesh(_baked);
            _baked.GetVertices(_bakedVertices);
            return _renderer.transform.TransformPoint(
                _bakedVertices[_tipIndex]);
        }

        private void LateUpdate()
        { ApplyAtCurrentTime(); }

        private void ApplyAtCurrentTime()
        {
            RestoreNative();
            // Time ends a strike, whatever has become of either body.
            float weight = _strike.Weight(Time.unscaledTime, false);
            UnitEntityData target = _strike.Target;
            if (weight <= 0f || _tail == null || _root == null ||
                _view == null || target == null || target.View == null)
            {
                _targetRenderer.Clear();
                return;
            }
            SkinnedMeshRenderer targetRenderer = _targetRenderer.Find(target.View);
            if (targetRenderer == null) return;
            Bounds targetBounds = targetRenderer.bounds;
            _nativeTail = _tail.rotation;
            _nativeRoot = _root.position;
            _tipLocal = _tail.InverseTransformPoint(BakeTip());
            Vector3 tip = _tail.TransformPoint(_tipLocal);
            Vector3 current = tip - _tail.position;
            Vector3 desired = targetBounds.ClosestPoint(_tail.position) -
                _tail.position;
            if (current.sqrMagnitude < 0.001f || desired.sqrMagnitude < 0.001f)
                return;
            _gapBefore = Vector3.Distance(tip, targetBounds.ClosestPoint(tip));
            Quaternion aimed = Quaternion.FromToRotation(current, desired) *
                _nativeTail;
            _tail.rotation = Quaternion.Slerp(_nativeTail, aimed, weight);
            tip = _tail.TransformPoint(_tipLocal);
            Vector3 approach = targetBounds.ClosestPoint(tip) - tip;
            float distance = Mathf.Min(approach.magnitude,
                MaximumApproachMeters * weight);
            if (distance > 0.001f)
                _root.position += approach.normalized * distance;
            _appliedTail = _tail.rotation;
            _appliedRoot = _root.position;
            _poseApplied = true;
            _appliedFrame = Time.frameCount;
            _appliedTarget = targetBounds;
            _bakedGapMeasured = false;
            tip = _tail.TransformPoint(_tipLocal);
            _gapAfter = Vector3.Distance(tip, targetBounds.ClosestPoint(tip));
        }

        private void RestoreNative()
        {
            if (!_poseApplied) return;
            if (_tail != null && Quaternion.Angle(_tail.rotation, _appliedTail) <=
                Quaternion.Angle(_tail.rotation, _nativeTail))
                _tail.rotation = _nativeTail;
            if (_root != null && Vector3.Distance(_root.position, _appliedRoot) <=
                Vector3.Distance(_root.position, _nativeRoot))
                _root.position = _nativeRoot;
            _poseApplied = false;
        }

        private void OnDisable()
        {
            RestoreNative();
            _strike.End();
            _targetRenderer.Clear();
        }

        private void OnDestroy()
        {
            RestoreNative();
            if (_baked != null) UnityEngine.Object.Destroy(_baked);
        }
    }

    [HarmonyPatch(typeof(UnitAttack), "TryStartNextAttack")]
    internal static class GiantWaspVisualStingStartPatch
    {
        private static void Postfix(UnitAttack __instance, bool __result)
        {
            if (!__result) return;
            GiantWaspVisualSting pose = GiantWaspVisualSting.For(__instance);
            if (pose != null) pose.Begin(__instance.Target);
        }
    }

    [HarmonyPatch(typeof(RuleAttackWithWeapon), "OnTrigger",
        new[] { typeof(RulebookEventContext) })]
    internal static class GiantWaspVisualStingImpactPatch
    {
        private static void Prefix(RuleAttackWithWeapon __instance)
        {
            if (!GiantWaspVisualSting.IsSting(__instance)) return;
            GiantWaspVisualSting pose = GiantWaspVisualSting.For(
                __instance.Initiator);
            if (pose == null) return;
            try { pose.Impact(__instance); }
            catch (Exception error)
            {
                // A visual pose must never cancel the game's weapon rule.
                pose.enabled = false;
                Debug.LogException(error);
            }
        }
    }
}
