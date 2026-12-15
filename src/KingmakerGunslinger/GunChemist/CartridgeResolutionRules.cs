using System;

namespace KingmakerGunslinger.GunChemist
{
    internal enum FlareTargetOutcome
    {
        /// <summary>The shot missed (or misfired): no halving, no condition and no burst.</summary>
        None = 0,
        /// <summary>Direct target, failed Fortitude: blinded for 1 round.</summary>
        Blinded = 1,
        /// <summary>Direct target with a successful save, or a burst creature with a failed save: dazzled for 1 round.</summary>
        Dazzled = 2,
        /// <summary>A burst creature with a successful save: unaffected.</summary>
        Unaffected = 3
    }

    /// <summary>
    /// Flare Cartridge resolution (mission section 5): a hit halves the normal attack damage once; the direct target is
    /// blinded for 1 round, reduced to dazzled by a Fortitude save; other creatures in a 20-foot burst around the impact
    /// are dazzled for 1 round on a failed Fortitude save. One save per distinct creature; no burst on a miss. A separate
    /// ordnance packet is never halved, and Flare never earns Savant's replacement-damage bonus.
    /// </summary>
    internal static class FlareRules
    {
        internal const int BurstRadiusFeet = 20;
        internal const int ConditionRounds = 1;

        internal static bool HalvesBaseDamage(bool hit) { return hit; }

        internal static FlareTargetOutcome DirectTarget(bool hit, bool fortitudeSaved)
        {
            if (!hit) return FlareTargetOutcome.None;
            return fortitudeSaved ? FlareTargetOutcome.Dazzled : FlareTargetOutcome.Blinded;
        }

        internal static FlareTargetOutcome BurstCreature(bool hit, bool isDirectTarget, bool fortitudeSaved)
        {
            if (!hit || isDirectTarget) return FlareTargetOutcome.None;
            return fortitudeSaved ? FlareTargetOutcome.Unaffected : FlareTargetOutcome.Dazzled;
        }
    }

    /// <summary>The single shared roll of one Dragon's Breath discharge.</summary>
    internal sealed class DragonsBreathRoll
    {
        internal DragonsBreathRoll(int firstFace, int secondFace, int savantBonus)
        {
            if (firstFace < 1 || firstFace > 6) throw new ArgumentOutOfRangeException("firstFace");
            if (secondFace < 1 || secondFace > 6) throw new ArgumentOutOfRangeException("secondFace");
            if (savantBonus < 0) throw new ArgumentOutOfRangeException("savantBonus");
            FirstFace = firstFace;
            SecondFace = secondFace;
            SavantBonus = savantBonus;
        }

        internal int FirstFace { get; private set; }
        internal int SecondFace { get; private set; }
        internal int SavantBonus { get; private set; }

        /// <summary>Either unmodified face showing 1 is one misfire (double ones too), before any modifier or save.</summary>
        internal bool Misfire { get { return FirstFace == 1 || SecondFace == 1; } }

        /// <summary>The cartridge packet before individual saves: both faces plus Savant's Intelligence bonus.</summary>
        internal int CartridgeDamage { get { return Misfire ? 0 : FirstFace + SecondFace + SavantBonus; } }
    }

    /// <summary>
    /// Dragon's Breath resolution (mission section 5): one commit, one shared pair of d6 for the whole cone, no attack
    /// roll, confirmation, critical, precision rider or ordinary weapon packet. Either raw face 1 is a misfire that
    /// suppresses the cone. Otherwise each creature attempts one Reflex save against the cartridge DC for half of the
    /// cartridge packet; an infused cone adds the minimum ordnance amount separately (not halved by the cartridge save).
    /// The raw-die test is not changed by Chemical Stability or a transferred non-chemist's +4.
    /// </summary>
    internal static class DragonsBreathRules
    {
        /// <summary>Savant's replacement-damage bonus: a positive Intelligence modifier, for a Gun Chemist of Alchemist level
        /// 2 or higher only; never negative.</summary>
        internal static int SavantDamageBonus(bool shooterIsGunChemist, int shooterAlchemistLevel, int intelligenceModifier)
        {
            return shooterIsGunChemist && shooterAlchemistLevel >= 2 ? Math.Max(0, intelligenceModifier) : 0;
        }

        /// <summary>The cartridge packet one creature takes after its own Reflex save (half, rounded down, on a success).</summary>
        internal static int CartridgeAfterSave(DragonsBreathRoll roll, bool reflexSaved)
        {
            if (roll == null) throw new ArgumentNullException("roll");
            int damage = roll.CartridgeDamage;
            return reflexSaved ? damage / 2 : damage;
        }

        /// <summary>Total before defenses for one creature: the cartridge packet after its save plus any minimum ordnance.</summary>
        internal static int TotalBeforeDefenses(DragonsBreathRoll roll, bool reflexSaved, int minimumOrdnance)
        {
            if (roll == null) throw new ArgumentNullException("roll");
            if (roll.Misfire) return 0;
            return CartridgeAfterSave(roll, reflexSaved) + Math.Max(0, minimumOrdnance);
        }
    }

    /// <summary>
    /// The archetype's exact level plan (mission section 3, against the installed 2.1.7b progression): Throw Anything at
    /// 1, a Bomb rank at every odd level 1 to 19, Poison Resistance at 2, 5 and 8, Poison Immunity at 10 are removed;
    /// Cartridge Savant is added at 2, 5, 8, 11, 14, 17 and 20. One removal entry per level.
    /// </summary>
    internal static class GunChemistLevelPlan
    {
        internal static readonly int[] SavantLevels = { 2, 5, 8, 11, 14, 17, 20 };
        internal static readonly int[] PoisonResistanceLevels = { 2, 5, 8 };
        internal const int PoisonImmunityLevel = 10;

        internal static int[] BombLevels()
        {
            var levels = new int[10];
            for (int index = 0; index < levels.Length; index++) levels[index] = 1 + 2 * index;
            return levels;
        }

        /// <summary>The distinct levels that carry at least one removal, ascending.</summary>
        internal static int[] RemovalLevels()
        {
            var set = new System.Collections.Generic.SortedSet<int>(BombLevels());
            foreach (int level in PoisonResistanceLevels) set.Add(level);
            set.Add(PoisonImmunityLevel);
            set.Add(1);
            var result = new int[set.Count];
            set.CopyTo(result);
            return result;
        }

        /// <summary>Total removed feature entries: Throw Anything, ten Bomb ranks, three Poison Resistance, one Immunity.</summary>
        internal static int RemovedFeatureCount { get { return 1 + BombLevels().Length + PoisonResistanceLevels.Length + 1; } }
    }
}
