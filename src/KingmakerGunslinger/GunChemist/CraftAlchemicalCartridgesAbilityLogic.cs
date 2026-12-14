using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Gunsmithing;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Craft Flare Cartridges / Craft Dragon's Breath Cartridges (mission section 2): manual, free and instantaneous outside
    /// combat with the shared reusable Gunsmith's Kit, 10% of the batch's reference value, one batch per crafter per rest
    /// across all four ammunition recipes (the shared <c>KMG.Gunsmithing.CraftedThisRest</c> marker). Execution
    /// revalidates a conscious, able, player-controlled party member, then delegates to the existing atomic
    /// <see cref="FirearmCraftingTransactionService"/> (one debit, one batch, one marker, exact compensation).
    /// </summary>
    [Serializable]
    public sealed class CraftAlchemicalCartridgesAbilityLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        internal const int BatchSize = 20;
        [SerializeField] private BlueprintItem m_Output;
        [SerializeField] private BlueprintItem m_GunsmithKit;
        [SerializeField] private BlueprintUnitFact m_UsedMarker;

        internal static CraftAlchemicalCartridgesAbilityLogic Create(BlueprintItem output, BlueprintItem tool,
            BlueprintUnitFact marker)
        {
            var value = ScriptableObject.CreateInstance<CraftAlchemicalCartridgesAbilityLogic>();
            value.m_Output = output; value.m_GunsmithKit = tool; value.m_UsedMarker = marker;
            value.Validate();
            return value;
        }

        internal BlueprintItem Output { get { return m_Output; } }
        internal BlueprintItem GunsmithKit { get { return m_GunsmithKit; } }
        internal BlueprintUnitFact UsedMarker { get { return m_UsedMarker; } }

        internal int GoldCost
        {
            // The item's own cost is its reference value (validated at registration): 10 gp Flare, 40 gp Dragon's Breath.
            get { return AlchemicalCartridgeRules.BatchCost(m_Output.Cost); }
        }

        public bool IsAvailableFor(AbilityData ability)
        {
            string reason;
            bool available = TryGetAvailabilityReason(ability == null ? null : ability.Caster, out reason);
            GunsmithingPlayerFacingReasonPolicy.Remember(available ? "Ready to craft." : reason);
            return available;
        }

        public string GetReason() { return GunsmithingPlayerFacingReasonPolicy.CurrentOrFallback(); }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.Caster == null)
            {
                yield return new AbilityDeliveryTarget(target);
                yield break;
            }
            string reason;
            if (!TryGetAvailabilityReason(context.Caster.Descriptor, out reason))
            {
                GunsmithingPlayerFacingReasonPolicy.Remember(reason);
                yield return new AbilityDeliveryTarget(target);
                yield break;
            }
            try { Complete(context.Caster.Descriptor); }
            catch (Exception exception)
            {
                GunsmithingPlayerFacingReasonPolicy.Remember(HasEnoughGold() ? "Cannot craft now." : "Not enough gold.");
                ModContext modContext;
                if (ModContext.TryGet(out modContext)) modContext.Logger.Failure("gunsmithing",
                    "alchemical-cartridge-craft.failed",
                    "Alchemical cartridge crafting failed; the transaction rolled back its owned state.", exception);
            }
            yield return new AbilityDeliveryTarget(target);
        }

        /// <summary>Revalidates the actor, including current Gunsmithing ownership (also against calls from outside the UI),
        /// and commits one batch atomically. A refusal changes no money, inventory or crafting allowance.</summary>
        internal void Complete(UnitDescriptor caster)
        {
            string reason;
            if (!TryGetAvailabilityReason(caster, out reason))
                throw new InvalidOperationException("Alchemical cartridge crafting refused: " + reason);
            FirearmCraftingTransactionService.Complete(caster, m_GunsmithKit, m_UsedMarker, GoldCost,
                new[] { m_Output }, new[] { BatchSize });
        }

        public override void Cleanup(AbilityExecutionContext context) { }

        internal void Validate()
        {
            if (m_Output == null || m_GunsmithKit == null || m_UsedMarker == null)
                throw new InvalidOperationException("Alchemical cartridge crafting configuration is incomplete.");
        }

        private bool TryGetAvailabilityReason(UnitDescriptor caster, out string reason)
        {
            if (caster == null || caster.Unit == null) { reason = "Cannot craft now."; return false; }
            Game game = Game.Instance;
            var player = game == null ? null : game.Player;
            bool partyMember = player != null && player.Party != null && player.Party.Contains(caster.Unit);
            BlueprintFeature gunsmithing = BlueprintBootstrap.GunslingerClass == null ? null :
                BlueprintBootstrap.GunslingerClass.Gunsmithing;
            reason = AlchemicalCartridgeRules.CraftRefusal(partyMember && caster.Unit.IsDirectlyControllable,
                gunsmithing != null && caster.HasFact(gunsmithing), caster.Unit.IsInCombat, caster.State.IsConscious && caster.State.CanAct,
                m_UsedMarker != null && caster.HasFact(m_UsedMarker),
                player != null && player.Inventory != null && m_GunsmithKit != null &&
                    player.Inventory.Count(m_GunsmithKit) >= 1,
                player != null && player.Money >= GoldCost);
            return reason == null;
        }

        private bool HasEnoughGold()
        {
            var player = Game.Instance == null ? null : Game.Instance.Player;
            return player != null && player.Money >= GoldCost;
        }
    }
}
