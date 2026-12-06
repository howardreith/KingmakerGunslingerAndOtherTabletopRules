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
        internal const double RoundSeconds = 6d;

        /// <summary>
        /// Extra Grit is repeatable without limit for a character with Gunslinger levels. The engine needs a finite
        /// BlueprintFeature.Ranks (a selection refuses a feature at Rank &gt;= Ranks, and Feature.AddRank stops there), so
        /// the ceiling is set far above any number of feat choices a character can make (a level-20 character makes
        /// fewer than 30 feat choices of any kind). It is not a rules limit.
        /// </summary>
        internal const int ExtraGritRankCeiling = 100;

        /// <summary>
        /// Turn-based backstop for the feint's benefit: two rounds from the start of the performer's turn, which is the
        /// start of the performer's turn after next. The turn boundary normally ends it earlier (FeintExpires).
        /// </summary>
        internal const double FeintTurnBasedBackstopSeconds = 2 * RoundSeconds;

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
        /// can take it more than once; there is no rules limit on how often.
        /// </summary>
        internal static bool MayTakeExtraGrit(bool hasGritSource, int currentRanks, bool hasGunslingerLevels)
        {
            if (currentRanks < 0) throw new ArgumentOutOfRangeException("currentRanks");
            return hasGritSource && (currentRanks == 0 || hasGunslingerLevels);
        }

        /// <summary>The ownership that results from keeping or trading Amateur Gunslinger.</summary>
        internal sealed class AmateurTradeOutcome
        {
            internal AmateurTradeOutcome(bool keepsAmateur, bool keepsChosenDeed, int extraGritRanks)
            {
                KeepsAmateur = keepsAmateur;
                KeepsChosenDeed = keepsChosenDeed;
                ExtraGritRanks = extraGritRanks;
            }

            /// <summary>Amateur Gunslinger (and with it the Amateur grit source) stays owned.</summary>
            internal bool KeepsAmateur { get; private set; }

            /// <summary>The deed chosen through Amateur Gunslinger stays owned.</summary>
            internal bool KeepsChosenDeed { get; private set; }

            internal int ExtraGritRanks { get; private set; }
        }

        /// <summary>
        /// Amateur Gunslinger's published trade, offered when the character gains its first Gunslinger level. Keeping it
        /// changes nothing. Trading it surrenders Amateur Gunslinger (so its grit source too) and the deed chosen through
        /// it, unless something else also grants that deed (the class's own first-level deeds; a Mysterious Stranger
        /// does not gain Quick Clear), and adds one Extra Grit to any already owned.
        /// </summary>
        internal static AmateurTradeOutcome AmateurTrade(bool trade, int extraGritRanksBefore, bool chosenDeedHasAnotherSource)
        {
            if (extraGritRanksBefore < 0) throw new ArgumentOutOfRangeException("extraGritRanksBefore");
            if (!trade) return new AmateurTradeOutcome(true, true, extraGritRanksBefore);
            int ranks = checked(extraGritRanksBefore + 1);
            if (ranks > ExtraGritRankCeiling) throw new ArgumentOutOfRangeException("extraGritRanksBefore");
            return new AmateurTradeOutcome(false, chosenDeedHasAnotherSource, ranks);
        }

        /// <summary>
        /// The Amateur-chosen deed has another source when the owned deed's recorded source is no longer Amateur
        /// Gunslinger's (a progression that granted the same deed later overwrites it) or an owned class level's
        /// progression entry (archetype changes applied) grants it.
        /// </summary>
        internal static bool AmateurDeedHasAnotherSource(bool recordedSourceDiffersFromAmateur, bool grantedByOwnedClassLevels)
        {
            return recordedSourceDiffersFromAmateur || grantedByOwnedClassLevels;
        }

        /// <summary>Which offers the module makes under the active feature-module policy.</summary>
        internal sealed class PublicationDecision
        {
            internal PublicationDecision(bool offerFeats, bool offerTradeAtGunslingerLevelOne)
            {
                OfferFeats = offerFeats;
                OfferTradeAtGunslingerLevelOne = offerTradeAtGunslingerLevelOne;
            }

            /// <summary>Amateur Gunslinger, Extra Grit and Gun Twirling in the native feat selections.</summary>
            internal bool OfferFeats { get; private set; }

            /// <summary>The Amateur trade added to the Gunslinger's first-level progression entry.</summary>
            internal bool OfferTradeAtGunslingerLevelOne { get; private set; }
        }

        /// <summary>
        /// Registration (blueprint existence, so saves resolve) is unconditional; offers follow the active policy. The
        /// feats follow the Gunslinger feat publication; the trade edits the Gunslinger progression, so it needs the
        /// class publication as well.
        /// </summary>
        internal static PublicationDecision Publication(bool gunslingerClassPublished, bool gunslingerFeatsPublished)
        {
            return new PublicationDecision(gunslingerFeatsPublished, gunslingerClassPublished && gunslingerFeatsPublished);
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
        /// A creature can be feinted only if it has a mind: a creature without Intelligence, or one classified as
        /// mindless (Kingmaker gives many mindless creatures a positive Intelligence), cannot be feinted.
        /// </summary>
        internal static bool CanBeFeinted(int targetIntelligence, bool targetClassifiedMindless)
        {
            return targetIntelligence > 0 && !targetClassifiedMindless;
        }

        /// <summary>
        /// Mindlessness for feinting, since Kingmaker does not encode it: an undead creature is mindless exactly when
        /// the reviewed undead classification says so (intelligent undead can be feinted); any other creature is
        /// mindless when it has vermin racial Hit Dice (vermin are mindless by type). Otherwise its Intelligence decides.
        /// </summary>
        internal static bool ClassifiedMindless(bool undead, bool undeadClassifiedMindless, bool hasVerminRacialHitDice)
        {
            return undead ? undeadClassifiedMindless : hasVerminRacialHitDice;
        }

        /// <summary>
        /// Gun Twirling's feint needs a target that can see the performer, read from the engine's own sight rules: the
        /// target is conscious and not blind, has line of sight to the performer, the performer is not hidden from the
        /// target's group in stealth, and an invisible performer is seen only with See Invisibility or True Seeing.
        /// </summary>
        internal static bool TargetCanSeePerformer(bool targetConscious, bool targetBlind, bool targetHasLineOfSight,
            bool performerHiddenInStealth, bool performerInvisible, bool targetSeesInvisibility)
        {
            return targetConscious && !targetBlind && targetHasLineOfSight && !performerHiddenInStealth &&
                (!performerInvisible || targetSeesInvisibility);
        }

        /// <summary>
        /// Feint difficulty (core rules): 10 + the target's base attack bonus + Wisdom modifier; if the target is trained
        /// in Sense Motive, 10 + its Sense Motive bonus instead when higher. Kingmaker folds Sense Motive into Perception,
        /// so the alternative uses Perception and applies only when the target has Perception ranks. Against a creature
        /// of animal Intelligence (1-2) the check takes -8, against any other nonhumanoid -4 (expressed here as a higher
        /// difficulty). A mindless creature cannot be feinted (null).
        /// </summary>
        internal static int? FeintDifficulty(int targetBaseAttackBonus, int targetWisdomModifier,
            int targetPerception, bool targetTrainedInPerception, int targetIntelligence, bool targetHumanoid,
            bool targetClassifiedMindless)
        {
            if (!CanBeFeinted(targetIntelligence, targetClassifiedMindless)) return null;
            int dc = 10 + targetBaseAttackBonus + targetWisdomModifier;
            if (targetTrainedInPerception) dc = Math.Max(dc, 10 + targetPerception);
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

        /// <summary>
        /// Each performer keeps its own feint on a target. A new success by the same performer refreshes (replaces) its
        /// earlier one; another performer's success leaves it alone.
        /// </summary>
        internal static bool NewFeintReplacesExisting(bool existingBySamePerformer)
        {
            return existingBySamePerformer;
        }

        /// <summary>A turn-based turn start seen by a feint on its target.</summary>
        internal enum FeintTurnSignal
        {
            PerformerTurnStarted,
            OtherTurnStarted
        }

        /// <summary>
        /// Turn-based expiry, "through the end of the performer's next turn": the feint is made during the performer's
        /// turn, so the first performer turn start that follows begins its next turn; the next turn start of anyone after
        /// that ends it. Returns whether the feint expires; updates the count of performer turns begun.
        /// </summary>
        internal static bool FeintExpires(ref int performerTurnsStarted, FeintTurnSignal signal)
        {
            if (performerTurnsStarted < 0) throw new ArgumentOutOfRangeException("performerTurnsStarted");
            if (performerTurnsStarted >= 1) return true;
            if (signal == FeintTurnSignal.PerformerTurnStarted) performerTurnsStarted = 1;
            return false;
        }

        /// <summary>
        /// Real-time duration of the feint's benefit: the remainder of the performer's current round plus one round. A
        /// feint made as a standard action starts a new six-second round, so it lasts two rounds; a faster feint (Improved
        /// Feint) lasts the remaining standard-action cooldown, if any, plus one round.
        /// </summary>
        internal static double FeintRealTimeSeconds(bool feintIsStandardAction, double standardCooldownRemaining)
        {
            double remainder = feintIsStandardAction ? RoundSeconds :
                Math.Max(0d, Math.Min(RoundSeconds, standardCooldownRemaining));
            return RoundSeconds + remainder;
        }
    }
}
