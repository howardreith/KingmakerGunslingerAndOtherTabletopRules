using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Heirloom Weapon: Katana and Elven Branched Spear beside Favored Class. "heirloomMechanics" checks the published
    /// list, who may take each choice and what each choice does under the game's own rules. "heirloomCreation" makes two
    /// characters through the native new-character screen; "heirloomPersistCheck" reads them back in a fresh process.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string RogueClass = "299aa766dee3cbf4790da4efb8c72484";
        private const string WizardClass = "ba34257984f4c41408ce1dc2004e342e";
        private const string ElfHeir = "Probe Elf Heir", HumanHeir = "Probe Human Heir";

        private sealed class Heirloom
        {
            public string Key;
            public BlueprintFeatureSelection Selection;
            public BlueprintFeature Proficiency, Opportunity, Maneuver, ManeuverBonus;
            public BlueprintItemWeapon Masterwork;
        }

        private static Heirloom ReadHeirloom(string member, string key)
        {
            object set = ProductStatic("KingmakerGunslinger.HeirloomWeapons.HeirloomWeaponModule", member);
            var value = new Heirloom
            {
                Key = key, Selection = (BlueprintFeatureSelection)Member(set, "Selection"), Proficiency = (BlueprintFeature)Member(set, "Proficiency"),
                Opportunity = (BlueprintFeature)Member(set, "Opportunity"), Maneuver = (BlueprintFeature)Member(set, "CombatManeuver"),
                ManeuverBonus = (BlueprintFeature)Member(set, "CombatManeuverBonus")
            };
            value.Masterwork = (BlueprintItemWeapon)value.Selection.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddStartingEquipment>().Single().BasicItems.Single();
            return value;
        }

        private static Heirloom KatanaHeirloom() => ReadHeirloom("Katana", "katana");

        private static Heirloom SpearHeirloom() => ReadHeirloom("ElvenBranchedSpear", "spear");

        /// <summary>Favored Class's Equipment Trait list, found by its own blueprint name.</summary>
        private static BlueprintFeatureSelection EquipmentTraits()
        {
            return ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Single(value => value.name.StartsWith("EquipmentTrait", StringComparison.Ordinal) &&
                value.AllFeatures.Any(feature => feature != null && feature.name.EndsWith("HeirloomWeaponTraitSelection", StringComparison.Ordinal)));
        }

        private static BlueprintRace RaceNamed(string name) => BlueprintRoot.Instance.Progression.CharacterRaces.Single(race => race.name == name);

        private static BlueprintCharacterClass ClassOf(string guid)
        {
            var value = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(guid);
            if (value == null) throw new InvalidOperationException("missing class " + guid);
            return value;
        }

        private IEnumerator<object> HeirloomMechanics()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                Heirloom katana = KatanaHeirloom(), spear = SpearHeirloom();
                BlueprintFeatureSelection equipment = EquipmentTraits();
                ListRows(equipment, katana, spear);
                Eligibility(equipment, katana, spear, from);
                yield return null;

                BlueprintItemWeapon dagger = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardDagger");
                BlueprintItemWeapon greatsword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
                foreach (object w in KatanaEquip(katana, dagger, from, to)) yield return w;
                foreach (object w in Proficiency(katana, dagger, from, to)) yield return w;
                foreach (object w in Proficiency(spear, dagger, from, to)) yield return w;
                foreach (Heirloom value in new[] { katana, spear })
                {
                    foreach (object w in Bonuses(value, greatsword, from, to)) yield return w;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private void ListRows(BlueprintFeatureSelection equipment, Heirloom katana, Heirloom spear)
        {
            var row = new JObject();
            Record["list"] = row;
            string[] names = equipment.AllFeatures.Select(value => value.Name).ToArray();
            string[] sorted = names.OrderBy(value => value, Comparer<string>.Create((a, b) => string.Compare(a, b))).ToArray();
            row["entries"] = names.Length;
            row["sorted"] = new JArray(sorted.Cast<object>().ToArray());
            foreach (Heirloom value in new[] { katana, spear })
            {
                int count = equipment.AllFeatures.Count(feature => feature != null && feature.AssetGuid == value.Selection.AssetGuid);
                row[value.Key + "Count"] = count;
                row[value.Key + "Icon"] = value.Selection.Icon != null;
                Expect(count == 1, value.Key + " is listed " + count + " times");
                Expect(value.Selection.Icon != null, value.Key + " has no icon");
            }
            Expect(names.Distinct().Count() == names.Length, "a trait name is listed twice");
        }

        /// <summary>Every race and class of the matrix through the native character-creation controller, then cancelled.</summary>
        private void Eligibility(BlueprintFeatureSelection equipment, Heirloom katana, Heirloom spear, Vector3 position)
        {
            var rows = new JArray();
            Record["eligibility"] = rows;
            foreach (string raceName in new[] { "ElfRace", "HalfElfRace", "HumanRace" })
                foreach (KeyValuePair<string, string> characterClass in new Dictionary<string, string> { { "fighter", FighterClass }, { "wizard", WizardClass } })
                {
                    bool elf = raceName == "ElfRace", fighter = characterClass.Key == "fighter";
                    string where = raceName + " " + characterClass.Key;
                    UnitEntityData unit = SpawnFriendly("Heir" + raceName + characterClass.Key, position);
                    var row = new JObject { ["race"] = raceName, ["class"] = characterClass.Key };
                    rows.Add(row);
                    LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.CharGen);
                    try
                    {
                        row["raceSelected"] = controller.SelectRace(RaceNamed(raceName));
                        if (controller.State.CanSelectRaceStat) controller.SelectRaceStat(StatType.Dexterity);
                        if (!controller.SelectClass(ClassOf(characterClass.Value), false)) throw new InvalidOperationException("class refused: " + where);
                        controller.ApplyClassMechanics();
                        row["previewRace"] = controller.Preview.Progression.Race.name;
                        FeatureSelectionState list = controller.State.AddSelection(null, equipment, equipment, 1);
                        foreach (Heirloom value in new[] { katana, spear })
                        {
                            bool offered = equipment.CanSelect(controller.Preview, controller.State, list, value.Selection);
                            FeatureSelectionState choice = controller.State.AddSelection(list, equipment, value.Selection, 1);
                            bool[] choices = value.Selection.AllFeatures.Select(feature => value.Selection.CanSelect(controller.Preview, controller.State, choice, feature)).ToArray();
                            row[value.Key] = offered;
                            row[value.Key + "Choices"] = new JArray(choices.Cast<object>().ToArray());
                            Expect(offered == (value == katana || elf), where + ": " + value.Key + " offered=" + offered);
                            if (!offered) continue;
                            // The native Elf race already grants the spear through Elven Weapon Familiarity.
                            bool trained = value == katana ? fighter : elf;
                            Expect(choices[0] == !trained && choices[1] == trained && choices[2] == trained, where + ": " + value.Key + " choices are " + string.Join(",", choices.Select(c => c.ToString()).ToArray()));
                        }
                    }
                    finally
                    {
                        controller.Cancel();
                    }
                }
        }

        private int AttackBonus(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, bool opportunity)
        {
            UnityEngine.Random.InitState(Seed(10));
            RuleAttackWithWeapon attack = Rulebook.Trigger(new RuleAttackWithWeapon(attacker, target, weapon, 0) { IsAttackOfOpportunity = opportunity });
            if (attack.AttackRoll == null || attack.AttackRoll.AttackBonusRule == null) throw new InvalidOperationException("the attack made no attack roll");
            return attack.AttackRoll.AttackBonus;
        }

        private UnitEntityData Heir(string label, string characterClass, Vector3 from, Vector3 to, out UnitEntityData target)
        {
            UnitEntityData unit = SpawnFriendly(label, from);
            Level(unit, ClassOf(characterClass), null, 1);
            target = SpawnHostile(unit, Vector3.Lerp(from, to, 0.35f));
            target.IsBrainActive = false;
            unit.IsBrainActive = false;
            return unit;
        }

        private void Discard(params UnitEntityData[] units)
        {
            foreach (UnitEntityData unit in units)
            {
                observer.Units.Remove(unit);
                unit.Commands.InterruptAll(true);
                unit.Dispose();
                spawned.Remove(unit);
            }
        }

        private static bool InsertNatively(ItemEntity item, Kingmaker.Items.Slots.ItemSlot slot)
        {
            MethodInfo insert = typeof(Kingmaker.UI.Common.UIUtilityItem).GetMethod("TryInsertItemTo", BindingFlags.Static | BindingFlags.NonPublic);
            if (insert == null) throw new MissingMethodException("UIUtilityItem.TryInsertItemTo");
            return (bool)insert.Invoke(null, new object[] { item, slot });
        }

        /// <summary>
        /// Equipping a katana from the shared inventory with the helper the inventory screen uses: refused without
        /// training, allowed with broad martial training or the heirloom choice, and -4 in one hand either way.
        /// </summary>
        private IEnumerable<object> KatanaEquip(Heirloom katana, BlueprintItemWeapon offHand, Vector3 from, Vector3 to)
        {
            var rows = new JObject();
            Record["katanaEquip"] = rows;
            var focus = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(WeaponFocusParametrized);
            rows["weaponFocusRequiresCategory"] = focus.RequireProficiency;
            foreach (string kind in new[] { "wizard", "wizardWithHeirloom", "fighter" })
            {
                var row = new JObject();
                rows[kind] = row;
                UnitEntityData unit = Heir("Equip_" + kind, kind == "fighter" ? FighterClass : WizardClass, from, to, out UnitEntityData target);
                yield return Until("the equipping heir", () => unit.IsInState && target.IsInState, 10);
                if (kind == "wizardWithHeirloom") unit.Descriptor.Progression.Features.AddFeature(katana.Proficiency);
                if (unit.Body.SecondaryHand.HasItem) unit.Body.SecondaryHand.RemoveItem();
                if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem();
                var inventory = Game.Instance.Player.Inventory;
                var item = (ItemEntityWeapon)inventory.Add(new ItemEntityWeapon(katana.Masterwork));
                try
                {
                    bool expected = kind != "wizard";
                    row["playerFaction"] = unit.Descriptor.IsPlayerFaction;
                    row["category"] = unit.Descriptor.Proficiencies.Contains(katana.Masterwork.Category);
                    row["canBeEquipped"] = item.CanBeEquippedBy(unit.Descriptor);
                    bool inserted = InsertNatively(item, unit.Body.PrimaryHand);
                    row["inserted"] = inserted;
                    Expect(!(bool)row["category"], kind + " already holds the katana category");
                    Expect(inserted == expected && (bool)row["canBeEquipped"] == expected, kind + ": native katana equip=" + inserted);
                    if (!inserted) continue;
                    int two = AttackBonus(unit, target, item, false);
                    unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(offHand));
                    int paired = AttackBonus(unit, target, item, false);
                    unit.Descriptor.Proficiencies.Add(katana.Masterwork.Category);
                    int pairedProficient = AttackBonus(unit, target, item, false);
                    unit.Descriptor.Proficiencies.Remove(katana.Masterwork.Category);
                    unit.Body.SecondaryHand.RemoveItem();
                    row["twoHandsOneHandOneHandProficient"] = new JArray(two, paired, pairedProficient);
                    Expect(pairedProficient - paired == 4, kind + ": the one-handed penalty is " + (pairedProficient - paired));
                }
                finally
                {
                    if (item.HoldingSlot != null) item.HoldingSlot.RemoveItem();
                    if (item.Collection != null) item.Collection.Remove(item);
                    Discard(unit, target);
                }
            }
        }

        /// <summary>A wizard without training, before and after the proficiency choice, in both grips.</summary>
        private IEnumerable<object> Proficiency(Heirloom value, BlueprintItemWeapon offHand, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[value.Key + "Proficiency"] = row;
            UnitEntityData unit = Heir("Untrained_" + value.Key, WizardClass, from, to, out UnitEntityData target);
            yield return Until("the untrained heir", () => unit.IsInState && target.IsInState, 10);
            ItemEntityWeapon weapon = Equip(unit, value.Masterwork);
            bool oneHanded = !weapon.Blueprint.IsTwoHanded;
            int twoBefore = AttackBonus(unit, target, weapon, false);
            int oneBefore = 0;
            if (oneHanded)
            {
                unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(offHand));
                row["gripWithOffHand"] = weapon.HoldInTwoHands;
                oneBefore = AttackBonus(unit, target, weapon, false);
                unit.Body.SecondaryHand.RemoveItem();
            }
            row["gripAlone"] = weapon.HoldInTwoHands;
            unit.Descriptor.Progression.Features.AddFeature(value.Proficiency);
            int twoAfter = AttackBonus(unit, target, weapon, false);
            row["twoHands"] = new JArray(twoBefore, twoAfter);
            Expect(weapon.HoldInTwoHands && twoAfter - twoBefore == 4, value.Key + " two-handed training changed the attack by " + (twoAfter - twoBefore));
            if (oneHanded)
            {
                unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(offHand));
                int oneAfter = AttackBonus(unit, target, weapon, false);
                row["oneHand"] = new JArray(oneBefore, oneAfter);
                Expect(!weapon.HoldInTwoHands && oneAfter == oneBefore, value.Key + " one-handed attack changed by " + (oneAfter - oneBefore));
                unit.Body.SecondaryHand.RemoveItem();
            }
            bool category = unit.Descriptor.Proficiencies.Contains(value.Masterwork.Category);
            row["categoryGranted"] = category;
            Expect(category == !oneHanded, value.Key + " category granted=" + category);
            Discard(unit, target);
            yield return null;
        }

        /// <summary>A fighter with each bonus choice: opportunity attacks only, this weapon only, and only while wielding it.</summary>
        private IEnumerable<object> Bonuses(Heirloom value, BlueprintItemWeapon other, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[value.Key + "Bonuses"] = row;
            UnitEntityData unit = Heir("Trained_" + value.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the trained heir", () => unit.IsInState && target.IsInState, 10);
            Func<int[]> swings = () =>
            {
                ItemEntityWeapon weapon = Equip(unit, value.Masterwork);
                int normal = AttackBonus(unit, target, weapon, false), opportunity = AttackBonus(unit, target, weapon, true);
                weapon = Equip(unit, other);
                return new[] { normal, opportunity, AttackBonus(unit, target, weapon, true) };
            };
            int[] before = swings();
            Feature reaction = unit.Descriptor.Progression.Features.AddFeature(value.Opportunity);
            int[] after = swings();
            row["normalOpportunityOther"] = new JArray(new JArray(before.Cast<object>().ToArray()), new JArray(after.Cast<object>().ToArray()));
            Expect(after[0] == before[0] && after[1] == before[1] + 1 && after[2] == before[2], value.Key + " opportunity bonus: " +
                string.Join(",", before.Zip(after, (a, b) => (b - a).ToString()).ToArray()));
            unit.Descriptor.RemoveFact(reaction);

            Func<int> maneuver = () => Rulebook.Trigger(new RuleCalculateCMB(unit, target, CombatManeuver.Trip)).Result;
            Equip(unit, other);
            int plain = maneuver();
            Feature carrier = unit.Descriptor.Progression.Features.AddFeature(value.Maneuver);
            var cmb = new List<int> { maneuver() - plain };
            Equip(unit, value.Masterwork);
            cmb.Add(maneuver() - plain);
            Equip(unit, other);
            cmb.Add(maneuver() - plain);
            Equip(unit, value.Masterwork);
            cmb.Add(maneuver() - plain);
            unit.Descriptor.TurnOff(false);
            unit.Descriptor.TurnOn();
            cmb.Add(maneuver() - plain);
            unit.Descriptor.RemoveFact(carrier);
            cmb.Add(maneuver() - plain);
            row["maneuverOtherHeldOtherHeldRestartRemoved"] = new JArray(cmb.Cast<object>().ToArray());
            Expect(cmb.SequenceEqual(new[] { 0, 2, 0, 2, 2, 0 }), value.Key + " combat maneuver bonus: " + string.Join(",", cmb.Select(v => v.ToString()).ToArray()));
            Expect(!unit.Descriptor.HasFact(value.ManeuverBonus), value.Key + " left its hidden bonus behind");
            Discard(unit, target);
            yield return null;
        }

        // ---- the native new-character screen ----

        private IEnumerator<object> HeirloomCreation()
        {
            foreach (object w in CreateHeir(ElfHeir, "ElfRace", SpearHeirloom(), SpearHeirloom().Opportunity)) yield return w;
            foreach (object w in CreateHeir(HumanHeir, "HumanRace", KatanaHeirloom(), KatanaHeirloom().Proficiency)) yield return w;
            foreach (object w in HeirState("created", true)) yield return w;
        }

        private IEnumerator<object> HeirloomPersistCheck()
        {
            foreach (object w in HeirState("loaded", false)) yield return w;
        }

        /// <summary>The native selections that lead from an open selection to the target feature, or null.</summary>
        private static List<BlueprintFeature> PathTo(IFeatureSelection selection, BlueprintFeature target, HashSet<object> seen, int depth)
        {
            var blueprint = selection as BlueprintFeatureSelection;
            if (blueprint == null || depth == 0 || !seen.Add(blueprint)) return null;
            foreach (BlueprintFeature feature in blueprint.AllFeatures)
            {
                if (ReferenceEquals(feature, target)) return new List<BlueprintFeature> { feature };
                List<BlueprintFeature> rest = PathTo(feature as IFeatureSelection, target, seen, depth - 1);
                if (rest == null) continue;
                rest.Insert(0, feature);
                return rest;
            }
            return null;
        }

        private IEnumerable<object> CreateHeir(string name, string raceName, Heirloom value, BlueprintFeature benefit)
        {
            var row = new JObject();
            Record[value.Key + "Creation"] = row;
            var photos = new JArray();
            row["screenshots"] = photos;
            Game game = Game.Instance;
            CharacterBuildController screen = game.UI.CharacterBuildController;
            bool created = false, committed = false;
            game.Player.CreateCustomCompanion(() => created = true, null, true);
            foreach (object w in Frames(60)) yield return w;
            LevelUpController controller = screen.LevelUpController;
            if (controller == null || !screen.IsShow) { findings.Add(name + ": the new-character screen did not open"); yield break; }
            try
            {
                // Each choice is made on its own native phase, as a player makes it: the race panel only exists there.
                var walked = new JArray();
                row["phases"] = walked;
                var order = new[] { StatType.Dexterity, StatType.Constitution, StatType.Strength, StatType.Wisdom, StatType.Intelligence, StatType.Charisma };
                for (int step = 0; step < 16; step++)
                {
                    CharBPhase.Type? phase = screen.CurrentPhase;
                    walked.Add(phase.ToString());
                    if (phase == CharBPhase.Type.Portrait) screen.SetPortrait(BlueprintRoot.Instance.CharGen.Portraits.First());
                    else if (phase == CharBPhase.Type.Race)
                    {
                        screen.SetGender(Kingmaker.Blueprints.Gender.Female);
                        foreach (object w in Frames(5)) yield return w;
                        screen.SetRace(RaceNamed(raceName));
                        foreach (object w in Frames(10)) yield return w;
                        if (controller.State.CanSelectRaceStat) screen.SetRacialBonus(StatType.Dexterity);
                    }
                    else if (phase == CharBPhase.Type.Class || phase == CharBPhase.Type.ClassInChargen) screen.SetClass(ClassOf(RogueClass));
                    else if (phase == CharBPhase.Type.Determinator || phase == CharBPhase.Type.Skills || phase == CharBPhase.Type.Abilities)
                    {
                        for (int guard = 0; guard < 200 && !controller.State.StatsDistribution.IsComplete(); guard++)
                            if (!order.Any(stat => controller.AddStatPoint(stat))) break;
                        SpendSkills(controller);
                    }
                    if (phase == CharBPhase.Type.Determinator)
                    {
                        // The screen holds a player here until each choice on this page is made.
                        var chosen = new JArray();
                        row["determinators"] = chosen;
                        for (int guard = 0; guard < 12; guard++)
                        {
                            FeatureSelectionState next = screen.Determinators.FeatureCollections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, controller.Preview));
                            IFeatureSelectionItem choice = next == null ? null : FirstChoice(controller, next);
                            if (choice == null) break;
                            chosen.Add(((BlueprintScriptableObject)next.Selection).name + "=" + choice.Feature.name);
                            screen.SetFeature(next, choice);
                            foreach (object w in Frames(5)) yield return w;
                        }
                    }
                    foreach (object w in Frames(15)) yield return w;
                    if (phase == CharBPhase.Type.Abilities) break;
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach (object w in Frames(18)) yield return w;
                    if (screen.CurrentPhase == phase) { walked.Add("stayed"); break; }
                }
                Expect(controller.Preview.Progression.Race != null && controller.Preview.Progression.Race.name == raceName, name + ": the race was not taken");

                // The path a player clicks: Trait, Equipment Trait, the weapon, then one benefit.
                List<BlueprintFeature> path = null;
                FeatureSelectionState open = null;
                foreach (FeatureSelectionState state in controller.State.Selections.Where(s => !s.Selected).ToArray())
                {
                    path = PathTo(state.Selection, benefit, new HashSet<object>(), 5);
                    open = state;
                    if (path != null) break;
                }
                if (path == null) { findings.Add(name + ": no open selection leads to the heirloom"); yield break; }
                row["path"] = new JArray(new[] { ((BlueprintScriptableObject)open.Selection).name }.Concat(path.Select(f => f.name)).Cast<object>().ToArray());
                bool determinators = false;
                foreach (BlueprintFeature step in path)
                {
                    if (ReferenceEquals(step, value.Selection))
                    {
                        // Show the Equipment Trait list as the player sees it, before the weapon is picked.
                        foreach (object w in ShowList(screen, open, row, photos, value, name)) yield return w;
                        determinators = true;
                    }
                    if (!open.Selection.CanSelect(controller.Preview, controller.State, open, step)) { findings.Add(name + ": the screen refuses " + step.name); yield break; }
                    screen.SetFeature(open, step);
                    foreach (object w in Frames(5)) yield return w;
                    if (step is IFeatureSelection) open = controller.State.Selections.Last(s => ReferenceEquals(s.Selection, step) && !s.Selected);
                }
                Expect(determinators, name + ": the Equipment Trait list was not on the path");
                foreach (object w in CaptureNamed(photos, "heirloom-" + value.Key + "-picked")) yield return w;

                for (int guard = 0; guard < 60; guard++)
                {
                    FeatureSelectionState next = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, controller.Preview));
                    if (next == null) break;
                    IFeatureSelectionItem choice = FirstChoice(controller, next);
                    if (choice == null) break;
                    screen.SetFeature(next, choice);
                    foreach (object w in Frames(2)) yield return w;
                }
                SpendSkills(controller);
                // A deity narrows the alignments, so take the first one the game accepts.
                foreach (Kingmaker.Enums.Alignment alignment in Enum.GetValues(typeof(Kingmaker.Enums.Alignment)))
                    if (controller.State.CanSelectAlignment) screen.SelectAlignment(alignment);
                if (controller.State.CanSelectName) screen.SetName(name);
                if (controller.State.CanSelectVoice) screen.SetVoice(BlueprintRoot.Instance.CharGen.FemaleVoices.First());
                row["complete"] = controller.State.IsComplete();
                if (!controller.State.IsComplete())
                {
                    row["open"] = new JArray(controller.State.Selections.Where(s => !s.Selected && s.CanSelectAnything(controller.State, controller.Preview))
                        .Select(s => (object)((BlueprintScriptableObject)s.Selection).name).ToArray());
                    row["pending"] = new JObject
                    {
                        ["stats"] = !controller.State.StatsDistribution.IsComplete(), ["skills"] = !controller.State.IsSkillPointsComplete(),
                        ["race"] = controller.State.CanSelectRace, ["raceStat"] = controller.State.CanSelectRaceStat, ["alignment"] = controller.State.CanSelectAlignment,
                        ["name"] = controller.State.CanSelectName, ["portrait"] = controller.State.CanSelectPortrait, ["gender"] = controller.State.CanSelectGender,
                        ["voice"] = controller.State.CanSelectVoice, ["class"] = controller.State.SelectedClass == null
                    };
                    findings.Add(name + ": the native character is incomplete");
                    yield break;
                }
                screen.Commit();
                committed = true;
                foreach (object w in Frames(60)) yield return w;
                row["successCallback"] = created;
            }
            finally
            {
                if (!committed)
                {
                    if (screen.IsShow) screen.Show(false);
                    if (screen.LevelUpController != null) screen.LevelUpController.Cancel();
                }
            }
        }

        private static IFeatureSelectionItem FirstChoice(LevelUpController controller, FeatureSelectionState state)
        {
            return state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                .Where(i => i.Feature != null && state.Selection.CanSelect(controller.Preview, controller.State, state, i))
                .OrderBy(i => i.Feature is IFeatureSelection).ThenBy(i => i.Feature.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
        }

        private IEnumerable<object> ShowList(CharacterBuildController screen, FeatureSelectionState list, JObject row, JArray photos, Heirloom value, string name)
        {
            row["listPhase"] = screen.CurrentPhase.ToString();
            var selector = (CharBFeatureSelector)Member(screen.Abilities, "m_Selector");
            // What the screen does when a player clicks this selection's tab: a nested list opens beside its parent.
            selector.FillData(list.Parent ?? list);
            foreach (object w in Frames(30)) yield return w;
            CharBSelectorLayer layer = new[] { selector.SelectorLayerBody, selector.SelectorLayerBodySecond }
                .FirstOrDefault(l => l != null && l.CurrentSelectionState != null && ReferenceEquals(l.CurrentSelectionState.Selection, list.Selection));
            if (screen.CurrentPhase != CharBPhase.Type.Abilities || layer == null) { findings.Add(name + ": the screen does not show the Equipment Trait list"); yield break; }
            string[] shown = layer.SelectorItems.Where(item => item != null && item.gameObject.activeSelf)
                .Select(item => Member(Member(item, "m_ItemName"), "text") as string).ToArray();
            row["shownRows"] = new JArray(shown.Cast<object>().ToArray());
            int at = Array.FindIndex(shown, text => text != null && text.IndexOf(value.Selection.Name, StringComparison.OrdinalIgnoreCase) >= 0);
            row["shownAt"] = at;
            Expect(at >= 0, name + ": the screen does not show " + value.Selection.Name);
            if (at >= 0)
            {
                row["neighbours"] = new JArray(shown.Skip(Math.Max(0, at - 1)).Take(3).Cast<object>().ToArray());
                var bar = layer.GetComponentInChildren<UnityEngine.UI.ScrollRect>() ?? layer.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                if (bar != null) bar.verticalNormalizedPosition = 1f - (float)at / Math.Max(1, shown.Length - 1);
                foreach (object w in Frames(10)) yield return w;
            }
            foreach (object w in CaptureNamed(photos, "heirloom-" + value.Key + "-list")) yield return w;
        }

        private IEnumerable<object> HeirState(string label, bool wield)
        {
            foreach (KeyValuePair<string, Heirloom> heir in new[] { new KeyValuePair<string, Heirloom>(ElfHeir, SpearHeirloom()), new KeyValuePair<string, Heirloom>(HumanHeir, KatanaHeirloom()) })
            {
                Heirloom value = heir.Value;
                var row = new JObject();
                Record[label + "-" + value.Key] = row;
                UnitEntityData unit = Game.Instance.Player.AllCharacters.FirstOrDefault(u => u.CharacterName == heir.Key);
                if (unit == null) { findings.Add(label + ": " + heir.Key + " is missing"); continue; }
                BlueprintFeature benefit = value.Key == "spear" ? value.Opportunity : value.Proficiency;
                if (wield)
                {
                    // The game puts a one-handed starting weapon in the first free hand, even an off hand beside a class weapon.
                    // As a player would, move an heirloom that is not in a main hand to an empty weapon set, then draw its set.
                    ItemEntity owned = unit.Inventory.FirstOrDefault(item => ReferenceEquals(item.Blueprint, value.Masterwork));
                    var sets = unit.Body.HandsEquipmentSets;
                    for (int i = 0; i < sets.Count; i++)
                        row["startingSet" + i] = ItemName(sets[i].PrimaryHand.MaybeItem) + " / " + ItemName(sets[i].SecondaryHand.MaybeItem);
                    int set = owned == null ? -1 : Enumerable.Range(0, sets.Count).Where(i => ReferenceEquals(sets[i].PrimaryHand.MaybeItem, owned)).DefaultIfEmpty(-1).First();
                    if (owned != null && set < 0)
                    {
                        set = Enumerable.Range(0, sets.Count).First(i => !sets[i].PrimaryHand.HasItem && !sets[i].SecondaryHand.HasItem);
                        row["movedNatively"] = InsertNatively(owned, sets[set].PrimaryHand);
                    }
                    row["weaponSet"] = set;
                    if (set < 0) set = 0;
                    unit.Body.CurrentHandEquipmentSetIndex = set;
                }
                bool fact = unit.Descriptor.HasFact(benefit), category = unit.Descriptor.Proficiencies.Contains(value.Masterwork.Category);
                bool equipped = unit.Body.PrimaryHand.MaybeItem != null && ReferenceEquals(unit.Body.PrimaryHand.MaybeItem.Blueprint, value.Masterwork);
                int held = unit.Inventory.Count(item => ReferenceEquals(item.Blueprint, value.Masterwork));
                row["race"] = unit.Descriptor.Progression.Race.name;
                row["benefitFact"] = fact;
                row["category"] = category;
                row["masterworkEquipped"] = equipped;
                row["masterworkCount"] = held;
                row["primary"] = ItemName(unit.Body.PrimaryHand.MaybeItem);
                bool twoHands = equipped && ((ItemEntityWeapon)unit.Body.PrimaryHand.MaybeItem).HoldInTwoHands;
                row["twoHands"] = twoHands;
                Expect(twoHands, label + ": " + heir.Key + " does not hold the heirloom in two hands");
                Expect(fact, label + ": " + heir.Key + " lacks the chosen benefit");
                Expect(equipped, label + ": " + heir.Key + " does not wield the heirloom");
                Expect(category == (value.Key == "spear"), label + ": " + heir.Key + " category=" + category);
                Expect(held == 1, label + ": " + heir.Key + " holds " + held + " heirlooms");
            }
            yield return null;
        }
    }
}
