using System;
using System.Linq;
using Kingmaker.Assets.Visual;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using UnityEngine;

namespace KingmakerGunslinger.Summoning
{
    // The measured Free Hands rig has no Character avatar. Native hand equipment
    // explicitly refuses such rigs, so this exact summon instantiates only its
    // existing weapon's native visual under its measured right palm. This is
    // presentation, never an item, attack, animation or loot replacement.
    public sealed class BarbazuGlaiveView34 : MonoBehaviour
    {
        internal const string GlaiveGuid = "804dc1aecc9f43b9bcad0c48547c8b28";
        // Native WP_GlaiveBandits is lengthwise local Y. Body04 measured its
        // contact basis and the target surface: map that axis into the palm's
        // thrust direction, retaining the native rig animation and weapon mesh.
        internal static readonly Vector3 GripPosition = new Vector3(-0.2389f, 0.075f, 0.0997f);
        internal static readonly Quaternion GripRotation =
            new Quaternion(0.521334f, 0.521334f, 0.477714f, 0.477714f);
        private static readonly Quaternion BladeAxisCorrection =
            Quaternion.FromToRotation(Vector3.up, new Vector3(.317f, -.495f, -.863f).normalized);
        private UnitEntityView _view;
        private UnitEntityData _owner;
        private GameObject _model;
        private Vector3 _buttInModel;
        private Vector3 _tipInModel;
        private Vector3[] _boundsInModel;
        private Quaternion _nativeGripRotation;
        private string _weaponGuid = GlaiveGuid;
        internal GameObject Model { get { return _model; } }
        internal string Status { get; private set; }
        internal int LateUpdates { get; private set; }
        internal int ObservedEquipmentSet { get; private set; }
        internal string ObservedWeaponGuid { get; private set; }
        internal int LastRefreshUnityFrame { get; private set; }
        internal bool WalkingCarrySampled { get; private set; }
        internal float WalkingPitch { get; private set; }
        internal float NativeLowEndHeight { get; private set; }
        internal float RenderedLowEndHeight { get; private set; }
        internal bool ObserveNativeWalkingGrip { get; set; }
        internal Vector3 ButtPosition { get { return _model.transform.TransformPoint(_buttInModel); } }
        internal Vector3 TipPosition { get { return _model.transform.TransformPoint(_tipInModel); } }
        internal MeshFilter BladeMesh { get; private set; }
        internal int BoundCornerCount { get { return _boundsInModel.Length; } }
        internal Vector3 BoundCorner(int index) { return _model.transform.TransformPoint(_boundsInModel[index]); }


        internal void Configure(UnitEntityView view, SkinnedMeshRenderer body, bool iceDevil = false)
        {
            _owner = view.EntityData as UnitEntityData;
            bool exactIce = _owner != null && IceDevilVisualPolicy40.IsExactIdentity(
                IceDevilVisualPolicy40.Key, _owner.Blueprint.AssetGuid, _owner.Blueprint.name,
                _owner.Blueprint.Prefab?.AssetId);
            bool exactBarbazu = _owner != null && _owner.Blueprint.AssetGuid == "182032f380314a7581d0016c443945a2" &&
                _owner.Blueprint.name == "KMG_Summoning_Unit_BeardedDevil" &&
                _owner.Blueprint.Prefab?.AssetId == TheropodVisualPolicy.DonorPrefabGuid;
            if (iceDevil ? !exactIce : !exactBarbazu)
                throw new InvalidOperationException("Owned infernal polearm view identity mismatch.");
            var profile = iceDevil ? IceDevilMartialProfile40.For(_owner) : null;
            if (iceDevil && profile?.Spear == null)
                throw new InvalidOperationException("Owned Ice spear profile absent.");
            _weaponGuid = iceDevil ? profile.Spear.AssetGuid : GlaiveGuid;
            // Preserve the qualified Barbazu grip and native hand animation;
            // Ice uses the same measured palm with its own native spear mesh.
            // The blueprint default, rather than the current item, also works
            // on a cold load in natural/disarmed mode. No item is created here.
            var glaive = _owner.Blueprint.Body.PrimaryHand as BlueprintItemWeapon;
            if (glaive == null || glaive.AssetGuid != _weaponGuid || glaive.VisualParameters.Model == null)
                throw new InvalidOperationException("Owned Barbazu glaive native model dependency absent.");
            var palm = body.bones.Single(value => value.name == "R_Palm");
            _view = view;
            _model = UnityEngine.Object.Instantiate(glaive.VisualParameters.Model);
            if (_model == null) throw new InvalidOperationException("Owned Barbazu native glaive model did not instantiate.");
            _model.name = iceDevil ? "KMG_IceDevilOwnedSpear" : "KMG_BarbazuOwnedGlaive";
            _model.transform.SetParent(palm, false);
            _model.transform.localPosition = GripPosition;
            _model.transform.localRotation = GripRotation;
            _model.transform.localScale = Vector3.one;
            var blade = _model.GetComponentsInChildren<MeshFilter>(true).Single(value => value.sharedMesh != null);
            BladeMesh = blade;
            Quaternion meshFrame = Quaternion.Inverse(_model.transform.rotation) * blade.transform.rotation;
            _nativeGripRotation = GripRotation * meshFrame * BladeAxisCorrection * Quaternion.Inverse(meshFrame);
            _model.transform.localRotation = _nativeGripRotation;
            Bounds bounds = blade.sharedMesh.bounds;
            // The measured native glaive's blade is at local max Y.
            _buttInModel = _model.transform.InverseTransformPoint(blade.transform.TransformPoint(
                new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)));
            _tipInModel = _model.transform.InverseTransformPoint(blade.transform.TransformPoint(
                new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)));
            if (!iceDevil)
            {
                // Stock mesh vertices are unreadable. Its complete transformed
                // bounds enclose its visible thickness, unlike the centerline.
                _boundsInModel = new Vector3[8];
                for (int index = 0; index < _boundsInModel.Length; index++)
                {
                    Vector3 corner = new Vector3(
                        (index & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (index & 4) == 0 ? bounds.min.y : bounds.max.y,
                        (index & 2) == 0 ? bounds.min.z : bounds.max.z);
                    _boundsInModel[index] = _model.transform.InverseTransformPoint(blade.transform.TransformPoint(corner));
                }
            }
            // Only this clone's optional legacy snap can write its transform.
            foreach (var snap in _model.GetComponentsInChildren<WeaponSnap>(true)) snap.enabled = false;
            Status = "native-model:owned-palm";
            Refresh();
        }
        private void LateUpdate() { Refresh(); LateUpdates++; }
        internal void RefreshGripForReview() { Refresh(); }
        private void Refresh()
        {
            if (_model == null) return;
            var weapon = _owner == null || _owner.Destroyed ? null : _owner.Body.PrimaryHand.MaybeWeapon;
            bool visible = _view != null && _owner != null && !_owner.Destroyed && _owner.IsInState &&
                weapon != null && weapon.Blueprint.AssetGuid == _weaponGuid && weapon.Wielder != null &&
                ReferenceEquals(weapon.Wielder.Unit, _owner) && weapon.HoldingSlot != null &&
                ReferenceEquals(weapon.HoldingSlot.MaybeItem, weapon) && !weapon.IsLootable;
            ObservedEquipmentSet = _owner == null || _owner.Destroyed ? -1 : _owner.Body.CurrentHandEquipmentSetIndex;
            ObservedWeaponGuid = weapon?.Blueprint?.AssetGuid;
            LastRefreshUnityFrame = Time.frameCount;
            if (_model.activeSelf != visible) _model.SetActive(visible);
            if (_weaponGuid == GlaiveGuid) RefreshBarbazuCarry(visible);
        }

