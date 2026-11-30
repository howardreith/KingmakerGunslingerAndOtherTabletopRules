using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Selection;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private Action restorePresentation;

        private IEnumerable<object> FinalFeatPresentation()
        {
            var game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            if (screen == null || screen.IsShow || screen.LevelUpController != null || string.IsNullOrEmpty(evidenceDirectory))
            {
                problems.Add("the character build screen is unavailable or already active");
                yield break;
            }
            Game.Instance.IsPaused = true;
            var caster = FinalCaster("FeatView", Kingmaker.Enums.Alignment.NeutralGood);
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            Level(caster, cleric, 1);
            Level(caster, fighter, 1);
            if (!caster.Descriptor.HasFact(Blueprint<BlueprintFeature>(ChannelPositive)))
                caster.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(caster.Descriptor.Progression,
                game.BlueprintRoot.Progression.XPTable.GetBonus(3), null);

            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            restorePresentation = () =>
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
                restorePresentation = null;
            };
            try
            {
                screen.HandleLevelUpStart(caster.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow)
                {
                    result["levelUpAdmission"] = new JObject
                    {
                        ["partyInCombat"] = game.Player.IsInCombat, ["canLevelUp"] = LevelUpController.CanLevelUp(caster.Descriptor),
                        ["characterLevel"] = caster.Descriptor.Progression.CharacterLevel, ["experience"] = caster.Descriptor.Progression.Experience,
                        ["mode"] = game.CurrentMode.ToString()
                    };
                    problems.Add("native level-up screen did not open");
                    yield break;
                }
                for (int frame = 0; frame < 20; frame++) yield return null;
                screen.SetClass(fighter);
                var select = controller.State.Selections.FirstOrDefault(s =>
                    !s.Selected && (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                if (select == null) { problems.Add("native level-up screen has no general feat selection"); yield break; }
                for (int frame = 0; frame < 20; frame++) yield return null;
                var record = new JObject { ["navigation"] = new JArray() };
                result["featView"] = record;
                for (int phase = 0; phase < 7 && screen.CurrentPhase != CharBPhase.Type.Abilities; phase++)
                {
                    var previous = screen.CurrentPhase;
                    if (previous == CharBPhase.Type.Skills)
                    {
                        foreach (var skill in Kingmaker.EntitySystem.Stats.StatTypeHelper.Skills)
                        {
                            int budget = controller.State.SkillPointsRemaining;
                            while (budget > 0)
                            {
                                screen.SpendSkillPoint(skill, true);
                                if (controller.State.SkillPointsRemaining >= budget) break;
                                budget = controller.State.SkillPointsRemaining;
                            }
                        }
                        record["skillPointsRemaining"] = controller.State.SkillPointsRemaining;
                        record["skillPointsComplete"] = controller.State.IsSkillPointsComplete();
                    }
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    for (int frame = 0; frame < 18; frame++) yield return null;
                    ((JArray)record["navigation"]).Add(screen.CurrentPhase.ToString());
                    if (screen.CurrentPhase == previous) break;
                }
                if (screen.CurrentPhase != CharBPhase.Type.Abilities) { problems.Add("ordinary feat screen was not reached"); yield break; }
                var phaseView = screen.Abilities;
                var selector = (CharBFeatureSelector)Member(phaseView, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(phaseView, "m_CollectionSwitcher");
                var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                int index = collections.FindIndex(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                if (index < 0 || index >= switcher.Items.Count) { problems.Add("general feat selector was absent from the actual screen"); yield break; }
                var selection = switcher.Items[index];
                if (!selection.Toggle.isOn) selection.Toggle.isOn = true;
                switcher.OnChangeSelectedItem(selection);
                for (int frame = 0; frame < 24; frame++) yield return null;
                var row = selector.SelectorLayerBody.SelectorItems.SingleOrDefault(item => item != null && item.gameObject.activeInHierarchy && item.Feature?.Feature == Feat);
                if (row == null) { problems.Add("no native Turn Undead feat row rendered"); yield break; }
                Canvas.ForceUpdateCanvases();
                var scroll = row.GetComponentInParent<ScrollRect>();
                if (scroll != null && scroll.content != null && scroll.viewport != null)
                {
                    float over = scroll.content.rect.height - scroll.viewport.rect.height;
                    float distance = -scroll.content.InverseTransformPoint(row.transform.position).y - scroll.viewport.rect.height * 0.5f;
                    if (over > 0f) scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(distance / over);
                }
                for (int frame = 0; frame < 12; frame++) yield return null;
                var icon = (Image)Member(row, "m_ItemIcon");
                record["guid"] = Feat.AssetGuid;
                record["icon"] = SpriteRow(icon?.sprite);
                record["selectable"] = row.Toggle.interactable;
                record["activeIconMatches"] = icon != null && icon.isActiveAndEnabled && icon.sprite == Feat.Icon;
                var photos = new JArray();
                record["screenshots"] = photos;
                if (!(bool)record["activeIconMatches"] || !(bool)record["selectable"])
                    problems.Add("the native feat row lacked the eligible Turn Undead icon or was disabled");
                foreach (object step in CaptureFinalView(photos, "turn-undead-feat")) yield return step;
            }
            finally { restorePresentation(); }
        }

        private IEnumerable<object> FinalPresentation()
        {
            var manager = SelectionManager.Instance;
            var bar = ActionBarManager.Instance;
            if (manager == null || bar == null || string.IsNullOrEmpty(evidenceDirectory))
            {
                problems.Add("presentation needs the native HUD, selection manager and guarded evidence directory");
                yield break;
            }

            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Level(main, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);
            if (!main.Descriptor.HasFact(channel)) main.Descriptor.AddFact(channel);
            if (!main.Descriptor.HasFact(Feat)) main.Descriptor.AddFact(Feat);
            var resource = Blueprint<BlueprintAbilityResource>(ChannelResource);
            main.Descriptor.Resources.Restore(resource);
            AbilityData action = ActionData(main, "Cleric");
            if (action == null || !action.IsAvailableForCast)
            {
                problems.Add("no available cleric action for the native presentation fixture");
                yield break;
            }

            int index = TurnPinSlot;
            var ui = main.UISettings;
            var old = ui.GetSlot(index, main);
            if (!(old is MechanicActionBarSlotEmpty) || !ReferenceEquals(manager.GetSingleSelectedUnit(), main))
            {
                problems.Add("the native HUD needs the selected main character and an empty final fixture hotbar slot");
                yield break;
            }

            int before = main.Descriptor.Resources.GetResourceAmount(resource);
            var visuals = new JObject { ["ability"] = action.Blueprint.AssetGuid, ["featIcon"] = SpriteRow(Feat.Icon) };
            result["visuals"] = visuals;
            var photos = new JArray();
            visuals["screenshots"] = photos;
            bool submenu = action.Blueprint.Parent != null;
            AbilityData displayed = submenu ? new AbilityData(main.Descriptor.Abilities.GetAbility(action.Blueprint.Parent)) : action;
            ActionBarIndexSlot parentSlot = null;
            ActionBarSpellsGroup menu = null;
            TooltipTrigger shownTooltip = null;
            restorePresentation = () =>
            {
                if (shownTooltip != null) shownTooltip.OnPointerExit(null);
                if (menu != null && menu.gameObject.activeInHierarchy) menu.Hide(true);
                main.Descriptor.Resources.Restore(resource);
                ui.SetSlot(old, index);
                ui.SetDirty();
                restorePresentation = null;
            };
            try
            {
                ui.SetSlot(new MechanicActionBarSlotAbility { Unit = main, Ability = displayed }, index);
                ui.SetDirty();
                for (int frame = 0; frame < 20; frame++) yield return null;
                parentSlot = PinnedView(bar, displayed);
                if (parentSlot == null) { problems.Add("installed test slot did not render in the native hotbar"); yield break; }

                if (submenu)
                {
                    typeof(ActionBarIndexSlot).GetMethod("OnToggleGroupClick", Any).Invoke(parentSlot, null);
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    menu = parentSlot.GetComponentsInChildren<ActionBarSpellsGroup>(true).FirstOrDefault(group => group.gameObject.activeInHierarchy);
                    if (menu == null) { problems.Add("native variant submenu did not render for the cleric channel wrapper"); yield break; }
                    ActionBarSpontaneousConvertedSlot[] children = menu.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false);
                    var row = children.SingleOrDefault(child =>
                        (child.MechanicSlot as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell?.Blueprint == action.Blueprint);
                    visuals["submenuEntries"] = Strings(children.Select(child =>
                        (child.MechanicSlot as MechanicActionBarSlotSpontaneusConvertedSpell)?.Spell?.Blueprint?.AssetGuid).Where(guid => guid != null));
                    if (row == null) { problems.Add("the real channel submenu did not show the Turn Undead child"); yield break; }
                    visuals["submenuIcon"] = SpriteRow(row.MechanicSlot.GetIcon());
                    foreach (object step in CaptureFinalView(photos, "turn-undead-submenu")) yield return step;
                    menu.Hide(true);
                    ui.SetSlot(new MechanicActionBarSlotAbility { Unit = main, Ability = action }, index);
                    ui.SetDirty();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    parentSlot = PinnedView(bar, action);
                    if (parentSlot == null) { problems.Add("the pinned execution variant did not appear in the hotbar"); yield break; }
                }

                Sprite icon = parentSlot.MechanicSlot.GetIcon();
                visuals["executionIcon"] = SpriteRow(icon);
                visuals["matchingDrawnImages"] = parentSlot.GetComponentsInChildren<Image>(false).Count(image => image.enabled && image.sprite == icon);
                if (icon == null || icon != action.Icon || icon == Feat.Icon || (int)visuals["matchingDrawnImages"] == 0)
                    problems.Add("the drawn hotbar image did not match the distinct execution sprite");
                shownTooltip = (TooltipTrigger)Member(parentSlot, "Tooltip");
                if (shownTooltip == null) { problems.Add("the native hotbar action has no tooltip trigger"); yield break; }
                shownTooltip.ShowTooltipManual(true);
                for (int frame = 0; frame < 20; frame++) yield return null;
                visuals["tooltipAbility"] = shownTooltip.Data?.AbilityData?.Blueprint?.AssetGuid;
                visuals["abilityName"] = action.Name;
                visuals["cost"] = action.ResourceCost;
                visuals["preparedPool"] = before;
                foreach (object step in CaptureFinalView(photos, "turn-undead-hotbar-tooltip")) yield return step;
                shownTooltip.OnPointerExit(null);
                shownTooltip = null;
                main.Descriptor.Resources.Spend(resource, before);
                for (int frame = 0; frame < 20; frame++) yield return null;
                visuals["emptyAvailable"] = action.IsAvailableForCast;
                var disabled = (Image)Member(parentSlot, "Disable");
                visuals["emptyReportedDisabled"] = disabled != null && disabled.isActiveAndEnabled;
                if ((bool)visuals["emptyAvailable"] || !(bool)visuals["emptyReportedDisabled"])
                    problems.Add("the rendered execution slot did not report resource exhaustion");
                foreach (object step in CaptureFinalView(photos, "turn-undead-empty-hotbar")) yield return step;
            }
            finally
            {
                restorePresentation();
            }
        }

        private static JObject SpriteRow(Sprite icon) => icon == null ? null : new JObject
        {
            ["name"] = icon.name, ["width"] = icon.rect.width, ["height"] = icon.rect.height
        };

        private static ActionBarIndexSlot PinnedView(ActionBarManager bar, AbilityData ability) =>
            bar.GetComponentsInChildren<ActionBarIndexSlot>(false).FirstOrDefault(slot =>
                (slot.MechanicSlot as MechanicActionBarSlotAbility)?.Ability?.Blueprint == ability.Blueprint &&
                (int)Member(slot, "m_Index") == TurnPinSlot);

        private IEnumerable<object> CaptureFinalView(JArray paths, string name)
        {
            string path = Path.Combine(evidenceDirectory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup + 10f;
            while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < until) yield return null;
            if (!File.Exists(path) || new FileInfo(path).Length == 0) problems.Add("screenshot was not written for " + name);
            else paths.Add(Path.GetFileName(path));
        }
    }
}
