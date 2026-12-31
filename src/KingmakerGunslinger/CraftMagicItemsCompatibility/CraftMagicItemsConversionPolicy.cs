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

    internal enum CraftedResultDecision
    {
        Allowed = 0,
        NotCreatable = 1,
        NamedNotOwned = 2,
        LosesHistory = 3,
        ChangesType = 4
    }

    internal enum CraftedResultStage
    {
        /// <summary>A new item, or an upgrade of an owned one.</summary>
        Crafted = 0,
        /// <summary>The plain type an item is about to be reforged into.
        /// </summary>
        ReforgeTarget = 1,
        /// <summary>The finished reforged item.</summary>
        Reforged = 2
    }

    /// <summary>What a crafting operation may turn into what. The same rule
    /// decides the lists the player chooses from and the finished item.
    /// </summary>
    internal static class CraftMagicItemsResultPolicy
    {
        /// <param name="source">The item that is upgraded or converted, or
        /// null for a new one.</param>
        /// <param name="sourceNamed">The named weapon behind the source.
        /// </param>
        /// <param name="ownType">The source or the result is a type of this
        /// mod, or the source is a named weapon.</param>
        /// <param name="creatable">The result's type may be made from
        /// nothing: its module is on and it has a creation base.</param>
        internal static CraftedResultDecision Decide(object source,
            object sourceNamed, object resultNamed, bool ownType,
            bool sameType, bool creatable, CraftedResultStage stage)
        {
            bool target = stage == CraftedResultStage.ReforgeTarget;
            if (resultNamed != null && (target || !ReferenceEquals(
                    resultNamed, sourceNamed)))
                return CraftedResultDecision.NamedNotOwned;
            if ((source == null || stage != CraftedResultStage.Crafted) &&
                !creatable) return CraftedResultDecision.NotCreatable;
            if (sourceNamed != null && resultNamed == null && !target)
                return CraftedResultDecision.LosesHistory;
            return source != null && stage == CraftedResultStage.Crafted &&
                ownType && !sameType ? CraftedResultDecision.ChangesType :
                CraftedResultDecision.Allowed;
        }
    }

    internal enum FirearmRecordProblem
    {
        None = 0,
        UnclearLoad = 1,
        UnreadableInfusion = 2,
        InfusionWithoutRound = 3,
        ContradictoryResult = 4
    }

    /// <summary>Whether the round, owner and paid infusion of a firearm can
    /// move to the item that replaces it without a guess. An infusion that ran
    /// out is not live; it simply stays behind.</summary>
    internal static class FirearmTransferPolicy
    {
        internal static FirearmRecordProblem Source(int loadRecords,
            int loadedRounds, bool infusionUnreadable, bool infusionLive)
        {
            return loadRecords > 1 ? FirearmRecordProblem.UnclearLoad :
                infusionUnreadable ? FirearmRecordProblem.UnreadableInfusion :
                infusionLive && loadedRounds == 0 ? FirearmRecordProblem
                    .InfusionWithoutRound : FirearmRecordProblem.None;
        }

        /// <summary>The crafting mod may have moved a record already. Each one
        /// on the result must then equal the one on the source; a result that
        /// holds something the source lacks is refused.</summary>
        internal static FirearmRecordProblem Result(IList<string> sourceLoad,
            IList<string> resultLoad, string sourceOwner, string resultOwner,
            bool infusionAbsent, bool infusionEqual)
        {
            return resultLoad.Count != 0 && !resultLoad.SequenceEqual(
                    sourceLoad, StringComparer.Ordinal) ||
                resultOwner != null && !string.Equals(resultOwner,
                    sourceOwner, StringComparison.Ordinal) ||
                !infusionAbsent && !infusionEqual ?
                FirearmRecordProblem.ContradictoryResult :
                FirearmRecordProblem.None;
        }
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
        /// Seeking only on a ranged weapon. The elven branched spear's own
        /// rule works on that type only, and a reforged weapon never keeps
        /// its type.</summary>
        internal static bool LosesQuality(bool reliable, bool seeking,
            bool spearRule, bool resultIsFirearm, bool resultIsRanged)
        {
            return spearRule || reliable && !resultIsFirearm ||
                seeking && !resultIsRanged;
        }
    }
}
