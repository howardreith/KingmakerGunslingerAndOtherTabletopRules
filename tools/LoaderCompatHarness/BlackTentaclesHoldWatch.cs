using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TentacleTrace
    {
        /// <summary>Called inside the product's own grab and release, after they took effect.</summary>
        internal static Action GripChanged;
    }

    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>
        /// Watches an attached pair from the very grip to the very release, once in every engine frame, whatever the scene does
        /// meanwhile. It only reads. Every hold has its own verdict: neither body travels, and nobody pays for movement.
        /// </summary>
        private sealed class HoldWatch : MonoBehaviour
        {
            private static readonly string[] Accounts = { "MoveUsed", "TimeMoved", "TimeStepped", "TimeForced" };
            internal readonly JArray Holds = new JArray();
            /// <summary>What the scene is doing, for the record only.</summary>
            internal string Label = "";
            private RiddenPair pair;
            private Action<string> fault;
            private JObject hold;
            private Vector3 horseFrom, riderFrom, seat;
            private float horse, rider, unseated;
            private double[] last, gained;
            private float mountMove, riderMove;
            private double attackCost, horseAttackCost, endOfTurn;
            private int lastAttackFrame, lastTurnsFrame;
            private readonly HashSet<string> said = new HashSet<string>();
            private readonly HashSet<int> walks = new HashSet<int>();

            internal void Follow(RiddenPair watched, Action<string> report)
            {
                pair = watched;
                fault = report;
                TentacleTrace.GripChanged = Sample;
            }

            internal void End()
            {
                TentacleTrace.GripChanged = null;
                if (hold != null) Close("the scene ended");
                pair = null;
            }

            /// <summary>The scene itself takes the pair apart. What the two do afterwards is not the pair's travel.</summary>
            internal void Apart() { Sample(); if (hold != null) Close("dismounted by the scene"); }

            private void LateUpdate() { Sample(); }

            private void Sample()
            {
                if (pair == null) return;
                try { Read(); }
                catch (Exception ex) { Say("the watch failed: " + ex.GetType().Name + " " + ex.Message); }
            }

            private void Read()
            {
                string riderGrip = Grip(pair, pair.Rider), horseGrip = Grip(pair, pair.Horse);
                bool held = riderGrip != "none" || horseGrip != "none";
                if (hold == null)
                {
                    if (!held || pair.Participant == null || !pair.Attached) return;
                    Open(riderGrip, horseGrip);
                    return;
                }
                if (!held) { Close("released"); return; }
                string grips = riderGrip + " / " + horseGrip;
                var seen = (JArray)hold["grips"];
                if ((string)seen.Last != grips) seen.Add(grips);
                Measure();
            }

            private void Open(string riderGrip, string horseGrip)
            {
                horseFrom = pair.Horse.Position;
                riderFrom = pair.Rider.Position;
                seat = Seat();
                horse = rider = unseated = 0f;
                attackCost = horseAttackCost = endOfTurn = 0;
                lastAttackFrame = lastTurnsFrame = -1000;
                walks.Clear();
                said.Clear();
                last = Account();
                gained = new double[last.Length];
                mountMove = pair.Horse.CombatState.Cooldown.MoveAction;
                riderMove = pair.Rider.CombatState.Cooldown.MoveAction;
                hold = new JObject
                {
                    ["scene"] = new JArray(Label), ["grips"] = new JArray(riderGrip + " / " + horseGrip), ["turns"] = CombatController.IsInTurnBasedCombat(),
                    ["firstFrame"] = Time.frameCount, ["from"] = Game.Instance.TimeController.GameTime.TotalSeconds,
                    ["generation"] = (long)Member(pair.Service, "MountedPairGeneration"), ["walkWhenCaught"] = Walk()
                };
                Holds.Add(hold);
                Write();
            }

            // The rider sits beside the middle of the horse, so a horse that turns on the spot carries its rider round with it.
            // That is no travel. What counts is the horse's own place, and the rider's place on the horse.
            private Vector3 Seat()
            {
                return Quaternion.Inverse(pair.Horse.View.transform.rotation) * (pair.Rider.Position - pair.Horse.Position);
            }

            private int Walk()
            {
                var walk = pair.Horse.Commands.Move;
                if (walk == null) return 0;
                walks.Add(RuntimeHelpers.GetHashCode(walk));
                return RuntimeHelpers.GetHashCode(walk);
            }

            private double[] Account()
            {
                var allocations = (System.Collections.IDictionary)Member(Member(pair.Participant, "movementState"), "allocations");
                object own = allocations[pair.Horse];
                if (own == null) return new double[Accounts.Length];
                object movement = Member(own, "Movement");
                return Accounts.Select(name => Convert.ToDouble(Member(name == "MoveUsed" ? own : movement, name))).ToArray();
            }

            private void Measure()
            {
                horse = Math.Max(horse, Vector3.Distance(pair.Horse.Position, horseFrom));
                rider = Math.Max(rider, Vector3.Distance(pair.Rider.Position, riderFrom));
                unseated = Math.Max(unseated, Vector3.Distance(Seat(), seat));
                var labels = (JArray)hold["scene"];
                if ((string)labels.Last != Label) labels.Add(Label);
                Walk();
                double[] now = Account();
                // A new turn starts these at zero, so only what grows is counted.
                for (int i = 0; i < now.Length; i++) { if (now[i] > last[i]) gained[i] += now[i] - last[i]; last[i] = now[i]; }
                foreach (var unit in new[] { pair.Horse, pair.Rider })
                    if (unit.Commands.Raw.Any(command => command != null && (command is UnitAttack || command is UnitUseAbility) && command.IsStarted)) lastAttackFrame = Time.frameCount;
                float mount = pair.Horse.CombatState.Cooldown.MoveAction, own = pair.Rider.CombatState.Cooldown.MoveAction;
                double horsePaid = Math.Max(0f, mount - mountMove), paid = horsePaid + Math.Max(0f, own - riderMove);
                mountMove = mount;
                riderMove = own;
                // The engine's End Turn writes a spent move action by itself (TurnController.ForceToEnd), and Mounted Combat ends the
                // pair's turn the same way when the player leaves turn-based mode. That is the end of the turn, not a price.
                bool inTurns = CombatController.IsInTurnBasedCombat();
                var turn = inTurns ? pair.Stage.Combat.CurrentTurn : null;
                bool over = inTurns ? turn == null || turn.Unit != pair.Rider ||
                    turn.Status != TurnController.TurnStatus.Preparing && turn.Status != TurnController.TurnStatus.Acting : Time.frameCount - lastTurnsFrame <= 2;
                if (inTurns) lastTurnsFrame = Time.frameCount;
                if (paid > 0.001 && over) { endOfTurn += paid; paid = 0; }
                // A full attack costs the move action as well. Only a price without a running attack or ability is one for movement.
                else if (paid > 0.001 && Time.frameCount - lastAttackFrame <= 2) { attackCost += paid; horseAttackCost += horsePaid; paid = 0; }
                hold["movePaid"] = ((double?)hold["movePaid"] ?? 0) + paid;
                Write();
                string where = Label + ", hold " + Holds.Count + ": ";
                if (horse >= StillMetres || unseated >= SeatMetres) Say(where + "the held pair travelled", "travel");
                if (gained[0] - horseAttackCost > 0.01 || gained.Skip(1).Any(value => value > 0.001) || (double)hold["movePaid"] > 0.001) Say(where + "somebody paid for movement in the hold", "paid");
                if (!pair.Attached) Say(where + "the pair came apart in the hold", "apart");
            }

            private void Write()
            {
                hold["lastHeldFrame"] = Time.frameCount;
                hold["to"] = Game.Instance.TimeController.GameTime.TotalSeconds;
                hold["horseFarthest"] = horse;
                hold["riderFarthest"] = rider;
                hold["riderOffItsSeat"] = unseated;
                hold["attached"] = pair.Attached;
                for (int i = 0; i < Accounts.Length; i++) hold[Accounts[i]] = gained[i];
                hold["moveCostOfAttacks"] = attackCost;
                hold["moveCostOfHorseAttacks"] = horseAttackCost;
                hold["moveWrittenByEndTurn"] = endOfTurn;
                hold["walks"] = new JArray(walks.ToArray());
            }

            private void Close(string why) { hold["closed"] = why; hold = null; }

            private void Say(string text, string kind = null)
            {
                if (!said.Add(kind ?? text)) return;
                fault(text);
            }
        }

        private HoldWatch holdWatch;

        private void WatchHolds(RiddenPair pair)
        {
            var body = new GameObject("KmgHoldWatch");
            UnityEngine.Object.DontDestroyOnLoad(body);
            holdWatch = body.AddComponent<HoldWatch>();
            holdWatch.Follow(pair, finding => Expect(false, finding));
            pair.Facts["holds"] = holdWatch.Holds;
            var own = holdWatch;
            tentacles.Own("hold watch", () => { own.End(); UnityEngine.Object.Destroy(body); if (ReferenceEquals(holdWatch, own)) holdWatch = null; });
        }

        /// <summary>
        /// Every reason why a recorded walk does not count. An empty list means: the order given is the one that ended in native success at
        /// the place asked for, in the one shared turn it was given in (after an escape: the turn that paid for it), the pair together all
        /// the way, and only the horse paid, exactly the time its way took.
        /// </summary>
        private static List<string> TravelFaults(JObject row)
        {
            var faults = new List<string>();
            Action<bool, string> need = (met, text) => { if (!met) faults.Add(text); };
            if ((int?)row["order"] == null || (int)row["order"] == 0) { faults.Add("no order: refused"); return faults; }
            need((string)row["orderKind"] == "UnitMoveTo" && (bool)row["orderOfPlayer"] && (bool)row["orderOfHorse"], "not the player's walk of the horse");
            need(!(bool)row["replaced"], "another order took its place");
            need((string)row["result"] == "Success", "ended " + row["result"]);
            need((float)row["goalMoved"] < 0.01f && (float)row["goalAside"] < 0.05f, "the goal changed");
            need((float)row["left"] < ArrivalMetres, "short of the goal by " + row["left"] + " m");
            need((float)row["travelled"] > (float)row["requested"] - ArrivalMetres, "hardly moved");
            need((bool)row["attached"], "the pair came apart");
            need((long)row["generationAfter"] == (long)row["generation"], "another pair arrived");
            if (!(bool)row["turnsAtOrder"])
            {
                need(!(bool)row["turnsSeen"], "the mode changed");
                return faults;
            }
            need((bool)row["turnsThroughout"], "the mode changed");
            need((bool)row["sameTurn"] && (long)row["sequenceAfter"] == (long)row["sequence"], "ended in another turn");
            if (row["paidEscape"] != null) need((long)row["paidEscape"]["sequence"] == (long)row["sequence"] && (long)row["paidEscape"]["pair"] == (long)row["generation"], "not the turn that paid for the escape");
            JObject before = (JObject)row["before"], after = (JObject)row["after"];
            Func<string, int, float> gain = (who, slot) => (float)after[who][slot] - (float)before[who][slot];
            Func<string, float> time = key => (float)after[key] - (float)before[key];
            for (int slot = 0; slot < 3; slot++) need(Math.Abs(gain("rider", slot)) < 0.001f, "the rider's budget changed");
            need(Math.Abs(gain("mount", 0)) < 0.001f && Math.Abs(gain("mount", 2)) < 0.001f, "the horse's standard or swift action changed");
            need(time("TimeForced") == 0f, "forced movement");
            // A real click first adjusts the horse's allowance to the kind of movement; that one counts when it was read.
            need((float)row["requested"] <= (float)(row["atClick"] ?? row["input"])["horseMetres"] + 0.05f, "farther than the horse's allowance");
            if ((bool)row["asStep"])
            {
                // A step counts its time as moved and as stepped alike; only more time moved than stepped is ordinary movement.
                need(gain("mount", 1) == 0f && time("MoveUsed") == 0f, "a free step was charged");
                need(time("TimeStepped") > 0f && Math.Abs(time("TimeMoved") - time("TimeStepped")) < 0.001f, "not a free step");
                return faults;
            }
            float way = (float)row["wayTime"], moved = time("TimeMoved");
            need(moved > 0f && Math.Abs(gain("mount", 1) - moved) < 0.01f && Math.Abs(time("MoveUsed") - moved) < 0.01f, "the price is not the time moved");
            need(Math.Abs(moved - way) < 0.12f, "the time moved, " + moved + " s, is not that of the way, " + way + " s");
            need(time("TimeStepped") == 0f, "part of it was a free step");
            return faults;
        }

        /// <summary>The verdict above, asked about copies of a walk that did arrive, each spoilt in one way that must not pass.</summary>
        private void RefuteTravel(string label, JObject row)
        {
            var spoil = new Dictionary<string, Action<JObject>>
            {
                ["refused"] = r => r["order"] = null,
                ["replaced"] = r => r["replaced"] = true,
                ["interrupted"] = r => r["result"] = "Interrupt",
                ["otherGoal"] = r => r["goalMoved"] = 1f,
                ["short"] = r => r["left"] = 1f,
                ["partOfTheWay"] = r => r["travelled"] = 0.6f,
                ["apart"] = r => r["attached"] = false,
                ["otherPair"] = r => r["generationAfter"] = (long)r["generationAfter"] + 1,
                ["nextTurn"] = r => r["sequenceAfter"] = (long)r["sequenceAfter"] + 1,
                ["modeChanged"] = r => r["turnsThroughout"] = false,
                ["riderPaid"] = r => r["after"]["rider"][1] = (float)r["after"]["rider"][1] + 0.5f,
                ["unpaid"] = r => r["after"]["mount"][1] = r["before"]["mount"][1],
                ["overcharged"] = r => r["after"]["mount"][1] = (float)r["after"]["mount"][1] + 1f,
                ["standardChanged"] = r => r["after"]["mount"][0] = (float)r["after"]["mount"][0] + ((float)r["after"]["mount"][0] > 0 ? -6f : 6f),
                ["fartherThanAllowed"] = r => (r["atClick"] ?? r["input"])["horseMetres"] = 0.5f
            };
            // More than a step, though well inside the ordinary allowance read before the click.
            if ((bool)row["asStep"] && row["atClick"] != null) spoil["longerThanAStep"] = r => r["requested"] = r["travelled"] = (float)r["atClick"]["horseMetres"] + 1f;
            if (row["paidEscape"] != null) spoil["otherActivation"] = r => r["paidEscape"]["sequence"] = (long)r["paidEscape"]["sequence"] - 1;
            if ((bool)row["asStep"])
            {
                spoil.Remove("unpaid");
                spoil["charged"] = r => r["after"]["MoveUsed"] = (float)r["after"]["MoveUsed"] + 0.4f;
                spoil["ordinaryMovement"] = r => r["after"]["TimeStepped"] = r["before"]["TimeStepped"];
            }
            var tried = new JObject();
            row["spoiltCopies"] = tried;
            foreach (var one in spoil)
            {
                var copy = (JObject)row.DeepClone();
                one.Value(copy);
                tried[one.Key] = string.Join("; ", TravelFaults(copy).ToArray());
                Expect(((string)tried[one.Key]).Length > 0, label + ": the verdict accepts a walk that was " + one.Key);
            }
        }

        /// <summary>The loaded product and provider, and who hooks each method of the binding, read from the patcher itself.</summary>
        private JObject MountedBinding()
        {
            var row = new JObject();
            var kmc = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "KingmakerMountedCombat");
            var product = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "KingmakerGunslinger");
            foreach (var assembly in new[] { product, kmc })
            {
                var data = LoaderIdentity.Describe(assembly);
                data.Remove("location");
                row[assembly.GetName().Name] = data;
            }
            const string space = "KingmakerMountedCombat.Integration.";
            Type controller = kmc.GetType(space + "MountedCombatController", true), pair = kmc.GetType(space + "MountedPairTurnParticipant", true);
            var targets = new Dictionary<string, MethodBase>
            {
                ["CancelPairCommands"] = controller.GetNestedType("GroundOrderFacts", BindingFlags.NonPublic).GetMethod("CancelPairCommands", Any),
                ["CancelSelectedInput"] = controller.GetMethod("CancelSelectedInput", Any),
                ["UnitState.CanMove"] = typeof(UnitState).GetProperty("CanMove", Any).GetGetMethod(),
                ["NativeActorEligibleForCommand"] = pair.GetMethod("NativeActorEligibleForCommand", Any),
                ["AdmitExactMountCommand"] = pair.GetMethod("AdmitExactMountCommand", Any),
                ["PlanStockDispatch"] = controller.GetMethod("PlanStockDispatch", Any),
                ["UnitCommands.Run"] = typeof(UnitCommands).GetMethod("Run", Any, null, new[] { typeof(UnitCommand), typeof(bool), typeof(bool) }, null)
            };
            var reader = HarmonyInstance.Create("kmg.loadercompat.mountedbinding");
            var patched = new HashSet<MethodBase>(reader.GetPatchedMethods());
            var hooks = new JObject();
            row["hooks"] = hooks;
            foreach (var target in targets)
            {
                // The patcher throws when it is asked about a method that nobody has patched, such as these on the older build.
                var info = patched.Contains(target.Value) ? reader.GetPatchInfo(target.Value) : null;
                hooks[target.Key] = info == null ? new JArray() : new JArray(info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers)
                    .Where(patch => patch.patch.DeclaringType.Assembly == product || patch.patch.DeclaringType.Assembly == kmc)
                    .Select(patch => patch.owner + ": " + patch.patch.DeclaringType.Name + "." + patch.patch.Name));
            }
            return row;
        }
    }
}
