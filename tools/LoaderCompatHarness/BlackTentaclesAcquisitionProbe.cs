using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;
using InventorySlot = Kingmaker.UI.ServiceWindow.ItemSlot;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>
        /// BT29 and BT30 with ordinary party members and the player's own controls: the spell chosen at level-up by a wizard,
        /// a sorcerer and a magus and cast from their books; the scroll copied, read from the inventory and from the belt, read
        /// through Use Magic Device, and refused; and the supplier's goods in a save that knew nothing of the spell.
        /// </summary>
        private IEnumerator<object> TentacleAcquisition()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            scrollRows = new JObject();
            Record["acquisition"] = scrollRows;
            scrollStarted = true;
            scrollSilenced = new List<UnitEntityData>();
            scrollCasts = new ScrollCastObserver();
            EventBus.Subscribe(scrollCasts);
            scrollCastsSubscribed = true;
            ScrollObserversLive++;
            ScrollIntakeRosters = RosterText();
            List<UnitEntityData> existing = game.State.Units.Where(unit => unit != null).Distinct().ToList();
            scrollIntakeBuffs = existing.ToDictionary(unit => unit, BuffState);
            foreach (UnitEntityData unit in existing.Where(value => value.IsBrainActive))
            {
                scrollSilenced.Add(unit);
                ScrollSilencedOutstanding++;
                unit.IsBrainActive = false;
            }
            TentacleStage stage = SavedStage();
            var scroll = (BlueprintItemEquipmentUsable)Member(Product(TentacleRuntime).GetProperty("Blueprints", Any).GetValue(null, null), "Scroll");
            tentacles.Own("fields", () =>
            {
                foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
                stage.Runtime.GetMethod("Tick", Any).Invoke(null, null);
            });
            // The fields are cast on empty ground, away from everyone.
            Record["ground"] = TentacleGround(stage.Main.Position, out stage.Centre, out stage.Away);
            Vector3 stand = stage.Centre + stage.Away * 9f, aside = Vector3.Cross(Vector3.up, stage.Away);
            BlueprintRace human = game.BlueprintRoot.Progression.CharacterRaces.First(race => race.name == "HumanRace");
            BlueprintCharacterClass wizard = ClassNamed("WizardClass"), sorcerer = ClassNamed("SorcererClass"), magus = ClassNamed("MagusClass"), rogue = ClassNamed("RogueClass"), fighter = ClassNamed("FighterClass");

            // ---- learning at level-up ----
            var learned = new JObject();
            scrollRows["levelUp"] = learned;
            Func<string, BlueprintCharacterClass, int, int, StatType, UnitEntityData> learner = (name, one, levels, at, ability) =>
            {
                UnitEntityData unit = ScrollPartyMember(name, stand, human, Gender.Female, one, Alignment.TrueNeutral, value => value.Descriptor.Stats.GetStat(ability).BaseValue = 18);
                JToken choice = null;
                ScrollLevel(unit, one, levels, (controller, level) => { if (level == at) choice = ChooseSpell(controller, one.Spellbook, 4, stage.Spell); }, null);
                Spellbook book = unit.Descriptor.DemandSpellbook(one);
                learned[name] = new JObject { ["class"] = one.name, ["level"] = levels, ["choice"] = choice, ["known"] = book.IsKnown(stage.Spell), ["spellLevel"] = book.GetSpellLevel(stage.Spell) };
                Expect(choice is JObject && (bool)choice["offeredAtThatLevel"] && (bool)choice["selected"] && (bool)learned[name]["known"] && (int)learned[name]["spellLevel"] == 4, name + " could not learn the spell at level-up");
                return unit;
            };
            UnitEntityData wizardOne = learner("Tentacle Scholar", wizard, 9, 7, StatType.Intelligence);
            UnitEntityData sorcererOne = learner("Tentacle Sorcerer", sorcerer, 8, 8, StatType.Charisma);
            UnitEntityData magusOne = learner("Tentacle Magus", magus, 10, 10, StatType.Intelligence);
            yield return GameSeconds(0.5);

            // ---- casting from the book, through the game's own target click ----
            foreach (UnitEntityData caster in new[] { wizardOne, sorcererOne, magusOne })
            {
                Spellbook book = caster.Descriptor.Spellbooks.First(value => value.IsKnown(stage.Spell));
                book.Rest();
                var row = new JObject { ["spontaneous"] = book.Blueprint.Spontaneous };
                ((JObject)learned[caster.Descriptor.CustomName])["cast"] = row;
                AbilityData data;
                if (book.Blueprint.Spontaneous) data = book.GetKnownSpells(4).First(value => ReferenceEquals(value.Blueprint, stage.Spell));
                else
                {
                    row["prepared"] = book.Memorize(book.GetKnownSpells(4).First(value => ReferenceEquals(value.Blueprint, stage.Spell)));
                    book.Rest();
                    data = book.GetMemorizedSpells(4).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell)).Spell;
                }
                int left = book.Blueprint.Spontaneous ? book.GetSpontaneousSlots(4) : book.GetMemorizedSpells(4).Count(value => value.Available && value.Spell != null);
                foreach (object wait in ClickGround(stage, caster, data, row)) yield return wait;
                row["slotsSpent"] = left - (book.Blueprint.Spontaneous ? book.GetSpontaneousSlots(4) : book.GetMemorizedSpells(4).Count(value => value.Available && value.Spell != null));
                Expect((int)row["fields"] == 1 && (int)row["casterLevel"] == caster.Descriptor.Progression.GetClassLevel(book.Blueprint.CharacterClass) && (int)row["slotsSpent"] == 1,
                    caster.CharacterName + " did not cast one field at its own level for one slot");
                foreach (object wait in ClearField(stage)) yield return wait;
            }

            // ---- the scroll: copy, inventory, belt, Use Magic Device, refusal ----
            UnitEntityData scribe = ScrollPartyMember("Tentacle Scribe", stand + aside * 1.5f, human, Gender.Male, wizard, Alignment.TrueNeutral, value => value.Descriptor.Stats.Intelligence.BaseValue = 18);
            ScrollLevel(scribe, wizard, 9, null, null);
            UnitEntityData thief = ScrollPartyMember("Tentacle Thief", stand - aside * 1.5f, human, Gender.Male, rogue, Alignment.TrueNeutral, value => value.Descriptor.Stats.Charisma.BaseValue = 18);
            ScrollLevel(thief, rogue, 10, null, StatType.SkillUseMagicDevice);
            UnitEntityData soldier = ScrollPartyMember("Tentacle Soldier", stand + aside * 3f, human, Gender.Male, fighter, Alignment.TrueNeutral, null);
            ScrollLevel(soldier, fighter, 9, null, null);
            yield return GameSeconds(0.5);
            var use = new JObject();
            scrollRows["scroll"] = use;
            foreach (object wait in ScrollFromInventory(stage, scroll, scribe, "copied", "CopyItem", use)) yield return wait;
            Spellbook scribeBook = scribe.Descriptor.DemandSpellbook(wizard);
            use["copied"]["known"] = scribeBook.IsKnown(stage.Spell);
            Expect((bool)use["copied"]["offered"] && (int)use["copied"]["scrollsSpent"] == 1 && (bool)use["copied"]["known"], "the scroll was not copied into the spellbook for one scroll");
            // The inventory's Use casts on the character whose sheet is open and cannot aim. The game offers it for every scroll and
            // answers with its error sound, at no cost, when the spell needs a spot on the ground. A native aimed scroll is the control.
            BlueprintItemEquipmentUsable aimed = ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>().Where(value => value != null && value.Type == UsableItemType.Scroll && value.Ability != null && value.Ability.CanTargetPoint &&
                !value.Ability.CanTargetSelf && ResourcesLibrary.TryGetBlueprint<BlueprintSpellList>("ba0401fdeb4062f40a7aa95b6f07fe89").Contains(value.Ability) && !value.name.StartsWith("KMG", StringComparison.Ordinal))
                .OrderBy(value => value.Ability.AssetGuid == GreaseId ? 0 : 1) /* a companion will really cast it below */.ThenBy(value => value.AssetGuid, StringComparer.Ordinal).First();
            foreach (object wait in ScrollFromInventory(stage, scroll, scribe, "wizardInventory", "UseItem", use)) yield return wait;
            foreach (object wait in ScrollFromInventory(stage, aimed, scribe, "nativeAimedInventory", "UseItem", use)) yield return wait;
            foreach (string route in new[] { "wizardInventory", "nativeAimedInventory" })
                Expect((bool)use[route]["offered"] && (int)use[route]["castsFromTheMenu"] == 0 && (int)use[route]["scrollsSpent"] == 0, route + ": an aimed scroll was cast or spent by the inventory's Use");
            foreach (object wait in ScrollFromBelt(stage, scroll, scribe, "wizardBelt", use)) yield return wait;
            Expect((bool)use["wizardBelt"]["slotClicked"] && (int)use["wizardBelt"]["fields"] == 1 && (int)use["wizardBelt"]["casterLevel"] == 7 && (int)use["wizardBelt"]["scrollsSpent"] == 1 && (int)use["wizardBelt"]["deviceRolls"] == 0, "the wizard did not read the scroll from the belt");
            foreach (object wait in ClearField(stage)) yield return wait;
            bool failed = false, passed = false;
            for (int attempt = 1; attempt <= 14 && !(failed && passed); attempt++)
            {
                string name = "thiefBelt" + attempt;
                foreach (object wait in ScrollFromBelt(stage, scroll, thief, name, use)) yield return wait;
                JObject row = (JObject)use[name];
                bool success = (int)row["fields"] == 1;
                failed |= !success;
                passed |= success;
                Expect((int)row["deviceRolls"] == 1 && (int)row["scrollsSpent"] == (success ? 1 : 0), name + ": a Use Magic Device reading must roll once, and only a success spends the scroll");
                foreach (object wait in ClearField(stage)) yield return wait;
            }
            use["deviceFailureSeen"] = failed;
            Expect(passed && failed, "the rogue's readings did not include a success and a failure");
            // With the fighter's sheet open the game gives any scroll to a companion who can read it, aimed at the fighter. This scroll
            // must do what a native one does: somebody else reads it, at that reader's own right, for one scroll.
            foreach (object wait in ScrollFromInventory(stage, aimed, soldier, "nativeForTheSoldier", "UseItem", use)) yield return wait;
            foreach (AreaEffectEntityData area in game.State.AreaEffects.All.Where(value => ReferenceEquals(value.Context.SourceAbility, aimed.Ability)).ToArray()) area.ForceEnd();
            foreach (UnitEntityData unit in game.State.Units.Where(value => value != null).ToArray())
                foreach (Kingmaker.UnitLogic.Buffs.Buff buff in unit.Buffs.Enumerable.Where(value => ReferenceEquals(value.Context.SourceAbility, aimed.Ability)).ToArray()) buff.Remove();
            yield return GameSeconds(4); // whoever slipped gets up
            foreach (object wait in ScrollFromInventory(stage, scroll, soldier, "soldierInventory", "UseItem", use)) yield return wait;
            Func<string, string> outcome = key => use[key]["nominated"] + "/" + use[key]["offered"] + "/" + use[key]["offeredToThisReader"] + "/" + use[key]["scrollsSpent"] + "/" + use[key]["castsFromTheMenu"] + "/" + use[key]["deviceRolls"];
            use["soldierInventory"]["casters"] = new JArray(stage.Fields.Select(area => (object)(area.Context.MaybeCaster == null ? null : area.Context.MaybeCaster.CharacterName)).ToArray());
            Expect(outcome("soldierInventory") == outcome("nativeForTheSoldier") && !(bool)use["soldierInventory"]["offeredToThisReader"] && use["soldierInventory"]["casters"].All(value => (string)value != soldier.CharacterName),
                "with the fighter's sheet open this scroll behaved unlike the game's own");
            foreach (object wait in ClearField(stage)) yield return wait;
            // Nobody else can act: the fighter is alone with the scroll.
            UnitEntityData[] others_ = game.Player.Party.Concat(game.Player.AllCharacters).Where(unit => !ReferenceEquals(unit, soldier)).Distinct().ToArray();
            foreach (UnitEntityData unit in others_) unit.Descriptor.State.AddCondition(UnitCondition.CantAct);
            foreach (object wait in ScrollFromInventory(stage, scroll, soldier, "soldierAlone", "UseItem", use)) yield return wait;
            foreach (UnitEntityData unit in others_) unit.Descriptor.State.RemoveCondition(UnitCondition.CantAct);
            Expect(!(bool)use["soldierAlone"]["offeredToThisReader"] && (int)use["soldierAlone"]["scrollsSpent"] == 0 && (int)use["soldierAlone"]["castsFromTheMenu"] == 0 && stage.Fields.Length == 0, "a fighter without the skill could read the scroll");
            foreach (object wait in ScrollFromBelt(stage, scroll, soldier, "soldierBelt", use)) yield return wait;
            Expect(!(bool)use["soldierBelt"]["slotClicked"] && (int)use["soldierBelt"]["fields"] == 0 && (int)use["soldierBelt"]["scrollsSpent"] == 0 && (int)use["soldierBelt"]["deviceRolls"] == 0, "a fighter without the skill could use the scroll on the belt");

            // ---- the supplier in an older save ----
            var market = new JObject();
            scrollRows["market"] = market;
            BlueprintSharedVendorTable table = ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>("5450d563aab78134196ee9a932e88671");
            UnitEntityData seller = soldier;
            ItemsCollection goods = game.Player.SharedVendorTables.GetTable(table);
            Func<int> stock = () => goods.Where(item => ReferenceEquals(item.Blueprint, scroll)).Sum(item => item.Count);
            Func<int> other = () => goods.Where(item => !ReferenceEquals(item.Blueprint, scroll)).Sum(item => item.Count);
            market["newSupplier"] = stock();
            int others = other();
            // As an older save has it: the goods were laid out before the scroll existed, and nothing remembers a delivery.
            foreach (ItemEntity item in goods.Where(value => ReferenceEquals(value.Blueprint, scroll)).ToArray()) goods.Remove(item);
            UnitPartVendor part = seller.Descriptor.Ensure<UnitPartVendor>();
            part.GetType().GetField("m_SharedInventory", Any).SetValue(part, table);
            Action visit = () => { game.Vendor.BeginTrading(seller); game.Vendor.EndTraiding(); };
            market["before"] = stock();
            visit();
            market["firstVisit"] = stock();
            visit();
            market["secondVisit"] = stock();
            foreach (ItemEntity item in goods.Where(value => ReferenceEquals(value.Blueprint, scroll)).ToArray()) goods.Remove(item);
            visit();
            market["afterTakingAllOut"] = stock();
            market["otherGoodsChanged"] = other() - others;
            Expect((int)market["newSupplier"] == 5 && (int)market["before"] == 0 && (int)market["firstVisit"] == 5 && (int)market["secondVisit"] == 5 && (int)market["afterTakingAllOut"] == 0 && (int)market["otherGoodsChanged"] == 0,
                "an older save's supplier did not get exactly one batch");
            seller.Descriptor.Remove<UnitPartVendor>();
        }

        private IEnumerable<object> ClearField(TentacleStage stage)
        {
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Until("the field's end", () => stage.Fields.Length == 0, 15);
            yield return GameSeconds(0.3);
        }

        /// <summary>Selects the spell as the action bar does and clicks the ground through the game's click handler.</summary>
        private IEnumerable<object> ClickGround(TentacleStage stage, UnitEntityData caster, AbilityData data, JObject row)
        {
            Game game = Game.Instance;
            SelectAsPlayer(caster);
            ClearCooldown(caster);
            yield return GameSeconds(0.2);
            game.SelectedAbilityHandler.SetAbility(data);
            row["clicked"] = game.SelectedAbilityHandler.OnClick(null, stage.Centre, 0);
            foreach (object wait in AwaitField(stage, caster, row)) yield return wait;
        }

        private IEnumerable<object> AwaitField(TentacleStage stage, UnitEntityData caster, JObject row)
        {
            float started = Time.realtimeSinceStartup;
            yield return Until("the cast of " + caster.CharacterName, () => stage.Fields.Length > 0 && (int)TentacleTrace.Read(stage.State(stage.Fields[0]), "Round") >= 0 ||
                Time.realtimeSinceStartup > started + 2f && caster.Commands.Empty, 30);
            yield return GameSeconds(0.3);
            row["fields"] = stage.Fields.Length;
            if (stage.Fields.Length == 1) row["casterLevel"] = (int)TentacleTrace.Read(stage.State(stage.Fields[0]), "CasterLevel");
            Game.Instance.ClickEventsController.ClearPointerMode();
        }

        private IEnumerable<object> ScrollFromInventory(TentacleStage stage, BlueprintItemEquipmentUsable scroll, UnitEntityData reader, string name, string entry, JObject rows, ItemEntity kept = null)
        {
            var row = new JObject { ["reader"] = reader.CharacterName };
            rows[name] = row;
            ClearCooldown(reader);
            ItemEntity item = kept ?? NewScroll(scroll);
            foreach (object wait in OpenInventoryFor(reader, row)) yield return wait;
            InventorySlot slot = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the scroll's stash slot", () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
            row["tooltip"] = TooltipSentence(item);
            UnitEntityData best = item.GetBestAvailableUser();
            row["nominated"] = best == null ? null : best.CharacterName;
            int held = Held(scroll), casts = scrollCasts.Casts.Count;
            string wanted = MenuEntryText(slot, entry);
            List<MenuButton> buttons = null;
            foreach (object wait in RightClickStashSlot(slot, row, opened => buttons = opened, item)) yield return wait;
            MenuButton button = wanted == null || buttons == null ? null : buttons.FirstOrDefault(value => value.Text == wanted);
            bool offered = button != null && button.Button.IsInteractable();
            row["offered"] = offered;
            row["offeredToThisReader"] = offered && ReferenceEquals(best, reader);
            // Whatever the menu offers is pressed, also by a reader who should get nowhere with it.
            if (offered) PointerClick(button.Button.gameObject);
            else CloseStashMenu();
            for (int frame = 0; frame < 6; frame++) yield return null;
            CloseServiceWindow();
            yield return GameSeconds(0.4);
            row["scrollsSpent"] = held - Held(scroll);
            // Only readings of this scroll: somebody else's charge is a cast to the engine as well.
            JToken[] read = scrollCasts.Casts.Skip(casts).Where(value => (string)value["sourceItem"] == scroll.name).ToArray();
            row["castsFromTheMenu"] = read.Length;
            row["deviceRolls"] = read.Count(value => (bool)value["useMagicDeviceRolled"]);
        }

        private IEnumerable<object> ScrollFromBelt(TentacleStage stage, BlueprintItemEquipmentUsable scroll, UnitEntityData reader, string name, JObject rows, ItemEntityUsable kept = null)
        {
            var row = new JObject { ["reader"] = reader.CharacterName };
            rows[name] = row;
            SelectAsPlayer(reader);
            ClearCooldown(reader);
            yield return GameSeconds(0.4);
            var item = kept ?? (ItemEntityUsable)NewScroll(scroll);
            UsableSlot quick = kept == null ? reader.Body.QuickSlots.First(slot => !slot.HasItem) : reader.Body.QuickSlots.First(slot => slot.HasItem && ReferenceEquals(slot.Item, kept));
            if (kept == null) quick.InsertItem(item);
            yield return GameSeconds(0.4);
            int held = Held(scroll), casts = scrollCasts.Casts.Count;
            ActionBarGroupSlot bar = null;
            foreach (object wait in QuickItemsSlot(reader, item, row, slot => bar = slot)) yield return wait;
            Game.Instance.ClickEventsController.ClearPointerMode();
            row["slotClicked"] = bar != null && bar.MechanicSlot.IsPossibleActive && PointerClick(bar.Button.gameObject);
            row["aiming"] = Game.Instance.SelectedAbilityHandler.Ability != null;
            row["clicked"] = Game.Instance.SelectedAbilityHandler.OnClick(null, stage.Centre, 0);
            foreach (object wait in AwaitField(stage, reader, row)) yield return wait;
            row["casters"] = new JArray(stage.Fields.Select(area => (object)(area.Context.MaybeCaster == null ? null : area.Context.MaybeCaster.CharacterName)).ToArray());
            Expect(row["casters"].All(value => (string)value == reader.CharacterName), name + ": somebody else cast the scroll");
            row["scrollsSpent"] = held - Held(scroll);
            JToken[] seen = scrollCasts.Casts.Skip(casts).ToArray();
            row["deviceRolls"] = seen.Count(value => (bool)value["useMagicDeviceRolled"]);
            row["device"] = seen.Select(value => value["useMagicDevice"]).FirstOrDefault(value => value != null && value.Type == JTokenType.Object);
            if (kept == null && quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem();
            yield return GameSeconds(0.2);
        }
    }
}
