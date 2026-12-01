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
                    var channel = Blueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(OracleHarm);
                    bool pendingDonor = controller.Preview.Abilities.GetAbility(channel.Parent) != null;
                    var row = new JObject
                    {
                        ["mysterySelection"] = mysterySelection, ["lifeRevelations"] = lifeRevelations,
                        ["channelSelection"] = channelSelection,
                        ["pendingRevelation"] = pending, ["pendingDonor"] = pendingDonor,
                        ["turnSelectable"] = selectable, ["turnSelected"] = selected,
                        ["commit"] = commit
                    };
                    attempts.Add(row);
                    if (!pending || !pendingDonor || channelSelection == null || !selected)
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

        private IEnumerable<object> ProviderConditional()
        {
            var conditional = Blueprint<BlueprintFeature>(TurnChannelFixture.Conditional);
            var caster = FinalCaster("ConditionalChannelSelection", Alignment.TrueNeutral);
            var wizard = Blueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
            var controller = LevelUpController.StartWithoutAssigningStaticInstance(caster.Descriptor, false,
                null, null, LevelUpState.CharBuildMode.CharGen);
            try
            {
                if (!controller.SelectClass(wizard, false))
                    throw new InvalidOperationException("The level-up rejected the fixture class.");
                controller.ApplyClassMechanics();
                var selection = controller.State.Selections.Single(state =>
                    (state.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                var items = selection.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).ToArray();
                var turn = items.Single(item => item.Feature == Feat);
                var choice = items.Single(item => item.Feature == conditional);
                bool before = selection.Selection.CanSelect(controller.Preview, controller.State, selection, turn);
                bool selected = controller.SelectFeature(selection, choice);
                var donor = Blueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(TurnChannelFixture.Ability);
                bool acquired = controller.Preview.Abilities.GetAbility(donor) != null;
                bool pending = selection.IsSelectedInChildren(conditional);
                bool offered = selection.Selection.CanSelect(controller.Preview, controller.State, selection, turn);
                var pool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
                int uses = controller.Preview.Resources.GetResourceAmount(pool);
                result["conditionalSelection"] = new JObject { ["before"] = before, ["selected"] = selected,
                    ["pending"] = pending, ["parentFact"] = controller.Preview.HasFact(conditional),
                    ["donorAcquired"] = acquired, ["fundedUses"] = uses, ["turnSelectable"] = offered };
                if (before || !selected || !pending || acquired || offered || uses <= 0)
                    problems.Add("Native selection offered Turn from a conditional parent without its channel.");
                controller.Preview.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
                var crossed = (JObject)result["conditionalSelection"];
                crossed["otherPathGaveAbility"] = controller.Preview.Abilities.GetAbility(donor) != null;
                crossed["otherPathRequiredFact"] = controller.Preview.HasFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
                crossed["crossedTurnSelectable"] = selection.Selection.CanSelect(controller.Preview, controller.State, selection, turn);
                if (!(bool)crossed["otherPathGaveAbility"] || (bool)crossed["otherPathRequiredFact"] ||
                    (bool)crossed["crossedTurnSelectable"])
                    problems.Add("A conditional parent borrowed the donor of an incomplete grant path.");
            }
            finally { controller.Cancel(); }
            yield break;
        }
        private IEnumerable<object> RavenerAcquisition()
        {
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "CallOfTheWild");
            var ravener = cotw.GetType("CallOfTheWild.Archetypes.RavenerHunter", true);
            var archetype = (BlueprintArchetype)ravener.GetField("archetype", Any).GetValue(null);
            var revelations = (BlueprintFeatureSelection)ravener.GetField("revelation_selection", Any).GetValue(null);
            var revelation = Blueprint<BlueprintFeature>(OracleRevelation);
            var life = revelations.AllFeatures.OfType<BlueprintFeatureSelection>().Single(choice => choice.AllFeatures.Contains(revelation));
            var caster = FinalCaster("RavenerHunterChannel", Alignment.NeutralGood);
            var characterClass = archetype.GetParentClass();
            var controller = LevelUpController.StartWithoutAssigningStaticInstance(caster.Descriptor, false,
                null, null, LevelUpState.CharBuildMode.CharGen);
            try
            {
                if (!controller.SelectClass(characterClass, false) || !controller.AddArchetype(archetype))
                {
                    problems.Add("The native Ravener Hunter archetype was not selectable.");
                    yield break;
                }
                controller.ApplyClassMechanics();
                typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { caster.Descriptor });
            }
            finally { controller.Cancel(); }
            Level(caster, characterClass, 1);
            bool archetypeApplied = caster.Descriptor.Progression.GetClassData(characterClass).Archetypes.Contains(archetype);
            caster.Descriptor.AddFact(revelation);
            var row = new JObject
            {
                ["class"] = characterClass.AssetGuid, ["archetype"] = archetype.AssetGuid,
                ["actualArchetype"] = archetypeApplied, ["sourceInNativeSelection"] = life.AssetGuid,
                ["fixture"] = "The installed shared revelation is applied to a native Ravener Hunter as fixture setup.",
                ["turn"] = SelectOracleTurn(caster, characterClass, true)
            };
            result["ravener"] = row;
            if (!archetypeApplied || !(bool)row["turn"]["selected"] || !caster.Descriptor.HasFact(Feat))
                problems.Add("Ravener Hunter's shared revelation did not make Turn selectable.");
        }
    }
}
