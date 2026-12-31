using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "pistolWhipEnhancement": what an enhancement bonus on the held firearm adds to Pistol-Whip's attack roll, damage and
    /// trip. The registered deed is used by a level-3 Gunslinger through a native command, with plain, +1 and +3 weapons that
    /// are otherwise the same. Recorded for a decision; only the fixture itself is judged.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class WhipReader : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleCombatManeuver>,
            IGlobalRulebookHandler<RuleDealDamage>
        {
            internal UnitEntityData Actor;
            internal JObject Row;
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventAboutToTrigger(RuleCombatManeuver evt) { }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }

            private JArray Rows(string name)
            {
                if (Row[name] == null) Row[name] = new JArray();
                return (JArray)Row[name];
            }

            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                RuleAttackRoll roll = evt.AttackRoll;
                Rows("attacks").Add(new JObject
                {
                    ["weapon"] = evt.Weapon.Blueprint.name, ["natural"] = roll == null ? null : (JToken)(int)roll.Roll,
                    ["attackBonus"] = roll?.AttackBonus, ["hit"] = roll?.IsHit, ["critical"] = roll?.IsCriticalConfirmed, ["autoHit"] = evt.AutoHit,
                    ["bonusSources"] = new JArray((roll?.AttackBonusRule?.BonusSources ?? new List<Kingmaker.RuleSystem.Rules.BonusSource>())
                        .Select(source => (object)((source.Source?.Blueprint?.name ?? "none") + ":" + source.Bonus)).ToArray()),
                    ["statsEnhancement"] = evt.WeaponStats.Enhancement, ["statsEnhancementTotal"] = evt.WeaponStats.EnhancementTotal,
                    ["damageDescription"] = new JArray(evt.WeaponStats.DamageDescription.Select(value => (object)(value.Dice + "+" + value.Bonus)).ToArray())
                });
            }

            public void OnEventDidTrigger(RuleCombatManeuver evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                Rows("maneuvers").Add(new JObject { ["type"] = evt.Type.ToString(), ["initiatorCmb"] = evt.InitiatorCMB, ["success"] = evt.Success });
            }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                Rows("damage").Add(new JObject { ["dealt"] = evt.Damage, ["parts"] = new JArray(evt.DamageBundle.Select(part =>
                    (object)(part.Dice + "+" + part.Bonus)).ToArray()) });
            }
        }

        private IEnumerator<object> PistolWhipEnhancement()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["pistolWhip"] = rows;
            var deed = Blueprint<BlueprintAbility>("whip");
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            var enchantments = new Dictionary<int, BlueprintItemEnchantment> { [0] = null,
                [1] = ResourcesLibrary.TryGetBlueprint<BlueprintItemEnchantment>("d42fc23b92c640846ac137dc26e000d4"),
                [3] = ResourcesLibrary.TryGetBlueprint<BlueprintItemEnchantment>("80bb8a737579e35498177e1e3c75899b") };
            Record["enchantments"] = string.Join(",", enchantments.Values.Where(value => value != null).Select(value => value.name));
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            UnitEntityData actor = Gunslinger("PistolWhip", from, 3, 14);
            UnitEntityData target = Dummy(actor, from + (to - from).normalized * 1.6f);
            var reader = new WhipReader { Actor = actor };
            actor.IsBrainActive = false;
            actor.Stats.Strength.BaseValue = 10;
            observer.Shooters.Add(actor);
            IDisposable watching = EventBus.Subscribe(reader);
            try
            {
                Fight(actor, target);
                yield return GameSeconds(0.4);
                foreach (var form in new[] { new { Name = "pistol", Kind = "Pistol", Off = false }, new { Name = "pistol in the off hand", Kind = "Pistol", Off = true },
                    new { Name = "musket", Kind = "Musket", Off = false } })
                foreach (KeyValuePair<int, BlueprintItemEnchantment> bonus in enchantments)
                foreach (int natural in bonus.Key == 1 ? new[] { 12, 1 } : new[] { 12 })
                {
                    string name = form.Name + " +" + bonus.Key + (natural == 1 ? ", natural 1" : "");
                    var row = new JObject();
                    rows[name] = row;
                    ItemEntityWeapon weapon = Equip(actor, Firearm(form.Kind));
                    if (form.Off)
                    {
                        actor.Body.PrimaryHand.RemoveItem(false);
                        actor.Body.SecondaryHand.InsertItem(weapon);
                    }
                    if (bonus.Value != null) weapon.AddEnchantment(bonus.Value, null, null);
                    SetRounds(weapon, true);
                    row["itemEnhancement"] = Kingmaker.Designers.GameHelper.GetItemEnhancementBonus(weapon);
                    actor.Descriptor.Resources.Restore(grit, 100);
                    target.Descriptor.Damage = 0;
                    target.Descriptor.State.Prone.Active = false;
                    yield return GameSeconds(0.3);
                    reader.Row = row;
                    int before = Grit(actor);
                    QueueNatural(natural);
                    var command = Use(actor, deed, target, row);
                    yield return Finished(command);
                    yield return GameSeconds(0.5);
                    CancelNatural();
                    row.Merge(Used(command));
                    row["gritSpent"] = before - Grit(actor);
                    row["weaponAfter"] = FullState(weapon);
                    reader.Row = new JObject();
                    actor.Commands.InterruptAll(true);
                    Expect((int)row["itemEnhancement"] == bonus.Key, name + ": the weapon does not have the wanted enhancement");
                    Expect(row["attacks"] is JArray attacks && attacks.Count == 1 && !(bool)attacks[0]["autoHit"] && (int)attacks[0]["natural"] == natural,
                        name + ": the deed did not make one ordinary roll of " + natural);
                    if (form.Off) actor.Body.SecondaryHand.RemoveItem(false); else actor.Body.PrimaryHand.RemoveItem(false);
                    weapon.Dispose();
                }
            }
            finally
            {
                reader.Row = new JObject();
                watching.Dispose();
                CancelNatural();
                Restore(silenced);
                ReleaseWitness(actor, target);
            }
        }
    }
}
