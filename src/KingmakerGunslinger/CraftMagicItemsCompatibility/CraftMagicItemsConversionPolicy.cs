using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>One installed Craft Magic Items variant, as the mod manager
    /// lists it.</summary>
    internal sealed class CraftMagicItemsProviderState
    {
        internal CraftMagicItemsProviderState(string id, bool enabled,
            bool failed)
        {
            Id = id;
            Enabled = enabled;
            Failed = failed;
        }

        internal string Id { get; private set; }
        internal bool Enabled { get; private set; }
        internal bool Failed { get; private set; }
    }

    internal static class CraftMagicItemsProviderPolicy
    {
        /// <summary>The original mod and the Supplement, which replaces it.
        /// What either can do is still checked member by member.</summary>
        internal static readonly string[] ModIds =
            { "CraftMagicItems", "CraftMagicItemsSupplement" };

        internal const int None = -1;
        internal const int Ambiguous = -2;

        internal static bool IsProvider(string id)
        { return id != null && ModIds.Contains(id, StringComparer.Ordinal); }

        /// <summary>
        /// Index of the one provider to work with. Two that are both switched
        /// on is ambiguous; a switched-off or broken one never displaces a
        /// working one.
        /// </summary>
        internal static int Select(IList<CraftMagicItemsProviderState> entries)
        {
            int[] installed = Enumerable.Range(0, entries.Count)
                .Where(index => IsProvider(entries[index].Id)).ToArray();
            if (installed.Length == 0) return None;
            int[] working = installed.Where(index => entries[index].Enabled &&
                !entries[index].Failed).ToArray();
            return working.Length > 1 ? Ambiguous :
                working.Length == 1 ? working[0] : installed[0];
        }
    }

    internal enum FirearmReforgeDecision
    {
        Allowed = 0,
        LoadedRound = 1,
        CartridgeDoesNotFit = 2,
        Damaged = 3,
        BatteredOwner = 4
    }

    /// <summary>
    /// What reforging one firearm into another weapon may do to the round,
    /// the damage and the owner that belong to that firearm. Only a firearm
    /// can hold them, so any other result would destroy them for free.
    /// </summary>
    internal static class CraftMagicItemsConversionPolicy
    {
        internal static FirearmReforgeDecision DecideReforge(
            bool resultIsFirearm, int loadedRounds, bool resultHoldsRound,
            bool undamaged, bool battered)
        {
            if (resultIsFirearm)
                return loadedRounds > 0 && !resultHoldsRound ?
                    FirearmReforgeDecision.CartridgeDoesNotFit :
                    FirearmReforgeDecision.Allowed;
            if (battered) return FirearmReforgeDecision.BatteredOwner;
            if (loadedRounds > 0) return FirearmReforgeDecision.LoadedRound;
            return undamaged ? FirearmReforgeDecision.Allowed :
                FirearmReforgeDecision.Damaged;
        }

        /// <summary>Reliable works only on a firearm the owner may upgrade,
        /// Seeking only on a ranged weapon.</summary>
        /// <summary>The elven branched spear's own rule works on that type
        /// only, and a reforged weapon never keeps its type.</summary>
        internal static bool LosesQuality(bool reliable, bool seeking,
            bool spearRule, bool resultIsFirearm, bool resultIsRanged)
        {
            return spearRule || reliable && !resultIsFirearm ||
                seeking && !resultIsRanged;
        }
    }
}
