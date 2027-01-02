using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedFurtherChanges": what comes after a first change, all in the crafting mod's own windows. Each named weapon gets a
    /// quality, a new look, a new type and then one more quality. Then the cases in which an item is not where the crafting mod
    /// thinks it is: sold while it is bonded, given up for another bonded item, or moved by the game to the other hand.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly string[] Qualities = { "Flaming", "Frost", "Shock", "Corrosive" };

        private static string AncestorOf(ItemEntity item) => ((BlueprintItemWeapon)Product(BridgeType).GetMethod("NamedAncestor", CraftAny).Invoke(null, new object[] { item }))?.Name;

        private IEnumerable<object> OneMoreQuality(JObject row, UnitEntityData main, ItemEntityWeapon item, Action<ItemEntityWeapon> done)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            BlueprintWeaponEnchantment quality = Qualities.Select(CraftOps.Enchantment).First(value => !item.Blueprint.Enchantments.Contains(value));
            row["quality"] = quality.name;
            var order = new Visit();
            var before = new HashSet<ItemEntity>(bag);
            foreach (object w in InMenu(row, "CraftMagicItemsSection", Magic(main, CraftData(Gun(item.Blueprint) != null ? "KMGMagicFirearms" : "ArmsAndArmor"), item, quality.AssetGuid), true, order)) yield return w;
            ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => !before.Contains(value));
            row["identity"] = made?.Blueprint.AssetGuid;
            Expect(order.Pressed != null && order.Paid > 0 && order.Paid == order.Price && made != null && !InBag(item) && made.Blueprint.Type == item.Blueprint.Type && made.Blueprint.Enchantments.Contains(quality) && item.Blueprint.Enchantments.All(made.Blueprint.Enchantments.Contains),
                item.Name + " did not get " + quality.name + " in the window: " + row);
            done(made);
        }

        private IEnumerator<object> CraftedFurtherChanges()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            HandSlot hand = main.Body.PrimaryHand, off = main.Body.SecondaryHand;
            ItemEntity wornMain = hand.MaybeItem, wornOff = off.MaybeItem;
            if (off.HasItem) off.RemoveItem();
            if (hand.HasItem) hand.RemoveItem();
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(2000000);
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue += 200 - arcana.ModifiedValue;
            bool instantBefore = (bool)Member(CraftSettings(), "CraftingTakesNoTime"), freeBefore = (bool)Member(CraftSettings(), "CraftingCostsNoGold"), featsBefore = (bool)Member(CraftSettings(), "IgnoreCraftingFeats"), bondBefore = BondOf(main) != null;
            Setting("CraftingCostsNoGold", false);
            Setting("CraftingTakesNoTime", true);
            Setting("IgnoreCraftingFeats", true);
            IList projects = Projects(main, out object timer);
            IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            const string Guns = "KMGMagicFirearms";
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1"), longGun = Firearm("Musket");
            Action clean = () =>
            {
                CraftPress.Point = null;
                CraftPress.AnyItem = false;
                Unbind(main);
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                if (off.HasItem) off.RemoveItem();
                if (hand.HasItem) hand.RemoveItem();
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
            };
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.Further");
            try
            {
                // A quality, a new look, a new type, and one more quality, for each named weapon. Without the Supplement two qualities.
                foreach (BlueprintItemWeapon named in NamedWeaponBonuses().Select(value => value.Weapon).Concat(new[] { SunderNodachi() }).Distinct())
                    foreach (string into in HasConversions() ? new[] { "Pistol", "Longsword" } : new string[] { null })
                    {
                        var row = new JObject();
                        Record[named.Name + (into == null ? "" : " into " + into)] = row;
                        ItemEntityWeapon item = Give(named);
                        string definition = Definition(named);
                        Func<string, JObject> step = name => { var one = new JObject(); row[name] = one; return one; };
                        Action<string> follow = what =>
                        {
                            row[what]["ancestor"] = AncestorOf(item);
                            Expect(item != null && AncestorOf(item) == named.Name, named.Name + " lost its history with the " + what + ": " + row[what]);
                        };
                        foreach (object w in OneMoreQuality(step("first quality"), main, item, value => item = value)) yield return w;
                        follow("first quality");
                        if (into != null)
                        {
                            var order = new Order();
                            foreach (object w in InWindow(step("new look"), item, null, true, order)) yield return w;
                            item = order.Made;
                            follow("new look");
                            order = new Order();
                            foreach (object w in InWindow(step("new type"), item, into, true, order)) yield return w;
                            item = order.Made;
                            follow("new type");
                        }
                        string text = item.Blueprint.Description;
                        foreach (object w in OneMoreQuality(step("second quality"), main, item, value => item = value)) yield return w;
                        follow("second quality");
                        AddFactToEquipmentWielder grant = GrantOf(named);
                        row["grants"] = grant == null ? (int?)null : item.Blueprint.ComponentsArray.OfType<AddFactToEquipmentWielder>().Count(value => ReferenceEquals(value.Fact, grant.Fact));
                        row["text"] = item.Blueprint.Description;
                        Expect((grant == null || (int)row["grants"] == 1) && named.Enchantments.Where(value => into == null || value.AssetGuid != SpearRule).All(item.Blueprint.Enchantments.Contains) && (into == null || item.Blueprint.Description == text) && definition == Definition(named),
                            named.Name + " is not complete after the second quality: " + row);
                        clean();
                    }

                // A bonded pistol that is in a chest: the crafting mod still offers its upgrade.
                {
                    var row = new JObject();
                    Record["bonded pistol in a chest"] = row;
                    ItemEntityWeapon pistol = Give(plain), twin = Give(plain);
                    LoadRound(pistol);
                    CraftCall("BondWithObject", main, pistol);
                    var chest = new ItemsCollection();
                    bag.Remove(pistol);
                    chest.Add(pistol);
                    Func<bool> there = () => chest.Contains(pistol) && ReferenceEquals(pistol.Collection, chest) && ReferenceEquals(Bonded(main, "ownerItem"), pistol);
                    Books before = Books.Read(main, pistol, twin);
                    foreach (object w in PressCraft(row, main, CraftData(Guns), null, copy, pistol)) yield return w;
                    row["different"] = new JArray(before.Differences(Books.Read(main, pistol, twin)));
                    Expect((string)row["button"] == null && ((JArray)row["labels"]).Any(value => ((string)value).Contains("is not in the inventory or the stash")) && ((JArray)row["different"]).Count == 0 && there(), "an upgrade of a pistol that is not there could be paid for: " + row);
                    if (HasConversions())
                    {
                        // Past the window: the operation itself.
                        CraftPress.Said.Clear();
                        try { CraftCall("ReforgeItem", pistol, ReforgeBase("Musket"), new List<BlueprintItemEnchantment>(pistol.Blueprint.Enchantments), 1500); }
                        catch (TargetInvocationException exception) { row["reforgeError"] = exception.InnerException.Message; }
                        row["reforgeSaid"] = new JArray(CraftPress.Said);
                        row["reforgeDifferent"] = new JArray(before.Differences(Books.Read(main, pistol, twin)));
                        Expect(row["reforgeError"] == null && ((JArray)row["reforgeDifferent"]).Count == 0 && there() && CraftPress.Said.Count == 1 && CraftPress.Said[0].Contains("It is unchanged.") && CraftPress.Said[0].Contains(GuardRefund), "a pistol in a chest was reforged: " + row);
                    }
                    clean();
                }

                // The ritual for another bonded item ends in the same pass in which the upgrade of the former one waits. The crafting
                // mod gives that upgrade up and returns its price. An upgrade that waits for another reason is not touched.
                {
                    var row = new JObject();
                    Record["ritual for another pistol"] = row;
                    ItemEntityWeapon former = Give(plain), next = Give(plain), musket = Give(longGun), musketTwin = Give(longGun);
                    CraftCall("BondWithObject", main, former);
                    object given = Commission(main, former, new ItemEntityWeapon(copy), 130, 1, Guns), waits = Commission(main, musket, new ItemEntityWeapon(CraftedCopy(longGun, "Enhancement1")), 170, 1, Guns), ritual = Commission(main, null, next, 200, 1, "bondedItemRitual", 0);
                    bag.Remove(former);
                    bag.Remove(musket);
                    long purse = Game.Instance.Player.Money;
                    CraftPress.Said.Clear();
                    Work(main);
                    row["said"] = new JArray(CraftPress.Said);
                    row["returned"] = Game.Instance.Player.Money - purse;
                    row["left"] = new JArray(projects.Cast<object>().Select(value => ReferenceEquals(value, given) ? "given up" : ReferenceEquals(value, waits) ? "waiting" : ReferenceEquals(value, ritual) ? "ritual" : "?"));
                    row["indexed"] = new JArray(index.Contains(former), ReferenceEquals(index[musket], waits));
                    row["bondNamesTheNext"] = ReferenceEquals(Bonded(main, "ownerItem"), next);
                    Expect((long)row["returned"] == 130 && string.Join(",", row["left"]) == "waiting" && !(bool)row["indexed"][0] && (bool)row["indexed"][1] && (bool)row["bondNamesTheNext"], "the upgrade that was given up is still there: " + row);
                    bag.Add(former);
                    Work(main);
                    row["madeLater"] = bag.Count(copy);
                    Expect((int)row["madeLater"] == 0 && InBag(former) && InBag(next) && projects.Count == 1, "the returned upgrade was finished after all: " + row);
                    clean();
                }

                if (HasConversions())
                {
                    // The pistol in the off hand becomes a musket. The game puts a two-handed weapon into the main hand.
                    foreach (string fault in new[] { null, "removed", "entered" })
                    {
                        var row = new JObject();
                        Record["off hand into musket/" + (fault ?? "none")] = row;
                        ItemEntityWeapon right = Give(plain), left = Give(CraftedCopy(plain, "Enhancement1"));
                        LoadRound(left);
                        if (fault == null)
                        {
                            // The game's own way, for comparison: the player puts a musket into the off hand.
                            ItemEntityWeapon byHand = Give(longGun);
                            hand.InsertItem(right);
                            off.InsertItem(byHand);
                            row["byHand"] = new JArray(ReferenceEquals(hand.MaybeItem, byHand), off.HasItem, InBag(right), right.HoldingSlot == null, right.InventorySlotIndex >= 0);
                            hand.RemoveItem();
                            bag.Remove(byHand);
                        }
                        hand.InsertItem(right);
                        off.InsertItem(left);
                        BlueprintItemWeapon target = ReforgeBase("Musket");
                        JObject records = Held(left);
                        Books before = Books.Read(main, left, right);
                        CraftPress.Said.Clear();
                        if (fault != null)
                        {
                            CraftPress.Arm(fault);
                            CraftPress.AnyItem = true;
                            CraftPress.Originals.Add(left);
                            CraftPress.Originals.Add(right);
                        }
                        try { CraftCall("ReforgeItem", left, target, new List<BlueprintItemEnchantment>(left.Blueprint.Enchantments), target.Cost); }
                        catch (TargetInvocationException exception) { row["error"] = exception.InnerException.Message; }
                        row["thrown"] = CraftPress.Thrown;
                        CraftPress.Point = null;
                        CraftPress.AnyItem = false;
                        Books after = Books.Read(main, left, right);
                        row["paid"] = before.Money - after.Money;
                        row["said"] = new JArray(CraftPress.Said);
                        row["different"] = new JArray(before.Differences(after));
                        if (fault == null)
                        {
                            ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => !before.Bag.Contains(value));
                            row["byReforging"] = new JArray(ReferenceEquals(hand.MaybeItem, made), off.HasItem, InBag(right), right.HoldingSlot == null, right.InventorySlotIndex >= 0);
                            row["records"] = made == null ? null : Held(made);
                            Expect(row["error"] == null && made != null && made.Blueprint.Type == target.Type && !InBag(left) && (long)row["paid"] == target.Cost && JToken.DeepEquals(records, row["records"]) && (bool)row["byHand"][0] && JToken.DeepEquals(row["byHand"], row["byReforging"]) && !CraftPress.Said.Any(value => value.Contains(GuardRefund)),
                                "the off-hand pistol did not become a musket: " + row);
                        }
                        else Expect(row["error"] == null && (int)row["thrown"] >= 1 && ((JArray)row["different"]).Count == 0 && CraftPress.Said.Count == 1 && CraftPress.Said[0].Contains(GuardRefund), "the failed change of the off-hand pistol was not undone: " + row);
                        clean();
                    }

                    // Nobody can say which of the two items counts: nothing is returned, and it is not called done. This state has no
                    // known cause in the game, so the last question, whether the bond is clear, is answered with no.
                    harmony.Patch(Product(GuardType).GetMethod("Bind", CraftAny), null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("NotClear", CraftAny)));
                    foreach (bool look in new[] { false, true })
                    {
                        var row = new JObject();
                        Record["not clear/" + (look ? "new look" : "new type")] = row;
                        ItemEntityWeapon pistol = Give(plain);
                        long purse = Game.Instance.Player.Money;
                        CraftPress.Said.Clear();
                        CraftPress.Arm("removed");
                        CraftPress.AnyItem = true;
                        CraftPress.Originals.Add(pistol);
                        notClear = true;
                        try
                        {
                            if (look) CraftCall("TransmuteItemAppearance", pistol, Looks(plain).First(value => ModelOf(value).name != ModelOf(plain).name));
                            else CraftCall("ReforgeItem", pistol, ReforgeBase("Musket"), new List<BlueprintItemEnchantment>(), 1500);
                        }
                        catch (TargetInvocationException exception) { row["error"] = exception.InnerException.Message; }
                        finally { notClear = false; }
                        row["said"] = new JArray(CraftPress.Said);
                        row["paid"] = purse - Game.Instance.Player.Money;
                        Expect(row["error"] == null && (long)row["paid"] == (look ? 0 : 1500) && CraftPress.Said.Count == 1 && CraftPress.Said[0].Contains("could not be replaced cleanly") && CraftPress.Said[0].Contains("Nothing was returned"), "an unclear end was called done, or returned: " + row);
                        clean();
                    }
                }

                // What an earlier order left behind must not hide a later failure of the ammunition panel.
                {
                    var row = new JObject();
                    Record["after an earlier order"] = row;
                    PropertyInfo ordered = Product(GuardType).GetProperty("HasOrdered", CraftAny);
                    MethodInfo panel = Product(BridgeType).GetMethod("TryRenderSelectedAmmunition", CraftAny);
                    object data = Product(BridgeType).GetField("_ammunition", CraftAny).GetValue(null);
                    ordered.SetValue(null, true, null);
                    bool drawn = false;
                    CraftPress press = CraftPress.Open(() => drawn |= (bool)panel.Invoke(null, new[] { null, data }));
                    yield return Until("the ammunition panel", () => press.Error != null || press.Repaints > 2, 10);
                    press.Close();
                    row["drawn"] = drawn;
                    row["error"] = press.Error?.Message;
                    row["labels"] = new JArray(press.Labels);
                    row["stillCountsAsOrdered"] = (bool)ordered.GetValue(null, null);
                    Expect(drawn && press.Error == null && !(bool)row["stillCountsAsOrdered"], "the panel still counts an earlier order as its own: " + row);
                }
            }
            finally
            {
                notClear = false;
                harmony.UnpatchAll("KmgLoaderCompatHarness.Further");
                clean();
                var buff = (BlueprintBuff)ResourcesLibrary.TryGetBlueprint(BondBuff);
                if (!bondBefore && buff != null && main.Descriptor.Buffs.HasFact(buff)) main.Descriptor.RemoveFact(buff);
                if (wornMain != null) hand.InsertItem(wornMain);
                if (wornOff != null) off.InsertItem(wornOff);
                arcana.BaseValue = skill;
                Setting("CraftingTakesNoTime", instantBefore);
                Setting("CraftingCostsNoGold", freeBefore);
                Setting("IgnoreCraftingFeats", featsBefore);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        private static bool notClear;

        private static void NotClear(ref bool __result) { if (notClear) __result = false; }
    }
}
