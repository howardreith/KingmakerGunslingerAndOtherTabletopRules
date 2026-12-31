using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private static int Dealt(UnitEntityData unit)
        {
            return TentacleTrace.Events.Where(value => (string)value["event"] == "dealt" && (string)value["unit"] == unit.UniqueId).Sum(value => (int)value["damage"]);
        }

        private object NextPulse(TentacleStage stage, int natural)
        {
            TentacleTrace.FieldSeeds.Clear();
            TentacleTrace.FieldSeeds.Enqueue(Seed(natural));
            int dice = TraceCount("field-die", null);
            return Running("the next round's die", () => TraceCount("field-die", null) > dice, 20);
        }

        private UnitUseAbility ClickBreakFree(TentacleStage stage, UnitEntityData unit)
        {
            new MechanicActionBarSlotAbility { Unit = unit, Ability = new AbilityData(unit.Descriptor.Abilities.GetAbility(stage.BreakFree)) }.OnClick();
            return unit.Commands.Standard as UnitUseAbility;
        }

        /// <summary>BT07, BT08, BT16, BT17, BT20, BT22, BT25 (dispel) and the lethal half of BT26, in real time.</summary>
        private IEnumerable<object> TentacleDefences(TentacleStage stage)
        {
            UnitEntityData main = stage.Main, foe = stage.Foe;
            var row = new JObject();
            Record["defences"] = row;
            var freedom = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("1533e782fca42b84ea370fc1dcbf4fc1");
            tentacles.Own("main character's effects", () =>
            {
                foreach (Buff buff in main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, freedom) || value.Blueprint.AssetGuid == "a719abac0ea0ce346b401060754cc1c0").ToArray()) buff.Remove();
            });

            // Freedom of Movement first, against a natural 20. The foe beside the ally is the control.
            main.Descriptor.AddBuff(freedom, main, TimeSpan.FromMinutes(10));
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            row["freedomFirst"] = new JObject
            {
                ["allyHeld"] = OnUnit(main, stage.Held) != null, ["allyDamage"] = Dealt(main), ["allyCanMove"] = main.Descriptor.State.CanMove,
                ["allySlowedByTerrain"] = main.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain), ["controlHeld"] = OnUnit(foe, stage.Held) != null, ["controlDamage"] = Dealt(foe)
            };
            Expect(!(bool)row["freedomFirst"]["allyHeld"] && (int)row["freedomFirst"]["allyDamage"] == 0 && !(bool)row["freedomFirst"]["allySlowedByTerrain"] &&
                (bool)row["freedomFirst"]["controlHeld"] && (int)row["freedomFirst"]["controlDamage"] >= 5, "Freedom of Movement did not stop a natural 20, or the control was not caught");

            // Without it the next round catches; given back during the hold it does nothing at once and makes the next paid escape certain.
            foreach (Buff buff in main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, freedom)).ToArray()) buff.Remove();
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            bool caught = OnUnit(main, stage.Held) != null;
            main.Descriptor.AddBuff(freedom, main, TimeSpan.FromMinutes(10));
            yield return GameFrames(10);
            var midHold = new JObject { ["caughtWithout"] = caught, ["stillHeldAfterTheBuff"] = OnUnit(main, stage.Held) != null };
            row["freedomDuringTheHold"] = midHold;
            Ready(main);
            if (!(bool)midHold["stillHeldAfterTheBuff"]) { Expect(false, "the engine removed the hold when Freedom of Movement arrived"); yield break; }
            UnitUseAbility escape = ClickBreakFree(stage, main);
            yield return Running("the certain escape", () => escape.IsFinished, 20);
            JToken attempt = TentacleTrace.Events.LastOrDefault(value => (string)value["event"] == "break-free");
            midHold["attempt"] = attempt;
            midHold["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2);
            midHold["heldAfterwards"] = OnUnit(main, stage.Held) != null;
            Expect(caught && attempt != null && (bool)attempt["Automatic"] && (int)attempt["Natural"] == 0 && !(bool)midHold["heldAfterwards"] && (double)midHold["standardCooldown"] > 0,
                "a paid escape under Freedom of Movement was not certain, rolled, or was free");

            // The other way out: held, then Freedom of Movement, then no escape. The next round lets go without damage.
            foreach (Buff buff in main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, freedom)).ToArray()) buff.Remove();
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            main.Descriptor.AddBuff(freedom, main, TimeSpan.FromMinutes(10));
            int before = Dealt(main);
            yield return NextPulse(stage, 20);
            yield return GameFrames(5);
            row["freedomAtMaintenance"] = new JObject { ["held"] = OnUnit(main, stage.Held) != null, ["damage"] = Dealt(main) - before,
                ["release"] = TentacleTrace.Events.LastOrDefault(value => (string)value["event"] == "release" && (string)value["unit"] == main.UniqueId)?["reason"] };
            Expect(!(bool)row["freedomAtMaintenance"]["held"] && (int)row["freedomAtMaintenance"]["damage"] == 0, "the next round did not let go of a creature with Freedom of Movement");
            foreach (Buff buff in main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, freedom)).ToArray()) buff.Remove();
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the first field's end", () => stage.Fields.Length == 0, 15);

            // Physical damage reduction stops a physical blow and not the tentacles. A native web stays when the hold goes.
            BlueprintFeature reduction = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(value => value != null && value.ComponentsArray.Length == 1 &&
                    value.ComponentsArray[0] is AddDamageResistancePhysical physical && !physical.BypassedByForm && physical.Value.IsValueSimple && physical.Value.Value >= 10)
                .OrderBy(value => value.name, StringComparer.Ordinal).FirstOrDefault();
            var web = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("a719abac0ea0ce346b401060754cc1c0");
            Expect(reduction != null && web != null, "no native damage reduction or web was found");
            if (reduction == null || web == null) yield break;
            tentacles.Own("main character's damage reduction", () => main.Descriptor.RemoveFact(reduction));
            int health = main.HPLeft;
            Rulebook.Trigger(new RuleDealDamage(foe, main, new PhysicalDamage(new DiceFormula(1, DiceType.D8), PhysicalDamageForm.Bludgeoning)));
            int withoutReduction = health - main.HPLeft;
            main.Descriptor.AddFact(reduction, null);
            health = main.HPLeft;
            Rulebook.Trigger(new RuleDealDamage(foe, main, new PhysicalDamage(new DiceFormula(1, DiceType.D8), PhysicalDamageForm.Bludgeoning)));
            int physicalLoss = health - main.HPLeft;
            health = main.HPLeft;
            before = Dealt(main);
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            row["damageReduction"] = new JObject { ["feature"] = reduction.name, ["physicalD8Before"] = withoutReduction, ["physicalD8After"] = physicalLoss, ["tentaclesDealt"] = Dealt(main) - before, ["healthLost"] = health - main.HPLeft };
            Expect(withoutReduction > 0 && physicalLoss == 0 && (int)row["damageReduction"]["tentaclesDealt"] >= 5 && (int)row["damageReduction"]["tentaclesDealt"] <= 10 &&
                (int)row["damageReduction"]["healthLost"] == (int)row["damageReduction"]["tentaclesDealt"], "physical damage reduction met the tentacles, or the control failed");
            main.Descriptor.AddBuff(web, foe, TimeSpan.FromMinutes(10));
            Ready(main);
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            escape = ClickBreakFree(stage, main);
            yield return Running("the escape under a web", () => escape.IsFinished, 20);
            row["otherRestraint"] = new JObject { ["tentaclesHold"] = OnUnit(main, stage.Held) != null, ["webHolds"] = OnUnit(main, web) != null, ["canMove"] = main.Descriptor.State.CanMove };
            Expect(!(bool)row["otherRestraint"]["tentaclesHold"] && (bool)row["otherRestraint"]["webHolds"] && !(bool)row["otherRestraint"]["canMove"], "the escape also removed the web, or the web did not hold");
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            foreach (Buff buff in main.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, web)).ToArray()) buff.Remove();
            row["otherRestraint"]["tentaclesHoldWithoutTheWeb"] = OnUnit(main, stage.Held) != null;
            Expect((bool)row["otherRestraint"]["tentaclesHoldWithoutTheWeb"], "removing the web released the tentacles' hold");

            // Real creatures from the game's data: no grapple for a swarm or an incorporeal creature, an ordinary one for a large brute.
            var creatures = new JObject();
            row["creatures"] = creatures;
            // Chosen by what the game's data gives them, not by name.
            Func<BlueprintUnit, Func<BlueprintComponent, bool>, bool> has = (unit, test) => unit.AddFacts != null && unit.AddFacts.Any(fact => fact != null && fact.ComponentsArray.Any(test));
            var kinds = new Dictionary<string, Func<BlueprintUnit, bool>>
            {
                { "swarm", unit => has(unit, value => value is SwarmDamageResistance || value is SwarmAoeVulnerability) },
                { "incorporeal", unit => has(unit, value => value is AddIncorporealDamageDivisor) },
                { "large", unit => unit.Size == Size.Large && unit.name.IndexOf("Troll", StringComparison.Ordinal) >= 0 }
            };
            foreach (string[] kind in kinds.Keys.Select(value => new[] { value }))
            {
                UnitEntityData creature = SpawnKind(stage, kinds[kind[0]], stage.Centre + stage.Away * 1.5f);
                if (creature == null) { Expect(false, "no " + kind[0] + " creature could be spawned"); continue; }
                yield return Running("the " + kind[0] + " creature to enter", () => creature.IsInState, 20);
                creature.Stats.HitPoints.BaseValue = 500;
                yield return NextPulse(stage, 20);
                yield return GameFrames(5);
                creatures[kind[0]] = new JObject { ["blueprint"] = creature.Blueprint.name,
                    ["swarmRules"] = creature.Descriptor.Progression.Features.SelectFactComponents<SwarmDamageResistance>().Any() || creature.Descriptor.Progression.Features.SelectFactComponents<SwarmAoeVulnerability>().Any(),
                    ["incorporealRules"] = creature.Descriptor.Progression.Features.SelectFactComponents<AddIncorporealDamageDivisor>().Any(),
                    ["features"] = new JArray(creature.Descriptor.Progression.Features.Enumerable.Take(30).Select(value => (object)value.Blueprint.name).ToArray()), ["size"] = creature.Descriptor.State.Size.ToString(), ["held"] = OnUnit(creature, stage.Held) != null, ["damage"] = Dealt(creature) };
                creature.Position = stage.Centre - stage.Away * 12f;
                if (stage.Fields.Length == 0 || TentacleRound(stage) >= 5) foreach (object wait in Renew(stage)) yield return wait;
            }
            foreach (string kind in new[] { "swarm", "incorporeal" })
                Expect(creatures[kind] != null && !(bool)creatures[kind]["held"] && (int)creatures[kind]["damage"] == 0, "a " + kind + " creature was grappled");
            Expect(creatures["large"] != null && (bool)creatures["large"]["held"] && (int)creatures["large"]["damage"] >= 5, "a large creature was not grappled by a natural 20");

            // A failed and a successful dispel of the whole field, by the native rule.
            foreach (object wait in Renew(stage)) yield return wait;
            var dispel = new JObject();
            row["dispel"] = dispel;
            AreaEffectEntityData target = stage.Fields.Single();
            foreach (int natural in new[] { 2, 20 })
            {
                UnityEngine.Random.InitState(Seed(natural));
                var rule = new RuleDispelMagic(stage.Caster, stage.Caster, target, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown);
                Rulebook.Trigger(rule);
                yield return GameFrames(20);
                dispel["natural" + natural] = new JObject { ["roll"] = rule.CheckRoll, ["DC"] = rule.DC, ["success"] = rule.Success, ["fieldLives"] = stage.Fields.Contains(target) && !target.IsEnded,
                    ["allyHeld"] = OnUnit(main, stage.Held) != null, ["allyTerrain"] = OnUnit(main, stage.Terrain) != null, ["openViews"] = (int)ProductStatic(TentacleViews, "OpenCount") };
            }
            Expect((bool)dispel["natural2"]["fieldLives"] && (bool)dispel["natural2"]["allyHeld"] && !(bool)dispel["natural20"]["fieldLives"] && !(bool)dispel["natural20"]["allyHeld"] &&
                !(bool)dispel["natural20"]["allyTerrain"], "a failed dispel touched the field, or a successful one left something");

            // A fatal squeeze: one damage event, then nothing of the field is left on the dead and nothing more is rolled for it.
            // The game gives each bandit a random race, and a half-orc fights on below zero for a round. Both kinds are asked for by name.
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            foreach (bool ferocious in new[] { false, true })
            {
                string kind = ferocious ? "lethalFerocious" : "lethal";
                UnitEntityData victim = null;
                for (int i = 0; i < 12 && victim == null; i++)
                {
                    UnitEntityData next = SpawnBandit(stage, stage.Centre - stage.Away * 12f, kind);
                    if (!next.Descriptor.State.Features.HalfOrcFerocity && !next.Descriptor.State.Features.Ferocity) victim = next;
                }
                Expect(victim != null, kind + ": the fixture needs a bandit without ferocity");
                if (victim == null) yield break;
                yield return Running("the victim to enter", () => victim.IsInState, 20);
                if (ferocious) victim.Descriptor.State.Features.HalfOrcFerocity.Retain();
                if (stage.Fields.Length == 0 || TentacleRound(stage) >= 4) foreach (object wait in Renew(stage)) yield return wait;
                victim.Stats.AdditionalCMD.BaseValue += 10; // only the twenty catches it
                victim.Descriptor.State.Immortality.Release();
                victim.Damage = victim.Damage + victim.HPLeft - 1;
                victim.Position = stage.Centre - stage.Away * 1.2f + Vector3.Cross(Vector3.up, stage.Away);
                bool alive = !victim.Descriptor.State.IsDead && victim.HPLeft == 1;
                yield return NextPulse(stage, 20);
                yield return GameFrames(5);
                var lethal = new JObject { ["blueprint"] = victim.Blueprint.name, ["race"] = victim.Descriptor.Progression.Race?.name, ["constitution"] = victim.Stats.Constitution.ModifiedValue, ["aliveBefore"] = alive,
                    ["hitPointsAfter"] = victim.HPLeft, ["dead"] = victim.Descriptor.State.IsDead, ["lifeState"] = victim.Descriptor.State.LifeState.ToString(), ["held"] = OnUnit(victim, stage.Held) != null, ["damageEvents"] = TraceCount("dealt", victim) };
                row[kind] = lethal;
                if (ferocious)
                {
                    Expect(!(bool)lethal["dead"] && (bool)lethal["held"] && (int)lethal["hitPointsAfter"] < 0, "a creature that fights on below zero was let go or killed");
                    yield return Running("the end of its ferocity", () => victim.Descriptor.State.IsDead, 15);
                    yield return GameFrames(5);
                    lethal["heldOnceDead"] = OnUnit(victim, stage.Held) != null;
                }
                int events = TentacleTrace.Events.Count(value => (string)value["unit"] == victim.UniqueId);
                yield return NextPulse(stage, 10);
                yield return GameFrames(10);
                lethal["laterEvents"] = TentacleTrace.Events.Count(value => (string)value["unit"] == victim.UniqueId) - events;
                Expect((bool)lethal["aliveBefore"] && (int)lethal["laterEvents"] == 0 && (ferocious ? !(bool)lethal["heldOnceDead"] : (bool)lethal["dead"] && !(bool)lethal["held"] && (int)lethal["damageEvents"] == 1),
                    kind + ": a dead victim was still held or attacked");
            }

            // The caster falls unconscious, then dies. The field goes on in its name until its own deadline.
            var lost = new JObject();
            row["casterLost"] = lost;
            foreach (object wait in Renew(stage)) yield return wait;
            object state = stage.State(stage.Fields.Single());
            long deadline = (long)TentacleTrace.Read(state, "Deadline");
            stage.Caster.Damage = stage.Caster.Damage + stage.Caster.HPLeft + 1;
            yield return Running("the caster to fall", () => stage.Caster.Descriptor.State.IsUnconscious, 15);
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            lost["unconscious"] = new JObject { ["state"] = stage.Caster.Descriptor.State.LifeState.ToString(), ["attacker"] = LastAttacker(stage), ["allyHeld"] = OnUnit(main, stage.Held) != null };
            stage.Caster.Descriptor.State.Immortality.Release();
            stage.Caster.Damage = stage.Caster.Damage + 200;
            yield return Running("the caster to die", () => stage.Caster.Descriptor.State.IsDead, 15);
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            lost["dead"] = new JObject { ["state"] = stage.Caster.Descriptor.State.LifeState.ToString(), ["attacker"] = LastAttacker(stage), ["allyHeld"] = OnUnit(main, stage.Held) != null, ["dismissOffered"] = OnUnit(stage.Caster, stage.Control) != null };
            yield return Running("the field's own end", () => stage.Fields.Length == 0, 60);
            lost["endedAfterDeadlineMs"] = Math.Round((Game.Instance.TimeController.GameTime.Ticks - deadline) / 10000.0);
            lost["dice"] = TentacleTrace.Events.Count(value => (string)value["event"] == "field-die" && (double)value["gameSeconds"] > TimeSpan.FromTicks(deadline).TotalSeconds - 42.05);
            Expect((string)lost["unconscious"]["attacker"] == "caster" && (string)lost["dead"]["attacker"] == "caster" && (bool)lost["dead"]["allyHeld"] && (int)lost["dice"] == 7 &&
                (double)lost["endedAfterDeadlineMs"] >= 0 && (double)lost["endedAfterDeadlineMs"] < 200, "losing the caster changed the field's time, rounds or name");
        }

        private static int TentacleRound(TentacleStage stage) { return (int)TentacleTrace.Read(stage.State(stage.Fields.Single()), "Round"); }

        private string LastAttacker(TentacleStage stage)
        {
            string id = (string)TentacleTrace.Events.Last(value => (string)value["event"] == "dealt")["attacker"];
            return id == stage.Caster.UniqueId ? "caster" : id;
        }

        private IEnumerable<object> Renew(TentacleStage stage)
        {
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the old field's end", () => stage.Fields.Length == 0, 15);
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
        }

        private UnitEntityData SpawnKind(TentacleStage stage, Func<BlueprintUnit, bool> kind, Vector3 position)
        {
            foreach (BlueprintUnit blueprint in ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(value => value != null && value.Prefab != null && kind(value) &&
                    value.name.IndexOf("Summon", StringComparison.Ordinal) < 0 && value.Faction != null).OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).Take(12))
            {
                UnitEntityData unit = null;
                try
                {
                    unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                }
                catch (Exception) { continue; }
                if (unit == null) continue;
                if (!unit.IsEnemy(stage.Main)) { Unqueue(unit); unit.Dispose(); continue; }
                spawned.Add(unit);
                unit.IsBrainActive = false;
                unit.Descriptor.State.Immortality.Retain();
                return unit;
            }
            return null;
        }

        /// <summary>Runs the spell's own pass once more from inside the first damage that a field deals.</summary>
        private sealed class PassWithinDamage : Kingmaker.PubSubSystem.IDamageHandler
        {
            internal Func<int> Checks;
            internal Action Pass;
            internal int Runs, ChecksInside;

            public void HandleDamageDealt(Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage dealDamage)
            {
                if (Runs != 0 || Checks() == 0) return;
                Runs++;
                int before = Checks();
                Pass();
                ChecksInside += Checks() - before;
            }
        }

        /// <summary>
        /// A pass started by the damage of another pass, induced on the game's own damage event. The second creature is checked by the inner
        /// pass, and the outer one must not check, hold or hurt it again for the same field and round.
        /// </summary>
        private IEnumerable<object> TentacleNested(TentacleStage stage)
        {
            var row = new JObject();
            Record["nested"] = row;
            UnitEntityData[] inside = { stage.Main, stage.Foe };
            stage.Main.Position = stage.Centre - stage.Away * 1.5f;
            stage.Foe.Position = stage.Centre + stage.Away * 1.5f;
            yield return GameFrames(3);
            int[] damageBefore = inside.Select(unit => unit.Damage).ToArray();
            MethodInfo tick = stage.Runtime.GetMethod("Tick", Any);
            var nested = new PassWithinDamage { Checks = () => TraceCount("check", null), Pass = () => tick.Invoke(null, null) };
            using (tentacles.Hold("the pass within the damage", () => Kingmaker.PubSubSystem.EventBus.Unsubscribe(nested)))
            {
                Kingmaker.PubSubSystem.EventBus.Subscribe(nested);
                foreach (object wait in CastTentacles(stage, stage.Centre, 19)) yield return wait;
            }
            JToken[] checks = TentacleTrace.Events.Where(value => (string)value["event"] == "check").ToArray();
            row["innerPasses"] = nested.Runs;
            row["checksInside"] = nested.ChecksInside;
            row["checks"] = new JArray(checks.Select(value => (string)value["unit"] + " round " + value["round"]));
            row["held"] = new JArray(inside.Select(unit => OnUnit(unit, stage.Held) != null));
            row["damaged"] = new JArray(inside.Select((unit, i) => unit.Damage - damageBefore[i]));
            Expect(nested.Runs == 1 && nested.ChecksInside >= 1, "no check was made inside the damage, so nothing was tested");
            foreach (UnitEntityData unit in inside)
                Expect(checks.Count(value => (string)value["unit"] == unit.UniqueId && (int)value["round"] == 0) == 1, unit.Blueprint.name + " was not checked exactly once in the first round");
        }

        /// <summary>BT05's reentry, BT13, and the pause, delay and walking parts of BT19 and BT26.</summary>
        private IEnumerable<object> TentacleTiming(TentacleStage stage)
        {
            UnitEntityData main = stage.Main;
            var row = new JObject();
            Record["timing"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 40;

            // Walking out and back in within one round is a new attack with the same die, and only then.
            main.Position = stage.Centre - stage.Away * 5.2f;
            foreach (object wait in CastTentacles(stage, stage.Centre, 3)) yield return wait;
            int checks = TraceCount("check", main);
            Expect(OnUnit(main, stage.Held) == null && checks == 1, "the fixture needs the ally inside and free");
            Ready(main);
            var outward = new UnitMoveTo(stage.Centre - stage.Away * 8f, 0.1f);
            main.Commands.Run(outward);
            yield return Running("walking out", () => outward.IsFinished, 15);
            yield return GameFrames(3);
            bool terrainOutside = OnUnit(main, stage.Terrain) != null;
            Ready(main);
            var inward = new UnitMoveTo(stage.Centre - stage.Away * 5f, 0.1f);
            main.Commands.Run(inward);
            yield return Running("walking in", () => TraceCount("check", main) > checks || inward.IsFinished, 15);
            yield return GameFrames(5);
            JToken[] entries = TentacleTrace.Events.Where(value => (string)value["event"] == "check" && (string)value["unit"] == main.UniqueId).ToArray();
            row["reentry"] = new JObject { ["terrainOutside"] = terrainOutside, ["checks"] = entries.Length, ["dice"] = new JArray(entries.Select(value => value["dieUsed"]).ToArray()),
                ["rounds"] = new JArray(entries.Select(value => value["round"]).ToArray()), ["diceRolled"] = TraceCount("field-die", null) };
            Expect(!terrainOutside && entries.Length == 2 && (int)entries[0]["dieUsed"] == 3 && (int)entries[1]["dieUsed"] == 3 && (int)entries[0]["round"] == (int)entries[1]["round"],
                "walking out and in was not one new attack with the round's die");

            // While the game is paused nothing moves.
            main.Position = stage.Centre;
            main.Commands.InterruptAll(true);
            yield return NextPulse(stage, 10);
            yield return GameFrames(5);
            Expect(OnUnit(main, stage.Held) != null, "the fixture needs the ally held");
            // The order to pause is obeyed from the next frame on.
            int settled = 0;
            yield return Until("the pause to take hold", () => { Game.Instance.IsPaused = true; return ++settled > 5; }, 5);
            int events = TentacleTrace.Events.Count;
            long clock = Game.Instance.TimeController.GameTime.Ticks;
            double resume = Time.realtimeSinceStartup + 8;
            yield return Until("eight paused seconds", () => { Game.Instance.IsPaused = true; return Time.realtimeSinceStartup >= resume; }, 20);
            row["paused"] = new JObject { ["events"] = TentacleTrace.Events.Count - events, ["clockMoved"] = Game.Instance.TimeController.GameTime.Ticks - clock };
            Expect((int)row["paused"]["events"] == 0 && (long)row["paused"]["clockMoved"] == 0, "something happened while the game was paused");

            // A click taken back before it acts costs nothing and rolls nothing. Two quick clicks are one attempt.
            Ready(main);
            int attempts = TraceCount("break-free", main);
            UnitUseAbility first = ClickBreakFree(stage, main);
            first.Interrupt();
            yield return Running("the cancelled attempt", WaitSeconds(0.5), 10);
            row["cancelled"] = new JObject { ["attempts"] = TraceCount("break-free", main) - attempts, ["standardCooldown"] = main.CombatState.Cooldown.StandardAction };
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            ClickBreakFree(stage, main);
            UnitUseAbility second = ClickBreakFree(stage, main);
            yield return Running("the double click", () => second == null || second.IsFinished, 15);
            yield return Running("a moment more", WaitSeconds(1), 10);
            row["doubleClick"] = new JObject { ["attempts"] = TraceCount("break-free", main) - attempts, ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2) };
            Expect((int)row["cancelled"]["attempts"] == 0 && (double)row["cancelled"]["standardCooldown"] == 0, "a cancelled attempt rolled or cost something");
            Expect((int)row["doubleClick"]["attempts"] == 1 && (double)row["doubleClick"]["standardCooldown"] > 0, "two clicks were not one paid attempt");

            // The caster delays its turn. Its field still opens one round per window and never two for one turn.
            foreach (object wait in Renew(stage)) yield return wait;
            TentacleTrace.FieldSeeds.Clear();
            object state = stage.State(stage.Fields.Single());
            double cast = TimeSpan.FromTicks((long)TentacleTrace.Read(state, "CastAt")).TotalSeconds;
            JoinTentacleFight(stage, true);
            int delays = 0;
            int lastRound = -1;
            yield return Running("the delayed rounds", () =>
            {
                AreaEffectEntityData[] fields = stage.Fields;
                if (fields.Length == 0) return true;
                TurnController turn = stage.Combat.CurrentTurn;
                if (turn == null || stage.Combat.WaitingForUI.Value || turn.Status != TurnController.TurnStatus.Preparing && turn.Status != TurnController.TurnStatus.Acting) return false;
                if (ReferenceEquals(turn.Unit, stage.Caster) && delays < 3 && turn.CanDelay() && stage.Combat.RoundNumber != lastRound)
                {
                    UnitEntityData later = stage.Combat.SortedUnits.LastOrDefault(unit => !ReferenceEquals(unit, stage.Caster));
                    lastRound = stage.Combat.RoundNumber;
                    delays++;
                    turn.DelayInitiaive(later);
                    return false;
                }
                turn.ForceToEnd(true);
                return false;
            }, 120);
            JToken[] dice = TentacleTrace.Events.Where(value => (string)value["event"] == "field-die" && (double)value["gameSeconds"] >= cast - 0.01).ToArray();
            double[] offsets = dice.Select(value => Math.Round((double)value["gameSeconds"] - cast, 3)).ToArray();
            row["delayed"] = new JObject { ["delays"] = delays, ["openedAt"] = new JArray(offsets.Select(value => (object)value).ToArray()),
                ["onTheCastersTurn"] = new JArray(dice.Select(value => (object)((string)value["turn"] == stage.Caster.UniqueId)).ToArray()) };
            Expect(delays > 0 && offsets.Length == 7 && offsets.Select((value, n) => value >= n * 6 - 0.25 && value < n * 6 + 6).All(value => value), "delayed turns lost, added or misplaced a round");
        }
    }
}
