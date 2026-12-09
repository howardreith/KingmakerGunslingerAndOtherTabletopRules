using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, Sprint 2: Up Close and Deadly delivered when its shot resolves and the shot's killing
    /// blow judged once over the weapon damage and the deed packet. Every case uses the game's own attack command with a
    /// requested natural roll against a fresh, levelled hostile, and records the shooter and target identity, target level
    /// and shooter level, the pre-shot hit points and eligibility, the firing item and hand, hit/graze/critical, every
    /// damage packet on the target in order with the hit points before and after it, the product's delivery and grit
    /// lines, and grit before arming, after the charge and after any award (with the maximum).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FighterForTargets = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const string RogueSneakAttack = "9b9eac6709e1c084cb18c3a366e0ec87";

        private sealed class PacketTape : IGlobalRulebookHandler<RuleDealDamage>
        {
            internal UnitEntityData Target;
            internal readonly JArray Packets = new JArray();
            private int _hpBefore;

            public void OnEventAboutToTrigger(RuleDealDamage evt)
            {
                if (evt.Target == Target) _hpBefore = Target.HPLeft;
            }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt.Target != Target) return;
                var values = evt.ResultDamage ?? new List<DamageValue>();
                Packets.Add(new JObject
                {
                    ["order"] = Packets.Count + 1,
                    ["source"] = evt.DamageBundle != null && evt.DamageBundle.Weapon != null ? "weapon:" + evt.DamageBundle.Weapon.Name :
                        evt.Reason != null && evt.Reason.Fact != null ? "reason:" + evt.Reason.Name : "other",
                    ["fromAttackRoll"] = evt.AttackRoll != null,
                    ["components"] = new JArray(values.Select(v => new JObject
                    {
                        ["dice"] = v.Source.Dice.Rolls + "d" + (int)v.Source.Dice.Dice, ["bonus"] = v.Source.Bonus,
                        ["precision"] = v.Source.Precision, ["sneak"] = v.Source.Sneak, ["half"] = v.Source.Half,
                        ["rolled"] = v.RolledValue, ["value"] = v.ValueWithoutReduction, ["final"] = v.FinalValue
                    })),
                    ["applied"] = evt.Damage, ["hpBefore"] = _hpBefore, ["hpAfter"] = Target.HPLeft,
                    ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2)
                });
            }
        }

        private IEnumerator<object> PistoleroUpCloseLethal()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff armed = Blueprint<BlueprintBuff>("buff");
            BlueprintArchetype archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(armed);
            observer.ArmedState = armed;
            Game.Instance.IsPaused = true;
            Vector3 from, to;
            if (!ClearLine(3.0, true, out from, out to) && !ClearLine(3.0, false, out from, out to))
                throw new InvalidOperationException("no straight walkable line of 3 m was found near the main character");
            var cases = new JObject();
            Record["upCloseLethal"] = cases;
            var silenced = SilenceOthers();
            try
            {
                // Level-5 Pistolero (2d6 deed). Eligible targets are level 3 (3 x 2 >= 5).
                foreach (object w in Round2Step("weaponKills", cases, () => LethalCase("weaponKills", cases, from, to, ability, armed, archetype,
                    5, 3, arm: true, natural: 15, miss: false, hitPoints: 1))) yield return w;
                foreach (object w in Round2Step("deedCrosses", cases, () => LethalCase("deedCrosses", cases, from, to, ability, armed, archetype,
                    5, 3, arm: true, natural: 15, miss: false, hitPoints: 400, leaveAfterWeapon: 1))) yield return w;
                for (int attempt = 1; attempt <= 6; attempt++)
                {
                    string key = "grazeKills-" + attempt;
                    foreach (object w in Round2Step(key, cases, () => LethalCase(key, cases, from, to, ability, armed, archetype,
                        5, 3, arm: true, natural: 10, miss: true, hitPoints: 1))) yield return w;
                    var row = cases[key] as JObject;
                    var roll = row == null ? null : row.SelectToken("deedRoll") as JValue;
                    if (roll != null && roll.Type == JTokenType.Integer && ((int)roll) % 2 == 1) { cases["grazeOddRollAttempt"] = attempt; break; }
                }
                foreach (object w in Round2Step("unarmedWeaponKills", cases, () => LethalCase("unarmedWeaponKills", cases, from, to, ability, armed,
                    archetype, 5, 3, arm: false, natural: 15, miss: false, hitPoints: 1))) yield return w;
                foreach (object w in Round2Step("survivorHit", cases, () => LethalCase("survivorHit", cases, from, to, ability, armed, archetype,
                    5, 3, arm: true, natural: 15, miss: false, hitPoints: 400))) yield return w;
                foreach (object w in Round2Step("helplessKill", cases, () => LethalCase("helplessKill", cases, from, to, ability, armed, archetype,
                    5, 3, arm: true, natural: 15, miss: false, hitPoints: 1, helpless: true))) yield return w;
                foreach (object w in Round2Step("belowThresholdKill", cases, () => LethalCase("belowThresholdKill", cases, from, to, ability, armed,
                    archetype, 5, 1, arm: true, natural: 15, miss: false, hitPoints: 1))) yield return w;
                foreach (object w in Round2Step("fullPoolKill", cases, () => LethalCase("fullPoolKill", cases, from, to, ability, armed, archetype,
                    5, 3, arm: false, natural: 15, miss: false, hitPoints: 1, fullPool: true))) yield return w;
                foreach (object w in Round2Step("sneakAttackHit", cases, () => LethalCase("sneakAttackHit", cases, from, to, ability, armed,
                    archetype, 5, 3, arm: true, natural: 15, miss: false, hitPoints: 400, helpless: true, sneak: true))) yield return w;
                foreach (object w in Round2Step("criticalKill", cases, () => LethalCase("criticalKill", cases, from, to, ability, armed, archetype,
                    5, 3, arm: true, natural: 20, miss: false, hitPoints: 1))) yield return w;
                foreach (object w in Round2Step("dualOffHandKill", cases, () => LethalCase("dualOffHandKill", cases, from, to, ability, armed,
                    archetype, 5, 3, arm: true, natural: 15, miss: false, hitPoints: 1, dual: true))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> LethalCase(string name, JObject cases, Vector3 from, Vector3 to, BlueprintAbility ability,
            BlueprintBuff armed, BlueprintArchetype archetype, int shooterLevel, int targetLevel, bool arm, int natural, bool miss,
            int hitPoints, int? leaveAfterWeapon = null, bool helpless = false, bool fullPool = false, bool sneak = false, bool dual = false)
        {
            var row = new JObject();
            cases[name] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("Lethal" + name, from, shooterLevel, 16, archetype);
            UnitEntityData hostile = SpawnHostile(actor, to);
            Level(hostile, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterForTargets), null, targetLevel);
            hostile.Descriptor.State.AddCondition(UnitCondition.CantMove);
            hostile.Descriptor.State.Immortality.Release();
            foreach (UnitEntityData unit in new[] { actor, hostile }) unit.IsBrainActive = false;
            // A legitimate display name that the log's wording rules would refuse as authored text: both the shooter and
            // the target of the first case are called Trace, and both new lines must still reach the combat log.
            if (name == "weaponKills") foreach (UnitEntityData unit in new[] { actor, hostile }) unit.Descriptor.CustomName = "Trace";
            row["names"] = new JObject { ["actor"] = actor.CharacterName, ["target"] = hostile.CharacterName };
            const string combatLog = "KingmakerGunslinger.Diagnostics.NativeCombatLog";
            long publishedBefore = Convert.ToInt64(ProductStatic(combatLog, "Published")), faultsBefore = Convert.ToInt64(ProductStatic(combatLog, "Faults"));
            int maxHp = hostile.Descriptor.Stats.HitPoints.ModifiedValue;
            hostile.Descriptor.Stats.HitPoints.AddModifier(hitPoints - maxHp, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            if (helpless) hostile.Descriptor.State.AddCondition(UnitCondition.Paralyzed);
            if (sneak) actor.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(RogueSneakAttack));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            var deflection = miss ? hostile.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Deflection) : null;
            ItemEntityWeapon main = Equip(actor, Firearm("Pistol"));
            ItemEntityWeapon off = null;
            if (dual)
            {
                off = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(off);
                SetRounds(main, false);
            }
            observer.Shooters.Add(actor);
            observer.Units.Add(hostile);
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            int gritMax = grit.GetMaxAmount(actor.Descriptor);
            int start = fullPool ? gritMax : Math.Max(1, gritMax - 2);
            int current = Grit(actor);
            if (current > start) actor.Descriptor.Resources.Spend(grit, current - start);
            var tape = new PacketTape { Target = hostile };
            IDisposable subscription = EventBus.Subscribe(tape);
            var log = new ProductLogTap("[up-close-and-deadly]", "[grit][recovery.immediate]", "[grit][killing-blow");
            try
            {
                Fight(actor, hostile);
                yield return GameSeconds(0.3);
                row["shooter"] = new JObject
                {
                    ["name"] = actor.CharacterName, ["id"] = actor.UniqueId, ["characterLevel"] = actor.Descriptor.Progression.CharacterLevel,
                    ["gunslingerLevel"] = actor.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class")),
                    ["archetype"] = archetype.name, ["sneakAttack"] = sneak
                };
                row["target"] = new JObject
                {
                    ["name"] = hostile.CharacterName, ["id"] = hostile.UniqueId, ["hitDice"] = hostile.Descriptor.Progression.CharacterLevel,
                    ["maxHitPoints"] = hostile.Descriptor.Stats.HitPoints.ModifiedValue, ["helpless"] = hostile.Descriptor.State.IsHelpless,
                    ["inCombat"] = hostile.IsInCombat
                };
                row["eligibleBeforeShot"] = !hostile.Descriptor.State.IsHelpless && hostile.IsInCombat &&
                    hostile.Descriptor.Progression.CharacterLevel * 2 >= actor.Descriptor.Progression.CharacterLevel;
                row["gritMax"] = gritMax;
                row["gritBeforeArming"] = Grit(actor);
                if (arm)
                {
                    var arming = new JObject();
                    row["arming"] = arming;
                    foreach (object w in Arm(actor, ability, armed, arming)) yield return w;
                }
                row["gritBeforeShot"] = Grit(actor);
                ItemEntityWeapon firing = dual ? off : main;
                row["firingItem"] = firing.Blueprint.name;
                row["firingHand"] = dual ? "off" : "main";
                if (leaveAfterWeapon.HasValue)
                {
                    // Induced: after the weapon packet lands, the target is left exactly at this many hit points, so only
                    // the deed packet that follows can take it to 0 (the deed-crossing case under the repaired order).
                    int keep = leaveAfterWeapon.Value;
                    var leave = new OnTargetDamaged { Target = hostile, Then = () => hostile.Descriptor.Damage = Math.Max(0, hostile.MaxHP - keep) };
                    IDisposable leaveSubscription = EventBus.Subscribe(leave);
                    row["induced"] = "after the weapon packet the target was set to " + keep + " hit point(s)";
                    var shot = new JObject();
                    row["shot"] = shot;
                    try { foreach (object w in ShootKeepingDamage(actor, hostile, firing, natural, shot, hitPoints)) yield return w; }
                    finally { leaveSubscription.Dispose(); }
                }
                else
                {
                    var shot = new JObject();
                    row["shot"] = shot;
                    foreach (object w in ShootKeepingDamage(actor, hostile, firing, natural, shot, hitPoints)) yield return w;
                }
                yield return GameSeconds(1.2);
                row["packets"] = tape.Packets;
                JObject deedComponent = tape.Packets.OfType<JObject>().Where(p => ((string)p["source"]).StartsWith("reason:"))
                    .SelectMany(p => p["components"]).OfType<JObject>().FirstOrDefault();
                if (deedComponent != null) row["deedRoll"] = deedComponent["rolled"];
                row["targetAfter"] = new JObject { ["hitPoints"] = hostile.HPLeft, ["dead"] = hostile.Descriptor.State.IsDead,
                    ["conscious"] = hostile.Descriptor.State.IsConscious };
                row["gritAfter"] = Grit(actor);
                row["productLog"] = log.Lines;
                row["combatLogPublished"] = Convert.ToInt64(ProductStatic(combatLog, "Published")) - publishedBefore;
                row["combatLogFaults"] = Convert.ToInt64(ProductStatic(combatLog, "Faults")) - faultsBefore;
                row["combatLogLast"] = Convert.ToString(ProductStatic("KingmakerGunslinger.Diagnostics.NativeCombatLog", "LastMessage"),
                    CultureInfo.InvariantCulture);
                row["awards"] = log.Lines.Count(l => ((string)l).Contains("[recovery.immediate]") && ((string)l).Contains("callback=KillingBlow"));
                if (name == "weaponKills" || name == "grazeKills-1" || name == "dualOffHandKill")
                    foreach (object w in CaptureNamed(new JArray(), "pistolero-up-close-" + name)) yield return w;
            }
            finally
            {
                log.Dispose();
                subscription.Dispose();
                if (deflection != null) deflection.Remove();
                observer.Shooters.Remove(actor);
                actor.Commands.InterruptAll(true);
            }
            foreach (UnitEntityData unit in new[] { hostile, actor })
            {
                observer.Units.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>Shoot, but with the target's hit points as this case set them (Shoot restores full health first).</summary>
        private IEnumerable<object> ShootKeepingDamage(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, int natural,
            JObject record, int hitPoints)
        {
            IEnumerator<object> inner = Shoot(shooter, target, weapon, natural, record).GetEnumerator();
            bool first = true;
            while (inner.MoveNext())
            {
                if (first)
                {
                    first = false;
                    record["hpBeforeShot"] = target.HPLeft;
                    record["hpSetTo"] = hitPoints;
                }
                yield return inner.Current;
            }
        }

        private sealed class OnTargetDamaged : IGlobalRulebookHandler<RuleDealDamage>
        {
            internal UnitEntityData Target;
            internal Action Then;
            private bool _done;
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (_done || evt.Target != Target || evt.AttackRoll == null) return;
                _done = true;
                Then();
            }
        }
    }
}
