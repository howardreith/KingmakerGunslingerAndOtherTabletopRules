using System;
using System.Collections.Generic;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UI.GenericSlot;
using Kingmaker.UI.ServiceWindow;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.QuickDraw
{
    /// <summary>
    /// Sheathing provokes only when it is a voluntary stow: the player puts a weapon away from an active hand through the
    /// native inventory controls (double-click to unequip, drag to an inventory slot, the unequip helper). During one such
    /// action the active hands of the units it touches are recorded; when it completes, each weapon that left an active
    /// hand and now sits in an inventory (not in a hand, not dropped) provokes once, for the unit whose hand it left. Any
    /// other removal (a script, a forced transfer, an item destroyed or taken) is not a stow and provokes nothing,
    /// wherever the item ends up. Weapon-set switches keep their own handling in <see cref="QuickDrawEquipmentPatches"/>.
    /// </summary>
    internal static class VoluntaryStow
    {
        private sealed class Held { internal UnitDescriptor Unit; internal ItemEntity Item; }

        private sealed class Scope
        {
            internal int Depth, Frame;
            internal readonly List<Held> Before = new List<Held>();
        }

        [ThreadStatic] private static Scope _scope;

        internal static void Enter(params Kingmaker.Items.Slots.ItemSlot[] slots)
        {
            // A scope left open by an action that threw (no postfix ran) is discarded on a later frame.
            int frame = UnityEngine.Time.frameCount;
            if (_scope != null && _scope.Frame != frame) _scope = null;
            Scope scope = _scope ?? (_scope = new Scope { Frame = frame });
            scope.Depth++;
            try
            {
                foreach (Kingmaker.Items.Slots.ItemSlot slot in slots)
                {
                    UnitDescriptor unit = slot == null ? null : slot.Owner;
                    if (unit == null || unit.Body == null) continue;
                    Record(scope, unit, unit.Body.PrimaryHand);
                    Record(scope, unit, unit.Body.SecondaryHand);
                }
            }
            catch (Exception exception) { Failure(exception); }
        }

        private static void Record(Scope scope, UnitDescriptor unit, HandSlot hand)
        {
            ItemEntity item = hand == null ? null : hand.MaybeItem;
            if (item == null || !hand.Active) return;
            foreach (Held held in scope.Before)
                if (ReferenceEquals(held.Item, item)) return;
            if (StowProvokes(item)) scope.Before.Add(new Held { Unit = unit, Item = item });
        }

        internal static void Exit()
        {
            Scope scope = _scope;
            if (scope == null) return;
            if (--scope.Depth > 0) return;
            _scope = null;
            try
            {
                foreach (Held held in scope.Before)
                {
                    ItemEntity item = held.Item;
                    UnitDescriptor unit = held.Unit;
                    bool stillActive = ReferenceEquals(unit.Body.PrimaryHand.MaybeItem, item) ||
                        ReferenceEquals(unit.Body.SecondaryHand.MaybeItem, item);
                    if (stillActive) continue;
                    // Put away: it now sits in the stowing unit's own inventory (for a party member the shared party
                    // inventory, which is the unit's Inventory), not in any equipment slot. A move to another hand or slot,
                    // a drop to the ground, or a transfer into a container or another owner's inventory is not sheathing.
                    bool ownInventory = item.Collection != null && unit.Inventory != null &&
                        ReferenceEquals(item.Collection, unit.Inventory);
                    bool putAway = item.HoldingSlot == null && ownInventory;
                    Log("quick-draw.voluntary-stow", "item=" + item.Blueprint.name + ";unit=" + unit.CharacterName +
                        ";putAway=" + putAway + ";destination=" + (item.HoldingSlot != null ? "slot" :
                        item.Collection == null ? "none" : ownInventory ? (item.Collection.IsPlayerInventory ? "party-inventory" : "own-inventory") :
                        "other-collection"));
                    if (putAway) FirearmHandlingProvocation.Provoke(unit.Unit, FirearmHandlingAction.Holster);
                }
            }
            catch (Exception exception) { Failure(exception); }
        }

        internal static bool StowProvokes(ItemEntity item)
        {
            var weapon = item as ItemEntityWeapon;
            return QuickDrawPolicy.StowProvokes(weapon != null, weapon != null && (weapon.Blueprint.IsNatural ||
                weapon.Blueprint.IsUnarmed), item is ItemEntityShield);
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("quick-draw", eventName, detail);
        }

        private static void Failure(Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("quick-draw", "quick-draw.voluntary-stow-failed", "The voluntary stow check failed; no reaction was provoked.", exception);
        }
    }

    [HarmonyPatch(typeof(InventorySlotsController), "HandleSlotDoubleClick")]
    internal static class VoluntaryStowDoubleClickPatch
    {
        private static void Prefix(Kingmaker.UI.ServiceWindow.ItemSlot slot)
        {
            var equip = slot as EquipSlotBase;
            VoluntaryStow.Enter(equip == null ? null : equip.Slot);
        }

        private static void Postfix() { VoluntaryStow.Exit(); }
    }

    [HarmonyPatch(typeof(InventorySlotsController), "HandleSlotDragEnd")]
    internal static class VoluntaryStowDragPatch
    {
        private static void Prefix(Kingmaker.UI.ServiceWindow.ItemSlot from, Kingmaker.UI.ServiceWindow.ItemSlot to)
        {
            var source = from as EquipSlotBase;
            var destination = to as EquipSlotBase;
            VoluntaryStow.Enter(source == null ? null : source.Slot, destination == null ? null : destination.Slot);
        }

        private static void Postfix() { VoluntaryStow.Exit(); }
    }

    /// <summary>
    /// The inventory screen's drop (an item dragged out of the window): recorded through the same scope so the stow check
    /// classifies its destination (a loot collection on the ground, not the unit's own inventory: no provocation).
    /// </summary>
    [HarmonyPatch(typeof(InventorySlotsController), "HandleSlotDrop")]
    internal static class VoluntaryStowDropPatch
    {
        private static void Prefix(Kingmaker.UI.ServiceWindow.ItemSlot itemSlot)
        {
            var equip = itemSlot as EquipSlotBase;
            VoluntaryStow.Enter(equip == null ? null : equip.Slot);
        }

        private static void Postfix() { VoluntaryStow.Exit(); }
    }

    [HarmonyPatch(typeof(ItemHelper), "TryUnequipItem")]
    internal static class VoluntaryStowUnequipPatch
    {
        private static void Prefix(EquipSlotBase slot)
        {
            VoluntaryStow.Enter(slot == null ? null : slot.Slot);
        }

        private static void Postfix() { VoluntaryStow.Exit(); }
    }
}
