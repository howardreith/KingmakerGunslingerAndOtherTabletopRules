using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Visual.Decals;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;
using TurnBased.Controllers;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// Lets an ordinary attack with an early firearm be made from five range increments away. The attack command asks
    /// GetApproachRadius where it may start; that one value feeds the turn-based preview, the path, the approach and the start check.
    /// The weapon's own range stays one increment, so threat, charges, deeds and spells that read it are unchanged. Sight, hiding and
    /// every other condition of an attack are the game's own. Nothing here changes a character, an item or a resource.
    /// </summary>
    internal static class FirearmReachRuntime
    {
        private static readonly Func<UnitAttack, UnitEntityData, float> ApproachRadius =
            (Func<UnitAttack, UnitEntityData, float>)Delegate.CreateDelegate(typeof(Func<UnitAttack, UnitEntityData, float>),
                AccessTools.Method(typeof(UnitAttack), "GetApproachRadius", new[] { typeof(UnitEntityData) }));
        private static readonly Action<UnitCommand, float> SetApproachRadius =
            (Action<UnitCommand, float>)Delegate.CreateDelegate(typeof(Action<UnitCommand, float>),
                AccessTools.Property(typeof(UnitCommand), "ApproachRadius").GetSetMethod(true));
        private static readonly MethodInfo SetFullAttack = AccessTools.Property(typeof(UnitAttack), "IsFullAttack").GetSetMethod(true);
        private static readonly FieldInfo HighlightedUnit = AccessTools.Field(typeof(TurnController), "m_HighlightedUnit");
        // The reach each shown range ring was last drawn with (0 for the game's own range).
        private static readonly ConditionalWeakTable<CharacterUIDecal, StrongBox<float>> Rings =
            new ConditionalWeakTable<CharacterUIDecal, StrongBox<float>>();

        /// <summary>
        /// How far this unit can fire this item, edge to edge in meters, or null when the item isn't an early firearm.
        /// <paramref name="nextShot"/> is false for shots that an armed effect can't help: Steady Aim and Deadeye cover one shot only.
        /// </summary>
        internal static float? ReachMeters(UnitEntityData shooter, ItemEntityWeapon weapon, bool nextShot)
        {
            FirearmDefinition definition;
            if (shooter == null || shooter.Descriptor == null || !ExactEquippedFirearmResolver.TryReadDefinition(weapon, out definition) ||
                !FirearmRangeBandPolicy.Applies(definition)) return null;
            double reach = FirearmRangeBandPolicy.ReachMeters(definition, nextShot ? Archetypes.SteadyAimRuntime.ArmedBonusFeet(shooter, definition) : 0);
            double? paid = nextShot ? Deeds.DeadeyeRuntime.PaidReachMeters(shooter, definition) : null;
            return (float)(paid.HasValue ? Math.Min(reach, paid.Value) : reach);
        }

        /// <summary>The band of the next shot with this item, with the effects armed for it, or null when the item isn't an early firearm.</summary>
        internal static FirearmRangeBand NextShot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon)
        {
            FirearmDefinition definition;
            return ExactEquippedFirearmResolver.TryReadDefinition(weapon, out definition)
                ? FirearmRangeBandRuntime.Measure(shooter, target, weapon, Archetypes.SteadyAimRuntime.ArmedBonusFeet(shooter, definition)) : null;
        }

        private static bool IsCharge(UnitAttack command)
        {
            // The charge ability measures its run with an attack that is marked as a charge only afterwards.
            return command.IsCharge || command.Executor.Descriptor.State.IsCharging;
        }

        private static float? PlannedReach(UnitAttack command, out AttackHandInfo planned)
        {
            planned = command.Executor == null ? null : command.PlannedAttack;
            return planned == null || IsCharge(command) ? null : ReachMeters(command.Executor, planned.Hand.MaybeWeapon, true);
        }

        /// <summary>
        /// The attacks of this order that reach the target from where the shooter stands, by position. Null stands for one of the
        /// unit's other limbs. An order without a firearm, and one for two pistols, is never changed.
        /// </summary>
        private static List<int> Reaching(UnitEntityData shooter, UnitEntityData target, IList<ItemEntityWeapon> order)
        {
            if (shooter == null || target == null || shooter.View == null || target.View == null || order.Count < 2 ||
                ExactEquippedFirearmResolver.IsDualEarlyPistols(shooter.Descriptor)) return null;
            float? first = ReachMeters(shooter, order[0], true);
            if (!first.HasValue) return null;
            var limbs = shooter.Body.AdditionalLimbs;
            double limb = limbs == null ? 0d : limbs.Where(slot => slot != null && slot.HasWeapon)
                .Select(slot => (double)slot.Weapon.AttackRange.Meters).DefaultIfEmpty(0d).Max();
            List<int> kept = FirearmRangeBandPolicy.Reaching(order.Select((weapon, index) => index == 0 ? first.Value :
                weapon == null ? limb : ReachMeters(shooter, weapon, false) ?? (double)weapon.AttackRange.Meters).ToList(),
                FirearmRangeBandRuntime.EdgeMeters(shooter, target));
            return kept.Count == order.Count ? null : kept;
        }

        /// <summary>The previewed order with the attacks that fall short of the enemy the player points at left out.</summary>
        internal static IList<ItemEntityWeapon> PreviewOrder(UnitEntityData shooter, IList<ItemEntityWeapon> order)
        {
            List<int> kept = Reaching(shooter, HoveredTarget(shooter), order);
            return kept == null ? order : kept.Select(index => order[index]).ToList();
        }

        /// <summary>The enemy the player points at during this unit's own turn, or null.</summary>
        internal static UnitEntityData HoveredTarget(UnitEntityData shooter)
        {
            if (shooter == null || HighlightedUnit == null || !CombatController.IsInTurnBasedCombat()) return null;
            TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            return turn != null && ReferenceEquals(turn.Unit, shooter) ? HighlightedUnit.GetValue(turn) as UnitEntityData : null;
        }

        private static void Failure(string eventName, Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context))
                context.Logger.Failure("firearms", eventName, "The firearm's range increments were not applied here; the game's own range stays.", exception);
        }

        /// <summary>The start radius of this command's own planned attack against this exact unit.</summary>
        [HarmonyPatch(typeof(UnitAttack), "GetApproachRadius", new[] { typeof(UnitEntityData) })]
        private static class StartRadius
        {
            private static void Postfix(UnitAttack __instance, UnitEntityData unit, ref float __result)
            {
                try
                {
                    AttackHandInfo planned;
                    float? reach = unit == null ? null : PlannedReach(__instance, out planned);
                    if (reach.HasValue)
                        __result = FirearmRangeBandPolicy.ApproachRadius(__result, __instance.PlannedAttack.WeaponRange, reach.Value);
                }
                catch (Exception exception) { Failure("reach.failed", exception); }
            }
        }

        /// <summary>
        /// The command keeps the radius it was given until it starts. A firearm order is measured again before the engine decides
        /// whether it approaches or starts: an effect that was armed or ran out meanwhile, another target or another weapon counts.
        /// </summary>
        [HarmonyPatch(typeof(UnitActionController), "TickCommand")]
        private static class RevalidateBeforeStart
        {
            private static bool Prefix(UnitCommand command)
            {
                try
                {
                    AttackHandInfo planned;
                    var attack = command as UnitAttack;
                    if (attack != null && !attack.IsStarted && !attack.IsFinished && PlannedReach(attack, out planned).HasValue && attack.Executor.View != null && attack.Target != null && attack.Target.View != null)
                        SetApproachRadius(attack, ApproachRadius(attack, attack.Target));
                    // An armed Deadeye is priced from the same place, before each step until the shot.
                    return !Deeds.DeadeyeIntentRuntime.Stops(command);
                }
                catch (Exception exception)
                {
                    Failure("reach.refresh-failed", exception);
                    return true;
                }
            }
        }

        /// <summary>In real time the game lets a started attack finish up to 5 ft beyond its range. There is no sixth increment to fire into.</summary>
        [HarmonyPatch(typeof(UnitAttack), "IsUnitInFiveFeetRange", new[] { typeof(UnitEntityData) })]
        private static class NoAllowanceBeyondTheLastIncrement
        {
            private static void Postfix(UnitAttack __instance, UnitEntityData unit, ref bool __result)
            {
                try
                {
                    AttackHandInfo planned;
                    if (__result && PlannedReach(__instance, out planned).HasValue)
                        __result = __instance.Executor.DistanceTo(unit) <= ApproachRadius(__instance, unit);
                }
                catch (Exception exception) { Failure("reach.allowance-failed", exception); }
            }
        }

        /// <summary>
        /// A full attack keeps the attacks that reach. When only the first one does, it is an ordinary single attack: it costs a
        /// standard action and reloads for no impossible follow-up. The game builds its list again when the command starts, so a
        /// target that came closer gets the whole full attack back.
        /// </summary>
        [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
        private static class OnlyAttacksThatReach
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(UnitAttack __instance, ref List<AttackHandInfo> __result)
            {
                try
                {
                    if (__result == null || __result.Count < 2 || __instance.ForceFullAttack || !__instance.IsFullAttack || IsCharge(__instance)) return;
                    List<AttackHandInfo> all = __result;
                    List<int> kept = Reaching(__instance.Executor, __instance.Target, all.Select(attack => attack.Hand.MaybeWeapon).ToList());
                    if (kept == null) return;
                    if (kept.Count == 1) SetFullAttack.Invoke(__instance, new object[] { false });
                    __result = kept.Select(index => all[index]).ToList();
                }
                catch (Exception exception) { Failure("reach.order-failed", exception); }
            }
        }

        /// <summary>The distance at which an automatic attack counts a target as in range. It decides nothing about sight or targets.</summary>
        internal static void InstallAutomaticAttackRange(HarmonyInstance harmony)
        {
            // The native attack action is not a public type.
            harmony.Patch(typeof(UnitCommand).Assembly.GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack", true)
                .GetMethod("GetRange", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), null,
                new HarmonyMethod(typeof(FirearmReachRuntime).GetMethod("AutomaticAttackRange", BindingFlags.Static | BindingFlags.NonPublic)), null);
        }

        private static void AutomaticAttackRange(DecisionContext __0, ref float __result)
        {
            try
            {
                UnitEntityData unit = __0 == null ? null : __0.Unit;
                if (unit == null || unit.Body == null) return;
                // The same hand as the game: the main hand's weapon, or the other hand's when the main hand has none.
                ItemEntityWeapon weapon = unit.Body.PrimaryHand.MaybeWeapon ?? unit.Body.SecondaryHand.MaybeWeapon;
                float? reach = ReachMeters(unit, weapon, true);
                // Any other value belongs to a spell or ability that the unit uses instead of its weapon.
                if (reach.HasValue && __result == weapon.AttackRange.Meters) __result = reach.Value;
            }
            catch (Exception exception) { Failure("reach.automatic-failed", exception); }
        }

        /// <summary>Fire Both Barrels is an ordinary attack with both rounds, so it reaches as far as the shot without an armed effect.</summary>
        private static float? FireBothReach(AbilityData ability)
        {
            return ability == null || ability.Caster == null || ability.Caster.Unit == null || !DoubleBarreledFirearms.IsFireBoth(ability.Blueprint)
                ? null : ReachMeters(ability.Caster.Unit, FireBothRuntime.SelectedWeapon(ability), false);
        }

        [HarmonyPatch(typeof(AbilityData), "GetApproachDistance", new[] { typeof(UnitEntityData) })]
        private static class FireBothApproach
        {
            private static void Postfix(AbilityData __instance, UnitEntityData __0, ref float __result)
            {
                try
                {
                    float? reach = FireBothReach(__instance);
                    if (reach.HasValue && __0 != null) __result = __0.Corpulence + __instance.Caster.Unit.Corpulence + reach.Value;
                }
                catch (Exception exception) { Failure("reach.fire-both-failed", exception); }
            }
        }

        [HarmonyPatch(typeof(AbilityData), "GetVisualDistance")]
        private static class FireBothRing
        {
            private static void Postfix(AbilityData __instance, ref float __result)
            {
                try
                {
                    float? reach = FireBothReach(__instance);
                    if (reach.HasValue) __result = __instance.Caster.Unit.Corpulence + reach.Value;
                }
                catch (Exception exception) { Failure("reach.fire-both-failed", exception); }
            }
        }

        /// <summary>The attack-range ring around the shooter shows how far the next shot reaches.</summary>
        [HarmonyPatch(typeof(CharacterUIDecal), "UpdateAttackRange")]
        private static class RangeRing
        {
            private static void Postfix(CharacterUIDecal __instance, GUIDecal ___m_AttackRange)
            {
                try
                {
                    float reach = RingReach(__instance.Unit);
                    Rings.GetValue(__instance, _ => new StrongBox<float>()).Value = reach;
                    if (___m_AttackRange != null && reach > 0f)
                        ___m_AttackRange.SetSpellRangeScale((__instance.Unit.View.Corpulence + reach) * 2f);
                }
                catch (Exception exception) { Failure("reach.ring-failed", exception); }
            }
        }

        /// <summary>The game draws a ring once and keeps it. An armed effect, its end and the shot itself redraw the shown one.</summary>
        [HarmonyPatch(typeof(CharacterUIDecal), "ShowAttackRange")]
        private static class RangeRingChange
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

        private static float RingReach(UnitEntityData shooter)
        {
            return shooter == null ? 0f : ReachMeters(shooter, shooter.GetFirstWeapon(), true) ?? 0f;
        }
    }
}
