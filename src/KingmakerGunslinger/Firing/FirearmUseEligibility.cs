using System;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Grit;
using UnityEngine;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Kingmaker adapter for <see cref="FirearmUsePolicy"/>. Firing routes ask it before an order is built (attack
    /// construction, the desktop auto-use click and automatic reloads), so a denied order spends no action, round or
    /// resource; the discharge seam asks it again as a fail-closed backstop that consumes nothing.
    /// </summary>
    internal static class FirearmUseEligibility
    {
        internal static long BannerCount { get; private set; }
        internal static string LastBanner { get; private set; }
        internal static string LastBannerActor { get; private set; }
        internal static string LastBannerRoute { get; private set; }

        private sealed class WarningClock
        {
            internal double? Last, LastLogged;
            internal string LoggedRoute;
            internal long Unlogged;
        }
        private static readonly ConditionalWeakTable<UnitEntityData, WarningClock> Clocks =
            new ConditionalWeakTable<UnitEntityData, WarningClock>();
        private static long _denied, _logged;

        internal static long Denied { get { return System.Threading.Interlocked.Read(ref _denied); } }
        /// <summary>Refusal lines actually written to the product log (repeats inside the interval are counted, not written).</summary>
        internal static long LoggedRefusals { get { return System.Threading.Interlocked.Read(ref _logged); } }

        internal static bool MayFire(UnitEntityData unit)
        {
            return unit == null || unit.Descriptor == null ||
                FirearmUsePolicy.MayFire(unit.IsPlayerFaction, HasFiringAuthority(unit.Descriptor));
        }

        /// <summary>
        /// Ordinary firing permission: class grit or the Gun Chemist's permanent Alchemical Ordnance. Every actual grit
        /// benefit (deeds, recovery, grit feats) keeps asking <see cref="GritOwnership.HasClassGrit"/> alone.
        /// </summary>
        internal static bool HasFiringAuthority(Kingmaker.UnitLogic.UnitDescriptor unit)
        {
            return FirearmUsePolicy.HasFiringAuthority(GritOwnership.HasClassGrit(unit),
                GunChemist.GunChemistRuntime.IsGunChemist(unit));
        }

        /// <summary>The exact mod firearm in either hand of the active weapon set (main hand first), or null.</summary>
        internal static ItemEntityWeapon HeldFirearm(UnitEntityData unit)
        {
            if (unit == null || unit.Body == null) return null;
            ItemEntityWeapon main = unit.Body.PrimaryHand == null ? null : unit.Body.PrimaryHand.MaybeWeapon;
            if (main != null && ExactEquippedFirearmResolver.IsMarkedFirearm(main)) return main;
            ItemEntityWeapon off = unit.Body.SecondaryHand == null ? null : unit.Body.SecondaryHand.MaybeWeapon;
            return off != null && ExactEquippedFirearmResolver.IsMarkedFirearm(off) ? off : null;
        }

        /// <summary>The exact mod firearms in the hands of the active weapon set, main hand first (zero, one or two).</summary>
        internal static System.Collections.Generic.List<ItemEntityWeapon> HeldFirearms(UnitEntityData unit)
        {
            var held = new System.Collections.Generic.List<ItemEntityWeapon>(2);
            if (unit == null || unit.Body == null) return held;
            ItemEntityWeapon main = unit.Body.PrimaryHand == null ? null : unit.Body.PrimaryHand.MaybeWeapon;
            ItemEntityWeapon off = unit.Body.SecondaryHand == null ? null : unit.Body.SecondaryHand.MaybeWeapon;
            if (main != null && ExactEquippedFirearmResolver.IsMarkedFirearm(main)) held.Add(main);
            if (off != null && !ReferenceEquals(off, main) && ExactEquippedFirearmResolver.IsMarkedFirearm(off)) held.Add(off);
            return held;
        }

        /// <summary>
        /// Why this exact firearm may not make an ordinary shot now although its wielder may fire, or null: a Dragon's
        /// Breath load fires only through its own cone action, and a live infusion waits while the wielder's one live
        /// infused discharge this round is used. The restriction belongs to the item: another held firearm is unaffected
        /// (review F17), and the restricted item keeps its round, infusion and duration.
        /// </summary>
        internal static string ItemShotRefusal(UnitEntityData unit, ItemEntityWeapon firearm)
        {
            return ItemRestriction(unit, firearm, out _);
        }

        internal static string ItemRestriction(UnitEntityData unit, ItemEntityWeapon firearm, out bool roundLimit)
        {
            roundLimit = false;
            if (unit == null || firearm == null) return null;
            if (GunChemist.CartridgeResolutionRuntime.HoldsDragonsBreath(firearm))
                return GunChemist.CartridgeResolutionRuntime.DragonsBreathRouteReason;
            string reason = GunChemist.GunChemistRuntime.AllowanceRefusal(unit, firearm);
            roundLimit = reason != null;
            return reason;
        }

        /// <summary>
        /// True when this exact held firearm's shots are withheld from an order: its wielder may not fire at all, or the
        /// item itself is restricted (<see cref="ItemShotRefusal"/>). <paramref name="reason"/> is the player-facing reason.
        /// </summary>
        internal static bool WithholdsShotsFrom(UnitEntityData unit, ItemEntityWeapon firearm, out string reason, out bool roundLimit)
        {
            reason = null;
            roundLimit = false;
            if (unit == null || firearm == null) return false;
            if (!MayFire(unit))
            {
                reason = FirearmUsePolicy.DeniedMessage(unit.CharacterName, firearm.Name);
                return true;
            }
            reason = ItemRestriction(unit, firearm, out roundLimit);
            return reason != null;
        }

        /// <summary>
        /// True when the unit holds a firearm and may fire none of its held firearms; <paramref name="reason"/> is the
        /// player-facing reason. A character without firing authority may fire neither pistol. An item restriction denies
        /// only its own item: with an ordinary loaded pistol in the other hand the order stands, the dual-pistol planner
        /// leaves the restricted pistol's attacks out and the other pistol's attacks stay (review F17). An order with
        /// nothing but restricted shots is refused whole; an order with another attack keeps that attack and has each
        /// restricted shot withheld (<see cref="OtherAttackSlot"/>, <see cref="FirearmShotWithholding"/>).
        /// </summary>
        internal static bool DeniesFiring(UnitEntityData unit, out string reason)
        {
            return FiringDenied(unit, out reason, out _);
        }

        internal static bool FiringDenied(UnitEntityData unit, out string reason, out bool roundLimit)
        {
            roundLimit = false;
            reason = null;
            System.Collections.Generic.List<ItemEntityWeapon> held = HeldFirearms(unit);
            if (held.Count == 0) return false;
            bool mayFire = MayFire(unit);
            var restricted = new System.Collections.Generic.List<bool>(held.Count);
            string first = null;
            foreach (ItemEntityWeapon firearm in held)
            {
                bool limited = false;
                string itemReason = mayFire ? ItemRestriction(unit, firearm, out limited) : null;
                restricted.Add(itemReason != null);
                if (first == null && itemReason != null)
                {
                    first = itemReason;
                    roundLimit = limited;
                }
            }
            if (!FirearmUsePolicy.DeniesEveryHeldFirearm(mayFire, restricted))
            {
                roundLimit = false;
                return false;
            }
            reason = mayFire ? first : FirearmUsePolicy.DeniedMessage(unit.CharacterName, held[0].Name);
            return true;
        }

        /// <summary>
        /// True when an attack order by this unit must be refused whole: it holds a firearm it may not fire and has no
        /// other attack. Every input route asks this before it builds a command (native attack construction, the
        /// desktop click and the controller's interact), so the refusal costs no action, animation, roll or round.
        /// </summary>
        internal static bool RefusesOrder(UnitEntityData unit, out string reason, out bool roundLimit)
        {
            return FiringDenied(unit, out reason, out roundLimit) &&
                FirearmUsePolicy.EvaluateOrder(true, false, OtherAttackSlot(unit) != null) == FirearmOrderUse.RefuseOrder;
        }

        /// <summary>The slot the same order would attack with that is not a firearm, or null.</summary>
        internal static Kingmaker.Items.Slots.WeaponSlot OtherAttackSlot(UnitEntityData unit)
        {
            return FirearmShotWithholding.OtherAttackSlot(unit);
        }

        /// <summary>Records a refusal: logs it and shows the reason (throttled per character, never for previews).</summary>
        internal static void Refused(UnitEntityData unit, string route, string reason, bool preview, bool roundLimit = false)
        {
            System.Threading.Interlocked.Increment(ref _denied);
            ModContext context;
            ModContext.TryGet(out context);
            WarningClock clock = unit == null ? null : Clocks.GetOrCreateValue(unit);
            double now = Time.realtimeSinceStartup;
            // The same refusal repeated on the same route is logged once per interval with the count of the repeats.
            if (clock == null || FirearmUsePolicy.ShouldLog(now, clock.LastLogged, string.Equals(clock.LoggedRoute, route, StringComparison.Ordinal)))
            {
                System.Threading.Interlocked.Increment(ref _logged);
                if (context != null)
                    context.Logger.Info("firearms", "use.denied-no-grit", "route=" + route + ";unit=" +
                        (unit == null ? "<null>" : unit.CharacterName) + ";preview=" + preview +
                        (clock != null && clock.Unlogged > 0 ? ";repeatsNotLogged=" + clock.Unlogged : "") + ";" + reason);
                if (clock != null) { clock.LastLogged = now; clock.LoggedRoute = route; clock.Unlogged = 0; }
            }
            else clock.Unlogged++;
            if (unit == null || string.IsNullOrEmpty(reason)) return;
            try
            {
                if (!FirearmUsePolicy.ShowsRefusal(preview, roundLimit, now, clock.Last)) return;
                clock.Last = now;
                UIUtility.SendWarning(reason);
                LastBannerActor = unit.UniqueId;
                LastBannerRoute = route;
                LastBanner = reason;
                BannerCount++;
            }
            catch (Exception exception)
            {
                if (context != null)
                    context.Logger.Failure("firearms", "use.denied-warning-failed",
                        "The firearm use refusal stood, but its warning could not be shown.", exception);
            }
        }
    }
}
