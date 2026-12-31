using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.Items;
using Kingmaker.Visual.Particles;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityEngine;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Hides the inherited crossbow bolt of the stable cloned firearm projectile. The mechanical projectile, its
    /// flight, hit/miss resolution and impact events are unchanged; only its view's renderers are disabled.
    ///
    /// The engine assigns <c>Projectile.View</c> only after <c>Projectile.BeforeLaunch</c> returns
    /// (<c>ProjectileController.CreateView</c>), so the earlier BeforeLaunch postfix always saw a null view and never
    /// hid anything. The view is a pooled instance of the native light-crossbow bolt prefab: every renderer disabled
    /// here is re-enabled when the pool reclaims the instance, so native crossbow shots that later reuse it are
    /// unaffected.
    /// </summary>
    [HarmonyPatch(typeof(ProjectileController), "CreateView", new[] { typeof(Projectile), typeof(Vector3?) })]
    internal static class FirearmProjectileVisualPatch
    {
        private static readonly ConditionalWeakTable<GameObject, Renderer[]> Hidden =
            new ConditionalWeakTable<GameObject, Renderer[]>();
        private static long _hidden, _restored;

        internal static long HiddenViews { get { return System.Threading.Interlocked.Read(ref _hidden); } }
        internal static long RestoredViews { get { return System.Threading.Interlocked.Read(ref _restored); } }

        private static void Postfix(Projectile __0)
        {
            Projectile projectile = __0;
            if (projectile == null || projectile.View == null ||
                !ReferenceEquals(projectile.Blueprint, FirearmProjectileBlueprints.Projectile)) return;
            try
            {
                Renderer[] disabled = projectile.View.GetComponentsInChildren<Renderer>(true)
                    .Where(renderer => renderer != null && renderer.enabled).ToArray();
                foreach (Renderer renderer in disabled) renderer.enabled = false;
                Hidden.Remove(projectile.View);
                Hidden.Add(projectile.View, disabled);
                System.Threading.Interlocked.Increment(ref _hidden);
                // One search serves the record and the flash: the same shot, weapon and hand.
                bool offHand;
                Transform muzzle = FirearmMuzzleDischargeCue.FindMuzzle(projectile.Launcher,
                    projectile.AttackRoll == null ? null : projectile.AttackRoll.Weapon, out offHand);
                RecordOrigin(projectile, disabled.Length, muzzle);
                FirearmMuzzleDischargeCue.Play(projectile, muzzle);
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("presentation", "firearm-projectile.hide-failed",
                        "The firearm projectile view could not be hidden; the shot itself is unaffected.", exception);
            }
        }

        /// <summary>Re-enables exactly the renderers this patch disabled before the pool keeps the instance.</summary>
        internal static void Restore(GameObject instance)
        {
            Renderer[] disabled;
            // The pool releases every effect in the game through here. Each hidden view raises the first count and each
            // restored one the second, so equal counts mean that none is waiting.
            if (HiddenViews == RestoredViews) return;
            if (instance == null || !Hidden.TryGetValue(instance, out disabled)) return;
            Hidden.Remove(instance);
            foreach (Renderer renderer in disabled)
                if (renderer != null) renderer.enabled = true;
            System.Threading.Interlocked.Increment(ref _restored);
        }

        /// <summary>Records the projectile's actual engine origin against the firing pistol's authored muzzle.</summary>
        private static void RecordOrigin(Projectile projectile, int hiddenRenderers, Transform muzzle)
        {
            ModContext context;
            if (!ModContext.TryGet(out context)) return;
            ItemEntityWeapon weapon = projectile.AttackRoll == null ? null : projectile.AttackRoll.Weapon;
            string hand = "unknown";
            var launcher = projectile.Launcher;
            if (weapon != null && launcher != null && launcher.Body != null && launcher.View != null &&
                launcher.View.HandsEquipment != null)
            {
                bool offHand = ReferenceEquals(launcher.Body.SecondaryHand.MaybeWeapon, weapon);
                hand = offHand ? "off" : ReferenceEquals(launcher.Body.PrimaryHand.MaybeWeapon, weapon) ? "main" : "neither";
                // A weapon in neither hand flashes nowhere; the record then measures from the main hand's model.
                if (hand == "neither")
                    muzzle = FirearmMuzzleDischargeCue.MuzzleOf(launcher.View.HandsEquipment.GetWeaponModel(false));
            }
            context.Logger.Info("presentation", "firearm-projectile.hidden", string.Format(CultureInfo.InvariantCulture,
                "hand={0};item={1};sourceBone={2};launch={3};muzzleToLaunchMeters={4};renderersHidden={5}",
                hand, weapon == null ? "none" : weapon.Blueprint.name, projectile.Blueprint.SourceBone,
                projectile.LaunchPosition.ToString("F3"),
                muzzle == null ? "n/a" : Vector3.Distance(muzzle.position, projectile.LaunchPosition)
                    .ToString("F3", CultureInfo.InvariantCulture),
                hiddenRenderers));
        }
    }

    /// <summary>Restores a hidden firearm projectile view before the native pool keeps it for reuse.</summary>
    [HarmonyPatch(typeof(GameObjectsPool), "Release", new[] { typeof(GameObject) })]
    internal static class FirearmProjectilePoolReleasePatch
    {
        private static void Prefix(GameObject instance)
        {
            FirearmProjectileVisualPatch.Restore(instance);
        }
    }
}
