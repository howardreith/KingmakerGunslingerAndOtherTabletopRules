using System;
using System.Collections.Generic;
using System.Threading;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.ResourceLinks;
using Kingmaker.Utility;
using Kingmaker.Visual.Particles;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// The visible discharge of a firearm shot, bound to the pistol that fired it. At the projectile's launch frame (the
    /// moment the engine resolves the shot) a short native fire burst is spawned at the authored <c>Muzzle</c> marker of
    /// the exact weapon that owns the shot's attack roll, in whichever hand holds it, facing the target. The inherited
    /// bolt itself is hidden (<see cref="FirearmProjectileVisualPatch"/>), so the shot reads as leaving that muzzle.
    /// </summary>
    internal static class FirearmMuzzleDischargeCue
    {
        /// <summary>Native fire cast burst shared by Fireball, Scorching Ray and the fire common projectile.</summary>
        internal const string FlashPrefabAssetId = "2c17c9fd2d8a2314cb1efe869dba4b4a";
        internal const float FlashScale = 0.3f;
        internal const float FlashLifetimeSeconds = 1.2f;

        private static GameObject _prefab;
        private static bool _loadFailed;
        private static long _spawned, _missingMuzzle;

        internal static long Spawned { get { return Interlocked.Read(ref _spawned); } }
        internal static long MissingMuzzle { get { return Interlocked.Read(ref _missingMuzzle); } }

        internal static Transform FindMuzzle(UnitEntityData launcher, ItemEntityWeapon weapon, out bool offHand)
        {
            offHand = false;
            if (launcher == null || weapon == null || launcher.Body == null || launcher.View == null ||
                launcher.View.HandsEquipment == null) return null;
            offHand = ReferenceEquals(launcher.Body.SecondaryHand.MaybeWeapon, weapon);
            if (!offHand && !ReferenceEquals(launcher.Body.PrimaryHand.MaybeWeapon, weapon)) return null;
            GameObject model = launcher.View.HandsEquipment.GetWeaponModel(offHand);
            int barrel = FirearmLastBarrel.Of(weapon);
            return (barrel < 0 ? null : Part(model, DoubleBarreledModels.MuzzleMarkers[barrel])) ?? MuzzleOf(model);
        }

        // Reused for the search and empty outside it.
        private static readonly List<Transform> Parts = new List<Transform>();

        internal static Transform MuzzleOf(GameObject model) { return Part(model, "Muzzle"); }

        private static Transform Part(GameObject model, string name)
        {
            if (model == null) return null;
            try
            {
                model.GetComponentsInChildren(true, Parts);
                for (int index = 0; index < Parts.Count; index++)
                    if (Parts[index].name == name) return Parts[index];
                return null;
            }
            finally { Parts.Clear(); }
        }

        /// <param name="muzzle">What <see cref="FindMuzzle"/> returned for this projectile's launcher and weapon.</param>
        internal static void Play(Projectile projectile, Transform muzzle)
        {
            if (muzzle == null)
            {
                Interlocked.Increment(ref _missingMuzzle);
                return;
            }

            GameObject prefab = Prefab();
            if (prefab == null) return;
            Vector3 toward = projectile.GetTargetPoint() - muzzle.position;
            Quaternion rotation = toward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toward) : muzzle.rotation;
            GameObject flash = FxHelper.SpawnFxOnPoint(prefab, muzzle.position, rotation);
            if (flash == null) return;
            flash.transform.localScale = flash.transform.localScale * FlashScale;
            flash.EnsureComponent<AutoDestroy>().Lifetime = FlashLifetimeSeconds;
            Interlocked.Increment(ref _spawned);
        }

        private static GameObject Prefab()
        {
            if (_prefab != null || _loadFailed) return _prefab;
            try
            {
                _prefab = new PrefabLink { AssetId = FlashPrefabAssetId }.Load();
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("presentation", "muzzle-flash.load-failed",
                        "The native muzzle flash prefab could not be loaded; shots are unaffected.", exception);
            }
            if (_prefab == null) _loadFailed = true;
            return _prefab;
        }
    }
}
