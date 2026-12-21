using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>The engine's own notices that an order has started and has ended.</summary>
    internal sealed class TentacleCommandListener : IDisposable, IUnitCommandStartHandler, IUnitCommandEndHandler, IGlobalSubscriber
    {
        private readonly Action<UnitCommand> start, end;
        internal TentacleCommandListener(Action<UnitCommand> atStart, Action<UnitCommand> atEnd) { start = atStart; end = atEnd; EventBus.Subscribe(this); }
        public void Dispose() { EventBus.Unsubscribe(this); }
        public void HandleUnitCommandDidStart(UnitCommand command) { start(command); }
        public void HandleUnitCommandDidEnd(UnitCommand command) { end(command); }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private const string MagicMissileId = "4ac47ddb9fa1eaf43a1b6809980cfbd2", FireballId = "2d81362af43aeac4387a3d4fced489c3";

        // ---- R6-F12: Break Free between the order and the deed ---------------------------------------------------------------

        /// <summary>A real order that has to wait for the creature's next standard action.</summary>
        private UnitUseAbility PendingEscape(TentacleStage stage, UnitEntityData unit, float wait, JObject into)
        {
            Ready(unit);
            unit.CombatState.Cooldown.StandardAction = wait;
            UnitUseAbility order = ClickBreakFree(stage, unit);
            AreaEffectEntityData field = stage.Fields.FirstOrDefault(area => OnUnit(unit, stage.Held) != null && OnUnit(unit, stage.Held).SourceAreaEffectId == area.UniqueId);
            into["orderIsBreakFree"] = order != null && ReferenceEquals(order.Spell.Blueprint, stage.BreakFree);
            into["waiting"] = order != null && !order.IsStarted && !order.IsFinished;
            into["holdGeneration"] = field == null ? 0 : Generation(stage, field, unit);
            return order;
        }

        private static int Generation(TentacleStage stage, AreaEffectEntityData area, UnitEntityData unit)
        {
            return (int)stage.State(area).GetType().GetMethod("HoldOf", Any).Invoke(stage.State(area), new object[] { unit.UniqueId });
        }

        private IEnumerable<object> TentacleOrders(TentacleStage stage)
        {
            var row = new JObject();
            Record["orders"] = row;
            UnitEntityData main = stage.Main;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 80;
            Action<string, UnitUseAbility, int> settled = (label, order, attempts) =>
            {
                var one = (JObject)row[label];
                one["result"] = order.Result.ToString();
                one["acted"] = order.IsActed;
                one["attempts"] = TraceCount("break-free", main) - attempts;
            };

            // The whole field is dispelled while the order waits.
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            int before = TraceCount("break-free", main);
            var dispelled = new JObject();
            row["dispelled"] = dispelled;
            UnitUseAbility pending = PendingEscape(stage, main, 3f, dispelled);
            UnityEngine.Random.InitState(Seed(20));
            var dispel = new RuleDispelMagic(stage.Caster, stage.Caster, stage.Fields.Single(), RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown);
            Rulebook.Trigger(dispel);
            dispelled["dispelSucceeded"] = dispel.Success;
            yield return Running("the time of the order", WaitSeconds(4), 20);
            settled("dispelled", pending, before);
            dispelled["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2);
            Expect((bool)dispelled["waiting"] && dispel.Success && (int)dispelled["attempts"] == 0 && !(bool)dispelled["acted"] && (double)dispelled["standardCooldown"] == 0, "an escape ordered before the dispel rolled or cost something");

            foreach (object wait in TentacleCommitment(stage, row)) yield return wait;

            // Let go by a natural 1, caught again by the next round, while the old order still waits.
            foreach (object wait in Renew(stage)) yield return wait;
            yield return NextPulse(stage, 20);
            yield return GameFrames(5);
            before = TraceCount("break-free", main);
            var recaught = new JObject();
            row["recaught"] = recaught;
            pending = PendingEscape(stage, main, 60f, recaught);
            yield return NextPulse(stage, 1);
            yield return GameFrames(5);
            recaught["releasedBetween"] = OnUnit(main, stage.Held) == null;
            yield return NextPulse(stage, 20);
            yield return GameFrames(5);
            recaught["newGeneration"] = Generation(stage, stage.Fields.Single(), main);
            ClearCooldowns(main);
            yield return Running("the time of the old order", WaitSeconds(2), 20);
            settled("recaught", pending, before);
            recaught["stillHeld"] = OnUnit(main, stage.Held) != null;
            recaught["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2);
            Expect((bool)recaught["waiting"] && (bool)recaught["releasedBetween"] && (int)recaught["newGeneration"] > (int)recaught["holdGeneration"] && (int)recaught["attempts"] == 0 && (bool)recaught["stillHeld"] && (double)recaught["standardCooldown"] == 0,
                "an order against the earlier hold acted on the new one, or cost something");
            // A new order against the new hold is one ordinary attempt.
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            UnitUseAbility valid = ClickBreakFree(stage, main);
            yield return Running("the valid order", () => valid.IsFinished, 15);
            yield return GameFrames(5);
            recaught["validOrder"] = new JObject { ["attempts"] = TraceCount("break-free", main) - before, ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2), ["free"] = OnUnit(main, stage.Held) == null };
            Expect((int)recaught["validOrder"]["attempts"] == 1 && (double)recaught["validOrder"]["standardCooldown"] > 0 && (bool)recaught["validOrder"]["free"], "a valid order was not settled exactly once");

            // A stronger field takes the hold over while the order waits.
            foreach (object wait in Renew(stage)) yield return wait;
            if (OnUnit(main, stage.Held) == null) { yield return NextPulse(stage, 20); yield return GameFrames(5); }
            AreaEffectEntityData weaker = stage.Fields.Single();
            before = TraceCount("break-free", main);
            var taken = new JObject();
            row["takenOver"] = taken;
            pending = PendingEscape(stage, main, 3f, taken);
            stage.Book.AddCasterLevel();
            stage.Book.AddCasterLevel();
            stage.Book.Rest();
            TentacleTrace.FieldSeeds.Enqueue(Seed(20));
            Rulebook.Trigger(new RuleCastSpell(stage.Book.GetMemorizedSpells(4).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell)).Spell, new TargetWrapper(stage.Centre)));
            yield return FieldStarts(stage, 2);
            yield return GameFrames(5);
            AreaEffectEntityData stronger = stage.Fields.Single(area => !ReferenceEquals(area, weaker));
            taken["heldByTheStrongerField"] = OnUnit(main, stage.Held)?.SourceAreaEffectId == stronger.UniqueId;
            yield return Running("the time of the order", WaitSeconds(4), 20);
            settled("takenOver", pending, before);
            taken["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2);
            Expect((bool)taken["waiting"] && (bool)taken["heldByTheStrongerField"] && (int)taken["attempts"] == 0 && (double)taken["standardCooldown"] == 0, "an order against the weaker field's hold was spent on the stronger one");
            yield return FieldsEnd(stage);

            // The mode changes between the order and the deed, both ways. One order is at most one attempt, and each attempt is paid.
            // Whether or not the action for it is there, nothing may be lost, made twice or made free.
            foreach (string label in new[] { "intoTurnsWithoutTheAction", "intoTurns", "outOfTurns" })
            {
                bool intoTurns = label != "outOfTurns";
                var mode = new JObject();
                row[label] = mode;
                JoinTentacleFight(stage, false);
                foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                TentacleTrace.EscapeSeeds.Clear();
                foreach (int natural in new[] { 2, 2, 2 }) TentacleTrace.EscapeSeeds.Enqueue(Seed(natural));
                before = TraceCount("break-free", main);
                if (intoTurns)
                {
                    pending = PendingEscape(stage, main, 1.5f, mode);
                    JoinTentacleFight(stage, true);
                    if (label == "intoTurns") ClearCooldowns(main);
                    foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
                }
                else
                {
                    JoinTentacleFight(stage, true);
                    foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
                    pending = ClickBreakFree(stage, main);
                    mode["waiting"] = pending != null && !pending.IsActed;
                    JoinTentacleFight(stage, false);
                }
                yield return Running("the order's end", () => pending == null || pending.IsFinished, 15);
                yield return GameFrames(20);
                if (pending != null) settled(label, pending, before);
                mode["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2);
                mode["hasStandard"] = main.HasStandardAction();
                int made = TraceCount("break-free", main) - before;
                bool paid = main.CombatState.Cooldown.StandardAction > 0 || CombatControllerInTurns() && !main.HasStandardAction();
                mode["paid"] = paid;
                mode["attempts"] = made;
                Expect((bool)mode["waiting"] && made <= 1 && (made == 1) == paid, label + ": an order across the change of mode was not settled once and paid once");
                // The engine drops a waiting order as the mode changes. A new order in the new mode is one paid attempt.
                if (made == 0)
                {
                    if (!intoTurns) Ready(main);
                    UnitUseAbility again = ClickBreakFree(stage, main);
                    yield return Running("the new order", () => again != null && again.IsFinished, 15);
                    yield return GameFrames(10);
                    mode["newOrder"] = new JObject { ["attempts"] = TraceCount("break-free", main) - before, ["hasStandard"] = main.HasStandardAction(), ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2) };
                    Expect((int)mode["newOrder"]["attempts"] == 1 && (main.CombatState.Cooldown.StandardAction > 0 || CombatControllerInTurns() && !main.HasStandardAction()), label + ": the new order was not one paid attempt");
                }
                JoinTentacleFight(stage, false);
                yield return FieldsEnd(stage);
            }

            // No action left: the button does nothing.
            JoinTentacleFight(stage, true);
            foreach (object wait in CastInTurns(stage)) yield return wait;
            foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            UnitUseAbility spent = ClickBreakFree(stage, main);
            yield return Running("the attempt that uses the action", () => spent != null && spent.IsFinished, 15);
            yield return GameFrames(10);
            before = TraceCount("break-free", main);
            var slot = new MechanicActionBarSlotAbility { Unit = main, Ability = new AbilityData(main.Descriptor.Abilities.GetAbility(stage.BreakFree)) };
            var without = new JObject { ["held"] = OnUnit(main, stage.Held) != null, ["actionSpent"] = !main.HasStandardAction(), ["buttonActive"] = slot.IsPossibleActive };
            row["withoutAnAction"] = without;
            slot.OnClick();
            without["orderGiven"] = main.Commands.Standard != null && !main.Commands.Standard.IsFinished;
            yield return GameFrames(30); // no game time passes in a turn in which nobody acts
            without["attempts"] = TraceCount("break-free", main) - before;
            Expect((bool)without["held"] && (bool)without["actionSpent"] && !(bool)without["buttonActive"] && !(bool)without["orderGiven"] && (int)without["attempts"] == 0, "Break Free was offered without an action for it");
            JoinTentacleFight(stage, false);
            yield return FieldsEnd(stage);

            // The switch is on and its own order waits; the player orders a spell. The spell comes first, and the player's auto-use choice stays.
            var race = new JObject();
            row["spellAgainstTheSwitch"] = race;
            var missile = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(MagicMissileId);
            Ability lent = main.Descriptor.AddFact<Ability>(missile);
            tentacles.Own("lent missile", () => { main.AutoUseAbility = null; main.Descriptor.RemoveFact(missile); });
            main.AutoUseAbility = lent.Data;
            // A fighter cannot otherwise cast while held: even a natural 20 misses the concentration check.
            int charisma = main.Stats.Charisma.BaseValue;
            tentacles.Own("main character's Charisma", () => main.Stats.Charisma.BaseValue = charisma);
            main.Stats.Charisma.BaseValue = 40;
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            for (int i = 0; i < 4; i++) TentacleTrace.FieldSeeds.Enqueue(Seed(20));
            ActivatableAbility keep = main.Descriptor.ActivatableAbilities.Enumerable.First(value => ReferenceEquals(value.Blueprint, stage.Keep));
            Ready(main);
            main.IsBrainActive = false;
            before = TraceCount("break-free", main);
            main.CombatState.Cooldown.StandardAction = 2f;
            new MechanicActionBarSlotActivableAbility { Unit = main, ActivatableAbility = keep }.OnClick();
            race["switchIsOn"] = keep.IsOn;
            TentacleTrace.ConcentrationSeeds.Enqueue(Seed(20));
            var spell = new UnitUseAbility(lent.Data, new TargetWrapper(stage.Foe));
            main.Commands.Run(spell);
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            yield return Running("the ordered spell", () => spell.IsFinished, 20);
            race["spell"] = spell.Result.ToString();
            race["attemptsBeforeTheSpell"] = TraceCount("break-free", main) - before;
            yield return Running("the switch's own attempt", () => TraceCount("break-free", main) > before, 20);
            race["attemptsAfterwards"] = TraceCount("break-free", main) - before;
            race["autoUseKept"] = main.AutoUseAbility != null && ReferenceEquals(main.AutoUseAbility.Blueprint, missile);
            Expect((bool)race["switchIsOn"] && spell.Result == UnitCommand.ResultType.Success && (int)race["attemptsBeforeTheSpell"] == 0 && (int)race["attemptsAfterwards"] == 1 && (bool)race["autoUseKept"],
                "the switch went before the player's spell, or changed the player's auto-use");
            main.AutoUseAbility = null;

            // Equal chances: the maneuver is rolled, and nothing else.
            var tie = new JObject();
            row["tie"] = tie;
            keep.IsOn = false;
            foreach (object wait in Renew(stage)) yield return wait;
            if (OnUnit(main, stage.Held) == null) { yield return NextPulse(stage, 20); yield return GameFrames(5); }
            int mobilityBase = main.Stats.SkillMobility.BaseValue;
            tentacles.Own("main character's Mobility", () => main.Stats.SkillMobility.BaseValue = mobilityBase);
            TentacleWitness witness = OwnWitness();
            for (int round = 0; round < 2; round++)
            {
                Ready(main);
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
                witness.Skills.Clear();
                before = TraceCount("break-free", main);
                UnitUseAbility attempt = ClickBreakFree(stage, main);
                yield return Running("the attempt", () => attempt.IsFinished, 15);
                yield return GameFrames(5);
                JToken seen = TentacleTrace.Events.Last(value => (string)value["event"] == "break-free");
                if (round == 0) main.Stats.SkillMobility.BaseValue += (int)seen["ManeuverBonus"] - (int)seen["MobilityBonus"];
                else
                {
                    tie["maneuverBonus"] = seen["ManeuverBonus"];
                    tie["mobilityBonus"] = seen["MobilityBonus"];
                    tie["method"] = seen["Method"];
                    tie["mobilityChecksRolled"] = witness.Skills.Count(id => id == main.UniqueId);
                    tie["attempts"] = TraceCount("break-free", main) - before;
                }
            }
            Expect((int)tie["maneuverBonus"] == (int)tie["mobilityBonus"] && (string)tie["method"] == "CombatManeuver" && (int)tie["mobilityChecksRolled"] == 0 && (int)tie["attempts"] == 1, "on equal chances something other than one grapple check was rolled");
            yield return FieldsEnd(stage);
        }

        /// <summary>The descriptors a component really protects from.</summary>
        private static SpellDescriptor Guards(BlueprintComponent component)
        {
            return component is SpellImmunityToSpellDescriptor ? ((SpellImmunityToSpellDescriptor)component).Descriptor.Value : component is BuffDescriptorImmunity ? ((BuffDescriptorImmunity)component).Descriptor.Value : SpellDescriptor.None;
        }

        /// <summary>
        /// The engine's own steps of one Break Free: it starts, acts and is paid. A valid order shows them in order. In the other one a
        /// real dispel comes in the only moment between its start and its deed: while the game tells everyone that it has started.
        /// </summary>
        private IEnumerable<object> TentacleCommitment(TentacleStage stage, JObject rows)
        {
            UnitEntityData main = stage.Main;
            foreach (bool turns in new[] { false, true })
            {
                var row = new JObject();
                rows[turns ? "commitmentInTurns" : "commitment"] = row;
                foreach (string label in new[] { "valid", "dispelledAsItStarts" })
                {
                    JoinTentacleFight(stage, turns);
                    if (turns)
                    {
                        foreach (object wait in CastInTurns(stage)) yield return wait;
                        foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
                    }
                    else
                    {
                        foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                        Ready(main);
                    }
                    AreaEffectEntityData field = stage.Fields.Single();
                    TentacleTrace.EscapeSeeds.Clear();
                    TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
                    int events = TentacleTrace.Events.Count;
                    TentacleTrace.WatchedUnit = main;
                    TentacleTrace.WatchedAbility = stage.BreakFree;
                    TentacleTrace.WatchedGeneration = () => Generation(stage, field, main);
                    bool dispelled = false;
                    Action<UnitCommand> started = command =>
                    {
                        TentacleTrace.Command("has started", command);
                        var use = command as UnitUseAbility;
                        if (label == "valid" || dispelled || use == null || !ReferenceEquals(command.Executor, main) || !ReferenceEquals(use.Spell.Blueprint, stage.BreakFree)) return;
                        UnityEngine.Random.InitState(Seed(20));
                        var dispel = new RuleDispelMagic(stage.Caster, stage.Caster, field, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown);
                        Rulebook.Trigger(dispel);
                        dispelled = dispel.Success;
                        TentacleTrace.Command("the field is dispelled", command);
                    };
                    UnitUseAbility order;
                    using (new TentacleCommandListener(started, command => TentacleTrace.Command("has ended", command)))
                    {
                        order = ClickBreakFree(stage, main);
                        yield return Running("the order's end", () => order != null && order.IsFinished, 15);
                        yield return GameFrames(10);
                    }
                    TentacleTrace.WatchedUnit = null;
                    JToken[] steps = TentacleTrace.Events.Skip(events).Where(value => (string)value["event"] == "command").ToArray();
                    Func<string, JToken> step = moment => steps.FirstOrDefault(value => (string)value["moment"] == moment);
                    var one = new JObject
                    {
                        ["steps"] = new JArray(steps.Select(value => { var copy = (JObject)value.DeepClone(); foreach (string key in new[] { "event", "unit", "turn" }) copy.Remove(key); return (object)copy; }).ToArray()),
                        ["orders"] = steps.Select(value => (int)value["order"]).Distinct().Count(), ["frames"] = steps.Select(value => (int)value["frame"]).Distinct().Count(), ["moments"] = steps.Select(value => (long)value["ticks"]).Distinct().Count(),
                        ["dispelled"] = dispelled, ["attempts"] = TentacleTrace.Events.Skip(events).Count(value => (string)value["event"] == "break-free"), ["result"] = order.Result.ToString(), ["acted"] = order.IsActed,
                        ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2), ["hasStandard"] = main.HasStandardAction()
                    };
                    row[label] = one;
                    string name = (turns ? "in turns, " : "in real time, ") + label;
                    Expect(step("has started") != null && (bool)step("has started")["started"] && !(bool)step("has started")["acted"] && (int)step("has started")["holdGeneration"] > 0 && (int)one["orders"] == 1 && (int)one["frames"] == 1 && (int)one["moments"] == 1,
                        name + ": the order did not start and settle within one step of the engine");
                    bool paid = turns ? !(bool)one["hasStandard"] : (double)one["standardCooldown"] > 0;
                    if (label == "valid") Expect((string)steps[0]["moment"] == "has started" && steps.Count(value => (string)value["moment"] == "acts") == 1 && steps.Count(value => (string)value["moment"] == "paid") == 1 && (int)one["attempts"] == 1 && paid && (bool)one["acted"],
                        name + ": a committed order was not settled exactly once");
                    else Expect(dispelled && step("acts") == null && step("paid") == null && (int)one["attempts"] == 0 && !paid && !(bool)one["acted"] && (string)one["result"] == "Interrupt", name + ": an order whose field was dispelled as it started still acted, rolled or cost something");
                    JoinTentacleFight(stage, false);
                    yield return FieldsEnd(stage);
                    Ready(main);
                }
            }
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
        }

        private static bool CombatControllerInTurns() { return TurnBased.Controllers.CombatController.IsInTurnBasedCombat(); }

        private IEnumerable<object> CastInTurns(TentacleStage stage)
        {
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return GameFrames(10);
            Expect(OnUnit(stage.Main, stage.Held) != null, "the fixture needs the ally held");
        }

        // ---- R6-F13: a monster's grapple, a teleport, and what remains of two fields ---------------------------------------------

        private static JObject MonsterGrapples(UnitEntityData monster, UnitEntityData victim, BlueprintScriptableObject source)
        {
            var action = ScriptableObject.CreateInstance<ContextActionGrapple>();
            var context = new MechanicsContext(monster, monster.Descriptor, source, null, new TargetWrapper(victim));
            // The engine's controller ends a grapple whose owner threatens with nothing, and the victim tries to get out once a round.
            monster.Descriptor.State.Features.ImprovedUnarmedStrike.Retain();
            using (context.GetDataScope(new TargetWrapper(victim))) action.RunAction();
            UnitPartGrappleTarget grip = victim.Get<UnitPartGrappleTarget>();
            if (grip != null) grip.LastBreakFreeAttempt = Game.Instance.TimeController.GameTime + TimeSpan.FromSeconds(120);
            var hand = Kingmaker.Controllers.Combat.UnitEngagementExtension.GetThreatHand(monster);
            return new JObject
            {
                ["begun"] = grip != null, ["hand"] = hand == null ? null : hand.Weapon.Blueprint.name, ["meters"] = Math.Round(Vector3.Distance(monster.Position, victim.Position), 2),
                ["inReach"] = hand != null && Kingmaker.Controllers.Combat.UnitEngagementExtension.IsReach(monster, victim, hand)
            };
        }

        private IEnumerable<object> TentacleRestraints(TentacleStage stage)
        {
            var row = new JObject();
            Record["restraints"] = row;
            UnitEntityData main = stage.Main, foe = stage.Foe;
            foe.Stats.AdditionalCMD.BaseValue += 200;
            foe.Position = stage.Centre - stage.Away * 1.3f;

            // The game's own grapple action and controller beside the tentacles.
            var monster = new JObject();
            row["monsterGrapple"] = monster;
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            monster["grip"] = MonsterGrapples(foe, main, stage.Spell);
            Func<JObject> both = () => new JObject { ["tentacles"] = OnUnit(main, stage.Held) != null, ["monster"] = main.Get<UnitPartGrappleTarget>() != null, ["canMove"] = main.Descriptor.State.CanMove };
            yield return Running("a moment", WaitSeconds(0.5), 10);
            monster["together"] = both();
            Ready(main);
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            UnitUseAbility escape = ClickBreakFree(stage, main);
            yield return Running("the escape", () => escape.IsFinished, 15);
            yield return GameFrames(5);
            monster["afterBreakingFree"] = both();
            yield return NextPulse(stage, 20);
            yield return GameFrames(5);
            monster["caughtAgain"] = both();
            foe.Position = stage.Centre - stage.Away * 12f; // out of its reach: the engine's controller ends its grapple
            yield return Running("the monster's grapple to end", () => main.Get<UnitPartGrappleTarget>() == null, 15);
            monster["afterTheMonsterLetGo"] = both();
            yield return FieldsEnd(stage);
            monster["afterBoth"] = both();
            Expect((bool)monster["together"]["tentacles"] && (bool)monster["together"]["monster"] && !(bool)monster["afterBreakingFree"]["tentacles"] && (bool)monster["afterBreakingFree"]["monster"] && !(bool)monster["afterBreakingFree"]["canMove"],
                "escaping the tentacles also ended the monster's grapple");
            Expect((bool)monster["caughtAgain"]["tentacles"] && (bool)monster["afterTheMonsterLetGo"]["tentacles"] && !(bool)monster["afterTheMonsterLetGo"]["monster"] && !(bool)monster["afterTheMonsterLetGo"]["canMove"] && (bool)monster["afterBoth"]["canMove"],
                "the end of the monster's grapple also ended the tentacles' hold, or something stayed behind");

            // A held wizard leaves by the game's own Dimension Door. The other held creature stays held.
            var teleport = new JObject();
            row["teleport"] = teleport;
            tentaclePost = null;
            // The other Dimension Door takes the nearby party along.
            BlueprintAbility door = ResourcesLibrary.GetBlueprints<BlueprintAbility>().First(value => value != null && value.name == "DimensionDoorCasterOnly");
            stage.Caster.Position = stage.Centre + stage.Away * 2f;
            yield return GameFrames(5);
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return GameFrames(10);
            Ability steps = stage.Caster.Descriptor.AddFact<Ability>(door);
            teleport["spell"] = door.name;
            teleport["bothHeld"] = OnUnit(main, stage.Held) != null && OnUnit(stage.Caster, stage.Held) != null;
            Ready(stage.Caster);
            for (int i = 0; i < 3; i++) TentacleTrace.ConcentrationSeeds.Enqueue(Seed(20));
            TentacleTrace.DamageCheckSeed = Seed(20);
            Vector3 goal = stage.Centre + stage.Away * 14f;
            var leave = new UnitUseAbility(steps.Data, new TargetWrapper(goal));
            stage.Caster.Commands.Run(leave);
            yield return Running("the teleport", () => leave.IsFinished && (leave.ExecutionProcess == null || leave.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(10);
            teleport["result"] = leave.Result.ToString();
            teleport["metersFromTheCentre"] = Math.Round(Vector3.Distance(stage.Caster.Position, stage.Centre), 1);
            teleport["wizardHeld"] = OnUnit(stage.Caster, stage.Held) != null;
            teleport["wizardSlowed"] = OnUnit(stage.Caster, stage.Terrain) != null;
            teleport["allyHeld"] = OnUnit(main, stage.Held) != null;
            teleport["release"] = TentacleTrace.Events.LastOrDefault(value => (string)value["event"] == "release" && (string)value["unit"] == stage.Caster.UniqueId)?["reason"];
            Expect((bool)teleport["bothHeld"] && leave.Result == UnitCommand.ResultType.Success && (double)teleport["metersFromTheCentre"] > 10 && !(bool)teleport["wizardHeld"] && !(bool)teleport["wizardSlowed"] && (bool)teleport["allyHeld"] && (string)teleport["release"] == "Departed",
                "the teleport did not free exactly the wizard");
            stage.Caster.Position = stage.Centre + stage.Away * 9.5f;
            tentaclePost = stage.Caster.Position;
            yield return FieldsEnd(stage);

            // Two fields on one spot. The stronger governs; what happens to the ally when its hold ends in each way?
            var overlap = new JObject();
            row["overlap"] = overlap;
            stage.Book.AddCasterLevel();
            stage.Book.AddCasterLevel();
            foreach (string end in new[] { "failedTakeover", "escape", "dispel", "expiry" })
            {
                var one = new JObject();
                overlap[end] = one;
                AreaEffectEntityData weak = null, strong;
                int window = -1;
                Func<AreaEffectEntityData, long> due = area => (long)TentacleTrace.Read(stage.State(area), "NextPulse");
                if (end == "expiry")
                {
                    // The stronger field is cast first and runs out first.
                    foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                    strong = stage.Fields.Single();
                    for (int i = 0; i < 9; i++) TentacleTrace.FieldSeeds.Enqueue(Seed(20));
                    yield return Running("thirty seconds", WaitSeconds(30), 60); // late enough that the weaker field still has rounds left afterwards
                    foreach (object wait in ConjureWeaker(stage, 20, made => weak = made)) yield return wait;
                    window = TentacleTrace.Events.Count;
                }
                else
                {
                    foreach (object wait in ConjureWeaker(stage, 20, made => weak = made)) yield return wait;
                    yield return GameFrames(5);
                    one["heldByTheWeakerFirst"] = OnUnit(main, stage.Held)?.SourceAreaEffectId == weak.UniqueId;
                    main.Stats.AdditionalCMD.BaseValue += end == "failedTakeover" ? 40 : 0;
                    if (end == "failedTakeover") { window = TentacleTrace.Events.Count; one["before"] = Standing(stage, main, weak, null); }
                    foreach (object wait in CastTentacles(stage, stage.Centre, end == "failedTakeover" ? 5 : 20)) yield return wait;
                    main.Stats.AdditionalCMD.BaseValue -= end == "failedTakeover" ? 40 : 0;
                    strong = stage.Fields.Single(area => !ReferenceEquals(area, weak));
                }
                yield return GameFrames(5);
                if (end == "failedTakeover")
                {
                    // The whole change, from before the stronger cast: one ordinary failed check, and nothing in its place.
                    one["after"] = Standing(stage, main, weak, strong);
                    one["during"] = Happened(main, weak, strong, window, null);
                    JToken seen = one["during"];
                    Expect((int)seen["checksByTheStronger"] == 1 && (int)seen["failedChecksByTheStronger"] == 1 && (int)seen["checksByTheWeaker"] == 0 && (int)seen["damageEvents"] == 0 && (string)one["before"]["holder"] == "weaker" && (string)one["after"]["holder"] == "nobody",
                        "a failed takeover did more than its one failed check");
                }
                one["levels"] = new JArray((int)TentacleTrace.Read(stage.State(weak), "CasterLevel"), (int)TentacleTrace.Read(stage.State(strong), "CasterLevel"));
                one["heldByTheStronger"] = OnUnit(main, stage.Held)?.SourceAreaEffectId == strong.UniqueId;
                one["holdsBefore"] = HeldBy(stage, main);
                int events = TentacleTrace.Events.Count;
                if (end == "escape")
                {
                    Ready(main);
                    TentacleTrace.EscapeSeeds.Clear();
                    TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                    UnitUseAbility way = ClickBreakFree(stage, main);
                    yield return Running("the escape", () => way.IsFinished, 15);
                }
                else if (end == "dispel")
                {
                    UnityEngine.Random.InitState(Seed(20));
                    Rulebook.Trigger(new RuleDispelMagic(stage.Caster, stage.Caster, strong, RuleDispelMagic.CheckType.CasterLevel, StatType.Unknown));
                }
                else if (end == "expiry")
                {
                    long last = (long)TentacleTrace.Read(stage.State(strong), "Deadline");
                    yield return Running("the last second before the stronger field's deadline", () => Game.Instance.TimeController.GameTime.Ticks > last - TimeSpan.TicksPerSecond, 60);
                    one["before"] = Standing(stage, main, weak, strong);
                    yield return Running("the stronger field's own end", () => strong.IsEnded || strong.Destroyed, 60);
                    yield return GameFrames(10);
                    one["after"] = Standing(stage, main, weak, strong);
                    one["deadlineSeconds"] = Math.Round(last / 1e7, 3);
                    one["weakerIsDueSeconds"] = Math.Round(due(weak) / 1e7, 3);
                    one["untilTheDeadline"] = Happened(main, weak, strong, window, value => (double)value["gameSeconds"] < last / 1e7 - 0.0005);
                    one["fromTheDeadlineOn"] = Happened(main, weak, strong, window, value => (double)value["gameSeconds"] >= last / 1e7 - 0.0005);
                    JToken until = one["untilTheDeadline"], from = one["fromTheDeadlineOn"];
                    Expect((int)until["checksByTheWeaker"] == 0 && (int)until["checksByTheStronger"] >= 1 && (int)until["damageEvents"] == (int)until["checksByTheStronger"] - (int)until["failedChecksByTheStronger"], "the stronger field did not govern alone to its deadline");
                    Expect((int)from["checksByTheStronger"] == 0 && (int)from["checksByTheWeaker"] == 0 && (int)from["damageEvents"] == 0 && (string)one["before"]["holder"] == "stronger" && (string)one["after"]["holder"] == "nobody" && due(weak) > last,
                        "an attack or damage fell on the stronger field's deadline");
                }
                yield return GameFrames(10);
                // At an expiry the stronger field's own last rounds come first; what counts at once is everything from its deadline on.
                double boundary = end == "expiry" ? (long)TentacleTrace.Read(stage.State(strong), "Deadline") / 1e7 - 0.0005 : double.MinValue;
                JToken[] after = TentacleTrace.Events.Skip(events).Where(value => (string)value["unit"] == main.UniqueId && (double)value["gameSeconds"] >= boundary).ToArray();
                one["holdsAfter"] = HeldBy(stage, main);
                one["strongerLives"] = !strong.IsEnded && !strong.Destroyed;
                one["weakerLives"] = !weak.IsEnded && !weak.Destroyed;
                one["terrainStatuses"] = main.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain));
                one["checksAtOnce"] = after.Count(value => (string)value["event"] == "check");
                one["damageAtOnce"] = after.Count(value => (string)value["event"] == "dealt");
                Expect((int)one["holdsAfter"] == 0 && (int)one["checksAtOnce"] == 0 && (int)one["damageAtOnce"] == 0 && (bool)one["weakerLives"], end + ": a hidden or immediate second hold appeared");
                Expect((int)one["terrainStatuses"] == ((bool)one["strongerLives"] ? 2 : 1), end + ": the ground statuses do not match the fields left");
                // The next check is an ordinary catch by whoever governs then.
                for (int i = 0; i < 3; i++) TentacleTrace.FieldSeeds.Enqueue(Seed(20));
                long awaited = due((bool)one["strongerLives"] ? strong : weak);
                events = TentacleTrace.Events.Count;
                yield return Running("the next check", () => TentacleTrace.Events.Skip(events).Any(value => (string)value["event"] == "check" && (string)value["unit"] == main.UniqueId), 15);
                yield return GameFrames(5);
                JToken next = TentacleTrace.Events.Skip(events).First(value => (string)value["event"] == "check" && (string)value["unit"] == main.UniqueId);
                bool governed = (bool)one["strongerLives"];
                one["nextCheck"] = new JObject { ["by"] = (string)next["field"] == strong.UniqueId ? "stronger" : "weaker", ["maintaining"] = next["maintaining"], ["holds"] = HeldBy(stage, main),
                    ["msAfterItsOwnDueTime"] = Math.Round((double)next["gameSeconds"] * 1000 - awaited / 10000.0), ["damageEvents"] = TentacleTrace.Events.Skip(events).Count(value => (string)value["event"] == "dealt" && (string)value["unit"] == main.UniqueId) };
                Expect((double)one["nextCheck"]["msAfterItsOwnDueTime"] >= -1 && (double)one["nextCheck"]["msAfterItsOwnDueTime"] < 250 && (int)one["nextCheck"]["damageEvents"] == 1, end + ": the next catch did not come at the governing field's own time");
                Expect((string)one["nextCheck"]["by"] == (governed ? "stronger" : "weaker") && !(bool)one["nextCheck"]["maintaining"] && (int)one["nextCheck"]["holds"] == 1, end + ": the next hold did not come from the governing field's own ordinary check");
                TentacleTrace.FieldSeeds.Clear();
                yield return FieldsEnd(stage);
            }
            Expect((bool)overlap["failedTakeover"]["heldByTheWeakerFirst"] && (int)overlap["failedTakeover"]["holdsBefore"] == 0 && (bool)overlap["escape"]["heldByTheStronger"] && (bool)overlap["dispel"]["heldByTheStronger"] && (bool)overlap["expiry"]["heldByTheStronger"],
                "the overlaps did not start as intended");
        }

        /// <summary>A second field of the same wizard at caster level 7, beside its level 9: a scroll's level on the same spell.</summary>
        /// <summary>Who holds the creature now, on how many fields' ground it stands, and when each field attacks next.</summary>
        private JObject Standing(TentacleStage stage, UnitEntityData unit, AreaEffectEntityData weak, AreaEffectEntityData strong)
        {
            Buff hold = OnUnit(unit, stage.Held);
            Func<AreaEffectEntityData, JToken> due = area => area == null || area.IsEnded || area.Destroyed ? null : (JToken)Math.Round((long)TentacleTrace.Read(stage.State(area), "NextPulse") / 1e7, 3);
            return new JObject
            {
                ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3), ["holder"] = hold == null ? "nobody" : hold.SourceAreaEffectId == weak.UniqueId ? "weaker" : strong != null && hold.SourceAreaEffectId == strong.UniqueId ? "stronger" : "another",
                ["grounds"] = unit.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain)), ["weakerIsDue"] = due(weak), ["strongerIsDue"] = due(strong)
            };
        }

        /// <summary>Every check, hold and damage event of one creature since a moment, as the rules and the engine reported them.</summary>
        private static JObject Happened(UnitEntityData unit, AreaEffectEntityData weak, AreaEffectEntityData strong, int since, Func<JToken, bool> when)
        {
            JToken[] seen = TentacleTrace.Events.Skip(since).Where(value => (string)value["unit"] == unit.UniqueId && (when == null || when(value))).ToArray();
            Func<JToken, string> by = value => (string)value["field"] == weak.UniqueId ? "weaker" : (string)value["field"] == strong.UniqueId ? "stronger" : null;
            Func<string, string, int> count = (kind, field) => seen.Count(value => (string)value["event"] == kind && (field == null || by(value) == field));
            return new JObject
            {
                ["checksByTheStronger"] = count("check", "stronger"), ["failedChecksByTheStronger"] = seen.Count(value => (string)value["event"] == "check" && by(value) == "stronger" && !(bool)value["success"]), ["checksByTheWeaker"] = count("check", "weaker"),
                ["damageEvents"] = count("dealt", null),
                ["events"] = new JArray(seen.Select(value => (object)new JObject { ["gameSeconds"] = value["gameSeconds"], ["event"] = value["event"], ["by"] = by(value), ["dieUsed"] = value["dieUsed"], ["success"] = value["success"], ["damage"] = value["damage"], ["reason"] = value["reason"] }).ToArray())
            };
        }

        private IEnumerable<object> ConjureWeaker(TentacleStage stage, int natural, Action<AreaEffectEntityData> made)
        {
            AreaEffectEntityData[] before = stage.Fields;
            var scroll = (Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable)Member(Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null), "Scroll");
            ItemEntity item = NewScroll(scroll);
            TentacleTrace.FieldSeeds.Enqueue(Seed(natural));
            var slot = stage.Caster.Body.QuickSlots.First();
            if (slot.HasItem) slot.RemoveItem();
            slot.InsertItem(item);
            Rulebook.Trigger(new RuleCastSpell(((ItemEntityUsable)item).Ability.Data, new TargetWrapper(stage.Centre)));
            // The game carries the cast out in a later frame and asks the scroll for its level then.
            AreaEffectEntityData field = null;
            yield return Running("the scroll's field", () => (field = stage.Fields.FirstOrDefault(area => !before.Contains(area) && (int)TentacleTrace.Read(stage.State(area), "Round") >= 0)) != null, 10);
            slot.RemoveItem();
            Game.Instance.Player.Inventory.Remove(item);
            if (made != null) made(field);
        }

        // ---- Progress review: one attempt per six seconds outside combat, whoever holds ------------------------------------------

        private IEnumerable<object> TentacleRetry(TentacleStage stage)
        {
            var row = new JObject();
            Record["retry"] = row;
            UnitEntityData main = stage.Main, other = SpawnFriendly("TentacleOther", stage.Centre + Vector3.Cross(Vector3.up, stage.Away) * 1.5f);
            other.IsBrainActive = false;
            other.Stats.HitPoints.BaseValue = 300;
            stage.Foe.Destroy();
            yield return Running("a peaceful room", () => other.IsInState && !stage.Foe.IsInState, 15);
            foreach (UnitEntityData unit in new[] { stage.Caster, main, other }) unit.CombatState.LeaveCombat();
            Game.Instance.Player.UpdateIsInCombat();
            Func<UnitEntityData, MechanicActionBarSlotAbility> button = unit => new MechanicActionBarSlotAbility { Unit = unit, Ability = new AbilityData(unit.Descriptor.Abilities.GetAbility(stage.BreakFree)) };
            Func<UnitEntityData, double> last = unit => (double)TentacleTrace.Events.Last(value => (string)value["event"] == "break-free" && (string)value["unit"] == unit.UniqueId)["gameSeconds"];
            TentacleTrace.EscapeSeeds.Clear();
            for (int i = 0; i < 12; i++) TentacleTrace.EscapeSeeds.Enqueue(Seed(2));

            // A holds both. The first fails at time zero. The stronger B takes over a second later.
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            AreaEffectEntityData weaker = stage.Fields.Single();
            UnitUseAbility order = ClickBreakFree(stage, main);
            yield return Running("the first attempt", () => order != null && order.IsFinished, 15);
            yield return GameFrames(5);
            double zero = last(main);
            yield return Running("a second", () => Now() >= zero + 1, 10);
            stage.Book.AddCasterLevel();
            stage.Book.AddCasterLevel();
            stage.Book.Rest();
            TentacleTrace.FieldSeeds.Enqueue(Seed(20));
            Rulebook.Trigger(new RuleCastSpell(stage.Book.GetMemorizedSpells(4).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell)).Spell, new TargetWrapper(stage.Centre)));
            yield return FieldStarts(stage, 2);
            yield return GameFrames(5);
            AreaEffectEntityData stronger = stage.Fields.Single(area => !ReferenceEquals(area, weaker));
            Func<UnitEntityData, bool> inB = unit => OnUnit(unit, stage.Held)?.SourceAreaEffectId == stronger.UniqueId;
            button(main).OnClick();
            yield return GameFrames(10);
            var taken = new JObject { ["inCombat"] = main.IsInCombat, ["heldByTheStronger"] = inB(main) && inB(other), ["secondsSinceTheAttempt"] = Math.Round(Now() - zero, 3), ["buttonActive"] = button(main).IsPossibleActive, ["attempts"] = TraceCount("break-free", main), ["otherMayTry"] = button(other).IsPossibleActive };
            row["afterTheTakeover"] = taken;
            button(other).OnClick();
            yield return Running("the other's attempt", () => TraceCount("break-free", other) == 1, 10);
            double others = last(other);
            Expect(!(bool)taken["inCombat"] && (bool)taken["heldByTheStronger"] && (double)taken["secondsSinceTheAttempt"] < 5 && !(bool)taken["buttonActive"] && (int)taken["attempts"] == 1 && (bool)taken["otherMayTry"],
                "a takeover gave a further free attempt, or took one from another creature");

            // The first by its switch, the other by clicking in every frame: the next attempt of each is six seconds after its last one.
            new MechanicActionBarSlotActivableAbility { Unit = main, ActivatableAbility = main.Descriptor.ActivatableAbilities.Enumerable.First(value => ReferenceEquals(value.Blueprint, stage.Keep)) }.OnClick();
            int clicks = 0;
            yield return Running("the next attempts", () =>
            {
                if (TraceCount("break-free", other) < 2 && other.Commands.Empty) { button(other).OnClick(); clicks++; }
                return TraceCount("break-free", main) >= 2 && TraceCount("break-free", other) >= 2;
            }, 20);
            double second = last(main);
            row["nextAttempts"] = new JObject { ["bySwitchAfterSeconds"] = Math.Round(second - zero, 3), ["byClicksAfterSeconds"] = Math.Round(last(other) - others, 3), ["clicks"] = clicks, ["stillHeld"] = inB(main) && inB(other), ["inCombat"] = main.IsInCombat || other.IsInCombat };
            Expect((bool)row["nextAttempts"]["stillHeld"] && !(bool)row["nextAttempts"]["inCombat"] && second - zero >= 5.999 && second - zero < 6.25 && last(other) - others >= 5.999 && last(other) - others < 6.25 && clicks > 10, "the next free attempt did not come after six seconds");

            // Both fields go and a new one is cast: still the same six seconds, and nothing stays on the creature afterwards.
            yield return Running("a second", () => Now() >= second + 1, 10);
            yield return FieldsEnd(stage);
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return FieldStarts(stage, 1);
            yield return GameFrames(5);
            button(main).OnClick();
            yield return GameFrames(10);
            var fresh = new JObject { ["held"] = OnUnit(main, stage.Held) != null, ["secondsSinceTheAttempt"] = Math.Round(Now() - second, 3), ["buttonActive"] = button(main).IsPossibleActive, ["attempts"] = TraceCount("break-free", main) };
            row["afterANewCast"] = fresh;
            Expect((bool)fresh["held"] && (double)fresh["secondsSinceTheAttempt"] < 5 && !(bool)fresh["buttonActive"] && (int)fresh["attempts"] == 2, "a new cast gave a further free attempt");
            yield return Running("the rest of the six seconds", () => Now() >= second + 6.1, 20);
            fresh["activeAgain"] = button(main).IsPossibleActive;
            fresh["leftOnTheCreature"] = main.FreeformData.HasValue("KMG.BlackTentacles.tried.low") || main.FreeformData.HasValue("KMG.BlackTentacles.tried.high");
            Expect((bool)fresh["activeAgain"] && !(bool)fresh["leftOnTheCreature"], "the attempt did not return, or its record stayed on the creature");
            yield return FieldsEnd(stage);
        }

        // ---- R6-F14: each effect by itself ---------------------------------------------------------------------------------------

        private IEnumerable<object> TentacleEffects(TentacleStage stage)
        {
            var row = new JObject();
            Record["effects"] = row;
            UnitEntityData main = stage.Main, foe = stage.Foe;
            TentacleWitness witness = OwnWitness();

            // The same maneuvers by the same creature, free and held. The game's own rule, with its own total.
            var maneuvers = new JObject();
            row["maneuvers"] = maneuvers;
            foe.Position = stage.Centre - stage.Away * 12f;
            CombatManeuver[] kinds = { CombatManeuver.Trip, CombatManeuver.BullRush, CombatManeuver.Disarm, CombatManeuver.Grapple };
            Func<JObject> measure = () => new JObject(kinds.Select(kind =>
            {
                UnityEngine.Random.InitState(Seed(10));
                return new JProperty(kind.ToString(), Rulebook.Trigger(new RuleCalculateCMB(main, foe, kind)).Result);
            }).ToArray());
            maneuvers["free"] = measure();
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            maneuvers["held"] = measure();
            UnityEngine.Random.InitState(Seed(10));
            var trip = Rulebook.Trigger(new RuleCombatManeuver(main, foe, CombatManeuver.Trip));
            maneuvers["heldTripAttempt"] = new JObject { ["bonus"] = trip.InitiatorCMB, ["roll"] = (int)trip.InitiatorRoll };
            foreach (CombatManeuver kind in kinds)
                Expect((int)maneuvers["held"][kind.ToString()] - (int)maneuvers["free"][kind.ToString()] == (kind == CombatManeuver.Grapple ? 0 : -2), kind + ": the held creature's bonus did not change as the rules say");
            Expect((int)maneuvers["heldTripAttempt"]["bonus"] == (int)maneuvers["held"]["Trip"], "a real trip by a held creature used another bonus");
            foreach (Buff prone in foe.Buffs.Enumerable.Where(value => value.Blueprint.name.IndexOf("Prone", StringComparison.Ordinal) >= 0).ToArray()) prone.Remove();
            foe.Descriptor.State.Prone.Active = false;
            yield return FieldsEnd(stage);

            // One protection at a time, against a natural 20.
            var protections = new JObject();
            row["protections"] = protections;
            main.Position = stage.Centre + stage.Away * 12f;
            BlueprintFeature[] features = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(value => value != null && value.ComponentsArray != null).ToArray();
            Func<Func<BlueprintComponent, bool>, BlueprintFeature> only = test => features.Where(value => value.ComponentsArray.Length > 0 && value.ComponentsArray.All(test)).OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            var given = new Dictionary<string, BlueprintFeature>
            {
                { "energyImmunity", only(value => value is AddEnergyDamageImmunity) ?? only(value => value is AddEnergyImmunity) },
                { "mindAffectingImmunity", only(value => (Guards(value) & SpellDescriptor.MindAffecting) != 0) },
                { "tripImmunity", features.Where(value => value.ComponentsArray.Length == 1 && value.ComponentsArray[0] is ManeuverImmunity && ((ManeuverImmunity)value.ComponentsArray[0]).Type == CombatManeuver.Trip).OrderBy(value => value.name, StringComparer.Ordinal).FirstOrDefault() },
                { "spellResistance", features.Where(value => value.ComponentsArray.Length == 1 && value.ComponentsArray[0] is AddSpellResistance).OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault() },
                { "none", null }, { "maneuverImmunity", null }
            };
            foreach (KeyValuePair<string, BlueprintFeature> one in given)
            {
                foe.Position = stage.Centre;
                if (one.Value == null && one.Key != "none" && one.Key != "maneuverImmunity") { Expect(false, "the game's data has no " + one.Key + " by itself"); continue; }
                if (one.Value != null) foe.Descriptor.AddFact(one.Value, null);
                if (one.Key == "maneuverImmunity") foe.Descriptor.State.AddCondition(UnitCondition.ImmuneToCombatManeuvers);
                yield return GameFrames(5);
                witness.Clear();
                int damage = foe.Damage;
                Conjure(stage, stage.Caster, stage.Centre, 20);
                yield return GameFrames(5);
                protections[one.Key] = new JObject { ["feature"] = one.Value == null ? null : one.Value.name, ["components"] = one.Value == null ? null : string.Join(", ", one.Value.ComponentsArray.Select(value => value.GetType().Name + (Guards(value) == 0 ? "" : " (" + Guards(value) + ")")).ToArray()), ["held"] = OnUnit(foe, stage.Held) != null, ["damage"] = foe.Damage - damage,
                    ["savingThrows"] = witness.Saves.Count(id => id == foe.UniqueId), ["resistanceChecks"] = witness.Resistance.Count(id => id == foe.UniqueId) };
                bool stays = one.Key != "maneuverImmunity";
                Expect((bool)protections[one.Key]["held"] == stays && ((int)protections[one.Key]["damage"] >= 5) == stays, one.Key + ": the natural 20 did not end as the rules say");
                Expect((int)protections[one.Key]["savingThrows"] == 0 && (int)protections[one.Key]["resistanceChecks"] == 0, one.Key + ": a saving throw or spell resistance was rolled against the tentacles");
                yield return FieldsEnd(stage);
                if (one.Key == "spellResistance")
                {
                    // The same creature against an ordinary spell with both: the witness does see them.
                    witness.Clear();
                    Ability fireball = stage.Caster.Descriptor.AddFact<Ability>(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(FireballId));
                    Rulebook.Trigger(new RuleCastSpell(fireball.Data, new TargetWrapper(foe)));
                    yield return Running("the fireball", () => witness.Resistance.Count > 0, 10);
                    yield return Running("a moment", WaitSeconds(0.5), 10);
                    protections["fireballAtTheSameCreature"] = new JObject { ["resistanceChecks"] = witness.Resistance.Count(id => id == foe.UniqueId) };
                    Expect((int)protections["fireballAtTheSameCreature"]["resistanceChecks"] > 0, "the control spell met no spell resistance");
                }
                if (one.Value != null) foe.Descriptor.RemoveFact(one.Value);
                if (one.Key == "maneuverImmunity") foe.Descriptor.State.RemoveCondition(UnitCondition.ImmuneToCombatManeuvers);
            }
            witness.Clear();
            Ability plain = stage.Caster.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(FireballId));
            Rulebook.Trigger(new RuleCastSpell(plain.Data, new TargetWrapper(foe)));
            yield return Running("the fireball", () => witness.Saves.Count > 0, 10);
            protections["fireballWithoutResistance"] = new JObject { ["savingThrows"] = witness.Saves.Count(id => id == foe.UniqueId) };
            Expect((int)protections["fireballWithoutResistance"]["savingThrows"] > 0, "the control spell asked for no saving throw");

            // An armed, free enemy beside the ally: two rounds of tentacles draw no blow, the ally's own throw does.
            var blows = new JObject();
            row["opportunity"] = blows;
            float edge = 6.096f + main.View.Corpulence;
            main.Position = stage.Centre - stage.Away * (edge - 0.4f);
            foe.Position = stage.Centre - stage.Away * (edge + foe.View.Corpulence + 0.4f);
            main.Damage = 0;
            Wield(foe, new ItemEntityWeapon(PlainWeapon("StandardLongsword", false)), null);
            JoinTentacleFight(stage, false);
            yield return Running("the enemy at hand", WaitSeconds(1), 10);
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            witness.Clear();
            for (int i = 0; i < 2; i++) { yield return NextPulse(stage, 20); yield return GameFrames(5); }
            blows["allyHeld"] = OnUnit(main, stage.Held) != null;
            blows["enemyHeld"] = OnUnit(foe, stage.Held) != null;
            blows["metersApart"] = Math.Round(Vector3.Distance(main.Position, foe.Position), 2);
            blows["duringTwoRoundsOfTentacles"] = witness.Opportunity;
            // Held, it can still throw with one hand, and throwing at someone beside you draws a blow.
            BlueprintItemWeapon thrown = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value != null && value.Type != null && value.IsRanged && !value.IsTwoHanded && !value.IsMagic &&
                value.name.StartsWith("Standard", StringComparison.Ordinal)).OrderBy(value => value.name, StringComparer.Ordinal).First();
            blows["thrown"] = thrown.name;
            Wield(main, new ItemEntityWeapon(thrown), null);
            yield return Running("the weapon at hand", WaitSeconds(1.5), 10);
            Ready(main);
            foe.CombatState.AttackOfOpportunityCount = 1;
            blows["allyEngaged"] = main.CombatState.IsEngaged;
            int struck = witness.Attacks.Count(value => ReferenceEquals(value.Initiator, main));
            var shot = new UnitAttack(foe);
            main.Commands.Run(shot);
            yield return Running("the ally's throw", () => shot.IsFinished, 20);
            yield return Running("the blow", () => witness.Opportunity > 0, 5);
            blows["throws"] = witness.Attacks.Count(value => ReferenceEquals(value.Initiator, main)) - struck;
            blows["atTheAlliesOwnThrow"] = witness.Opportunity;
            Expect((bool)blows["allyHeld"] && !(bool)blows["enemyHeld"] && (int)blows["duringTwoRoundsOfTentacles"] == 0 && (int)blows["atTheAlliesOwnThrow"] > 0, "the tentacles drew a blow, or the control drew none");
            yield return FieldsEnd(stage);
        }
    }
}
