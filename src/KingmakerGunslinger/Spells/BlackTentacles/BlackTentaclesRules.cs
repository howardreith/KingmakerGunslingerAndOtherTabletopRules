namespace KingmakerGunslinger.Spells.BlackTentacles
{
    internal enum TentacleEscapeMethod { CombatManeuver, Mobility }

    /// <summary>
    /// The spell's arithmetic (mission Section 4). "Caster level" is always the effective level captured by the cast.
    /// No engine types: the domain tests compile this file.
    /// </summary>
    internal static class BlackTentaclesRules
    {
        internal const int SpellLevel = 4;
        internal const int RadiusFeet = 20;
        internal const int RoundSeconds = 6;
        internal const int DamageDiceSides = 6;
        internal const int DamageBonus = 4;
        internal const int DexterityPenalty = -4;
        internal const int AttackPenalty = -2;
        internal const int InvisibleDefenseBonus = 2;

        /// <summary>Caster level as base attack, +4 for Strength and +1 for size.</summary>
        internal static int CatchBonus(int casterLevel) { return casterLevel + 5; }

        /// <summary>The +5 for a creature this field already holds. It never enters the two defenses below.</summary>
        internal static int MaintainBonus(int casterLevel) { return CatchBonus(casterLevel) + 5; }

        internal static int EscapeDefense(int casterLevel) { return 10 + CatchBonus(casterLevel); }

        internal static int ConcentrationDifficulty(int casterLevel, int attemptedSpellLevel)
        {
            return 10 + CatchBonus(casterLevel) + attemptedSpellLevel;
        }

        /// <summary>A maneuver check is an attack roll: a natural 1 fails, a natural 20 succeeds, equality succeeds.</summary>
        internal static bool ManeuverSucceeds(int natural, int bonus, int defense)
        {
            if (natural <= 1) return false;
            if (natural >= 20) return true;
            return natural + bonus >= defense;
        }

        internal static int ManeuverFaces(int bonus, int defense)
        {
            int faces = 0;
            for (int natural = 1; natural <= 20; natural++)
                if (ManeuverSucceeds(natural, bonus, defense)) faces++;
            return faces;
        }

        /// <summary>A skill check has no automatic results: only the total counts, even on a natural 1.</summary>
        internal static int SkillFaces(int bonus, int difficulty)
        {
            int faces = 21 - (difficulty - bonus);
            return faces < 0 ? 0 : faces > 20 ? 20 : faces;
        }

        /// <summary>The method with more winning faces. The combat maneuver wins a tie. Consumes no dice.</summary>
        internal static TentacleEscapeMethod ChooseEscape(int maneuverBonus, int mobilityBonus, int defense)
        {
            return SkillFaces(mobilityBonus, defense) > ManeuverFaces(maneuverBonus, defense)
                ? TentacleEscapeMethod.Mobility : TentacleEscapeMethod.CombatManeuver;
        }
    }
}
