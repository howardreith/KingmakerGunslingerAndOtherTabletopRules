namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The broken condition (core rules): a broken weapon takes a −2 penalty on attack and damage rolls and threatens a critical only on a natural 20, dealing ×2; a broken
    /// firearm's misfire value also increases by 4 (applied elsewhere). Broken is not Wrecked: a broken firearm still
    /// fires. Applied to every supported early firearm; the two legacy advanced firearms keep their existing behavior.
    /// </summary>
    internal static class FirearmBrokenConditionPolicy
    {
        internal const int BrokenPenalty = -2;

        /// <summary>A broken weapon scores a critical threat only on a natural 20.</summary>
        internal const int BrokenCriticalEdge = 20;

        /// <summary>A broken weapon deals only ×2 damage on a confirmed critical hit.</summary>
        internal const int BrokenCriticalMultiplier = 2;

        /// <summary>The critical threat edge (lowest natural roll that threatens) under the broken condition.</summary>
        internal static int CriticalEdge(bool broken, int edge) { return broken ? BrokenCriticalEdge : edge; }

        /// <summary>The critical multiplier under the broken condition.</summary>
        internal static int CriticalMultiplier(bool broken, int multiplier) { return broken ? BrokenCriticalMultiplier : multiplier; }

        /// <summary>Whether the penalties apply: a supported early firearm whose condition for its user is Broken.</summary>
        internal static bool Applies(FirearmDefinition definition, FirearmCondition condition)
        {
            return condition == FirearmCondition.Broken && OfficialFirearmSupport.IsSupportedEarly(definition);
        }

        internal static int AttackAndDamagePenalty(FirearmDefinition definition, FirearmCondition condition)
        {
            return Applies(definition, condition) ? BrokenPenalty : 0;
        }
    }
}
