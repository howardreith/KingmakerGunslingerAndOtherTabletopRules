using System;
using Harmony12;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// A full attack's end (completion, interruption, denial or cancellation all pass through the native OnEnded): its
    /// Fast Ordnance chain closes and Infuse Full Attack, armed for that one full attack, switches off. UnitAttack does not
    /// override OnEnded, so the base method is the exact boundary; every other command is ignored.
    /// </summary>
    [HarmonyPatch(typeof(UnitCommand), "OnEnded", new[] { typeof(bool) })]
    internal static class FastOrdnanceFullAttackEndPatch
    {
        private static void Postfix(UnitCommand __instance)
        {
            var attack = __instance as UnitAttack;
            if (attack == null || !attack.IsFullAttack) return;
            try { GunChemistRuntime.OnFullAttackEnded(attack); }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Failure("gun-chemist", "fast-ordnance.end-failed",
                    "A full attack ended, but its Fast Ordnance state could not be closed.", exception);
            }
        }
    }

    /// <summary>
    /// A native full attack plans its attacks (UnitAttack.InitAttacks, at Init and again inside OnStart before the first
    /// attack can end the command): once the command has started, an armed Infuse Full Attack is bound to this exact command
    /// and its original target (reviews F15, F18). The Init call (also made for a queued or previewed command) binds nothing.
    /// </summary>
    [HarmonyPatch(typeof(UnitAttack), "InitAttacks")]
    internal static class FastOrdnanceFullAttackStartPatch
    {
        private static void Postfix(UnitAttack __instance)
        {
            try { GunChemistRuntime.OnFullAttackInitialized(__instance); }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Failure("gun-chemist", "fast-ordnance.arm-failed",
                    "A full attack began, but its Infuse Full Attack intent could not be bound.", exception);
            }
        }
    }
}

