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

        // Lists of one pass, used again by the next. Damage can start another pass inside this one, which then takes its own.
        private sealed class Scratch
        {
            internal readonly List<TentacleField> Live = new List<TentacleField>(), Inside = new List<TentacleField>(), Opened = new List<TentacleField>();
            internal readonly List<Presence> Present = new List<Presence>();
            internal readonly List<Settled> Settled = new List<Settled>();
            /// <summary>Another pass has run inside this one, so its list of who is where may be out of date.</summary>
            internal bool Overtaken;
            internal void Clear() { Live.Clear(); Inside.Clear(); Opened.Clear(); Present.Clear(); Settled.Clear(); Overtaken = false; }
        }

        /// <summary>A creature inside at least one field: its part of the shared list, the governing field first.</summary>
        private struct Presence { internal string Unit; internal int From, Count; }

        /// <summary>A check that a pass inside this one has already made. Each pass has its own field objects, so the name counts.</summary>
        private struct Settled { internal string Field, Unit; internal int Round; }

        private static readonly Stack<Scratch> Idle = new Stack<Scratch>();
        // The passes under way, the outermost first. Nearly always one.
        private static readonly List<Scratch> Running = new List<Scratch>();
        private static readonly Comparison<TentacleField> ByPrecedence = TentacleField.Precedence;

        internal static void Step(ITentacleWorld world)
        {
            if (world == null) throw new ArgumentNullException("world");
            Scratch scratch = Idle.Count == 0 ? new Scratch() : Idle.Pop();
            foreach (Scratch outer in Running) outer.Overtaken = true;
            Running.Add(scratch);
            try { Step(world, scratch); }
            finally { Running.Remove(scratch); scratch.Clear(); Idle.Push(scratch); }
        }

        private static void Step(ITentacleWorld world, Scratch scratch)
        {
            IReadOnlyList<string> creatures = world.Creatures;
            IReadOnlyList<TentacleField> fields = world.Fields;
            List<TentacleField> live = scratch.Live, inside = scratch.Inside, opened = scratch.Opened;
            for (int i = 0; i < fields.Count; i++)
            {
                TentacleField field = fields[i];
                if (!world.Ended(field) && world.TakeRestored(field)) SkipMissedRounds(world, field);
                if (!world.Ended(field) && Expired(world, field)) world.End(field);
                if (world.Ended(field)) ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
                else live.Add(field);
            }
            if (live.Count == 0) return;
            if (live.Count > 1) live.Sort(ByPrecedence);

            for (int i = 0; i < creatures.Count; i++)
            {
                string unit = creatures[i];
                int from = inside.Count;
                bool known = true;
                foreach (TentacleField field in live)
                {
                    bool? contains = world.Inside(field, unit);
                    if (!contains.HasValue) { known = false; break; }
                    if (contains.Value) inside.Add(field);
                }
                if (!known) { inside.RemoveRange(from, inside.Count - from); continue; }
                int count = inside.Count - from;
                if (count != 0) scratch.Present.Add(new Presence { Unit = unit, From = from, Count = count });
                foreach (TentacleField field in live)
                {
                    // Removed by something else (the engine, another effect): the restraint is gone, so the hold is.
                    if (field.Holds(unit) && !world.Restrained(field, unit)) field.EndHold(unit);
                    if (count != 0 && inside.IndexOf(field, from, count) >= 0) continue;
                    field.Leave(unit);
                    if (field.Holds(unit)) Release(world, field, unit, world.Alive(unit) ? TentacleRelease.Departed : TentacleRelease.VictimLost);
                }
            }

            foreach (TentacleField field in live) if (OpenRoundIfDue(world, field)) opened.Add(field);

            for (int next = 0; next < scratch.Present.Count; next++)
            {
                Presence presence = scratch.Present[next];
                if (scratch.Overtaken && !StillPresent(world, live, inside, ref presence)) continue;
                TentacleField governing = null;
                bool attack = false;
                for (int i = presence.From; i < presence.From + presence.Count; i++)
                {
                    TentacleField field = inside[i];
                    if (world.Ended(field)) continue; // by the damage to a creature before this one
                    if (governing == null) { governing = field; attack = opened.Contains(field) && !IsSettled(scratch, field, presence.Unit); }
                    if (field.IsResident(presence.Unit)) continue;
                    field.Enter(presence.Unit);
                    if (ReferenceEquals(field, governing)) attack = true;
                }
                if (!attack || !world.Alive(presence.Unit)) continue;
                for (int i = 0; i < Running.Count - 1; i++)
                    Running[i].Settled.Add(new Settled { Field = governing.Id, Unit = presence.Unit, Round = governing.Round });
                Resolve(world, live, governing, presence.Unit);
            }

            // Damage can end a field (a death, a triggered dispel). Nothing outlives its source.
            foreach (TentacleField field in live)
                if (world.Ended(field)) ReleaseAll(world, field, creatures, TentacleRelease.FieldEnded);
        }

        /// <summary>
        /// Asks anew where a creature is, after another pass has run inside this one: it may have left, and been released, since this
        /// pass looked. One that is outside now is left alone here, and so is one that cannot be placed at the moment. What it still
        /// has of a field, an entry or a hold, is for the next ordinary pass to end.
        /// The fields are those this pass began with. One that is first cast by the damage in between is not among them; nothing is known
        /// to cast one there.
        /// </summary>
        private static bool StillPresent(ITentacleWorld world, List<TentacleField> live, List<TentacleField> inside, ref Presence presence)
        {
            int from = inside.Count;
            foreach (TentacleField field in live)
            {
                if (world.Ended(field)) continue;
                bool? contains = world.Inside(field, presence.Unit);
                if (!contains.HasValue) { inside.RemoveRange(from, inside.Count - from); return false; }
                if (contains.Value) inside.Add(field);
            }
            presence.From = from;
            presence.Count = inside.Count - from;
            return presence.Count != 0;
        }

        /// <summary>
        /// Whether a pass inside this one has already made this field's check of this creature for the round at hand. One round
        /// is one opportunity against each creature. An entry, another field and a later round are opportunities of their own.
        /// </summary>
        private static bool IsSettled(Scratch scratch, TentacleField field, string unit)
        {
            foreach (Settled check in scratch.Settled)
                if (check.Round == field.Round && check.Field == field.Id && check.Unit == unit) return true;
            return false;
        }

        /// <summary>
        /// Run just before game time moves on. A round held for the caster's turn counts on the clock stopping at that turn.
        /// If the turn has been lost or moved since the last pass, nothing stops the clock any more, and the next step could
        /// carry it past the window or the deadline. Such a round is opened now, at the time it was still due, by the same
        /// pass as every other. Rounds that are not being held are never opened here.
        /// </summary>
        internal static bool BeforeTimeAdvances(ITentacleWorld world)
        {
            IReadOnlyList<TentacleField> fields = world.Fields;
            for (int i = 0; i < fields.Count; i++)
            {
                TentacleField field = fields[i];
                if (!field.Withheld || world.Ended(field) || Expired(world, field) || !Due(world, field)) continue;
                Step(world);
                return true;
            }
            return false;
        }

        internal static void Resolve(ITentacleWorld world, List<TentacleField> live, TentacleField governing, string unit)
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
        internal static bool Expired(ITentacleWorld world, TentacleField field)
        {
            return world.Now >= field.Deadline;
        }

        internal static bool OpenRoundIfDue(ITentacleWorld world, TentacleField field)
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
        internal static void SkipMissedRounds(ITentacleWorld world, TentacleField field)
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

        internal static void ReleaseAll(ITentacleWorld world, TentacleField field, IReadOnlyList<string> creatures, TentacleRelease reason)
        {
            for (int i = 0; i < creatures.Count; i++) Release(world, field, creatures[i], reason);
        }
    }
}
