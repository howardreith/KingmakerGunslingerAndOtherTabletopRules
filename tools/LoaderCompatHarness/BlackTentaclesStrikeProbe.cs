using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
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
        internal static Action<JObject> WatchPistols;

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
            WatchPistols?.Invoke(row);
        }

        private static void AfterPistolSkip(UnitAttack __0, string __1, string __2)
        {
            if (WatchPistols == null || !ReferenceEquals(__0, Attack)) return;
            JObject row = Strike("skip");
            row["skippedIndex"] = __0.GetAttackIndex() - 1;
            row["skippedHand"] = __2;
            row["reason"] = __1;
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
            if (WatchPistols != null)
                row["hands"] = new JArray(Attack.AllAttacks.Select(v => ReferenceEquals(v.Hand, Attack.Executor.Body.PrimaryHand) ? "main" : "off"));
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
            if (WatchPistols != null)
            {
                var bonus = __instance.AttackRoll.AttackBonusRule;
                var inner = (RuleCalculateAttackBonusWithoutTarget)Read(bonus, "m_InnerRule");
                row["currentCommand"] = ReferenceEquals(inner.Initiator.Commands.Attack, Attack);
                row["bonusRuleMatches"] = ReferenceEquals(inner.Reason?.Rule, __instance);
                row["bonusWeaponMatches"] = ReferenceEquals(inner.Weapon, __instance.Weapon);
                row["baseAttack"] = Attack.Executor.Stats.BaseAttackBonus.ModifiedValue;
                row["statBonus"] = bonus.AttackBonusStatModifier;
                row["intoCombat"] = bonus.ShootIntoCombatBonus;
                row["flanking"] = bonus.FlankingBonus;
                row["concealment"] = bonus.ConcealmentBonus;
                row["secondary"] = bonus.SecondaryBonus;
                row["natural"] = (int)__instance.AttackRoll.Roll;
                row["dexterity"] = Attack.Executor.Stats.Dexterity.ModifiedValue;
                row["dexterityBonus"] = Attack.Executor.Stats.Dexterity.Bonus;
            }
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
        // The engine builds the plan, starts the animations, pays and produces each weapon rule.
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
                    foreach (object wait in StrikeOrder(stage, main, rows, loadout, when)) yield return wait;
                }
            }
            if (Id("scene") == "pistol-strikes")
            {
                Record["fresh"] = new JObject();
                foreach (object wait in RestrictedPistolStrikes(stage, sword)) yield return wait;
                foreach (object wait in PistolStrikes(stage, rows)) yield return wait;
            }
        }

        // The same real-time command with a second hand that can be reselected by firearm preparation.
        // As in the four-shot scarce ammunition control, choose a normal d20 so a misfire cannot mask the skip.
        private IEnumerable<object> PistolStrikes(TentacleStage stage, JObject rows)
        {
            stage.Main.Position = stage.Centre - stage.Away * 12f;
            UnitEntityData gunner = Gunslinger("TentaclePistols", stage.Centre, 1, 20);
            gunner.IsBrainActive = false;
            gunner.Stats.HitPoints.BaseValue = 300;
            gunner.Stats.AdditionalCMD.BaseValue -= 60;
            gunner.Stats.BaseAttackBonus.BaseValue = 7;
            yield return Running("pistol wielder", () => gunner.IsInState, 10);
            gunner.JoinCombat();
            if (!gunner.Memory.Contains(stage.Foe)) gunner.Memory.Add(stage.Foe);
            stage.Foe.Position = stage.Centre - stage.Away * 4f;
            Record["ids"]["gunner"] = gunner.UniqueId;
            observer.Shooters.Add(gunner);
            tentacles.Own("pistol rolls", () => { observer.Shooters.Remove(gunner); CancelNatural(); });
            var primary = Equip(gunner, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            gunner.Body.SecondaryHand.InsertItem(secondary);
            gunner.View.HandsEquipment.UpdateAll();
            gunner.View.HandsEquipment.ForceSwitch(true);
            AddFeat(gunner, TwoWeaponFightingFeat);
            AddFeat(gunner, ImprovedTwoWeaponFightingFeat);
            // Keep a nearby ally engaging the target from changing the ranged comparison between orders.
            var precise = FeatureNamed("PreciseShot");
            gunner.Descriptor.Progression.Features.AddFeature(precise);
            Record["preciseShot"] = gunner.Descriptor.HasFact(precise);
            Expect((bool)Record["preciseShot"], "missing Precise Shot control");
            HandlingFeats(gunner);
            AddFeat(gunner, RapidReloadPistolChoice);
            PaperMode(gunner, true);
            AutoUseReload(gunner);
            Expect(HasFeat(gunner, TwoWeaponFightingFeat) && HasFeat(gunner, ImprovedTwoWeaponFightingFeat) &&
                gunner.AutoUseAbility != null, "missing dual-pistol feats or reload");
            var supplies = new AmmunitionScope();
            tentacles.Own("pistol ammunition", supplies.Dispose);
            Ready(gunner);
            gunner.AutoUseAbility = null;
            SetRounds(primary, false);
            LoadRound(secondary);
            supplies.Exactly(0, 0, 2);
            yield return Running("off-hand pistol ready", WaitSeconds(0.6), 10);
            foreach (object wait in FreshStrike(stage, gunner, "empty-free", supplies)) yield return wait;
            Ready(gunner);
            AutoUseReload(gunner);
            LoadRound(primary);
            LoadRound(secondary);
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return Running("both pistols held", () => OnUnit(gunner, stage.Held) != null, 10);
            foreach (object wait in FreshStrike(stage, gunner, "both-held", supplies)) yield return wait;
            yield return FieldsEnd(stage);
            foreach (string when in new[] { "free", "between", "windup" })
            {
                Ready(gunner);
                LoadRound(primary);
                LoadRound(secondary);
                supplies.Exactly(0, 0, 2);
                yield return Running("pistols in hand", WaitSeconds(0.6), 10);
                WatchLoadout(gunner, supplies, false);
                foreach (object wait in StrikeOrder(stage, gunner, rows, "pistols", when, supplies)) yield return wait;
                TentacleTrace.WatchPistols = null;
                CancelNatural();
            }
            // Start with the same two loaded pistols as both-held. End the field after the animation
            // commits, when the second weapon has already been removed from this command.
            Ready(gunner);
            LoadRound(primary);
            LoadRound(secondary);
            supplies.Exactly(0, 0, 2);
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return Running("hold before release", () => OnUnit(gunner, stage.Held) != null, 10);
            foreach (object wait in FreshStrike(stage, gunner, "both-release", supplies)) yield return wait;
            yield return FieldsEnd(stage);
        }

        private void WatchLoadout(UnitEntityData actor, AmmunitionScope supplies, bool mixed)
        {
            var primary = actor.Body.PrimaryHand.MaybeWeapon;
            var secondary = actor.Body.SecondaryHand.MaybeWeapon;
            const string dual = "KingmakerGunslinger.Firing.DualFirearmAttackRuntime";
            long fired = Discharges("Fired"), clicks = Discharges("EmptyRejected"), reloads = Counter(dual, "ContinuationReloads");
            TentacleTrace.WatchPistols = row =>
            {
                row[mixed ? "sameWeapons" : "samePistols"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, primary) &&
                    ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, secondary);
                row["mainRounds"] = FullState(primary)["loadedRounds"];
                if (!mixed) row["offRounds"] = FullState(secondary)["loadedRounds"];
                row["cartridges"] = supplies.Counts()["paperCartridges"];
                row["reloads"] = Counter(dual, "ContinuationReloads") - reloads;
                row["discharges"] = Discharges("Fired") - fired;
                row["emptyClicks"] = Discharges("EmptyRejected") - clicks;
                if (mixed) return;
                if ((string)row["event"] == "start") QueueNatural(10);
                if ((string)row["event"] == "weapon")
                    row["nonMisfire"] = (bool)Product(Misfires).GetMethod("WasCompletedNonMisfire", Any)
                        .Invoke(null, new object[] { TentacleTrace.Attack.LastAttackRule.AttackRoll });
            };
        }

        private IEnumerable<object> RestrictedPistolStrikes(TentacleStage stage, ItemEntityWeapon sword)
        {
            var actor = stage.Main;
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            var supplies = new AmmunitionScope();
            tentacles.Own("mixed ammunition", supplies.Dispose);
            supplies.Exactly(0, 0, 2);
            Ready(actor);
            Wield(actor, pistol, sword);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            LoadRound(pistol);
            yield return Running("mixed weapons ready", WaitSeconds(0.6), 10);
            yield return Running("weapon switch to finish", () => actor.CombatState.Cooldown.MoveAction <= 0, 10);
            foreach (object wait in FreshStrike(stage, actor, "mixed-free", supplies)) yield return wait;
            Ready(actor);
            Conjure(stage, stage.Caster, stage.Centre, 20);
            yield return Running("mixed weapons held", () => OnUnit(actor, stage.Held) != null, 10);
            foreach (object wait in FreshStrike(stage, actor, "mixed-held", supplies)) yield return wait;
            yield return FieldsEnd(stage);
            Wield(actor, sword, null);
        }

        // When the grab landed between strikes, leave the exact actor, field, equipment, ammunition
        // and action clock alone. The next order goes through the native factory after payment expires.
        private IEnumerable<object> FreshStrike(TentacleStage stage, UnitEntityData actor, string label,
            AmmunitionScope supplies, UnitAttack previous = null)
        {
            bool mixed = actor == stage.Main, release = label == "both-release";
            bool held = label.EndsWith("-held") || release, both = label == "both-held" || release;
            var hold = OnUnit(actor, stage.Held);
            var origin = actor.Position;
            bool lost = false, outside = false;
            float drift = 0;
            Action sample = () =>
            {
                lost |= !ReferenceEquals(hold, OnUnit(actor, stage.Held));
                outside |= !stage.Foe.Descriptor.State.IsConscious || !actor.Descriptor.State.IsConscious;
                drift = Mathf.Max(drift, Vector3.Distance(origin, actor.Position));
            };
            var row = new JObject
            {
                ["held"] = hold != null, ["hold"] = hold == null ? 0 : RuntimeHelpers.GetHashCode(hold),
                ["classGrit"] = ClassGrit(actor), ["mayFire"] = MayFire(actor),
                ["auto"] = actor.AutoUseAbility != null, ["main"] = actor.Body.PrimaryHand.MaybeWeapon.Blueprint.name,
                ["off"] = actor.Body.SecondaryHand.MaybeWeapon.Blueprint.name
            };
            Record["fresh"][label] = row;
            Expect((hold != null) == held && (bool)row["mayFire"] == !mixed && (bool)row["classGrit"] == !mixed &&
                (mixed || (bool)row["auto"] == held), label + ": wrong hold, firing authority or reload preference");
            var clock = actor.CombatState.Cooldown;
            int samples = 0;
            if (previous != null)
            {
                row["previous"] = RuntimeHelpers.GetHashCode(previous);
                row["remaining"] = clock.StandardAction;
                Expect(previous.IsFinished && previous.IsActed && clock.StandardAction > 0, label + ": first order did not finish paid");
                yield return Running("previous action to expire", () =>
                {
                    samples++;
                    sample();
                    outside |= !previous.IsUnitEnoughClose;
                    return clock.StandardAction <= 0 && clock.MoveAction <= 0;
                }, 12);
                row["waitSamples"] = samples;
                var bridge = new JObject();
                TentacleTrace.WatchPistols(bridge);
                row["bridge"] = bridge;
                Expect((bool)bridge["samePistols"] && (long)bridge["discharges"] == 1 && (long)bridge["reloads"] == 0 &&
                    (long)bridge["emptyClicks"] == 0, label + ": changed weapons or ammunition between orders");
            }
            samples = 0;
            sample();
            var before = new JObject
            {
                ["ticks"] = Game.Instance.TimeController.GameTime.Ticks,
                ["standard"] = clock.StandardAction, ["move"] = clock.MoveAction
            };
            WatchLoadout(actor, supplies, mixed);
            TentacleTrace.WatchPistols(before);
            row["before"] = before;
            Expect(clock.StandardAction <= 0 && clock.MoveAction <= 0 && (int)before["mainRounds"] == (mixed || both ? 1 : 0) &&
                (mixed || (int)before["offRounds"] == 1) && (int)before["cartridges"] == 2, label + ": not ready or wrong chambers");
            var attack = UnitAttack.CreateAttackCommand(actor, stage.Foe) as UnitAttack;
            if (attack == null)
            {
                Expect(false, label + ": no attack from the factory");
                TentacleTrace.WatchPistols = null;
                yield break;
            }
            int first = TentacleTrace.Events.Count;
            TentacleTrace.Attack = attack;
            TentacleTrace.HasHold = () => OnUnit(actor, stage.Held) != null;
            actor.Commands.Run(attack);
            yield return Running(label, () =>
            {
                samples++;
                sample();
                outside |= !attack.IsUnitEnoughClose;
                if (release && row["endField"] == null && !attack.IsActed &&
                    TentacleTrace.Events.Skip(first).Any(e => (string)e["event"] == "start" &&
                        (long)e["ticks"] < Game.Instance.TimeController.GameTime.Ticks))
                {
                    row["endField"] = Game.Instance.TimeController.GameTime.Ticks;
                    foreach (var field in stage.Fields) field.ForceEnd();
                }
                if (release && row["released"] == null && OnUnit(actor, stage.Held) == null)
                    row["released"] = Game.Instance.TimeController.GameTime.Ticks;
                return attack.IsFinished;
            }, 15);
            JObject end = TentacleTrace.Strike("end");
            end["result"] = attack.Result.ToString();
            TentacleTrace.Attack = null;
            TentacleTrace.HasHold = null;
            TentacleTrace.WatchPistols = null;
            CancelNatural();
            row["order"] = RuntimeHelpers.GetHashCode(attack);
            row["samples"] = samples;
            row["driftMetres"] = Math.Round(drift, 4);
            row["lostHold"] = lost;
            row["targetLost"] = outside;
            row["full"] = attack.IsFullAttack;
            row["realTime"] = !CombatController.IsInTurnBasedCombat();
            var events = TentacleTrace.Events.Skip(first).Where(e => e["order"] != null).ToArray();
            row["events"] = new JArray(events);
            Expect(samples > 0 && !outside && drift < 0.1f && lost == release && attack.IsFullAttack && (bool)row["realTime"] &&
                !ReferenceEquals(previous, attack) && events.All(e => (int)e["order"] == (int)row["order"] &&
                    (bool)e["held"] == (release ? (string)e["event"] == "start" : held) &&
                    (string)e["target"] == stage.Foe.UniqueId && (bool)e["inReach"] &&
                    (bool)e["conscious"] && (bool)e[mixed ? "sameWeapons" : "samePistols"] && (long)e["emptyClicks"] == 0 &&
                    (long)e["reloads"] == 0 && (int)e["cartridges"] == 2), label + ": order, target, hold or equipment changed");
            Expect((long)end["discharges"] == (mixed ? 0 : 1) && (int)end["mainRounds"] == (mixed ? 1 : 0) &&
                (mixed || (int)end["offRounds"] == (both ? 1 : 0)), label + ": wrong discharge or final chambers");
            var starts = events.Where(e => (string)e["event"] == "start").ToArray();
            var hits = events.Where(e => (string)e["event"] == "weapon").ToArray();
            var paid = events.Where(e => (string)e["event"] == "paid").ToArray();
            if (starts.Length != 1 || hits.Length != 1 || paid.Length != 1)
            {
                Expect(false, label + ": expected one start, one weapon rule and one payment");
                yield break;
            }
            var hit = hits[0];
            string hand = both ? "main" : "off";
            Expect((string)starts[0]["hand"] == hand && (string)hit["hand"] == hand && (string)hit["weapon"] == (string)row[hand] &&
                (bool)hit["currentCommand"] && (bool)hit["bonusRuleMatches"] && (bool)hit["bonusWeaponMatches"] &&
                (bool)hit["matchesOrder"] && (bool)hit["full"] && (int)hit["number"] == 0 && (int)hit["iterativePenalty"] == 0 &&
                (long)starts[0]["ticks"] < (long)hit["ticks"] && (long)paid[0]["ticks"] == (long)hit["ticks"] &&
                (bool)paid[0]["acted"] && Close((double)paid[0]["cooldown"] + (double)paid[0]["elapsed"], 6, 0.01),
                label + ": wrong weapon, sequence or action cost");
            int dual = mixed || both ? 0 : -4;
            if (release)
                Expect(row["endField"] != null && row["released"] != null && (long)starts[0]["ticks"] < (long)row["endField"] &&
                    (long)row["endField"] <= (long)row["released"] && (long)row["released"] < (long)hit["ticks"],
                    label + ": release must fall between animation and roll");
            bool heldAtRoll = held && !release;
            // These fixtures have +12 with a single free weapon. The hold also costs a ranged attack two points of Dexterity bonus.
            Expect((int)hit["additional"] == (heldAtRoll ? -2 : 0) && hit["sources"].Where(s => (bool)s["dual"]).Sum(s => (int)s["value"]) == dual &&
                (int)hit["attackBonus"] == 12 + dual - (heldAtRoll ? (mixed ? 2 : 4) : 0) &&
                (mixed || ((int)hit["dexterity"] == (heldAtRoll ? 14 : 18) && (int)hit["dexterityBonus"] == (heldAtRoll ? 2 : 4) &&
                    (int)hit["natural"] == 10 && (bool)hit["nonMisfire"])), label + ": incorrect attack roll or modifiers");
        }

        private IEnumerable<object> StrikeOrder(TentacleStage stage, UnitEntityData main, JObject rows, string loadout, string when,
            AmmunitionScope supplies = null)
        {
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
                // For paired weapons, catch the off hand during its wind-up. For the greatsword catch the first stroke.
                int index = when == "between" || loadout == "pair" || loadout == "pistols" ? 1 : 0;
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
            if (label == "pistols-between")
            {
                Expect(hold != null && ReferenceEquals(hold, OnUnit(main, stage.Held)), label + ": hold lost before the next order");
                row["hold"] = hold == null ? 0 : RuntimeHelpers.GetHashCode(hold);
                foreach (object wait in FreshStrike(stage, main, "empty-held", supplies, attack)) yield return wait;
            }
            foreach (var field in stage.Fields) field.ForceEnd();
            yield return Running(label + " cleanup", () => stage.Fields.Length == 0 && OnUnit(main, stage.Held) == null, 12);
        }

        private void CheckStrikes(string label, string loadout, string when, JToken[] events, JArray control)
        {
            var starts = events.Where(e => (string)e["event"] == "start").ToArray();
            var hits = events.Where(e => (string)e["event"] == "weapon").ToArray();
            var paid = events.Where(e => (string)e["event"] == "paid").ToArray();
            var grab = events.Where(e => (string)e["event"] == "grab" && (bool)e["applied"]).ToArray();
            bool pair = loadout == "pair", pistols = loadout == "pistols", free = when == "free", windup = when == "windup";
            string expected = pair && (free || windup) ? "main,off,main" : !free && loadout == "greatsword" ? "main" : "main,main";
            if (pistols)
            {
                expected = free ? "main,off,main,off" : windup ? "main,off" : "main";
                CheckPistols(label, events, starts, hits, free, windup);
            }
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
            int committed = windup && (pair || pistols) ? 2 : 1;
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
                // A pistol also loses two points of ranged accuracy from the hold's -4 Dexterity.
                int ranged = pistols && held ? -2 : 0;
                if (pistols)
                    Expect((int)hit["dexterity"] == (int)original["dexterity"] + 2 * ranged &&
                        (int)hit["dexterityBonus"] == (int)original["dexterityBonus"] + ranged,
                        label + ": incorrect Dexterity for the shot");
                Expect((string)hit["weapon"] == (string)original["weapon"] && (int)hit["iterativePenalty"] == (int)original["iterativePenalty"] &&
                    (int)hit["additional"] == (int)original["additional"] - (held ? 2 : 0) &&
                    hit["sources"].Where(s => (bool)s["dual"]).Sum(s => (int)s["value"]) == dual &&
                    (int)hit["attackBonus"] == (int)original["attackBonus"] - (held ? 2 : 0) + ranged + dual - originalDual,
                    label + ": incorrect attack modifiers for strike " + hit["number"]);
            }
            if (pair && !windup)
                Expect(starts.Length == 2 && (double)starts[1]["elapsed"] >= 4, label + ": skipped hand advanced the primary attack");
        }

        private void CheckPistols(string label, JToken[] events, JToken[] starts, JToken[] hits, bool free, bool windup)
        {
            Expect(starts.Length > 0 && string.Join(",", starts[0]["hands"].Values<string>()) == "main,off,main,off" &&
                (int)starts[0]["mainRounds"] == 1 && (int)starts[0]["offRounds"] == 1 && (int)starts[0]["cartridges"] == 2 &&
                events.All(e => (bool)e["samePistols"] && (long)e["emptyClicks"] == 0),
                label + ": expected four planned slots with both pistols loaded and two paper cartridges");
            Expect(hits.Length > 0 && hits.Select((hit, i) => (int)hit["index"] == i && (int)hit["number"] == i &&
                (int)hit["intoCombat"] == 0 && (bool)hit["nonMisfire"] && (int)hit["natural"] == 10 && (long)hit["discharges"] == i + 1).All(ok => ok),
                label + ": weapon rule, roll or discharge changed");
            JToken end = events.Last();
            Expect((long)end["discharges"] == (free ? 4 : windup ? 2 : 1) && (int)end["mainRounds"] == 0 &&
                (int)end["offRounds"] == (free || windup ? 0 : 1) && (long)end["reloads"] == (free ? 2 : 0) &&
                (int)end["cartridges"] == (free ? 0 : 2), label + ": chamber or reload accounting failed");
            if (!free && !windup)
            {
                Expect(events.Any(e => (string)e["event"] == "waiting" && (int)e["index"] == 2 && (bool)e["held"]) &&
                    events.Any(e => (string)e["event"] == "skip" && (int)e["skippedIndex"] == 2 && (bool)e["held"] &&
                        (int)e["mainRounds"] == 0 && (int)e["offRounds"] == 1),
                    label + ": missed the empty primary with a loaded off hand");
                Expect(events.All(e => (int)e["offRounds"] == 1), label + ": the off-hand round did not stay loaded");
            }
        }
    }
}
