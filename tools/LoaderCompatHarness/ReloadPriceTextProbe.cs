using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Common;
using Kingmaker.UI.Group;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TMPro;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "reloadPriceText": what a player reads about the price of Reload Firearm, and what the reload then costs. The tooltip and
    /// the description window are the ones the game itself opens from the action bar's button and from the entry on the character
    /// sheet; the order is a click on that button. The price in both is compared with the very command the click created: its
    /// type, its full round, its pistol, the round it loads and the actions it takes. Set up by the test, not played: the
    /// character, its feats, loaded or empty firearms and the supplies.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string NotNow = "Unavailable";

        private sealed class PriceCase
        {
            internal string Name, Main = "Pistol", Off, Text;
            /// <summary>L: loaded, E: empty, W: wrecked and empty.</summary>
            internal char MainState = 'E', OffState = 'E';
            internal bool Rapid, Paper, Twirl, Ammunition = true, Sheet, Busy;
            /// <summary>The hand that is loaded: "main", "off" or null when nothing can be.</summary>
            internal string Loads = "main";
        }

        private sealed class ActionWords
        {
            internal readonly string Free = Word(UnitCommand.CommandType.Free, false), Move = Word(UnitCommand.CommandType.Move, false),
                Standard = Word(UnitCommand.CommandType.Standard, false), Full = Word(UnitCommand.CommandType.Standard, true);

            internal static string Word(UnitCommand.CommandType type, bool full) => UIUtilityTexts.GetActionText(type, full);

            internal string[] All => new[] { Free, Move, Standard, Full };

            internal bool Price(string text) => text == NotNow || All.Any(word => text == word || text == word + " · " + NotNow);

            /// <summary>The attack preview has its own short words for the same prices.</summary>
            internal string Hand(string price) => price == Free ? "Free" : price == Move ? "Move" : price == Standard ? "Standard" :
                price == Full ? "Full round" : NotNow;
        }

        // ---- what the player reads ----

        private static string Plainly(string text) => string.Join(" ", Regex.Replace(text ?? "", "<[^>]+>", " ")
            .Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>Opens the abilities of the action bar for this character and returns the button of one ability.</summary>
        private IEnumerable<object> BarButton(UnitEntityData actor, BlueprintAbility ability, Action<ActionBarGroupSlot> found)
        {
            SelectAsPlayer(actor);
            foreach (object wait in Frames(6)) yield return wait;
            var group = ActionBarManager.Instance.Group.GroupElements.First(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (!group.ToggleState) group.OnClick();
            foreach (object wait in Frames(20)) yield return wait;
            ActionBarGroupSlot slot = group.GetComponentsInChildren<ActionBarGroupSlot>(false).SingleOrDefault(value => ReferenceEquals(SlotFact(value), ability));
            if (slot == null) throw new InvalidOperationException("The action bar has no button for " + ability.name + ".");
            RevealIconRow(slot.transform);
            foreach (object wait in Frames(6)) yield return wait;
            found(slot);
        }

        private static void CloseBar()
        {
            var group = ActionBarManager.Instance.Group.GroupElements.First(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
            if (group.ToggleState) group.OnClick();
        }

        /// <summary>
        /// Shows the tooltip of one control and, if the control offers one, opens its description window as a right click does.
        /// The action bar offers none: there a right click only switches automatic use. Everything must be this character's and
        /// this ability's, and is read from the texts on the screen.
        /// </summary>
        private IEnumerable<object> ReadControl(TooltipTrigger trigger, UnitEntityData actor, BlueprintAbility ability, ActionWords words,
            JObject row, JArray photos, string photo)
        {
            var windows = Game.Instance.UI.DescriptionController;
            try
            {
                trigger.ShowTooltipManual(true);
                foreach (object wait in Frames(30)) yield return wait;
                TooltipData data = trigger.Data;
                AbilityData shown = data == null ? null : data.Ability != null ? data.Ability.Data : data.AbilityData;
                row["control"] = trigger.name;
                row["supplies"] = data == null ? null : data.Ability != null ? "the character's ability" : data.AbilityData != null ? "the button's ability data" : "something else";
                row["thisCharacter"] = shown != null && shown.Caster != null && shown.Caster.Unit == actor;
                row["thisAbility"] = shown != null && ReferenceEquals(shown.Blueprint, ability);
                var owns = Product("KingmakerGunslinger.RuntimeTesting.NativeIconScreenEvidence").GetMethod("OwnsHover", Any);
                row["tooltipIsTheControls"] = data != null && (bool)owns.Invoke(null, new object[] { trigger, data });
                TextMeshProUGUI[] labels = UnityEngine.Object.FindObjectsOfType<TooltipBase>().Where(tip => tip.isActiveAndEnabled)
                    .SelectMany(tip => tip.GetComponentsInChildren<TextMeshProUGUI>(false)).Where(text => text.isActiveAndEnabled && !text.canvasRenderer.cull)
                    .Distinct().ToArray();
                Texts(labels, words, row, "tooltip");
                if (photo != null) foreach (object wait in CaptureGc(photos, photo)) yield return wait;
                row["windowOffered"] = trigger.DescriptionWindowActive;
                if (!trigger.DescriptionWindowActive) yield break;
                trigger.OnRightClick();
                yield return ReachRealSeconds(0.4f);
                row["windowOpen"] = windows.DescWindow.gameObject.activeInHierarchy;
                Texts(windows.DescWindow.GetComponentsInChildren<TextMeshProUGUI>(false), words, row, "window");
            }
            finally
            {
                if (windows.DescWindow.gameObject.activeInHierarchy) windows.HandleCloseDescriptionWindow(windows.DescWindow);
                trigger.ShowTooltipManual(false);
                trigger.OnPointerExit(null);
            }
        }

        private static void Texts(TextMeshProUGUI[] labels, ActionWords words, JObject row, string place)
        {
            var texts = labels.Select(label => new { Text = Plainly(label.text), Cut = label.isTextTruncated }).Where(label => label.Text.Length > 0).ToArray();
            row[place + "Price"] = string.Join("/", texts.Where(label => words.Price(label.Text)).Select(label => label.Text));
            row[place + "PriceCutOff"] = texts.Any(label => words.Price(label.Text) && label.Cut);
            string all = string.Join(" | ", texts.Select(label => label.Text));
            var hands = new JObject();
            foreach (Match match in Regex.Matches(all, @"(Main|Off) hand ·.*?Next reload · \w+ · (Unavailable|Free once|Free|Move|Standard|Full round)"))
                hands[match.Groups[1].Value == "Main" ? "main" : "off"] = new JObject { ["price"] = match.Groups[2].Value, ["line"] = match.Value };
            row[place + "Hands"] = hands;
            if (!hands.HasValues) row[place + "Texts"] = all.Length > 900 ? all.Substring(0, 900) : all;
        }

        private void JudgeControl(string name, JObject row, string price, bool hands, bool window)
        {
            Expect((bool)row["thisCharacter"] && (bool)row["thisAbility"] && (bool)row["tooltipIsTheControls"] && (bool?)row["windowOffered"] == window &&
                (!window || (bool)row["windowOpen"]), name + ": the control did not open this character's own ability");
            foreach (string place in window ? new[] { "tooltip", "window" } : new[] { "tooltip" })
            {
                Expect((string)row[place + "Price"] == price && !(bool)row[place + "PriceCutOff"], name + ": the " + place + " says " + row[place + "Price"] + ", expected " + price);
                if (hands) Expect(row[place + "Hands"].HasValues, name + ": the lines of the hands are not in the " + place);
            }
        }

        /// <summary>The entry on the character sheet: the sheet is opened, its second page chosen and the entry's own tooltip shown.</summary>
        private IEnumerable<object> ReadSheet(UnitEntityData actor, BlueprintAbility ability, ActionWords words, JObject row, JArray photos, string photo)
        {
            CloseBar();
            SelectAsPlayer(actor);
            CharacterScreenController sheet = null;
            EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenCharScreen());
            try
            {
                float opened = Time.realtimeSinceStartup;
                yield return Until("the character sheet", () => (sheet = UnityEngine.Object.FindObjectOfType<CharacterScreenController>()) != null && sheet.IsShow &&
                    Time.realtimeSinceStartup > opened + 1f, 20);
                GroupController.Instance.SelectUnit(actor);
                foreach (object wait in Frames(6)) yield return wait;
                sheet.Menu.GetComponentsInChildren<CharSMenuToggle>()[1].Toggle.isOn = true;
                yield return ReachRealSeconds(0.8f);
                CharSComponentAbilitySlot entry = sheet.Abilities.AbilitiesBox.GetComponentsInChildren<CharSComponentAbilitySlot>(false)
                    .SingleOrDefault(value => value.Ability != null && ReferenceEquals(value.Ability.Blueprint, ability) && value.Ability.Owner.Unit == actor);
                if (entry == null) throw new InvalidOperationException("The character sheet has no entry for " + ability.name + ".");
                RevealIconRow(entry.transform);
                foreach (object wait in Frames(6)) yield return wait;
                TooltipTrigger trigger = entry.GetComponentInChildren<TooltipTrigger>(true) ?? entry.GetComponentInParent<TooltipTrigger>();
                foreach (object wait in ReadControl(trigger, actor, ability, words, row, photos, photo)) yield return wait;
            }
            finally { CloseServiceWindow(); }
            yield return ReachRealSeconds(1.2f);
        }

        // ---- what the reload costs ----

        private static JObject HandsOf(ItemEntityWeapon main, ItemEntityWeapon off) =>
            new JObject { ["main"] = RoundsIn(main), ["off"] = off == null ? null : (JToken)RoundsIn(off) };

        /// <summary>One click on the button, and everything the created command then does.</summary>
        private IEnumerable<object> ClickReload(ActionBarGroupSlot slot, UnitEntityData actor, BlueprintAbility reload, ItemEntityWeapon main,
            ItemEntityWeapon off, AmmunitionScope ammunition, JObject row)
        {
            var paid = new JObject();
            row["order"] = paid;
            var budget = actor.CombatState.Cooldown;
            Func<UnitUseAbility[]> orders = () => actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>()
                .Where(value => ReferenceEquals(value.Spell.Blueprint, reload)).Distinct().ToArray();
            UnitUseAbility[] earlier = orders();
            JObject stock = ammunition.Counts(), before = HandsOf(main, off);
            float moveBefore = budget.MoveAction, standardBefore = budget.StandardAction;
            paid["buttonLit"] = slot.IsPosibleActive;
            paid["clicked"] = PointerClick(slot.Button.gameObject);
            UnitUseAbility command = orders().Except(earlier).SingleOrDefault();
            paid["commandCreated"] = command != null;
            float move = 0f, standard = 0f;
            double clicked = Now();
            float real = Time.realtimeSinceStartup;
            if (command != null)
            {
                // Read from the submitted command itself, before it runs. Its ability data is its own, not the button's.
                paid["ownAbilityData"] = !ReferenceEquals(command.Spell, slot.MechanicSlot.GetContentData());
                paid["type"] = command.Type.ToString();
                paid["fullRound"] = command.Spell.RequireFullRoundAction;
                paid["price"] = ActionWords.Word(command.Type, command.Spell.RequireFullRoundAction);
                object item = Product("KingmakerGunslinger.Reloading.ReloadQueuedPlanBinding").GetMethod("BoundItem", Any).Invoke(null, new object[] { command.Spell });
                paid["firearm"] = item == null ? null : ReferenceEquals(item, main) ? "main" : ReferenceEquals(item, off) ? "off" : "another";
                paid["byThisCharacter"] = command.Executor == actor;
            }
            Game.Instance.IsPaused = false;
            bool acted = false;
            yield return Until("the ordered reload", () =>
            {
                if (command == null) return Time.realtimeSinceStartup > real + 1.5f;
                if (!acted && command.IsActed)
                {
                    acted = true;
                    paid["secondsToAct"] = Math.Round(Now() - clicked, 2);
                }
                if (acted)
                {
                    move = Math.Max(move, budget.MoveAction);
                    standard = Math.Max(standard, budget.StandardAction);
                }
                return command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);
            }, 30);
            yield return ReachRealSeconds(0.3f);
            Game.Instance.IsPaused = true;
            JObject left = ammunition.Counts();
            paid["result"] = command == null ? null : command.Result.ToString();
            paid["inTurns"] = CombatController.IsInTurnBasedCombat();
            // In turns the counters stand still, so the debit is a difference. In real time they were cleared and run down again.
            paid["moveSeconds"] = Math.Round((bool)paid["inTurns"] ? budget.MoveAction - moveBefore : move, 2);
            paid["standardSeconds"] = Math.Round((bool)paid["inTurns"] ? budget.StandardAction - standardBefore : standard, 2);
            paid["roundsBefore"] = before;
            paid["roundsAfter"] = HandsOf(main, off);
            paid["spent"] = new JObject(stock.Properties().Select(value => new JProperty(value.Name, (int)value.Value - (int)left[value.Name])));
        }

        /// <summary>
        /// Whether the price the player read is the price of the command that ran, and that command took exactly it. Returns the
        /// first disagreement, or null. Reads the record only, so altered copies of a record can be put to it as well.
        /// </summary>
        private static string PriceDisagreement(JObject record, ActionWords words, string loads, bool paper)
        {
            JToken order = record["order"];
            string shown = (string)record["bar"]["tooltipPrice"], price = (string)order["price"];
            if (!(bool)order["commandCreated"] || (string)order["result"] != "Success") return "no completed reload";
            if (!(bool)order["byThisCharacter"] || !(bool)order["ownAbilityData"] || (string)order["firearm"] != loads) return "another character, firearm or shared order";
            if (shown != price) return "shown " + shown + ", ordered " + price;
            string hand = (string)record["bar"].SelectToken("tooltipHands." + loads + ".price");
            if (hand != words.Hand(price)) return "the hand's line says " + hand + ", ordered " + price;
            double move = (double)order["moveSeconds"], standard = (double)order["standardSeconds"];
            bool took = (bool)order["inTurns"]
                ? price == words.Free ? move == 0d && standard == 0d : price == words.Move ? move == 3d && standard == 0d :
                  price == words.Standard ? move == 0d && standard == 6d : price == words.Full && standard == 6d && (bool)order["noMoveLeft"]
                // In a real-time fight the game lets every free command take the move action's three seconds as well
                // (UnitActionController.UpdateCooldowns), so there Free and Move cannot be told apart. In turns they can.
                : price == words.Free || price == words.Move ? move > 0.1d && move <= 3d && standard <= 0.1d : standard > 0.1d;
            if (!took) return "ordered " + price + ", it took " + move + " s of move and " + standard + " s of standard action";
            foreach (string side in new[] { "main", "off" })
                if (order["roundsBefore"][side].Type == JTokenType.Integer &&
                    (int)order["roundsAfter"][side] - (int)order["roundsBefore"][side] != (side == loads ? 1 : 0)) return "the " + side + " hand's rounds";
            JToken spent = order["spent"];
            return (int)spent["paperCartridges"] == (paper ? 1 : 0) && (int)spent["blackPowder"] == (paper ? 0 : 1) && (int)spent["leadBalls"] == (paper ? 0 : 1)
                ? null : "spent " + spent.ToString(Newtonsoft.Json.Formatting.None);
        }

        private void JudgeRefusal(string name, JToken order)
        {
            Expect(!(bool)order["buttonLit"] && !(bool)order["commandCreated"] && JToken.DeepEquals(order["roundsBefore"], order["roundsAfter"]) &&
                order["spent"].Children<JProperty>().All(value => (int)value.Value == 0) && (double)order["moveSeconds"] == 0d && (double)order["standardSeconds"] == 0d,
                name + ": the button was not refused: " + order.ToString(Newtonsoft.Json.Formatting.None));
        }

        /// <summary>
        /// The game charges for drawing a weapon only once the character's hands follow the fight and no earlier change is still
        /// being shown (UnitViewHandsEquipment). A change before that is free and leaves nothing to wait for.
        /// </summary>
        private object HandsAtRest(UnitEntityData actor)
        {
            var hands = actor.View.HandsEquipment;
            System.Reflection.FieldInfo changing = hands.GetType().GetField("m_IsAnimatingWeaponsChange", Any);
            if (changing == null) throw new MissingFieldException("UnitViewHandsEquipment", "m_IsAnimatingWeaponsChange");
            return Until("the hands to follow the fight", () => hands.InCombat && !(bool)changing.GetValue(hands), 20);
        }

        private static void Prepare(ItemEntityWeapon weapon, char state)
        {
            if (state == 'W') SetState(weapon, WreckedEmpty());
            else SetRounds(weapon, state == 'L');
        }

        // ---- one case out of turns ----

        private IEnumerable<object> PriceCaseInRealTime(PriceCase item, UnitEntityData actor, UnitEntityData hostile, BlueprintAbility reload,
            ActionWords words, AmmunitionScope ammunition, JObject row, JArray photos)
        {
            Game.Instance.IsPaused = true;
            ItemEntityWeapon main = Equip(actor, Firearm(item.Main)), off = null;
            try
            {
                Prepare(main, item.MainState);
                if (item.Off != null)
                {
                    off = new ItemEntityWeapon(Firearm(item.Off));
                    actor.Body.SecondaryHand.InsertItem(off);
                    Prepare(off, item.OffState);
                }
                if (item.Rapid) AddFeat(actor, RapidReloadPistolChoice);
                if (item.Twirl) HandlingFeats(actor);
                PaperMode(actor, item.Paper);
                ammunition.Exactly(item.Ammunition ? 5 : 0, item.Ammunition ? 5 : 0, item.Ammunition ? 5 : 0);
                yield return ReachRealSeconds(0.2f);
                if (item.Sheet)
                {
                    var sheet = new JObject();
                    row["sheet"] = sheet;
                    foreach (object wait in ReadSheet(actor, reload, words, sheet, photos, item.Name == "pistol" ? "price-sheet" : null)) yield return wait;
                    JudgeControl(item.Name + ", sheet", sheet, item.Text, true, true);
                }
                Fight(actor, hostile);
                yield return HandsAtRest(actor);
                Game.Instance.IsPaused = true;
                var budget = actor.CombatState.Cooldown;
                // The weapon was put into the hand for this case; what the game may charge for that is not the reload's price.
                budget.MoveAction = 0f;
                budget.StandardAction = item.Busy ? 2f : 0f;
                ActionBarGroupSlot slot = null;
                foreach (object wait in BarButton(actor, reload, value => slot = value)) yield return wait;
                var bar = new JObject();
                row["bar"] = bar;
                foreach (object wait in ReadControl(slot.Tooltip, actor, reload, words, bar, photos, null)) yield return wait;
                JudgeControl(item.Name + ", action bar", bar, item.Text, true, false);
                // Reading the tooltip took some of that time; the click meets the whole of it.
                if (item.Busy) budget.StandardAction = 2f;
                row["standardSecondsRunningAtTheClick"] = Math.Round(budget.StandardAction, 2);
                foreach (object wait in ClickReload(slot, actor, reload, main, off, ammunition, row)) yield return wait;
                if (item.Loads == null) JudgeRefusal(item.Name, row["order"]);
                else
                {
                    string wrong = PriceDisagreement(row, words, item.Loads, item.Paper);
                    Expect(wrong == null, item.Name + ": " + wrong);
                    // An order may wait for an action that still runs; it is accepted, keeps its price and starts afterwards.
                    if (item.Busy) Expect((bool)row["order"]["buttonLit"] && (double)row["standardSecondsRunningAtTheClick"] == 2d &&
                        (double)row["order"]["secondsToAct"] >= 3d, item.Name + ": the order did not wait for the running action");
                }
                // A wrecked pistol beside one that can be loaded: only its own line says so.
                if (item.MainState == 'W' || item.OffState == 'W')
                    Expect((string)row["bar"].SelectToken("tooltipHands." + (item.MainState == 'W' ? "main" : "off") + ".price") == NotNow, item.Name + ": the wrecked pistol has a price");
            }
            finally
            {
                CloseBar();
                foreach (UnitEntityData unit in new[] { actor, hostile }) unit.CombatState.LeaveCombat();
                Game.Instance.Player.UpdateIsInCombat();
                actor.Commands.InterruptAll(true);
                if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
                main.Dispose();
                if (off != null) off.Dispose();
            }
        }

        // ---- the same button in the character's own turn ----

        /// <summary>
        /// Gives a party member what a Gunslinger learns at level 1, except choices, and a free weapon set for the firearm. At the end
        /// everything learned since is forgotten again and the character's own weapons are back in hand.
        /// </summary>
        private IDisposable LendGunslingerTraining(UnitEntityData unit)
        {
            var features = unit.Descriptor.Progression.Features;
            var toggles = unit.Descriptor.ActivatableAbilities;
            var known = new HashSet<object>(features.RawFacts.Cast<object>().Concat(toggles.RawFacts.Cast<object>()));
            int weapons = unit.Body.CurrentHandEquipmentSetIndex;
            int free = unit.Body.HandsEquipmentSets.ToList().FindIndex(set => !set.PrimaryHand.HasItem && !set.SecondaryHand.HasItem);
            if (free < 0) throw new InvalidOperationException("The main character has no free weapon set.");
            IDisposable held = tentacles.Hold("the main character's lent training", () =>
            {
                foreach (var toggle in toggles.RawFacts.Where(fact => !known.Contains(fact)).ToArray()) toggles.RemoveFact(toggle);
                foreach (var feature in features.RawFacts.Where(fact => !known.Contains(fact)).ToArray()) features.RemoveFact(feature);
                unit.Body.CurrentHandEquipmentSetIndex = weapons;
                if (features.RawFacts.Cast<object>().Concat(toggles.RawFacts.Cast<object>()).Any(fact => !known.Contains(fact)) ||
                    unit.Body.CurrentHandEquipmentSetIndex != weapons) throw new InvalidOperationException("the main character is not as before");
            });
            foreach (BlueprintFeature feature in Blueprint<BlueprintCharacterClass>("class").Progression.LevelEntries.Where(entry => entry.Level == 1)
                .SelectMany(entry => entry.Features).OfType<BlueprintFeature>().Where(feature => !(feature is IFeatureSelection))) features.AddFeature(feature);
            unit.Body.CurrentHandEquipmentSetIndex = free;
            return held;
        }

        /// <summary>
        /// One turn of turn-based combat. Nothing in it sets an action counter: what is spent was spent by the reload before. The
        /// firearm is emptied again between the orders, and feats are added, which no player can do in a turn.
        /// The character is the save's own main character: in turns, the game shows the action bar only for members of the party.
        /// The player's option "end turn automatically" is off here: with it, the game ends the turn as soon as both actions are spent,
        /// and nobody could look at the button then.
        /// </summary>
        private IEnumerable<object> PriceInOneTurn(string firearm, UnitEntityData actor, UnitEntityData hostile, BlueprintAbility reload,
            ActionWords words, AmmunitionScope ammunition, JObject row, JArray photos)
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            UnitEntityData leader = game.Player.MainCharacter.Value;
            game.IsPaused = true;
            bool endsByItself = SettingsRoot.Instance.AutoEndTurn.CurrentValue;
            IDisposable option = tentacles.Hold("the option to end turns automatically", () => SettingsRoot.Instance.AutoEndTurn.CurrentValue = endsByItself);
            ItemEntityWeapon weapon = Equip(actor, Firearm(firearm));
            try
            {
                SettingsRoot.Instance.AutoEndTurn.CurrentValue = false;
                row["turnsEndByThemselves"] = new JObject { ["before"] = endsByItself, ["inThisTurn"] = SettingsRoot.Instance.AutoEndTurn.CurrentValue };
                SetRounds(weapon, false);
                PaperMode(actor, false);
                ammunition.Exactly(5, 5, 5);
                Fight(actor, hostile);
                leader.JoinCombat();
                if (!hostile.Memory.Contains(leader)) hostile.Memory.Add(leader);
                game.Player.UpdateIsInCombat();
                yield return GameSeconds(0.6);
                yield return HandsAtRest(actor);
                // The game's turn display sometimes never finishes scrolling to the first turn. Then turn mode is started again.
                int starts = 0;
                do
                {
                    if (starts > 0)
                    {
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                        controller.Activate();
                        yield return ReachRealSeconds(2f);
                    }
                    starts++;
                    CloseTurnTutorial();
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                    controller.Activate();
                    float asked = Time.realtimeSinceStartup;
                    yield return Until("the turn display", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null && !controller.WaitingForUI.Value &&
                        controller.CurrentTurn.Status != TurnController.TurnStatus.Scrolling || Time.realtimeSinceStartup > asked + 15f, 30);
                }
                while (controller.WaitingForUI.Value && starts < 4);
                row["turnModeStarts"] = starts;
                foreach (object wait in WaitWitnessTurn(actor, controller, row, "turns")) yield return wait;
                TurnController turn = controller.CurrentTurn;
                CloseTurnTutorial();
                yield return ReachRealSeconds(0.5f);
                yield return Until("the character may act", () => actor.CombatState.CanActInCombat && turn.CanEndTurnAndNoActing(), 10);

                string first = firearm == "Musket" ? words.Full : words.Standard;
                var steps = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("fresh turn", first), new KeyValuePair<string, string>("action spent", first) };
                if (firearm != "Musket")
                {
                    steps.Add(new KeyValuePair<string, string>("Rapid Reload, move action left", words.Move));
                    steps.Add(new KeyValuePair<string, string>("Rapid Reload, both spent", words.Move));
                    steps.Add(new KeyValuePair<string, string>("paper cartridge, both spent", words.Free));
                }
                foreach (var step in steps)
                {
                    bool pays = !step.Key.EndsWith("spent", StringComparison.Ordinal) || step.Value == words.Free, paper = step.Value == words.Free;
                    string name = firearm + " in a turn, " + step.Key, expected = pays ? step.Value : step.Value + " · " + NotNow;
                    var one = new JObject();
                    row[step.Key] = one;
                    if (step.Key == "Rapid Reload, move action left") AddFeat(actor, RapidReloadPistolChoice);
                    if (paper) PaperMode(actor, true);
                    SetRounds(weapon, false);
                    Expect(controller.CurrentTurn == turn && turn.Unit == actor, name + ": the turn was over");
                    one["left"] = new JObject { ["standard"] = turn.ActionsStates.Standard.CanUseAbility, ["move"] = turn.ActionsStates.Move.CanUseAbility,
                        ["free"] = turn.ActionsStates.Free.CanUseAbility, ["standardAction"] = actor.HasStandardAction(), ["moveAction"] = actor.HasMoveAction() };
                    ActionBarGroupSlot slot = null;
                    foreach (object wait in BarButton(actor, reload, value => slot = value)) yield return wait;
                    var bar = new JObject();
                    one["bar"] = bar;
                    foreach (object wait in ReadControl(slot.Tooltip, actor, reload, words, bar, photos,
                        "price-turn-" + firearm.ToLowerInvariant() + "-" + row.Count)) yield return wait;
                    JudgeControl(name, bar, expected, true, false);
                    foreach (object wait in ClickReload(slot, actor, reload, weapon, null, ammunition, one)) yield return wait;
                    game.IsPaused = false;
                    yield return Until("the character to be idle", () => actor.Commands.Empty && turn.CanEndTurnAndNoActing(), 15);
                    one["order"]["noMoveLeft"] = !turn.ActionsStates.Move.CanUseAbility;
                    if (!pays) JudgeRefusal(name, one["order"]);
                    else
                    {
                        string wrong = PriceDisagreement(one, words, "main", paper);
                        Expect(wrong == null, name + ": " + wrong);
                    }
                }
                CloseBar();
                // The sheet has no button that goes dark, so its text alone has to say it.
                PaperMode(actor, false);
                SetRounds(weapon, false);
                var sheet = new JObject();
                row["sheet, action spent"] = sheet;
                foreach (object wait in ReadSheet(actor, reload, words, sheet, photos, null)) yield return wait;
                JudgeControl(firearm + " in a turn, sheet", sheet, (firearm == "Musket" ? words.Full : words.Move) + " · " + NotNow, true, true);
            }
            finally
            {
                CloseBar();
                foreach (UnitEntityData unit in new[] { actor, hostile, leader }) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                actor.Commands.InterruptAll(true);
                Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Retain();
                try { if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false); }
                finally { Kingmaker.Items.Slots.ItemSlot.IgnoreLock.Release(); }
                weapon.Dispose();
                option.Dispose();
            }
            game.IsPaused = false;
            yield return GameSeconds(0.5);
        }

        private IEnumerator<object> ReloadPriceText()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            var photos = new JArray();
            Record["reloadPriceText"] = rows;
            Record["screenshots"] = photos;
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            var words = new ActionWords();
            string free = words.Free, move = words.Move, standard = words.Standard, full = words.Full;
            Record["nativeTexts"] = new JArray(free, move, standard, full);
            FindProjectileLane(out Vector3 from, out Vector3 _);
            UnitEntityData actor = Gunslinger("ReloadPrice", from, 1, 14);
            actor.IsBrainActive = false;
            UnitEntityData hostile = Dummy(actor, from + actor.OrientationDirection * 4f);
            yield return Until("the hostile to join", () => hostile.IsInState, 15);
            bool turnBased = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            Record["turnBasedModeBefore"] = turnBased;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            var ammunition = new AmmunitionScope();
            var silenced = SilenceOthers();
            try
            {
                var cases = new[]
                {
                    new PriceCase { Name = "pistol", Text = standard, Sheet = true },
                    new PriceCase { Name = "pistol, another action still runs", Text = standard, Busy = true },
                    new PriceCase { Name = "musket", Main = "Musket", Text = full, Sheet = true },
                    new PriceCase { Name = "loaded pistol", MainState = 'L', Text = NotNow, Loads = null, Sheet = true },
                    new PriceCase { Name = "no ammunition", Ammunition = false, Text = NotNow, Loads = null, Sheet = true },
                    new PriceCase { Name = "two loaded pistols", Off = "Pistol", MainState = 'L', OffState = 'L', Text = NotNow, Loads = null },
                    // Two pistols leave no hand for loading unless Gun Twirling and Quick Draw put one away and draw it again for free.
                    new PriceCase { Name = "off hand empty", Off = "Pistol", MainState = 'L', Text = NotNow, Loads = null, Sheet = true },
                    new PriceCase { Name = "main hand empty", Off = "Pistol", OffState = 'L', Text = NotNow, Loads = null },
                    new PriceCase { Name = "main hand empty, Gun Twirling", Twirl = true, Off = "Pistol", OffState = 'L', Text = standard },
                    new PriceCase { Name = "off hand empty, Gun Twirling", Twirl = true, Off = "Pistol", MainState = 'L', Text = standard, Loads = "off", Sheet = true },
                    new PriceCase { Name = "pistol, Rapid Reload", Rapid = true, Text = move, Sheet = true },
                    new PriceCase { Name = "main hand empty, Rapid Reload", Rapid = true, Off = "Pistol", OffState = 'L', Text = move },
                    new PriceCase { Name = "off hand empty, Rapid Reload", Rapid = true, Off = "Pistol", MainState = 'L', Text = move, Loads = "off" },
                    new PriceCase { Name = "main hand wrecked, off hand empty", Rapid = true, Off = "Pistol", MainState = 'W', Text = move, Loads = "off" },
                    new PriceCase { Name = "off hand wrecked, main hand empty", Rapid = true, Off = "Pistol", OffState = 'W', Text = move },
                    new PriceCase { Name = "pistol, paper cartridge", Rapid = true, Paper = true, Text = free, Sheet = true },
                    new PriceCase { Name = "main hand empty, paper cartridge", Rapid = true, Paper = true, Off = "Pistol", OffState = 'L', Text = free },
                    new PriceCase { Name = "off hand empty, paper cartridge", Rapid = true, Paper = true, Off = "Pistol", MainState = 'L', Text = free, Loads = "off" },
                    new PriceCase { Name = "both hands empty, paper cartridge", Rapid = true, Paper = true, Off = "Pistol", Text = free }
                };
                foreach (PriceCase item in cases)
                {
                    PriceCase one = item;
                    var row = new JObject();
                    rows[one.Name] = row;
                    foreach (object wait in Round2Step(one.Name, rows, () => PriceCaseInRealTime(one, actor, hostile, reload, words, ammunition, row, photos))) yield return wait;
                    Expect(rows[one.Name + "Fault"] == null, one.Name + ": " + rows[one.Name + "Fault"]);
                }

                foreach (string firearm in new[] { "Pistol", "Musket" })
                {
                    string kind = firearm, name = kind + " in a turn";
                    var row = new JObject();
                    rows[name] = row;
                    UnitEntityData member = Game.Instance.Player.MainCharacter.Value;
                    using (LendGunslingerTraining(member))
                        foreach (object wait in Round2Step(name, rows, () => PriceInOneTurn(kind, member, hostile, reload, words, ammunition, row, photos))) yield return wait;
                    Expect(rows[name + "Fault"] == null, name + ": " + rows[name + "Fault"]);
                }

                // Altered copies of this run's own records: a wrong price must not pass the comparison above.
                var turns = (JObject)rows["Pistol in a turn"];
                Action<string, string, Action<JObject>> altered = (name, step, alter) =>
                {
                    var copy = turns[step] == null ? null : (JObject)turns[step].DeepClone();
                    string wrong = null;
                    bool complete = copy != null && copy["order"] != null && (bool?)copy["order"]["commandCreated"] == true;
                    if (complete)
                    {
                        alter(copy);
                        wrong = PriceDisagreement(copy, words, "main", false);
                    }
                    rows["altered copy: " + name] = wrong ?? (complete ? "accepted" : "no record to alter");
                    Expect(wrong != null, "altered copy, " + name + ": not rejected");
                };
                altered("a move action shown as free", "Rapid Reload, move action left", copy => copy["bar"]["tooltipPrice"] = free);
                altered("a free order beside a shown move action", "Rapid Reload, move action left", copy => copy["order"]["price"] = free);
                altered("a move order that took nothing", "Rapid Reload, move action left", copy => copy["order"]["moveSeconds"] = 0d);
                altered("a standard action shown as a full round", "fresh turn", copy => copy["bar"]["tooltipPrice"] = full);
                altered("the other hand's pistol", "fresh turn", copy => copy["order"]["firearm"] = "off");

                // Another ability keeps the game's own line on both routes.
                var deadeye = Blueprint<BlueprintAbility>("deadeye");
                var control = new JObject { ["bar"] = new JObject(), ["sheet"] = new JObject() };
                rows["Deadeye"] = control;
                foreach (object wait in Round2Step("Deadeye", rows, () => OtherAbility(actor, deadeye, words, control, photos))) yield return wait;
                Expect(rows["DeadeyeFault"] == null, "Deadeye: " + rows["DeadeyeFault"]);
            }
            finally
            {
                ammunition.Dispose();
                Restore(silenced);
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turnBased;
                foreach (UnitEntityData unit in new[] { actor, hostile }) unit.CombatState.LeaveCombat();
                Game.Instance.Player.UpdateIsInCombat();
                observer.Units.Remove(hostile);
                RemoveWitness(hostile);
                spawned.Remove(hostile);
                RemoveWitness(actor);
                spawned.Remove(actor);
            }
        }

        private IEnumerable<object> OtherAbility(UnitEntityData actor, BlueprintAbility ability, ActionWords words, JObject row, JArray photos)
        {
            Game.Instance.IsPaused = true;
            ActionBarGroupSlot slot = null;
            foreach (object wait in BarButton(actor, ability, value => slot = value)) yield return wait;
            foreach (object wait in ReadControl(slot.Tooltip, actor, ability, words, (JObject)row["bar"], photos, null)) yield return wait;
            JudgeControl("Deadeye, action bar", (JObject)row["bar"], words.Free, false, false);
            foreach (object wait in ReadSheet(actor, ability, words, (JObject)row["sheet"], photos, null)) yield return wait;
            JudgeControl("Deadeye, sheet", (JObject)row["sheet"], words.Free, false, true);
        }
    }
}
