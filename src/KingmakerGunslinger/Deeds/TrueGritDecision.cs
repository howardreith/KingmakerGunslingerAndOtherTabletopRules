namespace KingmakerGunslinger.Deeds
{
    internal sealed class TrueGritDecision
    {
        internal TrueGritDecision(bool available, int effectiveCost,
            bool requiresPositiveGrit)
        {
            Available = available;
            EffectiveCost = effectiveCost;
            RequiresPositiveGrit = requiresPositiveGrit;
        }

        internal bool Available { get; private set; }
        internal int EffectiveCost { get; private set; }
        internal bool RequiresPositiveGrit { get; private set; }

        /// <summary>
        /// The cost the game's own code must see, never below one grit. The
        /// action bar divides the grit pool by it to get the number on the
        /// button (AbilityData.GetAvailableForCastCount), so 0 would throw
        /// every time the button is drawn or clicked; and the native check
        /// (HasEnoughResource) only compares it with the pool, so 0 would
        /// pass at 0 grit. What is charged is EffectiveCost, which is 0 with
        /// True Grit: the grit components' Spend reads that one.
        /// </summary>
        internal int NativeCheckCost
        {
            get { return System.Math.Max(1, EffectiveCost); }
        }
    }
}
