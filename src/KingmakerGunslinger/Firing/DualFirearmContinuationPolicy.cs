namespace KingmakerGunslinger.Firing
{
    internal enum DualFirearmContinuation
    {
        Fire = 1,
        ReloadThenFire = 2,
        /// <summary>This pistol's scheduled attack is lost; the command moves to its next scheduled attack.</summary>
        Skip = 3
    }

    /// <summary>
    /// Pure decision taken before a later scheduled attack of one pistol starts its animation. A pistol that cannot
    /// fire loses only its own scheduled attack: the attack is never transferred to the other pistol.
    /// </summary>
    internal static class DualFirearmContinuationPolicy
    {
        internal static DualFirearmContinuation Decide(
            bool committedBreakDuringCommand,
            bool wrecked,
            bool sequenceSuppressed,
            bool loaded,
            bool legalFreeReload)
        {
            // A committed misfire ends that firearm's sequence (existing broken-sequence rule); the other pistol is
            // unaffected and keeps its own scheduled attacks.
            if (committedBreakDuringCommand || wrecked || sequenceSuppressed) return DualFirearmContinuation.Skip;
            if (loaded) return DualFirearmContinuation.Fire;
            return legalFreeReload ? DualFirearmContinuation.ReloadThenFire : DualFirearmContinuation.Skip;
        }
    }
}
