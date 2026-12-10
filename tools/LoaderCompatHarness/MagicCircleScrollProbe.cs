using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Common;
using Kingmaker.UI.Context;
using Kingmaker.UI.Group;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;
using InventorySlot = Kingmaker.UI.ServiceWindow.ItemSlot;
using InventoryWindow = Kingmaker.UI.ServiceWindow.Inventory;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// A player's report: a level-5 wizard whose book shows the grouped "Magic Circle against Alignment" cannot read a
    /// Scroll of Magic Circle against Evil ("Can't be used by this character") from the shared inventory or her belt.
    ///
    /// The script plays that case with ordinary party members (the engine's persistent-party unit, a character-creation
    /// doll, the level-up controller with real spell and skill choices; nobody is a cheater and nobody is handed a child
    /// spell) and with the desktop controls the player used:
    /// <list type="bullet">
    /// <item>the inventory tooltip sentence (UIUtilityTexts.GetCanDoText for the inventory's current character);</item>
    /// <item>the stash slot's right-click menu: its "Use" entry's own visibility and interactability conditions and its
    /// own click callback (the entry the prefab binds to ItemSlot.UseItem);</item>
    /// <item>the belt: the scroll in the reader's quick slot, the quick-slot action-bar slot's click, and the click on
    /// the target with the selected ability (Game.SelectedAbilityHandler), with time running.</item>
    /// </list>
    /// Readers: a wizard who learned only the grouped spell at level 5 and has no Use Magic Device ranks; a rogue with
    /// ordinary Use Magic Device ranks and no spellbook (every roll is recorded; a failed roll keeps the scroll and is
    /// retried); a fighter with neither, the negative control; and, when Call of the Wild is loaded, an Oracle. A native
    /// scroll from the wizard list is read by the same wizard on the same targets as the control. Each successful
    /// activation must put that scroll's named circle on the intended bearer at caster level 5 for 50 minutes, spend
    /// exactly one scroll and leave every spell slot as it was. Every case states what it must show; anything else is a
    /// finding and fails the session.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string OracleClassGuid = "32c02466b2364c8a906e6e4761175099";
        private const int ScrollUmdAttemptLimit = 14;

        private sealed class ScrollCircle
        {
            internal string Alignment;
            internal BlueprintAbility Spell, Delivery;
            internal BlueprintBuff Carrier;
            internal BlueprintItemEquipmentUsable Scroll;
        }

        /// <summary>Every cast rule the game resolves while the script runs: who cast what from which item, and the Use Magic Device check if one was rolled.</summary>
        private sealed class ScrollCastObserver : IGlobalRulebookHandler<RuleCastSpell>
        {
            public readonly JArray Casts = new JArray();

            public void OnEventAboutToTrigger(RuleCastSpell evt) { }

            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                RuleSkillCheck check = evt.UseMagicDeviceCheck;
                Casts.Add(new JObject
                {
                    ["initiator"] = evt.Initiator == null ? null : evt.Initiator.CharacterName,
                    ["ability"] = evt.Spell.Blueprint.name,
                    ["abilityGuid"] = evt.Spell.Blueprint.AssetGuid,
                    ["sourceItem"] = evt.Spell.SourceItem == null ? null : evt.Spell.SourceItem.Blueprint.name,
                    ["deliveryOf"] = evt.Spell.StickyTouch == null ? null : evt.Spell.StickyTouch.Blueprint.name,
                    ["target"] = evt.SpellTarget == null || evt.SpellTarget.Unit == null ? null : evt.SpellTarget.Unit.CharacterName,
                    ["forced"] = evt.Context != null && evt.Context.IsForced,
                    ["useMagicDeviceRolled"] = check != null,
                    ["useMagicDevice"] = check == null ? null : new JObject
                    {
                        ["d20"] = (int)check.D20, ["skill"] = check.StatValue, ["bonus"] = check.Bonus.ModifiedValue,
                        ["total"] = check.BaseRollResult, ["dc"] = check.DC, ["passed"] = check.IsPassed
                    },
                    ["success"] = evt.Success,
                    ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2)
                });
            }
        }

        private readonly List<UnitEntityData> scrollParty = new List<UnitEntityData>();
        private readonly List<ItemEntity> scrollItems = new List<ItemEntity>();
        private ScrollCastObserver scrollCasts;

        private IEnumerator<object> MagicCircleScroll()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["magicCircleScroll"] = rows;
            var silenced = SilenceOthers();
            scrollCasts = new ScrollCastObserver();
            EventBus.Subscribe(scrollCasts);
            try
            {
                foreach (object w in Round2Step("magicCircleScroll", rows, () => MagicCircleScrollCases(rows))) yield return w;
                if (rows["magicCircleScrollFault"] != null) findings.Add("magic circle scroll: the cases faulted before they finished");
            }
            finally
            {
                rows["castRules"] = scrollCasts.Casts;
                EventBus.Unsubscribe(scrollCasts);
                rows["cleanup"] = MagicCircleScrollCleanup();
                Restore(silenced);
            }
        }

        private JObject MagicCircleScrollCleanup()
        {
            var report = new JObject();
            var faults = new JArray();
            report["faults"] = faults;
            Action<string, Action> attempt = (name, action) =>
            {
                try { action(); }
                catch (Exception exception) { faults.Add(name + ": " + exception.GetType().Name + ": " + exception.Message); }
            };
            attempt("pointer mode", () => Game.Instance.ClickEventsController.ClearPointerMode());
            attempt("inventory window", CloseServiceWindow);
            foreach (UnitEntityData unit in scrollParty)
            {
                UnitEntityData member = unit;
                attempt("commands of " + member.CharacterName, () => member.Commands.InterruptAll(true));
                attempt("belt of " + member.CharacterName, () =>
                {
                    foreach (UsableSlot slot in member.Body.QuickSlots)
                        if (slot.HasItem) slot.RemoveItem();
                });
                attempt("party membership of " + member.CharacterName, () =>
                {
                    if (Game.Instance.Player.PartyCharacters.Any(r => r.Value == member)) Game.Instance.Player.RemoveCompanion(member, false);
                });
            }

            foreach (ItemEntity item in scrollItems)
            {
                ItemEntity owned = item;
                attempt("item " + owned.Blueprint.name, () =>
                {
                    if (owned.Collection != null) owned.Collection.Remove(owned);
                });
            }

            attempt("selection", () =>
            {
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                if (main != null && main.View != null) Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
            });
            report["partyAfter"] = new JArray(Game.Instance.Player.Party.Select(u => (object)u.CharacterName).ToArray());
            report["remainingProbeItems"] = scrollItems.Count(item => item.Collection != null);
            if (faults.Count != 0) findings.Add("magic circle scroll: cleanup reported " + faults.Count + " fault(s)");
            scrollParty.Clear();
            scrollItems.Clear();
            return report;
        }

        private static void CloseServiceWindow()
        {
            var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
            if (tabs != null && tabs.IsShow) tabs.ToggleShow();
        }

        // ---- the cases ----

        private IEnumerable<object> MagicCircleScrollCases(JObject rows)
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            object publication = ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "MagicCirclePublication");
            var sets = ProductStatic("KingmakerGunslinger.Bootstrap.BlueprintBootstrap", "MagicCircles") as Array;
            var family = ProductStatic("KingmakerGunslinger.Blueprints.MagicCircleBlueprints", "Family") as BlueprintAbility;
            rows["environment"] = new JObject
            {
                ["area"] = game.CurrentlyLoadedArea == null ? null : game.CurrentlyLoadedArea.name,
                ["areaGuid"] = game.CurrentlyLoadedArea == null ? null : game.CurrentlyLoadedArea.AssetGuid,
                ["isCapital"] = game.CurrentlyLoadedArea != null && game.CurrentlyLoadedArea.IsCapital,
                ["partyInCombat"] = game.Player.IsInCombat,
                ["gameMode"] = game.CurrentMode.ToString(),
                ["serviceCaster"] = game.State.LoadedAreaState.ServiceCaster.Value == null ? null : game.State.LoadedAreaState.ServiceCaster.Value.CharacterName,
                ["magicCirclePublicationLive"] = publication != null,
                ["magicCircleSets"] = sets == null ? 0 : sets.Length,
                ["familyGuid"] = family == null ? null : family.AssetGuid,
                ["partyAtStart"] = new JArray(game.Player.Party.Select(u => (object)u.CharacterName).ToArray())
            };
            if (MagicCircleConditions.Registered.Count != 0) rows["foreignNamedAbilities"] = MagicCircleConditions.Registered.DeepClone();
            if (sets == null || sets.Length != 4 || family == null)
            {
                findings.Add("magic circle scroll: the product registered no Magic Circle family (four circles and the grouped spell are needed)");
                yield break;
            }

            var circles = new Dictionary<string, ScrollCircle>(StringComparer.Ordinal);
            foreach (object set in sets)
            {
                var circle = new ScrollCircle
                {
                    Alignment = (string)Member(set, "Alignment"), Spell = (BlueprintAbility)Member(set, "Spell"),
                    Delivery = (BlueprintAbility)Member(set, "Delivery"), Carrier = (BlueprintBuff)Member(set, "Carrier"),
                    Scroll = (BlueprintItemEquipmentUsable)Member(set, "Scroll")
                };
                circles[circle.Alignment] = circle;
            }

            rows["scrolls"] = new JArray(circles.Values.Select(c => (object)new JObject
            {
                ["alignment"] = c.Alignment, ["scroll"] = c.Scroll.AssetGuid, ["scrollName"] = c.Scroll.Name, ["type"] = c.Scroll.Type.ToString(),
                ["itemAbility"] = c.Scroll.Ability == null ? null : c.Scroll.Ability.name, ["itemAbilityGuid"] = c.Scroll.Ability == null ? null : c.Scroll.Ability.AssetGuid,
                ["itemAbilityParent"] = c.Scroll.Ability == null || c.Scroll.Ability.Parent == null ? null : c.Scroll.Ability.Parent.name,
                ["delivery"] = c.Delivery.name, ["casterLevel"] = c.Scroll.CasterLevel, ["spellLevel"] = c.Scroll.SpellLevel,
                ["charges"] = c.Scroll.Charges, ["spendCharges"] = c.Scroll.SpendCharges
            }).ToArray());

            BlueprintCharacterClass wizardClass = ClassNamed("WizardClass"), rogueClass = ClassNamed("RogueClass"), fighterClass = ClassNamed("FighterClass");
            string expectation;
            if (ids.TryGetValue("expect", out expectation) && expectation == "guarded")
            {
                // A competing class-list spell is installed: the product must stand aside, and only that is checked.
                rows["guarded"] = GuardedByCompetingSpell(publication != null, wizardClass.Spellbook.SpellList, circles["Evil"]);
                yield break;
            }

            var oracleClass = ResourcesLibrary.TryGetBlueprint(OracleClassGuid) as BlueprintCharacterClass;
            var human = game.BlueprintRoot.Progression.CharacterRaces.First(r => r != null && r.name == "HumanRace");
            rows["mainCharacter"] = ReaderFacts(main, circles["Evil"]);

            // ---- the fighter: on no list, no Use Magic Device ranks ----
            UnitEntityData fighter = ScrollPartyMember("Scroll Fighter", Near(2.0f, 0f), human, Gender.Male, fighterClass, Alignment.TrueNeutral, null);
            ScrollLevel(fighter, fighterClass, 5, null, null);
            rows["fighter"] = ReaderFacts(fighter, circles["Evil"]);
            yield return GameSeconds(0.5);
            bool mainQualifies = ScrollQualifies(main, circles["Evil"].Scroll);
            var negative = new JObject { ["partyHasAnotherQualifiedReader"] = mainQualifies };
            rows["negativeControl"] = negative;
            foreach (object w in InventoryUse(negative, "inventory", fighter, circles["Evil"], mainQualifies ? "native-other-reader" : "refused", fighter)) yield return w;
            foreach (object w in BeltUse(negative, "belt", fighter, fighter, circles["Evil"], "refused")) yield return w;

            // ---- the rogue: no spellbook, ordinary Use Magic Device ranks ----
            UnitEntityData rogue = ScrollPartyMember("Scroll Rogue", Near(-2.0f, 0f), human, Gender.Female, rogueClass, Alignment.ChaoticNeutral, u => u.Stats.Charisma.BaseValue = 16);
            ScrollLevel(rogue, rogueClass, 5, null, StatType.SkillUseMagicDevice);
            rows["rogue"] = ReaderFacts(rogue, circles["Evil"]);
            yield return GameSeconds(0.5);
            var trained = new JObject();
            rows["trainedRogue"] = trained;
            foreach (object w in InventoryUse(trained, "inventoryLaw", rogue, circles["Law"], "umd", rogue)) yield return w;
            foreach (object w in BeltUse(trained, "beltEvil", rogue, fighter, circles["Evil"], "umd")) yield return w;

            // ---- the wizard of the report ----
            var chosen = new JObject();
            UnitEntityData wizard = ScrollPartyMember("Scroll Wizard", Near(0f, 2.0f), human, Gender.Female, wizardClass, Alignment.NeutralGood, u => u.Stats.Intelligence.BaseValue = 25);
            ScrollLevel(wizard, wizardClass, 5, (controller, level) =>
            {
                if (level == 5) chosen["familyChosenAtLevel5"] = ChooseSpell(controller, wizardClass.Spellbook, 3, family);
            }, null);
            Spellbook book = wizard.Descriptor.Spellbooks.FirstOrDefault(b => ReferenceEquals(b.Blueprint, wizardClass.Spellbook));
            JObject wizardFacts = ReaderFacts(wizard, circles["Evil"]);
            rows["wizard"] = wizardFacts;
            wizardFacts["levelUp"] = chosen;
            wizardFacts["knowsGroupedSpell"] = book != null && book.IsKnown(family);
            wizardFacts["knowsAnAlignmentChild"] = book != null && circles.Values.Any(c => book.IsKnown(c.Spell));
            wizardFacts["knownThirdLevel"] = book == null ? null : new JArray(book.GetKnownSpells(3).Select(s => (object)s.Blueprint.name).ToArray());
            if (book == null || !book.IsKnown(family) || circles.Values.Any(c => book.IsKnown(c.Spell)))
                findings.Add("magic circle scroll: the wizard did not learn exactly the grouped spell through her level-5 choice");
            if (book != null && !book.IsKnown(family))
            {
                // The report's wizard already has the grouped spell in her book. Where this session's level-up could not
                // offer it, the book entry is written directly: it stands for a spell learned in an earlier session, and
                // the finding above already fails the session.
                book.AddKnown(3, family);
                wizardFacts["groupedSpellWrittenAsLearnedEarlier"] = book.IsKnown(family);
            }

            if (wizard.Stats.SkillUseMagicDevice.BaseValue != 0) findings.Add("magic circle scroll: the wizard has Use Magic Device ranks");
            yield return GameSeconds(0.5);

            var reported = new JObject();
            rows["wizardCases"] = reported;
            if (book != null && book.IsKnown(family))
                foreach (object w in PreparedCast(reported, wizard, book, family, circles["Evil"], fighter)) yield return w;
            BlueprintItemEquipmentUsable native = NativeControlScroll(wizardClass.Spellbook.SpellList);
            reported["nativeControlScroll"] = native == null ? null : new JObject
            {
                ["scroll"] = native.AssetGuid, ["name"] = native.Name, ["ability"] = native.Ability.name,
                ["spellLevel"] = native.SpellLevel, ["casterLevel"] = native.CasterLevel
            };
            if (native == null) findings.Add("magic circle scroll: no native wizard-list touch scroll was found for the control");
            else
            {
                foreach (object w in NativeInventoryUse(reported, "nativeInventory", wizard, native)) yield return w;
                foreach (object w in NativeBeltUse(reported, "nativeBelt", wizard, fighter, native)) yield return w;
            }

            foreach (object w in InventoryUse(reported, "inventoryEvil", wizard, circles["Evil"], "list", wizard)) yield return w;
            foreach (object w in BeltUse(reported, "beltEvil", wizard, fighter, circles["Evil"], "list")) yield return w;
            foreach (object w in InventoryUse(reported, "inventoryGood", wizard, circles["Good"], "list", wizard)) yield return w;
            foreach (object w in BeltUse(reported, "beltLaw", wizard, fighter, circles["Law"], "list")) yield return w;
            foreach (object w in InventoryUse(reported, "inventoryChaos", wizard, circles["Chaos"], "list", wizard)) yield return w;

            // ---- a second wizard copies the scroll into her book: one grouped spell, never an alignment child ----
            UnitEntityData scribe = ScrollPartyMember("Scroll Scribe", Near(2.0f, 2.0f), human, Gender.Female, wizardClass, Alignment.TrueNeutral, u => u.Stats.Intelligence.BaseValue = 18);
            ScrollLevel(scribe, wizardClass, 5, null, null);
            yield return GameSeconds(0.5);
            var scribing = new JObject();
            rows["scribing"] = scribing;
            foreach (object w in CopyToSpellbook(scribing, scribe, wizardClass.Spellbook, family, circles)) yield return w;

            // ---- a paladin: the restricted list offers Evil and Chaos only ----
            BlueprintCharacterClass paladinClass = ClassNamed("PaladinClass");
            UnitEntityData paladin = ScrollPartyMember("Scroll Paladin", Near(-2.0f, 2.0f), human, Gender.Male, paladinClass, Alignment.LawfulGood, u => u.Stats.Charisma.BaseValue = 14);
            ScrollLevel(paladin, paladinClass, 5, null, null);
            rows["paladin"] = ReaderFacts(paladin, circles["Good"]);
            yield return GameSeconds(0.5);
            var restricted = new JObject();
            rows["paladinCases"] = restricted;
            foreach (object w in TooltipSentences(restricted, paladin, circles, new Dictionary<string, string>
                { { "Evil", "can be used" }, { "Chaos", "can be used" }, { "Good", "cannot be used" }, { "Law", "cannot be used" } })) yield return w;
            foreach (object w in InventoryUse(restricted, "inventoryChaos", paladin, circles["Chaos"], "list", paladin)) yield return w;
            foreach (object w in BeltUse(restricted, "beltGood", paladin, fighter, circles["Good"], "refused")) yield return w;

            // ---- the Oracle (Call of the Wild), through its own class list ----
            if (oracleClass == null) rows["oracle"] = "Call of the Wild's Oracle class is not loaded in this session";
            else
            {
                UnitEntityData oracle = ScrollPartyMember("Scroll Oracle", Near(0f, -2.0f), human, Gender.Male, oracleClass, Alignment.NeutralGood, u => u.Stats.Charisma.BaseValue = 18);
                ScrollLevel(oracle, oracleClass, 5, null, null);
                rows["oracle"] = ReaderFacts(oracle, circles["Evil"]);
                yield return GameSeconds(0.5);
                var oracleCases = new JObject();
                rows["oracleCases"] = oracleCases;
                foreach (object w in InventoryUse(oracleCases, "inventoryEvil", oracle, circles["Evil"], "list", oracle)) yield return w;
                foreach (object w in BeltUse(oracleCases, "beltChaos", oracle, fighter, circles["Chaos"], "list")) yield return w;
            }
        }

        /// <summary>With another mod's Magic Circle offered on a class list that carries ours, the product withdraws its own.</summary>
        private JObject GuardedByCompetingSpell(bool publicationLive, BlueprintSpellList wizardList, ScrollCircle circle)
        {
            var families = (BlueprintAbility[])ProductStatic("KingmakerGunslinger.Blueprints.MagicCircleBlueprints", "Families");
            int listsHoldingOurs = ResourcesLibrary.GetBlueprints<BlueprintSpellList>().Count(list => list.SpellsByLevel != null &&
                list.SpellsByLevel.Any(level => level != null && level.Spells != null && level.Spells.Any(spell => families.Any(f => ReferenceEquals(f, spell)))));
            var foreign = ResourcesLibrary.TryGetBlueprint(MagicCircleConditions.ClassListSpellGuid) as BlueprintAbility;
            bool foreignListed = foreign != null && wizardList.SpellsByLevel.Any(level => level != null && level.SpellLevel == 3 && level.Spells.Contains(foreign));
            bool scrollOnList = circle.Scroll.Ability.IsInSpellList(wizardList);
            if (publicationLive) findings.Add("magic circle scroll: the product kept its Magic Circle published beside a competing class-list spell");
            if (listsHoldingOurs != 0) findings.Add("magic circle scroll: " + listsHoldingOurs + " spell list(s) still carry the product's grouped spell beside a competing class-list spell");
            if (!foreignListed) findings.Add("magic circle scroll: the competing spell is not on the Wizard list (the condition did not apply)");
            if (scrollOnList) findings.Add("magic circle scroll: the product's scroll spell still counts as on the Wizard list beside a competing class-list spell");
            return new JObject
            {
                ["publicationLive"] = publicationLive, ["spellListsCarryingOurGroupedSpell"] = listsHoldingOurs,
                ["competingSpellOnWizardList"] = foreignListed, ["scrollSpellCountsAsOnWizardList"] = scrollOnList
            };
        }

        // ---- characters ----

        private static BlueprintCharacterClass ClassNamed(string name)
        {
            BlueprintCharacterClass found = Game.Instance.BlueprintRoot.Progression.CharacterClasses.FirstOrDefault(c => c != null && c.name == name);
            if (found == null) throw new InvalidOperationException("the game has no class named " + name);
            return found;
        }

        /// <summary>
        /// A party member made the way the engine makes a player's own character: the persistent-party unit of the default
        /// player blueprint, a character-creation doll, the native view, then Player.AddCompanion. Not a cheater.
        /// </summary>
        private UnitEntityData ScrollPartyMember(string name, Vector3 position, BlueprintRace race, Gender gender, BlueprintCharacterClass dollClass,
            Alignment alignment, Action<UnitEntityData> abilityScores)
        {
            var preset = race.Presets == null || race.Presets.Length == 0 ? null : race.Presets[0];
            if (preset == null) throw new InvalidOperationException("no visual preset for " + race.name);
            var state = new DollState();
            state.SetGender(gender);
            state.SetRace(race);
            state.SetRacePreset(preset);
            state.SetClass(dollClass);
            if (state.GetSkinRamps().Count > 0) state.SetSkinColor(0);
            if (state.GetHairRamps().Count > 0) state.SetHairColor(0);
            if (state.GetHornsRamps().Count > 0) state.SetHornsColor(0);
            MethodInfo add = typeof(Game).GetMethod("AddUnitToPersistentSate", BindingFlags.Instance | BindingFlags.NonPublic);
            var unit = (UnitEntityData)add.Invoke(Game.Instance, new object[] { Game.Instance.BlueprintRoot.DefaultPlayerCharacter });
            unit.Descriptor.Doll = state.CreateData();
            unit.Descriptor.CustomGender = gender;
            unit.Descriptor.CustomName = name;
            unit.Descriptor.Progression.SetRace(race);
            unit.Descriptor.State.Size = race.Size;
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.Descriptor.Alignment.Set(alignment);
            unit.AttachToViewOnLoad(null);
            Game.Instance.Player.AddCompanion(unit);
            unit.IsInGame = true;
            unit.Position = position;
            if (unit.View == null) throw new InvalidOperationException("the party member has no view (" + name + ")");
            if (unit.Blueprint.IsCheater) throw new InvalidOperationException("the default player blueprint is a cheater");
            spawned.Add(unit);
            scrollParty.Add(unit);
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            if (abilityScores != null) abilityScores(unit);
            return unit;
        }

        /// <summary>Ordinary levels through the level-up controller, with its spellbook and skill-point steps and the choices the case names.</summary>
        private static void ScrollLevel(UnitEntityData unit, BlueprintCharacterClass characterClass, int levels, Action<LevelUpController, int> choose, StatType? skill)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            if (apply == null) throw new MissingMethodException("LevelUpController.ApplyLevelup");
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                    level == 1 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name + " at level " + level);
                    if (skill.HasValue && !controller.SpendSkillPoint(skill.Value))
                        throw new InvalidOperationException("the level-up controller refused a rank in " + skill.Value + " at level " + level);
                    if (choose != null) choose(controller, level);
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally
                {
                    controller.Cancel();
                }

                int reached = unit.Descriptor.Progression.GetClassLevel(characterClass);
                if (reached != level) throw new InvalidOperationException("levelling reached " + reached + " after requested level " + level);
            }
        }

        /// <summary>The level-up screen's own spell choice: the first free slot (ordinary, then extra) of that spell level takes the spell.</summary>
        private static JToken ChooseSpell(LevelUpController controller, BlueprintSpellbook spellbook, int spellLevel, BlueprintAbility spell)
        {
            foreach (var selection in controller.State.SpellSelections.ToArray())
            {
                if (!ReferenceEquals(selection.Spellbook, spellbook)) continue;
                bool listed = selection.SpellList.GetSpells(spellLevel).Contains(spell);
                BlueprintAbility[] normal = spellLevel < selection.LevelCount.Length && selection.LevelCount[spellLevel] != null
                    ? selection.LevelCount[spellLevel].SpellSelections : new BlueprintAbility[0];
                int index = Array.FindIndex(normal, value => value == null);
                bool extra = false;
                if (index < 0 && selection.ExtraSelected != null && spellLevel <= selection.ExtraMaxLevel)
                {
                    index = Array.FindIndex(selection.ExtraSelected, value => value == null);
                    extra = index >= 0;
                }

                // The level-up screen only shows what the list offers; the controller itself would accept any spell.
                bool selected = listed && index >= 0 && controller.SelectSpell(selection.Spellbook, selection.SpellList, spellLevel, spell, index);
                return new JObject
                {
                    ["list"] = selection.SpellList.name, ["listGuid"] = selection.SpellList.AssetGuid, ["offeredAtThatLevel"] = listed,
                    ["slot"] = index, ["allowance"] = extra ? "any level" : "that level", ["selected"] = selected
                };
            }

            return "the level-up offered no spell choice for " + spellbook.name;
        }

        private static bool ScrollQualifies(UnitEntityData unit, BlueprintItemEquipmentUsable scroll)
        {
            return !scroll.IsUnitNeedUMDForUse(unit.Descriptor) || unit.Descriptor.HasUMDSkill;
        }

        /// <summary>What the game holds about a reader, and each identity the scroll's checks consult for that reader.</summary>
        private static JObject ReaderFacts(UnitEntityData unit, ScrollCircle circle)
        {
            var lists = new JArray();
            foreach (ClassData data in unit.Descriptor.Progression.Classes)
            {
                BlueprintSpellList list = data.Spellbook == null ? null : data.Spellbook.SpellList;
                lists.Add(new JObject
                {
                    ["class"] = data.CharacterClass.name, ["level"] = data.Level, ["book"] = data.Spellbook == null ? null : data.Spellbook.name,
                    ["list"] = list == null ? null : list.name, ["listGuid"] = list == null ? null : list.AssetGuid,
                    ["thirdLevelHoldsGroupedOrChild"] = list == null ? null : new JArray(list.SpellsByLevel.Where(l => l != null && l.SpellLevel == 3)
                        .SelectMany(l => l.Spells).Where(s => s != null && (ReferenceEquals(s, circle.Spell) || ReferenceEquals(s, circle.Spell.Parent) || s.HasVariant(circle.Spell)))
                        .Select(s => (object)s.name).ToArray()),
                    ["itemAbilityInThatList"] = list == null ? (JToken)null : circle.Scroll.Ability.IsInSpellList(list),
                    ["deliveryInThatList"] = list == null ? (JToken)null : circle.Delivery.IsInSpellList(list)
                });
            }

            return new JObject
            {
                ["name"] = unit.CharacterName, ["cheater"] = unit.Blueprint.IsCheater, ["alignment"] = unit.Descriptor.Alignment.Value.ToString(),
                ["intelligence"] = unit.Stats.Intelligence.ModifiedValue, ["charisma"] = unit.Stats.Charisma.ModifiedValue,
                ["useMagicDeviceRanks"] = unit.Stats.SkillUseMagicDevice.BaseValue, ["useMagicDeviceTotal"] = unit.Stats.SkillUseMagicDevice.ModifiedValue,
                ["hasUseMagicDeviceSkill"] = unit.Descriptor.HasUMDSkill, ["classes"] = lists,
                ["itemAbilityInSpellListOfUnit"] = circle.Scroll.Ability.IsInSpellListOfUnit(unit.Descriptor),
                ["itemInSpellListOfUnit"] = UIUtilityItem.IsItemAbilityInSpellListOfUnit(circle.Scroll, unit.Descriptor),
                ["needsUseMagicDevice"] = circle.Scroll.IsUnitNeedUMDForUse(unit.Descriptor),
                ["canAct"] = unit.Descriptor.State.CanAct, ["conscious"] = unit.Descriptor.State.IsConscious
            };
        }

        private static void ClearCooldown(UnitEntityData unit)
        {
            unit.CombatState.Cooldown.StandardAction = 0f;
            unit.CombatState.Cooldown.MoveAction = 0f;
            unit.CombatState.Cooldown.SwiftAction = 0f;
        }

        private static string SlotFingerprint(UnitEntityData unit)
        {
            var parts = new List<string>();
            foreach (Spellbook book in unit.Descriptor.Spellbooks)
                for (int level = 0; level <= book.MaxSpellLevel; level++)
                {
                    int ready = book.GetMemorizedSpells(level).Count(slot => slot.Available && slot.Spell != null);
                    parts.Add(book.Blueprint.name + ":" + level + "=" + ready + "/" + book.GetSpontaneousSlots(level));
                }
            return string.Join(",", parts.ToArray());
        }

        // ---- items ----

        private ItemEntity NewScroll(BlueprintItemEquipmentUsable blueprint)
        {
            ItemEntity item = new ItemEntityUsable(blueprint);
            item.Identify();
            Game.Instance.Player.Inventory.Add(item, true);
            scrollItems.Add(item);
            return item;
        }

        private static int Held(BlueprintItemEquipmentUsable blueprint)
        {
            return Game.Instance.Player.Inventory.Where(item => ReferenceEquals(item.Blueprint, blueprint)).Sum(item => item.Count);
        }

        /// <summary>A native scroll of a wizard-list touch spell without variants, cast on a friend: the same reader and target read it as the control.</summary>
        private static BlueprintItemEquipmentUsable NativeControlScroll(BlueprintSpellList wizardList)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>()
                .Where(item => item != null && item.Type == UsableItemType.Scroll && item.Ability != null && item.SpendCharges && item.Charges == 1 &&
                    !item.name.StartsWith("KMG", StringComparison.Ordinal) && item.Ability.Range == AbilityRange.Touch && item.Ability.CanTargetFriends &&
                    !item.Ability.HasVariants && item.Ability.Parent == null && item.Ability.IsInSpellList(wizardList) &&
                    item.Ability.EffectOnAlly == AbilityEffectOnUnit.Helpful)
                .OrderBy(item => item.Ability.GetComponent<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch>() != null ? 0 : 1)
                .ThenBy(item => Math.Abs(item.SpellLevel - 3)).ThenBy(item => item.AssetGuid, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        // ---- the inventory route ----

        private IEnumerable<object> OpenInventoryFor(UnitEntityData reader, JObject row)
        {
            Game.Instance.UI.SelectionManager.SelectUnit(reader.View, true, false, false);
            yield return GameSeconds(0.3);
            InventoryWindow inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
            if (inventory == null || !inventory.IsShow)
            {
                EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                float opened = Time.realtimeSinceStartup;
                yield return Until("inventory window", () =>
                {
                    inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
                    return (inventory != null && inventory.IsShow && Time.realtimeSinceStartup > opened + 1.0f) || Time.realtimeSinceStartup > opened + 15f;
                }, 20);
            }

            row["inventoryShown"] = inventory != null && inventory.IsShow;
            if (GroupController.Instance != null) GroupController.Instance.SelectUnit(reader);
            for (int frame = 0; frame < 6; frame++) yield return null;
            UnitEntityData current = UIUtility.GetCurrentCharacter();
            row["inventoryCharacter"] = current == null ? null : current.CharacterName;
        }

        private static InventorySlot StashSlot(ItemEntity item)
        {
            InventoryWindow inventory = UnityEngine.Object.FindObjectOfType<InventoryWindow>();
            if (inventory == null || inventory.Stash == null) return null;
            return inventory.Stash.GetComponentsInChildren<InventorySlot>(true).FirstOrDefault(slot => slot != null && ReferenceEquals(slot.Item, item));
        }

        private static string Plain(string text)
        {
            if (text == null) return null;
            var plain = new System.Text.StringBuilder();
            bool tag = false;
            foreach (char c in text)
            {
                if (c == '<') tag = true;
                else if (c == '>') tag = false;
                else if (!tag) plain.Append(c);
            }
            return plain.ToString().Trim();
        }

        /// <summary>The tooltip's sentence about the inventory's current character, and which of the three native sentences it is.</summary>
        private static JObject TooltipSentence(ItemEntity item)
        {
            string text = Plain(UIUtilityTexts.GetCanDoText(new TooltipData { Item = item }));
            UITooltips strings = UIStrings.Instance.Tooltips;
            string kind = text == Plain(strings.CanBeUsed) ? "can be used" : text == Plain(strings.CanBeUsedWithSkill) ? "can be used with skill" :
                text == Plain(strings.CannotbeUsed) ? "cannot be used" : "other";
            bool[] flags = UIUtilityItem.GetEquipPosibility(item);
            return new JObject { ["text"] = text, ["kind"] = kind, ["slotShownUsable"] = flags[0], ["slotShownUsableWithSkill"] = flags[1] };
        }

        /// <summary>The stash slot's right-click menu as the menu itself would evaluate it, and its "Use" entry.</summary>
        private static MenuItem UseEntry(InventorySlot slot, JObject row)
        {
            ContextMenuData data = slot == null ? null : slot.GetComponentInParent<ContextMenuData>() ?? slot.GetComponentInChildren<ContextMenuData>(true);
            if (data == null) { row["menu"] = "the stash slot carries no context menu"; return null; }
            string useText = Plain(UIStrings.Instance.ContextMenu.ContextMenuUse);
            var entries = new JArray();
            MenuItem use = null;
            foreach (MenuItem entry in data.Items)
            {
                string text = Plain(entry.Text == null ? null : (string)entry.Text);
                bool visible = !entry.ConditionVisible.Validate() || entry.ConditionVisible.Invoke();
                bool interactable = !entry.ConditionInteractable.Validate() || entry.ConditionInteractable.Invoke();
                bool calls = false;
                for (int i = 0; entry.OnClick != null && i < entry.OnClick.GetPersistentEventCount(); i++)
                    if (entry.OnClick.GetPersistentMethodName(i) == "UseItem") calls = true;
                entries.Add(new JObject
                {
                    ["type"] = entry.Type.ToString(), ["text"] = text, ["visible"] = visible, ["interactable"] = interactable,
                    ["visibleCondition"] = entry.ConditionVisible.Method, ["interactableCondition"] = entry.ConditionInteractable.Method,
                    ["callsUseItem"] = calls
                });
                if (use == null && entry.Type == MenuItemType.Button && (calls || (!string.IsNullOrEmpty(useText) && text == useText))) use = entry;
            }

            row["menu"] = entries;
            return use;
        }

        /// <summary>
        /// One inventory case: the reader is the inventory's character, the scroll lies in the shared stash, and the
        /// right-click "Use" entry is clicked if the menu offers it. Expect: "list" (read by the reader through a class
        /// list, no Use Magic Device roll), "umd" (read by the reader with a passed Use Magic Device roll, retried while a
        /// roll fails), "refused" (nothing happens and nothing is spent) or "native-other-reader" (the game hands the scroll
        /// to another qualified party member; recorded, not judged).
        /// </summary>
        private IEnumerable<object> InventoryUse(JObject rows, string name, UnitEntityData reader, ScrollCircle circle, string expect, UnitEntityData bearer)
        {
            var row = new JObject { ["route"] = "inventory right-click Use", ["reader"] = reader.CharacterName, ["scroll"] = circle.Scroll.Name, ["expect"] = expect };
            rows[name] = row;
            ItemEntity item = NewScroll(circle.Scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            InventorySlot slot = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the scroll's stash slot", () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
            row["stashSlotFound"] = slot != null;
            row["tooltip"] = TooltipSentence(item);
            var attempts = new JArray();
            row["attempts"] = attempts;
            bool done = false;
            for (int attempt = 1; attempt <= (expect == "umd" ? ScrollUmdAttemptLimit : 1) && !done; attempt++)
            {
                var record = new JObject { ["attempt"] = attempt };
                attempts.Add(record);
                int heldBefore = Held(circle.Scroll), castsBefore = scrollCasts.Casts.Count;
                string slotsBefore = SlotFingerprint(reader);
                UnitEntityData best = item.Collection == null ? null : item.GetBestAvailableUser();
                record["usableFromInventory"] = item.IsUsableFromInventory;
                record["bestAvailableUser"] = best == null ? null : best.CharacterName;
                record["slotIsUsable"] = slot != null && slot.IsUsable;
                MenuItem use = UseEntry(slot, record);
                bool offered = use != null && (!use.ConditionVisible.Validate() || use.ConditionVisible.Invoke()) &&
                    (!use.ConditionInteractable.Validate() || use.ConditionInteractable.Invoke());
                record["useOffered"] = offered;
                if (attempt == 1) foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
                if (use != null)
                {
                    // The entry's own callback, as the menu button invokes it (ItemSlot.UseItem refuses by itself when unusable).
                    use.OnClick.Invoke();
                    record["useClicked"] = true;
                }

                for (int frame = 0; frame < 4; frame++) yield return null;
                JObject outcome = CircleOutcome(circle, bearer, castsBefore);
                record["outcome"] = outcome;
                record["scrollsHeld"] = heldBefore + "->" + Held(circle.Scroll);
                record["readerSlots"] = slotsBefore == SlotFingerprint(reader) ? "unchanged" : slotsBefore + " -> " + SlotFingerprint(reader);
                Judge(row, record, name, reader, circle, expect, heldBefore, slotsBefore, outcome, out done);
                ClearCircles(bearer, circle);
                if (!done && expect != "umd") break;
            }

            if (expect == "umd" && !done) findings.Add("magic circle scroll: " + name + ": no Use Magic Device roll passed in " + ScrollUmdAttemptLimit + " attempts");
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        /// <summary>The tooltip sentence of each alignment's scroll for one inventory character, against what that character's lists allow.</summary>
        private IEnumerable<object> TooltipSentences(JObject rows, UnitEntityData reader, Dictionary<string, ScrollCircle> circles, Dictionary<string, string> expected)
        {
            var row = new JObject { ["reader"] = reader.CharacterName };
            rows["tooltips"] = row;
            var items = new Dictionary<string, ItemEntity>();
            foreach (string alignment in expected.Keys) items[alignment] = NewScroll(circles[alignment].Scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            foreach (KeyValuePair<string, string> pair in expected)
            {
                JObject sentence = TooltipSentence(items[pair.Key]);
                sentence["expected"] = pair.Value;
                sentence["needsUseMagicDevice"] = circles[pair.Key].Scroll.IsUnitNeedUMDForUse(reader.Descriptor);
                row[pair.Key] = sentence;
                if ((string)sentence["kind"] != pair.Value)
                    findings.Add("magic circle scroll: " + reader.CharacterName + ": the " + pair.Key + " scroll's tooltip reads \"" + sentence["text"] + "\", expected \"" + pair.Value + "\"");
            }

            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        /// <summary>
        /// The stash slot's "Copy to Spellbook" entry for a wizard who does not know the spell: one scroll is spent and her
        /// book gains the grouped spell (never an alignment child); a second alignment's scroll then offers no copy.
        /// </summary>
        private IEnumerable<object> CopyToSpellbook(JObject row, UnitEntityData scribe, BlueprintSpellbook spellbook, BlueprintAbility family, Dictionary<string, ScrollCircle> circles)
        {
            row["reader"] = scribe.CharacterName;
            Spellbook book = scribe.Descriptor.Spellbooks.FirstOrDefault(b => ReferenceEquals(b.Blueprint, spellbook));
            row["knewGroupedSpellBefore"] = book != null && book.IsKnown(family);
            ItemEntity good = NewScroll(circles["Good"].Scroll), law = NewScroll(circles["Law"].Scroll);
            foreach (object w in OpenInventoryFor(scribe, row)) yield return w;
            InventorySlot slot = null, second = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the scrolls' stash slots", () => ((slot = StashSlot(good)) != null && (second = StashSlot(law)) != null) || Time.realtimeSinceStartup > sought + 6f, 10);
            row["stashSlotsFound"] = slot != null && second != null;
            int heldBefore = Held(circles["Good"].Scroll), knownBefore = book == null ? -1 : book.GetKnownSpells(3).Count();
            MenuItem copy = CopyEntry(slot, row, "menu");
            bool offered = copy != null && (!copy.ConditionVisible.Validate() || copy.ConditionVisible.Invoke());
            row["copyOffered"] = offered;
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(scribe.CharacterName) + "-copy")) yield return w;
            if (copy != null) copy.OnClick.Invoke();
            for (int frame = 0; frame < 4; frame++) yield return null;
            bool learned = book != null && book.IsKnown(family) && !circles.Values.Any(c => book.IsKnown(c.Spell)) && book.GetKnownSpells(3).Count() == knownBefore + 1;
            row["knowsGroupedSpellAfter"] = book != null && book.IsKnown(family);
            row["knowsAnAlignmentChildAfter"] = book != null && circles.Values.Any(c => book.IsKnown(c.Spell));
            row["scrollsHeld"] = heldBefore + "->" + Held(circles["Good"].Scroll);
            MenuItem again = CopyEntry(second, row, "menuForSecondAlignment");
            bool offeredAgain = again != null && (!again.ConditionVisible.Validate() || again.ConditionVisible.Invoke());
            row["copyOfferedForSecondAlignment"] = offeredAgain;
            bool pass = offered && learned && Held(circles["Good"].Scroll) == heldBefore - 1 && !offeredAgain;
            row["verdict"] = pass ? "one grouped spell copied from one scroll; no second copy offered" : "NOT copied as one grouped spell";
            if (!pass) findings.Add("magic circle scroll: copying a scroll into a wizard's book did not add exactly the grouped spell for one scroll (offered=" + offered +
                ", learned=" + learned + ", scrolls " + row["scrollsHeld"] + ", second copy offered=" + offeredAgain + ")");
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        private static MenuItem CopyEntry(InventorySlot slot, JObject row, string key)
        {
            ContextMenuData data = slot == null ? null : slot.GetComponentInParent<ContextMenuData>() ?? slot.GetComponentInChildren<ContextMenuData>(true);
            if (data == null) { row[key] = "the stash slot carries no context menu"; return null; }
            foreach (MenuItem entry in data.Items)
                for (int i = 0; entry.OnClick != null && i < entry.OnClick.GetPersistentEventCount(); i++)
                    if (entry.OnClick.GetPersistentMethodName(i) == "CopyItem")
                    {
                        row[key] = new JObject
                        {
                            ["text"] = Plain(entry.Text == null ? null : (string)entry.Text), ["visibleCondition"] = entry.ConditionVisible.Method,
                            ["visible"] = !entry.ConditionVisible.Validate() || entry.ConditionVisible.Invoke()
                        };
                        return entry;
                    }
            row[key] = "the menu has no entry that calls CopyItem";
            return null;
        }

        // ---- the belt route ----

        private static ActionBarSlot BeltBarSlot(UnitEntityData reader, ItemEntity item)
        {
            return Resources.FindObjectsOfTypeAll<ActionBarSlot>().FirstOrDefault(slot =>
            {
                var mechanic = slot == null ? null : slot.MechanicSlot as MechanicActionBarSlotItem;
                return mechanic != null && ReferenceEquals(mechanic.Item, item) && ReferenceEquals(mechanic.Unit, reader) && slot.gameObject.scene.IsValid();
            });
        }

        /// <summary>
        /// The quick-items group of the action bar for the reader, as a player reaches it: the reader is selected (the
        /// game refills the group on a selection change), the group's header is clicked if it is closed, and the group
        /// slot holding the item is returned. Null if the action bar shows no such slot.
        /// </summary>
        private IEnumerable<object> OpenBeltGroup(UnitEntityData reader, ItemEntity item, JObject record, Action<ActionBarSlot> found)
        {
            UnitEntityData other = Game.Instance.Player.Party.FirstOrDefault(unit => !ReferenceEquals(unit, reader) && unit.View != null);
            if (other != null)
            {
                Game.Instance.UI.SelectionManager.SelectUnit(other.View, true, false, false);
                for (int frame = 0; frame < 3; frame++) yield return null;
            }

            Game.Instance.UI.SelectionManager.SelectUnit(reader.View, true, false, false);
            for (int frame = 0; frame < 6; frame++) yield return null;
            ActionBarGroupElement group = Resources.FindObjectsOfTypeAll<ActionBarGroupElement>()
                .FirstOrDefault(element => element != null && element.SlotType == ActionBarSlotType.Item && element.gameObject.scene.IsValid());
            record["quickItemsGroupFound"] = group != null;
            if (group != null && BeltBarSlot(reader, item) == null)
            {
                // The game's own refill call (ActionBarGroup fills each group for the selected unit).
                record["quickItemsGroupRefilledByProbe"] = true;
                group.Fill(reader);
                for (int frame = 0; frame < 3; frame++) yield return null;
            }

            if (group != null && !group.ToggleState)
            {
                group.OnClick();
                float clicked = Time.realtimeSinceStartup;
                yield return Until("the quick-items group", () => group.ToggleState || Time.realtimeSinceStartup > clicked + 3f, 6);
                yield return GameSeconds(0.4);
            }

            record["quickItemsGroupOpen"] = group != null && group.ToggleState;
            found(BeltBarSlot(reader, item));
        }

        /// <summary>
        /// One belt case: the scroll goes into the reader's quick slot, the quick-slot action-bar slot is clicked, and the
        /// bearer is clicked with the selected ability; time runs until the circle arrives or the command ends.
        /// </summary>
        private IEnumerable<object> BeltUse(JObject rows, string name, UnitEntityData reader, UnitEntityData bearer, ScrollCircle circle, string expect)
        {
            var row = new JObject { ["route"] = "belt quick slot", ["reader"] = reader.CharacterName, ["bearer"] = bearer.CharacterName, ["scroll"] = circle.Scroll.Name, ["expect"] = expect };
            rows[name] = row;
            var item = (ItemEntityUsable)NewScroll(circle.Scroll);
            UsableSlot quick = reader.Body.QuickSlots.First(slot => !slot.HasItem);
            row["canInsert"] = quick.CanInsertItem(item);
            quick.InsertItem(item);
            row["beltHoldsScroll"] = quick.HasItem && ReferenceEquals(quick.Item, item);
            row["beltAbility"] = item.Ability == null ? null : item.Ability.Blueprint.name;
            Game.Instance.UI.SelectionManager.SelectUnit(reader.View, true, false, false);
            yield return GameSeconds(0.6);
            var attempts = new JArray();
            row["attempts"] = attempts;
            bool done = false;
            for (int attempt = 1; attempt <= (expect == "umd" ? ScrollUmdAttemptLimit : 1) && !done; attempt++)
            {
                var record = new JObject { ["attempt"] = attempt };
                attempts.Add(record);
                int heldBefore = Held(circle.Scroll), castsBefore = scrollCasts.Casts.Count;
                string slotsBefore = SlotFingerprint(reader);
                ActionBarSlot bar = null;
                foreach (object w in OpenBeltGroup(reader, item, record, slot => bar = slot)) yield return w;
                MechanicActionBarSlot mechanic = bar != null ? bar.MechanicSlot : new MechanicActionBarSlotItem { Item = item, Unit = reader };
                record["actionBarSlotFound"] = bar != null;
                if (bar == null) findings.Add("magic circle scroll: " + row["reader"] + " " + name + ": the action bar's quick-items group shows no slot for the belt scroll");
                record["slotPossibleActive"] = mechanic.IsPossibleActive;
                record["slotCount"] = mechanic.GetResource();
                AbilityData data = item.Ability == null ? null : item.Ability.Data;
                record["abilityAvailable"] = data != null && data.IsAvailable;
                record["unavailableReason"] = data == null || data.IsAvailable ? null : data.GetUnavailableReason();
                record["needsUseMagicDevice"] = data != null && data.ShouldUseMagicDevice;
                if (attempt == 1) foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
                Game.Instance.ClickEventsController.ClearPointerMode();
                if (bar != null) bar.OnClick(); else mechanic.OnClick();
                if (bar != null && Game.Instance.SelectedAbilityHandler.Ability == null && mechanic.IsPossibleActive)
                {
                    // The bar slot object exists but is not bound to a selected unit in this frame: the same slot model is clicked.
                    record["clickedThroughSlotModel"] = true;
                    mechanic.OnClick();
                }

                AbilityData selected = Game.Instance.SelectedAbilityHandler.Ability;
                record["targetSelectionStarted"] = selected != null && data != null && ReferenceEquals(selected, data);
                bool ordered = false;
                if (selected != null)
                {
                    record["canTargetBearer"] = selected.CanTarget(bearer);
                    ordered = Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
                }

                record["castOrdered"] = ordered;
                if (ordered)
                {
                    float started = Time.realtimeSinceStartup;
                    yield return Until("the belt scroll's cast", () =>
                        bearer.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)) ||
                        (Time.realtimeSinceStartup > started + 1.5f && reader.Commands.Empty && reader.Get<Kingmaker.UnitLogic.Parts.UnitPartTouch>() == null), 40);
                    yield return GameSeconds(0.5);
                }
                else for (int frame = 0; frame < 4; frame++) yield return null;

                JObject outcome = CircleOutcome(circle, bearer, castsBefore);
                record["outcome"] = outcome;
                record["scrollsHeld"] = heldBefore + "->" + Held(circle.Scroll);
                record["beltStillHoldsScroll"] = quick.HasItem && ReferenceEquals(quick.Item, item);
                record["readerSlots"] = slotsBefore == SlotFingerprint(reader) ? "unchanged" : slotsBefore + " -> " + SlotFingerprint(reader);
                Judge(row, record, name, reader, circle, expect, heldBefore, slotsBefore, outcome, out done);
                ClearCircles(bearer, circle);
                reader.Commands.InterruptAll(true);
                reader.Remove<Kingmaker.UnitLogic.Parts.UnitPartTouch>();
                ClearCooldown(reader);
                if (!done && expect != "umd") break;
                if (!done) yield return GameSeconds(0.5);
            }

            if (expect == "umd" && !done) findings.Add("magic circle scroll: " + name + ": no Use Magic Device roll passed in " + ScrollUmdAttemptLimit + " attempts");
            Game.Instance.ClickEventsController.ClearPointerMode();
            if (quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem();
            yield return GameSeconds(0.3);
        }

        // ---- outcomes ----

        private static JArray Stills(JObject row)
        {
            var stills = row["stills"] as JArray;
            if (stills == null) row["stills"] = stills = new JArray();
            return stills;
        }

        private static string Slug(string name) => new string((name ?? "unit").ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());

        private static Buff[] Carriers(UnitEntityData bearer, ScrollCircle circle)
        {
            return bearer.Buffs.Enumerable.Where(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)).ToArray();
        }

        private static void ClearCircles(UnitEntityData bearer, ScrollCircle circle)
        {
            foreach (Buff buff in Carriers(bearer, circle)) buff.Remove();
        }

        /// <summary>What reached the bearer, and the cast rules the game resolved since the mark.</summary>
        private JObject CircleOutcome(ScrollCircle circle, UnitEntityData bearer, int castsBefore)
        {
            Buff[] carriers = Carriers(bearer, circle);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            var outcome = new JObject { ["carriersOnBearer"] = carriers.Length, ["castRules"] = rules };
            if (carriers.Length == 1)
            {
                Buff carrier = carriers[0];
                outcome["carrier"] = carrier.Blueprint.name;
                outcome["carrierName"] = carrier.Name;
                outcome["casterLevel"] = carrier.Context.Params == null ? (JToken)null : carrier.Context.Params.CasterLevel;
                outcome["secondsLeft"] = Math.Round(carrier.TimeLeft.TotalSeconds, 1);
                outcome["caster"] = carrier.Context.MaybeCaster == null ? null : carrier.Context.MaybeCaster.CharacterName;
            }

            return outcome;
        }

        private void Judge(JObject row, JObject record, string name, UnitEntityData reader, ScrollCircle circle, string expect, int heldBefore,
            string slotsBefore, JObject outcome, out bool done)
        {
            var rules = (JArray)outcome["castRules"];
            JObject itemRule = rules.OfType<JObject>().FirstOrDefault(rule => (string)rule["sourceItem"] == circle.Scroll.name);
            bool circleArrived = (int)outcome["carriersOnBearer"] == 1 && (int?)outcome["casterLevel"] == 5 &&
                Math.Abs((double)outcome["secondsLeft"] - 3000.0) <= 15.0;
            bool readByReader = (string)outcome["caster"] == reader.CharacterName;
            bool spentOne = Held(circle.Scroll) == heldBefore - 1, spentNone = Held(circle.Scroll) == heldBefore;
            bool slotsKept = slotsBefore == SlotFingerprint(reader);
            bool rolled = rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]);
            string prefix = "magic circle scroll: " + row["reader"] + " " + name + ": ";
            done = false;
            string verdict;
            switch (expect)
            {
                case "list":
                    done = circleArrived && readByReader && spentOne && slotsKept && !rolled;
                    verdict = done ? "read through the class list" : "NOT read through the class list";
                    if (!done) findings.Add(prefix + "expected the reader to read it through a class list without a Use Magic Device roll (circle arrived=" + circleArrived +
                        ", read by reader=" + readByReader + ", one scroll spent=" + spentOne + ", slots kept=" + slotsKept + ", roll=" + rolled + ")");
                    break;
                case "umd":
                    bool passed = itemRule != null && (bool)itemRule["useMagicDeviceRolled"] && (bool)itemRule["useMagicDevice"]["passed"];
                    bool failed = itemRule != null && (bool)itemRule["useMagicDeviceRolled"] && !(bool)itemRule["useMagicDevice"]["passed"];
                    if (failed)
                    {
                        verdict = "Use Magic Device roll failed";
                        if (!spentNone || (int)outcome["carriersOnBearer"] != 0) findings.Add(prefix + "a failed Use Magic Device roll spent a scroll or created a circle");
                    }
                    else
                    {
                        done = passed && circleArrived && readByReader && spentOne && slotsKept;
                        verdict = done ? "read with a passed Use Magic Device roll" : "NOT read with Use Magic Device";
                        if (!done) findings.Add(prefix + "expected a genuine Use Magic Device roll and, on a pass, the circle (roll passed=" + passed + ", circle arrived=" +
                            circleArrived + ", read by reader=" + readByReader + ", one scroll spent=" + spentOne + ", slots kept=" + slotsKept + ")");
                        if (!done) done = true; // an unexpected shape is not retried
                    }
                    break;
                case "refused":
                    done = (int)outcome["carriersOnBearer"] == 0 && spentNone && rules.Count == 0;
                    verdict = done ? "refused, nothing spent" : "NOT refused";
                    if (!done) findings.Add(prefix + "expected no activation at all (circles=" + outcome["carriersOnBearer"] + ", scrolls kept=" + spentNone + ", cast rules=" + rules.Count + ")");
                    break;
                default:
                    done = true;
                    verdict = "recorded (the game may hand the scroll to another qualified party member)";
                    break;
            }

            record["verdict"] = verdict;
        }

        // ---- the wizard's own prepared cast ----

        private IEnumerable<object> PreparedCast(JObject rows, UnitEntityData wizard, Spellbook book, BlueprintAbility family, ScrollCircle circle, UnitEntityData bearer)
        {
            var row = new JObject { ["route"] = "prepared level-3 slot, alignment chosen at cast", ["caster"] = wizard.CharacterName, ["bearer"] = bearer.CharacterName };
            rows["preparedEvil"] = row;
            row["memorized"] = book.Memorize(new AbilityData(family, book));
            book.Rest();
            SpellSlot slot = book.GetMemorizedSpells(3).FirstOrDefault(s => s.Available && s.Spell != null && ReferenceEquals(s.Spell.Blueprint, family));
            row["preparedSlotReady"] = slot != null;
            if (slot == null) { findings.Add("magic circle scroll: the wizard could not prepare the grouped spell in a level-3 slot"); yield break; }
            var barSlot = new MechanicActionBarSlotMemorizedSpell { SpellSlot = slot, Unit = wizard };
            AbilityData variant = barSlot.GetConvertedAbilityData().FirstOrDefault(data => ReferenceEquals(data.Blueprint, circle.Spell));
            row["variantOffered"] = variant != null;
            if (variant == null) { findings.Add("magic circle scroll: the prepared grouped spell offers no " + circle.Alignment + " choice"); yield break; }
            row["variantAvailable"] = variant.IsAvailable;
            row["unavailableReason"] = variant.IsAvailable ? null : variant.GetUnavailableReason();
            int castsBefore = scrollCasts.Casts.Count;
            Game.Instance.UI.SelectionManager.SelectUnit(wizard.View, true, false, false);
            Game.Instance.ClickEventsController.ClearPointerMode();
            Game.Instance.SelectedAbilityHandler.SetAbility(variant);
            bool ordered = Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
            row["castOrdered"] = ordered;
            if (ordered)
            {
                float started = Time.realtimeSinceStartup;
                yield return Until("the prepared cast", () =>
                    bearer.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, circle.Carrier)) ||
                    (Time.realtimeSinceStartup > started + 1.5f && wizard.Commands.Empty && wizard.Get<Kingmaker.UnitLogic.Parts.UnitPartTouch>() == null), 40);
                yield return GameSeconds(0.5);
            }

            JObject outcome = CircleOutcome(circle, bearer, castsBefore);
            row["outcome"] = outcome;
            row["slotSpent"] = !slot.Available;
            bool cast = (int)outcome["carriersOnBearer"] == 1 && (int?)outcome["casterLevel"] == book.CasterLevel &&
                (string)outcome["caster"] == wizard.CharacterName && !slot.Available;
            row["verdict"] = cast ? "cast from one prepared slot" : "NOT cast";
            if (!cast) findings.Add("magic circle scroll: the wizard's prepared cast against " + circle.Alignment + " did not create the circle from one slot");
            ClearCircles(bearer, circle);
            wizard.Commands.InterruptAll(true);
            wizard.Remove<Kingmaker.UnitLogic.Parts.UnitPartTouch>();
            ClearCooldown(wizard);
            // The same preparation is restored, so that a later scroll use can be shown to leave it alone.
            book.Rest();
            row["slotsAfterRest"] = SlotFingerprint(wizard);
            Game.Instance.ClickEventsController.ClearPointerMode();
            yield return GameSeconds(0.3);
        }

        // ---- the native scroll, same reader and targets ----

        private static Buff[] BuffsFrom(UnitEntityData bearer, UnitEntityData caster, HashSet<Buff> before)
        {
            return bearer.Buffs.Enumerable.Where(buff => !before.Contains(buff) && buff.Context != null && ReferenceEquals(buff.Context.MaybeCaster, caster)).ToArray();
        }

        private IEnumerable<object> NativeInventoryUse(JObject rows, string name, UnitEntityData reader, BlueprintItemEquipmentUsable scroll)
        {
            var row = new JObject { ["route"] = "inventory right-click Use (native scroll)", ["reader"] = reader.CharacterName, ["scroll"] = scroll.Name };
            rows[name] = row;
            ItemEntity item = NewScroll(scroll);
            foreach (object w in OpenInventoryFor(reader, row)) yield return w;
            InventorySlot slot = null;
            float sought = Time.realtimeSinceStartup;
            yield return Until("the native scroll's stash slot", () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
            row["stashSlotFound"] = slot != null;
            row["tooltip"] = TooltipSentence(item);
            int heldBefore = Held(scroll), castsBefore = scrollCasts.Casts.Count;
            var buffsBefore = new HashSet<Buff>(reader.Buffs.Enumerable);
            UnitEntityData best = item.GetBestAvailableUser();
            row["bestAvailableUser"] = best == null ? null : best.CharacterName;
            row["slotIsUsable"] = slot != null && slot.IsUsable;
            MenuItem use = UseEntry(slot, row);
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
            if (use != null) use.OnClick.Invoke();
            for (int frame = 0; frame < 4; frame++) yield return null;
            Buff[] gained = BuffsFrom(reader, reader, buffsBefore);
            row["buffsGained"] = new JArray(gained.Select(buff => (object)buff.Blueprint.name).ToArray());
            row["scrollsHeld"] = heldBefore + "->" + Held(scroll);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            row["castRules"] = rules;
            bool read = gained.Length > 0 && Held(scroll) == heldBefore - 1 && !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]);
            row["verdict"] = read ? "read through the class list" : "NOT read";
            if (!read) findings.Add("magic circle scroll: the native control scroll was not read from the inventory by the wizard");
            foreach (Buff buff in gained) buff.Remove();
            CloseServiceWindow();
            yield return GameSeconds(0.4);
        }

        private IEnumerable<object> NativeBeltUse(JObject rows, string name, UnitEntityData reader, UnitEntityData bearer, BlueprintItemEquipmentUsable scroll)
        {
            var row = new JObject { ["route"] = "belt quick slot (native scroll)", ["reader"] = reader.CharacterName, ["bearer"] = bearer.CharacterName, ["scroll"] = scroll.Name };
            rows[name] = row;
            var item = (ItemEntityUsable)NewScroll(scroll);
            UsableSlot quick = reader.Body.QuickSlots.First(slot => !slot.HasItem);
            quick.InsertItem(item);
            Game.Instance.UI.SelectionManager.SelectUnit(reader.View, true, false, false);
            yield return GameSeconds(0.6);
            int heldBefore = Held(scroll), castsBefore = scrollCasts.Casts.Count;
            var buffsBefore = new HashSet<Buff>(bearer.Buffs.Enumerable);
            ActionBarSlot bar = null;
            foreach (object w in OpenBeltGroup(reader, item, row, slot => bar = slot)) yield return w;
            MechanicActionBarSlot mechanic = bar != null ? bar.MechanicSlot : new MechanicActionBarSlotItem { Item = item, Unit = reader };
            row["actionBarSlotFound"] = bar != null;
            if (bar == null) findings.Add("magic circle scroll: " + name + ": the action bar's quick-items group shows no slot for the native belt scroll");
            row["slotPossibleActive"] = mechanic.IsPossibleActive;
            foreach (object w in CaptureNamed(Stills(row), "magic-circle-scroll-" + Slug(reader.CharacterName) + "-" + name)) yield return w;
            Game.Instance.ClickEventsController.ClearPointerMode();
            if (bar != null) bar.OnClick(); else mechanic.OnClick();
            if (bar != null && Game.Instance.SelectedAbilityHandler.Ability == null && mechanic.IsPossibleActive) mechanic.OnClick();
            AbilityData selected = Game.Instance.SelectedAbilityHandler.Ability;
            row["targetSelectionStarted"] = selected != null;
            bool ordered = selected != null && Game.Instance.SelectedAbilityHandler.OnClick(bearer.View.gameObject, bearer.Position, 0);
            row["castOrdered"] = ordered;
            if (ordered)
            {
                float started = Time.realtimeSinceStartup;
                yield return Until("the native belt scroll's cast", () => BuffsFrom(bearer, reader, buffsBefore).Length > 0 ||
                    (Time.realtimeSinceStartup > started + 1.5f && reader.Commands.Empty && reader.Get<Kingmaker.UnitLogic.Parts.UnitPartTouch>() == null), 40);
                yield return GameSeconds(0.5);
            }

            Buff[] gained = BuffsFrom(bearer, reader, buffsBefore);
            row["buffsGained"] = new JArray(gained.Select(buff => (object)buff.Blueprint.name).ToArray());
            row["scrollsHeld"] = heldBefore + "->" + Held(scroll);
            var rules = new JArray();
            for (int index = castsBefore; index < scrollCasts.Casts.Count; index++) rules.Add(scrollCasts.Casts[index].DeepClone());
            row["castRules"] = rules;
            bool read = gained.Length > 0 && Held(scroll) == heldBefore - 1 && !rules.OfType<JObject>().Any(rule => (bool)rule["useMagicDeviceRolled"]);
            row["verdict"] = read ? "read through the class list" : "NOT read";
            if (!read) findings.Add("magic circle scroll: the native control scroll was not read from the belt by the wizard");
            foreach (Buff buff in gained) buff.Remove();
            reader.Commands.InterruptAll(true);
            reader.Remove<Kingmaker.UnitLogic.Parts.UnitPartTouch>();
            ClearCooldown(reader);
            Game.Instance.ClickEventsController.ClearPointerMode();
            if (quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem();
            yield return GameSeconds(0.3);
        }
    }
}
