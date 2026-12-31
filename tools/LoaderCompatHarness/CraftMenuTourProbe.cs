using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedMenuTour": the crafting mod's window from its first grid to its last button, as a player reaches it. New
    /// firearms, the three ammunition batches, enchantments on a pistol, a recipe only the Supplement has, and scrolls of
    /// this mod's spells. Timed work is finished by ordinary game time and a rest.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ArcheryExpertise = "344aa98b08434ab41a630c31894d9d7e";

        private sealed class Visit
        {
            internal string Offer, Pressed;
            internal string[] Labels;
            internal Dictionary<string, string[]> Options;
            internal long Paid;
            internal int Dc => int.Parse(Regex.Match(Labels.FirstOrDefault(value => value.StartsWith("Base Crafting DC: ", StringComparison.Ordinal)) ?? "DC: -1", "-?\\d+$").Value);
            internal long Price => Offer == null && Pressed == null ? -1 : long.Parse(Regex.Match(Pressed ?? Offer, " for (\\d+) ").Groups[1].Value);
        }

        private static string CraftText(string key) => (string)CraftMain().GetMethods(CraftAny).Single(value => value.Name == "L10NFormat" && value.GetParameters()[0].ParameterType == typeof(string)).Invoke(null, new object[] { key, new object[0] });

        private IEnumerable<object> InMenu(JObject row, string section, Dictionary<string, string> picks, bool buy, Visit visit, Action draw = null, string named = null)
        {
            CraftMenu menu = CraftMenu.Open(CraftMain(), section, draw);
            foreach (KeyValuePair<string, string> pick in picks) menu.Picks[pick.Key] = pick.Value;
            menu.Press = named;
            menu.Buy = buy;
            long money = Game.Instance.Player.Money;
            yield return Until("the crafting menu", () => menu.Failure != null || menu.Pressed != null || menu.Repaints > 14, 20);
            menu.Close();
            visit.Labels = menu.Labels.ToArray();
            visit.Options = menu.Options;
            visit.Offer = menu.Offer;
            visit.Pressed = menu.Pressed;
            visit.Paid = money - Game.Instance.Player.Money;
            row["labels"] = new JArray(visit.Labels.Where(value => value.Length < 300));
            row["offer"] = visit.Pressed ?? visit.Offer;
            row["pressed"] = visit.Pressed != null;
            row["paid"] = visit.Paid;
            row["menuError"] = menu.Failure;
            row["passStoppedByTheOrder"] = menu.AfterPress;
            Expect(menu.Failure == null, "the crafting menu failed: " + menu.Failure);
        }

        private static string DataName(object data) => CraftText((string)Member(data, "NameId"));

        private static Dictionary<string, string> Mundane(UnitEntityData crafter, object data, string item, string craft)
        {
            string parent = (string)Member(data, "ParentNameId");
            var picks = new Dictionary<string, string> { { "Crafter: ", "~" + crafter.CharacterName }, { "Mundane Crafting: ", parent == null ? DataName(data) : CraftText(parent) }, { "Item: ", item } };
            if (parent != null) picks[CraftText(parent) + ": "] = DataName(data);
            if (craft != null) picks["Craft: "] = craft;
            return picks;
        }

        /// <summary>The way to one enchantment of a held weapon.</summary>
        private static Dictionary<string, string> Magic(UnitEntityData crafter, object data, ItemEntityWeapon item, string enchantment)
        {
            var picks = new Dictionary<string, string> { { "Crafter: ", "~" + crafter.CharacterName }, { "Crafting: ", DataName(data) }, { "Item location", "#0" }, { "Item: ", item.Name } };
            Array slots = (Array)Member(data, "Slots");
            if (slots.Length > 1) picks["Item type"] = "#" + slots.Cast<object>().ToList().FindIndex(value => value.ToString() == "Weapon");
            object recipe = ((IEnumerable)Member(data, "Recipes")).Cast<object>().FirstOrDefault(value => ((IEnumerable)Member(value, "Enchantments") ?? new object[0]).Cast<BlueprintItemEnchantment>().Any(one => one.AssetGuid == enchantment));
            if (recipe == null) throw new InvalidOperationException(Member(data, "Name") + " has no recipe for " + enchantment);
            string parent = (string)Member(recipe, "ParentNameId"), name = (string)Member(recipe, "NameId");
            picks["Enchantment: "] = parent ?? name;
            if (parent != null) picks[parent + ": "] = name;
            // The grid for the level has no name of its own; the first entry is the next level.
            picks[""] = "#0";
            return picks;
        }

        private static JObject SettingsNow()
        {
            object settings = CraftSettings();
            return new JObject(settings.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).OrderBy(value => value.Name, StringComparer.Ordinal).Select(value => new JProperty(value.Name, value.GetValue(settings).ToString())));
        }

        private static void Setting(string name, object value)
        {
            object settings = CraftSettings();
            settings.GetType().GetField(name, CraftAny).SetValue(settings, value);
        }

        /// <summary>Days pass and the character rests; the crafting mod does the work of those days from the game's own rest.</summary>
        private static void RestDays(UnitEntityData crafter, double days)
        {
            Game.Instance.AdvanceGameTime(TimeSpan.FromDays(days));
            Kingmaker.Controllers.Rest.RestController.ApplyRest(crafter.Descriptor);
        }

        private IEnumerator<object> CraftedMenuTour()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            ModifiableValue world = main.Stats.GetStat(StatType.SkillKnowledgeWorld), arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int worldBefore = world.BaseValue, arcanaBefore = arcana.BaseValue;
            JObject settingsBefore = SettingsNow();
            Record["settings"] = settingsBefore;
            Record["resting"] = "RestController.ApplyRest after AdvanceGameTime";
            Setting("CraftingCostsNoGold", false);
            Setting("CraftingTakesNoTime", false);
            Setting("IgnoreCraftingFeats", false);
            JObject plainSettings = SettingsNow();
            IList projects = Projects(main, out object timer);
            Expect(projects.Count == 0, "the fixture already has crafting projects");
            var steps = new List<KeyValuePair<string, Func<JObject, IEnumerable<object>>>>
            {
                new KeyValuePair<string, Func<JObject, IEnumerable<object>>>("newPistol", row => TourPistol(row, main, world, projects)),
                new KeyValuePair<string, Func<JObject, IEnumerable<object>>>("ammunition", row => TourAmmunition(row, main, world, projects)),
                new KeyValuePair<string, Func<JObject, IEnumerable<object>>>("enchantments", row => TourMagic(row, main, arcana, projects)),
                new KeyValuePair<string, Func<JObject, IEnumerable<object>>>("spellItems", row => TourSpells(row))
            };
            try
            {
                foreach (KeyValuePair<string, Func<JObject, IEnumerable<object>>> step in steps)
                {
                    var row = new JObject();
                    Record[step.Key] = row;
                    foreach (object w in step.Value(row)) yield return w;
                    row["settingsAfter"] = JToken.DeepEquals(plainSettings, SettingsNow());
                    Expect((bool)row["settingsAfter"], step.Key + " left the crafting mod's settings changed: " + SettingsNow());
                    foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                    foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                }
            }
            finally
            {
                world.BaseValue = worldBefore;
                arcana.BaseValue = arcanaBefore;
                object settings = CraftSettings();
                foreach (JProperty value in settingsBefore.Properties())
                {
                    FieldInfo field = settings.GetType().GetField(value.Name, CraftAny);
                    field.SetValue(settings, Convert.ChangeType((string)value.Value, field.FieldType));
                }
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        /// <summary>A new pistol: what the list holds, its DC, work that is too hard, slow progress, and the finished gun.</summary>
        private IEnumerable<object> TourPistol(JObject row, UnitEntityData main, ModifiableValue world, IList projects)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            BlueprintItemWeapon pistol = Firearm("Pistol");
            object data = CraftData("CraftMundaneKMGFirearms");
            var look = new Visit();
            var seen = new JObject();
            row["list"] = seen;
            foreach (object w in InMenu(seen, "CraftMundaneItemsSection", Mundane(main, data, pistol.Name, null), false, look)) yield return w;
            seen["items"] = new JArray(look.Options["Item: "]);
            seen["dc"] = look.Dc;
            string[] barred = NamedWeaponBonuses().Select(value => value.Weapon.Name).Concat(new[] { "AdvancedRifle", "AdvancedRevolver" }.Select(kind => Firearm(kind).Name)).ToArray();
            Expect(look.Dc == 18 && look.Options["Item: "].Contains(pistol.Name) && !look.Options["Item: "].Intersect(barred).Any() && look.Paid == 0, "the list of new firearms is wrong: " + seen);

            // A check of 8 against the DC of 18.
            world.BaseValue += -2 - world.ModifiedValue;
            int count = bag.Count(pistol);
            var order = new Visit();
            var bought = new JObject();
            row["order"] = bought;
            foreach (object w in InMenu(bought, "CraftMundaneItemsSection", Mundane(main, data, pistol.Name, null), true, order)) yield return w;
            Expect(order.Pressed != null && order.Paid == order.Price && order.Price > 0 && projects.Count == 1 && bag.Count(pistol) == count, "ordering a pistol did not queue one paid project: " + bought);
            if (projects.Count != 1) yield break;
            object project = projects[0];
            bought["target"] = (int)Member(project, "TargetCost");
            bought["listedValue"] = pistol.Cost;
            RestDays(main, 3);
            var hard = new JObject { ["progress"] = (int)Member(project, "Progress"), ["message"] = (string)Member(project, "LastMessage"), ["skill"] = world.ModifiedValue };
            row["tooHard"] = hard;
            Expect((int)hard["progress"] == 0 && projects.Count == 1 && ((string)hard["message"]).Contains("18"), "work with a check of " + (10 + world.ModifiedValue) + " against 18 was not refused: " + hard);

            // Enough skill, one day: some progress. Then the rest of it.
            world.BaseValue += 20 - world.ModifiedValue;
            RestDays(main, 1);
            int first = (int)Member(project, "Progress");
            var worked = new JObject { ["afterOneDay"] = first, ["skill"] = world.ModifiedValue, ["targetCost"] = (int)Member(project, "TargetCost") };
            row["progress"] = worked;
            Expect(first > 0 && first < (int)worked["targetCost"] && projects.Count == 1 && bag.Count(pistol) == count, "one day of work: " + worked);
            world.BaseValue += 90 - world.ModifiedValue;
            for (int rest = 1; rest < 7 && projects.Count > 0; rest++) { RestDays(main, 5); worked["restsAfterThat"] = rest; }
            worked["made"] = bag.Count(pistol) - count;
            Expect(projects.Count == 0 && (int)worked["made"] == 1, "the pistol was not finished by ordinary days: " + worked);
            ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().LastOrDefault(value => ReferenceEquals(value.Blueprint, pistol));
            worked["state"] = made == null ? null : Held(made);
            Expect(made != null && (string)worked["state"]["load"] == "empty" && (string)worked["state"]["condition"] == "Normal" && (string)worked["state"]["owner"] == null, "the new pistol is not an empty, sound one: " + worked);

            // Cancelling returns the price.
            var second = new Visit();
            var cancelled = new JObject();
            row["cancelled"] = cancelled;
            long purse = Game.Instance.Player.Money;
            foreach (object w in InMenu(cancelled, "CraftMundaneItemsSection", Mundane(main, data, pistol.Name, null), true, second)) yield return w;
            if (projects.Count == 1) CraftCall("CancelCraftingProject", projects[0]);
            cancelled["purseChange"] = Game.Instance.Player.Money - purse;
            Expect(second.Paid > 0 && projects.Count == 0 && (long)cancelled["purseChange"] == 0, "the cancelled pistol was not refunded: " + cancelled);

            // Not enough gold: a price, but no button.
            long all = Game.Instance.Player.Money;
            Game.Instance.Player.SpendMoney(all);
            var poor = new Visit();
            var broke = new JObject();
            row["withoutGold"] = broke;
            foreach (object w in InMenu(broke, "CraftMundaneItemsSection", Mundane(main, data, pistol.Name, null), true, poor)) yield return w;
            Game.Instance.Player.GainMoney(all);
            Expect(poor.Pressed == null && poor.Offer == null && projects.Count == 0, "a pistol can be ordered without gold: " + broke);
        }

        /// <summary>The three batches of twenty, each at DC 15: at once, and one of them by work.</summary>
        private IEnumerable<object> TourAmmunition(JObject row, UnitEntityData main, ModifiableValue world, IList projects)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            object data = CraftData("KMGFirearmAmmunition");
            world.BaseValue += 20 - world.ModifiedValue;
            BlueprintItem[] items = new[] { "BlackPowder", "LeadBall", "PaperCartridge" }.Select(name => (BlueprintItem)Member(ProductStatic(Bootstrap, "BasicAmmunition"), name)).ToArray();
            var list = new Visit();
            var offered = new JObject();
            row["list"] = offered;
            string craft = "Craft: ";
            foreach (object w in InMenu(offered, "CraftMundaneItemsSection", new Dictionary<string, string> { { "Crafter: ", "~" + main.CharacterName }, { "Mundane Crafting: ", DataName(data) } }, false, list)) yield return w;
            offered["options"] = new JObject(list.Options.Select(value => new JProperty(value.Key.Length == 0 ? "(none)" : value.Key, new JArray(value.Value))));
            // This mod shows its recipes in the crafting mod's own grid; find the grid that names all three.
            string grid = list.Options.FirstOrDefault(value => items.All(item => value.Value.Any(text => text.Contains(item.Name)))).Key;
            Expect(grid != null && list.Dc == 15, "the ammunition panel does not list the three batches at DC 15: " + offered);
            if (grid == null) yield break;
            craft = grid;
            // Cartridges only a Gun Chemist makes have no recipe here.
            CraftFixture special = Crafting();
            Expect(!list.Options.Values.SelectMany(value => value).Any(text => text.Contains(special.Flare.Name) || text.Contains(special.Dragon.Name)), "the crafting mod sells a Gun Chemist's cartridges");
            foreach (BlueprintItem item in items)
                foreach (bool instant in new[] { true, false })
                {
                    var step = new JObject();
                    row[item.Name + (instant ? " at once" : " by work")] = step;
                    int count = bag.Count(item);
                    Setting("CraftingTakesNoTime", instant);
                    var order = new Visit();
                    foreach (object w in InMenu(step, "CraftMundaneItemsSection", new Dictionary<string, string> { { "Crafter: ", "~" + main.CharacterName }, { "Mundane Crafting: ", DataName(data) }, { craft, "~" + item.Name } }, true, order)) yield return w;
                    Setting("CraftingTakesNoTime", false);
                    step["dc"] = order.Dc;
                    if (!instant && projects.Count == 1)
                    {
                        step["target"] = (int)Member(projects[0], "TargetCost");
                        Expect((int)step["target"] == 5 && bag.Count(item) == count, item.Name + " by work: " + step);
                        for (int day = 0; day < 6 && projects.Count > 0; day++) RestDays(main, 1);
                    }
                    step["added"] = bag.Count(item) - count;
                    step["unitCost"] = item.Cost;
                    // A tenth of the listed value of the twenty.
                    Expect(order.Pressed != null && order.Dc == 15 && order.Paid == order.Price && order.Paid == Math.Max(1, item.Cost * 2) && (int)step["added"] == 20 && projects.Count == 0, item.Name + (instant ? " at once: " : " by work: ") + step);
                }
        }

        /// <summary>The craft feat gate, +1 by work and at once, Reliable, and the recipe that only the Supplement has.</summary>
        private IEnumerable<object> TourMagic(JObject row, UnitEntityData main, ModifiableValue arcana, IList projects)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            arcana.BaseValue += 60 - arcana.ModifiedValue;
            object data = CraftData("KMGMagicFirearms");
            string plusOne = CraftOps.Enchantment("Enhancement1").AssetGuid;
            ItemEntityWeapon pistol = Give(Firearm("Pistol"));
            var gate = new Visit();
            var closed = new JObject();
            row["withoutTheFeat"] = closed;
            var hasFeat = (bool)CraftCall("CharacterHasFeat", main, (string)Member(data, "FeatGuid"));
            closed["characterHasTheFeat"] = hasFeat;
            if (!hasFeat)
            {
                foreach (object w in InMenu(closed, "CraftMagicItemsSection", new Dictionary<string, string>(), true, gate)) yield return w;
                Expect(gate.Pressed == null && (!gate.Options.ContainsKey("Crafting: ") || !gate.Options["Crafting: "].Contains(DataName(data))), "a character without the feat may enchant firearms: " + closed);
            }
            Setting("IgnoreCraftingFeats", true);
            try
            {
                var timed = new Visit();
                var work = new JObject();
                row["plusOneByWork"] = work;
                LoadRound(pistol);
                JObject before = Held(pistol);
                foreach (object w in InMenu(work, "CraftMagicItemsSection", Magic(main, data, pistol, plusOne), true, timed)) yield return w;
                Expect(timed.Pressed != null && timed.Paid == timed.Price && projects.Count == 1 && ReferenceEquals(Member(projects[0], "UpgradeItem"), pistol) && InBag(pistol), "the +1 pistol was not queued: " + work);
                // The window gives the pistol a name of its own, so it is followed by the project and not by its blueprint.
                var plus = projects.Count == 1 ? (ItemEntityWeapon)Member(projects[0], "ResultItem") : null;
                for (int day = 0; day < 60 && projects.Count > 0; day += 5) RestDays(main, 5);
                work["name"] = plus?.Name;
                if (plus != null && (!InBag(plus) || plus.Blueprint.Type != pistol.Blueprint.Type || !plus.Blueprint.Enchantments.Any(value => value.AssetGuid == plusOne))) plus = null;
                work["held"] = plus == null ? null : Held(plus);
                Expect(projects.Count == 0 && plus != null && !InBag(pistol) && JToken.DeepEquals(before, work["held"]), "the +1 pistol was not finished with its round: " + work);
                if (plus == null) yield break;

                Setting("CraftingTakesNoTime", true);
                var next = new Dictionary<string, string> { { "Reliable", ReliableGuid } };
                if (HasConversions()) next.Add("Archery Expertise (Supplement only)", ArcheryExpertise);
                else Expect(!((IEnumerable)Member(data, "Recipes")).Cast<object>().Any(value => ((IEnumerable)Member(value, "Enchantments") ?? new object[0]).Cast<BlueprintItemEnchantment>().Any(one => one.AssetGuid == ArcheryExpertise)), "the original crafting mod has the Supplement's recipe");
                foreach (KeyValuePair<string, string> one in next)
                {
                    var step = new JObject();
                    row[one.Key] = step;
                    ItemEntityWeapon source = Give(plus.Blueprint);
                    bag.Remove(plus);
                    var order = new Visit();
                    foreach (object w in InMenu(step, "CraftMagicItemsSection", Magic(main, data, source, one.Value), true, order)) yield return w;
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => value.Blueprint.Enchantments.Any(part => part.AssetGuid == one.Value));
                    step["listed"] = made == null ? null : new JArray(source.Blueprint.Cost, made.Blueprint.Cost);
                    step["name"] = ResourcesLibrary.TryGetBlueprint<BlueprintItemEnchantment>(one.Value).Name;
                    // From +1 to a +2 equivalent: 8,000 less 2,000.
                    Expect(order.Pressed != null && order.Paid == order.Price && order.Paid > 0 && made != null && !InBag(source) && made.Blueprint.Cost - source.Blueprint.Cost == 6000 && made.Blueprint.Type == source.Blueprint.Type, one.Key + ": " + step);
                    if (made != null) bag.Remove(made);
                    bag.Add(plus);
                }
                Setting("CraftingTakesNoTime", false);
                // The same recipe is for ranged weapons: a katana is not offered it, and Reliable is not offered it either.
                var katanaRow = new JObject();
                row["katana"] = katanaRow;
                ItemEntityWeapon katana = Give(CraftedCopy(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>("aba40a9e8302b31e4daa2acf6ab48a46"), "Enhancement1"));
                Dictionary<string, string> way = Magic(main, CraftData("ArmsAndArmor"), katana, CraftOps.Enchantment("Flaming").AssetGuid);
                var other = new Visit();
                foreach (object w in InMenu(katanaRow, "CraftMagicItemsSection", way, false, other)) yield return w;
                katanaRow["enchantments"] = new JArray(other.Options["Enchantment: "]);
                string expertise = CraftText("craftMagicItems-enchantment-archery-expertise-name");
                Expect(other.Offer != null && !other.Options["Enchantment: "].Contains("Reliable") && !other.Options["Enchantment: "].Contains(expertise), "a katana is offered a recipe for firearms or bows: " + katanaRow);
            }
            finally
            {
                Setting("IgnoreCraftingFeats", false);
                Setting("CraftingTakesNoTime", false);
            }
        }

        /// <summary>Scrolls of this mod's own wizard spells, ordered in the crafting mod's scroll panel by a wizard who knows them.</summary>
        private IEnumerable<object> TourSpells(JObject row)
        {
            FindProjectileLane(out UnityEngine.Vector3 from, out _);
            UnitEntityData wizard = SpawnFriendly("CraftedWizard", from);
            wizard.Descriptor.Stats.Intelligence.BaseValue = 24;
            var wizardClass = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
            Level(wizard, wizardClass, null, 9);
            wizard.IsBrainActive = false;
            yield return Until("the wizard", () => wizard.IsInState, 10);
            Spellbook book = wizard.Descriptor.GetSpellbook(wizardClass);
            // The probe's way to gain levels leaves the spellbook at caster level 0.
            while (book.CasterLevel < 9) book.AddCasterLevel();
            wizard.Stats.GetStat(StatType.SkillKnowledgeArcana).BaseValue = 40;
            object scrolls = CraftData("Scroll");
            // Every scroll this mod made for a spell on the wizard list.
            OwnScroll[] own = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable>()
                .Where(value => value.Type == Kingmaker.Blueprints.Items.Equipment.UsableItemType.Scroll && value.AssetGuid.Length == 32 && value.Ability != null && value.name.StartsWith("KMG_", StringComparison.Ordinal))
                .Select(value => new OwnScroll { Item = value, Level = book.Blueprint.SpellList.GetLevel(value.Ability) }).Where(value => value.Level > 0 && value.Level <= 5).OrderBy(value => value.Item.name, StringComparer.Ordinal).ToArray();
            row["ownScrolls"] = new JArray(own.Select(value => value.Item.name + " level " + value.Level));
            Expect(own.Length > 0, "no scroll of this mod's own spells was found");
            IList projects = Projects(wizard, out object timer);
            foreach (OwnScroll one in own.Take(4))
            {
                var step = new JObject();
                row[one.Item.Ability.name] = step;
                if (!book.IsKnown(one.Item.Ability)) book.AddKnown(one.Level, one.Item.Ability, true);
                var order = new Visit();
                foreach (object w in InMenu(step, "CraftMagicItemsSection", new Dictionary<string, string> { { "Spell level: ", "Level " + one.Level } }, true, order, () => CraftCall("RenderSpellBasedCrafting", wizard, scrolls), one.Item.Ability.Name)) yield return w;
                var made = projects.Count == 1 ? ((ItemEntity)Member(projects[0], "ResultItem")).Blueprint as Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable : null;
                step["result"] = made?.AssetGuid;
                Expect(order.Pressed != null && order.Paid == order.Price && order.Paid > 0 && made != null && ReferenceEquals(made.Ability, one.Item.Ability) && made.SpellLevel == one.Level && made.CasterLevel >= Math.Max(1, 2 * one.Level - 1), one.Item.Ability.name + " was not offered as a scroll: " + step);
                if (projects.Count == 1) CraftCall("CancelCraftingProject", projects[0]);
            }
            TakeAway(wizard);
        }

        private sealed class OwnScroll
        {
            internal Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentUsable Item;
            internal int Level;
        }
    }
}
