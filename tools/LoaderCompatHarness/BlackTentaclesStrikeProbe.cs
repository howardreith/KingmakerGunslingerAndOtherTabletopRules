using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static partial class TentacleTrace
    {
        internal static UnitAttack Attack;
        internal static Func<bool> HasHold;

        private static void MarkStrike(JObject row)
        {
            row["order"] = RuntimeHelpers.GetHashCode(Attack);
            row["ticks"] = Game.Instance.TimeController.GameTime.Ticks;
            row["index"] = Attack.GetAttackIndex();
            row["acted"] = Attack.IsActed;
            row["held"] = HasHold();
            row["target"] = Attack.Target.UniqueId;
            row["inReach"] = Attack.IsUnitEnoughClose;
            row["conscious"] = Attack.Target.Descriptor.State.IsConscious;
            row["elapsed"] = Math.Round(Attack.TimeSinceStart, 4);
            row["cooldown"] = Math.Round(Attack.Executor.CombatState.Cooldown.StandardAction, 4);
        }

        internal static JObject Strike(string kind)
        {
            JObject row = Add(kind, null, Attack.Executor.UniqueId);
            MarkStrike(row);
            return row;
        }

        private static void AfterStartStrike(UnitAttack __instance, bool __result)
        {
            if (!ReferenceEquals(__instance, Attack)) return;
            AttackHandInfo planned = __instance.PlannedAttack;
            // A prefix can return success to keep the order running without starting an animation.
            bool animated = planned != null && planned.AnimationHandle != null && ReferenceEquals(__instance.Animation, planned.AnimationHandle);
            JObject row = Strike(!__result ? "refused" : animated ? "start" : "waiting");
            if (planned == null) return;
            row["hand"] = ReferenceEquals(planned.Hand, Attack.Executor.Body.PrimaryHand) ? "main" : "off";
            row["weapon"] = planned.Weapon.Blueprint.name;
            row["number"] = planned.AttackNumber;
            row["animation"] = animated;
            row["plan"] = new JArray(Attack.AllAttacks.Select(v => v.Weapon.Blueprint.name));
        }

        private static void AfterWeapon(RuleAttackWithWeapon __instance)
        {
            if (Attack == null || !ReferenceEquals(__instance.Initiator, Attack.Executor)) return;
            JObject row = Strike("weapon");
            row["matchesOrder"] = ReferenceEquals(__instance, Attack.LastAttackRule) && ReferenceEquals(__instance.Target, Attack.Target);
            row["number"] = __instance.AttackNumber;
            row["full"] = __instance.IsFullAttack;
            row["hand"] = ReferenceEquals(__instance.Weapon, Attack.Executor.Body.PrimaryHand.MaybeWeapon) ? "main" :
                ReferenceEquals(__instance.Weapon, Attack.Executor.Body.SecondaryHand.MaybeWeapon) ? "off" : "other";
            row["weapon"] = __instance.Weapon.Blueprint.name;
            row["bothHands"] = __instance.Weapon.HoldInTwoHands;
            row["iterativePenalty"] = __instance.AttackBonusPenalty;
            row["additional"] = Attack.Executor.Stats.AdditionalAttackBonus.ModifiedValue;
            row["attackBonus"] = __instance.AttackRoll.AttackBonus;
            row["result"] = __instance.AttackRoll.Result.ToString();
            row["sources"] = new JArray(__instance.AttackRoll.AttackBonusRule.BonusSources.Select(source => new JObject
            {
                ["fact"] = source.Source == null ? null : source.Source.Blueprint.name,
                ["value"] = source.Bonus,
                ["dual"] = source.Source != null && source.Source.Blueprint.GetComponent<TwoWeaponFightingAttackPenalty>() != null
            }));
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        // Use the regular real-time command. The fixture chooses the wizard's release frame via RuleCastSpell.
        // Neither the command's plan, the individual strike starts nor the resulting rolls are injected.
        private IEnumerable<object> TentacleStrikes(TentacleStage stage)
        {
            var main = stage.Main;
            int bab = main.Stats.BaseAttackBonus.BaseValue, cmd = main.Stats.AdditionalCMD.BaseValue;
            tentacles.Own("iterative attack fixture", () =>
            {
                main.Stats.BaseAttackBonus.BaseValue = bab;
                main.Stats.AdditionalCMD.BaseValue = cmd;
            });
            main.Stats.BaseAttackBonus.BaseValue = 7;
            main.Stats.AdditionalCMD.BaseValue -= 60;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            stage.Foe.Stats.HitPoints.BaseValue = 2000;
            var rows = new JObject();
            Record["strikes"] = rows;
            var sword = new ItemEntityWeapon(PlainWeapon("StandardLongsword", false));
            var shortSword = new ItemEntityWeapon(PlainWeapon("StandardShortsword", false));
            var great = new ItemEntityWeapon(PlainWeapon("StandardGreatsword", true));
            foreach (string loadout in new[] { "greatsword", "pair", "longsword" })
            {
                Wield(main, loadout == "greatsword" ? great : sword, loadout == "pair" ? shortSword : null);
                foreach (string when in new[] { "free", "between", "windup" })
                {
                    if (when == "windup" && loadout == "longsword") continue;
                    string label = loadout + "-" + when;
                    Ready(main);
                    Ready(stage.Caster);
                    stage.Book.Rest();
                    AbilityData spell = stage.Book.GetMemorizedSpells(4).First(slot => slot.Spell != null && ReferenceEquals(slot.Spell.Blueprint, stage.Spell)).Spell;
                    Expect(stage.Fields.Length == 0 && OnUnit(main, stage.Held) == null && !CombatController.IsInTurnBasedCombat(), label + ": bad initial state");
                    var attack = new UnitAttack(stage.Foe);
                    var row = new JObject();
                    rows[label] = row;
                    int first = TentacleTrace.Events.Count;
                    var origin = main.Position;
                    float drift = 0;
                    bool released = false, lost = false, outside = false;
                    int samples = 0;
                    Kingmaker.UnitLogic.Buffs.Buff hold = null;
                    TentacleTrace.Attack = attack;
                    TentacleTrace.HasHold = () => OnUnit(main, stage.Held) != null;
                    main.Commands.Run(attack);
                    yield return Running(label, () =>
                    {
                        if (!attack.IsStarted) return attack.IsFinished;
                        samples++;
                        drift = Mathf.Max(drift, Vector3.Distance(origin, main.Position));
                        outside |= !attack.IsUnitEnoughClose || !ReferenceEquals(attack.Target, stage.Foe) || !stage.Foe.Descriptor.State.IsConscious;
                        var now = OnUnit(main, stage.Held);
                        if (hold == null) hold = now;
                        else lost |= !ReferenceEquals(now, hold);
                        // For the pair, catch the off hand during its wind-up. For the greatsword catch the first stroke.
                        int index = when == "between" || loadout == "pair" ? 1 : 0;
                        if (!released && when != "free" && !attack.IsFinished && attack.GetAttackIndex() == index &&
                            TentacleTrace.Events.Skip(first).Count(e => (string)e["event"] == "start") == (when == "between" ? 1 : index + 1) &&
                            TentacleTrace.Events.Skip(first).Where(e => e["order"] != null).All(e => (long)e["ticks"] < Game.Instance.TimeController.GameTime.Ticks))
                        {
                            released = true;
                            TentacleTrace.Strike("cast")["caster"] = stage.Caster.UniqueId;
                            Rulebook.Trigger(new RuleCastSpell(spell, new TargetWrapper(stage.Centre)));
                        }
                        return attack.IsFinished;
                    }, 20);
                    TentacleTrace.Strike("end")["result"] = attack.Result.ToString();
                    TentacleTrace.Attack = null;
                    TentacleTrace.HasHold = null;
                    row["order"] = RuntimeHelpers.GetHashCode(attack);
                    row["samples"] = samples;
                    row["driftMetres"] = Math.Round(drift, 4);
                    row["lostHold"] = lost;
                    row["targetLost"] = outside;
                    row["realTime"] = !CombatController.IsInTurnBasedCombat();
                    var events = TentacleTrace.Events.Skip(first).Where(e => e["order"] != null).ToArray();
                    row["events"] = new JArray(events);
                    Expect(samples > 1 && drift < 0.1f && !outside && !lost && (bool)row["realTime"] && attack.IsFullAttack &&
                        events.All(e => (int)e["order"] == RuntimeHelpers.GetHashCode(attack) && (bool)e["inReach"] && (bool)e["conscious"] &&
                            (string)e["target"] == stage.Foe.UniqueId), label + ": command, hold, movement or reach changed");
                    CheckStrikes(label, loadout, when, events, (JArray)rows[loadout + "-free"]["events"]);
                    foreach (var field in stage.Fields) field.ForceEnd();
                    yield return Running(label + " cleanup", () => stage.Fields.Length == 0 && OnUnit(main, stage.Held) == null, 12);
                }
            }
        }

        private void CheckStrikes(string label, string loadout, string when, JToken[] events, JArray control)
        {
            var starts = events.Where(e => (string)e["event"] == "start").ToArray();
            var hits = events.Where(e => (string)e["event"] == "weapon").ToArray();
            var paid = events.Where(e => (string)e["event"] == "paid").ToArray();
            var grab = events.Where(e => (string)e["event"] == "grab" && (bool)e["applied"]).ToArray();
            bool pair = loadout == "pair", free = when == "free", windup = when == "windup";
            string expected = pair && (free || windup) ? "main,off,main" : !free && loadout == "greatsword" ? "main" : "main,main";
            Expect(starts.Length == hits.Length && string.Join(",", hits.Select(e => (string)e["hand"])) == expected &&
                hits.Select((hit, i) => (bool)hit["matchesOrder"] && (bool)hit["full"] && (string)starts[i]["hand"] == (string)hit["hand"] &&
                    (int)starts[i]["number"] == (int)hit["number"] && Array.IndexOf(events, starts[i]) < Array.IndexOf(events, hit)).All(ok => ok),
                label + ": strike starts or weapon rules differ from " + expected);
            Expect(paid.Length == 1 && hits.Length > 0 && Array.IndexOf(events, paid[0]) > Array.IndexOf(events, hits[0]) &&
                (double)paid[0]["cooldown"] > 0 && Close((double)paid[0]["cooldown"] + (double)paid[0]["elapsed"], 6, 0.01),
                label + ": the first strike must charge exactly once");
            if (free)
            {
                Expect(grab.Length == 0 && events.All(e => !(bool)e["held"]), label + ": control was held");
                if (pair) Expect(hits.All(e => e["sources"].Any(s => (bool)s["dual"] && (int)s["value"] < 0)), label + ": missing two-weapon penalty");
                return;
            }
            int committed = windup && pair ? 2 : 1;
            int before = windup ? committed - 1 : 1;
            if (grab.Length != 1) { Expect(false, label + ": expected one successful grab"); return; }
            long tick = (long)grab[0]["ticks"];
            Expect(starts.Count(e => (long)e["ticks"] < tick) == committed && hits.Count(e => (long)e["ticks"] < tick) == before &&
                hits.Concat(starts).All(e => (long)e["ticks"] != tick && (bool)e["held"] == ((long)e["ticks"] > tick)) &&
                events.Skip(Array.IndexOf(events, grab[0])).All(e => (bool)e["held"]), label + ": missed the requested grab window");
            foreach (JToken hit in hits)
            {
                JToken original = control.FirstOrDefault(e => (string)e["event"] == "weapon" && (int)e["number"] == (int)hit["number"]);
                if (original == null) { Expect(false, label + ": no matching free strike"); continue; }
                bool held = (bool)hit["held"];
                int originalDual = original["sources"].Where(s => (bool)s["dual"]).Sum(s => (int)s["value"]);
                int dual = held && (string)hit["hand"] == "main" ? 0 : originalDual;
                Expect((string)hit["weapon"] == (string)original["weapon"] && (int)hit["iterativePenalty"] == (int)original["iterativePenalty"] &&
                    (int)hit["additional"] == (int)original["additional"] - (held ? 2 : 0) &&
                    hit["sources"].Where(s => (bool)s["dual"]).Sum(s => (int)s["value"]) == dual &&
                    (int)hit["attackBonus"] == (int)original["attackBonus"] - (held ? 2 : 0) + dual - originalDual,
                    label + ": incorrect attack modifiers for strike " + hit["number"]);
            }
            if (pair && !windup)
                Expect(starts.Length == 2 && (double)starts[1]["elapsed"] >= 4, label + ": skipped hand advanced the primary attack");
        }
    }
}
