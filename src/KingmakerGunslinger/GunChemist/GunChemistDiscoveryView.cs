using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;

namespace KingmakerGunslinger.GunChemist
{
    // The public catalog is shared with ordinary Alchemists. Filter only the local
    // selection result and only exact identities with our permanent exclusion.
    [HarmonyPatch(typeof(BlueprintFeatureSelection), "ExtractSelectionItems")]
    internal static class GunChemistDiscoveryView
    {
        private static void Postfix(BlueprintFeatureSelection __instance, UnitDescriptor beforeLevelUpUnit,
            UnitDescriptor previewUnit, ref IEnumerable<IFeatureSelectionItem> __result)
        {
            GunChemistBlueprintSet set = GunChemistRuntime.Blueprints;
            if (__result == null || set == null || !set.DiscoverySelections.Contains(__instance) ||
                !GunChemistRuntime.IsGunChemist(previewUnit ?? beforeLevelUpUnit)) return;
            var replaced = set.ReplacedBombChoices;
            __result = __result.Where(entry => entry == null || !replaced.Contains(entry.Feature)).ToArray();
        }
    }
}
