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
    /// the off-hand attack repeating the main-hand arm's motion. A pistol held in the off hand alone (or beside another
    /// weapon) has the same off-hand attack and uses the same clips (PistolAttackStylePolicy). A pistol in the main hand
    /// with no pistol in the off hand keeps its established style.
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
            if (PistolAttackStylePolicy.UsesExtendedHandStyle(offHand, IsEarlyPistol(offHand ? primary : secondary)))
                __result = DualStyle;
        }
    }
}
