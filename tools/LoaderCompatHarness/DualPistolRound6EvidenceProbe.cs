using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Common;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Round-4 evidence for R1-F11, R1-F12, R1-F16 and R1-F17, natively.
    /// R1-F11: native animal-intelligence targets (standard bear, a native wolf) and a native goblin control receive the
    /// Gun Twirling feint check. The round-3 fixture's animal command was interrupted before it started: the engine's
    /// UnitActionController.TickCommand interrupts any command whose enemy target is in stealth for the executor's group,
    /// and native ambush animals can spawn in stealth. Each native target's stealth/untargetable state is recorded as
    /// spawned, then it is brought out of stealth (UnitEntityData.ForceExitStealth) and a per-frame command trace is kept.
    /// R1-F16: haste, a Speed weapon, both and neither (native RuleCalculateAttacksCount fields, the planned list and the
    /// actual rolls, with free reloads so the dual plan keeps every slot); Manyshot with a longbow versus pistols
    /// (projectiles and damage rules per attack). Turn-based move-then-attack is a separate routine (dualPistolRound6TurnMove).
    /// R1-F17: touch AC per firing item including off-hand rolls, Precise Shot in isolation when shooting into melee,
    /// Dazzling Display performed by a pistol-focused character, and the revolver equipment gate through the native UI
    /// insert helper (UIUtilityItem.TryInsertItemTo, which applies CanInsertItem/CanRemoveItem).
    /// The Call of the Wild routine (dualPistolRound6Feint) covers R1-F12: two performers' independent consumption and
    /// expiry, Improved Feint's action economy without any cooldown bypass, and Greater Feint's later affected attack.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CotwImprovedFeint = "c83ab6231c1b43eb8edb05835aa7789b";
        private const string CotwGreaterFeint = "7a5c5d9cfe254079816b9731186c8808";
        private const string CotwRangedFeint = "71abadf0e9824858ad2a5ca5728483a3";
        private const string CotwGreaterFeintBuff = "3cd99aa7f380453bbfe7f97e9db747d8";

        private sealed class R6Rules : IGlobalRulebookHandler<RuleSkillCheck>, IGlobalRulebookHandler<RuleAttackWithWeapon>,
            IGlobalRulebookHandler<RuleDealDamage>
        {
            internal readonly HashSet<UnitEntityData> Actors = new HashSet<UnitEntityData>();
            internal readonly List<RuleSkillCheck> Checks = new List<RuleSkillCheck>();
            internal readonly List<RuleAttackWithWeapon> Attacks = new List<RuleAttackWithWeapon>();
            internal readonly List<RuleDealDamage> Damage = new List<RuleDealDamage>();
            public void OnEventAboutToTrigger(RuleSkillCheck evt) { }
            public void OnEventDidTrigger(RuleSkillCheck evt) { if (evt != null && Actors.Contains(evt.Initiator)) Checks.Add(evt); }
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt) { if (evt != null && Actors.Contains(evt.Initiator)) Attacks.Add(evt); }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt) { if (evt != null && evt.Initiator != null && Actors.Contains(evt.Initiator)) Damage.Add(evt); }
        }

        private R6Rules r6;

        // ======================================================================== gunslinger-only session

        private IEnumerator<object> DualPistolRound6Evidence()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round6Evidence"] = rows;
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                foreach (object w in Round2Step("hasteSpeed", rows, () => R6HasteSpeed(from, to, rows))) yield return w;
                foreach (object w in Round2Step("manyshot", rows, () => R6Manyshot(from, to, rows))) yield return w;
                foreach (object w in Round2Step("touchPerItem", rows, () => R6Touch(from, to, rows))) yield return w;
                foreach (object w in Round2Step("preciseShot", rows, () => R6PreciseShot(from, to, rows))) yield return w;
                foreach (object w in Round2Step("dazzlingDisplay", rows, () => R6Dazzling(from, to, rows, "dazzlingDisplay"))) yield return w;
                foreach (object w in Round2Step("revolverGate", rows, () => R6RevolverGate(from, rows))) yield return w;
                // Last: the native-unit feint targets (an earlier run lost party combat after a native animal case).
                foreach (object w in Round2Step("goblinFeint", rows, () => R6NativeFeint(from, to, rows, "goblinFeint", R6Goblin))) yield return w;
                foreach (object w in Round2Step("bearFeint", rows, () => R6NativeFeint(from, to, rows, "bearFeint", R6Bear))) yield return w;
                foreach (object w in Round2Step("wolfFeint", rows, () => R6NativeFeint(from, to, rows, "wolfFeint", R6Wolf))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        private static bool R6NotSummon(BlueprintUnit b)
        {
            return b.name.IndexOf("Summon", StringComparison.OrdinalIgnoreCase) < 0 &&
                b.name.IndexOf("Companion", StringComparison.OrdinalIgnoreCase) < 0 &&
                b.name.IndexOf("Pet", StringComparison.Ordinal) < 0 &&
                b.name.IndexOf("Cutscene", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool R6Goblin(BlueprintUnit b) => b.Type != null && b.Type.name == "Goblin" && R6NotSummon(b);
        private static bool R6Bear(BlueprintUnit b) => b.Type != null && b.Type.name == "Bear" && R6NotSummon(b);
        private static bool R6Wolf(BlueprintUnit b) => b.Type != null && (b.Type.name == "Wolf" || b.Type.name == "DireWolf" || b.Type.name == "Worg") &&
            R6NotSummon(b);

        // ---- R1-F11: native feint targets ----

        private IEnumerable<object> R6NativeFeint(Vector3 from, Vector3 to, JObject rows, string key, Func<BlueprintUnit, bool> match)
        {
            var row = new JObject();
            rows[key] = row;
            row["fixture"] = "a disposable hostile copy of the first matching native unit (its stats, type and facts kept), its brain off and CantMove; " +
                "the performer is a level-1 Gunslinger with Dazzling Display, Weapon Focus (pistol), Gun Twirling and +200 Persuasion (the Bluff check " +
                "passes; the DC is what is under test). The target is brought out of stealth before the attempt (its spawned state is recorded). " +
                "The command is issued without any cooldown bypass.";
            Game.Instance.IsPaused = true;
            Vector3 dir = (to - from).normalized;
            UnitEntityData actor = FeintPerformer("R6FeintPerformer", from);
            r6.Actors.Add(actor);
            string typeFact = key.StartsWith("goblin", StringComparison.Ordinal) ? null : "AnimalType";
            foreach (object w in NativeHostile(actor, from + dir * 4f, match, row, "target", typeFact, true)) yield return w;
            UnitEntityData target = nativeHostileResult;
            if (target == null)
            {
                findings.Add(key + ": no matching native unit");
                RemoveWitness(actor); spawned.Remove(actor); observer.Units.Remove(actor);
                yield break;
            }
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            row["spawnedInStealth"] = target.Descriptor.State.IsInStealth;
            row["spawnedInStealthForPerformerGroup"] = actor.Group != null && target.InStealthFor(actor.Group);
            row["spawnedUntargetable"] = (bool)target.Descriptor.State.IsUntargetable;
            row["targetFactNames"] = new JArray(target.Descriptor.Progression.Features.Enumerable.Select(f => f.Blueprint.name).Take(40));
            target.ForceExitStealth();
            row["inStealthAfterExit"] = target.Descriptor.State.IsInStealth;
            Fight(actor, target);
            yield return GameSeconds(0.3);
            row["inStealthForPerformerGroupBeforeAttempt"] = actor.Group != null && target.InStealthFor(actor.Group);
            row["targetIntelligence"] = target.Descriptor.Stats.Intelligence.ModifiedValue;
            row["targetBab"] = target.Descriptor.Stats.BaseAttackBonus.ModifiedValue;
            row["targetWisdomBonus"] = target.Descriptor.Stats.Wisdom.Bonus;
            row["targetPerception"] = target.Descriptor.Stats.SkillPerception.ModifiedValue;
            row["targetPerceptionTrained"] = target.Descriptor.Stats.SkillPerception.BaseValue > 0;
            object humanoid = Product("KingmakerGunslinger.GritFeats.GunTwirlingFeintLogic").GetMethod("IsHumanoid", Any).Invoke(null, new object[] { target });
            object mindless = Product("KingmakerGunslinger.GritFeats.FeintCreatureMind").GetMethod("IsMindless", Any).Invoke(null, new object[] { target });
            row["productHumanoid"] = (bool)humanoid;
            row["productMindless"] = (bool)mindless;
            object policyDc = Product("KingmakerGunslinger.GritFeats.GritFeatPolicy").GetMethod("FeintDifficulty", Any).Invoke(null, new object[]
            {
                target.Descriptor.Stats.BaseAttackBonus.ModifiedValue, target.Descriptor.Stats.Wisdom.Bonus,
                target.Descriptor.Stats.SkillPerception.ModifiedValue, target.Descriptor.Stats.SkillPerception.BaseValue > 0,
                target.Descriptor.Stats.Intelligence.ModifiedValue, (bool)humanoid, (bool)mindless
            });
            row["policyDc"] = policyDc == null ? null : (JToken)(int)policyDc;
            int baseDc = 10 + target.Descriptor.Stats.BaseAttackBonus.ModifiedValue + target.Descriptor.Stats.Wisdom.Bonus;
            if (target.Descriptor.Stats.SkillPerception.BaseValue > 0) baseDc = Math.Max(baseDc, 10 + target.Descriptor.Stats.SkillPerception.ModifiedValue);
            row["dcWithoutTypeAdjustment"] = baseDc;
            foreach (object w in R6FeintAttempt(actor, target, row, true)) yield return w;
            if (row["bluffDc"] != null && row["bluffDc"].Type != JTokenType.Null)
                row["typeAdjustmentApplied"] = (int)row["bluffDc"] - baseDc;
            r6.Actors.Remove(actor);
            ReleaseWitness(actor, target);
        }

        /// <summary>
        /// One Gun Twirling feint without a cooldown bypass: the performer's own cooldowns must already allow it. Records
        /// the command, its type, the Bluff check, grit, cooldowns charged and the target's effects by this performer.
        /// With <paramref name="trace"/>, every change of the command and combat state until it ends is kept.
        /// </summary>
        private IEnumerable<object> R6FeintAttempt(UnitEntityData actor, UnitEntityData target, JObject row, bool trace)
        {
            var ability = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GunTwirlingFeintAbility);
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
            Ability fact = actor.Descriptor.Abilities.GetAbility(ability);
            var data = new AbilityData(fact);
            row["distanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
            row["canTarget"] = data.CanTarget(new TargetWrapper(target));
            actor.CombatState.Cooldown.Initiative = 0f;
            yield return Until("feint performer able to act", () => actor.CombatState.CanActInCombat, 10);
            row["cooldownsBefore"] = R6Cooldowns(actor);
            row["availableBeforeUse"] = data.IsAvailable;
            row["gritBefore"] = GritOf(actor);
            int checks = r6.Checks.Count;
            var use = new UnitUseAbility(data, new TargetWrapper(target));
            row["commandType"] = use.Type.ToString();
            actor.Commands.Run(use);
            var states = new JArray();
            string last = null;
            double started = Now();
            yield return Until("feint attempt", () =>
            {
                if (trace)
                {
                    string now = "started=" + use.IsStarted + ";acted=" + use.IsActed + ";finished=" + use.IsFinished + ";result=" + use.Result +
                        ";enoughClose=" + use.IsUnitEnoughClose + ";approach=" + use.ShouldUnitApproach +
                        ";performerInCombat=" + actor.IsInCombat + ";targetInCombat=" + target.IsInCombat + ";party=" + Game.Instance.Player.IsInCombat +
                        ";targetStealth=" + (actor.Group != null && target.InStealthFor(actor.Group)) + ";targetInState=" + target.IsInState +
                        ";canAct=" + actor.CombatState.CanActInCombat;
                    if (now != last && states.Count < 40) { states.Add(Math.Round(Now() - started, 2) + ":" + now); last = now; }
                }
                return use.IsFinished || Now() > started + 10;
            }, 40);
            yield return GameSeconds(0.3);
            if (trace) row["commandTrace"] = states;
            row["command"] = use.Result.ToString();
            row["commandStarted"] = use.IsStarted;
            row["commandActed"] = use.IsActed;
            row["cooldownsAfter"] = R6Cooldowns(actor);
            row["gritAfter"] = GritOf(actor);
            row["gritSpent"] = (int)row["gritBefore"] - GritOf(actor);
            RuleSkillCheck check = r6.Checks.Skip(checks).LastOrDefault(c => c.StatType == StatType.CheckBluff);
            row["bluffChecks"] = r6.Checks.Skip(checks).Count(c => c.StatType == StatType.CheckBluff);
            row["bluffDc"] = check == null ? (JToken)null : check.DC;
            row["bluffPassed"] = check == null ? (JToken)null : check.IsPassed;
            row["feintEffectsByPerformer"] = target.Descriptor.Buffs.RawFacts.Count(b => b.Blueprint == buff && b.MaybeContext != null && b.MaybeContext.MaybeCaster == actor);
            Buff own = target.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => b.Blueprint == buff && b.MaybeContext != null && b.MaybeContext.MaybeCaster == actor);
            row["feintEffectSecondsLeft"] = own == null ? null : TimeLeft(own);
        }

        private static JObject R6Cooldowns(UnitEntityData unit)
        {
            var c = unit.CombatState.Cooldown;
            return new JObject
            {
                ["standard"] = Math.Round(c.StandardAction, 2), ["move"] = Math.Round(c.MoveAction, 2), ["swift"] = Math.Round(c.SwiftAction, 2)
            };
        }

        // ---- R1-F16: haste and Speed ----

        private static JObject R6AttackCounts(UnitEntityData actor)
        {
            var rule = Rulebook.Trigger(new RuleCalculateAttacksCount(actor));
            Func<RuleCalculateAttacksCount.AttacksCount, JObject> side = a => new JObject
            {
                ["additional"] = a.AdditionalAttacks, ["haste"] = a.HasteAttacks, ["main"] = a.MainAttacks, ["penalized"] = a.PenalizedAttacks,
                ["total"] = a.MainAttacks + a.PenalizedAttacks
            };
            return new JObject { ["primary"] = side(rule.PrimaryHand), ["secondary"] = side(rule.SecondaryHand),
                ["total"] = rule.PrimaryHand.MainAttacks + rule.PrimaryHand.PenalizedAttacks + rule.SecondaryHand.MainAttacks + rule.SecondaryHand.PenalizedAttacks };
        }

        private IEnumerable<object> R6HasteSpeed(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["hasteSpeed"] = row;
            row["fixture"] = "synthetic level-1 Gunslinger, two pistols, Rapid Reload (pistol), paper mode and Reload Firearm auto-use with 20 paper " +
                "cartridges so every planned slot has a free reload and the dual plan keeps it; the Speed enchantment is on the main-hand pistol; " +
                "each full attack starts with cleared standard and move cooldowns (a fresh round; action economy is not under test here).";
            Game.Instance.IsPaused = true;
            var speed = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().FirstOrDefault(e => e != null && e.name == "Speed");
            var haste = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff);
            row["speedEnchantment"] = speed == null ? null : speed.name;
            row["hasteBuff"] = haste == null ? null : haste.name;
            UnitEntityData actor = DualWitness("R6HasteSpeed", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            AddFeat(actor, RapidReloadPistolChoice);
            PaperMode(actor, true);
            AutoUseReload(actor);
            // A legal loading hand with two pistols (Gun Twirling's free holster, Quick Draw's free draw).
            HandlingFeats(actor);
            var ammunition = new AmmunitionScope();
            try
            {
                ammunition.Exactly(0, 0, 20);
                foreach (string config in new[] { "neither", "haste", "hastePlusSpeed", "speedOnly" })
                {
                    var c = new JObject();
                    row[config] = c;
                    bool wantHaste = config == "haste" || config == "hastePlusSpeed";
                    bool wantSpeed = config == "hastePlusSpeed" || config == "speedOnly";
                    foreach (var b in actor.Descriptor.Buffs.RawFacts.Where(b => b.Blueprint == haste).ToArray()) actor.Descriptor.RemoveFact(b);
                    foreach (var e in primary.Enchantments.Where(e => e.Blueprint == speed).ToArray()) primary.RemoveEnchantment(e);
                    if (wantHaste && haste != null) actor.Descriptor.AddBuff(haste, actor, TimeSpan.FromMinutes(1));
                    if (wantSpeed && speed != null) primary.AddEnchantment(speed, null, null);
                    c["hasHaste"] = actor.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == haste);
                    c["primaryHasSpeed"] = primary.Enchantments.Any(e => e.Blueprint == speed);
                    c["nativeAttackCounts"] = R6AttackCounts(actor);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    foreach (object w in FullAttackRecorded(actor, target, c)) yield return w;
                    c["attackRollCount"] = ((JArray)c["attackRolls"]).Count;
                    yield return GameSeconds(0.5);
                }
                foreach (var b in actor.Descriptor.Buffs.RawFacts.Where(b => b.Blueprint == haste).ToArray()) actor.Descriptor.RemoveFact(b);
            }
            finally { ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        // ---- R1-F16: Manyshot ----

        private JArray R6AttackRules(UnitEntityData actor, int attacksBefore, int damageBefore)
        {
            var result = new JArray();
            List<RuleDealDamage> damage = r6.Damage.Skip(damageBefore).ToList();
            foreach (RuleAttackWithWeapon attack in r6.Attacks.Skip(attacksBefore).Where(a => a.Initiator == actor))
            {
                List<RuleDealDamage> mine = damage.Where(d => d.AttackRoll != null && ReferenceEquals(d.AttackRoll, attack.AttackRoll)).ToList();
                result.Add(new JObject
                {
                    ["weapon"] = attack.Weapon == null ? null : attack.Weapon.Blueprint.name,
                    ["hand"] = Hand(actor, attack.Weapon),
                    ["fighterGroup"] = attack.Weapon == null ? null : attack.Weapon.Blueprint.Type.FighterGroup.ToString(),
                    ["isFirstAttack"] = attack.IsFirstAttack, ["isFullAttack"] = attack.IsFullAttack,
                    ["hit"] = attack.AttackRoll != null && attack.AttackRoll.IsHit,
                    ["damageRules"] = mine.Count,
                    ["distinctProjectilesOnDamage"] = mine.Where(d => d.Projectile != null).Select(d => d.Projectile).Distinct().Count(),
                    ["damageAmounts"] = new JArray(mine.Select(d => d.Damage))
                });
            }
            return result;
        }

        private IEnumerable<object> R6Manyshot(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["manyshot"] = row;
            row["fixture"] = "synthetic level-6 Gunslinger (BAB 6) with the native Manyshot feature added directly; +100 attack bonus so every attack " +
                "hits and launches its damage-carrying projectile; a full attack with two loaded pistols (free reloads available), then with a native longbow.";
            Game.Instance.IsPaused = true;
            var manyshot = ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(f => f != null && f.name == "Manyshot");
            row["manyshotFeature"] = manyshot == null ? null : manyshot.name;
            UnitEntityData actor = DualWitness("R6Manyshot", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 6);
            r6.Actors.Add(actor);
            AddFeat(actor, RapidReloadPistolChoice);
            PaperMode(actor, true);
            AutoUseReload(actor);
            // A legal loading hand with two pistols (Gun Twirling's free holster, Quick Draw's free draw).
            HandlingFeats(actor);
            var ammunition = new AmmunitionScope();
            try
            {
                if (manyshot != null) actor.Descriptor.Progression.Features.AddFeature(manyshot);
                row["manyshotMechanicActive"] = (bool)actor.Descriptor.State.Features.Manyshot;
                ammunition.Exactly(0, 0, 20);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                var pistols = new JObject();
                row["pistols"] = pistols;
                int a0 = r6.Attacks.Count, d0 = r6.Damage.Count;
                foreach (object w in FullAttackRecorded(actor, target, pistols)) yield return w;
                yield return GameSeconds(1.5);
                pistols["attackRules"] = R6AttackRules(actor, a0, d0);
                var bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b != null && b.name == "StandardLongbow");
                row["bowBlueprint"] = bow == null ? null : bow.name;
                if (bow != null)
                {
                    Equip(actor, bow);
                    actor.View.HandsEquipment.UpdateAll();
                    yield return GameSeconds(0.5);
                    var longbow = new JObject();
                    row["longbow"] = longbow;
                    a0 = r6.Attacks.Count; d0 = r6.Damage.Count;
                    foreach (object w in FullAttackRecorded(actor, target, longbow)) yield return w;
                    yield return GameSeconds(2.0);
                    longbow["attackRules"] = R6AttackRules(actor, a0, d0);
                }
            }
            finally { ammunition.Dispose(); }
            r6.Actors.Remove(actor);
            ReleaseWitness(actor, target);
        }

        // ---- R1-F17: touch AC per firing item ----

        private JArray R6Rolls(UnitEntityData actor, int before)
        {
            return new JArray(observer.Shots.Skip(before).Where(s => s.Key.Initiator == actor).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["item"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name,
                ["attackType"] = s.Key.AttackType.ToString(), ["targetAcUsed"] = s.Key.TargetAC,
                ["selected"] = s.Value["selected"], ["targetOrdinaryArmorClass"] = s.Value["targetOrdinaryArmorClass"],
                ["targetTouchArmorClass"] = s.Value["targetTouchArmorClass"], ["targetFlatFooted"] = s.Value["targetFlatFooted"],
                ["distanceFeet"] = s.Value["distanceFeet"], ["shootingIntoMeleePenalty"] = s.Value["shootingIntoMeleePenalty"],
                ["attackBonus"] = s.Value["attackBonus"]
            }));
        }

        private IEnumerable<object> R6Touch(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (float meters in new[] { 4f, 9.5f })
            {
                foreach (string shape in new[] { "full-attack-both-loaded", "single-off-hand-only-loaded" })
                {
                    string key = "touch-" + meters.ToString("0.0") + "m-" + shape;
                    var row = new JObject();
                    rows[key] = row;
                    row["fixture"] = "synthetic level-1 Gunslinger with two pistols; the target has +10 armor so touch and ordinary AC differ; " +
                        "the full attack's standard and move cooldowns are cleared first (a fresh round)";
                    Game.Instance.IsPaused = true;
                    UnitEntityData actor = DualWitness("R6Touch", from, from + (to - from).normalized * meters, out UnitEntityData target,
                        out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                    try
                    {
                        target.Descriptor.Stats.AC.AddModifier(10, (GameLogicComponent)null, ModifierDescriptor.Armor);
                        bool full = shape.StartsWith("full", StringComparison.Ordinal);
                        SetRounds(primary, full);
                        SetRounds(secondary, true);
                        row["distanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
                        row["targetAc"] = target.Descriptor.Stats.AC.ModifiedValue;
                        row["targetTouchAc"] = Rulebook.Trigger(new RuleCalculateAC(actor, target, AttackType.Touch)).TargetAC;
                        Fight(actor, target);
                        yield return GameSeconds(0.4);
                        int before = observer.Shots.Count;
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        actor.CombatState.Cooldown.MoveAction = 0f;
                        var command = full ? new UnitAttack(target) { ForceFullAttack = true } : new UnitAttack(target) { IsSingleAttack = true };
                        actor.Commands.Run(command);
                        double started = Now();
                        yield return Until(key, () => command.IsFinished || Now() > started + 10, 40);
                        row["commandResult"] = command.Result.ToString();
                        row["attackRolls"] = R6Rolls(actor, before);
                    }
                    finally { }
                    ReleaseWitness(actor, target);
                }
            }
        }

        // ---- R1-F17: Precise Shot in isolation ----

        private IEnumerable<object> R6PreciseShot(Vector3 from, Vector3 to, JObject rows)
        {
            var precise = ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(f => f != null && f.name == "PreciseShot");
            rows["preciseShotFeature"] = precise == null ? null : precise.name;
            var sword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b != null &&
                (b.name == "StandardLongsword" || b.name == "ColdIronLongsword"));
            rows["allyMeleeWeapon"] = sword == null ? null : sword.name;
            foreach (bool withPrecise in new[] { false, true })
            {
                string key = withPrecise ? "intoMeleeWithPreciseShot" : "intoMeleeWithoutPreciseShot";
                var row = new JObject();
                rows[key] = row;
                row["fixture"] = "synthetic level-1 Gunslinger, two loaded pistols, target 4 m away; a friendly melee unit with a longsword stands " +
                    "1.2 m from the target and engages it; the only difference between the two rows is the Precise Shot feature (added directly).";
                Game.Instance.IsPaused = true;
                Vector3 dir = (to - from).normalized;
                UnitEntityData actor = DualWitness("R6Precise", from, from + dir * 4f, out UnitEntityData target,
                    out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                UnitEntityData ally = SpawnFriendly("R6PreciseAlly", target.Position + Vector3.Cross(dir, Vector3.up).normalized * 1.2f);
                ally.IsBrainActive = false;
                ally.Descriptor.State.AddCondition(UnitCondition.CantMove);
                try
                {
                    if (sword != null) Equip(ally, sword);
                    if (withPrecise && precise != null) actor.Descriptor.Progression.Features.AddFeature(precise);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    Fight(actor, target);
                    Fight(ally, target);
                    yield return GameSeconds(0.6);
                    row["allyEngagesTarget"] = ally.CombatState.EngagedUnits.Contains(target);
                    row["targetEngagesAlly"] = target.CombatState.EngagedUnits.Contains(ally);
                    row["allyDistanceToTargetFeet"] = Math.Round(ally.DistanceTo(target) * FeetPerMeter, 1);
                    row["preciseShotOwned"] = precise != null && actor.Descriptor.HasFact(precise);
                    int before = observer.Shots.Count;
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    var command = new UnitAttack(target) { ForceFullAttack = true };
                    actor.Commands.Run(command);
                    double started = Now();
                    yield return Until(key, () => command.IsFinished || Now() > started + 10, 40);
                    row["commandResult"] = command.Result.ToString();
                    row["attackRolls"] = R6Rolls(actor, before);
                }
                finally { }
                RemoveWitness(ally); spawned.Remove(ally); observer.Units.Remove(ally);
                ReleaseWitness(actor, target);
            }
        }

        // ---- R1-F17: Dazzling Display performed with a pistol ----

        private IEnumerable<object> R6Dazzling(Vector3 from, Vector3 to, JObject rows, string key)
        {
            var row = new JObject();
            rows[key] = row;
            row["fixture"] = "synthetic level-1 Gunslinger with Dazzling Display and Weapon Focus (pistol) added directly, one pistol wielded, " +
                "+200 Persuasion (Kingmaker's Intimidate check derives from it); one hostile 4 m away; the ability is performed through an ordinary command without any cooldown bypass.";
            Game.Instance.IsPaused = true;
            Vector3 dir = (to - from).normalized;
            UnitEntityData actor = Gunslinger("R6Dazzling", from, 1, 20);
            actor.IsBrainActive = false;
            r6.Actors.Add(actor);
            Equip(actor, Firearm("Pistol"));
            AddFeat(actor, DazzlingDisplayFeature);
            AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
            actor.Descriptor.Stats.SkillPersuasion.AddModifier(200, (GameLogicComponent)null, ModifierDescriptor.None);
            UnitEntityData target = SpawnHostile(actor, from + dir * 4f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            try
            {
                var feature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(DazzlingDisplayFeature);
                BlueprintAbility ability = feature.ComponentsArray.OfType<AddFacts>().SelectMany(c => c.Facts).OfType<BlueprintAbility>().FirstOrDefault()
                    ?? ResourcesLibrary.GetBlueprints<BlueprintAbility>().FirstOrDefault(a => a != null && a.name == "DazzlingDisplayAction");
                row["ability"] = ability == null ? null : ability.name;
                if (ability == null) { findings.Add(key + ": no Dazzling Display ability"); yield break; }
                Ability fact = actor.Descriptor.Abilities.GetAbility(ability);
                row["granted"] = fact != null;
                if (fact == null) yield break;
                var data = new AbilityData(fact);
                row["casterChecks"] = new JArray(ability.ComponentsArray.OfType<IAbilityCasterChecker>().Select(c => new JObject
                {
                    ["component"] = c.GetType().FullName, ["passes"] = c.CorrectCaster(actor)
                }));
                row["wieldedWeapon"] = actor.Body.PrimaryHand.MaybeWeapon == null ? null : actor.Body.PrimaryHand.MaybeWeapon.Blueprint.name;
                row["wieldedCategory"] = actor.Body.PrimaryHand.MaybeWeapon == null ? null : actor.Body.PrimaryHand.MaybeWeapon.Blueprint.Category.ToString();
                Fight(actor, target);
                yield return GameSeconds(0.3);
                actor.CombatState.Cooldown.Initiative = 0f;
                yield return Until("dazzling performer able to act", () => actor.CombatState.CanActInCombat, 10);
                row["availableForCast"] = data.IsAvailableForCast;
                row["available"] = data.IsAvailable;
                row["cooldownsBefore"] = R6Cooldowns(actor);
                int checks = r6.Checks.Count;
                var use = new UnitUseAbility(data, new TargetWrapper(actor));
                row["commandType"] = use.Type.ToString();
                actor.Commands.Run(use);
                double started = Now();
                yield return Until("dazzling display", () => use.IsFinished || Now() > started + 12, 40);
                yield return GameSeconds(0.5);
                row["command"] = use.Result.ToString();
                row["commandActed"] = use.IsActed;
                row["cooldownsAfter"] = R6Cooldowns(actor);
                row["intimidateChecks"] = new JArray(r6.Checks.Skip(checks).Where(c => c.StatType == StatType.CheckIntimidate).Select(c => new JObject
                {
                    ["dc"] = c.DC, ["passed"] = c.IsPassed
                }));
                row["skillChecks"] = new JArray(r6.Checks.Skip(checks).Select(c => c.StatType.ToString()));
                row["targetBuffs"] = new JArray(target.Descriptor.Buffs.RawFacts.Select(b => b.Blueprint.name));
                row["targetShaken"] = target.Descriptor.State.HasCondition(UnitCondition.Shaken);
            }
            finally { r6.Actors.Remove(actor); }
            ReleaseWitness(actor, target);
        }

        // ---- R1-F17: revolver equipment gate through the native UI insert helper ----

        private IEnumerable<object> R6RevolverGate(Vector3 from, JObject rows)
        {
            MethodInfo insert = typeof(UIUtilityItem).GetMethod("TryInsertItemTo", BindingFlags.Static | BindingFlags.NonPublic);
            rows["nativeInsertHelper"] = insert == null ? null : "UIUtilityItem.TryInsertItemTo";
            if (insert == null) { findings.Add("revolverGate: UIUtilityItem.TryInsertItemTo is unavailable"); yield break; }
            var revolver = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(AdvancedRevolverGuid);
            foreach (var pair in new[] { new { Key = "twoAdvancedRevolvers", Item = revolver }, new { Key = "twoPistolsControl", Item = Firearm("Pistol") } })
            {
                var row = new JObject();
                rows[pair.Key] = row;
                row["fixture"] = "both items are placed in the shared party inventory, then moved into the active main hand and off hand through the " +
                    "native UI helper the inventory uses to insert an item into a slot (it checks CanInsertItem and CanRemoveItem and refuses otherwise)";
                row["found"] = pair.Item != null;
                if (pair.Item == null) continue;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = Gunslinger("R6RevolverGate", from, 1, 20);
                actor.IsBrainActive = false;
                var inventory = Game.Instance.Player.Inventory;
                ItemEntityWeapon first = null, second = null;
                try
                {
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem();
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem();
                    first = (ItemEntityWeapon)inventory.Add(new ItemEntityWeapon(pair.Item));
                    second = (ItemEntityWeapon)inventory.Add(new ItemEntityWeapon(pair.Item));
                    row["twoHandedBlueprint"] = pair.Item.IsTwoHanded;
                    row["mainCanInsert"] = actor.Body.PrimaryHand.CanInsertItem(first);
                    row["mainInserted"] = (bool)insert.Invoke(null, new object[] { first, actor.Body.PrimaryHand });
                    yield return null;
                    row["offCanInsertAfterMain"] = actor.Body.SecondaryHand.CanInsertItem(second);
                    row["offInserted"] = (bool)insert.Invoke(null, new object[] { second, actor.Body.SecondaryHand });
                    yield return null;
                    row["mainHolds"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, first);
                    row["offHolds"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, second);
                    row["secondStillInInventory"] = second.Collection == inventory && second.HoldingSlot == null;
                    row["dualEarlyPistols"] = (bool)Product(ResolverType).GetMethod("IsDualEarlyPistols", Any).Invoke(null, new object[] { actor.Descriptor });
                    row["offHandToggleGranted"] = SelectionToggle(actor) != null;
                }
                finally
                {
                    foreach (ItemEntityWeapon item in new[] { first, second })
                    {
                        if (item == null) continue;
                        if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem(false);
                        if (item.Collection != null) item.Collection.Remove(item);
                    }
                }
                observer.Units.Remove(actor);
                RemoveWitness(actor);
                spawned.Remove(actor);
            }
        }

        // ======================================================================== turn-based move-then-attack

        private IEnumerator<object> DualPistolRound6TurnMove()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            UnitEntityData actor = DualWitness("R6TurnMove", from, Vector3.Lerp(from, to, 0.5f), out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
            var turns = new JArray();
            Record["round6TurnMove"] = turns;
            Record["fixture"] = "synthetic level-1 Gunslinger with two loaded pistols in Kingmaker's turn-based mode (standalone fixture: the main " +
                "character joins combat so a turn order forms). Each case is one actor turn: a real move order, then the target is hovered through " +
                "the repository's native pointer driver (target view and world position supplied at the native pointer input, the selected " +
                "click handler checked, then the turn's own attack prediction for the hovered target; the turn chooses its attack mode), then the " +
                "native desktop click on the target (ClickUnitHandler.OnClick) " +
                "(UnitAttack without ForceFullAttack: the engine decides full or single attack), no cooldown bypass.";
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                // The same fight setup as the mode-switch and turn-budget probes (whose turn orders form): both join with their
                // initiative wait cleared and know each other (visible), and the fixture main character joins so a turn order forms.
                Fight(actor, target);
                actor.Memory.Add(target).Visible = true;
                target.Memory.Add(actor).Visible = true;
                mainCharacter.JoinCombat();
                if (!target.Memory.Contains(mainCharacter)) target.Memory.Add(mainCharacter);
                game.Player.UpdateIsInCombat();
                // The fight settles unpaused in real time before turn-based mode starts (as the mode-switch probe does).
                yield return GameSeconds(0.3);
                Record["combatBeforeTurnBased"] = R6CombatState(actor, target, mainCharacter, controller);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                Record["combatAfterTurnBased"] = R6CombatState(actor, target, mainCharacter, controller);
                // The same shooter, both pistols loaded, the same in-range target, each case a fresh turn of its own.
                foreach (var spec in new[] { new { Name = "stationary", Meters = 0f, Toward = false },
                    new { Name = "move-order-1.5m-spends-a-move-action", Meters = 1.5f, Toward = false },
                    new { Name = "ordinary-move-over-five-feet", Meters = 2.5f, Toward = true } })
                {
                    var row = new JObject { ["case"] = spec.Name };
                    turns.Add(row);
                    // The same turn wait the mode-switch probe uses: other units' turns end through the turn controller's own
                    // ForceToEnd; the actor's turn is never touched.
                    Func<bool> ready = () => WitnessTurnReady(actor, controller);
                    foreach (object w in WaitWitnessTurn(actor, controller, row, "turnsSeenWhileWaiting")) yield return w;
                    if (!ready()) { findings.Add("turn-move: the actor never got a usable turn for " + spec.Name); yield break; }
                    TurnController turn = controller.CurrentTurn;
                    // A directly controllable unit's turn stays Preparing until it receives a command.
                    row["before"] = States(turn);
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    row["distanceToTargetBefore"] = Math.Round(actor.DistanceTo(target), 2);
                    if (spec.Meters > 0f)
                    {
                        Vector3 start = actor.Position;
                        Vector3 toward = (target.Position - actor.Position).normalized;
                        // Toward the target (the shot stays in range) for the ordinary move; sideways for the short order.
                        Vector3 destination = spec.Toward ? actor.Position + toward * spec.Meters
                            : actor.Position + Vector3.Cross(toward, Vector3.up) * spec.Meters;
                        var move = new UnitMoveTo(destination, 0.3f);
                        actor.Commands.Run(move);
                        float r0 = Time.realtimeSinceStartup;
                        yield return Until("tb move", () => move.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
                        row["moveResult"] = move.Result.ToString();
                        row["movedMeters"] = Math.Round(Vector3.Distance(start, actor.Position), 2);
                        row["movedFeet"] = Math.Round(Vector3.Distance(start, actor.Position) * FeetPerMeter, 1);
                        row["distanceToTargetAfterMove"] = Math.Round(actor.DistanceTo(target), 2);
                    }
                    row["afterMove"] = States(turn);
                    // The player's route: the repository's native pointer driver (RuntimeTestRunner.FirearmPredictHoveredTarget)
                    // supplies the target view and world position at the native pointer input boundary, checks that the
                    // pointer selected the actual unit click handler, and runs the turn's own attack prediction for the hovered
                    // target. The turn chooses its attack mode; nothing assigns it.
                    row["prediction"] = R6NativeHoverPrediction(actor, target, turn);
                    row["enabledFullAttack"] = turn.EnabledFullAttack;
                    row["fullAttackRestrictedBecauseOfMove"] = actor.CombatState.IsFullAttackRestrictedBecauseOfMoveAction;
                    // The player's click on the target: native ClickUnitHandler.OnClick.
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                    int rolls = observer.Shots.Count;
                    bool handled = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    row["clickHandled"] = handled;
                    UnitAttack command = actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitAttack>().FirstOrDefault(c => c != null && !c.IsFinished);
                    row["attackOrdered"] = command != null;
                    if (command != null)
                    {
                        float r1 = Time.realtimeSinceStartup;
                        yield return Until("tb attack", () => command.IsFinished || Time.realtimeSinceStartup > r1 + 12f, 60);
                        row["commandResult"] = command.Result.ToString();
                        row["isFullAttack"] = command.IsFullAttack;
                        row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                    }
                    yield return GameSeconds(0.3);
                    row["attackRolls"] = new JArray(observer.Shots.Skip(rolls).Select(x => new JObject
                    {
                        ["hand"] = Hand(actor, x.Key.Weapon), ["result"] = x.Key.Result.ToString()
                    }));
                    row["after"] = controller.CurrentTurn == turn ? States(turn) : null;
                    if (controller.CurrentTurn == turn) turn.OnHoverObjectChanged(target.View.gameObject, null);
                    if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                }
            }
            finally
            {
                actor.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                mainCharacter.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() && SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
            }
            ReleaseWitness(actor, target);
        }

        /// <summary>
        /// The repository's native pointer driver (RuntimeTestRunner.FirearmPredictHoveredTarget), in the loader-compat area:
        /// the target's view and world position are supplied at the native pointer input boundary, the pointer's own handler
        /// selection must pick the unit click handler, then the turn's hover handler and its attack prediction run. Handler
        /// selection and prediction stay native; no action state or attack mode is assigned. The pointer fields are restored.
        /// </summary>
        private static JObject R6NativeHoverPrediction(UnitEntityData actor, UnitEntityData target, TurnController turn)
        {
            var result = new JObject();
            var pointer = Game.Instance.DefaultPointerController;
            var type = typeof(Kingmaker.Controllers.Clicks.PointerController);
            FieldInfo[] fields = new[] { "<Mode>k__BackingField", "<PointerOn>k__BackingField", "<WorldPosition>k__BackingField",
                "m_WorldPositionForSimulation", "m_MouseDownHandler", "m_SimulateClickHandler" }
                .Select(name => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();
            result["pointerFieldsFound"] = fields.All(f => f != null);
            if (!fields.All(f => f != null)) return result;
            object[] before = fields.Select(field => field.GetValue(pointer)).ToArray();
            try
            {
                fields[0].SetValue(pointer, Enum.ToObject(fields[0].FieldType, 0));
                fields[1].SetValue(pointer, target.View.gameObject);
                fields[2].SetValue(pointer, target.Position);
                fields[3].SetValue(pointer, target.Position);
                pointer.UpdateSelectedClickHandler();
                object handler = fields[5].GetValue(pointer);
                result["selectedClickHandler"] = handler == null ? null : handler.GetType().Name;
                result["unitClickHandlerSelected"] = handler is ClickUnitHandler;
                turn.OnHoverObjectChanged(null, target.View.gameObject);
                typeof(TurnController).GetMethod("UpdateActionPredictions", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(turn, null);
            }
            catch (Exception exception)
            {
                result["predictionFault"] = (exception.InnerException ?? exception).GetType().Name + ": " + (exception.InnerException ?? exception).Message;
            }
            finally
            {
                for (int i = 0; i < fields.Length; i++) fields[i].SetValue(pointer, before[i]);
            }
            result["smartCursor"] = R6SmartCursor(turn, target);
            result["enabledFullAttack"] = turn.EnabledFullAttack;
            return result;
        }

        private static JToken R6Field(object owner, string name)
        {
            FieldInfo field = owner == null ? null : owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            object value = field == null ? null : field.GetValue(owner);
            return value == null ? null : (JToken)value.ToString();
        }

        /// <summary>The turn's smart-cursor state for the hovered target (observation only).</summary>
        private static JObject R6SmartCursor(TurnController turn, UnitEntityData target)
        {
            var variants = new JArray();
            var list = turn.GetType().GetField("m_SmartCursorVariants", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(turn) as System.Collections.IEnumerable;
            if (list != null)
                foreach (object variant in list)
                    variants.Add(new JObject
                    {
                        ["attack"] = R6Field(variant, "Attack"), ["movement"] = R6Field(variant, "Movement"), ["enabled"] = R6Field(variant, "Enabled")
                    });
            object highlighted = turn.GetType().GetField("m_HighlightedUnit", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(turn);
            PropertyInfo inGui = typeof(Kingmaker.Controllers.Clicks.PointerController).GetProperty("InGui", BindingFlags.Static | BindingFlags.Public);
            return new JObject
            {
                ["highlightedIsTarget"] = ReferenceEquals(highlighted, target), ["index"] = R6Field(turn, "m_CurrentSmartCursorIndex"),
                ["changedManually"] = R6Field(turn, "m_SmartCursorChangedManually"), ["needNewPredictions"] = R6Field(turn, "m_NeedNewPredictions"),
                ["pointerInGui"] = inGui == null ? null : (JToken)(bool)inGui.GetValue(null, null),
                ["actorCommandsRunning"] = turn.Unit.Commands.IsRunning(), ["actorMoving"] = turn.Unit.View.IsMoving(),
                ["enabledFullAttack"] = turn.EnabledFullAttack, ["variants"] = variants
            };
        }

        private static JObject R6CombatState(UnitEntityData actor, UnitEntityData target, UnitEntityData mainCharacter, CombatController controller)
        {
            var units = typeof(CombatController).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(controller)
                as System.Collections.ICollection;
            return new JObject
            {
                ["partyInCombat"] = Game.Instance.Player.IsInCombat, ["actorInCombat"] = actor.IsInCombat, ["targetInCombat"] = target.IsInCombat,
                ["mainCharacterInCombat"] = mainCharacter.IsInCombat, ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(),
                ["turnOrderUnits"] = units == null ? -1 : units.Count, ["currentTurn"] = TurnLabel(actor, target, controller),
                ["gameMode"] = Game.Instance.CurrentMode.ToString(), ["paused"] = Game.Instance.IsPaused
            };
        }

        // ======================================================================== Call of the Wild session (R1-F12)

        private IEnumerator<object> DualPistolRound6Feint()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round6Feint"] = rows;
            var silenced = SilenceOthers();
            r6 = new R6Rules();
            IDisposable subscription = EventBus.Subscribe(r6);
            try
            {
                bool cotw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CotwRangedFeint) != null;
                rows["providerFeatsPresent"] = cotw;
                if (!cotw) { findings.Add("round6Feint: Call of the Wild's feint feats are absent"); yield break; }
                foreach (object w in Round2Step("twoPerformersIndependent", rows, () => R6TwoPerformers(from, to, rows))) yield return w;
                foreach (object w in Round2Step("improvedFeintAction", rows, () => R6ImprovedFeint(from, to, rows))) yield return w;
                foreach (object w in Round2Step("greaterFeintLaterAttack", rows, () => R6GreaterFeint(from, to, rows))) yield return w;
                foreach (object w in Round2Step("dazzlingDisplayCotw", rows, () => R6Dazzling(from, to, rows, "dazzlingDisplayCotw"))) yield return w;
                foreach (object w in Round2Step("bearFeintCotw", rows, () => R6NativeFeint(from, to, rows, "bearFeintCotw", R6Bear))) yield return w;
            }
            finally
            {
                subscription.Dispose();
                Restore(silenced);
            }
        }

        private Buff R6FeintOf(UnitEntityData target, UnitEntityData performer)
        {
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
            return target.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => b.Blueprint == buff && b.MaybeContext != null && b.MaybeContext.MaybeCaster == performer);
        }

        /// <summary>One loaded single shot by the performer once its standard action is available again (no cooldown bypass).</summary>
        private IEnumerable<object> R6ShotWhenReady(UnitEntityData actor, UnitEntityData target, JObject row)
        {
            ItemEntityWeapon pistol = actor.Body.PrimaryHand.MaybeWeapon;
            if (pistol != null) SetRounds(pistol, true);
            double waitStart = Now();
            yield return Until("standard action available", () => actor.CombatState.Cooldown.StandardAction <= 0f, 30);
            row["waitedForStandardSeconds"] = Math.Round(Now() - waitStart, 2);
            // Every buff on the target at the shot, with its caster, to attribute a flat-footed result.
            row["targetBuffsAtShot"] = new JArray(target.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(b => b.Blueprint.name +
                "@" + (b.MaybeContext == null || b.MaybeContext.MaybeCaster == null ? "none" : ReferenceEquals(b.MaybeContext.MaybeCaster, actor) ? "shooter" : "other")));
            row["targetConditionsAtShot"] = new JArray(Enum.GetValues(typeof(UnitCondition)).Cast<UnitCondition>()
                .Where(c => target.Descriptor.State.HasCondition(c)).Select(c => c.ToString()));
            int before = observer.Shots.Count;
            var shot = new UnitAttack(target) { IsSingleAttack = true };
            actor.Commands.Run(shot);
            double started = Now();
            yield return Until("feint-test shot", () => shot.IsFinished || Now() > started + 10, 40);
            yield return GameSeconds(0.3);
            row["shotResult"] = shot.Result.ToString();
            row["shotRolls"] = R6Rolls(actor, before);
        }

        private UnitEntityData R6FeintTarget(UnitEntityData enemyOf, Vector3 at)
        {
            UnitEntityData target = SpawnHostile(enemyOf, at);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            target.Descriptor.Stats.Dexterity.BaseValue = 20;
            return target;
        }

        private IEnumerable<object> R6TwoPerformers(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["twoPerformersIndependent"] = row;
            row["fixture"] = "two synthetic level-1 Gunslinger performers, each with Call of the Wild's Ranged Feint (so a pistol shot is an applicable " +
                "attack) and +200 Persuasion; one target with Dexterity 20. Both feint (no cooldown bypass); performer A then shoots once when its " +
                "standard action is available; then the probe waits for performer B's instance to end on its own.";
            Game.Instance.IsPaused = true;
            Vector3 dir = (to - from).normalized;
            UnitEntityData a = FeintPerformer("R6FeintA", from);
            UnitEntityData b = FeintPerformer("R6FeintB", from + Vector3.Cross(dir, Vector3.up).normalized * 2.5f);
            AddFeat(a, CotwRangedFeint);
            AddFeat(b, CotwRangedFeint);
            r6.Actors.Add(a); r6.Actors.Add(b);
            observer.Shooters.Add(a); observer.Shooters.Add(b);
            UnitEntityData target = R6FeintTarget(a, from + dir * 4f);
            try
            {
                Fight(a, target);
                Fight(b, target);
                yield return GameSeconds(0.4);
                var first = new JObject(); row["featA"] = first;
                foreach (object w in R6FeintAttempt(a, target, first, false)) yield return w;
                double appliedA = Now();
                var second = new JObject(); row["featB"] = second;
                foreach (object w in R6FeintAttempt(b, target, second, false)) yield return w;
                double appliedB = Now();
                row["bothPresentBeforeShot"] = R6FeintOf(target, a) != null && R6FeintOf(target, b) != null;
                Buff ownB = R6FeintOf(target, b);
                row["bSecondsLeftAtStart"] = ownB == null ? null : TimeLeft(ownB);
                var shot = new JObject(); row["aShot"] = shot;
                foreach (object w in R6ShotWhenReady(a, target, shot)) yield return w;
                row["aEffectAfterAShot"] = R6FeintOf(target, a) != null;
                row["bEffectAfterAShot"] = R6FeintOf(target, b) != null;
                row["aConsumedAfterSecondsFromItsFeint"] = R6FeintOf(target, a) == null ? (JToken)Math.Round(Now() - appliedA, 2) : null;
                double waitStart = Now();
                yield return Until("performer B's feint to end", () => R6FeintOf(target, b) == null || Now() > waitStart + 30, 120);
                row["bEndedOnItsOwn"] = R6FeintOf(target, b) == null;
                row["bLastedSeconds"] = Math.Round(Now() - appliedB, 2);
                row["bAttackedTarget"] = observer.Shots.Any(s => s.Key.Initiator == b);
            }
            finally
            {
                r6.Actors.Remove(a); r6.Actors.Remove(b);
                observer.Shooters.Remove(a); observer.Shooters.Remove(b);
            }
            RemoveWitness(b); spawned.Remove(b); observer.Units.Remove(b);
            ReleaseWitness(a, target);
        }

        private IEnumerable<object> R6ImprovedFeint(Vector3 from, Vector3 to, JObject rows)
        {
            foreach (bool improved in new[] { false, true })
            {
                string key = improved ? "withImprovedFeint" : "withoutImprovedFeintControl";
                var row = new JObject();
                rows[key] = row;
                row["fixture"] = "synthetic level-1 Gunslinger performer (Call of the Wild's Improved Feint added directly in one row only); the feint " +
                    "and the following single shot are ordinary commands with no cooldown bypass; the cooldowns each charged and how long the shot " +
                    "waited for its standard action are recorded";
                Game.Instance.IsPaused = true;
                Vector3 dir = (to - from).normalized;
                UnitEntityData actor = FeintPerformer("R6ImprovedFeint", from);
                if (improved) AddFeat(actor, CotwImprovedFeint);
                r6.Actors.Add(actor);
                observer.Shooters.Add(actor);
                UnitEntityData target = R6FeintTarget(actor, from + dir * 4f);
                try
                {
                    Fight(actor, target);
                    yield return GameSeconds(0.4);
                    row["improvedFeintOwned"] = improved;
                    foreach (object w in R6FeintAttempt(actor, target, row, false)) yield return w;
                    var shot = new JObject(); row["shotAfterFeint"] = shot;
                    foreach (object w in R6ShotWhenReady(actor, target, shot)) yield return w;
                }
                finally { r6.Actors.Remove(actor); observer.Shooters.Remove(actor); }
                ReleaseWitness(actor, target);
            }
        }

        private IEnumerable<object> R6GreaterFeint(Vector3 from, Vector3 to, JObject rows)
        {
            var greaterBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(CotwGreaterFeintBuff);
            foreach (bool greater in new[] { false, true })
            {
                string key = greater ? "withGreaterFeint" : "withoutGreaterFeintControl";
                var row = new JObject();
                rows[key] = row;
                row["fixture"] = "synthetic level-1 Gunslinger performer with Call of the Wild's Improved Feint (the feint is a move action, so a " +
                    "standard-action shot follows in the same round) and, in one row, Greater Feint; no Ranged Feint, so the strict feint does not " +
                    "apply to the pistol shot and is not consumed by it: the shot's flat-footed state isolates Greater Feint. A second, non-performing " +
                    "shooter then fires at the same target. The target has Dexterity 20.";
                Game.Instance.IsPaused = true;
                Vector3 dir = (to - from).normalized;
                UnitEntityData actor = FeintPerformer("R6GreaterFeint", from);
                AddFeat(actor, CotwImprovedFeint);
                if (greater) AddFeat(actor, CotwGreaterFeint);
                UnitEntityData other = Gunslinger("R6OtherShooter", from + Vector3.Cross(dir, Vector3.up).normalized * 2.5f, 1, 20);
                other.IsBrainActive = false;
                Equip(other, Firearm("Pistol"));
                r6.Actors.Add(actor);
                observer.Shooters.Add(actor); observer.Shooters.Add(other);
                UnitEntityData target = R6FeintTarget(actor, from + dir * 4f);
                try
                {
                    Fight(actor, target);
                    Fight(other, target);
                    yield return GameSeconds(0.4);
                    row["targetDexterityBonus"] = target.Descriptor.Stats.Dexterity.Bonus;
                    row["targetAc"] = target.Descriptor.Stats.AC.ModifiedValue;
                    row["targetFlatFootedAc"] = target.Descriptor.Stats.AC.FlatFooted;
                    foreach (object w in R6FeintAttempt(actor, target, row, false)) yield return w;
                    row["greaterFeintBuffOnTarget"] = greaterBuff != null && target.Descriptor.Buffs.RawFacts.Any(f => f.Blueprint == greaterBuff);
                    var shot = new JObject(); row["performerShot"] = shot;
                    foreach (object w in R6ShotWhenReady(actor, target, shot)) yield return w;
                    row["strictFeintStillPresentAfterShot"] = R6FeintOf(target, actor) != null;
                    var otherShot = new JObject(); row["otherShooterShot"] = otherShot;
                    foreach (object w in R6ShotWhenReady(other, target, otherShot)) yield return w;
                    // Greater Feint's own reach (Call of the Wild's buff): melee and touch attacks by anyone. An adjacent ally
                    // with a native shortsword makes one melee attack.
                    UnitEntityData melee = Gunslinger("R6MeleeAlly", target.Position - dir * 1.2f + Vector3.Cross(dir, Vector3.up).normalized * 0.6f, 1, 20);
                    melee.IsBrainActive = false;
                    Equip(melee, ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
                    melee.View.HandsEquipment.UpdateAll();
                    observer.Shooters.Add(melee);
                    try
                    {
                        Fight(melee, target);
                        var meleeRow = new JObject(); row["otherMeleeAttack"] = meleeRow;
                        meleeRow["distanceFeet"] = Math.Round(melee.DistanceTo(target) * 3.28084, 1);
                        meleeRow["targetBuffsAtAttack"] = new JArray(target.Descriptor.Buffs.RawFacts.OfType<Buff>().Select(b => b.Blueprint.name));
                        int meleeBefore = observer.Shots.Count;
                        melee.CombatState.Cooldown.StandardAction = 0f;
                        var swing = new UnitAttack(target) { IsSingleAttack = true };
                        swing.IgnoreCooldown(null);
                        melee.Commands.Run(swing);
                        double swingStart = Now();
                        yield return Until("melee ally attack", () => swing.IsFinished || Now() > swingStart + 10, 40);
                        yield return GameSeconds(0.3);
                        meleeRow["result"] = swing.Result.ToString();
                        meleeRow["rolls"] = R6Rolls(melee, meleeBefore);
                    }
                    finally { observer.Shooters.Remove(melee); RemoveWitness(melee); spawned.Remove(melee); observer.Units.Remove(melee); }
                }
                finally { r6.Actors.Remove(actor); observer.Shooters.Remove(actor); observer.Shooters.Remove(other); }
                RemoveWitness(other); spawned.Remove(other); observer.Units.Remove(other);
                ReleaseWitness(actor, target);
            }
        }
    }
}
