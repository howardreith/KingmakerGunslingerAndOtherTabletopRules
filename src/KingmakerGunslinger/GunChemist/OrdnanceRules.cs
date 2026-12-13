using System;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// The Gun Chemist's alchemical ordnance and Cartridge Savant numbers (mission sections 4 and 5). Pure arithmetic so
    /// every consumer (tooltips, the infused reload, the discharge and the cartridge resolutions) uses the same values.
    /// </summary>
    internal static class OrdnanceRules
    {
        internal const int MinimumAlchemistLevel = 1;
        internal const int MaximumAlchemistLevel = 20;
        internal const int CartridgeBaseDc = 15;
        internal const int CartridgeDcCap = 22;
        internal const int MaximumSavantBonus = 7;

        /// <summary>floor((Alchemist level + 1) / 2) six-sided dice: 1d6 at 1, +1d6 at each odd level.</summary>
        internal static int Dice(int alchemistLevel)
        {
            RequireLevel(alchemistLevel);
            return (alchemistLevel + 1) / 2;
        }

        /// <summary>10 + floor(Alchemist level / 2) + Intelligence modifier.</summary>
        internal static int SaveDc(int alchemistLevel, int intelligenceModifier)
        {
            RequireLevel(alchemistLevel);
            return 10 + alchemistLevel / 2 + intelligenceModifier;
        }

        /// <summary>Alchemist level + Intelligence modifier, floored at zero.</summary>
        internal static int DailyUses(int alchemistLevel, int intelligenceModifier)
        {
            if (alchemistLevel <= 0) return 0;
            return Math.Max(0, alchemistLevel + intelligenceModifier);
        }

        /// <summary>
        /// The minimum ordnance damage (every die showing 1, plus the Intelligence modifier), used for scatter and splash
        /// riders. Floored at zero: a negative modifier can cancel the dice but never heals.
        /// </summary>
        internal static int MinimumDamage(int alchemistLevel, int intelligenceModifier)
        {
            return Math.Max(0, Dice(alchemistLevel) + intelligenceModifier);
        }

        /// <summary>Cartridge Savant: zero before Alchemist level 2, then 1 + floor((level - 2) / 3), at most +7.</summary>
        internal static int SavantBonus(int alchemistLevel)
        {
            if (alchemistLevel < 2) return 0;
            return Math.Min(MaximumSavantBonus, 1 + (alchemistLevel - 2) / 3);
        }

        /// <summary>
        /// The save DC of an alchemical cartridge (Flare, Dragon's Breath) fired by this shooter: base 15, plus Cartridge
        /// Savant for a Gun Chemist, capped at 22. Savant never raises an ordnance DC.
        /// </summary>
        internal static int CartridgeDc(int shooterAlchemistLevel, bool shooterIsGunChemist)
        {
            int bonus = shooterIsGunChemist ? SavantBonus(shooterAlchemistLevel) : 0;
            return Math.Min(CartridgeDcCap, CartridgeBaseDc + bonus);
        }

        private static void RequireLevel(int alchemistLevel)
        {
            if (alchemistLevel < MinimumAlchemistLevel || alchemistLevel > MaximumAlchemistLevel)
                throw new ArgumentOutOfRangeException("alchemistLevel");
        }
    }
}
