namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Whether the actions left in a character's own turn still pay for a reload. The same answers as the game's
    /// MechanicActionBarSlot.CanUseByActionType, which decides whether the action-bar button may be pressed: a move may be paid
    /// with the standard action, a full round needs both, and a surprise round has no room for a full round.
    /// </summary>
    internal static class ReloadTurnBudgetPolicy
    {
        internal static bool Pays(EffectiveReloadAction action, bool free, bool move, bool standard, bool surprise)
        {
            switch (action)
            {
                case EffectiveReloadAction.Free: return free;
                case EffectiveReloadAction.Move: return move || standard;
                case EffectiveReloadAction.Standard: return standard;
                case EffectiveReloadAction.FullRound: return !surprise && move && standard;
                default: return false;
            }
        }
    }
}
