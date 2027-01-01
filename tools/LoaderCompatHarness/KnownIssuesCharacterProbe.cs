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
using Kingmaker.Items;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Known issues S10-B and S10-C: the Fighter's Firearms group on the real level-up screen, and retraining into and out of
    /// Toxicant / Gun Chemist above level 6. Characters are built with the game's own retraining (Player.RespecCompanion) and
    /// level-up controller.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // ---- S10-C ----

        /// <summary>Everything whose prerequisite is a Mutagen feature, and whether this character meets it.</summary>
        private static JObject MutagenPrerequisites(UnitEntityData unit)
        {
            var rows = new JObject();
            foreach (BlueprintFeature feature in ResourcesLibrary.GetBlueprints<BlueprintFeature>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
                foreach (PrerequisiteFeature needed in feature.ComponentsArray.OfType<PrerequisiteFeature>().Where(value => value.Feature != null && value.Feature.AssetGuid == MutagenGuid))
                    rows[feature.name] = needed.Check(null, unit.Descriptor, null);
            return rows;
        }

        private IEnumerator<object> GunChemistHighRetrain()
        {
            Game.Instance.IsPaused = true;
            var alchemist = Asset<BlueprintCharacterClass>(AlchemistClassGuid);
            var pair = Asset<BlueprintArchetype>(ToxicantPairGuid);
            var plain = Asset<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            var wanted = new[] { ((BlueprintScriptableObject)Member(set, "RepeatFire")).name, "DiscoverySelection", Asset<BlueprintFeatureSelection>(PoisonImprovement).name };
            var rows = new JObject();
            Record["highRetrain"] = rows;
            // The character is always retrained from the level reached before, so every step after the first starts above level 6.
            foreach (var step in new[]
            {
                new { Name = "alchemist", Archetype = (BlueprintArchetype)null, Level = 8 }, new { Name = "intoPair", Archetype = pair, Level = 8 },
                new { Name = "outToAlchemist", Archetype = (BlueprintArchetype)null, Level = 7 }, new { Name = "gunChemist", Archetype = plain, Level = 7 },
                new { Name = "backIntoPair", Archetype = pair, Level = 10 }, new { Name = "outOfPairAtTen", Archetype = (BlueprintArchetype)null, Level = 10 },
                new { Name = "pairForTheSave", Archetype = pair, Level = 10 }
            })
            {
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                int before = main.Descriptor.Progression.CharacterLevel;
                foreach (object wait in RespecInto(rows, step.Name, new Pick[0], null, alchemist, (controller, evidence) => CompleteRespec(controller, evidence, step.Archetype))) yield return wait;
                if (!RespecCommitted(rows, step.Name)) yield break;
                main = Game.Instance.Player.MainCharacter.Value;
                main.Descriptor.Stats.Intelligence.BaseValue = 18;
                var row = new JObject { ["retrainedFromLevel"] = before };
                rows[step.Name + "State"] = row;
                var levels = new JArray();
                row["levels"] = levels;
                for (int level = 2; level <= step.Level; level++)
                {
                    var one = new JObject { ["level"] = level };
                    levels.Add(one);
                    LevelWith(main, alchemist, level, new Pick[0], one, false, null, false, true);
                    Expect((bool)one["nativeLevelUpComplete"], step.Name + " level " + level + ": a choice was left open");
                    if (level == 6 && step.Archetype == pair)
                    {
                        string[] chosen = one["automaticPicks"].Select(pick => (string)pick["selection"]).ToArray();
                        one["choices"] = new JArray(chosen);
                        Expect(wanted.All(name => chosen.Count(value => value == name) == 1), step.Name + " level 6: Repeat Fire, a discovery and a poison improvement were not each offered once");
                    }
                    yield return null;
                }
                Kingmaker.Controllers.Rest.RestController.ApplyRest(main.Descriptor);
                row["mutagenPrerequisites"] = MutagenPrerequisites(main);
                bool mutagen = step.Archetype == null;
                Expect(row["mutagenPrerequisites"].Any() && row["mutagenPrerequisites"].Children<JProperty>().All(entry => (bool)entry.Value == (mutagen || step.Archetype == plain && HasGuid(main, MutagenGuid))),
                    step.Name + ": something that needs Mutagen judges it wrongly");
                if (step.Archetype == pair)
                {
                    CheckStackLevel(main, step.Level, row);
                    int ordnance = pool.GetMaxAmount(main.Descriptor), poison = Asset<BlueprintAbilityResource>(PoisonResource).GetMaxAmount(main.Descriptor);
                    row["pools"] = new JObject { ["ordnance"] = Uses(main), ["ordnanceMaximum"] = ordnance, ["poison"] = Poison(main), ["poisonMaximum"] = poison };
                    int expected = step.Level + main.Descriptor.Stats.Intelligence.Bonus;
                    row["levelPlusIntelligence"] = expected;
                    Expect(Uses(main) == ordnance && ordnance == expected && Poison(main) == poison && poison == expected, step.Name + ": the two pools are not level plus Intelligence");
                    foreach (object wait in SpendBothPools(main, step.Name, row)) yield return wait;
                }
                else
                {
                    row["state"] = DescribeStack(main);
                    row["toxinPoolOwned"] = main.Descriptor.Resources.ContainsResource(Asset<BlueprintAbilityResource>(PoisonResource));
                    row["ordnancePoolOwned"] = main.Descriptor.Resources.ContainsResource(pool);
                    Expect(!(bool)row["toxinPoolOwned"] && (bool)row["ordnancePoolOwned"] == (step.Archetype == plain), step.Name + ": a pool of the pair stayed");
                    Expect(((JArray)row["state"]["archetypes"]).Values<string>().SequenceEqual(step.Archetype == null ? new string[0] : new[] { step.Archetype.AssetGuid }),
                        step.Name + ": archetypes " + row["state"]["archetypes"]);
                    Expect((bool)row["state"]["ordnance"] == (step.Archetype == plain) && !(bool)row["state"]["secretion"] && (bool)row["state"]["mutagen"] == HasGuid(main, MutagenGuid) &&
                        (step.Archetype != null || (bool)row["state"]["mutagen"] && (bool)row["state"]["bombs"]) && !row["state"]["improvements"].Any(),
                        step.Name + ": something of the pair stayed, or the class's own features are missing");
                }
            }
            rows["saved"] = DescribeStack(Game.Instance.Player.MainCharacter.Value);
        }

        private IEnumerable<object> SpendBothPools(UnitEntityData unit, string label, JObject row)
        {
            var ammunition = new AmmunitionScope();
            unit.IsBrainActive = false;
            ItemEntityWeapon held = null;
            try
            {
                ammunition.Exactly(5, 5, 0);
                held = Equip(unit, Firearm("Pistol"));
                SetRounds(held, false);
                yield return GameSeconds(0.5);
                int poison = Poison(unit), ordnance = Uses(unit);
                Toggle(unit).IsOn = true;
                row["infusedReload"] = ProductReload(unit, ammunition.Powder, ammunition.Ball);
                Toggle(unit).IsOn = false;
                row["reloadSpent"] = new JObject { ["ordnance"] = ordnance - Uses(unit), ["poison"] = poison - Poison(unit) };
                var coating = new JObject();
                row["coating"] = coating;
                foreach (object wait in UsePoison(unit, PoisonWeaponAbility, unit, coating)) yield return wait;
                Expect((int)row["reloadSpent"]["ordnance"] == 1 && (int)row["reloadSpent"]["poison"] == 0, label + ": infusing did not spend one ordnance use only");
                Expect((int?)coating["poisonSpent"] == 1 && (int?)coating["ordnanceSpent"] == 0, label + ": coating did not spend one toxin use only");
            }
            finally
            {
                if (held != null) { unit.Body.PrimaryHand.RemoveItem(false); held.Dispose(); }
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private IEnumerator<object> GunChemistHighRetrainLoaded()
        {
            yield return GameSeconds(0.5);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var row = new JObject();
            Record["highRetrainLoaded"] = row;
            CheckStackLevel(main, 10, row);
            row["pools"] = new JObject { ["ordnance"] = Uses(main), ["poison"] = Poison(main) };
            // One use of each was spent before the save.
            int left = 10 + main.Descriptor.Stats.Intelligence.Bonus - 1;
            row["expectedLeft"] = left;
            Expect(Uses(main) == left && Poison(main) == left, "the pools changed across the save: " + row["pools"]);
            row["mutagenPrerequisites"] = MutagenPrerequisites(main);
            Expect(row["mutagenPrerequisites"].Children<JProperty>().All(entry => !(bool)entry.Value), "something that needs Mutagen accepts the pair after loading");
        }

        // ---- S10-B ----

        /// <summary>The game's own level-up screen for a Fighter: the new group at level 5 and the rank at level 9.</summary>
        private IEnumerator<object> FighterFirearmScreen()
        {
            var rows = new JObject();
            Record["screen"] = rows;
            var photos = new JArray();
            rows["screenshots"] = photos;
            var game = Game.Instance;
            game.IsPaused = true;
            UnitEntityData unit = TrainedFighter("FirearmsOnScreen", Near(2f, 0f), 4, null, rows);
            foreach (bool raise in new[] { false, true })
            {
                int level = raise ? 9 : 5;
                if (raise) Advance(unit, 5, 8, new Dictionary<int, string[]> { [5] = new[] { FirearmTrainingGuid } }, rows);
                var row = new JObject { ["ranksBefore"] = TrainingRanks(unit) };
                rows["level" + level] = row;
                foreach (object wait in GroupOnScreen(unit, level, raise ? RaiseGroupSelection : NewGroupSelection, row, photos)) yield return wait;
                Expect(row["refused"] == null, "level " + level + ": " + row["refused"]);
                Expect((bool?)row["shown"] == true && (bool?)row["chosen"] == true, "level " + level + ": Firearms is not on the screen or cannot be chosen there");
                Expect((int?)row["previewRank"] == (raise ? 2 : 1), "level " + level + ": the preview holds rank " + row["previewRank"]);
            }
            RemoveSpawned();
        }

        private IEnumerable<object> GroupOnScreen(UnitEntityData unit, int level, string selection, JObject row, JArray photos)
        {
            var game = Game.Instance;
            CharacterBuildController screen = game.UI.CharacterBuildController;
            if (screen == null || screen.IsShow || screen.LevelUpController != null || string.IsNullOrEmpty(evidenceDirectory)) { row["refused"] = "the build screen is not available"; yield break; }
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(unit.Descriptor.Progression, game.BlueprintRoot.Progression.XPTable.GetBonus(level), null);
            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            try
            {
                screen.HandleLevelUpStart(unit.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { row["refused"] = "the level-up screen did not open"; yield break; }
                foreach (object wait in Frames(20)) yield return wait;
                screen.SetClass(FighterBlueprint);
                foreach (object wait in Frames(20)) yield return wait;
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
                    if (screen.CurrentPhase == previous) break;
                }
                row["phase"] = screen.CurrentPhase.ToString();
                if (screen.CurrentPhase != CharBPhase.Type.Abilities) { row["refused"] = "the feature page was not reached"; yield break; }
                var selector = (CharBFeatureSelector)Member(screen.Abilities, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(screen.Abilities, "m_CollectionSwitcher");
                var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                int index = collections.FindIndex(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == selection);
                if (index < 0 || index >= switcher.Items.Count) { row["refused"] = "the weapon group choice is not on the page"; yield break; }
                var tab = switcher.Items[index];
                if (!tab.Toggle.isOn) tab.Toggle.isOn = true;
                switcher.OnChangeSelectedItem(tab);
                foreach (object wait in Frames(24)) yield return wait;
                var entry = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(value => value != null && value.gameObject.activeInHierarchy && value.Feature != null &&
                    value.Feature.Feature != null && value.Feature.Feature.AssetGuid == FirearmTrainingGuid);
                row["shown"] = entry != null;
                row["entries"] = new JArray(selector.SelectorLayerBody.SelectorItems.Where(value => value != null && value.gameObject.activeInHierarchy && value.Feature != null && value.Feature.Feature != null)
                    .Select(value => (object)value.Feature.Feature.Name).ToArray());
                if (entry == null) yield break;
                row["title"] = entry.Feature.Feature.Name;
                row["selectable"] = entry.Toggle.interactable;
                RevealIconRow(entry.transform);
                foreach (object wait in Frames(12)) yield return wait;
                foreach (object wait in CaptureIcon(photos, "fighter-level-" + level + "-list")) yield return wait;
                entry.Toggle.isOn = true;
                foreach (object wait in Frames(24)) yield return wait;
                FeatureSelectionState now = controller.State.Selections.FirstOrDefault(state => (state.Selection as BlueprintScriptableObject)?.AssetGuid == selection);
                row["chosen"] = now != null && now.SelectedItem != null && now.SelectedItem.Feature.AssetGuid == FirearmTrainingGuid;
                row["previewRank"] = controller.Preview.Progression.Features.GetRank(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FirearmTrainingGuid));
                foreach (object wait in CaptureIcon(photos, "fighter-level-" + level + "-chosen")) yield return wait;
            }
            finally
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
            }
        }
    }
}
