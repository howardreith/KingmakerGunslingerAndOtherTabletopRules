using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.View.Animation;
using KingmakerGunslinger.Actions;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Working presentation default for two held early pistols (owner visual decision pending): both pistols use the
    /// native Fencing clips, whose main-hand and off-hand attacks each extend the attacking hand toward the target, so
    /// each shot is fired visibly from its own pistol. The native survey of the inherited PiercingOneHanded clips showed
    /// the off-hand attack repeating the main-hand arm's motion. A pistol held in the off hand without a second pistol
    /// keeps its established stance and takes the Fencing clip for its attack only (OffHandPistolAttackClipPatch). A
    /// pistol in the main hand with no pistol in the off hand keeps its established style.
    /// </summary>
    [HarmonyPatch(typeof(ItemEntityWeapon), "GetAnimationStyle", new[] { typeof(bool) })]
    internal static class DualPistolAnimationStylePatch
    {
        internal const WeaponAnimationStyle DualStyle = WeaponAnimationStyle.Fencing;

        private static readonly ConditionalWeakTable<BlueprintItemWeapon, object> EarlyPistols =
            new ConditionalWeakTable<BlueprintItemWeapon, object>();
        private static readonly ConditionalWeakTable<BlueprintItemWeapon, object> Others =
            new ConditionalWeakTable<BlueprintItemWeapon, object>();

        private static bool IsEarlyPistol(ItemEntityWeapon weapon)
        {
            BlueprintItemWeapon blueprint = weapon == null ? null : weapon.Blueprint;
            if (blueprint == null) return false;
            object marker;
            if (EarlyPistols.TryGetValue(blueprint, out marker)) return true;
            if (Others.TryGetValue(blueprint, out marker)) return false;
            bool early = ExactEquippedFirearmResolver.IsEarlyPistol(weapon);
            (early ? EarlyPistols : Others).Add(blueprint, null);
            return early;
        }

        private static void Postfix(ItemEntityWeapon __instance, ref WeaponAnimationStyle __result)
        {
            if (__instance == null || __instance.IsShield || !IsEarlyPistol(__instance)) return;
            UnitDescriptor wielder = __instance.Wielder;
            if (wielder == null || wielder.Body == null) return;
            ItemEntityWeapon primary = wielder.Body.PrimaryHand == null ? null : wielder.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon secondary = wielder.Body.SecondaryHand == null ? null : wielder.Body.SecondaryHand.MaybeWeapon;
            if (ReferenceEquals(primary, secondary)) return;
            bool offHand = ReferenceEquals(__instance, secondary);
            if (!offHand && !ReferenceEquals(__instance, primary)) return;
            if (PistolAttackStylePolicy.UsesExtendedHandStyle(offHand, IsEarlyPistol(offHand ? primary : secondary), false))
                __result = DualStyle;
        }

        /// <summary>True for an early pistol held in the off hand of its wielder.</summary>
        internal static bool IsOffHandEarlyPistol(ItemEntityWeapon weapon)
        {
            if (weapon == null || weapon.IsShield || !IsEarlyPistol(weapon)) return false;
            UnitDescriptor wielder = weapon.Wielder;
            return wielder != null && wielder.Body != null && wielder.Body.SecondaryHand != null &&
                ReferenceEquals(wielder.Body.SecondaryHand.MaybeWeapon, weapon);
        }
    }

    /// <summary>
    /// The attack of a pistol held in the off hand always plays the extended-hand (Fencing) off-hand clip, so the barrel
    /// follows the shot. With two pistols the weapon's style already selects it; for a pistol held in the off hand alone
    /// or beside another weapon, the native attack handle is re-pointed here, when it is created and before it plays.
    /// The variant chosen natively is kept within the new clip set's count (no extra random draw).
    /// </summary>
    [HarmonyPatch(typeof(Kingmaker.UnitLogic.Commands.AttackHandInfo), "CreateAnimationHandleForAttack")]
    internal static class OffHandPistolAttackClipPatch
    {
        private static long _applied;

        internal static long Applied { get { return System.Threading.Interlocked.Read(ref _applied); } }

        private static void Postfix(Kingmaker.UnitLogic.Commands.AttackHandInfo __instance)
        {
            try
            {
                var handle = __instance == null ? null : __instance.AnimationHandle;
                if (handle == null || handle.AttackWeaponStyle == DualPistolAnimationStylePatch.DualStyle ||
                    !DualPistolAnimationStylePatch.IsOffHandEarlyPistol(__instance.Weapon) ||
                    !PistolAttackStylePolicy.UsesExtendedHandStyle(true, false, true)) return;
                var action = handle.Action as Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionHandAttack;
                if (action == null || !action.HasSetting(DualPistolAnimationStylePatch.DualStyle)) return;
                handle.AttackWeaponStyle = DualPistolAnimationStylePatch.DualStyle;
                int variants = handle.VariantsCount;
                handle.Variant = variants > 0 ? handle.Variant % variants : 0;
                System.Threading.Interlocked.Increment(ref _applied);
            }
            catch (System.Exception exception)
            {
                KingmakerGunslinger.Bootstrap.ModContext context;
                if (KingmakerGunslinger.Bootstrap.ModContext.TryGet(out context))
                    context.Logger.Failure("presentation", "off-hand-pistol-clip.failed",
                        "The off-hand pistol attack kept its inherited clip; the shot itself is unaffected.", exception);
            }
        }
    }
}
