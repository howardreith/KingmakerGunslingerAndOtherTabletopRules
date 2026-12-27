namespace KingmakerGunslinger.Firing
{
    internal enum ReactionReloadStep
    {
        /// <summary>The firearm is loaded: make the shot.</summary>
        Fire = 1,
        /// <summary>Other cartridges were chosen, no legal free reload is left, or the hands or the reload changed after a foe could answer.</summary>
        Stop = 2,
        /// <summary>Put the other pistol away; foes may answer that before anything else happens.</summary>
        Holster = 3,
        /// <summary>Begin loading; foes may answer that before the round goes in.</summary>
        Provoke = 4,
        /// <summary>Load the round and pay for it.</summary>
        Load = 5
    }

    /// <summary>
    /// The next step of a reaction shot. An ordinary free reload comes before the free Lightning Reload, as in a full attack.
    /// Putting the other pistol away and ordinary loading are each answered once and separately; Lightning Reload's loading
    /// is never answered. An empty firearm is only handled with the cartridges chosen when the foe provoked, so a foe never
    /// answers a reload that would be given up. Every step is decided again from the live state, so what a foe's answer changed is seen.
    /// </summary>
    internal static class ReactionReloadPolicy
    {
        internal static ReactionReloadStep Next(bool loaded, bool sameSupply, bool ordinary, bool lightning, bool needsHolster,
            bool holstered, bool provoked, bool handsChanged)
        {
            if (loaded) return ReactionReloadStep.Fire;
            if (!sameSupply || !ordinary && !lightning) return ReactionReloadStep.Stop;
            // Loading was already answered as an ordinary reload with these hands: nothing else may replace it now.
            if (provoked && (!ordinary || needsHolster && !holstered)) return ReactionReloadStep.Stop;
            if (holstered && handsChanged) return ReactionReloadStep.Stop;
            if (needsHolster && !holstered) return ReactionReloadStep.Holster;
            return ordinary && !provoked ? ReactionReloadStep.Provoke : ReactionReloadStep.Load;
        }
    }
}
