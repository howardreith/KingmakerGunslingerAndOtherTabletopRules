using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Harmony12;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Applies the firearm access rule (<see cref="FirearmUsePolicy"/>) to the individual shot. A character who may not
    /// fire, or a firearm whose own load is restricted (<see cref="FirearmUseEligibility.ItemShotRefusal"/>), keeps every
    /// other attack of the native attack list: a longsword in the main hand still attacks while the
    /// loaded pistol in the off hand stays loaded. Each firearm shot is removed when the native command builds its
    /// list, before any animation, roll or round; the two-weapon penalty is not charged when the attacks that remain
    /// all come from one hand. An order with nothing but shots never reaches this point (it is refused at construction).
    /// </summary>
    internal static class FirearmShotWithholding
    {
        private sealed class Withheld
        {
            internal UnitEntityData Actor;
            internal bool MainHandAttackRemains;
            internal bool OffHandAttackRemains;
            /// <summary>Nothing but shots: the command is stopped before its first attack starts.</summary>
            internal bool Refused;
        }

        private static readonly ConditionalWeakTable<UnitAttack, Withheld> Commands =
            new ConditionalWeakTable<UnitAttack, Withheld>();
        [ThreadStatic] private static Withheld _acting;
        private static long _shots, _penalties, _refused;

        internal static long WithheldShots { get { return Interlocked.Read(ref _shots); } }
        /// <summary>Commands with nothing but shots that reached their attack list and were stopped before starting.</summary>
        internal static long RefusedCommands { get { return Interlocked.Read(ref _refused); } }
        internal static long WithheldPenalties { get { return Interlocked.Read(ref _penalties); } }

        internal static void Install(HarmonyInstance harmony)
        {
            if (harmony == null) throw new ArgumentNullException("harmony");
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo full = typeof(UnitAttack).GetMethod("CreateFullAttack", all, null, Type.EmptyTypes, null);
            MethodInfo single = typeof(UnitAttack).GetMethod("CreateSingleAttack", all, null, Type.EmptyTypes, null);
            MethodInfo action = typeof(UnitAttack).GetMethod("OnAction", all, null, Type.EmptyTypes, null);
            MethodInfo start = typeof(UnitAttack).GetMethod("TryStartNextAttack", all, null, new[] { typeof(bool) }, null);
            MethodInfo penalty = typeof(TwoWeaponFightingAttackPenalty).GetMethod("OnEventAboutToTrigger", all, null,
                new[] { typeof(RuleCalculateAttackBonusWithoutTarget) }, null);
            if (full == null || single == null || action == null || penalty == null || start == null)
                throw new MissingMethodException("Native attack list or two-weapon penalty contract was unavailable.");
            // Plan both pistols first. Remove restricted shots before a held creature chooses its one hand.
            harmony.Patch(full, null, At("AfterCreateFullAttack", Priority.Last + 2), null);
            harmony.Patch(single, null, At("AfterCreateSingleAttack", Priority.Last), null);
            var beforeStart = new HarmonyMethod(Own("BeforeStartAttack"));
            beforeStart.prioritiy = Priority.First;
            harmony.Patch(start, beforeStart, null, null);
            harmony.Patch(action, new HarmonyMethod(Own("BeforeAction")), new HarmonyMethod(Own("AfterAction")), null);
            // A lone sword beside a withheld firearm owes no penalty. Decide before Call of the Wild's
            // Priority.First replacement can add one, including when the sword is in the off hand.
            harmony.Patch(penalty, At("BeforeTwoWeaponPenalty", Priority.First + 2), null, null);
        }

        private static MethodInfo Own(string name)
        {
            MethodInfo method = typeof(FirearmShotWithholding).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
            if (method == null) throw new MissingMethodException(typeof(FirearmShotWithholding).FullName, name);
            return method;
        }

        private static HarmonyMethod At(string name, int priority)
        {
            var method = new HarmonyMethod(Own(name));
            method.prioritiy = priority;
            return method;
        }

        private static bool FiresFirearm(WeaponSlot slot)
        {
            ItemEntityWeapon weapon = slot == null ? null : slot.MaybeWeapon;
            return weapon != null && ExactEquippedFirearmResolver.IsMarkedFirearm(weapon);
        }

        private static bool IsOffHand(WeaponSlot slot)
        {
            var hand = slot as HandSlot;
            return hand != null && !hand.IsPrimaryHand;
        }

        private static bool IsMainHand(WeaponSlot slot)
        {
            var hand = slot as HandSlot;
            return hand != null && hand.IsPrimaryHand;
        }

        /// <summary>
        /// The slot an order would attack with that is not a firearm, chosen as the native single attack chooses: the
        /// main hand, then the off hand (each only when the native attack count gives it an attack), then a limb that
        /// carries a weapon (a bite beside two held pistols). Null when the order would have nothing but shots.
        /// </summary>
        internal static WeaponSlot OtherAttackSlot(UnitEntityData unit)
        {
            if (unit == null || unit.Body == null || unit.Descriptor == null) return null;
            if (unit.Body.HandsAreEnabled)
            {
                RuleCalculateAttacksCount count = Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateAttacksCount(unit));
                HandSlot primary = unit.Body.PrimaryHand, secondary = unit.Body.SecondaryHand;
                if (primary != null && primary.HasWeapon && !FiresFirearm(primary) && count.PrimaryHand.MainAttacks > 0)
                    return primary;
                if (secondary != null && secondary.HasWeapon && !FiresFirearm(secondary) && count.SecondaryHand.MainAttacks > 0)
                    return secondary;
            }
            return unit.Body.AdditionalLimbs == null ? null
                : unit.Body.AdditionalLimbs.FirstOrDefault(limb => limb != null && limb.HasWeapon && limb.HasItem);
        }

        private static bool Withhold(UnitAttack command, UnitEntityData actor, ItemEntityWeapon item, out string reason, out bool roundLimit)
        {
            if (FirearmUseEligibility.WithholdsShotsFrom(actor, item, out reason, out roundLimit)) return true;
            if (!EmptyFirearmAttackCommandPatch.Alternative(command)) return false;
            // An alternative order never authorizes a replacement firearm either.
            reason = "This order uses the other available attack.";
            return true;
        }

        private static void AfterCreateFullAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                UnitEntityData actor = __instance == null ? null : __instance.Executor;
                if (actor == null || __result == null || __result.Count == 0) return;
                // Each shot is withheld for its own firearm: the wielder may not fire, or that item is restricted (a
                // Dragon's Breath load, a live infusion past the round allowance). Another firearm's shots stay (F17).
                List<bool> withheld = null;
                ItemEntityWeapon firearm = null;
                string reason = null;
                bool roundLimit = false;
                for (int index = 0; index < __result.Count; index++)
                {
                    AttackHandInfo attack = __result[index];
                    string itemReason = null;
                    bool limited = false;
                    bool withhold = FiresFirearm(attack.Hand) &&
                        Withhold(__instance, actor, attack.Hand.MaybeWeapon, out itemReason, out limited);
                    if (withhold && firearm == null)
                    {
                        firearm = attack.Hand.MaybeWeapon;
                        reason = itemReason;
                        roundLimit = limited;
                    }
                    // Listed from the first withheld shot on: nearly every attack list keeps all of its attacks.
                    if (withhold && withheld == null) withheld = new List<bool>(new bool[index]);
                    if (withheld != null) withheld.Add(withhold);
                }
                if (withheld == null) return;
                List<int> keep = FirearmUsePolicy.KeptUnwithheld(withheld);
                if (keep.Count == 0)
                {
                    // Nothing but shots. Every input route refuses this order before a command exists; a command built
                    // some other way keeps its native list so it can initialize, and is stopped before its first attack
                    // starts (BeforeStartAttack): no animation, roll, round or action.
                    Refuse(__instance, actor, firearm, reason, roundLimit, "full-attack");
                    return;
                }
                var kept = new List<AttackHandInfo>(keep.Count);
                for (int number = 0; number < keep.Count; number++)
                {
                    AttackHandInfo original = __result[keep[number]];
                    // The native hand and penalty; renumbered so the first attack made is the command's first attack.
                    kept.Add(new AttackHandInfo(original.Hand, original.AttackBonusPenalty, number));
                }
                Record(__instance, actor, kept.Any(attack => IsMainHand(attack.Hand)), kept.Any(attack => IsOffHand(attack.Hand)));
                Report(actor, firearm, reason, roundLimit, "full-attack", __result.Count - kept.Count, kept.Count);
                __result = kept;
            }
            catch (Exception exception)
            {
                Failure(exception);
            }
        }

        private static void AfterCreateSingleAttack(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            try
            {
                UnitEntityData actor = __instance == null ? null : __instance.Executor;
                if (actor == null || __result == null || __result.Count != 1 || !FiresFirearm(__result[0].Hand)) return;
                ItemEntityWeapon firearm = __result[0].Hand.MaybeWeapon;
                string reason;
                if (!Withhold(__instance, actor, firearm, out reason, out bool roundLimit)) return;
                WeaponSlot other = OtherAttackSlot(actor);
                if (other == null)
                {
                    Refuse(__instance, actor, firearm, reason, roundLimit, "single-attack");
                    return;
                }
                __result = new List<AttackHandInfo> { new AttackHandInfo(other, 0, 0) };
                Record(__instance, actor, IsMainHand(other), IsOffHand(other));
                Report(actor, firearm, reason, roundLimit, "single-attack", 1, 1);
            }
            catch (Exception exception)
            {
                Failure(exception);
            }
        }

        private static void Record(UnitAttack command, UnitEntityData actor, bool mainHandAttackRemains, bool offHandAttackRemains)
        {
            Commands.Remove(command);
            Commands.Add(command, new Withheld
            {
                Actor = actor, MainHandAttackRemains = mainHandAttackRemains, OffHandAttackRemains = offHandAttackRemains
            });
        }

        private static void Refuse(UnitAttack command, UnitEntityData actor, ItemEntityWeapon firearm, string reason, bool roundLimit,
            string route)
        {
            Commands.Remove(command);
            Commands.Add(command, new Withheld { Actor = actor, Refused = true });
            Interlocked.Increment(ref _refused);
            FirearmUseEligibility.Refused(actor, "attack-list:" + route,
                reason ?? FirearmUsePolicy.DeniedMessage(actor.CharacterName, firearm == null ? null : firearm.Name),
                NativeFirearmAttackOrder.SimulatingInput, roundLimit);
        }

        /// <summary>
        /// The native start of every attack of a command. A command with nothing but withheld shots starts none: the
        /// native command is interrupted by its own start (OnStart) before any animation.
        /// </summary>
        private static bool BeforeStartAttack(UnitAttack __instance, ref bool __result)
        {
            Withheld withheld;
            if (__instance == null || !Commands.TryGetValue(__instance, out withheld) || !withheld.Refused) return true;
            __result = false;
            return false;
        }

        private static void Report(UnitEntityData actor, ItemEntityWeapon firearm, string reason, bool roundLimit, string route, int withheld,
            int kept)
        {
            Interlocked.Add(ref _shots, withheld);
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Info("firearms", "use.shot-withheld", "route=" + route + ";unit=" + actor.CharacterName +
                    ";withheld=" + withheld + ";kept=" + kept + ";firearm=" + (firearm == null ? "none" : firearm.Blueprint.name));
            FirearmUseEligibility.Refused(actor, "shot-withheld:" + route,
                reason ?? FirearmUsePolicy.DeniedMessage(actor.CharacterName, firearm == null ? null : firearm.Name),
                NativeFirearmAttackOrder.SimulatingInput, roundLimit);
        }

        // The acting command is saved and restored around each OnAction so a nested attack resolution keeps its own.
        private static void BeforeAction(UnitAttack __instance, out Withheld __state)
        {
            __state = _acting;
            Withheld withheld;
            _acting = __instance != null && Commands.TryGetValue(__instance, out withheld) ? withheld : null;
        }

        private static void AfterAction(Withheld __state)
        {
            _acting = __state;
        }

        private static bool BeforeTwoWeaponPenalty(RuleCalculateAttackBonusWithoutTarget __0)
        {
            Withheld withheld = _acting;
            if (withheld == null || withheld.Refused || __0 == null ||
                !FirearmUsePolicy.WithholdsTwoWeaponPenalty(true, withheld.MainHandAttackRemains, withheld.OffHandAttackRemains))
                return true;
            var attack = __0.Reason == null ? null : __0.Reason.Rule as RuleAttackWithWeapon;
            if (attack == null || !attack.IsFullAttack || !ReferenceEquals(attack.Initiator, withheld.Actor)) return true;
            Interlocked.Increment(ref _penalties);
            return false;
        }

        private static void Failure(Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("firearms", "use.shot-withholding-failed",
                    "A firearm shot could not be withheld from the attack list; the shot is stopped at its attack roll.",
                    exception);
        }
    }
}
