namespace KingmakerGunslinger.Firearms
{
    /// <summary>The early firearms the player can use. Rules for the whole family ask this, never one kind.</summary>
    internal static class EarlyFirearmFamily
    {
        internal static bool IsSupported(FirearmDefinition definition)
        {
            return definition != null && definition.Era == FirearmEra.Early && IsPlayable(definition.Kind);
        }

        /// <summary>The five kinds a player can use, in the order every list shows them. Each list names its kinds; none takes
        /// the first few entries of a longer one, where the two retired kinds stand between old and new.</summary>
        internal static FirearmKind[] Playable
        {
            get { return new[] { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss, FirearmKind.DoubleBarreledPistol, FirearmKind.DoubleBarreledMusket }; }
        }

        internal static bool IsPlayable(FirearmKind kind)
        {
            return OfficialFirearmSupport.IsOfficial(kind) || IsDoubleBarreled(kind);
        }

        /// <summary>The name a player reads, such as "Double-Barreled Pistol".</summary>
        internal static string DisplayName(FirearmKind kind)
        {
            return kind == FirearmKind.DoubleBarreledPistol ? "Double-Barreled Pistol"
                : kind == FirearmKind.DoubleBarreledMusket ? "Double-Barreled Musket" : kind.ToString();
        }

        internal static string Plural(FirearmKind kind)
        {
            return kind == FirearmKind.Blunderbuss ? "blunderbusses" : DisplayName(kind).ToLowerInvariant() + "s";
        }

        /// <summary>Two barrels, one shared condition; see <see cref="FirearmBarrels"/>.</summary>
        internal static bool IsDoubleBarreled(FirearmKind kind)
        {
            return kind == FirearmKind.DoubleBarreledPistol || kind == FirearmKind.DoubleBarreledMusket;
        }
    }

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
            return condition == FirearmCondition.Broken && EarlyFirearmFamily.IsSupported(definition);
        }

        internal static int AttackAndDamagePenalty(FirearmDefinition definition, FirearmCondition condition)
        {
            return Applies(definition, condition) ? BrokenPenalty : 0;
        }
    }
}
