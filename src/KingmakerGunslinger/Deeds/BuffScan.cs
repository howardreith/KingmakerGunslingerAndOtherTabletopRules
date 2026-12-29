using System.Collections.Generic;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic.Buffs;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Finds a buff on the live fact list, by blueprint reference and in the list's own order. Every attacker and every buff
    /// tick asks for deed markers that almost nobody carries, so the search allocates nothing. Nothing is remembered.
    /// </summary>
    internal static class BuffScan
    {
        internal static Buff First(BuffCollection buffs, BlueprintFact blueprint)
        {
            List<Fact> facts = buffs.RawFacts;
            for (int index = 0; index < facts.Count; index++)
            {
                Fact fact = facts[index];
                if (!ReferenceEquals(fact.Blueprint, blueprint)) continue;
                var buff = fact as Buff;
                if (buff != null) return buff;
            }
            return null;
        }
    }
}
