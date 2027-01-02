using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Known issues S05-A (what a player reads for a feat with a chosen weapon), S09-D (two more effects that raise bomb DCs),
    /// S10-B (a Fighter's committed ranks and the action bar) and S10-C (the dwarf's Mutagen reward).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---- S05-A ----

        private static readonly string[] NamedFeats = { "WeaponFocus", "WeaponFocusGreater", "WeaponSpecialization", "WeaponSpecializationGreater", "PointBlankMaster", "ImprovedCritical", "WeaponMasteryParametrized" };

        private static string DrawnText(TextMeshProUGUI label)
        {
            return label == null || !label.isActiveAndEnabled ? null : label.GetParsedText();
        }

        /// <summary>The texts that are on the screen with the tooltip and were not there before it.</summary>
        private IEnumerable<object> ReadTooltip(TooltipTrigger trigger, string wanted, JObject row, JArray photos, string photo)
        {
            if (trigger == null) { row["tooltip"] = "none"; yield break; }
            var before = new HashSet<string>(VisibleTexts());
            try
            {
                trigger.ShowTooltipManual(true);
                foreach (object wait in Frames(40)) yield return wait;
                row["tooltip"] = new JArray(VisibleTexts().Where(text => !before.Contains(text)).Select(Plain).Where(text => !string.IsNullOrEmpty(text)).Distinct().Take(12).ToArray());
                foreach (object wait in CaptureIcon(photos, photo)) yield return wait;
            }
            finally
            {
                trigger.ShowTooltipManual(false);
                trigger.OnPointerExit(null);
            }
            foreach (object wait in Frames(12)) yield return wait;
            Expect(row["tooltip"].Any(text => ((string)text).IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0), photo + ": the tooltip does not show " + wanted);
        }

        private Feature AddNamed(UnitEntityData unit, BlueprintParametrizedFeature feat, FeatureParam param)
        {
            var fact = (Feature)unit.Descriptor.Progression.Features.AddFeature(feat, null);
            fact.Param = param;
            return fact;
        }

        private KeyValuePair<string, FeatureParam>[] NameChoices()
        {
            return new[] { new KeyValuePair<string, FeatureParam>("Longbow", new FeatureParam(WeaponCategory.Longbow)) }
                .Concat(Blueprints<BlueprintFeature>("choices").Select(value => new KeyValuePair<string, FeatureParam>(value.name, new FeatureParam(value)))).ToArray();
        }

        /// <summary>The character sheet's own feat rows, as drawn, and one tooltip for each feat.</summary>
        private IEnumerator<object> FirearmFeatSheet()
        {
            var rows = new JArray();
            var photos = new JArray();
            Record["sheet"] = rows;
            Record["screenshots"] = photos;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var added = new List<Feature>();
            var choices = NameChoices();
            bool opened = false;
            Game.Instance.IsPaused = true;
            staysPaused = true;
            try
            {
                foreach (BlueprintParametrizedFeature feat in ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Where(value => NamedFeats.Contains(value.name)).OrderBy(value => value.name, StringComparer.Ordinal))
                    foreach (var choice in choices) added.Add(AddNamed(main, feat, choice.Value));
                Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                foreach (object wait in Frames(20)) yield return wait;
                EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenCharScreen());
                opened = true;
                foreach (object wait in Frames(90)) yield return wait;
                var sheet = UnityEngine.Object.FindObjectsOfType<CharacterScreenController>().FirstOrDefault(value => value.isActiveAndEnabled);
                if (sheet == null) { Expect(false, "the character sheet did not open"); yield break; }
                sheet.ShowSection((int)CharacterScreenController.CharacterSection.Abilities);
                foreach (object wait in Frames(60)) yield return wait;
                var shownTooltip = new HashSet<string>();
                foreach (Feature fact in added)
                {
                    var slot = sheet.Abilities.GetComponentsInChildren<CharSComponentAbilitySlot>(false).FirstOrDefault(value => ReferenceEquals(value.Feature, fact));
                    var row = new JObject { ["feat"] = fact.Blueprint.name, ["choice"] = choices.Single(value => value.Value == fact.Param).Key, ["drawn"] = slot != null, ["nameFromTheFact"] = fact.Name };
                    rows.Add(row);
                    if (slot == null) { Expect(false, fact.Name + " is not on the sheet"); continue; }
                    RevealIconRow(slot.transform);
                    foreach (object wait in Frames(4)) yield return wait;
                    row["drawnName"] = DrawnText(slot.Name);
                    // One firearm for each feat is enough to read its tooltip.
                    if ((string)row["choice"] == "Longbow" || !shownTooltip.Add(fact.Blueprint.name)) continue;
                    foreach (object wait in Frames(8)) yield return wait;
                    TooltipTrigger trigger = slot.GetComponentInChildren<TooltipTrigger>(true) ?? slot.GetComponentInParent<TooltipTrigger>();
                    foreach (object wait in ReadTooltip(trigger, fact.Blueprint.Name, row, photos, "sheet-" + fact.Blueprint.name)) yield return wait;
                }
                Expect(rows.Count == NamedFeats.Length * choices.Length && rows.All(row => !string.IsNullOrEmpty((string)row["drawnName"])), "not every feat was read from the sheet");
            }
            finally
            {
                if (opened) EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenCharScreen());
                foreach (Feature fact in added) main.Descriptor.Progression.Features.RemoveFact(fact);
                staysPaused = false;
            }
            foreach (object wait in Frames(60)) yield return wait;
            Record["modeAfterSheet"] = Game.Instance.CurrentMode.ToString();
        }

        /// <summary>
        /// The level-up screen's feat list and its second list with the weapon. The Fighter is given the feats that the next ones
        /// need, for the same weapons; the level is never committed.
        /// </summary>
        private IEnumerator<object> FirearmFeatLists()
        {
            var record = new JObject();
            var photos = new JArray();
            var lists = new JArray();
            Record["lists"] = lists;
            Record["level"] = record;
            Record["screenshots"] = photos;
            Game.Instance.IsPaused = true;
            UnitEntityData unit = TrainedFighter("FeatLists", Near(2f, 0f), 12, null, record);
            var choices = NameChoices();
            foreach (string name in new[] { "WeaponFocus", "WeaponFocusGreater", "WeaponSpecialization" })
            {
                var feat = ResourcesLibrary.GetBlueprints<BlueprintParametrizedFeature>().Single(value => value.name == name);
                foreach (var choice in choices)
                    if (!unit.Descriptor.Progression.Features.Enumerable.Any(value => ReferenceEquals(value.Blueprint, feat) && value.Param == choice.Value)) AddNamed(unit, feat, choice.Value);
            }
            var screen = Game.Instance.UI.CharacterBuildController;
            var oldUnit = screen.Unit;
            var oldController = Game.Instance.UI.LevelUpController;
            LevelUpController controller = null;
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(unit.Descriptor.Progression, Game.Instance.BlueprintRoot.Progression.XPTable.GetBonus(13), null);
            try
            {
                screen.HandleLevelUpStart(unit.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { Expect(false, "the level-up screen did not open"); yield break; }
                foreach (object wait in Frames(20)) yield return wait;
                screen.SetClass(FighterBlueprint);
                foreach (object wait in Frames(20)) yield return wait;
                foreach (object wait in ToFeaturePage(screen, controller)) yield return wait;
                if (screen.CurrentPhase != CharBPhase.Type.Abilities) { Expect(false, "the feat page was not reached"); yield break; }
                var selector = (CharBFeatureSelector)Member(screen.Abilities, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(screen.Abilities, "m_CollectionSwitcher");
                int index = ((List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections")).FindIndex(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                if (index < 0) { Expect(false, "level 13 offers no general feat"); yield break; }
                foreach (string name in NamedFeats)
                {
                    var tab = switcher.Items[index];
                    if (!tab.Toggle.isOn) tab.Toggle.isOn = true;
                    switcher.OnChangeSelectedItem(tab);
                    foreach (object wait in Frames(20)) yield return wait;
                    var showAll = (Toggle)Member(selector.Filter, "m_ShowAllButton");
                    if (showAll != null && !showAll.isOn) { showAll.isOn = true; foreach (object wait in Frames(20)) yield return wait; }
                    var row = new JObject { ["feat"] = name };
                    lists.Add(row);
                    var entry = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(value => value != null && value.gameObject.activeInHierarchy && value.Feature?.Feature != null && value.Feature.Feature.name == name);
                    row["inTheList"] = entry != null;
                    if (entry == null) continue;
                    RevealIconRow(entry.transform);
                    foreach (object wait in Frames(8)) yield return wait;
                    row["drawnName"] = DrawnText((TextMeshProUGUI)Member(entry, "m_ItemName"));
                    row["selectable"] = entry.Toggle.interactable;
                    if (!entry.Toggle.interactable) continue;
                    if (entry.Toggle.isOn) entry.Toggle.isOn = false;
                    entry.Toggle.isOn = true;
                    foreach (object wait in Frames(30)) yield return wait;
                    var weapons = new JArray();
                    row["weapons"] = weapons;
                    var second = selector.SelectorLayerBodySecond.SelectorItems ?? new List<CharBuildSelectorItem>();
                    foreach (var choice in choices)
                    {
                        var item = second.FirstOrDefault(value => value != null && value.gameObject.activeInHierarchy && value.Feature != null && value.Feature.Param != null && value.Feature.Param == choice.Value);
                        var one = new JObject { ["choice"] = choice.Key, ["inTheList"] = item != null };
                        weapons.Add(one);
                        if (item == null) continue;
                        RevealIconRow(item.transform);
                        foreach (object wait in Frames(8)) yield return wait;
                        one["drawnName"] = DrawnText((TextMeshProUGUI)Member(item, "m_ItemName"));
                        one["selectable"] = item.Toggle.interactable;
                        if (choice.Key != "Longbow" && !photos.Any(photo => ((string)photo).Contains("list-" + name)))
                            foreach (object wait in ReadTooltip(item.GetComponent<TooltipTrigger>(), entry.Feature.Feature.Name, one, photos, "list-" + name)) yield return wait;
                    }
                }
                Expect(lists.Count(row => row["weapons"] != null && row["weapons"].All(one => (string)one["drawnName"] != null)) >= 2 &&
                    lists.Any(row => (string)row["feat"] == "PointBlankMaster" && row["weapons"] != null), "the weapon lists were not read, Point-Blank Master's among them");
            }
            finally
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                Game.Instance.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
                RemoveSpawned();
            }
        }

        private static IEnumerable<object> ToFeaturePage(CharacterBuildController screen, LevelUpController controller)
        {
            for (int phase = 0; phase < 7 && screen.CurrentPhase != CharBPhase.Type.Abilities; phase++)
            {
                var previous = screen.CurrentPhase;
                if (previous == CharBPhase.Type.Skills)
                    foreach (StatType skill in StatTypeHelper.Skills)
                        for (int left = controller.State.SkillPointsRemaining; left > 0; left = controller.State.SkillPointsRemaining)
                        {
                            screen.SpendSkillPoint(skill, true);
                            if (controller.State.SkillPointsRemaining >= left) break;
                        }
                typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                screen.ToNextPhase();
                foreach (object wait in Frames(18)) yield return wait;
                if (screen.CurrentPhase == previous) yield break;
            }
        }

        // ---- S10-B ----

        /// <summary>
        /// Two Fighters reach level 17 through committed levels, one raising Firearms each time and one Crossbows. Then the main
        /// character holds a musket, with and without the training, and the action bar is read: the mouse bar as drawn, and for a
        /// controller the game's own slot models on the same character, since its bar is only loaded when the game starts in that mode.
        /// </summary>
        private IEnumerator<object> FighterFirearmRanksAndBar()
        {
            Game.Instance.IsPaused = true;
            staysPaused = true;
            var photos = new JArray();
            Record["screenshots"] = photos;
            var ranks = new JObject();
            Record["committed"] = ranks;
            foreach (string guid in new[] { FirearmTrainingGuid, CrossbowTrainingGuid })
            {
                string[] others = { BowTrainingGuid, TwoHandedGroup(), OtherGroup(guid) };
                var row = new JObject();
                ranks[guid == FirearmTrainingGuid ? "firearms" : "crossbows"] = row;
                UnitEntityData unit = TrainedFighter(guid == FirearmTrainingGuid ? "RanksFirearms" : "RanksCrossbows", Near(2f, guid == FirearmTrainingGuid ? 1f : -1f), 17,
                    new Dictionary<int, string[]> { [5] = new[] { guid }, [9] = new[] { others[0], guid }, [13] = new[] { others[1], guid }, [17] = new[] { others[2], guid } }, row);
                string name = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid).name;
                string[] history = RankHistory(row, name);
                row["rankAtLevel"] = new JObject { ["4"] = history[3], ["5"] = history[4], ["8"] = history[7], ["9"] = history[8], ["12"] = history[11], ["13"] = history[12], ["16"] = history[15], ["17"] = history[16] };
                Expect(string.Join(",", new[] { 3, 4, 7, 8, 11, 12, 15, 16 }.Select(value => history[value])) == "0,1,1,2,2,3,3,4", name + ": the ranks by level are " + string.Join(",", history));
                row["firearmsProficiencyGiven"] = unit.Descriptor.Proficiencies.Contains(Firearm("Musket").Category);
            }
            RemoveSpawned();

            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var bars = new JObject();
            Record["bars"] = bars;
            var training = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid);
            bool had = main.Descriptor.HasFact(training);
            ItemEntity oldPrimary = main.Body.PrimaryHand.MaybeItem, oldSecondary = main.Body.SecondaryHand.MaybeItem;
            ItemEntityWeapon musket = null;
            Feature given = null;
            Expect(!had, "the main character already has the training");
            try
            {
                if (oldSecondary != null) main.Body.SecondaryHand.RemoveItem();
                if (oldPrimary != null) main.Body.PrimaryHand.RemoveItem();
                musket = new ItemEntityWeapon(Firearm("Musket"));
                main.Body.PrimaryHand.InsertItem(musket);
                main.View.HandsEquipment.UpdateAll();
                // With the selection event, or the game clears the bar and fades it out.
                SelectAsPlayer(main);
                foreach (bool trained in new[] { false, true })
                {
                    if (trained) given = main.Descriptor.Progression.Features.AddFeature(training);
                    foreach (object wait in Frames(30)) yield return wait;
                    string name = trained ? "trained" : "untrained";
                    var bar = ActionBarManager.Instance;
                    Expect(bar.Slots.gameObject.activeInHierarchy, name + ": the action bar is hidden");
                    var row = new JObject { ["inputMode"] = Game.Instance.ControllerMode.ToString(), ["musketProficiency"] = main.Descriptor.Proficiencies.Contains(musket.Blueprint.Category) };
                    bars[name] = row;
                    row["mouse"] = new JArray(bar.GetComponentsInChildren<ActionBarIndexSlot>(false).OrderBy(slot => slot.transform.position.y).ThenBy(slot => slot.transform.position.x).Select(MouseSlot).ToArray());
                    foreach (var group in bar.Group.GroupElements)
                    {
                        if (group.SlotType != ActionBarSlotType.ActivatableAbility) continue;
                        if (!group.ToggleState) group.OnClick();
                        foreach (object wait in Frames(24)) yield return wait;
                        row["mouse" + group.SlotType] = new JArray(group.GetComponentsInChildren<ActionBarGroupSlot>(false).Where(slot => SlotFact(slot) != null).Select(MouseSlot).ToArray());
                        foreach (object wait in CaptureIcon(photos, "bar-" + name + "-" + group.SlotType)) yield return wait;
                        if (group.ToggleState) group.OnClick();
                        foreach (object wait in Frames(24)) yield return wait;
                    }
                    using (new ControllerInputScope(main))
                    {
                        row["controllerMode"] = Game.Instance.ControllerMode.ToString();
                        row["controller"] = ControllerSlots(main);
                    }
                    row["modeAfterwards"] = Game.Instance.ControllerMode.ToString();
                    var sheetStats = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget(main, musket, 0));
                    row["attackBonus"] = sheetStats.Result;
                    row["damageBonus"] = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateWeaponStats(main, musket, null)).DamageDescription[0].Bonus;
                }
                foreach (string part in new[] { "mouse", "mouseActivatableAbility", "controller" })
                    Expect(JToken.DeepEquals(Facts(bars["untrained"][part]), Facts(bars["trained"][part])), "the training changed what the " + part + " bar offers");
                Expect(((JArray)bars["trained"]["mouseActivatableAbility"]).Count > 0 && ((JArray)bars["trained"]["controller"]).Count > 0, "a bar was empty");
                Expect((int)bars["trained"]["attackBonus"] == (int)bars["untrained"]["attackBonus"] + 1 && (int)bars["trained"]["damageBonus"] == (int)bars["untrained"]["damageBonus"] + 1,
                    "one rank is not +1 to attack and damage with the musket");
            }
            finally
            {
                if (given != null) main.Descriptor.Progression.Features.RemoveFact(given);
                if (musket != null) { main.Body.PrimaryHand.RemoveItem(false); musket.Dispose(); }
                if (oldPrimary != null) main.Body.PrimaryHand.InsertItem(oldPrimary);
                if (oldSecondary != null) main.Body.SecondaryHand.InsertItem(oldSecondary);
                main.View.HandsEquipment.UpdateAll();
                staysPaused = false;
            }
        }

        private static JArray Facts(JToken slots) { return new JArray(slots.Select(slot => slot["fact"]).ToArray()); }

        private static string OtherGroup(string guid) { return guid == FirearmTrainingGuid ? CrossbowTrainingGuid : FirearmTrainingGuid; }

        private static string TwoHandedGroup()
        {
            return ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(NewGroupSelection).AllFeatures.Single(value => value.name == "WeaponTrainingAxes").AssetGuid;
        }

        private static JObject MouseSlot(ActionBarSlot slot)
        {
            return new JObject
            {
                ["fact"] = (SlotFact(slot) as BlueprintScriptableObject)?.name, ["drawnIcon"] = slot.Icon == null || !slot.Icon.isActiveAndEnabled || slot.Icon.sprite == null ? null : slot.Icon.sprite.name,
                ["drawnCount"] = slot.Count == null || !slot.Count.isActiveAndEnabled ? null : slot.Count.text, ["greyed"] = slot.Disable != null && slot.Disable.isActiveAndEnabled
            };
        }

        /// <summary>The controller bar's own slot models, filled from the same character settings as the game fills them.</summary>
        private static JArray ControllerSlots(UnitEntityData unit)
        {
            var rows = new JArray();
            for (int index = 0; index < 140; index++)
            {
                MechanicActionBarSlot slot = unit.UISettings.GetSlot(index, unit);
                if (slot == null || slot is MechanicActionBarSlotEmpty) continue;
                var model = new Kingmaker.UI._ConsoleUI.ActionBar.ActionBarSlotVM(ignored => { }, new UniRx.BoolReactiveProperty());
                try
                {
                    model.SetMechanicSlot(new Kingmaker.UI._ConsoleUI.ActionBar.IndexedMechanicSlot { Index = index, Slot = slot });
                    object content = slot.GetContentData();
                    object fact = null;
                    if (content != null) try { fact = Member(content, "Blueprint"); } catch (MissingMemberException) { }
                    rows.Add(new JObject { ["index"] = index, ["fact"] = (fact as BlueprintScriptableObject)?.name ?? slot.GetType().Name, ["icon"] = model.Icon.Value == null ? null : model.Icon.Value.name,
                        ["count"] = model.ResourceCount.Value, ["possible"] = model.IsPossibleActive.Value });
                }
                finally { model.Dispose(); }
            }
            return rows;
        }

        // ---- S10-C ----

        /// <summary>
        /// Favored Class's dwarf reward for an Alchemist's mutagen: who may choose it, through the prerequisites of both of its
        /// halves and through the list in the game's own level-up for level 3.
        /// </summary>
        private IEnumerator<object> DwarfMutagenReward()
        {
            Game.Instance.IsPaused = true;
            BlueprintFeature whole = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "NaturalACButagenFavoredClassBonus"),
                part = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "PartialNaturalACButagenFavoredClassBonus");
            BlueprintRace dwarf = ResourcesLibrary.GetBlueprints<BlueprintRace>().Single(value => value.name == "DwarfRace"), human = ResourcesLibrary.GetBlueprints<BlueprintRace>().Single(value => value.name == "HumanRace");
            Record["reward"] = new JObject { ["name"] = part.Name, ["description"] = part.Description, ["guid"] = part.AssetGuid, ["wholeGuid"] = whole.AssetGuid, ["ranks"] = whole.Ranks,
                ["prerequisites"] = new JArray(part.ComponentsArray.OfType<Prerequisite>().Select(value => value.GetType().Name + ":" + value.Group + ":" + Safe(value)).ToArray()) };
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var rows = new JObject();
            Record["who"] = rows;
            foreach (var test in new[]
            {
                new { Name = "dwarfAlchemist", Race = dwarf, Archetype = (string)null, May = true }, new { Name = "humanAlchemist", Race = human, Archetype = (string)null, May = false },
                new { Name = "dwarfToxicant", Race = dwarf, Archetype = ToxicantMemberGuid, May = false }, new { Name = "dwarfPair", Race = dwarf, Archetype = ToxicantPairGuid, May = false },
                new { Name = "dwarfGunChemist", Race = dwarf, Archetype = GunChemistArchetypeGuid, May = true }
            })
            {
                UnitEntityData unit = SpawnFriendly("Reward" + test.Name, Near(2f, rows.Count - 2f));
                unit.IsBrainActive = false;
                unit.Descriptor.Progression.SetRace(test.Race);
                Level(unit, alchemist, test.Archetype == null ? null : Asset<BlueprintArchetype>(test.Archetype), 2);
                var row = new JObject { ["race"] = unit.Descriptor.Progression.Race.name, ["archetypes"] = new JArray(unit.Descriptor.Progression.GetClassData(alchemist).Archetypes.Select(value => value.name).ToArray()),
                    ["hasMutagen"] = HasGuid(unit, MutagenGuid), ["expected"] = test.May, ["partPrerequisites"] = part.MeetsPrerequisites(null, unit.Descriptor, null) };
                rows[test.Name] = row;
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    row["classAccepted"] = controller.SelectClass(alchemist, false);
                    controller.ApplyClassMechanics();
                    var lists = new JArray();
                    row["lists"] = lists;
                    foreach (var selection in ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().Where(value => value.AllFeatures != null && value.AllFeatures.Contains(part)))
                    {
                        var state = controller.State.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, selection));
                        // A list that this level does not have is asked as the game asks a list: with a state of its own.
                        lists.Add(new JObject { ["list"] = selection.name, ["offeredAtThisLevel"] = state != null,
                            ["rewardSelectable"] = selection.CanSelect(controller.Preview, controller.State, state ?? new FeatureSelectionState(null, null, selection, 0, controller.State.NextLevel), part) });
                    }
                }
                finally { controller.Cancel(); }
                Expect((bool)row["partPrerequisites"] == test.May, test.Name + ": the reward's prerequisites " + (test.May ? "refuse" : "accept") + " this character");
                Expect(row["lists"].Any() && row["lists"].All(list => (bool)list["rewardSelectable"] == test.May), test.Name + ": the level-up list does not agree: " + row["lists"].ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
            RemoveSpawned();
        }

        private static string Safe(Prerequisite value) { try { return value.GetUIText(); } catch (Exception exception) { return exception.GetType().Name; } }

        // ---- S09-D ----

        /// <summary>
        /// A thrown Force Bomb against a Force Bomb round from uncrafted ordnance, at equal Intelligence, under each of the game's
        /// two other effects that raise bomb DCs, both, and the Ring of Circumstances with and without them.
        /// </summary>
        private IEnumerator<object> BombDcEffects()
        {
            Game.Instance.IsPaused = true;
            BlueprintBuff magus = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Single(value => value.name == "TrueMagusDCEffectBuff"), rod = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Single(value => value.name == "RodOfFiredVengenceBuff");
            Record["effects"] = new JObject(new[] { magus, rod }.Select(value => new JProperty(value.name, new JObject { ["guid"] = value.AssetGuid, ["displayName"] = value.Name,
                ["components"] = new JArray(value.ComponentsArray.Select(part => part.GetType().Name + (part is Kingmaker.Designers.Mechanics.Facts.IncreaseSpellSchoolDC school ? ":" + school.School + "+" + school.BonusDC : "")).ToArray()) })));
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var bombs = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityResource>("1633025edc9d53f4691481b48248edd7");
            var forceBomb = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ForceBombAbility);
            UnitEntityData chemist = SpawnFriendly("EffectChemist", Near(3f, 0f)), bomber = SpawnFriendly("EffectBomber", Near(3f, 2f));
            var pair = new[] { chemist, bomber };
            foreach (UnitEntityData unit in pair)
            {
                unit.IsBrainActive = false;
                unit.Descriptor.Stats.Intelligence.BaseValue = unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                unit.Stats.AdditionalAttackBonus.BaseValue = 100;
                observer.Shooters.Add(unit);
            }
            Level(chemist, alchemist, ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid), 8);
            Level(bomber, alchemist, null, 8);
            chemist.Descriptor.AddFact((BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"]);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            bomber.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ForceBombFeature));
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(90, 90, 0);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility intent = Toggle(chemist), force = Owned(chemist, (BlueprintActivatableAbility)((IDictionary)Member(set, "ConversionToggles"))[3]),
                exploding = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            Vector3 forward = chemist.OrientationDirection;
            var silenced = SilenceOthers();
            repairReleases.Add(() => Restore(silenced));
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            WatchRepairs(chemist);
            var rows = new JObject();
            Record["cases"] = rows;
            var shots = new JObject();
            Record["shots"] = shots;
            double lastInfusion = -100;
            JObject layer = null;
            foreach (var test in new[]
            {
                new { Name = "none", Buffs = new BlueprintBuff[0], Ring = false, Bonus = 0 }, new { Name = "trueMagus", Buffs = new[] { magus }, Ring = false, Bonus = 2 },
                new { Name = "rod", Buffs = new[] { rod }, Ring = false, Bonus = 3 }, new { Name = "both", Buffs = new[] { magus, rod }, Ring = false, Bonus = 5 },
                new { Name = "ring", Buffs = new BlueprintBuff[0], Ring = true, Bonus = 1 }, new { Name = "ringAndBoth", Buffs = new[] { magus, rod }, Ring = true, Bonus = 6 },
                new { Name = "noneAgain", Buffs = new BlueprintBuff[0], Ring = false, Bonus = 0 }
            })
            {
                var row = new JObject { ["bonusFromComponents"] = test.Bonus };
                rows[test.Name] = row;
                foreach (UnitEntityData unit in pair)
                {
                    if (test.Ring) WearRing(unit);
                    foreach (BlueprintBuff buff in test.Buffs) unit.Descriptor.AddBuff(buff, unit, TimeSpan.FromHours(1));
                }
                yield return null;
                if (test.Ring) foreach (UnitEntityData unit in pair) RingOption(unit, RingDcOption).IsOn = true;
                yield return GameSeconds(0.4);
                foreach (UnitEntityData unit in pair)
                    row[ReferenceEquals(unit, chemist) ? "gunChemist" : "alchemist"] = new JObject { ["intelligence"] = unit.Descriptor.Stats.Intelligence.ModifiedValue, ["ring"] = RingDcOn(unit),
                        ["activeEffects"] = new JArray(unit.Descriptor.Buffs.Enumerable.Where(value => (value.Blueprint == magus || value.Blueprint == rod) && value.Active && !value.IsSuppressed).Select(value => value.Blueprint.name).ToArray()) };
                foreach (string who in new[] { "gunChemist", "alchemist" })
                    Expect(((JArray)row[who]["activeEffects"]).Count == test.Buffs.Length && (bool)row[who]["ring"] == test.Ring, test.Name + ": " + who + " is not under the intended effects");
                int plain = 14 + chemist.Descriptor.Stats.Intelligence.Bonus;
                row["plainDc"] = plain;
                // The bomb: the creature it hits, and one beside it.
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    bomber.Descriptor.Resources.Restore(bombs);
                    UnitEntityData hit = Dummy(bomber, chemist.Position + forward * 6f), beside = Dummy(bomber, hit.Position + new Vector3(1f, 0f, 0f));
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    QueueNatural(19);
                    bomber.CombatState.Cooldown.StandardAction = bomber.CombatState.Cooldown.MoveAction = 0f;
                    var data = new AbilityData(bomber.Descriptor.Abilities.GetAbility(forceBomb));
                    row["bombDcOnTheAbility"] = data.CalculateParams().DC;
                    var thrown = new UnitUseAbility(data, new TargetWrapper(hit));
                    thrown.IgnoreCooldown(null);
                    bomber.Commands.Run(thrown);
                    double began = Now();
                    yield return Until(test.Name + ": the bomb", () => ReflexSaves(hit).Count > 0 || Now() >= began + 6d, 40);
                    yield return GameSeconds(0.5);
                    CancelNatural();
                    row["bombSaves"] = ReflexSaves(hit);
                    row["bombSplashSaves"] = ReflexSaves(beside);
                    RemoveWitness(hit);
                    RemoveWitness(beside);
                    if (((JArray)row["bombSaves"]).Count > 0) break;
                }
                // The ordnance: a Force Bomb round, then a round with Exploding Bullet and a creature beside the target.
                foreach (bool asForce in new[] { true, false })
                    for (int attempt = 1; attempt <= 3; attempt++)
                    {
                        string key = asForce ? "ordnance" : "ordnanceSplash", shot = test.Name + "-" + key;
                        foreach (object wait in InfuseRound(chemist, pistol, resource, ammo, intent, force, exploding, asForce, () => lastInfusion, value => lastInfusion = value, value => layer = value)) yield return wait;
                        row[key + "Record"] = layer["record"];
                        UnitEntityData target = Dummy(chemist, chemist.Position + forward * 5f), beside = Dummy(chemist, target.Position + new Vector3(1f, 0f, 0f));
                        yield return GameSeconds(0.3);
                        repairWatch.Clear();
                        foreach (object wait in FireHeld(chemist, target, shots, shot)) yield return wait;
                        row[key + "Saves"] = ReflexSaves(asForce ? target : beside);
                        RemoveWitness(target);
                        RemoveWitness(beside);
                        if ((int)shots[shot]["deliveriesDelta"] == 1) break;
                    }
                foreach (string key in new[] { "bombSaves", "bombSplashSaves", "ordnanceSaves", "ordnanceSplashSaves" })
                    Expect(((JArray)row[key]).Count > 0 && row[key].Select(value => (int)value).Distinct().Count() == 1, test.Name + ": " + key + " shows no single DC: " + row[key].ToString(Newtonsoft.Json.Formatting.None));
                row["bombGain"] = ((JArray)row["bombSaves"]).Count == 0 ? (int?)null : (int)row["bombSaves"][0] - plain;
                row["ordnanceGain"] = ((JArray)row["ordnanceSaves"]).Count == 0 ? (int?)null : (int)row["ordnanceSaves"][0] - plain;
                row["ordnanceSplashGain"] = ((JArray)row["ordnanceSplashSaves"]).Count == 0 ? (int?)null : (int)row["ordnanceSplashSaves"][0] - plain;
                if (test.Buffs.Length == 0) Expect((int?)row["bombGain"] == test.Bonus && (int?)row["ordnanceGain"] == test.Bonus, test.Name + ": the control does not show " + test.Bonus + " for both");
                foreach (UnitEntityData unit in pair)
                {
                    foreach (var buff in unit.Descriptor.Buffs.Enumerable.Where(value => test.Buffs.Contains(value.Blueprint)).ToArray()) buff.Remove();
                    if (test.Ring) TakeOff(unit.Body.Ring1);
                }
                yield return GameSeconds(0.3);
            }
            Game.Instance.IsPaused = true;
        }
    }
}
