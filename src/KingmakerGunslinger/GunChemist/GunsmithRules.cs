using System;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.GunChemist
{
    internal enum ClearMisfireStatus
    {
        Allowed = 0,
        NotGunChemist = 1,
        NoFirearm = 2,
        /// <summary>The exact item's actual state is Normal (an ownership penalty that only looks Broken is not a misfire).</summary>
        NotBroken = 3,
        Wrecked = 4,
        NoOrdnance = 5
    }

    /// <summary>
    /// Gunsmith (mission section 3): a standard-action class ability that spends one ordnance use to clear one exact
    /// wielded item whose actual Broken state came from a misfire (the only writer of the Broken token). It rejects an
    /// unrelated or normal item, a Wrecked item and an ownership penalty that only presents as Broken, and it preserves the
    /// loaded identity and any unexpired infusion. Quick Clear, ordinary maintenance and their costs are untouched.
    /// </summary>
    internal static class ClearMisfirePolicy
    {
        internal const int OrdnanceCost = 1;

        internal static ClearMisfireStatus Decide(bool isGunChemist, bool exactItemResolved,
            FirearmCondition actualCondition, int usesRemaining)
        {
            if (!isGunChemist) return ClearMisfireStatus.NotGunChemist;
            if (!exactItemResolved) return ClearMisfireStatus.NoFirearm;
            if (actualCondition == FirearmCondition.Wrecked) return ClearMisfireStatus.Wrecked;
            if (actualCondition != FirearmCondition.Broken) return ClearMisfireStatus.NotBroken;
            if (usesRemaining < OrdnanceCost) return ClearMisfireStatus.NoOrdnance;
            return ClearMisfireStatus.Allowed;
        }

        internal static string Reason(ClearMisfireStatus status)
        {
            switch (status)
            {
                case ClearMisfireStatus.Allowed: return "Ready to clear the misfire.";
                case ClearMisfireStatus.NotGunChemist: return "Only a Gun Chemist can do this.";
                case ClearMisfireStatus.NoFirearm: return "Equip the misfired firearm.";
                case ClearMisfireStatus.NotBroken: return "The firearm to clear must be broken by a misfire.";
                case ClearMisfireStatus.Wrecked: return "A wrecked firearm cannot be cleared.";
                case ClearMisfireStatus.NoOrdnance: return "No alchemical ordnance use remains.";
                default: throw new ArgumentOutOfRangeException("status");
            }
        }
    }

    /// <summary>
    /// The one starter entitlement shared by the Gunslinger and the Gun Chemist (mission section 3): a character's
    /// qualifying level is its Gunslinger level plus, for a Gun Chemist, its Alchemist level. The grant fires on the first
    /// qualifying level (0 to 1) only, and the per-character receipt keeps it to once across both classes, either
    /// multiclass order, retraining, load and migration.
    /// </summary>
    internal static class StarterQualificationPolicy
    {
        internal static int QualifyingLevel(int gunslingerLevel, bool isGunChemist, int alchemistLevel)
        {
            if (gunslingerLevel < 0) throw new ArgumentOutOfRangeException("gunslingerLevel");
            if (alchemistLevel < 0) throw new ArgumentOutOfRangeException("alchemistLevel");
            return gunslingerLevel + (isGunChemist ? alchemistLevel : 0);
        }

        /// <summary>
        /// The first qualifying transition: from no qualifying level to at least one. A Gunslinger's starter keeps its
        /// first-level rule (0 to 1). When a Gun Chemist is involved, a finalized 0-to-N transition also qualifies (a
        /// first-time higher-level respec into Gun Chemist), so it reaches the grant or the receipt reconciliation; the
        /// per-character receipt still keeps the starter to once.
        /// </summary>
        internal static bool IsFirstQualifyingTransition(int priorQualifyingLevel, int currentQualifyingLevel,
            bool gunChemistInvolved)
        {
            if (priorQualifyingLevel < 0) throw new ArgumentOutOfRangeException("priorQualifyingLevel");
            if (currentQualifyingLevel < 0) throw new ArgumentOutOfRangeException("currentQualifyingLevel");
            if (priorQualifyingLevel != 0) return false;
            return currentQualifyingLevel == 1 || (gunChemistInvolved && currentQualifyingLevel > 1);
        }
    }

    /// <summary>
    /// Repeat Fire (mission section 3, level 6): the existing Rapid Reload firearm-type choice, or, for a character who
    /// already holds Rapid Reload, an otherwise legal combat feat. The selector is never empty: the Rapid Reload choices
    /// stay offered until every published type is held, and the combat-feat option opens as soon as one is held.
    /// </summary>
    internal static class RepeatFirePolicy
    {
        internal static bool CombatFeatOffered(int rapidReloadTypesHeld) { return rapidReloadTypesHeld >= 1; }

        internal static bool NeverEmpty(int publishedRapidReloadTypes, int rapidReloadTypesHeld)
        {
            if (publishedRapidReloadTypes < 1) throw new ArgumentOutOfRangeException("publishedRapidReloadTypes");
            return rapidReloadTypesHeld < publishedRapidReloadTypes || CombatFeatOffered(rapidReloadTypesHeld);
        }
    }
}

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Threshold adjustments that apply only to a shot carrying live ordnance (mission sections 4 and 6). A wielder who is
    /// not a Gun Chemist adds +4 to the normal misfire threshold. A Gun Chemist with Chemical Stability removes the
    /// cartridge's own increase and subtracts one more (to a minimum of zero). Expired and ordinary shots are unchanged.
    /// The result is added to the unclamped threshold before the zero floor and the favored-class floor.
    /// </summary>
    internal static class OrdnanceMisfirePolicy
    {
        internal const int NonChemistPenalty = 4;

        internal static int Adjustment(bool liveOrdnance, bool wielderIsGunChemist, bool wielderHasChemicalStability,
            int ammunitionModifier)
        {
            if (!liveOrdnance) return 0;
            if (!wielderIsGunChemist) return NonChemistPenalty;
            return wielderHasChemicalStability ? -System.Math.Max(0, ammunitionModifier) - 1 : 0;
        }

        /// <summary>A transferred non-chemist's explosive misfire adds one ordnance-sized fire contribution per creature.</summary>
        internal static bool AddsExplosionContribution(bool liveOrdnance, bool wielderIsGunChemist, bool explosion)
        {
            return liveOrdnance && !wielderIsGunChemist && explosion;
        }
    }
}

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>Infusion modifier codes stored in the record (0 is the explicit unmodified infusion).</summary>
    internal static class OrdnanceModifierCodes
    {
        internal const int Unmodified = OrdnanceInfusionRecord.UnmodifiedCode;
        internal const int ExplodingBullet = 1;
        internal const int Acid = 2;
        internal const int Force = 3;
        internal const int Holy = 4;
        internal const int Dispelling = 5;
        internal const int Blinding = 6;
        internal const int Tanglefoot = 7;
        internal const int Choking = 8;
        internal const int CurseDeterioration = 9;
        internal const int CurseFeebleBody = 10;
        internal const int CurseIdiocy = 11;
        internal const int CurseWeakness = 12;
        internal const int Explosive = 13;
        internal const int Highest = Explosive;

        /// <summary>A schema-1 record names one of these codes; anything else is an invalid layer, never a guess.</summary>
        internal static bool IsKnown(int code)
        {
            return code >= Unmodified && code <= Highest;
        }
    }

    /// <summary>
    /// Starred modifiers (mission section 6): a Gun Chemist may learn several but applies at most one to a given infusion.
    /// The armed choice is read when the infusion is committed; changing it later affects only the next infusion. More than
    /// one armed starred choice (impossible while their toggles exclude each other) applies none rather than guessing.
    /// </summary>
    internal static class StarredModifierPolicy
    {
        internal static int Applied(params int[] armedStarredCodes)
        {
            if (armedStarredCodes == null || armedStarredCodes.Length != 1) return OrdnanceModifierCodes.Unmodified;
            return armedStarredCodes[0];
        }
    }

    /// <summary>
    /// Exploding Bullet (level 4+, starred): on a direct hit, other creatures adjacent to the impact take the minimum
    /// ordnance once each, Reflex half at the ordnance DC. No extra direct hit, no repeated splash, no chaining; the
    /// primary target never takes the splash.
    /// </summary>
    internal static class ExplodingBulletRules
    {
        internal const int MinimumAlchemistLevel = 4;
        internal const float AdjacentEdgeMeters = 1.524f;

        internal static bool Splashes(int modifierCode, bool directHit)
        {
            return directHit && modifierCode == OrdnanceModifierCodes.ExplodingBullet;
        }

        internal static bool IsRecipient(bool isPrimaryTarget, double edgeDistanceMeters)
        {
            return !isPrimaryTarget && edgeDistanceMeters <= AdjacentEdgeMeters + 0.00031;
        }

        internal static int SplashDamage(int minimumOrdnance, bool reflexSaved)
        {
            int amount = System.Math.Max(0, minimumOrdnance);
            return reflexSaved ? amount / 2 : amount;
        }
    }
}
