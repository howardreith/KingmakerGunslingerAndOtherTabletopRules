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
    /// the character sheet and for the one on the action bar, beside the command the game builds for it at that moment.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class PriceCase
        {
            internal string Name, Main = "Pistol", Off, Text;
            internal bool Rapid, Paper, MainLoaded, OffLoaded, Ammunition = true;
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
                    new PriceCase { Name = "off hand empty", Rapid = true, Paper = true, Off = "Pistol", MainLoaded = true, Text = null },
                    new PriceCase { Name = "main hand empty", Rapid = true, Paper = true, Off = "Pistol", OffLoaded = true, Text = null }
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
                    Expect(item.Text == null ? available : price == item.Text, item.Name + ": the game would charge " + price + ", the case expects " + item.Text);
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
                var controller = Game.Instance.UI.DescriptionController;
                if (controller.DescWindow.gameObject.activeInHierarchy) controller.HandleCloseDescriptionWindow(controller.DescWindow);
                RemoveWitness(actor);
                spawned.Remove(actor);
            }
        }
    }
}
