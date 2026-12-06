using Harmony12;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Firing
{
    /// <summary>Applies the broken condition's attack and damage penalty to the exact firing (or displayed) item.</summary>
    internal static class FirearmBrokenCondition
    {
        internal static int Penalty(ItemEntityWeapon weapon)
        {
            if (weapon == null || !ExactEquippedFirearmResolver.IsEarlyPistol(weapon)) return 0;
            FirearmItemStateSnapshot firearm;
            string reason;
            if (!FirearmRuntimeState.Service.TryGetExisting(weapon, out firearm, out reason)) return 0;
            return FirearmBrokenConditionPolicy.AttackAndDamagePenalty(firearm.Repository.State.Condition, true);
        }
    }

    [HarmonyPatch(typeof(RuleCalculateAttackBonusWithoutTarget), "OnTrigger", new[] { typeof(RulebookEventContext) })]
    internal static class FirearmBrokenAttackPenaltyPatch
    {
        private static void Prefix(RuleCalculateAttackBonusWithoutTarget __instance)
        {
            int penalty = FirearmBrokenCondition.Penalty(__instance == null ? null : __instance.Weapon);
            if (penalty != 0) __instance.AddBonus(penalty, null);
        }
    }

    [HarmonyPatch(typeof(RuleCalculateWeaponStats), "OnTrigger", new[] { typeof(RulebookEventContext) })]
    internal static class FirearmBrokenDamagePenaltyPatch
    {
        private static void Prefix(RuleCalculateWeaponStats __instance)
        {
            int penalty = FirearmBrokenCondition.Penalty(__instance == null ? null : __instance.Weapon);
            if (penalty != 0) __instance.AddBonusDamage(penalty);
        }
    }
}
