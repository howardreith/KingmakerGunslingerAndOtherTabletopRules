using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS05: Fire Both Barrels (permission, cost, rolls, misfires, and everything it may not double), and the double-barreled
    /// firearms in the shops, bought from a merchant of an older save and used after another load.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FireBothRuntimeType = "KingmakerGunslinger.Firing.FireBothRuntime";
        private const string OlegTable = "f720440559fc00949900bfa1575196ac";

        private static BlueprintAbility FireBoth() => (BlueprintAbility)ProductStatic(TwoBarrels, "FireBoth");

        private static object[] MagicGuns(string kind) => ((Array)Member(DoubleFamily(kind), "Magic")).Cast<object>().ToArray();

        /// <summary>"plain", "plus1" … "plus5", "reliable1" … "reliable5".</summary>
        private static BlueprintItemWeapon DoubleGun(string kind, string variant)
        {
            if (variant == "plain") return DoubleGun(kind);
            bool reliable = variant.StartsWith("reliable", StringComparison.Ordinal);
            int bonus = variant[variant.Length - 1] - '0';
            return (BlueprintItemWeapon)Member(MagicGuns(kind).Single(entry => (bool)Member(Member(entry, "Spec"), "Reliable") == reliable &&
                (int)Member(Member(entry, "Spec"), "ActualEnhancement") == bonus), "Item");
        }

        /// <summary>The product's own answer for this character now.</summary>
        private static string FireBothAnswer(UnitEntityData unit, bool automatic)
        {
            var arguments = new object[] { unit.Descriptor, automatic, null };
            return Product(FireBothRuntimeType).GetMethods(Any).Single(value => value.Name == "Evaluate" && value.GetParameters().Length == 3).Invoke(null, arguments).ToString();
        }

        private static string FireBothReason(UnitEntityData unit)
        {
            var data = new AbilityData(unit.Descriptor.Abilities.GetAbility(FireBoth()));
            return data.IsAvailable ? "available" : data.GetUnavailableReason();
        }

        private static long Explosions() => Convert.ToInt64(ProductStatic("KingmakerGunslinger.Explosions.FirearmExplosionRuntimeDiagnostics", "Scheduled"));

        /// <summary>A shooter and a sturdy target who stand still.</summary>
        private UnitEntityData Duel(string label, Vector3 from, Vector3 at, int levels, out UnitEntityData target, int targetLevels = 0)
        {
            UnitEntityData actor = Gunslinger(label, from, levels, 14);
            target = SpawnHostile(actor, at);
            if (targetLevels > 0) Level(target, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass), null, targetLevels);
            actor.IsBrainActive = target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            foreach (UnitEntityData unit in new[] { actor, target }) unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            actor.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
            actor.Descriptor.AddFact(FeatureNamed("PreciseShot"));
            observer.Shooters.Add(actor);
            return actor;
        }

        private IEnumerable<object> EndDuel(params UnitEntityData[] units)
        {
            CancelNatural();
            observer.Naturals.Clear();
            foreach (UnitEntityData unit in units)
            {
                unit.Commands.InterruptAll(true);
                unit.CombatState.LeaveCombat();
                observer.Units.Remove(unit);
                observer.Shooters.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
            foreach (UnitEntityData unit in Game.Instance.State.Units.Where(value => value.IsInCombat).ToArray()) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
            Game.Instance.Player.UpdateIsInCombat();
            yield return GameSeconds(0.4);
        }

        private ItemEntityWeapon HoldDouble(UnitEntityData actor, BlueprintItemWeapon blueprint, object state)
        {
            ItemEntityWeapon gun = Equip(actor, blueprint);
            actor.View.HandsEquipment.UpdateAll();
            SetState(gun, state);
            return gun;
        }

        /// <summary>One Fire Both Barrels through the game's own ability command, with the natural rolls of the two shots fixed.</summary>
        private IEnumerable<object> FireBothOnce(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon gun, JObject row, params int[] naturals)
        {
            Fight(actor, target);
            yield return GameSeconds(0.3);
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            row["before"] = Barrels(gun);
            int plain = (int)BrokenNumbers(actor, target, gun)["attack"], shots = observer.Shots.Count;
            long explosions = Explosions();
            observer.Naturals.Clear();
            foreach (int natural in naturals) observer.Naturals.Enqueue(natural);
            UnitUseAbility command = Use(actor, FireBoth(), target, row);
            row["action"] = command.Type.ToString();
            double began = Now();
            yield return Until("Fire Both Barrels", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 10, 40);
            row["standardActionUsed"] = actor.CombatState.Cooldown.StandardAction > 0f;
            yield return GameSeconds(0.6);
            observer.Naturals.Clear();
            CancelNatural();
            row["result"] = command.Result.ToString();
            row["after"] = Barrels(gun);
            row["explosions"] = Explosions() - explosions;
            row["muzzle"] = LastMuzzle(actor, gun);
            row["rolls"] = new JArray(observer.Shots.Skip(shots).Select(shot => (object)new JObject
            {
                ["natural"] = (int)shot.Key.Roll, ["toPlainAttack"] = shot.Key.AttackBonus - plain, ["hit"] = shot.Key.IsHit, ["critical"] = shot.Key.IsCriticalConfirmed,
                ["sameTarget"] = ReferenceEquals(shot.Key.Target, target), ["sameGun"] = ReferenceEquals(shot.Key.Weapon, gun), ["withoutMisfire"] = shot.Value["completedWithoutMisfire"]
            }).ToArray());
        }

        private void ExpectBoth(JObject row, string title, string after)
        {
            JToken[] rolls = row["rolls"].ToArray();
            Expect(rolls.Length == 2 && rolls.All(value => (bool)value["sameTarget"] && (bool)value["sameGun"] && (int)value["toPlainAttack"] == -4), title + ": not two attacks at -4 on one target");
            Expect((string)row["after"] == after, title + ": the firearm is " + row["after"] + ", not " + after);
            Expect((string)row["action"] == UnitCommand.CommandType.Standard.ToString(), title + ": not a standard action");
        }

        // ---- GS05-B: permission and cost ----

        private IEnumerator<object> FireBothRules()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["rules"] = rows;
            BlueprintAbility both = FireBoth();
            foreach (string kind in DoubleKinds)
            {
                var row = new JObject();
                rows[kind] = row;
                UnitEntityData actor = Duel("FireBoth", from, near, 7, out UnitEntityData target, 4);
                ItemEntityWeapon gun = HoldDouble(actor, DoubleGun(kind), TwoRounds("ball", "ball", 2));
                yield return GameSeconds(0.3);

                JObject legal = Row2(row, "two rounds");
                foreach (object wait in FireBothOnce(actor, target, gun, legal, 15, 15)) yield return wait;
                ExpectBoth(legal, kind + ", two rounds", "empty, Normal");
                Expect((bool)legal["standardActionUsed"] && (string)legal["muzzle"]["marker"] == "MuzzleFirst", kind + ": the standard action or the last muzzle");

                // What it refuses, with the reason shown to the player and nothing spent.
                JObject refused = Row2(row, "refusals");
                foreach (var one in new[] { Tuple.Create("one round", TwoRounds("ball", null, 1)), Tuple.Create("no round", TwoRounds(null, null, 1)), Tuple.Create("wrecked", TwoRounds(null, null, 1, "Wrecked")) })
                {
                    SetState(gun, one.Item2);
                    string held = Barrels(gun), reason = FireBothReason(actor);
                    refused[one.Item1] = new JObject { ["reason"] = reason, ["before"] = held, ["after"] = Barrels(gun) };
                    Expect(reason != "available" && !string.IsNullOrEmpty(reason) && Barrels(gun) == held, kind + ", " + one.Item1 + ": not refused with a reason");
                }
                SetState(gun, TwoRounds("ball", "ball", 1));
                var data = new AbilityData(actor.Descriptor.Abilities.GetAbility(both));
                refused["friend"] = data.CanTarget(new TargetWrapper(Game.Instance.Player.MainCharacter.Value));
                refused["self"] = data.CanTarget(new TargetWrapper(actor));
                refused["point"] = data.CanTarget(new TargetWrapper(near));
                refused["enemy"] = data.CanTarget(new TargetWrapper(target));
                Expect(!(bool)refused["friend"] && !(bool)refused["self"] && !(bool)refused["point"] && (bool)refused["enemy"], kind + ": the allowed targets");

                // Stopped before it acts, then replaced by another order: no round, no roll.
                foreach (string how in new[] { "stopped", "another order" })
                {
                    JObject stopped = Row2(row, how);
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    int shots = observer.Shots.Count;
                    UnitUseAbility command = Use(actor, both, target, stopped);
                    yield return Until("the order to begin", () => command.IsStarted || command.IsFinished, 15);
                    stopped["acted"] = command.IsActed;
                    if (how == "stopped") actor.Commands.InterruptAll(true);
                    else actor.Commands.Run(new UnitMoveTo(actor.Position + (from - near).normalized * 0.8f, 0.1f));
                    yield return GameSeconds(1.5);
                    stopped["result"] = command.Result.ToString();
                    stopped["rolls"] = observer.Shots.Count - shots;
                    stopped["after"] = Barrels(gun);
                    Expect(!(bool)stopped["acted"] && (int)stopped["rolls"] == 0 && (string)stopped["after"] == "ball/ball next 1, Normal", kind + ", " + how + ": the interrupted order cost a round");
                    actor.Commands.InterruptAll(true);
                }

                // The first shot kills: the second leaves too, at the same target, and the kill gives grit once.
                JObject lethal = Row2(row, "first shot kills");
                target.Descriptor.Damage = target.MaxHP - 1;
                actor.Descriptor.Resources.Spend(Blueprint<BlueprintAbilityResource>("grit"), Grit(actor));
                foreach (object wait in FireBothOnce(actor, target, gun, lethal, 15, 15)) yield return wait;
                yield return GameSeconds(0.5);
                ExpectBoth(lethal, kind + ", first shot kills", "empty, Normal");
                lethal["targetDead"] = target.Descriptor.State.IsDead || target.HPLeft <= 0;
                lethal["grit"] = Grit(actor);
                Expect((bool)lethal["targetDead"] && (int)lethal["grit"] == 1, kind + ": the kill did not give exactly one grit");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // The wrong hand: a single pistol in the main hand, the double one in the other.
            JObject hands = Row2(rows, "off hand");
            UnitEntityData twin = DualWitness("FireBothHands", from, near, out UnitEntityData foe, out ItemEntityWeapon single, out ItemEntityWeapon replaced, 7);
            twin.Body.SecondaryHand.RemoveItem(false);
            replaced.Dispose();
            var second = new ItemEntityWeapon(DoubleGun("DoubleBarreledPistol"));
            twin.Body.SecondaryHand.InsertItem(second);
            twin.View.HandsEquipment.UpdateAll();
            SetRounds(single, true);
            SetState(second, TwoRounds("ball", "ball", 1));
            twin.Descriptor.AddFact(FeatureNamed("PreciseShot"));
            yield return GameSeconds(0.4);
            hands["main hand selected"] = FireBothReason(twin);
            Expect((string)hands["main hand selected"] != "available", "Fire Both is offered for a single pistol");
            SelectionToggle(twin).IsOn = true;
            yield return GameSeconds(0.4);
            hands["off hand selected"] = FireBothReason(twin);
            Expect((string)hands["off hand selected"] == "available", "Fire Both is not offered for the selected off-hand pistol");
            JObject offHand = Row2(hands, "shots");
            foreach (object wait in FireBothOnce(twin, foe, second, offHand, 15, 15)) yield return wait;
            hands["main pistol after"] = Loaded(single);
            Expect(offHand["rolls"].Count() == 2 && (string)offHand["after"] == "empty, Normal" && (bool)hands["main pistol after"] && (bool)offHand["muzzle"]["offHand"], "the off-hand pistol did not fire both of its own barrels");
            foreach (object wait in EndDuel(foe, twin)) yield return wait;

            // A foe beside the shooter reacts to Fire Both as it does to one shot.
            JObject provoked = Row2(rows, "provocation");
            foreach (string how in new[] { "one shot", "fire both" })
            {
                UnitEntityData actor = Duel("Provoker", from, from + (to - from).normalized * 1.4f, 7, out UnitEntityData beside, 4);
                Equip(beside, PlainWeapon(WeaponCategory.Longsword));
                ItemEntityWeapon gun = HoldDouble(actor, DoubleGun("DoubleBarreledPistol"), TwoRounds("ball", "ball", 1));
                Fight(actor, beside);
                yield return GameSeconds(0.5);
                observer.Units.Add(actor);
                beside.CombatState.AttackOfOpportunityCount = 3;
                beside.CombatState.Cooldown.AttackOfOpportunity = 0f;
                int before = observer.AttackRolls.Count;
                JObject one = Row2(provoked, how);
                if (how == "one shot") foreach (object wait in BrokenShot(actor, beside, gun, 15, one)) yield return wait;
                else foreach (object wait in FireBothOnce(actor, beside, gun, one, 15, 15)) yield return wait;
                yield return GameSeconds(1.5);
                one["reactions"] = observer.AttackRolls.Count - before;
                foreach (object wait in EndDuel(beside, actor)) yield return wait;
            }
            Expect((int)provoked["one shot"]["reactions"] == 1 && (int)provoked["fire both"]["reactions"] == 1, "the reactions to one shot and to Fire Both are " +
                provoked["one shot"]["reactions"] + " and " + provoked["fire both"]["reactions"]);
        }

        // ---- GS05-C: misfires ----

        private IEnumerator<object> FireBothMisfires()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["misfires"] = rows;
            foreach (string kind in DoubleKinds)
                foreach (string variant in new[] { "plain", "reliable1" })
                {
                    UnitEntityData actor = Duel("BothMisfire", from, near, 7, out UnitEntityData target);
                    ItemEntityWeapon gun = null;
                    // The highest number that misfires on a sound plain gun: Reliable lowers it by one.
                    int edge = kind == "DoubleBarreledPistol" ? 2 : 3;
                    foreach (var one in new[] {
                        Tuple.Create("Normal", 15, 1, 1), Tuple.Create("Normal", 1, 15, 1), Tuple.Create("Normal", 1, 1, 2), Tuple.Create("Normal", 20, 20, 0), Tuple.Create("Normal", edge, edge, variant == "plain" ? 2 : 0),
                        Tuple.Create("Broken", 15, 1, 1), Tuple.Create("Broken", 1, 15, 1), Tuple.Create("Broken", 1, 1, 2), Tuple.Create("Broken", 20, 20, 0) })
                    {
                        string title = kind + ", " + variant + ", " + one.Item1 + ", " + one.Item2 + "/" + one.Item3;
                        JObject row = Row2(rows, title);
                        gun = HoldDouble(actor, DoubleGun(kind, variant), TwoRounds("ball", "ball", 1, one.Item1));
                        yield return GameSeconds(0.3);
                        actor.Descriptor.Damage = target.Descriptor.Damage = 0;
                        foreach (object wait in FireBothOnce(actor, target, gun, row, one.Item2, one.Item3)) yield return wait;
                        string after = one.Item4 == 0 ? one.Item1 : one.Item1 == "Normal" ? "Broken" : "Wrecked";
                        ExpectBoth(row, title, "empty, " + after);
                        Expect(row["rolls"].Count(value => !(bool)value["withoutMisfire"]) == one.Item4, title + ": the number of misfires");
                        Expect((int)row["explosions"] == (after == "Wrecked" ? 1 : 0), title + ": " + row["explosions"] + " explosions");
                        if (one.Item4 == 0 || after != "Broken") continue;

                        // The broken gun waits for the player; the next order of the player fires it again.
                        SetState(gun, TwoRounds("ball", "ball", 1, "Broken"));
                        row["automatic"] = FireBothAnswer(actor, true);
                        row["ordered"] = FireBothAnswer(actor, false);
                        Expect((string)row["automatic"] == "HeldAfterMisfire" && (string)row["ordered"] == "None", title + ": the broken gun does not wait for an order");
                        if (one.Item2 != 1 || one.Item3 != 1) continue;
                        JObject next = Row2(row, "next order");
                        foreach (object wait in FullAttackRecorded(actor, target, next)) yield return wait;
                        next["after"] = Barrels(gun);
                        Expect(next["attackRolls"].Any(), title + ": a new order does not fire");
                    }
                    foreach (object wait in EndDuel(target, actor)) yield return wait;
                }

            // Two different loads: each round misfires by its own number, and only its own.
            UnitEntityData shooter = Duel("BothMixed", from, near, 7, out UnitEntityData mark);
            JObject mixed = Row2(rows, "ball and paper, 3/3");
            ItemEntityWeapon pistol = HoldDouble(shooter, DoubleGun("DoubleBarreledPistol"), TwoRounds("ball", "paper", 1));
            foreach (object wait in FireBothOnce(shooter, mark, pistol, mixed, 3, 3)) yield return wait;
            ExpectBoth(mixed, "ball and paper", "empty, Broken");
            Expect((bool)mixed["rolls"][0]["withoutMisfire"] && !(bool)mixed["rolls"][1]["withoutMisfire"], "the paper cartridge did not misfire by its own number");
            foreach (object wait in EndDuel(mark, shooter)) yield return wait;
        }

        // ---- GS05-D: what it may not double ----

        private IEnumerator<object> FireBothRiders()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var rows = new JObject();
            Record["riders"] = rows;
            BlueprintItemWeapon twoBarrels = DoubleGun("DoubleBarreledPistol");

            // Haste and Rapid Shot add nothing to it, and add their one attack to an ordinary full attack.
            {
                UnitEntityData actor = Duel("BothHaste", from, near, 1, out UnitEntityData target);
                actor.Descriptor.AddBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff), actor, TimeSpan.FromMinutes(2));
                ItemEntityWeapon gun = HoldDouble(actor, twoBarrels, TwoRounds("ball", "ball", 1));
                JObject hasted = Row2(rows, "haste");
                foreach (object wait in FireBothOnce(actor, target, gun, hasted, 15, 15)) yield return wait;
                ExpectBoth(hasted, "Haste", "empty, Normal");
                SetState(gun, TwoRounds("ball", "ball", 1));
                JObject full = Row2(rows, "haste, full attack");
                foreach (object wait in FullAttackRecorded(actor, target, full)) yield return wait;
                full["after"] = Barrels(gun);
                Expect(full["attackRolls"].Count() == 2 && ((string)full["after"]).StartsWith("empty", StringComparison.Ordinal), "a hasted full attack at +1 did not fire two single rounds");
                foreach (var buff in actor.Descriptor.Buffs.RawFacts.Where(value => value.Blueprint.AssetGuid == NativeHasteBuff).ToArray()) actor.Descriptor.RemoveFact(buff);
                actor.Descriptor.AddFact(FeatureNamed("RapidShotFeature", "RapidShot"));
                foreach (ActivatableAbility toggle in actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>().Where(value => value.Blueprint.name.IndexOf("RapidShot", StringComparison.OrdinalIgnoreCase) >= 0)) toggle.IsOn = true;
                yield return GameSeconds(0.5);
                SetState(gun, TwoRounds("ball", "ball", 1));
                JObject rapid = Row2(rows, "rapid shot");
                foreach (object wait in FireBothOnce(actor, target, gun, rapid, 15, 15)) yield return wait;
                Expect(rapid["rolls"].Count() == 2 && (string)rapid["after"] == "empty, Normal", "Rapid Shot changed the number of shots of Fire Both");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Two hits of one Fire Both count as two hits for Twin Shot Knockdown.
            {
                UnitEntityData actor = Duel("BothTwin", from, near, 11, out UnitEntityData target);
                actor.Descriptor.Progression.Features.AddFeature(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TwinShotFeatureGuid));
                ItemEntityWeapon gun = HoldDouble(actor, twoBarrels, TwoRounds("ball", "ball", 1));
                JObject twin = Row2(rows, "twin shot knockdown");
                foreach (object wait in FireBothOnce(actor, target, gun, twin, 15, 15)) yield return wait;
                twin["hitCount"] = JToken.FromObject(Product("KingmakerGunslinger.Archetypes.TwinShotKnockdownRuntime").GetMethod("HitCount", Any).Invoke(null, new object[] { actor, target }));
                twin["prone"] = target.Descriptor.State.Prone.Active || target.Descriptor.State.Prone.ShouldBeActive;
                Expect((int)twin["hitCount"] >= 2 || (bool)twin["prone"], "the two hits did not count for Twin Shot Knockdown");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Dead Shot fires one round of the two.
            {
                UnitEntityData actor = Duel("DeadShotTwo", from, near, 19, out UnitEntityData target);
                var deadShot = (BlueprintAbility)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "DeadShot"), "Ability");
                ItemEntityWeapon gun = HoldDouble(actor, twoBarrels, TwoRounds("ball", "ball", 1));
                Fight(actor, target);
                yield return GameSeconds(0.3);
                JObject dead = Row2(rows, "dead shot");
                UnitUseAbility command = Use(actor, deadShot, target, dead);
                yield return Finished(command);
                yield return GameSeconds(0.5);
                dead["after"] = Barrels(gun);
                dead["result"] = command.Result.ToString();
                Expect(((string)dead["after"]).StartsWith("-/ball next 2", StringComparison.Ordinal), "Dead Shot did not spend exactly the selected round: " + dead["after"]);
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Two double pistols: every attack takes one round of its own pistol, and Fire Both only the selected pistol.
            {
                UnitEntityData actor = Duel("TwoDoubles", from, near, 7, out UnitEntityData target);
                HandlingFeats(actor);
                AddFeat(actor, TwoWeaponFightingFeat);
                ItemEntityWeapon main = HoldDouble(actor, twoBarrels, TwoRounds("ball", "ball", 1));
                var off = new ItemEntityWeapon(twoBarrels);
                actor.Body.SecondaryHand.InsertItem(off);
                actor.View.HandsEquipment.UpdateAll();
                SetState(off, TwoRounds("ball", "ball", 1));
                JObject pair = Row2(rows, "two double pistols");
                foreach (object wait in FullAttackRecorded(actor, target, pair)) yield return wait;
                pair["main"] = Barrels(main);
                pair["off"] = Barrels(off);
                Expect(pair["attackRolls"].Count() == 3 && (string)pair["main"] == "empty, Normal" && (string)pair["off"] == "-/ball next 2, Normal", "two double pistols did not make two and one attacks with their own rounds");
                SetState(main, TwoRounds("ball", "ball", 1));
                SetState(off, TwoRounds("ball", "ball", 1));
                JObject one = Row2(rows, "two double pistols, fire both");
                foreach (object wait in FireBothOnce(actor, target, main, one, 15, 15)) yield return wait;
                one["off"] = Barrels(off);
                Expect(one["rolls"].Count() == 2 && (string)one["after"] == "empty, Normal" && (string)one["off"] == "ball/ball next 1, Normal", "Fire Both used the other pistol");
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }

            // Infused rounds: one infused shot a round, whichever way the gun is fired.
            var ammunition = new AmmunitionScope();
            try
            {
                ammunition.Exactly(20, 20, 0);
                UnitEntityData chemist = SpawnFriendly("BothInfused", from), target = SpawnHostile(chemist, near);
                chemist.Descriptor.Stats.Intelligence.BaseValue = 20;
                Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ChemistArchetype(), 9);
                chemist.IsBrainActive = target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                chemist.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
                observer.Shooters.Add(chemist);
                ItemEntityWeapon gun = HoldDouble(chemist, twoBarrels, TwoRounds(null, null, 1));
                Action<bool, bool> load = (first, second) =>
                {
                    SetState(gun, TwoRounds(null, null, 1));
                    foreach (bool infused in new[] { first, second })
                    {
                        Toggle(chemist).IsOn = infused;
                        ProductReload(chemist, ammunition.Powder, ammunition.Ball);
                    }
                };
                Func<int> present = () => LayersOf(gun).Count(value => (string)value["status"] == "Present");

                load(true, true);
                JObject two = Row2(rows, "two infused rounds");
                two["loaded"] = Barrels(gun);
                two["infused"] = present();
                two["fire both"] = FireBothAnswer(chemist, false);
                two["reason"] = FireBothReason(chemist);
                Expect((int)two["infused"] == 2 && (string)two["fire both"] == "TwoInfusions", "two infused rounds are not refused");
                foreach (object wait in FullAttackRecorded(chemist, target, two)) yield return wait;
                two["after"] = Barrels(gun);
                two["infused after"] = present();
                Expect(two["attackRolls"].Count() == 1 && (string)two["after"] == "-/ball next 2, Normal" && (int)two["infused after"] == 1, "a full attack fired a second infused round, or lost it");
                chemist.Commands.InterruptAll(true);
                yield return GameSeconds(7);

                load(false, true);
                JObject single = Row2(rows, "one infused round");
                single["infused"] = present();
                foreach (object wait in FireBothOnce(chemist, target, gun, single, 15, 15)) yield return wait;
                single["infused after"] = present();
                ExpectBoth(single, "one infused round", "empty, Normal");
                load(false, true);
                single["again in this round"] = FireBothAnswer(chemist, false);
                load(false, false);
                single["ordinary rounds in this round"] = FireBothAnswer(chemist, false);
                Expect((int)single["infused"] == 1 && (int)single["infused after"] == 0 && (string)single["again in this round"] == "InfusionSpent" && (string)single["ordinary rounds in this round"] == "None", "the limit of one infused shot a round");
                foreach (object wait in EndDuel(target, chemist)) yield return wait;
            }
            finally { ammunition.Dispose(); }

            // A spell held for the next shot is delivered once.
            {
                UnitPartMagus part;
                UnitEntityData actor = Archer(out part, from), target = Dummy(actor, near);
                observer.Shooters.Add(actor);
                actor.Stats.AdditionalAttackBonus.BaseValue = 60;
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                ItemEntityWeapon gun = HoldDouble(actor, twoBarrels, TwoRounds("ball", "ball", 1));
                foreach (object wait in SetMagus(actor, part, false)) yield return wait;
                var snowball = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("9f10909f0be1f5141bf1c102041f93d9");
                WatchRepairs(actor);
                JObject strike = Row2(rows, "held spell");
                part.SetEldritchArcherSpell(Prepare(part.Spellbook, snowball, 1).Spell);
                strike["held"] = PendingSpell(part);
                foreach (object wait in FireBothOnce(actor, target, gun, strike, 15, 15)) yield return wait;
                yield return GameSeconds(1);
                strike["heldAfter"] = PendingSpell(part);
                strike["spellDamage"] = repairWatch.Damage.Count(value => ((string)value["kind"]).StartsWith("spell:", StringComparison.Ordinal));
                strike["weaponDamage"] = repairWatch.Damage.Count(value => (string)value["kind"] == "weapon");
                Expect(strike["rolls"].Count() == 2 && (int)strike["spellDamage"] <= 1, "a held spell was delivered more than once");
                part.SetEldritchArcherSpell(null);
                foreach (object wait in EndDuel(target, actor)) yield return wait;
            }
        }

        // ---- GS05-E: shops ----

        private static readonly Tuple<string, string, string[]>[] DoubleShops =
        {
            Tuple.Create("Oleg", OlegTable, new[] { "DoubleBarreledPistol/plain", "DoubleBarreledMusket/plain" }),
            Tuple.Create("capital", "5450d563aab78134196ee9a932e88671", new[] { "DoubleBarreledPistol/plain", "DoubleBarreledMusket/plain", "DoubleBarreledPistol/plus1", "DoubleBarreledMusket/plus1" })
        };

        private static BlueprintItemWeapon NamedGun(string name) => DoubleGun(name.Split('/')[0], name.Split('/')[1]);

        private static BlueprintItem[] EveryDoubleGun() => DoubleKinds.SelectMany(kind => MagicGuns(kind).Select(entry => (BlueprintItem)Member(entry, "Item")).Concat(new BlueprintItem[] { DoubleGun(kind) })).ToArray();

        /// <summary>What one table sells of these firearms now, and how much else.</summary>
        private static JObject Counter(string guid)
        {
            ItemsCollection goods = Game.Instance.Player.SharedVendorTables.GetTable(ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>(guid));
            BlueprintItem[] owned = EveryDoubleGun();
            return new JObject
            {
                ["guns"] = new JObject(goods.Where(item => owned.Contains(item.Blueprint)).GroupBy(item => item.Blueprint.name).OrderBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => new JProperty(group.Key, group.Sum(item => item.Count)))),
                ["otherGoods"] = goods.Where(item => !owned.Contains(item.Blueprint)).Sum(item => item.Count)
            };
        }

        private static JObject Guns(params string[] names) => new JObject(names.Select(name => NamedGun(name).name).OrderBy(name => name, StringComparer.Ordinal).Select(name => new JProperty(name, 1)));

        private static IDictionary KnownAt(BlueprintSharedVendorTable table)
        {
            SharedVendorTables vendors = Game.Instance.Player.SharedVendorTables;
            Type data = typeof(SharedVendorTables).GetNestedType("TableData", Any);
            object found = ((IList)typeof(SharedVendorTables).GetField("m_PersistentTables", Any).GetValue(vendors)).Cast<object>().Single(value => ReferenceEquals(data.GetField("Table", Any).GetValue(value), table));
            return (IDictionary)data.GetField("KnownItems", Any).GetValue(found);
        }

        /// <summary>A merchant nobody visited yet has the firearms; then both tables are put back to what a save from before them holds.</summary>
        private IEnumerator<object> DoubleShopOlder()
        {
            Game.Instance.IsPaused = true;
            Record["published"] = (string)ProductStatic("KingmakerGunslinger.Firearms.DoubleBarreledStock", "Status");
            var rows = new JObject();
            Record["shops"] = rows;
            BlueprintItem[] owned = EveryDoubleGun();
            Record["registered"] = owned.Length;
            foreach (var shop in DoubleShops)
            {
                BlueprintSharedVendorTable table = ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>(shop.Item2);
                JObject row = Row2(rows, shop.Item1);
                row["rows"] = new JArray(table.ComponentsArray.OfType<LootItemsPackFixed>().Where(value => value.name.StartsWith("$KMG_DoubleBarreledStock_", StringComparison.Ordinal)).Select(value => value.name).ToArray());
                row["first look"] = Counter(shop.Item2);
                Expect(JToken.DeepEquals(row["first look"]["guns"], Guns(shop.Item3)), shop.Item1 + ": the stock on the first look is not one of each");
                ItemsCollection goods = Game.Instance.Player.SharedVendorTables.GetTable(table);
                foreach (ItemEntity item in goods.Where(value => owned.Contains(value.Blueprint)).ToArray()) goods.Remove(item);
                IDictionary known = KnownAt(table);
                foreach (BlueprintItem item in owned) known.Remove(item);
                row["as an older save"] = Counter(shop.Item2);
                Expect(!row["as an older save"]["guns"].Any(), shop.Item1 + ": the older stock was not prepared");
            }
            yield return null;
        }

        /// <summary>Better Vendors' own weapon tiers at Military rank 3 (+1 and +2), on top of the fixed stock, once. The kingdom is a stand-in.</summary>
        private IEnumerator<object> DoubleShopProvider()
        {
            Player player = Game.Instance.Player;
            Kingmaker.Kingdom.KingdomState before = player.Kingdom;
            string capital = DoubleShops[1].Item2;
            UnitEntityData smith = Shopkeeper(capital);
            yield return Until("the merchant", () => { Game.Instance.IsPaused = false; return smith.IsInState; }, 15);
            smith.IsBrainActive = false;
            Game.Instance.IsPaused = true;
            try
            {
                var constructor = typeof(Kingmaker.Kingdom.KingdomState).GetConstructors(Any).Single(value => value.GetParameters().Length == 1);
                var kingdom = (Kingmaker.Kingdom.KingdomState)constructor.Invoke(new[] { Activator.CreateInstance(constructor.GetParameters()[0].ParameterType) });
                kingdom.Stats.Military.Rank = 3;
                player.Kingdom = kingdom;
                string[] tiers = DoubleKinds.SelectMany(kind => MagicGuns(kind).Where(entry => (int)Member(Member(entry, "Spec"), "ActualEnhancement") <= 2).Select(entry => ((BlueprintItem)Member(entry, "Item")).name)).ToArray();
                Record["fixed"] = Counter(capital);
                Action visit = () => { Game.Instance.Vendor.BeginTrading(smith); Game.Instance.Vendor.EndTraiding(); };
                visit();
                JObject first = Counter(capital);
                Record["first visit"] = first;
                visit();
                Record["second visit"] = Counter(capital);
                Expect(tiers.Length == 8 && tiers.All(name => (int?)first["guns"][name] - ((int?)Record["fixed"]["guns"][name] ?? 0) == 5), "Better Vendors did not add five of each tier it has reached");
                Expect(first["guns"].Count() == tiers.Length + DoubleKinds.Length, "a tier beyond the rank is sold");
                Expect(JToken.DeepEquals(first, Record["second visit"]), "a second visit changed the stock");
            }
            finally { player.Kingdom = before; }
            smith.Descriptor.Remove<UnitPartVendor>();
            smith.Destroy();
            yield return Until("the merchant to leave", () => { Game.Instance.IsPaused = false; return !smith.IsInState; }, 15);
            Game.Instance.IsPaused = true;
        }

        private UnitEntityData Shopkeeper(string table)
        {
            UnitEntityData seller = Game.Instance.EntityCreator.SpawnUnit(Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter,
                Game.Instance.Player.MainCharacter.Value.Position + Vector3.right * 2f, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            seller.Descriptor.Ensure<UnitPartVendor>().SetSharedInventory(ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>(table));
            return seller;
        }

        /// <summary>One deal through the game's own trade logic.</summary>
        private static JObject Trade(UnitEntityData seller, string table, BlueprintItemWeapon buy, ItemEntity sell)
        {
            Game game = Game.Instance;
            ItemsCollection goods = game.Player.SharedVendorTables.GetTable(ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>(table));
            var held = new HashSet<ItemEntity>(game.Player.Inventory.Items);
            long money = game.Player.Money;
            game.Vendor.BeginTrading(seller);
            if (buy != null) game.Vendor.AddForBuy(goods.First(item => ReferenceEquals(item.Blueprint, buy)), 1);
            if (sell != null) game.Vendor.AddForSell(sell, 1);
            game.Vendor.Deal();
            game.Vendor.EndTraiding();
            ItemEntity got = game.Player.Inventory.Items.FirstOrDefault(item => !held.Contains(item));
            return new JObject { ["paid"] = money - game.Player.Money, ["got"] = got == null ? null : got.Blueprint.name, ["price"] = buy == null ? 0 : buy.Cost,
                ["enchantments"] = got == null ? null : new JArray(got.Enchantments.Select(value => value.Blueprint.name).ToArray()) };
        }

        /// <summary>The older save in a new process: each firearm arrives once, is bought, loaded, fired and sold, and survives a rest.</summary>
        private IEnumerator<object> DoubleShopVisit()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            var rows = new JObject();
            Record["shops"] = rows;
            foreach (var shop in DoubleShops)
            {
                rows[shop.Item1] = new JObject { ["arrived"] = Counter(shop.Item2) };
                Expect(JToken.DeepEquals(rows[shop.Item1]["arrived"]["guns"], Guns(shop.Item3)), shop.Item1 + ": the older save did not get one of each");
            }
            UnitEntityData oleg = Shopkeeper(OlegTable), smith = Shopkeeper(DoubleShops[1].Item2);
            yield return Until("the merchants", () => { game.IsPaused = false; return oleg.IsInState && smith.IsInState; }, 15);
            oleg.IsBrainActive = smith.IsBrainActive = false;
            game.Player.GainMoney(100000);
            JObject pistol = Trade(oleg, OlegTable, DoubleGun("DoubleBarreledPistol"), null), musket = Trade(smith, DoubleShops[1].Item2, DoubleGun("DoubleBarreledMusket", "plus1"), null);
            Record["purchases"] = new JObject { ["pistol"] = pistol, ["musket"] = musket };
            Expect((string)pistol["got"] == DoubleGun("DoubleBarreledPistol").name && (long)pistol["paid"] > 0 && (string)musket["got"] == DoubleGun("DoubleBarreledMusket", "plus1").name && (long)musket["paid"] > 0 &&
                musket["enchantments"].Count() == NamedGun("DoubleBarreledMusket/plus1").Enchantments.Count(), "a purchase was not made or paid");

            // The bought pistol is loaded and fired by a party member; a bought plain musket goes back to the smith.
            UnitEntityData owner = StarterCompanion(Near(2f, 0f));
            Level(owner, Blueprint<BlueprintCharacterClass>("class"), null, 5);
            owner.IsBrainActive = false;
            ItemEntityWeapon bought = game.Player.Inventory.Items.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, DoubleGun("DoubleBarreledPistol")));
            if (owner.Body.PrimaryHand.HasItem) owner.Body.PrimaryHand.RemoveItem(false);
            owner.Body.PrimaryHand.InsertItem(bought);
            game.Player.Inventory.Add(Ammo("BlackPowder"), 6);
            game.Player.Inventory.Add(Ammo("LeadBall"), 6);
            JObject use = Row2(Record, "use");
            use["new"] = Barrels(bought);
            use["reloads"] = new JArray(ProductReload(owner, Ammo("BlackPowder"), Ammo("LeadBall")), ProductReload(owner, Ammo("BlackPowder"), Ammo("LeadBall")));
            use["loaded"] = Barrels(bought);
            Expect((string)use["loaded"] == "ball/ball next 1, Normal", "the bought pistol is not loaded by two reloads");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            owner.Position = from;
            UnitEntityData target = SpawnHostile(owner, from + (to - from).normalized * 2.4f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            owner.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
            observer.Shooters.Add(owner);
            JObject both = Row2(use, "fire both");
            foreach (object wait in FireBothOnce(owner, target, bought, both, 15, 1)) yield return wait;
            ExpectBoth(both, "the bought pistol", "empty, Broken");
            observer.Shooters.Remove(owner);
            observer.Units.Remove(target);
            RemoveWitness(target);
            spawned.Remove(target);
            owner.Commands.InterruptAll(true);
            foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat).ToArray()) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
            game.Player.UpdateIsInCombat();
            owner.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 0;

            JObject plain = Trade(smith, DoubleShops[1].Item2, DoubleGun("DoubleBarreledMusket"), null);
            JObject sold = Trade(smith, DoubleShops[1].Item2, null, game.Player.Inventory.Items.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, DoubleGun("DoubleBarreledMusket"))));
            Record["purchases"]["plain musket"] = plain;
            Record["purchases"]["sold back"] = sold;
            Expect((long)plain["paid"] > 0 && (long)sold["paid"] < 0 && -(long)sold["paid"] <= (long)plain["paid"], "selling a firearm back");
            foreach (UnitEntityData seller in new[] { oleg, smith }) { seller.Descriptor.Remove<UnitPartVendor>(); seller.Destroy(); }
            yield return Until("the merchants to leave", () => { game.IsPaused = false; return !oleg.IsInState && !smith.IsInState; }, 15);

            JObject rest = Row2(Record, "rest");
            foreach (object wait in R7NativeRest(owner, Blueprint<BlueprintAbilityResource>("grit"), rest)) yield return wait;
            use["after the rest"] = Barrels(bought);
            Expect(ReferenceEquals(owner.Body.PrimaryHand.MaybeItem, bought), "the bought pistol is no longer in the hand after the rest");
            foreach (var shop in DoubleShops) rows[shop.Item1]["left"] = Counter(shop.Item2);
            Expect(JToken.DeepEquals(rows["Oleg"]["left"]["guns"], Guns("DoubleBarreledMusket/plain")) &&
                JToken.DeepEquals(rows["capital"]["left"]["guns"], Guns("DoubleBarreledPistol/plain", "DoubleBarreledMusket/plain", "DoubleBarreledPistol/plus1")), "what the merchants still have");
            game.IsPaused = true;
        }

        /// <summary>After the next load nothing bought comes back, and what was bought is as it was.</summary>
        private IEnumerator<object> DoubleShopLoaded()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            var rows = new JObject();
            Record["shops"] = rows;
            foreach (var shop in DoubleShops) rows[shop.Item1] = Counter(shop.Item2);
            Expect(JToken.DeepEquals(rows["Oleg"]["guns"], Guns("DoubleBarreledMusket/plain")) &&
                JToken.DeepEquals(rows["capital"]["guns"], Guns("DoubleBarreledPistol/plain", "DoubleBarreledMusket/plain", "DoubleBarreledPistol/plus1")), "a bought firearm came back, or a sold one was doubled");
            ItemEntityWeapon[] kept = game.Player.AllCharacters.Select(unit => unit.Body.PrimaryHand.MaybeWeapon).Concat(game.Player.Inventory.Items.OfType<ItemEntityWeapon>()).Where(item => item != null).Distinct().ToArray();
            ItemEntityWeapon pistol = kept.Single(item => ReferenceEquals(item.Blueprint, DoubleGun("DoubleBarreledPistol"))), musket = kept.Single(item => ReferenceEquals(item.Blueprint, DoubleGun("DoubleBarreledMusket", "plus1")));
            Record["pistol"] = new JObject { ["state"] = Barrels(pistol), ["held"] = pistol.HoldingSlot != null };
            Record["musket"] = new JObject { ["price"] = musket.Blueprint.Cost, ["enchantments"] = new JArray(musket.Enchantments.Select(value => value.Blueprint.name).ToArray()) };
            Expect((string)Record["pistol"]["state"] == "empty, Broken" && (bool)Record["pistol"]["held"], "the bought pistol changed in the save");
            Expect(Record["musket"]["enchantments"].Count() == musket.Blueprint.Enchantments.Count(), "the bought musket lost an enchantment");
            yield return null;
        }
    }
}
