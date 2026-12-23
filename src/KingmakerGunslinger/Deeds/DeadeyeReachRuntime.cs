using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.Visual.Decals;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Deeds
{
    /// <summary>
    /// Lets an armed Deadeye shot start from <see cref="DeadeyeReachPolicy"/>'s reach. The native attack command decides
    /// where it may start in GetApproachRadius, long before the attack roll consumes the armed state. That one value
    /// feeds the turn-based preview, its path, the approach and the start check, so it is the only range changed here.
    /// Weapon blueprints, threat, spells and scatter cones keep theirs. Queries never change the armed state.
    /// </summary>
    internal static class DeadeyeReachRuntime
    {
        private sealed class RollPenalty
        {
            internal bool Applied;
        }

        private static readonly Func<UnitAttack, UnitEntityData, float> NativeRadius =
            (Func<UnitAttack, UnitEntityData, float>)Delegate.CreateDelegate(typeof(Func<UnitAttack, UnitEntityData, float>),
                AccessTools.Method(typeof(UnitAttack), "GetApproachRadius", new[] { typeof(UnitEntityData) }));
        private static readonly Action<UnitCommand, float> SetApproachRadius =
            (Action<UnitCommand, float>)Delegate.CreateDelegate(typeof(Action<UnitCommand, float>),
                AccessTools.Property(typeof(UnitCommand), "ApproachRadius").GetSetMethod(true));
        private static readonly MethodInfo SetFullAttack =
            AccessTools.Property(typeof(UnitAttack), "IsFullAttack").GetSetMethod(true);
        private static readonly FieldInfo HighlightedUnit = AccessTools.Field(typeof(TurnController), "m_HighlightedUnit");

        // Commands whose radius was extended, so a later loss of the armed state is noticed before they start.
        private sealed class ExtendedOrder
        {
            // The order started while its native reach already covered the target.
            internal bool NativeStart;
        }

        private static readonly ConditionalWeakTable<UnitAttack, ExtendedOrder> Extended =
            new ConditionalWeakTable<UnitAttack, ExtendedOrder>();
        // The armed reach each shown range ring was last drawn with (0 for the native range).
        private static readonly ConditionalWeakTable<CharacterUIDecal, StrongBox<float>> Rings =
            new ConditionalWeakTable<CharacterUIDecal, StrongBox<float>>();
        private static readonly ConditionalWeakTable<RuleAttackRoll, RollPenalty> Penalties =
            new ConditionalWeakTable<RuleAttackRoll, RollPenalty>();

        internal static Buff ArmedBuff(UnitEntityData actor)
        {
            DeadeyeBlueprintSet deadeye = BlueprintBootstrap.Deadeye;
            if (deadeye == null || actor == null || actor.Descriptor == null) return null;
            return actor.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(
                buff => ReferenceEquals(buff.Blueprint, deadeye.ArmedBuff));
        }

        /// <summary>The armed reach in meters of this exact held firearm, or null when Deadeye does not extend it.</summary>
        internal static float? ArmedReach(UnitEntityData actor, ItemEntityWeapon weapon, bool charge = false)
        {
            // The armed state is asked first: without it nothing else is read and the native range stands. An empty
            // firearm counts only when a free reload loads it for the shot; any other reload is an order of its own.
            if (weapon == null || ArmedBuff(actor) == null) return null;
            ExactEquippedFirearmContext firearm;
            string reason;
            if (!ExactEquippedFirearmResolver.TryResolveItem(actor.Descriptor, weapon, out firearm, out reason)) return null;
            var request = new DeadeyeReachRequest
            {
                MayFire = FirearmUseEligibility.MayFire(actor),
                // The native charge ability measures its run with an attack that is marked as a charge only afterwards.
                IsCharge = charge || actor.Descriptor.State.IsCharging,
                IsRestricted = FirearmUseEligibility.ItemShotRefusal(actor, weapon) != null,
                CanDischarge = !firearm.Firearm.Repository.State.IsEmpty ||
                    DualFirearmAttackRuntime.LegalFreeReload(actor, weapon) != null ||
                    DualFirearmAttackRuntime.FreeLightning(actor, weapon, false) != null,
                Definition = firearm.Definition,
                Condition = firearm.EffectiveCondition
            };
            return DeadeyeReachPolicy.Extends(request)
                ? new Feet(DeadeyeReachPolicy.ArmedFeet(firearm.Definition)).Meters : (float?)null;
        }

        private static bool BeyondNative(UnitEntityData actor, UnitEntityData target, float weaponRange)
        {
            return DeadeyeReachPolicy.Beyond(actor.DistanceTo(target),
                actor.View.Corpulence + target.View.Corpulence + weaponRange);
        }

        /// <summary>
        /// True when an armed shot is the only attack of this order that can reach the target: every weapon in it,
        /// null standing for one of the unit's other limbs, falls short with its own range. Such an order is one attack.
        /// </summary>
        internal static bool OnlyArmedShotReaches(UnitEntityData actor, UnitEntityData target, IList<ItemEntityWeapon> order)
        {
            if (order == null || order.Count == 0 || target == null || actor == null || actor.View == null ||
                target.View == null || ArmedBuff(actor) == null) return false;
            float longest = order.Where(weapon => weapon != null).Select(weapon => weapon.AttackRange.Meters).DefaultIfEmpty(0f).Max();
            if (order.Contains(null) && actor.Body.AdditionalLimbs != null)
                foreach (WeaponSlot limb in actor.Body.AdditionalLimbs)
                    if (limb != null && limb.HasWeapon) longest = Math.Max(longest, limb.Weapon.AttackRange.Meters);
            // The command extends its first attack only; two pistols are planned with whichever of them can fire.
            return BeyondNative(actor, target, longest) && (ArmedReach(actor, order[0]).HasValue ||
                ExactEquippedFirearmResolver.IsDualEarlyPistols(actor.Descriptor) && order.Any(weapon => ArmedReach(actor, weapon).HasValue));
        }

        /// <summary>The enemy the player points at during this unit's own turn, or null.</summary>
        internal static UnitEntityData HoveredTarget(UnitEntityData actor)
        {
            if (actor == null || HighlightedUnit == null || !CombatController.IsInTurnBasedCombat()) return null;
            TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            return turn != null && ReferenceEquals(turn.Unit, actor) ? HighlightedUnit.GetValue(turn) as UnitEntityData : null;
        }

        /// <summary>
        /// Called when this roll consumed the armed state with touch armor class beyond the effective first increment.
        /// The penalty belongs to this roll alone: the state is already gone when the attack bonus is calculated.
        /// </summary>
        internal static void ShotResolved(RuleAttackRoll roll, DeadeyeDecision decision)
        {
            UnitEntityData actor = roll.Initiator, target = roll.Target;
            RuleAttackWithWeapon attack = roll.RuleAttackWithWeapon;
            if (attack == null || actor.View == null || target.View == null) return;
            // The command assigns LastAttackRule before it triggers the rule, so this names the exact committed attack.
            UnitAttack command = actor.Commands.Raw.Concat(new[] { actor.Commands.PreviousCommand }).OfType<UnitAttack>()
                .FirstOrDefault(value => ReferenceEquals(value.LastAttackRule, attack));
            AttackHandInfo planned = command == null ? null : command.PlannedAttack;
            bool own = planned != null && !command.IsCharge && ReferenceEquals(planned.Weapon, roll.Weapon) &&
                ReferenceEquals(command.Target, target);
            ExtendedOrder order;
            if (!own || !Extended.TryGetValue(command, out order)) return;
            float native = actor.View.Corpulence + target.View.Corpulence + planned.WeaponRange;
            // In real time a started native attack still resolves up to 5 ft farther out, also against its next target.
            if (order.NativeStart && !CombatController.IsInTurnBasedCombat()) native += 5.Feet().Meters;
            int penalty = DeadeyeReachPolicy.Penalty(true, decision.UsesTouchArmorClass, actor.DistanceTo(target), native);
            if (penalty == 0) return;
            lock (Penalties) { Penalties.GetValue(roll, _ => new RollPenalty()); }
        }

        private static bool ClaimPenalty(RuleAttackRoll roll)
        {
            lock (Penalties)
            {
                RollPenalty penalty;
                if (roll == null || !Penalties.TryGetValue(roll, out penalty) || penalty.Applied) return false;
                return penalty.Applied = true;
            }
        }

        /// <summary>False when either unit has no view, so nothing was measured.</summary>
        private static bool Refresh(UnitAttack command)
        {
            if (command.Executor == null || command.Executor.View == null || command.Target == null ||
                command.Target.View == null) return false;
            SetApproachRadius(command, NativeRadius(command, command.Target));
            return true;
        }

        private static void ObserveStart(UnitAttack command)
        {
            ExtendedOrder order;
            AttackHandInfo planned = command.PlannedAttack;
            if (planned == null || command.Target == null || !Extended.TryGetValue(command, out order)) return;
            order.NativeStart = !BeyondNative(command.Executor, command.Target, planned.WeaponRange);
        }

        private static bool WasExtended(UnitAttack command)
        {
            ExtendedOrder ignored;
            return Extended.TryGetValue(command, out ignored);
        }

        private static void Failure(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("deadeye", eventName, "Deadeye's armed reach failed closed to the native range.", exception);
        }

        /// <summary>The native start radius of this command's own planned attack against this exact unit.</summary>
        [HarmonyPatch(typeof(UnitAttack), "GetApproachRadius", new[] { typeof(UnitEntityData) })]
        private static class ArmedStartRadius
        {
            private static void Postfix(UnitAttack __instance, UnitEntityData unit, ref float __result)
            {
                try
                {
                    UnitEntityData actor = __instance.Executor;
                    if (unit == null || ArmedBuff(actor) == null) return;
                    AttackHandInfo planned = __instance.PlannedAttack;
                    float? armed = planned == null ? null : ArmedReach(actor, planned.Hand.MaybeWeapon, __instance.IsCharge);
                    if (!armed.HasValue) return;
                    float extended = DeadeyeReachPolicy.ApproachRadius(__result, planned.WeaponRange, armed.Value);
                    if (extended <= __result) return;
                    // An order first extended after it started did start with its native reach.
                    Extended.GetValue(__instance, _ => new ExtendedOrder { NativeStart = __instance.IsStarted });
                    __result = extended;
                }
                catch (Exception exception) { Failure("reach.failed", exception); }
            }
        }

        /// <summary>
        /// The native command keeps the radius it was given until it starts. An order that was extended, or whose shooter
        /// armed Deadeye afterwards, is measured again before the engine decides whether it approaches or starts: an
        /// expired state, another target or another weapon falls back to the native range.
        /// </summary>
        [HarmonyPatch(typeof(UnitActionController), "TickCommand")]
        private static class RevalidateBeforeStart
        {
            private static void Prefix(UnitCommand command)
            {
                var attack = command as UnitAttack;
                if (attack == null || attack.IsStarted || attack.IsFinished) return;
                try
                {
                    AttackHandInfo planned = attack.PlannedAttack;
                    if ((WasExtended(attack) || planned != null &&
                        ArmedReach(attack.Executor, planned.Hand.MaybeWeapon, attack.IsCharge).HasValue) && Refresh(attack))
                        ObserveStart(attack);
                }
                catch (Exception exception) { Failure("reach.refresh-failed", exception); }
            }
        }

        /// <summary>After the armed shot, any further attack of the same command is measured with its own range at once.</summary>
        [HarmonyPatch(typeof(UnitAttack), "OnAction")]
        private static class RevalidateAfterShot
        {
            [HarmonyPriority(Priority.First)]
            private static void Postfix(UnitAttack __instance)
            {
                try { if (WasExtended(__instance) && __instance.PlannedAttack != null) Refresh(__instance); }
                catch (Exception exception) { Failure("reach.refresh-failed", exception); }
            }
        }

        /// <summary>
        /// Deadeye covers one shot. When no other attack of a full attack could reach the target, the command is an
        /// ordinary single attack: it costs a standard action and reloads for no impossible follow-up. The native command
        /// builds its list again when it starts, so a target that came closer gets the full attack back.
        /// </summary>
        [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
        private static class SingleWhenOnlyArmedShotReaches
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(UnitAttack __instance, ref List<AttackHandInfo> __result)
            {
                bool cleared = false;
                try
                {
                    if (__instance.ForceFullAttack || !__instance.IsFullAttack || __instance.IsCharge || __result == null ||
                        __result.Count < 2 || !ArmedReach(__instance.Executor, __result[0].Hand.MaybeWeapon).HasValue ||
                        !OnlyArmedShotReaches(__instance.Executor, __instance.Target, __result.Select(a => a.Hand.MaybeWeapon).ToList()))
                        return;
                    // The single plan is made as a single attack, so the flag goes first and comes back if planning fails.
                    SetFullAttack.Invoke(__instance, new object[] { false });
                    cleared = true;
                    // Two pistols are planned again as one shot, so no off-hand penalty or reload is held for the rest.
                    List<AttackHandInfo> single = ExactEquippedFirearmResolver.IsDualEarlyPistols(__instance.Executor.Descriptor)
                        ? __instance.CreateSingleAttack() : null;
                    __result = single != null && single.Count == 1 ? single : new List<AttackHandInfo> { __result[0] };
                }
                catch (Exception exception)
                {
                    if (cleared) SetFullAttack.Invoke(__instance, new object[] { true });
                    Failure("reach.single-failed", exception);
                }
            }
        }

        [HarmonyPatch(typeof(RuleCalculateAttackBonus), "OnTrigger")]
        private static class PenalizeExtendedShot
        {
            private static void Prefix(RuleCalculateAttackBonus __instance, RulebookEventContext context)
            {
                try
                {
                    if (context == null || __instance.Weapon == null) return;
                    // The rule that is calculating this bonus: the event directly below it on the native stack.
                    var roll = context.PreviousEvent as RuleAttackRoll;
                    if (roll == null || !ReferenceEquals(roll.Initiator, __instance.Initiator) ||
                        !ReferenceEquals(roll.Target, __instance.Target) || !ReferenceEquals(roll.Weapon, __instance.Weapon) ||
                        !ClaimPenalty(roll)) return;
                    DeadeyeBlueprintSet deadeye = BlueprintBootstrap.Deadeye;
                    __instance.AddBonus(DeadeyeReachPolicy.RangePenalty, deadeye == null ? null :
                        __instance.Initiator.Descriptor.Abilities.GetAbility(deadeye.Ability));
                }
                catch (Exception exception) { Failure("penalty.failed", exception); }
            }
        }

        /// <summary>The attack-range ring around the shooter shows where the armed shot can be made.</summary>
        [HarmonyPatch(typeof(CharacterUIDecal), "UpdateAttackRange")]
        private static class ArmedRangeRing
        {
            private static void Postfix(CharacterUIDecal __instance, GUIDecal ___m_AttackRange)
            {
                try
                {
                    float armed = RingReach(__instance.Unit);
                    Rings.GetValue(__instance, _ => new StrongBox<float>()).Value = armed;
                    if (___m_AttackRange != null && armed > 0f)
                        ___m_AttackRange.SetSpellRangeScale((__instance.Unit.View.Corpulence + armed) * 2f);
                }
                catch (Exception exception) { Failure("reach.ring-failed", exception); }
            }
        }

        /// <summary>The game draws a ring once and keeps it; arming, expiry and the shot itself redraw the shown one.</summary>
        [HarmonyPatch(typeof(CharacterUIDecal), "ShowAttackRange")]
        private static class ArmedRangeRingChange
        {
            private static readonly Action<CharacterUIDecal> Redraw = (Action<CharacterUIDecal>)Delegate.CreateDelegate(
                typeof(Action<CharacterUIDecal>), AccessTools.Method(typeof(CharacterUIDecal), "UpdateAttackRange"));

            private static void Postfix(CharacterUIDecal __instance, bool ___m_IsAttackShow)
            {
                try
                {
                    StrongBox<float> drawn;
                    if (___m_IsAttackShow && __instance.Unit != null && Rings.TryGetValue(__instance, out drawn) &&
                        drawn.Value != RingReach(__instance.Unit)) Redraw(__instance);
                }
                catch (Exception exception) { Failure("reach.ring-failed", exception); }
            }
        }

        /// <summary>The armed reach of the unit's first weapon when it exceeds the native range, otherwise 0.</summary>
        private static float RingReach(UnitEntityData actor)
        {
            if (ArmedBuff(actor) == null) return 0f;
            ItemEntityWeapon weapon = actor.GetFirstWeapon();
            float? armed = ArmedReach(actor, weapon);
            return armed.HasValue && armed.Value > weapon.AttackRange.Meters ? armed.Value : 0f;
        }
    }
}
