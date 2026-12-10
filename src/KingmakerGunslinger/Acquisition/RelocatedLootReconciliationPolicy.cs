namespace KingmakerGunslinger.Acquisition
{
    internal enum RelocatedLootDecision
    {
        /// <summary>The container has no persisted known-item history. The
        /// engine skips reconciliation, so nothing is changed.</summary>
        NoHistory,
        /// <summary>Former source: its history never recorded the weapon (a
        /// fresh container, one generated before the weapon was placed there,
        /// or one already reconciled).</summary>
        NotInHistory,
        /// <summary>Former source: it issued the weapon in this save. The
        /// history row is set to zero so the engine leaves the issued copy, or
        /// the fact that it was taken, exactly as it is.</summary>
        FormerHistoryRetained,
        /// <summary>New target: its history already records the weapon (a
        /// container generated under the current layout, or already
        /// reconciled).</summary>
        AlreadyReconciled,
        /// <summary>New target: generated before the move, and the former
        /// source already issued the weapon in this save. The history row is
        /// set to the published count so the engine adds no second copy.</summary>
        SuppressedIssuedAtFormer,
        /// <summary>New target: generated before the move, and the former
        /// source never issued the weapon in this save. The engine's own
        /// reconciliation adds the copy.</summary>
        AdmittedNative,
        /// <summary>New target: the former source's history could not be read.
        /// No copy is added, so a duplicate is never created.</summary>
        SuppressedFormerUnknown
    }

    /// <summary>
    /// Existing-save handling for a named weapon moved between two containers
    /// of the same area (Moonlit Fork, Hodag Lair, 2026-12-10). Kingmaker
    /// 2.1.7b <c>LootPersistentData.UpdateLoot</c> diffs each container's
    /// persisted known-item counts against the current blueprint on every area
    /// load: it subtracts a withdrawn row by blueprint and adds a new row. Left
    /// alone, a save that already generated the area would lose the issued copy
    /// from the former container (even one the player put back) and gain a
    /// second copy in the new one (even after the player took the first). In
    /// such a save the weapon instead stays where it was issued: the former
    /// history row is retired to zero and the new target's row is marked known.
    /// The new target admits the native addition only when the former source
    /// provably never issued the weapon. Every decision is idempotent.
    /// </summary>
    internal static class RelocatedLootReconciliationPolicy
    {
        internal static RelocatedLootDecision Former(bool historyPresent, int knownCount)
        {
            if (!historyPresent) return RelocatedLootDecision.NoHistory;
            return knownCount > 0 ? RelocatedLootDecision.FormerHistoryRetained
                : RelocatedLootDecision.NotInHistory;
        }

        /// <param name="formerIssued">Whether the former container's history
        /// has a row for the weapon (any count): null when it could not be
        /// read. Only consulted for a target generated before the move.</param>
        internal static RelocatedLootDecision Target(bool historyPresent,
            bool targetKnowsWeapon, bool? formerIssued)
        {
            if (!historyPresent) return RelocatedLootDecision.NoHistory;
            if (targetKnowsWeapon) return RelocatedLootDecision.AlreadyReconciled;
            if (!formerIssued.HasValue) return RelocatedLootDecision.SuppressedFormerUnknown;
            return formerIssued.Value ? RelocatedLootDecision.SuppressedIssuedAtFormer
                : RelocatedLootDecision.AdmittedNative;
        }

        /// <summary>True when the target's history row must be set to the
        /// published count before native reconciliation runs.</summary>
        internal static bool Suppresses(RelocatedLootDecision decision)
        {
            return decision == RelocatedLootDecision.SuppressedIssuedAtFormer ||
                decision == RelocatedLootDecision.SuppressedFormerUnknown;
        }
    }
}
