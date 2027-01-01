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
    /// "katanaGrip", "katanaGripLoaded" and "katanaGripOptionOff": the proficiency penalty of a stock katana for a wizard with
    /// each kind of training, in two hands and in one. A penalty is the difference to the same roll by the same wizard with the
    /// exact exotic proficiency, so nothing else counts, and every roll names the source of each of its parts. The first stage
    /// leaves the heirloom's wielder in the party for a save; the second measures that character after a fresh load and then
    /// switches Arms and Armor's own setting off and lets that mod save it ("katanaOptionOff"); the third loads the same
    /// character in a new process, where that mod itself takes its penalty away.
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

        /// <summary>
        /// Every part of one roll's attack bonus, as the game adds it up (RuleCalculateAttackBonus). A bonus is named by the
        /// identity of the fact that gave it, since some have no display name. What the parts do not explain has to be nothing.
        /// </summary>
        private static JObject Breakdown(RuleAttackRoll roll)
        {
            RuleCalculateAttackBonus rule = roll.AttackBonusRule;
            var stats = roll.Initiator.Stats;
            List<BonusSource> sources = rule.BonusSources ?? new List<BonusSource>();
            int baseBonus = stats.BaseAttackBonus.ModifiedValue, additional = stats.AdditionalAttackBonus.ModifiedValueWithDisabledBonuses();
            int known = baseBonus + additional + rule.AttackBonusStatModifier + rule.SecondaryBonus + sources.Sum(part => part.Bonus) - rule.AttackBonusPenalty +
                rule.ConcealmentBonus + rule.FlankingBonus + rule.ShootIntoCombatBonus;
            int difficulty = roll.Initiator.IsPlayerFaction && !Game.Instance.Player.Difficulty.TrueDeath
                ? Math.Max(0, baseBonus - rule.AttackBonusPenalty - known - 2) : 0;
            return new JObject
            {
                ["total"] = roll.AttackBonus, ["baseAttackBonus"] = baseBonus, ["additional"] = additional, ["ability"] = rule.AttackBonusStatModifier,
                ["secondary"] = rule.SecondaryBonus, ["penaltyOfTheRoll"] = -rule.AttackBonusPenalty, ["concealment"] = rule.ConcealmentBonus, ["flanking"] = rule.FlankingBonus,
                ["shootingIntoCombat"] = rule.ShootIntoCombatBonus, ["difficulty"] = difficulty, ["unexplained"] = roll.AttackBonus - known - difficulty,
                ["armsArmorPenalty"] = sources.Where(part => part.Source?.Blueprint != null && part.Source.Blueprint.AssetGuid == ArmsArmorPenaltyFeature).Sum(part => part.Bonus),
                ["sources"] = new JArray(sources.Select(part => (object)new JObject { ["bonus"] = part.Bonus, ["name"] = part.Source?.Name,
                    ["fact"] = part.Source?.Blueprint?.name, ["guid"] = part.Source?.Blueprint?.AssetGuid }).ToArray())
            };
        }

        /// <summary>Arms and Armor's own setting "Equip weapons without weapon proficiency (-4 to hit)"; null without that mod.</summary>
        private static bool? ArmsArmorOption()
        {
            object settings = ArmsArmorType("Main")?.GetField("ModSettings", Any).GetValue(null);
            return settings == null ? (bool?)null : (bool)settings.GetType().GetField("EquipWeaponWithoutProficiency", Any).GetValue(settings);
        }

        private static Type ArmsArmorType(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(value => value.GetName().Name == "ArmsArmor")?.GetType("ArmsArmor." + name, true);
        }

        private static bool MayEquip(UnitEntityData unit, WeaponCategory category)
        {
            var weapon = new ItemEntityWeapon(PlainWeapon(category));
            try { return weapon.CanBeEquippedBy(unit.Descriptor); }
            finally { weapon.Dispose(); }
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
            JObject parts = Breakdown(plain), partsTrained = Breakdown(trained);
            row["penaltyWhenProficient"] = trained.AttackBonusPenalty;
            row["parts"] = parts;
            row["partsWhenProficient"] = partsTrained;
            // Attributed: what is lost is Arms and Armor's penalty or the one this mod puts on the roll, and nothing else.
            row["attributed"] = (int)parts["unexplained"] == 0 && (int)partsTrained["unexplained"] == 0 &&
                with - without == (int)partsTrained["armsArmorPenalty"] - (int)parts["armsArmorPenalty"] + plain.AttackBonusPenalty - trained.AttackBonusPenalty;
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
                Expect((bool)cell["attributed"], name + ", " + grip + ": the parts do not explain the roll");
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
            bool? option = ArmsArmorOption();
            Record["armsArmorOption"] = option;
            Expect(option == (armsArmor == null ? (bool?)null : true), "Arms and Armor does not stand at its own default");
            // That mod gives the feature to each character it loads. A character made here gets it from the same function of that mod.
            if (armsArmor != null && !wizard.Descriptor.HasFact(armsArmor))
            {
                ArmsArmorType("BasicFeatsProgression").GetMethod("Update", Any).Invoke(null, new object[] { wizard.Descriptor });
                Record["armsArmorAppliedBy"] = "its own BasicFeatsProgression.Update";
            }
            Expect(armsArmor == null || wizard.Descriptor.HasFact(armsArmor), "Arms and Armor did not give the wizard its penalty");
            // Absent from a build without the repair, which is the baseline of this comparison.
            Type repair = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.EasternWeaponArmsArmorPenalty", false);
            Record["armsArmorRepair"] = repair == null ? "not in this build" : (string)repair.GetProperty("Status", Any).GetValue(null, null);
            Record["broadMartial"] = new JArray(broad.Select(value => (object)value.name).ToArray());
            Expect(wizard.Descriptor.IsPlayerFaction && !wizard.Descriptor.HasFact(martial) && !broad.Any(wizard.Descriptor.HasFact) &&
                !wizard.Descriptor.Proficiencies.Contains(KatanaCategory), "the wizard is already trained");
            var rows = new JObject();
            Record["grips"] = rows;
            foreach (object wait in GripMatrix(wizard, target, otherMartial, option == true, rows)) yield return wait;

            wizard.Descriptor.AddFact(heirloom);
            ItemEntityWeapon held = HoldAlone(wizard, KatanaCategory);
            // Another set with another weapon, and back: both changes have to be seen.
            var change = new JArray();
            Record["weaponSets"] = change;
            var spare = new ItemEntityWeapon(PlainWeapon(WeaponCategory.Dagger));
            wizard.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(spare);
            foreach (int set in new[] { 0, 1, 0 })
            {
                wizard.Body.CurrentHandEquipmentSetIndex = set;
                yield return null;
                ItemEntityWeapon inHand = wizard.Body.PrimaryHand.MaybeWeapon;
                change.Add(new JObject { ["asked"] = set, ["active"] = wizard.Body.CurrentHandEquipmentSetIndex, ["inHand"] = inHand?.Blueprint.name,
                    ["theKatana"] = ReferenceEquals(inHand, held), ["theDagger"] = ReferenceEquals(inHand, spare) });
                Expect(wizard.Body.CurrentHandEquipmentSetIndex == set && ReferenceEquals(inHand, set == 0 ? held : spare), "weapon set " + set + " did not become active with its own weapon");
            }
            Grips("set changed and back", wizard, target, held, 0, 4, rows);
            foreach (object wait in KatanaAttack(wizard, target, held, rows)) yield return wait;
        }

        /// <summary>Every training and grip, and the neighbouring weapons, with that mod's option as it stands.</summary>
        private IEnumerable<object> GripMatrix(UnitEntityData wizard, UnitEntityData target, BlueprintFeature otherMartial, bool option, JObject rows)
        {
            BlueprintFeature heirloom = HeirloomKatanaTraining();
            var trainings = new Dictionary<string, BlueprintFeature> { ["untrained"] = null, ["heirloom"] = heirloom,
                ["martial"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(MartialProficiency) };
            if (otherMartial != null) trainings["otherMartial"] = otherMartial;
            // Whether the character screen would let the wizard take the weapon. If not, the test puts it into the hand all the same.
            var legal = new JObject();
            Record["mayEquip"] = legal;
            foreach (KeyValuePair<string, BlueprintFeature> training in trainings)
            {
                if (training.Value != null) wizard.Descriptor.AddFact(training.Value);
                ItemEntityWeapon katana = HoldAlone(wizard, KatanaCategory);
                yield return null;
                legal["katana, " + training.Key] = MayEquip(wizard, KatanaCategory);
                Grips(training.Key, wizard, target, katana, training.Value == null ? 4 : 0, 4, rows);
                if (training.Value != null) wizard.Descriptor.RemoveFact(training.Value);
            }
            Expect((bool)legal["katana, untrained"] == option, "an untrained wizard " + (option ? "may not" : "may") + " equip the katana");
            Expect((bool)legal["katana, heirloom"], "the heirloom's wielder may not equip the katana");

            // The heirloom trains no other weapon: each untrained one loses 4 once, a game weapon only by the option.
            wizard.Descriptor.AddFact(heirloom);
            foreach (var other in new[] { new { Name = "wakizashi", Category = 4934984 }, new { Name = "nodachi", Category = 4934986 },
                new { Name = "branchedSpear", Category = 4934983 }, new { Name = "greatsword", Category = (int)WeaponCategory.Greatsword } })
            {
                ItemEntityWeapon weapon = HoldAlone(wizard, (WeaponCategory)other.Category);
                yield return null;
                var row = new JObject();
                string name = "heirloom, " + other.Name;
                rows[name] = row;
                legal[name] = MayEquip(wizard, (WeaponCategory)other.Category);
                int expected = other.Name == "greatsword" && !option ? 0 : 4, penalty = Unproficient(wizard, target, weapon, row);
                Expect(penalty == expected, name + ": the penalty is " + penalty + ", not " + expected);
                Expect((bool)row["attributed"], name + ": the parts do not explain the roll");
            }
            wizard.Descriptor.RemoveFact(heirloom);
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
            JObject parts = Breakdown(roll);
            row["parts"] = parts;
            row["bonusWhenProficient"] = direct["bonusWhenProficient"];
            row["flanked"] = target.CombatState.IsFlanked;
            Expect((bool)row["ownKatana"] && (bool)row["twoHands"], "the ordered attack did not use the katana in two hands");
            // Judged by source: flanking or any other bonus cannot hide a penalty that is still there.
            Expect((int)parts["armsArmorPenalty"] == 0, "the ordered attack still has Arms and Armor's penalty of " + parts["armsArmorPenalty"]);
            Expect(roll.AttackBonusPenalty == 0, "the ordered attack has a penalty of " + roll.AttackBonusPenalty);
            Expect((int)parts["unexplained"] == 0, "the parts do not explain the ordered attack");
            int circumstances = (int)parts["flanking"] + (int)parts["concealment"];
            Expect(roll.AttackBonus - circumstances == (int)direct["bonusWhenProficient"], "without flanking and concealment the ordered attack's bonus is " +
                (roll.AttackBonus - circumstances) + ", the proficient one " + direct["bonusWhenProficient"]);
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
            Record["armsArmorOption"] = ArmsArmorOption();
            Expect(armsArmor == null || ArmsArmorOption() == true && wizard.Descriptor.HasFact(armsArmor), "the save lost the penalty feature");
            UnitEntityData target = Dummy(wizard, wizard.Position + wizard.OrientationDirection * 1.5f);
            var rows = new JObject();
            Record["grips"] = rows;
            yield return null;
            Grips("loaded, heirloom", wizard, target, katana, 0, 4, rows);
        }

        /// <summary>What a player does in that mod's window: untick the setting and save. It counts after a restart of the game.</summary>
        private IEnumerator<object> KatanaOptionOff()
        {
            Type main = ArmsArmorType("Main");
            object settings = main.GetField("ModSettings", Any).GetValue(null), entry = main.GetField("ModEntry", Any).GetValue(null);
            Record["before"] = ArmsArmorOption();
            settings.GetType().GetField("EquipWeaponWithoutProficiency", Any).SetValue(settings, false);
            ArmsArmorType("UI").GetMethod("OnSaveGui", Any).Invoke(null, new[] { entry });
            string file = System.IO.Path.Combine(((UnityModManagerNet.UnityModManager.ModEntry)entry).Path, "Settings.xml");
            Record["saved"] = System.IO.File.Exists(file) && System.IO.File.ReadAllText(file).Contains("<EquipWeaponWithoutProficiency>false</EquipWeaponWithoutProficiency>");
            Expect((bool)Record["saved"], "Arms and Armor did not save its setting");
            yield return null;
        }

        /// <summary>The saved character with that mod's setting off since the start of the game.</summary>
        private IEnumerator<object> KatanaGripOptionOff()
        {
            Game.Instance.IsPaused = true;
            foreach (object wait in Frames(5)) yield return wait;
            UnitEntityData wizard = Game.Instance.Player.PartyCharacters.Select(value => value.Value).Single(value => value != null && value.Descriptor.CustomName == GripWielder);
            Record["armsArmorOption"] = ArmsArmorOption();
            Record["hasPenaltyFeature"] = wizard.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ArmsArmorPenaltyFeature));
            Expect(ArmsArmorOption() == false && !(bool)Record["hasPenaltyFeature"], "Arms and Armor's penalty is still there");
            Expect(wizard.Descriptor.HasFact(HeirloomKatanaTraining()), "the save lost the training");
            wizard.Descriptor.RemoveFact(HeirloomKatanaTraining());
            UnitEntityData target = Dummy(wizard, wizard.Position + wizard.OrientationDirection * 1.5f);
            var rows = new JObject();
            Record["grips"] = rows;
            yield return null;
            foreach (object wait in GripMatrix(wizard, target, null, false, rows)) yield return wait;
        }
    }
}
