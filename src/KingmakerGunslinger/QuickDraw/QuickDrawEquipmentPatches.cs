using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.View.Equipment;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;
using TurnBased.Controllers;

namespace KingmakerGunslinger.QuickDraw
{
    /// <summary>
    /// Narrow integration of Quick Draw's draw/stow distinction with the native in-combat equipment change. Native
    /// Kingmaker charges one move action (or the standard action when the move is spent) for any in-combat change of an
    /// active hand, in both combat modes, through <c>UnitViewHandsEquipment.AnimateEquipmentChangeInCombat</c> and the
    /// turn controller's set-change handler. A change that is entirely free under
    /// <see cref="QuickDrawPolicy.IsFreeEquipmentChange"/> skips that charge and refreshes the hands immediately.
    /// Every other change keeps the native cost. The inventory doll always keeps its native refresh path.
    /// Sheathing provokes and drawing does not: stowing a weapon from an active hand in combat is one provoking action per
    /// weapon, free or charged (Gun Twirling and Quick Draw change the cost, not the provocation). Shields (donning or
    /// removing one is a shield action), natural and empty-hand weapons and inventory-doll refreshes provoke nothing here.
    /// </summary>
    internal static class QuickDrawEquipmentPatches
    {
        private static readonly MethodInfo UpdateImmediately =
            AccessTools.Method(typeof(UnitViewHandsEquipment), "UpdateActiveWeaponSetImmediately");
        private static readonly MethodInfo ChangeWithoutAnimation =
            AccessTools.Method(typeof(UnitViewHandsEquipment), "ChangeEquipmentWithoutAnimation");
        private static readonly MethodInfo GetSlotData =
            AccessTools.Method(typeof(UnitViewHandsEquipment), "GetSlotData", new[] { typeof(HandSlot) });
        private static readonly PropertyInfo ActiveProperty = AccessTools.Property(typeof(UnitViewHandsEquipment), "Active");

        /// <summary>The set switch being applied by the native setter on this thread, if any.</summary>
        [ThreadStatic] private static PendingSet _pending;
        private static long _freeSetSwitches, _freeSlotChanges, _chargedChanges;

        internal static long FreeSetSwitches { get { return Interlocked.Read(ref _freeSetSwitches); } }
        internal static long FreeSlotChanges { get { return Interlocked.Read(ref _freeSlotChanges); } }
        internal static long ChargedChanges { get { return Interlocked.Read(ref _chargedChanges); } }

