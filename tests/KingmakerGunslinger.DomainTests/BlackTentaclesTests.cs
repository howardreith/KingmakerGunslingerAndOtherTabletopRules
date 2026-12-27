using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firing;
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
            RiderAndMountHaveSeparateHolds();
        }

        internal static void MountedReleaseIdentities()
        {
            var previous = new Guid("9b0077eb-746e-4079-a63f-c25a2e83e425");
            var current = new Guid("7448bb59-0547-44f0-97bd-6337f4724192");
            const string oldDll = "ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074";
            const string newDll = "acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4";
            Assertions.Equal("0.2.22", TentacleMountedBuild.Identify(previous, oldDll), "original release diagnostic");
            Assertions.Equal("0.2.23", TentacleMountedBuild.Identify(current, newDll), "current release diagnostic");
            Assertions.True(TentacleMountedBuild.Identify(previous, newDll) == null &&
                TentacleMountedBuild.Identify(current, oldDll) == null, "mixed module and release");
            Assertions.True(TentacleMountedBuild.Identify(Guid.Empty, newDll) == null &&
                TentacleMountedBuild.Identify(current, null) == null, "unknown or missing identity");
            var stable = new Guid("c1f75a6e-4e34-4aa9-a70d-d6dd57594118");
            const string stableDll = "0476006a9c70ab555278b880af0057006f323c151d94b13a71d53fe16d966483";
            Assertions.Equal("0.2.30", TentacleMountedBuild.Identify(stable, stableDll), "0.2.30 release diagnostic");
            foreach (var other in new[] { oldDll, newDll, stableDll.ToUpperInvariant(), "", null })
                Assertions.True(TentacleMountedBuild.Identify(stable, other) == null, "0.2.30 module with other bytes");
            // The released bytes under another module, a private build's own: the shared assembly version proves nothing.
            foreach (var other in new[] { previous, current, Guid.Empty, new Guid("c1f75a6e-4e34-4aa9-a70d-d6dd57594119") })
                Assertions.True(TentacleMountedBuild.Identify(other, stableDll) == null, "0.2.30 bytes with another module");
            // Two later stable releases: each only as its own module with its own bytes.
            var pairs = new[] {
                new { Version = "0.3.0", Module = new Guid("ae5b981a-883e-459e-ab72-0dedb5e0dc8f"), Dll = "8b6c505bce3328aa8aef927f3d3330b34a5a0f528727d2447811784c19d401eb" },
                new { Version = "0.3.1", Module = new Guid("7b8bf518-9cc0-43b3-b0a3-401e90d6895d"), Dll = "a5d97f37ae1a6a54e6be0ddfc9d65a162e6ab7ea9ff28bd1ee8fc90f45e1bc62" } };
            foreach (var pair in pairs)
            {
                Assertions.Equal(pair.Version, TentacleMountedBuild.Identify(pair.Module, pair.Dll), pair.Version + " release diagnostic");
                foreach (var other in new[] { oldDll, newDll, stableDll, pair.Dll.ToUpperInvariant(), "", null })
                    Assertions.True(TentacleMountedBuild.Identify(pair.Module, other) == null, pair.Version + " module with other bytes");
                foreach (var other in new[] { previous, current, stable, Guid.Empty })
                    Assertions.True(TentacleMountedBuild.Identify(other, pair.Dll) == null, pair.Version + " bytes with another module");
            }
            Assertions.True(TentacleMountedBuild.Identify(pairs[0].Module, pairs[1].Dll) == null &&
                TentacleMountedBuild.Identify(pairs[1].Module, pairs[0].Dll) == null, "0.3.0 and 0.3.1 mixed");
        }

        // The field knows two bodies, even on one tile. Only a native paired turn can prove action ownership.
        private static void RiderAndMountHaveSeparateHolds()
        {
            object owner = new object(), pair = new object(), turn = new object();
            var grant = new TentacleMountGrant(owner, 4, turn, pair, 7);
            Assertions.True(grant.Matches(owner, 4, true, turn, pair, 7), "same actor grant");
            Assertions.False(grant.Matches(null, 4, true, turn, pair, 7), "dismounted");
            Assertions.False(grant.Matches(owner, 5, true, turn, pair, 7), "remounted on the same horse");
            Assertions.False(grant.Matches(new object(), 4, true, turn, pair, 7), "another owner's matching counters");
            Assertions.False(grant.Matches(owner, 4, true, turn, new object(), 7), "different partner controller");
            Assertions.False(grant.Matches(owner, 4, true, turn, null, 7), "grant suspended");
            Assertions.False(grant.Matches(owner, 4, true, turn, pair, 8), "reused turn, fresh activation");
            Assertions.False(grant.Matches(owner, 4, true, new object(), pair, 7), "enemy turn");
            Assertions.False(grant.Matches(owner, 4, false, null, null, 0), "changed to real time");
            // A click on the ground costs the pair nothing while tentacles hold either of the two.
            int asked = 0;
            Func<bool> held = () => { asked++; return false; }, standsUp = () => true;
            Assertions.True(TentaclePairTravel.RefusedBeforeCancel(true, true, false, true, held), "only the rider held");
            Assertions.True(TentaclePairTravel.RefusedBeforeCancel(true, true, true, false, held), "only the mount held");
            Assertions.True(TentaclePairTravel.RefusedBeforeCancel(true, true, true, true, held), "both held");
            Assertions.Equal(3, asked, "Mounted Combat itself was asked each time");
            Assertions.False(TentaclePairTravel.RefusedBeforeCancel(true, true, false, false, held), "a free pair's refusal is not ours");
            Assertions.False(TentaclePairTravel.RefusedBeforeCancel(true, false, true, true, held), "another or dismounted pair");
            Assertions.False(TentaclePairTravel.RefusedBeforeCancel(false, true, true, true, held), "no shared turn");
            Assertions.Equal(3, asked, "nobody else's movement was asked about");
            Assertions.False(TentaclePairTravel.RefusedBeforeCancel(true, true, true, true, standsUp), "a fallen mount may stand up");
            var live = new TentacleMountGrant(owner, 4, null, null, 0);
            Assertions.True(live.Matches(owner, 4, false, null, null, 0), "same real-time pair");
            Assertions.False(live.Matches(owner, 4, true, null, null, 0), "between turns");
            foreach (int rider in new[] { 22, 23 })
            foreach (int mount in new[] { 22, 23 })
            {
                var world = new World();
                TentacleField field = world.Add("pair", 7, 7, 10, 7);
                world.Creature("rider", rider, "pair");
                world.Creature("mount", mount, "pair");
                world.Step();
                Assertions.Equal(1, world.Rolls, "one field roll for the pair");
                Assertions.Equal(rider == 22, field.Holds("rider"), "only the rider's CMD decides the rider's hold");
                Assertions.Equal(mount == 22, field.Holds("mount"), "only the mount's CMD decides the mount's hold");
                Assertions.Equal(rider == 22 ? 1 : 0, world.Hits("rider"), "damage to the rider");
                Assertions.Equal(mount == 22 ? 1 : 0, world.Hits("mount"), "damage to the mount");
                int riderHold = field.HoldOf("rider");
                if (field.Holds("mount")) TentacleEncounter.Release(world, field, "mount", TentacleRelease.Escaped);
                world.Step(0);
                Assertions.Equal(riderHold, field.HoldOf("rider"), "the mount's escape cannot release or replace the rider's grip");
                Assertions.False(field.Holds("mount"), "no recapture in place");
                Assertions.Equal(1, world.Checks("mount"), "escape causes no extra attack");
                world.Step(6);
                Assertions.Equal(rider == 22, field.Holds("rider"), "only a held rider gets the maintenance bonus");
                Assertions.False(field.Holds("mount"), "the freed mount gets a fresh check without the maintenance bonus");
                Assertions.Equal(2, world.Rolls, "one die on the next pulse");
                Assertions.Equal(2, world.Checks("mount"), "the mount faces the next pulse");
            }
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
            internal long At;
            internal TentacleCasterTurn State;
            public override string ToString()
            {
                return (At / 1000m).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                    (State == TentacleCasterTurn.Acting ? "t" : State == TentacleCasterTurn.Waiting ? "w" : "");
            }
        }

        /// <summary>One caster's fight in milliseconds, the turn clock's own unit.</summary>
        private sealed class Fight
        {
            internal long[] Turns;
            internal long From, To = 1000000, Frame = 20;
            /// <summary>
            /// The order ends between an area tick and the next step of the clock, the last time before "To", instead of
            /// during a step. Nothing then stops the clock at a turn that was still awaited in that area tick.
            /// </summary>
            internal bool EndsBetweenTicks;
            /// <summary>The engine can move a waiting turn: until "Until" it announces this one instead of a later one that really comes.</summary>
            internal long Announced, Until;
            internal long Ended;

            /// <summary>
            /// In the order, game time stops exactly where a turn begins, as the engine's does. Each opening keeps the state
            /// that opened it: "t" the caster's turn, "w" game time while the caster waits, nothing without a turn order.
            /// "Ended" is the game time of the step that ended the field.
            /// </summary>
            internal List<Opening> Openings()
            {
                var world = new World();
                TentacleField field = world.Add("A", 7, 7, Enumerable.Repeat(10, 30).ToArray());
                world.Creature("resident", 22, "A");
                long start = world.Time;
                Ended = -1;
                var openings = new List<Opening>();
                Action<long, Action> step = (now, run) =>
                {
                    int before = world.Rolls;
                    run();
                    for (int opened = before; opened < world.Rolls; opened++) openings.Add(new Opening { At = now, State = world.Turn });
                    if (Ended < 0 && world.Finished.Contains("A")) Ended = now;
                };
                int next = 0;
                bool over = false;
                for (long now = 0; now <= 50000;)
                {
                    world.Time = start + now * (Second / 1000);
                    bool inOrder = !over && now >= From && now < To;
                    while (next < Turns.Length && Turns[next] < now) next++;
                    long turn = next < Turns.Length ? Turns[next] : 1000000;
                    world.Expected = start + (now < Until ? Math.Min(Announced, turn) : turn) * (Second / 1000);
                    world.Turn = inOrder ? TentacleCasterTurn.Waiting : TentacleCasterTurn.NoInitiative;
                    step(now, world.Step);
                    if (inOrder && turn == now)
                    {
                        // Game time stands still while the turn lasts; the engine keeps ticking the areas.
                        world.Turn = TentacleCasterTurn.Acting;
                        for (int tick = 0; tick < 3; tick++) step(now, world.Step);
                        next++;
                        turn = next < Turns.Length ? Turns[next] : 1000000;
                    }
                    // Whatever happens between two area ticks shows here, just before the clock moves.
                    long then = inOrder ? Math.Min(now + Frame, turn) : now + Frame;
                    if (EndsBetweenTicks && inOrder && then >= To) { over = true; inOrder = false; then = now + Frame; }
                    world.Expected = start + (then < Until ? Math.Min(Announced, turn) : turn) * (Second / 1000);
                    world.Turn = inOrder ? TentacleCasterTurn.Waiting : TentacleCasterTurn.NoInitiative;
                    step(now, () => TentacleEncounter.BeforeTimeAdvances(world));
                    now = then;
                }
                Assertions.Equal(openings.Count, world.Hits("resident"), "each opening attacks the resident once");
                Assertions.True(Ended >= 0 && !field.Holds("resident"), "the field ends and releases");
                return openings;
            }
        }

        internal static void TurnOrderAnchorsRoundsToTheCastersTurn()
        {
            Action<string, Fight, string> expect = (wanted, fight, why) =>
            {
                Assertions.Equal(wanted, string.Join(",", fight.Openings()), why);
                Assertions.True(fight.Ended >= 42000 && fight.Ended < 42000 + fight.Frame, why + ": ends at the original deadline, not at " + fight.Ended);
            };
            // Frames of 20 ms divide the windows evenly, so game-time openings fall on whole seconds.
            expect("0w,6t,12t,18t,24t,30t,36t", new Fight { Turns = new long[] { 0, 6000, 12000, 18000, 24000, 30000, 36000, 42000, 48000 } }, "a caster who never delays");
            expect("0w,8t,14t,20t,26t,32t,38t", new Fight { Turns = new long[] { 0, 8000, 14000, 20000, 26000, 32000, 38000, 44000 } },
                "one delay moves every later round to the caster's turn and loses none");
            expect("0w,5.9t,11.9t,17.9t,23.9t,29.9t,35.9t", new Fight { Turns = new long[] { 0, 5900, 11900, 17900, 23900, 29900, 35900, 41900, 47900 } },
                "a turn that begins a moment early opens its own round, and the one before the deadline opens nothing");
            expect("0w,8t,12w,18w,24w,30,36", new Fight { Turns = new long[] { 0, 8000 }, To = 26000 }, "a lost turn falls back to game time");
            // Up to the last millisecond of the window the turn opens it; from its end on, game time does, as the window begins.
            foreach (long late in new long[] { 100, 10, 9, 5, 2, 1 })
            {
                long[] turns = Enumerable.Range(0, 9).Select(n => n == 0 ? 0 : n * 6000L + 6000 - late).ToArray();
                expect("0w," + string.Join(",", turns.Skip(1).Take(6).Select(turn => new Opening { At = turn, State = TentacleCasterTurn.Acting })), new Fight { Turns = turns },
                    "a turn " + late + " ms before its window closes still opens it, once, and nothing opens before it");
            }
            expect("0w,6w,12t,18t,24t,30t,36t", new Fight { Turns = new long[] { 0, 12000, 18000, 24000, 30000, 36000, 42000, 48000 } },
                "a turn exactly at the window's end belongs to the next window");
            // The engine moves a waiting turn, first inside its window and then past the window's end.
            expect("0w,9.667t,15.667t,21.667t,27.667t,33.667t,39.667t", new Fight { Turns = new long[] { 0, 9667, 15667, 21667, 27667, 33667, 39667, 45667 }, Announced = 8000, Until = 7000 },
                "a turn moved inside its window still opens it");
            expect("0w,6.98w,13t,19t,25t,31t,37t", new Fight { Turns = new long[] { 0, 13000, 19000, 25000, 31000, 37000, 43000 }, Announced = 8000, Until = 7000 },
                "a turn moved past its window opens it at once on game time");
            // Paired: the awaited last turn comes, or is lost after the last area tick that still expected it. The next frame
            // would carry the clock from 41.968 past the deadline.
            long[] last = { 0, 11995, 17995, 23995, 29995, 35995, 41995, 47995 };
            expect("0w,11.995t,17.995t,23.995t,29.995t,35.995t,41.995t", new Fight { Turns = last, Frame = 33 }, "uninterrupted: the last turn opens the last round");
            var lost = new Fight { Turns = last, Frame = 33, To = 41990, EndsBetweenTicks = true };
            expect("0w,11.995t,17.995t,23.995t,29.995t,35.995t,41.968", lost, "interrupted: the last round opens before the clock moves on");
            Assertions.Equal(42001L, lost.Ended, "the next step of the clock ends the field without another attack");
            expect("0w,11.995t,17.995t,23.995t,29.995t,35.995t,41.968w", new Fight { Turns = new long[] { 0, 11995, 17995, 23995, 29995, 35995, 48000 }, Frame = 33, Announced = 41995, Until = 41990 },
                "the last turn is moved past the deadline instead");
            // Any delays, frames, or moments of entering or leaving the order, during a step of the clock or between ticks.
            foreach (long delay in new long[] { 0, 1500, 3000, 5000, 5900, 5995, 5999 })
                foreach (long drift in new long[] { 0, 1, 700, 2500 })
                    foreach (long from in new long[] { 0, 3300, 10000 })
                        foreach (long to in new long[] { 5000, 13400, 26000, 41990, 41999, 100000 })
                            foreach (long frame in new long[] { 17, 33, 100 })
                                foreach (bool between in new[] { false, true })
                                {
                                    var turns = new List<long>();
                                    for (long turn = 0, round = 0; turn < 60000; round++, turn += 6000 + (round == 1 ? delay : 0) + drift) turns.Add(turn);
                                    var fight = new Fight { Turns = turns.ToArray(), From = from, To = to, Frame = frame, EndsBetweenTicks = between };
                                    List<Opening> all = fight.Openings();
                                    Func<string> label = () => "delay " + delay + ", drift " + drift + ", in order " + from + "-" + to + (between ? " between ticks" : "") +
                                        ", frame " + frame + ": " + string.Join(",", all);
                                    if (all.Count != 7) Assertions.Equal(7, all.Count, label());
                                    if (fight.Ended < 42000 || fight.Ended >= 42000 + frame) Assertions.Equal(42000L, fight.Ended, "ends at the deadline, " + label());
                                    for (int n = 0; n < 7; n++)
                                    {
                                        long end = n * 6000 + 6000;
                                        if (all[n].At < n * 6000 - 250 || all[n].At >= end) Assertions.True(false, "own window, " + label());
                                        // Game time may open a waiting caster's round only when no turn is left in that window.
                                        if (n > 0 && all[n].State == TentacleCasterTurn.Waiting && turns.Any(turn => turn >= all[n].At && turn < end))
                                            Assertions.True(false, "never ahead of an available turn, " + label());
                                    }
                                }
        }

        internal static void HeldCreaturesUseOneHandAtATime()
        {
            Func<string, List<HeldAttack>> plan = text => text.Select(c => new HeldAttack
            {
                NeedsBothHands = c == '2', MainHand = c == 'm' || c == '2', OffHandWeapon = c == 'o'
            }).ToList();
            Func<string, string> keep = text => string.Join("", BlackTentaclesRules.OneHandedAttacks(plan(text)).Select(i => text[i]));
            Assertions.Equal("mm", keep("mm"), "iterative attacks with one weapon stay");
            Assertions.Equal("mm", keep("mmoo"), "the second weapon is dropped");
            Assertions.Equal("o", keep("o"), "a lone off-hand weapon is one hand");
            Assertions.Equal("", keep("22"), "a two-handed weapon is refused");
            Assertions.Equal("nn", keep("2nn"), "natural limbs still attack beside a useless two-handed weapon");
            Assertions.Equal("mnn", keep("mnn"), "natural attacks stay");
            Assertions.Equal("o", keep("2o"), "an off-hand weapon beside a two-handed one is the only hand left");
            Assertions.Equal(-1, BlackTentaclesRules.NextHeldAttack(plan("22"), 1), "grab after a two-handed strike");
            Assertions.Equal(-1, BlackTentaclesRules.NextHeldAttack(plan("mo"), 1), "completed primary still rules out the second weapon");
            Assertions.Equal(2, BlackTentaclesRules.NextHeldAttack(plan("mom"), 1), "retain the next iterative slot");
            Assertions.Equal(2, BlackTentaclesRules.NextHeldAttack(plan("mom"), 2), "never replay a committed strike");
            Assertions.Equal(1, BlackTentaclesRules.NextHeldAttack(plan("oo"), 1), "lone off-hand iterative remains legal");
            Assertions.Equal(2, BlackTentaclesRules.NextHeldAttack(plan("22n"), 1), "a limb after a skipped strike remains legal");
            var pistols = plan("momo");
            int empty = BlackTentaclesRules.NextHeldAttack(pistols, 1);
            Assertions.Equal(2, empty, "a grab after the first shot leaves the next scheduled primary");
            Assertions.Equal(-1, BlackTentaclesRules.NextHeldAttack(pistols, empty + 1), "skipping that empty pistol cannot select the loaded off hand");
            Assertions.Equal(4, BlackTentaclesRules.NextHeldAttack(plan("momon"), empty + 1), "a later natural attack keeps its own slot");

            // The next command starts from the attacks its weapons can actually make. A hold prevents
            // reloading even with spare cartridges. The previous command's primary no longer counts.
            var hands = pistols.Select(p => p.MainHand ? PlannedAttackHand.Primary : PlannedAttackHand.Secondary).ToList();
            var loaded = new HandResources(1, true, false, false);
            var spent = new HandResources(0, true, false, false);
            Func<HandResources, HandResources, string> fresh = (main, off) =>
            {
                var available = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, main, off, 2, false, default(OrdnanceBudget));
                return keep(string.Concat(available.Kept.Select(i => "momo"[i])));
            };
            Assertions.Equal("o", fresh(spent, loaded), "fresh off-hand shot after the paid primary");
            Assertions.Equal("m", fresh(loaded, loaded), "two usable pistols still require choosing one");
            Assertions.Equal("m", fresh(loaded, spent), "loaded main hand alone");
            Assertions.Equal("", fresh(spent, spent), "no reload while held");
            var mixed = FirearmUsePolicy.KeptUnwithheld(new[] { true, false, true });
            Assertions.Equal("o", keep(string.Concat(mixed.Select(i => "mom"[i]))), "restricted primary leaves the sword");
            Assertions.True(FirearmUsePolicy.WithholdsTwoWeaponPenalty(true, false, true), "lone sword pays no two-weapon penalty");
        }

        internal static void OneAttemptPerRoundWithoutActions()
        {
            // A fails at time zero. One second later the stronger B takes the hold over, then A is dispelled and C is cast.
            var world = new World();
            world.Creature("a", 15, "A");
            world.Creature("b", 15, "A");
            world.Add("A", 7, 7, 10);
            world.Step();
            var creatures = new Dictionary<string, Store> { { "a", new Store() }, { "b", new Store() } };
            long tried = world.Time;
            Func<string, bool> may = unit => TentacleAttempts.May(creatures[unit], world.Time, false);
            Assertions.True(world.Cast[0].Holds("a") && may("a"), "the first attempt is free to make");
            TentacleAttempts.Record(creatures["a"], tried);
            world.Add("B", 9, 9, 10);
            world.Place("a", "A", "B");
            world.Place("b", "A", "B");
            world.Step(1);
            Assertions.True(world.Cast[1].Holds("a") && !world.Cast[0].Holds("a"), "the stronger field holds now");
            Assertions.False(may("a"), "a new holder grants no second attempt");
            Assertions.True(may("b"), "each creature has its own attempts");
            world.End(world.Cast[0]);
            world.End(world.Cast[1]);
            world.Add("C", 9, 9, 10);
            world.Place("a", "C");
            world.Step(1);
            Assertions.True(world.Cast[2].Holds("a") && !may("a"), "nor does a new cast after a dispel");
            Assertions.True(TentacleAttempts.May(creatures["a"], world.Time, true), "in combat the action cost decides");
            TentacleAttempts.Forget(creatures["a"], tried + 6 * Second - 1);
            Assertions.False(TentacleAttempts.May(creatures["a"], tried + 6 * Second - 1, false), "not twice in six seconds");
            Assertions.True(TentacleAttempts.May(creatures["a"], tried + 6 * Second, false), "again after exactly six seconds");
            TentacleAttempts.Forget(creatures["a"], tried + 6 * Second);
            Assertions.False(creatures["a"].Has(TentacleField.Prefix + "tried.low") || creatures["a"].Has(TentacleField.Prefix + "tried.high"), "nothing stays behind");
        }

        internal static void DismissalTakesThePointedField()
        {
            const string original = "CallOfTheWild.DismissSpells.ContextActionDismissSpell";
            const string expanded = "CowWithHatsCustomSpellsMod.ExpandedContextActionDismissSpell";
            Assertions.True(BlackTentaclesRules.RecognizesDismissal(original, null), "stock Dismiss Spell");
            Assertions.True(BlackTentaclesRules.RecognizesDismissal(expanded, original), "domination extension delegates area dismissal");
            Assertions.False(BlackTentaclesRules.RecognizesDismissal(expanded, "Unrelated"), "different base behavior");
            Assertions.False(BlackTentaclesRules.RecognizesDismissal("UnknownOverride", original), "unknown selection behavior");
            Assertions.False(BlackTentaclesRules.RecognizesDismissal(null, null), "no compatible action");

            Func<string, double, double, long, DismissalCandidate> field = (id, x, distance, end) =>
                new DismissalCandidate { Id = id, X = x, Distance = distance, Deadline = end };
            // Pointing a little east of the centre unless a case says otherwise: the first slice.
            Func<DismissalCandidate[], double, double, string> at = (all, pointX, pointZ) =>
            {
                DismissalCandidate forward = BlackTentaclesRules.ChooseDismissal(all, pointX, pointZ);
                string place = forward.Id + " " + forward.Place + "/" + forward.Sharing;
                DismissalCandidate backward = BlackTentaclesRules.ChooseDismissal(all.Reverse(), pointX, pointZ);
                Assertions.Equal(place, backward.Id + " " + backward.Place + "/" + backward.Sharing, "the order of the fields does not matter");
                return place;
            };
            Assertions.True(BlackTentaclesRules.ChooseDismissal(new DismissalCandidate[0], 0, 0) == null, "pointing outside chooses nothing");
            Assertions.Equal("near 1/1", at(new[] { field("near", 0, 1, 90), field("far", 5, 4, 10) }, 1, 0.1), "the nearest centre wins, whenever it ends");
            Assertions.Equal("late 1/1", at(new[] { field("late", 0, 1.0, 90), field("early", 0.6, 1.2, 10) }, 1, 0.1), "centres that can be told apart are told apart");
            DismissalCandidate beside = field("early", 0, 1.2, 10);
            beside.Z = 0.6;
            Assertions.Equal("late 1/1", at(new[] { field("late", 0, 1.0, 90), beside }, 1, 0.1), "in either direction");
            // Two fields on one spot: each can be chosen, whichever ends first, by pointing to its side of the common centre.
            DismissalCandidate[] twins = { field("late", 0, 2, 90), field("early", 0, 2, 10) };
            Assertions.Equal("early 1/2", at(twins, 0.3, 2), "one side is the one that ends first");
            Assertions.Equal("late 2/2", at(twins, 0.3, -2), "the other side is the other one");
            Assertions.Equal("early 1/2", at(twins, 0, 0), "the exact centre is no gap");
            DismissalCandidate[] close = { field("late", 0, 2, 90), field("early", 0.4, 2, 10) };
            Assertions.Equal("early 1/2|late 2/2", at(close, 0.2, 2) + "|" + at(close, 0.2, -2), "nearly the same spot counts as the same");
            DismissalCandidate[] three = { field("c", 0, 2, 30), field("a", 0, 2, 10), field("b", 0, 2, 20) };
            string around = string.Join(" ", Enumerable.Range(0, 12).Select(i => at(three, 3 * Math.Cos((i + 0.5) * Math.PI / 6), 3 * Math.Sin((i + 0.5) * Math.PI / 6)).Substring(0, 1)));
            Assertions.Equal("a a a a b b b b c c c c", around, "going around the centre once reaches every one, in the order in which they end");
            Assertions.Equal("a 1/2|b 2/2", at(new[] { field("b", 0, 1, 10), field("a", 0, 1, 10) }, 1, 1) + "|" + at(new[] { field("b", 0, 1, 10), field("a", 0, 1, 10) }, 1, -1), "a complete tie is stable");
            // The mark over the chosen field stays readable: it moves above every nameplate that would cover it.
            Func<double, double, double, double, ScreenBox> box = (left, right, bottom, top) => new ScreenBox { Left = left, Right = right, Bottom = bottom, Top = top };
            ScreenBox label = box(0.4, 0.6, 0.5, 0.6);
            Func<ScreenBox[], double> free = plates =>
            {
                double bottom = BlackTentaclesRules.FreeHeight(label, plates, 0.97);
                Assertions.Equal(bottom, BlackTentaclesRules.FreeHeight(label, plates.Reverse(), 0.97), "the order of the creatures does not matter");
                return bottom;
            };
            Assertions.Equal(0.5, free(new ScreenBox[0]), "nobody is in the way");
            Assertions.Equal(0.5, free(new[] { box(0.1, 0.4, 0.5, 0.6), box(0.4, 0.6, 0.6, 0.7), box(0.4, 0.6, 0.3, 0.5) }), "beside, above and below are not in the way");
            Assertions.Equal(0.58, free(new[] { box(0.45, 0.55, 0.48, 0.58) }), "one nameplate is cleared");
            Assertions.Equal(0.74, free(new[] { box(0.45, 0.55, 0.48, 0.58), box(0.55, 0.7, 0.64, 0.74) }), "also one that only the raised label meets");
            Assertions.Equal(0.58, free(new[] { box(0.45, 0.55, 0.48, 0.58), box(0.55, 0.7, 0.69, 0.74) }), "a gap that is wide enough is used");
            Assertions.Equal(0.5, free(Enumerable.Range(0, 9).Select(k => box(0.45, 0.55, 0.48 + k * 0.06, 0.55 + k * 0.06)).ToArray()), "a crowd up to the edge of the screen leaves it in place");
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

        internal static void SurvivingFieldWaitsForItsOwnRoundAfterExpiry()
        {
            var world = new World();
            TentacleField first = world.Add("A", 9, 9, Enumerable.Repeat(10, 9).ToArray());
            world.Creature("target", 22, "A");
            world.Step();
            for (int round = 1; round < 9; round++) world.Step(6);
            world.Step(1);
            // At 49 s, B rolls for its own residents but cannot take this target from A.
            TentacleField survivor = world.Add("B", 7, 7, 20, 9, 10);
            world.Place("target", "A", "B");
            world.Step();
            Assertions.True(first.Holds("target") && !survivor.Holds("target"), "the later field is suppressed");
            Assertions.Equal(9, world.Checks("target"), "only the nine governing rounds checked");
            Assertions.Equal(9, world.Hits("target"), "only those nine successes dealt damage");

            world.Step(5); // 54 s, exactly A's deadline
            world.Step();
            Assertions.True(world.Ended(first) && !world.Ended(survivor), "only the original field ends");
            Assertions.Equal(0, world.Restraints.Count, "no hidden hold passes to the survivor");
            Assertions.Equal(9, world.Checks("target"), "expiry cannot reuse B's natural 20");
            Assertions.Equal(9, world.Hits("target"), "no expiry damage");

            world.Step(1); // 55 s, B's next round. 9 + 12 misses by one.
            Assertions.Equal(10, world.Checks("target"), "the survivor keeps its own schedule");
            Assertions.False(survivor.Holds("target"), "B does not inherit the maintenance bonus");
            Assertions.Equal(9, world.Hits("target"), "the failed catch deals nothing");
            world.Step(6);
            Assertions.True(survivor.Holds("target"), "10 + 12 catches on the next pulse");
            Assertions.Equal(10, world.Hits("target"), "one hit from the survivor");
        }

        internal static void ImmunityRemovalAndDeathLeaveNothingBehind()
        {
            var first = new TentacleTerrainRefusals();
            var other = new TentacleTerrainRefusals();
            int applications = 0;
            for (int tick = 0; tick < 240; tick++)
            {
                if (first.AlreadyRefused("manticore", 0)) continue;
                applications++;
                first.Refused("manticore", 0);
            }
            Assertions.Equal(1, applications, "a rejected terrain buff must not flood the log");
            Assertions.False(other.AlreadyRefused("manticore", 0), "a second field has its own attempt");
            Assertions.False(first.AlreadyRefused("ally", 0), "another resident is independent");
            Assertions.False(first.AlreadyRefused("manticore", 1), "retry an unexplained rejection next round");
            first.Forget("manticore");
            Assertions.False(first.AlreadyRefused("manticore", 0), "leaving and returning starts a new visit");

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
            // Light measured in the game: the dim hall, the sunlit slope, and the moonlit room that painted the skin blue.
            float keep, dim;
            foreach (float[] plain in new[] { new[] { 0.899f, 0.393f, 0.22f }, new[] { 0.832f, 0.789f, 0.5f }, new[] { 1f, 1f, 1f }, new[] { 0f, 0f, 0f } })
            {
                TentaclePose.RoomLight(plain[0], plain[1], plain[2], out keep, out dim);
                Assertions.True(keep == 1 && dim == 1, "warm, neutral and missing light is taken as it is");
            }
            TentaclePose.RoomLight(2.955f, 5.796f, 11.922f, out keep, out dim);
            Assertions.True(keep == 0 && Math.Abs(dim * TentaclePose.Luminance(2.955f, 5.796f, 11.922f) - 1.5f) < 0.001f, "strong blue light loses its colour and is dimmed");
            TentaclePose.RoomLight(0.7f, 0.8f, 1f, out keep, out dim);
            Assertions.True(keep > 0.4f && keep < 0.6f && dim == 1, "slightly blue light keeps part of its colour and all its strength");
            Assertions.Equal(0f, TentaclePose.WrapShare(0, 0), "an open grip is the searching pose");
            Assertions.Equal(1f, TentaclePose.WrapShare(1, 1), "a closed grip is fully wrapped");
            Assertions.True(TentaclePose.WrapShare(0.5f, 0) > TentaclePose.WrapShare(0.5f, 1), "the base leads and the tip follows");
        }
    }
}
