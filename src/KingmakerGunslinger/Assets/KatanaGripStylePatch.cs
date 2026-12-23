using Harmony12;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.View.Animation;
using KingmakerGunslinger.EasternWeapons;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Keeps the Katana's stance in step with its actual grip. The game turns a one-handed style into a two-handed one while
    /// both hands hold the weapon, but never the reverse. Call of the Wild gives the native Bastard Sword, the Katana's
    /// donor, a two-handed style, so a Katana beside a Wakizashi keeps the two-handed pose in the world. In the inventory
    /// preview that style also pulls the off hand onto the Katana's hilt; the Call of the Wild build examined corrects the
    /// preview itself, so there this only matters for builds that do not.
    /// </summary>
    [HarmonyPatch(typeof(ItemEntityWeapon), "GetAnimationStyle", new[] { typeof(bool) })]
    internal static class KatanaGripStylePatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ItemEntityWeapon __instance, ref WeaponAnimationStyle __result)
        {
            if (__result != WeaponAnimationStyle.SlashingTwoHanded || __instance == null || __instance.IsShield ||
                __instance.Blueprint == null || __instance.Blueprint.Type == null ||
                __instance.Blueprint.Type.Category != EasternWeaponCategoryRuntime.Category(EasternWeaponFamily.Katana))
                return;
            var hand = __instance.HoldingSlot as HandSlot;
            if (hand == null) return;
            if (KatanaGripStylePolicy.ShowsOneHanded(true, __instance.HoldInTwoHands,
                    hand.PairSlot != null && hand.PairSlot.HasItem))
                __result = WeaponAnimationStyle.SlashingOneHanded;
        }
    }
}
