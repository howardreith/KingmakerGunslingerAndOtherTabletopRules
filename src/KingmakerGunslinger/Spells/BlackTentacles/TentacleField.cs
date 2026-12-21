using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// The named integers a native entity already saves (EntityDataBase.FreeformData). The field's whole rules state
    /// lives there, so it survives an empty area, a dead or absent caster and a missing view.
    /// </summary>
    internal interface ITentacleStore
    {
        bool Has(string key);
        int Get(string key);
        void Set(string key, int value);
        void Clear(string key);
    }

    /// <summary>
    /// Per live area, remember unexpected terrain refusals until the next pulse or a fresh entry.
    /// This only backs off failed applications. Known protections are checked live and never use up an attempt.
    /// </summary>
    internal sealed class TentacleTerrainRefusals
    {
        private readonly Dictionary<string, int> _rounds = new Dictionary<string, int>(StringComparer.Ordinal);

        internal bool AlreadyRefused(string unit, int round)
        {
            int refused;
            return _rounds.TryGetValue(unit, out refused) && refused == round;
        }

        internal void Refused(string unit, int round) { _rounds[unit] = round; }
        internal void Forget(string unit) { _rounds.Remove(unit); }
    }

    /// <summary>
    /// One cast. Every property reads and writes the native store directly; nothing is cached on this object, so any
    /// number of wrappers over one area agree. Times are game-time ticks.
    /// </summary>
    internal sealed class TentacleField
    {
        internal const string Prefix = "KMG.BlackTentacles.";
        internal const int Schema = 1;
        internal static readonly long RoundTicks = TimeSpan.FromSeconds(BlackTentaclesRules.RoundSeconds).Ticks;
        private readonly ITentacleStore _store;

        internal TentacleField(string id, ITentacleStore store)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A field needs its native area identity.", "id");
            Id = id;
            _store = store ?? throw new ArgumentNullException("store");
        }

        internal string Id { get; private set; }
        internal bool Started { get { return _store.Get(Prefix + "schema") == Schema; } }
        internal int CasterLevel { get { return _store.Get(Prefix + "level"); } }
        internal long CastAt { get { return Long("cast"); } }
        internal long Deadline { get { return Long("deadline"); } }
        internal long NextPulse { get { return Long("next"); } private set { Long("next", value); } }
        /// <summary>When the current round opened. One caster's turn, during which game time stands still, opens only one.</summary>
        internal long OpenedAt { get { return Long("opened"); } }
        /// <summary>The next round's window is open, but the round is being held for the caster's turn.</summary>
        internal bool Withheld
        {
            get { return _store.Has(Prefix + "withheld"); }
            set { if (value) _store.Set(Prefix + "withheld", 1); else _store.Clear(Prefix + "withheld"); }
        }
        internal int TotalRounds { get { return _store.Get(Prefix + "rounds"); } }
        /// <summary>The logical round, from 0 for the cast. Minus one until the cast's own roll.</summary>
        internal int Round { get { return _store.Get(Prefix + "round") - 1; } private set { _store.Set(Prefix + "round", value + 1); } }
        /// <summary>This logical round's one shared d20.</summary>
        internal int Die { get { return _store.Get(Prefix + "die"); } private set { _store.Set(Prefix + "die", value); } }

        /// <summary>Captures the cast once. A second call on a started field is refused, so nothing restarts a saved one.</summary>
        internal void Start(int casterLevel, long now, int rounds)
        {
            if (Started) throw new InvalidOperationException("This field has already started.");
            if (casterLevel < 1 || rounds < 1) throw new ArgumentOutOfRangeException("rounds");
            _store.Set(Prefix + "level", casterLevel);
            _store.Set(Prefix + "rounds", rounds);
            Long("cast", now);
            Long("next", now);
            Long("deadline", now + RoundTicks * rounds);
            Round = -1;
            _store.Set(Prefix + "schema", Schema);
        }

        internal void OpenRound(int round, int die, long now, long next)
        {
            if (die < 1 || die > 20) throw new ArgumentOutOfRangeException("die");
            Long("opened", now);
            Withheld = false;
            Round = round;
            Die = die;
            NextPulse = next;
        }

        internal bool IsResident(string unit) { return _store.Has(Prefix + "in." + unit); }
        internal void Enter(string unit) { _store.Set(Prefix + "in." + unit, 1); }
        internal void Leave(string unit) { _store.Clear(Prefix + "in." + unit); }

        /// <summary>Zero when this field does not hold the unit; otherwise the hold's generation within this field.</summary>
        internal int HoldOf(string unit) { return _store.Get(Prefix + "hold." + unit); }
        internal bool Holds(string unit) { return HoldOf(unit) != 0; }
        internal int BeginHold(string unit)
        {
            int generation = _store.Get(Prefix + "generation") + 1;
            _store.Set(Prefix + "generation", generation);
            _store.Set(Prefix + "hold." + unit, generation);
            return generation;
        }
        internal void EndHold(string unit) { _store.Clear(Prefix + "hold." + unit); }

        /// <summary>The field that governs a shared creature first: highest level, then newest cast, then stable identity.</summary>
        internal static int Precedence(TentacleField left, TentacleField right)
        {
            int level = right.CasterLevel.CompareTo(left.CasterLevel);
            if (level != 0) return level;
            int cast = right.CastAt.CompareTo(left.CastAt);
            return cast != 0 ? cast : string.CompareOrdinal(left.Id, right.Id);
        }

        private long Long(string name) { return ReadLong(_store, name); }
        private void Long(string name, long value) { WriteLong(_store, name, value); }

        internal static long ReadLong(ITentacleStore store, string name)
        {
            return ((long)store.Get(Prefix + name + ".high") << 32) | (uint)store.Get(Prefix + name + ".low");
        }
        internal static void WriteLong(ITentacleStore store, string name, long value)
        {
            store.Set(Prefix + name + ".high", unchecked((int)(value >> 32)));
            store.Set(Prefix + name + ".low", unchecked((int)value));
        }
    }

    /// <summary>
    /// Outside combat the engine charges no actions. There a creature still gets one attempt to escape per six seconds, whichever
    /// field holds it: the moment is kept with the creature, so a takeover, a dispel or a new cast grants no further attempt.
    /// </summary>
    internal static class TentacleAttempts
    {
        private const string Key = "tried", Known = TentacleField.Prefix + Key + ".low";

        internal static bool May(ITentacleStore creature, long now, bool actionsAreCharged) { return actionsAreCharged || !Waiting(creature, now); }

        internal static void Record(ITentacleStore creature, long now) { TentacleField.WriteLong(creature, Key, now); }

        /// <summary>Leaves nothing on a creature whose interval is over.</summary>
        internal static void Forget(ITentacleStore creature, long now)
        {
            if (!creature.Has(Known) || Waiting(creature, now)) return;
            creature.Clear(Known);
            creature.Clear(TentacleField.Prefix + Key + ".high");
        }

        private static bool Waiting(ITentacleStore creature, long now)
        {
            if (!creature.Has(Known)) return false;
            long since = now - TentacleField.ReadLong(creature, Key);
            return since >= 0 && since < TentacleField.RoundTicks;
        }
    }
}
