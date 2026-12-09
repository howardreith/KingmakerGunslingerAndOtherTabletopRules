using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Grit
{
    /// <summary>
    /// The one identity of grit ownership: the class-granted grit facts. A Gunslinger's Grit, or the Mysterious
    /// Stranger's alternate grit that replaces it. Owning the fact is owning the feature even at zero grit points;
    /// a deed or feat that needs an available point checks the current resource separately. No feat, item or leftover
    /// resource grants grit on its own (Amateur Gunslinger is retired).
    /// </summary>
    internal static class GritOwnership
    {
        /// <summary>The class grit facts of the bootstrapped Gunslinger class, in a fixed order.</summary>
        internal static BlueprintUnitFact[] ClassGritFacts(GunslingerClassBlueprintSet gunslinger)
        {
            var facts = new List<BlueprintUnitFact>();
            if (gunslinger == null) return facts.ToArray();
            if (gunslinger.Grit != null && gunslinger.Grit.Feature != null) facts.Add(gunslinger.Grit.Feature);
            if (gunslinger.MysteriousStranger != null && gunslinger.MysteriousStranger.Grit != null)
                facts.Add(gunslinger.MysteriousStranger.Grit);
            return facts.ToArray();
        }

        internal static bool HasClassGrit(UnitDescriptor unit)
        {
            return unit != null && ClassGritFacts(BlueprintBootstrap.GunslingerClass)
                .Any(fact => unit.HasFact(fact));
        }
    }
}
