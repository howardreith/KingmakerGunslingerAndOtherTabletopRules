using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R2: Animate Dead, both kinds of Create Undead, Jaethal's own Animate Dead and an ordinary Summon Monster, in real time and
    /// on turns. The raised creatures keep their own brains and a foe stands in reach, so what is recorded is what each of them
    /// really did and when, counted from the moment it appeared. With this mod, Acadamae Graduate gives the real accelerated
    /// Conjuration beside them, and is also on for one Animate Dead, which it must leave alone.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string CreateUndead = "76a11b460be25e44ca85904d6806e5a3", Graveknight = "9b75cb3bd3108a24c81329a3734f2248", GuardianArmour = "43a1ea314c59c4a4eb2c193a1e17b805",
            JaethalAnimate = "4c1556984f24e5c4282c6fcda832b7b2", AcadamaeFeat = "7939ff087cb843729448589ba2de19f1", AcadamaeMode = "a780ab99b76849ed825729808e2bbf29",
            AcadamaeMarker = "b5fc52ec666640318f8921d5fa60ec39", SummonMonster = "8fd74eddd9b6c224693d9ab241f25e84";

        private sealed class Raised
        {
            internal UnitEntityData Unit;
            internal double At;
            internal int Round;
            internal readonly List<int> Turns = new List<int>();
            internal readonly List<string> Acts = new List<string>();
            internal double FirstAct = -1;
        }

        private sealed class Raising
        {
            internal string Name;
            internal Func<AbilityData> Spell;
            internal bool Acadamae;
            internal readonly List<Raised> Units = new List<Raised>();
            internal int Round;
            internal double CasterEnds = -1, CasterEnded = -1;
        }

        private sealed class ActWatch : IUnitCommandActHandler
        {
            internal Raising Now;
            public void HandleUnitCommandDidAct(UnitCommand command)
            {
                Raised one = Now?.Units.FirstOrDefault(raised => raised.Unit == command.Executor);
                if (one == null) return;
                if (one.FirstAct < 0) one.FirstAct = StolenLandsDazeProbe.Now();
                CombatController combat = Game.Instance.TurnBasedCombatController;
                one.Acts.Add((CombatController.IsInTurnBasedCombat() ? "round " + (combat.RoundNumber - Now.Round).ToString("+0;-0;+0") + " " : string.Empty) + command.GetType().Name);
            }
        }

        private IEnumerator<object> UndeadScript()
        {
            Record["facts"] = facts;
            var acts = new ActWatch();
            EventBus.Subscribe(acts);
            try
            {
                for (IEnumerator<object> step = Undead(acts); step.MoveNext();) yield return step.Current;
            }
            finally { EventBus.Unsubscribe(acts); }
        }

        private IEnumerator<object> Undead(ActWatch acts)
        {
            UnitEntityData wizard = Fresh(new Vector3(-2f, 0f, -2f));
            wizard.Descriptor.Stats.Intelligence.BaseValue = 24;
            var wizardClass = Find<BlueprintCharacterClass>(WizardGuid);
            Level(wizard, wizardClass, 11);
            List<UnitEntityData> foes = Targets(1, 4, true, out Func<bool> ready);
            UnitEntityData foe = foes[0];
            yield return Until("the units", () => ready() && wizard.IsInState && wizard.View != null, 30);
            wizard.IsBrainActive = false;
            Spellbook book = wizard.Descriptor.DemandSpellbook(wizardClass);
            int added = 0;
            while (book.CasterLevel < 11 && added++ < 11) book.AddCasterLevel();
            foreach (var known in new[] { new KeyValuePair<int, string>(6, CreateUndead), new KeyValuePair<int, string>(4, AnimateDead), new KeyValuePair<int, string>(1, SummonMonster) })
                if (!book.IsKnown(Find<BlueprintAbility>(known.Value))) book.AddKnown(known.Key, Find<BlueprintAbility>(known.Value), true);
            Func<string, int, SpellSlot> slot = (guid, level) => book.GetMemorizedSpells(level).FirstOrDefault(one => one.Spell != null && one.Spell.Blueprint.AssetGuid == guid && one.Available);
            Action prepare = () =>
            {
                for (int level = 1; level <= 6; level++) foreach (SpellSlot old in book.GetMemorizedSpells(level).ToArray()) book.ForgetMemorized(old);
                book.Rest();
                foreach (var wanted in new[] { new KeyValuePair<string, int>(CreateUndead, 1), new KeyValuePair<string, int>(AnimateDead, 1), new KeyValuePair<string, int>(SummonMonster, 1) })
                    for (int count = 0; count < wanted.Value; count++) book.Memorize(new AbilityData(Find<BlueprintAbility>(wanted.Key), book));
                book.Rest();
            };
            Func<string, int, string, Func<AbilityData>> prepared = (guid, level, variant) => () =>
            {
                prepare();
                SpellSlot held = slot(guid, level);
                if (held == null) throw new InvalidOperationException("the wizard could not prepare " + guid);
                if (variant != null) return new AbilityData(held.Spell, Find<BlueprintAbility>(variant));
                return held.Spell.Blueprint.HasVariants ? new AbilityData(held.Spell, held.Spell.Blueprint.GetComponent<AbilityVariants>().Variants[0]) : held.Spell;
            };

            // What a bonus for summoning spells does: the game's own "buff on a spawned unit" facts that ask for the Summoning bit.
            BlueprintFeature[] benefits = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(one => one != null && !one.name.StartsWith("KMG", StringComparison.Ordinal) &&
                one.ComponentsArray.OfType<OnSpawnBuff>().Any(part => part.CheckDescriptor && (part.SpellDescriptor.Value & SpellDescriptor.Summoning) != 0)).OrderBy(one => one.AssetGuid, StringComparer.Ordinal).ToArray();
            Record["summoningBenefits"] = new JArray(benefits.Select(one => (object)(one.name + " " + one.AssetGuid)).ToArray());
            var gifts = new HashSet<BlueprintBuff>();
            foreach (BlueprintFeature benefit in benefits.Take(2))
            {
                wizard.Descriptor.AddFact(benefit);
                foreach (OnSpawnBuff part in benefit.ComponentsArray.OfType<OnSpawnBuff>())
                {
                    gifts.Add(part.buff);
                    if (part.IfHaveFact != null && !wizard.Descriptor.HasFact(part.IfHaveFact)) wizard.Descriptor.AddFact(part.IfHaveFact);
                }
            }

            ActivatableAbility acadamae = null;
            if (HasProduct)
            {
                wizard.Descriptor.AddFact(Find<BlueprintFeature>(AcadamaeFeat));
                var blueprint = Find<BlueprintActivatableAbility>(AcadamaeMode);
                acadamae = wizard.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(one => ReferenceEquals(one.Blueprint, blueprint)) ?? (ActivatableAbility)wizard.Descriptor.AddFact(blueprint);
                acadamae.IsOn = false;
            }
            var jaethal = Find<BlueprintAbility>(JaethalAnimate);
            var own = (Ability)wizard.Descriptor.AddFact(jaethal);
            Func<AbilityData> jaethalSpell = () =>
            {
                foreach (AbilityResourceLogic cost in jaethal.ComponentsArray.OfType<AbilityResourceLogic>().Where(cost => cost.RequiredResource != null))
                {
                    if (!wizard.Descriptor.Resources.ContainsResource(cost.RequiredResource)) wizard.Descriptor.Resources.Add(cost.RequiredResource, true);
                    wizard.Descriptor.Resources.Restore(cost.RequiredResource, 5);
                }
                return own.Data;
            };

            // In real time: Animate Dead from the book.
            Engage(wizard, foe);
            var live = new Raising { Name = "animate.realTime", Spell = prepared(AnimateDead, 4, null) };
            for (IEnumerator<object> step = Raise(live, wizard, foe, acts, acadamae, gifts); step.MoveNext();) yield return step.Current;
            yield return Until("the first deeds in real time", () => live.Units.All(one => one.FirstAct >= 0), 20);
            Fact(live.Name + ".everyUnitActed", live.Units.All(one => one.FirstAct >= 0));
            Record["realTime.firstActAfterAppearing"] = new JArray(live.Units.Select(one => (object)Math.Round(one.FirstAct - one.At, 2)).ToArray());
            Dismiss(live);

            var mode = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            turnBasedBefore = mode.CurrentValue;
            mode.CurrentValue = true;
            Engage(wizard, foe);
            CombatController controller = Game.Instance.TurnBasedCombatController;
            yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 30);

            var queue = new Queue<Raising>(new[]
            {
                new Raising { Name = "animate.turn", Spell = prepared(AnimateDead, 4, null) },
                new Raising { Name = "graveknight.turn", Spell = prepared(CreateUndead, 6, Graveknight) },
                new Raising { Name = "guardianArmour.turn", Spell = prepared(CreateUndead, 6, GuardianArmour) },
                new Raising { Name = "jaethal.turn", Spell = jaethalSpell },
                new Raising { Name = "summonMonster.turn", Spell = prepared(SummonMonster, 1, null) }
            });
            if (HasProduct)
            {
                queue.Enqueue(new Raising { Name = "te.summonMonster.accelerated", Spell = prepared(SummonMonster, 1, null), Acadamae = true });
                queue.Enqueue(new Raising { Name = "te.animate.withAcadamaeOn", Spell = prepared(AnimateDead, 4, null), Acadamae = true });
            }
            var turns = new JArray();
            Record["turns"] = turns;
            TurnController seen = null;
            double turnBegan = 0;
            Raising now = null;
            double deadline = Time.realtimeSinceStartup + 540;
            while (Time.realtimeSinceStartup < deadline)
            {
                TurnController turn = controller.CurrentTurn;
                if (turn != null && !ReferenceEquals(turn, seen))
                {
                    if (now != null && seen != null && seen.Unit == wizard && now.CasterEnded < 0) now.CasterEnded = Time.realtimeSinceStartup;
                    seen = turn;
                    turnBegan = Time.realtimeSinceStartup;
                    Raised acting = now?.Units.FirstOrDefault(one => one.Unit == turn.Unit);
                    acting?.Turns.Add(controller.RoundNumber - now.Round);
                    turns.Add(new JObject { ["round"] = controller.RoundNumber, ["unit"] = turn.Unit == wizard ? "wizard" : turn.Unit == foe ? "foe" : acting != null ? "raised" : "other", ["name"] = turn.Unit.Blueprint.name, ["id"] = turn.Unit.UniqueId, ["at"] = Math.Round(Now(), 2), ["for"] = now?.Name });
                    // The wizard's third turn since a cast ends that case; then the next one begins.
                    if (turn.Unit == wizard && (now == null || controller.RoundNumber >= now.Round + 2))
                    {
                        if (now != null) { Judge(now, gifts); Dismiss(now); now = null; }
                        if (queue.Count == 0) break;
                        yield return Until("the wizard's turn", () => turn.Status == TurnController.TurnStatus.Acting || turn.Status == TurnController.TurnStatus.Preparing, 20);
                        now = queue.Dequeue();
                        now.Round = controller.RoundNumber;
                        for (IEnumerator<object> step = Raise(now, wizard, foe, acts, acadamae, gifts); step.MoveNext();) yield return step.Current;
                        now.CasterEnds = Time.realtimeSinceStartup;
                    }
                }
                // Raised creatures end their own turns; one that does not within a quarter of a minute is ended and recorded.
                Raised playing = now?.Units.FirstOrDefault(one => controller.CurrentTurn != null && one.Unit == controller.CurrentTurn.Unit);
                if (playing != null && Time.realtimeSinceStartup < turnBegan + 15) { yield return null; if (now != null) Notice(now, wizard); continue; }
                if (playing != null) playing.Acts.Add("round " + (controller.RoundNumber - now.Round).ToString("+0;-0;+0") + " turn ended by the check");
                TurnController ending = controller.CurrentTurn;
                yield return Until("the next turn", () => { if (now != null) Notice(now, wizard); return TurnEnds(ending); }, 40);
            }
            Expect(queue.Count == 0 && now == null, new JObject { ["as"] = "undead", ["pair"] = "all" }, "not every case was reached");
        }

        /// <summary>Creatures that have appeared since the last frame.</summary>
        private void Notice(Raising now, UnitEntityData wizard)
        {
            foreach (UnitEntityData unit in Game.Instance.State.Units.All.Where(one => one.IsInState && one.Get<UnitPartSummonedMonster>()?.Summoner == wizard && !spawned.Contains(one)).ToArray())
            {
                spawned.Add(unit);
                unit.Descriptor.State.Immortality.Retain();
                now.Units.Add(new Raised { Unit = unit, At = Now(), Round = CombatController.IsInTurnBasedCombat() ? Game.Instance.TurnBasedCombatController.RoundNumber : 0 });
            }
        }

        private IEnumerator<object> Raise(Raising now, UnitEntityData wizard, UnitEntityData foe, ActWatch acts, ActivatableAbility acadamae, HashSet<BlueprintBuff> gifts)
        {
            if (acadamae != null)
            {
                acadamae.IsOn = now.Acadamae;
                yield return Until("the Acadamae mode", () => On(wizard, Find<BlueprintBuff>(AcadamaeMarker)) != null == now.Acadamae, 20);
            }
            foreach (string tired in new[] { Tired, "46d1b9cc3d0fd36469a471b047d773a2" })
            {
                var blueprint = ResourcesLibrary.TryGetBlueprint(tired) as BlueprintBuff;
                if (blueprint != null) On(wizard, blueprint)?.Remove();
            }
            AbilityData spell = now.Spell();
            acts.Now = now;
            BlueprintAbility blueprintSpell = spell.Blueprint;
            Fact(now.Name + ".spell", blueprintSpell.School + ", summoning " + ((blueprintSpell.SpellDescriptor & SpellDescriptor.Summoning) != 0) + ", " + spell.ActionType + (spell.RequireFullRoundAction ? " full round" : string.Empty) + ", available " + spell.IsAvailable + ", material " + (blueprintSpell.MaterialComponent?.Item?.name ?? "none"));
            var command = new UnitUseAbility(spell, blueprintSpell.CanTargetPoint ? new TargetWrapper(Vector3.Lerp(wizard.Position, foe.Position, 0.5f)) : new TargetWrapper(wizard));
            wizard.Commands.Run(command);
            yield return Until("the spell " + now.Name, () => { Notice(now, wizard); return Done(command); }, 40);
            double until = Time.realtimeSinceStartup + 3;
            yield return Until("the creatures of " + now.Name, () => { Notice(now, wizard); return Time.realtimeSinceStartup >= until; }, 10);
            Fact(now.Name + ".cast", command.Result + ", tired " + (wizard.Descriptor.State.HasCondition(UnitCondition.Fatigued) || wizard.Descriptor.State.HasCondition(UnitCondition.Exhausted)));
            Record["casterLevel." + now.Name] = spell.CalculateParams().CasterLevel;
        }

        private void Judge(Raising now, HashSet<BlueprintBuff> gifts)
        {
            BlueprintBuff life = BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff;
            Func<IEnumerable<string>, string> set = values => string.Join(" | ", values.GroupBy(text => text).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => group.Count() > 1 ? "each: " + group.Key : group.Key).Distinct().ToArray());
            Record["units." + now.Name] = new JArray(now.Units.Select(one => (object)new JObject
            {
                ["unit"] = one.Unit.Blueprint.name, ["id"] = one.Unit.UniqueId, ["appearedAt"] = one.At, ["appearedInRound"] = one.Round - now.Round, ["endsAt"] = On(one.Unit, life)?.EndTime.TotalSeconds,
                ["lifetimeFromAppearing"] = On(one.Unit, life) == null ? null : (JToken)((On(one.Unit, life).EndTime.TotalSeconds - one.At) / 6), ["turns"] = new JArray(one.Turns.Cast<object>().ToArray()),
                ["acts"] = new JArray(one.Acts.Cast<object>().ToArray()), ["gifts"] = gifts.Count(gift => On(one.Unit, gift) != null)
            }).ToArray());
            Fact(now.Name + ".appeared", set(now.Units.Select(one => one.Unit.Blueprint.name + " in round " + (one.Round - now.Round).ToString("+0;-0;+0"))));
            Fact(now.Name + ".firstTurn", set(now.Units.Select(one => one.Turns.Count == 0 ? "none" : "round " + one.Turns[0].ToString("+0;-0;+0"))));
            Fact(now.Name + ".turnsInEachRound", string.Join(", ", Enumerable.Range(0, 2).Select(offset => "+" + offset + ": " + string.Join("/", now.Units.Select(one => one.Turns.Count(turn => turn == offset)).Distinct().OrderBy(count => count).Select(count => count.ToString()).ToArray())).ToArray()));
            Fact(now.Name + ".everyUnitActed", now.Units.Count > 0 && now.Units.All(one => one.Acts.Any(act => act.IndexOf("ended by", StringComparison.Ordinal) < 0)));
            Fact(now.Name + ".endedByTheCheck", now.Units.Count(one => one.Acts.Any(act => act.IndexOf("ended by", StringComparison.Ordinal) >= 0)));
            Fact(now.Name + ".lifetimeRoundsFromAppearing", set(now.Units.Select(one => On(one.Unit, life) == null ? "none" : ((On(one.Unit, life).EndTime.TotalSeconds - one.At) / 6).ToString("0"))));
            Fact(now.Name + ".summoningBenefits", set(now.Units.Select(one => gifts.Count(gift => On(one.Unit, gift) != null) + " of " + gifts.Count)));
            Record["casterTurnHeldSeconds." + now.Name] = now.CasterEnded < 0 || now.CasterEnds < 0 ? null : (JToken)Math.Round(now.CasterEnded - now.CasterEnds, 2);
            if (HasProduct) Fact("te." + now.Name + ".stillTracked", Tracked());
            Expect(now.Units.Count > 0 && now.Units.All(one => one.Turns.GroupBy(turn => turn).All(group => group.Count() == 1) && one.Turns.Contains(1)), new JObject { ["as"] = "turn-based", ["pair"] = now.Name }, "a creature is missing, lost the turn of the next round or took two turns in one round");
            Expect(now.CasterEnded < 0 || now.CasterEnds < 0 || now.CasterEnded - now.CasterEnds < 20, new JObject { ["as"] = "turn-based", ["pair"] = now.Name }, "the caster's turn was held for " + (now.CasterEnded - now.CasterEnds) + " s");
        }

        /// <summary>What this mod still remembers of its accelerated summons; nothing may be left once the creatures have acted.</summary>
        private static int Tracked()
        {
            Type runtime = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Summoning.SummonAcceleratedInvocationRuntime", true);
            return new[] { "Commands", "Rules" }.Sum(name => ((System.Collections.ICollection)runtime.GetField(name, Any).GetValue(null)).Count);
        }

        private void Dismiss(Raising now)
        {
            foreach (Raised one in now.Units) { spawned.Remove(one.Unit); Remove(one.Unit); }
        }
    }
}