        private void RefreshBarbazuCarry(bool visible)
        {
            var model = _model.transform;
            model.localRotation = _nativeGripRotation;
            WalkingCarrySampled = false;
            WalkingPitch = 0f;
            NativeLowEndHeight = RenderedLowEndHeight = 0f;
            if (!visible || !(_owner.Commands.Move is UnitMoveTo move) || move.IsFinished ||
                _view.MovementAgent == null || _view.MovementAgent.Velocity.sqrMagnitude < .0025f ||
                _owner.Commands.Raw.OfType<UnitAttack>().Any(attack => !attack.IsFinished))
                return;

            // The selected trail rose up to about 0.074 m above the actor
            // beneath the old centerline. Leave margin on the full bound.
            const float clearance = .10f;
            Vector3 lowEnd = LowestBoundCorner();
            WalkingCarrySampled = true;
            NativeLowEndHeight = RenderedLowEndHeight = lowEnd.y - _owner.Position.y;
            if (ObserveNativeWalkingGrip || NativeLowEndHeight >= clearance) return;
            float targetHeight = _owner.Position.y + clearance;
            if (model.position.y <= targetHeight) return;
            Quaternion grip = model.rotation;
            // Raising a corner can expose another low corner. Re-evaluate the
            // same stock bound after each small, held-pivot correction.
            for (int adjustment = 0; adjustment < 3 && lowEnd.y < targetHeight - .0001f; adjustment++)
            {
                Vector3 arm = lowEnd - model.position;
                Vector3 horizontal = Vector3.ProjectOnPlane(arm, Vector3.up);
                if (arm.sqrMagnitude < .0001f) break;
                if (horizontal.sqrMagnitude < .0001f)
                    horizontal = -Vector3.ProjectOnPlane(_view.MovementAgent.Velocity, Vector3.up);
                if (horizontal.sqrMagnitude < .0001f) break;
                float neededY = Mathf.Clamp(targetHeight - model.position.y, -arm.magnitude, arm.magnitude);
                float neededHorizontal = Mathf.Sqrt(Mathf.Max(0f, arm.sqrMagnitude - neededY * neededY));
                Vector3 desired = horizontal.normalized * neededHorizontal + Vector3.up * neededY;
                model.rotation = Quaternion.FromToRotation(arm, desired) * model.rotation;
                lowEnd = LowestBoundCorner();
            }
            WalkingPitch = Quaternion.Angle(grip, model.rotation);
            RenderedLowEndHeight = lowEnd.y - _owner.Position.y;
        }

        private Vector3 LowestBoundCorner()
        {
            Vector3 lowest = BoundCorner(0);
            for (int index = 1; index < BoundCornerCount; index++)
            {
                Vector3 corner = BoundCorner(index);
                if (corner.y < lowest.y) lowest = corner;
            }
            return lowest;
        }
        internal void Release()
        {
            enabled = false;
            if (_model != null) UnityEngine.Object.DestroyImmediate(_model);
            _model = null; BladeMesh = null; _view = null; _owner = null; Status = "released";
        }
        private void OnDestroy() { Release(); }
    }
}
