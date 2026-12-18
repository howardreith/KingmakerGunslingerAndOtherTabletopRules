using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Diagnostics;
using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>What a held creature may do, how it escapes without a click, and how a caster ends a field.</summary>
    internal static class BlackTentaclesControl
    {
        private static readonly MethodInfo SetDifficulty = Setter(typeof(RuleCheckConcentration), "DC");
        private static readonly MethodInfo SetConcentrationFailed = Setter(typeof(UnitUseAbility), "ConcentrationCheckFailed");
        // The native attack action is not a public type.
        private static readonly Type AttackAction = typeof(BlueprintAiAction).Assembly
            .GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack", false);
        // Attack commands with nothing a held creature can do. They stop before their first attack.
        private static readonly ConditionalWeakTable<UnitAttack, object> Refused = new ConditionalWeakTable<UnitAttack, object>();
        // The field each dismissal was aimed at when it was ordered, and the one its cast committed to.
        private static readonly ConditionalWeakTable<UnitUseAbility, string> Aimed = new ConditionalWeakTable<UnitUseAbility, string>();
        private static readonly ConditionalWeakTable<AbilityData, string> Committed = new ConditionalWeakTable<AbilityData, string>();
        private static RuleCheckConcentration s_check;
        private static int s_fieldLevel;

        private static MethodInfo Setter(Type type, string property)
        {
            PropertyInfo value = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public);
            return value == null ? null : value.GetSetMethod(true);
        }

        internal static void VerifyContract()
        {
            if (SetDifficulty == null || SetConcentrationFailed == null || AttackAction == null || AreaDuration == null)
                throw new MissingMemberException("The native concentration, attack-action or area contract was unavailable.");
        }

        internal static bool Held(UnitEntityData unit)
        {
            AreaEffectEntityData area;
            return BlackTentaclesRuntime.HoldOn(unit, out area) != null;
        }

        // ---- Concentration -------------------------------------------------------------------------------------------

        /// <summary>Casting a spell or using a spell-like ability. Wands, potions, worn items and a held charge are not casting.</summary>
        private static bool IsCasting(AbilityData spell)
        {
            if (spell == null || spell.StickyTouch != null ||
                spell.Blueprint.Type != AbilityType.Spell && spell.Blueprint.Type != AbilityType.SpellLike) return false;
            return spell.SourceItem == null ||
                spell.SourceItemUsableBlueprint != null && spell.SourceItemUsableBlueprint.Type == UsableItemType.Scroll;
        }

        /// <summary>One check per cast, beside any other reason the engine has to ask for one.</summary>
        internal static void Concentrate(UnitUseAbility command)
        {
            AreaEffectEntityData area;
            if (command.Cutscene || command.ConcentrationCheckFailed || !IsCasting(command.Spell) ||
                BlackTentaclesRuntime.HoldOn(command.Executor, out area) == null) return;
            RuleCheckConcentration outer = s_check;
            int outerLevel = s_fieldLevel;
            var check = new RuleCheckConcentration(command.Executor, command.Spell);
            s_check = check;
            s_fieldLevel = BlackTentaclesRuntime.FieldOf(area).CasterLevel;
            try { Rulebook.Trigger(check); }
            finally { s_check = outer; s_fieldLevel = outerLevel; }
            if (!check.Success) SetConcentrationFailed.Invoke(command, new object[] { true });
        }

        /// <summary>The engine's own check, log and displays, at the grapple's difficulty instead of its flat 15 + spell level.</summary>
        internal static void AdjustDifficulty(RuleCheckConcentration check)
        {
            if (s_check == null || !ReferenceEquals(check, s_check)) return;
            SetDifficulty.Invoke(check, new object[] { BlackTentaclesRules.ConcentrationDifficulty(s_fieldLevel, check.DC - 15) });
        }

        // ---- Hands ---------------------------------------------------------------------------------------------------

        private static bool NeedsBothHands(WeaponSlot slot)
        {
            ItemEntityWeapon weapon = slot.MaybeWeapon;
            return weapon != null && (weapon.Blueprint.IsTwoHanded || weapon.Blueprint.Double || weapon.IsSecondPartOfDoubleWeapon);
        }

        private static HeldAttack Describe(WeaponSlot slot)
        {
            var hand = slot as HandSlot;
            ItemEntityWeapon weapon = slot.MaybeWeapon;
            return new HeldAttack
            {
                NeedsBothHands = NeedsBothHands(slot), MainHand = hand != null && hand.IsPrimaryHand,
                OffHandWeapon = hand != null && !hand.IsPrimaryHand && weapon != null && !weapon.Blueprint.IsNatural
            };
        }

        /// <summary>
        /// The first weapon, in the engine's own order, that one hand or limb can use. The engine calls the empty hand beside
        /// a two-handed weapon an unarmed strike; an order to use the weapon is not an order to punch.
        /// </summary>
        private static WeaponSlot OneHandedSlot(UnitEntityData unit)
        {
            if (unit.Body.HandsAreEnabled)
                foreach (WeaponSlot hand in new WeaponSlot[] { unit.Body.PrimaryHand, unit.Body.SecondaryHand })
                    if (hand != null && hand.HasWeapon && !NeedsBothHands(hand) && (hand.HasItem || !unit.Body.PrimaryHand.HasItem)) return hand;
            return unit.Body.AdditionalLimbs.FirstOrDefault(limb => limb != null && limb.HasWeapon && limb.HasItem && !NeedsBothHands(limb));
        }

        internal static void LimitAttacks(UnitAttack command, ref List<AttackHandInfo> attacks)
        {
            UnitEntityData unit = command.Executor;
            Refused.Remove(command);
            if (attacks == null || attacks.Count == 0 || !Held(unit)) return;
            List<int> keep = BlackTentaclesRules.OneHandedAttacks(attacks.Select(attack => Describe(attack.Hand)).ToList());
            if (keep.Count == attacks.Count) return;
            if (keep.Count == 0)
            {
                WeaponSlot other = OneHandedSlot(unit);
                // The engine cannot build a command without attacks. This one keeps its list and is stopped at its start.
                if (other == null) Refused.Add(command, command.Executor);
                else attacks = new List<AttackHandInfo> { new AttackHandInfo(other, 0, 0) };
                return;
            }
            List<AttackHandInfo> all = attacks;
            attacks = keep.Select((index, number) => new AttackHandInfo(all[index].Hand, all[index].AttackBonusPenalty, number)).ToList();
        }

        internal static bool IsRefused(UnitAttack command)
        {
            object refused;
            if (!Refused.TryGetValue(command, out refused)) return false;
            NativeCombatLog.Publish("black-tentacles", "combat-log", command.Executor.CharacterName +
                " can't use a two-handed weapon while held by the Black Tentacles.", "refused");
            return true;
        }

        /// <summary>The brain does not ask for an attack that the hands could not make.</summary>
        internal static bool WithholdsAttack(BlueprintAiAction action, UnitEntityData unit)
        {
            return AttackAction.IsInstanceOfType(action) && Held(unit) && OneHandedSlot(unit) == null;
        }

        // ---- Escaping without a click --------------------------------------------------------------------------------

        /// <summary>The same paid command the action bar gives. Does nothing without the action for it.</summary>
        private static void TryStruggle(UnitEntityData unit)
        {
            var granted = unit.Descriptor.Abilities.GetAbility(BlackTentaclesRuntime.Blueprints.BreakFree);
            if (granted == null || !unit.Descriptor.State.CanAct || !granted.Data.IsAvailableForCast) return;
            UnitCommand command = UnitUseAbility.CreateCastCommand(granted.Data, unit);
            if (!unit.CombatState.HasCooldownForCommand(command)) unit.Commands.Run(command);
        }

        /// <summary>
        /// The engine's brain has just looked for something to do. A held creature that found nothing struggles. Any useful
        /// action it can still take from where it stands therefore comes first. Creatures the player commands are left alone.
        /// </summary>
        internal static void AfterBrain(UnitEntityData unit)
        {
            if (unit == null || unit.IsDirectlyControllable || unit.Commands.Queue.Count > 0 || unit.Commands.HasUnfinished() || !Held(unit)) return;
            TryStruggle(unit);
        }

        /// <summary>
        /// Real time only, and only for a creature whose own switch is on. An order the player gave comes first unless it is
        /// one the hold makes impossible (walking, or an attack on something out of reach).
        /// </summary>
        internal static void StruggleAutomatically(UnitEntityData unit)
        {
            if (!unit.IsDirectlyControllable || unit.Commands.Queue.Count > 0 ||
                !unit.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, BlackTentaclesRuntime.Blueprints.StruggleMode))) return;
            foreach (UnitCommand command in unit.Commands.Raw)
            {
                if (command == null || command.IsFinished || command is UnitMoveTo) continue;
                if (command.IsStarted || command.AiAction == null && !command.ShouldUnitApproach) return;
            }
            TryStruggle(unit);
        }

        // ---- Dismissal -----------------------------------------------------------------------------------------------

        // Call of the Wild's own "Dismiss Spell": every character has it, and it ends timed areas of its user.
        private const string SharedDismissalId = "5b21f6f7f14347948a2b77e3ae7e1fc4", SharedDismissalAction = "CallOfTheWild.DismissSpells.ContextActionDismissSpell";
        private static readonly FieldInfo AreaDuration = typeof(AreaEffectEntityData).GetField("m_Duration", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>The general command that dismisses this spell too, or null. With it, this spell offers no command of its own.</summary>
        internal static BlueprintAbility SharedDismissal { get; private set; }

        internal static void FindSharedDismissal(LibraryScriptableObject library)
        {
            BlueprintScriptableObject found;
            var ability = library.BlueprintsByAssetId.TryGetValue(SharedDismissalId, out found) ? found as BlueprintAbility : null;
            AbilityEffectRunAction effect = ability == null ? null : ability.GetComponent<AbilityEffectRunAction>();
            SharedDismissal = effect != null && effect.Actions != null && effect.Actions.Actions != null &&
                effect.Actions.Actions.Any(action => action != null && action.GetType().FullName == SharedDismissalAction) ? ability : null;
        }

        /// <summary>
        /// What "Dismiss Spell" would end here if that is one of these fields, or null. It reads the choice that command makes
        /// and changes nothing about it: no creature may stand on the point, and the first timed area of the caster's spells
        /// in the engine's list is taken, whichever spell made it.
        /// </summary>
        internal static AreaEffectEntityData SharedDismissalAt(UnitEntityData caster, Vector3 point)
        {
            if (caster == null || GameHelper.GetTargetsAround(point, 1.Feet().Meters * 0.1f, false).Any()) return null;
            AreaEffectEntityData first = Game.Instance.State.AreaEffects.All.FirstOrDefault(area => area.Context.SourceAbility != null &&
                ReferenceEquals(area.Context.MaybeCaster, caster) && !(area.Context.AssociatedBlueprint is BlueprintBuff) &&
                AreaDuration.GetValue(area) != null && area.View != null && area.View.Shape != null && area.View.Shape.Contains(point));
            return BlackTentaclesRuntime.IsField(first) && Owns(caster, first) ? first : null;
        }

        /// <summary>The field that the dismissal the player is aiming would end, whichever command it is.</summary>
        internal static AreaEffectEntityData AimedAt(AbilityData ability, UnitEntityData caster, Vector3 point)
        {
            if (ability == null) return null;
            if (ReferenceEquals(ability.Blueprint, BlackTentaclesRuntime.Blueprints.Dismiss)) return DismissalAt(caster, point);
            return IsShared(ability) ? SharedDismissalAt(caster, point) : null;
        }

        private static bool IsShared(AbilityData ability)
        {
            return SharedDismissal != null && ability != null && ReferenceEquals(ability.Blueprint, SharedDismissal);
        }

        internal static bool Owns(UnitEntityData caster, AreaEffectEntityData area)
        {
            return caster != null && !area.IsEnded && ReferenceEquals(area.Context.MaybeCaster, caster) && BlackTentaclesRuntime.FieldOf(area).Started;
        }

        /// <summary>The caster's own field that a dismissal aimed here would end, or null.</summary>
        internal static AreaEffectEntityData DismissalAt(UnitEntityData caster, Vector3 point)
        {
            AreaEffectEntityData[] own = BlackTentaclesRuntime.ActiveAreas().Where(area => Owns(caster, area) && area.View != null &&
                area.View.Shape != null && area.View.Shape.Contains(point)).ToArray();
            DismissalCandidate chosen = BlackTentaclesRules.ChooseDismissal(own.Select(area =>
            {
                Vector3 centre = area.View.transform.position;
                return new DismissalCandidate
                {
                    Id = area.UniqueId, X = centre.x, Z = centre.z, Distance = new Vector2(point.x - centre.x, point.z - centre.z).magnitude,
                    Deadline = BlackTentaclesRuntime.FieldOf(area).Deadline
                };
            }));
            return chosen == null ? null : own.First(area => area.UniqueId == chosen.Id);
        }

        private static bool IsDismissal(UnitUseAbility command)
        {
            return command != null && command.Spell != null && (IsShared(command.Spell) ||
                ReferenceEquals(command.Spell.Blueprint, BlackTentaclesRuntime.Blueprints.Dismiss));
        }

        internal static void Aim(UnitUseAbility command)
        {
            if (!IsDismissal(command)) return;
            AreaEffectEntityData area = AimedAt(command.Spell, command.Executor, command.Target.Point);
            Aimed.Remove(command);
            if (area != null) Aimed.Add(command, area.UniqueId);
        }

        private static bool StillThere(UnitUseAbility command, out string id)
        {
            if (!Aimed.TryGetValue(command, out id)) return false;
            AreaEffectEntityData area = Game.Instance.State.AreaEffects[id];
            return BlackTentaclesRuntime.IsField(area) && Owns(command.Executor, area);
        }

        /// <summary>An order whose field has ended is taken back before it acts, so it costs nothing. "Dismiss Spell" aimed elsewhere is left alone.</summary>
        internal static void DropStaleDismissals(IEnumerable<UnitEntityData> units)
        {
            string id;
            foreach (UnitEntityData unit in units)
            {
                var command = unit.Commands == null ? null : unit.Commands.Standard as UnitUseAbility;
                if (IsDismissal(command) && !command.IsActed && !command.IsFinished && !StillThere(command, out id) && (id != null || !IsShared(command.Spell))) command.Interrupt();
            }
        }

        /// <summary>The last word before the cast: never another field than the one the order was aimed at.</summary>
        internal static bool Commit(UnitUseAbility command)
        {
            if (!IsDismissal(command)) return true;
            string id;
            if (IsShared(command.Spell))
            {
                // Aimed at something else: not this spell's business. Otherwise it must still be about to end that same field.
                if (!Aimed.TryGetValue(command, out id)) return true;
                AreaEffectEntityData next = SharedDismissalAt(command.Executor, command.Target.Point);
                return next != null && next.UniqueId == id;
            }
            Committed.Remove(command.Spell);
            if (!StillThere(command, out id)) return false;
            Committed.Add(command.Spell, id);
            return true;
        }

        internal static void Dismiss(UnitEntityData caster, AbilityData ability)
        {
            string id;
            if (ability == null || !Committed.TryGetValue(ability, out id)) return;
            Committed.Remove(ability);
            AreaEffectEntityData area = Game.Instance.State.AreaEffects[id];
            if (!BlackTentaclesRuntime.IsField(area) || !Owns(caster, area)) return;
            area.ForceEnd();
            NativeCombatLog.Publish("black-tentacles", "combat-log", caster.CharacterName + " dismisses the Black Tentacles.", "resolved");
            BlackTentaclesRuntime.Tick(); // every hold and terrain of this field goes with it
        }
    }

    [HarmonyPatch(typeof(UnitUseAbility), "MakeConcentrationCheckIfCastingIsDifficult")]
    internal static class BlackTentaclesConcentrationPatch
    {
        private static void Postfix(UnitUseAbility __instance)
        {
            if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesControl.Concentrate(__instance);
        }
    }

    [HarmonyPatch(typeof(RuleCheckConcentration), "OnTrigger")]
    internal static class BlackTentaclesConcentrationDifficultyPatch
    {
        private static void Postfix(RuleCheckConcentration __instance) { BlackTentaclesControl.AdjustDifficulty(__instance); }
    }

    // A one-handed weapon gripped with both hands is simply used in one, as the engine already does for spell combat.
    [HarmonyPatch(typeof(ItemEntityWeapon), "HoldInTwoHands", MethodType.Getter)]
    internal static class BlackTentaclesGripPatch
    {
        private static void Postfix(ItemEntityWeapon __instance, ref bool __result)
        {
            if (!__result || BlackTentaclesRuntime.Blueprints == null || __instance.Blueprint.IsTwoHanded || __instance.Wielder == null) return;
            if (BlackTentaclesControl.Held(__instance.Wielder.Unit)) __result = false;
        }
    }

    [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
    internal static class BlackTentaclesFullAttackPatch
    {
        private static void Postfix(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesControl.LimitAttacks(__instance, ref __result);
        }
    }

    [HarmonyPatch(typeof(UnitAttack), "CreateSingleAttack")]
    internal static class BlackTentaclesSingleAttackPatch
    {
        private static void Postfix(UnitAttack __instance, ref List<AttackHandInfo> __result)
        {
            if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesControl.LimitAttacks(__instance, ref __result);
        }
    }

    [HarmonyPatch(typeof(UnitAttack), "TryStartNextAttack")]
    internal static class BlackTentaclesAttackStartPatch
    {
        private static bool Prefix(UnitAttack __instance, ref bool __result)
        {
            if (!BlackTentaclesControl.IsRefused(__instance)) return true;
            __result = false;
            return false;
        }
    }

    // Only one weapon attacks while its wielder is held, so there is no second weapon to pay for.
    [HarmonyPatch(typeof(TwoWeaponFightingAttackPenalty), "OnEventAboutToTrigger")]
    internal static class BlackTentaclesTwoWeaponPenaltyPatch
    {
        private static bool Prefix(RuleCalculateAttackBonusWithoutTarget __0)
        {
            return BlackTentaclesRuntime.Blueprints == null || __0 == null || !BlackTentaclesControl.Held(__0.Initiator);
        }
    }

    [HarmonyPatch(typeof(BlueprintAiAction), "IsAvailable")]
    internal static class BlackTentaclesBrainAttackPatch
    {
        private static void Postfix(BlueprintAiAction __instance, DecisionContext context, ref bool __result)
        {
            if (__result && BlackTentaclesRuntime.Blueprints != null && context != null &&
                BlackTentaclesControl.WithholdsAttack(__instance, context.Unit)) __result = false;
        }
    }

    [HarmonyPatch(typeof(AiBrainController), "SelectAction")]
    internal static class BlackTentaclesBrainPatch
    {
        private static void Postfix(UnitEntityData unit)
        {
            if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesControl.AfterBrain(unit);
        }
    }

    [HarmonyPatch(typeof(UnitUseAbility), "Init")]
    internal static class BlackTentaclesDismissalAimPatch
    {
        private static void Postfix(UnitUseAbility __instance) { if (BlackTentaclesRuntime.Blueprints != null) BlackTentaclesControl.Aim(__instance); }
    }

    [HarmonyPatch(typeof(UnitUseAbility), "OnAction")]
    internal static class BlackTentaclesDismissalCommitPatch
    {
        private static bool Prefix(UnitUseAbility __instance, ref UnitCommand.ResultType __result)
        {
            if (BlackTentaclesRuntime.Blueprints == null || BlackTentaclesControl.Commit(__instance)) return true;
            __result = UnitCommand.ResultType.Fail;
            return false;
        }
    }
}
