using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS10 and GS11: what a Ghostbane Bullet does to the living, the undead and the incorporeal, and the Graveslinger's features of
    /// levels 1 to 20. Every number comes from the game's own damage, saving throw and attack rules after a real order.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Every damage and every saving throw the targets take, part by part.</summary>
        private sealed class GraveLedger : IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleSavingThrow>
        {
            internal readonly HashSet<UnitEntityData> Targets = new HashSet<UnitEntityData>();
            internal readonly List<JObject> Hits = new List<JObject>(), Saves = new List<JObject>();
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt.Target == null || !Targets.Contains(evt.Target) || evt.ResultDamage == null) return;
                Hits.Add(new JObject
                {
                    ["source"] = evt.Initiator == null ? null : evt.Initiator.Blueprint.name, ["damage"] = evt.Damage, ["fromAttack"] = evt.AttackRoll != null,
                    ["parts"] = new JArray(evt.ResultDamage.Select(value => (object)new JObject
                    {
                        ["type"] = value.Source.GetType().Name, ["dice"] = value.Source.Dice.ToString(), ["bonus"] = value.Source.Bonus,
                        ["enhancement"] = (value.Source as PhysicalDamage)?.EnchantmentTotal, ["ghost"] = (value.Source.Reality & DamageRealityType.Ghost) != 0, ["half"] = value.Source.Half,
                        ["immune"] = value.Source.Immune, ["critical"] = value.Source.CriticalModifier, ["final"] = value.FinalValue
                    }).ToArray())
                });
            }
            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                if (evt.Initiator != null && Targets.Contains(evt.Initiator)) Saves.Add(new JObject { ["type"] = evt.Type.ToString(), ["dc"] = evt.DifficultyClass, ["passed"] = evt.IsPassed });
            }
            internal void Clear() { Hits.Clear(); Saves.Clear(); }
        }

        private GraveLedger GraveListen(params UnitEntityData[] targets)
        {
            var ledger = new GraveLedger();
            foreach (UnitEntityData target in targets) ledger.Targets.Add(target);
            repairReleases.Add(EventBus.Subscribe(ledger).Dispose);
            return ledger;
        }

        /// <summary>"all", "half" or "nothing": what of the first part of the last damage reached the target.</summary>
        private static string GraveShare(JObject row)
        {
            JToken part = row["hits"] == null || row["hits"].Count() == 0 ? null : row["hits"].Last()["parts"].FirstOrDefault();
            return part == null ? "no damage event" : (bool)part["immune"] || (int)part["final"] == 0 ? "nothing" : (bool)part["half"] ? "half" : "all";
        }

        /// <summary>One single shot with a chosen roll as a real attack order, and everything that came of it.</summary>
        private IEnumerable<object> GraveShot(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon gun, int natural, GraveLedger ledger, JObject row)
        {
            ledger.Clear();
            actor.Commands.InterruptAll(true);
            actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
            target.Descriptor.Damage = 0;
            int shots = observer.Shots.Count;
            row["barrels"] = GraveBarrels(gun);
            var command = new UnitAttack(target) { IsSingleAttack = true };
            command.IgnoreCooldown(null);
            QueueNatural(natural);
            actor.Commands.Run(command);
            double started = Now();
            yield return Until("a shot with " + gun.Blueprint.name, () => command.IsFinished || Now() > started + 6, 30);
            CancelNatural();
            actor.Commands.InterruptAll(true);
            yield return GameSeconds(0.3);
            row["after"] = GraveBarrels(gun);
            row["shots"] = new JArray(observer.Shots.Skip(shots).Select(shot => (object)new JObject { ["natural"] = shot.Value["natural"], ["attackBonus"] = shot.Value["attackBonus"], ["hit"] = shot.Value["hit"],
                ["critical"] = shot.Value["criticalConfirmed"] }).ToArray());
            row["hits"] = new JArray(ledger.Hits.ToArray());
            row["saves"] = new JArray(ledger.Saves.ToArray());
            row["share"] = GraveShare(row);
        }

        private static BlueprintUnitFact GraveFact(string member) => (BlueprintUnitFact)Grave(member);

        private static BlueprintBuff GraveHeld => (BlueprintBuff)Grave("Anchored");

        /// <summary>A hostile of the harness with exactly the named nature, so that only the nature differs between two cases.</summary>
        private UnitEntityData GraveTarget(UnitEntityData enemyOf, Vector3 at, bool undead, bool incorporeal)
        {
            UnitEntityData target = SpawnHostile(enemyOf, at);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            if (undead) target.Descriptor.AddFact(GraveFact("Undead"));
            if (incorporeal) target.Descriptor.AddFact(GraveFact("Incorporeal"));
            return target;
        }

        /// <summary>A creature from the game's own data that is undead and incorporeal.</summary>
        private UnitEntityData GraveGhost(UnitEntityData enemyOf, Vector3 at, bool disposable = true)
        {
            int tries = 0;
            foreach (BlueprintUnit blueprint in ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(value => value.AddFacts != null && value.AddFacts.Contains(GraveFact("Incorporeal")) && value.Prefab != null)
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
            {
                if (++tries > 25) break;
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit != null && unit.View != null && unit.IsEnemy(enemyOf) && unit.Descriptor.HasFact(GraveFact("Undead")) && unit.Descriptor.HasFact(GraveFact("Incorporeal")))
                {
                    if (disposable) spawned.Add(unit);
                    unit.IsBrainActive = false;
                    unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                    observer.Units.Add(unit);
                    return unit;
                }
                if (unit != null) { Unqueue(unit); unit.Dispose(); }
            }
            throw new InvalidOperationException("the game's data gave no hostile incorporeal undead creature");
        }

        private UnitEntityData GraveShooter(string label, Vector3 from, int levels, int wisdom, BlueprintArchetype archetype)
        {
            UnitEntityData actor = Gunslinger(label, from, levels, wisdom, archetype);
            actor.IsBrainActive = false;
            actor.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            actor.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
            actor.Descriptor.AddFact(FeatureNamed("PreciseShot"));
            observer.Shooters.Add(actor);
            return actor;
        }

        private static BlueprintItemWeapon MagicPistol => (BlueprintItemWeapon)ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>()
            .Where(value => value != null && value.Type != null && ReferenceEquals(value.Type, Firearm("Pistol").Type) && value.Enchantments.Any(one => one.name == "Enhancement1"))
            .OrderBy(value => value.Enchantments.Count()).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).First();

        /// <summary>The round that the case is about: an ordinary ball, one's own bullet, another maker's, or one whose time is over.</summary>
        private static void GraveFill(ItemEntityWeapon gun, string round, UnitEntityData shooter, UnitEntityData other)
        {
            long hour = TimeSpan.FromHours(1).Ticks;
            if (round == "ordinary") SetRounds(gun, true);
            else GraveLoad(gun, round == "borrowed" ? other.UniqueId : shooter.UniqueId, round == "expired" ? GraveNow - hour : GraveNow + hour);
        }

        // ---- whom it helps against ----

        private IEnumerator<object> GraveTargets()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            JObject rows = Row2(Record, "targets");
            UnitEntityData actor = GraveShooter("GraveFour", from, 4, 16, Graveslinger), other = GraveShooter("GraveOther", from + (from - to).normalized * 1.5f, 4, 16, Graveslinger);
            yield return Until("the shooters", () => { Game.Instance.IsPaused = false; return actor.IsInState && other.IsInState; }, 15);
            foreach (string kind in new[] { "living", "corporeal undead", "incorporeal living", "incorporeal undead", "a ghost of the game" })
            {
                bool native = kind.StartsWith("a ghost", StringComparison.Ordinal), undead = kind.Contains("undead") || native, incorporeal = kind.StartsWith("incorporeal", StringComparison.Ordinal) || native;
                UnitEntityData target = native ? GraveGhost(actor, near) : GraveTarget(actor, near, undead, incorporeal);
                yield return Until(kind, () => target.IsInState, 15);
                GraveLedger ledger = GraveListen(target);
                Fight(actor, target);
                yield return GameSeconds(0.4);
                JObject group = Row2(rows, kind);
                foreach (bool magic in new[] { false, true })
                {
                    ItemEntityWeapon gun = Equip(actor, magic ? MagicPistol : Firearm("Pistol"));
                    actor.View.HandsEquipment.UpdateAll();
                    string ordinary = !incorporeal ? "all" : magic ? "half" : "nothing";
                    foreach (string round in new[] { "ordinary", "own", "borrowed", "expired" })
                    {
                        GraveFill(gun, round, actor, other);
                        JObject row = Row2(group, (magic ? "+1 pistol, " : "pistol, ") + round);
                        foreach (object wait in GraveShot(actor, target, gun, 15, ledger, row)) yield return wait;
                        string want = round == "own" && undead && incorporeal ? "all" : ordinary;
                        Expect((string)row["share"] == want && (string)row["after"] == "empty", kind + ", " + (magic ? "+1 pistol, " : "pistol, ") + round + ": " + row["share"] + " instead of " + want);
                        Expect(round == "own" && undead && incorporeal == (row["hits"].Count() > 0 && (bool)row["hits"].Last()["parts"][0]["ghost"]) || !(round == "own" && undead && incorporeal) &&
                            row["hits"].All(hit => !(bool)hit["parts"][0]["ghost"]), kind + ", " + round + ": ghost touch is on the wrong shot");
                        // Nothing of the later levels yet.
                        Expect(row["saves"].Count() == 0 && row["hits"].Count() == 1 && row["hits"].All(hit => hit["parts"].Count() == 1), kind + ", " + round + ": a level 4 shot did more than damage");
                    }
                    Expect((int)group[(magic ? "+1 pistol, " : "pistol, ") + "own"]["shots"][0]["attackBonus"] == (int)group[(magic ? "+1 pistol, " : "pistol, ") + "ordinary"]["shots"][0]["attackBonus"], kind + ": the bullet changed the attack bonus at level 4");
                }
                foreach (object wait in EndDuel(target)) yield return wait;
            }
            foreach (object wait in GraveOtherShots(actor, from, to, near)) yield return wait;
        }

        /// <summary>Fire Both, the blunderbuss, a misfire, and who fires a borrowed gun, each against an incorporeal undead creature.</summary>
        private IEnumerable<object> GraveOtherShots(UnitEntityData actor, Vector3 from, Vector3 to, Vector3 near)
        {
            JObject rows = Row2(Record, "other shots");
            UnitEntityData target = GraveTarget(actor, near, true, true);
            yield return Until("the target", () => target.IsInState, 15);
            GraveLedger ledger = GraveListen(target);
            long soon = GraveNow + TimeSpan.FromHours(10).Ticks;
            Fight(actor, target);
            yield return GameSeconds(0.4);

            // One prepared and one ordinary round in one Fire Both: each keeps to its own.
            ItemEntityWeapon two = HoldDouble(actor, DoubleGun("DoubleBarreledPistol"), TwoRounds("ball", "ball", 1));
            foreach (string second in new[] { "ball", "ghost" })
            {
                GraveLoadTwo(two, actor.UniqueId, soon, second);
                JObject both = Row2(rows, second == "ball" ? "both barrels, one prepared" : "both barrels, two prepared");
                both["barrels"] = GraveBarrels(two);
                ledger.Clear();
                foreach (object wait in FireBothOnce(actor, target, two, both, 15, 15)) yield return wait;
                both["hits"] = new JArray(ledger.Hits.ToArray());
                both["shares"] = new JArray(ledger.Hits.Select(hit => (object)GraveShare(new JObject { ["hits"] = new JArray(hit.DeepClone()) })).ToArray());
                Expect(List(both["shares"]) == (second == "ball" ? "all,nothing" : "all,all"), "Fire Both with a " + second + " in the second barrel: " + List(both["shares"]));
            }

            // A blunderbuss fired at one creature uses the bullet. Its cone does not.
            ItemEntityWeapon wide = Equip(actor, Firearm("Blunderbuss"));
            actor.View.HandsEquipment.UpdateAll();
            GraveLoad(wide, actor.UniqueId, soon);
            JObject direct = Row2(rows, "blunderbuss");
            foreach (object wait in GraveShot(actor, target, wide, 15, ledger, direct)) yield return wait;
            Expect((string)direct["share"] == "all", "a direct blunderbuss shot: " + direct["share"]);
            GraveLoad(wide, actor.UniqueId, soon);
            ledger.Clear();
            MethodInfo cone = Product("KingmakerGunslinger.Scatter.ScatterShotRuntime").GetMethods(Any).Single(value => value.Name == "Execute" && value.GetParameters().Length == 4 && value.GetParameters()[1].ParameterType == typeof(UnitEntityData));
            object volley = cone.Invoke(null, new object[] { actor, target, new Action<RuleAttackWithWeapon>(attack => Rulebook.Trigger(attack)), new[] { 15 } });
            yield return GameSeconds(0.5);
            JObject scatter = Row2(rows, "cone");
            scatter["attacks"] = ((RuleAttackWithWeapon[])Member(volley, "Attacks")).Length;
            scatter["hits"] = new JArray(ledger.Hits.ToArray());
            scatter["barrels"] = GraveBarrels(wide);
            Expect((int)scatter["attacks"] == 1 && ledger.Hits.All(hit => !(bool)hit["parts"][0]["ghost"] && (int)hit["damage"] == 0) && (string)scatter["barrels"] == "empty", "a cone with a prepared round: " + scatter.ToString(Newtonsoft.Json.Formatting.None));

            // A misfire spends the bullet and leaves no mark for the next round in that barrel.
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            actor.View.HandsEquipment.UpdateAll();
            GraveLoad(pistol, actor.UniqueId, soon);
            JObject misfire = Row2(rows, "misfire");
            foreach (object wait in GraveShot(actor, target, pistol, 1, ledger, misfire)) yield return wait;
            misfire["condition"] = FullState(pistol)["condition"];
            SetState(pistol, StateOf(1, "Normal"));
            misfire["next round"] = GraveBarrels(pistol);
            Expect((string)misfire["after"] == "empty" && (string)misfire["condition"] == "Broken" && misfire["hits"].Count() == 0 && (string)misfire["next round"] == "ordinary", "a misfire: " + misfire.ToString(Newtonsoft.Json.Formatting.None));

            // Another character fires the gun that the maker loaded: an ordinary bullet.
            GraveLoad(pistol, actor.UniqueId, soon);
            UnitEntityData friend = GraveShooter("GraveFriend", from + (from - to).normalized * 1.2f, 4, 10, null);
            yield return Until("the friend", () => friend.IsInState, 15);
            actor.Body.PrimaryHand.RemoveItem();
            pistol.Collection?.Remove(pistol);
            friend.Body.PrimaryHand.InsertItem(pistol);
            Fight(friend, target);
            yield return GameSeconds(0.4);
            JObject lent = Row2(rows, "lent gun");
            foreach (object wait in GraveShot(friend, target, pistol, 15, ledger, lent)) yield return wait;
            Expect((string)lent["share"] == "nothing" && (string)lent["after"] == "empty", "a lent gun: " + lent["share"]);
            foreach (object wait in EndDuel(target, friend)) yield return wait;
        }

        // ---- the anchor, bane and the stagger ----

        private IEnumerator<object> GraveFeaturesInCombat()
        {
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized, near = from + along * 2.4f;
            Watch(GraveHeld, (BlueprintBuff)Grave("Staggered"));
            long soon = GraveNow + TimeSpan.FromHours(10).Ticks;

            // Level 7, Wisdom +3: DC 16.
            {
                JObject rows = Row2(Record, "anchor");
                UnitEntityData seven = GraveShooter("GraveSeven", from, 7, 16, Graveslinger), friend = GraveShooter("GraveAlly", from - along * 1.2f, 4, 10, null);
                UnitEntityData ghost = GraveTarget(seven, near, true, true), undead = GraveTarget(seven, near + Vector3.Cross(Vector3.up, along) * 2f, true, false);
                yield return Until("the units", () => { Game.Instance.IsPaused = false; return new[] { seven, friend, ghost, undead }.All(unit => unit.IsInState); }, 15);
                GraveLedger ledger = GraveListen(ghost, undead);
                ModifiableValue will = ghost.Descriptor.Stats.SaveWill;
                ItemEntityWeapon gun = Equip(seven, Firearm("Pistol")), plain = Equip(friend, Firearm("Pistol"));
                foreach (UnitEntityData unit in new[] { seven, friend }) unit.View.HandsEquipment.UpdateAll();
                foreach (UnitEntityData unit in new[] { seven, friend }) foreach (UnitEntityData foe in new[] { ghost, undead }) Fight(unit, foe);
                yield return GameSeconds(0.4);

                // Held after a failed save, not after a passed one, and only the incorporeal one is asked.
                ModifiableValue.Modifier fixedSave = will.AddModifier(100, (GameLogicComponent)null, ModifierDescriptor.None);
                GraveLoad(gun, seven.UniqueId, soon);
                JObject passed = Row2(rows, "passed save"), body = Row2(rows, "corporeal undead"), held = Row2(rows, "failed save");
                foreach (object wait in GraveShot(seven, ghost, gun, 15, ledger, passed)) yield return wait;
                passed["held"] = OnUnit(ghost, GraveHeld) != null;
                GraveLoad(gun, seven.UniqueId, soon);
                foreach (object wait in GraveShot(seven, undead, gun, 15, ledger, body)) yield return wait;
                fixedSave.Remove();
                fixedSave = will.AddModifier(-100, (GameLogicComponent)null, ModifierDescriptor.None);
                Expect(passed["saves"].Count() == 1 && (int)passed["saves"][0]["dc"] == 16 && (string)passed["saves"][0]["type"] == "Will" && (bool)passed["saves"][0]["passed"] != (bool)passed["held"],
                    "the save against the anchor: " + passed["saves"].ToString(Newtonsoft.Json.Formatting.None));
                Expect(body["saves"].Count() == 0, "a corporeal undead creature had to save");
                // An ordinary bullet asks for nothing. Then the real one; a natural 20 saves, so it may take a second shot.
                SetRounds(gun, true);
                JObject ordinary = Row2(rows, "ordinary bullet");
                foreach (object wait in GraveShot(seven, ghost, gun, 15, ledger, ordinary)) yield return wait;
                Expect(ordinary["saves"].Count() == 0 && OnUnit(ghost, GraveHeld) == null, "an ordinary bullet anchored");
                for (int attempt = 0; attempt < 3 && OnUnit(ghost, GraveHeld) == null; attempt++)
                {
                    GraveLoad(gun, seven.UniqueId, soon);
                    foreach (object wait in GraveShot(seven, ghost, gun, 15 + attempt % 2, ledger, held)) yield return wait;
                }
                held["held"] = OnUnit(ghost, GraveHeld) != null;
                held["left"] = TimeLeft(OnUnit(ghost, GraveHeld));
                Expect((bool)held["held"] && (double)held["left"] > 4 && (double)held["left"] <= 6, "the anchor does not hold for one round: " + held["left"]);

                // Everybody's attacks count against the held one: half from a plain gun, all from a magic one and from a spell.
                var steps = new[] { new { Name = "plain gun", Magic = false, Want = "half" }, new { Name = "+1 gun", Magic = true, Want = "all" } };
                foreach (var step in steps)
                {
                    ghost.Descriptor.AddBuff(GraveHeld, seven, TimeSpan.FromSeconds(6));
                    ItemEntityWeapon used = step.Magic ? Equip(friend, MagicPistol) : plain;
                    SetRounds(used, true);
                    JObject row = Row2(rows, "held, " + step.Name);
                    foreach (object wait in GraveShot(friend, ghost, used, 15, ledger, row)) yield return wait;
                    Expect((string)row["share"] == step.Want, "a held ghost takes " + row["share"] + " from a " + step.Name);
                }
                BlueprintAbility ray = ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(value => value != null && value.name == "ScorchingRay").OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
                friend.Descriptor.AddFact(ray);
                foreach (bool on in new[] { true, false })
                {
                    JObject row = Row2(rows, on ? "held, spell" : "not held, spell");
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        if (OnUnit(ghost, GraveHeld) != null) ghost.Descriptor.RemoveFact(OnUnit(ghost, GraveHeld));
                        if (on) ghost.Descriptor.AddBuff(GraveHeld, seven, TimeSpan.FromSeconds(6));
                        ledger.Clear();
                        friend.CombatState.Cooldown.StandardAction = 0f;
                        UnitUseAbility cast = Use(friend, ray, ghost, row);
                        yield return Finished(cast);
                        yield return GameSeconds(0.5);
                        if (ledger.Hits.Count > 0) break;
                    }
                    row["hits"] = new JArray(ledger.Hits.ToArray());
                    row["share"] = GraveShare(row);
                    Expect((string)row["share"] == (on ? "all" : "half"), (on ? "a held" : "an ordinary") + " ghost takes " + row["share"] + " from a spell");
                }

                // One round later everything is as it was.
                ghost.Descriptor.AddBuff(GraveHeld, seven, TimeSpan.FromSeconds(6));
                double began = Now();
                yield return Ended(GraveHeld, ghost);
                rows["ended after"] = Math.Round(Now() - began, 2);
                plain = Equip(friend, Firearm("Pistol"));
                SetRounds(plain, true);
                JObject later = Row2(rows, "one round later");
                foreach (object wait in GraveShot(friend, ghost, plain, 15, ledger, later)) yield return wait;
                Expect((string)later["share"] == "nothing" && (double)rows["ended after"] <= 7, "after the anchor a ghost takes " + later["share"]);
                foreach (object wait in EndDuel(ghost, undead, seven, friend)) yield return wait;
            }

            foreach (object wait in GraveBane(from, near)) yield return wait;
            foreach (object wait in GraveStagger(from, near)) yield return wait;
        }

        /// <summary>Undead Hunter: +2, +2 and 2d6, once, against undead alone.</summary>
        private IEnumerable<object> GraveBane(Vector3 from, Vector3 near)
        {
            JObject rows = Row2(Record, "bane");
            UnitEntityData eleven = GraveShooter("GraveEleven", from, 11, 16, Graveslinger);
            BlueprintWeaponEnchantment bane = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().Where(value => value != null && value.name == "BaneUndead").OrderBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            rows["enchantment"] = bane == null ? null : bane.name;
            Expect(bane != null, "the game has no undead bane enchantment under that name");
            long soon = GraveNow + TimeSpan.FromHours(10).Ticks;
            foreach (bool undead in new[] { true, false })
            {
                UnitEntityData target = GraveTarget(eleven, near, undead, false);
                yield return Until("the target", () => { Game.Instance.IsPaused = false; return eleven.IsInState && target.IsInState; }, 15);
                GraveLedger ledger = GraveListen(target);
                Fight(eleven, target);
                yield return GameSeconds(0.4);
                foreach (bool enchanted in new[] { false, true })
                {
                    if (enchanted && bane == null) continue;
                    ItemEntityWeapon gun = Equip(eleven, Firearm("Pistol"));
                    if (enchanted) gun.AddEnchantment(bane, new MechanicsContext(eleven, eleven.Descriptor, bane, null, null), null);
                    eleven.View.HandsEquipment.UpdateAll();
                    string title = (undead ? "undead" : "living") + (enchanted ? ", bane pistol" : ", pistol");
                    JObject plain = Row2(rows, title + ", ordinary"), own = Row2(rows, title + ", own");
                    SetRounds(gun, true);
                    foreach (object wait in GraveShot(eleven, target, gun, 15, ledger, plain)) yield return wait;
                    GraveLoad(gun, eleven.UniqueId, soon);
                    foreach (object wait in GraveShot(eleven, target, gun, 15, ledger, own)) yield return wait;
                    if (plain["hits"].Count() == 0 || own["hits"].Count() == 0) { Expect(false, title + ": a shot did no damage"); continue; }
                    JToken before = plain["hits"].Last()["parts"], after = own["hits"].Last()["parts"];
                    var change = new JArray((int)own["shots"][0]["attackBonus"] - (int)plain["shots"][0]["attackBonus"], (int)after[0]["bonus"] - (int)before[0]["bonus"],
                        (int)after[0]["enhancement"] - (int)before[0]["enhancement"], after.Count() - before.Count());
                    rows[title + ", change"] = change;
                    bool adds = undead && !enchanted;
                    Expect(List(change) == (adds ? "2,2,2,1" : "0,0,0,0"), title + ": the bullet changed attack, damage, enhancement and parts by " + List(change));
                    if (adds) Expect((string)after.Last()["dice"] == "2d6" || ((string)after.Last()["dice"]).ToLowerInvariant().Contains("2d6"), title + ": the extra dice are " + after.Last()["dice"]);
                }
                foreach (object wait in EndDuel(target)) yield return wait;
            }
            foreach (object wait in EndDuel(eleven)) yield return wait;
        }

        /// <summary>Staggering Shot: a confirmed critical hit of one's own bullet on an undead creature, and nothing else.</summary>
        private IEnumerable<object> GraveStagger(Vector3 from, Vector3 near)
        {
            JObject rows = Row2(Record, "stagger");
            var staggered = (BlueprintBuff)Grave("Staggered");
            UnitEntityData fifteen = GraveShooter("GraveFifteen", from, 15, 16, Graveslinger);
            long soon = GraveNow + TimeSpan.FromHours(10).Ticks;
            foreach (bool undead in new[] { true, false })
            {
                UnitEntityData target = GraveTarget(fifteen, near, undead, false);
                yield return Until("the target", () => { Game.Instance.IsPaused = false; return fifteen.IsInState && target.IsInState; }, 15);
                GraveLedger ledger = GraveListen(target);
                ItemEntityWeapon gun = Equip(fifteen, Firearm("Pistol"));
                fifteen.View.HandsEquipment.UpdateAll();
                Fight(fifteen, target);
                yield return GameSeconds(0.4);
                foreach (var one in new[] { new { Name = "hit", Natural = 15, Own = true, Armor = 0 }, new { Name = "threat, not confirmed", Natural = 20, Own = true, Armor = 1000 },
                    new { Name = "critical hit, ordinary bullet", Natural = 20, Own = false, Armor = 0 }, new { Name = "critical hit", Natural = 20, Own = true, Armor = 0 } })
                {
                    JObject row = Row2(rows, (undead ? "undead, " : "living, ") + one.Name);
                    // A natural 20 hits such an armor class, and the second roll does not.
                    ModifiableValue.Modifier armor = one.Armor == 0 ? null : target.Descriptor.Stats.AC.AddModifier(one.Armor, (GameLogicComponent)null, ModifierDescriptor.Insight);
                    for (int attempt = 0; attempt < (one.Armor == 0 ? 3 : 1); attempt++)
                    {
                        if (one.Own) GraveLoad(gun, fifteen.UniqueId, soon); else SetRounds(gun, true);
                        foreach (object wait in GraveShot(fifteen, target, gun, one.Natural, ledger, row)) yield return wait;
                        if (one.Natural < 20 || row["shots"].Count() > 0 && (bool)row["shots"][0]["critical"]) break;
                    }
                    armor?.Remove();
                    Expect(row["shots"].Count() == 1 && (bool)row["shots"][0]["hit"] && (bool)row["shots"][0]["critical"] == (one.Natural == 20 && one.Armor == 0), one.Name + ": the roll is not the one of the case");
                    row["staggered"] = OnUnit(target, staggered) != null;
                    row["left"] = TimeLeft(OnUnit(target, staggered));
                    row["condition"] = target.Descriptor.State.HasCondition(UnitCondition.Staggered);
                    bool want = undead && one.Own && one.Natural == 20 && one.Armor == 0;
                    Expect((bool)row["staggered"] == want && (bool)row["condition"] == want && (!want || (double)row["left"] > 4 && (double)row["left"] <= 6), (undead ? "undead, " : "living, ") + one.Name + ": staggered " + row["staggered"] + " for " + row["left"]);
                    Expect(row["saves"].All(save => (string)save["type"] != "Fortitude"), "the stagger asked for a save");
                }
                if (undead)
                {
                    yield return Ended(staggered, target);
                    rows["ended"] = !target.Descriptor.State.HasCondition(UnitCondition.Staggered);
                    Expect((bool)rows["ended"], "the stagger did not end");
                }
                foreach (object wait in EndDuel(target)) yield return wait;
            }
            foreach (object wait in EndDuel(fifteen)) yield return wait;
        }

        // ---- the surprise round ----

        private IEnumerator<object> GraveSurprise()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            UnitEntityData main = game.Player.MainCharacter.Value, grave = GraveMaker("Grave Aware", 4, 16, Near(1.5f, 1f), Graveslinger), plain = GraveMaker("Grave Unaware", 4, 16, Near(1.5f, -1f), null);
            var silenced = SilenceOthers();
            JObject rows = Row2(Record, "surprise");
            try
            {
                yield return Until("the party", () => { game.IsPaused = false; return grave.IsInState && plain.IsInState; }, 15);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                CloseTurnTutorial();
                foreach (var one in new[]
                {
                    new { Name = "incorporeal undead, 1 grit", Undead = true, Incorporeal = true, Grit = 1, Attacks = true, Acts = true },
                    new { Name = "incorporeal undead, no grit", Undead = true, Incorporeal = true, Grit = 0, Attacks = true, Acts = false },
                    new { Name = "corporeal undead, 1 grit", Undead = true, Incorporeal = false, Grit = 1, Attacks = true, Acts = false },
                    new { Name = "incorporeal living, 1 grit", Undead = false, Incorporeal = true, Grit = 1, Attacks = true, Acts = false },
                    new { Name = "no ambush", Undead = true, Incorporeal = true, Grit = 1, Attacks = false, Acts = false }
                })
                {
                    JObject row = Row2(rows, one.Name);
                    UnitEntityData foe = GraveTarget(grave, Near(4f, 0f), one.Undead, one.Incorporeal);
                    yield return Until(one.Name, () => { game.IsPaused = false; return foe.IsInState; }, 15);
                    foe.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(SwordItem("Sword")));
                    SetGrit(grave, grit, one.Grit);
                    row["grit"] = Grit(grave);
                    yield return ReachRealSeconds(1f);
                    // The attack of the ambusher is under way when combat starts. That is how the game knows a surprise.
                    if (one.Attacks) foe.Commands.Run(new UnitAttack(main));
                    foreach (UnitEntityData unit in new[] { foe, main, grave, plain }) unit.JoinCombat();
                    foreach (UnitEntityData unit in new[] { main, grave, plain }) { unit.Memory.Add(foe).Visible = true; foe.Memory.Add(unit).Visible = true; }
                    game.Player.UpdateIsInCombat();
                    row["surpriseRound"] = false;
                    var turns = new JArray();
                    row["turnsInTheSurpriseRound"] = turns;
                    string last = null;
                    var flags = new JObject();
                    row["surprised"] = flags;
                    yield return Until(one.Name + ": the first ordinary round", () =>
                    {
                        if (!CombatController.IsInTurnBasedCombat() || !(bool)Member(controller, "Initialized")) return false;
                        if (controller.RoundNumber > 0) return true;
                        row["surpriseRound"] = (bool)Member(controller, "m_HasSurpriseRound");
                        foreach (object info in (IEnumerable)Member(controller, "m_Units"))
                        {
                            var unit = (UnitEntityData)Member(info, "Unit");
                            string name = unit == foe ? "foe" : unit.CharacterName;
                            flags[name] = (bool)Member(info, "Surprised");
                        }
                        TurnController current = controller.CurrentTurn;
                        string now = current == null || current.Unit == null ? null : current.Unit == foe ? "foe" : current.Unit.CharacterName;
                        if (now != null && now != last) turns.Add(now);
                        last = now;
                        if (current != null && (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                        {
                            if (current.Unit == grave && row["actions"] == null)
                                row["actions"] = new JObject { ["standard"] = grave.CombatState.Cooldown.StandardAction <= 0f, ["move"] = grave.CombatState.Cooldown.MoveAction <= 0f };
                            current.ForceToEnd(true);
                        }
                        return false;
                    }, 60);
                    string[] acted = turns.Select(value => (string)value).ToArray();
                    Expect((bool)row["surpriseRound"] == one.Attacks, one.Name + ": a surprise round is " + row["surpriseRound"]);
                    Expect(acted.Contains(grave.CharacterName) == one.Acts && !acted.Contains(plain.CharacterName) && !acted.Contains(main.CharacterName), one.Name + ": in the surprise round acted " + string.Join(", ", acted));
                    row["gritAfter"] = Grit(grave);
                    Expect((int)row["gritAfter"] == one.Grit, one.Name + ": grit was spent");
                    foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat).ToArray()) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
                    game.Player.UpdateIsInCombat();
                    observer.Units.Remove(foe);
                    spawned.Remove(foe);
                    RemoveWitness(foe);
                    yield return GameSeconds(7);
                }
            }
            finally
            {
                foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
            }
        }

        // ---- the archetype from level 1 to 20 ----

        private IEnumerator<object> GraveProgress()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            BlueprintArchetype archetype = Graveslinger;
            Record["archetype"] = new JObject { ["offered"] = slinger.Archetypes.Count(value => ReferenceEquals(value, archetype)), ["name"] = archetype.Name, ["text"] = archetype.Description };
            Expect((int)Record["archetype"]["offered"] == 1 && archetype.Name == "Graveslinger" && !string.IsNullOrEmpty(archetype.Description), "the archetype is not offered once with a name and a text");
            JObject entries = Row2(Record, "entries");
            foreach (string name in GraveFeatures.Concat(new[] { "Prepare", "UseGhostbane", "Anchored" }))
            {
                BlueprintUnitFact fact = GraveFact(name);
                entries[name] = new JObject { ["name"] = fact.Name, ["text"] = fact.Description, ["icon"] = fact.Icon == null ? null : fact.Icon.name };
                Expect(!string.IsNullOrEmpty(fact.Name) && !string.IsNullOrEmpty(fact.Description) && fact.Icon != null, name + " has no name, text or icon");
            }
            entries["Bullet"] = new JObject { ["name"] = GraveBullet.Name, ["icon"] = GraveBullet.Icon == null ? null : GraveBullet.Icon.name };
            Expect(!string.IsNullOrEmpty(GraveBullet.Name) && GraveBullet.Icon != null, "the bullet has no name or icon");

            var gained = new Dictionary<string, int> { { "GhostbaneShot", 1 }, { "Awareness", 4 }, { "Anchor", 7 }, { "Hunter", 11 }, { "Stagger", 15 } };
            var lost = new Dictionary<string, int> { { "Deadeye", 1 }, { "StartlingShot", 7 }, { "BleedingWound", 11 }, { "MenacingShot", 15 } };
            var blind = (BlueprintFeature)Grave("BlindFight");
            foreach (bool grave in new[] { true, false })
            {
                JObject rows = Row2(Record, grave ? "levels" : "levels without the archetype");
                UnitEntityData unit = SpawnFriendly(grave ? "GraveLevels" : "GravePlain", Near(3f, 3f));
                for (int level = 1; level <= 20; level++)
                {
                    JObject row = new JObject();
                    if (level > 1) SignatureVisit(unit, slinger, controller => row["bonusFeat"] = FeatRow(controller, CombatFeatSelection) != null);
                    LevelWith(unit, slinger, level, new Pick[0], new JObject(), false, grave && level == 1 ? archetype : null);
                    row["has"] = new JArray(GraveFeatures.Where(name => unit.Descriptor.HasFact(GraveFact(name))).ToArray());
                    row["deeds"] = new JArray(lost.Keys.Where(name => unit.Descriptor.HasFact((BlueprintUnitFact)Member(Slinger(name), "Feature"))).ToArray());
                    row["blindFight"] = Owned(unit, blind.AssetGuid);
                    if (new[] { 1, 2, 4, 7, 8, 11, 12, 15, 17, 20 }.Contains(level)) rows["level " + level] = row;
                    string has = grave ? string.Join(",", GraveFeatures.Where(name => gained[name] <= level).ToArray()) : "";
                    string deeds = grave ? "" : string.Join(",", lost.Keys.Where(name => lost[name] <= level).ToArray());
                    Expect(List(row["has"]) == has && List(row["deeds"]) == deeds, (grave ? "Graveslinger " : "gunslinger ") + level + " has " + List(row["has"]) + " and the deeds " + List(row["deeds"]));
                    if (level > 1) Expect((bool)row["bonusFeat"] == (level % 4 == 0 && !(grave && level == 4)), (grave ? "Graveslinger " : "gunslinger ") + level + ": a bonus feat is " + row["bonusFeat"]);
                    yield return null;
                }
                if (grave) Expect((int)rows["level 4"]["blindFight"] == 1 && (int)rows["level 20"]["blindFight"] == 1, "Blind-Fight is there " + rows["level 20"]["blindFight"] + " times");
            }

            // A Graveslinger chooses the starting firearm as the base class does.
            {
                JObject row = Row2(Record, "starting firearm");
                UnitEntityData unit = Mercenary("GraveStarter", Near(2f, 0f));
                JObject before = StarterLedger(unit);
                LevelWith(unit, slinger, 1, StarterPick("Blunderbuss"), row, archetype: archetype);
                Expect((bool)StarterOffer(row)["selectionPresent"] && (bool)StarterOffer(row)["selected"], "a Graveslinger is not offered the starting firearm");
                ExpectStarter("Graveslinger", unit, before, StarterLedger(unit), "Blunderbuss");
                yield return null;
            }

            // Blind-Fight taken before level 4 is still there once.
            {
                JObject row = Row2(Record, "Blind-Fight before");
                UnitEntityData unit = SpawnFriendly("GraveBlind", Near(3f, 3f));
                Level(unit, slinger, archetype, 3);
                unit.Descriptor.Progression.Features.AddFeature(blind);
                LevelWith(unit, slinger, 4, new Pick[0], row);
                row["times"] = Owned(unit, blind.AssetGuid);
                Expect((int)row["times"] == 1, "an owner of Blind-Fight has it " + row["times"] + " times at level 4");
            }

            // Signature Deed at 11 and two different True Grit deeds at 20, from the deeds that are still there.
            {
                JObject row = Row2(Record, "later choices");
                UnitEntityData unit = SpawnFriendly("GraveLater", Near(3f, 3f));
                Level(unit, slinger, archetype, 10);
                SignatureVisit(unit, slinger, controller =>
                {
                    row["signature"] = FeatOffer(controller, BasicFeatSelection, SignatureSelection());
                    if ((string)row["signature"] == "offered" && TakeFeat(controller, BasicFeatSelection, SignatureSelection())) row["signatureDeeds"] = new JArray(OpenDeeds(controller));
                });
                Expect((string)row["signature"] == "offered" && row["signatureDeeds"] != null && row["signatureDeeds"].Count() > 0 && !row["signatureDeeds"].Any(value => lost.Keys.Contains((string)value)), "Signature Deed at level 11: " + row.ToString(Newtonsoft.Json.Formatting.None));
                Level2(unit, slinger, 11, 19);
                object trueGrit = Slinger("TrueGrit");
                SignatureVisit(unit, slinger, controller =>
                {
                    var taken = new JArray();
                    row["trueGrit"] = taken;
                    for (int pick = 0; pick < 2; pick++)
                    {
                        FeatureSelectionState state = controller.State.Selections.FirstOrDefault(value => value.SelectedItem == null && value.Selection is BlueprintFeatureSelection selection && selection.name.IndexOf("TrueGrit", StringComparison.Ordinal) >= 0);
                        if (state == null) break;
                        IFeatureSelectionItem[] open = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => state.Selection.CanSelect(controller.Preview, controller.State, state, item)).ToArray();
                        if (pick == 0) row["trueGritOffers"] = new JArray(open.Select(item => (object)item.Feature.name).ToArray());
                        if (open.Length == 0 || !controller.SelectFeature(state, open[0])) break;
                        taken.Add(open[0].Feature.name);
                    }
                });
                string[] offers = row["trueGritOffers"] == null ? new string[0] : row["trueGritOffers"].Select(value => (string)value).ToArray();
                Expect(trueGrit != null && row["trueGrit"].Count() == 2 && (string)row["trueGrit"][0] != (string)row["trueGrit"][1], "two True Grit deeds at level 20: " + row["trueGrit"].ToString(Newtonsoft.Json.Formatting.None));
                Expect(!offers.Any(offer => lost.Keys.Any(name => offer.EndsWith(name, StringComparison.Ordinal))), "True Grit offers a deed that the archetype gave up: " + string.Join(",", offers));
            }
        }

        private static void Level2(UnitEntityData unit, BlueprintCharacterClass characterClass, int first, int last)
        {
            for (int level = first; level <= last; level++) LevelWith(unit, characterClass, level, new Pick[0], new JObject());
        }
    }
}
