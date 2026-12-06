using Harmony12;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// A separately owned Improved Feint (Call of the Wild, verified by identity) makes feinting a move action; it
    /// applies to Gun Twirling's feint as to any feint. Without it the feint stays a standard action.
    /// </summary>
    internal static class GunTwirlingFeintAction
    {
        internal static bool IsMove(AbilityData ability)
        {
            GritFeatsModule.Set set = GritFeatsModule.Blueprints;
            return ability != null && set != null && ReferenceEquals(ability.Blueprint, set.Feint) &&
                GritFeatsModule.ImprovedFeint != null && ability.Caster != null &&
                ability.Caster.HasFact(GritFeatsModule.ImprovedFeint);
        }
    }

    [HarmonyPatch(typeof(UnitUseAbility), MethodType.Constructor,
        typeof(UnitCommand.CommandType), typeof(AbilityData), typeof(TargetWrapper))]
    internal static class GunTwirlingFeintCommandTypePatch
    {
        private static void Prefix(ref UnitCommand.CommandType __0, AbilityData __1)
        {
            if (GunTwirlingFeintAction.IsMove(__1)) __0 = UnitCommand.CommandType.Move;
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_ActionType")]
    internal static class GunTwirlingFeintActionTypePatch
    {
        private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
        {
            if (GunTwirlingFeintAction.IsMove(__instance)) __result = UnitCommand.CommandType.Move;
        }
    }

    [HarmonyPatch(typeof(AbilityData), "get_RuntimeActionType")]
    internal static class GunTwirlingFeintRuntimeActionTypePatch
    {
        private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
        {
            if (GunTwirlingFeintAction.IsMove(__instance)) __result = UnitCommand.CommandType.Move;
        }
    }
}
