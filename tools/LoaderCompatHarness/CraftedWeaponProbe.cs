using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Weapons that went through the installed crafting mod's own blueprint builder and its own CraftItem and WorkOnProjects
    /// methods. "craftedNamedWeapons" compares each named weapon with its upgraded copy; "craftedFirearmProjects" follows
    /// single pistols through timed projects; "craftedSaveSetup" and "craftedSaveCheck" do the reading across a save.
    /// Only the crafting mod's IMGUI button is not pressed here.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const BindingFlags CraftAny = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string CarrierType = "KingmakerGunslinger.GunChemist.GunChemistRuntime+Carrier";
        private const string RecordType = "KingmakerGunslinger.GunChemist.OrdnanceInfusionRecord";
        private const string GuardType = "KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsTransactionGuard";

        private static Type CraftMain() => CraftOps.CmiMain();

        private static bool HasCrafting() => UnityModManagerNet.UnityModManager.modEntries.Any(value => value.Info.Id.StartsWith("CraftMagicItems", StringComparison.Ordinal));

        /// <summary>The crafting mod's copy of a weapon with one more enchantment it does not have yet.</summary>
        private static BlueprintItemWeapon CraftedCopy(BlueprintItemWeapon weapon, string enchantment = null)
        {
            BlueprintWeaponEnchantment added = (enchantment == null ? new[] { "Frost", "Flaming", "Corrosive" } : new[] { enchantment }).Select(CraftOps.Enchantment)
                .First(value => !weapon.Enchantments.Contains(value));
            var copy = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(CraftOps.CustomGuid(weapon.AssetGuid, added.AssetGuid));
            if (copy == null || ReferenceEquals(copy, weapon) || !copy.Enchantments.Contains(added))
                throw new InvalidOperationException("the crafting mod made no upgraded copy of " + weapon.name);
            return copy;
        }

        private static ItemEntityWeapon GiveItem(BlueprintItemWeapon blueprint) => (ItemEntityWeapon)Game.Instance.Player.Inventory.Add(new ItemEntityWeapon(blueprint));

        private static ItemEntityWeapon CraftNow(ItemEntityWeapon source, BlueprintItemWeapon copy)
        {
            var result = new ItemEntityWeapon(copy);
            CraftMain().GetMethod("CraftItem", CraftAny).Invoke(null, new object[] { result, source });
            return result;
        }

        private static bool InBag(ItemEntity item) => Game.Instance.Player.Inventory.Contains(item);

        /// <summary>
        /// Removes finished actors the engine's own way. One that is only disposed stays in the area's unit list, the engine
        /// keeps remembering it as an enemy, and Cleave then fails on it because it has no body to measure a reach to.
        /// </summary>
        private void TakeAway(params UnitEntityData[] units)
        {
            foreach (UnitEntityData unit in units)
            {
                observer.Units.Remove(unit);
                spawned.Remove(unit);
                RemoveWitness(unit);
                Game.Instance.State.AwakeUnits.Remove(unit);
            }
        }

        private static int Bodiless(UnitEntityData unit) => unit.Memory.Enemies.Count(info => info.Unit != null && info.Unit.View == null);

        // ---- named weapons ----

        private IEnumerator<object> CraftedNamedWeapons()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                Expect(named.Length == 4, "expected four named weapon bonuses, found " + named.Length);
                foreach (HeldBonus bonus in named)
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                foreach (object w in CraftedMoonlitDamage(named.Single(value => value.OneHanded), from, to)) yield return w;
                foreach (object w in CraftedCleave(from, to)) yield return w;
                foreach (object w in CraftedNamedControls(from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        /// <summary>How the copies under test are made, and what their rows are called. Without it: one ordinary upgrade.</summary>
        private Func<BlueprintItemWeapon, BlueprintItemWeapon> copyOf;
        private string copyKind = "";

        private BlueprintItemWeapon CopyOf(BlueprintItemWeapon weapon) => copyOf == null ? CraftedCopy(weapon) : copyOf(weapon);

        /// <summary>The very item to test, where one was saved; otherwise a new one of its kind.</summary>
        private Func<BlueprintItemWeapon, ItemEntityWeapon> entityOf;

        private void Hold(UnitEntityData unit, ItemEntityWeapon item, bool oneHanded)
        {
            Hands(unit)[1].RemoveItem();
            Hands(unit)[0].RemoveItem();
            if (InBag(item)) Game.Instance.Player.Inventory.Remove(item);
            unit.Body.PrimaryHand.InsertItem(item);
            if (oneHanded) unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardDagger")));
            if (!ReferenceEquals(unit.Body.PrimaryHand.MaybeItem, item)) throw new InvalidOperationException(item.Blueprint.name + " did not stay in the hand");
        }

        /// <summary>The very item to test where one is given, otherwise a new one.</summary>
        private ItemEntityWeapon TakeUp(UnitEntityData unit, BlueprintItemWeapon blueprint)
        {
            if (entityOf == null) return Equip(unit, blueprint);
            ItemEntityWeapon item = entityOf(blueprint);
            if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem();
            Hold(unit, item, false);
            return item;
        }

        /// <summary>An item that is tested again must not go with the one who held it.</summary>
        private void PutDown(UnitEntityData unit)
        {
            if (entityOf == null) return;
            EmptyHands(unit);
        }

        private RuleAttackWithWeapon Strike(UnitEntityData unit, UnitEntityData target, ItemEntityWeapon weapon, int natural, bool opportunity)
        {
            UnityEngine.Random.InitState(Seed(natural));
            return Rulebook.Trigger(new RuleAttackWithWeapon(unit, target, weapon, 0) { IsAttackOfOpportunity = opportunity });
        }

        private static string Definition(BlueprintItemWeapon weapon) => string.Join(",", Fixed(weapon)) + "|" + weapon.Cost + "|" + weapon.Name + "|" + weapon.Description + "|" + weapon.Type.AssetGuid + "|" + string.Join(",", weapon.Enchantments.SelectMany(value => value.ComponentsArray).Select(value => value == null ? "none" : value.name));

        /// <summary>
        /// The original, the copy under test and one more copy, each in a hand of its own and each earning its bonus with its
        /// own attack. A buff-based bonus must not come from a miss or an ordinary hit; every bonus must go with the weapon,
        /// with the weapon set and after its round, and come back with the weapon while it still runs.
        /// </summary>
        private IEnumerable<object> CraftedStat(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + bonus.Key] = row;
            // Without a crafting mod only the original is there to be tested.
            bool crafting = HasCrafting();
            BlueprintItemWeapon copy = crafting ? CopyOf(bonus.Weapon) : bonus.Weapon;
            row["copy"] = copy.AssetGuid;
            var fact = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Facts.BlueprintUnitFact>().Single(value => value.name == bonus.Key);
            var buff = fact as BlueprintBuff;
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            BlueprintItemWeapon second = !crafting ? copy : CraftedCopy(copy, copy.Enchantments.Any(value => value.name == "Shock") ? "Thundering" : "Shock");
            string original = Definition(bonus.Weapon), first = Definition(copy);
            ItemEntityWeapon sibling = GiveItem(bonus.Weapon);
            int siblingParts = sibling.Enchantments.Count;
            var kinds = new Dictionary<string, ItemEntityWeapon> { { "original", new ItemEntityWeapon(bonus.Weapon) } };
            if (crafting)
            {
                kinds.Add("copy", entityOf == null ? new ItemEntityWeapon(copy) : entityOf(copy));
                kinds.Add("anotherCopy", new ItemEntityWeapon(second));
            }
            foreach (KeyValuePair<string, ItemEntityWeapon> kind in kinds)
            {
                var step = new JObject();
                row[kind.Key] = step;
                // A new wielder each time: nothing that another weapon earned can be read here.
                UnitEntityData unit = Heir("Crafted_" + bonus.Key + kind.Key, FighterClass, from, to, out UnitEntityData target);
                yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
                unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
                target.Stats.HitPoints.BaseValue = 100000;
                ItemEntityWeapon held = kind.Value;
                Hold(unit, new ItemEntityWeapon(plain), bonus.OneHanded);
                int bare = bonus.Read(unit, target);
                Hold(unit, held, bonus.OneHanded);
                if (buff != null)
                {
                    bool spear = bonus.Key.Contains("Boughkeeper");
                    var earned = new JObject();
                    step["earnedBy"] = earned;
                    Strike(unit, target, held, 1, spear);
                    earned[spear ? "missed opportunity attack" : "miss"] = OnUnit(unit, buff) != null;
                    Strike(unit, target, held, 10, false);
                    earned["ordinary hit"] = OnUnit(unit, buff) != null;
                    if (spear) Strike(unit, target, held, 10, true); else ConfirmedCritical(unit, target, held, null);
                    earned[spear ? "opportunity attack that hits" : "confirmed critical hit"] = OnUnit(unit, buff) != null;
                    Expect(earned.Properties().Select(value => (bool)value.Value).SequenceEqual(new[] { false, false, true }), copyKind + bonus.Key + ", " + kind.Key + ": earned by " + earned);
                }
                else Expect(unit.Descriptor.HasFact(fact), copyKind + bonus.Key + ", " + kind.Key + ": its feature was not granted");
                var values = new JObject { ["held"] = bonus.Read(unit, target) - bare };
                step["bonus"] = values;
                Hold(unit, new ItemEntityWeapon(plain), bonus.OneHanded);
                values["another weapon"] = bonus.Read(unit, target) - bare;
                Hold(unit, held, bonus.OneHanded);
                values["held again"] = bonus.Read(unit, target) - bare;
                unit.Body.CurrentHandEquipmentSetIndex = 1;
                values["other weapon set"] = bonus.Read(unit, target) - bare;
                unit.Body.CurrentHandEquipmentSetIndex = 0;
                values["first weapon set"] = bonus.Read(unit, target) - bare;
                int[] expected = { bonus.Value, 0, bonus.Value, 0, bonus.Value };
                if (bonus.OneHanded)
                {
                    Hands(unit)[1].RemoveItem();
                    values["in two hands"] = bonus.Read(unit, target) - bare;
                    unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Type != null && value.Type.name.Contains("Wakizashi") && value.AssetGuid.Length == 32).OrderBy(value => value.Cost).First()));
                    values["with a wakizashi"] = bonus.Read(unit, target) - bare;
                    expected = expected.Concat(new[] { 0, bonus.Value }).ToArray();
                }
                if (buff != null)
                {
                    // Still in the hand when its round is over: the bonus ends by itself.
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(4.0);
                    values["after four seconds"] = bonus.Read(unit, target) - bare;
                    yield return GameSeconds(3.0);
                    Game.Instance.IsPaused = true;
                    values["after seven seconds"] = bonus.Read(unit, target) - bare;
                    expected = expected.Concat(new[] { bonus.Value, 0 }).ToArray();
                    Expect(OnUnit(unit, buff) == null, copyKind + bonus.Key + ", " + kind.Key + ": its buff outlived the round");
                }
                Expect(values.Properties().Select(value => (int)value.Value).SequenceEqual(expected), copyKind + bonus.Key + ", " + kind.Key + ": " + values + ", expected " + string.Join(",", expected.Select(value => value.ToString())));
                Hands(unit)[1].RemoveItem();
                Hands(unit)[0].RemoveItem();
                TakeAway(unit, target);
                yield return null;
            }
            // None of this may have reached a definition or an untouched item of the same kind.
            row["untouched"] = new JObject { ["definition"] = original == Definition(bonus.Weapon), ["copyDefinition"] = first == Definition(copy), ["siblingEnchantments"] = sibling.Enchantments.Count == siblingParts,
                ["copiesDiffer"] = !crafting || !ReferenceEquals(copy, second) && !Fixed(copy).SequenceEqual(Fixed(second)) };
            Expect(((JObject)row["untouched"]).Properties().All(value => (bool)value.Value), copyKind + bonus.Key + ": a definition or an untouched weapon changed: " + row["untouched"]);
            if (InBag(sibling)) Game.Instance.Player.Inventory.Remove(sibling);
            foreach (ItemEntityWeapon made in kinds.Values) if (InBag(made)) Game.Instance.Player.Inventory.Remove(made);
        }

        private static int Rolled(UnitEntityData unit, UnitEntityData target)
        {
            RuleAttackRoll roll = Rulebook.Trigger(new RuleAttackRoll(unit, target, unit.Body.PrimaryHand.MaybeWeapon, 0));
            return roll.AttackBonus;
        }

        private IEnumerable<object> CraftedMoonlitDamage(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + "moonlitDamage"] = row;
            UnitEntityData unit = Heir("CraftedMoonlit", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon copy = CopyOf(bonus.Weapon);
            // A copy of another type follows that type's own grip rules; only the katana costs a Fighter 4 in one hand. A
            // shield fills the other hand: a second weapon has its own penalty, and the game adds 4 for the grip to the roll only.
            bool katana = copy.Type == bonus.Weapon.Type;
            Func<BlueprintItemWeapon, bool, JArray> read = (weapon, twoHands) =>
            {
                Equip(unit, weapon);
                if (!twoHands) unit.Body.SecondaryHand.InsertItem(ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Shields.BlueprintItemShield>().Where(value => value.WeaponComponent == null && value.ArmorComponent != null && value.ArmorComponent.Enchantments.Count == 0 && value.ArmorComponent.ProficiencyGroup != Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.TowerShield && value.AssetGuid.Length == 32).OrderBy(value => value.ArmorComponent.ProficiencyGroup == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Buckler ? 0 : 1).ThenBy(value => value.name, StringComparer.Ordinal).First().CreateEntity());
                long before = Counter(EasternDiagnostics, "MoonlitDamageApplications");
                RuleCalculateWeaponStats stats = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, unit.Body.PrimaryHand.MaybeWeapon, null));
                return new JArray(stats.DamageDescription.First().Bonus, Counter(EasternDiagnostics, "MoonlitDamageApplications") - before,
                    Rolled(unit, target));
            };
            var attack = new Dictionary<bool, int>();
            foreach (bool twoHands in new[] { true, false })
            {
                JArray original = read(bonus.Weapon, twoHands), upgraded = read(copy, twoHands);
                row[twoHands ? "twoHands" : "oneHand"] = new JObject { ["original: damage bonus, applications, attack bonus"] = original, ["copy"] = upgraded };
                attack[twoHands] = (int)upgraded[2];
                Expect((int)original[1] == (twoHands ? 1 : 0), "Moonlit Crossing itself applied its damage " + original[1] + " times");
                Expect(JToken.DeepEquals(original[0], upgraded[0]) && JToken.DeepEquals(original[1], upgraded[1]) && (!katana || JToken.DeepEquals(original, upgraded)), "Moonlit Crossing copy: damage and attack " + upgraded + ", original " + original);
            }
            // The two points come from the weapon's own feature: without it they are gone, and one hand never had them.
            var rule = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Facts.BlueprintUnitFact>().Single(value => value.name == bonus.Key);
            foreach (bool twoHands in new[] { true, false })
            {
                int with = (int)read(copy, twoHands)[0];
                bool had = unit.Descriptor.HasFact(rule);
                unit.Descriptor.RemoveFact(rule);
                int without = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, unit.Body.PrimaryHand.MaybeWeapon, null)).DamageDescription.First().Bonus;
                row[twoHands ? "ownDamageInTwoHands" : "ownDamageInOneHand"] = with - without;
                Expect(had && with - without == (twoHands ? 2 : 0), "Moonlit Crossing copy adds " + (with - without) + " damage in " + (twoHands ? "two hands" : "one hand"));
            }
            // A Fighter has the martial two-handed grip only, so the katana costs exactly 4 in one hand.
            Expect(attack[true] - attack[false] == (katana ? 4 : 0), "the katana copy's one-handed penalty is " + (attack[true] - attack[false]));
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>Kingmaker's Cleave against four neighbours: an ordinary weapon reaches two, Mountain-Sunder and its copy three.</summary>
        private IEnumerable<object> CraftedCleave(Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[copyKind + "mightyCleaving"] = row;
            var original = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MountainSunder");
            var cleave = ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(value => value.ComponentsArray.OfType<AbilityCustomCleave>().Any())
                .OrderBy(value => value.name.Length).First();
            row["ability"] = cleave.name + " " + cleave.AssetGuid;
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
            foreach (var test in new[] { new { Name = "ordinary", Weapon = plain, Reach = 2, Greater = false }, new { Name = "original", Weapon = original, Reach = 3, Greater = false },
                new { Name = "copy", Weapon = CopyOf(original), Reach = 3, Greater = false }, new { Name = "ordinaryWithGreaterCleave", Weapon = plain, Reach = 4, Greater = true },
                new { Name = "copyWithGreaterCleave", Weapon = CopyOf(original), Reach = 4, Greater = true } }.Where(value => copyKind == "" || value.Name.StartsWith("copy")))
            {
                UnitEntityData unit = Heir("Cleaver_" + test.Name, FighterClass, from, to, out UnitEntityData first);
                Vector3 ahead = (to - from).normalized, side = Vector3.Cross(Vector3.up, ahead);
                // Four separate neighbours on an arc, all inside a greatsword's reach.
                var foes = new List<UnitEntityData> { first };
                while (foes.Count < 4) foes.Add(SpawnHostile(unit, from + ahead * 2f));
                yield return Until("the cleaver's neighbours", () => unit.IsInState && foes.All(foe => foe.IsInState), 10);
                float[] angles = { -25f, 25f, -75f, 75f };
                for (int index = 0; index < foes.Count; index++)
                {
                    foes[index].IsBrainActive = false;
                    foes[index].Position = from + Quaternion.AngleAxis(angles[index], Vector3.up) * ahead * 1.4f;
                    foes[index].Stats.HitPoints.BaseValue = 100000;
                }
                unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
                unit.Descriptor.AddFact(cleave);
                if (test.Greater) unit.Descriptor.AddFact(cleave.ComponentsArray.OfType<AbilityCustomCleave>().Single().GreaterFeature);
                TakeUp(unit, test.Weapon);
                foreach (UnitEntityData foe in foes) Fight(unit, foe);
                foreach (UnitEntityData one in foes.Concat(new[] { unit })) if (!Game.Instance.State.AwakeUnits.Contains(one)) Game.Instance.State.AwakeUnits.Add(one);
                foreach (object w in Frames(2)) yield return w;
                int[] before = foes.Select(foe => foe.Damage).ToArray();
                var made = new JObject();
                row[test.Name] = made;
                made["bodilessEnemiesRemembered"] = Bodiless(unit);
                Expect((int)made["bodilessEnemiesRemembered"] == 0, "the cleaver remembers " + made["bodilessEnemiesRemembered"] + " enemies that were taken away");
                Game.Instance.IsPaused = false;
                // A natural 1 misses at any bonus and ends the chain, so every swing of this one actor rolls a 10.
                observer.EverySwing = new KeyValuePair<UnitEntityData, int>(unit, Seed(10));
                UnitUseAbility command = Use(unit, cleave, first, made);
                yield return Until("the cleave", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 20);
                observer.EverySwing = default;
                Game.Instance.IsPaused = true;
                int hurt = foes.Where((foe, index) => foe.Damage > before[index]).Count();
                made["command"] = Used(command);
                made["started"] = command.IsStarted;
                made["reachable"] = foes.Count(foe => Kingmaker.Controllers.Combat.UnitEngagementExtension.IsReach(unit, foe, unit.Body.PrimaryHand));
                Expect((int)made["reachable"] == 4, "only " + made["reachable"] + " of four neighbours were within reach");
                made["hurt"] = hurt;
                Expect(hurt == test.Reach, "Cleave with the " + test.Name + " weapon hurt " + hurt + " of four, expected " + test.Reach);
                foreach (UnitEntityData one in foes.Concat(new[] { unit })) one.CombatState.LeaveCombat();
                PutDown(unit);
                TakeAway(foes.Concat(new[] { unit }).ToArray());
                Game.Instance.Player.UpdateIsInCombat();
                yield return null;
                if (!command.IsStarted) break;
            }

            foreach (object w in CraftedForceDamage(CopyOf(original), row, from, to)) yield return w;
        }

        /// <summary>What has no reason to change: Unfixed Form's larger damage in another size, Heirloom traits, and a spear that is not Boughkeeper.</summary>
        private IEnumerable<object> CraftedNamedControls(Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record["namedControls"] = row;
            UnitEntityData unit = Heir("CraftedControl", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            target.Stats.HitPoints.BaseValue = 100000;
            var unfixed = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_UnfixedForm");
            foreach (KeyValuePair<string, BlueprintItemWeapon> one in new Dictionary<string, BlueprintItemWeapon> { { "unfixedForm", unfixed }, { "unfixedFormCopy", CraftedCopy(unfixed) } })
            {
                ItemEntityWeapon held = Equip(unit, one.Value);
                Func<string> dice = () => Rulebook.Trigger(new RuleCalculateWeaponStats(unit, held, null)).DamageDescription.First().Dice.ToString();
                long start = Counter(EasternDiagnostics, "UnfixedFormApplications");
                string usual = dice();
                long still = Counter(EasternDiagnostics, "UnfixedFormApplications") - start;
                Kingmaker.Enums.Size size = unit.Descriptor.State.Size;
                unit.Descriptor.State.Size = Kingmaker.Enums.Size.Large;
                string large = dice();
                unit.Descriptor.State.Size = size;
                row[one.Key] = new JObject { ["usual"] = usual, ["large"] = large, ["applications"] = new JArray(still, Counter(EasternDiagnostics, "UnfixedFormApplications") - start - still) };
                Expect(still == 0 && (long)row[one.Key]["applications"][1] == 1 && usual != large, one.Key + ": " + row[one.Key]);
            }
            Expect(JToken.DeepEquals(row["unfixedForm"], row["unfixedFormCopy"]), "Unfixed Form and its copy differ: " + row);

            // An upgraded heirloom is still a weapon of the category that its trait names.
            object nodachi = Member(ProductStatic(Bootstrap, "EasternWeapons"), "HeirloomNodachi");
            Heirloom katana = KatanaHeirloom(), spear = SpearHeirloom();
            var plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
            foreach (HeldBonus trait in new[] { ManeuverHeirloom("heirloomKatana", katana.Maneuver, katana.ManeuverBonus, katana.Masterwork), ManeuverHeirloom("heirloomSpear", spear.Maneuver, spear.ManeuverBonus, spear.Masterwork),
                ManeuverHeirloom("heirloomNodachi", (BlueprintFeature)Member(nodachi, "CombatManeuver"), (BlueprintFeature)Member(nodachi, "CombatManeuverBonus"),
                    (BlueprintItemWeapon)((Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection)Member(nodachi, "Selection")).ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddStartingEquipment>().Single().BasicItems.Single()) })
            {
                Equip(unit, plain);
                trait.Grant(unit);
                int bare = trait.Read(unit, target);
                Equip(unit, trait.Weapon);
                int with = trait.Read(unit, target) - bare;
                Equip(unit, CraftedCopy(trait.Weapon));
                int copy = trait.Read(unit, target) - bare;
                row[trait.Key] = new JArray(with, copy);
                Expect(with == trait.Value && copy == trait.Value, trait.Key + ": the trait gives " + with + ", with an upgraded weapon " + copy);
            }

            // An upgraded ordinary spear earns nothing from an opportunity attack.
            HeldBonus bough = NamedWeaponBonuses().Single(value => value.Key.Contains("Boughkeeper"));
            var buff = (BlueprintBuff)ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Facts.BlueprintUnitFact>().Single(value => value.name == bough.Key);
            ItemEntityWeapon ordinary = Equip(unit, CraftedCopy(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongspear")));
            Strike(unit, target, ordinary, 10, true);
            row["ordinarySpearEarnsTheBonus"] = OnUnit(unit, buff) != null;
            Expect(!(bool)row["ordinarySpearEarnsTheBonus"], "an upgraded longspear earns Boughkeeper's bonus");
            EmptyHands(unit);
            TakeAway(unit, target);
            yield return null;
        }

        private IEnumerable<object> CraftedForceDamage(BlueprintItemWeapon copy, JObject row, Vector3 from, Vector3 to)
        {
            UnitEntityData unit = Heir("CraftedForce", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            unit.Descriptor.AddFact(ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "PowerAttackFeature"));
            target.Stats.HitPoints.BaseValue = 100000;
            ItemEntityWeapon weapon = TakeUp(unit, copy);
            var power = unit.Descriptor.ActivatableAbilities.Enumerable.Single(value => value.Blueprint.name.StartsWith("PowerAttack"));
            // The toggle is on by default.
            power.IsOn = false;
            Game.Instance.IsPaused = false;
            yield return Until("Power Attack to end", () => !power.IsRunning, 15);
            long start = Counter(EasternDiagnostics, "MountainSunderApplications");
            int events = observer.Damage.Count;
            Attack(unit, target, weapon, 10, false, null);
            long without = Counter(EasternDiagnostics, "MountainSunderApplications") - start;
            Game.Instance.IsPaused = false;
            power.IsOn = true;
            yield return Until("Power Attack", () => power.IsRunning, 15);
            Attack(unit, target, weapon, 10, false, null);
            Attack(unit, target, weapon, 10, false, null);
            long with = Counter(EasternDiagnostics, "MountainSunderApplications") - start - without;
            int force = (int)Counter(EasternDiagnostics, "LastMountainSunderDamage");
            // The packet is a damage event of its own, beside the weapon's.
            JObject[] packets = observer.Damage.Skip(events).OfType<JObject>().Where(value => (string)value["sourceId"] == unit.UniqueId && value["hasAttackRoll"] != null && !(bool)value["hasAttackRoll"]).ToArray();
            yield return GameSeconds(6.5);
            Attack(unit, target, weapon, 10, false, null);
            long next = Counter(EasternDiagnostics, "MountainSunderApplications") - start - without - with;
            Game.Instance.IsPaused = true;
            row["copyForceWithoutAndWithPowerAttack"] = new JArray(without, with, next);
            row["forcePacket"] = new JObject { ["events"] = packets.Length, ["rolled"] = force, ["applied"] = new JArray(packets.Select(value => value["applied"])) };
            Expect(without == 0 && with == 1 && next == 1, "the copy's force damage applied " + without + ", " + with + " and in the next round " + next + " times, expected 0, 1 and 1");
            Expect(packets.Length == 1 && force >= 1 && force <= 6 && (int)packets[0]["applied"] == force, "the force damage is not one packet of 1 to 6: " + row["forcePacket"]);
            PutDown(unit);
            TakeAway(unit, target);
            yield return null;
        }

        // ---- firearms in timed projects ----

        private static object InfusionCarrier() => Product(CarrierType).GetField("Instance", CraftAny).GetValue(null);

        private static object Infusion(ItemEntity item)
        {
            object read = InfusionCarrier().GetType().GetMethod("Read", CraftAny).Invoke(InfusionCarrier(), new object[] { item });
            return Member(read, "Status").ToString() == "Absent" ? null : Member(read, "Record") ?? "invalid: " + Member(read, "Reason");
        }

        private static object Infuse(ItemEntity item, UnitEntityData creator, int level, double ageSeconds)
        {
            object record = Product(RecordType).GetMethod("Create", CraftAny).Invoke(null,
                new object[] { creator.UniqueId, level, 4, 0, 0, (decimal)Math.Floor(Now() - ageSeconds), null });
            InfusionCarrier().GetType().GetMethod("Attach", CraftAny).Invoke(InfusionCarrier(), new[] { item, record, creator });
            return record;
        }

        /// <summary>Read from the item's own collection: the list behind Enchantments is refreshed only once in a frame. A new plain item has none.</summary>
        private static IEnumerable<ItemEnchantment> Layers(ItemEntity item) => item.EnchantmentsCollection == null ? Enumerable.Empty<ItemEnchantment>() : item.EnchantmentsCollection.RawFacts.Cast<ItemEnchantment>();

        private static string[] Tokens(ItemEntityWeapon item) => Layers(item).Where(value => value.Blueprint.ComponentsArray.Any(part => part != null && part.GetType().Name == "FirearmStateTokenComponent")).Select(value => value.Blueprint.AssetGuid).ToArray();

        private static IList Projects(UnitEntityData caster, out object timer)
        {
            timer = CraftMain().GetMethod("GetCraftingTimerComponentForCaster", CraftAny).Invoke(null, new object[] { caster.Descriptor, true });
            return (IList)Member(timer, "CraftingProjects");
        }

        /// <summary>A paid timed upgrade with one point of work left, built by the crafting mod's own project constructor.</summary>
        private static object Queue(UnitEntityData caster, ItemEntityWeapon source, ItemEntityWeapon result, int gold)
        {
            IList projects = Projects(caster, out object timer);
            Type type = projects.GetType().GetGenericArguments()[0];
            ConstructorInfo constructor = type.GetConstructors(CraftAny).Single(value => value.GetParameters().Length > 5);
            object[] arguments = constructor.GetParameters().Select(value => value.HasDefaultValue ? value.DefaultValue : null).ToArray();
            arguments[0] = caster; arguments[1] = 1; arguments[2] = gold; arguments[3] = 1; arguments[4] = result; arguments[5] = "KMGMagicFirearms";
            arguments[Array.FindIndex(constructor.GetParameters(), value => value.Name == "upgradeItem")] = source;
            foreach (string list in new[] { "spellPrerequisites", "featPrerequisites", "crafterPrerequisites" })
            {
                int index = Array.FindIndex(constructor.GetParameters(), value => value.Name == list);
                arguments[index] = Array.CreateInstance(constructor.GetParameters()[index].ParameterType.GetElementType(), 0);
            }
            object project = constructor.Invoke(arguments);
            timer.GetType().GetMethod("AddProject", CraftAny).Invoke(timer, new[] { project });
            ((IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null))[source] = project;
            return project;
        }

        private static void Work(UnitEntityData caster)
        {
            Projects(caster, out object timer);
            timer.GetType().GetField("LastUpdated", CraftAny).SetValue(timer, Game.Instance.Player.GameTime - TimeSpan.FromDays(3));
            CraftMain().GetMethod("WorkOnProjects", CraftAny).Invoke(null, new object[] { caster.Descriptor, false });
        }

        private IEnumerator<object> CraftedFirearmProjects()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            var given = new List<ItemEntityWeapon>();
            Func<ItemEntityWeapon> pistol = () => { ItemEntityWeapon item = GiveItem(Firearm("Pistol")); given.Add(item); return item; };
            BlueprintItemWeapon copy = CraftedCopy(Firearm("Pistol"), "Enhancement1");
            Func<ItemEntityWeapon> result = () => { var item = new ItemEntityWeapon(copy); given.Add(item); return item; };
            IList projects = Projects(caster, out object timer);
            Expect(projects.Count == 0, "the fixture already has " + projects.Count + " projects");
            Func<object, string> message = project => (string)Member(project, "LastMessage") ?? "";
            try
            {
                // 1. A loaded, infused pistol beside an identical plain one.
                ItemEntityWeapon paid = pistol(), twin = pistol(), made = result();
                LoadRound(paid);
                object layer = Infuse(paid, caster, 8, 0);
                string[] tokens = Tokens(paid);
                TimeSpan? ends = paid.Enchantments.Single(value => ReferenceEquals(value.Blueprint, Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Infusion"))).EndTime;
                Queue(caster, paid, made, 100);
                Work(caster);
                var row = new JObject { ["sourceTokens"] = new JArray(tokens), ["resultTokens"] = new JArray(Tokens(made)), ["resultInfusion"] = Infusion(made)?.ToString(),
                    ["sameRecord"] = layer.Equals(Infusion(made)), ["projectsLeft"] = projects.Count, ["resultInBag"] = InBag(made), ["sourceInBag"] = InBag(paid), ["twinInBag"] = InBag(twin) };
                Record["finished"] = row;
                Expect(tokens.Length == 1 && tokens.SequenceEqual(Tokens(made)), "the loaded round did not move to the upgraded pistol");
                Expect(layer.Equals(Infusion(made)), "the paid infusion did not move to the upgraded pistol");
                Expect(made.Enchantments.Any(value => ReferenceEquals(value.Blueprint, Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Infusion")) && value.EndTime == ends), "the infusion's deadline changed");
                Expect(projects.Count == 0 && InBag(made) && !InBag(paid) && InBag(twin) && Tokens(twin).Length == 0 && Infusion(twin) == null, "the finished upgrade left the wrong items");

                // 1b. The pistol is in the hand when the work starts, and in another weapon set when it ends.
                ItemEntityWeapon carried = pistol(), better = result();
                LoadRound(carried);
                foreach (var set in caster.Body.HandsEquipmentSets.Take(2)) if (set.PrimaryHand.HasItem) set.PrimaryHand.RemoveItem();
                Kingmaker.Items.Slots.ItemSlot first = caster.Body.HandsEquipmentSets[0].PrimaryHand, last = caster.Body.HandsEquipmentSets[1].PrimaryHand;
                first.InsertItem(carried);
                Queue(caster, carried, better, 100);
                first.RemoveItem();
                last.InsertItem(carried);
                Work(caster);
                Record["movedBetweenSets"] = new JObject { ["projectsLeft"] = projects.Count, ["first"] = first.MaybeItem?.Blueprint.AssetGuid, ["last"] = last.MaybeItem?.Blueprint.AssetGuid, ["resultTokens"] = Tokens(better).Length, ["twinInBag"] = InBag(twin) };
                Expect(projects.Count == 0 && !first.HasItem && (ReferenceEquals(last.MaybeItem, better) || InBag(better)) && !InBag(carried) && InBag(twin) && Tokens(better).Length == 1,
                    "a pistol moved to another weapon set did not finish its own project: " + Record["movedBetweenSets"]);
                if (last.HasItem) last.RemoveItem();

                // 2. The original is out of reach while its identical twin is in the bag; then it comes back.
                ItemEntityWeapon away = pistol(), second = result();
                LoadRound(away);
                object waiting = Queue(caster, away, second, 100);
                Game.Instance.Player.Inventory.Remove(away);
                Work(caster);
                TimeSpan clock = (TimeSpan)Member(timer, "LastUpdated");
                row = new JObject { ["message"] = message(waiting), ["kept"] = projects.Contains(waiting), ["sameInput"] = ReferenceEquals(Member(waiting, "UpgradeItem"), away),
                    ["twinInBag"] = InBag(twin), ["resultInBag"] = InBag(second), ["clockBehindSeconds"] = (Game.Instance.Player.GameTime - clock).TotalSeconds };
                Record["missingOriginal"] = row;
                Expect((bool)row["kept"] && (bool)row["sameInput"] && InBag(twin) && !InBag(second), "a look-alike paid for the missing pistol");
                Expect(message(waiting).StartsWith("Waiting for the original"), "no waiting message: " + message(waiting));
                Expect((double)row["clockBehindSeconds"] <= 0, "waiting days are still owed as work");
                Game.Instance.Player.Inventory.Add(away);
                Work(caster);
                row["afterReturn"] = new JObject { ["projectsLeft"] = projects.Count, ["resultTokens"] = Tokens(second).Length, ["twinInBag"] = InBag(twin) };
                Expect(projects.Count == 0 && InBag(second) && !InBag(away) && InBag(twin) && Tokens(second).Length == 1, "the returned pistol did not finish its own project");

                // 3. An unclear loading record holds the project; cancelling it refunds the price.
                ItemEntityWeapon unclear = pistol(), third = result();
                LoadRound(unclear);
                var other = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().First(value => value.AssetGuid != Tokens(unclear)[0] &&
                    value.ComponentsArray.Any(part => part != null && part.GetType().Name == "FirearmStateTokenComponent"));
                unclear.AddEnchantment(other, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, caster.Descriptor, other), null);
                object held = Queue(caster, unclear, third, 100);
                Work(caster);
                long money = Game.Instance.Player.Money;
                row = new JObject { ["message"] = message(held), ["kept"] = projects.Contains(held), ["sourceInBag"] = InBag(unclear), ["resultInBag"] = InBag(third) };
                Record["unclearState"] = row;
                Expect((bool)row["kept"] && InBag(unclear) && !InBag(third), "an unclear pistol was replaced or its project was lost");
                CraftMain().GetMethod("CancelCraftingProject", CraftAny).Invoke(null, new[] { held });
                row["refund"] = Game.Instance.Player.Money - money;
                row["projectsLeft"] = projects.Count;
                Expect((long)row["refund"] == 100 && projects.Count == 0, "cancelling refunded " + row["refund"] + " of 100");

                // 4. The final transfer itself fails: another infusion is already on the result.
                ItemEntityWeapon good = pistol(), blocked = result();
                LoadRound(good);
                Infuse(good, caster, 8, 0);
                Infuse(blocked, caster, 9, 0);
                object failed = Queue(caster, good, blocked, 100);
                Work(caster);
                row = new JObject { ["message"] = message(failed), ["kept"] = projects.Contains(failed), ["sourceInBag"] = InBag(good), ["resultInBag"] = InBag(blocked),
                    ["indexed"] = ((IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null)).Contains(good) };
                Record["failedTransfer"] = row;
                Expect((bool)row["kept"] && (bool)row["indexed"] && InBag(good) && !InBag(blocked), "a failed transfer lost the project or the pistol");
                if (projects.Contains(failed)) CraftMain().GetMethod("CancelCraftingProject", CraftAny).Invoke(null, new[] { failed });

                // 5. An expired layer stays behind; the plain round moves.
                ItemEntityWeapon late = pistol();
                LoadRound(late);
                Infuse(late, caster, 8, 40000);
                ItemEntityWeapon plain = CraftNow(late, copy);
                given.Add(plain);
                Record["expired"] = new JObject { ["infusion"] = Infusion(plain)?.ToString(), ["tokens"] = Tokens(plain).Length, ["inBag"] = InBag(plain) };
                Expect(Infusion(plain) == null && Tokens(plain).Length == 1 && InBag(plain), "an expired infusion was carried over, or its round was lost");

                // 6. Types the owner can never craft or upgrade, and an owned Advanced Rifle.
                Type guard = Product("KingmakerGunslinger.Bootstrap.BlueprintBootstrap").Assembly.GetType(GuardType);
                if (guard == null) findings.Add("this build has no crafting guard");
                else
                {
                    MethodInfo refusal = guard.Assembly.GetType("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsReflectionBridge", true).GetMethod("CraftRefusal", CraftAny);
                    var types = new JObject();
                    Record["typeRules"] = types;
                    foreach (string kind in new[] { "Pistol", "AdvancedRifle", "AdvancedRevolver" })
                    {
                        object weapon = Member(ProductStatic(Bootstrap, "ProductionFirearms"), kind);
                        var blueprint = (BlueprintItemWeapon)Member(weapon, "Item");
                        string create = (string)refusal.Invoke(null, new object[] { blueprint, null });
                        string upgrade = (string)refusal.Invoke(null, new object[] { blueprint, new ItemEntityWeapon(blueprint) });
                        types[kind] = new JObject { ["create"] = create ?? "allowed", ["upgrade"] = upgrade ?? "allowed" };
                        Expect((create == null) == (kind == "Pistol") && (upgrade == null) == (kind != "AdvancedRevolver"), kind + " crafting rules are wrong: " + types[kind]);
                    }
                }
            }
            finally
            {
                arcana.BaseValue = skill;
                foreach (object project in projects.Cast<object>().ToArray()) projects.Remove(project);
                foreach (ItemEntityWeapon item in given) if (InBag(item)) Game.Instance.Player.Inventory.Remove(item);
            }
            yield return null;
        }

        // ---- controls ----

        /// <summary>
        /// What an upgraded copy must not do, and what it must keep doing outside its own ability: a sheathed copy and a
        /// look-alike give nothing, two sources give one bonus, forms take it away and give it back, the moved round is the one
        /// that is fired, Fighter training follows the gun, and an owned copy counts as owned for campaign recovery.
        /// </summary>
        private IEnumerator<object> CraftedControls()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                RecoveryOwnership(named.Select(value => value.Weapon).ToArray());
                foreach (object w in CraftedShot(from, to)) yield return w;
                foreach (HeldBonus bonus in named)
                    foreach (object w in SheathedAndDoubled(bonus, from, to)) yield return w;
                BlueprintBuff[] forms = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(buff => buff.ComponentsArray.OfType<Kingmaker.UnitLogic.Buffs.Polymorph>().Any())
                    .OrderBy(buff => buff.name, StringComparer.Ordinal).ToArray();
                foreach (HeldBonus bonus in named)
                    foreach (object w in ThroughForms(bonus.On(bonus.Key + "_copyInForms", CraftedCopy(bonus.Weapon)), forms, false, from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> SheathedAndDoubled(HeldBonus bonus, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[bonus.Key + "_controls"] = row;
            UnitEntityData unit = Heir("Control_" + bonus.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the wielder", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon copy = CraftedCopy(bonus.Weapon);
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            Equip(unit, plain);
            int bare = bonus.Read(unit, target);

            // The copy waits in the second weapon set. A buff that is still running must not lend its bonus to the longsword.
            var spare = unit.Body.HandsEquipmentSets[1].PrimaryHand;
            spare.InsertItem(new ItemEntityWeapon(copy));
            bool buffed = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Any(value => value.name == bonus.Key);
            if (buffed) bonus.Grant(unit);
            int sheathed = bonus.Read(unit, target);
            row["sheathed"] = new JObject { ["inSecondSet"] = spare.HasItem, ["bonus"] = sheathed - bare };
            Expect(spare.HasItem && sheathed == bare, bonus.Key + ": a sheathed copy gives " + (sheathed - bare));
            spare.RemoveItem();

            // The same type with the same added enchantment, but not made from the named weapon.
            BlueprintItemWeapon ordinary = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().First(value => value.Type == bonus.Weapon.Type && value.AssetGuid.Length == 32 &&
                value.name.IndexOf("Masterwork", StringComparison.OrdinalIgnoreCase) >= 0);
            Wield(unit, new HeldBonus { Weapon = CraftedCopy(ordinary), OneHanded = bonus.OneHanded });
            if (buffed) bonus.Grant(unit);
            int lookAlike = bonus.Read(unit, target);
            row["lookAlike"] = new JObject { ["item"] = ordinary.name, ["bonus"] = lookAlike - bare };
            Expect(lookAlike == bare, bonus.Key + ": an upgraded " + ordinary.name + " gives " + (lookAlike - bare));

            // The original in one hand and its copy in the other, where the weapon allows it.
            Equip(unit, copy);
            if (!copy.IsTwoHanded && unit.Body.SecondaryHand.CanInsertItem(new ItemEntityWeapon(bonus.Weapon)))
            {
                unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(bonus.Weapon));
                bonus.Grant(unit);
                int both = bonus.Read(unit, target);
                row["bothHands"] = both - bare;
                Expect(unit.Body.SecondaryHand.HasItem && both - bare == bonus.Value, bonus.Key + ": the original and its copy together give " + (both - bare));
            }
            else row["bothHands"] = "the weapon needs both hands";
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>A loaded, infused pistol is upgraded and the copy fired by an ordinary attack order without loading it again, beside a pistol that was never upgraded.</summary>
        private IEnumerable<object> CraftedShot(Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record["firedCopy"] = row;
            UnitEntityData shooter = SpawnFriendly("CraftedGunner", from);
            shooter.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(shooter, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
            shooter.IsBrainActive = false;
            UnitEntityData mark = SpawnHostile(shooter, Vector3.Lerp(from, to, 0.35f));
            mark.IsBrainActive = false;
            observer.Shooters.Add(shooter);
            yield return Until("the gunner", () => shooter.IsInState && mark.IsInState, 10);
            // The game ends an attack order against a target that is already down.
            mark.Stats.HitPoints.BaseValue = 100000;
            Fight(shooter, mark);
            Func<ItemEntityWeapon> paidPistol = () => { var item = new ItemEntityWeapon(Firearm("Pistol")); LoadRound(item); Infuse(item, shooter, 8, 0); return item; };
            ItemEntityWeapon source = paidPistol();
            Game.Instance.Player.Inventory.Add(source);
            ItemEntityWeapon made = CraftNow(source, CraftedCopy(Firearm("Pistol"), "Enhancement1"));
            Game.Instance.Player.Inventory.Remove(made);
            var shots = new JObject();
            row["shots"] = shots;
            Game.Instance.IsPaused = false;
            foreach (KeyValuePair<string, ItemEntityWeapon> gun in new Dictionary<string, ItemEntityWeapon> { { "copy", made }, { "ordinary", paidPistol() } })
            {
                if (shooter.Body.PrimaryHand.HasItem) shooter.Body.PrimaryHand.RemoveItem();
                shooter.Body.PrimaryHand.InsertItem(gun.Value);
                // Nothing loads or infuses the pistol from here on.
                bool paid = Infusion(gun.Value) != null;
                foreach (object w in FireHeld(shooter, mark, shots, gun.Key, 10)) yield return w;
                JToken shot = shots[gun.Key];
                shot["infusedBefore"] = paid;
                shot["infusedAfter"] = Infusion(gun.Value) != null;
                Expect(paid && !(bool)shot["infusedAfter"] && (int)shot["itemAfter"]["loadedRounds"] == 0 && (long)shot["liveDischargesDelta"] == 1 && (long)shot["deliveriesDelta"] == 1,
                    "the " + gun.Key + " pistol did not spend its round and its infusion exactly once");
            }
            Game.Instance.IsPaused = true;
            foreach (UnitEntityData one in new[] { shooter, mark }) one.CombatState.LeaveCombat();
            observer.Shooters.Remove(shooter);
            TakeAway(shooter, mark);
            Game.Instance.Player.UpdateIsInCombat();

            UnitEntityData unit = Heir("CraftedTrainee", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the trainee", () => unit.IsInState && target.IsInState, 10);
            unit.Descriptor.AddFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
            var training = new JObject();
            Record["fighterTraining"] = training;
            BlueprintItemWeapon bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLightCrossbow");
            var weapons = new Dictionary<string, BlueprintItemWeapon> { { "pistol", Firearm("Pistol") }, { "pistolCopy", CraftedCopy(Firearm("Pistol"), "Enhancement1") }, { "crossbowCopy", CraftedCopy(bow, "Enhancement1") } };
            Func<BlueprintItemWeapon, int[]> bonusOf = blueprint =>
            {
                ItemEntityWeapon held = Equip(unit, blueprint);
                return new[] { Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(unit, held, 0)).Result,
                    Rulebook.Trigger(new RuleCalculateWeaponStats(unit, held, null)).DamageDescription.First().Bonus };
            };
            Dictionary<string, int[]> untrained = weapons.ToDictionary(value => value.Key, value => bonusOf(value.Value));
            AddFeat(unit, FirearmTrainingGuid);
            foreach (KeyValuePair<string, BlueprintItemWeapon> value in weapons)
            {
                int[] trained = bonusOf(value.Value);
                int expected = value.Key == "crossbowCopy" ? 0 : 1, attack = trained[0] - untrained[value.Key][0], damage = trained[1] - untrained[value.Key][1];
                training[value.Key] = new JArray(attack, damage);
                Expect(attack == expected && damage == expected, "Fighter firearm training gives " + value.Key + " " + attack + " attack and " + damage + " damage");
            }
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>The product's own ownership inspection, before and after each place an upgraded copy can be kept.</summary>
        private void RecoveryOwnership(BlueprintItemWeapon[] named)
        {
            var rows = new JObject();
            Record["recovery"] = rows;
            Type registry = Product("KingmakerGunslinger.Acquisition.CampaignWeaponRegistry"), recovery = Product("KingmakerGunslinger.Acquisition.CampaignWeaponRecovery");
            var placements = ((IEnumerable)registry.GetMethod("Read", CraftAny).Invoke(null, null)).Cast<object>().ToArray();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            int found = 0;
            foreach (BlueprintItemWeapon weapon in named)
            {
                object placement = placements.SingleOrDefault(value => ReferenceEquals(Member(value, "Item"), weapon));
                if (placement == null) continue;
                found++;
                string key = (string)Member(placement, "Key");
                var row = new JObject();
                rows[key] = row;
                Func<int> owned = () => ((ICollection)Member(recovery.GetMethod("Inspect", CraftAny).Invoke(null, new object[] { key }), "OwnedCopies")).Count;
                Func<string> refusal = () => (string)Member(recovery.GetMethod("Inspect", CraftAny).Invoke(null, new object[] { key }), "Refusal");
                // An item in hand is also listed as part of the party's inventory; only its own equipment line counts here.
                Func<BlueprintItemWeapon, int> equipped = copy => ((IEnumerable)Member(recovery.GetMethod("Inspect", CraftAny).Invoke(null, new object[] { key }), "OwnedCopies")).Cast<string>().Count(value => value.StartsWith("equipment ", StringComparison.Ordinal) && value.Contains("item=" + copy.AssetGuid + ";"));
                // The saved game of this session may hold copies already, so every place is read as a change.
                int none = owned();
                BlueprintItemWeapon once = CraftedCopy(weapon), twice = CraftedCopy(once);
                row["before"] = none;
                row["upgradedTwice"] = twice.AssetGuid;
                var copies = new Dictionary<string, BlueprintItemWeapon> { { "once", once }, { "twice", twice } };
                if (lookCopies.ContainsKey(weapon)) copies.Add("newLook", lookCopies[weapon]);
                if (nestedCopies.ContainsKey(weapon)) copies.Add("reforged", nestedCopies[weapon]);
                foreach (KeyValuePair<string, BlueprintItemWeapon> made in copies)
                {
                    string name = made.Key;
                    BlueprintItemWeapon copy = made.Value;
                    var item = (ItemEntityWeapon)bag.Add(new ItemEntityWeapon(copy));
                    int inBag = owned() - none;
                    string why = refusal();
                    bag.Transfer(item, stash);
                    int inStash = owned() - none;
                    stash.Remove(item);
                    // What the hand holds already is put away for the reading and given back.
                    var slot = main.Body.HandsEquipmentSets.Last().PrimaryHand;
                    ItemEntity worn = slot.MaybeItem;
                    if (worn != null) slot.RemoveItem();
                    int others = equipped(copy);
                    slot.InsertItem(item);
                    int inSet = ReferenceEquals(slot.MaybeItem, item) ? equipped(copy) - others : -1;
                    slot.RemoveItem();
                    if (InBag(item)) bag.Remove(item);
                    if (worn != null) slot.InsertItem(worn);
                    row[name] = new JObject { ["bag"] = inBag, ["stash"] = inStash, ["weaponSet"] = inSet, ["refusal"] = why };
                    Expect(inBag >= 1 && inStash >= 1 && inSet == 1 && why != null && why.StartsWith("Owned"), key + ": an owned copy is not recognized: " + row[name]);
                }
                // The same type from another root is not this weapon.
                BlueprintItemWeapon stranger = CraftedCopy(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().First(value => value.Type == weapon.Type && value.AssetGuid.Length == 32 && !ReferenceEquals(value, weapon)));
                var other = (ItemEntityWeapon)bag.Add(new ItemEntityWeapon(stranger));
                row["unrelated"] = owned() - none;
                bag.Remove(other);
                row["after"] = owned() - none;
                Expect((int)row["unrelated"] == 0 && (int)row["after"] == 0, key + ": an unrelated copy counts as owned, or a test copy was left behind");
            }
            Record["recoveryWeapons"] = found;
            Expect(found >= 3, "only " + found + " named weapons have a campaign recovery");
        }

        // ---- across a save ----

        private IEnumerator<object> CraftedSaveSetup()
        {
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemEntityWeapon source = GiveItem(Firearm("Pistol"));
            LoadRound(source);
            Infuse(source, caster, 8, 0);
            ItemEntityWeapon made = CraftNow(source, CraftedCopy(source.Blueprint, "Enhancement1"));
            Record["pistol"] = CraftOps.Describe(made);
            Expect(InBag(made) && Tokens(made).Length == 1 && Infusion(made) != null, "the crafted pistol was not ready to be saved");

            // Two identical pistols in the stash; the project belongs to the second, loaded one.
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            stash.Add(new ItemEntityWeapon(Firearm("Pistol")));
            var stored = (ItemEntityWeapon)stash.Add(new ItemEntityWeapon(Firearm("Pistol")));
            LoadRound(stored);
            Queue(caster, stored, new ItemEntityWeapon(CraftedCopy(Firearm("Pistol"), "Enhancement1")), 100);
            Record["stashedPlace"] = stash.ToList().IndexOf(stored);
            foreach (HeldBonus bonus in NamedWeaponBonuses())
            {
                ItemEntityWeapon item = CraftNow(GiveItem(bonus.Weapon), CraftedCopy(bonus.Weapon));
                Expect(InBag(item), bonus.Key + ": the crafted copy is not in the bag");
            }
            yield return null;
        }

        private IEnumerator<object> CraftedSaveCheck()
        {
            Game.Instance.IsPaused = true;
            string pistol = Firearm("Pistol").AssetGuid;
            ItemEntityWeapon made = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, CraftedCopy(Firearm("Pistol"), "Enhancement1")));
            Record["pistol"] = CraftOps.Describe(made);
            Record["infusion"] = Infusion(made)?.ToString();
            // Version 0.0.222 lost the infusion in the upgrade and wrote nothing down about a project's stashed firearm.
            bool older = ids.TryGetValue("writtenBy", out string writer) && writer == "0.0.222";
            Expect(Tokens(made).Length == 1 && (older ? Infusion(made) == null : Infusion(made) != null && Infusion(made).GetType().Name == "OrdnanceInfusionRecord"), "the loaded, infused pistol did not survive the save");
            ItemEntityWeapon repaired = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, CraftedCopy(Firearm("Pistol"), "Frost")));
            Record["repairedPistol"] = CraftOps.Describe(repaired);
            Record["repairedCondition"] = FullState(repaired)["condition"];
            Expect(repaired.Enchantments.Count(value => value.Blueprint.name == "Frost") == 1 && (string)Record["repairedCondition"] != "Broken" && made.Enchantments.Count(value => value.Blueprint.name == "Enhancement1") == 1,
                "an upgraded pistol lost its added quality or its repair in the save");
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            IList projects = Projects(caster, out object timer);
            object project = projects.Cast<object>().Single(value => ((ItemEntity)Member(value, "UpgradeItem")).Blueprint.AssetGuid == pistol);
            var input = (ItemEntityWeapon)Member(project, "UpgradeItem");
            ItemEntityWeapon[] stored = stash.OfType<ItemEntityWeapon>().Where(item => item.Blueprint.AssetGuid == pistol).ToArray();
            var row = new JObject { ["pistolsInStash"] = stored.Length, ["inputIsLive"] = stored.Contains(input), ["inputTokens"] = Tokens(input).Length };
            Record["stashedProject"] = row;
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            try
            {
                if (older)
                {
                    // Neither stashed pistol is provably the project's own. It waits, also with both in the bag, and is paid back.
                    string[] state = stored.Select(item => LoadedWith(item) + " " + string.Join(",", Tokens(item))).ToArray();
                    Work(caster);
                    row["message"] = (string)Member(project, "LastMessage");
                    row["waitsInStash"] = projects.Contains(project) && stored.All(item => ReferenceEquals(item.Collection, stash));
                    foreach (ItemEntityWeapon item in stored) stash.Transfer(item, Game.Instance.Player.Inventory);
                    Work(caster);
                    row["waitsInBag"] = projects.Contains(project) && stored.All(InBag);
                    long purse = Game.Instance.Player.Money;
                    row["price"] = Convert.ToInt64(Member(project, "GoldSpent"));
                    CraftCall("CancelCraftingProject", project);
                    row["refund"] = Game.Instance.Player.Money - purse;
                    row["projectsLeft"] = projects.Count;
                    Expect(stored.Length == 2 && !stored.Contains(input) && ((string)row["message"] ?? "").StartsWith("Waiting for the original") && (bool)row["waitsInStash"] && (bool)row["waitsInBag"] &&
                        (long)row["price"] > 0 && (long)row["refund"] == (long)row["price"] && projects.Count == 0 && stored.All(InBag) && state.SequenceEqual(stored.Select(item => LoadedWith(item) + " " + string.Join(",", Tokens(item)))),
                        "the project of the older save did not wait for its pistol and pay back its price: " + row);
                }
                else
                {
                    Expect(stored.Length == 2 && stored.Contains(input) && Tokens(input).Length == 1, "the reloaded project does not point at its own stashed pistol");
                    stash.Transfer(input, Game.Instance.Player.Inventory);
                    row["sameObjectAfterMove"] = ReferenceEquals(input.Collection, Game.Instance.Player.Inventory);
                    Work(caster);
                    var finished = (ItemEntityWeapon)Member(project, "ResultItem");
                    row["projectsLeft"] = projects.Count;
                    row["message"] = (string)Member(project, "LastMessage");
                    Expect(projects.Count == 0 && InBag(finished) && Tokens(finished).Length == 1 && stash.OfType<ItemEntityWeapon>().Count(item => item.Blueprint.AssetGuid == pistol) == 1,
                        "the reloaded project did not finish with its own pistol");
                }
            }
            finally { arcana.BaseValue = skill; }
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                foreach (HeldBonus bonus in NamedWeaponBonuses().ToArray())
                {
                    ItemEntityWeapon saved = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().FirstOrDefault(item => ReferenceEquals(item.Blueprint, CraftedCopy(bonus.Weapon)));
                    Expect(saved != null, bonus.Key + ": the saved copy is gone or has another blueprint");
                    // The saved item itself goes into the hand, not a new one of its kind.
                    entityOf = saved == null ? (Func<BlueprintItemWeapon, ItemEntityWeapon>)null : copy => saved;
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                    entityOf = null;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }
    }
}
