using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderPayments()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var warpriest = cotw.GetType("CallOfTheWild.Warpriest", true);
            var characterClass = (BlueprintCharacterClass)warpriest.GetField("warpriest_class", Any).GetValue(null);
            var oracleClass = (BlueprintCharacterClass)cotw.GetType("CallOfTheWild.Oracle", true)
                .GetField("oracle_class", Any).GetValue(null);
            var caster = FinalCaster("WarpriestOraclePaymentFixture", Alignment.TrueNeutral);
            Level(caster, oracleClass, 2);
            for (int i = 0; i < 6; i++) caster.Descriptor.Progression.AddClassLevel(characterClass);
            foreach (string field in new[] { "warpriest_fervor", "fervor_positive" })
            {
                var feature = (BlueprintFeature)warpriest.GetField(field, Any).GetValue(null);
                if (!caster.Descriptor.HasFact(feature)) caster.Descriptor.AddFact(feature);
            }
            var rows = new JObject { ["fixtureSetup"] = "Oracle 2 with six native Warpriest class-level entries. Installed Fervor, positive Channel, Extra Channel and Life Channel features applied as fixture setup." };
            result["payments"] = rows;
            bool fervorOnly = Feat.GetComponents<Prerequisite>().Single().Check(null, caster.Descriptor, null);
            rows["fervorOnlyQualified"] = fervorOnly;
            if (fervorOnly) problems.Add("Fervor alone qualified.");
            foreach (string field in new[] { "channel_positive_energy", "extra_channel" })
                caster.Descriptor.AddFact((BlueprintFeature)warpriest.GetField(field, Any).GetValue(null));
            caster.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            caster.Descriptor.AddFact(Feat);

            var pools = new[] { Blueprint<BlueprintAbilityResource>("db35f46a44d346c4a895b8caa0b9a5e2"),
                Blueprint<BlueprintAbilityResource>("8df1ddcf28974dfba7e5e40ab871b245"),
                Blueprint<BlueprintAbilityResource>(OraclePool) };
            foreach (var pool in pools) caster.Descriptor.Resources.Restore(pool);
            var donors = new[] { "a3a954850142480d843e650d578ff210", "2f22717ec541494aa20cebc6ef6a4e89", OracleHarm };
            var actions = donors.Select(id =>
            {
                var route = ((IEnumerable)Member(set, "Routes")).Cast<object>().Single(candidate =>
                    ((BlueprintAbility)Member(candidate, "Donor")).AssetGuid == id);
                var child = (BlueprintAbility)Member(route, "Child");
                var wrapper = caster.Descriptor.Abilities.GetAbility(child.Parent);
                return new AbilityData(wrapper.Data, child);
            }).ToArray();
            int[] costs = { 2, 1, 1 };
            int[] dcs = { 10 + 6 / 2 + caster.Stats.Wisdom.Bonus, 10 + 6 / 2 + caster.Stats.Wisdom.Bonus,
                10 + 2 / 2 + caster.Stats.Charisma.Bonus };
            for (int i = 0; i < actions.Length; i++)
            {
                if (!actions[i].IsAvailableForCast)
                {
                    problems.Add("Funded action was unavailable for " + donors[i]);
                    yield break;
                }
                var target = SpawnNative(Skeleton, "ProviderPaymentTarget" + i, Spot(2.5f, 0f));
                yield return null;
                int[] before = pools.Select(pool => caster.Descriptor.Resources.GetResourceAmount(pool)).ToArray();
                int sequence = Seq;
                turnSource = actions[i].Blueprint.AssetGuid;
                var command = new UnitUseAbility(actions[i], new TargetWrapper(caster));
                caster.Commands.Run(command);
                foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
                int[] after = pools.Select(pool => caster.Descriptor.Resources.GetResourceAmount(pool)).ToArray();
                rows[donors[i]] = new JObject
                {
                    ["before"] = new JArray(before), ["after"] = new JArray(after), ["expectedDc"] = dcs[i],
                    ["saves"] = Saves(target, sequence), ["command"] = command.Result.ToString()
                };
                if (before.Where((value, pool) => value - after[pool] != (pool == i ? costs[i] : 0)).Any() ||
                    !command.IsFinished || command.Result.ToString() != "Success")
                    problems.Add("Unexpected native command/payment for " + donors[i]);
                Judge(donors[i], target, true, sequence, dcs[i]);
                var effect = FleeingOn(target);
                if (effect != null) target.Descriptor.Buffs.RemoveFact(effect);
            }
            int remaining = caster.Descriptor.Resources.GetResourceAmount(pools[0]);
            if (remaining > 0) caster.Descriptor.Resources.Spend(pools[0], remaining);
            rows["exhaustedFervorAvailable"] = actions[0].IsAvailableForCast;
            rows["fundedOracleAvailable"] = actions[2].IsAvailableForCast;
            if ((bool)rows["exhaustedFervorAvailable"] || !(bool)rows["fundedOracleAvailable"])
                problems.Add("An exhausted Fervor route borrowed from another resource.");
        }
    }
}
