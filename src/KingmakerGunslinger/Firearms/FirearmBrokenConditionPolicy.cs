namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// The broken condition (core rules): a broken weapon takes a −2 penalty on attack and damage rolls; a broken
    /// firearm's misfire value also increases by 4 (applied elsewhere). Broken is not Wrecked: a broken firearm still
    /// fires. Applied to the early-pistol family; other firearm families keep their existing behavior.
    /// </summary>
    internal static class FirearmBrokenConditionPolicy
    {
        internal const int BrokenPenalty = -2;

        internal static int AttackAndDamagePenalty(FirearmCondition condition, bool earlyPistol)
        {
            return earlyPistol && condition == FirearmCondition.Broken ? BrokenPenalty : 0;
        }
    }
}
