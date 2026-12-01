using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderAcquisition()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var oracle = cotw.GetType("CallOfTheWild.Oracle", true);
            var oracleClass = (BlueprintCharacterClass)oracle.GetField("oracle_class", Any).GetValue(null);
            var mystery = (BlueprintFeature)oracle.GetField("life_mystery", Any).GetValue(null);
            var revelation = Blueprint<BlueprintFeature>(OracleRevelation);
            var revelationSelection = (BlueprintFeatureSelection)oracle.GetField("revelation_selection", Any).GetValue(null);
            var lifeSelection = revelationSelection.AllFeatures.OfType<BlueprintFeatureSelection>()
                .Single(choice => choice.AllFeatures.Contains(revelation));
            var caster = FinalCaster("OraclePendingLifeFixture", Alignment.TrueNeutral);
            var attempts = new JArray();
            result["acquisition"] = attempts;
            foreach (bool commit in new[] { false, true })
            {
                var controller = LevelUpController.StartWithoutAssigningStaticInstance(caster.Descriptor, false,
                    null, null, LevelUpState.CharBuildMode.CharGen);
                try
                {
                    if (!controller.SelectClass(oracleClass, false))
                        throw new InvalidOperationException("The native level-up rejected the Oracle class.");
                    controller.ApplyClassMechanics();
                    string mysterySelection = SelectProgressionGrant(controller, mystery);
                    string lifeRevelations = SelectProgressionGrant(controller, lifeSelection);
                    string channelSelection = SelectProgressionGrant(controller, revelation);
                    var selection = controller.State.Selections.FirstOrDefault(value => !value.Selected &&
                        (value.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                    var item = selection == null ? null : selection.Selection.ExtractSelectionItems(controller.Unit,
                        controller.Preview).SingleOrDefault(candidate => candidate.Feature == Feat);
                    bool selectable = item != null && selection.Selection.CanSelect(controller.Preview, controller.State, selection, item);
                    bool selected = selectable && controller.SelectFeature(selection, item);
                    bool pending = controller.Preview.HasFact(revelation);
                    var row = new JObject
                    {
                        ["mysterySelection"] = mysterySelection, ["lifeRevelations"] = lifeRevelations,
                        ["channelSelection"] = channelSelection,
                        ["pendingRevelation"] = pending, ["turnSelectable"] = selectable, ["turnSelected"] = selected,
                        ["commit"] = commit
                    };
                    attempts.Add(row);
                    if (!pending || channelSelection == null || !selected)
                    {
                        problems.Add("The actual Oracle revelation and Turn were not selectable on the same level.");
                        yield break;
                    }
                    if (commit)
                        typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { caster.Descriptor });
                }
                finally { controller.Cancel(); }
                if (caster.Descriptor.HasFact(revelation) != commit || caster.Descriptor.HasFact(Feat) != commit)
                    problems.Add("Oracle preview cancellation/commit kept the wrong facts.");
            }
        }
    }
}
