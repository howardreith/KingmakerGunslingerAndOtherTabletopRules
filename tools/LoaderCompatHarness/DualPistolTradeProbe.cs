using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Amateur Gunslinger Trade through the native level-up controller (R1-F9): a Fighter 3 with Amateur Gunslinger (Quick
    /// Clear) and one Extra Grit rank takes Gunslinger 1 as the standard class (Quick Clear is class-granted) and as a
    /// Mysterious Stranger, trading for Extra Grit; a cancelled preview of the trade; and the Keep option.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string MysteriousStrangerArchetype = "5d1a434bd2154e7a8542bf9f5aac2a01";
        private const string KeepAmateurOption = "a7e310b7bdbe46ef88b3bcb3f1a1996a";

        private IEnumerator<object> DualPistolTradeVariants()
        {
            Game.Instance.IsPaused = true;
            Vector3 from = Near(2f, 0f);
            var rows = new JObject();
            Record["trade"] = rows;
            var fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var stranger = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(MysteriousStrangerArchetype);
            var extraGrit = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ExtraGritFeat);
            var amateurFeat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(AmateurGunslingerFeat);
            var deed = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(AmateurGunslingerFeat).AllFeatures
                .FirstOrDefault(f => f.name.IndexOf(QuickClearDeedFeatureSymbolHint, StringComparison.OrdinalIgnoreCase) >= 0);
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            foreach (string mode in new[] { "standard-trade", "mysterious-stranger-trade", "cancelled-preview", "keep" })
            {
                var row = new JObject();
                rows[mode] = row;
                UnitEntityData unit = SpawnFriendly("TradeWitness", from);
                SetStats(unit, 14, 16, 12, 10, 14, 10);
                try
                {
                    var l1 = new JObject(); row["fighter1"] = l1;
                    LevelWith(unit, fighter, 1, new[] { new Pick(BasicFeatSelection, AmateurGunslingerFeat),
                        new Pick(AmateurGunslingerFeat, deed == null ? "" : deed.AssetGuid) }, l1);
                    var l2 = new JObject(); row["fighter2"] = l2;
                    LevelWith(unit, fighter, 2, new Pick[0], l2);
                    var l3 = new JObject(); row["fighter3"] = l3;
                    LevelWith(unit, fighter, 3, new[] { new Pick(BasicFeatSelection, ExtraGritFeat) }, l3);
                    row["beforeTrade"] = new JObject
                    {
                        ["amateur"] = unit.Descriptor.HasFact(amateurFeat), ["extraGritRanks"] = unit.Descriptor.Progression.Features.GetRank(extraGrit),
                        ["quickClear"] = deed != null && unit.Descriptor.HasFact(deed), ["gritMax"] = grit.GetMaxAmount(unit.Descriptor)
                    };
                    var g1 = new JObject(); row["gunslinger1"] = g1;
                    string option = mode == "keep" ? KeepAmateurOption : AmateurExchangeForExtraGrit;
                    LevelWith(unit, gunslinger, 1, new[] { new Pick(AmateurExchange, option) }, g1, multiclass: true,
                        archetype: mode == "mysterious-stranger-trade" ? stranger : null, cancelInsteadOfCommit: mode == "cancelled-preview");
                    row["afterTrade"] = new JObject
                    {
                        ["gunslingerLevel"] = unit.Descriptor.Progression.GetClassLevel(gunslinger),
                        ["mysteriousStranger"] = stranger != null && unit.Descriptor.Progression.IsArchetype(stranger),
                        ["amateur"] = unit.Descriptor.HasFact(amateurFeat), ["extraGritRanks"] = unit.Descriptor.Progression.Features.GetRank(extraGrit),
                        ["quickClear"] = deed != null && unit.Descriptor.HasFact(deed), ["gritMax"] = grit.GetMaxAmount(unit.Descriptor),
                        ["grit"] = GritOf(unit)
                    };
                }
                catch (Exception exception)
                {
                    row["error"] = exception.GetType().Name + ": " + exception.Message;
                }
                RemoveWitness(unit); spawned.Remove(unit); observer.Units.Remove(unit);
                yield return GameSeconds(0.2);
            }
        }
    }
}
