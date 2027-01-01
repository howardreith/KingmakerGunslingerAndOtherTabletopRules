using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Brain;
using Kingmaker.Controllers.Brain.Blueprints.Considerations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string Lullaby = "a7e52c72f2a044ccbc6c5d8639d4a319", LullabyEffect = "09301b8bf1da4491b27078e451febc62", LullabyChoice = "e25b4f984d7e466e9f9af72d5015f08a",
            CompulsionImmunity = "2af1da7f84e683c4ab026ba58ce73138", ProtectionFromEvil = "4a6911969911ce9499bf27dde9bfcedc";

        private sealed class Control
        {
            public string Name;
            public bool Hostile;
            public UnitEntityData Caster;
            public AbilityData Spell;
            public BlueprintBuff Effect;
            public string Choice;
        }

        // ---- R4: compulsions from friends and from enemies, against the kingdom's protection and three others ----

        private IEnumerator<object> CompulsionScript()
        {
            Record["facts"] = facts;
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("the casters", ready, 30);
            Bind(actors);
            List<UnitEntityData> foes = Targets(1, 4, true, out ready);
            yield return Until("the foe", ready, 30);
            // The second of each pair changes sides and becomes evil.
            foreach (Actor actor in actors.Where((one, index) => index % 2 == 1))
            {
                actor.Unit.Descriptor.SwitchFactions(foes[0].Descriptor.Faction, true);
                actor.Unit.Descriptor.Alignment.Set(Alignment.NeutralEvil);
            }
            actors[0].Unit.Descriptor.Alignment.Set(Alignment.NeutralGood);

            var guards = new Dictionary<string, string[]>
            {
                { "nothing", new string[0] }, { "kingdom", new[] { ArcaneProtection } }, { "kingdomAndOwnImmunity", new[] { ArcaneProtection, CompulsionImmunity } }, { "protectionFromEvil", new[] { ProtectionFromEvil } }
            };
            var allies = new Dictionary<string, UnitEntityData>();
            foreach (var guard in guards)
            {
                UnitEntityData ally = Fresh(new Vector3(-9f + allies.Count * 6f, 0f, 7f));
                LevelAs(ally, Find<BlueprintCharacterClass>(WizardGuid), 1, 1, null, Find<BlueprintRace>(Human));
                ally.Descriptor.Stats.SaveWill.BaseValue -= ally.Descriptor.Stats.SaveWill.ModifiedValue;
                trace.Units.Add(ally);
                allies[guard.Key] = ally;
            }
            yield return Until("the allies", () => allies.Values.All(one => one.IsInState && one.View != null), 30);
            yield return GameSeconds(2);
            foreach (var guard in guards)
                foreach (string guid in guard.Value)
                {
                    var fact = Find<BlueprintUnitFact>(guid);
                    if (fact is BlueprintBuff) allies[guard.Key].Descriptor.AddBuff((BlueprintBuff)fact, allies[guard.Key], null);
                    else allies[guard.Key].Descriptor.AddFact(fact);
                }

            var controls = new List<Control>();
            foreach (Actor actor in actors)
            {
                bool hostile = actor.Unit.IsEnemy(allies["nothing"]);
                string side = hostile ? "enemy." : "friend.";
                controls.Add(new Control { Name = (actor.Own ? "te.lillendDaze." : "daze.") + side, Hostile = hostile, Caster = actor.Unit, Spell = actor.Spell, Effect = actor.Own ? ownEffect : nativeEffect, Choice = actor.Own ? StolenLandsObserver.OwnEligibility : null });
                if (!actor.Own) continue;
                Ability lullaby = actor.Unit.Descriptor.Abilities.GetAbility(Find<BlueprintAbility>(Lullaby));
                if (lullaby == null) throw new InvalidOperationException("the Lillend has no Lullaby");
                controls.Add(new Control { Name = "te.lullaby." + side, Hostile = hostile, Caster = actor.Unit, Spell = new AbilityData(lullaby), Effect = Find<BlueprintBuff>(LullabyEffect), Choice = LullabyChoice });
            }
            foreach (Control control in controls) trace.Buffs.Add(control.Effect.AssetGuid);
            Fact("sides", string.Join(", ", controls.Select(one => one.Name + " " + (one.Hostile ? "hostile" : "friendly") + " " + one.Caster.Descriptor.Alignment.Value).ToArray()));
            Expect(controls.Count(one => one.Hostile) * 2 == controls.Count, new JObject { ["as"] = "compulsion", ["pair"] = "sides" }, "the casters are not on two sides");

            foreach (Control control in controls)
                foreach (var ally in allies)
                    foreach (object wait in Controls(control, ally.Value, control.Name + ally.Key)) yield return wait;

            // A friend's area that holds an enemy and a protected ally: the game does not spare the ally, and the Lillend's own choice avoids it.
            foreach (Control control in controls.Where(one => one.Choice == LullabyChoice && !one.Hostile))
            {
                UnitEntityData ally = allies["kingdom"];
                ally.Translocate(foes[0].Position + new Vector3(1.5f, 0f, 0f), null);
                yield return GameSeconds(1);
                foreach (object wait in Controls(control, foes[0], control.Name + "areaWithAlly", ally)) yield return wait;
            }
        }

        private IEnumerable<object> Controls(Control control, UnitEntityData target, string name, UnitEntityData bystander = null)
        {
            Engage(control.Caster, target);
            control.Caster.Translocate(target.Position + new Vector3(0f, 0f, -5f), null);
            yield return GameSeconds(0.6);
            float? score = null;
            if (control.Choice != null)
                score = ((Consideration)Find<BlueprintScriptableObject>(control.Choice)).Score(new DecisionContext { Unit = control.Caster, Target = new TargetInfo { Unit = target } });
            bool legal = control.Spell.CanTarget(new TargetWrapper(target));
            foreach (UnitEntityData one in new[] { target, bystander }.Where(one => one != null)) Naturals(one, 2);
            int since = trace.Rows.Count;
            control.Caster.Commands.InterruptAll(true);
            control.Caster.CombatState.Cooldown.StandardAction = control.Caster.CombatState.Cooldown.MoveAction = 0f;
            var command = new UnitUseAbility(control.Spell, new TargetWrapper(target));
            command.IgnoreCooldown(null);
            control.Caster.Commands.Run(command);
            yield return Until(name, () => Done(command), 30);
            yield return GameSeconds(0.3);
            bool affected = On(target, control.Effect) != null;
            string text = "legal target " + legal + ", own choice " + (score.HasValue ? (score.Value > 0 ? "takes it" : "avoids it") : "none") + ", order " + command.Result + ", saves " + Saves(since, target) + ", affected " + affected;
            if (bystander != null) text += ", ally in the area affected " + (On(bystander, control.Effect) != null);
            Fact(name, text);
            Record["events." + name] = Since(since, target);
            if (score > 0) Expect(affected, new JObject { ["as"] = "compulsion", ["pair"] = name }, "the Lillend would choose a target that its spell does not affect");
            if (score > 0) Expect(control.Hostile || target.IsEnemy(control.Caster) && bystander == null, new JObject { ["as"] = "compulsion", ["pair"] = name }, "the Lillend would choose to affect an ally");
            foreach (UnitEntityData one in new[] { target, bystander }.Where(one => one != null))
            {
                trace.Naturals.Remove(one);
                foreach (Buff buff in one.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => ReferenceEquals(buff.Blueprint, control.Effect) || ReferenceEquals(buff.Blueprint, marker) || ReferenceEquals(buff.Blueprint, ownMarker)).ToArray()) buff.Remove();
            }
        }

        // ---- R8: what the range text changes, and what it must leave ----

        private IEnumerator<object> ChargeScript()
        {
            Record["facts"] = facts;
            List<UnitEntityData> foes = Targets(1, 4, true, out Func<bool> ready);
            yield return Until("the target", ready, 30);
            UnitEntityData unit = Fresh(new Vector3(-2f, 0f, -2f));
            yield return Until("the actor", () => unit.IsInState && unit.View != null, 30);
            yield return GameSeconds(1);
            var subjects = new Dictionary<string, string> { { "charge.nativeCharge", "c78506dd0e14f7c45a599990e4e65038" }, { "charge.control.daze", StolenLandsObserver.NativeDaze }, { "charge.control.trip", "6fd05c4ecfebd6f4d873325de442fc17" } };
            if (HasProduct)
            {
                subjects["te.charge.elephantTrample"] = "a7c34e1d9b5f4a02ae6d8c71f3b02594";
                subjects["te.charge.mastodonTrample"] = "a1f52aace5124004b76e2351c7023566";
                subjects["te.charge.brachiosaurusOverrun"] = "b41f7d2a6c8e40539af1c2d5e7b30486";
            }
            foreach (var subject in subjects)
            {
                var blueprint = Find<BlueprintAbility>(subject.Value);
                var fact = (Ability)unit.Descriptor.AddFact(blueprint);
                var data = new AbilityData(fact);
                var mechanics = new List<string>();
                foreach (bool on in Provided ? new[] { true, false } : new[] { true })
                {
                    Option("FixChargeTooltipRange", on);
                    Fact(subject.Key + (on ? ".text" : ".off.text"), blueprint.GetTarget());
                    var ranges = new JArray();
                    foreach (float metres in new[] { 2f, 5f, 9f, 16f, 30f })
                    {
                        unit.Translocate(foes[0].Position + new Vector3(0f, 0f, -metres), null);
                        ranges.Add(metres + " m: creature " + data.CanTarget(new TargetWrapper(foes[0])) + ", place " + data.CanTarget(new TargetWrapper(foes[0].Position)));
                    }
                    mechanics.Add("range " + blueprint.Range + " " + blueprint.GetRange(false) + "/" + blueprint.GetRange(true) + ", aims at place " + blueprint.CanTargetPoint + ", enemies " + blueprint.CanTargetEnemies + ", friends " + blueprint.CanTargetFriends + ", self " + blueprint.CanTargetSelf +
                        ", action " + data.ActionType + (data.RequireFullRoundAction ? " full round" : string.Empty) + ", approach " + data.GetApproachDistance(foes[0]).ToString("0.00") + " m, shown reach " + data.GetVisualDistance().ToString("0.00") + " m, closest " + (data.MinRangeMeters?.ToString("0.00") ?? "none") +
                        "; " + string.Join("; ", ranges.Select(one => (string)one).ToArray()));
                }
                Fact(subject.Key + ".mechanics", mechanics[0]);
                Expect(mechanics.Distinct().Count() == 1, new JObject { ["as"] = "range text", ["pair"] = subject.Key }, "the option changes more than the text: " + string.Join(" | ", mechanics.ToArray()));
                unit.Descriptor.RemoveFact(fact);
            }
            Option("FixChargeTooltipRange", true);
        }
    }
}
