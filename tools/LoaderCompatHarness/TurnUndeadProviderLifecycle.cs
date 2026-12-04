using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Enums;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private IEnumerable<object> ProviderAntipaladin()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var unit = FinalCaster("InsinuatorChannel", Alignment.LawfulEvil);
            BlueprintArchetype insinuator = PrepareInsinuator(unit);
            var source = Blueprint<BlueprintFeature>(TurnChannelFixture.AntipaladinSource);
            unit.Descriptor.AddFact(Feat);
            var donorBlueprint = Blueprint<BlueprintAbility>("8ea5dcf34e804f0faef4a67a111e3b1f");
            var pool = donorBlueprint.GetComponent<AbilityResourceLogic>().RequiredResource;
            unit.Descriptor.Resources.Restore(pool);
            var donor = AcquiredDonor(unit, donorBlueprint);
            var turn = AcquiredDonor(unit, RouteAction(donorBlueprint.AssetGuid, "Child"));
            if (turn == null || donor == null)
            {
                problems.Add("The native Insinuator setup did not acquire the positive donor and Turn.");
                yield break;
            }
            var target = SpawnNative(Skeleton, "InsinuatorCommandTarget", Spot(3f, 0f));
            target.Descriptor.Faction = unit.Faction;
            yield return null;
            var row = new JObject { ["archetype"] = insinuator.AssetGuid, ["source"] = source.AssetGuid,
                ["alignment"] = unit.Descriptor.Alignment.Value.ToString(),
                ["fixture"] = "The installed positive grant and neutral outsider invocation buff are applied as preconditions." };
            result["insinuator"] = row;
            foreach (bool permitted in new[] { false, true })
            {
                if (permitted)
                {
                    var invocation = GrantInsinuatorInvocation(unit);
                    row["invocation"] = invocation.AssetGuid;
                }
                bool donorAvailable = donor.IsAvailableForCast;
                bool turnAvailable = turn.IsAvailableForCast;
                int before = unit.Descriptor.Resources.GetResourceAmount(pool), seq = Seq;
                turnSource = turn.Blueprint.AssetGuid;
                var command = new UnitUseAbility(turn, new TargetWrapper(unit));
                unit.Commands.Run(command);
                foreach (object step in Settle(0, 20, () => command.IsFinished || !permitted &&
                    !unit.Commands.Raw.Any(current => ReferenceEquals(current, command)))) yield return step;
                int after = unit.Descriptor.Resources.GetResourceAmount(pool);
                var saves = Saves(target, seq);
                row[permitted ? "allowed" : "refused"] = new JObject { ["donorAvailable"] = donorAvailable,
                    ["turnAvailable"] = turnAvailable, ["command"] = command.Result.ToString(), ["finished"] = command.IsFinished,
                    ["before"] = before, ["after"] = after, ["saves"] = saves };
                if (before < 2 || donorAvailable != permitted || turnAvailable != permitted ||
                    (command.Result.ToString() == "Success") != permitted || before - after != (permitted ? 2 : 0) ||
                    saves.Count != (permitted ? 1 : 0))
                    problems.Add("The Antipaladin command did not honor its native conditional permission.");
            }
        }

        private BlueprintArchetype PrepareInsinuator(UnitEntityData unit)
        {
            unit.Descriptor.Alignment.Set(Alignment.LawfulEvil);
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var anti = cotw.GetType("CallOfTheWild.Antipaladin", true);
            var antipaladin = (BlueprintCharacterClass)anti.GetField("antipaladin_class", Any).GetValue(null);
            var insinuator = (BlueprintArchetype)anti.GetField("insinuator", Any).GetValue(null);
            var controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false,
                null, null, LevelUpState.CharBuildMode.CharGen);
            try
            {
                if (!controller.SelectClass(antipaladin, false) || !controller.AddArchetype(insinuator))
                    throw new InvalidOperationException("The fixture could not select native Insinuator.");
                controller.ApplyClassMechanics();
                typeof(LevelUpController).GetMethod("ApplyLevelup", Any).Invoke(controller, new object[] { unit.Descriptor });
            }
            finally { controller.Cancel(); }
            Level(unit, antipaladin, 5);
            var corruption = (BlueprintFeature)anti.GetField("touch_of_corruption", Any).GetValue(null);
            if (!unit.Descriptor.HasFact(corruption)) unit.Descriptor.AddFact(corruption);
            var source = Blueprint<BlueprintFeature>("c9981441b724487da6427923ca4d02aa");
            if (!unit.Descriptor.HasFact(source)) unit.Descriptor.AddFact(source);
            return insinuator;
        }

        private BlueprintBuff GrantInsinuatorInvocation(UnitEntityData unit)
        {
            var invocation = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintBuff>()
                .Select(buff => new { Buff = buff, Component = buff.ComponentsArray?.FirstOrDefault(component =>
                    component != null && component.GetType().FullName == "CallOfTheWild.InsinuatorMechanics.InsinuatorOutsiderAlignment") })
                .First(value => value.Component != null &&
                    (Convert.ToInt32(Member(value.Component, "alignment")) & 56) != 0);
            unit.Descriptor.Buffs.AddBuff(invocation.Buff, unit, TimeSpan.FromMinutes(10));
            return invocation.Buff;
        }

        private IEnumerable<object> ProviderSpirit()
        {
            SilenceArea();
            Game.Instance.IsPaused = true;
            var cotw = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CallOfTheWild");
            var shaman = cotw.GetType("CallOfTheWild.Shaman", true);
            var shamanClass = (BlueprintCharacterClass)shaman.GetField("shaman_class", Any).GetValue(null);
            var channel = Blueprint<BlueprintFeature>("708b7f1172bd48aca05454a9791447b3");
            var shamanHarm = Blueprint<BlueprintAbility>("c1f06365791c4aa9a7481ea1253efaab");
            var shamanPool = shamanHarm.GetComponent<AbilityResourceLogic>().RequiredResource;
            var oraclePool = Blueprint<BlueprintAbilityResource>(OraclePool);
            var unit = Game.Instance.Player.MainCharacter.Value;
            var priorSlot = unit.UISettings.GetSlot(TurnPinSlot, unit);
            if (!(priorSlot is MechanicActionBarSlotEmpty) || unit.Descriptor.HasFact(Feat))
            {
                problems.Add("The temporary-spirit fixture needs the empty native pin slot and no existing Turn feat.");
                yield break;
            }
            unit.Stats.Charisma.BaseValue = 16;
            Level(unit, Blueprint<BlueprintCharacterClass>("32c02466b2364c8a906e6e4761175099"), 2);
            for (int i = 0; i < 4; i++) unit.Descriptor.Progression.AddClassLevel(shamanClass);
            unit.Descriptor.AddFact(Blueprint<BlueprintFeature>(OracleRevelation));
            unit.Descriptor.AddFact(Feat);
            unit.Descriptor.Resources.Restore(oraclePool);
            if (unit.Descriptor.HasFact(channel))
            {
                problems.Add("The source must be absent before the temporary Life carrier is applied.");
                yield break;
            }

            var life = Fresh<BlueprintBuff>("TemporaryLifeSpirit");
            var other = Fresh<BlueprintBuff>("TemporaryReplacementSpirit");
            var guid = typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any);
            guid.SetValue(life, "9fabe3384fb548abbee0481e872cbf8f");
            guid.SetValue(other, "b69ae35eeb314c64adac565396fea4ab");
            life.Stacking = other.Stacking = StackingType.Stack;
            var lifeGrant = (AddFacts)FreshComponent(typeof(AddFacts), "TemporaryLifeChannel");
            lifeGrant.Facts = new BlueprintUnitFact[] { channel };
            life.ComponentsArray = new BlueprintComponent[] { lifeGrant };
            other.ComponentsArray = Array.Empty<BlueprintComponent>();
            var row = new JArray();
            result["temporarySpirit"] = new JObject { ["timeline"] = row, ["source"] = channel.AssetGuid,
                ["fixture"] = "A timed native buff grants the installed Shaman Life channel to the disposable player. The test releases that carrier through the native buff collection, as when switching a temporary grant. The native hotbar holds its Turn action and a separate Oracle channel remains funded." };
            var direct = RouteAction(shamanHarm.AssetGuid, "Direct");
            var child = RouteAction(shamanHarm.AssetGuid, "Child");
            var buffs = unit.Descriptor.Buffs;
            AbilityData old = null;
            try
            {
                buffs.AddBuff(life, unit, TimeSpan.FromMinutes(1));
                var current = buffs.GetBuff(life);
                if (current == null || !current.Active || current.EndTime <= Game.Instance.TimeController.GameTime)
                {
                    problems.Add("The native buff collection did not contain the active timed Life carrier.");
                    yield break;
                }
                unit.Descriptor.Resources.Restore(shamanPool);
                old = AcquiredDonor(unit, child);
                if (old == null)
                {
                    problems.Add("The temporary spirit did not create its Turn action.");
                    yield break;
                }
                unit.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = unit, Ability = old }, TurnPinSlot);
                row.Add(SpiritPhase("granted", unit, channel, direct, old, oraclePool));
                if ((string)row[0]["nativePin"] != child.AssetGuid)
                {
                    problems.Add("The hotbar did not pin the granted temporary-spirit Turn action.");
                    yield break;
                }
                buffs.RemoveFact(current);
                yield return null;
                var removed = SpiritPhase("carrier-released", unit, channel, direct, old, oraclePool);
                removed["carrierRemoved"] = buffs.GetBuff(life) == null;
                removed["carrierDisposed"] = current.IsDisposed;
                row.Add(removed);
                if (!(bool)removed["carrierRemoved"] || !(bool)removed["carrierDisposed"])
                {
                    problems.Add("The native collection did not release the temporary carrier.");
                    yield break;
                }
                int before = unit.Descriptor.Resources.GetResourceAmount(oraclePool);
                int seq = Seq;
                turnSource = child.AssetGuid;
                var target = SpawnNative(Skeleton, "StaleSpiritPinTarget", Spot(3f, 0f));
                var stale = new UnitUseAbility(old, new TargetWrapper(unit));
                unit.Commands.Run(stale);
                foreach (object step in Settle(0, 12, () => stale.IsFinished ||
                    !unit.Commands.Raw.Any(command => ReferenceEquals(command, stale)))) yield return step;
                row.Add(new JObject { ["phase"] = "refused-stale-command", ["command"] = stale.Result.ToString(),
                    ["oracleBefore"] = before, ["oracleAfter"] = unit.Descriptor.Resources.GetResourceAmount(oraclePool),
                    ["saves"] = Saves(target, seq) });
                if (stale.Result.ToString() == "Success" || unit.Descriptor.Resources.GetResourceAmount(oraclePool) != before ||
                    Saves(target, seq).Count != 0)
                    problems.Add("The stale Spirit command executed or borrowed from the Oracle's pool.");

                buffs.AddBuff(other, unit, TimeSpan.FromMinutes(1));
                var replacement = buffs.GetBuff(other);
                if (replacement == null || !replacement.Active)
                {
                    problems.Add("The replacement carrier was not active.");
                    yield break;
                }
                row.Add(SpiritPhase("replacement", unit, channel, direct, old, oraclePool));
                buffs.RemoveFact(replacement);
                buffs.AddBuff(life, unit, TimeSpan.FromMinutes(1));
                current = buffs.GetBuff(life);
                if (current == null || !current.Active)
                {
                    problems.Add("The native Life carrier did not return.");
                    yield break;
                }
                unit.Descriptor.Resources.Restore(shamanPool);
                var restored = AcquiredDonor(unit, child);
                row.Add(SpiritPhase("returned", unit, channel, direct, restored, oraclePool));
                buffs.RemoveFact(current);
                bool hasExactly(JToken witness, int expected) => (int)witness["directGrants"] == expected &&
                    (bool)witness["source"] == (expected == 1) && (bool)witness["available"] == (expected == 1);
                if (!hasExactly(row[0], 1) || !hasExactly(row[1], 0) ||
                    !hasExactly(row[3], 0) || !hasExactly(row[4], 1))
                    problems.Add("Temporary spirit carrier changes did not reconcile to one route and its own pool.");
            }
            finally
            {
                unit.UISettings.SetSlot(priorSlot, TurnPinSlot);
                unit.UISettings.SetDirty();
                if (!(unit.UISettings.GetSlot(TurnPinSlot, unit) is MechanicActionBarSlotEmpty))
                    ObserveRestorationFailure("temporary spirit: the reserved fixture pin slot was not restored");
                foreach (var buff in unit.Descriptor.Buffs.Enumerable.Where(buff => buff.Blueprint == life || buff.Blueprint == other).ToArray())
                    unit.Descriptor.Buffs.RemoveFact(buff);
            }
        }

        private static JObject SpiritPhase(string phase, Kingmaker.EntitySystem.Entities.UnitEntityData unit,
            BlueprintFeature channel, BlueprintAbility direct, AbilityData action, BlueprintAbilityResource oraclePool)
        {
            var slot = unit.UISettings.GetSlot(TurnPinSlot, unit) as MechanicActionBarSlotAbility;
            return new JObject { ["phase"] = phase, ["nativePin"] = slot?.Ability?.Blueprint?.AssetGuid,
                ["source"] = unit.Descriptor.HasFact(channel),
                ["directGrants"] = unit.Descriptor.Abilities.Enumerable.Count(ability => ability.Blueprint == direct),
                ["available"] = action?.IsAvailableForCast == true, ["independentPool"] = unit.Descriptor.Resources.GetResourceAmount(oraclePool) };
        }
    }
}
