using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Strikes once with a sword while the first shot of a pistol is being resolved.</summary>
        private sealed class NestedStrike : IInitiatorRulebookHandler<RuleAttackWithWeapon>
        {
            internal UnitEntityData Unit, Foe;
            internal ItemEntityWeapon Sword;
            internal int Struck;
            internal RuleAttackWithWeapon Strike;

            public UnitEntityData GetSubscribingUnit() { return Unit; }
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
            {
                if (Struck != 0 || ReferenceEquals(evt.Weapon, Sword)) return;
                Struck++;
                Strike = Rulebook.Trigger(new RuleAttackWithWeapon(Unit, Foe, Sword, 0));
            }

            public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }
        }

        /// <summary>
        /// Which weapon an attack event belongs to, by reference. The expected item is the one the event was made with; the read of
        /// v0.0.221 is written out in this harness and is asked as well. Two pistols of one blueprint tell the hands apart.
        /// </summary>
        private JArray EventWeapons(UnitEntityData attacker, UnitEntityData foe, ItemEntityWeapon first, ItemEntityWeapon second, ItemEntityWeapon sword)
        {
            Type lookup = Product("KingmakerGunslinger.Diagnostics.FirearmMarkerLookup");
            MethodInfo resolve = lookup.GetMethod("TryResolveWeapon", Any), read = lookup.GetMethod("ReadFromRuleEvent", Any, null, new[] { typeof(object) }, null);
            Type marker = Product("KingmakerGunslinger.Firearms.FirearmDefinitionComponent");
            var cases = new List<KeyValuePair<string, KeyValuePair<RulebookEvent, ItemEntityWeapon>>>();
            Action<string, RulebookEvent, ItemEntityWeapon> add = (name, evt, weapon) =>
                cases.Add(new KeyValuePair<string, KeyValuePair<RulebookEvent, ItemEntityWeapon>>(name, new KeyValuePair<RulebookEvent, ItemEntityWeapon>(evt, weapon)));
            Func<ItemEntityWeapon, RuleAttackWithWeapon> attack = weapon => new RuleAttackWithWeapon(attacker, foe, weapon, 0);
            Func<ItemEntityWeapon, RuleAttackRoll> roll = weapon => new RuleAttackRoll(attacker, foe, weapon, 0);
            Func<RulebookEvent, RuleCalculateAC> armor = cause =>
            {
                var rule = new RuleCalculateAC(attacker, foe, Kingmaker.RuleSystem.AttackType.Touch);
                if (cause != null) rule.Reason = new RuleReason(cause);
                return rule;
            };
            foreach (var pair in new[] { new KeyValuePair<string, ItemEntityWeapon>("first pistol", first), new KeyValuePair<string, ItemEntityWeapon>("second pistol", second),
                new KeyValuePair<string, ItemEntityWeapon>("sword", sword) })
            {
                add("attack, " + pair.Key, attack(pair.Value), pair.Value);
                add("roll, " + pair.Key, roll(pair.Value), pair.Value);
                add("armor class for an attack, " + pair.Key, armor(attack(pair.Value)), pair.Value);
                add("armor class for a roll, " + pair.Key, armor(roll(pair.Value)), pair.Value);
            }
            RuleAttackRoll nested = roll(sword);
            nested.Reason = new RuleReason(attack(second));
            add("sword roll that a shot of the second pistol caused", nested, sword);
            RuleAttackRoll within = roll(first);
            within.RuleAttackWithWeapon = attack(second);
            add("roll of the first pistol under an attack of the second", within, first);
            RuleAttackRoll redirected = roll(second);
            FieldInfo target = typeof(RulebookTargetEvent).GetField("Target", Any);
            target.SetValue(redirected, attacker);
            add("roll of the second pistol sent to another target", redirected, second);
            add("armor class with no cause", armor(null), null);
            add("armor class caused by another armor class", armor(armor(attack(first))), null);

            var rows = new JArray();
            foreach (var one in cases)
            {
                RulebookEvent evt = one.Value.Key;
                ItemEntityWeapon expected = one.Value.Value;
                var arguments = new object[] { evt, null };
                bool found = (bool)resolve.Invoke(null, arguments);
                object original = OriginalEventWeapon.Of(evt), snapshot = read.Invoke(null, new object[] { evt });
                int markers = expected == null ? 0 : (expected.Blueprint.Type.ComponentsArray ?? new BlueprintComponent[0]).Count(marker.IsInstanceOfType);
                bool right = found == (expected != null) && ReferenceEquals(arguments[1], expected), same = ReferenceEquals(original, expected),
                    known = (bool)Member(snapshot, "HasWeapon") == (expected != null) && (expected == null || Convert.ToInt32(Member(snapshot, "MarkerCount")) == markers);
                rows.Add(new JObject { ["case"] = one.Key, ["product"] = right, ["v0.0.221"] = same, ["firearm"] = markers == 1, ["read"] = known });
                Expect(right, one.Key + ": the product names another weapon than the event has");
                Expect(same, one.Key + ": the read of v0.0.221 names another weapon than the event has");
                Expect(known, one.Key + ": the rules read another marker than the weapon has");
            }
            return rows;
        }

        private static int PistolRounds(ItemEntityWeapon weapon)
        {
            JToken state = Loaded(weapon);
            return state.Type == JTokenType.Object ? (int)state["loadedRounds"] : -1;
        }

        // The game rolled the sword's own attack: the roll belongs to that strike, to its weapon, and has a die.
        private static bool Resolved(NestedStrike nested)
        {
            RuleAttackRoll roll = nested.Strike == null ? null : nested.Strike.AttackRoll;
            return roll != null && ReferenceEquals(nested.Strike.Weapon, nested.Sword) && ReferenceEquals(roll.Weapon, nested.Sword) && (int)roll.Roll >= 1;
        }

        /// <summary>The events first, then real attacks: the pistol that fires gives up exactly one round, and only that one.</summary>
        private IEnumerator<object> FirearmIdentity()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            to = from + (to - from).normalized * 4f;
            var silenced = new List<UnitEntityData>();
            var paid = new JArray();
            Record["paid"] = paid;
            using (tentacles.Hold("silenced brains", () => Restore(silenced)))
            {
                SilenceOthers(silenced);
                foreach (string name in new[] { "both", "first only", "second only", "both, with a sword strike inside the first shot" })
                {
                    Game.Instance.IsPaused = true;
                    // From the first of the two on, also when the pair is only half made or the attack never ends.
                    using (HoldNewUnits("witnesses, " + name))
                    {
                        UnitEntityData actor = DualWitness("Identity", from, to, out UnitEntityData foe, out ItemEntityWeapon first, out ItemEntityWeapon second);
                        var sword = new ItemEntityWeapon(PlainWeapon("StandardLongsword", false));
                        if (Record["events"] == null)
                        {
                            Expect(ReferenceEquals(first.Blueprint, second.Blueprint) && !ReferenceEquals(first, second), "the pistols are not two items of one blueprint");
                            Record["events"] = EventWeapons(actor, foe, first, second, sword);
                        }
                        bool one = name != "second only", two = name != "first only", strike = name.Contains("strike");
                        SetRounds(first, one);
                        SetRounds(second, two);
                        yield return GameSeconds(0.4);
                        int[] before = { PistolRounds(first), PistolRounds(second) };
                        int shots = observer.Shots.Count;
                        var nested = new NestedStrike { Unit = actor, Foe = foe, Sword = sword };
                        using (tentacles.Hold("the sword strike inside the shot", () => EventBus.Unsubscribe(nested)))
                        using (tentacles.Hold("forced roll", CancelNatural))
                        {
                            if (strike) EventBus.Subscribe(nested);
                            actor.CombatState.Cooldown.StandardAction = 0f;
                            actor.CombatState.Cooldown.MoveAction = 0f;
                            QueueNatural(19);
                            var command = new UnitAttack(foe);
                            command.IgnoreCooldown(null);
                            actor.Commands.Run(command);
                            double started = Now();
                            yield return Until("attack " + name, () => command.IsFinished || Now() >= started + 8, 40);
                            yield return GameSeconds(0.5);
                        }
                        ItemEntityWeapon[] fired = observer.Shots.Skip(shots).Select(shot => shot.Key.Weapon).ToArray();
                        int[] after = { PistolRounds(first), PistolRounds(second) };
                        int byFirst = fired.Count(item => ReferenceEquals(item, first)), bySecond = fired.Count(item => ReferenceEquals(item, second));
                        paid.Add(new JObject { ["case"] = name, ["before"] = new JArray(before), ["after"] = new JArray(after), ["shotsByFirst"] = byFirst, ["shotsBySecond"] = bySecond,
                            ["swordStrikes"] = nested.Struck, ["swordResolved"] = Resolved(nested), ["rolls"] = new JArray(fired.Select(item => ReferenceEquals(item, sword) ? "sword" : ReferenceEquals(item, first) ? "first" : ReferenceEquals(item, second) ? "second" : "other")) });
                        Expect(before[0] == (one ? 1 : 0) && before[1] == (two ? 1 : 0), name + ": the pistols were not loaded as planned");
                        Expect(before[0] - after[0] == byFirst && before[1] - after[1] == bySecond, name + ": a pistol gave up another number of rounds than it fired");
                        Expect(byFirst == (one ? 1 : 0) && bySecond == (two ? 1 : 0), name + ": the pistols fired " + byFirst + " and " + bySecond + " shots, not one for each round");
                        Expect(after[0] == 0 && after[1] == 0, name + ": a round was left");
                        Expect(fired.Length == byFirst + bySecond + (strike ? 1 : 0), name + ": an attack was rolled that nobody ordered");
                        if (strike) Expect(nested.Struck == 1 && Resolved(nested), name + ": the sword strike inside the shot was not carried out");
                    }
                    yield return GameSeconds(0.2);
                }
            }
        }
    }
}
