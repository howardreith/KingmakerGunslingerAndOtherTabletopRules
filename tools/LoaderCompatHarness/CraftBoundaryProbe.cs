using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The edges of the crafting support: which firearm a stored project means after a restart, records that are not clear,
    /// what may be crafted or upgraded at all, and an attachment that is late, repeated or only partly possible.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CoordinatorType = "KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsOptionalExtensionCoordinator";
        private const string BridgeType = "KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsReflectionBridge";

        // ---- stored projects across a restart ----

        private const int LoadedGold = 210, EmptyGold = 220, AwayGold = 230;

        private static IEnumerable<ItemEntityWeapon> PlainPistols(IEnumerable<ItemEntity> from) => from.OfType<ItemEntityWeapon>().Where(value => value.Blueprint == Firearm("Pistol"));

        private static object CommissionFor(UnitEntityData caster, int gold) => Projects(caster, out object timer).Cast<object>().SingleOrDefault(value => (int)Member(value, "GoldSpent") == gold);

        private IEnumerator<object> CraftedStashSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection stash = Game.Instance.Player.SharedStash, bag = Game.Instance.Player.Inventory;
            BlueprintItemWeapon plain = Firearm("Pistol");
            Func<ItemEntityWeapon> made = () => new ItemEntityWeapon(CraftedCopy(plain, "Enhancement1"));
            // Two pistols of one kind in the stash, each with its own project: the first is empty, the second loaded.
            var empty = (ItemEntityWeapon)stash.Add(new ItemEntityWeapon(plain), true);
            var loaded = (ItemEntityWeapon)stash.Add(new ItemEntityWeapon(plain), true);
            LoadRound(loaded);
            Commission(caster, loaded, made(), LoadedGold, 1, "KMGMagicFirearms");
            Commission(caster, empty, made(), EmptyGold, 1, "KMGMagicFirearms");
            // A bag on the ground holds the same things in the same order. The third project's pistol lies there.
            DroppedLoot ground = Game.Instance.EntityCreator.SpawnEntityView(BlueprintRoot.Instance.Prefabs.DroppedLootBag, caster.Position + new Vector3(2f, 0f, 2f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            yield return null;
            foreach (ItemEntity item in stash.ToArray())
            {
                ItemEntity twin = item.Blueprint.CreateEntity();
                if (item.Count > 1) twin.IncrementCount(item.Count - 1);
                ground.Loot.Add(twin, true);
            }
            ItemEntityWeapon away = PlainPistols(ground.Loot).First();
            Commission(caster, away, made(), AwayGold, 1, "KMGMagicFirearms");
            Record["stash"] = new JArray(stash.Select(value => value.Blueprint.AssetGuid));
            Record["ground"] = new JArray(ground.Loot.Select(value => value.Blueprint.AssetGuid));
            Record["places"] = new JArray(stash.ToList().IndexOf(empty), stash.ToList().IndexOf(loaded), ground.Loot.ToList().IndexOf(away));
            Expect(JToken.DeepEquals(Record["stash"], Record["ground"]) && PlainPistols(stash).Count() == 2 && Projects(caster, out object timer).Count == 3, "the stored projects are not ready to be saved: " + Record);
        }

        private static bool inCapital;
        private static void InCapital(ref bool __result) { if (inCapital) __result = true; }

        /// <summary>Work as in the capital, the only place where the crafting mod reaches into the stash.</summary>
        private static void WorkInCapital(UnitEntityData caster)
        {
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.InCapital");
            harmony.Patch(CraftMain().GetMethod("IsPlayerInCapital", CraftAny), null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("InCapital", CraftAny)));
            inCapital = true;
            try { Work(caster); }
            finally { inCapital = false; harmony.UnpatchAll("KmgLoaderCompatHarness.InCapital"); }
        }

        private IEnumerator<object> CraftedStashCheck()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            object first = CommissionFor(caster, LoadedGold), second = CommissionFor(caster, EmptyGold), third = CommissionFor(caster, AwayGold);
            ItemEntityWeapon[] stored = PlainPistols(stash).ToArray();
            Func<object, ItemEntityWeapon> input = project => (ItemEntityWeapon)Member(project, "UpgradeItem");
            Record["loaded"] = new JObject { ["place"] = Array.IndexOf(stored, input(first)), ["tokens"] = Tokens(input(first)).Length };
            Record["empty"] = new JObject { ["place"] = Array.IndexOf(stored, input(second)), ["tokens"] = Tokens(input(second)).Length };
            Record["away"] = new JObject { ["place"] = Array.IndexOf(stored, input(third)), ["hasCollection"] = input(third).Collection != null, ["sameContents"] = input(third).Collection?.Select(value => value.Blueprint).SequenceEqual(stash.Select(value => value.Blueprint)) };
            Expect(stored.Length == 2 && (int)Record["loaded"]["place"] == 1 && LoadedWith(stored[1]) != "empty" && (int)Record["empty"]["place"] == 0 && LoadedWith(stored[0]) == "empty", "a stored project points at the wrong pistol: " + Record);
            Expect((int)Record["away"]["place"] == -1 && (bool?)Record["away"]["sameContents"] == true, "the pistol on the ground was taken for one in the stash: " + Record["away"]);
            Expect(ReferenceEquals(index[stored[1]], first) && ReferenceEquals(index[stored[0]], second) && index.Count == 3, "the crafting mod's own index does not follow the projects");

            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            CraftPress.Said.Clear();
            var results = new[] { first, second, third }.Select(value => (ItemEntityWeapon)Member(value, "ResultItem")).ToArray();
            try { WorkInCapital(caster); }
            finally { arcana.BaseValue = skill; }
            Record["finished"] = new JObject { ["left"] = new JArray(Projects(caster, out object timer).Cast<object>().Select(value => Member(value, "GoldSpent"))), ["loadedResult"] = LoadedWith(results[0]), ["emptyResult"] = LoadedWith(results[1]),
                ["inStash"] = new JArray(results.Select(value => stash.Contains(value))), ["pistolsLeft"] = PlainPistols(stash).Count(), ["message"] = (string)Member(third, "LastMessage"), ["said"] = new JArray(CraftPress.Said) };
            // The third needs no look-alike: both are gone by then, and in the capital the mod would finish without an original.
            Expect(((JArray)Record["finished"]["left"]).Count == 1 && ReferenceEquals(CommissionFor(caster, AwayGold), third) && stash.Contains(results[0]) && stash.Contains(results[1]) && !stash.Contains(results[2]) && !InBag(results[2]) &&
                (string)Record["finished"]["loadedResult"] != "empty" && (string)Record["finished"]["emptyResult"] == "empty" && PlainPistols(stash).Count() == 0, "the stored projects did not finish with their own pistols: " + Record["finished"]);

            // A look-alike in the bag is not used either, and cancelling pays back.
            ItemEntityWeapon alike = Give(Firearm("Pistol"));
            arcana.BaseValue = 60;
            try { WorkInCapital(caster); }
            finally { arcana.BaseValue = skill; }
            long purse = Game.Instance.Player.Money;
            Record["lookAlike"] = new JObject { ["kept"] = InBag(alike), ["message"] = (string)Member(third, "LastMessage") };
            CraftCall("CancelCraftingProject", third);
            Record["lookAlike"]["refund"] = Game.Instance.Player.Money - purse;
            Expect(InBag(alike) && ((string)Record["lookAlike"]["message"]).StartsWith("Waiting for the original") && (long)Record["lookAlike"]["refund"] == AwayGold && index.Count == 0, "a look-alike was used, or the price was not returned: " + Record["lookAlike"]);
            Game.Instance.Player.Inventory.Remove(alike);
            yield return null;
        }

        // ---- records that are not clear ----

        private IEnumerator<object> CraftedUnclearRecords()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value, other = SpawnFriendly("CraftedOtherOwner", Game.Instance.Player.MainCharacter.Value.Position + Vector3.right * 2f);
            yield return Until("the other owner", () => other.IsInState, 10);
            ItemsCollection bag = Game.Instance.Player.Inventory;
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1");
            var layerBlueprint = (BlueprintWeaponEnchantment)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Infusion");
            Func<ItemEntityWeapon> paid = () => { ItemEntityWeapon gun = Give(plain); LoadRound(gun); Infuse(gun, caster, 8, 0); return gun; };
            Func<ItemEntityWeapon, ItemEnchantment> layer = gun => gun.Enchantments.Single(value => value.Blueprint == layerBlueprint);
            Action<ItemEntityWeapon> deadline = gun => layer(gun).EndTime += TimeSpan.FromHours(3);
            Action<ItemEntityWeapon> context = gun => typeof(ItemEnchantment).GetFields(CraftAny).Concat(typeof(ItemEnchantment).BaseType.GetFields(CraftAny)).First(value => value.FieldType == typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext)).SetValue(layer(gun), null);
            var token = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>();
            var makers = new Dictionary<string, Func<ItemEntityWeapon>>
            {
                { "twoLoadingRecords", () => { ItemEntityWeapon gun = Give(plain); LoadRound(gun); BlueprintWeaponEnchantment second = token.First(value => value.AssetGuid != Tokens(gun)[0] && value.ComponentsArray.Any(part => part != null && part.GetType().Name == "FirearmStateTokenComponent")); gun.AddEnchantment(second, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, caster.Descriptor, second), null); return gun; } },
                { "infusionTwice", () => { ItemEntityWeapon gun = paid(); gun.AddEnchantment(layerBlueprint, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, caster.Descriptor, layerBlueprint), null); return gun; } },
                { "infusionWithoutRound", () => { ItemEntityWeapon gun = paid(); SetState(gun, StateOf(0, "Normal")); return gun; } },
                { "infusionWithoutContext", () => { ItemEntityWeapon gun = paid(); context(gun); return gun; } },
                { "infusionWithOtherDeadline", () => { ItemEntityWeapon gun = paid(); deadline(gun); return gun; } }
            };
            foreach (KeyValuePair<string, Func<ItemEntityWeapon>> one in makers)
            {
                var row = new JObject();
                Record[one.Key] = row;
                ItemEntityWeapon gun = one.Value();
                row["infusion"] = Infusion(gun)?.ToString();
                Books before = Books.Read(caster, gun);
                foreach (object w in PressCraft(row, caster, CraftData("KMGMagicFirearms"), null, copy, gun)) yield return w;
                row["afterControl"] = new JArray(before.Differences(Books.Read(caster, gun)));
                CraftNow(gun, copy);
                row["afterDirectCall"] = new JArray(before.Differences(Books.Read(caster, gun)));
                if (HasConversions())
                {
                    CraftCall("ReforgeItem", gun, ReforgeBase("Musket"), new List<BlueprintItemEnchantment>(), 10);
                    CraftCall("TransmuteItemAppearance", gun, Looks(plain).First(value => ModelOf(value).name != ModelOf(plain).name));
                    row["afterConversions"] = new JArray(before.Differences(Books.Read(caster, gun)));
                }
                Expect((string)row["button"] == null && ((JArray)row["labels"]).Any(value => ((string)value).Contains("is unclear")) && new[] { "afterControl", "afterDirectCall", "afterConversions" }.All(key => row[key] == null || ((JArray)row[key]).Count == 0),
                    one.Key + ": an unclear pistol was changed or offered: " + row);
                bag.Remove(gun);
            }

            // Records that are already on the result and are not the original's.
            foreach (string kind in new[] { "otherRound", "otherInfusion", "otherOwner", "ownerOnlyOnResult", "sameRecords" })
            {
                var row = new JObject();
                Record["result/" + kind] = row;
                ItemEntityWeapon gun = kind == "otherRound" ? Give(plain) : paid(), result = new ItemEntityWeapon(copy);
                if (kind == "otherOwner" || kind == "sameRecords") ProductItems.BindBattered(gun, caster);
                if (kind == "otherRound") LoadRound(result);
                if (kind == "otherInfusion") { LoadRound(result); Infuse(result, caster, 9, 0); }
                if (kind == "otherOwner") ProductItems.BindBattered(result, other);
                if (kind == "ownerOnlyOnResult") ProductItems.BindBattered(result, caster);
                if (kind == "sameRecords") LoadRound(result);
                JObject held = Held(gun);
                Books before = Books.Read(caster, gun);
                int layers = result.Enchantments.Count;
                CraftMain().GetMethod("CraftItem", CraftAny).Invoke(null, new object[] { result, gun });
                row["different"] = new JArray(before.Differences(Books.Read(caster, gun)));
                row["resultLayers"] = new JArray(layers, result.Enchantments.Count);
                row["resultInBag"] = InBag(result);
                if (kind == "sameRecords") Expect(InBag(result) && !InBag(gun) && JToken.DeepEquals(held, Held(result)), "equal records on the result stopped the upgrade: " + row);
                else Expect(!InBag(result) && InBag(gun) && ((JArray)row["different"]).Count == 0 && result.Enchantments.Count == layers, kind + ": a result with other records was used: " + row);
                foreach (ItemEntity left in new ItemEntity[] { gun, result }) if (InBag(left)) bag.Remove(left);
            }
            TakeAway(new[] { other });
        }

        // ---- what may be crafted and upgraded ----

        /// <summary>With "off" set to a module name this runs in a process where that module is off.</summary>
        private IEnumerator<object> CraftedEligibility()
        {
            Game.Instance.IsPaused = true;
            ids.TryGetValue("off", out string off);
            Record["off"] = off;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            object settings = CraftSettings();
            FieldInfo instant = settings.GetType().GetField("CraftingTakesNoTime", CraftAny);
            bool before = (bool)instant.GetValue(settings);
            instant.SetValue(settings, true);
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            // With the Gunslinger module off the crafting mod has no list for firearms.
            string list = off == "gunslinger" ? "ArmsAndArmor" : "KMGMagicFirearms";
            MethodInfo canEnchant = CraftMain().GetMethod("CanEnchant", CraftAny), matches = CraftMain().GetMethod("DoesItemMatchAllEnchantments", CraftAny);
            Func<string, BlueprintItemWeapon> weapon = name => ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == name);
            var katana = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>("aba40a9e8302b31e4daa2acf6ab48a46");
            try
            {
                // New items: the live lists of the crafting mod.
                var lists = new JObject();
                Record["newItems"] = lists;
                foreach (string name in new[] { "KMGMagicFirearms", "CraftMundaneKMGFirearms", "CraftMundaneMartialWeapons", "CraftMundaneExoticWeapons" })
                {
                    object data = ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().SingleOrDefault(value => (string)Member(value, "Name") == name);
                    lists[name] = data == null || Member(data, "NewItemBaseIDs") == null ? null : new JArray(((IEnumerable)Member(data, "NewItemBaseIDs")).Cast<BlueprintItem>().Where(value => value.name.StartsWith("KMG_", StringComparison.Ordinal)).Select(value => value.name));
                }
                string[] offered = lists.Properties().Where(value => value.Value is JArray).SelectMany(value => value.Value.Select(name => (string)name)).ToArray();
                string[] named = NamedWeaponBonuses().Select(value => value.Weapon.name).Concat(new[] { SunderNodachi().name }).ToArray();
                Expect(offered.Contains(Firearm("Pistol").name) == (off != "gunslinger") && offered.Contains(katana.name) == (off != "eastern") && offered.Contains(ProductItems.FoundationSpear().name) == (off != "spears"), "the lists of new items do not follow the modules: " + lists);
                Expect(!offered.Intersect(named).Any() && !offered.Contains(Firearm("AdvancedRevolver").name) && !offered.Contains(Firearm("AdvancedRifle").name), "a named or unavailable weapon is offered as a new item: " + lists);

                // Owned items: what the mod lists for an upgrade, and what its button then does.
                var owned = new JObject();
                Record["ownedItems"] = owned;
                foreach (KeyValuePair<string, BlueprintItemWeapon> one in new Dictionary<string, BlueprintItemWeapon> { { "pistol", Firearm("Pistol") }, { "advancedRifle", Firearm("AdvancedRifle") }, { "advancedRevolver", Firearm("AdvancedRevolver") }, { "katana", katana }, { "spear", ProductItems.FoundationSpear() }, { "namedKatana", SavedNamed() } })
                {
                    var row = new JObject();
                    owned[one.Key] = row;
                    // The crafting mod lists nothing plain, whatever it is. So a plain weapon is asked about first and then improved.
                    BlueprintItemWeapon start = one.Value;
                    if (start.Enchantments.Count == 0)
                    {
                        ItemEntityWeapon ordinary = Give(start);
                        row["plainListed"] = (bool)canEnchant.Invoke(null, new object[] { ordinary });
                        Expect(!(bool)row["plainListed"], one.Key + ": a weapon that is not masterwork was listed");
                        bag.Remove(ordinary);
                        start = CraftedCopy(start, "Enhancement1");
                    }
                    ItemEntityWeapon item = Give(start);
                    row["listed"] = (bool)canEnchant.Invoke(null, new object[] { item });
                    BlueprintItemWeapon better = CraftedCopy(start);
                    long purse = Game.Instance.Player.Money;
                    foreach (object w in PressCraft(row, caster, CraftData(list), null, better, item)) yield return w;
                    row["paid"] = purse - Game.Instance.Player.Money;
                    row["made"] = bag.Count(better);
                    bool allowed = one.Key != "advancedRevolver";
                    // An owned weapon stays upgradeable when its module is off.
                    Expect((bool)row["listed"] == allowed && ((string)row["button"] != null) == allowed && (int)row["made"] == (allowed ? 1 : 0) && (long)row["paid"] > 0 == allowed && InBag(item) != allowed, one.Key + ": the owned weapon was handled wrongly: " + row);
                    if (InBag(item)) bag.Remove(item);
                    foreach (ItemEntity left in bag.Where(value => value.Blueprint == better).ToArray()) bag.Remove(left);
                }

                // A result that is not this item's own: refused at the button, and never proposed as a finished match.
                var results = new JObject();
                Record["wrongResults"] = results;
                BlueprintItemWeapon moonlit = SavedNamed(), sunder = SunderNodachi();
                BlueprintItemWeapon plainKatana = katana, sword = weapon("StandardLongsword");
                var tests = new Dictionary<string, KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>>
                {
                    { "plainIntoNamed", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>(plainKatana, CraftedCopy(moonlit)) },
                    { "namedIntoOtherNamed", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>(sunder, CraftedCopy(moonlit)) },
                    { "namedIntoPlain", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>(moonlit, CraftedCopy(plainKatana, "Enhancement1")) },
                    { "pistolIntoMusket", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>(Firearm("Pistol"), CraftedCopy(Firearm("Musket"), "Enhancement1")) },
                    { "swordIntoPistol", new KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>(sword, CraftedCopy(Firearm("Pistol"), "Enhancement1")) }
                };
                foreach (KeyValuePair<string, KeyValuePair<BlueprintItemWeapon, BlueprintItemWeapon>> one in tests)
                {
                    var row = new JObject();
                    results[one.Key] = row;
                    ItemEntityWeapon item = Give(one.Value.Key);
                    Books books = Books.Read(caster);
                    foreach (object w in PressCraft(row, caster, CraftData(list), null, one.Value.Value, item)) yield return w;
                    CraftMain().GetMethod("CraftItem", CraftAny).Invoke(null, new object[] { new ItemEntityWeapon(one.Value.Value), item });
                    row["different"] = new JArray(books.Differences(Books.Read(caster)));
                    row["proposed"] = (bool)matches.Invoke(null, new object[] { one.Value.Value, CraftOps.Enchantment("Enhancement1").AssetGuid, null, one.Value.Key, false });
                    Expect((string)row["button"] == null && ((JArray)row["labels"]).Count > 0 && !(bool)row["proposed"] && ((JArray)row["different"]).Count == 0, one.Key + " was possible: " + row);
                    bag.Remove(item);
                }

                // New items without an original, by all three ways to get one.
                var created = new JObject();
                Record["newWeapons"] = created;
                foreach (var one in new[]
                {
                    new { Key = "named", Item = CraftedCopy(moonlit), Allowed = false }, new { Key = "namedSunder", Item = CraftedCopy(sunder), Allowed = false },
                    new { Key = "advancedRevolver", Item = CraftedCopy(Firearm("AdvancedRevolver"), "Enhancement1"), Allowed = false }, new { Key = "advancedRifle", Item = CraftedCopy(Firearm("AdvancedRifle"), "Enhancement1"), Allowed = false },
                    new { Key = "pistol", Item = CraftedCopy(Firearm("Pistol"), "Enhancement1"), Allowed = off != "gunslinger" }, new { Key = "katana", Item = CraftedCopy(plainKatana, "Enhancement1"), Allowed = off != "eastern" },
                    new { Key = "spear", Item = CraftedCopy(ProductItems.FoundationSpear(), "Enhancement1"), Allowed = off != "spears" }
                })
                {
                    var row = new JObject();
                    created[one.Key] = row;
                    foreach (object w in NewWeapon(row, caster, one.Item, list, one.Allowed)) yield return w;
                }
            }
            finally
            {
                arcana.BaseValue = skill;
                instant.SetValue(settings, before);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        /// <summary>At the button, by the crafting mod's own delivery, and as the end of a timed order that is already paid for.
        /// What may not be made leaves everything as it was, and the order can be given back.</summary>
        private IEnumerable<object> NewWeapon(JObject row, UnitEntityData caster, BlueprintItemWeapon blueprint, string list, bool allowed)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            IList projects = Projects(caster, out object timer), creations = (IList)CraftMain().GetField("ItemCreationProjects", CraftAny).GetValue(null);
            row["item"] = blueprint.AssetGuid;
            row["allowed"] = allowed;
            Action<string, JObject, Books, int> check = (way, step, before, made) =>
            {
                step["different"] = new JArray(before.Differences(Books.Read(caster)));
                step["made"] = made;
                Expect(made == (allowed ? 1 : 0) && (allowed || ((JArray)step["different"]).Count == 0), blueprint.name + " as a new item, " + way + ": " + step);
                foreach (ItemEntity left in bag.Where(value => value.Blueprint == blueprint).ToArray()) bag.Remove(left);
            };
            var button = new JObject();
            row["button"] = button;
            Books books = Books.Read(caster);
            foreach (object w in PressCraft(button, caster, CraftData(list), null, blueprint, null)) yield return w;
            button["paid"] = books.Money - Game.Instance.Player.Money;
            Expect(((string)button["button"] != null) == allowed && (long)button["paid"] > 0 == allowed && (allowed || ((JArray)button["labels"]).Count > 0), blueprint.name + ": the button for a new item: " + button);
            check("button", button, books, bag.Count(blueprint));

            var direct = new JObject();
            row["delivery"] = direct;
            books = Books.Read(caster);
            CraftCall("CraftItem", new ItemEntityWeapon(blueprint), null);
            check("delivery", direct, books, bag.Count(blueprint));

            var timed = new JObject();
            row["timedOrder"] = timed;
            var result = new ItemEntityWeapon(blueprint);
            result.Identify();
            object project = Commission(caster, null, result, 120, 1, list);
            books = Books.Read(caster);
            CraftPress.Said.Clear();
            Work(caster);
            timed["note"] = (string)Member(project, "LastMessage");
            timed["said"] = new JArray(CraftPress.Said);
            timed["kept"] = projects.Contains(project) && creations.Contains(project);
            bool announced = CraftPress.Said.Any(value => value.Contains("has completed crafting"));
            check("timed order", timed, books, bag.Count(blueprint));
            Expect((bool)timed["kept"] != allowed && announced == allowed && (allowed || ((string)timed["note"] ?? "").Contains("The project is kept")), blueprint.name + ": the end of a timed order: " + timed);
            if (!projects.Contains(project)) yield break;
            long purse = Game.Instance.Player.Money;
            CraftCall("CancelCraftingProject", project);
            timed["refund"] = Game.Instance.Player.Money - purse;
            Expect((long)timed["refund"] == 120 && !projects.Contains(project) && !creations.Contains(project), blueprint.name + ": the order was not refunded: " + timed);
        }

        // ---- attaching to the crafting mod ----

        private static JObject SupportStatus()
        {
            object now = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsCompatibilityStatusRegistry").GetProperty("Current", CraftAny).GetValue(null, null);
            return new JObject { ["state"] = Member(now, "Availability").ToString(), ["types"] = (int)Member(now, "ItemTypes"), ["bases"] = (int)Member(now, "CreationBases"), ["recipes"] = (int)Member(now, "Recipes") };
        }

        /// <summary>The crafting mod's own lists, by the identity of every entry.</summary>
        private static JObject ProviderGraph()
        {
            Func<object, string> name = value => value == null ? "null" : value is BlueprintScriptableObject blueprint ? blueprint.name + " " + blueprint.AssetGuid : value is string ? (string)value : value.GetType().Name + " " + (value.GetType().GetField("Name", CraftAny)?.GetValue(value) ?? "");
            Func<string, IDictionary> index = field => (IDictionary)CraftMain().GetField(field, CraftAny).GetValue(null);
            Func<string, JArray> flat = field => new JArray(index(field).Keys.Cast<object>().Select(key => key + " = " + (index(field)[key] is IList list ? string.Join(" + ", list.Cast<object>().Select(name)) : name(index(field)[key]))).OrderBy(value => value, StringComparer.Ordinal));
            var data = (Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null);
            return new JObject
            {
                ["types"] = new JArray(data.Cast<object>().Select(name)),
                ["bases"] = new JArray(data.Cast<object>().Select(value => name(value) + ": " + string.Join(",", ((IEnumerable)Member(value, "NewItemBaseIDs") ?? new object[0]).Cast<object>().Select(name)))),
                ["children"] = flat("SubCraftingData"), ["typeIndex"] = flat("TypeToItem"), ["recipes"] = flat("EnchantmentIdToRecipe")
            };
        }

        private static string Digest(JObject graph) => graph.ToString(Newtonsoft.Json.Formatting.None).GetHashCode().ToString("x8") + ":" + string.Join("/", graph.Properties().Select(value => ((JArray)value.Value).Count.ToString()));

        private IEnumerable<object> Toggle(UnityModManager.ModEntry entry, bool on)
        {
            entry.Active = on;
            for (int frame = 0; frame < 10; frame++) yield return null;
        }

        /// <summary>A failed registration leaves the crafting mod's lists as they were, whatever else is in them.</summary>
        private IEnumerator<object> CraftedPublication()
        {
            UnityModManager.ModEntry entry = UnityModManager.modEntries.Single(value => value.Assembly == CraftMain().Assembly);
            var types = (IDictionary)CraftMain().GetField("TypeToItem", CraftAny).GetValue(null);
            var recipes = (IDictionary)CraftMain().GetField("EnchantmentIdToRecipe", CraftAny).GetValue(null);
            Type bridge = Product(BridgeType);
            JObject complete = ProviderGraph(), status = SupportStatus();
            Record["complete"] = Digest(complete);
            Expect((string)status["state"] == "Active", "the crafting support was not active: " + status);
            MethodInfo undo = bridge.GetMethod("RollbackCompatibilityGraph", CraftAny);
            undo.Invoke(null, null);
            JObject bare = ProviderGraph();
            Record["withoutThisMod"] = Digest(bare);
            Expect(!bare.ToString().Contains("KMG") || bare["recipes"].ToString().Contains("KMG") && !bare["types"].ToString().Contains("KMG") && !bare["bases"].ToString().Contains("KMG_"), "something of this mod stayed after it was taken back");
            foreach (object w in Toggle(entry, false)) yield return w;
            foreach (object w in Toggle(entry, true)) yield return w;
            Expect(JToken.DeepEquals(complete, ProviderGraph()) && JToken.DeepEquals(status, SupportStatus()), "switching off and on did not restore the complete support: " + SupportStatus());

            // A foreign base under one of this mod's weapon types, and a foreign recipe under Reliable.
            BlueprintItemWeapon last = ((IEnumerable)Member(bridge.GetProperty("Catalog", CraftAny).GetValue(null, null), "CustomFamilyRecognitionBases")).Cast<BlueprintItemWeapon>().Last();
            BlueprintItemWeapon foreign = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            object recipe = ((IEnumerable)Member(CraftData("ArmsAndArmor"), "Recipes")).Cast<object>().First();
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.Seed");
            // Read now: while the crafting mod is being switched on, the mod manager does not count it as active yet.
            Type recipeList = CraftMain().GetField("EnchantmentIdToRecipe", CraftAny).FieldType.GetGenericArguments()[1];
            foreach (object w in Toggle(entry, false)) yield return w;
            seeds = () => { types[last.Type.AssetGuid] = foreign; var list = (IList)Activator.CreateInstance(recipeList); list.Add(recipe); recipes[ReliableGuid] = list; };
            // The first index call is where this mod joins in; the seed has to be there just before.
            harmony.Patch(bridge.GetMethod("BeforeEquipmentIndexes", CraftAny), new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("SeedOnce", CraftAny)) { prioritiy = Priority.First }, null);
            foreach (object w in Toggle(entry, true)) yield return w;
            JObject failed = ProviderGraph(), after = SupportStatus();
            Record["afterConflict"] = new JObject { ["status"] = after, ["graph"] = Digest(failed), ["foreignBase"] = ReferenceEquals(types[last.Type.AssetGuid], foreign), ["reliableRecipes"] = ((IList)recipes[ReliableGuid]).Count };
            Expect((string)after["state"] == "Incompatible" && ReferenceEquals(types[last.Type.AssetGuid], foreign) && ((IList)recipes[ReliableGuid]).Count == 1 && ReferenceEquals(((IList)recipes[ReliableGuid])[0], recipe) &&
                JToken.DeepEquals(failed["types"], bare["types"]) && JToken.DeepEquals(failed["bases"], bare["bases"]) && JToken.DeepEquals(failed["children"], bare["children"]), "a conflicting entry was removed, or this mod left something behind: " + Record["afterConflict"]);
            seeds = null;
            harmony.UnpatchAll("KmgLoaderCompatHarness.Seed");

            // Without the conflict the next attempt is complete, and only once.
            foreach (object w in Toggle(entry, false)) yield return w;
            foreach (object w in Toggle(entry, true)) yield return w;
            JObject again = ProviderGraph();
            Record["retry"] = new JObject { ["status"] = SupportStatus(), ["graph"] = Digest(again) };
            Expect(JToken.DeepEquals(complete, again) && JToken.DeepEquals(status, SupportStatus()), "the retry after a conflict is not the complete support: " + Record["retry"]);
        }

        private static Action seeds;
        private static void SeedOnce() { Action now = seeds; seeds = null; now?.Invoke(); }

        private static UnityModManager.ModEntry ProviderEntry() => UnityModManager.modEntries.Single(value => value.Info.Id == "CraftMagicItems" || value.Info.Id == "CraftMagicItemsSupplement");

        /// <summary>Switches the crafting mod off for the next start of the game, the way the mod manager's window saves it.</summary>
        private IEnumerator<object> CraftedProviderOffNextStart()
        {
            UnityModManager.ModEntry entry = ProviderEntry();
            entry.Enabled = false;
            UnityModManager.SaveSettingsAndParams();
            Record["provider"] = entry.Info.Id;
            yield return null;
        }

        /// <summary>The crafting mod is off, then reported as broken, then switched on for the first time in this process.</summary>
        private IEnumerator<object> CraftedLateEnable()
        {
            Game.Instance.IsPaused = true;
            UnityModManager.ModEntry entry = ProviderEntry();
            Type coordinator = Product(CoordinatorType);
            Func<bool> patched = () => (bool)coordinator.GetField("_patched", CraftAny).GetValue(null);
            Record["offAtStart"] = new JObject { ["enabled"] = entry.Enabled, ["active"] = entry.Active, ["loaded"] = entry.Loaded, ["patched"] = patched(), ["status"] = SupportStatus() };
            Expect(!entry.Enabled && !entry.Active && !patched() && (string)Record["offAtStart"]["status"]["state"] == "InstalledDisabled", "a crafting mod that is off was not left alone: " + Record["offAtStart"]);

            FieldInfo error = typeof(UnityModManager.ModEntry).GetField("mErrorOnLoading", CraftAny);
            error.SetValue(entry, true);
            coordinator.GetMethod("TryResolveAndPatch", CraftAny).Invoke(null, new object[] { "harness-provider-error" });
            Record["reportedError"] = new JObject { ["patched"] = patched(), ["status"] = SupportStatus() };
            error.SetValue(entry, false);
            Expect(!patched() && (string)Record["reportedError"]["status"]["state"] == "ProviderFailed", "a crafting mod that failed to load was touched: " + Record["reportedError"]);
            coordinator.GetMethod("TryResolveAndPatch", CraftAny).Invoke(null, new object[] { "harness-provider-off" });

            entry.Enabled = true;
            foreach (object w in Toggle(entry, true)) yield return w;
            yield return ReachRealSeconds(2f);
            Record["switchedOn"] = new JObject { ["active"] = entry.Active, ["loaded"] = entry.Loaded, ["error"] = entry.ErrorOnLoading, ["patched"] = patched(), ["status"] = SupportStatus() };
            string state = (string)Record["switchedOn"]["status"]["state"];
            Expect(entry.Active && patched() && state == "Active", "the crafting support did not follow a late start: " + Record["switchedOn"]);
            JObject graph = ProviderGraph();
            Record["graph"] = Digest(graph);
            // Attaching again adds nothing.
            coordinator.GetMethod("TryResolveAndPatch", CraftAny).Invoke(null, new object[] { "harness-repeat" });
            foreach (object w in Toggle(entry, false)) yield return w;
            foreach (object w in Toggle(entry, true)) yield return w;
            Expect(JToken.DeepEquals(graph, ProviderGraph()), "a repeated attachment changed the crafting mod's lists");
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemEntityWeapon gun = Give(Firearm("Pistol"));
            LoadRound(gun);
            JObject held = Held(gun);
            ItemEntityWeapon made = CraftNow(gun, CraftedCopy(Firearm("Pistol"), "Enhancement1"));
            Record["upgrade"] = Held(made);
            Expect(InBag(made) && !InBag(gun) && JToken.DeepEquals(held, Held(made)), "an upgrade after a late start lost the pistol's records");
            Game.Instance.Player.Inventory.Remove(made);
        }

        // ---- a panel that is not the known one ----

        private static string brokenAnchor;
        private static MethodInfo panelButton;

        private static IEnumerable<CodeInstruction> BreakPanel(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction value in instructions)
            {
                bool anchor = (value.opcode == OpCodes.Call || value.opcode == OpCodes.Callvirt) && ReferenceEquals(value.operand, panelButton);
                bool text = value.opcode == OpCodes.Ldstr && (string)value.operand == "Keeps: ";
                if (brokenAnchor == "missing" && text) yield return new CodeInstruction(OpCodes.Ldstr, "Retains: ") { labels = value.labels };
                else if (brokenAnchor == "duplicate" && text) { yield return value; yield return new CodeInstruction(OpCodes.Pop); yield return new CodeInstruction(OpCodes.Ldstr, "Keeps: "); }
                else yield return value;
            }
        }

        /// <summary>Attaches this mod's panel support again. The change to the panel is made in between, while this mod is not
        /// on it, as when the crafting mod itself is a different build.</summary>
        private void ReinstallPanels(Action change)
        {
            Type coordinator = Product(CoordinatorType), guard = Product(ConversionGuardType);
            object contract = coordinator.GetField("_contract", CraftAny).GetValue(null);
            Type harmony = ((FieldInfo)Member(contract, "HarmonyInstanceField")).FieldType;
            string owner = (string)coordinator.GetField("HarmonyOwner", CraftAny).GetValue(null);
            MethodInfo unpatch = harmony.GetMethods().Single(value => value.Name == "UnpatchAll" && value.GetParameters().Length == 1);
            foreach (string group in new[] { ".reforge-panel", ".transmute-panel", ".reforged-ability" }) unpatch.Invoke(Activator.CreateInstance(harmony, owner + group), new object[] { owner + group });
            change();
            guard.GetMethod("Configure", CraftAny).Invoke(null, new[] { contract });
            coordinator.GetMethod("InstallConversionPanels", CraftAny).Invoke(null, new object[] { contract, harmony.GetConstructor(new[] { typeof(string) }), harmony.GetMethods().Single(value => value.Name == "Patch" && value.GetParameters().Length == 5),
                harmony.Assembly.GetType("HarmonyLib.HarmonyMethod", true).GetConstructor(new[] { typeof(MethodInfo) }), unpatch });
        }

        private IEnumerator<object> CraftedChangedPanel()
        {
            Game.Instance.IsPaused = true;
            Expect(HasConversions(), "this crafting mod changes neither looks nor types");
            Type guard = Product(ConversionGuardType);
            Func<string, string> off = name => (string)guard.GetProperty(name, CraftAny).GetValue(null);
            Type ui = CraftMain().Assembly.GetType("CraftMagicItems.UI.UnityModManager.UmmUiRenderer", true);
            panelButton = ui.GetMethod("RenderButton", CraftAny, null, new[] { typeof(string), typeof(bool) }, null);
            JObject status = SupportStatus();
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(200000);
            ItemsCollection bag = Game.Instance.Player.Inventory;
            BlueprintItemWeapon sword = ReforgeBase("Longsword"), axe = ReforgeBase("Battleaxe");
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.BreakPanel");
            try
            {
                foreach (string kind in new[] { "missing", "duplicate", null })
                {
                    var row = new JObject();
                    Record[kind ?? "restored"] = row;
                    brokenAnchor = kind;
                    MethodInfo panel = CraftMain().GetMethod("RenderReforgeSection", CraftAny);
                    ReinstallPanels(() =>
                    {
                        harmony.UnpatchAll("KmgLoaderCompatHarness.BreakPanel");
                        if (kind != null) harmony.Patch(panel, null, null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("BreakPanel", CraftAny)) { prioritiy = Priority.First });
                    });
                    row["reforgeOff"] = off("ReforgeOff");
                    row["transmuteOff"] = off("TransmuteOff");
                    row["status"] = SupportStatus();
                    Expect((off("ReforgeOff") != null) == (kind != null) && off("TransmuteOff") == null && JToken.DeepEquals(status, SupportStatus()), "a changed reforge panel turned off the wrong part: " + row);

                    // This mod's gun is not reforged and nothing is paid; an ordinary sword is.
                    ItemEntityWeapon pistol = Give(CraftedCopy(Firearm("Pistol"), "Enhancement1"));
                    var order = new Order();
                    var step = new JObject();
                    row["pistol"] = step;
                    foreach (object w in InWindow(step, pistol, "Musket", true, order)) yield return w;
                    Expect(kind == null ? order.Made != null && order.Paid > 0 : order.Made == null && order.Paid == 0 && InBag(pistol), "the pistol in a changed panel: " + row);
                    foreach (ItemEntity left in new ItemEntity[] { pistol, order.Made }) if (left != null && InBag(left)) bag.Remove(left);
                    ItemEntityWeapon blade = Give(CraftedCopy(sword, "Enhancement1"));
                    order = new Order();
                    step = new JObject();
                    row["longsword"] = step;
                    foreach (object w in InWindow(step, blade, axe.Name, true, order)) yield return w;
                    Expect(order.Made != null && order.Paid == axe.Cost && order.Made.Blueprint.Type == axe.Type, "an ordinary reforge no longer works: " + row);
                    if (order.Made != null) bag.Remove(order.Made);

                    // The other operation and the plain upgrade are not affected.
                    ItemEntityWeapon looks = Give(CraftedCopy(Firearm("Pistol"), "Enhancement1"));
                    LoadRound(looks);
                    JObject held = Held(looks);
                    order = new Order();
                    step = new JObject();
                    row["newLook"] = step;
                    foreach (object w in InWindow(step, looks, null, true, order)) yield return w;
                    Expect(order.Made != null && JToken.DeepEquals(held, Held(order.Made)), "the look of a pistol can no longer be changed: " + row);
                    if (order.Made != null) bag.Remove(order.Made);
                    step = new JObject();
                    row["unclearPistol"] = step;
                    ItemEntityWeapon unclear = Give(Firearm("Pistol"));
                    LoadRound(unclear);
                    Infuse(unclear, Game.Instance.Player.MainCharacter.Value, 8, 0);
                    SetState(unclear, StateOf(0, "Normal"));
                    foreach (object w in PressCraft(step, Game.Instance.Player.MainCharacter.Value, CraftData("KMGMagicFirearms"), null, CraftedCopy(Firearm("Pistol"), "Enhancement1"), unclear)) yield return w;
                    Expect((string)step["button"] == null, "the ordinary upgrade guard went with the panel: " + row);
                    bag.Remove(unclear);
                }
            }
            finally
            {
                brokenAnchor = null;
                harmony.UnpatchAll("KmgLoaderCompatHarness.BreakPanel");
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }
    }
}
