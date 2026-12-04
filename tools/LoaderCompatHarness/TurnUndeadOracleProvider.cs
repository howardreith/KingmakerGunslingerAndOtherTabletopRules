using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string OracleRevelation = "98382c1e21e1444b9c5274f86a5d0ad4";
        private const string OracleHarm = "0013d37dd8b247b496cfe4c5853e4cf6";
        private const string OraclePool = "984ee4f5f6a443a4a1680e536993f840";

        private IEnumerable<object> OracleProvider(bool expectEligible)
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var oracleClass = (BlueprintCharacterClass)cotw.GetType("CallOfTheWild.Oracle", true)
                .GetField("oracle_class", Any).GetValue(null);
            var revelation = Blueprint<BlueprintFeature>(OracleRevelation);
            var donor = Blueprint<BlueprintAbility>(OracleHarm);
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            var oracle = FinalCaster("TurnOracleLifeFixture", Alignment.TrueNeutral);
            Level(oracle, oracleClass, 2);
            var row = new JObject();
            result["oracle"] = row;
            row["class"] = oracleClass.AssetGuid;
            row["revelation"] = revelation.AssetGuid;
            row["donor"] = donor.AssetGuid;
            row["wrapper"] = donor.Parent?.AssetGuid;
            row["pool"] = pool.AssetGuid;
            row["fixtureSetup"] = "The isolated Oracle receives the installed Life Channel revelation directly. Turn uses the normal general-feat selection and ability command.";
            row["withoutChannel"] = SelectOracleTurn(oracle, oracleClass, false);
            if ((bool)row["withoutChannel"]["selectable"]) problems.Add("Oracle without the revelation qualifies.");
            oracle.Descriptor.AddFact(revelation);
            if (oracle.Descriptor.Abilities.GetAbility(donor.Parent) == null ||
                donor.GetComponent<AbilityResourceLogic>().RequiredResource != pool)
            {
                problems.Add("The installed revelation did not grant its positive-channel wrapper and pool.");
                yield break;
            }
            int selectionPool = oracle.Descriptor.Resources.GetResourceAmount(pool);
            oracle.Descriptor.Resources.Spend(pool, selectionPool);
            row["poolAtSelection"] = oracle.Descriptor.Resources.GetResourceAmount(pool);
            if ((int)row["poolAtSelection"] != 0) problems.Add("The Oracle acquisition pool was not empty.");
            row["withChannel"] = SelectOracleTurn(oracle, oracleClass, expectEligible);
            if ((bool)row["withChannel"]["selectable"] != expectEligible ||
                (bool)row["withChannel"]["selected"] != expectEligible)
            {
                problems.Add("Unexpected native general-feat result for installed Life Channel.");
                yield break;
            }
            if (!expectEligible) yield break;
            oracle.Descriptor.Resources.Restore(pool);

            var routes = ((IEnumerable)Member(set, "Routes")).Cast<object>().ToArray();
            var route = routes.Single(candidate => Member(candidate, "Donor") == (object)donor);
            var direct = (BlueprintAbility)Member(route, "Direct");
            var child = (BlueprintAbility)Member(route, "Child");
            var wrapperFact = oracle.Descriptor.Abilities.GetAbility(donor.Parent);
            Ability directFact = oracle.Descriptor.Abilities.GetAbility(direct);
            if (directFact == null || child.Parent != donor.Parent || !directFact.Hidden)
            {
                problems.Add("Oracle Turn was not granted and published once under the native channel wrapper.");
                yield break;
            }
            row["actionTitle"] = child.Name;
            row["actionDescription"] = child.Description;
            if (child.Name != "Turn Undead" || direct.Name != "Turn Undead" ||
                child.Description?.Contains("1 use of Life Channel") != true ||
                child.Description.Contains(OraclePool.Substring(0, 8)) || child.Description.Contains("This progression counts"))
                problems.Add("The Oracle Turn action did not present its plain name and Life Channel cost.");
            var action = new AbilityData(wrapperFact.Data, child);
            var target = SpawnNative(Skeleton, "TurnOracleTarget", Spot(2.5f, 0));
            yield return null;
            int before = oracle.Descriptor.Resources.GetResourceAmount(pool);
            int expectedDc = 10 + oracle.Descriptor.Progression.GetClassLevel(oracleClass) / 2 + oracle.Stats.Charisma.Bonus;
            int sequence = Seq;
            turnSource = child.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(oracle));
            oracle.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            int after = oracle.Descriptor.Resources.GetResourceAmount(pool);
            row["cast"] = new JObject
            {
                ["turn"] = child.AssetGuid, ["before"] = before, ["after"] = after,
                ["dc"] = expectedDc, ["saves"] = Saves(target, sequence),
                ["command"] = command.Result.ToString()
            };
            if (before - after != 1 || !command.IsFinished || command.Result.ToString() != "Success")
                problems.Add("Oracle Turn did not complete and spend exactly one use.");
            Judge("oracle-turn", target, true, sequence, expectedDc);
            var captures = new JArray();
            row["captures"] = captures;
            foreach (object step in CaptureFinalView(captures, "turn-oracle-life-cast")) yield return step;

            oracle.Descriptor.RemoveFact(revelation);
            row["lostAction"] = oracle.Descriptor.Abilities.GetAbility(direct) == null;
            row["staleAvailable"] = action.IsAvailableForCast;
            oracle.Descriptor.AddFact(revelation);
            row["returnedAction"] = oracle.Descriptor.Abilities.GetAbility(direct) != null;
            if (!(bool)row["lostAction"] || (bool)row["staleAvailable"] || !(bool)row["returnedAction"])
                problems.Add("Oracle route did not follow revelation loss and return.");
        }

        private JObject SelectOracleTurn(UnitEntityData oracle, BlueprintCharacterClass oracleClass, bool learn,
            BlueprintFeature heldSource = null, BlueprintAbility heldAbility = null)
        {
            var mode = LevelUpState.CharBuildMode.LevelUp;
            var controller = LevelUpController.StartWithoutAssigningStaticInstance(oracle.Descriptor, false, null, null, mode);
            try
            {
                if (!controller.SelectClass(oracleClass, false)) throw new InvalidOperationException("Could not select the Oracle level.");
                controller.ApplyClassMechanics();
                var selection = controller.State.Selections.Single(s => !s.Selected &&
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                IFeatureSelectionItem item = selection.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .Single(candidate => candidate.Feature == Feat);
                bool selectable = selection.Selection.CanSelect(controller.Preview, controller.State, selection, item);
                bool selected = learn && selectable && controller.SelectFeature(selection, item);
                if (selected)
                    typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { oracle.Descriptor });
                var observed = new JObject { ["selectable"] = selectable, ["selected"] = selected };
                if (heldSource != null)
                {
                    observed["sourceInPreview"] = controller.Preview.HasFact(heldSource);
                    observed["abilityInPreview"] = controller.Preview.Abilities.GetAbility(heldAbility) != null;
                }
                return observed;
            }
            finally { controller.Cancel(); }
        }
    }
}
