using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.BlackTentacles;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The Black Tentacles arithmetic and the encounter pass, run against a scripted world: the dice are a queue, so an
    /// extra roll would both change the next result and be visible in <see cref="World.Rolls"/>.
    /// </summary>
    internal static class BlackTentaclesTests
    {
        private static readonly long Second = TimeSpan.FromSeconds(1).Ticks;

        private sealed class Store : ITentacleStore
        {
            internal readonly Dictionary<string, int> Values = new Dictionary<string, int>(StringComparer.Ordinal);
            public bool Has(string key) { return Values.ContainsKey(key); }
            public int Get(string key) { int value; return Values.TryGetValue(key, out value) ? value : 0; }
            public void Set(string key, int value) { Values[key] = value; }
            public void Clear(string key) { Values.Remove(key); }
        }

        private sealed class World : ITentacleWorld
        {
            internal long Time = 1000 * Second;
            internal readonly List<TentacleField> Cast = new List<TentacleField>();
            internal readonly Dictionary<string, Store> Stores = new Dictionary<string, Store>();
            internal readonly Dictionary<string, int> Defense = new Dictionary<string, int>();
            internal readonly HashSet<string> Immune = new HashSet<string>(), Dead = new HashSet<string>(), Unknown = new HashSet<string>(), Unrestrainable = new HashSet<string>();
            internal readonly HashSet<string> Finished = new HashSet<string>(), Restored = new HashSet<string>();
            internal readonly HashSet<string> Positions = new HashSet<string>(), Restraints = new HashSet<string>();
            internal readonly Queue<int> Dice = new Queue<int>();
            internal readonly List<string> Log = new List<string>();
            internal Action<string> OnDamage = unit => { };
            internal TentacleCasterTurn Turn = TentacleCasterTurn.NoInitiative;
            internal long Expected = long.MaxValue;
            internal int Rolls;

            internal TentacleField Add(string id, int level, int rounds, params int[] dice)
            {
                Stores[id] = new Store();
                var field = new TentacleField(id, Stores[id]);
                field.Start(level, Time, rounds);
                Cast.Add(field);
                foreach (int die in dice) Dice.Enqueue(die);
                return field;
            }
            internal void Creature(string unit, int defense, params string[] fields)
            {
                Defense[unit] = defense;
                Place(unit, fields);
            }
            internal void Place(string unit, params string[] fields)
            {
                Positions.RemoveWhere(value => value.EndsWith("/" + unit, StringComparison.Ordinal));
                foreach (string field in fields) Positions.Add(field + "/" + unit);
            }
            internal void Step() { TentacleEncounter.Step(this); }
            internal void Step(double seconds) { Time += (long)(seconds * Second); Step(); }
            internal int Hits(string unit) { return Log.Count(value => value.StartsWith("damage:", StringComparison.Ordinal) && value.EndsWith("/" + unit, StringComparison.Ordinal)); }
            internal int Checks(string unit) { return Log.Count(value => value.StartsWith("check:", StringComparison.Ordinal) && value.EndsWith("/" + unit, StringComparison.Ordinal)); }

            public long Now { get { return Time; } }
            public IReadOnlyList<TentacleField> Fields { get { return Cast; } }
            public IReadOnlyList<string> Creatures { get { return Defense.Keys.ToList(); } }
            public bool Ended(TentacleField field) { return Finished.Contains(field.Id); }
            public void End(TentacleField field) { Finished.Add(field.Id); Log.Add("end:" + field.Id); }
            public bool TakeRestored(TentacleField field) { return Restored.Remove(field.Id); }
            public TentacleCasterTurn CasterTurn(TentacleField field, out long expectedTurn) { expectedTurn = Expected; return Turn; }
            public bool? Inside(TentacleField field, string unit)
            {
                if (Unknown.Contains(unit)) return null;
                return !Dead.Contains(unit) && Positions.Contains(field.Id + "/" + unit);
            }
            public int RollD20() { Rolls++; return Dice.Dequeue(); }
            public bool Check(TentacleField field, string unit, int die, bool maintaining)
            {
                Log.Add("check:" + field.Id + "/" + unit);
                return !Immune.Contains(unit) && BlackTentaclesRules.ManeuverSucceeds(die, maintaining
                    ? BlackTentaclesRules.MaintainBonus(field.CasterLevel) : BlackTentaclesRules.CatchBonus(field.CasterLevel), Defense[unit]);
            }
            public bool Restrained(TentacleField field, string unit) { return Restraints.Contains(field.Id + "/" + unit); }
            public bool Grab(TentacleField field, string unit, int generation)
            {
                if (Unrestrainable.Contains(unit)) return false;
                Restraints.Add(field.Id + "/" + unit);
                Log.Add("grab:" + field.Id + "/" + unit);
                return true;
            }
            public void Tighten(TentacleField field, string unit) { Log.Add("tighten:" + field.Id + "/" + unit); }
            public void Release(TentacleField field, string unit, TentacleRelease reason)
            {
                Restraints.Remove(field.Id + "/" + unit);
                Log.Add("release." + reason + ":" + field.Id + "/" + unit);
            }
            public void Damage(TentacleField field, string unit) { Log.Add("damage:" + field.Id + "/" + unit); OnDamage(unit); }
            public bool Alive(string unit) { return !Dead.Contains(unit); }
        }

        internal static void ArithmeticMatchesThePrintedSpell()
        {
            Assertions.Equal(12, BlackTentaclesRules.CatchBonus(7), "CL 7 catch");
            Assertions.Equal(17, BlackTentaclesRules.MaintainBonus(7), "CL 7 maintain");
            Assertions.Equal(22, BlackTentaclesRules.EscapeDefense(7), "CL 7 escape");
            Assertions.Equal(25, BlackTentaclesRules.ConcentrationDifficulty(7, 3), "CL 7, third-level spell");
            Assertions.Equal(28, BlackTentaclesRules.ConcentrationDifficulty(9, 4), "CL 9, fourth-level spell");
            Assertions.Equal(27, BlackTentaclesRules.ConcentrationDifficulty(12, 0), "CL 12, cantrip");
            Assertions.True(BlackTentaclesRules.ManeuverSucceeds(10, 12, 22), "equality succeeds");
            Assertions.False(BlackTentaclesRules.ManeuverSucceeds(10, 12, 23), "one short fails");
            Assertions.False(BlackTentaclesRules.ManeuverSucceeds(1, 17, 12), "a natural 1 fails");
            Assertions.True(BlackTentaclesRules.ManeuverSucceeds(20, 12, 50), "a natural 20 succeeds");
        }

        internal static void EscapeUsesTheMethodWithMoreWinningFaces()
        {
            // defense, CMB, Mobility, CMB faces, Mobility faces, chosen
            var cases = new[]
            {
                new[] { 22, 0, 1, 1, 0, 0 }, new[] { 22, 22, 21, 19, 20, 1 }, new[] { 22, 11, 11, 10, 10, 0 },
                new[] { 22, 9, 13, 8, 12, 1 }, new[] { 22, 25, 20, 19, 19, 0 }, new[] { 24, 16, 10, 13, 7, 0 }
            };
            foreach (int[] row in cases)
            {
                string label = "defense " + row[0] + ", CMB " + row[1] + ", Mobility " + row[2];
                Assertions.Equal(row[3], BlackTentaclesRules.ManeuverFaces(row[1], row[0]), label + ": CMB faces");
                Assertions.Equal(row[4], BlackTentaclesRules.SkillFaces(row[2], row[0]), label + ": Mobility faces");
                Assertions.Equal((TentacleEscapeMethod)row[5], BlackTentaclesRules.ChooseEscape(BlackTentaclesRules.ManeuverFaces(row[1], row[0]),
                    BlackTentaclesRules.SkillFaces(row[2], 0, false, null, row[0])), label + ": choice");
            }
            // Effects that only show on the check itself.
            Assertions.Equal(14, BlackTentaclesRules.SkillFaces(11, 4, false, null, 22), "a bonus that rescues a failure");
            Assertions.Equal(10, BlackTentaclesRules.SkillFaces(11, -4, false, null, 22), "and never turns a success into a failure");
            Assertions.Equal(20, BlackTentaclesRules.SkillFaces(12, 0, true, null, 22), "taking 10 that succeeds");
            Assertions.Equal(10, BlackTentaclesRules.SkillFaces(11, 0, true, null, 22), "taking 10 that would fail is not used");
            Assertions.Equal(20, BlackTentaclesRules.SkillFaces(-9, 0, false, true, 22), "a fixed success");
            Assertions.Equal(0, BlackTentaclesRules.SkillFaces(40, 0, false, false, 22), "a fixed failure");
        }

        internal static void OneDieServesEveryCreatureInTheRound()
        {
            var world = new World();
            TentacleField field = world.Add("A", 7, 7, 10, 7);
            world.Creature("twentyTwo", 22, "A");
            world.Creature("twentyThree", 23, "A");
            world.Creature("late", 22);
            world.Step();
            Assertions.Equal(1, world.Rolls, "the cast rolls once for two creatures");
            Assertions.True(field.Holds("twentyTwo"), "22 meets CMD 22");
            Assertions.False(field.Holds("twentyThree"), "22 misses CMD 23");
            Assertions.Equal(1, world.Hits("twentyTwo"), "one damage event for the catch");
            Assertions.Equal(0, world.Hits("twentyThree"), "no damage for a miss");
            world.Place("late", "A");
            world.Step(2);
            world.Step(0);
            Assertions.Equal(1, world.Rolls, "an entrant uses the round's die");
            Assertions.True(field.Holds("late"), "the late entrant is caught by the same 10");
            Assertions.Equal(1, world.Checks("late"), "entering resolves once");
            world.Defense["twentyTwo"] = 23; // current defense, read at the pulse
            world.Defense["late"] = 25;
            world.Step(4);
            Assertions.Equal(2, world.Rolls, "one fresh die for the next round");
            Assertions.True(field.Holds("twentyTwo"), "7 + 17 = 24 maintains against 23");
            Assertions.Equal(2, world.Hits("twentyTwo"), "maintaining damages once");
            Assertions.False(field.Holds("twentyThree"), "7 + 12 = 19 does not catch 23");
            Assertions.False(field.Holds("late"), "24 does not maintain against 25");
            Assertions.Equal(1, world.Hits("late"), "a failed maintenance deals no damage");
            Assertions.True(world.Log.Contains("release.MaintenanceFailed:A/late"), "the failed maintenance releases");
        }

        internal static void EmptyCastKeepsItsDieForTheFirstEntrant()
        {
            var world = new World();
            TentacleField field = world.Add("A", 7, 7, 10, 1);
            world.Creature("visitor", 22);
            world.Step();
            Assertions.Equal(10, field.Die, "an empty cast still rolls its round");
            world.Place("visitor", "A");
            world.Step(1);
            Assertions.True(field.Holds("visitor"), "the first entrant meets the cast's 10");
            world.Place("visitor");
            world.Step(1);
            Assertions.True(world.Log.Contains("release.Departed:A/visitor"), "leaving releases");
            world.Place("visitor", "A");
            world.Step(1);
            Assertions.Equal(2, world.Hits("visitor"), "a true re-entry is a new attack with the same die");
            Assertions.Equal(1, world.Rolls, "no second die in the round");
        }

        internal static void EscapedResidentWaitsForTheNextPulse()
        {
            var world = new World();
            TentacleField field = world.Add("A", 7, 7, 10, 15);
            world.Creature("resident", 22, "A");
            world.Step();
            TentacleEncounter.Release(world, field, "resident", TentacleRelease.Escaped);
            world.Step(1);
            world.Step(4);
            Assertions.Equal(1, world.Checks("resident"), "escaping inside the field provokes no new attack");
            world.Step(1);
            Assertions.True(field.Holds("resident"), "the next pulse can catch again");
            Assertions.Equal(2, field.HoldOf("resident"), "a new hold has a new generation");
            Assertions.False(world.Log.Contains("tighten:A/resident"), "the recatch had no maintenance bonus");
        }

        internal static void SevenRoundsHaveSevenOpportunitiesAndNoEighth()
        {
            foreach (int rounds in new[] { 7, 14 })
            {
                var world = new World();
                world.Add("A", 7, rounds, Enumerable.Repeat(10, 30).ToArray());
                world.Creature("resident", 22, "A");
                var at = new List<double>();
                for (double time = 0; time <= rounds * 6 + 12; time += 0.5)
                {
                    int before = world.Hits("resident");
                    world.Step(time == 0 ? 0 : 0.5);
                    if (world.Hits("resident") > before) at.Add(time);
                }
                Assertions.Equal(string.Join(",", Enumerable.Range(0, rounds).Select(n => (n * 6).ToString())),
                    string.Join(",", at.Select(value => value.ToString())), rounds + " rounds");
                Assertions.Equal(1, world.Log.Count(value => value == "end:A"), "the field ends once");
                Assertions.True(world.Log.Contains("release.FieldEnded:A/resident"), "expiry releases");
            }
        }

        private sealed class Opening
        {
            internal double At;
            internal TentacleCasterTurn State;
            public override string ToString() { return At + (State == TentacleCasterTurn.Acting ? "t" : State == TentacleCasterTurn.Waiting ? "w" : ""); }
        }

        /// <summary>
        /// One caster's fight: which turns come when, and when the turn order is in force. Each opening keeps the state that
        /// opened it: "t" the caster's turn, "w" game time while the caster waits, nothing without a turn order.
        /// </summary>
        private static List<Opening> Openings(double[] turns, double inOrderFrom, double inOrderTo)
        {
            var world = new World();
            TentacleField field = world.Add("A", 7, 7, Enumerable.Repeat(10, 30).ToArray());
            world.Creature("resident", 22, "A");
            long start = world.Time;
            var openings = new List<Opening>();
            Action<double> step = now =>
            {
                int before = world.Rolls;
                world.Step();
                for (int opened = before; opened < world.Rolls; opened++) openings.Add(new Opening { At = now, State = world.Turn });
            };
            for (int tenth = 0; tenth <= 500; tenth++)
            {
                double now = tenth / 10.0;
                world.Time = start + tenth * (Second / 10);
                bool inOrder = now >= inOrderFrom && now < inOrderTo, turnNow = inOrder && turns.Any(turn => Math.Abs(turn - now) < 0.05);
                // The engine's prediction counts a turn that is due at this very moment.
                double next = turns.Where(turn => turn > now - 0.05).DefaultIfEmpty(1e6).First();
                world.Expected = start + (long)(Math.Round(next * 10) * (Second / 10));
                world.Turn = inOrder ? TentacleCasterTurn.Waiting : TentacleCasterTurn.NoInitiative;
                step(now);
                if (!turnNow) continue;
                // Game time stands still while the turn lasts; the engine keeps ticking the areas.
                world.Turn = TentacleCasterTurn.Acting;
                for (int tick = 0; tick < 3; tick++) step(now);
            }
            Assertions.Equal(openings.Count, world.Hits("resident"), "each opening attacks the resident once");
            Assertions.True(world.Finished.Contains("A") && !field.Holds("resident"), "the field ends and releases");
            return openings;
        }

        internal static void TurnOrderAnchorsRoundsToTheCastersTurn()
        {
            Func<double[], double, double, string> run = (turns, from, to) => string.Join(",", Openings(turns, from, to));
            double[] steady = Enumerable.Range(0, 9).Select(n => n * 6.0).ToArray();
            Assertions.Equal("0w,6t,12t,18t,24t,30t,36t", run(steady, 0, 100), "a caster who never delays");
            Assertions.Equal("0w,8t,14t,20t,26t,32t,38t", run(new[] { 0.0, 8, 14, 20, 26, 32, 38, 44 }, 0, 100),
                "one delay moves every later round to the caster's turn and loses none");
            Assertions.Equal("0w,11.9t,17.9t,23.9t,29.9t,35.9t,41.9t", run(new[] { 0.0, 11.9, 17.9, 23.9, 29.9, 35.9, 41.9, 47.9 }, 0, 100),
                "a turn at the very end of its window still opens it, once, and nothing opens before it");
            Assertions.Equal("0w,5.9t,11.9t,17.9t,23.9t,29.9t,35.9t", run(new[] { 0.0, 5.9, 11.9, 17.9, 23.9, 29.9, 35.9, 41.9 }, 0, 100),
                "a turn that begins a moment early opens its own round");
            Assertions.Equal("0w,8t,12w,18w,24w,30,36", run(new[] { 0.0, 8 }, 0, 26), "a lost turn falls back to game time");
            // Any delays, any moment of entering or leaving the order.
            foreach (double delay in new[] { 0.0, 1.5, 3.0, 5.0, 5.9 })
                foreach (double drift in new[] { 0.0, 0.7, 2.5 })
                    foreach (double from in new[] { 0.0, 3.3, 10.0 })
                        foreach (double to in new[] { 5.0, 13.4, 26.0, 100.0 })
                        {
                            var turns = new List<double>();
                            for (double turn = 0, round = 0; turn < 60; round++, turn += 6 + (round == 1 ? delay : 0) + drift) turns.Add(Math.Round(turn, 1));
                            List<Opening> all = Openings(turns.ToArray(), from, to);
                            string label = "delay " + delay + ", drift " + drift + ", in order " + from + "-" + to + ": " + string.Join(",", all);
                            Assertions.Equal(7, all.Count, label);
                            for (int n = 0; n < 7; n++)
                            {
                                double end = n * 6 + 6;
                                Assertions.True(all[n].At >= n * 6 - 0.25 && all[n].At < end, "own window, " + label);
                                // Game time may open a waiting caster's round only when no turn is left in that window.
                                if (n > 0 && all[n].State == TentacleCasterTurn.Waiting)
                                    Assertions.False(turns.Any(turn => turn >= all[n].At - 0.05 && turn < end - 0.05), "never ahead of an available turn, " + label);
                            }
                        }
        }

        internal static void TheHighestLevelGovernsWhateverTheOrder()
        {
            foreach (bool reversed in new[] { false, true })
            {
                var world = new World();
                TentacleField weak = world.Add("A", 7, 7), strong = world.Add("B", 9, 9);
                if (reversed) world.Cast.Reverse();
                // Rounds open in precedence order, so B's die comes first.
                world.Dice.Enqueue(1);
                world.Dice.Enqueue(20);
                world.Creature("target", 22, "A", "B");
                world.Step();
                Assertions.Equal(1, strong.Die, "B rolled 1");
                Assertions.Equal(20, weak.Die, "A rolled 20");
                Assertions.Equal(1, world.Checks("target"), "one check for a simultaneous arrival");
                Assertions.Equal(0, world.Hits("target"), "B's 1 decides");
                Assertions.False(weak.Holds("target"), "no hidden hold by A");
                world.End(strong);
                world.Step(1);
                Assertions.Equal(1, world.Checks("target"), "becoming the governing field is not an attack");
                world.Dice.Enqueue(10);
                world.Step(5);
                Assertions.True(weak.Holds("target"), "A attacks at its own next pulse");
            }
        }

        internal static void TakingOverReplacesOrReleasesTheHold()
        {
            foreach (int takeover in new[] { 15, 2 })
            {
                var world = new World();
                TentacleField first = world.Add("A", 9, 9, 15);
                world.Creature("target", 24, "A");
                world.Step();
                world.Time += Second;
                TentacleField second = world.Add("B", 9, 9, takeover);
                world.Place("target", "A", "B");
                world.Step();
                Assertions.False(first.Holds("target"), "the older equal-level hold never survives the newer check");
                Assertions.Equal(takeover == 15, second.Holds("target"), "the takeover is an ordinary catch");
                Assertions.Equal(takeover == 15 ? 2 : 1, world.Hits("target"), "one damage event per success");
                Assertions.True(world.Log.Contains("release.Superseded:A/target"), "the older hold is released");
                world.End(second);
                world.Step(1);
                Assertions.False(first.Holds("target") || second.Holds("target"), "ending the governing field clears its hold");
            }
        }

        internal static void ImmunityRemovalAndDeathLeaveNothingBehind()
        {
            var world = new World();
            TentacleField field = world.Add("A", 7, 7, 20, 20, 20);
            world.Creature("immune", 0, "A");
            world.Creature("victim", 22, "A");
            world.Creature("warded", 22, "A");
            world.Creature("refused", 22, "A");
            world.Unrestrainable.Add("refused");
            world.Immune.Add("immune");
            world.OnDamage = unit => { if (unit == "victim") world.Dead.Add(unit); };
            world.Step();
            Assertions.False(field.Holds("refused"), "a restraint the engine refuses is no hold");
            Assertions.Equal(0, world.Hits("refused"), "and deals no damage");
            Assertions.False(field.Holds("immune"), "immunity beats a natural 20");
            Assertions.Equal(0, world.Hits("immune"), "an impossible grapple deals no damage");
            Assertions.False(field.Holds("victim"), "a creature killed by the grab is not held");
            Assertions.True(world.Log.Contains("release.VictimLost:A/victim"), "its restraint is removed");
            world.Immune.Add("warded");
            world.Step(6);
            Assertions.False(field.Holds("warded"), "protection gained mid-hold makes the next maintenance fail");
            world.Immune.Remove("warded");
            world.Step(6);
            world.Restraints.Remove("A/warded");
            world.Step(1);
            Assertions.False(field.Holds("warded"), "a restraint removed by the engine ends the hold");
        }

        internal static void RestoredFieldNeitherReplaysNorRerolls()
        {
            var world = new World();
            TentacleField before = world.Add("A", 7, 7, 10, 8, 9);
            world.Creature("held", 22, "A");
            world.Creature("escaped", 22, "A");
            world.Creature("outside", 22);
            world.Step();
            TentacleEncounter.Release(world, before, "escaped", TentacleRelease.Escaped);
            world.Step(4);
            int log = world.Log.Count;
            // Only the saved integers survive a load.
            var saved = new Store();
            foreach (var pair in world.Stores["A"].Values) saved.Values[pair.Key] = pair.Value;
            world.Cast[0] = new TentacleField("A", saved);
            TentacleField after = world.Cast[0];
            world.Restored.Add("A");
            world.Unknown.Add("held");
            world.Step(0); // a view is still being rebuilt
            world.Unknown.Clear();
            world.Step(0);
            Assertions.Equal(log, world.Log.Count, "loading causes no check, damage or release");
            Assertions.Equal(1, world.Rolls, "and no die");
            Assertions.True(after.Holds("held") && !after.Holds("escaped"), "holds and escapes are as saved");
            world.Place("outside", "A");
            world.Step(1);
            Assertions.True(after.Holds("outside"), "an entrant uses the saved 10");
            world.Step(1);
            Assertions.Equal(2, world.Rolls, "the original two seconds remained, then one pulse");

            // Away for three and a half rounds: no backlog.
            int hits = world.Hits("held");
            world.Time += 21 * Second;
            world.Restored.Add("A");
            world.Step();
            Assertions.Equal(hits, world.Hits("held"), "missed rounds are not replayed");
            Assertions.Equal(4, after.Round, "the logical round still advanced");
            // Away past the deadline.
            world.Time += 60 * Second;
            world.Restored.Add("A");
            world.Step();
            Assertions.True(world.Finished.Contains("A"), "a field whose time ran out while away is gone");
            Assertions.Equal(hits, world.Hits("held"), "without a last attack");
        }

        internal static void LimbsStayPlantedMoveAndCloseAroundTheBody()
        {
            TentacleShape[] limbs = TentaclePose.Field(4711, 6.096f, 38, 20);
            TentacleShape[] again = TentaclePose.Field(4711, 6.096f, 38, 20);
            var line = new TentaclePoint[TentaclePose.Rings];
            var later = new TentaclePoint[TentaclePose.Rings];
            for (int i = 0; i < limbs.Length; i++)
            {
                Assertions.Equal(limbs[i].RootX, again[i].RootX, "one seed, one field");
                Assertions.True(Math.Sqrt(limbs[i].RootX * limbs[i].RootX + limbs[i].RootZ * limbs[i].RootZ) <= 6.096, "roots stay inside the radius");
                float travel = 0;
                for (int frame = 0; frame < 120; frame++)
                {
                    TentaclePose.Search(ref limbs[i], frame / 30f, line);
                    TentaclePose.Search(ref limbs[i], (frame + 1) / 30f, later);
                    Assertions.Equal(0f, line[0].X + line[0].Z, "the root never slides");
                    for (int ring = 0; ring < line.Length; ring++)
                    {
                        Assertions.False(float.IsNaN(line[ring].X + line[ring].Y + line[ring].Z), "finite pose");
                        Assertions.True((later[ring] - line[ring]).Length < 0.12f, "no limb snaps between two frames");
                    }
                    Assertions.True(line[line.Length - 1].Y > 0, "a tip never passes through the floor");
                    travel += (later[line.Length - 1] - line[line.Length - 1]).Length;
                }
                Assertions.True(travel > 0.5f, "every tip searches visibly within four seconds");
            }
            foreach (float squeeze in new[] { 0f, 1f })
            {
                TentaclePose.Wrap(0.33f, 1.8f, 0.4f, 1, 1.2f, 0.12f, squeeze, 2f, 1f, line);
                for (int ring = 0; ring < line.Length; ring++)
                    Assertions.True(Math.Sqrt(line[ring].X * line[ring].X + line[ring].Z * line[ring].Z) > 0.33f, "the coil never enters the body");
            }
            float turn, sink;
            TentaclePose.GiveWay(0.3f, 0.3f, 1.5f, out turn, out sink);
            Assertions.True(turn == 1 && sink == 1, "a root underfoot turns away and sinks");
            TentaclePose.GiveWay(0.9f, 0.3f, 1.5f, out turn, out sink);
            Assertions.True(turn > 0.5f && sink == 0, "a limb within reach of a free creature stays up but leans away");
            TentaclePose.GiveWay(4f, 0.3f, 1.5f, out turn, out sink);
            Assertions.True(turn == 0 && sink == 0, "a distant limb searches freely");
            Assertions.Equal(0f, TentaclePose.WrapShare(0, 0), "an open grip is the searching pose");
            Assertions.Equal(1f, TentaclePose.WrapShare(1, 1), "a closed grip is fully wrapped");
            Assertions.True(TentaclePose.WrapShare(0.5f, 0) > TentaclePose.WrapShare(0.5f, 1), "the base leads and the tip follows");
        }
    }
}
