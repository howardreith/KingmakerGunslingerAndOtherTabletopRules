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
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Development;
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

        // The action bar places an ability by itself only once per character and remembers that in the save. The engine offers to
        // forget it for abilities, but not for switches.
        private static readonly FieldInfo PlacedSwitches = typeof(UnitUISettings).GetField("m_ActivatableAbilityAlreadyAutomaniclyAdded", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void VerifyContract()
        {
            if (PlacedSwitches == null || PlacedSwitches.FieldType != typeof(List<BlueprintActivatableAbility>))
                throw new MissingMemberException("The native action-bar memory was unavailable.");
            if (SetDifficulty == null || SetConcentrationFailed == null || AttackAction == null || AreaDuration == null)
                throw new MissingMemberException("The native concentration, attack-action or area contract was unavailable.");
        }

        /// <summary>
        /// Commands that come and go with a hold or a field belong on the action bar every time, not only the first time. Called
        /// right before they are granted. A slot that still shows one is left alone: the bar fills it with the new command itself.
        /// </summary>
        internal static void OfferAgain(UnitEntityData unit, BlueprintAbility command, BlueprintActivatableAbility toggle)
        {
            if (unit == null || !unit.IsPlayerFaction) return;
            UnitUISettings bar = unit.UISettings;
            MechanicActionBarSlot[] slots = bar.Slots ?? new MechanicActionBarSlot[0];
            if (command != null && !slots.OfType<MechanicActionBarSlotAbility>().Any(slot => slot.Ability != null && ReferenceEquals(slot.Ability.Blueprint, command)))
                bar.RemoveFromAlreadyAutomaticallyAdded(command);
            if (toggle != null && !slots.OfType<MechanicActionBarSlotActivableAbility>().Any(slot => slot.ActivatableAbility != null && ReferenceEquals(slot.ActivatableAbility.Blueprint, toggle)))
                ((List<BlueprintActivatableAbility>)PlacedSwitches.GetValue(bar)).Remove(toggle);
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

        // The engine rebuilds the list at command start. A release during the animation restores
        // Dexterity and the live attack bonus, but cannot put a second weapon back in that list.
        private static readonly ConditionalWeakTable<UnitAttack, ItemEntityWeapon> LonePrimaries =
            new ConditionalWeakTable<UnitAttack, ItemEntityWeapon>();

        internal static void LimitAttacks(UnitAttack command, ref List<AttackHandInfo> attacks)
        {
            LonePrimaries.Remove(command);
            UnitEntityData unit = command.Executor;
            if (attacks == null || attacks.Count == 0 || !Held(unit)) return;
            var hands = attacks.Select(attack => Describe(attack.Hand)).ToList();
            List<int> keep = BlackTentaclesRules.OneHandedAttacks(hands);
            if (command.IsFullAttack && keep.Any(i => hands[i].MainHand) && unit.Body.SecondaryHand.MaybeWeapon != null)
            {
                var primary = unit.Body.PrimaryHand.MaybeWeapon;
                if (primary != null) LonePrimaries.Add(command, primary);
            }
            if (keep.Count == attacks.Count) return;
            if (keep.Count == 0)
            {
                WeaponSlot other = OneHandedSlot(unit);
                // The engine cannot build a command without attacks. This one keeps its list and is stopped at its start.
                if (other != null) attacks = new List<AttackHandInfo> { new AttackHandInfo(other, 0, 0) };
                return;
            }
            List<AttackHandInfo> all = attacks;
            attacks = keep.Select((index, number) => new AttackHandInfo(all[index].Hand, all[index].AttackBonusPenalty, number)).ToList();
        }

        internal static bool PlannedLonePrimary(RuleCalculateAttackBonusWithoutTarget bonus)
        {
            var attack = bonus.Reason?.Rule as RuleAttackWithWeapon;
            if (attack == null || !attack.IsFullAttack || bonus.Weapon == null) return false;
            // Match the exact rule too. A nested attack by the same creature has its own modifiers.
            var command = bonus.Initiator.Commands?.Attack;
            ItemEntityWeapon primary;
            return command != null && ReferenceEquals(command.LastAttackRule, attack) &&
                LonePrimaries.TryGetValue(command, out primary) && ReferenceEquals(primary, bonus.Weapon);
        }

        internal static int NextStrike(UnitAttack command)
        {
            int index = command.GetAttackIndex();
            if (!Held(command.Executor) || command.PlannedAttack == null) return index;
            int next = BlackTentaclesRules.NextHeldAttack(command.AllAttacks.Select(attack => Describe(attack.Hand)).ToList(), index);
            if (next < 0 && NeedsBothHands(command.PlannedAttack.Hand)) TellTwoHanded(command.Executor);
            return next;
        }

        /// <summary>The brain does not ask for an attack that the hands could not make.</summary>
        internal static bool WithholdsAttack(BlueprintAiAction action, UnitEntityData unit)
        {
            return AttackAction.IsInstanceOfType(action) && Held(unit) && OneHandedSlot(unit) == null;
        }

        // Abilities that strike or fire with the weapon in hand without the engine's attack command. This project's own deeds, the
        // game's and Call of the Wild's. Deeds that only prepare the next ordinary attack are not here: that attack is checked
        // itself. The native firearm controls cover held and queued orders as well as free shots.
        private static readonly Type[] WeaponDeliveries = {
            typeof(Scatter.ScatterShotAbilityLogic), typeof(Deeds.DeadShotAbilityLogic), typeof(Deeds.TargetingArmsAbilityLogic), typeof(Deeds.TargetingHeadAbilityLogic),
            typeof(Deeds.TargetingLegsAbilityLogic), typeof(Deeds.TargetingTorsoAbilityLogic), typeof(Deeds.PistolWhipAbilityLogic), typeof(Deeds.StartlingShotAbilityLogic),
            typeof(Deeds.MenacingShotAbilityLogic), typeof(Deeds.StopBleedingAbilityLogic), typeof(GunChemist.DragonsBreathConeAbilityLogic), typeof(AbilityCustomMeleeAttack), typeof(AbilityCustomCleave)
        };
        // Loading takes one hand for the gun and one for the round, also for a pistol and also as a free action. Reloads that are
        // part of an attack ask FirearmReloadHands, which asks LeavesOneHand.
        private static readonly Type[] Loading = { typeof(Reloading.ReloadTestMusketAbilityLogic), typeof(Deeds.LightningReloadAbilityLogic) };
        internal const string LoadingReason = "You can't reload while held by the Black Tentacles.", WeaponReason = "You can't use a two-handed weapon while held by the Black Tentacles.";

        internal static bool LeavesOneHand(UnitEntityData unit) { return BlackTentaclesRuntime.Blueprints != null && Held(unit); }

        // What an ability does with the hands follows from its components and the actions inside them. Nothing guarantees that these
        // stay as they are: another mod can replace one within the same array. So an answer is kept for a second at most, and the
        // order itself is always checked anew. Who is held, and what is in the hands, is never kept.
        private sealed class HandUse { internal bool Loads, Strikes; }

        private static readonly TimedAnswers<BlueprintAbility, HandUse> HandUses =
            new TimedAnswers<BlueprintAbility, HandUse>(ability => ability.ComponentsArray, FindUse, 60);

        internal static void ForgetAbilities() { HandUses.Forget(); }

        private static HandUse UseOf(BlueprintAbility ability) { return HandUses.Kept(ability, UnityEngine.Time.frameCount); }

        private static HandUse FindUse(BlueprintAbility ability)
        {
            BlueprintComponent[] components = ability.ComponentsArray;
            var use = new HandUse();
            if (components != null)
            {
                use.Loads = components.Any(component => Loading.Any(type => type.IsInstanceOfType(component)));
                use.Strikes = !use.Loads && components.Any(component => Strikes(component, 0));
            }
            return use;
        }

        /// <summary>Why a held creature can't use this ability for want of a second hand, or null.</summary>
        internal static string HandsReason(AbilityData ability)
        {
            return !NeedsFreeHands(ability) ? null : UseOf(ability.Blueprint).Loads ? LoadingReason : WeaponReason;
        }
        private static readonly string[] WeaponActions = {
            typeof(ContextActionMeleeAttack).FullName, "CallOfTheWild.NewMechanics.ContextActionAttack", "CallOfTheWild.NewMechanics.ContextActionForceAttack"
        };

        private static bool Strikes(object part, int depth)
        {
            if (part == null || depth > 6) return false;
            if (part is ActionList) return ((ActionList)part).Actions != null && ((ActionList)part).Actions.Any(action => Strikes(action, depth + 1));
            if (WeaponDeliveries.Any(type => type.IsInstanceOfType(part))) return true;
            for (Type type = part.GetType(); type != null; type = type.BaseType) if (WeaponActions.Contains(type.FullName)) return true;
            // Actions inside conditions, saving throws and the like.
            return (part is GameAction || part is BlueprintComponent) && part.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                .Any(field => field.FieldType == typeof(ActionList) && Strikes(field.GetValue(part), depth + 1));
        }

        /// <summary>An ability for which a held creature has no second hand: a strike with a two-handed weapon, or loading a gun.</summary>
        /// <param name="ordered">The ability is about to act, so what it does is read anew.</param>
        internal static bool NeedsFreeHands(AbilityData ability, bool ordered = false)
        {
            // Both answers need a creature that is held now, and so a field.
            if (ability == null || ability.Caster == null || !BlackTentaclesRuntime.AnyField()) return false;
            HandUse use = ordered ? HandUses.Fresh(ability.Blueprint, UnityEngine.Time.frameCount) : UseOf(ability.Blueprint);
            if (use.Loads) return LeavesOneHand(ability.Caster.Unit);
            if (!use.Strikes) return false;
            UnitEntityData unit = ability.Caster.Unit;
            return unit != null && unit.Body.HandsAreEnabled && unit.Body.PrimaryHand != null && NeedsBothHands(unit.Body.PrimaryHand) && Held(unit);
        }

        /// <summary>
        /// Asked by the engine each time just before it advances a command, so before anything is paid or rolled. Orders that
        /// have become impossible end here for free: a two-handed ability of a creature that is held by now, a Break Free given
        /// against a hold that is gone (even if another has begun), and a dismissal whose field has ended.
        /// </summary>
        internal static bool IsImpossible(UnitUseAbility command)
        {
            if (command.IsActed || command.IsFinished || command.Spell == null || command.Executor == null) return false;
            string id;
            if (ReferenceEquals(command.Spell.Blueprint, BlackTentaclesRuntime.Blueprints.BreakFree))
                return !Held(command.Executor) || command.Spell.Fact == null || !command.Executor.Descriptor.Abilities.Enumerable.Contains(command.Spell.Fact) ||
                    MountedEscape.Stale(command);
            if (IsDismissal(command))
            {
                if (StillThere(command, out id)) return false;
                if (id != null || !IsShared(command.Spell)) return true;
                // "Dismiss Spell" was aimed at another spell or a summoned creature. That command chooses anew when it acts. If its
                // target is gone by then and one of these fields would go instead, the order is void: nobody chose this field.
                DismissalCandidate candidate;
                if (SharedDismissalAt(command.Executor, command.Target.Point, out candidate) == null) return false;
                NativeCombatLog.Publish("black-tentacles", "combat-log", command.Executor.CharacterName + "'s Dismiss Spell has lost its target.", "refused");
                return true;
            }
            string reason = HandsReason(command.Spell);
            if (reason == null) return false;
            NativeCombatLog.Publish("black-tentacles", "combat-log", command.Executor.CharacterName + ": " + reason, "refused");
            return true;
        }

        private static void TellTwoHanded(UnitEntityData unit)
        {
            NativeCombatLog.Publish("black-tentacles", "combat-log", unit.CharacterName + " can't use a two-handed weapon while held by the Black Tentacles.", "refused");
        }

        // ---- Escaping without a click --------------------------------------------------------------------------------

        /// <summary>The same paid command the action bar gives. Does nothing without the action for it.</summary>
        private static void TryStruggle(UnitEntityData unit)
        {
            UnitUseAbility command = CreateStruggle(unit);
            if (command != null) unit.Commands.Run(command);
        }

        internal static UnitUseAbility CreateStruggle(UnitEntityData unit)
        {
            var granted = unit.Descriptor.Abilities.GetAbility(BlackTentaclesRuntime.Blueprints.BreakFree);
            if (granted == null || !unit.Descriptor.State.CanAct || !granted.Data.IsAvailableForCast ||
                !BlackTentaclesRuntime.MayStruggle(unit) || !granted.Data.CanTarget(unit)) return null;
            var command = UnitUseAbility.CreateCastCommand(granted.Data, unit) as UnitUseAbility;
            return command == null || unit.CombatState.HasCooldownForCommand(command) ? null : command;
        }

        /// <summary>
        /// The engine's brain has just looked for something to do. A held creature that found nothing struggles. Any useful
        /// action it can still take from where it stands therefore comes first. Creatures the player commands are left alone.
        /// </summary>
        internal static void AfterBrain(UnitEntityData unit)
        {
            if (unit == null || unit.IsDirectlyControllable || unit.Commands.Queue.Count > 0 || unit.Commands.HasUnfinished() ||
                !Held(unit) || MountedEscape.IsRidden(unit)) return;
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
        private const string SharedDismissalId = "5b21f6f7f14347948a2b77e3ae7e1fc4";
        private static readonly FieldInfo AreaDuration = typeof(AreaEffectEntityData).GetField("m_Duration", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>The general command that dismisses this spell too, or null. With it, this spell offers no command of its own.</summary>
        internal static BlueprintAbility SharedDismissal { get; private set; }

        internal static void FindSharedDismissal(LibraryScriptableObject library)
        {
            BlueprintScriptableObject found;
            var ability = library.BlueprintsByAssetId.TryGetValue(SharedDismissalId, out found) ? found as BlueprintAbility : null;
            AbilityEffectRunAction effect = ability == null ? null : ability.GetComponent<AbilityEffectRunAction>();
            // CowWithHat adds a creature target to this command. On empty ground its override calls the original.
            // Patch only the installed action. Other targets still run the entire override.
            Type action = effect?.Actions?.Actions?.Where(value => value != null).Select(value => value.GetType())
                .FirstOrDefault(type => BlackTentaclesRules.RecognizesDismissal(type.FullName, type.BaseType?.FullName));
            SharedDismissal = action == null ? null : ability;
            if (action != null) SteerSharedDismissal(action);
        }

        /// <summary>
        /// The field that "Dismiss Spell" ends here, or null where it would end something else. Which spell it ends stays that
        /// command's choice: no creature may stand on the point, and the first timed area of the caster's spells in the engine's
        /// list is taken. If that is a Black Tentacles field, the caster picks among all of them here like with the own command.
        /// </summary>
        internal static AreaEffectEntityData SharedDismissalAt(UnitEntityData caster, Vector3 point, out DismissalCandidate candidate)
        {
            candidate = null;
            if (caster == null || GameHelper.GetTargetsAround(point, 1.Feet().Meters * 0.1f, false).Any()) return null;
            AreaEffectEntityData first = Game.Instance.State.AreaEffects.All.FirstOrDefault(area => area.Context.SourceAbility != null &&
                ReferenceEquals(area.Context.MaybeCaster, caster) && !(area.Context.AssociatedBlueprint is BlueprintBuff) &&
                AreaDuration.GetValue(area) != null && area.View != null && area.View.Shape != null && area.View.Shape.Contains(point));
            if (!BlackTentaclesRuntime.IsField(first) || !Owns(caster, first)) return null;
            if (s_steersSharedDismissal) return DismissalAt(caster, point, out candidate);
            return first;
        }

        private static bool s_steersSharedDismissal;

        /// <summary>
        /// "Dismiss Spell" always ends the first area in the list, so of two fields on one spot the other could not be chosen.
        /// When its order was aimed at one of these fields, exactly that one ends. Every other use runs that mod's own code.
        /// </summary>
        private static void SteerSharedDismissal(Type action)
        {
            s_steersSharedDismissal = false;
            try
            {
                ModContext context;
                MethodInfo run = action.GetMethod("RunAction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (run == null || !ModContext.TryGet(out context)) throw new MissingMethodException(action.FullName, "RunAction");
                context.Harmony.Patch(run, new HarmonyMethod(typeof(BlackTentaclesControl).GetMethod("BeforeSharedDismissal", BindingFlags.Static | BindingFlags.NonPublic)));
                s_steersSharedDismissal = true;
            }
            catch (Exception exception)
            {
                BlackTentaclesRuntime.Report("dismissal.unsteered", "Dismiss Spell chooses by itself between two Black Tentacles on one spot; everything else is unaffected.", exception);
            }
        }

        private static bool BeforeSharedDismissal()
        {
            MechanicsContext.Data running = ElementsContext.GetData<MechanicsContext.Data>();
            var context = running == null ? null : running.Context as AbilityExecutionContext;
            string id;
            if (context == null || context.Ability == null || !Committed.TryGetValue(context.Ability, out id)) return true;
            if (context.MaybeCaster != null) Dismiss(context.MaybeCaster, context.Ability);
            return false;
        }

        /// <summary>The field that the dismissal the player is aiming would end, whichever command it is.</summary>
        internal static AreaEffectEntityData AimedAt(AbilityData ability, UnitEntityData caster, Vector3 point, out DismissalCandidate candidate)
        {
            candidate = null;
            if (ability == null) return null;
            if (ReferenceEquals(ability.Blueprint, BlackTentaclesRuntime.Blueprints.Dismiss)) return DismissalAt(caster, point, out candidate);
            return IsShared(ability) ? SharedDismissalAt(caster, point, out candidate) : null;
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
            DismissalCandidate candidate;
            return DismissalAt(caster, point, out candidate);
        }

        internal static AreaEffectEntityData DismissalAt(UnitEntityData caster, Vector3 point, out DismissalCandidate chosen)
        {
            AreaEffectEntityData[] own = BlackTentaclesRuntime.ActiveAreas().Where(area => Owns(caster, area) && area.View != null &&
                area.View.Shape != null && area.View.Shape.Contains(point)).ToArray();
            chosen = BlackTentaclesRules.ChooseDismissal(own.Select(area =>
            {
                Vector3 centre = area.View.transform.position;
                return new DismissalCandidate
                {
                    Id = area.UniqueId, X = centre.x, Z = centre.z, Distance = new Vector2(point.x - centre.x, point.z - centre.z).magnitude,
                    Deadline = BlackTentaclesRuntime.FieldOf(area).Deadline
                };
            }), point.x, point.z);
            string id = chosen == null ? null : chosen.Id;
            return id == null ? null : own.First(area => area.UniqueId == id);
        }

        private static bool IsDismissal(UnitUseAbility command)
        {
            return command != null && command.Spell != null && (IsShared(command.Spell) ||
                ReferenceEquals(command.Spell.Blueprint, BlackTentaclesRuntime.Blueprints.Dismiss));
        }

        internal static void Aim(UnitUseAbility command)
        {
            if (!IsDismissal(command)) return;
            DismissalCandidate candidate;
            AreaEffectEntityData area = AimedAt(command.Spell, command.Executor, command.Target.Point, out candidate);
            Aimed.Remove(command);
            if (area != null) Aimed.Add(command, area.UniqueId);
        }

        private static bool StillThere(UnitUseAbility command, out string id)
        {
            if (!Aimed.TryGetValue(command, out id)) return false;
            AreaEffectEntityData area = Game.Instance.State.AreaEffects[id];
            return BlackTentaclesRuntime.IsField(area) && Owns(command.Executor, area);
        }

        /// <summary>The last word before the cast: never another field than the one the order was aimed at.</summary>
        internal static bool Commit(UnitUseAbility command)
        {
            if (!IsDismissal(command)) return true;
            string id;
            Committed.Remove(command.Spell);
            DismissalCandidate candidate;
            // "Dismiss Spell" aimed at something else is not this spell's business, unless it would now end one of these fields.
            if (IsShared(command.Spell) && !Aimed.TryGetValue(command, out id)) return SharedDismissalAt(command.Executor, command.Target.Point, out candidate) == null;
            if (!StillThere(command, out id)) return false;
            // That command would still have to end one of these fields, and without the choice above exactly this one.
            if (IsShared(command.Spell))
            {
                AreaEffectEntityData next = SharedDismissalAt(command.Executor, command.Target.Point, out candidate);
                if (next == null || !s_steersSharedDismissal && next.UniqueId != id) return false;
                if (!s_steersSharedDismissal) return true;
            }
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
        // A fresh order chooses among usable hands after dual-pistol planning and shot withholding,
        // before the final single-firearm action check. Later strikes still use the whole committed plan.
        [HarmonyPriority(Priority.Last + 1)]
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
        // A grab can land between the command's initial plan and any subsequent animation. Only inspect
        // unstarted strikes here. OnAction owns the swing already in motion and the engine charges it once.
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(UnitAttack __instance, ref int ___m_AttackIndex, ref bool ___m_HasStartedAttack, ref bool __result)
        {
            int next = BlackTentaclesControl.NextStrike(__instance);
            if (next == ___m_AttackIndex) return true;
            if (next < 0)
            {
                __result = false;
                return false;
            }
            // Keep the original hand, penalty, animation handle and attack number. OnTick will wait for
            // that slot's own time instead of starting it early at the skipped off-hand slot.
            ___m_AttackIndex = next;
            if (!__instance.IsActed) return true;
            ___m_HasStartedAttack = false;
            __result = true;
            return false;
        }
    }

    // A held primary has no second weapon to pay for. A secondary swing already in motion when grabbed
    // still resolves with the engine's normal penalty as well as the live hold modifier.
    [HarmonyPatch(typeof(TwoWeaponFightingAttackPenalty), "OnEventAboutToTrigger")]
    // Call of the Wild replaces the calculation in a Priority.First prefix. Decide whether it applies
    // before that replacement can add the modifier. Free and committed secondary swings pass through.
    [HarmonyBefore("CallOfTheWild")]
    [HarmonyPriority(Priority.First + 1)]
    internal static class BlackTentaclesTwoWeaponPenaltyPatch
    {
        private static bool Prefix(RuleCalculateAttackBonusWithoutTarget __0)
        {
            if (BlackTentaclesRuntime.Blueprints == null || __0 == null) return true;
            if (BlackTentaclesControl.Held(__0.Initiator))
                return ReferenceEquals(__0.Weapon, __0.Initiator.Body.SecondaryHand.MaybeWeapon);
            return !BlackTentaclesControl.PlannedLonePrimary(__0);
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

    [HarmonyPatch(typeof(UnitUseAbility), "ShouldBeInterrupted", MethodType.Getter)]
    internal static class BlackTentaclesImpossibleOrderPatch
    {
        private static void Postfix(UnitUseAbility __instance, ref bool __result)
        {
            if (!__result && BlackTentaclesRuntime.Blueprints != null && BlackTentaclesControl.IsImpossible(__instance)) __result = true;
        }
    }

    // A command without an animation, such as Break Free, starts and acts within one step of the engine. The only moment between
    // the two is the notice that it has started. An order that has lost its ground by then ends here too, before it acts and pays.
    [HarmonyPatch(typeof(UnitCommand), "Start")]
    internal static class BlackTentaclesStartedOrderPatch
    {
        private static void Postfix(UnitCommand __instance)
        {
            var command = __instance as UnitUseAbility;
            if (command != null && BlackTentaclesRuntime.Blueprints != null && command.IsRunning && BlackTentaclesControl.IsImpossible(command)) command.Interrupt();
        }
    }

    // The action bar, orders and enemies' brains all ask here whether an ability can be used now.
    [HarmonyPatch(typeof(AbilityData), "IsAvailableForCast", MethodType.Getter)]
    internal static class BlackTentaclesTwoHandedAbilityPatch
    {
        private static void Postfix(AbilityData __instance, ref bool __result)
        {
            if (__result && BlackTentaclesRuntime.Blueprints != null && BlackTentaclesControl.NeedsFreeHands(__instance)) __result = false;
        }
    }

    [HarmonyPatch(typeof(AbilityData), "GetUnavailableReason")]
    internal static class BlackTentaclesTwoHandedReasonPatch
    {
        private static void Postfix(AbilityData __instance, ref string __result)
        {
            if (BlackTentaclesRuntime.Blueprints != null && BlackTentaclesControl.NeedsFreeHands(__instance))
                __result = BlackTentaclesControl.HandsReason(__instance);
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
            if (BlackTentaclesRuntime.Blueprints == null ||
                !BlackTentaclesControl.NeedsFreeHands(__instance.Spell, true) && BlackTentaclesControl.Commit(__instance)) return true;
            __result = UnitCommand.ResultType.Fail;
            return false;
        }
    }

    // ---- What a held creature has to beat -------------------------------------------------------------------------------

    /// <summary>The escape number of the field that holds the creature now, in the hold's own text and in that of Break Free.</summary>
    internal static class BlackTentaclesEscapeText
    {
        // Whose ability the tooltip being built belongs to. The text itself hangs on the blueprint, which all creatures share.
        internal static UnitEntityData Reader;

        internal static string For(UnitEntityData unit)
        {
            int defense = BlackTentaclesRuntime.EscapeDefenseOf(unit);
            return defense == 0 ? string.Empty : "\n<b>You need " + defense + " or more now.</b>";
        }
    }

    [HarmonyPatch(typeof(Kingmaker.UnitLogic.Buffs.Buff), "Description", MethodType.Getter)]
    internal static class BlackTentaclesHeldTextPatch
    {
        private static void Postfix(Kingmaker.UnitLogic.Buffs.Buff __instance, ref string __result)
        {
            if (BlackTentaclesRuntime.Blueprints == null || !ReferenceEquals(__instance.Blueprint, BlackTentaclesRuntime.Blueprints.Held) || __instance.Owner == null) return;
            int defense = BlackTentaclesRuntime.EscapeDefenseOf(__instance.Owner.Unit);
            if (defense != 0) __result += "\n<b>Breaking free takes " + defense + " or more now.</b>";
        }
    }

    [HarmonyPatch(typeof(Kingmaker.UI.Tooltip.DescriptionTemplatesAbility), "AbilityDescription")]
    internal static class BlackTentaclesTooltipReaderPatch
    {
        private static void Prefix(Kingmaker.UI.Tooltip.TooltipData data)
        {
            BlackTentaclesEscapeText.Reader = data == null ? null : data.Ability != null && data.Ability.Owner != null ? data.Ability.Owner.Unit
                : data.AbilityData != null && data.AbilityData.Caster != null ? data.AbilityData.Caster.Unit : null;
        }

        private static void Postfix() { BlackTentaclesEscapeText.Reader = null; }
    }

    [HarmonyPatch(typeof(BlueprintAbility), "Description", MethodType.Getter)]
    internal static class BlackTentaclesBreakFreeTextPatch
    {
        private static void Postfix(BlueprintAbility __instance, ref string __result)
        {
            if (BlackTentaclesEscapeText.Reader != null && BlackTentaclesRuntime.Blueprints != null && ReferenceEquals(__instance, BlackTentaclesRuntime.Blueprints.BreakFree))
                __result += BlackTentaclesEscapeText.For(BlackTentaclesEscapeText.Reader);
        }
    }

    /// <summary>The tooltip under the pointer takes this text, not the one above. With long tooltips the game passes the one above on.</summary>
    [HarmonyPatch(typeof(BlueprintAbility), "GetShortenedDescription")]
    internal static class BlackTentaclesBreakFreeTooltipPatch
    {
        private static void Postfix(BlueprintAbility __instance, ref string __result)
        {
            if (BlackTentaclesEscapeText.Reader == null || BlackTentaclesRuntime.Blueprints == null || !ReferenceEquals(__instance, BlackTentaclesRuntime.Blueprints.BreakFree)) return;
            string number = BlackTentaclesEscapeText.For(BlackTentaclesEscapeText.Reader);
            if (number.Length != 0 && (__result == null || !__result.EndsWith(number, StringComparison.Ordinal))) __result += number;
        }
    }
}
