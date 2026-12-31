using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "katanaGrip" and "katanaGripLoaded": the proficiency penalty of a stock katana for a wizard with each kind of training,
    /// in two hands and in one, with and without Arms and Armor's penalty feature. A penalty is the difference to the same
    /// roll by the same wizard with the exact exotic proficiency, so nothing else counts. The first stage leaves the
    /// heirloom's wielder in the party for a save; the second measures that character after a fresh load.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string GripWielder = "KmgKatanaGrip";
        private const string ArmsArmorPenaltyFeature = "cba13eb341a44bb2ae7742b7fe0f0a1f", MartialProficiency = "203992ef5b35c864390b4e4a1e200629";
        private const WeaponCategory KatanaCategory = (WeaponCategory)4934985;

        private static BlueprintFeature HeirloomKatanaTraining()
        {
            return (BlueprintFeature)Member(ProductStatic("KingmakerGunslinger.HeirloomWeapons.HeirloomWeaponModule", "Katana"), "Proficiency");
        }

        /// <summary>Every named part of one roll's attack bonus.</summary>
        private static JArray AttackParts(RuleAttackRoll roll)
        {
            return new JArray((roll.AttackBonusRule?.BonusSources ?? new List<BonusSource>()).Select(part =>
                (object)((part.Source == null ? "unnamed" : part.Source.Name) + " " + part.Bonus)).ToArray());
        }

        /// <summary>
        /// How many points one roll loses for lack of the exact proficiency, with the parts of both rolls. The exactly trained
        /// roll is the yardstick, so it has to be free of any proficiency penalty itself: Exotic Weapon Proficiency costs nothing
        /// in either grip, whatever Arms and Armor is set to.
        /// </summary>
        private static int Unproficient(UnitEntityData unit, UnitEntityData target, ItemEntityWeapon weapon, JObject row)
        {
            WeaponCategory category = weapon.Blueprint.Category;
            var plain = new RuleAttackRoll(unit, target, weapon, 0);
            int without = Rulebook.Trigger(plain).AttackBonus;
            unit.Descriptor.Proficiencies.Add(category);
            int with;
            var trained = new RuleAttackRoll(unit, target, weapon, 0);
            try { with = Rulebook.Trigger(trained).AttackBonus; }
            finally { unit.Descriptor.Proficiencies.Remove(category); }
            row["bonus"] = without;
            row["bonusWhenProficient"] = with;
            row["penaltyOfTheRoll"] = plain.AttackBonusPenalty;
            row["penaltyWhenProficient"] = trained.AttackBonusPenalty;
            row["parts"] = AttackParts(plain);
            row["partsWhenProficient"] = AttackParts(trained);
            row["twoHands"] = weapon.HoldInTwoHands;
            row["penalty"] = with - without;
            return with - without;
        }

        private readonly Dictionary<string, int> trainedBonus = new Dictionary<string, int>();

        /// <summary>Two hands, one hand and two hands again with one and the same katana.</summary>
        private void Grips(string name, UnitEntityData unit, UnitEntityData target, ItemEntityWeapon katana, int twoHands, int oneHand, JObject rows)
        {
            HandsEquipmentSet hands = unit.Body.CurrentHandsEquipmentSet;
            var dagger = new ItemEntityWeapon(PlainWeapon(WeaponCategory.Dagger));
            var row = new JObject();
            rows[name] = row;
            foreach (string grip in new[] { "twoHands", "oneHand", "twoHandsAgain" })
            {
                if (grip == "oneHand") hands.SecondaryHand.InsertItem(dagger);
                else if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                var cell = new JObject();
                row[grip] = cell;
                int expected = grip == "oneHand" ? oneHand : twoHands, penalty = Unproficient(unit, target, katana, cell);
                Expect((bool)cell["twoHands"] == (grip != "oneHand"), name + ": the grip was not " + grip);
                Expect(penalty == expected, name + ", " + grip + ": the penalty is " + penalty + ", not " + expected);
                // The same trained wizard in the same grip rolls the same with the option on and off, and after a load.
                int trained = (int)cell["bonusWhenProficient"], known;
                string kind = grip == "oneHand" ? grip : "twoHands";
                if (!trainedBonus.TryGetValue(kind, out known)) trainedBonus[kind] = known = trained;
                Expect(trained == known && (int)cell["penaltyWhenProficient"] == 0, name + ", " + grip + ": exact proficiency gives " + trained + ", elsewhere " + known);
            }
        }

        private static ItemEntityWeapon HoldAlone(UnitEntityData unit, WeaponCategory category)
        {
            HandsEquipmentSet hands = unit.Body.CurrentHandsEquipmentSet;
            if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
            if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
            var weapon = new ItemEntityWeapon(PlainWeapon(category));
            hands.PrimaryHand.InsertItem(weapon);
            return weapon;
        }

        private IEnumerator<object> KatanaGrip()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData wizard = FormCompanion("katana", Near(3f, 0f));
            wizard.Descriptor.CustomName = GripWielder;
            yield return Until("the wizard to join", () => wizard.IsInState, 15);
            Level(wizard, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(WizardClass), null, 1);
            UnitEntityData target = Dummy(wizard, wizard.Position + wizard.OrientationDirection * 1.5f);
            var martial = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(MartialProficiency);
            var armsArmor = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ArmsArmorPenaltyFeature);
            BlueprintFeature heirloom = HeirloomKatanaTraining();
            BlueprintFeature[] broad = (BlueprintFeature[])Product("KingmakerGunslinger.EasternWeapons.EasternWeaponProficiencyRuntime")
                .GetField("_broadMartialFacts", Any).GetValue(null);
            // A broad martial grant other than the one feature Arms and Armor knows, when the game has one.
            BlueprintFeature otherMartial = broad.FirstOrDefault(value => value != martial && !wizard.Descriptor.HasFact(value));
            Record["armsArmorInstalled"] = armsArmor != null;
            // Absent from a build without the repair, which is the baseline of this comparison.
            Type repair = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.EasternWeaponArmsArmorPenalty", false);
            Record["armsArmorRepair"] = repair == null ? "not in this build" : (string)repair.GetProperty("Status", Any).GetValue(null, null);
            Record["broadMartial"] = new JArray(broad.Select(value => (object)value.name).ToArray());
            Expect(wizard.Descriptor.IsPlayerFaction && !wizard.Descriptor.HasFact(martial) && !broad.Any(wizard.Descriptor.HasFact) &&
                !wizard.Descriptor.Proficiencies.Contains(KatanaCategory), "the wizard is already trained");
            var trainings = new Dictionary<string, BlueprintFeature> { ["untrained"] = null, ["heirloom"] = heirloom, ["martial"] = martial };
            if (otherMartial != null) trainings["otherMartial"] = otherMartial;
            var rows = new JObject();
            Record["grips"] = rows;
            foreach (bool option in armsArmor == null ? new[] { false } : new[] { true, false })
            {
                if (armsArmor != null)
                {
                    if (option && !wizard.Descriptor.HasFact(armsArmor)) wizard.Descriptor.AddFact(armsArmor);
                    if (!option) wizard.Descriptor.RemoveFact(armsArmor);
                }
                foreach (KeyValuePair<string, BlueprintFeature> training in trainings)
                {
                    if (training.Value != null) wizard.Descriptor.AddFact(training.Value);
                    ItemEntityWeapon katana = HoldAlone(wizard, KatanaCategory);
                    yield return null;
                    Grips((option ? "option on, " : "option off, ") + training.Key, wizard, target, katana, training.Value == null ? 4 : 0, 4, rows);
                    if (training.Value != null) wizard.Descriptor.RemoveFact(training.Value);
                }

                // The heirloom trains no other weapon: each untrained one loses 4 once, a game weapon only by the option.
                wizard.Descriptor.AddFact(heirloom);
                foreach (var other in new[] { new { Name = "wakizashi", Category = 4934984 }, new { Name = "nodachi", Category = 4934986 },
                    new { Name = "branchedSpear", Category = 4934983 }, new { Name = "greatsword", Category = (int)WeaponCategory.Greatsword } })
                {
                    ItemEntityWeapon weapon = HoldAlone(wizard, (WeaponCategory)other.Category);
                    yield return null;
                    var row = new JObject();
                    string name = (option ? "option on, " : "option off, ") + "heirloom, " + other.Name;
                    rows[name] = row;
                    int expected = other.Name == "greatsword" && !option ? 0 : 4, penalty = Unproficient(wizard, target, weapon, row);
                    Expect(penalty == expected, name + ": the penalty is " + penalty + ", not " + expected);
                }
                wizard.Descriptor.RemoveFact(heirloom);
            }

            if (armsArmor != null) wizard.Descriptor.AddFact(armsArmor);
            wizard.Descriptor.AddFact(heirloom);
            ItemEntityWeapon held = HoldAlone(wizard, KatanaCategory);
            wizard.Body.CurrentHandEquipmentSetIndex = 1;
            yield return null;
            wizard.Body.CurrentHandEquipmentSetIndex = 0;
            yield return null;
            Grips("set changed and back", wizard, target, held, 0, 4, rows);
            foreach (object wait in KatanaAttack(wizard, target, held, rows)) yield return wait;
        }

        /// <summary>One ordered attack with the katana in two hands loses nothing to proficiency.</summary>
        private IEnumerable<object> KatanaAttack(UnitEntityData wizard, UnitEntityData target, ItemEntityWeapon katana, JObject rows)
        {
            var row = new JObject();
            rows["ordered attack"] = row;
            var direct = new JObject();
            Unproficient(wizard, target, katana, direct);
            observer.Shooters.Add(wizard);
            Fight(wizard, target);
            int before = observer.Shots.Count;
            Game.Instance.IsPaused = false;
            wizard.Commands.InterruptAll(true);
            wizard.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitAttack(target));
            yield return Until("the ordered attack", () => observer.Shots.Count > before, 25);
            Game.Instance.IsPaused = true;
            RuleAttackRoll roll = observer.Shots[before].Key;
            row["ownKatana"] = ReferenceEquals(roll.Weapon, katana);
            row["twoHands"] = katana.HoldInTwoHands;
            row["bonus"] = roll.AttackBonus;
            row["penaltyOfTheRoll"] = roll.AttackBonusPenalty;
            row["bonusWhenProficient"] = direct["bonusWhenProficient"];
            row["flanked"] = target.CombatState.IsFlanked;
            Expect((bool)row["ownKatana"] && (bool)row["twoHands"], "the ordered attack did not use the katana in two hands");
            Expect(roll.AttackBonusPenalty == 0, "the ordered attack has a penalty of " + roll.AttackBonusPenalty);
            Expect(roll.AttackBonus >= (int)direct["bonusWhenProficient"], "the ordered attack's bonus is " + roll.AttackBonus + ", below the proficient " + direct["bonusWhenProficient"]);
            observer.Shooters.Remove(wizard);
            wizard.Commands.InterruptAll(true);
            wizard.CombatState.LeaveCombat();
            RemoveWitness(target);
            observer.Units.Remove(target);
            spawned.Remove(target);
            Game.Instance.IsPaused = false;
            yield return Until("the end of combat", () => !Game.Instance.Player.IsInCombat && Game.Instance.SaveManager.IsSaveAllowed(), 40);
            Game.Instance.IsPaused = true;
        }

        private IEnumerator<object> KatanaGripLoaded()
        {
            Game.Instance.IsPaused = true;
            foreach (object wait in Frames(5)) yield return wait;
            UnitEntityData wizard = Game.Instance.Player.PartyCharacters.Select(value => value.Value).Single(value => value != null && value.Descriptor.CustomName == GripWielder);
            var armsArmor = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ArmsArmorPenaltyFeature);
            ItemEntityWeapon katana = wizard.Body.PrimaryHand.MaybeWeapon;
            Expect(katana != null && katana.Blueprint.Category == KatanaCategory && wizard.Descriptor.HasFact(HeirloomKatanaTraining()), "the save lost the katana or its training");
            Expect(armsArmor == null || wizard.Descriptor.HasFact(armsArmor), "the save lost the penalty feature");
            UnitEntityData target = Dummy(wizard, wizard.Position + wizard.OrientationDirection * 1.5f);
            var rows = new JObject();
            Record["grips"] = rows;
            yield return null;
            Grips("loaded, heirloom", wizard, target, katana, 0, 4, rows);
        }
    }
}
