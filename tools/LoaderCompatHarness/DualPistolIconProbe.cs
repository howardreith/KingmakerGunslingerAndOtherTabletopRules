using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Selection;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Owner icon pack r1 in the running game: the sprite each of the ten exact consumers carries, the installed bytes
    /// behind it, the provider's preserved Quick Draw art and the spriteless hidden marker; then native screenshots of
    /// the general feat list (Show All), a feat's description, the Amateur Gunslinger Trade parent with its two choices,
    /// the visible Feinted effect and the abilities palette with the Feint action and the off-hand toggle off and on.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly string[][] IconConsumers =
        {
            new[] { "fb4768a7d0314e268a4ce0b3d2a1db4a", "quick-draw", "KMG.Feats.QuickDraw" },
            new[] { "a915aabd17714a56b410de0dff7dad42", "gun-twirling", "KMG.Feats.GunTwirling" },
            new[] { "a2cf1686dcca4c5b925ad41622a0c63b", "gun-twirling", "KMG.Feats.GunTwirling.Feint" },
            new[] { "24a97d57a4514e0ca559e5cedaa06670", "gun-twirling", "KMG.Feats.GunTwirling.FeintTarget" },
            new[] { "c77c65ba2b6d46588d2d8455299c88a8", "amateur-gunslinger", "KMG.Feats.AmateurGunslinger" },
            new[] { "a7e310b7bdbe46ef88b3bcb3f1a1996a", "amateur-gunslinger", "KMG.Feats.AmateurGunslinger.KeepAmateur" },
            new[] { "b53c4d4da54f42609f6fd7b54eaafc76", "extra-grit", "KMG.Feats.ExtraGrit" },
            new[] { "90eac1e1ef0e462f88ef9f54e2da7550", "extra-grit", "KMG.Feats.AmateurGunslinger.Exchange" },
            new[] { "2508f4c369f040ba8043fe829714fc9e", "extra-grit", "KMG.Feats.AmateurGunslinger.ExchangeForExtraGrit" },
            new[] { "26d0af4308ca4a4c9a2c95913d909d39", "use-off-hand-pistol", "KMG.DualPistols.UseOffHandPistol" },
        };

        private static readonly Dictionary<string, string> IconExportSha256 = new Dictionary<string, string>
        {
            ["amateur-gunslinger"] = "a26502aa9bd8b52f78ac346842f70396178775d6bab20c8193f7e1fe11b9d051",
            ["extra-grit"] = "fe4624e280f7b0afbe594b51506be5dc5fddffbfb64a2acd4255ae8bce9f105a",
            ["gun-twirling"] = "ff22322b045439de5dc10940ebdc4056f3732770555628b703005fea69840d0f",
            ["quick-draw"] = "3c98c43a44a664e3461597b98fa07f1a8fe8049550badb8861e6b5d29931520e",
            ["use-off-hand-pistol"] = "cb860f69a13e665f80c5652ad49518fb11a194441985fd4c21ad71a097498bcc",
        };

        private const string ProviderQuickDrawGuid = "ca0ac04222414763abd00f25c83e0e83";
        private const string HiddenSelectionMarkerGuid = "04433c7381224b71b6a81f10064773da";
        private const string IconFighterClass = "48ac8db94d5de7645906c7d0ad3bcfbd";

        private IEnumerator<object> DualPistolIcons()
        {
            var rows = new JObject();
            Record["icons"] = rows;
            IconCensus(rows);
            foreach (object w in Round2Step("featList", rows, () => IconLevelUp(rows, trade: false))) yield return w;
            foreach (object w in Round2Step("tradeChoices", rows, () => IconLevelUp(rows, trade: true))) yield return w;
            foreach (object w in Round2Step("actionBar", rows, () => IconActionBar(rows))) yield return w;
        }

        private void IconCensus(JObject rows)
        {
            string modDirectory = Path.GetDirectoryName(ProductProbes.Entry().Assembly.Location);
            var installed = new JObject();
            rows["installedBytes"] = installed;
            foreach (var pair in IconExportSha256)
            {
                string path = Path.Combine(Path.Combine(modDirectory, "assets"), Path.Combine("icons", pair.Key + ".png"));
                string actual = null;
                if (File.Exists(path))
                    using (var sha = SHA256.Create())
                        actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
                installed[pair.Key] = new JObject { ["sha256"] = actual, ["matchesFinalExport"] = actual == pair.Value };
            }
            var consumers = new JArray();
            rows["consumers"] = consumers;
            foreach (string[] consumer in IconConsumers)
            {
                var fact = ResourcesLibrary.TryGetBlueprint(consumer[0]) as BlueprintUnitFact;
                string icon = fact == null || fact.Icon == null ? null : fact.Icon.name;
                consumers.Add(new JObject
                {
                    ["symbol"] = consumer[2], ["guid"] = consumer[0], ["key"] = consumer[1], ["resolved"] = fact != null,
                    ["sprite"] = icon, ["matches"] = icon == "KMG_Icon_" + consumer[1],
                    ["size"] = fact == null || fact.Icon == null ? null : new JArray(fact.Icon.rect.width, fact.Icon.rect.height)
                });
            }
            var provider = ResourcesLibrary.TryGetBlueprint(ProviderQuickDrawGuid) as BlueprintUnitFact;
            rows["providerQuickDraw"] = new JObject
            {
                ["present"] = provider != null,
                ["sprite"] = provider == null || provider.Icon == null ? null : provider.Icon.name,
                ["keptOwnArt"] = provider == null || provider.Icon == null || !provider.Icon.name.StartsWith("KMG_Icon_", StringComparison.Ordinal),
                ["mode"] = ProductStatic("KingmakerGunslinger.QuickDraw.QuickDrawRuntime", "Mode").ToString()
            };
            var marker = ResourcesLibrary.TryGetBlueprint(HiddenSelectionMarkerGuid) as BlueprintUnitFact;
            rows["hiddenMarker"] = new JObject { ["resolved"] = marker != null, ["sprite"] = marker == null || marker.Icon == null ? null : marker.Icon.name };
        }

        private IEnumerable<object> CaptureIcon(JArray photos, string name)
        {
            string path = Path.Combine(evidenceDirectory, "dual-pistols-icons-" + name + ".png");
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup + 10f;
            while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < until) yield return null;
            photos.Add(File.Exists(path) && new FileInfo(path).Length > 0 ? Path.GetFileName(path) : "MISSING:" + Path.GetFileName(path));
        }

        private static void RevealIconRow(Transform row)
        {
            Canvas.ForceUpdateCanvases();
            var scroll = row.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null) return;
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            float distance = -scroll.content.InverseTransformPoint(row.position).y - scroll.viewport.rect.height * 0.5f;
            if (overflow > 0f) scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(distance / overflow);
        }

        private static IEnumerable<object> Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>
        /// The native level-up screen at character level 3: the general feat selection with Show All (feats), or, for a
        /// character with Amateur Gunslinger taking Gunslinger 1, the Amateur Gunslinger Trade selection (trade).
        /// </summary>
        private IEnumerable<object> IconLevelUp(JObject rows, bool trade)
        {
            var game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            var record = new JObject();
            rows[trade ? "tradeChoices" : "featList"] = record;
            var photos = new JArray();
            record["screenshots"] = photos;
            if (screen == null || screen.IsShow || screen.LevelUpController != null || string.IsNullOrEmpty(evidenceDirectory))
            {
                record["refused"] = "the character build screen is unavailable or already active";
                yield break;
            }
            game.IsPaused = true;
            UnitEntityData unit = SpawnFriendly(trade ? "IconTradeView" : "IconFeatView", Near(2f, 0f));
            var fighter = (BlueprintCharacterClass)ResourcesLibrary.TryGetBlueprint(IconFighterClass);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            unit.Descriptor.Stats.Dexterity.BaseValue = 16;
            Level(unit, fighter, null, 2);
            if (trade) unit.Descriptor.AddFact((BlueprintUnitFact)ResourcesLibrary.TryGetBlueprint("c77c65ba2b6d46588d2d8455299c88a8"));
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(unit.Descriptor.Progression,
                game.BlueprintRoot.Progression.XPTable.GetBonus(3), null);
            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            string wantedSelection = trade ? "90eac1e1ef0e462f88ef9f54e2da7550" : BasicFeatSelection;
            try
            {
                screen.HandleLevelUpStart(unit.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { record["refused"] = "native level-up screen did not open"; yield break; }
                foreach (object w in Frames(20)) yield return w;
                screen.SetClass(trade ? gunslinger : fighter);
                foreach (object w in Frames(20)) yield return w;
                record["selectionsOffered"] = new JArray(controller.State.Selections.Select(s => (s.Selection as BlueprintScriptableObject)?.name));
                var navigation = new JArray();
                record["navigation"] = navigation;
                for (int phase = 0; phase < 7 && screen.CurrentPhase != CharBPhase.Type.Abilities; phase++)
                {
                    var previous = screen.CurrentPhase;
                    if (previous == CharBPhase.Type.Skills)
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
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach (object w in Frames(18)) yield return w;
                    navigation.Add(screen.CurrentPhase.ToString());
                    if (screen.CurrentPhase == previous) break;
                }
                if (screen.CurrentPhase != CharBPhase.Type.Abilities) { record["refused"] = "the feat screen was not reached"; yield break; }
                var phaseView = screen.Abilities;
                var selector = (CharBFeatureSelector)Member(phaseView, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(phaseView, "m_CollectionSwitcher");
                var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                int index = collections.FindIndex(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == wantedSelection);
                record["selectionOnScreen"] = index >= 0;
                if (index < 0 || index >= switcher.Items.Count) { record["refused"] = "the wanted selection is not on the screen"; yield break; }
                var item = switcher.Items[index];
                if (!item.Toggle.isOn) item.Toggle.isOn = true;
                switcher.OnChangeSelectedItem(item);
                foreach (object w in Frames(24)) yield return w;
                if (!trade)
                {
                    var filter = (CharBSelectorFilter)Member(selector, "Filter");
                    var showAll = filter == null ? null : (Toggle)Member(filter, "m_ShowAllButton");
                    if (showAll != null) { showAll.isOn = true; foreach (object w in Frames(18)) yield return w; }
                    record["showAll"] = showAll != null;
                }
                string[] wanted = trade
                    ? new[] { "a7e310b7bdbe46ef88b3bcb3f1a1996a", "2508f4c369f040ba8043fe829714fc9e" }
                    : new[] { "a915aabd17714a56b410de0dff7dad42", "b53c4d4da54f42609f6fd7b54eaafc76", "c77c65ba2b6d46588d2d8455299c88a8",
                              "fb4768a7d0314e268a4ce0b3d2a1db4a", ProviderQuickDrawGuid };
                var rendered = new JArray();
                record["rows"] = rendered;
                foreach (string guid in wanted)
                {
                    var row = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(r => r != null && r.gameObject.activeInHierarchy &&
                        r.Feature != null && r.Feature.Feature != null && r.Feature.Feature.AssetGuid == guid);
                    if (row == null) { rendered.Add(new JObject { ["guid"] = guid, ["rendered"] = false }); continue; }
                    RevealIconRow(row.transform);
                    foreach (object w in Frames(12)) yield return w;
                    var image = (Image)Member(row, "m_ItemIcon");
                    rendered.Add(new JObject
                    {
                        ["guid"] = guid, ["rendered"] = true, ["name"] = row.Feature.Feature.Name,
                        ["drawnSprite"] = image != null && image.isActiveAndEnabled && image.sprite != null ? image.sprite.name : null,
                        ["drawnMatchesBlueprint"] = image != null && image.isActiveAndEnabled && image.sprite == row.Feature.Feature.Icon,
                        ["selectable"] = row.Toggle.interactable
                    });
                    foreach (object w in CaptureIcon(photos, (trade ? "trade-" : "feats-") + guid.Substring(0, 8))) yield return w;
                }
                // A feat's own description panel (the screen's tooltip for the highlighted row).
                var describe = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(r => r != null && r.gameObject.activeInHierarchy &&
                    r.Feature != null && r.Feature.Feature != null && r.Feature.Feature.AssetGuid == wanted[0]);
                if (describe != null)
                {
                    RevealIconRow(describe.transform);
                    if (!describe.Toggle.isOn) describe.Toggle.isOn = true;
                    foreach (object w in Frames(24)) yield return w;
                    foreach (object w in CaptureIcon(photos, (trade ? "trade" : "feat") + "-description")) yield return w;
                }
                if (!trade)
                {
                    // Quick Draw's own description panel (fallback or Proper Flanking 2's feat, whichever is offered): the
                    // text a player reads before choosing it, and whether the screen shows its prerequisite.
                    var quick = selector.SelectorLayerBody.SelectorItems.FirstOrDefault(r => r != null && r.gameObject.activeInHierarchy &&
                        r.Feature != null && r.Feature.Feature != null &&
                        (r.Feature.Feature.AssetGuid == "fb4768a7d0314e268a4ce0b3d2a1db4a" || r.Feature.Feature.AssetGuid == ProviderQuickDrawGuid));
                    var panel = new JObject();
                    record["quickDrawDescription"] = panel;
                    if (quick == null) panel["rendered"] = false;
                    else
                    {
                        RevealIconRow(quick.transform);
                        if (!quick.Toggle.isOn) quick.Toggle.isOn = true;
                        foreach (object w in Frames(24)) yield return w;
                        panel["rendered"] = true;
                        panel["guid"] = quick.Feature.Feature.AssetGuid;
                        panel["selectable"] = quick.Toggle.interactable;
                        // The row's own tooltip, as hovering the row shows it (the panel beside the list shows class
                        // progression, not the feat's description).
                        TooltipTrigger rowTooltip = quick.GetComponentInChildren<TooltipTrigger>(true) ?? quick.GetComponentInParent<TooltipTrigger>();
                        panel["rowTooltip"] = rowTooltip != null;
                        if (rowTooltip != null) rowTooltip.ShowTooltipManual(true);
                        else if (UnityEngine.EventSystems.EventSystem.current != null)
                            UnityEngine.EventSystems.ExecuteEvents.Execute(quick.gameObject,
                                new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current),
                                UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
                        foreach (object w in Frames(25)) yield return w;
                        var texts = new List<string>();
                        foreach (Component c in UnityEngine.Object.FindObjectsOfType<Component>())
                        {
                            if (c == null || !(c.GetType().Name == "TextMeshProUGUI" || c.GetType().Name == "Text")) continue;
                            var property = c.GetType().GetProperty("text");
                            string value = property == null ? null : property.GetValue(c, null) as string;
                            if (!string.IsNullOrEmpty(value)) texts.Add(value);
                        }
                        panel["showsDescription"] = texts.Any(t => t.Contains("Drawing any weapon is a free action"));
                        panel["matchingTexts"] = new JArray(texts.Where(t => t.Contains("Drawing any weapon") ||
                            t.IndexOf("base attack", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            t.IndexOf("prerequisite", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Take(12));
                        foreach (object w in CaptureIcon(photos, "quick-draw-description")) yield return w;
                        if (rowTooltip != null) rowTooltip.ShowTooltipManual(false);
                    }
                }
            }
            finally
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
            }
            RemoveWitness(unit);
            spawned.Remove(unit);
            observer.Units.Remove(unit);
        }

        private static object SlotFact(ActionBarSlot slot)
        {
            object content = slot == null || slot.MechanicSlot == null ? null : slot.MechanicSlot.GetContentData();
            if (content == null) return null;
            try { return Member(content, "Blueprint"); } catch (MissingMemberException) { return null; }
        }

        /// <summary>The selected main character with two pistols and Gun Twirling: the abilities palette and the Feinted buff.</summary>
        private IEnumerable<object> IconActionBar(JObject rows)
        {
            var game = Game.Instance;
            var record = new JObject();
            rows["actionBar"] = record;
            var photos = new JArray();
            record["screenshots"] = photos;
            var bar = ActionBarManager.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            var group = bar == null ? null : bar.Group.GroupElements.SingleOrDefault(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group == null || game.Player.IsInCombat || SelectionManager.Instance.GetSingleSelectedUnit() != main)
            {
                record["refused"] = "needs the selected main character out of combat and the native abilities palette";
                yield break;
            }
            game.IsPaused = true;
            var twirling = (BlueprintFeature)ResourcesLibrary.TryGetBlueprint("a915aabd17714a56b410de0dff7dad42");
            var feinted = (BlueprintBuff)ResourcesLibrary.TryGetBlueprint("24a97d57a4514e0ca559e5cedaa06670");
            var toggleBlueprint = (BlueprintActivatableAbility)ResourcesLibrary.TryGetBlueprint("26d0af4308ca4a4c9a2c95913d909d39");
            var feintBlueprint = (BlueprintScriptableObject)ResourcesLibrary.TryGetBlueprint("a2cf1686dcca4c5b925ad41622a0c63b");
            var oldPrimary = main.Body.PrimaryHand.MaybeItem;
            var oldSecondary = main.Body.SecondaryHand.MaybeItem;
            bool addedTwirling = !main.Descriptor.HasFact(twirling);
            TooltipTrigger tooltip = null;
            try
            {
                if (addedTwirling) main.Descriptor.AddFact(twirling);
                if (oldSecondary != null) main.Body.SecondaryHand.RemoveItem();
                if (oldPrimary != null) main.Body.PrimaryHand.RemoveItem();
                main.Body.PrimaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(Firearm("Pistol")));
                main.Body.SecondaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(Firearm("Pistol")));
                main.View.HandsEquipment.UpdateAll();
                foreach (object w in Frames(20)) yield return w;
                ActivatableAbility toggle = main.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>().FirstOrDefault(a => a.Blueprint == toggleBlueprint);
                record["toggleGranted"] = toggle != null;
                if (!group.ToggleState) group.OnClick();
                foreach (object w in Frames(20)) yield return w;
                var slots = group.GetComponentsInChildren<ActionBarGroupSlot>(false);
                var toggleSlot = slots.FirstOrDefault(s => SlotFact(s) == (object)toggleBlueprint);
                var feintSlot = slots.FirstOrDefault(s => SlotFact(s) == (object)feintBlueprint);
                record["paletteToggle"] = toggleSlot == null ? null : (toggleSlot.MechanicSlot.GetIcon() == null ? null : toggleSlot.MechanicSlot.GetIcon().name);
                record["paletteFeint"] = feintSlot == null ? null : (feintSlot.MechanicSlot.GetIcon() == null ? null : feintSlot.MechanicSlot.GetIcon().name);
                if (toggleSlot != null) RevealIconRow(toggleSlot.transform);
                foreach (object w in Frames(10)) yield return w;
                record["toggleOnBefore"] = toggle != null && toggle.IsOn;
                foreach (object w in CaptureIcon(photos, "palette-toggle-off")) yield return w;
                if (toggle != null)
                {
                    toggle.IsOn = true;
                    foreach (object w in Frames(20)) yield return w;
                    record["toggleOnAfter"] = toggle.IsOn;
                    foreach (object w in CaptureIcon(photos, "palette-toggle-on")) yield return w;
                }
                if (toggleSlot != null)
                {
                    try { tooltip = (TooltipTrigger)Member(toggleSlot, "Tooltip"); } catch (MissingMemberException) { tooltip = null; }
                    if (tooltip != null)
                    {
                        tooltip.ShowTooltipManual(true);
                        foreach (object w in Frames(25)) yield return w;
                        foreach (object w in CaptureIcon(photos, "toggle-tooltip")) yield return w;
                        tooltip.OnPointerExit(null);
                        tooltip = null;
                    }
                    record["toggleTooltip"] = tooltip == null ? "shown-or-absent" : "unavailable";
                }
                if (toggle != null) toggle.IsOn = false;
                if (group.ToggleState) group.OnClick();
                // The visible Feinted effect in the party portrait's buff row.
                main.Descriptor.AddBuff(feinted, main, TimeSpan.FromMinutes(1));
                foreach (object w in Frames(20)) yield return w;
                record["feintedSprite"] = feinted.Icon == null ? null : feinted.Icon.name;
                foreach (object w in CaptureIcon(photos, "feinted-buff")) yield return w;
            }
            finally
            {
                if (tooltip != null) tooltip.OnPointerExit(null);
                if (group.ToggleState) group.OnClick();
                foreach (var buff in main.Descriptor.Buffs.RawFacts.Where(b => b.Blueprint == feinted).ToArray()) main.Descriptor.RemoveFact(buff);
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem();
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem();
                if (oldPrimary != null) main.Body.PrimaryHand.InsertItem(oldPrimary);
                if (oldSecondary != null) main.Body.SecondaryHand.InsertItem(oldSecondary);
                if (addedTwirling) main.Descriptor.RemoveFact(twirling);
                main.View.HandsEquipment.UpdateAll();
            }
        }
    }
}
