using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R3: a Magus with a sword and an Eldritch Archer with a bow, in real time: standard, swift and full-round casts that work,
    /// that fail when they are cast, and that are refused before the spell is spent; then one ordinary attack order. The same
    /// facts without this mod are what the game and the other mod do by themselves. Firearms have their own session.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        /// <summary>A swift cast, as a quickened spell gives it; a Magus of this level has no slot for a real one.</summary>
        private sealed class SwiftCast : UnitUseAbility
        {
            internal SwiftCast(AbilityData spell, TargetWrapper target) : base(CommandType.Swift, spell, target) { }
        }

        private sealed class MagusWatch : IGlobalRulebookHandler<RuleCastSpell>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleAttackWithWeapon>,
            IGlobalRulebookHandler<RuleCheckCastingDefensively>, IGlobalRulebookHandler<RuleCheckConcentration>
        {
            internal UnitEntityData Actor;
            internal bool Fails, LosesConcentration;
            internal int Casts, Attacks, Deliveries, Concentration;

            public void OnEventAboutToTrigger(RuleCastSpell evt) { if (Fails && evt.Initiator == Actor) evt.SpellFailureChance = 100; }

            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                if (evt.Initiator != Actor) return;
                Casts++;
                if (evt.Success) Deliveries++;
            }

            // Concentration is never left to chance: it holds, except where losing it is the case.
            public void OnEventAboutToTrigger(RuleCheckCastingDefensively evt) => Concentrate(evt.Initiator);
            public void OnEventDidTrigger(RuleCheckCastingDefensively evt) { }
            public void OnEventAboutToTrigger(RuleCheckConcentration evt) => Concentrate(evt.Initiator);
            public void OnEventDidTrigger(RuleCheckConcentration evt) { }

            private void Concentrate(UnitEntityData unit)
            {
                if (unit != Actor) return;
                Concentration++;
                UnityEngine.Random.InitState(SeedFor(LosesConcentration ? 1 : 19));
            }

            // Every roll hits, so that what follows a hit is the same in every run.
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { if (evt.Initiator == Actor) UnityEngine.Random.InitState(SeedFor(15)); }
            public void OnEventDidTrigger(RuleAttackRoll evt) { }
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt) { if (evt.Initiator == Actor && evt.Weapon != null && !evt.Weapon.Blueprint.IsNatural) Attacks++; }
        }

        private static UnitEntityData interruptedUnit;
        private static JArray interruptions;

        /// <summary>Who stops a command of the watched Magus, and in what state it was.</summary>
        private static void NoteInterrupt(UnitCommand __instance)
        {
            if (interruptedUnit == null || __instance.Executor != interruptedUnit || __instance.IsFinished) return;
            interruptions.Add(new JObject { ["command"] = __instance.GetType().Name, ["started"] = __instance.IsStarted, ["acted"] = __instance.IsActed, ["seconds"] = Math.Round(__instance.TimeSinceStart, 2),
                ["replaced"] = __instance.InterruptAsSoonAsPossible, ["shouldStop"] = __instance.ShouldBeInterrupted, ["canAct"] = __instance.Executor.Descriptor.State.CanAct,
                ["targetHidden"] = __instance.TargetUnit != null && __instance.TargetUnit.InStealthFor(__instance.Executor.Group), ["targetUntargetable"] = __instance.TargetUnit != null && __instance.TargetUnit.Descriptor.State.IsUntargetable,
                ["targetInCombat"] = __instance.TargetUnit?.IsInCombat,
                ["by"] = string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Skip(1).Take(7).Select(frame => frame.GetMethod()?.DeclaringType?.Name + "." + frame.GetMethod()?.Name).ToArray()) });
        }

        private IEnumerator<object> MagusScript()
        {
            Record["facts"] = facts;
            List<UnitEntityData> foes = Targets(2, 4, true, out Func<bool> ready);
            yield return Until("the targets", ready, 30);
            var watch = new MagusWatch();
            EventBus.Subscribe(watch);
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.stolen-lands-magus");
            MethodInfo interrupt = typeof(UnitCommand).GetMethod("Interrupt", Any), note = typeof(StolenLandsDazeProbe).GetMethod(nameof(NoteInterrupt), Any);
            harmony.Patch(interrupt, new HarmonyMethod(note));
            Record["interruptions"] = interruptions = new JArray();
            try
            {
                for (int index = 0; index < 2; index++)
                {
                    bool archer = index == 1;
                    UnitEntityData foe = foes[index];
                    foe.Stats.AC.BaseValue -= 30;
                    UnitEntityData actor = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, foe.Position + new Vector3(0f, 0f, archer ? -6f : -1.7f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                    spawned.Add(actor);
                    actor.Descriptor.State.Immortality.Retain();
                    if (!actor.Descriptor.IsTurnedOn) actor.Descriptor.TurnOn();
                    actor.Descriptor.Stats.Intelligence.BaseValue = 20;
                    Magus(actor, 7, archer);
                    yield return Until("the Magus", () => actor.IsInState && actor.View != null, 30);
                    actor.IsBrainActive = false;
                    actor.Body.PrimaryHand.InsertItem(Weapon(archer ? "StandardLongbow" : "StandardLongsword"));
                    yield return GameSeconds(1.5);
                    watch.Actor = interruptedUnit = actor;
                    foreach (string trial in new[] { "standard.works", "standard.fails", "standard.losesConcentration", "standard.weaponGone", "standard.refused", "standard.failsWhileHolding", "standard.refusedWhileHolding", "swift.works", "swift.fails", "fullRound.works", "fullRound.fails" })
                        for (IEnumerator<object> step = MagusTrial(actor, foe, watch, archer, trial); step.MoveNext();) yield return step.Current;
                }
            }
            finally { interruptedUnit = null; harmony.Unpatch(interrupt, note); EventBus.Unsubscribe(watch); }
        }

        private static void Magus(UnitEntityData unit, int levels, bool archer)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            var magus = Find<BlueprintCharacterClass>("45a4607686d96a1498891b3286121780");
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, level == 1 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(magus, false) || archer && level == 1 && !controller.AddArchetype(magus.Archetypes.Single(one => one.name == "EldritchArcherArchetype")))
                        throw new InvalidOperationException("the level-up controller refused the Magus");
                    controller.ApplyClassMechanics();
                    controller.ApplySpellbook();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
            var part = unit.Get<UnitPartMagus>();
            if (part == null || (bool)part.EldritchArcher != archer || part.Spellbook == null || !part.Spellstrike.Active || !part.SpellCombat.Active)
                throw new InvalidOperationException("the fixture is not the wanted Magus with both features on");
        }

        private IEnumerator<object> MagusTrial(UnitEntityData actor, UnitEntityData foe, MagusWatch watch, bool archer, string trial)
        {
            string name = "magus." + (archer ? "bow." : "sword.") + trial;
            var part = actor.Get<UnitPartMagus>();
            Spellbook book = part.Spellbook;
            BlueprintBuff strike = BlueprintRoot.Instance.SystemMechanics.MagusSpellStrikeBuff, combat = BlueprintRoot.Instance.SystemMechanics.MagusSpellCombatBuff;
            // Shocking Grasp for the sword, a ray for the bow; Summon Monster I is a real full-round spell, put into the same book.
            bool fullRound = trial.StartsWith("fullRound", StringComparison.Ordinal), swift = trial.StartsWith("swift", StringComparison.Ordinal);
            var blueprint = Find<BlueprintAbility>(fullRound ? "8fd74eddd9b6c224693d9ab241f25e84" : archer ? "cdb106d53c65bbc4086183d54c3b97c7" : "ab395d2335d3f384e99dddee8562978f");
            if (!book.IsKnown(blueprint)) book.AddKnown(1, blueprint, true);
            foreach (SpellSlot old in book.GetMemorizedSpells(1).ToArray()) book.ForgetMemorized(old);
            if (!book.Memorize(new AbilityData(blueprint, book))) throw new InvalidOperationException("could not prepare " + blueprint.name);
            book.Rest();
            SpellSlot slot = book.GetMemorizedSpells(1).First(one => ReferenceEquals(one.Spell?.Blueprint, blueprint));

            actor.Commands.InterruptAll(true);
            actor.Remove<UnitPartTouch>();
            part.SetEldritchArcherSpell(null);
            foreach (BlueprintBuff one in new[] { strike, combat }) actor.Descriptor.RemoveFact(one);
            part.LastSpellCombatOpportunityTime = part.LastCastedMagusSpellTime = part.LastAttackTime = TimeSpan.Zero;
            var cooldown = actor.CombatState.Cooldown;
            cooldown.Initiative = cooldown.StandardAction = cooldown.MoveAction = cooldown.SwiftAction = cooldown.AttackOfOpportunity = 0f;
            bool holding = trial.EndsWith("WhileHolding", StringComparison.Ordinal), refused = trial.IndexOf("refused", StringComparison.Ordinal) >= 0;
            if (holding) actor.Descriptor.AddBuff(strike, actor, TimeSpan.FromSeconds(60));
            watch.Casts = watch.Attacks = watch.Deliveries = watch.Concentration = 0;
            watch.LosesConcentration = trial.EndsWith("losesConcentration", StringComparison.Ordinal);
            bool disarmed = trial.EndsWith("weaponGone", StringComparison.Ordinal);
            ItemEntity held = null;
            interruptions.Add(name);
            watch.Fails = trial.IndexOf("fails", StringComparison.Ordinal) >= 0;

            AbilityData spell = slot.Spell;
            if (fullRound && spell.Blueprint.HasVariants) spell = new AbilityData(spell, spell.Blueprint.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityVariants>().Variants[0]);
            TargetWrapper target = fullRound ? new TargetWrapper(actor.Position + new Vector3(1.5f, 0f, -1.5f)) : new TargetWrapper(foe);
            UnitUseAbility command = swift ? new SwiftCast(spell, target) : new UnitUseAbility(spell, target);
            bool needsFullRound = spell.RequireFullRoundAction;
            command.IgnoreCooldown(null);
            actor.Commands.Run(command);
            // The game can drop an order that has not begun, for reasons of the target or of an earlier order. That is no case
            // of these, so the same order is given again; every dropped one stays in the record.
            for (int again = 0; again < 8; again++)
            {
                yield return Until("the start of " + name, () => command.IsStarted || command.IsFinished, 30);
                if (command.IsStarted) break;
                yield return GameSeconds(1);
                command = swift ? new SwiftCast(spell, target) : new UnitUseAbility(spell, target);
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
            }
            bool strikeSeen = false, penaltySeen = false;
            Action look = () => { strikeSeen |= actor.Descriptor.HasFact(strike); penaltySeen |= actor.Descriptor.HasFact(combat); };
            bool forbidden = false;
            yield return Until("the cast of " + name, () =>
            {
                if (refused && !forbidden && command.IsStarted) { forbidden = true; actor.Descriptor.State.SpellCastingForbidden.Retain(); }
                if (disarmed && held == null && command.IsStarted) { held = actor.Body.PrimaryHand.MaybeItem; actor.Body.PrimaryHand.RemoveItem(); }
                look();
                return command.IsFinished;
            }, 30);
            if (forbidden) actor.Descriptor.State.SpellCastingForbidden.Release();
            look();
            Fact(name + ".cast", command.Result + ", " + command.Type + (needsFullRound ? " full-round" : string.Empty) + ", slot " + (slot.Available ? "kept" : "spent"));
            Fact(name + ".opportunity", part.LastSpellCombatOpportunityTime > TimeSpan.Zero);
            Fact(name + ".strikeBuff", "seen " + strikeSeen + ", afterwards " + actor.Descriptor.HasFact(strike));

            // The shot or blow that the spell itself orders, if any, and then one attack order of the player. Its attacks show what
            // the cast gave: the extra Spellstrike attack, the full attack of Spell Combat and its penalty.
            double settle = Time.realtimeSinceStartup + 1.5;
            yield return Until("what the cast orders itself", () => { look(); return Time.realtimeSinceStartup >= settle && actor.Commands.Empty && actor.Commands.Queue.Count == 0; }, 20);
            watch.Fails = false;
            int own = watch.Attacks;
            if (held != null) actor.Body.PrimaryHand.InsertItem(held);
            var attack = new UnitAttack(foe);
            actor.Commands.Run(attack);
            for (int again = 0; again < 8; again++)
            {
                yield return Until("the start of the attack after " + name, () => { look(); return attack.IsStarted || attack.IsFinished; }, 30);
                if (attack.IsStarted) break;
                yield return GameSeconds(1);
                attack = new UnitAttack(foe);
                actor.Commands.Run(attack);
            }
            yield return Until("the attack after " + name, () => { look(); return attack.IsFinished; }, 30);
            settle = Time.realtimeSinceStartup + 1;
            yield return Until("the last hit of " + name, () => Time.realtimeSinceStartup >= settle, 10);
            Fact(name + ".attacks", "ordered by the cast " + own + ", next order " + (watch.Attacks - own) + ", penalty " + penaltySeen + ", spell casts " + watch.Casts + ", working " + watch.Deliveries + ", concentration checks " + watch.Concentration);
            actor.Commands.InterruptAll(true);
            foe.Descriptor.Damage = 0;
            foreach (UnitEntityData one in Game.Instance.State.Units.Where(one => one.Get<UnitPartSummonedMonster>() != null && one.Get<UnitPartSummonedMonster>().Summoner == actor).ToArray())
            {
                one.IsBrainActive = false;
                if (!spawned.Contains(one)) spawned.Add(one);
            }
        }
    }
}
