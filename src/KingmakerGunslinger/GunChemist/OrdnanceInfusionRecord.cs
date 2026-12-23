using System;
using System.Globalization;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// The temporary alchemical layer on one exact loaded firearm: who infused it and with which values, captured at the
    /// infused reload and never recomputed. The underlying loaded ammunition identity is stored separately (the firearm
    /// state token); expiry or loss of this record leaves that base load intact.
    /// </summary>
    internal sealed class OrdnanceInfusionRecord : IEquatable<OrdnanceInfusionRecord>
    {
        internal const int CurrentSchemaVersion = 2;

        /// <summary>Schema 2 plus the creator's bomb bonuses. Written only when there are any, so every other record stays
        /// readable by earlier versions; those drop a schema 3 layer and keep the base round.</summary>
        internal const int BonusSchemaVersion = 3;

        internal static bool IsKnownSchema(int version)
        {
            return version == 1 || version == CurrentSchemaVersion || version == BonusSchemaVersion;
        }

        /// <summary>No starred modifier was applied (the plain fire infusion).</summary>
        internal const int UnmodifiedCode = 0;

        internal OrdnanceInfusionRecord(int schemaVersion, string creatorId, int alchemistLevel,
            int intelligenceModifier, int dice, int saveDc, int modifierCode, int riderFlags,
            decimal appliedSeconds, decimal minimumEndSeconds, decimal expirySeconds, OrdnanceBombBonuses bonuses = null)
        {
            bonuses = bonuses ?? OrdnanceBombBonuses.None;
            if (!IsKnownSchema(schemaVersion))
                throw new NotSupportedException("Unknown ordnance infusion schema " + schemaVersion + ".");
            if ((schemaVersion == BonusSchemaVersion) == bonuses.IsNone)
                throw new ArgumentException("Bomb bonuses belong to schema 3 records only.", "bonuses");
            if (string.IsNullOrWhiteSpace(creatorId))
                throw new ArgumentException("An exact creator identity is required.", "creatorId");
            if (alchemistLevel < OrdnanceRules.MinimumAlchemistLevel ||
                alchemistLevel > OrdnanceRules.MaximumAlchemistLevel)
                throw new ArgumentOutOfRangeException("alchemistLevel");
            if (intelligenceModifier < -5 || intelligenceModifier > 30)
                throw new ArgumentOutOfRangeException("intelligenceModifier");
            if (dice != OrdnanceRules.Dice(alchemistLevel) + bonuses.Dice)
                throw new ArgumentException("The dice do not match the creator's Alchemist level.", "dice");
            if (saveDc != OrdnanceRules.SaveDc(alchemistLevel, intelligenceModifier) + bonuses.Dc)
                throw new ArgumentException("The save DC does not match the creator's values.", "saveDc");
            if (!OrdnanceModifierCodes.IsKnown(modifierCode)) throw new ArgumentOutOfRangeException("modifierCode");
            if (riderFlags < 0 || (riderFlags & ~OrdnanceRiderFlags.Known) != 0)
                throw new ArgumentOutOfRangeException("riderFlags");
            if (OrdnanceRiderFlags.Has(riderFlags, OrdnanceRiderFlags.DispellingBomb) &&
                modifierCode != UnmodifiedCode && !DispellingCompatibility.Compatible(modifierCode))
                throw new ArgumentException("Dispelling Bomb cannot be combined with this starred modifier.", "riderFlags");
            if (appliedSeconds < 0) throw new ArgumentOutOfRangeException("appliedSeconds");
            if (minimumEndSeconds < appliedSeconds) throw new ArgumentOutOfRangeException("minimumEndSeconds");
            if (expirySeconds < minimumEndSeconds) throw new ArgumentOutOfRangeException("expirySeconds");

            SchemaVersion = schemaVersion;
            CreatorId = creatorId;
            AlchemistLevel = alchemistLevel;
            IntelligenceModifier = intelligenceModifier;
            Dice = dice;
            SaveDc = saveDc;
            ModifierCode = modifierCode;
            RiderFlags = riderFlags;
            AppliedSeconds = appliedSeconds;
            MinimumEndSeconds = minimumEndSeconds;
            ExpirySeconds = expirySeconds;
            Bonuses = bonuses;
        }

        internal int SchemaVersion { get; private set; }
        internal string CreatorId { get; private set; }
        internal int AlchemistLevel { get; private set; }
        internal int IntelligenceModifier { get; private set; }
        internal int Dice { get; private set; }
        internal int SaveDc { get; private set; }
        internal int ModifierCode { get; private set; }
        internal int RiderFlags { get; private set; }
        internal decimal AppliedSeconds { get; private set; }
        internal decimal MinimumEndSeconds { get; private set; }
        internal decimal ExpirySeconds { get; private set; }

        /// <summary>The bomb bonuses already included in <see cref="Dice"/> and <see cref="SaveDc"/>, plus the separate
        /// direct-hit damage.</summary>
        internal OrdnanceBombBonuses Bonuses { get; private set; }

        internal TimeSpan Deadline { get { return TimeSpan.FromTicks((long)(ExpirySeconds * TimeSpan.TicksPerSecond)); } }

        /// <summary>The direct extra fire packet's flat bonus (the creator's Intelligence modifier).</summary>
        internal int DamageBonus { get { return IntelligenceModifier; } }

        internal int MinimumDamage
        { get { return Math.Max(0, Dice + IntelligenceModifier); } }

        /// <summary>Creates the record for an infused reload committed at <paramref name="appliedSeconds"/> of game time.</summary>
        internal static OrdnanceInfusionRecord Create(string creatorId, int alchemistLevel, int intelligenceModifier,
            int modifierCode, int riderFlags, decimal appliedSeconds, OrdnanceBombBonuses bonuses = null)
        {
            bonuses = bonuses ?? OrdnanceBombBonuses.None;
            OrdnanceLifetime lifetime = OrdnanceLifetimePolicy.Compute(appliedSeconds, intelligenceModifier);
            return new OrdnanceInfusionRecord(bonuses.IsNone ? CurrentSchemaVersion : BonusSchemaVersion, creatorId,
                alchemistLevel, intelligenceModifier, OrdnanceRules.Dice(alchemistLevel) + bonuses.Dice,
                OrdnanceRules.SaveDc(alchemistLevel, intelligenceModifier) + bonuses.Dc, modifierCode, riderFlags,
                appliedSeconds, lifetime.MinimumEndSeconds, lifetime.ExpirySeconds, bonuses);
        }

        /// <summary>True from the expiry instant on. A shot committed before expiry keeps its own snapshot.</summary>
        internal bool IsExpiredAt(decimal gameSeconds)
        {
            return gameSeconds >= ExpirySeconds;
        }

        internal long RemainingSecondsAt(decimal gameSeconds)
        {
            return (long)Math.Ceiling(Math.Max(0m, ExpirySeconds - gameSeconds));
        }

        public bool Equals(OrdnanceInfusionRecord other)
        {
            return !ReferenceEquals(other, null) && SchemaVersion == other.SchemaVersion &&
                string.Equals(CreatorId, other.CreatorId, StringComparison.Ordinal) &&
                AlchemistLevel == other.AlchemistLevel && IntelligenceModifier == other.IntelligenceModifier &&
                Dice == other.Dice && SaveDc == other.SaveDc && ModifierCode == other.ModifierCode &&
                RiderFlags == other.RiderFlags && AppliedSeconds == other.AppliedSeconds &&
                MinimumEndSeconds == other.MinimumEndSeconds && ExpirySeconds == other.ExpirySeconds &&
                Bonuses.Equals(other.Bonuses);
        }

        public override bool Equals(object obj) { return Equals(obj as OrdnanceInfusionRecord); }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = StringComparer.Ordinal.GetHashCode(CreatorId);
                hash = hash * 397 ^ AlchemistLevel;
                hash = hash * 397 ^ IntelligenceModifier;
                hash = hash * 397 ^ ModifierCode;
                hash = hash * 397 ^ RiderFlags;
                hash = hash * 397 ^ AppliedSeconds.GetHashCode();
                return hash * 397 ^ ExpirySeconds.GetHashCode();
            }
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,
                "creator={0};level={1};int={2};dice={3}d6;dc={4};modifier={5};riders={6};applied={7};minimumEnd={8};expiry={9}",
                CreatorId, AlchemistLevel, IntelligenceModifier, Dice, SaveDc, ModifierCode, RiderFlags,
                AppliedSeconds, MinimumEndSeconds, ExpirySeconds) + (Bonuses.IsNone ? string.Empty : ";bombBonuses=" + Bonuses);
        }
    }

    /// <summary>
    /// Fixed-width integer encoding of a record, so the Kingmaker adapter can store it in the native, serialized integer
    /// slots of the infusion enchantment's own context. The creator is stored separately (the context's caster
    /// reference). Decoding validates every value and rejects an unknown schema rather than guessing.
    /// </summary>
    internal static class OrdnanceInfusionRecordCodec
    {
        internal const int SlotCount = 10;

        internal const int SchemaSlot = 0;
        internal const int LevelSlot = 1;
        internal const int IntelligenceSlot = 2;
        internal const int DiceSlot = 3;
        internal const int DcSlot = 4;
        internal const int ModifierSlot = 5;
        internal const int RiderSlot = 6;
        internal const int AppliedSlot = 7;
        // Schema 1 stored the whole-second minimum here. Schema 2 stores the common tick
        // fraction of all three timestamps. Durations are always whole rounds.
        internal const int MinimumOrFractionSlot = 8;
        internal const int ExpirySlot = 9;

        internal static int[] Encode(OrdnanceInfusionRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            var slots = new int[SlotCount];
            slots[SchemaSlot] = record.SchemaVersion;
            slots[LevelSlot] = record.AlchemistLevel;
            slots[IntelligenceSlot] = record.IntelligenceModifier;
            slots[DiceSlot] = record.Dice;
            slots[DcSlot] = record.SaveDc;
            slots[ModifierSlot] = record.ModifierCode;
            // Schema 3 shares this slot with the bomb bonuses, which are already counted in the dice and the DC.
            slots[RiderSlot] = record.Bonuses.Pack(record.RiderFlags);
            slots[AppliedSlot] = Seconds(record.AppliedSeconds);
            slots[MinimumOrFractionSlot] = record.SchemaVersion == 1 ? Seconds(record.MinimumEndSeconds)
                : (int)((record.AppliedSeconds % 1m) * TimeSpan.TicksPerSecond);
            slots[ExpirySlot] = Seconds(record.ExpirySeconds);
            return slots;
        }

        /// <summary>Decodes, or returns null with a reason when the slots do not hold a valid current record.</summary>
        internal static OrdnanceInfusionRecord TryDecode(string creatorId, int[] slots, out string rejection)
        {
            rejection = null;
            if (slots == null || slots.Length != SlotCount)
            {
                rejection = "The infusion carried " + (slots == null ? "no" : slots.Length.ToString(CultureInfo.InvariantCulture)) +
                    " integer slots; " + SlotCount + " are required.";
                return null;
            }
            if (!OrdnanceInfusionRecord.IsKnownSchema(slots[SchemaSlot]))
            {
                rejection = "Unknown infusion schema " + slots[SchemaSlot].ToString(CultureInfo.InvariantCulture) + ".";
                return null;
            }
            try
            {
                decimal applied = slots[AppliedSlot];
                decimal minimum = slots[MinimumOrFractionSlot];
                decimal expiry = slots[ExpirySlot];
                int riders = slots[RiderSlot];
                OrdnanceBombBonuses bonuses = slots[SchemaSlot] == OrdnanceInfusionRecord.BonusSchemaVersion
                    ? OrdnanceBombBonuses.Unpack(riders, out riders) : OrdnanceBombBonuses.None;
                if (slots[SchemaSlot] != 1)
                {
                    int ticks = slots[MinimumOrFractionSlot];
                    if (ticks < 0 || ticks >= TimeSpan.TicksPerSecond)
                        throw new ArgumentOutOfRangeException("ticks");
                    decimal fraction = ticks / (decimal)TimeSpan.TicksPerSecond;
                    applied += fraction;
                    expiry += fraction;
                    minimum = applied + OrdnanceLifetimePolicy.MinimumRounds * OrdnanceLifetimePolicy.SecondsPerRound;
                }
                return new OrdnanceInfusionRecord(slots[SchemaSlot], creatorId, slots[LevelSlot], slots[IntelligenceSlot],
                    slots[DiceSlot], slots[DcSlot], slots[ModifierSlot], riders, applied, minimum, expiry, bonuses);
            }
            catch (Exception exception)
            {
                rejection = "Invalid infusion record: " + exception.Message;
                return null;
            }
        }

        private static int Seconds(decimal value)
        {
            if (value < 0 || value > int.MaxValue) throw new ArgumentOutOfRangeException("value");
            return (int)value;
        }
    }

    internal sealed class OrdnanceLifetime
    {
        internal OrdnanceLifetime(decimal minimumEndSeconds, decimal expirySeconds)
        {
            MinimumEndSeconds = minimumEndSeconds;
            ExpirySeconds = expirySeconds;
        }

        internal decimal MinimumEndSeconds { get; private set; }
        internal decimal ExpirySeconds { get; private set; }
    }

    /// <summary>
    /// Infusion lifetime: the creator's Intelligence modifier in rounds, never ending before the end of the creator's
    /// following turn. Proposed Kingmaker default: that lower bound is two full rounds (12 seconds) of game time after
    /// the infused reload, the latest instant the following turn can end. It never ends early and extends the bound by
    /// less than one round. Game time is the engine's own clock, so pause stops it, travel and rest advance it, and no
    /// event restarts it.
    /// </summary>
    internal static class OrdnanceLifetimePolicy
    {
        internal const int SecondsPerRound = 6;
        internal const int MinimumRounds = 2;

        internal static OrdnanceLifetime Compute(decimal appliedSeconds, int intelligenceModifier)
        {
            if (appliedSeconds < 0) throw new ArgumentOutOfRangeException("appliedSeconds");
            decimal minimumEnd = appliedSeconds + MinimumRounds * SecondsPerRound;
            decimal byIntelligence = appliedSeconds + Math.Max(0, intelligenceModifier) * (long)SecondsPerRound;
            return new OrdnanceLifetime(minimumEnd, Math.Max(minimumEnd, byIntelligence));
        }
    }
}
