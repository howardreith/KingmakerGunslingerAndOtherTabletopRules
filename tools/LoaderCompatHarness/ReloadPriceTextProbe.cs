using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "reloadPriceText": the casting time Reload Firearm shows in the game's own description window, opened for the ability on
    /// the character sheet and for the one on the action bar, beside the command the game builds for it at that moment, the
    /// attack preview's "Next reload" line of each hand and what the reload then really costs in a fight. Both hands of a
    /// stock pair hold the same kind of pistol, the only one-handed firearm, so two different hand prices cannot be set up.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class PriceCase
        {
            internal string Name, Main = "Pistol", Off, Text;
            internal bool Rapid, Paper, Twirl, MainLoaded, OffLoaded, Ammunition = true;
        }

        private static string Shown(string text) => Regex.Replace(text ?? "", "<[^>]+>", "").Trim();

        private IEnumerable<object> Described(TooltipData data, JObject row)
        {
            var controller = Game.Instance.UI.DescriptionController;
            controller.HandleOpenDescription(data);
            yield return ReachRealSeconds(0.4f);
            string[] texts = controller.DescWindow.GetComponentsInChildren<TextMeshProUGUI>(false).Select(text => Shown(text.text))
                .Where(text => text.Length > 0).ToArray();
            row["texts"] = new JArray(texts.Take(30).Select(text => (object)(text.Length > 160 ? text.Substring(0, 160) : text)).ToArray());
            row["open"] = controller.DescWindow.gameObject.activeInHierarchy;
            controller.HandleCloseDescriptionWindow(controller.DescWindow);
            yield return ReachRealSeconds(0.2f);
        }

        /// <summary>The attack preview's own line for one held firearm, and whether that firearm is empty.</summary>
        private static JObject HandLine(UnitEntityData actor, ItemEntityWeapon weapon)
        {
            object hand = Product("KingmakerGunslinger.Firing.FirearmAttackPreview").GetMethod("Describe", Any).Invoke(null, new object[] { actor, weapon });
            return new JObject { ["label"] = (string)Member(hand, "Label"), ["action"] = Member(hand, "Action").ToString(), ["available"] = (bool)Member(hand, "Available") };
        }

        /// <summary>
        /// The reload ordered in a real-time fight: first the line while an earlier action still runs down, then what the
        /// order takes from the action budget and the supplies.
        /// </summary>
        private IEnumerable<object> PaidReload(UnitEntityData actor, UnitEntityData hostile, Ability fact, string price, bool full, bool paper,
            AmmunitionScope ammunition, JObject row)
        {
            var paid = new JObject();
            row["paid"] = paid;
            string name = row.Path;
            Fight(actor, hostile);
            yield return HandsFollowTheFight(actor);
            Game.Instance.IsPaused = true;
            Kingmaker.Controllers.Combat.UnitCombatState.Cooldowns budget = actor.CombatState.Cooldown;
            budget.StandardAction = 5f;
            budget.MoveAction = 2.5f;
            var busy = new JObject();
            paid["whileAnotherActionRuns"] = busy;
            foreach (object wait in Described(new TooltipData { Type = TooltipType.Ability, AbilityData = new AbilityData(fact) }, busy)) yield return wait;
            Expect(busy["texts"].Any(text => (string)text == price), name + ": the price is not shown while another action runs");
            // The weapon was put into the hand for this case; what the game may charge for that is not the reload's price.
            yield return HandsFollowTheFight(actor);
            Game.Instance.IsPaused = true;
            paid["beforeTheOrder"] = new JObject { ["move"] = budget.MoveAction, ["standard"] = budget.StandardAction };
            budget.StandardAction = 0f;
            budget.MoveAction = 0f;

            JObject stock = ammunition.Counts();
            var command = new UnitUseAbility(new AbilityData(fact), new TargetWrapper(actor));
            paid["availableAtTheOrder"] = command.Spell.IsAvailable;
            actor.Commands.InterruptAll(true);
            actor.Commands.Run(command);
            float move = 0f, standard = 0f;
            Game.Instance.IsPaused = false;
            yield return Until("the ordered reload", () =>
            {
                move = Math.Max(move, budget.MoveAction);
                standard = Math.Max(standard, budget.StandardAction);
                return command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);
            }, 25);
            yield return GameSeconds(0.2);
            Game.Instance.IsPaused = true;
            JObject left = ammunition.Counts();
            paid["result"] = command.Result.ToString();
            paid["moveSeconds"] = Math.Round(move, 2);
            paid["standardSeconds"] = Math.Round(standard, 2);
            paid["fullRound"] = full;
            paid["spent"] = new JObject(stock.Properties().Select(value => new JProperty(value.Name, (int)value.Value - (int)left[value.Name])));
            bool costsMove = move > 0.1f, costsStandard = standard > 0.1f;
            Expect(command.Result == UnitCommand.ResultType.Success, name + ": the reload ended with " + command.Result);
            // In real time the game itself lets every free command take the same three seconds of the move action as a move command
            // (UnitActionController.UpdateCooldowns); only in turns is it free of charge. So neither may touch the standard action.
            Expect(command.Type == UnitCommand.CommandType.Free || command.Type == UnitCommand.CommandType.Move
                ? costsMove && move <= 3f && !costsStandard : costsStandard, name + ": the window says " + price + ", the reload took " + move + " s of move and " + standard + " s of standard action");
            Expect((int)paid["spent"]["paperCartridges"] == (paper ? 1 : 0) && (int)paid["spent"]["blackPowder"] == (paper ? 0 : 1) &&
                (int)paid["spent"]["leadBalls"] == (paper ? 0 : 1), name + ": spent " + paid["spent"].ToString(Newtonsoft.Json.Formatting.None));
            foreach (UnitEntityData unit in new[] { actor, hostile }) unit.CombatState.LeaveCombat();
            Game.Instance.Player.UpdateIsInCombat();
        }

        /// <summary>
        /// The game charges for drawing a weapon only once the character's hands follow the fight and no earlier change is still
        /// being shown (UnitViewHandsEquipment). A change before that is free and leaves nothing to wait for.
        /// </summary>
        private object HandsFollowTheFight(UnitEntityData actor)
        {
            var hands = actor.View.HandsEquipment;
            System.Reflection.FieldInfo changing = hands.GetType().GetField("m_IsAnimatingWeaponsChange", Any);
            if (changing == null) throw new MissingFieldException("UnitViewHandsEquipment", "m_IsAnimatingWeaponsChange");
            return Until("the hands to follow the fight", () => hands.InCombat && !(bool)changing.GetValue(hands), 20);
        }

        private IEnumerator<object> ReloadPriceText()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["reloadPriceText"] = rows;
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            string free = UIUtilityTexts.GetActionText(UnitCommand.CommandType.Free, false), move = UIUtilityTexts.GetActionText(UnitCommand.CommandType.Move, false),
                standard = UIUtilityTexts.GetActionText(UnitCommand.CommandType.Standard, false), full = UIUtilityTexts.GetActionText(UnitCommand.CommandType.Standard, true);
            const string none = "Unavailable";
            Record["nativeTexts"] = new JArray(free, move, standard, full);
            FindProjectileLane(out Vector3 from, out Vector3 _);
            UnitEntityData actor = Gunslinger("ReloadPrice", from, 1, 14);
            actor.IsBrainActive = false;
            UnitEntityData hostile = Dummy(actor, from + actor.OrientationDirection * 4f);
            yield return Until("the hostile to join", () => hostile.IsInState, 15);
            bool turnBased = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            Record["turnBasedModeBefore"] = turnBased;
            Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            var ammunition = new AmmunitionScope();
            try
            {
                foreach (PriceCase item in new[]
                {
                    new PriceCase { Name = "pistol", Text = standard },
                    new PriceCase { Name = "musket", Main = "Musket", Text = full },
                    new PriceCase { Name = "loaded pistol", MainLoaded = true, Text = none },
                    new PriceCase { Name = "no ammunition", Ammunition = false, Text = none },
                    new PriceCase { Name = "pistol, Rapid Reload", Rapid = true, Text = move },
                    new PriceCase { Name = "pistol, Rapid Reload, paper", Rapid = true, Paper = true, Text = free },
                    new PriceCase { Name = "two loaded pistols", Rapid = true, Paper = true, Off = "Pistol", MainLoaded = true, OffLoaded = true, Text = none },
                    new PriceCase { Name = "off hand empty", Rapid = true, Paper = true, Off = "Pistol", MainLoaded = true, Text = none },
                    new PriceCase { Name = "main hand empty", Rapid = true, Paper = true, Off = "Pistol", OffLoaded = true, Text = none },
                    // Two pistols leave no hand for loading unless Gun Twirling and Quick Draw put one away and draw it again for free.
                    new PriceCase { Name = "off hand empty, Gun Twirling", Rapid = true, Paper = true, Twirl = true, Off = "Pistol", MainLoaded = true, Text = free },
                    new PriceCase { Name = "main hand empty, Gun Twirling", Rapid = true, Paper = true, Twirl = true, Off = "Pistol", OffLoaded = true, Text = free }
                })
                {
                    var row = new JObject();
                    rows[item.Name] = row;
                    ItemEntityWeapon main = Equip(actor, Firearm(item.Main)), off = null;
                    SetRounds(main, item.MainLoaded);
                    if (item.Off != null)
                    {
                        off = new ItemEntityWeapon(Firearm(item.Off));
                        actor.Body.SecondaryHand.InsertItem(off);
                        SetRounds(off, item.OffLoaded);
                    }
                    if (item.Rapid) AddFeat(actor, RapidReloadPistolChoice);
                    if (item.Twirl) HandlingFeats(actor);
                    PaperMode(actor, item.Paper);
                    ammunition.Exactly(item.Ammunition ? 5 : 0, item.Ammunition ? 5 : 0, item.Ammunition ? 5 : 0);
                    yield return ReachRealSeconds(0.2f);
                    Ability fact = actor.Descriptor.Abilities.GetAbility(reload);
                    var data = new AbilityData(fact);
                    bool available = data.IsAvailable;
                    var command = new UnitUseAbility(data, new TargetWrapper(actor));
                    string price = !available ? none : UIUtilityTexts.GetActionText(command.Type, new AbilityData(fact).RequireFullRoundAction);
                    row["available"] = available;
                    row["commandType"] = command.Type.ToString();
                    row["priceOfTheCommand"] = price;
                    Expect(price == item.Text, item.Name + ": the game would charge " + price + ", the case expects " + item.Text);
                    foreach (string route in new[] { "sheet", "bar" })
                    {
                        var shown = new JObject();
                        row[route] = shown;
                        foreach (object wait in Described(route == "sheet" ? new TooltipData { Type = TooltipType.Ability, Ability = fact } :
                            new TooltipData { Type = TooltipType.Ability, AbilityData = new AbilityData(fact) }, shown)) yield return wait;
                        string[] texts = shown["texts"].Select(text => (string)text).ToArray();
                        string[] prices = texts.Where(text => new[] { free, move, standard, full, none }.Contains(text)).ToArray();
                        shown["castingTime"] = new JArray(prices);
                        Expect((bool)shown["open"] && prices.Length == 1 && prices[0] == price,
                            item.Name + ", " + route + ": the window says " + string.Join("/", prices) + ", the game would charge " + price);
                    }
                    row["mainHand"] = HandLine(actor, main);
                    if (off != null) row["offHand"] = HandLine(actor, off);
                    if (available)
                    {
                        // The hand that would be loaded has the same price in its own line.
                        JToken eligible = row[item.MainLoaded ? "offHand" : "mainHand"];
                        string action = !new AbilityData(fact).RequireFullRoundAction ? command.Type.ToString() : "FullRound";
                        Expect((bool)eligible["available"] && (string)eligible["action"] == action, item.Name + ": the hand's line says " +
                            eligible.ToString(Newtonsoft.Json.Formatting.None) + ", the command costs " + action);
                        foreach (object wait in PaidReload(actor, hostile, fact, price, action == "FullRound", item.Paper, ammunition, row)) yield return wait;
                    }
                    actor.Body.PrimaryHand.RemoveItem(false);
                    main.Dispose();
                    if (off != null)
                    {
                        actor.Body.SecondaryHand.RemoveItem(false);
                        off.Dispose();
                    }
                }

                // Another ability keeps the game's own line on both routes.
                var other = actor.Descriptor.Abilities.GetAbility(Blueprint<BlueprintAbility>("deadeye"));
                var control = new JObject();
                rows["Deadeye"] = control;
                foreach (string route in new[] { "sheet", "bar" })
                {
                    var shown = new JObject();
                    control[route] = shown;
                    foreach (object wait in Described(route == "sheet" ? new TooltipData { Type = TooltipType.Ability, Ability = other } :
                        new TooltipData { Type = TooltipType.Ability, AbilityData = new AbilityData(other) }, shown)) yield return wait;
                    Expect(shown["texts"].Any(text => (string)text == free) && !shown["texts"].Any(text => (string)text == none), "Deadeye, " + route + ": the line changed");
                }
            }
            finally
            {
                ammunition.Dispose();
                Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turnBased;
                foreach (UnitEntityData unit in new[] { actor, hostile }) unit.CombatState.LeaveCombat();
                Game.Instance.Player.UpdateIsInCombat();
                observer.Units.Remove(hostile);
                RemoveWitness(hostile);
                spawned.Remove(hostile);
                var controller = Game.Instance.UI.DescriptionController;
                if (controller.DescWindow.gameObject.activeInHierarchy) controller.HandleCloseDescriptionWindow(controller.DescWindow);
                RemoveWitness(actor);
                spawned.Remove(actor);
            }
        }
    }
}
