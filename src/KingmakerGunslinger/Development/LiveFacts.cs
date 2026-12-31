using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic.Buffs;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// Asks a live fact collection about one exact blueprint without allocating. The engine's own typed enumerations build two
    /// iterators and a closure per question. This reads the same list, in the same order, and keeps nothing.
    /// </summary>
    internal static class LiveFacts
    {
        internal static Fact Find(FactCollection facts, BlueprintFact blueprint)
        {
            if (facts == null || ReferenceEquals(blueprint, null)) return null;
            var raw = facts.RawFacts;
            for (int index = 0; index < raw.Count; index++)
                if (raw[index] != null && ReferenceEquals(raw[index].Blueprint, blueprint)) return raw[index];
            return null;
        }

        internal static bool Has(FactCollection facts, BlueprintFact blueprint) { return Find(facts, blueprint) != null; }

        internal static Buff FindBuff(FactCollection buffs, BlueprintFact blueprint) { return Find(buffs, blueprint) as Buff; }
    }
}
