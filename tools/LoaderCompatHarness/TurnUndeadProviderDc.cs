using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private static AbilityData AcquiredDonor(UnitEntityData unit, BlueprintAbility donor)
        {
            var learned = unit.Descriptor.Abilities.GetAbility(donor);
            if (learned != null) return learned.Data;
            var wrapper = donor.Parent == null ? null : unit.Descriptor.Abilities.GetAbility(donor.Parent);
            return wrapper == null ? null : new AbilityData(wrapper.Data, donor);
        }

        private static int EffectiveChannelDc(AbilityData ability) => EffectiveChannelParams(ability).DC;

        private static AbilityParams EffectiveChannelParams(AbilityData ability)
        {
            var context = ability.CreateExecutionContext(new TargetWrapper(ability.Caster.Unit));
            context.RecalculateAbilityParams();
            return context.Params;
        }

        private IEnumerable<object> ProviderInstalledDc()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("InstalledClericChannelCalculator", Alignment.TrueNeutral);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            Level(unit, fighter, 6);
            Level(unit, cleric, 1);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            unit.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            unit.Descriptor.Resources.Restore(pool);
            var donor = AcquiredDonor(unit, Blueprint<BlueprintAbility>(ExpectedSources.Single(source => source.Kind == "Cleric").NativeHarm));
            var turn = ActionData(unit, "Cleric");
            int expected = 10 + 6 / 2 + unit.Stats.Wisdom.Bonus;
            var row = new JObject { ["fighter"] = 6, ["cleric"] = 1, ["wisdomBonus"] = unit.Stats.Wisdom.Bonus,
                ["charismaBonus"] = unit.Stats.Charisma.Bonus, ["expectedDc"] = expected };
            result["installedDc"] = row;
            var target = SpawnNative(Skeleton, "InstalledCalculatorDonor", Spot(3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            row["description"] = turn.Blueprint.Description;
            row["basePrices"] = new JArray(donor.ResourceCost, turn.ResourceCost);
            if (!(turn.Blueprint.Description?.Contains("cost can vary") == true) ||
                donor.ResourceCost != 1 || turn.ResourceCost != 1)
                problems.Add("The shipped action did not accurately describe a variable price before the modifier.");
            var costFact = unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ShipCost));
            unit.Descriptor.Resources.Spend(pool, unit.Descriptor.Resources.GetResourceAmount(pool) - 1);
            int boundary = Seq;
            turnSource = turn.Blueprint.AssetGuid;
            var refused = new UnitUseAbility(turn, new TargetWrapper(unit));
            bool donorAvailable = donor.IsAvailableForCast, turnAvailable = turn.IsAvailableForCast;
            unit.Commands.Run(refused);
            foreach (object step in Settle(0, 12, () => refused.IsFinished ||
                !unit.Commands.Raw.Any(current => ReferenceEquals(current, refused)))) yield return step;
            var payment = new JObject { ["donorCost"] = donor.ResourceCost, ["turnCost"] = turn.ResourceCost,
                ["donorAvailable"] = donorAvailable, ["turnAvailable"] = turnAvailable,
                ["command"] = refused.Result.ToString(), ["before"] = 1,
                ["after"] = unit.Descriptor.Resources.GetResourceAmount(pool), ["saves"] = Saves(target, boundary) };
            row["increasedCost"] = payment;
            if ((int)payment["donorCost"] != 2 || (int)payment["turnCost"] != 2 || donorAvailable || turnAvailable ||
                refused.Result.ToString() == "Success" || (int)payment["after"] != 1 || payment["saves"].HasValues)
                problems.Add("The shipped Turn did not preserve the donor's increased-cost affordability boundary.");
            unit.Descriptor.RemoveFact(costFact);
            unit.Descriptor.Resources.Restore(pool);
            foreach (object step in CastAndRecordDc(unit, donor, target, expected, pool, row, "donor")) yield return step;
            target.Descriptor.RemoveFact(Blueprint<BlueprintFeature>(UndeadType));
            foreach (object step in CaptureTurnRecovery(unit, turn, expected, pool, row, () => unit.Stats.Wisdom.BaseValue = 8))
                yield return step;
        }

        private IEnumerable<object> CastAndRecordDc(UnitEntityData unit, AbilityData action, UnitEntityData target,
            int dc, BlueprintAbilityResource pool, JObject resultRow, string key, int cost = 1)
        {
            if (action?.IsAvailableForCast != true)
            {
                problems.Add(key + " had no usable action.");
                yield break;
            }
            int before = unit.Descriptor.Resources.GetResourceAmount(pool);
            int seq = Seq;
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(unit));
            unit.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            var saves = Saves(target, seq);
            int after = unit.Descriptor.Resources.GetResourceAmount(pool);
            resultRow[key] = new JObject { ["ability"] = turnSource, ["command"] = command.Result.ToString(),
                ["before"] = before, ["after"] = after, ["saves"] = saves };
            if (command.Result.ToString() != "Success" || before - after != cost || saves.Count != 1 ||
                (int)saves[0]["dc"] != dc || (string)saves[0]["type"] != "Will")
                problems.Add(key + " did not spend " + cost + " and cause the expected native Will DC " + dc + ".");
        }

        private UnityEngine.Vector3 NearCaster(UnitEntityData caster, float forwardMeters, float rightMeters)
        {
            return Kingmaker.View.ObstacleAnalyzer.TraceAlongNavmesh(caster.Position,
                caster.Position + forward * forwardMeters + right * rightMeters);
        }

        private IEnumerable<object> CaptureTurnRecovery(UnitEntityData unit, AbilityData turn, int expected,
            BlueprintAbilityResource pool, JObject row, Action changeCalculation, int cost = 1)
        {
            if (turn?.IsAvailableForCast != true)
            {
                problems.Add("The Turn recovery case has no available action.");
                yield break;
            }
            // A natural 20 succeeds regardless of Will. Select a real failed initial save from three parallel targets.
            var targets = Enumerable.Range(0, 3).Select(index =>
            {
                var target = SpawnNative(ZombieLord, "CapturedDc" + index, NearCaster(unit, 3.5f, index - 1));
                if (unit != Game.Instance.Player.MainCharacter.Value) target.Descriptor.Faction = unit.Faction;
                target.Stats.SaveWill.BaseValue = -100;
                return target;
            }).ToArray();
            yield return null;
            int before = unit.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
            turnSource = turn.Blueprint.AssetGuid;
            var command = new UnitUseAbility(turn, new TargetWrapper(unit));
            unit.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            int after = unit.Descriptor.Resources.GetResourceAmount(pool);
            row["turn"] = new JObject { ["ability"] = turnSource, ["command"] = command.Result.ToString(),
                ["before"] = before, ["after"] = after,
                ["savesByTarget"] = new JArray(targets.Select(target => Saves(target, seq))) };
            foreach (var target in targets) Judge("captured-initial", target, true, seq, expected);
            var affected = targets.FirstOrDefault(target => FleeingOn(target) != null);
            if (affected == null || before - after != cost || command.Result.ToString() != "Success")
            {
                problems.Add("The Turn recovery probe had no initial failure or did not debit the acquired channel cost.");
                yield break;
            }
            changeCalculation();
            affected.Stats.SaveWill.BaseValue = 100;
            int recoverySeq = Seq;
            foreach (object step in Settle(0, 25, () => Saves(affected, recoverySeq).Count > 0)) yield return step;
            var repeats = Saves(affected, recoverySeq);
            row["recovery"] = new JObject { ["saves"] = repeats, ["pool"] = unit.Descriptor.Resources.GetResourceAmount(pool) };
            if (repeats.Count == 0 || repeats.Any(save => (int)save["dc"] != expected ||
                (string)save["reason"] != "fact:" + Fleeing.AssetGuid) ||
                unit.Descriptor.Resources.GetResourceAmount(pool) != after)
                problems.Add("An intelligent undead did not repeat the captured Turn DC without spending.");
            foreach (var target in targets)
                if (FleeingOn(target) is Kingmaker.UnitLogic.Buffs.Buff effect) target.Descriptor.Buffs.RemoveFact(effect);
        }

        private IEnumerable<object> ProviderEmpyrealDc()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var source = ExpectedSources.Single(value => value.Kind == "Empyreal");
            var unit = FinalCaster("ModifiedEmpyrealProgression", Alignment.TrueNeutral);
            unit.Stats.Wisdom.BaseValue = 22;
            unit.Stats.Charisma.BaseValue = 8;
            var sorcerer = Blueprint<BlueprintCharacterClass>(source.ClassGuid);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            var harm = Blueprint<BlueprintAbility>(source.NativeHarm);
            var baseline = FinalCaster("EmpyrealWithoutAddedClass", Alignment.TrueNeutral);
            baseline.Stats.Wisdom.BaseValue = 22;
            baseline.Stats.Charisma.BaseValue = 8;
            Level(baseline, sorcerer, 4);
            baseline.Descriptor.AddFact(Blueprint<BlueprintFeature>(source.Feature));
            var before = EffectiveChannelParams(AcquiredDonor(baseline, harm));
            Level(unit, sorcerer, 4);
            Level(unit, fighter, 4);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(source.Feature));
            unit.Descriptor.AddFact(Feat);
            var donor = AcquiredDonor(unit, harm);
            var turn = ActionData(unit, source.Kind);
            var pool = Blueprint<BlueprintAbilityResource>(source.Resource);
            unit.Descriptor.Resources.Restore(pool);
            var native = EffectiveChannelParams(donor);
            int expected = native.DC;
            int wisdom = unit.Stats.Wisdom.Bonus, charisma = unit.Stats.Charisma.Bonus;
            unit.Stats.Charisma.BaseValue = 22;
            int withMoreCharisma = EffectiveChannelDc(donor);
            unit.Stats.Charisma.BaseValue = 8;
            unit.Stats.Wisdom.BaseValue = 20;
            int withLessWisdom = EffectiveChannelDc(donor);
            unit.Stats.Wisdom.BaseValue = 22;
            var row = new JObject { ["expected"] = expected, ["donorParams"] = native.DC,
                ["turnParams"] = turn == null ? (int?)null : EffectiveChannelDc(turn), ["description"] = turn?.Blueprint.Description,
                ["beforeFighterDc"] = before.DC, ["beforeFighterEffectiveLevel"] = before.CasterLevel,
                ["effectiveLevel"] = native.CasterLevel, ["spellLevel"] = native.SpellLevel,
                ["fighter"] = unit.Descriptor.Progression.GetClassLevel(fighter),
                ["sorcerer"] = unit.Descriptor.Progression.GetClassLevel(sorcerer),
                ["wisdomBonus"] = wisdom, ["charismaBonus"] = charisma,
                ["raisedCharismaDc"] = withMoreCharisma, ["loweredWisdomDc"] = withLessWisdom };
            result["empyreal"] = row;
            if (native.CasterLevel <= before.CasterLevel || expected <= before.DC ||
                (int?)row["turnParams"] != expected || withMoreCharisma != expected || withLessWisdom != expected - 1)
                problems.Add("The extended Empyreal progression or its native Wisdom replacement did not carry over to Turn.");
            var target = SpawnNative(Skeleton, "EmpyrealDcDonorTarget", Spot(3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            foreach (object step in CastAndRecordDc(unit, donor, target, expected, pool, row, "donor"))
                yield return step;
            target.Descriptor.RemoveFact(Blueprint<BlueprintFeature>(UndeadType));
            foreach (object step in CaptureTurnRecovery(unit, turn, expected, pool, row, () => unit.Stats.Wisdom.BaseValue = 8))
                yield return step;
        }

        private IEnumerable<object> ProviderFavoredDc()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var product = ProductProbes.Entry().Assembly;
            var harness = product.GetType("KingmakerGunslinger.RuntimeTesting.FavoredClassLevelUpHarness", true);
            var spellFiller = product.GetType("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner", true)
                .GetMethod("FillFcbSpells", Any);
            var bootstrap = product.GetType("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", true);
            var leaves = bootstrap.GetProperty("FavoredClassLeaves", Any).GetValue(null, null);
            var pairs = ((IEnumerable)Member(leaves, "Pairs")).Cast<object>().ToArray();
            var pick = pairs.Single(pair => (string)Member(pair, "TargetKey") == "Channel" &&
                (string)Member(Member(pair, "Effect"), "Id") == "oracle.selected-revelation");
            var counter = (BlueprintFeature)Member(pick, "Full");
            var partial = (BlueprintFeature)Member(pick, "Partial");
            var hostType = product.GetType("KingmakerGunslinger.FavoredClass.FavoredClassIntegrationCoordinator", true);
            var host = hostType.GetProperty("Host", Any).GetValue(null, null);
            var hitPoint = (BlueprintFeature)Member(host, "GenericHitPoint");
            var oracle = Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099");
            var race = Blueprint<BlueprintRace>("556a2d9ae0c6401eaed87614a2caf539");
            var bonus = (BlueprintFeatureSelection)host.GetType().GetMethod("BonusSelectionFor", Any)
                .Invoke(host, new object[] { oracle.AssetGuid });
            var revelation = Blueprint<BlueprintFeature>(OracleRevelation);
            var pool = Blueprint<BlueprintAbilityResource>(OraclePool);
            var rows = new JObject { ["counter"] = counter.AssetGuid, ["partial"] = partial.AssetGuid,
                ["bonusSelection"] = bonus.AssetGuid };
            result["favoredLife"] = rows;
            foreach (bool invested in new[] { false, true })
            {
                var unit = FinalCaster(invested ? "LifeChannelEarned" : "LifeChannelControl", Alignment.TrueNeutral);
                var visits = new JArray();
                var row = new JObject { ["visits"] = visits };
                rows[invested ? "invested" : "control"] = row;
                for (int level = 1; level <= 7; level++)
                {
                    var controller = (LevelUpController)harness.GetMethod("Open", Any, null, new[]
                        { typeof(UnitDescriptor), typeof(BlueprintRace), typeof(BlueprintCharacterClass), typeof(string) }, null)
                        .Invoke(null, new object[] { unit.Descriptor, race, oracle, "Life Channel fixture" });
                    try
                    {
                        var visit = new JObject { ["level"] = level };
                        visits.Add(visit);
                        if (level == 1)
                        {
                            var life = Blueprint<BlueprintFeatureSelection>("7de28255e4e346d68ab856fc61549709");
                            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
                            var mystery = (BlueprintFeature)cotw.GetType("CallOfTheWild.Oracle", true).GetField("life_mystery", Any).GetValue(null);
                            visit["mystery"] = SelectProgressionGrant(controller, mystery);
                            visit["revelations"] = SelectProgressionGrant(controller, life);
                            visit["channel"] = SelectProgressionGrant(controller, revelation);
                            if (!controller.Preview.HasFact(revelation))
                                throw new InvalidOperationException("Life Channel was not applied on the pending Oracle.");
                            harness.GetMethod("ChooseFavoredClass", Any).Invoke(null, new object[] { controller, oracle, visit });
                            visit["turn"] = SelectProgressionGrant(controller, Feat);
                        }
                        var reserved = new[] { bonus.AssetGuid };
                        var state = (FeatureSelectionState)harness.GetMethod("FindOpenState", Any)
                            .Invoke(null, new object[] { controller, bonus.AssetGuid });
                        if (state == null) throw new InvalidOperationException("No native Oracle favored class reward at level " + level);
                        var items = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview);
                        BlueprintFeature reward = hitPoint;
                        if (invested && level <= 6) reward = level == 6 ? counter : partial;
                        var item = items.Single(value => value.Feature == reward);
                        visit["choice"] = item.Feature.AssetGuid;
                        visit["selected"] = controller.SelectFeature(state, item);
                        harness.GetMethod("FillOthers", Any).Invoke(null, new object[] { controller, reserved });
                        spellFiller.Invoke(null, new object[] { controller });
                        bool confirmed = (bool)harness.GetMethod("Confirm", Any)
                            .Invoke(null, new object[] { controller, unit.Descriptor, visit });
                        if (!(bool)visit["selected"] || !confirmed)
                        {
                            problems.Add("The Oracle did not complete a native favored-class pick at level " + level + ".");
                            yield break;
                        }
                    }
                    finally { controller.Cancel(); }
                }
                unit.Stats.Charisma.BaseValue = 16;
                int fullRank = unit.Descriptor.Progression.Features.GetRank(counter);
                int partialRank = unit.Descriptor.Progression.Features.GetRank(partial);
                row["fullRank"] = fullRank;
                row["partialRank"] = partialRank;
                row["oracleLevel"] = unit.Descriptor.Progression.GetClassLevel(oracle);
                if (fullRank != (invested ? 1 : 0) || partialRank != (invested ? 5 : 0) || !unit.Descriptor.HasFact(Feat))
                {
                    problems.Add("The matched Oracle did not earn the expected native ranks and Turn feat.");
                    yield break;
                }
                unit.Descriptor.Resources.Restore(pool);
                var turn = AcquiredDonor(unit, RouteAction(OracleHarm, "Child"));
                int baseline = 10 + 7 / 2 + unit.Stats.Charisma.Bonus;
                int expected = baseline + (invested ? 1 : 0);
                var donorTarget = SpawnNative(Skeleton, "LifeChannelDonor" + invested, Spot(3f, 0f));
                donorTarget.Descriptor.Faction = unit.Faction;
                yield return null;
                foreach (object step in CastAndRecordDc(unit, AcquiredDonor(unit, Blueprint<BlueprintAbility>(OracleHarm)),
                    donorTarget, expected, pool, row, "lifeDonor")) yield return step;
                foreach (object step in CaptureTurnRecovery(unit, turn, expected, pool, row, () => unit.Stats.Charisma.BaseValue = 14))
                    yield return step;
                unit.Stats.Charisma.BaseValue = 16;
                if (!invested) continue;
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.RequireA));
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Permission));
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.Discount));
                unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(TurnChannelFixture.ValidFeature));
                var independent = AcquiredDonor(unit, RouteAction(TurnChannelFixture.Ability, "Direct"));
                var independentPool = Blueprint<BlueprintAbilityResource>(TurnChannelFixture.Resource);
                unit.Descriptor.Resources.Restore(independentPool);
                var control = SpawnNative(Skeleton, "IndependentChannelControl", Spot(2.5f, 0f));
                yield return null;
                foreach (object step in CastAndRecordDc(unit, independent, control, baseline, independentPool, row, "unrelatedTurn"))
                    yield return step;
            }
        }
    }
}
