using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Grit;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// Retires a released Amateur Gunslinger when a save that holds one loads (owner decision, 2026-12-09). Removes
    /// only what is attributable to it: the Amateur Gunslinger fact, the deed chosen through it when Amateur was that
    /// deed's sole source, the hidden keep marker and trade selection, and the grit pool when no class grit feature
    /// owns it. It keeps class deeds, every Extra Grit rank (a completed trade keeps its Extra Grit through the retained
    /// trade fact), other feat selections and the class resource. The feat slot spent on Amateur Gunslinger is
    /// reclaimed through ordinary retraining (respec), which no longer offers it.
    ///
    /// <para>Engine facts this relies on (decompiled 2.1.7b): UnitEntityData.PostLoad is the end-of-unit-load seam the
    /// project already uses; selection history (UnitProgressionData.m_Selections) is kept as history and grants nothing;
    /// deeds have Ranks 1, so a deed granted by both Amateur and the class is one Feature, whose recorded source decides
    /// together with the owned class levels' progression entries. A deed whose origin cannot be decided this way is
    /// kept (lossless) and logged.</para>
    /// </summary>
    internal static class AmateurRetirement
    {
        internal static void Retire(UnitDescriptor unit, string occasion)
        {
            GritFeatsModule.Set set = GritFeatsModule.Blueprints;
            if (unit == null || set == null || set.Amateur == null) return;
            Feature amateur = Find(unit, set.Amateur);
            Feature keep = Find(unit, set.KeepAmateur);
            Feature exchange = Find(unit, set.Exchange);
            if (amateur == null && keep == null && exchange == null) return;

            bool poolAtStart = set.Grit != null && unit.Resources.ContainsResource(set.Grit);
            var removedDeeds = new List<string>();
            var keptDeeds = new List<string>();
            bool addedPool = false;
            if (amateur != null)
            {
                amateur.CallComponents<AmateurGritComponent>(component => addedPool |= component.AddedResource);
                var chosen = unit.Progression.GetSelectionData(set.Amateur).SelectionsByLevel.Values
                    .SelectMany(features => features).Where(feature => feature != null).Distinct().ToList();
                foreach (BlueprintFeature deed in chosen)
                {
                    Feature owned = Find(unit, deed);
                    if (owned == null) continue;
                    bool otherSource = !ReferenceEquals(owned.Source, amateur.Source);
                    bool classGrant = GrantedByOwnedClassLevels(unit, deed);
                    if (GritFeatPolicy.RetireAmateurDeed(otherSource, classGrant))
                    {
                        unit.Progression.Features.RemoveFact(owned);
                        removedDeeds.Add(deed.name);
                    }
                    else keptDeeds.Add(deed.name + (classGrant ? "(class)" : "(other-source)"));
                }
                unit.Progression.Features.RemoveFact(amateur);
            }
            if (keep != null) unit.Progression.Features.RemoveFact(keep);
            if (exchange != null) unit.Progression.Features.RemoveFact(exchange);

            bool poolBefore = poolAtStart;
            bool hasClassGrit = GritOwnership.HasClassGrit(unit);
            bool hasPool = set.Grit != null && unit.Resources.ContainsResource(set.Grit);
            bool removedPool = false;
            if (GritFeatPolicy.RetireGritPool(hasClassGrit, hasPool))
            {
                unit.Resources.Remove(set.Grit);
                removedPool = true;
            }

            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("grit-feats", "amateur.retired", "occasion=" + occasion + ";unit=" +
                    unit.CharacterName + ";amateur=" + (amateur != null) + ";keepMarker=" + (keep != null) +
                    ";tradeSelection=" + (exchange != null) + ";tradeExtraGritKept=" +
                    (Find(unit, set.ExchangeForExtraGrit) != null) + ";removedDeeds=" +
                    string.Join(",", removedDeeds.ToArray()) + ";keptDeeds=" + string.Join(",", keptDeeds.ToArray()) +
                    ";classGrit=" + hasClassGrit + ";amateurAddedPool=" + addedPool + ";poolBefore=" + poolBefore + ";poolAfter=" +
                    (set.Grit != null && unit.Resources.ContainsResource(set.Grit)) + ";removedByRetirement=" + removedPool +
                    ";extraGritRanks=" + (set.ExtraGrit == null ? 0 : unit.Progression.Features.GetRank(set.ExtraGrit)));
        }

        private static Feature Find(UnitDescriptor unit, BlueprintFeature blueprint)
        {
            return blueprint == null ? null :
                unit.Progression.Features.Enumerable.FirstOrDefault(feature => feature.Blueprint == blueprint);
        }

        private static bool GrantedByOwnedClassLevels(UnitDescriptor unit, BlueprintFeature deed)
        {
            foreach (ClassData data in unit.Progression.Classes)
            {
                if (data == null || data.CharacterClass == null || data.CharacterClass.Progression == null) continue;
                ProgressionData progression = unit.Progression.SureProgressionData(data.CharacterClass.Progression);
                if (progression.LevelEntries.Any(entry => entry != null && entry.Level <= data.Level &&
                    entry.Features.Contains(deed))) return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(UnitEntityData), "PostLoad", new Type[0])]
    internal static class AmateurRetirementPostLoadPatch
    {
        private static void Postfix(UnitEntityData __instance)
        {
            try
            {
                if (__instance != null) AmateurRetirement.Retire(__instance.Descriptor, "load");
            }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context))
                    context.Logger.Failure("grit-feats", "amateur.retire-failed",
                        "A legacy Amateur Gunslinger could not be fully retired; the remaining legacy facts stay until the next load.", exception);
            }
        }
    }
}
