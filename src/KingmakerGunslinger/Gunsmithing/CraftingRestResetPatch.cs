using System;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Controllers.Rest;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Gunsmithing
{
    [HarmonyPatch(typeof(RestController), "ApplyRest")]
    internal static class CraftingRestResetPatch
    {
        private static void Postfix(UnitDescriptor unit)
        {
            var set = BlueprintBootstrap.GunsmithingCrafting;
            if (unit != null && set != null && unit.HasFact(set.UsedMarker))
                unit.RemoveFact(set.UsedMarker);
        }
    }
    // The detached respec model discards the current day's crafting receipt. Only a committed respec
    // copies that model back. Keep the exact actor's spent batch across that boundary.
    [HarmonyPatch(typeof(Player), "RespecCompanion", new[] { typeof(UnitEntityData), typeof(Action) })]
    internal static class CraftingRespecReceiptPatch
    {
        private static void Prefix(UnitEntityData unit, ref Action successCallback)
        {
            var crafting = BlueprintBootstrap.GunsmithingCrafting;
            if (unit == null || crafting == null || !unit.Descriptor.HasFact(crafting.UsedMarker)) return;
            Action continuation = successCallback;
            successCallback = () =>
            {
                try
                {
                    if (!unit.Descriptor.HasFact(crafting.UsedMarker))
                        unit.Descriptor.AddFact(crafting.UsedMarker);
                }
                finally
                {
                    if (continuation != null) continuation();
                }
            };
        }
    }
}
