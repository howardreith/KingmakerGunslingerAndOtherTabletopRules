using System;
using System.Globalization;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// What the creator's bomb feat and bomb gear add to one infusion. Captured once with the infused reload, like every
    /// other value of the record: taking the gear off (or putting it on) later, or handing the loaded firearm to someone
    /// else, never changes a round that is already infused.
    /// </summary>
    internal sealed class OrdnanceBombBonuses : IEquatable<OrdnanceBombBonuses>
    {
        internal const int MaximumDc = 60;
        internal const int MaximumDice = 20;
        internal const int MaximumDirectDamage = 100;

        internal static readonly OrdnanceBombBonuses None = new OrdnanceBombBonuses(0, 0, 0);

        internal OrdnanceBombBonuses(int dc, int dice, int directDamage)
        {
            if (dc < 0 || dc > MaximumDc) throw new ArgumentOutOfRangeException("dc");
            if (dice < 0 || dice > MaximumDice) throw new ArgumentOutOfRangeException("dice");
            if (directDamage < 0 || directDamage > MaximumDirectDamage) throw new ArgumentOutOfRangeException("directDamage");
            Dc = dc;
            Dice = dice;
            DirectDamage = directDamage;
        }

        /// <summary>Added to every save against the ordnance.</summary>
        internal int Dc { get; private set; }

        /// <summary>Additional ordnance dice, of whatever size the infusion rolls. They count toward splash minimums.</summary>
        internal int Dice { get; private set; }

        /// <summary>A separate force packet on a direct hit only (the Explosion Ring's own damage).</summary>
        internal int DirectDamage { get; private set; }

        internal bool IsNone { get { return Dc == 0 && Dice == 0 && DirectDamage == 0; } }

        /// <summary>Observed totals from the game, held inside the storable range.</summary>
        internal static OrdnanceBombBonuses FromTotals(int dc, int dice, int directDamage)
        {
            var value = new OrdnanceBombBonuses(Clamp(dc, MaximumDc), Clamp(dice, MaximumDice),
                Clamp(directDamage, MaximumDirectDamage));
            return value.IsNone ? None : value;
        }

        /// <summary>
        /// What a buff that raises the save DC of all of its owner's abilities adds to ordnance: the amount of its one
        /// unrestricted bonus. Zero when it has none, or several, when the amount is no bonus, and when the same buff already
        /// names bombs, because that bonus is counted with the other bomb effects.
        /// </summary>
        internal static int AllAbilitiesDc(int[] unrestrictedBonuses, bool namesBombs)
        {
            return namesBombs || unrestrictedBonuses == null || unrestrictedBonuses.Length != 1 ? 0
                : Math.Max(0, unrestrictedBonuses[0]);
        }

        private static int Clamp(int value, int maximum) { return Math.Max(0, Math.Min(maximum, value)); }

        /// <summary>Shares the record's rider slot: the low byte keeps the rider flags.</summary>
        internal int Pack(int riderFlags)
        {
            if (riderFlags < 0 || riderFlags > 0xFF) throw new ArgumentOutOfRangeException("riderFlags");
            return riderFlags | Dc << 8 | Dice << 16 | DirectDamage << 24;
        }

        internal static OrdnanceBombBonuses Unpack(int packed, out int riderFlags)
        {
            if (packed < 0) throw new ArgumentOutOfRangeException("packed");
            riderFlags = packed & 0xFF;
            return new OrdnanceBombBonuses(packed >> 8 & 0xFF, packed >> 16 & 0xFF, packed >> 24 & 0xFF);
        }

        public bool Equals(OrdnanceBombBonuses other)
        {
            return !ReferenceEquals(other, null) && Dc == other.Dc && Dice == other.Dice && DirectDamage == other.DirectDamage;
        }

        public override bool Equals(object obj) { return Equals(obj as OrdnanceBombBonuses); }

        public override int GetHashCode() { return Dc | Dice << 8 | DirectDamage << 16; }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "dc+{0},dice+{1},direct+{2}", Dc, Dice, DirectDamage);
        }
    }
}
