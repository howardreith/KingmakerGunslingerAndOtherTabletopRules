using System;
using System.Collections.Generic;
using System.Linq;

namespace KmgLoaderCompatHarness
{
    internal static class BrownFurCombinationIdentity
    {
        internal const string Cotw = "CallOfTheWild";
        internal const string FavoredClass = "ZFavoredClass";
        internal const string CotwVersion = "1.14.4c-2.1";
        internal const string FavoredClassVersion = "1.3.1";
        internal const string CotwSha256 = "4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915";
        internal const string FavoredClassSha256 = "dcd3adf98d1a04c30d772381e7c56ce4beff35a98bcea165aff206a2f0aac26c";
        internal const string Specialist = "SpellSpecialistArcanistArchetype";
        internal const string Unlettered = "UnletteredArcanistArchetype";
        internal const string Triple = Specialist + "," + Unlettered;
        internal const string BrownFurConstituent = "KMG_BrownFurTransmuter_Archetype";
        internal const string ConsumeSpells = "52fefa6920c946c2a8c0d857ddd2411e";
        internal const string Exploit = "fe81454115cc43cfbae8c960df60a2ac";
        internal const string Familiar = "6c1370723519464ebd01406dc3b399ea";
        internal const string UnletteredPreparationBook = "f0f72c9fd15046cbb20b15851fbc7752";
        internal const string UnletteredCastingBook = "7c83e4d8c1db4d21b6b32c9540f25128";
        internal const string PowerfulChange = "b3bbed7e12463e4c434cd81eda7ab2dd";
        internal const string ShareTransmutation = "b7e929dac874cd22d173ee8f4fe0bfa4";
        internal const string BullsStrengthSpell = "4c3d08935262b6544ae97599b3a9556d";
        internal const string ReducePersonSpell = "4e0e9aba6447d514f88eff1464cc4763";
        internal const string EruptivePustulesSpell = "1cecb7fa6822499b8a1389f4969e6e60";
        internal const string BaseCantrips = "3a5bd474be40421484c1aeb9d79870c9";
        internal const string BaseCasting = "739ec3dd86d844ec95ba72848eab7995";
        internal const string WitchCantrips = "532ce6fd6fad4e1d9316785bcc09b02f";
        internal const string WitchCasting = "10a4753fe32b4aca9aedac59bfaf0580";
        internal const string SignatureDismiss = "30c8d515922b4082bede87df842700a9";
        internal const string SignatureMetamagic = "d8d18f8941704d5ca69537462159ece5";

        internal static readonly IReadOnlyDictionary<string, string> WrapperIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [Specialist] = "753ccc40ae29f6c71c433293315b4fb6",
                [Triple] = "1e94108befebb3728ec03be1a6ee70db",
                [Unlettered] = "c152b2a965d9f4f0105d562aeba2ac44"
            };

        private static readonly IReadOnlyDictionary<string, int> SignatureLevels =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["c143b68430ce4ca3b64981dd8c21c7d3"] = 1,
                ["c0310d1a955745168600bb0dc5bf7ea2"] = 4,
                ["5930e972b3244d31bbb3a6a552f98492"] = 6,
                ["3df163efa7c54214a82664a6ef1f2423"] = 8
            };

        internal static IEnumerable<string> WitnessFeatureIds => SignatureLevels.Keys.Concat(
            new[] { Familiar, Exploit, ConsumeSpells, PowerfulChange, ShareTransmutation, BaseCantrips, BaseCasting,
                WitchCantrips, WitchCasting, SignatureDismiss, SignatureMetamagic });

        internal static bool ProviderMatches(string id, string version, string sha256, bool active)
        {
            if (!active) return false;
            switch (id)
            {
                case Cotw: return version == CotwVersion && sha256 == CotwSha256;
                case FavoredClass: return version == FavoredClassVersion && sha256 == FavoredClassSha256;
                default: return false;
            }
        }

        internal static int? ExpectedSelectionCount(string key, string selectionId, int level)
        {
            if (selectionId == Exploit)
                return key == Unlettered && (level == 1 || level == 7) ? 1 : 0;
            if (selectionId == Familiar)
                return key != Specialist && level == 1 ? 1 : 0;
            if (SignatureLevels.TryGetValue(selectionId, out int signatureLevel))
                return key != Unlettered && level == signatureLevel ? 1 : 0;
            return null;
        }

        internal static bool OneConsumeSpells(int contributingEntries, int observedFacts, int rank)
        {
            return contributingEntries == 1 && observedFacts == 1 && rank == 1;
        }

        // Source-level shape of the pinned provider's selected balance-fixes boundaries.
        internal static bool ConstituentEntriesMatch(string constituent, string feature, int level, int adds, int removes)
        {
            bool expectedAddition =
                (constituent == Unlettered && level == 1 &&
                    (feature == ConsumeSpells || feature == Familiar || feature == WitchCantrips || feature == WitchCasting)) ||
                (constituent == Specialist && level == 1 && (feature == SignatureDismiss || feature == SignatureMetamagic)) ||
                (constituent == Specialist && SignatureLevels.TryGetValue(feature, out int signature) && level == signature) ||
                (constituent == BrownFurConstituent && ((feature == PowerfulChange && level == 3) ||
                    (feature == ShareTransmutation && level == 9)));
            bool expectedRemoval =
                (constituent == Unlettered && level == 1 &&
                    (feature == ConsumeSpells || feature == BaseCantrips || feature == BaseCasting)) ||
                (feature == Exploit && ((constituent == BrownFurConstituent && level == 4) ||
                    (constituent == Specialist && (level == 1 || level == 7))));
            return adds == (expectedAddition ? 1 : 0) && removes == (expectedRemoval ? 1 : 0);
        }

        internal static bool ChoiceMatches(int count, int rank)
        {
            return count == 1 && rank == 1;
        }

        internal static bool PowerfulChangeMatches(bool canonical, string spell, string score, int ordinaryValue,
            int armedValue, string ordinaryDescriptor, string armedDescriptor)
        {
            string descriptor = canonical ? "Enhancement" : "Size";
            return spell == (canonical ? BullsStrengthSpell : ReducePersonSpell) &&
                score == (canonical ? "Strength" : "Dexterity") &&
                ordinaryValue == (canonical ? 4 : 2) && armedValue == (canonical ? 6 : 2) &&
                ordinaryDescriptor == descriptor && armedDescriptor == descriptor;
        }

        internal static bool ShareTargetingMatches(string normalAnchor, string armedAnchor,
            bool armed, bool ordinaryAlly, bool armedAlly, bool armedSelf, bool balanceUnchanged)
        {
            return normalAnchor == "Owner" && armedAnchor == "Unit" && armed && !ordinaryAlly &&
                armedAlly && armedSelf && balanceUnchanged;
        }

        internal static bool ShareRecipientMatches(int allyEffects, int casterEffects)
        {
            return allyEffects == 1 && casterEffects == 0;
        }
    }
}
