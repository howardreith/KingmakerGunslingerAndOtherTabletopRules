using System;

namespace KingmakerGunslinger.GritFeats
{
    /// <summary>
    /// Pure rules for the grit feats added for the dual-pistol route (Amateur Gunslinger, Extra Grit, Gun Twirling).
    /// </summary>
    internal static class GritFeatPolicy
    {
        internal const int ExtraGritPerRank = 2;
        internal const int GunTwirlingFeintRangeFeet = 30;

        /// <summary>
        /// Amateur Gunslinger starts each day with 1 grit (plus 2 for each Extra Grit), never the class's
        /// reset-to-maximum; it regains grit normally up to its maximum.
        /// </summary>
        internal static int AmateurStartingGrit(int extraGritRanks)
        {
            if (extraGritRanks < 0) throw new ArgumentOutOfRangeException("extraGritRanks");
            return checked(1 + ExtraGritPerRank * extraGritRanks);
        }

        /// <summary>Amateur and class grit both cap at the attribute modifier (minimum 1) plus 2 per Extra Grit.</summary>
        internal static int Maximum(int attributeModifier, int extraGritRanks)
        {
            if (extraGritRanks < 0) throw new ArgumentOutOfRangeException("extraGritRanks");
            return checked(Math.Max(1, attributeModifier) + ExtraGritPerRank * extraGritRanks);
        }

        /// <summary>
        /// Extra Grit requires grit (the class feature or Amateur Gunslinger). Only a character with Gunslinger levels
        /// can take it more than once.
        /// </summary>
        internal static bool MayTakeExtraGrit(bool hasGritSource, int currentRanks, bool hasGunslingerLevels)
        {
            if (currentRanks < 0) throw new ArgumentOutOfRangeException("currentRanks");
            return hasGritSource && (currentRanks == 0 || hasGunslingerLevels);
        }

        /// <summary>
        /// Gun Twirling's passive benefit: with Quick Draw and at least 1 remaining grit, holstering a one-handed firearm
        /// is free. It spends no grit and does not need Weapon Focus in that firearm. It does not reduce loading time.
        /// </summary>
        internal static bool FreeFirearmHolster(bool hasGunTwirling, bool hasQuickDraw, int currentGrit,
            bool oneHandedFirearm)
        {
            return hasGunTwirling && hasQuickDraw && currentGrit >= 1 && oneHandedFirearm;
        }

        /// <summary>
        /// Feint difficulty (core rules): 10 + the target's base attack bonus + Wisdom modifier, or 10 + its Sense Motive
        /// bonus if higher. Kingmaker folds Sense Motive into Perception. A creature of animal Intelligence (1-2) adds 8;
        /// any other nonhumanoid adds 4. A creature without Intelligence cannot be feinted (null).
        /// </summary>
        internal static int? FeintDifficulty(int targetBaseAttackBonus, int targetWisdomModifier,
            int targetPerception, int targetIntelligence, bool targetHumanoid)
        {
            if (targetIntelligence <= 0) return null;
            int dc = Math.Max(10 + targetBaseAttackBonus + targetWisdomModifier, 10 + targetPerception);
            if (targetIntelligence <= 2) dc += 8;
            else if (!targetHumanoid) dc += 4;
            return dc;
        }

        /// <summary>
        /// Strict feint benefit: the target is denied its Dexterity bonus against the performer's next melee attack.
        /// Feinting with a firearm does not extend it to ranged attacks; a separately owned Ranged Feint does.
        /// </summary>
        internal static bool FeintApplies(bool attackerIsPerformer, bool meleeAttack, bool performerHasRangedFeint)
        {
            return attackerIsPerformer && (meleeAttack || performerHasRangedFeint);
        }
    }
}
