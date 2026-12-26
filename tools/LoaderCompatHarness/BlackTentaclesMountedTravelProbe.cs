using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    // The pair stays in place while tentacles hold either of the two. Every order below is judged on its own, against a free
    // control on the same ground. The game and Mounted Combat own all costs, movement and releases.
    internal sealed partial class DeedLifecycleProbe
    {
        // Predeclared from the free controls of 26 December 2026: arrivals ended 0.04 m from the goal, and a still pair moved 0 m.
        private const float ArrivalMetres = 0.5f, StillMetres = 0.05f, SeatMetres = 0.2f;

        /// <summary>
        /// The native pointer path of a left click: Mode, object and world position are supplied at the pointer's own input boundary,
        /// the pointer selects its handler, the turn predicts and may refuse the click, and only then the handler runs.
        /// </summary>
        private static bool PlayerClick(RiddenPair pair, Vector3 point, UnitEntityData target, JObject row)
        {
            var pointer = Game.Instance.DefaultPointerController;
            FieldInfo[] fields = new[] { "<Mode>k__BackingField", "<PointerOn>k__BackingField", "<WorldPosition>k__BackingField",
                "m_WorldPositionForSimulation", "m_MouseDownHandler", "m_SimulateClickHandler" }
                .Select(name => typeof(PointerController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();
            var predict = typeof(TurnController).GetMethod("UpdateActionPredictions", BindingFlags.Instance | BindingFlags.NonPublic);
            if (fields.Any(field => field == null) || predict == null) throw new MissingFieldException("native pointer contract");
            var patches = pair.Bridge.DeclaringType;
            MethodInfo begin = patches.GetMethod("BeginScopedInputDispatch", Any), end = patches.GetMethod("EndScopedInputDispatch", Any);
            if (begin == null || end == null) throw new MissingMethodException("Mounted Combat input dispatch");
            object[] before = fields.Select(field => field.GetValue(pointer)).ToArray();
            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            try
            {
                fields[0].SetValue(pointer, Enum.ToObject(fields[0].FieldType, 0));
                fields[1].SetValue(pointer, target?.View.gameObject);
                fields[2].SetValue(pointer, point);
                fields[3].SetValue(pointer, point);
                pointer.UpdateSelectedClickHandler();
                var handler = fields[5].GetValue(pointer) as IClickEventHandler;
                row["handler"] = handler?.GetType().Name;
                if (target == null ? !(handler is ClickGroundHandler) : !(handler is ClickUnitHandler)) throw new InvalidOperationException("the pointer chose " + row["handler"]);
                if (turn != null)
                    for (int pass = 0; pass < 2; pass++)
                    {
                        turn.OnHoverObjectChanged(target?.View.gameObject, null);
                        if (target != null) turn.OnHoverObjectChanged(null, target.View.gameObject); else turn.UpdatePredictionsOnCursorMoved();
                        predict.Invoke(turn, null);
                    }
                begin.Invoke(null, new object[] { target, turn });
                try
                {
                    bool ignored = turn != null && turn.IgnoreClick();
                    row["ignored"] = ignored;
                    row["clicked"] = !ignored && handler.OnClick(target?.View.gameObject, point, 0, false, false);
                }
                finally { end.Invoke(null, null); }
            }
            finally { for (int i = 0; i < fields.Length; i++) fields[i].SetValue(pointer, before[i]); }
            return (bool)row["clicked"];
        }

        private static Vector3 Ground(RiddenPair pair, float metres, JObject row)
        {
            var origin = pair.Horse.Position;
            var target = ObstacleAnalyzer.GetNearestNode(origin + pair.Stage.Away * metres).clampedPosition;
            row["requested"] = Vector3.Distance(origin, target);
            if (Math.Abs(Vector3.Distance(origin, target) - Math.Abs(metres)) > 0.15f || Math.Abs(target.y - origin.y) > 0.4f)
                throw new InvalidOperationException("no clear ground at " + metres + " m");
            return target;
        }

        private static void Select(UnitEntityData unit, JObject row)
        {
            var manager = Game.Instance.UI.SelectionManager;
            manager.SelectUnit(unit.View, true, true, false);
            row["selected"] = manager.SelectedUnits.Count == 1 && manager.SelectedUnits[0] == unit;
        }

        private static JObject Purse(RiddenPair pair)
        {
            var row = new JObject();
            foreach (var unit in new[] { pair.Horse, pair.Rider })
            {
                var clock = unit.CombatState.Cooldown;
                row[unit == pair.Horse ? "mount" : "rider"] = new JArray(clock.StandardAction, clock.MoveAction, clock.SwiftAction);
            }
            var state = TravelState(pair);
            foreach (string key in new[] { "MoveUsed", "TimeMoved", "TimeStepped", "TimeForced", "StandardUsed" }) row[key] = state[key];
            return row;
        }

        private static string Grip(RiddenPair pair, UnitEntityData unit)
        {
            var hold = OnUnit(unit, pair.Stage.Held);
            var field = hold == null ? null : pair.Stage.Fields.FirstOrDefault(area => area.UniqueId == hold.SourceAreaEffectId);
            return field == null ? "none" : field.UniqueId + "#" + Generation(pair.Stage, field, unit);
        }

        /// <summary>One order to a pair that is held: nobody may travel, pay, lose a grip or try to escape because of it.</summary>
        private IEnumerable<object> StaysPut(RiddenPair pair, string label, Action<JObject> order, bool free = true)
        {
            var row = new JObject();
            pair.Facts[label] = row;
            Vector3 from = pair.Horse.Position, seat = pair.Rider.Position;
            string rider = Grip(pair, pair.Rider), mount = Grip(pair, pair.Horse);
            int escapes = pair.Checks(pair.Horse).Length + pair.Checks(pair.Rider).Length;
            row["grips"] = new JArray(rider, mount);
            Expect(rider != "none" || mount != "none", label + ": nobody was held");
            JObject purse = Purse(pair);
            row["before"] = purse;
            order(row);
            row["issued"] = TravelState(pair);
            float farthest = 0f, seatFarthest = 0f;
            for (int frame = 0; frame < 40; frame++)
            {
                yield return null;
                farthest = Math.Max(farthest, Vector3.Distance(pair.Horse.Position, from));
                seatFarthest = Math.Max(seatFarthest, Vector3.Distance(pair.Rider.Position, seat));
            }
            JObject after = Purse(pair);
            row["after"] = after;
            row["settled"] = TravelState(pair);
            row["horseFarthest"] = farthest;
            row["riderFarthest"] = seatFarthest;
            Expect(farthest < StillMetres && seatFarthest < SeatMetres, label + ": the pair travelled " + farthest + " m while held");
            if (free) Expect(JToken.DeepEquals(purse, after), label + ": the refused order was charged");
            Expect(Grip(pair, pair.Rider) == rider && Grip(pair, pair.Horse) == mount, label + ": a grip changed");
            Expect(pair.Checks(pair.Horse).Length + pair.Checks(pair.Rider).Length == escapes, label + ": somebody tried to escape");
            Expect(pair.Attached, label + ": the pair came apart");
        }

        /// <summary>One order to a free pair: the horse's own original command must end in native success at the goal, inside the same shared turn.</summary>
        private IEnumerable<object> Arrives(RiddenPair pair, string label, float metres, bool click, bool pays = true)
        {
            var row = new JObject();
            pair.Facts[label] = row;
            var horse = pair.Horse;
            var turn = pair.Stage.Combat.CurrentTurn;
            bool turns = CombatController.IsInTurnBasedCombat();
            long sequence = (long)Member(pair.Participant, "ActivationSequence");
            Select(pair.Rider, row);
            var goal = Ground(pair, metres, row);
            JObject before = Purse(pair);
            row["before"] = before;
            row["input"] = TravelState(pair);
            if (turns) Expect(!(bool)row["input"]["step"] && !(bool)row["input"]["partnerStep"], label + ": the free step was on");
            if (click) PlayerClick(pair, goal, null, row); else ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
            var walk = horse.Commands.Move as UnitMoveTo;
            row["issued"] = TravelState(pair);
            Expect(walk != null && walk.CreatedByPlayer && ReferenceEquals(walk.Executor, horse), label + ": the free pair got no order");
            if (walk == null) yield break;
            Vector3 from = horse.Position;
            float travelled = 0f, last = 0f;
            var path = new JArray();
            row["path"] = path;
            bool same = true, attached = true;
            yield return Running(label + " to end", () =>
            {
                float now = Vector3.Distance(horse.Position, from);
                if (now - last > 0.25f && path.Count < 60)
                {
                    path.Add(new JArray(Time.frameCount, Math.Round(now, 3), Math.Round(horse.CombatState.Cooldown.MoveAction, 3), Math.Round(pair.Rider.CombatState.Cooldown.MoveAction, 3)));
                    last = now;
                }
                travelled = Math.Max(travelled, now);
                attached &= pair.Attached;
                if (turns) same &= ReferenceEquals(pair.Stage.Combat.CurrentTurn, turn) && (long)Member(pair.Participant, "ActivationSequence") == sequence;
                return walk.IsFinished;
            }, 20);
            JObject after = Purse(pair);
            row["after"] = after;
            row["settled"] = TravelState(pair);
            row["result"] = walk.Result.ToString();
            row["travelled"] = travelled;
            row["left"] = Vector3.Distance(horse.Position, goal);
            row["sameTurn"] = same;
            Expect(walk.IsFinished && walk.Result == UnitCommand.ResultType.Success && (float)row["left"] < ArrivalMetres,
                label + ": the original order ended " + row["result"] + ", " + row["left"] + " m short");
            Expect(same && attached, label + ": the walk outlived its shared turn or its pair");
            if (!turns || !pays) yield break;
            Expect((float)after["mount"][1] > (float)before["mount"][1] && (float)after["mount"][0] >= (float)before["mount"][0], label + ": the horse did not pay a move, or got its standard back");
            Expect(JToken.DeepEquals(before["rider"], after["rider"]), label + ": the rider paid for the horse's move");
            Expect((float)after["TimeStepped"] == 0f && (float)after["TimeMoved"] > 0f, label + ": the walk was a free step");
        }

        private IEnumerable<object> NextActivation(RiddenPair pair)
        {
            var combat = pair.Stage.Combat;
            if (combat.CurrentTurn?.Unit == pair.Rider) EndTurn(combat);
            yield return Until("leaving the shared turn", () => combat.CurrentTurn?.Unit != pair.Rider, 15);
            foreach (var wait in PairedTurn(pair, pair.Rider)) yield return wait;
        }

        private IEnumerable<object> Catch(RiddenPair pair, int die)
        {
            foreach (var old in pair.Stage.Fields) old.ForceEnd();
            yield return FieldsEnd(pair.Stage);
            pair.Stage.Centre = pair.Horse.Position;
            PlaceHazard(pair.Stage, die);
            yield return FieldStarts(pair.Stage, 1);
            yield return GameFrames(5);
            bool held = die > 1;
            Expect(OnUnit(pair.Rider, pair.Stage.Held) != null == held && OnUnit(pair.Horse, pair.Stage.Held) == null, "the field did not " + (held ? "catch only the rider" : "miss both"));
        }

        /// <summary>N1, N2, S1: turns, only the rider held. Starts on a fresh shared turn before any spell.</summary>
        private IEnumerable<object> MountedHeldWalks(RiddenPair pair)
        {
            var stage = pair.Stage;
            foreach (var wait in Arrives(pair, "freeBeforeSpell", 2f, true)) yield return wait;
            foreach (var wait in NextActivation(pair)) yield return wait;
            // The same 2 m back, on the difficult terrain of a field that caught nobody.
            foreach (var wait in Catch(pair, 1)) yield return wait;
            foreach (var wait in Arrives(pair, "freeInField", -2f, true)) yield return wait;
            foreach (var wait in NextActivation(pair)) yield return wait;

            foreach (var wait in Catch(pair, 10)) yield return wait;
            pair.Mark("only the rider held");
            Expect(pair.Rider.HasStandardAction() && pair.Horse.HasStandardAction() && pair.Horse.HasMoveAction() && !stage.Combat.CurrentTurn.Unit.IsSurprising(), "the pair had spent something");
            foreach (var wait in StaysPut(pair, "heldHelper", row => { Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;
            foreach (var wait in StaysPut(pair, "heldClick", row => { Select(pair.Rider, row); PlayerClick(pair, Ground(pair, 2f, row), null, row); })) yield return wait;
            foreach (var wait in StaysPut(pair, "heldEdge", row =>
            {
                Select(pair.Rider, row);
                Vector3 outside = Ground(pair, 7.2f, row);
                row["outsideTheField"] = !stage.Fields.Single().View.Shape.Contains(outside, pair.Rider.View.Corpulence);
                Expect((bool)row["outsideTheField"], "the edge route ends inside the field");
                ClickGroundHandler.MoveSelectedUnitsToPoint(outside, false);
            })) yield return wait;
            foreach (var wait in StaysPut(pair, "heldMountSelected", row => { Select(pair.Horse, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;
            var limit = typeof(TurnController).GetMethod("SetMovementLimit", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var wait in StaysPut(pair, "heldStep", row =>
            {
                Select(pair.Rider, row);
                limit.Invoke(stage.Combat.CurrentTurn, new object[] { TurnController.MovementLimit.FiveFootStep });
                row["stepOn"] = stage.Combat.CurrentTurn.EnabledFiveFootStep;
                Expect((bool)row["stepOn"], "the free step could not be chosen");
                ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 1.2f, row), false);
            })) yield return wait;
            limit.Invoke(stage.Combat.CurrentTurn, new object[] { TurnController.MovementLimit.TwoActions });

            // The free horse still fights where it stands. Mounted Combat takes every ground click as a newer order than an attack,
            // whether or not the pair can obey it. That is recorded, and the attack is then ordered again.
            var strike = new JObject();
            pair.Facts["heldStrike"] = strike;
            Vector3 spot = pair.Horse.Position;
            string grip = Grip(pair, pair.Rider);
            int horseStrikes = pair.Strikes(pair.Horse), riderStrikes = pair.Strikes(pair.Rider);
            pair.Attack();
            var ordered = pair.Horse.Commands.Raw.Concat(pair.Rider.Commands.Raw).Where(command => command is UnitAttack && !command.IsFinished).ToArray();
            strike["ordered"] = ordered.Length;
            Select(pair.Rider, strike);
            ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, strike), false);
            strike["survivedTheClick"] = ordered.Length > 0 && ordered.All(command => !command.IsFinished);
            yield return GameFrames(10);
            strike["afterTheClick"] = TravelState(pair);
            if (!(bool)strike["survivedTheClick"]) pair.Attack();
            yield return Running("the held pair's attacks in place", () => pair.Strikes(pair.Horse) > horseStrikes, 15);
            yield return GameFrames(20);
            strike["horse"] = pair.Strikes(pair.Horse) - horseStrikes;
            strike["rider"] = pair.Strikes(pair.Rider) - riderStrikes;
            strike["travelled"] = Vector3.Distance(pair.Horse.Position, spot);
            pair.Mark("held pair attacked");
            Expect(ordered.Length > 0, "the held pair got no attack order");
            Expect((int)strike["horse"] > 0 && (float)strike["travelled"] < StillMetres && Grip(pair, pair.Rider) == grip, "the free horse did not strike in place");

            // A new turn: the rider pays for its own release, and the same horse then crosses the very edge refused above.
            foreach (var wait in NextActivation(pair)) yield return wait;
            Expect(OnUnit(pair.Rider, stage.Held) != null && pair.Checks(pair.Horse).Length == 0, "the rider's hold did not last to the next turn");
            foreach (var wait in StaysPut(pair, "heldNextTurn", row => { Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            var own = ClickBreakFree(stage, pair.Rider);
            // A click that cannot be obeyed must not call off the rider's own escape either.
            if (own != null) { var row = new JObject(); pair.Facts["clickOverEscape"] = row; Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); row["escapeAlive"] = !own.IsFinished || own.Result == UnitCommand.ResultType.Success; }
            yield return Running("the rider's own escape", () => own != null && own.IsFinished, 15);
            pair.Mark("rider released");
            Expect(own != null && own.Result == UnitCommand.ResultType.Success && pair.Paid(pair.Rider) == 1 && pair.Paid(pair.Horse) == 0 && OnUnit(pair.Rider, stage.Held) == null &&
                !pair.Rider.HasStandardAction() && pair.Horse.HasStandardAction(), "the rider's escape failed, or the horse paid for it");
            foreach (var wait in Arrives(pair, "releasedEdge", 7.2f, false)) yield return wait;
            Expect(stage.Fields.Length == 1 && !stage.Fields.Single().View.Shape.Contains(pair.Rider.Position, pair.Rider.View.Corpulence), "the released pair did not leave the field");
        }

        private UnitEntityData FarTarget(RiddenPair pair, JObject row)
        {
            Vector3 from = pair.Horse.Position;
            var others = Game.Instance.State.Units.Where(unit => unit?.View != null && unit.IsInGame && unit != pair.Horse && unit != pair.Rider).ToArray();
            var lanes = new List<KeyValuePair<Vector3, UnitEntityData[]>>();
            int open = 0;
            for (int ray = 0; ray < 32; ray++)
            {
                Vector3 way = Quaternion.Euler(0, ray * 11.25f, 0) * Vector3.forward, point = ObstacleAnalyzer.GetNearestNode(from + way * 6.5f).clampedPosition;
                if (Math.Abs(Vector3.Distance(point, from) - 6.5f) > 0.1f || Vector3.Distance(ObstacleAnalyzer.TraceAlongNavmesh(from, point), point) > 0.02f) continue;
                open++;
                // From two metres on: whoever stands right beside the pair is no obstacle to a lane that leads away.
                var inTheWay = others.Where(unit => Enumerable.Range(4, 10).Any(step => Vector3.Distance(unit.Position, Vector3.Lerp(from, point, step / 13f)) < 1.7f)).ToArray();
                if (!inTheWay.Any(unit => unit == pair.Stage.Main || unit == pair.Stage.Foe || unit.IsPlayerFaction || spawned.Contains(unit)))
                    lanes.Add(new KeyValuePair<Vector3, UnitEntityData[]>(point, inTheWay));
            }
            row["openRays"] = open;
            row["lanes"] = lanes.Count;
            if (lanes.Count == 0) throw new InvalidOperationException("no straight clear lane for a charge");
            var lane = lanes.OrderBy(entry => entry.Value.Length).First();
            row["bystandersMoved"] = lane.Value.Length;
            // The crowd of the disposable room stands behind the pair for this comparison.
            Vector3 behind = ObstacleAnalyzer.GetNearestNode(from - (lane.Key - from).normalized * 9f).clampedPosition;
            foreach (var unit in lane.Value) unit.Translocate(behind, unit.Orientation);
            var enemy = SpawnHostile(pair.Rider, lane.Key);
            enemy.IsBrainActive = false;
            enemy.Stats.HitPoints.BaseValue = 300;
            enemy.Stats.AdditionalCMD.BaseValue += 50;
            return enemy;
        }

        private bool OrderCharge(RiddenPair pair, UnitEntityData enemy, JObject row)
        {
            var charge = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>("d79eaec224a7a832e738eb81baef9d49");
            var fact = charge == null ? null : pair.Rider.Descriptor.Abilities.GetAbility(charge);
            row["granted"] = fact != null;
            if (fact == null) return false;
            Select(pair.Rider, row);
            row["available"] = fact.Data.IsAvailableForCast;
            row["canTarget"] = fact.Data.CanTarget(new TargetWrapper(enemy));
            var input = Game.Instance.SelectedAbilityHandler;
            input.SetAbility(fact.Data);
            try { row["click"] = input.Ability == fact.Data && input.OnClick(enemy.View.gameObject, enemy.Position, 0); }
            finally { input.DropAbility(); }
            return (bool)row["click"];
        }

        /// <summary>S1, S2: an attack out of reach and a charge, with the terrain out of the question for both riders of each comparison.</summary>
        private IEnumerable<object> MountedHeldApproach(RiddenPair pair)
        {
            var stage = pair.Stage;
            foreach (var unit in new[] { pair.Rider, pair.Horse })
            {
                var state = unit.Descriptor.State;
                state.AddConditionImmunity(UnitCondition.DifficultTerrain);
                tentacles.Own("firm ground", () => state.RemoveConditionImmunity(UnitCondition.DifficultTerrain));
            }
            foreach (string kind in new[] { "charge", "approach" })
            {
                bool charge = kind == "charge";
                foreach (bool held in new[] { true, false })
                {
                    string label = (held ? "held" : "free") + (charge ? "Charge" : "Approach");
                    foreach (var wait in NextActivation(pair)) yield return wait;
                    foreach (var wait in Catch(pair, held ? 10 : 1)) yield return wait;
                    var place = new JObject();
                    pair.Facts[label + "Lane"] = place;
                    var enemy = FarTarget(pair, place);
                    yield return Until("the far enemy", () => enemy.IsInState && enemy.View != null, 12);
                    enemy.JoinCombat();
                    foreach (var unit in new[] { pair.Rider, pair.Horse }) if (!unit.Memory.Contains(enemy)) unit.Memory.Add(enemy);
                    yield return GameFrames(5);
                    place["terrainOnPair"] = pair.Rider.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) || pair.Horse.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain);
                    place["fresh"] = pair.Rider.HasStandardAction() && pair.Horse.HasStandardAction() && pair.Rider.HasMoveAction() && pair.Horse.HasMoveAction();
                    Expect(!(bool)place["terrainOnPair"] && (bool)place["fresh"], label + ": something other than the hold could refuse it");
                    Action<JObject> order = row =>
                    {
                        if (charge) { OrderCharge(pair, enemy, row); return; }
                        Select(pair.Rider, row);
                        row["handled"] = new ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0);
                    };
                    int strikes = pair.Strikes(pair.Rider) + pair.Strikes(pair.Horse);
                    if (held)
                    {
                        foreach (var wait in StaysPut(pair, label, order)) yield return wait;
                        Expect(pair.Strikes(pair.Rider) + pair.Strikes(pair.Horse) == strikes, label + ": somebody struck out of reach");
                    }
                    else
                    {
                        var row = new JObject();
                        pair.Facts[label] = row;
                        Vector3 from = pair.Horse.Position;
                        order(row);
                        yield return Running("the free pair's " + kind, () => pair.Strikes(pair.Rider) + pair.Strikes(pair.Horse) > strikes, 20);
                        yield return GameFrames(20);
                        row["travelled"] = Vector3.Distance(pair.Horse.Position, from);
                        row["strikes"] = pair.Strikes(pair.Rider) + pair.Strikes(pair.Horse) - strikes;
                        row["settled"] = TravelState(pair);
                        Expect((float)row["travelled"] > 2f && (int)row["strikes"] > 0 && pair.Attached, label + ": the matched control did not work, so the refusal proves nothing");
                    }
                    enemy.CombatState.LeaveCombat();
                    spawned.Remove(enemy);
                    observer.Units.Remove(enemy);
                    RemoveWitness(enemy);
                }
            }
        }

        /// <summary>R1: real time. A walk under way when the rider is grabbed, a fresh order while held, and the way on after release.</summary>
        private IEnumerable<object> MountedHeldRealTime(RiddenPair pair)
        {
            var stage = pair.Stage;
            var horse = pair.Horse;
            foreach (var wait in Arrives(pair, "realFree", 3f, false)) yield return wait;
            ChooseManualEscape(stage.Keep);
            tentacles.Own("manual escape", () => TentacleTrace.OnNewHold = null);
            foreach (string label in new[] { "realUnderWay", "realFresh", "realSpellEnds" })
            {
                bool fresh = label != "realUnderWay", ends = label == "realSpellEnds";
                var row = new JObject();
                pair.Facts[label] = row;
                foreach (var old in stage.Fields) old.ForceEnd();
                yield return FieldsEnd(stage);
                UnitMoveTo walk = null;
                Vector3 goal = Vector3.zero;
                if (!fresh)
                {
                    Select(pair.Rider, row);
                    // Back the way it came, so that the lane stays the same proven ground.
                    goal = ObstacleAnalyzer.GetNearestNode(horse.Position - stage.Away * 3f).clampedPosition;
                    ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
                    walk = horse.Commands.Move as UnitMoveTo;
                    Vector3 start = horse.Position;
                    yield return Running("the walk to get under way", () => Vector3.Distance(horse.Position, start) > 0.6f, 10);
                    row["whenGrabbed"] = Vector3.Distance(horse.Position, start);
                }
                stage.Centre = horse.Position;
                PlaceHazard(stage);
                yield return FieldStarts(stage, 1);
                yield return Running("the grip on the rider", () => OnUnit(pair.Rider, stage.Held) != null, 5);
                Expect(OnUnit(horse, stage.Held) == null, label + ": the horse was caught too");
                yield return GameFrames(2);
                Vector3 caught = horse.Position;
                if (fresh)
                {
                    Select(pair.Rider, row);
                    goal = Ground(pair, ends ? -2f : 2f, row);
                    ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
                    walk = horse.Commands.Move as UnitMoveTo;
                }
                row["ordered"] = walk != null;
                float farthest = 0f;
                yield return Running("two seconds in the grip", WaitSecondsThen(2, () => farthest = Math.Max(farthest, Vector3.Distance(horse.Position, caught))), 15);
                row["farthestWhileHeld"] = farthest;
                row["sameOrder"] = walk != null && ReferenceEquals(walk, horse.Commands.Move) && !walk.IsFinished;
                row["horseEscapes"] = pair.Checks(horse).Length;
                pair.Mark(label + " held");
                Expect(farthest < StillMetres && OnUnit(pair.Rider, stage.Held) != null && pair.Attached, label + ": the pair travelled " + farthest + " m while the rider was held");
                Expect(walk != null && (bool)row["sameOrder"] && pair.Checks(horse).Length == 0, label + ": the order was lost, or the free horse tried to escape");
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                // Later rounds of this field must not catch the freed rider again before it arrives.
                TentacleTrace.SteadyFieldSeed = Seed(1);
                if (ends) foreach (var field in stage.Fields) field.ForceEnd();
                else
                {
                    yield return Running("the rider's next standard action", () => pair.Rider.HasStandardAction(), 10);
                    var own = ClickBreakFree(stage, pair.Rider);
                    yield return Running("the rider's escape", () => own != null && own.IsFinished, 12);
                }
                yield return Running("the rider's release", () => OnUnit(pair.Rider, stage.Held) == null, 5);
                row["released"] = OnUnit(pair.Rider, stage.Held) == null;
                row["orderAfterRelease"] = walk != null && ReferenceEquals(walk, horse.Commands.Move) ? "the same" : walk != null && walk.IsFinished ? "ended " + walk.Result : "gone";
                yield return Running("arrival after release", () => walk == null || walk.IsFinished, 12);
                row["result"] = walk?.Result.ToString();
                row["left"] = Vector3.Distance(horse.Position, goal);
                pair.Mark(label + " released");
                TentacleTrace.SteadyFieldSeed = Seed(10);
                Expect((bool)row["released"], label + ": the rider did not get free");
                Expect(walk != null && walk.Result == UnitCommand.ResultType.Success && (float)row["left"] < ArrivalMetres, label + ": the original order did not arrive once the rider was free");
            }
            // The rule is the pair's. Once the held rider is off its back, the free horse goes where it is sent.
            foreach (var old in stage.Fields) old.ForceEnd();
            yield return FieldsEnd(stage);
            stage.Centre = horse.Position;
            PlaceHazard(stage);
            yield return FieldStarts(stage, 1);
            yield return Running("the last grip on the rider", () => OnUnit(pair.Rider, stage.Held) != null, 5);
            var apart = new JObject();
            pair.Facts["dismounted"] = apart;
            apart["movedWhileRidden"] = horse.Descriptor.State.CanMove;
            pair.Dismount();
            yield return GameFrames(5);
            // The game looks for ground from above and finds the roof of this room, so the rider lands on it and leaves the field.
            // Put the rider on the floor beside the horse and catch the rider again, now with the horse riderless.
            apart["landedAbove"] = pair.Rider.Position.y - horse.Position.y;
            apart["heldAfterDismount"] = OnUnit(pair.Rider, stage.Held) != null;
            foreach (var old in stage.Fields) old.ForceEnd();
            yield return FieldsEnd(stage);
            pair.Rider.Translocate(ObstacleAnalyzer.GetNearestNode(horse.Position - stage.Away * 1.8f).clampedPosition, pair.Rider.Orientation);
            yield return GameFrames(20);
            stage.Centre = horse.Position;
            PlaceHazard(stage);
            yield return FieldStarts(stage, 1);
            yield return Running("the grip on the dismounted rider", () => OnUnit(pair.Rider, stage.Held) != null, 5);
            yield return GameFrames(5);
            apart["horseHeld"] = OnUnit(horse, stage.Held) != null;
            apart["held"] = OnUnit(pair.Rider, stage.Held) != null;
            apart["movesAlone"] = horse.Descriptor.State.CanMove;
            Vector3 left = horse.Position, seat = pair.Rider.Position;
            Select(horse, apart);
            var away = Ground(pair, 2f, apart);
            ClickGroundHandler.MoveSelectedUnitsToPoint(away, false);
            yield return Running("the free horse's own walk", () => Vector3.Distance(horse.Position, away) < ArrivalMetres, 12);
            apart["horse"] = Vector3.Distance(horse.Position, left);
            apart["rider"] = Vector3.Distance(pair.Rider.Position, seat);
            Expect(!pair.Attached && (bool)apart["held"] && !(bool)apart["horseHeld"] && !(bool)apart["movedWhileRidden"] && (bool)apart["movesAlone"] && (float)apart["horse"] > 1.4f && (float)apart["rider"] < SeatMetres,
                "after the dismount the free horse did not walk alone, or the held rider went along");
        }

        private Func<bool> WaitSecondsThen(double seconds, Action each)
        {
            Func<bool> done = WaitSeconds(seconds);
            return () => { each(); return done(); };
        }
    }
}
