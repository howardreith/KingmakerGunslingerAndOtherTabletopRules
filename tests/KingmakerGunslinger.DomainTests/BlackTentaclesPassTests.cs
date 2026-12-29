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

        internal static void PassWithinAPassKeepsItsOwnLists()
        {
            var world = new World();
            world.Add("f", 9, 9, 20, 20, 20, 20);
            foreach (string unit in new[] { "a", "b", "c" }) world.Creature(unit, 15, "f");
            int depth = 0;
            world.OnDamage = unit =>
            {
                if (unit != "a" || depth++ != 0) return;
                // Death effects run a whole pass while the outer one still has b and c to resolve.
                world.Step();
            };
            world.Step();
            foreach (string unit in new[] { "a", "b", "c" })
            {
                Assertions.True(world.Cast[0].Holds(unit), unit + " is held");
                Assertions.Equal(unit == "a" ? 1 : world.Checks(unit), world.Checks(unit), unit + " checks");
            }
            Assertions.Equal(1, world.Hits("a"), "the first is hit once");
            Assertions.Equal(1, world.Rolls, "one die for the round");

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
