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
}
