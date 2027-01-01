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
        // Read for every creature in every tick, so the names are put together once.
        private const string Cast = Prefix + "cast", Ends = Prefix + "deadline", Next = Prefix + "next", Opened = Prefix + "opened";
        private const string High = ".high", Low = ".low";
        internal const string WithheldKey = Prefix + "withheld";
        private readonly ITentacleStore _store;

        private sealed class UnitKeys
        {
            internal readonly string Inside, Hold;
            internal UnitKeys(string unit) { Inside = Prefix + "in." + unit; Hold = Prefix + "hold." + unit; }
        }

        // Names only, no state. Emptied when it has grown over a long session.
        private const int MostKeys = 512;
        private static readonly Dictionary<string, UnitKeys> Keys = new Dictionary<string, UnitKeys>(StringComparer.Ordinal);

        private static UnitKeys KeysOf(string unit)
        {
            UnitKeys keys;
            if (Keys.TryGetValue(unit, out keys)) return keys;
            if (Keys.Count >= MostKeys) Keys.Clear();
            Keys[unit] = keys = new UnitKeys(unit);
            return keys;
        }

        internal TentacleField(string id, ITentacleStore store)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A field needs its native area identity.", "id");
            Id = id;
            _store = store ?? throw new ArgumentNullException("store");
        }

        internal string Id { get; private set; }
        internal bool Started { get { return _store.Get(Prefix + "schema") == Schema; } }
        internal int CasterLevel { get { return _store.Get(Prefix + "level"); } }
        internal long CastAt { get { return Read(_store, Cast + High, Cast + Low); } }
        internal long Deadline { get { return Read(_store, Ends + High, Ends + Low); } }
        internal long NextPulse { get { return Read(_store, Next + High, Next + Low); } private set { Write(_store, Next + High, Next + Low, value); } }
        /// <summary>When the current round opened. One caster's turn, during which game time stands still, opens only one.</summary>
        internal long OpenedAt { get { return Read(_store, Opened + High, Opened + Low); } }
        /// <summary>The next round's window is open, but the round is being held for the caster's turn.</summary>
        internal bool Withheld
        {
            get { return _store.Has(WithheldKey); }
            set { if (value) _store.Set(WithheldKey, 1); else _store.Clear(WithheldKey); }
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
            Write(_store, Cast + High, Cast + Low, now);
            NextPulse = now;
            Write(_store, Ends + High, Ends + Low, now + RoundTicks * rounds);
            Round = -1;
            _store.Set(Prefix + "schema", Schema);
        }

        internal void OpenRound(int round, int die, long now, long next)
        {
            if (die < 1 || die > 20) throw new ArgumentOutOfRangeException("die");
            Write(_store, Opened + High, Opened + Low, now);
            Withheld = false;
            Round = round;
            Die = die;
            NextPulse = next;
        }

        internal bool IsResident(string unit) { return _store.Has(KeysOf(unit).Inside); }
        internal void Enter(string unit) { _store.Set(KeysOf(unit).Inside, 1); }
        internal void Leave(string unit) { _store.Clear(KeysOf(unit).Inside); }

        /// <summary>Zero when this field does not hold the unit; otherwise the hold's generation within this field.</summary>
        internal int HoldOf(string unit) { return _store.Get(KeysOf(unit).Hold); }
        internal bool Holds(string unit) { return HoldOf(unit) != 0; }
        internal int BeginHold(string unit)
        {
            int generation = _store.Get(Prefix + "generation") + 1;
            _store.Set(Prefix + "generation", generation);
            _store.Set(KeysOf(unit).Hold, generation);
            return generation;
        }
        internal void EndHold(string unit) { _store.Clear(KeysOf(unit).Hold); }

        /// <summary>The field that governs a shared creature first: highest level, then newest cast, then stable identity.</summary>
        internal static int Precedence(TentacleField left, TentacleField right)
        {
            int level = right.CasterLevel.CompareTo(left.CasterLevel);
            if (level != 0) return level;
            int cast = right.CastAt.CompareTo(left.CastAt);
            return cast != 0 ? cast : string.CompareOrdinal(left.Id, right.Id);
        }

        internal static long Read(ITentacleStore store, string high, string low) { return ((long)store.Get(high) << 32) | (uint)store.Get(low); }
        internal static void Write(ITentacleStore store, string high, string low, long value)
        {
            store.Set(high, unchecked((int)(value >> 32)));
            store.Set(low, unchecked((int)value));
        }
    }

    /// <summary>
    /// Outside combat the engine charges no actions. There a creature still gets one attempt to escape per six seconds, whichever
    /// field holds it: the moment is kept with the creature, so a takeover, a dispel or a new cast grants no further attempt.
    /// </summary>
    internal static class TentacleAttempts
    {
        internal const string Known = TentacleField.Prefix + "tried.low";
        private const string High = TentacleField.Prefix + "tried.high";

        internal static bool May(ITentacleStore creature, long now, bool actionsAreCharged) { return actionsAreCharged || !Waiting(creature, now); }

        internal static void Record(ITentacleStore creature, long now) { TentacleField.Write(creature, High, Known, now); }

        /// <summary>Leaves nothing on a creature whose interval is over.</summary>
        internal static void Forget(ITentacleStore creature, long now)
        {
            if (!creature.Has(Known) || Waiting(creature, now)) return;
            creature.Clear(Known);
            creature.Clear(High);
        }

        private static bool Waiting(ITentacleStore creature, long now)
        {
            if (!creature.Has(Known)) return false;
            long since = now - TentacleField.Read(creature, High, Known);
            return since >= 0 && since < TentacleField.RoundTicks;
        }
    }
}
