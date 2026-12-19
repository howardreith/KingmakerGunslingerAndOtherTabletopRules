using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    internal enum TentacleRelease { Escaped, MaintenanceFailed, Departed, Superseded, FieldEnded, VictimLost }

    /// <summary>How this field's caster stands in the current turn order.</summary>
    internal enum TentacleCasterTurn { NoInitiative, Waiting, Acting }

    /// <summary>What the encounter needs from the game. The native adapter implements it; the domain tests script it.</summary>
    internal interface ITentacleWorld
    {
        long Now { get; }
        /// <summary>Every started field in the loaded area, including ones that ended this tick, in any order.</summary>
        IReadOnlyList<TentacleField> Fields { get; }
        IReadOnlyList<string> Creatures { get; }
        bool Ended(TentacleField field);
        void End(TentacleField field);
        /// <summary>True on the first sight of a field that was restored rather than cast in this session.</summary>
        bool TakeRestored(TentacleField field);
        /// <summary>
        /// The caster's standing, and while waiting the exact game time the engine's clock will show when that turn begins
        /// (it stops there). The window's end is compared with it as it is, so it must not be an approximation.
        /// </summary>
        TentacleCasterTurn CasterTurn(TentacleField field, out long expectedTurn);
        /// <summary>Living, reachable and inside. Null while the engine cannot answer yet (a view still being rebuilt).</summary>
        bool? Inside(TentacleField field, string unit);
        int RollD20();
        /// <summary>Compares the shared die with the creature's current defense; immunity and automatic failure come first.</summary>
        bool Check(TentacleField field, string unit, int die, bool maintaining);
        /// <summary>Whether the victim still carries this field's restraint.</summary>
        bool Restrained(TentacleField field, string unit);
        /// <summary>Applies the restraint. False when the engine refuses it, which makes the grapple invalid.</summary>
        bool Grab(TentacleField field, string unit, int generation);
        void Tighten(TentacleField field, string unit);
        void Release(TentacleField field, string unit, TentacleRelease reason);
        void Damage(TentacleField field, string unit);
        bool Alive(string unit);
    }

    /// <summary>
    /// One pass over every Black Tentacles field, run once after the engine has updated all areas. Because the pass reads
    /// every field's membership before it decides anything, the order in which the engine ticked the areas cannot matter.
    /// Order: endings, departures, new rounds, then at most one check per creature by its governing field.
    /// </summary>
    internal static class TentacleEncounter
    {
        /// <summary>A caster's turn may begin a moment before its window (float cooldowns). Only a turn gets this allowance.</summary>
        internal static readonly long TurnSlackTicks = TimeSpan.FromMilliseconds(250).Ticks;

        internal static void Step(ITentacleWorld world)
        {
            if (world == null) throw new ArgumentNullException("world");
            IReadOnlyList<string> creatures = world.Creatures;
            var live = new List<TentacleField>();
            foreach (TentacleField field in world.Fields)
            {
                if (!world.Ended(field) && world.TakeRestored(field)) SkipMissedRounds(world, field);
                if (!world.Ended(field) && Expired(world, field)) world.End(field);
                if (world.Ended(field)) ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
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
                    // Removed by something else (the engine, another effect): the restraint is gone, so the hold is.
                    if (field.Holds(unit) && !world.Restrained(field, unit)) field.EndHold(unit);
                    if (inside.Contains(field)) continue;
                    field.Leave(unit);
                    if (field.Holds(unit)) Release(world, field, unit, world.Alive(unit) ? TentacleRelease.Departed : TentacleRelease.VictimLost);
                }
            }

            var opened = new HashSet<TentacleField>();
            foreach (TentacleField field in live) if (OpenRoundIfDue(world, field)) opened.Add(field);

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
                if (attack && world.Alive(unit)) Resolve(world, live, governing, unit);
            }

            // Damage can end a field (a death, a triggered dispel). Nothing outlives its source.
            foreach (TentacleField field in live)
                if (world.Ended(field)) ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
        }

        /// <summary>
        /// Run just before game time moves on. A round held for the caster's turn counts on the clock stopping at that turn.
        /// If the turn has been lost or moved since the last pass, nothing stops the clock any more, and the next step could
        /// carry it past the window or the deadline. Such a round is opened now, at the time it was still due, by the same
        /// pass as every other. Rounds that are not being held are never opened here.
        /// </summary>
        internal static bool BeforeTimeAdvances(ITentacleWorld world)
        {
            foreach (TentacleField field in world.Fields)
            {
                if (!field.Withheld || world.Ended(field) || Expired(world, field) || !Due(world, field)) continue;
                Step(world);
                return true;
            }
            return false;
        }

        private static void Resolve(ITentacleWorld world, List<TentacleField> live, TentacleField governing, string unit)
        {
            TentacleField holder = null;
            foreach (TentacleField field in live) if (field.Holds(unit)) { holder = field; break; }
            bool maintaining = ReferenceEquals(holder, governing);
            if (!world.Check(governing, unit, governing.Die, maintaining))
            {
                if (holder != null)
                    Release(world, holder, unit, maintaining ? TentacleRelease.MaintenanceFailed : TentacleRelease.Superseded);
                return;
            }
            if (maintaining) world.Tighten(governing, unit);
            else
            {
                if (holder != null) Release(world, holder, unit, TentacleRelease.Superseded);
                if (!world.Grab(governing, unit, governing.BeginHold(unit))) { governing.EndHold(unit); return; }
            }
            world.Damage(governing, unit);
            if (governing.Holds(unit) && !world.Alive(unit)) Release(world, governing, unit, TentacleRelease.VictimLost);
        }

        /// <summary>
        /// Every opportunity owns one six-second window, counted from the cast and never moved. Without initiative it opens
        /// as its window begins. In the turn order it waits for the caster's turn as long as that turn still falls inside
        /// the window, and opens at once when it no longer does. Delays, mode changes and a lost place in the order can
        /// therefore move an opportunity within its window but never lose, add or bunch one.
        /// </summary>
        internal static bool Due(ITentacleWorld world, TentacleField field)
        {
            long expectedTurn;
            switch (world.CasterTurn(field, out expectedTurn))
            {
                case TentacleCasterTurn.Acting: return world.Now >= field.NextPulse - TurnSlackTicks && world.Now > field.OpenedAt;
                case TentacleCasterTurn.Waiting:
                    return world.Now >= field.NextPulse &&
                        System.Math.Max(expectedTurn, world.Now) >= field.NextPulse + TentacleField.RoundTicks;
                default: return world.Now >= field.NextPulse;
            }
        }

        /// <summary>Checked before any round opens, so the deadline always beats a coincident pulse or entry.</summary>
        private static bool Expired(ITentacleWorld world, TentacleField field)
        {
            return world.Now >= field.Deadline;
        }

        private static bool OpenRoundIfDue(ITentacleWorld world, TentacleField field)
        {
            if (field.Round < 0)
            {
                field.OpenRound(0, world.RollD20(), world.Now, field.CastAt + TentacleField.RoundTicks);
                return true;
            }
            // The last opportunity has been used: a turn that begins just before the deadline gets no extra one.
            if (field.Round + 1 >= field.TotalRounds) return false;
            if (!Due(world, field)) { field.Withheld = world.Now >= field.NextPulse; return false; }
            // A jump of game time past whole windows skips them; they are not made up in a burst. One late frame is no jump.
            long skipped = System.Math.Max(0, (world.Now - field.NextPulse - TurnSlackTicks) / TentacleField.RoundTicks);
            field.OpenRound(field.Round + 1 + (int)skipped, world.RollD20(), world.Now, field.NextPulse + (skipped + 1) * TentacleField.RoundTicks);
            return true;
        }

        /// <summary>Rounds that passed while the area was unloaded are gone: no attack, and one fresh die for the current one.</summary>
        private static void SkipMissedRounds(ITentacleWorld world, TentacleField field)
        {
            if (field.Round < 0 || world.Now < field.NextPulse) return;
            long missed = (world.Now - field.NextPulse) / TentacleField.RoundTicks + 1;
            if (world.Now >= field.Deadline || field.Round + missed >= field.TotalRounds) { world.End(field); return; }
            field.OpenRound(field.Round + (int)missed, world.RollD20(), world.Now, field.NextPulse + missed * TentacleField.RoundTicks);
        }

        internal static void Release(ITentacleWorld world, TentacleField field, string unit, TentacleRelease reason)
        {
            if (!field.Holds(unit)) return;
            field.EndHold(unit);
            world.Release(field, unit, reason);
        }

        private static void ReleaseAll(ITentacleWorld world, TentacleField field, IReadOnlyList<string> creatures, TentacleRelease reason)
        {
            foreach (string unit in creatures) Release(world, field, unit, reason);
        }
    }
}
