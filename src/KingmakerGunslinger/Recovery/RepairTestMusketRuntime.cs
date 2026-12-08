using System;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Actions;

namespace KingmakerGunslinger.Recovery
{
    /// <summary>
    /// Typed Kingmaker adapter for the player-facing Repair Firearm action:
    /// an out-of-combat, Broken-only maintenance action. It resolves one
    /// exact equipped Broken firearm, rejects active party combat through the
    /// native player combat authority, requires one reusable Gunsmith's Kit
    /// in the shared inventory, and executes the atomic same-item
    /// Broken-to-Normal repair only during ability delivery. Wrecked
    /// firearms are rest-only. The tool is never consumed and surviving
    /// loaded ammunition is preserved.
    /// </summary>
    internal static class RepairTestMusketRuntime
    {
        /// <param name="forItem">
        /// The exact pistol the command was created for (bound at its start); null resolves the target now (one firearm,
        /// or the Use Off-Hand Pistol choice). A delivery must evaluate the bound item, not the current choice.
        /// </param>
        internal static FirearmRepairAvailability Evaluate(
            UnitDescriptor caster,
            BlueprintItemWeapon testMusket,
            BlueprintItem gunsmithKit,
            ItemEntityWeapon forItem = null)
        {
            if (caster == null)
            {
                return Unavailable("Cannot repair right now.");
            }

            if (testMusket == null || gunsmithKit == null)
            {
                return Unavailable("Cannot repair right now.");
            }

            // Party combat wins over equipment, kit, and capability failures.
            if (IsPartyInCombat())
                return Unavailable("Cannot repair firearms during combat.");

            if (caster.State == null || caster.State.IsDead ||
                !caster.State.IsConscious || !caster.State.CanAct)
                return Unavailable("Cannot repair right now.");

            if (!FirearmMaintenanceCapability.CanMaintainFirearms(caster))
            {
                return Unavailable(
                    "Requires Gunsmithing.");
            }

            ExactEquippedFirearmContext context;
            string rejection;
            bool resolved = forItem != null
                ? ExactEquippedFirearmResolver.TryResolveItem(caster, forItem, out context, out rejection)
                : ExactEquippedFirearmResolver.TryResolveActionTarget(caster,
                    candidate => candidate.EffectiveCondition != FirearmCondition.Normal, out context, out rejection);
            if (!resolved)
            {
                return Unavailable(rejection == "Equip exactly one marked firearm."
                    ? "Equip a firearm to repair."
                    : rejection != null && rejection.IndexOf("ambiguous", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "Equip only one firearm to repair."
                    : "Cannot repair right now.");
            }

            ItemEntityWeapon weapon = context.Weapon;
            FirearmItemStateSnapshot firearm = context.Firearm;

            KingmakerRepairKitInventory inventoryAdapter;
            string inventoryReason;
            if (!TryResolveInventory(
                gunsmithKit,
                out inventoryAdapter,
                out inventoryReason))
            {
                return new FirearmRepairAvailability(
                    false,
                    inventoryReason,
                    weapon,
                    firearm,
                    null);
            }

            RepairKitInventorySnapshot inventory =
                RepairKitInventorySnapshot.Capture(inventoryAdapter);
            FirearmState state = firearm.Repository.State;
            FirearmActionDecision action = FirearmActionPolicy.Evaluate(
                FirearmActionKind.Repair,
                firearm.Definition,
                state,
                inventory.RepairKits > 0,
                IsPartyInCombat());
            if (!action.IsAvailable)
            {
                return Rejected(action.Reason, weapon, firearm, inventory);
            }

            return new FirearmRepairAvailability(
                true,
                "Ready to repair this exact Broken firearm to Normal with the reusable Gunsmith's Kit. Nothing is consumed and every surviving loaded round is preserved; the item will not be replaced.",
                weapon,
                firearm,
                inventory);
        }

        internal static bool IsPartyInCombat()
        {
            Game game = Game.Instance;
            return game != null && game.Player != null && game.Player.IsInCombat;
        }

        internal static FirearmRepairRuntimeResult Execute(
            UnitDescriptor caster,
            BlueprintItemWeapon testMusket,
            BlueprintItem gunsmithKit,
            ItemEntityWeapon forItem = null)
        {
            FirearmRepairAvailability availability = Evaluate(
                caster,
                testMusket,
                gunsmithKit,
                forItem);
            if (!availability.IsAvailable)
            {
                throw new InvalidOperationException(availability.Reason);
            }

            Game game = Game.Instance;
            if (game == null || game.Player == null || game.Player.Inventory == null)
            {
                throw new InvalidOperationException(
                    "The active campaign has no shared inventory at repair delivery time.");
            }

            var inventory = new KingmakerRepairKitInventory(
                game.Player.Inventory,
                gunsmithKit);
            var stateStore = new FirearmItemRepairStateStore(
                FirearmRuntimeState.Service,
                availability.Weapon);
            FirearmRepairResult transaction =
                new FirearmRepairTransactionService()
                .TryRepairToNormal(stateStore, inventory);
            FirearmItemStateSnapshot after =
                FirearmRuntimeState.Service.GetOrCreate(availability.Weapon);
            var result = new FirearmRepairRuntimeResult(
                transaction,
                availability.Firearm,
                after);
            // POL-01: the transaction has committed (it rolls back and throws
            // otherwise); only a verified Normal releases the misfire locks.
            if (result.Succeeded)
                Firing.BrokenSequenceSuppressionRuntime.OnCommittedRecovery(availability.Weapon);
            if (result.Succeeded)
                FirearmConditionCombatLog.Publish(
                    after.ItemDisplayName,
                    result.Transaction.BeforeState.Condition,
                    result.Transaction.AfterState.Condition,
                    "Repair Firearm");
            return result;
        }

        private static bool TryResolveInventory(
            BlueprintItem gunsmithKit,
            out KingmakerRepairKitInventory inventory,
            out string reason)
        {
            inventory = null;
            reason = null;
            Game game = Game.Instance;
            if (game == null || game.Player == null || game.Player.Inventory == null)
            {
                reason = "Cannot repair right now.";
                return false;
            }

            inventory = new KingmakerRepairKitInventory(
                game.Player.Inventory,
                gunsmithKit);
            return true;
        }

        private static FirearmRepairAvailability Unavailable(string reason)
        {
            return new FirearmRepairAvailability(
                false,
                reason,
                null,
                null,
                null);
        }

        private static FirearmRepairAvailability Rejected(
            string reason,
            ItemEntityWeapon weapon,
            FirearmItemStateSnapshot firearm,
            RepairKitInventorySnapshot inventory)
        {
            return new FirearmRepairAvailability(
                false,
                reason,
                weapon,
                firearm,
                inventory);
        }
    }
}
