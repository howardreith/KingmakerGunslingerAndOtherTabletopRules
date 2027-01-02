using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Gunsmithing;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// The broken condition on the exact firing (or displayed) early firearm, judged by its effective condition for the
    /// unit using it (the same wielder-aware condition misfires use): −2 on attack and damage rolls, and a critical threat
    /// only on a natural 20 with a ×2 multiplier.
    /// </summary>
    internal static class FirearmBrokenCondition
    {
        internal static bool IsBroken(UnitEntityData user, ItemEntityWeapon weapon)
        {
            FirearmDefinition definition;
            if (weapon == null || !ExactEquippedFirearmResolver.TryReadFirearmDefinition(weapon, out definition) ||
                !OfficialFirearmSupport.IsSupportedEarly(definition)) return false;
            FirearmCondition condition;
            ExactEquippedFirearmContext context;
            string reason;
            if (user != null && user.Descriptor != null &&
                ExactEquippedFirearmResolver.TryResolveItem(user.Descriptor, weapon, out context, out reason))
                condition = context.EffectiveCondition;
            else
            {
                FirearmItemStateSnapshot firearm;
                if (!FirearmRuntimeState.Service.TryGetExisting(weapon, out firearm, out reason)) return false;
                condition = firearm.Repository.State.Condition;
                // Not in a hand (an item card): another character's starter is still judged for the unit asking.
                if (user != null && !string.IsNullOrWhiteSpace(user.UniqueId))
                    condition = new BatteredFirearmRuntimeUseResolver().Evaluate(weapon, user, condition, 0).EffectiveCondition;
            }
            return FirearmBrokenConditionPolicy.Applies(definition, condition);
        }
    }

    [HarmonyPatch(typeof(RuleCalculateAttackBonusWithoutTarget), "OnTrigger", new[] { typeof(RulebookEventContext) })]
    internal static class FirearmBrokenAttackPenaltyPatch
    {
        private static void Prefix(RuleCalculateAttackBonusWithoutTarget __instance)
        {
            if (__instance != null && FirearmBrokenCondition.IsBroken(__instance.Initiator, __instance.Weapon))
                __instance.AddBonus(FirearmBrokenConditionPolicy.BrokenPenalty, null);
        }
    }

    [HarmonyPatch(typeof(RuleCalculateWeaponStats), "OnTrigger", new[] { typeof(RulebookEventContext) })]
    internal static class FirearmBrokenDamagePenaltyPatch
    {
        private static void Prefix(RuleCalculateWeaponStats __instance, out bool __state)
        {
            __state = __instance != null && FirearmBrokenCondition.IsBroken(__instance.Initiator, __instance.Weapon);
            if (__state) __instance.AddBonusDamage(FirearmBrokenConditionPolicy.BrokenPenalty);
        }

        private static void Postfix(RuleCalculateWeaponStats __instance, bool __state)
        {
            if (!__state || __instance == null || __instance.Weapon == null) return;
            // Critical threat only on a natural 20, x2 on a confirmed critical, whatever range or multiplier effects added.
            int baseEdge = __instance.Weapon.Blueprint.CriticalRollEdge;
            int baseMultiplier = __instance.Weapon.Blueprint.CriticalModifier.IntValue();
            __instance.DoubleCriticalEdge = false;
            __instance.CriticalEdgeBonus = baseEdge - FirearmBrokenConditionPolicy.CriticalEdge(true, baseEdge);
            __instance.AdditionalCriticalMultiplier =
                FirearmBrokenConditionPolicy.CriticalMultiplier(true, baseMultiplier) - baseMultiplier;
        }
    }
}
