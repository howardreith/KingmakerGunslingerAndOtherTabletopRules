using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The Fighter's Weapon Training (Firearms). Levels go through the native controller, and every number is compared with
    /// Weapon Training (Crossbows) put through the same steps. Completed attacks are in FighterFirearmLegalProbe.cs.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FirearmTrainingGuid = "f47b94d0eb924f21a4c536e584739edf", CrossbowTrainingGuid = "9cdfc2a236ee6d349ad6d8a2170477d5",
            BowTrainingGuid = "e0401ecade57d4144978dbd714c4069f", NewGroupSelection = "b8cecf4e5e464ad41b79d5b42b76b399",
            RaiseGroupSelection = "5f3cc7b9a46b880448275763fe70c0b0", TwoHandedTrainingGuid = "88da2a5dfc505054f933bb81014e864f",
            TestMusketGuid = "09641295ceea4c558400c43df2ddf1f9", DuelingGloves = "c8f949c03b92f714b83edd610f3e9348", TrainingType = "KingmakerGunslinger.Feats.FighterFirearmTraining",
            TrainedName = "KMG Firearms Fighter", ControlName = "KMG Crossbow Fighter";

        private static bool CotwLoaded => AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");

        private static BlueprintCharacterClass FighterBlueprint => ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);

        private static int RankOf(UnitEntityData unit, string guid) =>
            unit.Descriptor.Progression.Features.GetRank(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid));

        private static JObject TrainingRanks(UnitEntityData unit) => TrainingRanks(unit.Descriptor);

        private static JObject TrainingRanks(UnitDescriptor unit)
        {
            // Every weapon training the character has, by the group the game itself uses.
            return new JObject(unit.Progression.Features.Enumerable.Where(value => value.Blueprint.Groups.Contains(FeatureGroup.WeaponTraining))
                .Select(value => new JProperty(value.Blueprint.name, value.GetRank())));
        }

        /// <summary>What the native controller offers at the next level of the class, then cancelled.</summary>
        private static JObject OffersAt(UnitEntityData unit, BlueprintCharacterClass characterClass)
        {
            var row = new JObject();
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            try
            {
                row["classAccepted"] = controller.SelectClass(characterClass, false);
                controller.ApplyClassMechanics();
                foreach (string guid in new[] { NewGroupSelection, RaiseGroupSelection })
                {
                    var states = controller.State.Selections.Where(value => (value.Selection as BlueprintScriptableObject)?.AssetGuid == guid).ToArray();
                    row[guid == NewGroupSelection ? "new" : "raise"] = states.Length == 0 ? null : new JArray(states[0].Selection
                        .ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => item.Feature != null &&
                            states[0].Selection.CanSelect(controller.Preview, controller.State, states[0], item)).Select(item => item.Feature.name));
                    row[(guid == NewGroupSelection ? "new" : "raise") + "Selections"] = states.Length;
                }
            }
            finally { controller.Cancel(); }
            return row;
        }

        private UnitEntityData TrainedFighter(string label, Vector3 at, int levels, Dictionary<int, string[]> plan, JObject row, bool companion = false,
            BlueprintArchetype archetype = null)
        {
            UnitEntityData unit = companion ? StarterCompanion(at) : SpawnFriendly(label, at);
            unit.IsBrainActive = false;
            SetStats(unit, 14, 18, 14, 10, 12, 10);
            Advance(unit, 1, levels, plan, row, archetype);
            // The first level names the character itself.
            if (companion) unit.Descriptor.CustomName = label;
            return unit;
        }

        /// <summary>Native levels. The plan names the new group and the group to raise at each weapon training level.</summary>
        private void Advance(UnitEntityData unit, int from, int to, Dictionary<int, string[]> plan, JObject row, BlueprintArchetype archetype = null)
        {
            var levels = new JArray();
            row["levels" + from + "-" + to] = levels;
            for (int level = from; level <= to; level++)
            {
                var picks = new List<Pick>();
                if (plan != null && plan.TryGetValue(level, out string[] groups))
                {
                    picks.Add(new Pick(NewGroupSelection, groups[0]));
                    if (groups.Length > 1) picks.Add(new Pick(RaiseGroupSelection, groups[1]));
                }
                var one = new JObject { ["level"] = level };
                LevelWith(unit, FighterBlueprint, level, picks.ToArray(), one, false, level == 1 ? archetype : null, false, CotwLoaded);
                one["ranks"] = TrainingRanks(unit);
                levels.Add(one);
                Judge(one["picks"].All(pick => (bool)pick["selected"]), unit.CharacterName + " level " + level + ": a planned training was refused");
                Judge(!one["automaticPicks"].Any(pick => ((string)pick["selection"]).StartsWith("WeaponTraining")), unit.CharacterName + " level " + level + ": an extra weapon training choice");
            }
        }

        private static string[] RankHistory(JObject row, string feature) => row.Properties().Where(value => value.Name.StartsWith("levels"))
            .SelectMany(value => value.Value).Select(level => (string)level["ranks"][feature] ?? "0").ToArray();

        private IEnumerator<object> FighterFirearmLevels()
        {
            Game.Instance.IsPaused = true;
            BlueprintFeature firearms = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid);
            Record["status"] = firearms == null ? "none" : (string)ProductStatic(TrainingType, "Status");
            var offered = new JObject();
            Record["selections"] = offered;
            foreach (string guid in new[] { NewGroupSelection, RaiseGroupSelection })
                offered[guid] = new JArray(ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(guid).AllFeatures.Select(value => value.name));
            BlueprintFeatureSelection[] owners = ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>()
                .Where(value => value.AllFeatures != null && value.AllFeatures.Any(item => item != null && item.AssetGuid == FirearmTrainingGuid)).ToArray();
            offered["owners"] = new JArray(owners.Select(value => value.name));
            JudgeBaseline(firearms == null && owners.Length == 0, "Weapon Training (Firearms) already exists");
            Judge(firearms != null && owners.Length == 2 && owners.All(value => value.AssetGuid == NewGroupSelection || value.AssetGuid == RaiseGroupSelection) &&
                owners.All(value => value.AllFeatures.Count(item => ReferenceEquals(item, firearms)) == 1), "not offered once in each of the two native selections");
            if (firearms != null)
            {
                Record["text"] = new JObject { ["name"] = firearms.Name, ["description"] = firearms.Description, ["icon"] = firearms.Icon != null };
                Judge(firearms.Icon != null && firearms.Name == "Weapon Training (Firearms)", "no name or icon");
            }
            string own = firearms == null ? CrossbowTrainingGuid : FirearmTrainingGuid, ownName = firearms == null ? "WeaponTrainingCrossbows" : firearms.name;
            string axes = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Single(value => value.name == "WeaponTrainingAxes").AssetGuid;

            // The native group and the new one through the same normal progression, and the new one acquired late.
            var histories = new JObject();
            Record["histories"] = histories;
            var control = new JObject();
            histories["crossbowsFirst"] = control;
            UnitEntityData native = TrainedFighter("CrossbowsFirst", Near(3f, 2f), 8, new Dictionary<int, string[]> { [5] = new[] { CrossbowTrainingGuid } }, control);
            control["offersAt9"] = OffersAt(native, FighterBlueprint);
            if (CotwLoaded) control["advancedAt9"] = AdvancedTraining(native);
            Advance(native, 9, 17, new Dictionary<int, string[]> { [9] = new[] { BowTrainingGuid, CrossbowTrainingGuid }, [13] = new[] { axes, CrossbowTrainingGuid },
                [17] = new[] { firearms == null ? ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Single(value => value.name == "WeaponTrainingSpears").AssetGuid : own, CrossbowTrainingGuid } }, control);
            if (CotwLoaded)
            {
                Expect(control["advancedAt9"]["choices"].Any(value => (bool)value.First["open"]) && control["advancedAt9"]["feats"].Any(value => (bool)value.First["open"]) &&
                    control["advancedAt9"]["focusedWeapon"].Any(), "the control with Crossbows has no advanced weapon training to compare with");
            }
            yield return null;
            var first = new JObject();
            if (firearms != null)
            {
                histories["firearmsFirst"] = first;
                UnitEntityData unit = TrainedFighter("FirearmsFirst", Near(3f, -2f), 4, null, first);
                first["offersAt5"] = OffersAt(unit, FighterBlueprint);
                first["afterCancel"] = TrainingRanks(unit);
                Judge(first["offersAt5"]["new"].Count(value => (string)value == ownName) == 1 && first["offersAt5"]["new"].Any(value => (string)value == "WeaponTrainingCrossbows") &&
                    !first["afterCancel"].Any(), "level 5: not offered once beside Crossbows, or a cancelled level left something behind");
                Advance(unit, 5, 5, new Dictionary<int, string[]> { [5] = new[] { own } }, first);
                Judge(TrainingRanks(unit).Count == 1 && RankOf(unit, own) == 1, "Firearms is not a working only group");
                Advance(unit, 6, 8, null, first);
                first["offersAt9"] = OffersAt(unit, FighterBlueprint);
                if (CotwLoaded)
                {
                    // Every advanced choice asks for one of the game's own groups. Firearms alone opens none, through either door.
                    first["advancedAt9"] = AdvancedTraining(unit);
                    Judge(!first["advancedAt9"]["choices"].Any(value => (bool)value.First["open"]) && !first["advancedAt9"]["feats"].Any(value => (bool)value.First["open"]) &&
                        !first["advancedAt9"]["focusedWeapon"].Any(), "Firearms alone opens an advanced weapon training or a Focused Weapon");
                }
                Judge(first["offersAt9"]["new"].All(value => (string)value != ownName) && first["offersAt9"]["raise"].Any(value => (string)value == ownName),
                    "level 9: Firearms is offered as new again, or cannot be raised");
                Advance(unit, 9, 17, new Dictionary<int, string[]> { [9] = new[] { BowTrainingGuid, own }, [13] = new[] { CrossbowTrainingGuid, own }, [17] = new[] { axes, own } }, first);
                var late = new JObject();
                histories["firearmsLate"] = late;
                UnitEntityData second = TrainedFighter("FirearmsLate", Near(-3f, 2f), 17, new Dictionary<int, string[]> { [5] = new[] { CrossbowTrainingGuid },
                    [9] = new[] { own, CrossbowTrainingGuid }, [13] = new[] { BowTrainingGuid, own }, [17] = new[] { axes, own } }, late);
                histories["ranks"] = new JObject { ["native"] = string.Join("", RankHistory(control, "WeaponTrainingCrossbows")),
                    ["first"] = string.Join("", RankHistory(first, ownName)), ["late"] = string.Join("", RankHistory(late, ownName)) };
                Judge(RankHistory(control, "WeaponTrainingCrossbows").SequenceEqual(RankHistory(first, ownName)) && RankOf(unit, own) == 4, "Firearms does not advance as Crossbows does");
                Judge(string.Join("", RankHistory(late, ownName)) == "00000000111122223" && RankOf(second, CrossbowTrainingGuid) == 2, "a late Firearms group: ranks " + histories["ranks"]["late"]);
                Judge(TrainingRanks(unit).Count == 4 && TrainingRanks(second).Count == 4, "a missing or an extra group at level 17");
                // Training is no permission and no proficiency, for a pure Fighter who still has rank 4 of it.
                bool mayFire = MayFireNow(unit), proficient = unit.Descriptor.HasFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
                Record["pureFighter"] = new JObject { ["rank"] = RankOf(unit, own), ["mayFire"] = mayFire, ["proficient"] = proficient };
                Judge(RankOf(unit, own) == 4 && !mayFire && !proficient, "training gave a pure Fighter permission or proficiency");
                // The bonus is the rank, on a legally built character.
                var legal = new JObject();
                Record["legalBonuses"] = legal;
                foreach (UnitEntityData actor in new[] { unit, second })
                {
                    var weapons = new[] { Firearm("Pistol"), PlainWeapon(WeaponCategory.LightCrossbow) };
                    JObject with = ModifiersOf(actor, weapons);
                    int rank = RankOf(actor, own);
                    Untrain(actor, FirearmTrainingGuid);
                    JObject without = ModifiersOf(actor, weapons);
                    legal[actor.Blueprint.name + rank] = new JObject { ["with"] = with, ["without"] = without };
                    Judge(Gain(without, with, weapons[0].name, rank) && Same(without, with, weapons[1].name), "rank " + rank + " does not give +" + rank + "/+" + rank);
                }
            }

            // An archetype that gives weapon training up is offered neither group.
            var variant = new JObject();
            Record["variant"] = variant;
            variant["archetypesWithoutTheChoice"] = new JArray(FighterBlueprint.Archetypes.Where(value => value.RemoveFeatures.Any(entry =>
                entry.Features.Any(feature => feature != null && feature.AssetGuid == NewGroupSelection))).Select(value => value.name));
            BlueprintArchetype twoHanded = FighterBlueprint.Archetypes.Single(value => value.name == "TwoHandedFighterArchetype");
            UnitEntityData restricted = TrainedFighter("Restricted", Near(-3f, -2f), 4, null, variant, false, twoHanded);
            variant["offersAt5"] = OffersAt(restricted, FighterBlueprint);
            Judge((int)variant["offersAt5"]["newSelections"] == 0 && (int)variant["offersAt5"]["raiseSelections"] == 0, "a Two-Handed Fighter is offered a weapon group");
            // The next step of this launch must not meet these units without their blueprints.
            RemoveSpawned();
            yield return null;
        }

        private static bool Gain(JObject before, JObject after, string weapon, int bonus)
        {
            JToken a = before[weapon], b = after[weapon];
            return (int)b["attack"] == (int)a["attack"] + bonus && (int)b["damage"] == (int)a["damage"] + bonus &&
                (string)a["dice"] == (string)b["dice"] && (int)a["edge"] == (int)b["edge"] && (string)a["damageStat"] == (string)b["damageStat"];
        }

        /// <summary>Takes a group away entirely: the game's own RemoveFact lowers a ranked feature by one.</summary>
        private static void Untrain(UnitEntityData unit, string guid)
        {
            var feature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
            for (int left = 20; unit.Descriptor.HasFact(feature); left--)
            {
                if (left == 0) throw new InvalidOperationException(feature.name + " cannot be taken away");
                unit.Descriptor.RemoveFact(feature);
            }
        }

        private static bool Covers(ItemEntityWeapon weapon) =>
            (bool)Product(TrainingType).GetMethod("Covers", Any).Invoke(null, new object[] { weapon });

        private IEnumerator<object> FighterFirearmBonuses()
        {
            Game.Instance.IsPaused = true;
            var firearms = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid);
            BlueprintItemWeapon pistol = Firearm("Pistol"), musket = Firearm("Musket"), blunderbuss = Firearm("Blunderbuss");
            BlueprintItemWeapon light = PlainWeapon(WeaponCategory.LightCrossbow), heavy = PlainWeapon(WeaponCategory.HeavyCrossbow), nodachi = PlainWeapon((WeaponCategory)4934986);
            var guns = new[] { pistol, musket, blunderbuss };
            var bows = new[] { light, heavy };
            var weapons = guns.Concat(bows).Concat(new[] { nodachi }).ToArray();

            // Every weapon item in the game. The group is this written list, not what a rule like the product's own would give.
            var roster = new HashSet<string>(FirearmKindNames.SelectMany(kind => new[] { "KMG_Early" + kind + "_Item" }
                .Concat(Enumerable.Range(1, 5).SelectMany(plus => new[] { "KMG_" + kind + "Plus" + plus + "_Item", "KMG_Reliable" + kind + "Plus" + plus + "_Item" })))
                .Concat(new[] { "KMG_DuelistsRebuttal_Item", "KMG_TheLastWord_Item", "KMG_DeadReckoning_Item", "KMG_RiverKingsMeasure_Item", "KMG_WatchAtWorldsEnd_Item",
                    "KMG_Roadwarden_Item", "KMG_IrovettisOvation_Item" }), StringComparer.Ordinal);
            var coverage = new JObject();
            Record["coverage"] = coverage;
            var covered = new JArray();
            coverage["covered"] = covered;
            var craftedCovered = new JArray();
            coverage["craftedCovered"] = craftedCovered;
            MethodInfo standIn = Product("KingmakerGunslinger.Feats.FirearmCrossbowFeatIsolation").GetMethod("IsMeleeStandIn", Any);
            int checkedItems = 0;
            BlueprintItemWeapon club = null;
            foreach (BlueprintItemWeapon blueprint in ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Type != null))
            {
                bool swung = (bool)standIn.Invoke(null, new object[] { blueprint });
                if (swung && blueprint.IsTwoHanded) club = blueprint;
                // A gun that a crafting mod made is a copy of a listed one and belongs with it.
                bool copy = blueprint.AssetGuid.Contains("#CraftMagicItems");
                bool expected = roster.Contains(copy ? blueprint.name.Replace("(Clone)", "") : blueprint.name), actual = Covers(new ItemEntityWeapon(blueprint));
                checkedItems++;
                if (copy && actual) craftedCovered.Add(blueprint.name);
                else if (actual) covered.Add(blueprint.name);
                Expect(actual == expected, blueprint.name + ": covered=" + actual + ", ranged=" + blueprint.IsRanged + " club=" + swung);
            }
            coverage["checked"] = checkedItems;
            Expect(roster.Count == 40 && covered.Count == 40 && covered.Select(value => (string)value).Distinct().Count() == 40 && checkedItems > 500, "the coverage sweep found " + covered.Count + " weapons, not the 40 of the list");
            // A broken identity: the marker missing, and two markers.
            foreach (int count in new[] { 0, 2 })
            {
                var item = UnityEngine.Object.Instantiate(pistol);
                var type = UnityEngine.Object.Instantiate(pistol.Type);
                BlueprintComponent marker = pistol.Type.ComponentsArray.Single(value => value.GetType().Name == "FirearmDefinitionComponent");
                type.ComponentsArray = type.ComponentsArray.Where(value => value.GetType().Name != "FirearmDefinitionComponent").Concat(Enumerable.Repeat(marker, count)).ToArray();
                typeof(BlueprintItemWeapon).GetField("m_Type", Any).SetValue(item, type);
                coverage["markers" + count] = Covers(new ItemEntityWeapon(item));
                Expect(ReferenceEquals(item.Type, type) && !(bool)coverage["markers" + count], "a weapon with " + count + " markers is covered");
            }

            // A character without a legal choice, so that every combination of the two groups starts from the same numbers.
            UnitEntityData unit = SpawnFriendly("TrainingMatrix", Near(3f, 0f));
            unit.IsBrainActive = false;
            SetStats(unit, 14, 18, 14, 10, 12, 10);
            Level(unit, FighterBlueprint, null, 10);
            unit.Descriptor.AddFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
            unit.Descriptor.Proficiencies.Add((WeaponCategory)4934986);
            var matrix = new JObject();
            Record["matrix"] = matrix;
            Action<int, int> set = (gun, bow) =>
            {
                foreach (var pair in new[] { new KeyValuePair<string, int>(FirearmTrainingGuid, gun), new KeyValuePair<string, int>(CrossbowTrainingGuid, bow) })
                {
                    Untrain(unit, pair.Key);
                    if (pair.Value == 0) continue;
                    Feature feature = AddFeat(unit, pair.Key);
                    while (feature.GetRank() < pair.Value) feature.AddRank();
                }
            };
            set(0, 0);
            JObject plain = ModifiersOf(unit, weapons);
            matrix["0/0"] = plain;
            Action<string, JObject, int, int> judge = (name, row, gun, bow) =>
            {
                foreach (BlueprintItemWeapon weapon in guns) Expect(Gain(plain, row, weapon.name, gun) && (int)row[weapon.name]["trainingRank"] == gun, name + ": " + weapon.name);
                foreach (BlueprintItemWeapon weapon in bows) Expect(Gain(plain, row, weapon.name, bow) && (int)row[weapon.name]["trainingRank"] == bow, name + ": " + weapon.name);
                Expect(Same(plain, row, nodachi.name), name + ": Nodachi");
            };
            foreach (var pair in new[] { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, 3 }, new[] { 3, 1 }, new[] { 4, 0 } })
            {
                set(pair[0], pair[1]);
                string name = pair[0] + "/" + pair[1];
                matrix[name] = ModifiersOf(unit, weapons);
                judge(name, (JObject)matrix[name], pair[0], pair[1]);
            }

            // The development Test Musket is a firearm for every other rule, and has neither group's rank or bonus. A battered musket has it.
            var development = new JObject();
            Record["testMusket"] = development;
            BlueprintItemWeapon testMusket = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(TestMusketGuid);
            set(0, 0);
            var battered = new ItemEntityWeapon(musket);
            ProductItems.BindBattered(battered, unit);
            var trials = new Dictionary<string, ItemEntityWeapon> { ["test"] = new ItemEntityWeapon(testMusket), ["production"] = new ItemEntityWeapon(musket), ["battered"] = battered };
            foreach (var pair in new[] { new[] { 0, 0 }, new[] { 3, 0 }, new[] { 0, 3 }, new[] { 3, 3 } })
            {
                set(pair[0], pair[1]);
                var row = new JObject();
                development[pair[0] + "/" + pair[1]] = row;
                foreach (var trial in trials) row[trial.Key] = Modifiers(unit, trial.Value);
                JObject none = (JObject)development["0/0"];
                Expect(JToken.DeepEquals(none["test"], row["test"]) && (int)row["test"]["trainingRank"] == 0, "the Test Musket at ranks " + pair[0] + "/" + pair[1] + ": " + row["test"]);
                foreach (string key in new[] { "production", "battered" })
                    Expect(Gain(none, row, key, pair[0]) && (int)row[key]["trainingRank"] == pair[0], "the " + key + " musket at ranks " + pair[0] + "/" + pair[1] + ": " + row[key]);
            }
            Expect(testMusket.IsRanged && (bool)Product("KingmakerGunslinger.Feats.FirearmCrossbowFeatIsolation").GetMethod("IsFirearm", Any, null, new[] { typeof(ItemEntityWeapon) }, null).Invoke(null, new object[] { trials["test"] }),
                "the Test Musket is no firearm any more");

            // Gloves of Dueling: the same steps for both groups, which must agree at every one of them.
            var gloves = new JObject();
            Record["gloves"] = gloves;
            var glove = ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentGloves>(DuelingGloves));
            glove.Identify();
            Action<string, int> stage = (name, expected) =>
            {
                JObject row = ModifiersOf(unit, weapons);
                gloves[name] = row;
                gloves[name + ".ranks"] = TrainingRanks(unit);
                judge("gloves " + name, row, expected, expected);
            };
            set(0, 0);
            unit.Body.Gloves.InsertItem(glove);
            stage("worn without training", 0);
            set(1, 1);
            stage("training taken while worn", 1);
            unit.Body.Gloves.RemoveItem(false);
            // The game lowers a rank that these gloves never raised no further than one.
            stage("taken off", 1);
            for (int time = 1; time <= 2; time++)
            {
                unit.Body.Gloves.InsertItem(glove);
                stage("put on, time " + time, 3);
                unit.Body.CurrentHandEquipmentSetIndex = 1;
                unit.Body.CurrentHandEquipmentSetIndex = 0;
                stage("weapon sets changed, time " + time, 3);
                unit.Body.Gloves.RemoveItem(false);
                stage("taken off, time " + time, 1);
            }
            set(0, 0);
            unit.Body.Gloves.InsertItem(glove);
            JObject bare = ModifiersOf(unit, weapons);
            unit.Body.Gloves.RemoveItem(false);
            Expect(weapons.All(weapon => Same(plain, bare, weapon.name)), "gloves without training left something behind");

            // Gun Training stays separate: its Dexterity and this group's bonus each count once.
            var gunTraining = FeatureNamed("KMG_GunTraining_Pistol");
            var separate = new JObject();
            Record["gunTraining"] = separate;
            unit.Descriptor.AddFact(gunTraining);
            JObject gunOnly = ModifiersOf(unit, weapons);
            separate["gunTraining"] = gunOnly;
            set(1, 0);
            JObject both = ModifiersOf(unit, weapons);
            separate["both"] = both;
            unit.Descriptor.RemoveFact(gunTraining);
            int dexterity = unit.Descriptor.Stats.Dexterity.Bonus;
            Expect((int)gunOnly[pistol.name]["damage"] == (int)plain[pistol.name]["damage"] + dexterity && (int)gunOnly[pistol.name]["attack"] == (int)plain[pistol.name]["attack"] &&
                Gain(gunOnly, both, pistol.name, 1) && Gain(plain, both, musket.name, 1), "Gun Training and weapon training are not two separate bonuses");
            JObject trainedOnly = ModifiersOf(unit, weapons);
            Expect(Gain(plain, trainedOnly, pistol.name, 1), "weapon training alone changed more than +1/+1");

            // A firearm swung as a club is no firearm attack. Two-handed training, which Call of the Wild adds to it, stays.
            var clubs = new JObject { ["club"] = club?.name };
            Record["club"] = clubs;
            Expect(club != null, "no two-handed club form was found");
            if (club != null)
            {
                var item = new ItemEntityWeapon(club);
                set(0, 0);
                clubs["plain"] = Modifiers(unit, item);
                set(3, 0);
                clubs["trained"] = Modifiers(unit, item);
                Feature twoHanded = AddFeat(unit, TwoHandedTrainingGuid);
                clubs["trained+twoHanded"] = Modifiers(unit, item);
                set(0, 0);
                clubs["twoHanded"] = Modifiers(unit, item);
                unit.Descriptor.RemoveFact(twoHanded);
                Expect(JToken.DeepEquals(clubs["plain"], clubs["trained"]) && JToken.DeepEquals(clubs["trained+twoHanded"], clubs["twoHanded"]), "firearm training reaches a club");
                Expect((int)clubs["twoHanded"]["trainingRank"] == (CotwLoaded ? 1 : 0), "the club's two-handed training rank is " + clubs["twoHanded"]["trainingRank"]);
            }
            set(1, 0);
            Record["features"] = new JObject { ["donorDamageDescriptor"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(CrossbowTrainingGuid).ComponentsArray
                .OfType<Kingmaker.Designers.Mechanics.Facts.WeaponGroupDamageBonus>().Single().Descriptor.ToString(), ["ranks"] = firearms.Ranks };
            Expect((string)Record["features"]["donorDamageDescriptor"] == ModifierDescriptor.None.ToString(), "the native damage bonus has another type");
            // The next step of this launch must not meet these units without their blueprints.
            RemoveSpawned();
            yield return null;
        }

        // ---- saved characters ----

        private static JObject SavedTraining(UnitEntityData unit)
        {
            return new JObject { ["ranks"] = TrainingRanks(unit), ["part"] = unit.Get<UnitPartWeaponTraining>()?.WeaponTrainings.Count ?? 0,
                ["gloves"] = unit.Body.Gloves.MaybeItem?.Blueprint.name };
        }

        /// <summary>Two party members on the same plan, one with each group, both wearing the gloves; and a retrained main character.</summary>
        private IEnumerator<object> FighterFirearmSaveSetup()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["setup"] = rows;
            // The released build has no such training: it makes only the Fighter with Crossbows, for the later version to load.
            bool baseline = Id("product") == "baseline";
            foreach (string name in baseline ? new[] { ControlName } : new[] { TrainedName, ControlName })
            {
                string group = name == TrainedName ? FirearmTrainingGuid : CrossbowTrainingGuid;
                var row = new JObject();
                rows[name] = row;
                UnitEntityData unit = TrainedFighter(name, Near(name == TrainedName ? 2f : -2f, 2f), 9, new Dictionary<int, string[]> { [5] = new[] { group }, [9] = new[] { BowTrainingGuid, group } }, row, true);
                unit.Body.Gloves.InsertItem(ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentGloves>(DuelingGloves)));
                row["state"] = SavedTraining(unit);
                row["bonuses"] = ModifiersOf(unit, new[] { Firearm("Pistol"), PlainWeapon(WeaponCategory.LightCrossbow) });
                Expect(RankOf(unit, group) == 4 && RankOf(unit, BowTrainingGuid) == 3, name + ": ranks with the gloves " + row["state"]);
                yield return null;
            }
            if (baseline) yield break;
            // Retraining away from the group and back again.
            foreach (string key in new[] { "firearms", "crossbows", "firearmsAgain" })
            {
                string group = key == "crossbows" ? CrossbowTrainingGuid : FirearmTrainingGuid;
                foreach (object wait in RespecInto(rows, key, new Pick[0], null, null, (controller, evidence) => CompleteRespec(controller, evidence, null))) yield return wait;
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                rows[key + "Reset"] = SavedTraining(main);
                Expect(RespecCommitted(rows, key) && !rows[key + "Reset"]["ranks"].Any() && (int)rows[key + "Reset"]["part"] == 0, key + ": retraining left a weapon training behind");
                Advance(main, 2, 5, new Dictionary<int, string[]> { [5] = new[] { group } }, (JObject)rows[key]);
                rows[key + "State"] = SavedTraining(main);
                Expect(RankOf(main, group) == 1 && TrainingRanks(main).Count == 1 && (int)rows[key + "State"]["part"] == 1, key + ": the new choice after retraining");
            }
        }

        // ---- a Fighter whose only group is Firearms, and the level 9 choice with the Gunslinger module off ----

        /// <summary>Level 8 Fighters with one group each, chosen at 5: Firearms, and Crossbows for comparison.</summary>
        private IEnumerator<object> FighterFirearmModuleSetup()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["setup"] = rows;
            foreach (string name in new[] { TrainedName, ControlName })
            {
                string group = name == TrainedName ? FirearmTrainingGuid : CrossbowTrainingGuid;
                var row = new JObject();
                rows[name] = row;
                UnitEntityData unit = TrainedFighter(name, Near(name == TrainedName ? 2f : -2f, 2f), 8, new Dictionary<int, string[]> { [5] = new[] { group } }, row, true);
                row["state"] = SavedTraining(unit);
                row["characterLevel"] = unit.Descriptor.Progression.CharacterLevel;
                Expect(unit.Descriptor.Progression.CharacterLevel == 8 && RankOf(unit, group) == 1 && TrainingRanks(unit).Count == 1, name + ": not a Fighter 8 with one group");
                yield return null;
            }
        }

        /// <summary>
        /// The native level 9 choices of one character, then cancelled. A new group chosen at this level can be raised at once,
        /// so what may be raised is read before and after it: only the first list is about the group the character brought.
        /// </summary>
        private JObject RaiseBeforeAndAfter(UnitEntityData unit, string newGroup)
        {
            var row = new JObject();
            BlueprintFeature firearms = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid);
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
            try
            {
                row["classAccepted"] = controller.SelectClass(FighterBlueprint, false);
                controller.ApplyClassMechanics();
                Func<string, FeatureSelectionState> state = guid => controller.State.Selections.Single(value => (value.Selection as BlueprintScriptableObject)?.AssetGuid == guid);
                Func<string, JArray> open = guid => new JArray(state(guid).Selection.ExtractSelectionItems(controller.Unit, controller.Preview).Where(item => item.Feature != null &&
                    state(guid).Selection.CanSelect(controller.Preview, controller.State, state(guid), item)).Select(item => item.Feature.name));
                row["newOpen"] = open(NewGroupSelection);
                row["raiseBeforeNewGroup"] = open(RaiseGroupSelection);
                // Asked directly as well, past every list.
                row["firearmsAsNewTaken"] = controller.SelectFeature(state(NewGroupSelection), firearms);
                IFeatureSelectionItem item9 = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(newGroup);
                row["newGroupTaken"] = controller.SelectFeature(state(NewGroupSelection), item9);
                row["raiseAfterNewGroup"] = open(RaiseGroupSelection);
                row["firearmsRaisedInPreview"] = controller.SelectFeature(state(RaiseGroupSelection), firearms);
                row["previewRanks"] = TrainingRanks(controller.Preview);
                // The flag by which the game's own screen leaves out what a character cannot take.
                row["hiddenWhenClosed"] = firearms.HideNotAvailibleInUI;
            }
            finally { controller.Cancel(); }
            row["afterCancel"] = TrainingRanks(unit);
            return row;
        }

        /// <summary>The save of the setup, loaded with the module off: ordinary Fighter 9 for both characters.</summary>
        private IEnumerator<object> FighterFirearmModuleLevel()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["moduleOff"] = rows;
            rows["status"] = (string)ProductStatic(TrainingType, "Status");
            string own = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid).name;
            var weapons = new[] { Firearm("Pistol"), PlainWeapon(WeaponCategory.LightCrossbow) };
            foreach (string name in new[] { TrainedName, ControlName })
            {
                bool trained = name == TrainedName;
                string group = trained ? FirearmTrainingGuid : CrossbowTrainingGuid, groupName = trained ? own : "WeaponTrainingCrossbows";
                UnitEntityData unit = NamedCharacter(name);
                if (unit == null) { findings.Add(name + " did not load"); yield break; }
                var row = new JObject { ["loaded"] = SavedTraining(unit), ["bonusesAt8"] = ModifiersOf(unit, weapons) };
                rows[name] = row;
                Expect(unit.Descriptor.Progression.CharacterLevel == 8 && RankOf(unit, group) == 1 && TrainingRanks(unit).Count == 1, name + ": ranks after the load " + row["loaded"]);
                JObject choice = RaiseBeforeAndAfter(unit, BowTrainingGuid);
                row["choiceAt9"] = choice;
                Expect(choice["raiseBeforeNewGroup"].Select(value => (string)value).SequenceEqual(new[] { groupName }), name + ": the group it has cannot be raised, only " + choice["raiseBeforeNewGroup"].ToString(Newtonsoft.Json.Formatting.None));
                Expect(choice["raiseAfterNewGroup"].Select(value => (string)value).OrderBy(value => value).SequenceEqual(new[] { groupName, "WeaponTrainingBows" }.OrderBy(value => value)),
                    name + ": to raise after a new group " + choice["raiseAfterNewGroup"].ToString(Newtonsoft.Json.Formatting.None));
                Expect(!choice["newOpen"].Any(value => (string)value == own) && !(bool)choice["firearmsAsNewTaken"], name + ": Firearms can be newly chosen with the module off");
                Expect((bool)choice["firearmsRaisedInPreview"] == trained, name + ": raising Firearms directly answers " + choice["firearmsRaisedInPreview"]);
                Expect(((JObject)choice["afterCancel"]).Count == 1, name + ": a cancelled level left something behind");
                Advance(unit, 9, 9, new Dictionary<int, string[]> { [9] = new[] { BowTrainingGuid, group } }, row);
                JToken level = row["levels9-9"][0];
                row["bonusesAt9"] = ModifiersOf(unit, weapons);
                Expect((bool)level["nativeLevelUpComplete"] && !level["unselectedSelectionsWithChoices"].Any() && unit.Descriptor.Progression.CharacterLevel == 9, name + ": level 9 is not complete");
                Expect(RankOf(unit, group) == 2 && RankOf(unit, BowTrainingGuid) == 1 && TrainingRanks(unit).Count == 2, name + ": ranks at 9 " + TrainingRanks(unit).ToString(Newtonsoft.Json.Formatting.None));
                // Level 9 itself gives +1 attack with every weapon; the other weapon shows that part alone.
                string mine = weapons[trained ? 0 : 1].name, plain = weapons[trained ? 1 : 0].name;
                Func<string, string, int> grown = (weapon, value) => (int)row["bonusesAt9"][weapon][value] - (int)row["bonusesAt8"][weapon][value];
                Expect(grown(plain, "attack") == 1 && grown(plain, "damage") == 0 && grown(mine, "attack") == 2 && grown(mine, "damage") == 1 && grown(mine, "trainingRank") == 1, name + ": the bonus did not grow by one");
                yield return null;
            }
            // A Fighter who reaches the first choice with the module off.
            var fresh = new JObject();
            rows["fighterAt5"] = fresh;
            UnitEntityData young = TrainedFighter("Untrained", Near(3f, -2f), 4, null, fresh);
            fresh["offers"] = OffersAt(young, FighterBlueprint);
            Expect(fresh["offers"]["new"].Any(value => (string)value == "WeaponTrainingCrossbows") && !fresh["offers"]["new"].Any(value => (string)value == own), "a Fighter 5 is offered Firearms with the module off");
            RemoveSpawned();
            yield return null;
        }

        /// <summary>The save made after that level, loaded with the module on again.</summary>
        private IEnumerator<object> FighterFirearmModuleReturn()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["moduleOn"] = rows;
            rows["status"] = (string)ProductStatic(TrainingType, "Status");
            var weapons = new[] { Firearm("Pistol"), PlainWeapon(WeaponCategory.LightCrossbow) };
            foreach (string name in new[] { TrainedName, ControlName })
            {
                bool trained = name == TrainedName;
                string group = trained ? FirearmTrainingGuid : CrossbowTrainingGuid, other = trained ? CrossbowTrainingGuid : FirearmTrainingGuid;
                UnitEntityData unit = NamedCharacter(name);
                if (unit == null) { findings.Add(name + " did not load"); yield break; }
                var row = new JObject { ["loaded"] = SavedTraining(unit), ["bonusesAt9"] = ModifiersOf(unit, weapons) };
                rows[name] = row;
                Expect(unit.Descriptor.Progression.CharacterLevel == 9 && RankOf(unit, group) == 2 && RankOf(unit, BowTrainingGuid) == 1 && TrainingRanks(unit).Count == 2 &&
                    (int)row["loaded"]["part"] == 2, name + ": ranks after the load " + row["loaded"].ToString(Newtonsoft.Json.Formatting.None));
                Expect((int)row["bonusesAt9"][weapons[trained ? 0 : 1].name]["trainingRank"] == 2 && (int)row["bonusesAt9"][weapons[trained ? 1 : 0].name]["trainingRank"] == 0, name + ": the rank on the weapon");
                Advance(unit, 10, 13, new Dictionary<int, string[]> { [13] = new[] { other, group } }, row);
                Expect(RankOf(unit, group) == 3 && RankOf(unit, other) == 1 && RankOf(unit, BowTrainingGuid) == 1, name + ": the next choice with the module on " + TrainingRanks(unit).ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
        }

        private IEnumerator<object> FighterFirearmSaveCheck()
        {
            Game.Instance.IsPaused = true;
            bool offered = Id("offered") == "yes";
            var rows = new JObject();
            Record["check"] = rows;
            rows["status"] = (string)ProductStatic(TrainingType, "Status");
            rows["selections"] = ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Count(value => value.AllFeatures != null &&
                value.AllFeatures.Any(item => item != null && item.AssetGuid == FirearmTrainingGuid));
            // With the module off only the characters who have the group meet it, where a group they have is raised.
            Expect((int)rows["selections"] == (offered ? 2 : 1), "offered in " + rows["selections"] + " selections");
            bool earlier = Id("product") == "earlier";
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["main"] = SavedTraining(main);
            Expect(earlier || RankOf(main, FirearmTrainingGuid) == 1 && TrainingRanks(main).Count == 1 && (int)rows["main"]["part"] == 1, "the retrained main character");
            var weapons = new[] { Firearm("Pistol"), PlainWeapon(WeaponCategory.LightCrossbow) };
            foreach (string name in earlier ? new[] { ControlName } : new[] { TrainedName, ControlName })
            {
                bool trained = name == TrainedName;
                string group = trained ? FirearmTrainingGuid : CrossbowTrainingGuid;
                UnitEntityData unit = NamedCharacter(name);
                if (unit == null) { findings.Add(name + " did not load"); yield break; }
                var row = new JObject { ["loaded"] = SavedTraining(unit), ["bonuses"] = ModifiersOf(unit, weapons) };
                rows[name] = row;
                Expect(RankOf(unit, group) == 4 && RankOf(unit, BowTrainingGuid) == 3 && TrainingRanks(unit).Count == 2 && (int)row["loaded"]["part"] == 2, name + ": ranks after the load " + row["loaded"]);
                unit.Body.Gloves.RemoveItem(false);
                row["glovesOff"] = SavedTraining(unit);
                JObject bare = ModifiersOf(unit, weapons);
                row["glovesOffBonuses"] = bare;
                Expect(RankOf(unit, group) == 2 && Gain(bare, (JObject)row["bonuses"], weapons[trained ? 0 : 1].name, 2) &&
                    Same(bare, (JObject)row["bonuses"], weapons[trained ? 1 : 0].name) && (int)bare[weapons[trained ? 0 : 1].name]["trainingRank"] == 2, name + ": the loaded gloves or bonus");
                if (!offered) { row["offersAt10"] = OffersAt(unit, FighterBlueprint); continue; }
                // The loaded character goes on advancing.
                Advance(unit, 10, 13, new Dictionary<int, string[]> { [13] = new[] { trained ? CrossbowTrainingGuid : FirearmTrainingGuid, group } }, row);
                Expect(RankOf(unit, group) == 3 && RankOf(unit, trained ? CrossbowTrainingGuid : FirearmTrainingGuid) == 1, name + ": the next training after the load");
            }
            yield return null;
        }
    }
}