        private sealed class PendingSet
        {
            internal UnitDescriptor Unit;
            internal bool Free;
            internal bool Counted;
            internal bool Provoked;
            internal ItemEntity[] Stowed;
        }

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            MethodInfo setter = AccessTools.Property(typeof(UnitBody), "CurrentHandEquipmentSetIndex") == null ? null :
                AccessTools.Property(typeof(UnitBody), "CurrentHandEquipmentSetIndex").GetSetMethod(true);
            MethodInfo setChanged = AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSetChanged");
            MethodInfo slotUpdated = AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSlotUpdated",
                new[] { typeof(HandSlot), typeof(ItemEntity) });
            MethodInfo turnSetChanged = AccessTools.Method(typeof(TurnController), "HandleUnitChangeActiveEquipmentSet",
                new[] { typeof(UnitDescriptor) });
            if (setter == null || setChanged == null || slotUpdated == null || turnSetChanged == null ||
                UpdateImmediately == null || ChangeWithoutAnimation == null || GetSlotData == null || ActiveProperty == null)
                throw new MissingMethodException("Native equipment-change contract for Quick Draw was unavailable.");
            harmony.Patch(setter, new HarmonyMethod(Own("BeforeSetIndex")), new HarmonyMethod(Own("AfterSetIndex")), null);
            harmony.Patch(setChanged, new HarmonyMethod(Own("BeforeSetChanged")), null, null);
            harmony.Patch(slotUpdated, new HarmonyMethod(Own("BeforeSlotUpdated")), null, null);
            harmony.Patch(turnSetChanged, new HarmonyMethod(Own("BeforeTurnSetChanged")), null, null);
        }

        internal static MethodInfo[] PatchedMethods()
        {
            return new[]
            {
                AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSetChanged"),
                AccessTools.Method(typeof(UnitViewHandsEquipment), "HandleEquipmentSlotUpdated",
                    new[] { typeof(HandSlot), typeof(ItemEntity) }),
                AccessTools.Method(typeof(TurnController), "HandleUnitChangeActiveEquipmentSet",
                    new[] { typeof(UnitDescriptor) })
            };
        }

        private static MethodInfo Own(string name)
        {
            return typeof(QuickDrawEquipmentPatches).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        }

        private static bool FreeFor(UnitDescriptor unit, IList<ItemEntity> stowed, IList<ItemEntity> drawn)
        {
            bool quickDraw = QuickDrawRuntime.HasQuickDraw(unit);
            if (!quickDraw) return false;
            bool holster = true;
            var stowedKinds = new List<HandItemKind>();
            foreach (ItemEntity item in stowed)
            {
                HandItemKind kind = QuickDrawRuntime.Classify(item);
                stowedKinds.Add(kind);
                if (kind == HandItemKind.OneHandedFirearm &&
                    !FirearmHandlingCapabilities.HasFreeFirearmHolster(unit, (ItemEntityWeapon)item)) holster = false;
            }
            var drawnKinds = new List<HandItemKind>();
            foreach (ItemEntity item in drawn) drawnKinds.Add(QuickDrawRuntime.Classify(item));
            return QuickDrawPolicy.IsFreeEquipmentChange(true, holster, stowedKinds, drawnKinds);
        }

        // ---- weapon-set switch ----

        private static void BeforeSetIndex(UnitBody __instance, int value, out PendingSet __state)
        {
            __state = _pending;
            try
            {
                UnitDescriptor unit = __instance == null ? null : __instance.Owner;
                if (unit == null || value < 0 || value >= __instance.HandsEquipmentSets.Count ||
                    value == __instance.CurrentHandEquipmentSetIndex) return;
                HandsEquipmentSet from = __instance.CurrentHandsEquipmentSet;
                HandsEquipmentSet to = __instance.HandsEquipmentSets[value];
                _pending = new PendingSet
                {
                    Unit = unit,
                    Stowed = new[] { from.PrimaryHand.MaybeItem, from.SecondaryHand.MaybeItem },
                    Free = FreeFor(unit,
                        new[] { from.PrimaryHand.MaybeItem, from.SecondaryHand.MaybeItem },
                        new[] { to.PrimaryHand.MaybeItem, to.SecondaryHand.MaybeItem })
                };
            }
            catch (Exception exception)
            {
                _pending = null;
                Failure("quick-draw.set-decision-failed", exception);
            }
        }

        private static void AfterSetIndex(PendingSet __state)
        {
            PendingSet applied = _pending;
            _pending = __state;
            // A switch made by this setter call: provoke for the weapons it stowed if no hands view did already.
            if (applied == null || ReferenceEquals(applied, __state) || applied.Provoked || applied.Unit == null) return;
            applied.Provoked = true;
            try { ProvokeStowedWeapons(applied.Unit.Unit, applied.Stowed); }
            catch (Exception exception) { Failure("quick-draw.stow-provocation-failed", exception); }
        }

        private static bool InCombatActive(UnitViewHandsEquipment view)
        {
            return view != null && (bool)ActiveProperty.GetValue(view, null) && view.InCombat && !view.IsDollRoom &&
                view.Owner != null && view.Owner.Descriptor.State.CanAct;
        }

        private static bool BeforeSetChanged(UnitViewHandsEquipment __instance)
        {
            PendingSet pending = _pending;
            if (pending == null || __instance == null || __instance.IsDollRoom || __instance.Owner == null ||
                !ReferenceEquals(__instance.Owner.Descriptor, pending.Unit)) return true;
            // Provocation follows the unit's combat and engagement (checked by the provoker), not the hands view's
            // animation state; the cost decision below keeps the native in-combat gate.
            if (!pending.Provoked)
            {
                pending.Provoked = true;
                ProvokeStowedWeapons(__instance.Owner, pending.Stowed);
            }
            if (!InCombatActive(__instance)) return true;
            Count(pending);
            if (!pending.Free) return true;
            InterruptRunningStandard(__instance);
            UpdateImmediately.Invoke(__instance, null);
            return false;
        }

        private static bool BeforeTurnSetChanged(UnitDescriptor unit)
        {
            PendingSet pending = _pending;
            return pending == null || !pending.Free || !ReferenceEquals(unit, pending.Unit);
        }

        // ---- a weapon moved into or out of an active hand ----

        private static bool BeforeSlotUpdated(UnitViewHandsEquipment __instance, HandSlot slot, ItemEntity previousItem)
        {
            try
            {
                if (slot == null || !slot.Active || __instance == null || __instance.IsDollRoom || __instance.Owner == null)
                    return true;
                UnitDescriptor unit = __instance.Owner.Descriptor;
                PendingSet pending = _pending;
                bool partOfSwitch = pending != null && ReferenceEquals(pending.Unit, unit);
                // A weapon leaving an active hand outside a set switch provokes only if it was put away: it lands in the
                // party inventory (checked once the move completes). Dropping it, or the item vanishing, provokes nothing.
                if (!partOfSwitch && !ReferenceEquals(previousItem, slot.MaybeItem) && StowCandidate(previousItem))
                    FirearmHandlingProvocation.ProvokeIfPutAway(__instance.Owner, previousItem);
                if (!InCombatActive(__instance) || GetSlotData.Invoke(__instance, new object[] { slot }) == null) return true;
                bool free;
                if (partOfSwitch)
                {
                    // Part of a set switch: the switch's own decision covers both hands.
                    free = pending.Free;
                }
                else
                {
                    free = FreeFor(unit, new[] { previousItem }, new[] { slot.MaybeItem });
                    if (free) Interlocked.Increment(ref _freeSlotChanges);
                    else Interlocked.Increment(ref _chargedChanges);
                    Log("quick-draw.slot-change", "free=" + free + ";stowed=" + QuickDrawRuntime.Classify(previousItem) +
                        ";drawn=" + QuickDrawRuntime.Classify(slot.MaybeItem) + ";quickDraw=" + QuickDrawRuntime.HasQuickDraw(unit));
                }
                if (!free) return true;
                InterruptRunningStandard(__instance);
                ChangeWithoutAnimation.Invoke(__instance, null);
                return false;
            }
            catch (Exception exception)
            {
                Failure("quick-draw.slot-decision-failed", exception);
                return true;
            }
        }

        /// <summary>
        /// A free change is still a real equipment change: like the native charged path, it asks the running standard
        /// command (an attack in progress) to stop at its next safe point, so a scheduled attack is never made with a
        /// different item than the one it was planned for.
        /// </summary>
        private static void InterruptRunningStandard(UnitViewHandsEquipment view)
        {
            var standard = view == null || view.Owner == null ? null : view.Owner.Commands.Standard;
            if (standard != null) standard.InterruptAsSoonAsPossible = true;
        }

        private static bool StowCandidate(ItemEntity item)
        {
            var weapon = item as ItemEntityWeapon;
            return QuickDrawPolicy.StowProvokes(weapon != null, weapon != null && (weapon.Blueprint.IsNatural ||
                weapon.Blueprint.IsUnarmed), item is ItemEntityShield);
        }

        private static void ProvokeStowedWeapons(UnitEntityData unit, IEnumerable<ItemEntity> stowed)
        {
            if (unit == null || stowed == null) return;
            foreach (ItemEntity item in stowed)
            {
                var weapon = item as ItemEntityWeapon;
                if (QuickDrawPolicy.StowProvokes(weapon != null, weapon != null && (weapon.Blueprint.IsNatural ||
                        weapon.Blueprint.IsUnarmed), item is ItemEntityShield))
                    FirearmHandlingProvocation.Provoke(unit, FirearmHandlingAction.Holster);
            }
        }

        private static void Count(PendingSet pending)
        {
            if (pending.Counted) return;
            pending.Counted = true;
            if (pending.Free) Interlocked.Increment(ref _freeSetSwitches);
            else Interlocked.Increment(ref _chargedChanges);
            Log("quick-draw.set-switch", "free=" + pending.Free + ";quickDraw=" + QuickDrawRuntime.HasQuickDraw(pending.Unit));
        }

        private static void Log(string eventName, string detail)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info("quick-draw", eventName, detail);
        }

        private static void Failure(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("quick-draw", eventName, "Quick Draw equipment handling fell back to the native cost.", exception);
        }
    }
}
