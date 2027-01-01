using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R2: both kinds of Create Undead from prepared slots, in real time and on turns, and Jaethal's own Animate Dead. With this
    /// mod the caster also has Acadamae Graduate switched on, which must leave these necromancy spells alone.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string CreateUndead = "76a11b460be25e44ca85904d6806e5a3", Graveknight = "9b75cb3bd3108a24c81329a3734f2248", GuardianArmour = "43a1ea314c59c4a4eb2c193a1e17b805",
            JaethalAnimate = "4c1556984f24e5c4282c6fcda832b7b2", AcadamaeFeat = "7939ff087cb843729448589ba2de19f1", AcadamaeMode = "a780ab99b76849ed825729808e2bbf29",
            AcadamaeMarker = "b5fc52ec666640318f8921d5fa60ec39";

        private sealed class Raising
        {
            internal string Name;
            internal AbilityData Spell;
            internal List<UnitEntityData> Units = new List<UnitEntityData>();
            internal int Round;
            internal double At;
        }

        private IEnumerator<object> UndeadScript()
        {
            Record["facts"] = facts;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData wizard = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, main.Position + new Vector3(-2f, 0f, -2f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            spawned.Add(wizard);
            wizard.Descriptor.State.Immortality.Retain();
            if (!wizard.Descriptor.IsTurnedOn) wizard.Descriptor.TurnOn();
            wizard.Descriptor.Stats.Intelligence.BaseValue = 24;
            var wizardClass = Find<BlueprintCharacterClass>(WizardGuid);
            Level(wizard, wizardClass, 11);
            List<UnitEntityData> foes = Targets(1, 4, true, out Func<bool> ready);
            yield return Until("the units", () => ready() && wizard.IsInState && wizard.View != null, 30);
            wizard.IsBrainActive = false;
            Spellbook book = wizard.Descriptor.DemandSpellbook(wizardClass);
            int added = 0;
            while (book.CasterLevel < 11 && added++ < 11) book.AddCasterLevel();
            var parent = Find<BlueprintAbility>(CreateUndead);
            if (!book.IsKnown(parent)) book.AddKnown(6, parent, true);
            book.Rest();
            book.Memorize(new AbilityData(parent, book));
            book.Memorize(new AbilityData(parent, book));
            book.Rest();
            Func<List<SpellSlot>> slots = () => book.GetMemorizedSpells(6).Where(one => one.Spell != null && ReferenceEquals(one.Spell.Blueprint, parent) && one.Available).ToList();
            int prepared = slots().Count;
            Fact("createUndead.slots", prepared);
            if (prepared < 2) throw new InvalidOperationException("the wizard has " + prepared + " prepared Create Undead");

            if (HasProduct)
            {
                wizard.Descriptor.AddFact(Find<BlueprintFeature>(AcadamaeFeat));
                var modeBlueprint = Find<BlueprintActivatableAbility>(AcadamaeMode);
                ActivatableAbility toggle = wizard.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(one => ReferenceEquals(one.Blueprint, modeBlueprint));
                if (toggle == null) toggle = (ActivatableAbility)wizard.Descriptor.AddFact(modeBlueprint);
                toggle.IsOn = true;
                yield return Until("the Acadamae mode", () => On(wizard, Find<BlueprintBuff>(AcadamaeMarker)) != null, 20);
                Fact("te.acadamaeOn", toggle.IsOn);
            }

            Func<string, AbilityData> variant = guid => new AbilityData(slots().First().Spell, Find<BlueprintAbility>(guid));
            var all = new List<Raising>();
            Func<List<UnitEntityData>> summoned = () => Game.Instance.State.Units.All.Where(one => one.Get<UnitPartSummonedMonster>() != null && one.Get<UnitPartSummonedMonster>().Summoner == wizard && one.IsInState).ToList();
            Func<Raising, IEnumerator<object>> raise = now =>  Raise(now, wizard, summoned, all);

            // In real time, the first prepared casting.
            var live = new Raising { Name = "graveknight.realTime", Spell = variant(Graveknight) };
            for (IEnumerator<object> step = raise(live); step.MoveNext();) yield return step.Current;
            Fact("createUndead.slotsAfterFirst", slots().Count);

            var mode = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            turnBasedBefore = mode.CurrentValue;
            mode.CurrentValue = true;
            foreach (UnitEntityData unit in new[] { wizard, foes[0] })
            {
                unit.CombatState.JoinCombat();
                UnitEntityData other = unit == wizard ? foes[0] : wizard;
                if (!unit.Memory.Contains(other)) unit.Memory.Add(other);
            }
            CombatController controller = Game.Instance.TurnBasedCombatController;
            yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 30);

            var jaethal = Find<BlueprintAbility>(JaethalAnimate);
            Ability fact = (Ability)wizard.Descriptor.AddFact(jaethal);
            foreach (AbilityResourceLogic cost in jaethal.ComponentsArray.OfType<AbilityResourceLogic>().Where(cost => cost.RequiredResource != null))
            {
                if (!wizard.Descriptor.Resources.ContainsResource(cost.RequiredResource)) wizard.Descriptor.Resources.Add(cost.RequiredResource, true);
                wizard.Descriptor.Resources.Restore(cost.RequiredResource, 5);
            }
            var queue = new Queue<Func<Raising>>(new Func<Raising>[]
            {
                () => new Raising { Name = "guardianArmour.turn", Spell = variant(GuardianArmour) },
                () => new Raising { Name = "jaethal.turn", Spell = fact.Data }
            });
            var turns = new JArray();
            Record["turns"] = turns;
            TurnController seen = null;
            int last = int.MaxValue - 2;
            double deadline = Time.realtimeSinceStartup + 240;
            while (Time.realtimeSinceStartup < deadline && controller.RoundNumber <= last + 1)
            {
                TurnController turn = controller.CurrentTurn;
                if (turn != null && !ReferenceEquals(turn, seen))
                {
                    seen = turn;
                    turns.Add(new JObject { ["round"] = controller.RoundNumber, ["unit"] = turn.Unit.UniqueId, ["name"] = turn.Unit == wizard ? "wizard" : turn.Unit.Blueprint.name });
                    if (turn.Unit == wizard && queue.Count > 0)
                    {
                        yield return Until("the wizard's turn", () => turn.Status == TurnController.TurnStatus.Acting || turn.Status == TurnController.TurnStatus.Preparing, 20);
                        Raising next = queue.Dequeue()();
                        next.Round = controller.RoundNumber;
                        for (IEnumerator<object> step = raise(next); step.MoveNext();) yield return step.Current;
                        if (queue.Count == 0) last = next.Round;
                    }
                }
                yield return Until("the next turn", () => TurnEnds(seen), 40);
            }
            Fact("createUndead.slotsAtEnd", slots().Count);
            foreach (Raising one in all.Where(one => one.Round > 0))
                for (int offset = 0; offset <= 1; offset++)
                {
                    int[] counts = one.Units.Select(unit => turns.Count(turn => (int)turn["round"] == one.Round + offset && (string)turn["unit"] == unit.UniqueId)).ToArray();
                    Fact(one.Name + ".turnsEach.round+" + offset, string.Join(",", counts.Distinct().OrderBy(count => count).Select(count => count.ToString()).ToArray()));
                    Expect(counts.Length > 0 && counts.All(count => count <= 1) && (offset == 0 || counts.All(count => count == 1)), new JObject { ["as"] = "turn-based", ["pair"] = one.Name }, "a raised creature is missing, waits or took two turns in one round");
                }
        }

        private IEnumerator<object> Raise(Raising now, UnitEntityData wizard, Func<List<UnitEntityData>> summoned, List<Raising> all)
        {
            var before = new HashSet<UnitEntityData>(summoned());
            BlueprintAbility spell = now.Spell.Blueprint;
            Fact(now.Name + ".descriptor.summoning", (spell.SpellDescriptor & SpellDescriptor.Summoning) != 0);
            Fact(now.Name + ".school", spell.School.ToString());
            Fact(now.Name + ".fullRound", now.Spell.RequireFullRoundAction);
            Fact(now.Name + ".action", now.Spell.ActionType.ToString());
            Fact(now.Name + ".available", now.Spell.IsAvailable);
            now.At = Now();
            var command = new UnitUseAbility(now.Spell, spell.CanTargetPoint ? new TargetWrapper(wizard.Position + new Vector3(0f, 0f, 1.5f)) : new TargetWrapper(wizard));
            wizard.Commands.Run(command);
            yield return Until("the spell " + now.Name, () => Done(command), 30);
            Fact(now.Name + ".cast", command.Result.ToString());
            double until = Time.realtimeSinceStartup + 4;
            yield return Until("the raised creatures of " + now.Name, () => Time.realtimeSinceStartup >= until, 10);
            now.Units = summoned().Where(one => !before.Contains(one)).ToList();
            foreach (UnitEntityData one in now.Units) { one.IsBrainActive = false; spawned.Add(one); }
            all.Add(now);
            BlueprintBuff life = BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff;
            Fact(now.Name + ".creatures", string.Join(",", now.Units.Select(one => one.Blueprint.name).Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray()));
            Fact(now.Name + ".lifetimeRounds", string.Join(",", now.Units.Select(one => Math.Round((On(one, life).EndTime.TotalSeconds - now.At) / 6).ToString()).Distinct().ToArray()));
            Fact(now.Name + ".wizardTired", wizard.Descriptor.State.HasCondition(UnitCondition.Fatigued) || wizard.Descriptor.State.HasCondition(UnitCondition.Exhausted));
            Expect(now.Units.Count > 0, new JObject { ["as"] = "undead", ["pair"] = now.Name }, "nothing was raised");
        }
    }
}
