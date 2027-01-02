using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS01, the Broken rule for every early firearm: numbers of every registered item, ordered shots with chosen rolls, scatter and
    /// Dead Shot, a starter in another Gunslinger's hands, recovery and the second misfire, and the same starter after a save.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {


        private static bool EarlyKind(ItemEntityWeapon weapon, out string kind)
        {
            kind = null;
            var read = new object[] { weapon, null };
            MethodInfo method = Product("KingmakerGunslinger.Actions.ExactEquippedFirearmResolver").GetMethods(Any)
                .Single(value => value.Name == "TryReadFirearmDefinition" && value.GetParameters().Length == 2);
            if (!(bool)method.Invoke(null, read)) return false;
            kind = Member(read[1], "Kind").ToString();
            return Member(read[1], "Era").ToString() == "Early";
        }

        /// <summary>The game's own attack and weapon numbers for this item as this unit holds it now.</summary>
        private static JObject BrokenNumbers(UnitEntityData unit, UnitEntityData target, ItemEntityWeapon weapon)
        {
            RuleCalculateWeaponStats stats = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, weapon, null));
            return new JObject
            {
                ["attack"] = Rulebook.Trigger(new RuleCalculateAttackBonus(unit, target, weapon, 0)).Result,
                ["damageBonus"] = stats.DamageDescription.First().Bonus,
                ["dice"] = stats.DamageDescription.First().Dice.ToString(),
                ["edge"] = stats.CriticalEdge, ["multiplier"] = stats.CriticalMultiplier
            };
        }

        private static JObject BrokenDelta(JObject sound, JObject broken) => new JObject
        {
            ["attack"] = (int)broken["attack"] - (int)sound["attack"], ["damageBonus"] = (int)broken["damageBonus"] - (int)sound["damageBonus"],
            ["sameDice"] = (string)broken["dice"] == (string)sound["dice"], ["edge"] = broken["edge"], ["multiplier"] = broken["multiplier"]
        };

        private static bool OncePenalty(JObject delta) => (int)delta["attack"] == -2 && (int)delta["damageBonus"] == -2 && (bool)delta["sameDice"] &&
            (int)delta["edge"] == 20 && (int)delta["multiplier"] == 2;

        /// <summary>One ordered attack with the gun in this condition; a shot that is not made is an outcome too.</summary>
        private IEnumerable<object> BrokenShot(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon weapon, int natural, JObject row)
        {
            actor.Commands.InterruptAll(true);
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            target.Descriptor.Damage = 0;
            row["natural"] = natural;
            row["before"] = FullState(weapon);
            int shots = observer.Shots.Count, sequence = observer.Sequence;
            var command = new UnitAttack(target) { IsSingleAttack = true };
            command.IgnoreCooldown(null);
            QueueNatural(natural);
            actor.Commands.Run(command);
            double started = Now();
            yield return Until("a shot with " + weapon.Blueprint.name, () => command.IsFinished || Now() > started + 6, 30);
            CancelNatural();
            actor.Commands.InterruptAll(true);
            yield return GameSeconds(0.2);
            row["order"] = command.Result.ToString();
            row["rolls"] = observer.Shots.Count - shots;
            row["after"] = FullState(weapon);
            if (observer.Shots.Count == shots) yield break;
            JObject roll = observer.Shots[shots].Value;
            foreach (string key in new[] { "attackBonus", "hit", "criticalRoll", "criticalConfirmed", "result", "completedWithoutMisfire" }) row[key] = roll[key]?.DeepClone();
            JToken damage = observer.Damage.FirstOrDefault(value => (int?)value["sequence"] > sequence && (string)value["sourceId"] == actor.UniqueId &&
                (string)value["targetId"] == target.UniqueId && (bool)value["hasAttackRoll"]);
            if (damage != null) row["damage"] = new JObject { ["bonus"] = damage["bonus"], ["criticalModifier"] = damage["criticalModifier"], ["packets"] = damage["packets"], ["rolled"] = damage["rolled"], ["final"] = damage["final"] };
        }

        private IEnumerator<object> BrokenFirearmItems()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["items"] = rows;
            UnitEntityData actor = Gunslinger("BrokenItems", from, 5, 14), target = SpawnHostile(actor, to);
            actor.IsBrainActive = target.IsBrainActive = false;
            var seen = new Dictionary<string, int>();
            int checkedItems = 0;
            foreach (BlueprintItemWeapon blueprint in ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().OrderBy(value => value.name, StringComparer.Ordinal).ToArray())
            {
                string kind;
                ItemEntityWeapon probe;
                try { probe = new ItemEntityWeapon(blueprint); } catch (Exception) { continue; }
                if (!EarlyKind(probe, out kind)) { probe.Dispose(); continue; }
                probe.Dispose();
                ItemEntityWeapon weapon = Equip(actor, blueprint);
                SetState(weapon, StateOf(1, "Normal"));
                JObject sound = BrokenNumbers(actor, target, weapon);
                SetState(weapon, StateOf(1, "Broken"));
                JObject broken = BrokenNumbers(actor, target, weapon), delta = BrokenDelta(sound, broken);
                SetState(weapon, StateOf(1, "Normal"));
                bool restored = JToken.DeepEquals(sound, BrokenNumbers(actor, target, weapon));
                rows[blueprint.name + "/" + blueprint.AssetGuid] = new JObject { ["kind"] = kind, ["name"] = blueprint.Name, ["enchantments"] = blueprint.Enchantments.Count, ["sound"] = sound, ["brokenDelta"] = delta, ["repairedEqualsSound"] = restored };
                Expect(OncePenalty(delta), blueprint.name + ": Broken is not -2/-2, 20, x2 exactly once");
                Expect(restored, blueprint.name + ": numbers did not return with the condition");
                seen[kind] = (seen.TryGetValue(kind, out int count) ? count : 0) + 1;
                actor.Body.PrimaryHand.RemoveItem();
                weapon.Collection?.Remove(weapon);
                if (++checkedItems % 12 == 0) yield return null;
            }
            Record["itemsPerKind"] = new JObject(seen.Select(pair => new JProperty(pair.Key, pair.Value)));
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" }) Expect(seen.ContainsKey(kind) && seen[kind] > 1, "no named or enchanted " + kind + " was found");

            // A Broken main-hand pistol must not change anything else the same unit attacks with.
            var leaks = new JObject();
            Record["otherAttacksOfTheSameUnit"] = leaks;
            ItemEntityWeapon main = Equip(actor, Firearm("Pistol"));
            var whip = Member(ProductStatic(Bootstrap, "GunslingerClass"), "PistolWhip");
            var others = new List<KeyValuePair<string, BlueprintItemWeapon>>
            {
                new KeyValuePair<string, BlueprintItemWeapon>("whip one-handed", (BlueprintItemWeapon)Member(whip, "OneHandedItem")),
                new KeyValuePair<string, BlueprintItemWeapon>("whip two-handed", (BlueprintItemWeapon)Member(whip, "TwoHandedItem"))
            };
            foreach (WeaponCategory category in new[] { WeaponCategory.Longbow, WeaponCategory.LightCrossbow, WeaponCategory.Ray })
                others.Add(new KeyValuePair<string, BlueprintItemWeapon>(category.ToString(), ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>()
                    .Where(value => value.Category == category && !EarlyKind(new ItemEntityWeapon(value), out string ignored)).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First()));
            var second = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(second);
            SetState(second, StateOf(1, "Normal"));
            var held = others.ToDictionary(pair => pair.Key, pair => new ItemEntityWeapon(pair.Value));
            held["sound pistol in the other hand"] = second;
            foreach (var pair in held)
            {
                SetState(main, StateOf(1, "Normal"));
                JObject sound = BrokenNumbers(actor, target, pair.Value);
                SetState(main, StateOf(1, "Broken"));
                JObject broken = BrokenNumbers(actor, target, pair.Value);
                leaks[pair.Key] = new JObject { ["beside a sound pistol"] = sound, ["beside a Broken pistol"] = broken };
                Expect(JToken.DeepEquals(sound, broken), pair.Key + ": changed by the other hand's Broken pistol");
            }
            SetState(second, StateOf(1, "Broken"));
            SetState(main, StateOf(1, "Normal"));
            leaks["main hand beside a Broken off hand"] = BrokenNumbers(actor, target, main);
            yield return GameSeconds(0.1);
        }

        private IEnumerator<object> BrokenFirearmShots()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["shots"] = rows;
            BlueprintWeaponEnchantment keen = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>()
                .Where(value => value.ComponentsArray != null && value.ComponentsArray.Length == 1 && value.ComponentsArray[0] != null &&
                    value.ComponentsArray[0].GetType().Name == "WeaponCriticalEdgeIncrease").OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            Record["expandedRangeFrom"] = keen.name;
            UnitEntityData actor = Gunslinger("BrokenShots", from, 7, 14), target = SpawnHostile(actor, near);
            actor.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            // 7 levels and 13: the highest base attack bonus a character can have.
            actor.Descriptor.Stats.BaseAttackBonus.AddModifier(13, (GameLogicComponent)null, ModifierDescriptor.None);
            // The party may walk up to the target; the game's own -4 for that is not under test.
            actor.Descriptor.AddFact(FeatureNamed("PreciseShot"));
            observer.Shooters.Add(actor);
            Fight(actor, target);
            yield return GameSeconds(0.4);
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" })
            {
                var row = new JObject();
                rows[kind] = row;
                ItemEntityWeapon weapon = Equip(actor, Firearm(kind));
                weapon.AddEnchantment(keen, null, null);
                actor.View.HandsEquipment.UpdateAll();
                yield return GameSeconds(0.2);
                int multiplier = kind == "Blunderbuss" ? 2 : 4;
                foreach (string condition in new[] { "Normal", "Broken" })
                    foreach (int natural in new[] { 19, 20 })
                    {
                        var shot = new JObject();
                        row[condition + " " + natural] = shot;
                        SetState(weapon, StateOf(1, condition));
                        foreach (object wait in BrokenShot(actor, target, weapon, natural, shot)) yield return wait;
                        bool threatens = condition == "Normal" || natural == 20;
                        string title = kind + ", " + condition + ", natural " + natural;
                        Expect((int)shot["rolls"] == 1 && (bool)shot["hit"], title + ": no single hit");
                        Expect((bool?)shot["criticalRoll"] == threatens, title + ": threat");
                        int? modifier = (int?)shot["damage"]?["criticalModifier"];
                        Expect(threatens ? modifier == (condition == "Normal" ? multiplier : 2) && (bool)shot["criticalConfirmed"] : modifier == null, title + ": multiplier " + modifier);
                    }
                Expect((int)row["Broken 20"]["attackBonus"] - (int)row["Normal 20"]["attackBonus"] == -2 &&
                    (int)row["Broken 20"]["damage"]["bonus"] - (int)row["Normal 20"]["damage"]["bonus"] == -2, kind + ": a fired shot does not take -2 once on attack and damage");

                // Targeting (Torso) widens the range after the weapon's own numbers; Broken still allows only a natural 20.
                Type torso = Product("KingmakerGunslinger.Deeds.TargetingTorsoRuntime"), dead = Product("KingmakerGunslinger.Deeds.DeadShotRuntime");
                weapon.RemoveEnchantment(weapon.Enchantments.First(value => ReferenceEquals(value.Blueprint, keen)));
                var deeds = new JObject();
                row["deeds"] = deeds;
                foreach (string condition in new[] { "Normal", "Broken" })
                {
                    SetState(weapon, StateOf(1, condition));
                    actor.Descriptor.Resources.Restore(Blueprint<Kingmaker.Blueprints.BlueprintAbilityResource>("grit"), 100);
                    target.Descriptor.Damage = 0;
                    QueueNatural(19);
                    object torsoResult = torso.GetMethod("ExecuteForRuntimeTest", Any).Invoke(null, new object[] { actor, target });
                    CancelNatural();
                    var attack = (RuleAttackWithWeapon)Member(torsoResult, "Attack");
                    deeds["Torso at 19, " + condition] = new JObject { ["hit"] = attack.AttackRoll.IsHit, ["threat"] = attack.AttackRoll.IsCriticalRoll, ["edge"] = attack.AttackRoll.WeaponStats.CriticalEdge };
                    Expect(attack.AttackRoll.IsHit && attack.AttackRoll.IsCriticalRoll == (condition == "Normal"), kind + ", " + condition + ": Targeting (Torso) at 19");
                    if (kind == "Blunderbuss") continue;
                    SetState(weapon, StateOf(1, condition));
                    target.Descriptor.Damage = 0;
                    int count = ((int[])Member(Invoke(dead, "Evaluate", actor.Descriptor), "AttackBonuses")).Length;
                    MethodInfo run = dead.GetMethods(Any).Single(value => value.Name == "ExecuteForRuntimeTest" && value.GetParameters().Length == 3 &&
                        value.GetParameters()[2].ParameterType == typeof(int[]));
                    object result = run.Invoke(null, new object[] { actor, target, Enumerable.Repeat(15, count).ToArray() });
                    var delivery = (RuleAttackWithWeapon)Member(result, "Delivery");
                    deeds["Dead Shot, " + condition] = new JObject
                    {
                        ["rolls"] = count, ["hit"] = delivery.AttackRoll.IsHit, ["attack"] = delivery.AttackRoll.AttackBonus,
                        ["dice"] = delivery.WeaponStats.DamageDescription.First().Dice.ToString(), ["damageBonus"] = delivery.WeaponStats.DamageDescription.First().Bonus
                    };
                    yield return GameSeconds(0.2);
                }
                if (kind != "Blunderbuss")
                {
                    JToken sound = deeds["Dead Shot, Normal"], broken = deeds["Dead Shot, Broken"];
                    Expect((bool)sound["hit"] && (bool)broken["hit"] && (int)sound["rolls"] > 1 && (string)sound["dice"] == (string)broken["dice"] &&
                        (int)broken["damageBonus"] - (int)sound["damageBonus"] == -2 && (int)broken["attack"] - (int)sound["attack"] == -2, kind + ": Dead Shot does not take -2 once");
                    continue;
                }
                // The cone through the product's own volley with chosen rolls: the blunderbuss's own -2 stays and Broken adds its own.
                UnitEntityData other = SpawnHostile(actor, near + Vector3.Cross(Vector3.up, (to - from).normalized) * 0.9f);
                other.IsBrainActive = false;
                other.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                Fight(actor, other);
                yield return GameSeconds(0.4);
                Type scatter = Product("KingmakerGunslinger.Scatter.ScatterShotRuntime");
                MethodInfo cone = scatter.GetMethods(Any).Single(value => value.Name == "Execute" && value.GetParameters().Length == 4 && value.GetParameters()[1].ParameterType == typeof(UnitEntityData));
                foreach (string condition in new[] { "Normal", "Broken" })
                {
                    SetState(weapon, StateOf(1, condition));
                    target.Descriptor.Damage = other.Descriptor.Damage = 0;
                    object result = cone.Invoke(null, new object[] { actor, target, new Action<RuleAttackWithWeapon>(attack => Rulebook.Trigger(attack)), new[] { 15, 15 } });
                    var attacks = (RuleAttackWithWeapon[])Member(result, "Attacks");
                    deeds["Cone, " + condition] = new JArray(attacks.Select(attack => (object)new JObject
                    {
                        ["hit"] = attack.AttackRoll.IsHit, ["attack"] = attack.AttackRoll.AttackBonus, ["ownPenalty"] = attack.AttackBonusPenalty,
                        ["damageBonus"] = attack.WeaponStats.DamageDescription.First().Bonus
                    }).ToArray());
                }
                var before = (JArray)deeds["Cone, Normal"];
                var after = (JArray)deeds["Cone, Broken"];
                Expect(before.Count == 2 && after.Count == 2, "the cone did not hold both targets");
                for (int index = 0; index < Math.Min(before.Count, after.Count); index++)
                    Expect((int)after[index]["attack"] - (int)before[index]["attack"] == -2 && (int)after[index]["damageBonus"] - (int)before[index]["damageBonus"] == -2 &&
                        (int)after[index]["ownPenalty"] == 2 && (int)before[index]["ownPenalty"] == 2, "cone target " + index + ": not -2 once beside the cone's own -2");
            }
        }

        private static object Invoke(Type type, string name, UnitDescriptor unit)
        {
            MethodInfo method = type.GetMethods(Any).Single(value => value.Name == name && value.GetParameters().Length == 3 && value.GetParameters()[0].ParameterType == typeof(UnitDescriptor));
            return method.Invoke(null, new object[] { unit, null, null });
        }

        private IEnumerator<object> BrokenFirearmLife()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["life"] = rows;
            var inventory = Game.Instance.Player.Inventory;
            var kit = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            bool addedKit = inventory.Count(kit) == 0;
            if (addedKit) inventory.Add(kit, 1);
            var ammunition = new AmmunitionScope();
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            var repair = (BlueprintAbility)ProductStatic(Bootstrap, "RepairTestMusketAbility");
            var clear = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "QuickClear"), "StandardAbility");
            try
            {
                UnitEntityData owner = Gunslinger("BrokenOwner", from, 5, 14), borrower = Gunslinger("BrokenBorrower", from + Vector3.Cross(Vector3.up, (to - from).normalized) * 1.2f, 5, 14);
                owner.IsBrainActive = borrower.IsBrainActive = false;
                observer.Shooters.Add(owner);
                observer.Shooters.Add(borrower);
                foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" })
                {
                    var row = new JObject();
                    rows[kind] = row;
                    int broken = kind == "Pistol" ? 1 : 2;
                    UnitEntityData target = SpawnHostile(owner, near);
                    target.IsBrainActive = false;
                    target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                    ItemEntityWeapon weapon = Equip(owner, Firearm(kind));
                    ProductItems.BindBattered(weapon, owner);
                    SetState(weapon, StateOf(1, "Normal"));
                    Action<UnitEntityData, UnitEntityData> give = (giver, taker) =>
                    {
                        giver.Body.PrimaryHand.RemoveItem();
                        weapon.Collection?.Remove(weapon);
                        taker.Body.PrimaryHand.InsertItem(weapon);
                        if (!ReferenceEquals(taker.Body.PrimaryHand.MaybeItem, weapon)) throw new InvalidOperationException("the gun did not change hands");
                    };
                    row["owner, sound"] = BrokenNumbers(owner, target, weapon);
                    give(owner, borrower);
                    row["borrower, sound"] = BrokenNumbers(borrower, target, weapon);
                    JObject borrowed = BrokenDelta((JObject)row["owner, sound"], (JObject)row["borrower, sound"]);
                    Expect(OncePenalty(borrowed), kind + ": a borrowed sound starter is not Broken for the borrower");
                    give(borrower, owner);
                    Expect(JToken.DeepEquals(row["owner, sound"], BrokenNumbers(owner, target, weapon)), kind + ": the returned starter is not sound for its owner");

                    Fight(owner, target);
                    yield return GameSeconds(0.3);
                    foreach (object wait in BrokenShot(owner, target, weapon, broken, Row(row, "the owner breaks it"))) yield return wait;
                    Expect((string)FullState(weapon)["condition"] == "Broken", kind + ": its misfire did not break it");
                    row["owner, Broken"] = BrokenNumbers(owner, target, weapon);
                    Expect(OncePenalty(BrokenDelta((JObject)row["owner, sound"], (JObject)row["owner, Broken"])), kind + ": Broken in the owner's hands");

                    ammunition.Exactly(3, 3, 0);
                    give(owner, borrower);
                    borrower.CombatState.Cooldown.StandardAction = borrower.CombatState.Cooldown.MoveAction = 0f;
                    row["borrower may reload the Broken starter"] = Available(borrower, reload);
                    Expect(!(bool)row["borrower may reload the Broken starter"], kind + ": the borrower may reload a Broken starter");
                    SetState(weapon, StateOf(1, "Broken"));
                    Fight(borrower, target);
                    foreach (object wait in BrokenShot(borrower, target, weapon, 15, Row(row, "the borrower fires the Broken starter"))) yield return wait;
                    Expect((int)row["the borrower fires the Broken starter"]["rolls"] == 0 || !(bool)row["the borrower fires the Broken starter"]["hit"], kind + ": the borrower hit with a Broken starter");
                    Expect((int)FullState(weapon)["loadedRounds"] == 1, kind + ": the refused shot used the round");
                    give(borrower, owner);

                    // Quick Clear in the fight, then a fresh break and the field repair after it.
                    SetState(weapon, StateOf(0, "Broken"));
                    owner.CombatState.Cooldown.StandardAction = owner.CombatState.Cooldown.MoveAction = 0f;
                    UnitUseAbility command = Use(owner, clear, owner, Row(row, "Quick Clear"));
                    double began = Now();
                    yield return Until("Quick Clear", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 8, 30);
                    yield return GameSeconds(0.2);
                    Expect((string)FullState(weapon)["condition"] == "Normal", kind + ": Quick Clear did not clear it");
                    Expect(JToken.DeepEquals(row["owner, sound"], BrokenNumbers(owner, target, weapon)), kind + ": numbers after Quick Clear");

                    // The second misfire: Broken adds 4 to the misfire value, so its highest misfiring roll is used.
                    SetState(weapon, StateOf(1, "Broken"));
                    foreach (object wait in BrokenShot(owner, target, weapon, broken + 5, Row(row, "Broken, just above its range"))) yield return wait;
                    Expect((int)row["Broken, just above its range"]["rolls"] == 1 && (string)FullState(weapon)["condition"] == "Broken", kind + ": misfired above its Broken range");
                    SetState(weapon, StateOf(1, "Broken"));
                    foreach (object wait in BrokenShot(owner, target, weapon, broken + 4, Row(row, "Broken, second misfire"))) yield return wait;
                    Expect((string)FullState(weapon)["condition"] == "Wrecked", kind + ": the second misfire did not wreck it");
                    row["Wrecked, reload offered"] = Available(owner, reload);
                    foreach (object wait in BrokenShot(owner, target, weapon, 15, Row(row, "Wrecked, attack"))) yield return wait;
                    Expect(!(bool)row["Wrecked, reload offered"] && (int)row["Wrecked, attack"]["rolls"] == 0, kind + ": a Wrecked gun was loaded or fired");

                    SetState(weapon, StateOf(0, "Broken"));
                    target.Commands.InterruptAll(true);
                    target.CombatState.LeaveCombat();
                    observer.Units.Remove(target);
                    RemoveWitness(target);
                    spawned.Remove(target);
                    double left = Now();
                    yield return Until("the end of the fight", () =>
                    {
                        // The whole party fights along, and the repair needs the party out of combat.
                        foreach (UnitEntityData unit in Game.Instance.State.Units.Where(value => value.IsInCombat).ToArray()) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
                        Game.Instance.Player.UpdateIsInCombat();
                        return !Game.Instance.Player.IsInCombat || Now() > left + 6;
                    }, 30);
                    yield return GameSeconds(0.4);
                    JObject fixedRow = Row(row, "Repair Firearm");
                    fixedRow["inCombat"] = Game.Instance.Player.IsInCombat;
                    Expect(!Game.Instance.Player.IsInCombat, kind + ": the fight did not end before the repair");
                    command = Use(owner, repair, owner, fixedRow);
                    began = Now();
                    yield return Until("the repair of " + kind, () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 12, 30);
                    yield return GameSeconds(0.3);
                    fixedRow["after"] = FullState(weapon);
                    Expect((string)FullState(weapon)["condition"] == "Normal", kind + ": Repair Firearm did not repair it");
                    owner.Body.PrimaryHand.RemoveItem();
                    weapon.Collection?.Remove(weapon);
                }
            }
            finally
            {
                ammunition.Dispose();
                if (addedKit) inventory.Remove(kit, inventory.Count(kit));
            }
        }

        private static JObject Row(JObject parent, string name)
        {
            var child = new JObject();
            parent[name] = child;
            return child;
        }

        /// <summary>The fixture's own main character owns a Broken starter and a sound one; both are saved.</summary>
        private IEnumerator<object> BrokenStarterSave()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem();
            ItemEntityWeapon weapon = Equip(main, Firearm("Musket"));
            ProductItems.BindBattered(weapon, main);
            UnitEntityData target = SpawnHostile(main, Near(2f, 0f));
            SetState(weapon, StateOf(1, "Normal"));
            Record["sound"] = BrokenNumbers(main, target, weapon);
            SetState(weapon, StateOf(1, "Broken"));
            Record["Broken"] = BrokenNumbers(main, target, weapon);
            Record["state"] = FullState(weapon);
            Expect(OncePenalty(BrokenDelta((JObject)Record["sound"], (JObject)Record["Broken"])), "Broken before the save");
            observer.Units.Remove(target);
            RemoveWitness(target);
            spawned.Remove(target);
            yield return GameSeconds(0.3);
        }

        private IEnumerator<object> BrokenStarterLoad()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemEntityWeapon weapon = main.Body.PrimaryHand.MaybeWeapon;
            Record["state"] = FullState(weapon);
            Expect(weapon != null && (string)FullState(weapon)["condition"] == "Broken" && (int)FullState(weapon)["loadedRounds"] == 1, "the saved state did not return");
            Expect(ReferenceEquals(ProductItems.BatteredOwner(weapon), main), "the owner did not return");
            UnitEntityData borrower = Gunslinger("BrokenBorrower", Near(1.5f, 1f), 5, 14), target = SpawnHostile(main, Near(2.5f, 0f));
            borrower.IsBrainActive = target.IsBrainActive = false;
            yield return GameSeconds(0.3);
            JObject broken = BrokenNumbers(main, target, weapon);
            Record["Broken"] = broken;
            main.Body.PrimaryHand.RemoveItem();
            weapon.Collection?.Remove(weapon);
            borrower.Body.PrimaryHand.InsertItem(weapon);
            observer.Shooters.Add(borrower);
            Fight(borrower, target);
            yield return GameSeconds(0.3);
            foreach (object wait in BrokenShot(borrower, target, weapon, 15, Row(Record, "the borrower fires it"))) yield return wait;
            Expect((int)Record["the borrower fires it"]["rolls"] == 0 || !(bool)Record["the borrower fires it"]["hit"], "the borrower hit with the Broken starter after the load");
            Expect((int)FullState(weapon)["loadedRounds"] == 1, "the refused shot used the round");
            borrower.Body.PrimaryHand.RemoveItem();
            weapon.Collection?.Remove(weapon);
            main.Body.PrimaryHand.InsertItem(weapon);
            Expect(JToken.DeepEquals(broken, BrokenNumbers(main, target, weapon)) && (string)FullState(weapon)["condition"] == "Broken", "the owner's real state did not return");
            SetState(weapon, StateOf(1, "Normal"));
            Record["sound"] = BrokenNumbers(main, target, weapon);
            Expect(OncePenalty(BrokenDelta((JObject)Record["sound"], broken)), "Broken after the load");
        }
    }
}
