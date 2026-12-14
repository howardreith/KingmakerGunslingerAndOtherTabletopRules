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

        /// <summary>
        /// True when the unit holds a firearm it may not fire; <paramref name="reason"/> is the player-facing reason.
        /// An order with nothing but shots is refused whole; an order with another attack keeps that attack and has
        /// each shot withheld (<see cref="OtherAttackSlot"/>, <see cref="FirearmShotWithholding"/>).
        /// </summary>
        internal static bool DeniesFiring(UnitEntityData unit, out string reason)
        {
            reason = null;
            ItemEntityWeapon firearm = HeldFirearm(unit);
            if (firearm == null) return false;
            if (!MayFire(unit))
            {
                reason = FirearmUsePolicy.DeniedMessage(unit.CharacterName, firearm.Name);
                return true;
            }
            // A Dragon's Breath Cartridge fires only through its own cone action: ordinary shots (orders, auto-use, AI)
            // from that load are withheld exactly like shots a character may not fire, and the load stays valid.
            if (GunChemist.CartridgeResolutionRuntime.HoldsDragonsBreath(firearm))
            {
                reason = GunChemist.CartridgeResolutionRuntime.DragonsBreathRouteReason;
                return true;
            }
            // One live infused discharge per wielder per round: a second live load is withheld before any action is spent
            // and stays loaded and infused until a legal round or expiry; other attacks in the order stay available.
            string allowance = GunChemist.GunChemistRuntime.AllowanceRefusal(unit, firearm);
            if (allowance != null)
            {
                reason = allowance;
                return true;
            }
            return false;
        }

        /// <summary>
        /// True when an attack order by this unit must be refused whole: it holds a firearm it may not fire and has no
        /// other attack. Every input route asks this before it builds a command (native attack construction, the
        /// desktop click and the controller's interact), so the refusal costs no action, animation, roll or round.
        /// </summary>
        internal static bool RefusesOrder(UnitEntityData unit, out string reason)
        {
            return DeniesFiring(unit, out reason) &&
                FirearmUsePolicy.EvaluateOrder(true, false, OtherAttackSlot(unit) != null) == FirearmOrderUse.RefuseOrder;
        }

        /// <summary>The slot the same order would attack with that is not a firearm, or null.</summary>
        internal static Kingmaker.Items.Slots.WeaponSlot OtherAttackSlot(UnitEntityData unit)
        {
            return FirearmShotWithholding.OtherAttackSlot(unit);
        }

        /// <summary>Records a refusal: logs it and shows the reason (throttled per character, never for previews).</summary>
        internal static void Refused(UnitEntityData unit, string route, string reason, bool preview)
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
            if (preview || unit == null || string.IsNullOrEmpty(reason)) return;
            try
            {
                if (!FirearmUsePolicy.ShouldWarn(now, clock.Last)) return;
                clock.Last = now;
                UIUtility.SendWarning(reason);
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
