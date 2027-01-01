using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.View;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.Animation.Actions;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using Kingmaker.Visual.MaterialEffects;
using KingmakerGunslinger.Assets;
using KingmakerGunslinger.Bootstrap;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.Summoning
{
    // Exact Salamander production view and its closed research prototype only.
    // No native rig mutation, weapon remount, global animator/AI patch or
    // arbitrary asset/driver input. Production qualification remains separate.
    internal sealed class SalamanderHumanVisualAttachment : MonoBehaviour
    {
        private sealed class Skin
        {
            internal SkinnedMeshRenderer Renderer;
            internal Mesh Mesh;
            internal Transform[] Bones;
            internal Material[] Materials;
            internal SkinQuality Quality;
        }
        private UnitEntityView _view;
        private Skin[] _skins;
        private Mesh _mesh;
        private Texture2D _paint;
        private Material _material;
        private GameObject _tailRoot;
        private Animation _player;
        private AnimationClip _clip;
        private AnimationSet _nativeSet, _ownedSet;
        private AnimationActionBase[] _nativeActions, _expectedActions;
        private Transform[] _tail;
        private float[][] _tailRest;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private float _gaitPhase, _gaitSpeed, _gaitWeight;
        private SalamanderTailTrail _trail;
        private bool _slapping;
        private double[] _planX, _planZ;
        private Vector3[] _local, _applied;
        private bool[] _floorKnown, _floorFound;
        private float[] _floorX, _floorZ, _floorY, _floorOrigin;
        private Vector3[] _lastPose;
        private Vector3[] _outPose;
        private Quaternion[] _outTurn;
        private float _outElapsed = float.MaxValue;
        private float _slapPeakTime;
        private Quaternion[] _lastTurn;
        private string _name;
        private bool _swapped, _released;
        internal SkinnedMeshRenderer Body { get; private set; }
        internal SalamanderTailAction TailAction { get; private set; }
        internal string Outcome { get; private set; }
        internal static Action PostSwapFaultForTest { get; set; }
        internal bool Live { get { return !_released && _swapped && Body != null &&
            ReferenceEquals(Body.sharedMesh, _mesh) && NativeActionsUnchanged; } }
        internal bool AuxiliaryGeometrySuppressed { get { return _swapped && _skins != null &&
            _skins.Where(skin => skin.Renderer != Body).All(skin => skin.Renderer != null &&
                skin.Renderer.sharedMesh == null && skin.Renderer.bones.SequenceEqual(skin.Bones)); } }
        internal bool NativeActionsUnchanged { get { return _nativeSet != null && _ownedSet != null &&
            _view != null && _view.AnimationManager != null &&
            ReferenceEquals(_view.AnimationManager.AnimationSet, _ownedSet) &&
            _nativeSet.Actions.SequenceEqual(_nativeActions) &&
            _ownedSet.Actions.SequenceEqual(_expectedActions) &&
            _ownedSet.Transitions.SequenceEqual(_nativeSet.Transitions) &&
            ReferenceEquals(_ownedSet.StartupAction, _nativeSet.StartupAction); } }

        internal static bool TryAttach(UnitEntityView view, ModContext context, out string outcome)
        {
            outcome = "human-tail:not-permitted";
            var unit = view == null ? null : view.EntityData;
            var primary = unit == null ? null : unit.Body.PrimaryHand.MaybeWeapon;
            if (unit == null || context == null || !SalamanderTailAnimationPolicy.PermitsBinding(
                context.FeatureModules.Active.ExpandedSummoning, unit.Blueprint.AssetGuid, unit.Blueprint.name,
                unit.Blueprint.Prefab.AssetId, primary == null ? null : primary.Blueprint.AssetGuid, true, true) ||
                view.GetComponent<SalamanderHumanVisualAttachment>() != null) return false;
            var owned = view.gameObject.AddComponent<SalamanderHumanVisualAttachment>();
            owned._view = view; owned._name = "KMG_SalamanderHuman_" + view.GetInstanceID();
            try { owned.Attach(context); outcome = owned.Outcome; return true; }
            catch (Exception error)
            {
                outcome = owned.Outcome = "human-tail:failed:" + error.GetType().Name + ":" + error.Message;
                try { owned.Release(); }
                finally { UnityEngine.Object.Destroy(owned); }
                return false;
            }
        }

        private void Attach(ModContext context)
        {
            var skins = _view.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(value => value.sharedMesh != null).ToArray();
            Body = skins.SingleOrDefault(value => value.name == SalamanderHumanBindingPolicy.BodyName);
            if (Body == null || Body.rootBone == null || Body.rootBone.name != "Pelvis" ||
                Body.bones.Length != 1776 || Body.bones.Distinct().Count() != 177 ||
                Body.sharedMesh.bindposes.Length != 1776 ||
                skins.Any(skin => !skin.transform.IsChildOf(_view.transform) ||
                    skin.bones.Any(bone => bone == null || !bone.IsChildOf(_view.transform))))
                throw new InvalidDataException("Exact settled human anatomy palette unavailable.");
            var auxiliary = skins.Where(skin => skin != Body).ToArray();
            if (auxiliary.Length != 1 || auxiliary.Any(skin => !SalamanderHumanBindingPolicy.IsReviewedAuxiliary(
                skin.name, skin.sharedMesh.name, skin.bones.Length)))
                throw new InvalidDataException("Unreviewed human auxiliary renderer; no geometry suppression permitted.");
            Transform[] palette = Body.bones;
            Matrix4x4[] binds = Body.sharedMesh.bindposes;
            int[] slots;
            if (!SalamanderHumanBindingPolicy.TrySlots(palette.Select(b => b.name).ToArray(),
                palette.Select(b => b.GetInstanceID()).ToArray(),
                palette.Select(b => b.parent == null ? null : b.parent.name).ToArray(),
                binds.Select(b => Enumerable.Range(0, 16).Select(i => b[i]).ToArray()).ToArray(), out slots) ||
                slots.Any(i => !Finite(binds[i].determinant) || Math.Abs(binds[i].determinant) < .0000001f ||
                    Enumerable.Range(0, 16).Any(k => !Finite(binds[i].inverse[k]))))
                throw new InvalidDataException("Missing, singular or disagreeing selected human anatomical binds.");
            Material donor = Body.sharedMaterial;
            if (donor == null || !donor.HasProperty("_MainTex")) throw new InvalidDataException("No human paint material.");
            var manager = _view.AnimationManager;
            _nativeSet = manager == null ? null : manager.AnimationSet;
            bool exactHuman = ReferenceEquals(_nativeSet, BlueprintRoot.Instance.HumanAnimationSet);
            // A patched lookup can return native Slam when raw Tail is absent.
            // Keep the exact human carrier and reject any existing real Tail;
            // accept only null or the exact observed native-Slam fallback.
            var specials = exactHuman ? _nativeSet.Actions.OfType<UnitAnimationActionSpecialAttack>().ToArray() :
                new UnitAnimationActionSpecialAttack[0];
            var effectiveTail = exactHuman ? manager.GetAction(UnitAnimationSpecialAttackType.Tail) : null;
            var nativeSlam = specials.SingleOrDefault(action =>
                action.AttackType == UnitAnimationSpecialAttackType.Slam && action.name == "MyAnimationSet_Slam");
            string rejection = SalamanderHumanBindingPolicy.NativeSetRejection(exactHuman,
                specials.Any(action => action.AttackType == UnitAnimationSpecialAttackType.Tail),
                SalamanderHumanBindingPolicy.IsReviewedEffectiveTail(effectiveTail, nativeSlam));
            if (rejection != null) throw new InvalidDataException("Native human action guard: " + rejection);
            _nativeActions = _nativeSet.Actions.ToArray();

            string directory = Path.Combine(context.ModEntry.Path, "assets", "sprint17-serpents");
            byte[] bytes = File.ReadAllBytes(Path.Combine(directory, "salamander-human-mesh.json"));
            using (var sha = SHA256.Create())
                if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() !=
                    SalamanderHumanBindingPolicy.AssetHash) throw new InvalidDataException("Unreviewed original human/tail data.");
            string json = System.Text.Encoding.UTF8.GetString(bytes);
            JObject payload = JObject.Parse(json);
            string[] names;
            PteranodonAssetRuntime.AlbedoRequirement paint;
            _mesh = PteranodonAssetRuntime.BuildMesh(payload, out names, out paint, SalamanderHumanBindingPolicy.Names);
            _mesh.name = _name + "_Mesh";
            if (!names.SequenceEqual(SalamanderHumanBindingPolicy.Names)) throw new InvalidDataException("Original driver ordering changed.");
            string reason;
            _paint = PteranodonAssetRuntime.LoadAlbedo(directory, paint, out reason);
            if (_paint == null) throw new InvalidDataException("Original paint: " + reason);
            _paint.name = _name + "_Paint";
            _material = new Material(donor) { name = _name + "_Material" };
            ExpandedSummoningPteranodonViewPatch.DressMaterial(_material, _paint);
            // The cloned human material arrives with the dissolve keyword on
            // and an orange emissive dissolve edge (colour 1/0.58/0.32, guarded
            // runs 20261017T1639002324262Z-1722470324042Z), whether the donor
            // carries it or a summon fade was running when it was cloned. The
            // material controller adopts the clone's state as its defaults and
            // puts it back after every dissolve animation, so the edge glowed
            // over the noise texture as isolated bright flecks and streaks
            // (VIS-029). The clone starts undissolved, like an ordinary unit
            // material; the game's dissolve animations still turn the keyword
            // on while they run.
            _material.DisableKeyword("DISSOLVE_ON");
            if (_material.HasProperty("_Dissolve")) _material.SetFloat("_Dissolve", 0f);

            Vector3[] rest = Points(payload["originalTailRest"]);
            JObject animation = (JObject)payload["originalTailSlap"];
            if (rest.Length != 11 || (float)animation["duration"] != SalamanderTailAnimationPolicy.Duration ||
                (float)animation["actTime"] != SalamanderTailAnimationPolicy.ActTime)
                throw new InvalidDataException("Original tail contract changed.");
            _tailRoot = new GameObject(_name + "_TailRoot");
            _tailRoot.transform.SetParent(Body.transform, false);
            Transform[] tail = SalamanderTailAnimationPolicy.TailNames.Select((name, index) => {
                var bone = new GameObject(name).transform;
                bone.SetParent(_tailRoot.transform, false); bone.localPosition = rest[index];
                return bone;
            }).ToArray();
            _player = _tailRoot.AddComponent<Animation>();
            _player.playAutomatically = false;
            _player.cullingType = AnimationCullingType.AlwaysAnimate;
            _clip = BuildClip(animation, rest);
            _player.AddClip(_clip, _clip.name);
            TailAction = SalamanderTailAction.Create(_view, _player, _clip, tail,
                context.FeatureModules.Active.ExpandedSummoning);
            _expectedActions = SalamanderHumanBindingPolicy.AppendOneTail(_nativeActions, (AnimationActionBase)TailAction);
            _ownedSet = UnityEngine.Object.Instantiate(_nativeSet);
            _ownedSet.name = _name + "_AnimationSet";
            var actions = typeof(AnimationSet).GetField("m_Actions", BindingFlags.Instance | BindingFlags.NonPublic);
            if (actions == null) throw new InvalidDataException("Native action-list field unavailable.");
            actions.SetValue(_ownedSet, new List<AnimationActionBase>(_expectedActions));
            if (ReferenceEquals(_ownedSet.Actions, _nativeSet.Actions))
                throw new InvalidOperationException("Owned action list aliases native data.");

            Matrix4x4[] logicalBinds = slots.Select(i => binds[i]).Concat(rest.Take(10).Select(point =>
                Matrix4x4.TRS(point, Quaternion.identity, Vector3.one).inverse)).ToArray();
            Transform[] logicalBones = slots.Select(i => palette[i]).Concat(tail).ToArray();
            _mesh.bindposes = names.Select(name => logicalBinds[SalamanderHumanBindingPolicy.BindingIndex(name)]).ToArray();
            _skins = skins.Select(skin => new Skin { Renderer = skin, Mesh = skin.sharedMesh, Bones = skin.bones,
                Materials = skin.sharedMaterials, Quality = skin.quality }).ToArray();
            _swapped = true;
            Body.sharedMesh = _mesh;
            Body.bones = names.Select(name => logicalBones[SalamanderHumanBindingPolicy.BindingIndex(name)]).ToArray();
            Body.quality = SkinQuality.Bone4; Body.sharedMaterials = new[] { _material };
            // An allocated zero-vertex skinned mesh can request a zero-sized
            // native graphics buffer. Null geometry is the no-mesh state;
            // retain native bones, root and renderer flags, and restore the
            // exact borrowed mesh on rollback/teardown. No visibility forcing.
            foreach (var skin in auxiliary) skin.sharedMesh = null;
            // Human equipment meshes, snaps, native Animator and all native
            // bone transforms remain wholly native. No spear mesh transplant.
            manager.AnimationSet = _ownedSet;
            if (!NativeActionsUnchanged || !ReferenceEquals(manager.GetAction(UnitAnimationSpecialAttackType.Tail), TailAction))
                throw new InvalidOperationException("Native human action identity changed.");
            string adopted = ExpandedSummoningPteranodonViewPatch.AdoptByMaterialController(_view, Body, _material);
            var driven = ExpandedSummoningPteranodonViewPatch.ControllerMaterials(
                _view.GetComponentInChildren<StandardMaterialController>(true));
            if (driven == null || !driven.Contains(Body.sharedMaterial) || !Owned(Body.sharedMaterial))
                throw new InvalidOperationException("Original human-body material was not adopted.");
            if (PostSwapFaultForTest != null) PostSwapFaultForTest();
            _tail = tail;
            _tailRest = rest.Select(point => new[] { point.x, point.y, point.z }).ToArray();
            Outcome = "human-tail:attached;nativeDrivers=26;originalDrivers=10;nativeActions=24;ownedTail=1;" + adopted;
        }

        // Presentation-only tail. The tail lies along a world-space trail
        // (SalamanderTailTrail): the authored coil at rest, uncoiling along the
        // path the waist travels, so laid tail points do not skate sideways and
        // a turn in place leaves the coil where it lies. Heights follow the
        // floor under each point relative to the floor under the waist. A small
        // idle sway remains (SalamanderTailGait). The authored slap takes over
        // the owned bones: its first SlapBlendSeconds blend from the last trail
        // pose into the clip, whose rest hold ends at 0.15 s and whose contact
        // is at 0.6 s; when it ends the coil is laid at rest again. Native
        // bones, the slap clip and every mechanic are untouched; a failure
        // stops the tail driver.
        private void LateUpdate()
        {
            if (_tail == null || _tailRest == null || TailAction == null || !Live) return;
            try
            {
                // Paused: nothing moves and the last position is kept, so a view
                // relocated while paused is still seen as placed on resume.
                if (Game.Instance == null || Game.Instance.IsPaused) { _pausedSinceLast = true; return; }
                bool afterPause = _pausedSinceLast;
                _pausedSinceLast = false;
                float deltaTime = Time.deltaTime;
                Vector3 position = _view.transform.position;
                float speed = 0;
                bool placed = false;
                if (_hasLastPosition && deltaTime > 0)
                {
                    Vector3 travel = position - _lastPosition;
                    float rise = Math.Abs(travel.y);
                    travel.y = 0;
                    float meters = travel.magnitude;
                    placed = SalamanderTailGait.IsPlacement(meters, rise, afterPause);
                    speed = placed ? 0 : meters / deltaTime;
                }
                _lastPosition = position;
                _hasLastPosition = true;
                if (LegacyGaitForReview) { _trail = null; LegacyGait(deltaTime, speed); RecordApplied(); return; }
                float clipTime = TailAction.OwnedClipTime;
                if (clipTime >= 0)
                {
                    // A new playback handle while a slap was showing is a new slap: the
                    // previous one is closed (completed or interrupted) first.
                    if (_slapping && TailAction.StartedHandles != _slapHandle)
                    {
                        if (_slapPeakTime >= SalamanderTailAnimationPolicy.ActTime) SlapsCompleted++; else SlapsInterrupted++;
                        _slapping = false;
                    }
                    if (!_slapping) { _slapping = true; SlapsBlended++; _slapPeakTime = 0f; _cycleReachedContact = false; _slapHandle = TailAction.StartedHandles; }
                    _slapPeakTime = Math.Max(_slapPeakTime, clipTime);
                    float blend = Mathf.Clamp01(clipTime / SlapBlendSeconds);
                    if (blend < 1f && _lastPose != null)
                    {
                        float w = blend * blend * (3f - 2f * blend);
                        for (int bone = 0; bone < _tail.Length; bone++)
                        {
                            _tail[bone].localPosition = Vector3.Lerp(_lastPose[bone], _tail[bone].localPosition, w);
                            _tail[bone].localRotation = Quaternion.Slerp(_lastTurn[bone], _tail[bone].localRotation, w);
                        }
                    }
                    // The pose this slap frame shows. The action's Stop samples the
                    // clip back to its rest frame during Update, before this
                    // LateUpdate sees the slap has ended, so the blend out must
                    // start from the last pose actually shown, kept here.
                    if (_outPose == null) { _outPose = new Vector3[_tail.Length]; _outTurn = new Quaternion[_tail.Length]; }
                    for (int bone = 0; bone < _tail.Length; bone++) { _outPose[bone] = _tail[bone].localPosition; _outTurn[bone] = _tail[bone].localRotation; }
                    RecordApplied();
                    return;
                }
                if (_slapping)
                {
                    // The clip ends with the tail where its strike left it (often
                    // reaching forward); the coil is laid at rest again and the
                    // pose blends from the last slap frame shown into it over
                    // SlapBlendSeconds, mirroring the blend in, so nothing snaps.
                    _slapping = false; _trail = null;
                    // Completed only if the clip reached its contact; otherwise it was cut short.
                    if (_slapPeakTime >= SalamanderTailAnimationPolicy.ActTime) { SlapsCompleted++; _cycleReachedContact = true; } else SlapsInterrupted++;
                    // _outPose holds the last slap frame shown (kept in the slap branch).
                    if (_outPose != null) _outElapsed = 0f;
                }
                Transform frame = _tailRoot.transform;
                // Uniform view scale (size changes such as Enlarge Person scale the view).
                float scale = frame.lossyScale.x;
                Vector3 waist = frame.TransformPoint(Point(_tailRest[0]));
                if (_trail == null || placed || Math.Abs(_trail.Scale - scale) > .01 * _trail.Scale)
                {
                    _trail = new SalamanderTailTrail(_tailRest, scale);
                    var seed = new double[_tailRest.Length][];
                    for (int i = 0; i < seed.Length; i++)
                    {
                        Vector3 placedPoint = frame.TransformPoint(Point(_tailRest[i]));
                        seed[i] = new double[] { placedPoint.x, placedPoint.z };
                    }
                    _trail.Seed(seed);
                    _foldsSeen = 0;
                    // A new lay forgets every cached floor (it may be another place).
                    if (_floorKnown != null) Array.Clear(_floorKnown, 0, _floorKnown.Length);
                    TrailSeeds++;
                }
                else _trail.Advance(waist.x, waist.z);
                if (_trail.FoldsFormed > _foldsSeen) { TrailFolds += _trail.FoldsFormed - _foldsSeen; }
                _foldsSeen = _trail.FoldsFormed;
                _gaitSpeed = SalamanderTailGait.Follow(_gaitSpeed, SalamanderTailGait.SpeedFactor(speed), deltaTime);
                _gaitPhase = SalamanderTailGait.Advance(_gaitPhase, _gaitSpeed, deltaTime);
                if (_planX == null) { _planX = new double[_tailRest.Length]; _planZ = new double[_tailRest.Length]; _local = new Vector3[_tailRest.Length]; }
                _trail.Fill(SalamanderTailGait.IdleAmplitude * scale * (1f - _gaitSpeed), _gaitPhase, _planX, _planZ);
                float waistFloor;
                bool waistGround = Floor(_tailRest.Length, waist, scale, out waistFloor);
                // Each point follows its own floor only while that floor stays on its
                // neighbour's storey; otherwise it keeps the neighbour's floor.
                float neighbourFloor = waistFloor;
                for (int i = 0; i < _local.Length; i++)
                {
                    Vector3 rest = frame.TransformPoint(Point(_tailRest[i]));
                    var world = new Vector3((float)_planX[i], rest.y, (float)_planZ[i]);
                    float floor;
                    if (i > 0 && waistGround)
                    {
                        if (Floor(i, world, scale, out floor) && SalamanderTailGait.SameStorey(neighbourFloor, floor, scale)) neighbourFloor = floor;
                        else FloorStoreyHolds++;
                        world.y += neighbourFloor - waistFloor;
                    }
                    _local[i] = frame.InverseTransformPoint(world);
                }
                if (_lastPose == null) { _lastPose = new Vector3[_tail.Length]; _lastTurn = new Quaternion[_tail.Length]; }
                for (int bone = 0; bone < _tail.Length; bone++)
                {
                    _tail[bone].localPosition = _local[bone];
                    // Yaw about the vertical, then pitch in the vertical plane:
                    // the cross-section never rolls (see HeadingTurnDegrees).
                    Vector3 restSegment = Point(_tailRest[bone + 1]) - Point(_tailRest[bone]);
                    Vector3 laidSegment = _local[bone + 1] - _local[bone];
                    Quaternion yaw = Quaternion.AngleAxis((float)SalamanderTailTrail.HeadingTurnDegrees(
                        restSegment.x, restSegment.z, laidSegment.x, laidSegment.z), Vector3.up);
                    _tail[bone].localRotation = Quaternion.FromToRotation(yaw * restSegment, laidSegment) * yaw;
                    if (_outElapsed < SlapBlendSeconds && _outPose != null)
                    {
                        float u = Mathf.Clamp01(_outElapsed / SlapBlendSeconds);
                        float w = u * u * (3f - 2f * u);
                        _tail[bone].localPosition = Vector3.Lerp(_outPose[bone], _tail[bone].localPosition, w);
                        _tail[bone].localRotation = Quaternion.Slerp(_outTurn[bone], _tail[bone].localRotation, w);
                    }
                    _lastPose[bone] = _tail[bone].localPosition;
                    _lastTurn[bone] = _tail[bone].localRotation;
                }
                if (_outElapsed < SlapBlendSeconds)
                {
                    _outElapsed += deltaTime;
                    if (_outElapsed >= SlapBlendSeconds)
                    {
                        SlapsBlendedOut++;
                        // One slap seen through: blended in, reached contact, ended and blended out.
                        if (_cycleReachedContact) SlapsFullCycles++;
                        _cycleReachedContact = false;
                    }
                }
                GaitFrames++;
                GaitPeakSpeed = Math.Max(GaitPeakSpeed, _gaitSpeed);
                TrailPeakTravel = Math.Max(TrailPeakTravel, (float)_trail.Travelled);
                for (int i = 0; i < _local.Length; i++)
                    GaitPeakOffset = Math.Max(GaitPeakOffset, (_local[i] - Point(_tailRest[i])).magnitude);
                RecordApplied();
            }
            catch (Exception) { _tail = null; DriverStopped = true; }
        }

        // The tail as this frame's LateUpdate left it, in world space: what the
        // camera renders. Read by guarded observation, which runs in Update.
        private void RecordApplied()
        {
            if (_tail == null || _tailRest == null) return;
            if (_applied == null) _applied = new Vector3[_tailRest.Length];
            for (int bone = 0; bone < _tail.Length; bone++) _applied[bone] = _tail[bone].position;
            int last = _tail.Length - 1;
            _applied[_tailRest.Length - 1] = _tail[last].TransformPoint(Point(_tailRest[last + 1]) - Point(_tailRest[last]));
            AppliedFrame = Time.frameCount;
        }

        // The released VIS-029 wave, kept only so a review can film it against
        // the trail on the same live view (LegacyGaitForReview).
        private void LegacyGait(float deltaTime, float speed)
        {
            if (TailAction.PlayingOwnedClip) { _gaitWeight = 0; return; }
            if (Game.Instance == null || Game.Instance.IsPaused) return;
            _gaitSpeed = SalamanderTailGait.Follow(_gaitSpeed, SalamanderTailGait.SpeedFactor(speed), deltaTime);
            _gaitPhase = SalamanderTailGait.Advance(_gaitPhase, _gaitSpeed, deltaTime);
            _gaitWeight = Math.Min(1f, _gaitWeight + deltaTime / SalamanderTailGait.BlendSeconds);
            float[][] points = SalamanderTailGait.Points(_tailRest,
                SalamanderTailGait.Amplitude(_gaitSpeed) * _gaitWeight, _gaitPhase);
            for (int bone = 0; bone < _tail.Length; bone++)
            {
                Vector3 from = Point(points[bone]), to = Point(points[bone + 1]);
                _tail[bone].localPosition = from;
                _tail[bone].localRotation = Quaternion.FromToRotation(
                    Point(_tailRest[bone + 1]) - Point(_tailRest[bone]), to - from);
            }
            GaitFrames++;
            GaitPeakSpeed = Math.Max(GaitPeakSpeed, _gaitSpeed);
        }

        // The native movement agent's floor ray (from 2 m above, 100 m down, on
        // the layers it uses), ignoring this unit's own colliders: the highest
        // other surface under the point. One cached answer per slot (the eleven
        // tail points and the waist), asked again only once the point has moved
        // a few centimetres in plan; the ray shares one preallocated hit buffer.
        private bool Floor(int slot, Vector3 point, float scale, out float height)
        {
            if (_floorKnown == null)
            {
                int slots = _tailRest.Length + 1;
                _floorKnown = new bool[slots]; _floorFound = new bool[slots];
                _floorX = new float[slots]; _floorZ = new float[slots]; _floorY = new float[slots]; _floorOrigin = new float[slots];
            }
            float dx = point.x - _floorX[slot], dz = point.z - _floorZ[slot];
            float requery = FloorRequeryMeters * scale;
            // Keyed on the query point's height too: the same x/z on another level
            // (a stacked walkway, a relocation) is asked again.
            if (_floorKnown[slot] && dx * dx + dz * dz < requery * requery && Math.Abs(point.y - _floorOrigin[slot]) < FloorRequeryHeight * scale)
            {
                height = _floorY[slot];
                return _floorFound[slot];
            }
            height = 0;
            bool found = false;
            int hits = Physics.RaycastNonAlloc(point + Vector3.up * 2f, Vector3.down, FloorHits, 100f, FloorMask);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = FloorHits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(_view.transform)) continue;
                if (!found || hit.point.y > height) { height = hit.point.y; found = true; }
            }
            _floorKnown[slot] = true; _floorFound[slot] = found;
            _floorX[slot] = point.x; _floorZ[slot] = point.z; _floorY[slot] = height; _floorOrigin[slot] = point.y;
            FloorQueries++;
            return found;
        }

        /// <summary>Plan distance (at scale 1) a point moves before its floor is asked again.</summary>
        internal const float FloorRequeryMeters = .04f;
        /// <summary>Height change (at scale 1) of a query point that asks its floor again.</summary>
        internal const float FloorRequeryHeight = .25f;
        private static readonly RaycastHit[] FloorHits = new RaycastHit[32];

        internal const int FloorMask = 0x200101;
        /// <summary>Seconds of the slap over which the tail blends from its last trail pose into the clip.</summary>
        internal const float SlapBlendSeconds = .4f;
        /// <summary>Review-only: film the released VIS-029 wave on the same view. Never set by gameplay.</summary>
        internal static bool LegacyGaitForReview { get; set; }

        /// <summary>World positions of the eleven tail points (waist first), from the owned bones; null when not driven.</summary>
        internal Vector3[] TailWorldPoints()
        {
            if (_tail == null || _tailRest == null) return null;
            var result = new Vector3[_tailRest.Length];
            for (int bone = 0; bone < _tail.Length; bone++) result[bone] = _tail[bone].position;
            int last = _tail.Length - 1;
            result[_tailRest.Length - 1] = _tail[last].TransformPoint(Point(_tailRest[last + 1]) - Point(_tailRest[last]));
            return result;
        }

        internal int SlapsBlended { get; private set; }
        internal int SlapsCompleted { get; private set; }
        /// <summary>Slaps whose clip stopped before its contact time.</summary>
        internal int SlapsInterrupted { get; private set; }
        /// <summary>Slap endings whose blend from the clip's last pose into the re-laid coil has finished.</summary>
        internal int SlapsBlendedOut { get; private set; }
        /// <summary>Single slaps seen through in order: blended in, reached contact, ended and finished blending out (no other slap between).</summary>
        internal int SlapsFullCycles { get; private set; }
        /// <summary>Reversals that formed a fold in the laid trail, across lays.</summary>
        internal int TrailFolds { get; private set; }
        /// <summary>Tail-point frames whose own floor was refused as another storey (the neighbour's floor kept).</summary>
        internal int FloorStoreyHolds { get; private set; }
        private bool _pausedSinceLast, _cycleReachedContact;
        private int _slapHandle;
        private int _foldsSeen;
        internal int FloorQueries { get; private set; }
        /// <summary>True once a fault stopped the tail driver (the body stays live).</summary>
        internal bool DriverStopped { get; private set; }
        /// <summary>Time.frameCount of the last LateUpdate that posed the tail.</summary>
        internal int AppliedFrame { get; private set; }

        /// <summary>A copy of the tail as the last LateUpdate posed it (world, waist first); null before the first.</summary>
        internal Vector3[] AppliedTailWorld()
        {
            return _applied == null ? null : (Vector3[])_applied.Clone();
        }
        /// <summary>The authored plan length of each tail segment at the current view scale (waist first); null before the tail is bound.</summary>
        internal float[] RestPlanSegments()
        {
            if (_tailRest == null || _tailRoot == null) return null;
            float scale = _tailRoot.transform.lossyScale.x;
            var result = new float[_tailRest.Length - 1];
            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector2(_tailRest[i + 1][0] - _tailRest[i][0], _tailRest[i + 1][2] - _tailRest[i][2]).magnitude * scale;
            return result;
        }

        internal int TrailSeeds { get; private set; }
        internal float TrailPeakTravel { get; private set; }

        internal int GaitFrames { get; private set; }
        internal float GaitPeakSpeed { get; private set; }
        internal float GaitPeakOffset { get; private set; }

        /// <summary>Development evidence: "frames=N,peakSpeed=F,peakOffset=M,stopped=B".</summary>
        internal string DescribeGait()
        {
            return "frames=" + GaitFrames + ",peakSpeed=" +
                GaitPeakSpeed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) +
                ",peakOffset=" + GaitPeakOffset.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                ",stopped=" + (_tail == null && _tailRest != null) +
                ",trail=" + (LegacyGaitForReview ? "legacy" : "on") + ",seeds=" + TrailSeeds + ",slaps=" + SlapsBlended +
                ",slapsCompleted=" + SlapsCompleted + ",slapsInterrupted=" + SlapsInterrupted + ",slapsBlendedOut=" + SlapsBlendedOut + ",slapsFullCycles=" + SlapsFullCycles + ",trailFolds=" + TrailFolds + ",floorStoreyHolds=" + FloorStoreyHolds + ",floorQueries=" + FloorQueries + ",driverStopped=" + DriverStopped +
                ",travel=" + TrailPeakTravel.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static Vector3 Point(float[] value) { return new Vector3(value[0], value[1], value[2]); }

        private AnimationClip BuildClip(JObject animation, Vector3[] rest)
        {
            var frames = animation["frames"].OfType<JObject>().ToArray();
            if (frames.Length != 11) throw new InvalidDataException("Original frame count.");
            var clip = new AnimationClip { name = _name + "_TailSlap", legacy = true,
                frameRate = 60, wrapMode = WrapMode.ClampForever };
            try
            {
                for (int bone = 0; bone < 10; bone++)
                {
                    var channels = Enumerable.Range(0, 7).Select(_ => new List<Keyframe>()).ToArray();
                    Quaternion previous = Quaternion.identity;
                    foreach (var frame in frames)
                    {
                        float time = (float)frame["time"];
                        Vector3[] points = Points(frame["points"]);
                        Quaternion rotation = Quaternion.FromToRotation(rest[bone + 1] - rest[bone], points[bone + 1] - points[bone]);
                        if (Quaternion.Dot(previous, rotation) < 0)
                            rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                        previous = rotation;
                        float[] values = { points[bone].x, points[bone].y, points[bone].z,
                            rotation.x, rotation.y, rotation.z, rotation.w };
                        for (int axis = 0; axis < 7; axis++) channels[axis].Add(new Keyframe(time, values[axis]));
                    }
                    string[] properties = { "localPosition.x", "localPosition.y", "localPosition.z",
                        "localRotation.x", "localRotation.y", "localRotation.z", "localRotation.w" };
                    for (int axis = 0; axis < 7; axis++)
                    {
                        Keyframe[] keys = channels[axis].ToArray();
                        // Explicit linear interpolation; no editor/tangent or
                        // target-dependent runtime deformation.
                        for (int i = 0; i < keys.Length; i++)
                        {
                            if (i > 0) keys[i].inTangent = (keys[i].value - keys[i-1].value) / (keys[i].time - keys[i-1].time);
                            if (i + 1 < keys.Length) keys[i].outTangent = (keys[i+1].value - keys[i].value) / (keys[i+1].time - keys[i].time);
                        }
                        clip.SetCurve(SalamanderTailAnimationPolicy.TailNames[bone], typeof(Transform), properties[axis],
                            new AnimationCurve(keys));
                    }
                }
                clip.EnsureQuaternionContinuity();
                return clip;
            }
            catch { UnityEngine.Object.DestroyImmediate(clip); throw; }
        }

        private static Vector3[] Points(JToken value)
        {
            var rows = value as JArray;
            if (rows == null || rows.Count != 11) throw new InvalidDataException("Original tail point count.");
            return rows.Select(row => {
                float[] p = row.Values<float>().ToArray();
                if (p.Length != 3 || p.Any(v => !Finite(v))) throw new InvalidDataException("Original finite tail point.");
                return new Vector3(p[0], p[1], p[2]);
            }).ToArray();
        }
        private static bool Finite(float value) { return SalamanderTailAnimationPolicy.Finite(value); }
        private bool Owned(Material material)
        { return material != null && material.name.StartsWith(_name + "_Material", StringComparison.Ordinal); }

        internal UnityEngine.Object[] BorrowedResources()
        { return _nativeSet == null ? new UnityEngine.Object[0] : new UnityEngine.Object[] { _nativeSet }
            .Concat(_nativeActions).Concat(_nativeActions.SelectMany(action => action.Clips ?? new AnimationClip[0])
                .Where(clip => clip != null)).Distinct().ToArray(); }

        internal UnityEngine.Object[] CaptureOwnedResources()
        {
            var result = new HashSet<UnityEngine.Object>(new UnityEngine.Object[] {
                _mesh, _paint, _material, _tailRoot, _player, _clip, TailAction, _ownedSet }.Where(value => value != null));
            if (_tailRoot != null) foreach (Transform t in _tailRoot.GetComponentsInChildren<Transform>(true))
            { result.Add(t); result.Add(t.gameObject); }
            if (_view != null)
            {
                foreach (var renderer in _view.GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials.Where(Owned)) result.Add(material);
                var driven = ExpandedSummoningPteranodonViewPatch.ControllerMaterials(
                    _view.GetComponentInChildren<StandardMaterialController>(true));
                if (driven != null) foreach (var material in driven.Where(Owned)) result.Add(material);
            }
            return result.ToArray();
        }

        internal void Release()
        {
            if (_released) return;
            var resources = CaptureOwnedResources();
            Exception failure = null;
            try { if (TailAction != null) TailAction.StopOwnedPlayback(); }
            catch (Exception error) { failure = error; }
            var manager = _view == null ? null : _view.AnimationManager;
            try { if (manager != null && ReferenceEquals(manager.AnimationSet, _ownedSet)) manager.AnimationSet = _nativeSet; }
            catch (Exception error) { failure = error; }
            if (_swapped)
            {
                foreach (Skin row in _skins.Where(row => row.Renderer != null))
                {
                    row.Renderer.sharedMesh = row.Mesh; row.Renderer.bones = row.Bones;
                    row.Renderer.sharedMaterials = row.Materials; row.Renderer.quality = row.Quality;
                }
                _swapped = false;
                try { ExpandedSummoningPteranodonViewPatch.ReinitializeMaterialController(_view); }
                catch (Exception error) { failure = error; }
            }
            if (manager != null && _ownedSet != null && ReferenceEquals(manager.AnimationSet, _ownedSet))
                throw new InvalidOperationException("Live manager still references owned action set; cleanup remains retryable.", failure);
            // Never destroy native body/equipment/set/action/clip references.
            foreach (var material in resources.OfType<Material>()) if (material != null) UnityEngine.Object.DestroyImmediate(material);
            foreach (var value in new UnityEngine.Object[] { _ownedSet, TailAction, _clip, _tailRoot, _mesh, _paint })
                if (value != null) UnityEngine.Object.DestroyImmediate(value);
            _released = true;
            if (failure != null) throw new InvalidOperationException("Human/tail cleanup encountered a native error.", failure);
        }

        private void OnDestroy() { try { Release(); } catch (Exception) { /* Let native teardown finish. */ } }
    }

    [HarmonyPatch(typeof(UnitEntityView), "OnDestroy")]
    internal static class SalamanderHumanVisualTeardown
    {
        private static void Prefix(UnitEntityView __instance)
        {
            var owned = __instance == null ? null : __instance.GetComponent<SalamanderHumanVisualAttachment>();
            if (owned != null) try { owned.Release(); } catch (Exception) { /* Native teardown must complete. */ }
        }
    }
}
