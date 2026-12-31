using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.BlackTentacles;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The encounter pass works in reused lists. It has to decide exactly what the pass with fresh lists decided.</summary>
    internal static partial class BlackTentaclesTests
    {
        /// <summary>The pass as released in 0.0.221, with new lists for every creature. The steps it calls are the product's own.</summary>
        private static void ReferenceStep(ITentacleWorld world)
        {
            IReadOnlyList<string> creatures = world.Creatures;
            var live = new List<TentacleField>();
            foreach (TentacleField field in world.Fields)
            {
                if (!world.Ended(field) && world.TakeRestored(field)) TentacleEncounter.SkipMissedRounds(world, field);
                if (!world.Ended(field) && TentacleEncounter.Expired(world, field)) world.End(field);
                if (world.Ended(field)) TentacleEncounter.ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
                else live.Add(field);
            }
            if (live.Count == 0) return;
            live.Sort(TentacleField.Precedence);
            var present = new Dictionary<string, List<TentacleField>>(StringComparer.Ordinal);
            foreach (string unit in creatures)
            {
                var inside = new List<TentacleField>();
                foreach (TentacleField field in live)
                {
                    bool? contains = world.Inside(field, unit);
                    if (!contains.HasValue) { inside = null; break; }
                    if (contains.Value) inside.Add(field);
                }
                if (inside == null) continue;
                present[unit] = inside;
                foreach (TentacleField field in live)
                {
                    if (field.Holds(unit) && !world.Restrained(field, unit)) field.EndHold(unit);
                    if (inside.Contains(field)) continue;
                    field.Leave(unit);
                    if (field.Holds(unit)) TentacleEncounter.Release(world, field, unit, world.Alive(unit) ? TentacleRelease.Departed : TentacleRelease.VictimLost);
                }
            }
            var opened = new HashSet<TentacleField>();
            foreach (TentacleField field in live) if (TentacleEncounter.OpenRoundIfDue(world, field)) opened.Add(field);
            foreach (string unit in creatures)
            {
                List<TentacleField> inside;
                if (!present.TryGetValue(unit, out inside)) continue;
                inside.RemoveAll(world.Ended);
                if (inside.Count == 0) continue;
                TentacleField governing = inside[0];
                bool attack = opened.Contains(governing);
                foreach (TentacleField field in inside)
                {
                    if (field.IsResident(unit)) continue;
                    field.Enter(unit);
                    if (ReferenceEquals(field, governing)) attack = true;
                }
                if (attack && world.Alive(unit)) TentacleEncounter.Resolve(world, live, governing, unit);
            }
            foreach (TentacleField field in live)
                if (world.Ended(field)) TentacleEncounter.ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
        }

        // One random story: casts, overlaps, walking in and out, views still loading, immunity, effects lost to other causes, deaths,
        // fields that end in the middle of the damage, time skips, a turn order that comes and goes, and restored fields.
        private static World Story(int seed, Action<ITentacleWorld> step, int[] seen)
        {
            var random = new Random(seed);
            var world = new World();
            string[] units = Enumerable.Range(0, 6).Select(i => "u" + i).ToArray();
            foreach (string unit in units) world.Defense[unit] = random.Next(12, 34);
            for (int i = 0; i < 4000; i++) world.Dice.Enqueue(random.Next(1, 21));
            var events = new Random(seed ^ 0x5a5a);
            world.OnDamage = unit =>
            {
                int what = events.Next(20);
                if (what == 0) { world.Dead.Add(unit); seen[0]++; }
                else if (what == 1) { world.Finished.Add(world.Cast[events.Next(world.Cast.Count)].Id); seen[1]++; }
                else if (what == 2) { world.Place(units[events.Next(units.Length)]); seen[2]++; }
            };
            for (int tick = 0; tick < 60; tick++)
            {
                if (world.Cast.Count < 4 && random.Next(8) == 0)
                {
                    string id = "f" + world.Cast.Count;
                    world.Stores[id] = new Store();
                    var field = new TentacleField(id, world.Stores[id]);
                    field.Start(random.Next(7, 10), world.Time, random.Next(1, 9));
                    world.Cast.Add(field);
                }
                string mover = units[random.Next(units.Length)];
                world.Place(mover, world.Cast.Where(field => random.Next(2) == 0).Select(field => field.Id).ToArray());
                foreach (HashSet<string> set in new[] { world.Unknown, world.Immune, world.Unrestrainable })
                    if (random.Next(10) == 0) { string unit = units[random.Next(units.Length)]; if (!set.Remove(unit)) set.Add(unit); }
                if (random.Next(12) == 0 && world.Restraints.Count != 0) { world.Restraints.Remove(world.Restraints.OrderBy(value => value).First()); seen[3]++; }
                if (random.Next(25) == 0 && world.Cast.Count != 0) world.Finished.Add(world.Cast[random.Next(world.Cast.Count)].Id);
                if (random.Next(20) == 0 && world.Cast.Count != 0) world.Restored.Add(world.Cast[random.Next(world.Cast.Count)].Id);
                world.Turn = (TentacleCasterTurn)random.Next(3);
                world.Expected = world.Time + random.Next(0, 9) * Second;
                world.Time += random.Next(15) == 0 ? random.Next(6, 30) * Second : random.Next(1, 40) * Second / 10;
                if (random.Next(3) == 0 && TentacleEncounter.BeforeTimeAdvances(new Redirect(world, step))) { seen[4]++; continue; }
                step(world);
            }
            return world;
        }

        // BeforeTimeAdvances runs the product's own pass. Here it only reports whether one was due, and the pass under test runs.
        private sealed class Redirect : ITentacleWorld
        {
            private readonly World _world;
            private readonly Action<ITentacleWorld> _step;
            private bool _done;
            internal Redirect(World world, Action<ITentacleWorld> step) { _world = world; _step = step; }
            // The pass begins by asking for the creatures. Run the one under test instead and leave nothing for the other.
            public IReadOnlyList<string> Creatures { get { if (!_done) { _done = true; _step(_world); } return new string[0]; } }
            public IReadOnlyList<TentacleField> Fields { get { return _done ? new List<TentacleField>() : _world.Cast; } }
            public long Now { get { return _world.Now; } }
            public bool Ended(TentacleField field) { return _world.Ended(field); }
            public void End(TentacleField field) { throw new InvalidOperationException("unexpected"); }
            public bool TakeRestored(TentacleField field) { throw new InvalidOperationException("unexpected"); }
            public TentacleCasterTurn CasterTurn(TentacleField field, out long expected) { return _world.CasterTurn(field, out expected); }
            public bool? Inside(TentacleField field, string unit) { throw new InvalidOperationException("unexpected"); }
            public int RollD20() { throw new InvalidOperationException("unexpected"); }
            public bool Check(TentacleField field, string unit, int die, bool maintaining) { throw new InvalidOperationException("unexpected"); }
            public bool Restrained(TentacleField field, string unit) { throw new InvalidOperationException("unexpected"); }
            public bool Grab(TentacleField field, string unit, int generation) { throw new InvalidOperationException("unexpected"); }
            public void Tighten(TentacleField field, string unit) { throw new InvalidOperationException("unexpected"); }
            public void Release(TentacleField field, string unit, TentacleRelease reason) { throw new InvalidOperationException("unexpected"); }
            public void Damage(TentacleField field, string unit) { throw new InvalidOperationException("unexpected"); }
            public bool Alive(string unit) { throw new InvalidOperationException("unexpected"); }
        }

        private static string State(World world)
        {
            return string.Join("\n", world.Log) + "\nrolls=" + world.Rolls + "\n" + string.Join("\n", world.Stores.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key + ":" + string.Join(",", pair.Value.Values.OrderBy(value => value.Key, StringComparer.Ordinal).Select(value => value.Key + "=" + value.Value))));
        }

        internal static void ReusedListsDecideTheSame()
        {
            int[] seen = new int[5], ignored = new int[5];
            int attacks = 0;
            for (int seed = 1; seed <= 1500; seed++)
            {
                World expected = Story(seed, ReferenceStep, ignored), actual = Story(seed, TentacleEncounter.Step, seen);
                Assertions.Equal(State(expected), State(actual), "story " + seed);
                attacks += actual.Log.Count(value => value.StartsWith("damage:", StringComparison.Ordinal));
            }
            Assertions.True(attacks > 1000 && seen.All(count => count > 50), "the stories contain deaths, fields ending in the damage, moves, lost restraints and lost turns: " +
                attacks + "/" + string.Join("/", seen));
        }

        // One field catches three creatures in the round it opens. The damage to the first runs a whole pass of its own.
        private static World Nested(Action<ITentacleWorld> step, Action<World> meanwhile)
        {
            var world = new World();
            world.Add("f", 9, 9, 15, 16, 17, 18);
            foreach (string unit in new[] { "a", "b", "c" }) world.Creature(unit, 15, "f");
            int depth = 0;
            world.OnDamage = unit => { if (unit == "a" && depth++ == 0) meanwhile(world); };
            step(world);
            return world;
        }

        private static string Trace(string unit) { return "check:f/" + unit + ",grab:f/" + unit + ",damage:f/" + unit; }

        internal static void PassWithinAPassKeepsItsOwnLists()
        {
            // Released in 0.0.221: the inner pass catches b and c as they enter, and the outer one, which had opened the round,
            // checks and hurts them again. One pulse is one check of each creature, whoever makes it.
            World released = Nested(ReferenceStep, ReferenceStep);
            Assertions.Equal(Trace("a") + "," + Trace("b") + "," + Trace("c") + ",check:f/b,tighten:f/b,damage:f/b,check:f/c,tighten:f/c,damage:f/c",
                string.Join(",", released.Log), "the released pass");

            World world = Nested(TentacleEncounter.Step, TentacleEncounter.Step);
            Assertions.Equal(Trace("a") + "," + Trace("b") + "," + Trace("c"), string.Join(",", world.Log), "each is checked, caught and hurt once, in order");
            foreach (string unit in new[] { "a", "b", "c" })
            {
                Assertions.True(world.Cast[0].Holds(unit), unit + " is held");
                Assertions.Equal(1, world.Checks(unit), unit + " checks");
                Assertions.Equal(1, world.Hits(unit), unit + " hits");
            }
            Assertions.Equal(1, world.Rolls, "one die for the round");
            Assertions.Equal(15, world.Cast[0].Die, "shared by all");

            // The next pulse checks everyone again, once.
            world.OnDamage = unit => { };
            world.Log.Clear();
            world.Step(6);
            foreach (string unit in new[] { "a", "b", "c" }) Assertions.Equal(1, world.Checks(unit), unit + " in the next round");
        }

        internal static void PassWithinAPassKeepsEveryOwnOpportunity()
        {
            // Out and in again between two inner passes: an entry of its own, which the outer pass resolves.
            World again = Nested(TentacleEncounter.Step, world =>
            {
                world.Step();
                world.Place("b");
                world.Step();
                world.Place("b", "f");
            });
            Assertions.Equal(2, again.Checks("b"), "a true re-entry is checked");
            Assertions.Equal(1, again.Checks("c"), "the others are not");
            Assertions.Equal(1, again.Log.Count(value => value == "release.Departed:f/b"), "it had left");

            // The inner pass opens the next round. Each creature gets that round's check once, and nobody two in it.
            World later = Nested(TentacleEncounter.Step, world => world.Step(6));
            Assertions.Equal(2, later.Rolls, "two rounds, two dice");
            Assertions.Equal(1, later.Cast[0].Round, "the second round");
            Assertions.Equal(2, later.Checks("a"), "a in both rounds");
            Assertions.Equal(1, later.Checks("b"), "b in the round that is open now");
            Assertions.Equal(1, later.Checks("c"), "c in the round that is open now");

            // Another field is another opportunity: the first one ends after its inner check, and the second has its round open.
            var two = new World();
            two.Add("f", 9, 9, 15);
            two.Add("g", 8, 9, 16);
            two.Creature("a", 15, "f");
            two.Creature("b", 15, "f", "g");
            int depth = 0;
            two.OnDamage = unit => { if (unit == "a" && depth++ == 0) { two.Step(); two.Finished.Add("f"); } };
            two.Step();
            Assertions.Equal("check:f/a,grab:f/a,damage:f/a,check:f/b,grab:f/b,damage:f/b,check:g/b,grab:g/b,damage:g/b",
                string.Join(",", two.Log.Where(value => !value.StartsWith("release", StringComparison.Ordinal))), "one check by each field");

            // A round held for the caster's turn, which is lost through the damage of an entry just before time moves on.
            foreach (Action<ITentacleWorld> step in new Action<ITentacleWorld>[] { ReferenceStep, TentacleEncounter.Step })
            {
                var held = new World();
                held.Add("f", 9, 9, 15, 16);
                held.Creature("a", 15);
                held.Creature("b", 15, "f");
                step(held);
                held.Turn = TentacleCasterTurn.Waiting;
                held.Expected = held.Time + 8 * Second;
                held.Time += 7 * Second;
                step(held);
                Assertions.True(held.Cast[0].Withheld, "the round waits for the turn");
                held.Log.Clear();
                held.Place("a", "f");
                bool opened = false;
                int entries = 0;
                held.OnDamage = unit =>
                {
                    if (unit != "a" || entries++ != 0) return;
                    held.Turn = TentacleCasterTurn.NoInitiative;
                    opened = TentacleEncounter.BeforeTimeAdvances(held);
                };
                step(held);
                Assertions.True(opened, "the lost turn's round is opened in time");
                Assertions.Equal(2, held.Checks("a"), "the entry and the round");
                Assertions.Equal(1, held.Checks("b"), "the round");
                Assertions.Equal(2, held.Rolls, "one die for each round");
            }
        }

        /// <summary>Who is where is asked again after a pass inside this one. What it found out is not acted on twice, nor on old positions.</summary>
        internal static void PassWithinAPassSeesWhoHasLeft()
        {
            // Caught by one inner pass, gone at the next, and not back. The outer pass still has b in its list.
            Action<World> leave = world => { world.Step(); world.Place("b"); world.Step(); };
            World gone = Nested(TentacleEncounter.Step, leave);
            Assertions.Equal(1, gone.Checks("b"), "one check: " + string.Join(",", gone.Log));
            Assertions.Equal(1, gone.Hits("b"), "one hit");
            Assertions.Equal(1, gone.Log.Count(value => value.StartsWith("release.", StringComparison.Ordinal)), "one release");
            Assertions.Equal(1, gone.Log.Count(value => value == "release.Departed:f/b"), "because it left");
            Assertions.False(gone.Cast[0].IsResident("b") || gone.Cast[0].Holds("b") || gone.Restraints.Contains("f/b"), "nothing of it stays");
            Assertions.Equal(1, gone.Checks("c"), "the one after it is checked once");
            Assertions.True(gone.Cast[0].Holds("c"), "and is held");

            // The released pass has the same fault. It is not new with the reused lists.
            World released = Nested(ReferenceStep, world => { ReferenceStep(world); world.Place("b"); ReferenceStep(world); });
            Assertions.Equal(2, released.Checks("b"), "v0.0.221 checks it again");
            Assertions.True(released.Cast[0].Holds("b"), "and holds it outside the field");

            // It leaves after the last inner pass. Nobody has released it yet, so the next ordinary pass does.
            World late = Nested(TentacleEncounter.Step, world => { world.Step(); world.Place("b"); });
            Assertions.Equal(1, late.Checks("b"), "no second check");
            Assertions.True(late.Cast[0].Holds("b"), "still held at the end of the outer pass");
            late.OnDamage = unit => { };
            late.Step(0.1);
            Assertions.Equal(1, late.Log.Count(value => value == "release.Departed:f/b"), "released by the next pass");
            Assertions.False(late.Cast[0].IsResident("b") || late.Cast[0].Holds("b"), "and gone");

            // Its place cannot be told at the moment. That is neither inside nor outside, so nothing is done to it.
            World unknown = Nested(TentacleEncounter.Step, world => { world.Step(); world.Unknown.Add("b"); });
            Assertions.Equal(1, unknown.Checks("b"), "no second check");
            Assertions.True(unknown.Cast[0].IsResident("b") && unknown.Cast[0].Holds("b"), "it keeps its place and its hold");
            World unseen = Nested(TentacleEncounter.Step, world => { world.Unknown.Add("b"); world.Step(); });
            Assertions.Equal(0, unseen.Checks("b"), "no check of a creature that nobody can place");
            Assertions.False(unseen.Cast[0].IsResident("b"), "and no entry");
            unseen.OnDamage = unit => { };
            unseen.Unknown.Clear();
            unseen.Step(0.1);
            Assertions.Equal(1, unseen.Checks("b"), "its entry comes when it can be placed again");

            // It has moved on into a stronger field, which has made its check of the entry. One governing field, one check.
            var two = new World();
            two.Add("strong", 9, 9, 15, 16);
            two.Add("weak", 7, 9, 15, 16);
            two.Creature("a", 15, "weak");
            two.Creature("b", 15, "weak");
            int depth = 0;
            two.OnDamage = unit => { if (unit == "a" && depth++ == 0) { two.Place("b", "strong", "weak"); two.Step(); } };
            two.Step();
            Assertions.Equal(1, two.Checks("b"), "one check: " + string.Join(",", two.Log));
            Assertions.True(two.Log.Contains("check:strong/b") && two.Cast.Single(field => field.Id == "strong").Holds("b"), "by the field that governs now");

            // Moved to another field that the outer pass knows: the pulse of the field it left is not made up there.
            var other = new World();
            other.Add("f", 9, 9, 15);
            other.Add("g", 8, 9, 16);
            other.Creature("a", 15, "f");
            other.Creature("b", 15, "f");
            depth = 0;
            other.OnDamage = unit => { if (unit == "a" && depth++ == 0) { other.Place("b", "g"); other.Step(); } };
            other.Step();
            Assertions.Equal("check:g/b", string.Join(",", other.Log.Where(value => value.StartsWith("check:", StringComparison.Ordinal) && value.EndsWith("/b", StringComparison.Ordinal))), "the entry there, once");
        }

        internal static void AFailedPassLeavesNothingBehind()
        {
            foreach (bool inner in new[] { false, true })
            {
                bool failed = false;
                try { Nested(TentacleEncounter.Step, world => { if (inner) world.OnDamage = unit => { throw new InvalidOperationException("probe"); }; world.Step(); if (!inner) throw new InvalidOperationException("probe"); }); }
                catch (InvalidOperationException) { failed = true; }
                Assertions.True(failed, "the failure reaches the caller");
                World after = Nested(TentacleEncounter.Step, TentacleEncounter.Step);
                Assertions.Equal(Trace("a") + "," + Trace("b") + "," + Trace("c"), string.Join(",", after.Log), "the next encounter is not affected");
            }

            // A failure in the middle leaves nothing for the next pass.
            var broken = new World();
            broken.Add("g", 9, 9, 20, 20);
            broken.Creature("x", 15, "g");
            broken.Creature("y", 15, "g");
            broken.OnDamage = unit => { throw new InvalidOperationException("probe"); };
            bool thrown = false;
            try { broken.Step(); }
            catch (InvalidOperationException) { thrown = true; }
            Assertions.True(thrown, "the failure reaches the caller");
            var next = new World();
            next.Add("h", 9, 9, 20);
            next.Creature("z", 15, "h");
            next.Step();
            Assertions.Equal("check:h/z,grab:h/z,damage:h/z", string.Join(",", next.Log), "only its own field and creature");
        }

        // A world whose answers cost nothing, so that only the pass itself allocates.
        private sealed class QuietWorld : ITentacleWorld
        {
            internal readonly List<TentacleField> Cast = new List<TentacleField>();
            internal readonly List<string> Units = new List<string>();
            internal long Time = 1000 * Second;
            internal int Inhabitants;
            public long Now { get { return Time; } }
            public IReadOnlyList<TentacleField> Fields { get { return Cast; } }
            public IReadOnlyList<string> Creatures { get { return Units; } }
            public bool Ended(TentacleField field) { return false; }
            public void End(TentacleField field) { }
            public bool TakeRestored(TentacleField field) { return false; }
            public TentacleCasterTurn CasterTurn(TentacleField field, out long expected) { expected = long.MaxValue; return TentacleCasterTurn.NoInitiative; }
            public bool? Inside(TentacleField field, string unit) { return unit[1] - '0' < Inhabitants; }
            public int RollD20() { return 20; }
            public bool Check(TentacleField field, string unit, int die, bool maintaining) { return true; }
            public bool Restrained(TentacleField field, string unit) { return true; }
            public bool Grab(TentacleField field, string unit, int generation) { return true; }
            public void Tighten(TentacleField field, string unit) { }
            public void Release(TentacleField field, string unit, TentacleRelease reason) { }
            public void Damage(TentacleField field, string unit) { }
            public bool Alive(string unit) { return true; }
        }

        internal static void ASteadyFieldAllocatesNothingPerPass()
        {
            var world = new QuietWorld { Inhabitants = 3 };
            for (int i = 0; i < 80; i++) world.Units.Add("u" + (char)('0' + i % 10) + "-" + Guid.NewGuid().ToString("N"));
            for (int i = 0; i < 3; i++)
            {
                var field = new TentacleField("f" + i, new Store());
                field.Start(7 + i, world.Time, 9);
                world.Cast.Add(field);
            }
            const int passes = 2000;
            for (int i = 0; i < 50; i++) TentacleEncounter.Step(world);
            AppDomain.MonitoringIsEnabled = true;
            long before = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
            for (int i = 0; i < passes; i++) TentacleEncounter.Step(world);
            long perPass = (AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - before) / passes;
            Assertions.True(perPass < 64, "80 creatures and three fields: " + perPass + " bytes a pass");
        }

        internal static void OwnWorkDoesNotKeepFramesSlow()
        {
            Assertions.True(TentacleFrameLoad.TakeTurns(0.024f, 0), "a fast frame shares the limbs");
            Assertions.False(TentacleFrameLoad.TakeTurns(0.026f, 0), "a slow frame draws all of them");
            Assertions.True(TentacleFrameLoad.TakeTurns(0.026f, 0.002f), "unless drawing all of them is what made it slow");
            Assertions.False(TentacleFrameLoad.TakeTurns(0.040f, 0.002f), "a frame that is slow anyway still draws all of them");
            var load = new TentacleFrameLoad();
            load.Add(10, 0.001f);
            load.Add(10, 0.002f);
            Assertions.Equal(0f, load.Before(10), "not yet part of a measured frame");
            Assertions.Equal(0.003f, load.Before(11), "every field of the frame before");
            Assertions.Equal(0.003f, load.Before(11), "the same for every field of this frame");
            Assertions.Equal(0f, load.Before(12), "nothing was drawn in between");
            load.Add(12, 0.005f);
            Assertions.Equal(0f, load.Before(20), "an older frame says nothing about this one");
        }
    }
}
