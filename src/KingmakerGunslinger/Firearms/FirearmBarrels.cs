using System;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The loads of a double-barreled firearm: what each barrel holds and which barrel fires next. Loading and firing one
    /// barrel never touches the other. An empty firearm has no barrels object, so it has one form for every kind of firearm.
    /// </summary>
    internal sealed class FirearmBarrels : IEquatable<FirearmBarrels>
    {
        internal const int Count = 2;

        internal FirearmBarrels(AmmunitionId first, AmmunitionId second, int next)
        {
            if (first == null && second == null) throw new ArgumentException("At least one barrel must hold a round.", "first");
            if (next != 0 && next != 1) throw new ArgumentOutOfRangeException("next");
            if ((next == 0 ? first : second) == null) throw new ArgumentException("The barrel that fires next must hold a round.", "next");
            First = first;
            Second = second;
            Next = next;
        }

        internal AmmunitionId First { get; private set; }
        internal AmmunitionId Second { get; private set; }

        /// <summary>The barrel (0 or 1) that fires next.</summary>
        internal int Next { get; private set; }

        internal int Rounds { get { return First != null && Second != null ? 2 : 1; } }

        internal AmmunitionId this[int barrel]
        {
            get
            {
                if (barrel != 0 && barrel != 1) throw new ArgumentOutOfRangeException("barrel");
                return barrel == 0 ? First : Second;
            }
        }

        /// <summary>Both barrels hold a round, so the player has a choice.</summary>
        internal bool HasChoice { get { return Rounds == Count; } }

        /// <summary>The round that stays after the next shot, or null.</summary>
        internal FirearmBarrels AfterShot()
        {
            if (!HasChoice) return null;
            return Next == 0 ? new FirearmBarrels(null, Second, 1) : new FirearmBarrels(First, null, 0);
        }

        /// <summary>Loads the one empty barrel. The round that was there first still fires first.</summary>
        internal FirearmBarrels Load(AmmunitionId ammunition)
        {
            if (ammunition == null) throw new ArgumentNullException("ammunition");
            if (HasChoice) throw new InvalidOperationException("Both barrels are loaded.");
            return First == null ? new FirearmBarrels(ammunition, Second, Next) : new FirearmBarrels(First, ammunition, Next);
        }

        internal FirearmBarrels Select(int barrel)
        {
            return new FirearmBarrels(First, Second, barrel);
        }

        public bool Equals(FirearmBarrels other)
        {
            return !ReferenceEquals(other, null) && Next == other.Next && Equals(First, other.First) && Equals(Second, other.Second);
        }

        public override bool Equals(object obj) { return Equals(obj as FirearmBarrels); }

        public override int GetHashCode()
        {
            unchecked
            {
                return (((First == null ? 0 : First.GetHashCode()) * 31) + (Second == null ? 0 : Second.GetHashCode())) * 31 + Next;
            }
        }

        public override string ToString()
        {
            return "first=" + (First == null ? "<empty>" : First.Value) + ",second=" + (Second == null ? "<empty>" : Second.Value) + ",next=" + (Next + 1);
        }
    }

    /// <summary>Whether a saved state can belong to a firearm of this definition. A mismatch is never repaired by guessing.</summary>
    internal static class FirearmStateShape
    {
        internal static string Mismatch(FirearmDefinition definition, FirearmState state)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            if (state == null) throw new ArgumentNullException("state");
            if (state.IsEmpty) return null;
            if (definition.HasTwoBarrels && state.Barrels == null)
                return "a double-barreled firearm carries the record of a single-barreled one";
            if (!definition.HasTwoBarrels && state.Barrels != null)
                return "a single-barreled firearm carries the record of a double-barreled one";
            return null;
        }
    }
}
