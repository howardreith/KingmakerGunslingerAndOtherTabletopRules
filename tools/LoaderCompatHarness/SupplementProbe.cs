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
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Draws the crafting mod's own window on real IMGUI passes and works it like a player: it picks named entries of the
    /// mod's selection grids and presses one of its buttons. Only the mouse is replaced. Records every label and button.
    /// </summary>
    internal sealed class CraftMenu : MonoBehaviour
    {
        private static bool installed;
        private static CraftMenu current;

        internal readonly Dictionary<string, string> Picks = new Dictionary<string, string>();
        internal readonly Dictionary<string, string[]> Options = new Dictionary<string, string[]>();
        internal readonly List<string> Labels = new List<string>(), Buttons = new List<string>();
        internal string Press, Pressed, Failure, AfterPress;
        /// <summary>The craft button at the end of a panel: its text, and whether to press it.</summary>
        internal string Offer;
        internal bool Buy;
        private Action draw;
        internal int Repaints;
        private UnityModManager.ModEntry entry;

        internal static CraftMenu Open(Type main, string section, Action draw = null)
        {
            const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            if (!installed)
            {
                Type ui = main.Assembly.GetType("CraftMagicItems.UI.UnityModManager.UmmUiRenderer", true);
                HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.CraftMenu");
                Func<string, HarmonyMethod> own = name => new HarmonyMethod(typeof(CraftMenu).GetMethod(name, Any));
                harmony.Patch(ui.GetMethod("RenderLabelRow", Any), own("OnLabel"), null);
                harmony.Patch(ui.GetMethod("RenderButton", Any, null, new[] { typeof(string), typeof(bool) }, null), null, own("OnButton"));
                harmony.Patch(ui.GetMethod("RenderSelection", Any), null, own("OnSelection"));
                harmony.Patch(typeof(UnityModManager.ModEntry.ModLogger).GetMethod("Error", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(string) }, null), own("OnError"), null);
                harmony.Patch(typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUILayoutOption[]) }), null, own("OnCraftButton"));
                installed = true;
            }
            FieldInfo shown = main.GetField("currentSection", Any);
            shown.SetValue(null, Enum.Parse(shown.FieldType, section));
            var holder = new GameObject("KmgCraftMenu");
            current = holder.AddComponent<CraftMenu>();
            current.draw = draw;
            current.entry = UnityModManager.modEntries.Single(value => value.Assembly == main.Assembly);
            return current;
        }

        internal void Close()
        {
            current = null;
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (!ReferenceEquals(current, this) || Failure != null || Pressed != null) return;
            if (Event.current.type == EventType.Layout) { Labels.Clear(); Buttons.Clear(); Offer = null; }
            GUILayout.BeginArea(new Rect(20, 20, 1100, 680), GUI.skin.box);
            try { if (draw != null) draw(); else entry.OnGUI(entry); }
            catch (Exception exception) { if (exception is ExitGUIException) throw; Failure = exception.ToString(); }
            GUILayout.EndArea();
            if (Event.current.type == EventType.Repaint) Repaints++;
        }

        private static void OnLabel(string __0)
        {
            if (current != null && !current.Labels.Contains(__0)) current.Labels.Add(__0);
        }

        private static void OnButton(string __0, ref bool __result)
        {
            if (current == null) return;
            if (!current.Buttons.Contains(__0)) current.Buttons.Add(__0);
            // The panels need a few passes to settle on what was picked.
            if (current.Press == null || current.Pressed != null || current.Repaints < 4 || Event.current.type != EventType.Repaint || !__0.StartsWith(current.Press, StringComparison.Ordinal)) return;
            current.Pressed = __0;
            __result = true;
        }

        private static void OnCraftButton(string __0, ref bool __result)
        {
            if (current == null || __0 == null || !__0.Contains(" for ") || !__0.StartsWith("Craft ", StringComparison.Ordinal) && !__0.StartsWith("Upgrade ", StringComparison.Ordinal)) return;
            // A spell panel has one button for every spell; Press names the one that is meant.
            if (current.Press != null && !__0.Contains(current.Press)) return;
            current.Offer = __0;
            if (!current.Buy || current.Pressed != null || current.Repaints < 5 || Event.current.type != EventType.Repaint) return;
            current.Pressed = __0;
            __result = true;
        }

        /// <summary>A pick is an option's exact text, "#" and its place, or "~" and a part of it.</summary>
        private static void OnSelection(string __0, string[] __1, ref int __result)
        {
            if (current == null) return;
            current.Options[__0] = __1.ToArray();
            if (!current.Picks.TryGetValue(__0, out string pick)) return;
            int index = pick.StartsWith("#", StringComparison.Ordinal) ? int.Parse(pick.Substring(1)) : pick.StartsWith("~", StringComparison.Ordinal) ? Array.FindIndex(__1, value => value.Contains(pick.Substring(1))) : Array.IndexOf(__1, pick);
            if (index < 0 || index >= __1.Length) current.Failure = "no '" + pick + "' under '" + __0 + "': " + string.Join(" | ", __1);
            else __result = index;
        }

        private static void OnError(string __0)
        {
            if (current == null || __0 == null || !__0.StartsWith("Error rendering GUI", StringComparison.Ordinal)) return;
            // A timed order opens the crafting mod's project list in the middle of a drawing pass. Unity stops that one pass, for
            // a player's click as well.
            if (current.Pressed != null && __0.Contains("ArgumentException: Getting control ")) current.AfterPress = __0.Split('\n')[0];
            else current.Failure = __0;
        }
    }

    /// <summary>
    /// What only Craft Magic Items Supplement offers: a new look and a new type for a finished weapon. Each is ordered in
    /// the mod's own window. The named weapons made that way then go through the same checks as an upgraded one.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ConversionGuardType = "KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsConversionGuard";
        // The elven branched spear's own +2 against movement: it works on that type only.
        private const string SpearRule = "b0cabc2a4ac0135fab2f89c689dea389";
        private const string ReliableGuid = "ea10817126e14703878d00e84329244e";

        private static bool HasConversions() => CraftMain().GetMethod("ReforgeItem", CraftAny) != null;

        private static object CraftCall(string name, params object[] arguments) => CraftMain().GetMethod(name, CraftAny).Invoke(null, arguments);

        private static BlueprintItemEquipment[] Looks(BlueprintItemWeapon weapon) => (BlueprintItemEquipment[])CraftCall("GetTransmuteAppearances", CraftCall("GetTransmuteGroup", weapon));

        private static GameObject ModelOf(BlueprintItemEquipment item) => ((BlueprintItemEquipmentHand)item).VisualParameters.Model;

        private static BlueprintItemWeapon ReforgeBase(string name) => ((BlueprintItemEquipment[])CraftCall("GetReforgeTargets", Kingmaker.UI.Common.ItemsFilter.ItemType.Weapon)).OfType<BlueprintItemWeapon>().Single(value => value.Name == name);

        private static string[] Fixed(BlueprintItemWeapon weapon) => weapon.Enchantments.Select(value => value.AssetGuid).OrderBy(value => value, StringComparer.Ordinal).ToArray();

        private ItemEntityWeapon Give(BlueprintItemWeapon blueprint)
        {
            ItemEntityWeapon item = GiveItem(blueprint);
            item.Identify();
            return item;
        }

        /// <summary>One order in the window. Returns the item it made, or null if the button was not there to press.</summary>
        private sealed class Order
        {
            internal ItemEntityWeapon Made;
            internal string[] Labels, Buttons;
            internal Dictionary<string, string[]> Options;
            internal long Paid;
        }

        private IEnumerable<object> InWindow(JObject row, ItemEntityWeapon item, string into, bool press, Order order)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            string name = item.Name;
            // The window lists items by name alone, so others of that name leave the bag while it is open.
            ItemEntityWeapon[] alike = bag.OfType<ItemEntityWeapon>().Where(value => value.Name == name && value.Wielder == null && !ReferenceEquals(value, item)).ToArray();
            foreach (ItemEntityWeapon other in alike) bag.Remove(other);
            bool reforge = into != null;
            CraftMenu menu = CraftMenu.Open(CraftMain(), "TransmuteSection");
            menu.Picks["Transmute: "] = reforge ? "#1" : "#0";
            menu.Picks[reforge ? "Reforge type: " : "Item type: "] = reforge ? "#1" : "#0";
            menu.Picks[reforge ? "Reforge item: " : "Item: "] = name;
            menu.Picks[reforge ? "Into: " : "Appearance: "] = into ?? "#0";
            menu.Press = press ? (reforge ? "Reforge " : "Transmute ") + name : null;
            var before = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            int asked = menu.Repaints;
            yield return Until("the crafting window", () => menu.Failure != null || menu.Pressed != null || menu.Repaints > asked + 12, 20);
            menu.Close();
            order.Labels = menu.Labels.ToArray();
            order.Buttons = menu.Buttons.ToArray();
            order.Options = menu.Options;
            order.Paid = money - Game.Instance.Player.Money;
            order.Made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => !before.Contains(value));
            foreach (ItemEntityWeapon other in alike) bag.Add(other);
            row["labels"] = new JArray(order.Labels.Where(value => value.Length < 400));
            row["pressed"] = menu.Pressed;
            row["paid"] = order.Paid;
            row["made"] = order.Made == null ? null : order.Made.Blueprint.AssetGuid;
            row["sourceStillHeld"] = InBag(item);
            Expect(menu.Failure == null, "the crafting window failed: " + menu.Failure);
        }

        /// <summary>A gun nobody has used has no record yet; that is an empty, sound gun.</summary>
        /// <summary>This mod refuses to read contradictory records. The raw ones are in "tokens".</summary>
        private static string Readable(Func<string> read)
        {
            try { return read(); }
            catch (TargetInvocationException exception) { return "refused: " + exception.InnerException.Message; }
        }

        private static JObject Held(ItemEntityWeapon item) => new JObject { ["tokens"] = new JArray(Tokens(item)), ["load"] = Readable(() => LoadedWith(item)), ["condition"] = Readable(() => (string)FullState(item)["condition"] ?? "Normal"),
            ["infusion"] = Infusion(item)?.ToString(), ["owner"] = ProductItems.BatteredOwner(item)?.UniqueId };

        private IEnumerator<object> SupplementConversions()
        {
            Game.Instance.IsPaused = true;
            Expect(HasConversions(), "this crafting mod changes neither looks nor types");
            Type guard = Product("KingmakerGunslinger.Bootstrap.BlueprintBootstrap").Assembly.GetType(ConversionGuardType, true);
            foreach (string part in new[] { "ReforgeOff", "TransmuteOff" }) Record[part] = (string)guard.GetProperty(part, CraftAny).GetValue(null);
            Expect((string)Record["ReforgeOff"] == null && (string)Record["TransmuteOff"] == null, "the conversion guard is not complete");
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            var held = new HashSet<ItemEntity>(Game.Instance.Player.Inventory);
            try
            {
                foreach (object w in NewLooks()) yield return w;
                foreach (object w in GunsReforged()) yield return w;
            }
            finally
            {
                foreach (ItemEntity left in Game.Instance.Player.Inventory.Where(value => !held.Contains(value)).ToArray()) Game.Instance.Player.Inventory.Remove(left);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        private IEnumerable<object> NewLooks()
        {
            var rows = new JObject();
            Record["looks"] = rows;
            var groups = new JObject();
            rows["offered"] = groups;
            Type catalog = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsRegistrationCatalog");
            Func<BlueprintItemEquipment, bool> isGun = value => (bool)catalog.GetMethod("IsFirearm", CraftAny).Invoke(null, new object[] { value });
            foreach (BlueprintItemWeapon weapon in new[] { Firearm("Pistol"), Firearm("Musket"), Firearm("Blunderbuss") }
                .Concat(new[] { "StandardLightCrossbow", "StandardHeavyCrossbow" }.Select(name => ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == name))))
            {
                BlueprintItemEquipment[] looks = Looks(weapon);
                groups[weapon.name] = new JArray(looks.Select(value => value.Name + " [" + ModelOf(value).name + "]"));
                Expect(looks.All(value => isGun(value) == isGun(weapon) && !value.name.Contains("PistolWhip") && (!isGun(weapon) || ((BlueprintItemWeapon)value).Type == weapon.Type)), weapon.name + " is offered the look of another kind of weapon");
            }

            UnitEntityData owner = Game.Instance.Player.MainCharacter.Value;
            ItemEntityWeapon pistol = Give(CraftedCopy(Firearm("Pistol"), "Enhancement1"));
            LoadRound(pistol);
            Infuse(pistol, owner, 8, 0);
            ProductItems.BindBattered(pistol, owner);
            BlueprintItemWeapon katana = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MoonlitCrossing");
            foreach (KeyValuePair<string, ItemEntityWeapon> one in new Dictionary<string, ItemEntityWeapon> { { "pistol", pistol }, { "namedKatana", Give(CraftedCopy(katana)) } })
            {
                var row = new JObject();
                rows[one.Key] = row;
                BlueprintItemWeapon from = one.Value.Blueprint;
                JObject before = from.Type == Firearm("Pistol").Type ? Held(one.Value) : null;
                BlueprintItemEquipment donor = Looks(from).First(value => ModelOf(value).name != ModelOf(from).name);
                var order = new Order();
                foreach (object w in InWindow(row, one.Value, null, true, order)) yield return w;
                Expect(order.Made != null && !InBag(one.Value) && order.Paid == 0, one.Key + " got no new look: " + row);
                BlueprintItemWeapon to = order.Made.Blueprint;
                row["donor"] = donor.Name;
                row["models"] = new JArray(ModelOf(from).name, ModelOf(donor).name, ModelOf(to).name);
                row["iconIsTheDonors"] = ReferenceEquals(to.Icon, donor.Icon);
                row["heldBefore"] = before;
                row["heldAfter"] = before == null ? null : Held(order.Made);
                Expect(ReferenceEquals(ModelOf(to), ModelOf(donor)) && (bool)row["iconIsTheDonors"], one.Key + " does not look like " + donor.Name);
                Expect(to.Type == from.Type && to.Cost == from.Cost && to.Name == from.Name && Fixed(from).SequenceEqual(Fixed(to)) && to.DamageType.Physical.Enhancement == from.DamageType.Physical.Enhancement,
                    one.Key + " took more than a look from " + donor.Name);
                Expect(before == null || JToken.DeepEquals(before, row["heldAfter"]), "the pistol's round, infusion, condition or owner changed with its look: " + row);
                Expect(!order.Labels.Any(value => value.StartsWith("Keeps enchantments", StringComparison.Ordinal) && (value.Contains("(unnamed)") || value.Contains("null"))), "the window lists hidden markers: " + row["labels"]);
            }
        }

        private IEnumerable<object> GunsReforged()
        {
            var rows = new JObject();
            Record["reforged"] = rows;
            UnitEntityData owner = Game.Instance.Player.MainCharacter.Value;
            Func<string[], BlueprintItemWeapon> pistolWith = names => names.Aggregate(Firearm("Pistol"), (weapon, name) => CraftedCopy(weapon, name));
            string reliable = ResourcesLibrary.TryGetBlueprint<BlueprintWeaponEnchantment>(ReliableGuid).name, seeking = "KMG_Seeking_WeaponEnchantment";
            string flaming = CraftOps.Enchantment("Flaming").AssetGuid, seekingGuid = CraftOps.Enchantment(seeking).AssetGuid;

            // What the window offers as a new type.
            string[] forbidden = NamedWeaponBonuses().Select(value => value.Weapon.Name).Concat(new[] { "AdvancedRifle", "AdvancedRevolver" }.Select(kind => ((BlueprintItemWeapon)Member(Member(ProductStatic(Bootstrap, "ProductionFirearms"), kind), "Item")).Name)).ToArray();

            var cases = new[]
            {
                // A gun keeps everything that belongs to it in another gun that can hold it.
                new { Key = "loadedPistolIntoMusket", Into = "Musket", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(pistolWith(new[] { "Enhancement1" })); LoadRound(gun); Infuse(gun, owner, 8, 0); return gun; }) },
                new { Key = "flareMusketIntoPistol", Into = "Pistol", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Musket")); LoadDragonsBreath(gun, "FlareCartridge"); return gun; }) },
                new { Key = "batteredBrokenPistolIntoBlunderbuss", Into = "Blunderbuss", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Pistol")); ProductItems.BindBattered(gun, owner); SetState(gun, StateOf(0, "Broken")); return gun; }) },
                // A cartridge the new gun cannot fire, and what only a gun can hold.
                new { Key = "dragonsBreathIntoPistol", Into = "Pistol", Allowed = false, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Blunderbuss")); LoadDragonsBreath(gun); return gun; }) },
                new { Key = "loadedPistolIntoLongsword", Into = "Longsword", Allowed = false, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Pistol")); LoadRound(gun); return gun; }) },
                new { Key = "brokenPistolIntoLongsword", Into = "Longsword", Allowed = false, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Pistol")); SetState(gun, StateOf(0, "Broken")); return gun; }) },
                new { Key = "batteredPistolIntoLongsword", Into = "Longsword", Allowed = false, Make = (Func<ItemEntityWeapon>)(() => { ItemEntityWeapon gun = Give(Firearm("Pistol")); ProductItems.BindBattered(gun, owner); return gun; }) },
                // An empty, sound gun becomes an ordinary weapon and leaves off what cannot work there.
                new { Key = "reliablePistolIntoLongsword", Into = "Longsword", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => Give(pistolWith(new[] { "Enhancement1", "Flaming", reliable }))) },
                new { Key = "seekingPistolIntoLongsword", Into = "Longsword", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => Give(pistolWith(new[] { "Enhancement1", seeking }))) },
                new { Key = "seekingPistolIntoCrossbow", Into = "Light Crossbow", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => Give(pistolWith(new[] { "Enhancement1", seeking }))) },
                // The other way round: a new gun comes empty and sound, with nobody's mark.
                new { Key = "flamingLongswordIntoPistol", Into = "Pistol", Allowed = true, Make = (Func<ItemEntityWeapon>)(() => Give(CraftedCopy(CraftedCopy(ReforgeBase("Longsword"), "Enhancement1"), "Flaming"))) }
            };
            foreach (var test in cases)
            {
                var row = new JObject();
                rows[test.Key] = row;
                ItemEntityWeapon source = test.Make();
                BlueprintItemWeapon target = ReforgeBase(test.Into);
                bool gun = source.Blueprint.Type == Firearm("Pistol").Type || source.Blueprint.Type == Firearm("Musket").Type || source.Blueprint.Type == Firearm("Blunderbuss").Type;
                JObject before = gun ? Held(source) : null;
                string[] fixedBefore = Fixed(source.Blueprint);
                row["before"] = before;
                row["price"] = target.Cost;
                var order = new Order();
                foreach (object w in InWindow(row, source, test.Into, true, order)) yield return w;
                Expect(!order.Options["Into: "].Intersect(forbidden).Any(), "the window offers a named or unavailable weapon as a new type");
                if (!test.Allowed)
                {
                    // The refusal takes the button's place, and the operation itself refuses as well.
                    Expect(order.Made == null && order.Paid == 0 && InBag(source) && !order.Buttons.Any(value => value.StartsWith("Reforge ", StringComparison.Ordinal)), test.Key + " was offered: " + row);
                    long money = Game.Instance.Player.Money;
                    int count = Game.Instance.Player.Inventory.Count();
                    CraftCall("ReforgeItem", source, target, new List<BlueprintItemEnchantment>(source.Blueprint.Enchantments), target.Cost);
                    row["directCallChanged"] = Game.Instance.Player.Money != money || Game.Instance.Player.Inventory.Count() != count || !InBag(source);
                    row["afterRefusal"] = Held(source);
                    Expect(!(bool)row["directCallChanged"] && JToken.DeepEquals(before, row["afterRefusal"]), test.Key + ": the refused operation changed something");
                    Game.Instance.Player.Inventory.Remove(source);
                    continue;
                }
                Expect(order.Made != null && !InBag(source) && order.Paid == target.Cost && order.Made.Blueprint.Type == target.Type, test.Key + " was not made for its plain price: " + row);
                bool intoGun = target.Type == Firearm("Pistol").Type || target.Type == Firearm("Musket").Type || target.Type == Firearm("Blunderbuss").Type;
                row["after"] = intoGun ? Held(order.Made) : null;
                row["tokensAfter"] = Tokens(order.Made).Length;
                string[] fixedAfter = Fixed(order.Made.Blueprint), lost = fixedBefore.Except(fixedAfter).ToArray();
                row["leftOff"] = new JArray(lost);
                string[] left = test.Key == "reliablePistolIntoLongsword" ? new[] { ReliableGuid } : test.Key == "seekingPistolIntoLongsword" ? new[] { seekingGuid } : new string[0];
                Expect(lost.SequenceEqual(left) && !fixedAfter.Except(fixedBefore).Any(), test.Key + " kept or lost the wrong enchantments: " + string.Join(",", lost));
                string shown = order.Labels.FirstOrDefault(value => value.Contains("left off:</color>")) ?? "";
                Expect(order.Labels.All(value => !value.Contains("(unnamed)")), test.Key + ": the preview names a hidden rule");
                Expect(left.All(value => shown.Contains(ResourcesLibrary.TryGetBlueprint<BlueprintItemEnchantment>(value).Name)) && (left.Length > 0 || shown == ""), test.Key + ": the preview says '" + shown + "'");
                if (gun && intoGun) Expect(JToken.DeepEquals(before, row["after"]), test.Key + " changed the round, infusion, condition or owner: " + row);
                if (!gun) Expect((int)row["tokensAfter"] == 0 && (string)row["after"]["load"] == "empty" && (string)row["after"]["owner"] == null, test.Key + " made a gun with a history: " + row);
                if (!intoGun) Expect(Tokens(order.Made).Length == 0 && order.Made.Enchantments.Count == order.Made.Blueprint.Enchantments.Count, test.Key + " left gun mechanics on the new weapon: " + row);
                Game.Instance.Player.Inventory.Remove(order.Made);
            }
        }

        // ---- the named weapons after both operations ----

        private readonly Dictionary<BlueprintItemWeapon, BlueprintItemWeapon> lookCopies = new Dictionary<BlueprintItemWeapon, BlueprintItemWeapon>(), nestedCopies = new Dictionary<BlueprintItemWeapon, BlueprintItemWeapon>();

        private static BlueprintItemWeapon SunderNodachi() => ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MountainSunder");

        /// <summary>For each named weapon: upgrade, new look; and upgrade, new look, new type, upgrade.</summary>
        private IEnumerable<object> MakeNamedCopies()
        {
            if (lookCopies.Count > 0) yield break;
            var rows = new JObject();
            Record["namedCopies"] = rows;
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            foreach (BlueprintItemWeapon named in NamedWeaponBonuses().Select(value => value.Weapon).Concat(new[] { SunderNodachi() }).ToArray())
            {
                var row = new JObject();
                rows[named.Name] = row;
                ItemEntityWeapon item = Give(CraftedCopy(named));
                var look = new Order();
                if (Looks(named).Any(value => ModelOf(value).name != ModelOf(named).name))
                {
                    var step = new JObject();
                    row["look"] = step;
                    foreach (object w in InWindow(step, item, null, true, look)) yield return w;
                    Expect(look.Made != null, named.Name + " got no new look");
                    item = look.Made;
                    lookCopies[named] = item.Blueprint;
                }
                else findings.Add("there is no other look for " + named.Name);
                string into = named.IsTwoHanded ? (named.IsMelee && named.Category.ToString().IndexOf("pear", StringComparison.Ordinal) >= 0 || named.Name == "Boughkeeper" ? "Longspear" : "Greatsword") : "Longsword";
                var order = new Order();
                var reforge = new JObject();
                row["reforge"] = reforge;
                foreach (object w in InWindow(reforge, item, into, true, order)) yield return w;
                Expect(order.Made != null && order.Made.Blueprint.Type == ReforgeBase(into).Type && Fixed(item.Blueprint).Where(value => value != SpearRule).SequenceEqual(Fixed(order.Made.Blueprint)), named.Name + " was not reforged with the right enchantments: " + reforge);
                Expect(order.Labels.All(value => !value.Contains("(unnamed)")) && order.Labels.Any(value => value.Contains("left off:</color>")) == (named.Name == "Boughkeeper") && !order.Made.Blueprint.Description.Contains("Finesse"), named.Name + ": the preview or the new text is wrong: " + reforge + order.Made.Blueprint.Description);
                row["description"] = order.Made.Blueprint.Description;
                Expect(order.Made.Name == named.Name && order.Made.Blueprint.Description.StartsWith("Reforged from " + named.Name, StringComparison.Ordinal), named.Name + " lost its name or its history: " + row["description"]);
                BlueprintItemWeapon nested = CraftedCopy(order.Made.Blueprint);
                nestedCopies[named] = nested;
                row["nested"] = nested.AssetGuid;
                Expect(nested.Type == order.Made.Blueprint.Type && nested.Description == order.Made.Blueprint.Description, named.Name + " changed its type or history with the last upgrade");
                Game.Instance.Player.Inventory.Remove(order.Made);
            }
            Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
        }

        private IEnumerator<object> SupplementNamedWeapons()
        {
            Game.Instance.IsPaused = true;
            foreach (object w in MakeNamedCopies()) yield return w;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                BlueprintBuff[] forms = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(value => value.ComponentsArray.OfType<Kingmaker.UnitLogic.Buffs.Polymorph>().Any()).OrderBy(value => value.name, StringComparer.Ordinal).ToArray();
                foreach (KeyValuePair<string, Dictionary<BlueprintItemWeapon, BlueprintItemWeapon>> kind in new Dictionary<string, Dictionary<BlueprintItemWeapon, BlueprintItemWeapon>> { { "newLook: ", lookCopies }, { "reforged: ", nestedCopies } })
                {
                    copyKind = kind.Key;
                    copyOf = weapon => kind.Value[weapon];
                    foreach (HeldBonus bonus in named.Where(value => kind.Value.ContainsKey(value.Weapon)))
                        foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                    HeldBonus moonlit = named.Single(value => value.OneHanded);
                    if (kind.Value.ContainsKey(moonlit.Weapon)) foreach (object w in CraftedMoonlitDamage(moonlit, from, to)) yield return w;
                    if (kind.Value.ContainsKey(SunderNodachi())) foreach (object w in CraftedCleave(from, to)) yield return w;
                    foreach (HeldBonus bonus in named.Where(value => kind.Value.ContainsKey(value.Weapon)))
                        foreach (object w in ThroughForms(new HeldBonus { Key = kind.Key + bonus.Key + "_inForms", Weapon = kind.Value[bonus.Weapon], Grant = bonus.Grant, Read = bonus.Read, Value = bonus.Value, OneHanded = bonus.OneHanded }, forms, false, from, to)) yield return w;
                }
                copyKind = "";
                copyOf = null;
                RecoveryOwnership(named.Select(value => value.Weapon).Concat(new[] { SunderNodachi() }).ToArray());
            }
            finally
            {
                copyKind = "";
                copyOf = null;
                Restore(silenced);
            }
        }

        // ---- the new looks in a hand ----

        private static int Shown(UnitEntityData unit, string model) => unit.View.GetComponentsInChildren<Transform>(false).Count(value => value.name.Replace("(Clone)", "").Trim() == model && value.GetComponentsInChildren<Renderer>(false).Any(part => part.enabled));

        private IEnumerator<object> SupplementVisible()
        {
            Game.Instance.IsPaused = true;
            var photos = new JArray();
            Record["photos"] = photos;
            // In the light, beside the main character.
            Vector3 from = Near(2f, 0f), to = Near(9f, 0f);
            List<UnitEntityData> silenced = SilenceOthers();
            Kingmaker.View.CameraRig rig = Game.Instance.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            Action closer = null;
            CloseTurnTutorial();
            try
            {
                BlueprintItemWeapon katana = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MoonlitCrossing");
                foreach (KeyValuePair<string, BlueprintItemWeapon> one in new Dictionary<string, BlueprintItemWeapon> { { "pistol", CraftedCopy(Firearm("Pistol"), "Enhancement1") }, { "katana", CraftedCopy(katana) } })
                {
                    var row = new JObject();
                    Record[one.Key] = row;
                    BlueprintItemEquipment donor = Looks(one.Value).First(value => ModelOf(value).name != ModelOf(one.Value).name);
                    ItemEntityWeapon source = Give(one.Value);
                    var before = new HashSet<ItemEntity>(Game.Instance.Player.Inventory);
                    CraftCall("TransmuteItemAppearance", source, donor);
                    ItemEntityWeapon made = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
                    Game.Instance.Player.Inventory.Remove(made);
                    string oldModel = ModelOf(one.Value).name, newModel = ModelOf(donor).name;
                    row["models"] = new JArray(oldModel, newModel);
                    UnitEntityData unit = SpawnFriendly("Shown_" + one.Key, from);
                    Level(unit, ClassOf(one.Key == "pistol" ? "abca4797366d4df0831a418eee39069a" : FighterClass), null, 1);
                    unit.IsBrainActive = false;
                    UnitEntityData mark = SpawnHostile(unit, one.Key == "pistol" ? Vector3.Lerp(from, to, 0.35f) : from + (to - from).normalized * 1.5f);
                    mark.IsBrainActive = false;
                    observer.Shooters.Add(unit);
                    yield return Until("the wielder", () => unit.IsInState && mark.IsInState, 10);
                    mark.Stats.HitPoints.BaseValue = 100000;
                    unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 50;
                    // A new unit fades in for some seconds.
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(4.0);
                    CloseTurnTutorial();
                    closer = CloseUp(unit, row);
                    foreach (KeyValuePair<string, ItemEntityWeapon> held in new Dictionary<string, ItemEntityWeapon> { { "ordinaryLook", new ItemEntityWeapon(one.Value) }, { "newLook", made } })
                    {
                        if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem();
                        unit.Body.PrimaryHand.InsertItem(held.Value);
                        unit.View.HandsEquipment.UpdateAll();
                        unit.View.HandsEquipment.ForceSwitch(true);
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(1.0);
                        string want = held.Key == "newLook" ? newModel : oldModel, other = held.Key == "newLook" ? oldModel : newModel;
                        var step = new JObject { ["shown"] = Shown(unit, want), ["otherLook"] = Shown(unit, other) };
                        row[held.Key] = step;
                        Expect((int)step["shown"] == 1 && (int)step["otherLook"] == 0, one.Key + " " + held.Key + " shows " + step);
                        foreach (object w in CaptureGc(photos, "supplement-" + one.Key + "-" + held.Key)) yield return w;
                        // The new look from the other sides.
                        foreach (float turn in held.Key == "newLook" ? new[] { 0f, 90f, 180f, 270f } : new float[0])
                        {
                            unit.Orientation = turn;
                            yield return GameSeconds(1.0);
                            step["turned" + turn] = Shown(unit, want);
                            Expect((int)step["turned" + turn] == 1, one.Key + " turned by " + turn + " shows " + step["turned" + turn]);
                            foreach (object w in CaptureGc(photos, "supplement-" + one.Key + "-turned-" + turn)) yield return w;
                        }
                        // An ordinary attack order, looked at while it runs and after it.
                        if (one.Key == "pistol") LoadRound(held.Value);
                        Fight(unit, mark);
                        unit.CombatState.Cooldown.StandardAction = 0f;
                        int hurt = mark.Damage, during = 0, frames = 0;
                        observer.EverySwing = new KeyValuePair<UnitEntityData, int>(unit, Seed(15));
                        var attack = new UnitAttack(mark) { IsSingleAttack = true };
                        attack.IgnoreCooldown(null);
                        unit.Commands.Run(attack);
                        double began = Now();
                        bool pictured = false;
                        while (!attack.IsFinished && Now() < began + 8d)
                        {
                            frames++;
                            during = Math.Max(during, Shown(unit, want) + 10 * Shown(unit, other));
                            if (!pictured && Now() > began + 0.6d) { pictured = true; foreach (object w in CaptureGc(photos, "supplement-" + one.Key + "-" + held.Key + "-attack")) yield return w; }
                            yield return null;
                        }
                        observer.EverySwing = default;
                        yield return GameSeconds(1.5);
                        step["attack"] = new JObject { ["result"] = attack.Result.ToString(), ["frames"] = frames, ["mostShownInOneFrame"] = during, ["damage"] = mark.Damage - hurt, ["shownAfter"] = Shown(unit, want), ["otherLookAfter"] = Shown(unit, other) };
                        Expect(during == 1 && mark.Damage > hurt && (int)step["attack"]["shownAfter"] == 1 && (int)step["attack"]["otherLookAfter"] == 0, one.Key + " " + held.Key + " in an attack: " + step["attack"]);
                        Game.Instance.IsPaused = true;
                    }
                    closer?.Invoke();
                    closer = null;
                    foreach (UnitEntityData one2 in new[] { unit, mark }) { one2.Commands.InterruptAll(true); one2.CombatState.LeaveCombat(); }
                    if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem();
                    observer.Shooters.Remove(unit);
                    TakeAway(unit, mark);
                    foreach (ItemEntity left in Game.Instance.Player.Inventory.Where(value => !before.Contains(value)).ToArray()) Game.Instance.Player.Inventory.Remove(left);
                    Game.Instance.Player.UpdateIsInCombat();
                }

                // In the inventory: the main character wears the new look and the bag shows its picture.
                Game.Instance.IsPaused = true;
                UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
                ItemEntityWeapon spare = Give(CraftedCopy(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MoonlitCrossing")));
                var bagBefore = new HashSet<ItemEntity>(Game.Instance.Player.Inventory);
                CraftCall("TransmuteItemAppearance", spare, Looks(spare.Blueprint).First(value => ModelOf(value).name != ModelOf(spare.Blueprint).name));
                ItemEntityWeapon seen = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(value => !bagBefore.Contains(value));
                var inventory = new JObject();
                Record["inventory"] = inventory;
                // A Fighter may hold a katana, in two hands.
                var set = main.Body.HandsEquipmentSets[0];
                ItemEntity mainBefore = set.PrimaryHand.MaybeItem, otherBefore = set.SecondaryHand.MaybeItem;
                if (otherBefore != null) set.SecondaryHand.RemoveItem();
                if (mainBefore != null) set.PrimaryHand.RemoveItem();
                set.PrimaryHand.InsertItem(seen);
                foreach (object w in OpenInventoryFor(main, inventory)) yield return w;
                CloseTurnTutorial();
                yield return ReachRealSeconds(1.5f);
                foreach (object w in CaptureGc(photos, "supplement-inventory")) yield return w;
                CloseServiceWindow();
                inventory["worn"] = set.PrimaryHand.MaybeItem?.Blueprint.AssetGuid;
                Expect(ReferenceEquals(set.PrimaryHand.MaybeItem, seen), "the main character does not hold the katana with the new look");
                if (set.PrimaryHand.HasItem) set.PrimaryHand.RemoveItem();
                if (mainBefore != null) set.PrimaryHand.InsertItem(mainBefore);
                if (otherBefore != null) set.SecondaryHand.InsertItem(otherBefore);
                Game.Instance.Player.Inventory.Remove(seen);
            }
            finally
            {
                closer?.Invoke();
                rig.ScrollToImmediately(cameraBefore);
                Restore(silenced);
            }
        }

        // ---- across a save, and the crafting mod's bulk removal ----

        private static BlueprintItemWeapon SavedNamed() => ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "KMG_EasternWeapons_MoonlitCrossing");

        private static object RecoveryView(BlueprintItemWeapon weapon)
        {
            object placement = ((IEnumerable)Product("KingmakerGunslinger.Acquisition.CampaignWeaponRegistry").GetMethod("Read", CraftAny).Invoke(null, null)).Cast<object>().Single(value => ReferenceEquals(Member(value, "Item"), weapon));
            return Product("KingmakerGunslinger.Acquisition.CampaignWeaponRecovery").GetMethod("Inspect", CraftAny).Invoke(null, new[] { Member(placement, "Key") });
        }

        /// <summary>Whose look a crafted weapon has, from the record in its own identity.</summary>
        private static string DonorOf(BlueprintItemWeapon weapon)
        {
            var match = System.Text.RegularExpressions.Regex.Match(weapon.AssetGuid, "visual=([0-9a-f]{32})");
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>The model and the picture of a loaded weapon are those of the one item its identity names.</summary>
        private JObject LookOf(ItemEntityWeapon item, BlueprintItemWeapon plain)
        {
            string guid = DonorOf(item.Blueprint);
            var donor = guid == null ? null : ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(guid);
            // The same donor as a fresh process would pick now, so a wrong stored one is seen.
            BlueprintItemEquipment offered = Looks(plain).First(value => ModelOf(value).name != ModelOf(plain).name);
            var row = new JObject { ["donor"] = guid, ["donorName"] = donor?.Name, ["offeredFirst"] = offered.AssetGuid, ["model"] = ModelOf(item.Blueprint).name };
            row["exact"] = donor != null && guid == offered.AssetGuid && ReferenceEquals(ModelOf(item.Blueprint), ModelOf(donor)) && ReferenceEquals(item.Blueprint.Icon, donor.Icon) && !ReferenceEquals(ModelOf(donor), ModelOf(plain));
            Expect((bool)row["exact"], "the saved look of " + item.Name + " is not its donor's: " + row);
            return row;
        }

        private IEnumerator<object> SupplementSaveSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            foreach (object w in MakeNamedCopies()) yield return w;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            BlueprintItemWeapon named = SavedNamed(), nested = nestedCopies[named];
            // One in a weapon set, one in the stash, and one more upgrade of a third still in work.
            main.Body.HandsEquipmentSets.Last().PrimaryHand.InsertItem(new ItemEntityWeapon(nested));
            stash.Add(new ItemEntityWeapon(lookCopies[named]));
            ItemEntityWeapon pending = Give(nested);
            Queue(main, pending, new ItemEntityWeapon(CraftedCopy(nested)), 100);
            // A pistol with a new look, loaded.
            ItemEntityWeapon pistol = Give(Firearm("Pistol"));
            LoadRound(pistol);
            var before = new HashSet<ItemEntity>(bag);
            BlueprintItemEquipment donor = Looks(pistol.Blueprint).First(value => ModelOf(value).name != ModelOf(pistol.Blueprint).name);
            CraftCall("TransmuteItemAppearance", pistol, donor);
            ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
            Record["pistol"] = CraftOps.Describe(made);
            Record["pistolDonor"] = donor.AssetGuid;
            Expect(ReferenceEquals(made.Blueprint, ResourcesLibrary.TryGetBlueprint(made.Blueprint.AssetGuid)) && DonorOf(made.Blueprint) == donor.AssetGuid, "the pistol's own name does not say whose look it has: " + made.Blueprint.AssetGuid);
            // This campaign has recovered the katana before.
            Type ledger = Product("KingmakerGunslinger.Acquisition.UnitPartCampaignWeaponRecovery");
            object part = typeof(Kingmaker.UnitLogic.UnitDescriptor).GetMethods(CraftAny).Single(value => value.Name == "Ensure" && value.IsGenericMethodDefinition && value.GetParameters().Length == 0).MakeGenericMethod(ledger).Invoke(main.Descriptor, null);
            if (!(bool)ledger.GetMethod("HasRecord", CraftAny).Invoke(part, new object[] { named.AssetGuid })) ledger.GetMethod("Reserve", CraftAny).Invoke(part, new object[] { named.AssetGuid, "harness", 1 });
            object view = RecoveryView(named);
            Record["ownedCopies"] = ((ICollection)Member(view, "OwnedCopies")).Count;
            Record["recorded"] = (bool)Member(view, "Recorded");
            Expect((int)Record["ownedCopies"] >= 3 && (bool)Record["recorded"] && Tokens(made).Length == 1, "the weapons for the save are not ready");
        }

        private IEnumerator<object> SupplementSaveCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            BlueprintItemWeapon named = SavedNamed();
            ItemEntityWeapon worn = (ItemEntityWeapon)main.Body.HandsEquipmentSets.Last().PrimaryHand.MaybeItem;
            ItemEntityWeapon stored = Game.Instance.Player.SharedStash.OfType<ItemEntityWeapon>().Single(value => value.Blueprint.AssetGuid.StartsWith(named.AssetGuid + "#CraftMagicItems", StringComparison.Ordinal));
            ItemEntityWeapon pistol = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(value => value.Blueprint.Type == Firearm("Pistol").Type && value.Blueprint.AssetGuid.Contains("visual="));
            Record["worn"] = worn == null ? null : CraftOps.Describe(worn);
            Record["stored"] = CraftOps.Describe(stored);
            Record["pistol"] = CraftOps.Describe(pistol);
            Record["models"] = new JArray(ModelOf(stored.Blueprint).name, ModelOf(named).name, ModelOf(pistol.Blueprint).name, ModelOf(Firearm("Pistol")).name);
            Expect(worn != null && worn.Blueprint.Description.StartsWith("Reforged from " + named.Name, StringComparison.Ordinal), "the reforged katana lost its history in the save");
            Record["looks"] = new JObject { ["katana"] = LookOf(stored, named), ["pistol"] = LookOf(pistol, Firearm("Pistol")) };
            Expect(Tokens(pistol).Length == 1, "the pistol's round did not survive the save");
            object view = RecoveryView(named);
            Record["owned"] = new JArray(((IEnumerable)Member(view, "OwnedCopies")).Cast<object>().Select(value => value.ToString()));
            Record["recorded"] = (bool)Member(view, "Recorded");
            Expect(((JArray)Record["owned"]).Count >= 3 && (bool)Record["recorded"], "the saved copies no longer prevent a second grant");
            object[] projects = Projects(main, out object timer).Cast<object>().Where(value => ((ItemEntity)Member(value, "UpgradeItem")).Blueprint.Name == named.Name).ToArray();
            Record["pendingProjects"] = projects.Length;
            Expect(projects.Length == 1 && InBag((ItemEntity)Member(projects[0], "UpgradeItem")), "the reforged katana's project lost its own item");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus moonlit = NamedWeaponBonuses().Single(value => value.OneHanded);
                HandSlot wornIn = main.Body.HandsEquipmentSets.Last().PrimaryHand;
                wornIn.RemoveItem();
                if (InBag(worn)) Game.Instance.Player.Inventory.Remove(worn);
                Game.Instance.Player.SharedStash.Remove(stored);
                foreach (KeyValuePair<string, ItemEntityWeapon> one in new Dictionary<string, ItemEntityWeapon> { { "savedReforged: ", worn }, { "savedNewLook: ", stored } })
                {
                    copyKind = one.Key;
                    copyOf = weapon => one.Value.Blueprint;
                    entityOf = weapon => one.Value;
                    foreach (object w in CraftedStat(moonlit, from, to)) yield return w;
                }
                foreach (object w in SavedLooksInUse(new Dictionary<string, ItemEntityWeapon> { { "pistol", pistol }, { "katana", stored } }, from, to)) yield return w;
                foreach (ItemEntityWeapon one in new[] { worn, stored }) if (InBag(one)) Game.Instance.Player.Inventory.Remove(one);
                if (!InBag(pistol)) Game.Instance.Player.Inventory.Add(pistol);
                wornIn.InsertItem(worn);
                Game.Instance.Player.SharedStash.Add(stored);
            }
            finally
            {
                entityOf = null;
                copyKind = "";
                copyOf = null;
                Restore(silenced);
            }
        }

        /// <summary>The saved items themselves after the restart: one model, the donor's, in the hand and in an attack, and their own mechanics.</summary>
        private IEnumerable<object> SavedLooksInUse(Dictionary<string, ItemEntityWeapon> items, Vector3 from, Vector3 to)
        {
            foreach (KeyValuePair<string, ItemEntityWeapon> one in items)
            {
                var row = new JObject();
                Record["used after the restart: " + one.Key] = row;
                bool gun = one.Key == "pistol";
                BlueprintItemWeapon plain = gun ? Firearm("Pistol") : SavedNamed();
                string want = ModelOf(one.Value.Blueprint).name, other = ModelOf(plain).name;
                UnitEntityData unit = SpawnFriendly("Restarted_" + one.Key, from);
                Level(unit, ClassOf(gun ? "abca4797366d4df0831a418eee39069a" : FighterClass), null, 1);
                unit.IsBrainActive = false;
                UnitEntityData mark = SpawnHostile(unit, gun ? Vector3.Lerp(from, to, 0.35f) : from + (to - from).normalized * 1.5f);
                mark.IsBrainActive = false;
                observer.Shooters.Add(unit);
                yield return Until("the wielder", () => unit.IsInState && mark.IsInState, 10);
                mark.Stats.HitPoints.BaseValue = 100000;
                unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 50;
                Hands(unit)[1].RemoveItem();
                Hands(unit)[0].RemoveItem();
                if (InBag(one.Value)) Game.Instance.Player.Inventory.Remove(one.Value);
                unit.Body.PrimaryHand.InsertItem(one.Value);
                unit.View.HandsEquipment.UpdateAll();
                unit.View.HandsEquipment.ForceSwitch(true);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(2.0);
                row["inTheHand"] = new JArray(Shown(unit, want), Shown(unit, other));
                RuleCalculateWeaponStats now = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, one.Value, null)), usual = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, new ItemEntityWeapon(plain), null));
                // The katana was upgraded with Frost before it got its look, so it has that quality besides its own.
                string[] qualities = Fixed(plain).Concat(gun ? new string[0] : new[] { CraftOps.Enchantment("Frost").AssetGuid }).OrderBy(value => value, StringComparer.Ordinal).ToArray();
                Func<RuleCalculateWeaponStats, string> dice = value => value.DamageDescription.First().Dice + " " + value.CriticalEdge + " " + value.CriticalMultiplier;
                row["mechanics"] = new JArray(dice(now), dice(usual));
                row["qualities"] = new JArray(Fixed(one.Value.Blueprint));
                row["sameMechanics"] = one.Value.Blueprint.Type == plain.Type && one.Value.Blueprint.Category == plain.Category && dice(now) == dice(usual) && Fixed(one.Value.Blueprint).SequenceEqual(qualities);
                Fight(unit, mark);
                unit.CombatState.Cooldown.StandardAction = 0f;
                int hurt = mark.Damage, during = 0;
                observer.EverySwing = new KeyValuePair<UnitEntityData, int>(unit, Seed(15));
                var attack = new UnitAttack(mark) { IsSingleAttack = true };
                attack.IgnoreCooldown(null);
                unit.Commands.Run(attack);
                double began = Now();
                while (!attack.IsFinished && Now() < began + 8d)
                {
                    during = Math.Max(during, Shown(unit, want) + 10 * Shown(unit, other));
                    yield return null;
                }
                observer.EverySwing = default;
                yield return GameSeconds(1.5);
                Game.Instance.IsPaused = true;
                row["attack"] = new JObject { ["result"] = attack.Result.ToString(), ["mostShownInOneFrame"] = during, ["damage"] = mark.Damage - hurt, ["after"] = new JArray(Shown(unit, want), Shown(unit, other)), ["rounds"] = gun ? Tokens(one.Value).Length : 0 };
                Expect((int)row["inTheHand"][0] == 1 && (int)row["inTheHand"][1] == 0 && (bool)row["sameMechanics"] && during == 1 && mark.Damage > hurt && (int)row["attack"]["after"][0] == 1 && (int)row["attack"]["after"][1] == 0 && (int)row["attack"]["rounds"] == 0,
                    "the saved " + one.Key + " with its new look: " + row);
                foreach (UnitEntityData two in new[] { unit, mark }) { two.Commands.InterruptAll(true); two.CombatState.LeaveCombat(); }
                unit.Body.PrimaryHand.RemoveItem();
                if (InBag(one.Value)) Game.Instance.Player.Inventory.Remove(one.Value);
                observer.Shooters.Remove(unit);
                TakeAway(unit, mark);
                Game.Instance.Player.UpdateIsInCombat();
                yield return null;
            }
        }

        /// <summary>
        /// The same cheat while crafted weapons are in the active hand and in another weapon set, and the one in hand is being
        /// upgraded. What it leaves behind is described; only items it did not make are checked.
        /// </summary>
        private IEnumerator<object> SupplementBulkRemovalEquipped()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            HandSlot active = main.Body.PrimaryHand, other = main.Body.HandsEquipmentSets.First(value => !ReferenceEquals(value.PrimaryHand, active)).PrimaryHand;
            ItemEntityWeapon inHand = Give(CraftedCopy(Firearm("Pistol"), "Enhancement1")), inSet = Give(CraftedCopy(SavedNamed())), control = Give(Firearm("Musket"));
            LoadRound(control);
            foreach (HandSlot slot in new[] { active, other }) if (slot.HasItem) slot.RemoveItem();
            active.InsertItem(inHand);
            other.InsertItem(inSet);
            Queue(main, inHand, new ItemEntityWeapon(CraftedCopy(inHand.Blueprint)), 100);
            yield return null;
            var upgrades = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            Func<ItemEntity, bool> crafted = value => value.Blueprint.AssetGuid.Contains("#CraftMagicItems");
            Func<string[]> rest = () => bag.Concat(stash).Where(value => !crafted(value)).Select(value => value.Blueprint.AssetGuid + "x" + value.Count).OrderBy(value => value, StringComparer.Ordinal).ToArray();
            Func<JObject> state = () => new JObject
            {
                ["activeHand"] = ReferenceEquals(active.MaybeItem, inHand) ? "the crafted pistol" : active.HasItem ? active.Item.Blueprint.name : "empty",
                ["otherSet"] = ReferenceEquals(other.MaybeItem, inSet) ? "the crafted katana" : other.HasItem ? other.Item.Blueprint.name : "empty",
                ["pistolInBag"] = bag.Contains(inHand), ["katanaInBag"] = bag.Contains(inSet), ["crafted"] = bag.Concat(stash).Count(crafted),
                ["projects"] = Projects(main, out object timer).Count, ["projectsForThePistol"] = Projects(main, out timer).Cast<object>().Count(value => ReferenceEquals(Member(value, "UpgradeItem"), inHand)),
                ["indexedForThePistol"] = upgrades.Contains(inHand), ["money"] = Game.Instance.Player.Money
            };
            string[] others = rest();
            Record["before"] = state();
            CraftCall("RemoveAllModCreatedItems");
            Record["after"] = state();
            Expect((string)Record["before"]["activeHand"] == "the crafted pistol" && (string)Record["before"]["otherSet"] == "the crafted katana" && (int)Record["before"]["projectsForThePistol"] == 1, "nothing crafted was equipped: " + Record["before"]);
            Expect(others.SequenceEqual(rest()) && Tokens(control).Length == 1, "the removal touched items the crafting mod did not make");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(2.0);
            Game.Instance.IsPaused = true;
            Record["twoSecondsLater"] = state();
        }

        /// <summary>
        /// The mod's "remove everything I made" cheat, on this disposable save only, after craftedSaveCheck finished the saved
        /// projects. It is described, not judged: what it pays is its author's choice. Only this mod's own promises are checked.
        /// </summary>
        private IEnumerator<object> SupplementBulkRemoval()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            BlueprintItemWeapon named = SavedNamed();
            Record["finishedSavedProject"] = bag.OfType<ItemEntityWeapon>().Count(value => value.Blueprint.Name == named.Name);
            ItemEntityWeapon control = Give(Firearm("Musket")), working = Give(CraftedCopy(Firearm("Blunderbuss"), "Enhancement1"));
            LoadRound(control);
            Queue(main, working, new ItemEntityWeapon(CraftedCopy(working.Blueprint)), 100);
            Func<ItemEntity, bool> crafted = value => value.Blueprint.AssetGuid.Contains("#CraftMagicItems");
            ItemEntity[] doomed = bag.Concat(stash).Where(crafted).ToArray();
            string[] others = bag.Concat(stash).Where(value => !crafted(value)).Select(value => value.Blueprint.AssetGuid + "x" + value.Count).OrderBy(value => value, StringComparer.Ordinal).ToArray();
            long worth = doomed.Sum(value => (long)value.Blueprint.Cost * Math.Max(1, value.Count)), money = Game.Instance.Player.Money;
            CraftCall("RemoveAllModCreatedItems");
            var upgrades = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            // What still points at an item that is gone.
            Func<ItemEntity, bool> gone = value => value != null && doomed.Contains(value) && !bag.Contains(value) && !stash.Contains(value);
            Record["staleReferences"] = new JObject
            {
                ["handSlots"] = Game.Instance.Player.AllCharacters.SelectMany(value => value.Body.HandsEquipmentSets).SelectMany(value => new HandSlot[] { value.PrimaryHand, value.SecondaryHand }).Count(value => gone(value.MaybeItem)),
                ["projectSources"] = Projects(main, out object clock).Cast<object>().Count(value => gone((ItemEntity)Member(value, "UpgradeItem"))),
                ["projectResults"] = Projects(main, out clock).Cast<object>().Count(value => gone((ItemEntity)Member(value, "ResultItem"))),
                ["index"] = upgrades.Keys.Cast<ItemEntity>().Count(gone)
            };
            Record["removal"] = new JObject
            {
                ["craftedBefore"] = doomed.Length, ["equippedAmongThem"] = doomed.Count(value => value.Wielder != null), ["listedWorth"] = worth, ["paid"] = Game.Instance.Player.Money - money,
                ["craftedLeft"] = bag.Concat(stash).Count(crafted), ["wornSlotEmpty"] = !main.Body.HandsEquipmentSets.Last().PrimaryHand.HasItem,
                ["projectsLeft"] = Projects(main, out object timer).Count, ["indexedLeft"] = upgrades.Count
            };
            string[] after = bag.Concat(stash).Where(value => !crafted(value)).Select(value => value.Blueprint.AssetGuid + "x" + value.Count).OrderBy(value => value, StringComparer.Ordinal).ToArray();
            object view = RecoveryView(named);
            Record["ledger"] = new JObject { ["owned"] = ((ICollection)Member(view, "OwnedCopies")).Count, ["recorded"] = (bool)Member(view, "Recorded"), ["refusal"] = (string)Member(view, "Refusal") };
            Expect(others.SequenceEqual(after) && Tokens(control).Length == 1, "the removal touched items the crafting mod did not make");
            // The cheat leaves originals alone. With those gone as well, only the record can stop a second recovery.
            foreach (ItemsCollection from in new[] { bag, stash })
                foreach (ItemEntity original in from.Where(value => value.Blueprint == named).ToArray()) from.Remove(original);
            object alone = RecoveryView(named);
            Record["ledgerWithNoneLeft"] = new JObject { ["owned"] = ((ICollection)Member(alone, "OwnedCopies")).Count, ["recorded"] = (bool)Member(alone, "Recorded"), ["refusal"] = (string)Member(alone, "Refusal") };
            Expect((int)Record["ledgerWithNoneLeft"]["owned"] == 0 && (bool)Record["ledgerWithNoneLeft"]["recorded"] && ((string)Record["ledgerWithNoneLeft"]["refusal"] ?? "").Contains("already recorded"),
                "after the removal the katana could be recovered a second time: " + Record["ledgerWithNoneLeft"]);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(2.0);
            Game.Instance.IsPaused = true;
        }
    }
}
