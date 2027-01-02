using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Pays the price that TrueGritRuntime quoted for one use of a deed. This is where Signature Deed's use for the round is
    /// recorded, so that no quote, preview or refused use can spend it. The returned receipt takes both back if the deed then fails.
    /// </summary>
    internal sealed class GritPayment
    {
        private readonly UnitDescriptor _owner;
        private readonly BlueprintAbilityResource _grit;
        private int _spent;
        private Buff _signature;

        private GritPayment(UnitDescriptor owner, BlueprintAbilityResource grit)
        {
            _owner = owner;
            _grit = grit;
        }

        internal static GritPayment Pay(UnitDescriptor owner, BlueprintAbilityResource grit, TrueGritDeed deed, TrueGritDecision price)
        {
            if (owner == null) throw new ArgumentNullException("owner");
            if (grit == null) throw new ArgumentNullException("grit");
            if (price == null) throw new ArgumentNullException("price");
            var payment = new GritPayment(owner, grit);
            if (price.SignatureApplied) payment._signature = SignatureDeedRuntime.MarkUsed(owner, deed);
            if (price.EffectiveCost > 0)
            {
                owner.Resources.Spend(grit, price.EffectiveCost);
                payment._spent = price.EffectiveCost;
            }
            if (price.SignatureApplied) SignatureDeedRuntime.Report(owner, deed, price);
            return payment;
        }

        /// <summary>Gives back what was paid. A second call changes nothing.</summary>
        internal void Undo()
        {
            if (_spent > 0) _owner.Resources.Restore(_grit, _spent);
            _spent = 0;
            if (_signature != null && _owner.Buffs.RawFacts.Contains(_signature)) _owner.Buffs.RemoveFact(_signature);
            _signature = null;
        }
    }

    internal static class SignatureDeedRuntime
    {
        private static volatile Configuration _configuration;

        private sealed class Configuration
        {
            internal BlueprintUnitFact[] Choices;
            internal BlueprintBuff Used;
        }

        /// <param name="choices">One feature for each of SignatureDeedCatalog.Choices, in its order.</param>
        internal static void Configure(BlueprintUnitFact[] choices, BlueprintBuff used)
        {
            if (choices == null || choices.Length != SignatureDeedCatalog.Choices.Length || choices.Any(choice => choice == null) || used == null)
                throw new InvalidOperationException("Every Signature Deed choice needs its own feature.");
            _configuration = new Configuration { Choices = choices, Used = used };
        }

        internal static bool IsSelected(UnitDescriptor owner, TrueGritDeed deed)
        {
            Configuration configuration = _configuration;
            int index = SignatureDeedCatalog.IndexOf(deed);
            return configuration != null && owner != null && index >= 0 && owner.HasFact(configuration.Choices[index]);
        }

        internal static bool UsedThisRound(UnitDescriptor owner)
        {
            Configuration configuration = _configuration;
            return configuration != null && owner != null && BuffScan.First(owner.Buffs, configuration.Used) != null;
        }

        /// <summary>The owner's next paid use of this deed costs 1 less. Reading this changes nothing.</summary>
        internal static bool Ready(UnitDescriptor owner, TrueGritDeed deed)
        {
            return IsSelected(owner, deed) && !UsedThisRound(owner);
        }

        internal static Buff MarkUsed(UnitDescriptor owner, TrueGritDeed deed)
        {
            if (!Ready(owner, deed)) throw new InvalidOperationException("Signature Deed is not available for this use.");
            BlueprintBuff used = _configuration.Used;
            owner.Buffs.AddBuff(used, owner.Unit, (TimeSpan?)null);
            Buff marker = BuffScan.First(owner.Buffs, used);
            if (marker == null) throw new InvalidOperationException("Signature Deed's use could not be recorded.");
            return marker;
        }

        internal static void Report(UnitDescriptor owner, TrueGritDeed deed, TrueGritDecision price)
        {
            NativeCombatLog.Publish("signature-deed", "log.failed", SignatureDeedPolicy.LogLine(owner.Unit.CharacterName,
                SignatureDeedCatalog.Choices[SignatureDeedCatalog.IndexOf(deed)].DisplayName, price),
                "The deed was paid for, but its combat-log entry failed.");
        }
    }
}
