using System;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Deeds
{
    internal static class TrueGritRuntime
    {
        private static readonly TrueGritService Policy = new TrueGritService();

        internal static bool IsSelected(UnitDescriptor owner, TrueGritDeed deed)
        {
            if (owner == null || BlueprintBootstrap.GunslingerClass == null ||
                BlueprintBootstrap.GunslingerClass.TrueGrit == null) return false;
            return owner.HasFact(BlueprintBootstrap.GunslingerClass.TrueGrit
                .ChoiceFor(deed));
        }

        /// <summary>
        /// The price of one use of a deed: its ordinary cost, less True Grit, less Signature Deed. Every check, preview and payment
        /// reads it here. Reading it changes nothing; GritPayment pays it.
        /// </summary>
        internal static TrueGritDecision Evaluate(UnitDescriptor owner,
            TrueGritDeed deed, int ordinaryCost, bool positiveGritNoSpend)
        {
            if (owner == null) throw new ArgumentNullException("owner");
            int current = owner.Resources.GetResourceAmount(
                BlueprintBootstrap.GunslingerClass.Grit.Resource);
            TrueGritDecision decision = Policy.Evaluate(new TrueGritRequest(current, ordinaryCost,
                IsSelected(owner, deed), positiveGritNoSpend));
            return decision.EffectiveCost < 1 ? decision :
                SignatureDeedPolicy.Apply(decision, current, SignatureDeedRuntime.Ready(owner, deed));
        }
    }
}
