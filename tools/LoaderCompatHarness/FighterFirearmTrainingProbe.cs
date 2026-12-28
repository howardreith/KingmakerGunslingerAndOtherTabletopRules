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
    /// The Fighter's Weapon Training (Firearms). Levels go through the native controller, attacks through the game's own attack
    /// rule or a player's order, and every number is compared with Weapon Training (Crossbows) put through the same steps.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FirearmTrainingGuid = "f47b94d0eb924f21a4c536e584739edf", CrossbowTrainingGuid = "9cdfc2a236ee6d349ad6d8a2170477d5",
            BowTrainingGuid = "e0401ecade57d4144978dbd714c4069f", NewGroupSelection = "b8cecf4e5e464ad41b79d5b42b76b399",
            RaiseGroupSelection = "5f3cc7b9a46b880448275763fe70c0b0", TwoHandedTrainingGuid = "88da2a5dfc505054f933bb81014e864f",
            DuelingGloves = "c8f949c03b92f714b83edd610f3e9348", TrainingType = "KingmakerGunslinger.Feats.FighterFirearmTraining",
            TrainedName = "KMG Firearms Fighter", ControlName = "KMG Crossbow Fighter";

        private static bool CotwLoaded => AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");

        private static BlueprintCharacterClass FighterBlueprint => ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);

        private static int RankOf(UnitEntityData unit, string guid) =>
            unit.Descriptor.Progression.Features.GetRank(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid));

        private static JObject TrainingRanks(UnitEntityData unit)
        {
            // Every weapon training the character has, by the group the game itself uses.
            return new JObject(unit.Descriptor.Progression.Features.Enumerable.Where(value => value.Blueprint.Groups.Contains(FeatureGroup.WeaponTraining))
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
            TrainedFighter("CrossbowsFirst", Near(3f, 2f), 17, new Dictionary<int, string[]> { [5] = new[] { CrossbowTrainingGuid },
                [9] = new[] { BowTrainingGuid, CrossbowTrainingGuid }, [13] = new[] { axes, CrossbowTrainingGuid },
                [17] = new[] { firearms == null ? ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Single(value => value.name == "WeaponTrainingSpears").AssetGuid : own, CrossbowTrainingGuid } }, control);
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
                // Training is no permission and no proficiency.
                bool mayFire = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("HasFiringAuthority", Any).Invoke(null, new object[] { unit.Descriptor });
                legal["pureFighterMayFire"] = mayFire;
                legal["firearmProficiency"] = unit.Descriptor.HasFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
                Judge(!mayFire && !(bool)legal["firearmProficiency"], "training gave a pure Fighter permission or proficiency");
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

            // One weapon of every type in the game: the group is exactly the marked ranged pistols, muskets and blunderbusses.
            var coverage = new JObject();
            Record["coverage"] = coverage;
            var covered = new JArray();
            coverage["covered"] = covered;
            MethodInfo standIn = Product("KingmakerGunslinger.Feats.FirearmCrossbowFeatIsolation").GetMethod("IsMeleeStandIn", Any);
            int checkedItems = 0;
            BlueprintItemWeapon club = null;
            foreach (BlueprintItemWeapon blueprint in ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Type != null))
            {
                object[] markers = blueprint.Type.ComponentsArray.Where(value => value != null && value.GetType().Name == "FirearmDefinitionComponent").Cast<object>().ToArray();
                bool swung = (bool)standIn.Invoke(null, new object[] { blueprint });
                if (swung && blueprint.IsTwoHanded) club = blueprint;
                string kind = markers.Length == 1 ? Member(Member(markers[0], "Definition"), "Kind").ToString() : "none";
                bool expected = FirearmKindNames.Contains(kind) && blueprint.IsRanged && !swung, actual = Covers(new ItemEntityWeapon(blueprint));
                checkedItems++;
                if (actual) covered.Add(kind + ":" + blueprint.name);
                Expect(actual == expected, blueprint.name + ": covered=" + actual + " although kind=" + kind + " ranged=" + blueprint.IsRanged + " club=" + swung);
            }
            coverage["checked"] = checkedItems;
            Expect(guns.All(gun => covered.Any(value => ((string)value).EndsWith(":" + gun.name))) && covered.Count > 3 && checkedItems > 500, "the coverage sweep did not reach the expansion's weapons");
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

        /// <summary>Weapon damage lines of the watched shooter: kind, and each packet's dice and flat bonus.</summary>
        private JArray DamageShape() => new JArray(repairWatch.Damage.Select(value => value["kind"] + "|" +
            string.Join(",", value["packets"].Select(packet => ((string)packet).Split('=')[0]).ToArray())));

        private static int FirstBonus(JToken shape) => int.Parse(((string)shape).Split('|')[1].Split(',')[0].Split('+').Last());

        private IEnumerator<object> FighterFirearmAttacks()
        {
            Game.Instance.IsPaused = true;
            Record["clearanceMeters"] = FindProjectileLane(out Vector3 from, out Vector3 to);
            var firearms = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            // A legal Fighter 5 who chose Firearms, then one Gunslinger level for the grit that permits firing.
            var build = new JObject();
            Record["build"] = build;
            UnitEntityData shooter = TrainedFighter("LegalShooter", from, 5, new Dictionary<int, string[]> { [5] = new[] { FirearmTrainingGuid } }, build);
            MethodInfo authority = Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("HasFiringAuthority", Any);
            build["mayFireBefore"] = (bool)authority.Invoke(null, new object[] { shooter.Descriptor });
            var multiclass = new JObject();
            build["gunslinger1"] = multiclass;
            LevelWith(shooter, gunslinger, 1, new Pick[0], multiclass, true, null, false, CotwLoaded);
            build["mayFireAfter"] = (bool)authority.Invoke(null, new object[] { shooter.Descriptor });
            Expect(!(bool)build["mayFireBefore"] && (bool)build["mayFireAfter"] && RankOf(shooter, FirearmTrainingGuid) == 1, "the legal shooter was not built as planned");
            shooter.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            observer.Shooters.Add(shooter);

            // First a player's full attack with a loaded pistol in each hand, by a second character built in the same way.
            var full = new JObject();
            Record["dualPistols"] = full;
            UnitEntityData second = TrainedFighter("LegalDualShooter", from, 5, new Dictionary<int, string[]> { [5] = new[] { FirearmTrainingGuid } }, new JObject());
            LevelWith(second, gunslinger, 1, new Pick[0], new JObject(), true, null, false, CotwLoaded);
            second.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            UnitEntityData enemy = SpawnHostile(second, to);
            enemy.IsBrainActive = false;
            enemy.Descriptor.State.AddCondition(UnitCondition.CantMove);
            enemy.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(second);
            ItemEntityWeapon mainHand = Equip(second, Firearm("Pistol")), offHand = new ItemEntityWeapon(Firearm("Pistol"));
            second.Body.SecondaryHand.InsertItem(offHand);
            second.View.HandsEquipment.UpdateAll();
            second.View.HandsEquipment.ForceSwitch(true);
            SetRounds(mainHand, true);
            SetRounds(offHand, true);
            WatchRepairs(second);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            Fight(second, enemy);
            yield return GameSeconds(0.5);
            int shotsBefore = observer.Shots.Count;
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            var command = (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { second, enemy });
            if (command == null) throw new InvalidOperationException("the player's attack order was refused");
            object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
            orders.GetMethod("Submit", Any).Invoke(null, new object[] { second.Commands, command, invocation });
            orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
            orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
            var sources = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget(second, mainHand, 0));
            full["mainHandAttackBonusSources"] = new JArray(sources.BonusSources.Select(b => (b.Source == null ? "?" : b.Source.Name) + ":" + b.Bonus));
            double ordered = Now();
            yield return Until("the player's full attack", () => command.IsFinished || Now() > ordered + 12d, 60);
            yield return GameSeconds(1);
            full["commandResult"] = command.Result.ToString();
            full["attackRolls"] = new JArray(observer.Shots.Skip(shotsBefore).Select(shot => new JObject { ["hand"] = Hand(second, shot.Key.Weapon),
                ["attackBonus"] = shot.Key.AttackBonus, ["natural"] = shot.Key.Roll.ToString(), ["result"] = shot.Key.Result.ToString() }));
            ReleaseWitness(second, enemy);
            full["damage"] = DamageShape();
            Expect(full["mainHandAttackBonusSources"].Count(value => (string)value == "Weapon Training (Firearms):1") == 1, "the player's attack does not name the training once");
            Expect(full["attackRolls"].Count() >= 2 && full["attackRolls"].Select(value => (string)value["hand"]).Distinct().Count() == 2, "both pistols did not fire");
            Game.Instance.IsPaused = true;

            // One completed attack each, ordinary and critical, with and without the training.
            Record["isolated"] = IsolateAttackWitnesses(shooter);
            UnitEntityData target = Dummy(shooter, Vector3.Lerp(from, to, 0.5f));
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            Pin(target, false);
            var attacks = new JObject();
            Record["attacks"] = attacks;
            BlueprintItemWeapon magical = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Type != null && value.IsRanged && value.Enchantments != null &&
                value.Enchantments.Count > Firearm("Pistol").Enchantments.Count && Covers(new ItemEntityWeapon(value))).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            foreach (BlueprintItemWeapon blueprint in new[] { Firearm("Pistol"), Firearm("Musket"), Firearm("Blunderbuss"), magical, PlainWeapon(WeaponCategory.LightCrossbow) })
            {
                bool gun = Covers(new ItemEntityWeapon(blueprint));
                foreach (int natural in new[] { 15, 20 })
                {
                    var row = new JObject { ["natural"] = natural };
                    attacks[blueprint.name + "@" + natural] = row;
                    foreach (bool trained in new[] { false, true })
                    {
                        Game.Instance.IsPaused = true;
                        Feature fact = shooter.Descriptor.Progression.Features.GetFact(firearms) as Feature;
                        if (!trained) Untrain(shooter, FirearmTrainingGuid);
                        if (trained && fact == null) AddFeat(shooter, FirearmTrainingGuid);
                        ItemEntityWeapon weapon = Equip(shooter, blueprint);
                        WatchRepairs(shooter);
                        shooter.Stats.AdditionalAttackBonus.BaseValue = 60;
                        RuleAttackWithWeapon attack = Attack(shooter, target, weapon, natural, gun, null);
                        shooter.Stats.AdditionalAttackBonus.BaseValue = 0;
                        Game.Instance.IsPaused = false;
                        double asked = Now();
                        yield return Until("the shot to land", () => repairWatch.Damage.Count != 0 || Now() > asked + 6, 30);
                        yield return GameSeconds(0.3);
                        row[trained ? "trained" : "untrained"] = new JObject { ["bonus"] = attack.AttackRoll.AttackBonus, ["hit"] = attack.AttackRoll.IsHit,
                            ["critical"] = attack.AttackRoll.IsCriticalConfirmed, ["damage"] = DamageShape() };
                    }
                    JToken a = row["untrained"], b = row["trained"];
                    int expected = gun ? 1 : 0;
                    Expect((bool)a["hit"] && (bool)b["hit"] && (bool)a["critical"] == (natural == 20) && (bool)b["critical"] == (natural == 20) &&
                        a["damage"].Count() == 1 && b["damage"].Count() == 1 && (int)b["bonus"] == (int)a["bonus"] + expected &&
                        FirstBonus(b["damage"][0]) == FirstBonus(a["damage"][0]) + expected, blueprint.name + " at natural " + natural + ": " + row.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
            RemoveWitness(target);

            // A scatter volley: each creature is one attack with the bonus once.
            var volley = new JObject();
            Record["scatter"] = volley;
            Vector3 ahead = shooter.Position + shooter.OrientationDirection * 3f, side = Vector3.Cross(shooter.OrientationDirection, Vector3.up).normalized;
            Game.Instance.IsPaused = true;
            UnitEntityData left = Dummy(shooter, ahead + side * 0.8f), right = Dummy(shooter, ahead - side * 0.8f);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            Pin(left, false);
            Pin(right, false);
            Type scatter = Product("KingmakerGunslinger.Scatter.ScatterShotRuntime");
            foreach (bool trained in new[] { false, true })
            {
                Game.Instance.IsPaused = true;
                Untrain(shooter, FirearmTrainingGuid);
                if (trained) AddFeat(shooter, FirearmTrainingGuid);
                LoadRound(Equip(shooter, Firearm("Blunderbuss")));
                WatchRepairs(shooter);
                var each = new JArray();
                string error = null;
                shooter.Stats.AdditionalAttackBonus.BaseValue = 60;
                Game.Instance.IsPaused = false;
                try
                {
                    scatter.GetMethods(Any).Single(method => method.Name == "Execute" && method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                        .Invoke(null, new object[] { shooter, left, (Action<RuleAttackWithWeapon>)(attack =>
                        {
                            UnityEngine.Random.InitState(SeedD20(15));
                            Kingmaker.RuleSystem.Rulebook.Trigger(attack);
                            each.Add(new JObject { ["target"] = attack.Target.UniqueId, ["bonus"] = attack.AttackRoll.AttackBonus, ["hit"] = attack.AttackRoll.IsHit });
                        }), new[] { 15, 15 } });
                }
                catch (TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
                shooter.Stats.AdditionalAttackBonus.BaseValue = 0;
                yield return GameSeconds(1.5);
                volley[trained ? "trained" : "untrained"] = new JObject { ["error"] = error, ["attacks"] = each, ["damage"] = DamageShape() };
            }
            {
                JToken a = volley["untrained"], b = volley["trained"];
                bool same = (string)a["error"] == null && (string)b["error"] == null && a["attacks"].Count() == 2 && b["attacks"].Count() == 2 && a["damage"].Count() == 2 && b["damage"].Count() == 2;
                Expect(same && Enumerable.Range(0, 2).All(i => (int)b["attacks"][i]["bonus"] == (int)a["attacks"][i]["bonus"] + 1 &&
                    FirstBonus(b["damage"][i]) == FirstBonus(a["damage"][i]) + 1), "scatter volley: " + volley.ToString(Newtonsoft.Json.Formatting.None));
            }
            RemoveWitness(left);
            RemoveWitness(right);

            // An infused shot: the ordnance packets keep their own numbers. The Gun Chemist may fire with no ordnance left.
            Game.Instance.IsPaused = true;
            var infused = new JObject();
            Record["infused"] = infused;
            UnitEntityData chemist = CartridgeChemist(18, out ItemEntityWeapon pistol, out ItemEntityWeapon _);
            var resource = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(10, 10, 0);
                // The first shooter is needed again below.
                IsolateAttackWitnesses(chemist, shooter);
                UnitEntityData foe = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Pin(foe, true);
                foreach (bool trained in new[] { false, true })
                {
                    Game.Instance.IsPaused = true;
                    if (trained)
                    {
                        // One infused shot a round: the second needs the next one.
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        Game.Instance.IsPaused = true;
                        AddFeat(chemist, FirearmTrainingGuid);
                    }
                    PrepareLoad(chemist, pistol, resource, Toggle(chemist), true);
                    WatchRepairs(chemist);
                    RuleAttackWithWeapon attack = CorrelationRoll(chemist, foe, pistol, 15);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(2);
                    infused[trained ? "trained" : "untrained"] = new JObject { ["bonus"] = attack.AttackRoll.AttackBonus, ["damage"] = DamageShape() };
                }
                chemist.Descriptor.Resources.Spend(resource, chemist.Descriptor.Resources.GetResourceAmount(resource));
                infused["ordnanceLeft"] = chemist.Descriptor.Resources.GetResourceAmount(resource);
                infused["mayFireWithoutOrdnance"] = (bool)authority.Invoke(null, new object[] { chemist.Descriptor });
                RemoveWitness(foe);
            }
            {
                JArray a = (JArray)infused["untrained"]["damage"], b = (JArray)infused["trained"]["damage"];
                int changed = Enumerable.Range(0, Math.Min(a.Count, b.Count)).Count(i => (string)a[i] != (string)b[i]);
                int packets = a.Sum(value => ((string)value).Split('|')[1].Split(',').Length);
                Expect(a.Count == b.Count && packets > 1 && changed == 1 && (int)infused["trained"]["bonus"] == (int)infused["untrained"]["bonus"] + 1,
                    "infused shot: " + infused.ToString(Newtonsoft.Json.Formatting.None));
                for (int i = 0; i < Math.Min(a.Count, b.Count); i++)
                {
                    if ((string)a[i] == (string)b[i]) continue;
                    string[] old = ((string)a[i]).Split('|')[1].Split(','), now = ((string)b[i]).Split('|')[1].Split(',');
                    Expect(old.Length == now.Length && FirstBonus(b[i]) == FirstBonus(a[i]) + 1 && old.Skip(1).SequenceEqual(now.Skip(1)), "the training reached another packet: " + a[i] + " -> " + b[i]);
                }
                Expect((int)infused["ordnanceLeft"] == 0 && (bool)infused["mayFireWithoutOrdnance"], "a Gun Chemist without ordnance lost the permission to fire");
            }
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

        private IEnumerator<object> FighterFirearmSaveCheck()
        {
            Game.Instance.IsPaused = true;
            bool offered = Id("offered") == "yes";
            var rows = new JObject();
            Record["check"] = rows;
            rows["status"] = (string)ProductStatic(TrainingType, "Status");
            rows["selections"] = ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Count(value => value.AllFeatures != null &&
                value.AllFeatures.Any(item => item != null && item.AssetGuid == FirearmTrainingGuid));
            Expect((int)rows["selections"] == (offered ? 2 : 0), "offered in " + rows["selections"] + " selections");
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
