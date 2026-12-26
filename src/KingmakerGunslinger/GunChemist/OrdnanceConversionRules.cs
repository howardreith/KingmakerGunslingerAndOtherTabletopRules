using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>The damage an infusion's alchemical packet deals under a converted discovery.</summary>
    internal enum OrdnanceDamageKind
    {
        Fire = 0,
        Acid = 1,
        Force = 2,
        /// <summary>Good-aligned divine damage scaled by the target's alignment (Holy Bombs).</summary>
        Holy = 3,
        /// <summary>The discovery exchanges the alchemical damage for its rider (Dispelling, Choking).</summary>
        None = 4,
    }

    /// <summary>What a converted discovery adds on the direct target of a hit (never on splash recipients).</summary>
    internal enum OrdnanceDirectRider
    {
        None = 0,
        DelayedAcid = 1,
        ProneOnFailedReflex = 2,
        StaggerEvilOnFailedFortitude = 3,
        BlindOnFailedFortitude = 5,
        GlueOnFailedReflex = 6,
        NauseaOnFailedFortitude = 7,
        CurseOnFailedWill = 8,
        Burning = 9,
    }

    /// <summary>What a converted discovery adds to each splash recipient (the scatter area branch).</summary>
    internal enum OrdnanceSplashRider
    {
        None = 0,
        DazzleOnFailedReflex = 1,
        EntangleOnFailedReflex = 2,
        NauseaOnFailedFortitude = 3,
    }

    internal enum OrdnanceAlignment
    {
        Other = 0,
        Good = 1,
        Evil = 2,
    }

    /// <summary>
    /// One converted bomb discovery (mission section 6), read against the installed 2.1.7b blueprints (offline census,
    /// docs/evidence/gun-chemist/). The Gun Chemist's own discovery takes the native discovery's name and icon. The
    /// native thrown bomb is never granted, and its Bomb prerequisite keeps the native entry from the archetype.
    /// </summary>
    internal sealed class OrdnanceConversion
    {
        internal OrdnanceConversion(int code, string key, string title, string nativeFeatureGuid,
            string nativeAbilityGuid, int minimumLevel, int dieSides, OrdnanceDamageKind damage,
            OrdnanceDirectRider direct, OrdnanceSplashRider splash, string riderBuffGuid, int riderRounds,
            string familyKey)
        {
            Code = code;
            Key = key;
            Title = title;
            NativeFeatureGuid = nativeFeatureGuid;
            NativeAbilityGuid = nativeAbilityGuid;
            MinimumLevel = minimumLevel;
            DieSides = dieSides;
            Damage = damage;
            Direct = direct;
            Splash = splash;
            RiderBuffGuid = riderBuffGuid;
            RiderRounds = riderRounds;
            FamilyKey = familyKey;
        }

        internal int Code { get; private set; }
        internal string Key { get; private set; }
        internal string Title { get; private set; }
        internal string NativeFeatureGuid { get; private set; }
        /// <summary>The native bomb ability: its descriptors classify the riders (immunity parity) and name a curse.</summary>
        internal string NativeAbilityGuid { get; private set; }
        internal int MinimumLevel { get; private set; }
        internal int DieSides { get; private set; }
        internal OrdnanceDamageKind Damage { get; private set; }
        internal OrdnanceDirectRider Direct { get; private set; }
        internal OrdnanceSplashRider Splash { get; private set; }
        /// <summary>The native buff of the direct rider, when it has exactly one (the curse, the delayed acid...).</summary>
        internal string RiderBuffGuid { get; private set; }
        /// <summary>The direct rider's duration in rounds; 0 = permanent; -1 = the infusion's dice count.</summary>
        internal int RiderRounds { get; private set; }
        /// <summary>One discovery may offer several modifier choices (Cursed Bomb's four curses share one family).</summary>
        internal string FamilyKey { get; private set; }

        internal bool DealsAlchemicalDamage { get { return Damage != OrdnanceDamageKind.None; } }
    }

    internal static class OrdnanceConversionCatalog
    {
        internal const int DiceRounds = -1;
        internal const int Permanent = 0;
        internal const int OneMinuteRounds = 10;

        internal const string BlindnessBuffGuid = "187f88d96a0ef464280706b63635f2af";
        internal const string DazzledBuffGuid = "df6d1025da07524429afbae248845ecc";
        internal const string StaggeredBuffGuid = "df3950af5a783bd4d91ab73eb8fa0fd3";
        internal const string EntangledBuffGuid = "3642547f895815f4786b7f2ac716e03e";
        internal const string GluedBuffGuid = "696073ae669097a4ca3a5c8765fa4a3f";
        internal const string ChokingBuffGuid = "edd19d49f6392e543a827f1cda927068";
        internal const string AcidBuffGuid = "4e15565b830d4b841b59e701d3395371";
        internal const string ExplosiveBuffGuid = "63063a8ab91bcbc44a13294227580e84";
        internal const string PreciseBombGuid = "5c396342f614dd644a48c3af08d79701";
        internal const string BreathWeaponBombFeatureGuid = "c186762d98c6a96459cc9302c6f49258";
        internal const string ExtraBombsFeatureGuid = "54c57ce67fa1d9044b1b3edc459e05e2";

        internal static readonly OrdnanceConversion[] All =
        {
            new OrdnanceConversion(OrdnanceModifierCodes.Acid, "acid-bomb", "Acid Bomb",
                "1ee30ffd28843b84282b04e5d4e8bc7b", "fd101fbc4aacf5d48b76a65e3aa5db6d", 0, 6,
                OrdnanceDamageKind.Acid, OrdnanceDirectRider.DelayedAcid, OrdnanceSplashRider.None, AcidBuffGuid, 1,
                "acid-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Force, "force-bomb", "Force Bomb",
                "bfbaa0dd74b9909459e462cd8b091177", "557898e059f5ff644848b0a4df087391", 8, 4,
                OrdnanceDamageKind.Force, OrdnanceDirectRider.ProneOnFailedReflex, OrdnanceSplashRider.None, null, 0,
                "force-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Holy, "holy-bomb", "Holy Bomb",
                "1747eefb19e4e6649be836c5ae4ccc60", "b94ee802dc1574b4fb71215a4a6f11dc", 8, 6,
                OrdnanceDamageKind.Holy, OrdnanceDirectRider.StaggerEvilOnFailedFortitude, OrdnanceSplashRider.None,
                StaggeredBuffGuid, 1, "holy-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Blinding, "blinding-bomb", "Blinding Bomb",
                "c3da68b2222768b4f9352fefd29ad15c", "bd05918a568c41e49aed7b9526ba596b", 8, 6,
                OrdnanceDamageKind.Fire, OrdnanceDirectRider.BlindOnFailedFortitude,
                OrdnanceSplashRider.DazzleOnFailedReflex, BlindnessBuffGuid, OneMinuteRounds, "blinding-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Tanglefoot, "tanglefoot-bomb", "Tanglefoot Bomb",
                "b3c99d01b29d836498595c1cfadc07aa", "526aa6319e9174e4ab2026e0f299b011", 0, 6,
                OrdnanceDamageKind.Fire, OrdnanceDirectRider.GlueOnFailedReflex,
                OrdnanceSplashRider.EntangleOnFailedReflex, GluedBuffGuid, OneMinuteRounds, "tanglefoot-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Choking, "choking-bomb", "Choking Bomb",
                "b3c6cb76d5b11cf4c8314d7b1c7b9b8b", "0fcbed386deb18b428825605796d5a15", 0, 6,
                OrdnanceDamageKind.None, OrdnanceDirectRider.NauseaOnFailedFortitude,
                OrdnanceSplashRider.NauseaOnFailedFortitude, ChokingBuffGuid, DiceRounds, "choking-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.CurseDeterioration, "cursed-bomb.deterioration",
                "Cursed Bomb (Deterioration)", "bf8f80f3a492e7946924e1cd9c4b0867", "3ac7286a18ba6234a908ae5d8b84d107",
                12, 6, OrdnanceDamageKind.Fire, OrdnanceDirectRider.CurseOnFailedWill, OrdnanceSplashRider.None,
                "caae9592917719a41b601b678a8e6ddf", Permanent, "cursed-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.CurseFeebleBody, "cursed-bomb.feeble-body",
                "Cursed Bomb (Feeble Body)", "bf8f80f3a492e7946924e1cd9c4b0867", "1fc8b4eccde6c9f49bef1dbd6d702547",
                12, 6, OrdnanceDamageKind.Fire, OrdnanceDirectRider.CurseOnFailedWill, OrdnanceSplashRider.None,
                "c092750ba895e014cb24a25e2e8274a7", Permanent, "cursed-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.CurseIdiocy, "cursed-bomb.idiocy",
                "Cursed Bomb (Idiocy)", "bf8f80f3a492e7946924e1cd9c4b0867", "00376414ceff5d34dac42e2be8537cfd",
                12, 6, OrdnanceDamageKind.Fire, OrdnanceDirectRider.CurseOnFailedWill, OrdnanceSplashRider.None,
                "7fbb7799e8684434e80487cef9cc7f09", Permanent, "cursed-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.CurseWeakness, "cursed-bomb.weakness",
                "Cursed Bomb (Weakness)", "bf8f80f3a492e7946924e1cd9c4b0867", "197624a197c10cb48bc4dcb229efb91b",
                12, 6, OrdnanceDamageKind.Fire, OrdnanceDirectRider.CurseOnFailedWill, OrdnanceSplashRider.None,
                "de92c96c86cb2cd4c8eb8e2881b84d99", Permanent, "cursed-bomb"),
            new OrdnanceConversion(OrdnanceModifierCodes.Explosive, "explosive-bomb", "Explosive Bomb",
                "1d0e812131f345742adca6431d5bc4fe", "2b76e3bd89b4fa0419853a69fec0785f", 0, 6,
                OrdnanceDamageKind.Fire, OrdnanceDirectRider.Burning, OrdnanceSplashRider.None, ExplosiveBuffGuid,
                Permanent, "explosive-bomb"),
        };

        /// <summary>
        /// Dispelling Bomb is not starred (review F2): an independent choice recorded as a rider flag, which exchanges the
        /// alchemical damage for a targeted dispel on the direct target and may coexist with a compatible starred rider.
        /// </summary>
        internal static readonly OrdnanceUnstarredDiscovery Dispelling = new OrdnanceUnstarredDiscovery("dispelling-bomb",
            "Dispelling Bomb", "92085b99a3fd6e34b85f0e2bb67a17ba", "f80896af0e10d7c4f9454cf1ce50ada4", 6,
            OrdnanceRiderFlags.DispellingBomb);

        /// <summary>The plain infusion (no starred modifier) and Exploding Bullet both deal plain fire.</summary>
        internal static readonly OrdnanceConversion PlainFire = new OrdnanceConversion(OrdnanceModifierCodes.Unmodified,
            "alchemical-ordnance", "Alchemical Ordnance", null, null, 0, 6, OrdnanceDamageKind.Fire,
            OrdnanceDirectRider.None, OrdnanceSplashRider.None, null, 0, "alchemical-ordnance");

        /// <summary>The conversion a recorded modifier code delivers; Exploding Bullet and unknown codes deal plain fire.</summary>
        internal static OrdnanceConversion For(int modifierCode)
        {
            OrdnanceConversion found = All.FirstOrDefault(value => value.Code == modifierCode);
            return found ?? PlainFire;
        }

        internal static IEnumerable<string> Families()
        {
            return All.Select(value => value.FamilyKey).Distinct();
        }

        internal static OrdnanceConversion[] Family(string familyKey)
        {
            return All.Where(value => string.Equals(value.FamilyKey, familyKey, StringComparison.Ordinal)).ToArray();
        }

        /// <summary>Rider rounds resolved for one infusion (the dice-count duration uses the infusion's own dice).</summary>
        internal static int RiderRoundsFor(OrdnanceConversion conversion, int dice)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            return conversion.RiderRounds == DiceRounds ? Math.Max(1, dice) : conversion.RiderRounds;
        }
    }

    /// <summary>An unstarred discovery applied through a rider flag (Dispelling Bomb).</summary>
    internal sealed class OrdnanceUnstarredDiscovery
    {
        internal OrdnanceUnstarredDiscovery(string key, string title, string nativeFeatureGuid, string nativeAbilityGuid,
            int minimumLevel, int riderFlag)
        {
            Key = key;
            Title = title;
            NativeFeatureGuid = nativeFeatureGuid;
            NativeAbilityGuid = nativeAbilityGuid;
            MinimumLevel = minimumLevel;
            RiderFlag = riderFlag;
        }

        internal string Key { get; private set; }
        internal string Title { get; private set; }
        internal string NativeFeatureGuid { get; private set; }
        internal string NativeAbilityGuid { get; private set; }
        internal int MinimumLevel { get; private set; }
        internal int RiderFlag { get; private set; }
    }

    /// <summary>
    /// Dispelling Bomb with a starred modifier (review F2, proposed adaptation): Dispelling exchanges the alchemical damage,
    /// so it coexists only with starred choices whose effect is a rider rather than that damage: Force (prone), Holy
    /// (stagger), Blinding, Tanglefoot, Choking and the four curses. Acid (its lingering die), Explosive (burning) and
    /// Exploding Bullet (splash damage) are alchemical damage and exclude Dispelling, in both directions.
    /// </summary>
    internal static class DispellingCompatibility
    {
        internal static bool Compatible(int modifierCode)
        {
            switch (modifierCode)
            {
                case OrdnanceModifierCodes.Acid:
                case OrdnanceModifierCodes.Explosive:
                case OrdnanceModifierCodes.ExplodingBullet:
                    return false;
                default:
                    return OrdnanceModifierCodes.IsKnown(modifierCode);
            }
        }
    }

    /// <summary>Holy Bombs: good creatures take nothing, evil ones the full amount, everyone else half.</summary>
    internal static class HolyOrdnanceRules
    {
        internal static int Scale(int amount, OrdnanceAlignment alignment)
        {
            int value = Math.Max(0, amount);
            switch (alignment)
            {
                case OrdnanceAlignment.Good: return 0;
                case OrdnanceAlignment.Evil: return value;
                default: return value / 2;
            }
        }

        /// <summary>Only an evil direct target saves against the stagger.</summary>
        internal static bool StaggerApplies(OrdnanceAlignment alignment)
        {
            return alignment == OrdnanceAlignment.Evil;
        }
    }

    /// <summary>
    /// The amounts a converted infusion deals. The direct packet is the infusion's dice (of the discovery's die size)
    /// plus the creator's Intelligence, rolled once; a splash recipient takes the minimum (one per die plus Intelligence).
    /// Holy scaling applies to both; a discovery that exchanges its damage deals none to anyone.
    /// </summary>
    internal static class OrdnanceConversionDamage
    {
        /// <summary>Dispelling Bomb exchanges the alchemical damage (direct and splash) for its dispel.</summary>
        internal static bool ExchangesDamage(int riderFlags)
        {
            return OrdnanceRiderFlags.Has(riderFlags, OrdnanceRiderFlags.DispellingBomb);
        }

        /// <summary>Whether this conversion deals half its amount to a target of this alignment.</summary>
        internal static bool Halves(OrdnanceConversion conversion, OrdnanceAlignment alignment)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            return conversion.Damage == OrdnanceDamageKind.Holy && alignment == OrdnanceAlignment.Other;
        }

        internal static int Direct(OrdnanceConversion conversion, int rolledDice, int damageBonus,
            OrdnanceAlignment alignment, int riderFlags = OrdnanceRiderFlags.None)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            if (!conversion.DealsAlchemicalDamage || ExchangesDamage(riderFlags)) return 0;
            int total = Math.Max(0, rolledDice + damageBonus);
            return conversion.Damage == OrdnanceDamageKind.Holy ? HolyOrdnanceRules.Scale(total, alignment) : total;
        }

        internal static int Splash(OrdnanceConversion conversion, int minimum, OrdnanceAlignment alignment,
            int riderFlags = OrdnanceRiderFlags.None)
        {
            if (conversion == null) throw new ArgumentNullException("conversion");
            if (!conversion.DealsAlchemicalDamage || ExchangesDamage(riderFlags)) return 0;
            int value = Math.Max(0, minimum);
            return conversion.Damage == OrdnanceDamageKind.Holy ? HolyOrdnanceRules.Scale(value, alignment) : value;
        }
    }

    /// <summary>Non-starred discoveries captured with the infusion (the record's rider flags).</summary>
    internal static class OrdnanceRiderFlags
    {
        internal const int None = 0;
        internal const int PreciseBomb = 1;
        internal const int DispellingBomb = 2;
        internal const int Known = PreciseBomb | DispellingBomb;

        internal static bool Has(int flags, int flag) { return (flags & flag) == flag; }
    }

    /// <summary>
    /// Precise Bomb on an infusion: creatures that are not the wielder's enemies are left out of the alchemical splash
    /// (Exploding Bullet's ring and the scatter or Dragon's Breath ordnance minimum). It never changes who a cone or a
    /// Flare burst reaches, or the cartridge's own damage.
    /// </summary>
    internal static class PreciseOrdnancePolicy
    {
        internal static bool ReceivesSplash(int riderFlags, bool isEnemyOfWielder)
        {
            return !OrdnanceRiderFlags.Has(riderFlags, OrdnanceRiderFlags.PreciseBomb) || isEnemyOfWielder;
        }
    }

    /// <summary>
    /// Swarms (mission section 4): a live infused attack's base weapon damage ignores the native swarm weapon
    /// resistance (diminutive immunity, tiny half). The alchemical packet carries no weapon and was never reduced. An
    /// uninfused or expired attack is unchanged.
    /// </summary>
    internal static class OrdnanceSwarmPolicy
    {
        internal static bool BypassesSwarmWeaponResistance(bool attackCarriesLiveInfusion)
        {
            return attackCarriesLiveInfusion;
        }
    }

    /// <summary>
    /// Dispelling Bomb on an infusion (review F3, F13): one targeted dispel check for the hit. One d20 is rolled once and the
    /// same result is tested against each eligible spell effect in descending caster-level order (d20 + Alchemist level
    /// against 11 + the effect's caster level); the first effect that the check beats AND that is actually removed ends
    /// the dispel. A failed comparison, or a dispatch that removed nothing, moves on to the next effect. The native thrown
    /// bomb tries every buff with a fresh roll each; the existing Nalfeshnee targeted dispel documents why the native
    /// rule cannot reuse one roll. Dispel magic succeeds automatically against a spell the dispeller cast (review F13): an
    /// effect whose caster is the dispeller needs no check. For an infusion the dispeller is its creator, the alchemist
    /// whose Alchemist level is the check, also when another character fires a transferred infusion.
    /// </summary>
    internal static class TargetedDispelPolicy
    {
        internal static bool IsCandidate(bool isFromSpell, bool isNotDispelable)
        {
            return isFromSpell && !isNotDispelable;
        }

        internal static bool Beats(int casterLevel, int d20, int effectCasterLevel)
        {
            return casterLevel + d20 >= 11 + effectCasterLevel;
        }

        /// <summary>The dispeller's own spell is dispelled automatically; any other needs the shared check.</summary>
        internal static bool Succeeds(int casterLevel, int d20, int effectCasterLevel, bool castByDispeller)
        {
            return castByDispeller || Beats(casterLevel, d20, effectCasterLevel);
        }

        /// <summary>
        /// Walks the effects (already in descending caster-level order) with one check; returns the index actually removed,
        /// or -1. <paramref name="remove"/> performs one native removal and reports whether the effect is gone.
        /// </summary>
        internal static int Resolve(int casterLevel, int d20, int[] orderedEffectCasterLevels, Func<int, bool> remove)
        {
            if (orderedEffectCasterLevels == null) throw new ArgumentNullException("orderedEffectCasterLevels");
            return Resolve(casterLevel, d20, orderedEffectCasterLevels, new bool[orderedEffectCasterLevels.Length], remove);
        }

        /// <summary>As <see cref="Resolve(int,int,int[],Func{int,bool})"/>, with each effect's own-caster flag (the effect
        /// was cast by the dispeller): descending order, one shared roll, at most one actual removal.</summary>
        internal static int Resolve(int casterLevel, int d20, int[] orderedEffectCasterLevels, bool[] castByDispeller,
            Func<int, bool> remove)
        {
            if (orderedEffectCasterLevels == null) throw new ArgumentNullException("orderedEffectCasterLevels");
            if (castByDispeller == null || castByDispeller.Length != orderedEffectCasterLevels.Length)
                throw new ArgumentException("One own-caster flag per effect is required.", "castByDispeller");
            if (remove == null) throw new ArgumentNullException("remove");
            if (d20 < 1 || d20 > 20) throw new ArgumentOutOfRangeException("d20");
            for (int index = 0; index < orderedEffectCasterLevels.Length; index++)
            {
                if (!Succeeds(casterLevel, d20, orderedEffectCasterLevels[index], castByDispeller[index])) continue;
                if (remove(index)) return index;
            }
            return -1;
        }
    }
}
