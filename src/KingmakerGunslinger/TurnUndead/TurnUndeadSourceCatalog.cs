using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.TurnUndead
{
    internal enum TurnUndeadSourceKind
    {
        Cleric,
        Paladin,
        Hospitaler,
        Empyreal
    }

    /// <summary>
    /// The saving-throw statistic named by a source's own channel rules. Kept
    /// engine-free so the domain suite can check the mapping; the native
    /// adapter maps it to StatType.
    /// </summary>
    internal enum TurnUndeadDcStat
    {
        Charisma,
        Wisdom
    }

    /// <summary>
    /// One verified native positive-channel source. Every value here was read
    /// from the installed game's blueprints and printed channel rules (see
    /// docs/TURN-UNDEAD-IMPLEMENTATION-RECORD.md, source contract table):
    /// the qualifying feature, the pool it already spends, the number of uses
    /// one channel costs, the class whose level sets the DC, the statistic the
    /// source's printed DC names, and the native heal/harm actions whose
    /// restrictions the new action keeps.
    /// </summary>
    internal sealed class TurnUndeadSourceContract
    {
        internal TurnUndeadSourceContract(TurnUndeadSourceKind kind, string key,
            string displayName, string sourceFeatureGuid, string resourceGuid,
            int resourceCost, string dcClassGuid, string dcClassName,
            TurnUndeadDcStat dcStat, string nativeHarmGuid, string nativeHealGuid,
            bool requiresLawfulGood)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("key");
            if (resourceCost < 1) throw new ArgumentOutOfRangeException("resourceCost");
            Kind = kind;
            Key = key;
            DisplayName = displayName;
            SourceFeatureGuid = RequireGuid(sourceFeatureGuid, "sourceFeatureGuid");
            ResourceGuid = RequireGuid(resourceGuid, "resourceGuid");
            ResourceCost = resourceCost;
            DcClassGuid = RequireGuid(dcClassGuid, "dcClassGuid");
            DcClassName = dcClassName;
            DcStat = dcStat;
            NativeHarmGuid = RequireGuid(nativeHarmGuid, "nativeHarmGuid");
            NativeHealGuid = RequireGuid(nativeHealGuid, "nativeHealGuid");
            RequiresLawfulGood = requiresLawfulGood;
        }

        internal TurnUndeadSourceKind Kind { get; private set; }
        internal string Key { get; private set; }
        internal string DisplayName { get; private set; }
        internal string SourceFeatureGuid { get; private set; }
        internal string ResourceGuid { get; private set; }
        internal int ResourceCost { get; private set; }
        internal string DcClassGuid { get; private set; }
        internal string DcClassName { get; private set; }
        internal TurnUndeadDcStat DcStat { get; private set; }
        internal string NativeHarmGuid { get; private set; }
        internal string NativeHealGuid { get; private set; }
        internal bool RequiresLawfulGood { get; private set; }

        /// <summary>Manifest symbol of the directly granted, pinnable action.</summary>
        internal string DirectAbilitySymbol
        { get { return TurnUndeadSourceCatalog.SymbolPrefix + DisplayName + ".Ability"; } }

        /// <summary>
        /// Manifest symbol of the never-granted child placed under a loaded
        /// provider's positive-harm wrapper. Each source owns its own child, so
        /// no blueprint's Parent is shared between incompatible wrappers.
        /// </summary>
        internal string MenuChildSymbol
        { get { return TurnUndeadSourceCatalog.SymbolPrefix + DisplayName + ".MenuChild"; } }

        private static string RequireGuid(string value, string name)
        {
            if (value == null || value.Length != 32 ||
                value.Any(c => !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')))
                throw new ArgumentException("A lowercase 32-character GUID is required.", name);
            return value;
        }
    }

    internal static class TurnUndeadSourceCatalog
    {
        internal const string SymbolPrefix = "KMG.Feats.TurnUndead.";
        internal const string FeatSymbol = "KMG.Feats.TurnUndead.Feat";
        internal const string FleeingBuffSymbol = "KMG.Feats.TurnUndead.Fleeing";

        internal const string ClericClassGuid = "67819271767a9dd4fbfd4ae700befea0";
        internal const string PaladinClassGuid = "bfa11238e7ae3544bbeb4d0b92e897ec";
        internal const string SorcererClassGuid = "b3a505fb61437dc4097f43c3f8f9a4cf";

        /// <summary>Native wizard necromancer ability that must stay untouched.</summary>
        internal const string WizardTurnUndeadGuid = "71b8898b1d26d654b9a3eeac87e3e2f8";
        internal const string WizardTurnUndeadResourceGuid = "16394ff73175b5745957750040a2c99e";
        /// <summary>Native undead-turning flight buff: read-only donor of its icon/name.</summary>
        internal const string NativeFrightenedUndeadGuid = "1265c0b27ef559c4e980a900dfc68d1e";
        internal const string UndeadTypeGuid = "734a29b693e9ec346ba2951b27987e33";
        /// <summary>Native Selective Channel feat; every native harm channel limits itself to enemy undead when the caster has it.</summary>
        internal const string SelectiveChannelGuid = "fd30c69417b434d47b6b03b9c1f568ff";
        internal const string ChannelResistanceFourGuid = "a9ac84c6f48b491438f91bb237bc9212";
        internal const string BasicFeatSelectionGuid = "247a4068296e8be42890143f451b4b45";

        // Exact base roles observed in the installed CotW registry. These are
        // identity anchors for existing saved wrapper children, never admission rules.
        // The native pairs and Paladin Extra are declared in their own contracts.
        internal static readonly (string Harm, string Heal)[] VerifiedCotwCounterparts =
        {
            ("8ea5dcf34e804f0faef4a67a111e3b1f", "92b46cd51e2644aa9a30e9838ec2c0a8"), // AntipaladinChannelPositiveEnergyFeature
            ("b62dda5369c04761bcf3480da48565ac", "a00f85bbc97e4ea894ec75f2e05bd2c4"), // AntipaladinChannelPositiveEnergyFeature
            ("4ca35352f0eb49a49faf4a1057ed5d6e", "b305df2f8ec34684867db7402677388b"), // WitchChannelPositive
            ("51066c0e76364f5e8c734b676a66c667", "7ed616f7c4df4ac1add174c335f29217"), // SunsingerChannelPositiveEnergyFeature
            ("0013d37dd8b247b496cfe4c5853e4cf6", "993d03a1c8b84a0c8d1ce3ee4c375a1e"), // ChannelOracleRevelationFeature
            ("2c8aea7216dd4d91b496d8687d83f244", "0164b4d7a42542de94f9d4e67df55853"), // OracleSpiritGuideLifeSpiritChannelPositiveEnergyFeature
            ("597a3cffea514de1b77c7e6ecd0d79cf", "ca001ba32a274c9aaa06591c2a9ffcba"), // PriestOfTheFallenChannelPositive
            ("c1f06365791c4aa9a7481ea1253efaab", "dc6f1e4db2d946b199c76567d27d7e40"), // ShamanLifeSpiritChannelPositiveEnergyFeature
            ("54ae81c16e6d47d1b1951232c20f1956", "09750c9def1049e9a577ac732018eb6c"), // ShamanWitchDoctorChannelPositiveEnergyFeature
            ("fab32600dbb14a07bb69834d56265e68", "f76af8187d9b4f6daad302e9cb1e468c"), // SpiritSummonerLifeSpiritChannelPositiveEnergyFeature
            ("a3a954850142480d843e650d578ff210", "5d20cd71566d4e2d8a2fd2de5d63454b"), // WarpriestChannelPositiveEnergyFeature
            ("2f22717ec541494aa20cebc6ef6a4e89", "29494451353c421e90a7684b02858c43"), // WarpriestChannelPositiveEnergyFeature
            ("441a66a2e5ca4b1d8751701318e99230", "0b7dc5c93862464786ca12278304fe8c"), // EvangelistChannelPositiveEnergyFeature
            ("6192d947f56345b0a337a4e8c31a84a1", "b6cb421c14734585ade6acd6faf70143"), // SpiritWhispererLifeSpiritChannelPositiveEnergyFeature
        };

        // Observed native submenu identities. Used only to resolve ownership of an
        // already verified AddFacts edge when a named acquisition moves.
        internal static readonly (string Donor, string Wrapper)[] VerifiedCotwWrappers =
        {
            ("0013d37dd8b247b496cfe4c5853e4cf6", "1b61a561f2b14f348c3d76c1460fd9ae"),
            ("0164b4d7a42542de94f9d4e67df55853", "ceb060c34e76412fb88f2af0ae7a208f"),
            ("09750c9def1049e9a577ac732018eb6c", "f18a667601074a39970c77d527104d60"),
            ("0b7dc5c93862464786ca12278304fe8c", "1bb25315d68f4ecb99abe01c38e0e086"),
            ("279447a6bf2d3544d93a0a39c3b8e91d", "7168998a2f8342c088c5bf41263d4e60"),
            ("29494451353c421e90a7684b02858c43", "0ea2c6ea0bcd4675b6a25e2e6f51b2e7"),
            ("2c8aea7216dd4d91b496d8687d83f244", "8d7193bb6a114bac8df125b819ac24d8"),
            ("2f22717ec541494aa20cebc6ef6a4e89", "dc2c579a41c54b2bbfd0b0a1b69207d3"),
            ("441a66a2e5ca4b1d8751701318e99230", "ef88ba76471444039f2cc90926a5c749"),
            ("4937473d1cfd7774a979b625fb833b47", "8704cf08891447819530919ec97f9187"),
            ("4ca35352f0eb49a49faf4a1057ed5d6e", "36666e13fd00479ba2208ada8e97ff44"),
            ("51066c0e76364f5e8c734b676a66c667", "a4c37609ff354f2aab1f96ba5bcfa475"),
            ("54ae81c16e6d47d1b1951232c20f1956", "58d83a57914f4c1db22d1e3d010c2d63"),
            ("597a3cffea514de1b77c7e6ecd0d79cf", "69bb31ba70a3470aaf25be18a33c7bed"),
            ("5d20cd71566d4e2d8a2fd2de5d63454b", "0ea2c6ea0bcd4675b6a25e2e6f51b2e7"),
            ("6192d947f56345b0a337a4e8c31a84a1", "17574dd02aca442780f95f147bca89ad"),
            ("7ed616f7c4df4ac1add174c335f29217", "5e5ddf03d8c64050a1ed69b36bbde8a0"),
            ("8ea5dcf34e804f0faef4a67a111e3b1f", "627a958c8a2744ddaca26ce30155fc56"),
            ("92b46cd51e2644aa9a30e9838ec2c0a8", "069865fe81024550987e86a024f0c0aa"),
            ("993d03a1c8b84a0c8d1ce3ee4c375a1e", "06838fe9f11c469ab7b9e08ea6b7f184"),
            ("a00f85bbc97e4ea894ec75f2e05bd2c4", "069865fe81024550987e86a024f0c0aa"),
            ("a3a954850142480d843e650d578ff210", "dc2c579a41c54b2bbfd0b0a1b69207d3"),
            ("b305df2f8ec34684867db7402677388b", "bdad61ea3ed8446b85d895bf5032aab6"),
            ("b62dda5369c04761bcf3480da48565ac", "627a958c8a2744ddaca26ce30155fc56"),
            ("b6cb421c14734585ade6acd6faf70143", "528ed0bb05e84bccbfb78fe6b082147d"),
            ("c1f06365791c4aa9a7481ea1253efaab", "c6798facae234a6d9b16f3bc7c8ab28b"),
            ("c2d7e09fb9484d09932e62b6ed8339d1", "8704cf08891447819530919ec97f9187"),
            ("ca001ba32a274c9aaa06591c2a9ffcba", "71ad07d1fe624d62b4b0426b743f7147"),
            ("cc17243b2185f814aa909ac6b6599eaa", "f4f2311c4bf64f5ebbeca50ae200ebc2"),
            ("d2d8193d87fa4e5a830516d9c009347a", "68b9675d27a8471a94b7b312024eabef"),
            ("dc6f1e4db2d946b199c76567d27d7e40", "329f58fe5cc245a8bdf66c338ce1b2ba"),
            ("e1536ee240c5d4141bf9f9485a665128", "c749d0f093554b918523fc2054a9d1d6"),
            ("f1cf7fb96724480bbfc9b1d1c5ba0097", "3b9bc8cd4a7a4ac18e875c446cbbb57a"),
            ("f76af8187d9b4f6daad302e9cb1e468c", "a803e3ffe68446a89b7f2fb80d8836bd"),
            ("fab32600dbb14a07bb69834d56265e68", "22d35da44e7343f5af41d4676d65dbb1"),
        };

        /// <summary>
        /// Call of the Wild's alternate payment route for the ordinary paladin source (owner
        /// amendment 1, 2026-11-28): CotW's PaladinChannelEnergyHarmUndeadExtra spends one use of
        /// PaladinExtraChannelResource (the pool its Extra Channel (Paladin) feat raises) instead
        /// of two uses of lay on hands, under the same paladin positive-harm wrapper. Turn gains
        /// a matching paladin child that spends that pool; it exists only when CotW defines the
        /// route (no pool is created, refilled or borrowed).
        /// </summary>
        internal const string PaladinExtraHealGuid = "f90d7ae6ed8b480cb72a93689bb8d88d";
        internal const string PaladinExtraHarmGuid = "c2d7e09fb9484d09932e62b6ed8339d1";
        internal const string PaladinExtraResourceGuid = "e5995b0657a841f993052fdb1cc566dd";
        internal const string PaladinExtraWrapperGuid = "8704cf08891447819530919ec97f9187";
        internal const int PaladinExtraCost = 1;
        internal const string PaladinExtraMenuChildSymbol = "KMG.Feats.TurnUndead.PaladinExtra.MenuChild";

        private static readonly TurnUndeadSourceContract[] Sources =
        {
            new TurnUndeadSourceContract(TurnUndeadSourceKind.Cleric, "cleric", "Cleric",
                "a79013ff4bcd4864cb669622a29ddafb", "5e2bba3e07c37be42909a12945c27de7", 1,
                ClericClassGuid, "cleric", TurnUndeadDcStat.Charisma,
                "279447a6bf2d3544d93a0a39c3b8e91d", "f5fc9a1a2a3c1a946a31b320d1dd31b2", false),
            new TurnUndeadSourceContract(TurnUndeadSourceKind.Paladin, "paladin", "Paladin",
                "cb6d55dda5ab906459d18a435994a760", "9dedf41d995ff4446a181f143c3db98c", 2,
                PaladinClassGuid, "paladin", TurnUndeadDcStat.Charisma,
                "4937473d1cfd7774a979b625fb833b47", "6670f0f21a1d7f04db2b8b115e8e6abf", true),
            new TurnUndeadSourceContract(TurnUndeadSourceKind.Hospitaler, "hospitaler", "Hospitaler",
                "a9ab1bbc79ecb174d9a04699986ce8d5", "b0e0c7716ab27c64fb4b131c9845c596", 1,
                PaladinClassGuid, "hospitaler (paladin)", TurnUndeadDcStat.Charisma,
                "cc17243b2185f814aa909ac6b6599eaa", "0c0cf7fcb356d2448b7d57f2c4db3c0c", true),
            new TurnUndeadSourceContract(TurnUndeadSourceKind.Empyreal, "empyreal", "Empyreal",
                "7d49d7f590dc9a948b3bd1c8b7979854", "f9af9354fb8a79649a6e512569387dc5", 1,
                SorcererClassGuid, "sorcerer", TurnUndeadDcStat.Wisdom,
                "e1536ee240c5d4141bf9f9485a665128", "574cf074e8b65e84d9b69a8c6f1af27b", false),
        };

        internal static IReadOnlyList<TurnUndeadSourceContract> All { get { return Sources; } }

        internal static TurnUndeadSourceContract Require(TurnUndeadSourceKind kind)
        { return Sources.Single(value => value.Kind == kind); }

        internal static IEnumerable<string> AllSymbols()
        {
            yield return FeatSymbol;
            yield return FleeingBuffSymbol;
            foreach (TurnUndeadSourceContract source in Sources)
            {
                yield return source.DirectAbilitySymbol;
                yield return source.MenuChildSymbol;
            }
            yield return PaladinExtraMenuChildSymbol;
        }
    }
}
