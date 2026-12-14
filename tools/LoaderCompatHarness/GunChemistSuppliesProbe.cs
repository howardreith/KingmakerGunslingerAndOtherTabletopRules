using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 2 (mission sections 2 and 5; GC02, GC03, GC05 subsets). Setup, on the fixture's main character
    /// (a conscious, controllable party member) given Gunsmithing and Firearm Proficiency: both recipes and both selectors
    /// are granted; from 100 gp, Craft Flare Cartridges leaves 80 gp and 20 Flare; the same character's Dragon's Breath
    /// recipe is then refused with balances unchanged; a non-party witness is refused; selling a Flare stack is refused
    /// while a Paper control enters the sell list; no vendor or loot blueprint and no live shared-vendor stock contains
    /// either cartridge; a Flare reload of a pistol and, after switching the selector, a Dragon's Breath reload of a
    /// blunderbuss load their own identities and debit only their own stack; Dragon's Breath into a pistol is refused.
    /// Check (fresh process): balances, stacks, marker, selector state and both loaded identities persist.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CartridgeRuntimeType = "KingmakerGunslinger.GunChemist.AlchemicalCartridgeRuntime";

        private object Cartridges() => ProductStatic(CartridgeRuntimeType, "Blueprints");

        private IEnumerator<object> GunChemistSuppliesSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            object set = Cartridges();
            Expect(set != null, "the alchemical cartridges are not registered");
            if (set == null) yield break;
            var flare = (BlueprintItem)Member(set, "Flare");
            var dragon = (BlueprintItem)Member(set, "DragonsBreath");
            var craftFlare = (BlueprintAbility)Member(set, "CraftFlare");
            var craftDragon = (BlueprintAbility)Member(set, "CraftDragonsBreath");
            var useFlare = (BlueprintActivatableAbility)Member(set, "UseFlare");
            var useDragon = (BlueprintActivatableAbility)Member(set, "UseDragonsBreath");
            object gunslinger = ProductStatic(Bootstrap, "GunslingerClass");
            var gunsmithing = (BlueprintFeature)Member(gunslinger, "Gunsmithing");
            var proficiency = (BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency");
            object supplies = ProductStatic(Bootstrap, "GunsmithingSupplies");
            var kit = (BlueprintItem)Member(supplies, "GunsmithKit");
            object crafting = ProductStatic(Bootstrap, "GunsmithingCrafting");
            var marker = (BlueprintUnitFact)Member(crafting, "UsedMarker");
            ItemsCollection inventory = Game.Instance.Player.Inventory;

            Record["census"] = SupplyCensus(flare, dragon);
            Expect((int)Record["census"]["blueprintReferences"] == 0, "a vendor or loot blueprint references a cartridge");
            Expect((int)Record["census"]["liveSharedStock"] == 0, "live shared-vendor stock contains a cartridge");
            Expect((int)Record["census"]["liveSharedTables"] >= 0, "the live shared-vendor stock could not be read");

            if (!main.Descriptor.HasFact(gunsmithing)) main.Descriptor.AddFact(gunsmithing);
            if (!main.Descriptor.HasFact(proficiency)) main.Descriptor.AddFact(proficiency);
            if (main.Descriptor.HasFact(marker)) main.Descriptor.RemoveFact(marker);
            Record["grants"] = new JObject
            {
                ["craftFlare"] = main.Descriptor.Abilities.GetAbility(craftFlare) != null,
                ["craftDragonsBreath"] = main.Descriptor.Abilities.GetAbility(craftDragon) != null,
                ["useFlare"] = Activatable(main, useFlare) != null,
                ["useDragonsBreath"] = Activatable(main, useDragon) != null
            };
            if (inventory.Count(kit) < 1) inventory.Add(kit, 1);
            long money = Game.Instance.Player.Money;
            if (money > 100) Game.Instance.Player.SpendMoney(money - 100);
            else if (money < 100) Game.Instance.Player.GainMoney(100 - money);
            int flareBefore = inventory.Count(flare), dragonBefore = inventory.Count(dragon);
            var craft = new JObject { ["moneyStart"] = Game.Instance.Player.Money, ["flareStart"] = flareBefore };
            Record["craft"] = craft;
            // F9: execution revalidates current Gunsmithing ownership; losing it changes nothing.
            main.Descriptor.RemoveFact(gunsmithing);
            craft["withoutGunsmithing"] = CompleteCraft(craftFlare, main);
            craft["moneyWithoutGunsmithing"] = Game.Instance.Player.Money;
            craft["flareWithoutGunsmithing"] = inventory.Count(flare) - flareBefore;
            craft["kitWithoutGunsmithing"] = inventory.Count(kit);
            craft["markerWithoutGunsmithing"] = main.Descriptor.HasFact(marker);
            main.Descriptor.AddFact(gunsmithing);
            Expect((string)craft["withoutGunsmithing"]["outcome"] == "refused" &&
                (long)craft["moneyWithoutGunsmithing"] == 100 && (int)craft["flareWithoutGunsmithing"] == 0 &&
                (int)craft["kitWithoutGunsmithing"] >= 1 && !(bool)craft["markerWithoutGunsmithing"],
                "a crafter without Gunsmithing changed money, inventory or the crafting allowance");
            craft["flare"] = CompleteCraft(craftFlare, main);
            craft["moneyAfterFlare"] = Game.Instance.Player.Money;
            craft["flareAfter"] = inventory.Count(flare) - flareBefore;
            craft["markerAfterFlare"] = main.Descriptor.HasFact(marker);
            craft["dragonSameCrafter"] = CompleteCraft(craftDragon, main);
            craft["moneyAfterRefusal"] = Game.Instance.Player.Money;
            craft["dragonAfterRefusal"] = inventory.Count(dragon) - dragonBefore;
            UnitEntityData stranger = PersistentWitness(Near(4f, 0f));
            stranger.Descriptor.AddFact(gunsmithing);
            craft["nonPartyWitness"] = CompleteCraft(craftDragon, stranger);
            craft["moneyAfterWitness"] = Game.Instance.Player.Money;
            Expect((long)craft["moneyStart"] == 100 && (long)craft["moneyAfterFlare"] == 80, "Flare did not cost exactly 20 gp");
            Expect((int)craft["flareAfter"] == 20, "Flare did not create exactly 20");
            Expect((string)craft["dragonSameCrafter"]["outcome"] == "refused" && (long)craft["moneyAfterRefusal"] == 80 &&
                (int)craft["dragonAfterRefusal"] == 0, "the same crafter's second recipe was not refused cleanly");
            Expect((string)craft["nonPartyWitness"]["outcome"] == "refused" && (long)craft["moneyAfterWitness"] == 80,
                "a non-party character crafted");
            // A second batch for the reload tests and the persistence check comes from a direct grant, not a craft.
            inventory.Add(dragon, 3);

            Record["sale"] = SaleProbe(inventory, flare, (BlueprintItem)Member(ProductStatic(Bootstrap, "BasicAmmunition"), "PaperCartridge"));
            Expect((bool)Record["sale"]["flareRefused"], "a Flare stack entered the sell list");
            Expect((bool)Record["sale"]["paperControlAccepted"], "the Paper control could not be offered for sale");

            var reloads = new JObject();
            Record["reloads"] = reloads;
            ActivatableAbility flareToggle = Activatable(main, useFlare);
            ActivatableAbility dragonToggle = Activatable(main, useDragon);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            var blunderbuss = new ItemEntityWeapon(Firearm("Blunderbuss"));
            if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem();
            main.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            main.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(blunderbuss);
            main.Body.CurrentHandEquipmentSetIndex = 0;
            flareToggle.IsOn = true;
            reloads["flareSelected"] = SelectedSupply(main);
            int flareCount = inventory.Count(flare);
            reloads["pistolFlare"] = ProductReload(main, Ammo("BlackPowder"), Ammo("LeadBall"));
            reloads["flareDebit"] = flareCount - inventory.Count(flare);
            reloads["pistolState"] = FullState(pistol);
            dragonToggle.IsOn = true;
            reloads["afterDragonOn"] = new JObject { ["flareOn"] = flareToggle.IsOn, ["dragonOn"] = dragonToggle.IsOn,
                ["selected"] = SelectedSupply(main) };
            // An empty pistol in weapon set 2 (a fresh item inserts into an inactive set) shows the incompatible refusal.
            var spare = new ItemEntityWeapon(Firearm("Pistol"));
            main.Body.HandsEquipmentSets[2].PrimaryHand.InsertItem(spare);
            main.Body.CurrentHandEquipmentSetIndex = 2;
            int dragonCount = inventory.Count(dragon);
            reloads["pistolDragonRefused"] = ProductReload(main, Ammo("BlackPowder"), Ammo("LeadBall"));
            reloads["pistolDragonSpent"] = dragonCount - inventory.Count(dragon);
            reloads["sparePistolState"] = FullState(spare);
            main.Body.CurrentHandEquipmentSetIndex = 1;
            reloads["blunderbussDragon"] = ProductReload(main, Ammo("BlackPowder"), Ammo("LeadBall"));
            reloads["dragonDebit"] = dragonCount - inventory.Count(dragon);
            reloads["blunderbussState"] = FullState(blunderbuss);
            main.Body.CurrentHandEquipmentSetIndex = 0;
            Expect((int)reloads["flareDebit"] == 1 && (string)reloads["pistolState"]["loadedAmmunition"] ==
                "kmg.ammunition.flare-cartridge", "the Flare reload did not load one Flare identity");
            Expect(!(bool)reloads["afterDragonOn"]["flareOn"], "switching Dragon's Breath on left Flare on");
            Expect((int)reloads["pistolDragonSpent"] == 0 && (string)reloads["pistolDragonRefused"]["status"] != "Loaded",
                "Dragon's Breath loaded a pistol or was spent");
            Expect((int)reloads["dragonDebit"] == 1 && (string)reloads["blunderbussState"]["loadedAmmunition"] ==
                "kmg.ammunition.dragons-breath-cartridge", "the Dragon's Breath reload did not load one identity");
            Record["beforeSave"] = PersistentSupplyState(main, inventory, flare, dragon, marker, flareToggle, dragonToggle,
                pistol, blunderbuss);
            yield return GameSeconds(0.2);
        }

        private IEnumerator<object> GunChemistSuppliesCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            object set = Cartridges();
            var flare = (BlueprintItem)Member(set, "Flare");
            var dragon = (BlueprintItem)Member(set, "DragonsBreath");
            var marker = (BlueprintUnitFact)Member(ProductStatic(Bootstrap, "GunsmithingCrafting"), "UsedMarker");
            Record["afterLoad"] = PersistentSupplyState(main, Game.Instance.Player.Inventory, flare, dragon, marker,
                Activatable(main, (BlueprintActivatableAbility)Member(set, "UseFlare")),
                Activatable(main, (BlueprintActivatableAbility)Member(set, "UseDragonsBreath")),
                main.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem as ItemEntityWeapon,
                main.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem as ItemEntityWeapon);
            Record["census"] = SupplyCensus(flare, dragon);
            Expect((int)Record["census"]["liveSharedStock"] == 0, "live shared-vendor stock contains a cartridge after load");
            JObject after = (JObject)Record["afterLoad"];
            Expect((long)after["money"] == 80, "money did not persist at 80 gp");
            Expect((bool)after["craftedThisRest"], "the crafted-this-rest marker did not persist");
            Expect((bool)after["dragonSelected"] && !(bool)after["flareSelected"], "the selector state did not persist");
            Expect((string)after["set0"]["loadedAmmunition"] == "kmg.ammunition.flare-cartridge", "the Flare load did not persist");
            Expect((string)after["set1"]["loadedAmmunition"] == "kmg.ammunition.dragons-breath-cartridge",
                "the Dragon's Breath load did not persist");
            yield return GameSeconds(0.2);
        }

        private static BlueprintItem Ammo(string member) =>
            (BlueprintItem)Member(ProductStatic(Bootstrap, "BasicAmmunition"), member);

        private static string SelectedSupply(UnitEntityData unit) =>
            Product(CartridgeRuntimeType).GetMethod("SelectedSupply", Any).Invoke(null, new object[] { unit.Descriptor }).ToString();

        private static ActivatableAbility Activatable(UnitEntityData unit, BlueprintActivatableAbility blueprint) =>
            unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value => ReferenceEquals(value.Blueprint, blueprint));

        private static JObject PersistentSupplyState(UnitEntityData main, ItemsCollection inventory, BlueprintItem flare,
            BlueprintItem dragon, BlueprintUnitFact marker, ActivatableAbility flareToggle, ActivatableAbility dragonToggle,
            ItemEntityWeapon set0, ItemEntityWeapon set1)
        {
            return new JObject
            {
                ["money"] = Game.Instance.Player.Money,
                ["flare"] = inventory.Count(flare),
                ["dragonsBreath"] = inventory.Count(dragon),
                ["craftedThisRest"] = main.Descriptor.HasFact(marker),
                ["flareSelected"] = flareToggle != null && flareToggle.IsOn,
                ["dragonSelected"] = dragonToggle != null && dragonToggle.IsOn,
                ["set0"] = FullState(set0),
                ["set1"] = FullState(set1)
            };
        }

        /// <summary>The product's own craft execution (availability, then the atomic transaction), never the UI.</summary>
        private static JObject CompleteCraft(BlueprintAbility recipe, UnitEntityData crafter)
        {
            object logic = recipe.ComponentsArray.First(component =>
                component.GetType().Name == "CraftAlchemicalCartridgesAbilityLogic");
            try
            {
                logic.GetType().GetMethod("Complete", Any).Invoke(logic, new object[] { crafter.Descriptor });
                return new JObject { ["outcome"] = "crafted" };
            }
            catch (TargetInvocationException exception)
            {
                return new JObject { ["outcome"] = "refused", ["reason"] = (exception.InnerException ?? exception).Message };
            }
        }

        private static JObject SaleProbe(ItemsCollection inventory, BlueprintItem flare, BlueprintItem paper)
        {
            VendorLogic vendor = Game.Instance.Vendor;
            ItemEntity flareStack = inventory.Items.FirstOrDefault(item => ReferenceEquals(item.Blueprint, flare));
            int flareBefore = inventory.Count(flare);
            ItemEntity offered = flareStack == null ? null : vendor.AddForSell(flareStack, -1);
            bool flareRefused = offered == null && inventory.Count(flare) == flareBefore &&
                !vendor.ItemsForSell.Items.Any(item => ReferenceEquals(item.Blueprint, flare));
            if (inventory.Count(paper) < 1) inventory.Add(paper, 1);
            ItemEntity paperStack = inventory.Items.First(item => ReferenceEquals(item.Blueprint, paper));
            ItemEntity paperOffered = vendor.AddForSell(paperStack, 1);
            bool paperAccepted = paperOffered != null && vendor.ItemsForSell.Items.Contains(paperOffered);
            if (paperOffered != null) vendor.RemoveFromSell(paperOffered, -1);
            return new JObject
            {
                ["flareStackFound"] = flareStack != null,
                ["flareRefused"] = flareRefused,
                ["paperControlAccepted"] = paperAccepted,
                ["sellListEmptyAfter"] = !vendor.ItemsForSell.Items.Any(),
                ["flareSellPrice"] = flareStack == null ? (JToken)null : vendor.GetItemSellPrice(flareStack)
            };
        }

        /// <summary>
        /// Every loaded blueprint's components (and their nested entries) are searched for a reference to either cartridge,
        /// and every live shared-vendor stock collection for an item of either; both must be zero.
        /// </summary>
        private static JObject SupplyCensus(BlueprintItem flare, BlueprintItem dragon)
        {
            var targets = new HashSet<object> { flare, dragon };
            var hits = new JArray();
            int scanned = 0;
            foreach (BlueprintScriptableObject blueprint in ResourcesLibrary.GetBlueprints<BlueprintScriptableObject>())
            {
                if (blueprint == null || targets.Contains(blueprint)) continue;
                scanned++;
                foreach (BlueprintComponent component in blueprint.ComponentsArray ?? new BlueprintComponent[0])
                {
                    // The two recipes legitimately name their outputs; they are the only permitted route.
                    if (component == null || component.GetType().Name == "CraftAlchemicalCartridgesAbilityLogic") continue;
                    if (References(component, targets, 0)) hits.Add(blueprint.name + "/" + component.GetType().Name);
                }
            }
            int live = 0;
            object tables = Game.Instance.Player.SharedVendorTables;
            FieldInfo cache = tables == null ? null : tables.GetType().GetField("m_Dictionary", BindingFlags.Instance | BindingFlags.NonPublic);
            var collections = cache == null ? null : cache.GetValue(tables) as IDictionary;
            if (collections != null)
                foreach (object value in collections.Values)
                    if (value is ItemsCollection items)
                        live += items.Items.Count(item => targets.Contains(item.Blueprint));
            return new JObject
            {
                ["blueprintsScanned"] = scanned,
                ["blueprintReferences"] = hits.Count,
                ["blueprintReferenceSamples"] = new JArray(hits.Take(10)),
                ["recipeReferencesExcluded"] = "CraftAlchemicalCartridgesAbilityLogic",
                ["liveSharedTables"] = collections == null ? -1 : collections.Count,
                ["liveSharedStock"] = live
            };
        }

        private static bool References(object value, HashSet<object> targets, int depth)
        {
            if (value == null || depth > 3) return false;
            foreach (FieldInfo field in value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                Type type = field.FieldType;
                if (type.IsPrimitive || type.IsEnum || type == typeof(string)) continue;
                object child;
                try { child = field.GetValue(value); } catch (Exception) { continue; }
                if (child == null) continue;
                if (targets.Contains(child)) return true;
                if (child is BlueprintScriptableObject || child is UnityEngine.Object) continue;
                if (child is IEnumerable sequence)
                {
                    foreach (object element in sequence)
                    {
                        if (element == null) continue;
                        if (targets.Contains(element)) return true;
                        if (!(element is UnityEngine.Object) && !element.GetType().IsPrimitive &&
                            References(element, targets, depth + 1)) return true;
                    }
                }
                else if (!type.IsValueType && References(child, targets, depth + 1)) return true;
            }
            return false;
        }
    }
}
