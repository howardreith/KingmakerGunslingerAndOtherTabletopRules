using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string NativeWizardFear = "1265c0b27ef559c4e980a900dfc68d1e";
        private const string SunDomain = "3d8e38c9ed54931469281ab0cec506e9";
        private const string ResistLife = "4236f6aba59048f2818ae45357560460";

        private UnitEntityData ControlCleric(string name, int charisma)
        {
            var caster = FinalCaster(name, Alignment.NeutralGood);
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            FinalLevel(caster, cleric, 2, channel: true);
            FinalLevel(caster, cleric, 1, learn: true);
            caster.Stats.Charisma.BaseValue = charisma;
            caster.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>(ChannelResource));
            return caster;
        }

        private IEnumerable<object> FinalOverlap()
        {
            Game.Instance.IsPaused = true;
            SilenceArea();
            var first = ControlCleric("FirstTurnOwner", 16);
            var second = ControlCleric("SecondTurnOwner", 22);
            var target = SpawnNative(ZombieLord, "overlapLord", Spot(2, 0));
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Stats.SaveWill.BaseValue = -100;
            var observations = new JArray();
            var evidence = new JObject { ["replacementCasts"] = observations };
            result["overlap"] = evidence;
            Buff previous = null;
            int previousDc = 0;
            foreach (var caster in new[] { first, second })
            {
                var ability = ActionData(caster, "Cleric");
                if (ability == null || !ability.IsAvailableForCast)
                {
                    problems.Add("overlap cleric action unavailable");
                    yield break;
                }
                int expectedDc = 11 + caster.Stats.Charisma.Bonus;
                turnSource = ability.Blueprint.AssetGuid;
                int seq = Seq;
                var command = new UnitUseAbility(ability, new TargetWrapper(caster));
                caster.Commands.Run(command);
                foreach (var step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
                Buff active = FleeingOn(target);
                var saves = Saves(target, seq);
                var state = State(active);
                int ownedCount = target.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(b => b.Blueprint == Fleeing);
                observations.Add(new JObject
                {
                    ["caster"] = caster.UniqueId, ["command"] = command.Result.ToString(),
                    ["expectedDc"] = expectedDc, ["saves"] = saves, ["effect"] = state,
                    ["owner"] = active?.Context.MaybeCaster?.UniqueId, ["ownedEffects"] = ownedCount,
                    ["newBuff"] = active != null && !ReferenceEquals(active, previous)
                });
                if (active == null || ReferenceEquals(active, previous) || ownedCount != 1 || active.Context.MaybeCaster != caster ||
                    expectedDc == previousDc || (int)state["dc"] != expectedDc || command.Result.ToString() != "Success" ||
                    !saves.Any(save => (int)save["dc"] == expectedDc && !(bool)save["passed"]))
                {
                    problems.Add("two failed native casts did not establish the later caster and DC on one owned effect");
                    yield break;
                }
                previous = active;
                previousDc = expectedDc;
            }

            var wizard = Blueprint<BlueprintBuff>(NativeWizardFear);
            Buff independent = target.Descriptor.Buffs.AddBuff(wizard, first, TimeSpan.FromSeconds(90));
            bool activeBefore = independent != null && target.Descriptor.Buffs.RawFacts.Contains(independent) &&
                target.Descriptor.State.HasCondition(UnitCondition.Frightened);
            target.Stats.SaveWill.BaseValue = 100;
            int recovery = Seq;
            // Run only the owned round callback in this frame, before the wizard fact can roll its own save.
            previous.Components.OfType<ITickEachRound>().Single().OnNewRound();
            JArray repeated = Saves(target, recovery);
            bool activeAfter = independent != null && target.Descriptor.Buffs.RawFacts.Contains(independent);
            bool stillFrightened = target.Descriptor.State.HasCondition(UnitCondition.Frightened);
            evidence["recovery"] = new JObject
            {
                ["onlyOwnedCallbackInvoked"] = true, ["independentBuff"] = wizard.AssetGuid,
                ["independentBefore"] = activeBefore, ["independentAfter"] = activeAfter,
                ["stillFrightened"] = stillFrightened, ["ownedRemoved"] = FleeingOn(target) == null, ["saves"] = repeated
            };
            if (!activeBefore || !activeAfter || !stillFrightened || FleeingOn(target) != null ||
                repeated.Count != 1 || !(bool)repeated[0]["passed"] || (int)repeated[0]["dc"] != previousDc)
                problems.Add("the owned recovery did not demonstrate preservation of the independent native fear fact");
        }

        private IEnumerable<object> FinalCyclopsRecovery()
        {
            Game.Instance.IsPaused = true;
            SilenceArea();
            var caster = ControlCleric("CyclopsRecoveryCleric", 18);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            const string fighter = "3fefbe1243265274f89e0280fb87a31b";
            const string greater = "ce2d24dec712e094d94c336053abeb57";
            var targets = new[] { fighter, greater, Skeleton }
                .SelectMany((guid, group) => new[]
                {
                    SpawnNative(guid, "cyclopsRecovery" + group + "a", Spot(1f + group, -1.5f)),
                    SpawnNative(guid, "cyclopsRecovery" + group + "b", Spot(1f + group, 1.5f))
                }).ToArray();
            foreach (var target in targets)
            {
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Stats.SaveWill.BaseValue = -100;
            }

            yield return null;
            var ability = ActionData(caster, "Cleric");
            if (ability == null || !ability.IsAvailableForCast)
            {
                problems.Add("the native cyclops fixture has no usable cleric channel");
                yield break;
            }
            turnSource = ability.Blueprint.AssetGuid;
            int dc = 11 + caster.Stats.Charisma.Bonus;
            int poolBefore = caster.Descriptor.Resources.GetResourceAmount(pool);
            int beforeCast = Seq;
            var command = new UnitUseAbility(ability, new TargetWrapper(caster));
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            int poolAfter = caster.Descriptor.Resources.GetResourceAmount(pool);
            var affected = new HashSet<UnitEntityData>();
            var expectedTicks = new Dictionary<UnitEntityData, double>();
            var observations = new Dictionary<UnitEntityData, JObject>();
            foreach (var target in targets)
            {
                bool mindless = target.Blueprint.AssetGuid == Skeleton;
                string outcome = Judge(target.Blueprint.name, target, true, beforeCast, dc);
                observations[target] = new JObject
                {
                    ["unit"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid,
                    ["expectedMindless"] = mindless, ["outcome"] = outcome,
                    ["initialSaves"] = Saves(target, beforeCast), ["initialEffect"] = State(FleeingOn(target))
                };
                if (outcome != "failed" || FleeingOn(target) == null) continue;
                ExpectState(target.Blueprint.name, target, mindless, dc, turnSource,
                    mindless ? "mindless-family" : "unit-exception");
                affected.Add(target);
                expectedTicks[target] = ((TimeSpan)Member(FleeingOn(target), "NextTickTime")).TotalSeconds;
                if (!mindless) target.Stats.SaveWill.BaseValue = 100;
            }
            foreach (string guid in new[] { fighter, greater, Skeleton })
                if (!affected.Any(target => target.Blueprint.AssetGuid == guid))
                    problems.Add("no target of " + guid + " failed the native initial save");
            if (command.Result.ToString() != "Success" || poolBefore - poolAfter != 1)
                problems.Add("the native cyclops burst did not complete with one channel use");

            int beforeRecovery = Seq;
            double started = Now;
            foreach (object step in Settle(7, 35f, () => affected.Where(target => target.Blueprint.AssetGuid != Skeleton)
                .All(target => FleeingOn(target) == null) || Now - started >= 19)) yield return step;

            string ownedReason = "fact:" + Fleeing.AssetGuid;
            foreach (var target in targets)
            {
                var row = observations[target];
                bool mindless = (bool)row["expectedMindless"];
                var saves = Saves(target, beforeRecovery);
                bool remains = FleeingOn(target) != null;
                row["recoverySaves"] = saves;
                row["effectRemains"] = remains;
                if (!affected.Contains(target) || mindless)
                {
                    if (saves.Count != 0 || remains != affected.Contains(target))
                        problems.Add("an unaffected or mindless control had an unexpected recovery outcome");
                    continue;
                }

                double expectedTick = expectedTicks[target];
                row["firstScheduledRecovery"] = expectedTick;
                bool successiveRounds = saves.Select((save, index) =>
                    (string)save["reason"] == ownedReason && (int)save["dc"] == dc &&
                    Math.Abs((double)save["gameSeconds"] - (expectedTick + 6 * index)) <= 0.5).All(valid => valid);
                if (remains || saves.Count == 0 || !successiveRounds || !(bool)saves.Last["passed"] ||
                    saves.Take(saves.Count - 1).Any(save => (bool)save["passed"]))
                    problems.Add(target.Blueprint.name + ": failed to observe scheduled owned recovery at the original DC and removal on success");
            }
            int poolAfterRecovery = caster.Descriptor.Resources.GetResourceAmount(pool);
            result["cyclopsRecovery"] = new JObject
            {
                ["source"] = turnSource, ["expectedDc"] = dc, ["command"] = command.Result.ToString(),
                ["poolBefore"] = poolBefore, ["poolAfterInitial"] = poolAfter, ["poolAfterRecovery"] = poolAfterRecovery,
                ["observedGameSeconds"] = Math.Round(Now - started, 2),
                ["targets"] = new JArray(targets.Select(target => observations[target]))
            };
            if (poolAfterRecovery != poolAfter) problems.Add("owned recovery used another channel charge");
        }

        private IEnumerable<object> FinalResistanceControls()
        {
            Game.Instance.IsPaused = true;
            SilenceArea();
            var ordinary = ControlCleric("ResistanceCleric", 18);
            var bypass = ControlCleric("SunCleric", 18);
            bypass.Descriptor.AddFact(Blueprint<BlueprintFeature>(SunDomain));
            var target = SpawnNative(ZombieLord, "resistanceControlsLord", Spot(2, 0));
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            var rows = new JArray();
            result["resistanceControls"] = rows;
            var resistance = Blueprint<BlueprintFeature>(ChannelResistance);
            var native = target.Descriptor.GetFact(resistance) ?? target.Descriptor.AddFact(resistance);
            foreach (object step in ObserveResistance(rows, target, ordinary, resistance, 4)) yield return step;
            foreach (object step in ObserveResistance(rows, target, bypass, resistance, 0)) yield return step;

            if (!((string)result["cotw"] ?? "").StartsWith("present ", StringComparison.Ordinal)) yield break;
            target.Descriptor.RemoveFact(native);
            var resistLife = Blueprint<BlueprintFeature>(ResistLife);
            var oracle = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>()
                .Single(characterClass => characterClass.name == "OracleClass");
            Level(target, oracle, 8);
            target.Stats.Charisma.BaseValue = 18;
            var contextual = target.Descriptor.AddFact(resistLife);
            var component = resistLife.ComponentsArray.Single(c => c.GetType().Name == "ContextSavingThrowBonusAgainstSpecificSpells");
            int amount = ((ContextValue)Member(component, "Value")).Calculate(contextual.MaybeContext);
            if (amount <= 0)
            {
                problems.Add("installed Resist Life did not calculate a positive contextual save bonus");
                yield break;
            }
            foreach (object step in ObserveResistance(rows, target, ordinary, resistLife, amount)) yield return step;
            foreach (object step in ObserveResistance(rows, target, bypass, resistLife, 0)) yield return step;
        }

        private IEnumerable<object> ObserveResistance(JArray rows, UnitEntityData target, UnitEntityData caster,
            BlueprintFeature resistance, int expectedBonus)
        {
            var ability = ActionData(caster, "Cleric");
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            if (ability == null || !ability.IsAvailableForCast)
            {
                problems.Add("resistance control action unavailable");
                yield break;
            }
            int baseWill = target.Stats.SaveWill.BaseValue = -100;
            int before = target.Stats.SaveWill.ModifiedValue;
            int poolBefore = caster.Descriptor.Resources.GetResourceAmount(pool);
            turnSource = ability.Blueprint.AssetGuid;
            int seq = Seq;
            var command = new UnitUseAbility(ability, new TargetWrapper(caster));
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            var initial = Saves(target, seq);
            int willBeforeRepeat = target.Stats.SaveWill.ModifiedValue;
            Buff active = FleeingOn(target);
            int repeatSeq = Seq;
            if (active != null)
                foreach (object step in Settle(0, 25, () => Saves(target, repeatSeq).Count > 0)) yield return step;
            var repeat = Saves(target, repeatSeq);
            int poolAfter = caster.Descriptor.Resources.GetResourceAmount(pool);
            rows.Add(new JObject
            {
                ["fact"] = resistance.AssetGuid, ["caster"] = caster.UniqueId, ["source"] = turnSource,
                ["hasSunDomain"] = caster.Descriptor.HasFact(Blueprint<BlueprintFeature>(SunDomain)),
                ["willBase"] = baseWill, ["willBeforeInitial"] = before, ["willBeforeRepeat"] = willBeforeRepeat,
                ["initial"] = initial, ["repeat"] = repeat, ["expectedBonus"] = expectedBonus,
                ["command"] = command.Result.ToString(), ["poolBefore"] = poolBefore, ["poolAfterRepeat"] = poolAfter
            });
            if (command.Result.ToString() != "Success" || poolBefore - poolAfter != 1 || active == null || initial.Count != 1 ||
                (bool)initial[0]["passed"] || repeat.Count == 0 ||
                (int)initial[0]["total"] - (int)initial[0]["natural"] - before != expectedBonus ||
                repeat.Any(save => (int)save["total"] - (int)save["natural"] - willBeforeRepeat != expectedBonus ||
                    (int)save["dc"] != (int)initial[0]["dc"]))
                problems.Add(resistance.name + ": initial or recovery save did not show the expected native bonus or bypass");
            FleeingOn(target)?.Remove();
        }
    }
}
