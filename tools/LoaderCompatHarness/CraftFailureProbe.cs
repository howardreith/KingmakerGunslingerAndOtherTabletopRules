using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Draws one control of the crafting mod on real IMGUI passes, presses its button once, and can make the game or the
    /// crafting mod throw at one named point of the work that follows.
    /// </summary>
    internal sealed class CraftPress : MonoBehaviour
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool installed;
        private static CraftPress current;

        /// <summary>"begin": after payment, before anything is made. "removed": the original is gone, the result not yet in.
        /// "restoring": the same, and putting the original back reports an error too. "blocked": the same, and the original
        /// is not let in at all. "stored": the result is in. "entered": the result is in the bag and not yet in its slot. "stuck":
        /// the same, and the result cannot be taken out of the bag again. "unslotted": the same as "entered", and the original's
        /// slot does not take it back. "queued": the project is in the timer only. "estimate": the
        /// project is complete.</summary>
        internal static string Point;
        internal static readonly HashSet<BlueprintItem> For = new HashSet<BlueprintItem>();
        internal static bool AnyItem;
        internal static readonly HashSet<ItemEntity> Originals = new HashSet<ItemEntity>();
        private static bool inserting;
        internal static int Thrown;
        internal static readonly List<string> Said = new List<string>();

        internal Action Draw;
        internal bool Pressed;
        internal int Repaints;
        internal string Button;
        internal Exception Error;
        internal readonly List<string> Labels = new List<string>();

        internal static void Install(Type main)
        {
            if (installed) return;
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.CraftPress");
            Func<string, HarmonyMethod> own = name => new HarmonyMethod(typeof(CraftPress).GetMethod(name, Any));
            harmony.Patch(typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUILayoutOption[]) }), null, own("OnButton"));
            harmony.Patch(main.Assembly.GetType("CraftMagicItems.UI.UnityModManager.UmmUiRenderer", true).GetMethod("RenderLabelRow", Any), own("OnLabel"), null);
            harmony.Patch(typeof(ItemsCollection).GetMethod("Add", new[] { typeof(ItemEntity), typeof(bool) }), own("BeforeAdd"), own("AfterAdd"));
            harmony.Patch(typeof(ItemsCollection).GetMethod("Remove", new[] { typeof(ItemEntity), typeof(int) }), own("BeforeRemove"), null);
            harmony.Patch(typeof(ItemSlot).GetMethod("InsertItem", new[] { typeof(ItemEntity) }), own("BeforeInsert"), own("AfterInsert"));
            harmony.Patch(main.GetMethod("AddBattleLogMessage", Any), own("BeforeSay"), null);
            harmony.Patch(main.GetMethod("CalculateProjectEstimate", Any), own("BeforeEstimate"), null);
            Type timer = main.GetMethod("GetCraftingTimerComponentForCaster", Any).ReturnType;
            harmony.Patch(timer.GetMethod("AddProject", Any), null, own("AfterQueue"));
            harmony.Patch(typeof(Kingmaker.UI.Log.BattleLogView).GetMethod("AddLogEntry", new[] { typeof(Kingmaker.UI.Log.LogItemData), typeof(bool) }), own("OnLogged"), null);
            installed = true;
        }

        internal static CraftPress Open(Action draw)
        {
            current = new GameObject("KmgCraftPress").AddComponent<CraftPress>();
            current.Draw = draw;
            return current;
        }

        internal void Close() { current = null; Destroy(gameObject); }

        internal static void Arm(string point, params BlueprintItem[] items)
        {
            Point = point;
            Thrown = 0;
            inserting = false;
            For.Clear();
            Originals.Clear();
            foreach (BlueprintItem item in items) For.Add(item);
        }

        private void OnGUI()
        {
            if (!ReferenceEquals(current, this) || Pressed || Error != null) return;
            GUILayout.BeginArea(new Rect(20, 20, 900, 300), GUI.skin.box);
            try { Draw(); }
            catch (TargetInvocationException exception) { Error = exception.InnerException; }
            GUILayout.EndArea();
            if (Event.current.type == EventType.Repaint) Repaints++;
        }

        private static void OnButton(string __0, ref bool __result)
        {
            if (current == null || Event.current.type != EventType.Repaint || current.Pressed) return;
            current.Button = __0;
            current.Pressed = true;
            __result = true;
        }

        private static void OnLabel(string __0) { if (current != null && !current.Labels.Contains(__0)) current.Labels.Add(__0); }

        private static void Throw(string point)
        {
            Thrown++;
            if (!new[] { "restoring", "blocked", "stuck", "unslotted" }.Contains(point)) Point = null;
            throw new InvalidOperationException("harness fault: " + point);
        }

        private static void BeforeSay() { if (Point == "begin") Throw(Point); }

        private static void BeforeEstimate() { if (Point == "estimate") Throw(Point); }

        private static void AfterQueue() { if (Point == "queued") Throw(Point); }

        private static bool IsResult(ItemEntity item) => item != null && !Originals.Contains(item) && (AnyItem || For.Contains(item.Blueprint));

        private static void BeforeAdd(ItemEntity __0) { if ((Point == "removed" || Point == "restoring" || Point == "blocked") && IsResult(__0) || Point == "blocked" && Originals.Contains(__0)) Throw(Point); }

        private static void AfterAdd(ItemEntity __0) { if (Point == "restoring" && Originals.Contains(__0) || Point == "stored" && !inserting && IsResult(__0) || (Point == "entered" || Point == "stuck" || Point == "unslotted") && inserting && IsResult(__0)) Throw(Point); }

        private static void BeforeRemove(ItemEntity __0) { if (Point == "stuck" && IsResult(__0)) Throw(Point); }

        // An item that goes straight into a hand is only in once the slot holds it.
        private static void BeforeInsert(ItemEntity __0)
        {
            if (Point == "unslotted" && Originals.Contains(__0)) Throw(Point);
            inserting = true;
        }

        private static void AfterInsert(ItemEntity __0)
        {
            inserting = false;
            if (Point == "stored" && IsResult(__0)) Throw(Point);
        }

        // Only what the player gets to see: the crafting mod silences the log around its own bag changes.
        private static void OnLogged(Kingmaker.UI.Log.LogItemData __0) { if (__0 != null && !Kingmaker.UI.Log.DisableBattleLog.Disabled) Said.Add(__0.Msg); }
    }

    /// <summary>
    /// What is left after a paid craft fails: "craftedPaidFailures" at the crafting mod's own button, "craftedWorkFailures"
    /// when a timed project ends, "craftedConversionFailures" for a new type and a new look.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string GuardRefund = "cost was returned";

        /// <summary>Everything a failed craft must leave as it was, by object identity.</summary>
        private sealed class Books
        {
            internal long Money;
            internal object[] Bag, Stash, Slots, Projects, Creations, Indexed, Bonds;
            internal string[] Items;

            internal static Books Read(UnitEntityData caster, params ItemEntityWeapon[] weapons)
            {
                Kingmaker.Player player = Game.Instance.Player;
                IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
                return new Books
                {
                    Money = player.Money,
                    Bag = player.Inventory.Cast<object>().ToArray(),
                    Stash = player.SharedStash.Cast<object>().ToArray(),
                    Slots = caster.Body.HandsEquipmentSets.SelectMany(set => new object[] { set.PrimaryHand.MaybeItem, set.SecondaryHand.MaybeItem }).ToArray(),
                    Projects = DeedLifecycleProbe.Projects(caster, out object timer).Cast<object>().ToArray(),
                    Creations = ((IList)CraftMain().GetField("ItemCreationProjects", CraftAny).GetValue(null)).Cast<object>().ToArray(),
                    Indexed = index.Keys.Cast<object>().SelectMany(key => new[] { key, index[key] }).ToArray(),
                    Bonds = Kingmaker.UI.Common.UIUtility.GetGroup(true).Select(unit => CraftCall("GetBondedItemComponentForCaster", unit.Descriptor, false)).SelectMany(bond => bond == null ? new object[2] : new[] { BondField(bond, "ownerItem").GetValue(bond), BondField(bond, "everyoneElseItem").GetValue(bond) }).ToArray(),
                    Items = player.Inventory.Concat(player.SharedStash).Select(item => item.Blueprint.AssetGuid + " x" + item.Count + " @" + item.InventorySlotIndex + " t" + item.Time.Ticks)
                        .Concat(weapons.Select(item => Held(item) + " " + string.Join(",", item.EnchantmentsCollection.RawFacts.Cast<ItemEnchantment>().Select(value => value.Blueprint.AssetGuid + "/" + value.EndTime).OrderBy(value => value, StringComparer.Ordinal)))).ToArray()
                };
            }

            /// <summary>The names of what differs, for a report that says what went wrong.</summary>
            internal string[] Differences(Books now) => new[]
            {
                Money == now.Money ? null : "money " + (now.Money - Money),
                Bag.SequenceEqual(now.Bag) ? null : "bag or its order",
                Stash.SequenceEqual(now.Stash) ? null : "stash or its order",
                Slots.SequenceEqual(now.Slots) ? null : "weapon sets",
                Projects.SequenceEqual(now.Projects) ? null : "projects",
                Creations.SequenceEqual(now.Creations) ? null : "creation list",
                Indexed.SequenceEqual(now.Indexed) ? null : "upgrade index",
                Bonds.SequenceEqual(now.Bonds) ? null : "bonds",
                Items.SequenceEqual(now.Items) ? null : "item records: " + string.Join(" | ", Items.Except(now.Items).Take(3)) + " -> " + string.Join(" | ", now.Items.Except(Items).Take(3))
            }.Where(value => value != null).ToArray();
        }

        private static object CraftData(string name) => ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().Single(value => (string)Member(value, "Name") == name);

        private static FieldInfo BondField(object bond, string name) => bond.GetType().GetField(name, CraftAny);

        private static object CraftSettings() => CraftMain().GetField("ModSettings", CraftAny).GetValue(null);

        private IEnumerable<object> PressCraft(JObject row, UnitEntityData caster, object data, object recipe, BlueprintItem result, ItemEntity source)
        {
            CraftPress.Install(CraftMain());
            CraftPress.Said.Clear();
            MethodInfo control = CraftMain().GetMethod("RenderRecipeBasedCraftItemControl", CraftAny);
            CraftPress press = CraftPress.Open(() => control.Invoke(null, new[] { caster, data, recipe, 1, result, source }));
            yield return Until("the craft button", () => press.Pressed || press.Error != null || press.Repaints > 5, 10);
            press.Close();
            row["button"] = press.Button;
            row["labels"] = new JArray(press.Labels);
            row["thrown"] = CraftPress.Thrown;
            row["seenByCraftingMod"] = press.Error?.Message;
            row["said"] = new JArray(CraftPress.Said);
            CraftPress.Point = null;
        }

        private static object MaterialRecipe(BlueprintItem gem, int count, BlueprintAbility spell)
        {
            // A real recipe of the mod with one spell that uses up a gem.
            object recipe = ((IEnumerable)Member(CraftData("KMGMagicFirearms"), "Recipes")).Cast<object>().First();
            object copy = typeof(object).GetMethod("MemberwiseClone", CraftAny).Invoke(recipe, null);
            copy.GetType().GetField("PrerequisiteSpells", CraftAny).SetValue(copy, new[] { spell });
            return copy;
        }

        private IEnumerator<object> CraftedPaidFailures()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            var held = new HashSet<ItemEntity>(bag.Concat(stash));
            HandsEquipmentSet[] sets = caster.Body.HandsEquipmentSets.ToArray();
            ItemEntity[] worn = sets.SelectMany(set => new[] { set.PrimaryHand.MaybeItem, set.SecondaryHand.MaybeItem }).ToArray();
            foreach (HandsEquipmentSet set in sets) foreach (HandSlot hand in new[] { set.PrimaryHand, set.SecondaryHand }) if (hand.HasItem) hand.RemoveItem();
            object settings = CraftSettings();
            FieldInfo instant = settings.GetType().GetField("CraftingTakesNoTime", CraftAny), free = settings.GetType().GetField("CraftingCostsNoGold", CraftAny);
            bool instantBefore = (bool)instant.GetValue(settings), freeBefore = (bool)free.GetValue(settings);
            free.SetValue(settings, false);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            IList projects = Projects(caster, out object timer);
            object firearms = CraftData("KMGMagicFirearms");
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1");
            try
            {
                // An upgrade that is finished at once, from every place a pistol can be in.
                foreach (string place in new[] { "bag", "stash", "hand", "offHand", "otherSet" })
                    foreach (string fault in new[] { null, "begin", "removed", "restoring", "blocked", "stored" })
                    {
                        string key = "instant/" + place + "/" + (fault ?? "none");
                        var row = new JObject();
                        Record[key] = row;
                        instant.SetValue(settings, true);
                        ItemEntityWeapon pistol = Give(plain), twin = Give(plain);
                        LoadRound(pistol);
                        Infuse(pistol, caster, 8, 0);
                        ProductItems.BindBattered(pistol, caster);
                        HandSlot slot = place == "hand" ? caster.Body.CurrentHandsEquipmentSet.PrimaryHand : place == "offHand" ? caster.Body.CurrentHandsEquipmentSet.SecondaryHand
                            : place == "otherSet" ? sets.First(set => !ReferenceEquals(set, caster.Body.CurrentHandsEquipmentSet)).PrimaryHand : null;
                        if (place == "stash") { bag.Remove(pistol); stash.Add(pistol); }
                        slot?.InsertItem(pistol);
                        Give(plain);
                        JObject records = Held(pistol);
                        Books before = Books.Read(caster, pistol, twin);
                        CraftPress.Arm(fault, copy);
                        CraftPress.Originals.Add(pistol);
                        foreach (object w in PressCraft(row, caster, firearms, null, copy, pistol)) yield return w;
                        Books after = Books.Read(caster, pistol, twin);
                        string[] different = before.Differences(after);
                        row["different"] = new JArray(different);
                        ItemEntityWeapon made = (place == "stash" ? stash : bag).OfType<ItemEntityWeapon>().SingleOrDefault(value => value.Blueprint == copy);
                        row["made"] = made == null ? null : Held(made);
                        row["paid"] = before.Money - after.Money;
                        bool told = CraftPress.Said.Any(value => value.Contains(GuardRefund));
                        Expect((string)row["button"] != null && (fault == null ? (int)row["thrown"] == 0 : (int)row["thrown"] >= 1), key + ": the button or the seeded fault did not work: " + row);
                        if (fault == null || fault == "stored")
                            Expect(made != null && (long)row["paid"] > 0 && !bag.Contains(pistol) && !stash.Contains(pistol) && (slot == null || ReferenceEquals(slot.MaybeItem, made)) &&
                                JToken.DeepEquals(records, row["made"]) && !told && projects.Count == 0, key + ": the paid upgrade is not complete: " + row);
                        else Expect(different.Length == 0 && made == null && told, key + ": the failed upgrade was not undone: " + row);
                        foreach (HandsEquipmentSet set in sets) foreach (HandSlot hand in new[] { set.PrimaryHand, set.SecondaryHand }) if (hand.HasItem) hand.RemoveItem();
                        foreach (ItemsCollection from in new[] { bag, stash }) foreach (ItemEntity left in from.Where(value => !held.Contains(value)).ToArray()) from.Remove(left);
                    }

                // A timed upgrade, a timed new pistol, and a new pistol at once.
                foreach (string kind in new[] { "timedUpgrade", "timedNew", "instantNew" })
                    foreach (string fault in kind == "instantNew" ? new[] { null, "begin", "removed", "stored" } : new[] { null, "begin", "queued", "estimate" })
                    {
                        string key = kind + "/" + (fault ?? "none");
                        var row = new JObject();
                        Record[key] = row;
                        instant.SetValue(settings, kind == "instantNew");
                        ItemEntityWeapon pistol = kind == "timedUpgrade" ? Give(plain) : null;
                        if (pistol != null) LoadRound(pistol);
                        ItemEntityWeapon[] watched = pistol == null ? new ItemEntityWeapon[0] : new[] { pistol };
                        Books before = Books.Read(caster, watched);
                        CraftPress.Arm(fault, copy);
                        foreach (object w in PressCraft(row, caster, firearms, null, copy, pistol)) yield return w;
                        Books after = Books.Read(caster, watched);
                        string[] different = before.Differences(after);
                        row["different"] = new JArray(different);
                        row["paid"] = before.Money - after.Money;
                        int made = bag.Count(copy);
                        row["made"] = made;
                        bool told = CraftPress.Said.Any(value => value.Contains(GuardRefund));
                        Expect((string)row["button"] != null && (int)row["thrown"] == (fault == null ? 0 : 1), key + ": the button or the seeded fault did not work: " + row);
                        if (fault == null || fault == "estimate" || fault == "stored")
                        {
                            object project = projects.Cast<object>().SingleOrDefault();
                            bool queued = project != null && after.Indexed.Contains(project) == (pistol != null) && after.Creations.Contains(project) == (pistol == null);
                            Expect((long)row["paid"] > 0 && !told && (kind == "instantNew" ? made == 1 && project == null : made == 0 && queued), key + ": what was paid for is not there: " + row);
                            if (project != null)
                            {
                                long purse = Game.Instance.Player.Money;
                                CraftCall("CancelCraftingProject", project);
                                row["refundOnCancel"] = Game.Instance.Player.Money - purse;
                                Expect((long)row["refundOnCancel"] == (long)row["paid"] && projects.Count == 0, key + ": cancelling did not return the price: " + row);
                            }
                        }
                        else Expect(different.Length == 0 && told, key + ": the failed order was not undone: " + row);
                        foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                    }

                // Used-up materials come back with the gold. The mod only uses them up for spell items, so its scroll data is used.
                {
                    var row = new JObject();
                    Record["materials"] = row;
                    BlueprintAbility spell = ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(value => value.MaterialComponent != null && value.MaterialComponent.Item != null).OrderBy(value => value.name, StringComparer.Ordinal).First();
                    BlueprintItem gem = spell.MaterialComponent.Item;
                    object scrolls = ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().First(value => value.GetType().Name == "SpellBasedItemCraftingData" && (int)Member(value, "Charges") > 0);
                    int uses = (int)Member(scrolls, "Charges") * spell.MaterialComponent.Count, stock = bag.Count(gem);
                    bag.Add(gem, uses + 1);
                    instant.SetValue(settings, true);
                    foreach (string fault in new[] { null, "begin" })
                    {
                        int gems = bag.Count(gem);
                        long purse = Game.Instance.Player.Money;
                        var step = new JObject();
                        row[fault ?? "none"] = step;
                        CraftPress.Arm(fault, copy);
                        if (fault == null) bag.Add(gem, uses);
                        gems = bag.Count(gem);
                        foreach (object w in PressCraft(step, caster, scrolls, MaterialRecipe(gem, uses, spell), copy, null)) yield return w;
                        step["gemsUsed"] = gems - bag.Count(gem);
                        step["paid"] = purse - Game.Instance.Player.Money;
                        Expect((string)step["button"] != null && (fault == null ? (int)step["gemsUsed"] == uses && (long)step["paid"] > 0 : (int)step["thrown"] == 1 && (int)step["gemsUsed"] == 0 && (long)step["paid"] == 0),
                            "materials were not handled like the gold: " + row);
                        foreach (ItemEntity left in bag.OfType<ItemEntityWeapon>().Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                    }
                    if (bag.Count(gem) > stock) bag.Remove(gem, bag.Count(gem) - stock);
                }

                // An unclear record: the reason is shown where the button would be.
                {
                    var row = new JObject();
                    Record["refusedBeforePayment"] = row;
                    ItemEntityWeapon pistol = Give(plain);
                    LoadRound(pistol);
                    Infuse(pistol, caster, 8, 0);
                    SetState(pistol, StateOf(0, "Normal"));
                    Books before = Books.Read(caster, pistol);
                    foreach (object w in PressCraft(row, caster, firearms, null, copy, pistol)) yield return w;
                    row["different"] = new JArray(before.Differences(Books.Read(caster, pistol)));
                    Expect((string)row["button"] == null && ((JArray)row["labels"]).Any(value => ((string)value).Contains("infused cartridge is unclear")) && ((JArray)row["different"]).Count == 0, "an unclear pistol could be paid for: " + row);
                    bag.Remove(pistol);
                }

                // The crafting mod's other work is its own: the same fault on a longsword is not undone and not reported.
                {
                    var row = new JObject();
                    Record["ordinaryLongsword"] = row;
                    BlueprintItemWeapon sword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
                    ItemEntityWeapon owned = Give(sword);
                    BlueprintItemWeapon better = CraftedCopy(sword, "Enhancement1");
                    long purse = Game.Instance.Player.Money;
                    CraftPress.Arm("begin", better);
                    foreach (object w in PressCraft(row, caster, CraftData("ArmsAndArmor"), null, better, owned)) yield return w;
                    row["paid"] = purse - Game.Instance.Player.Money;
                    Expect((int)row["thrown"] == 1 && (long)row["paid"] > 0 && ((string)row["seenByCraftingMod"] ?? "").Contains("harness fault") && !CraftPress.Said.Any(value => value.Contains(GuardRefund)) && InBag(owned),
                        "this mod interfered with an ordinary craft: " + row);
                    bag.Remove(owned);
                }
            }
            finally
            {
                CraftPress.Point = null;
                instant.SetValue(settings, instantBefore);
                free.SetValue(settings, freeBefore);
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                foreach (ItemsCollection from in new[] { bag, stash }) foreach (ItemEntity left in from.Where(value => !held.Contains(value)).ToArray()) from.Remove(left);
                for (int place = 0; place < worn.Length; place++) if (worn[place] != null) (place % 2 == 0 ? sets[place / 2].PrimaryHand : sets[place / 2].SecondaryHand).InsertItem(worn[place]);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        /// <summary>One order in the crafter's list, as the mod itself puts it there. Without a source it is a new item.</summary>
        private static object Commission(UnitEntityData caster, ItemEntityWeapon source, ItemEntityWeapon result, int gold, int target, string data)
        {
            IList projects = Projects(caster, out object timer);
            Type type = projects.GetType().GetGenericArguments()[0];
            ConstructorInfo constructor = type.GetConstructors(CraftAny).Single(value => value.GetParameters().Length > 5);
            ParameterInfo[] parameters = constructor.GetParameters();
            object[] arguments = parameters.Select(value => value.HasDefaultValue ? value.DefaultValue : null).ToArray();
            arguments[0] = caster; arguments[1] = target; arguments[2] = gold; arguments[3] = 1; arguments[4] = result; arguments[5] = data;
            arguments[Array.FindIndex(parameters, value => value.Name == "upgradeItem")] = source;
            foreach (string list in new[] { "spellPrerequisites", "featPrerequisites", "crafterPrerequisites" })
            {
                int index = Array.FindIndex(parameters, value => value.Name == list);
                arguments[index] = Array.CreateInstance(parameters[index].ParameterType.GetElementType(), 0);
            }
            object project = constructor.Invoke(arguments);
            CraftCall("AddNewProject", caster.Descriptor, project);
            return project;
        }

        private IEnumerator<object> CraftedWorkFailures()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            Kingmaker.EntitySystem.Stats.ModifiableValue arcana = caster.Stats.GetStat(Kingmaker.EntitySystem.Stats.StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            IList projects = Projects(caster, out object timer), creations = (IList)CraftMain().GetField("ItemCreationProjects", CraftAny).GetValue(null);
            IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            const string Arms = "ArmsAndArmor", Guns = "KMGMagicFirearms";
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1"), musket = CraftedCopy(Firearm("Musket"), "Enhancement1");
            BlueprintItemWeapon sword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword"), better = CraftedCopy(sword, "Enhancement1");
            Func<object, string> message = project => (string)Member(project, "LastMessage") ?? "";
            Func<BlueprintItem, int> finished = item => CraftPress.Said.Count(value => value.Contains("has completed crafting <b>" + item.Name + "</b>"));
            try
            {
                foreach (string fault in new[] { "removed", "restoring", "blocked" })
                {
                    var row = new JObject();
                    Record[fault] = row;
                    ItemEntityWeapon ordinary = Give(sword), pistol = Give(plain), away = Give(plain), slow = Give(sword);
                    LoadRound(pistol);
                    Infuse(pistol, caster, 8, 0);
                    var results = new[] { new ItemEntityWeapon(better), new ItemEntityWeapon(copy), new ItemEntityWeapon(musket), new ItemEntityWeapon(copy), new ItemEntityWeapon(better) };
                    foreach (ItemEntityWeapon result in results) result.Identify();
                    object a = Commission(caster, ordinary, results[0], 100, 1, Arms), b = Commission(caster, pistol, results[1], 110, 1, Guns), c = Commission(caster, null, results[2], 120, 1, Guns),
                        d = Commission(caster, away, results[3], 130, 1, Guns), e = Commission(caster, slow, results[4], 140, 1000000, Arms);
                    bag.Remove(away);
                    JObject records = Held(pistol);
                    int place = bag.ToList().IndexOf(pistol), grid = pistol.InventorySlotIndex;
                    CraftPress.Said.Clear();
                    CraftPress.Arm(fault, copy, musket);
                    CraftPress.Originals.Add(pistol);
                    Exception seen = null;
                    try { Work(caster); } catch (TargetInvocationException exception) { seen = exception.InnerException; }
                    row["thrown"] = CraftPress.Thrown;
                    CraftPress.Point = null;
                    row["seenByCraftingMod"] = seen?.Message;
                    row["said"] = new JArray(CraftPress.Said);
                    row["left"] = new JArray(projects.Cast<object>().Select(value => ReferenceEquals(value, a) ? "a" : ReferenceEquals(value, b) ? "b" : ReferenceEquals(value, c) ? "c" : ReferenceEquals(value, d) ? "d" : ReferenceEquals(value, e) ? "e" : "?"));
                    row["messages"] = new JArray(new[] { b, c, d }.Select(message));
                    row["sourcePlace"] = new JArray(place, bag.ToList().IndexOf(pistol), grid, pistol.InventorySlotIndex);
                    // "removed" happens once: the pistol fails and the new musket is done. The other two stop the musket as well.
                    bool once = fault == "removed";
                    Expect(seen == null && string.Join("", row["left"]) == (once ? "bde" : "bcde") && InBag(results[0]) && !InBag(ordinary) && InBag(results[2]) == once && creations.Contains(c) != once, "the mixed list did not go on after the failure: " + row);
                    Expect(finished(better) == 1 && finished(musket) == (once ? 1 : 0), "a finished item was not announced, or one that does not exist was: " + row);
                    Expect(InBag(pistol) && !InBag(results[1]) && ReferenceEquals(index[pistol], b) && ReferenceEquals(index[away], d) && message(b).Contains("It is unchanged") && message(d).StartsWith("Waiting for the original") &&
                        JToken.DeepEquals(records, Held(pistol)) && Tokens(results[1]).Length == 0 && Infusion(results[1]) == null, "the failed project did not keep its pistol: " + row);
                    Expect(finished(copy) == 0, "a pistol was announced that was never handed over: " + row);
                    Expect((int)row["sourcePlace"][2] == (int)row["sourcePlace"][3], "the pistol moved in the bag: " + row);

                    // The next day it works, once.
                    CraftPress.Said.Clear();
                    Work(caster);
                    row["afterRetry"] = new JObject { ["left"] = projects.Count, ["made"] = InBag(results[1]), ["sourceInBag"] = InBag(pistol), ["record"] = Held(results[1]), ["said"] = new JArray(CraftPress.Said) };
                    Expect(!projects.Contains(b) && !projects.Contains(c) && !creations.Contains(c) && InBag(results[1]) && InBag(results[2]) && !InBag(pistol) && !index.Contains(pistol) && JToken.DeepEquals(records, row["afterRetry"]["record"]) && finished(copy) > 0,
                        "the second attempt did not finish the project: " + row);
                    long purse = Game.Instance.Player.Money;
                    CraftCall("CancelCraftingProject", d);
                    row["refund"] = Game.Instance.Player.Money - purse;
                    Expect((long)row["refund"] == 130 && !projects.Contains(d) && !index.Contains(away), "the waiting project was not refunded: " + row);
                    foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                    foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                }

                // The result is in and only then something fails: done, once, with no second copy the next day.
                {
                    var row = new JObject();
                    Record["stored"] = row;
                    ItemEntityWeapon pistol = Give(plain), made = new ItemEntityWeapon(copy);
                    LoadRound(pistol);
                    Commission(caster, pistol, made, 100, 1, Guns);
                    CraftPress.Said.Clear();
                    CraftPress.Arm("stored", copy);
                    Work(caster);
                    row["thrown"] = CraftPress.Thrown;
                    CraftPress.Point = null;
                    Work(caster);
                    row["left"] = projects.Count;
                    row["copies"] = bag.Count(copy);
                    row["said"] = new JArray(CraftPress.Said);
                    Expect((int)row["thrown"] == 1 && projects.Count == 0 && bag.Count(copy) == 1 && !InBag(pistol) && Tokens(made).Length == 1 && finished(copy) == 1, "a delivered pistol was not final: " + row);
                }
            }
            finally
            {
                CraftPress.Point = null;
                arcana.BaseValue = skill;
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
            }
            yield return null;
        }

        private IEnumerator<object> CraftedConversionFailures()
        {
            Game.Instance.IsPaused = true;
            Expect(HasConversions(), "this crafting mod changes neither looks nor types");
            CraftPress.Install(CraftMain());
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            HandSlot hand = caster.Body.PrimaryHand;
            ItemEntity worn = hand.MaybeItem;
            if (worn != null) hand.RemoveItem();
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(100000);
            BlueprintItemWeapon sword = ReforgeBase("Longsword"), katana = SavedNamed();
            var cases = new[]
            {
                new { Key = "pistolIntoMusket", Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(CraftedCopy(Firearm("Pistol"), "Enhancement1")); LoadRound(gun); Infuse(gun, caster, 8, 0); return gun; }), Into = ReforgeBase("Musket") },
                new { Key = "longswordIntoPistol", Make = (Func<ItemEntityWeapon>)(() => Give(CraftedCopy(sword, "Enhancement1"))), Into = ReforgeBase("Pistol") },
                new { Key = "namedKatanaIntoLongsword", Make = (Func<ItemEntityWeapon>)(() => Give(CraftedCopy(katana))), Into = sword },
                new { Key = "pistolNewLook", Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Pistol")); LoadRound(gun); return gun; }), Into = (BlueprintItemWeapon)null }
            };
            try
            {
                foreach (var test in cases)
                    foreach (bool wielded in new[] { false, true })
                        foreach (string fault in new[] { "removed", "restoring", "blocked", "stored" })
                        {
                            string key = test.Key + (wielded ? "/hand/" : "/bag/") + fault;
                            var row = new JObject();
                            Record[key] = row;
                            ItemEntityWeapon source = test.Make();
                            if (wielded) hand.InsertItem(source);
                            Books before = Books.Read(caster, source);
                            CraftPress.Said.Clear();
                            // The result's own blueprint is not known yet, so the fault takes the next item that comes in.
                            CraftPress.Arm(fault);
                            CraftPress.AnyItem = true;
                            CraftPress.Originals.Add(source);
                            Exception seen = null;
                            try
                            {
                                if (test.Into == null) CraftCall("TransmuteItemAppearance", source, Looks(source.Blueprint).First(value => ModelOf(value).name != ModelOf(source.Blueprint).name));
                                else CraftCall("ReforgeItem", source, test.Into, new List<BlueprintItemEnchantment>(source.Blueprint.Enchantments), test.Into.Cost);
                            }
                            catch (TargetInvocationException exception) { seen = exception.InnerException; }
                            row["thrown"] = CraftPress.Thrown;
                            CraftPress.Point = null;
                            CraftPress.AnyItem = false;
                            Books after = Books.Read(caster, source);
                            string[] different = before.Differences(after);
                            row["seenByCraftingMod"] = seen?.Message;
                            row["different"] = new JArray(different);
                            row["paid"] = before.Money - after.Money;
                            row["said"] = new JArray(CraftPress.Said);
                            bool told = CraftPress.Said.Any(value => value.Contains(test.Into == null ? "unchanged" : GuardRefund));
                            if (fault == "stored")
                            {
                                ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => !before.Bag.Contains(value));
                                Expect(made != null && !InBag(source) && (long)row["paid"] == (test.Into == null ? 0 : test.Into.Cost) && (!wielded || ReferenceEquals(hand.MaybeItem, made)) && !told, key + ": the paid change is not complete: " + row);
                            }
                            else Expect(different.Length == 0 && told && CraftPress.Said.Count == 1 && (int)row["thrown"] >= 1, key + ": the failed change was not undone, or was announced: " + row);
                            if (hand.HasItem) hand.RemoveItem();
                            foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                        }
            }
            finally
            {
                CraftPress.Point = null;
                CraftPress.AnyItem = false;
                if (hand.HasItem) hand.RemoveItem();
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                if (worn != null) hand.InsertItem(worn);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
            yield return null;
        }
    }
}
