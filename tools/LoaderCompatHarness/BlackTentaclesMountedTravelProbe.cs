using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Controllers.Combat;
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
                if (turn != null)
                {
                    // What the path preview does on every movement of the mouse: the mount takes over the rider's choice of a step.
                    pair.Participant.GetType().GetMethod("PairedMovementContext", Any).Invoke(pair.Participant, new object[] { turn });
                    row["atClick"] = TravelState(pair);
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

        /// <summary>A clear point so far away along the stage's own lane, or the other way round. Each order says which way it took.</summary>
        private static Vector3 Ground(RiddenPair pair, float metres, JObject row)
        {
            var origin = pair.Horse.Position;
            Vector3 along = pair.Stage.Away, across = Vector3.Cross(Vector3.up, along);
            foreach (var way in new[] { along, -along, across, -across })
            {
                var target = ObstacleAnalyzer.GetNearestNode(origin + way * metres).clampedPosition;
                if (Math.Abs(Vector3.Distance(origin, target) - Math.Abs(metres)) > 0.15f || Math.Abs(target.y - origin.y) > 0.4f ||
                    Vector3.Distance(ObstacleAnalyzer.TraceAlongNavmesh(origin, target), target) > 0.05f) continue;
                if (Game.Instance.State.Units.Any(unit => unit?.View != null && unit.IsInGame && unit != pair.Horse && unit != pair.Rider && Vector3.Distance(unit.Position, target) < 1.4f)) continue;
                row["requested"] = Vector3.Distance(origin, target);
                row["from"] = At(origin);
                row["goal"] = At(target);
                row["way"] = new JArray(Math.Round(way.x * Math.Sign(metres), 2), Math.Round(way.z * Math.Sign(metres), 2));
                return target;
            }
            throw new InvalidOperationException("no clear ground at " + metres + " m");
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

        /// <summary>What an order must find so that it is judged alone: only the rider held, nobody busy, and everything still to spend.</summary>
        private void Untouched(RiddenPair pair, string label, JObject row)
        {
            var purse = Purse(pair);
            var state = TravelState(pair);
            bool idle = pair.Horse.Commands.Empty && pair.Rider.Commands.Empty && pair.Horse.Commands.Queue.Count == 0 && pair.Rider.Commands.Queue.Count == 0;
            bool fresh = purse["mount"].Concat(purse["rider"]).All(value => (float)value == 0f) && new[] { "MoveUsed", "TimeMoved", "TimeStepped" }.All(key => (float)purse[key] == 0f);
            row["found"] = new JObject { ["riderGrip"] = Grip(pair, pair.Rider), ["mountGrip"] = Grip(pair, pair.Horse), ["noOrders"] = idle, ["nothingSpent"] = fresh,
                ["prepared"] = state["Prepared"], ["riderActionMetres"] = state["metres"], ["horseMetres"] = state["horseMetres"], ["fromPlace"] = Vector3.Distance(pair.Horse.Position, places[pair.Horse].Key),
                ["foeFromPlace"] = Vector3.Distance(pair.Stage.Foe.Position, places[pair.Stage.Foe].Key), ["foeMetres"] = Vector3.Distance(pair.Stage.Foe.Position, pair.Horse.Position),
                ["horseTurnedFromPlace"] = Mathf.Abs(Mathf.DeltaAngle(pair.Horse.Orientation, places[pair.Horse].Value)),
                ["mountReaches"] = pair.Horse.IsEngage(pair.Stage.Foe), ["riderReaches"] = pair.Rider.IsEngage(pair.Stage.Foe), ["generation"] = (long)Member(pair.Service, "MountedPairGeneration") };
            Expect(Grip(pair, pair.Rider) != "none" && Grip(pair, pair.Horse) == "none" && idle && fresh && (bool?)state["Prepared"] == true && (float)state["horseMetres"] > 6f && pair.Attached,
                label + ": the order did not start from a fresh turn with only the rider held");
            Expect((float)row["found"]["fromPlace"] < 0.05f && (float)row["found"]["foeFromPlace"] < 0.05f && (float)row["found"]["horseTurnedFromPlace"] < 5f, label + ": the order did not start where every other one does");
        }

        /// <summary>Where everybody stood when the scene began. Every comparison starts from there, wherever the order before it led.</summary>
        private Dictionary<UnitEntityData, KeyValuePair<Vector3, float>> places;

        private void RememberPlaces(RiddenPair pair)
        {
            Vector3 centre = pair.Horse.Position;
            places = Game.Instance.State.Units.Where(unit => unit?.View != null && unit.IsInGame && Vector3.Distance(unit.Position, centre) < 25f)
                .ToDictionary(unit => unit, unit => new KeyValuePair<Vector3, float>(unit.Position, unit.Orientation));
        }

        private IEnumerable<object> BackToPlaces(RiddenPair pair, string label)
        {
            // Only between two attempts: no field, no order, and the turn that is current is the spent one.
            yield return Until(label + ": the last orders to end", () => pair.Horse.Commands.Empty && pair.Rider.Commands.Empty, 12);
            foreach (var one in places.Where(one => one.Key.IsInGame && one.Key.View != null && one.Key != pair.Rider &&
                (Vector3.Distance(one.Key.Position, one.Value.Key) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(one.Key.Orientation, one.Value.Value)) > 1f)).ToArray())
                one.Key.Translocate(one.Value.Key, one.Value.Value);
            yield return GameFrames(10);
            Expect(pair.Attached, label + ": the pair came apart on the way back to its place");
        }

        private static JArray At(Vector3 point) { return new JArray(Math.Round(point.x, 3), Math.Round(point.y, 3), Math.Round(point.z, 3)); }

        /// <summary>Everybody back in place, a new shared turn, then a new field around the pair in it. Nothing of an earlier order is left.</summary>
        private IEnumerable<object> Afresh(RiddenPair pair, string label, bool held)
        {
            holdWatch.Label = "before " + label;
            foreach (var old in pair.Stage.Fields) old.ForceEnd();
            yield return FieldsEnd(pair.Stage);
            foreach (var wait in BackToPlaces(pair, label)) yield return wait;
            foreach (var wait in NextActivation(pair)) yield return wait;
            foreach (var wait in Catch(pair, held ? 10 : 1)) yield return wait;
        }

        /// <summary>The same with the shared turn after the one of the grab.</summary>
        private IEnumerable<object> AfreshNextTurn(RiddenPair pair, string label)
        {
            foreach (var wait in Afresh(pair, label, true)) yield return wait;
            foreach (var wait in NextActivation(pair)) yield return wait;
            Expect(OnUnit(pair.Rider, pair.Stage.Held) != null && pair.Checks(pair.Horse).Length == 0, label + ": the rider's hold did not last to the next turn");
        }

        /// <summary>Several attempts of one scene: the same spot, and the same goal where they ask for the same distance.</summary>
        private void SameRoute(RiddenPair pair, params string[] labels)
        {
            var row = new JObject();
            pair.Facts["sameRoute"] = row;
            var first = (JObject)pair.Facts[labels[0]];
            foreach (string label in labels)
            {
                var one = (JObject)pair.Facts[label];
                float start = Apart((JArray)one["from"], (JArray)first["from"]), goal = Apart((JArray)one["goal"], (JArray)first["goal"]);
                row[label] = new JArray(Math.Round(start, 3), Math.Round(goal, 3));
                Expect(start < 0.05f && goal < 0.05f, label + ": not the route of " + labels[0] + ", " + start + " m and " + goal + " m apart");
            }
        }

        private static float Apart(JArray one, JArray other)
        {
            return Vector3.Distance(new Vector3((float)one[0], (float)one[1], (float)one[2]), new Vector3((float)other[0], (float)other[1], (float)other[2]));
        }

        /// <summary>One order to a pair that is held: nobody may travel, pay, lose a grip or try to escape because of it.</summary>
        private IEnumerable<object> StaysPut(RiddenPair pair, string label, Action<JObject> order, bool isolated = true)
        {
            var row = new JObject();
            pair.Facts[label] = row;
            holdWatch.Label = label;
            if (isolated) Untouched(pair, label, row);
            Vector3 from = pair.Horse.Position, seat = pair.Rider.Position;
            string rider = Grip(pair, pair.Rider), mount = Grip(pair, pair.Horse);
            int escapes = pair.Checks(pair.Horse).Length + pair.Checks(pair.Rider).Length;
            row["grips"] = new JArray(rider, mount);
            Expect(rider != "none" || mount != "none", label + ": nobody was held");
            JObject purse = Purse(pair);
            row["before"] = purse;
            order(row);
            row["issued"] = TravelState(pair);
            float farthest = 0f, seatFarthest = 0f, inTheGrip = 0f;
            int gripLeft = 0;
            for (int frame = 0; frame < 40; frame++)
            {
                yield return null;
                // The old build can carry the rider out of the field. What comes after that is not movement while held.
                if (gripLeft == 0 && Grip(pair, pair.Rider) != rider) gripLeft = Time.frameCount;
                if (gripLeft == 0) inTheGrip = Math.Max(inTheGrip, Vector3.Distance(pair.Horse.Position, from));
                farthest = Math.Max(farthest, Vector3.Distance(pair.Horse.Position, from));
                seatFarthest = Math.Max(seatFarthest, Vector3.Distance(pair.Rider.Position, seat));
            }
            JObject after = Purse(pair);
            row["after"] = after;
            row["settled"] = TravelState(pair);
            row["horseFarthest"] = farthest;
            row["horseFarthestInTheGrip"] = inTheGrip;
            row["gripLeftAtFrame"] = gripLeft;
            row["riderFarthest"] = seatFarthest;
            Expect(farthest < StillMetres && seatFarthest < SeatMetres, label + ": the pair travelled " + farthest + " m while held");
            Expect(JToken.DeepEquals(purse, after), label + ": the refused order was charged");
            Expect(Grip(pair, pair.Rider) == rider && Grip(pair, pair.Horse) == mount, label + ": a grip changed");
            Expect(pair.Checks(pair.Horse).Length + pair.Checks(pair.Rider).Length == escapes, label + ": somebody tried to escape");
            Expect(pair.Attached, label + ": the pair came apart");
        }

        /// <summary>One order to a free pair, judged by TravelFaults. The walk is the one the click made, the goal the one it was given.</summary>
        private IEnumerable<object> Arrives(RiddenPair pair, string label, float metres, bool click, bool step = false, bool afterEscape = false, bool refute = true, bool gameChooses = false)
        {
            var row = new JObject();
            pair.Facts[label] = row;
            holdWatch.Label = label;
            var horse = pair.Horse;
            var turn = pair.Stage.Combat.CurrentTurn;
            bool turns = CombatController.IsInTurnBasedCombat();
            Func<long> sequence = () => (long)Member(pair.Participant, "ActivationSequence"), generation = () => (long)Member(pair.Service, "MountedPairGeneration");
            if (afterEscape)
            {
                var paid = pair.Orders.LastOrDefault(order => (bool)order["escape"] && (string)order["moment"] == "paid" && (string)order["actor"] == horse.UniqueId);
                row["paidEscape"] = paid == null ? null : new JObject { ["order"] = paid["id"], ["sequence"] = paid["sequence"], ["pair"] = paid["pair"], ["activation"] = paid["activation"], ["frame"] = paid["frame"] };
                Expect(paid != null, label + ": no paid escape came before it");
            }
            Select(pair.Rider, row);
            var goal = Ground(pair, metres, row);
            if (step) ChooseStep(pair, true);
            row["asStep"] = step;
            row["turnsAtOrder"] = turns;
            row["sequence"] = sequence();
            row["generation"] = generation();
            JObject before = Purse(pair);
            row["before"] = before;
            row["input"] = TravelState(pair);
            if (click) PlayerClick(pair, goal, null, row); else ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
            var walk = horse.Commands.Move as UnitMoveTo;
            row["issued"] = TravelState(pair);
            // After a cast the game may switch the free step on by itself. The horse's own allocation says which kind this order got,
            // and the verdict then asks for that kind's price.
            if (gameChooses) row["asStep"] = (bool)row["issued"]["partnerStep"];
            row["order"] = walk == null ? 0 : RuntimeHelpers.GetHashCode(walk);
            if (walk == null)
            {
                Expect(false, label + ": " + string.Join("; ", TravelFaults(row).ToArray()));
                yield break;
            }
            row["orderKind"] = walk.GetType().Name;
            row["orderOfPlayer"] = walk.CreatedByPlayer;
            row["orderOfHorse"] = ReferenceEquals(walk.Executor, horse);
            // In turns a real click takes the end of the drawn path, a little above the ground asked for. From here on it may not change.
            Vector3 given = walk.Target, from = horse.Position, at = from;
            row["goalAside"] = Vector2.Distance(new Vector2(given.x, given.z), new Vector2(goal.x, goal.z));
            row["goalAbove"] = given.y - goal.y;
            float travelled = 0f, shown = 0f, goalMoved = 0f, wayTime = 0f;
            var path = new JArray();
            row["path"] = path;
            bool same = true, attached = true, replaced = false, throughout = true, seen = false;
            yield return Running(label + " to end", () =>
            {
                float now = Vector3.Distance(horse.Position, from), speed = horse.CurrentSpeedMps;
                if (speed > 0f) wayTime += Vector3.Distance(horse.Position, at) / speed;
                at = horse.Position;
                if (now - shown > 0.25f && path.Count < 60)
                {
                    path.Add(new JArray(Time.frameCount, Math.Round(now, 3), Math.Round(horse.CombatState.Cooldown.MoveAction, 3), Math.Round(pair.Rider.CombatState.Cooldown.MoveAction, 3)));
                    shown = now;
                }
                travelled = Math.Max(travelled, now);
                goalMoved = Math.Max(goalMoved, Vector3.Distance(walk.Target, given));
                replaced |= horse.Commands.Move != null && !ReferenceEquals(horse.Commands.Move, walk);
                attached &= pair.Attached;
                bool mode = CombatController.IsInTurnBasedCombat();
                throughout &= mode;
                seen |= mode;
                if (turns) same &= ReferenceEquals(pair.Stage.Combat.CurrentTurn, turn) && sequence() == (long)row["sequence"];
                return walk.IsFinished;
            }, 20);
            row["after"] = Purse(pair);
            row["settled"] = TravelState(pair);
            row["sequenceAfter"] = sequence();
            row["generationAfter"] = generation();
            row["result"] = walk.IsFinished ? walk.Result.ToString() : "unfinished";
            row["travelled"] = travelled;
            row["wayTime"] = wayTime;
            row["goalMoved"] = goalMoved;
            row["left"] = Vector3.Distance(horse.Position, goal);
            row["replaced"] = replaced;
            row["attached"] = attached;
            row["sameTurn"] = same;
            row["turnsThroughout"] = throughout;
            row["turnsSeen"] = seen;
            var faults = TravelFaults(row);
            row["faults"] = new JArray(faults);
            Expect(faults.Count == 0, label + ": " + string.Join("; ", faults.ToArray()));
            if (step) ChooseStep(pair, false);
            if (faults.Count == 0 && turns && refute) RefuteTravel(label, row);
        }

        private static void ChooseStep(RiddenPair pair, bool on)
        {
            // The player's step key. Mounted Combat hands this very input on to the horse.
            pair.Stage.Combat.CurrentTurn.ModifyMovementLimit(on);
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

        /// <summary>N1, N2, S1: turns, only the rider held. Each order has a turn and a field of its own; the free ones come first.</summary>
        private IEnumerable<object> MountedHeldWalks(RiddenPair pair)
        {
            var stage = pair.Stage;
            RememberPlaces(pair);
            foreach (var wait in Arrives(pair, "freeBeforeSpell", 2f, true)) yield return wait;
            foreach (var wait in Afresh(pair, "freeInField", false)) yield return wait;
            foreach (var wait in Arrives(pair, "freeInField", 2f, true)) yield return wait;
            foreach (var wait in Afresh(pair, "freeStep", false)) yield return wait;
            foreach (var wait in Arrives(pair, "freeStep", 1.2f, true, step: true)) yield return wait;
            Expect((bool?)pair.Facts["freeStep"]["atClick"]?["step"] == true && (bool?)pair.Facts["freeStep"]["atClick"]?["partnerStep"] == true, "freeStep: the step was not on for both riders of the turn");

            foreach (var wait in Afresh(pair, "heldHelper", true)) yield return wait;
            pair.Mark("only the rider held");
            foreach (var wait in StaysPut(pair, "heldHelper", row => { Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;
            foreach (var wait in Afresh(pair, "heldClick", true)) yield return wait;
            foreach (var wait in StaysPut(pair, "heldClick", row => { Select(pair.Rider, row); PlayerClick(pair, Ground(pair, 2f, row), null, row); })) yield return wait;
            foreach (var wait in Afresh(pair, "heldEdge", true)) yield return wait;
            foreach (var wait in StaysPut(pair, "heldEdge", row =>
            {
                Select(pair.Rider, row);
                Vector3 outside = Ground(pair, 7.2f, row);
                row["outsideTheField"] = !stage.Fields.Single().View.Shape.Contains(outside, pair.Rider.View.Corpulence);
                Expect((bool)row["outsideTheField"], "the edge route ends inside the field");
                ClickGroundHandler.MoveSelectedUnitsToPoint(outside, false);
            })) yield return wait;
            foreach (var wait in Afresh(pair, "heldMountSelected", true)) yield return wait;
            foreach (var wait in StaysPut(pair, "heldMountSelected", row => { Select(pair.Horse, row); PlayerClick(pair, Ground(pair, 2f, row), null, row); })) yield return wait;
            Select(pair.Rider, new JObject());
            foreach (var wait in Afresh(pair, "heldStep", true)) yield return wait;
            foreach (var wait in StaysPut(pair, "heldStep", row =>
            {
                Select(pair.Rider, row);
                ChooseStep(pair, true);
                PlayerClick(pair, Ground(pair, 1.2f, row), null, row);
                Expect((bool?)row["atClick"]["step"] == true && (bool?)row["atClick"]["partnerStep"] == true, "heldStep: the step was not on for both riders of the turn");
            })) yield return wait;
            ChooseStep(pair, false);
            // A field that misses, the helper, the pointer and the pointer with the mount selected: one spot, one goal, a turn each.
            SameRoute(pair, "freeInField", "heldHelper", "heldClick", "heldMountSelected");
        }

        private static UnitCommand[] Orders(RiddenPair pair)
        {
            return pair.Horse.Commands.Raw.Concat(pair.Rider.Commands.Raw).Concat(pair.Horse.Commands.Queue).Concat(pair.Rider.Commands.Queue)
                .Where(command => command is UnitAttack && !command.IsFinished).Distinct().ToArray();
        }

        /// <summary>
        /// One attack order on the enemy beside the held pair, with or without a ground click before it acts. With the click, the very
        /// same commands have to go on and strike. There is no second attack order anywhere in here.
        /// </summary>
        private IEnumerable<object> StrikesInPlace(RiddenPair pair, string label, Action<JObject> meanwhile)
        {
            var strike = new JObject();
            pair.Facts[label] = strike;
            holdWatch.Label = label;
            Untouched(pair, label, strike);
            Vector3 spot = pair.Horse.Position;
            string grip = Grip(pair, pair.Rider);
            int horseStrikes = pair.Strikes(pair.Horse), riderStrikes = pair.Strikes(pair.Rider), since = pair.Orders.Count;
            Expect((bool)strike["found"]["mountReaches"] && (bool)strike["found"]["riderReaches"], label + ": the enemy was not in reach of both from the start");
            pair.Attack();
            var ordered = Orders(pair);
            object control = pair.Lookup("CombatFor", pair.Horse);
            strike["ordered"] = new JArray(ordered.Select(command => RuntimeHelpers.GetHashCode(command)));
            strike["intent"] = (bool)Member(control, "HasStockAttackIntent");
            strike["begun"] = ordered.Any(command => command.IsActed);
            Expect(ordered.Length > 0 && (bool)strike["intent"] && !(bool)strike["begun"], label + ": the held pair got no pending attack order");
            if (meanwhile != null)
            {
                JObject purse = Purse(pair);
                meanwhile(strike);
                strike["intentAfterTheClick"] = (bool)Member(control, "HasStockAttackIntent");
                strike["survivedTheClick"] = ordered.Length > 0 && ordered.All(command => !command.IsFinished) && Orders(pair).SequenceEqual(ordered);
                strike["afterTheClick"] = TravelState(pair);
                Expect((bool)strike["survivedTheClick"] && (bool)strike["intentAfterTheClick"], label + ": the refused click ended the ordered attack");
                Expect(JToken.DeepEquals(purse, Purse(pair)), label + ": the refused click was charged");
            }
            yield return Running(label + ": the attacks in place", () => pair.Strikes(pair.Horse) > horseStrikes && pair.Strikes(pair.Rider) > riderStrikes, 15);
            yield return GameFrames(20);
            strike["horse"] = pair.Strikes(pair.Horse) - horseStrikes;
            strike["rider"] = pair.Strikes(pair.Rider) - riderStrikes;
            strike["struck"] = new JArray(pair.Orders.Skip(since).Where(order => (bool)order["attack"] && (string)order["moment"] == "paid").Select(order => order["id"]));
            strike["travelled"] = Vector3.Distance(pair.Horse.Position, spot);
            strike["after"] = Purse(pair);
            pair.Mark(label + " done");
            Expect((int)strike["horse"] > 0 && (int)strike["rider"] > 0 && (float)strike["travelled"] < StillMetres && Grip(pair, pair.Rider) == grip, label + ": the pair did not strike in place");
            Expect(((JArray)strike["struck"]).Any(id => ordered.Any(command => RuntimeHelpers.GetHashCode(command) == (int)id)), label + ": the ordered command is not one that struck");
        }

        /// <summary>S1, E1: what the pair is already doing. A refused click ends neither an attack nor the rider's escape; one that is obeyed still replaces the attack.</summary>
        private IEnumerable<object> MountedHeldAttacks(RiddenPair pair)
        {
            var stage = pair.Stage;
            // The rider sits beside the horse's centre, so its reach depends on where the horse looks. It looks at the enemy in every attempt.
            Vector3 towards = stage.Foe.Position - pair.Horse.Position;
            pair.Horse.Translocate(pair.Horse.Position, Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg);
            yield return GameFrames(10);
            RememberPlaces(pair);
            foreach (var wait in Afresh(pair, "heldStrike", true)) yield return wait;
            foreach (var wait in StrikesInPlace(pair, "heldStrike", null)) yield return wait;
            foreach (var wait in Afresh(pair, "attackThenHelper", true)) yield return wait;
            foreach (var wait in StrikesInPlace(pair, "attackThenHelper", row => { Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;
            foreach (var wait in Afresh(pair, "attackThenClick", true)) yield return wait;
            foreach (var wait in StrikesInPlace(pair, "attackThenClick", row => { Select(pair.Rider, row); PlayerClick(pair, Ground(pair, 2f, row), null, row); })) yield return wait;

            // The ordinary rule for a free pair on the same ground: the click is the newer order.
            foreach (var wait in Afresh(pair, "freeAttackThenWalk", false)) yield return wait;
            pair.Attack();
            var dropped = Orders(pair);
            foreach (var wait in Arrives(pair, "freeAttackThenWalk", 2f, false, refute: false)) yield return wait;
            var free = (JObject)pair.Facts["freeAttackThenWalk"];
            free["attackOrdered"] = dropped.Length;
            free["attackEnded"] = dropped.All(command => command.IsFinished && !command.IsActed);
            Expect(dropped.Length > 0 && (bool)free["attackEnded"], "freeAttackThenWalk: an obeyed click did not replace the attack");

            foreach (var wait in AfreshNextTurn(pair, "heldNextTurn")) yield return wait;
            foreach (var wait in StaysPut(pair, "heldNextTurn", row => { Select(pair.Rider, row); ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, row), false); })) yield return wait;

            foreach (var wait in AfreshNextTurn(pair, "clickOverEscape")) yield return wait;
            foreach (var wait in RiderEscapes(pair, "clickOverEscape", true)) yield return wait;

            // The release has a hold and a turn of its own: no order before it could have spent the way out of the field.
            foreach (var wait in AfreshNextTurn(pair, "releasedEdge")) yield return wait;
            foreach (var wait in RiderEscapes(pair, "riderEscape", false)) yield return wait;
            foreach (var wait in Arrives(pair, "releasedEdge", 7.2f, false)) yield return wait;
            Expect(stage.Fields.Length == 1 && !stage.Fields.Single().View.Shape.Contains(pair.Rider.Position, pair.Rider.View.Corpulence), "the released pair did not leave the field");
        }

        /// <summary>The rider's own escape, with or without a ground order on top of it before it acts.</summary>
        private IEnumerable<object> RiderEscapes(RiddenPair pair, string label, bool order)
        {
            var stage = pair.Stage;
            var over = new JObject();
            pair.Facts[label] = over;
            holdWatch.Label = label;
            Untouched(pair, label, over);
            if (OnUnit(pair.Rider, stage.Held) == null) { Expect(false, label + ": the rider was no longer held"); yield break; }
            int riderPaid = pair.Paid(pair.Rider), horsePaid = pair.Paid(pair.Horse);
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            var own = ClickBreakFree(stage, pair.Rider);
            over["escape"] = own == null ? 0 : RuntimeHelpers.GetHashCode(own);
            over["acted"] = own != null && own.IsActed;
            if (order)
            {
                Select(pair.Rider, over);
                ClickGroundHandler.MoveSelectedUnitsToPoint(Ground(pair, 2f, over), false);
                over["escapeAlive"] = own != null && !own.IsFinished && ReferenceEquals(pair.Rider.Commands.Standard, own);
                Expect((bool)over["escapeAlive"], label + ": the ground order ended the rider's escape");
            }
            yield return Running("the rider's own escape", () => own != null && own.IsFinished, 15);
            over["result"] = own?.Result.ToString();
            pair.Mark(label + ": rider released");
            Expect(own != null && own.Result == UnitCommand.ResultType.Success && pair.Paid(pair.Rider) == riderPaid + 1 && pair.Paid(pair.Horse) == horsePaid && OnUnit(pair.Rider, stage.Held) == null &&
                !pair.Rider.HasStandardAction() && pair.Horse.HasStandardAction(), label + ": the rider's escape failed, or the horse paid for it");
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
            row["from"] = At(from);
            row["enemyAt"] = At(lane.Key);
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
            RememberPlaces(pair);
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
                    foreach (var wait in Afresh(pair, label, held)) yield return wait;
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
                holdWatch.Label = label;
                foreach (var old in stage.Fields) old.ForceEnd();
                yield return FieldsEnd(stage);
                int holds = holdWatch.Holds.Count;
                UnitMoveTo walk = null;
                Vector3 goal = Vector3.zero;
                if (!fresh)
                {
                    Select(pair.Rider, row);
                    // Back the way it came, so that the lane stays the same proven ground.
                    goal = Ground(pair, -3f, row);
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
                if (fresh)
                {
                    Select(pair.Rider, row);
                    goal = Ground(pair, ends ? -2f : 2f, row);
                    ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
                    walk = horse.Commands.Move as UnitMoveTo;
                }
                row["ordered"] = walk != null;
                row["order"] = walk == null ? 0 : RuntimeHelpers.GetHashCode(walk);
                yield return Running("two seconds in the grip", WaitSeconds(2), 15);
                row["sameOrder"] = walk != null && ReferenceEquals(walk, horse.Commands.Move) && !walk.IsFinished;
                row["horseEscapes"] = pair.Checks(horse).Length;
                pair.Mark(label + " held");
                Expect(OnUnit(pair.Rider, stage.Held) != null && pair.Attached, label + ": the hold did not last");
                Expect(walk != null && (bool)row["sameOrder"] && pair.Checks(horse).Length == 0, label + ": the order was lost, or the free horse tried to escape");
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                // Later rounds of this field must not catch the freed rider again before it arrives.
                TentacleTrace.SteadyFieldSeed = Seed(1);
                if (ends) foreach (var field in stage.Fields) field.ForceEnd();
                else
                {
                    yield return Running("the rider's next standard action", () => pair.Rider.HasStandardAction(), 10);
                    var own = OnUnit(pair.Rider, stage.Held) == null ? null : ClickBreakFree(stage, pair.Rider);
                    if (own == null) { Expect(false, label + ": the rider was not held any more, so nobody escaped"); continue; }
                    yield return Running("the rider's escape", () => own != null && own.IsFinished, 12);
                }
                yield return Running("the rider's release", () => OnUnit(pair.Rider, stage.Held) == null, 5);
                row["released"] = OnUnit(pair.Rider, stage.Held) == null;
                // From the grip itself to the release itself, frame by frame. The watch has judged it already.
                var watched = holdWatch.Holds.Skip(holds).ToArray();
                row["farthestWhileHeld"] = watched.Length == 0 ? -1f : watched.Max(one => (float)one["horseFarthest"]);
                Expect(watched.Length == 1 && (string)watched[0]["closed"] == "released" && ((JArray)watched[0]["walks"]).Count == 1 && (int)watched[0]["walks"][0] == (int)row["order"] &&
                    (fresh || (int)watched[0]["walkWhenCaught"] == (int)row["order"]), label + ": the watch did not see one hold with this one order from grip to release");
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
            holdWatch.Apart();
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
    }
}
