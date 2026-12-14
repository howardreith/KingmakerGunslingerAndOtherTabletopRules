using System;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// A completed respec (Kingmaker calls the success callback after the respecced model is copied back into the original
    /// unit): a creator who is no longer a Gun Chemist loses the validity of the infusions it made (mission section 4).
    /// </summary>
    [HarmonyPatch(typeof(Player), "RespecCompanion", new[] { typeof(UnitEntityData), typeof(Action) })]
    internal static class GunChemistCreatorRespecPatch
    {
        private static void Prefix(UnitEntityData unit, ref Action successCallback)
        {
            if (unit == null) return;
            Action continuation = successCallback;
            successCallback = () =>
            {
                try { GunChemistRuntime.AfterCreatorRespec(unit); }
                catch (Exception exception)
                {
                    ModContext context;
                    if (ModContext.TryGet(out context)) context.Logger.Failure("gun-chemist", "infusion.respec-invalidation-failed",
                        "The respec stood; the creator's old infusions could not be dropped now (they are checked again when fired).",
                        exception);
                }
                if (continuation != null) continuation();
            };
        }
    }
}
