using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.DragNDrop;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Selection;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private Action restorePresentation;

        private IEnumerable<object> FinalFeatPresentation(bool eligible = true)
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
            Level(caster, eligible ? cleric : fighter, 1);
            Level(caster, fighter, 1);
            if (eligible && !caster.Descriptor.HasFact(Blueprint<BlueprintFeature>(ChannelPositive)))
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
                if (!eligible)
                {
                    var filter = (CharBSelectorFilter)Member(selector, "Filter");
                    var showAll = filter == null ? null : (Toggle)Member(filter, "m_ShowAllButton");
                    if (showAll == null) { problems.Add("the native feat view lacks the Show All control"); yield break; }
                    showAll.isOn = true;
                    for (int frame = 0; frame < 18; frame++) yield return null;
                }
                var row = selector.SelectorLayerBody.SelectorItems.SingleOrDefault(item => item != null && item.gameObject.activeInHierarchy && item.Feature?.Feature == Feat);
                if (row == null) { problems.Add("no native Turn Undead feat row rendered"); yield break; }
                RevealRow(row.transform);
                for (int frame = 0; frame < 12; frame++) yield return null;
                var icon = (Image)Member(row, "m_ItemIcon");
                record["guid"] = Feat.AssetGuid;
                record["icon"] = SpriteRow(icon?.sprite);
                record["selectable"] = row.Toggle.interactable;
                record["activeIconMatches"] = icon != null && icon.isActiveAndEnabled && icon.sprite == Feat.Icon;
                var photos = new JArray();
                record["screenshots"] = photos;
                if (!(bool)record["activeIconMatches"] || (bool)record["selectable"] != eligible)
                    problems.Add("the native feat row did not show the supplied icon and expected qualification state");
                foreach (object step in CaptureFinalView(photos, eligible ? "turn-undead-feat" : "turn-undead-feat-ineligible")) yield return step;
            }
            finally { restorePresentation(); }
        }

        private IEnumerable<object> FinalPresentation(bool modifiedCalculator = false)
        {
            var game = Game.Instance;
            var bar = ActionBarManager.Instance;
            var main = game.Player.MainCharacter.Value;
            var group = bar?.Group.GroupElements.SingleOrDefault(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group == null || DragNDropManager.Instance == null || game.Player.IsInCombat ||
                string.IsNullOrEmpty(evidenceDirectory) || SelectionManager.Instance.GetSingleSelectedUnit() != main ||
                !(main.UISettings.GetSlot(TurnPinSlot, main) is MechanicActionBarSlotEmpty) || main.Descriptor.HasFact(Feat))
            {
                problems.Add("the isolated HUD needs the selected main character, a native abilities palette and an empty hotbar slot");
                yield break;
            }

            game.IsPaused = true;
            SilenceArea();
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            var resource = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var expectedChild = (BlueprintAbility)Member(SourceOf("Cleric"), "MenuChild");
            var parent = expectedChild.Parent;
            var ownedBlueprint = parent == null ? Direct("Cleric") : expectedChild;
            var photos = new JArray();
            var visuals = new JObject { ["screenshots"] = photos, ["ability"] = ownedBlueprint.AssetGuid,
                ["featIcon"] = SpriteRow(Feat.Icon), ["palette"] = group.SlotType.ToString(),
                ["terminalFixture"] = true, ["entryCharacterLevel"] = main.Descriptor.Progression.CharacterLevel,
                ["entryClericLevel"] = main.Descriptor.Progression.GetClassLevel(cleric),
                ["entryChannelPool"] = main.Descriptor.Resources.GetResourceAmount(resource) };
            result["visuals"] = visuals;

            FinalLevel(main, cleric, 2, channel: true);
            Level(main, fighter, 2 - main.Descriptor.Progression.GetClassLevel(fighter));
            Level(main, cleric, 4 - main.Descriptor.Progression.GetClassLevel(cleric));
            main.Stats.Charisma.BaseValue = 16;
            if (modifiedCalculator) main.Stats.Wisdom.BaseValue = 22;
            int expectedDc = modifiedCalculator ? 10 + main.Descriptor.Progression.GetClassLevel(fighter) / 2 +
                main.Stats.Wisdom.Bonus : 15;
            visuals["expectedDc"] = expectedDc;
            var menu = default(ActionBarSpellsGroup);
            var tooltip = default(TooltipTrigger);
            restorePresentation = () =>
            {
                if (tooltip != null) tooltip.OnPointerExit(null);
                if (menu != null && menu.gameObject.activeInHierarchy) menu.Hide(true);
                if (group.ToggleState) group.OnClick();
                restorePresentation = null;
            };
            try
            {
                if (!group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                if (parent != null)
                {
                    ActionBarGroupSlot before = PaletteSlot(group, parent);
                    if (before == null) { problems.Add("the native positive-channel wrapper was absent before acquiring Turn"); yield break; }
                    before.OnToggleGroupClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    menu = (ActionBarSpellsGroup)Member(before, "SubGroup");
                    var children = MenuRows(menu);
                    visuals["beforeFeatMenu"] = Strings(children.Select(row => SlotAbility(row).Blueprint.AssetGuid));
                    if (children.Length == 0 || children.Any(row => SlotAbility(row).Blueprint == ownedBlueprint))
                        problems.Add("the pre-feat native menu was missing or already showed Turn Undead");
                    foreach (object step in CaptureFinalView(photos, "turn-undead-menu-before-feat")) yield return step;
                    menu.Hide(true);
                }
                else if (PaletteSlot(group, ownedBlueprint) != null)
                    problems.Add("the native abilities palette showed Turn before acquiring the feat");

                if (group.ToggleState) group.OnClick();
                main.Descriptor.Resources.Restore(resource);
                main.Descriptor.Resources.Spend(resource, 1);
                visuals["acquisition"] = FinalLevel(main, cleric, 1, learn: true);
                if (!main.Descriptor.HasFact(Feat)) yield break;
                main.Descriptor.Resources.Spend(resource, 1);
                int beforeRebuild = main.Descriptor.Resources.GetResourceAmount(resource);
                int maximum = resource.GetMaxAmount(main.Descriptor);
                if (!group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                var source = PaletteSlot(group, parent ?? ownedBlueprint);
                if (source == null) { problems.Add("the native abilities palette did not show the correct source after normal acquisition"); yield break; }
                ActionBarSlot rowToUse = source;
                if (parent != null)
                {
                    source.OnToggleGroupClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    menu = (ActionBarSpellsGroup)Member(source, "SubGroup");
                    var children = MenuRows(menu);
                    visuals["afterFeatMenu"] = Strings(children.Select(row => SlotAbility(row).Blueprint.AssetGuid));
                    rowToUse = children.SingleOrDefault(row => SlotAbility(row).Blueprint == ownedBlueprint);
                    var kept = Strings(children.Where(row => SlotAbility(row).Blueprint != ownedBlueprint)
                        .Select(row => SlotAbility(row).Blueprint.AssetGuid));
                    if (!JToken.DeepEquals(kept, visuals["beforeFeatMenu"]))
                        problems.Add("normal acquisition changed the original native channel variants");
                }
                visuals["rebuildPoolBefore"] = beforeRebuild;
                visuals["rebuildPoolAfter"] = main.Descriptor.Resources.GetResourceAmount(resource);
                visuals["poolMaximum"] = maximum;
                visuals["rebuildRows"] = rowToUse == null ? 0 : 1;
                if (rowToUse == null || beforeRebuild <= 1 || beforeRebuild >= maximum ||
                    (int)visuals["rebuildPoolAfter"] != beforeRebuild)
                {
                    problems.Add("reopening the native abilities palette did not preserve a partly spent pool and a single source row");
                    yield break;
                }
                visuals["paletteIcon"] = SpriteRow(rowToUse.MechanicSlot.GetIcon());
                foreach (object step in CaptureFinalView(photos, "turn-undead-palette")) yield return step;

                var pin = bar.GetComponentsInChildren<ActionBarIndexSlot>(false).SingleOrDefault(slot => (int)Member(slot, "m_Index") == TurnPinSlot);
                if (pin == null) { problems.Add("the native drop target is absent"); yield break; }
                var drag = DragNDropManager.Instance;
                var pointer = new PointerEventData(EventSystem.current) { position = pin.transform.position };
                drag.OnBeginDrag(pointer, rowToUse.gameObject);
                visuals["nativeDragStarted"] = DragNDropManager.IsDraggingSomething && DragNDropManager.ItemBeingDragged == rowToUse.gameObject;
                try { drag.OnDrop(pointer, pin.gameObject); }
                finally { drag.OnEndDrag(pointer); }
                var action = SlotAbility(pin);
                visuals["droppedAbility"] = action?.Blueprint.AssetGuid;
                if (!(bool)visuals["nativeDragStarted"] || action == null || action.Blueprint != ownedBlueprint)
                {
                    problems.Add("the native drop handlers did not put the correct execution action on the hotbar");
                    yield break;
                }
                var target = SpawnNative(ZombieLord, "HudFleeingTarget", Spot(-4, 0));
                target.Descriptor.Faction = main.Faction;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Stats.SaveWill.BaseValue = -100;
                yield return null;
                if (parent != null && !menu.gameObject.activeInHierarchy)
                {
                    source.OnToggleGroupClick();
                    for (int frame = 0; frame < 20; frame++) yield return null;
                    rowToUse = MenuRows(menu).SingleOrDefault(row => SlotAbility(row).Blueprint == ownedBlueprint);
                    if (rowToUse == null) { problems.Add("the native channel child was absent when reopened for activation"); yield break; }
                }
                foreach (object step in ClickTurnUi(rowToUse, target, main, resource, visuals, expectedDc)) yield return step;
                if (menu != null && menu.gameObject.activeInHierarchy) menu.Hide(true);
                if (group.ToggleState) group.OnClick();
                for (int frame = 0; frame < 20; frame++) yield return null;
                tooltip = (TooltipTrigger)Member(pin, "Tooltip");
                tooltip.ShowTooltipManual(true);
                for (int frame = 0; frame < 25; frame++) yield return null;
                Sprite icon = pin.MechanicSlot.GetIcon();
                visuals["executionIcon"] = SpriteRow(icon);
                // Index slots can draw a native UICornerCut foreground instead of a Unity Image.
                var foreground = pin.ForeIcon;
                Sprite foregroundSprite = foreground != null && foreground.isActiveAndEnabled ? foreground.overrideSprite ?? foreground.sprite : null;
                Sprite imageSprite = pin.Icon != null && pin.Icon.isActiveAndEnabled ? pin.Icon.overrideSprite : null;
                visuals["drawnForeground"] = SpriteRow(foregroundSprite);
                visuals["drawnImage"] = SpriteRow(imageSprite);
                if (icon == null || icon != action.Icon || icon == Feat.Icon || (foregroundSprite != icon && imageSprite != icon))
                    problems.Add("the drawn hotbar image did not match the distinct execution sprite");
                visuals["tooltipAbility"] = tooltip.Data?.AbilityData?.Blueprint?.AssetGuid;
                visuals["previewDc"] = action.CalculateParams().DC;
                // The ordinary Cleric route states its Charisma formula. Since d82f64ef5 the replaced fighter/Wisdom
                // calculator is an acquired donor contract and uses the acquired-channel wording instead of a formula.
                var rendered = modifiedCalculator
                    ? FindTooltipText("Spend the required uses of", "(cost can vary)", "against the save DC of your acquired channel or flee")
                    : FindTooltipText("Spend 1 use of channel positive energy.", "DC 10 + half your effective channel level", "Charisma modifier");
                visuals["renderedTooltipFormula"] = rendered;
                string poolId = action.Blueprint.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic>()?.RequiredResource?.AssetGuid ?? "";
                if ((string)visuals["tooltipAbility"] != action.Blueprint.AssetGuid || action.Blueprint.Name != "Turn Undead" ||
                    string.IsNullOrEmpty(rendered) || rendered.Contains("This progression counts") ||
                    rendered.Contains("statistic and progression") || poolId.Length < 8 || rendered.Contains(poolId.Substring(0, 8)))
                    problems.Add("the pinned Turn Undead tooltip had an incorrect heading, DC wording, or payment description");
                foreach (object step in CaptureFinalView(photos, "turn-undead-hotbar-tooltip")) yield return step;
                tooltip.OnPointerExit(null);
                tooltip = null;

                if (FleeingOn(target) != null)
                    foreach (object step in FinalSheet(main, target, photos, visuals)) yield return step;
                else if (visuals["uiCast"]?["saves"] is JArray outcomes && outcomes.Count == 1 &&
                    (int?)outcomes[0]["natural"] == 20 && (bool?)outcomes[0]["passed"] == true)
                    visuals["statusControl"] = "The UI target passed on a natural 20.";
                else problems.Add("the Turn save did not produce a valid status-icon control");
                visuals["savePool"] = main.Descriptor.Resources.GetResourceAmount(resource);
                int amount = (int)visuals["savePool"];
                main.Descriptor.Resources.Spend(resource, amount);
                for (int frame = 0; frame < 20; frame++) yield return null;
                visuals["emptyAvailable"] = action.IsAvailableForCast;
                var disabled = (Image)Member(pin, "Disable");
                visuals["emptyReportedDisabled"] = disabled != null && disabled.isActiveAndEnabled;
                if ((bool)visuals["emptyAvailable"] || !(bool)visuals["emptyReportedDisabled"])
                    problems.Add("the rendered execution slot did not report resource exhaustion");
                foreach (object step in CaptureFinalView(photos, "turn-undead-empty-hotbar")) yield return step;
                main.Descriptor.Resources.Restore(resource);
                main.Descriptor.Resources.Spend(resource, maximum - amount);
                if (main.Descriptor.Resources.GetResourceAmount(resource) != amount)
                    problems.Add("the pinned-action cold save did not preserve the demonstrated partly spent amount");
                if (game.Player.IsInCombat)
                {
                    target.CombatState.LeaveCombat();
                    foreach (var member in game.Player.ControllableCharacters.Where(unit => unit.CombatState.IsInCombat).ToArray())
                        member.CombatState.LeaveCombat();
                    game.Player.UpdateIsInCombat();
                }
                if (!modifiedCalculator && parent != null && problems.Count == 0)
                {
                    restorePresentation();
                    const string label = "kmgturnundeadcotwpin";
                    var save = new JObject { ["saveLabel"] = label };
                    visuals["nativePinSave"] = save;
                    foreach (object step in WriteNamedTurnSave(label, save)) yield return step;
                }
            }
            finally { restorePresentation?.Invoke(); }
        }

        private static ActionBarGroupSlot PaletteSlot(ActionBarGroupElement group, BlueprintAbility ability) =>
            group.GetComponentsInChildren<ActionBarGroupSlot>(false).SingleOrDefault(row => SlotAbility(row)?.Blueprint == ability);

        private static ActionBarSpontaneousConvertedSlot[] MenuRows(ActionBarSpellsGroup menu) =>
            menu != null && menu.gameObject.activeInHierarchy
                ? menu.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false).Where(row => SlotAbility(row) != null).ToArray()
                : new ActionBarSpontaneousConvertedSlot[0];

        private static AbilityData SlotAbility(ActionBarSlot slot) => slot?.MechanicSlot?.GetContentData() as AbilityData;

        private static string FindTooltipText(params string[] parts) =>
            UnityEngine.Object.FindObjectsOfType<TMP_Text>()
            .Where(text => text.isActiveAndEnabled && parts.All(part => text.text.Contains(part)))
            .Select(text => text.text).FirstOrDefault();

        private IEnumerable<object> ClickTurnUi(ActionBarSlot slot, UnitEntityData target, UnitEntityData caster,
            BlueprintAbilityResource resource, JObject row, int expectedDc = 15)
        {
            var action = SlotAbility(slot);
            turnSource = action.Blueprint.AssetGuid;
            int seq = Seq;
            int before = caster.Descriptor.Resources.GetResourceAmount(resource);
            slot.OnClick();
            var command = caster.Commands.Standard as UnitUseAbility;
            if (command != null)
                foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            JArray saves = Saves(target, seq);
            int after = caster.Descriptor.Resources.GetResourceAmount(resource);
            row["uiCast"] = new JObject
            {
                ["source"] = turnSource, ["nativeCommand"] = command?.GetType().Name, ["result"] = command?.Result.ToString(),
                ["saves"] = saves, ["poolBefore"] = before, ["poolAfter"] = after
            };
            if (command == null || command.Spell.Blueprint != action.Blueprint || command.Result.ToString() != "Success" ||
                before - after != 1 || saves.Count != 1 || (int)saves[0]["dc"] != expectedDc)
                problems.Add("the native slot click did not queue the correct source, spend one use, and roll DC " + expectedDc);
        }

        private IEnumerable<object> FinalSheet(UnitEntityData caster, UnitEntityData target, JArray photos, JObject record)
        {
            var service = Game.Instance.UI.ServiceWindow;
            var sheet = service.WindowTabs.SubWindowsList.Select(entry => entry.SubWindow).OfType<CharacterScreenController>().Single();
            int originalSection = (int)Member(sheet, "m_CurrentSection");
            if (service.WindowTabs.IsShow) { problems.Add("the native character sheet was open before the control"); yield break; }
            service.HandleOpenCharScreen();
            try
            {
                for (int frame = 0; frame < 40; frame++) yield return null;
                sheet.SetCharacter(caster.Descriptor);
                sheet.ShowSection(1);
                for (int frame = 0; frame < 35; frame++) yield return null;
                var learned = sheet.Abilities.GetComponentsInChildren<CharSComponentAbilitySlot>(false).FirstOrDefault(slot =>
                    slot.Feature?.Blueprint == Feat || slot.BlueprintFeature == Feat);
                var viewport = learned == null ? null : RevealRow(learned.transform);
                for (int frame = 0; frame < 12; frame++) yield return null;
                record["learnedFeatIcon"] = SpriteRow(learned?.Icon?.sprite);
                record["learnedFeatVisible"] = learned?.Icon != null && learned.Icon.isActiveAndEnabled &&
                    (viewport == null || viewport.rect.Contains(viewport.InverseTransformPoint(learned.Icon.transform.position)));
                if (!sheet.IsShow || learned?.Icon?.sprite != Feat.Icon || !(bool)record["learnedFeatVisible"])
                    problems.Add("the native sheet did not render the learned feat with its supplied icon");
                foreach (object step in CaptureFinalView(photos, "turn-undead-learned-feat")) yield return step;

                sheet.SetCharacter(target.Descriptor);
                sheet.ShowSection(sheet.BuffsAndConditions.SectionGroupIndex[0]);
                for (int frame = 0; frame < 35; frame++) yield return null;
                var buff = FleeingOn(target);
                var status = sheet.BuffsAndConditions.GetComponentsInChildren<CharSComponentBuffSlot>(false)
                    .FirstOrDefault(slot => slot.Buff == buff && buff != null);
                record["statusIcon"] = new JObject
                {
                    ["activeEffect"] = buff != null, ["hiddenByBlueprint"] = Fleeing.IsHiddenInUI,
                    ["expected"] = SpriteRow(Fleeing.Icon), ["rendered"] = SpriteRow(status?.Icon?.sprite)
                };
                if (buff == null || Fleeing.IsHiddenInUI == (status != null) || status != null && status.Icon?.sprite != Fleeing.Icon)
                    problems.Add("the actual affected unit did not show the designed native condition presentation");
                foreach (object step in CaptureFinalView(photos, "turn-undead-native-fleeing-status")) yield return step;
            }
            finally
            {
                sheet.SetCharacter(caster.Descriptor);
                sheet.ShowSection(originalSection);
                if (sheet.IsShow) service.HandleOpenCharScreen();
            }
        }

        private static RectTransform RevealRow(Transform row)
        {
            Canvas.ForceUpdateCanvases();
            var scroll = row.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return null;
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            float distance = -scroll.content.InverseTransformPoint(row.position).y - scroll.viewport.rect.height * 0.5f;
            if (overflow > 0f) scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(distance / overflow);
            return scroll.viewport;
        }

        private IEnumerable<object> FinalPresentationReload()
        {
            var main = Game.Instance.Player.MainCharacter.Value;
            var action = ActionData(main, "Cleric");
            var bar = ActionBarManager.Instance;
            var resource = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var pin = action == null || bar == null ? null : PinnedView(bar, action);
            int amount = main.Descriptor.Resources.GetResourceAmount(resource);
            var row = new JObject
            {
                ["pinnedAbility"] = SlotAbility(pin)?.Blueprint.AssetGuid, ["hasFeat"] = main.Descriptor.HasFact(Feat),
                ["pool"] = amount, ["maximum"] = resource.GetMaxAmount(main.Descriptor),
                ["rowUsable"] = SlotAbility(pin)?.IsAvailableForCast == true
            };
            result["pinnedReload"] = row;
            if (pin == null || !(bool)row["hasFeat"] || !(bool)row["rowUsable"] || amount != 3 || (int)row["maximum"] != 6)
            {
                problems.Add("the cold load did not retain the exact native pin and usable partly spent resource");
                yield break;
            }
            SilenceArea();
            var target = SpawnNative(Skeleton, "ReloadedPinTarget", Spot(-4, 0));
            target.Descriptor.Faction = main.Faction;
            yield return null;
            foreach (object step in ClickTurnUi(pin, target, main, resource, row)) yield return step;
        }

        private static JObject SpriteRow(Sprite icon) => icon == null ? null : new JObject
        {
            ["name"] = icon.name, ["width"] = icon.rect.width, ["height"] = icon.rect.height
        };

        private static ActionBarIndexSlot PinnedView(ActionBarManager bar, AbilityData ability) =>
            bar.GetComponentsInChildren<ActionBarIndexSlot>(false).FirstOrDefault(slot =>
                SlotAbility(slot)?.Blueprint == ability.Blueprint &&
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
