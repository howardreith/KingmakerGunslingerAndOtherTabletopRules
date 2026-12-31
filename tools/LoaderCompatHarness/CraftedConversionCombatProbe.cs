using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedConvertedCombat": weapons whose type the Supplement changed, used in a fight beside a +1 weapon that was always
    /// of that type. Gun to gun, gun to blade, blade to gun, and there and back.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly Dictionary<string, BlueprintItemWeapon> reforgedGuns = new Dictionary<string, BlueprintItemWeapon>();

        /// <summary>The Supplement's own operation, without its window.</summary>
        private static ItemEntityWeapon Reforge(ItemEntityWeapon source, BlueprintItemWeapon target)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            if (!InBag(source)) bag.Add(source);
            source.Identify();
            var before = new HashSet<ItemEntity>(bag);
            Game.Instance.Player.GainMoney(target.Cost);
            CraftCall("ReforgeItem", source, target, new List<BlueprintItemEnchantment>(source.Blueprint.Enchantments), target.Cost);
            ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => !before.Contains(value));
            if (made == null || InBag(source)) throw new InvalidOperationException("the crafting mod did not reforge " + source.Blueprint.name + " into " + target.name);
            bag.Remove(made);
            return made;
        }

        private static BlueprintItemWeapon ReforgedGun(BlueprintItemWeapon plain)
        {
            if (!reforgedGuns.TryGetValue(plain.AssetGuid, out BlueprintItemWeapon made))
            {
                if (!HasConversions()) throw new InvalidOperationException("this crafting mod reforges nothing");
                made = Reforge(new ItemEntityWeapon(CraftedCopy(ReforgeBase("Longsword"), "Enhancement1")), ReforgeBase(plain.Name)).Blueprint;
                if (made.Type != plain.Type) throw new InvalidOperationException("the reforged " + plain.name + " has another type");
                reforgedGuns[plain.AssetGuid] = made;
            }
            return made;
        }

        private static string Gun(BlueprintItemWeapon weapon)
        {
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" }) if (weapon.Type == Firearm(kind).Type) return kind;
            return null;
        }

        /// <summary>What a weapon is in these hands, by the game's own rules.</summary>
        private JObject Nature(UnitEntityData trained, UnitEntityData untrained, UnitEntityData target, BlueprintItemWeapon weapon)
        {
            var row = new JObject { ["type"] = weapon.Type.name, ["category"] = weapon.Category.ToString(), ["twoHanded"] = weapon.IsTwoHanded, ["melee"] = weapon.IsMelee, ["reach"] = weapon.AttackRange.ToString(), ["baseDamage"] = weapon.BaseDamage.ToString(),
                ["damageType"] = weapon.DamageType.Physical.Form + "/" + weapon.DamageType.Physical.Enhancement, ["critical"] = weapon.CriticalRollEdge + "x" + (int)weapon.CriticalModifier };
            foreach (KeyValuePair<string, UnitEntityData> one in new Dictionary<string, UnitEntityData> { { "trained", trained }, { "untrained", untrained } })
            {
                ItemEntityWeapon held = Equip(one.Value, weapon);
                RuleCalculateWeaponStats stats = Rulebook.Trigger(new RuleCalculateWeaponStats(one.Value, held, null));
                row[one.Key] = new JObject { ["attack"] = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(one.Value, held, 0)).Result, ["damage"] = stats.DamageDescription.First().Dice + "+" + stats.DamageDescription.First().Bonus,
                    ["holdsInTwoHands"] = held.HoldInTwoHands, ["proficient"] = one.Value.Descriptor.Proficiencies.Contains(weapon.Category), ["mayFire"] = MayFire(one.Value) };
                one.Value.Body.PrimaryHand.RemoveItem();
            }
            return row;
        }

        private IEnumerator<object> CraftedConvertedCombat()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            long money = Game.Instance.Player.Money;
            UnitEntityData trained = SpawnFriendly("ConvertedGunner", from), untrained = SpawnFriendly("ConvertedWizard", from + Vector3.Cross(Vector3.up, (to - from).normalized) * 2f);
            var ammunition = new AmmunitionScope();
            try
            {
                trained.Descriptor.Stats.Dexterity.BaseValue = 18;
                trained.Descriptor.Stats.Strength.BaseValue = 16;
                Level(trained, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
                untrained.Descriptor.Stats.Strength.BaseValue = 16;
                Level(untrained, ClassOf(WizardClass), null, 5);
                UnitEntityData far = SpawnHostile(trained, Vector3.Lerp(from, to, 0.35f)), near = SpawnHostile(trained, from + (to - from).normalized * 1.5f);
                foreach (UnitEntityData one in new[] { trained, untrained, far, near }) one.IsBrainActive = false;
                yield return Until("the fighters", () => new[] { trained, untrained, far, near }.All(value => value.IsInState), 10);
                foreach (UnitEntityData one in new[] { far, near }) one.Stats.HitPoints.BaseValue = 100000;
                observer.Shooters.Add(trained);

                BlueprintItemWeapon longsword = ReforgeBase("Longsword"), greatsword = ReforgeBase("Greatsword");
                Func<BlueprintItemWeapon, BlueprintItemWeapon> plus = value => CraftedCopy(value, "Enhancement1");
                Func<BlueprintItemWeapon, BlueprintItemWeapon[], ItemEntityWeapon> through = (start, way) => way.Aggregate(new ItemEntityWeapon(plus(start)), Reforge);
                BlueprintItemWeapon pistol = Firearm("Pistol"), musket = Firearm("Musket"), blunderbuss = Firearm("Blunderbuss");
                var ways = new Dictionary<string, KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>>
                {
                    { "pistol to musket", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(pistol, new[] { musket }) },
                    { "musket to pistol", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(musket, new[] { pistol }) },
                    { "musket to blunderbuss", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(musket, new[] { blunderbuss }) },
                    { "pistol to longsword", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(pistol, new[] { longsword }) },
                    { "musket to greatsword", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(musket, new[] { greatsword }) },
                    { "longsword to pistol", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(longsword, new[] { pistol }) },
                    { "greatsword to musket", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(greatsword, new[] { musket }) },
                    { "pistol to longsword to pistol", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(pistol, new[] { longsword, pistol }) },
                    { "longsword to musket to longsword", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>(longsword, new[] { musket, longsword }) }
                };
                foreach (KeyValuePair<string, KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon[]>> way in ways)
                {
                    var row = new JObject();
                    Record[way.Key] = row;
                    BlueprintItemWeapon end = way.Value.Value.Last();
                    ItemEntityWeapon converted = through(way.Value.Key, way.Value.Value), usual = new ItemEntityWeapon(plus(end));
                    row["blueprint"] = converted.Blueprint.AssetGuid;
                    JObject one = Nature(trained, untrained, near, converted.Blueprint), other = Nature(trained, untrained, near, usual.Blueprint);
                    row["converted"] = one;
                    Expect(JToken.DeepEquals(one, other), way.Key + " differs from a weapon that was always one: " + one + " / " + other);
                    bool gun = Gun(end) != null;
                    string skill = gun ? "mayFire" : "proficient";
                    Expect((bool)one["trained"][skill] && !(bool)one["untrained"][skill] && (int)one["trained"]["attack"] > (int)one["untrained"]["attack"], way.Key + ": proficiency is not checked: " + one);
                    foreach (KeyValuePair<string, ItemEntityWeapon> held in new Dictionary<string, ItemEntityWeapon> { { "converted", converted }, { "usual", usual } })
                    {
                        Game.Instance.IsPaused = true;
                        EmptyHands(trained);
                        trained.Body.PrimaryHand.InsertItem(held.Value);
                        UnitEntityData foe = gun ? far : near;
                        foreach (object w in Frames(2)) yield return w;
                        var step = new JObject();
                        row[held.Key + " in a fight"] = step;
                        if (gun)
                        {
                            // Loaded by the character's own ability: nothing comes free with the new type.
                            step["before"] = Held(held.Value);
                            ammunition.Exactly(3, 3, 0);
                            foreach (object w in UseOnSelf(trained, "ReloadTestMusketAbility", step)) yield return w;
                            step["loaded"] = FullState(held.Value)["loadedRounds"];
                            step["supplies"] = ammunition.Counts();
                            Fight(trained, foe);
                            Game.Instance.IsPaused = false;
                            foreach (object w in FireHeld(trained, foe, step, "shot", 12)) yield return w;
                            Expect((string)step["before"]["load"] == "empty" && (int)step["loaded"] == 1 && (int)step["supplies"]["blackPowder"] == 2 && (int)step["shot"]["itemAfter"]["loadedRounds"] == 0 && (int)step["shot"]["targetDamage"] > 0,
                                way.Key + ", " + held.Key + ": it is not loaded and fired like a gun: " + step);
                        }
                        else
                        {
                            Fight(trained, foe);
                            trained.CombatState.Cooldown.StandardAction = 0f;
                            trained.Commands.InterruptAll(true);
                            int hurt = foe.Damage;
                            long shots = Counter(GunChemistRuntimeType, "LiveDischarges");
                            observer.EverySwing = new KeyValuePair<UnitEntityData, int>(trained, Seed(15));
                            var attack = new UnitAttack(foe) { IsSingleAttack = true };
                            attack.IgnoreCooldown(null);
                            trained.Commands.Run(attack);
                            Game.Instance.IsPaused = false;
                            double began = Now();
                            yield return Until(way.Key + ": the attack", () => attack.IsFinished || Now() > began + 8d, 40);
                            observer.EverySwing = default;
                            step["result"] = attack.Result.ToString();
                            step["damage"] = foe.Damage - hurt;
                            step["tokens"] = Tokens(held.Value).Length;
                            step["reloadOffered"] = Available(trained, (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                            Expect((int)step["damage"] > 0 && (int)step["tokens"] == 0 && !(bool)step["reloadOffered"] && Counter(GunChemistRuntimeType, "LiveDischarges") == shots, way.Key + ", " + held.Key + ": it does not strike like a blade: " + step);
                        }
                        Game.Instance.IsPaused = true;
                        foreach (UnitEntityData two in new[] { trained, foe }) { two.Commands.InterruptAll(true); two.CombatState.LeaveCombat(); }
                        Game.Instance.Player.UpdateIsInCombat();
                    }
                    EmptyHands(trained);
                }

                // Bonuses that belong to guns follow the new type and nothing else.
                var training = new JObject();
                Record["training"] = training;
                UnitEntityData fighter = Heir("ConvertedTrainee", FighterClass, from, to, out UnitEntityData target);
                yield return Until("the trainee", () => fighter.IsInState && target.IsInState, 10);
                fighter.Descriptor.AddFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
                var weapons = new Dictionary<string, BlueprintItemWeapon> { { "longsword to pistol", through(longsword, new[] { pistol }).Blueprint }, { "pistol to longsword", through(pistol, new[] { longsword }).Blueprint } };
                Func<BlueprintItemWeapon, int[]> bonusOf = blueprint =>
                {
                    ItemEntityWeapon held = Equip(fighter, blueprint);
                    return new[] { Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(fighter, held, 0)).Result, Rulebook.Trigger(new RuleCalculateWeaponStats(fighter, held, null)).DamageDescription.First().Bonus };
                };
                Dictionary<string, int[]> bare = weapons.ToDictionary(value => value.Key, value => bonusOf(value.Value));
                AddFeat(fighter, FirearmTrainingGuid);
                foreach (KeyValuePair<string, BlueprintItemWeapon> value in weapons)
                {
                    int[] with = bonusOf(value.Value);
                    int expected = value.Key == "longsword to pistol" ? 1 : 0;
                    training[value.Key] = new JArray(with[0] - bare[value.Key][0], with[1] - bare[value.Key][1]);
                    Expect(with[0] - bare[value.Key][0] == expected && with[1] - bare[value.Key][1] == expected, "Fighter firearm training gives " + value.Key + " " + training[value.Key]);
                }
                EmptyHands(fighter);
                TakeAway(fighter, target, far, near);
            }
            finally
            {
                observer.Shooters.Remove(trained);
                EmptyHands(trained);
                EmptyHands(untrained);
                TakeAway(trained, untrained);
                ammunition.Dispose();
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
                Restore(silenced);
            }
        }
    }
}
