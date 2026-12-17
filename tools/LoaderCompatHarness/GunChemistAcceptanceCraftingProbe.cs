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
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC02 and GC03. Setup: three eligible crafters (the fixture main character given Gunsmithing,
    /// and two real party companions made Gunslinger 1 through the native level-up, so they hold Gunsmithing and received
    /// the starter kit), from exactly 100 gp. The crafts run as real ability commands: the main character makes 20 Flare
    /// (80 gp left), its Dragon's Breath recipe is then unavailable for this rest, the second crafter makes 20 Dragon's
    /// Breath (0 gp left). Refusals with balances unchanged: insufficient money, missing kit, in combat, a non-party actor;
    /// a duplicate execution crafts once; the transaction's own fault seams (after the debit, after the first output, and
    /// a failing compensation) on a fourth disposable crafter. The census covers every loaded blueprint, every shared vendor
    /// table materialized now, named merchant tables and the sale route. Saved as gcacc1.
    /// Check (fresh process): balances, stacks and markers persist; a native rest clears every crafter's allowance and
    /// creates no stock; the main character can craft again; the census is repeated after the load.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string CrafterTwoName = "GC Crafter Two";
        private const string CrafterThreeName = "GC Crafter Three";
        private const string FaultCrafterName = "GC Fault Crafter";

        private sealed class CraftFixture
        {
            internal BlueprintItem Flare, Dragon, Kit, Paper;
            internal BlueprintAbility CraftFlare, CraftDragon;
            internal BlueprintUnitFact Marker;
            internal BlueprintFeature Gunsmithing, Proficiency;
        }

        private CraftFixture Crafting()
        {
            object set = Cartridges();
            object supplies = ProductStatic(Bootstrap, "GunsmithingSupplies");
            return new CraftFixture
            {
                Flare = (BlueprintItem)Member(set, "Flare"),
                Dragon = (BlueprintItem)Member(set, "DragonsBreath"),
                CraftFlare = (BlueprintAbility)Member(set, "CraftFlare"),
                CraftDragon = (BlueprintAbility)Member(set, "CraftDragonsBreath"),
                Kit = (BlueprintItem)Member(supplies, "GunsmithKit"),
                Paper = new AmmunitionScope().Paper,
                Marker = (BlueprintUnitFact)Member(ProductStatic(Bootstrap, "GunsmithingCrafting"), "UsedMarker"),
                Gunsmithing = (BlueprintFeature)Member(ProductStatic(Bootstrap, "GunslingerClass"), "Gunsmithing"),
                Proficiency = (BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency")
            };
        }

        private static JObject Balances(CraftFixture f, params UnitEntityData[] crafters)
        {
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            var markers = new JObject();
            foreach (UnitEntityData crafter in crafters)
                if (crafter != null) markers[crafter.CharacterName] = crafter.Descriptor.HasFact(f.Marker);
            return new JObject
            {
                ["money"] = Game.Instance.Player.Money, ["flare"] = inventory.Count(f.Flare), ["dragon"] = inventory.Count(f.Dragon),
                ["kit"] = inventory.Count(f.Kit), ["markers"] = markers
            };
        }

        private static void SetMoney(long amount)
        {
            long money = Game.Instance.Player.Money;
            if (money > amount) Game.Instance.Player.SpendMoney(money - amount);
            else if (money < amount) Game.Instance.Player.GainMoney(amount - money);
        }

        private static UnitEntityData NamedCharacter(string name)
        {
            return Game.Instance.Player.AllCharacters.FirstOrDefault(unit => unit != null && unit.CharacterName == name);
        }

        /// <summary>The recipe as a real ability command on the crafter itself, run to its end.</summary>
        private IEnumerable<object> CraftByCommand(UnitEntityData crafter, BlueprintAbility recipe, JObject row)
        {
            Ability fact = crafter.Descriptor.Abilities.GetAbility(recipe);
            row["hasRecipe"] = fact != null;
            if (fact == null) yield break;
            var parent = recipe.Parent == null ? null : crafter.Descriptor.Abilities.GetAbility(recipe.Parent);
            row["recipeMenu"] = parent?.Blueprint.AssetGuid;
            Expect((string)row["recipeMenu"] == "ad3bd5d24e5844d89181eb660efad9c2", "missing native Craft Ammunition menu");
            if (parent == null) yield break;
            var data = new AbilityData(parent.Data, recipe);
            row["availableForCast"] = data.IsAvailableForCast;
            var command = new UnitUseAbility(data, new TargetWrapper(crafter));
            Game.Instance.IsPaused = false;
            crafter.Commands.Run(command);
            float r0 = Time.realtimeSinceStartup;
            yield return Until("the craft command", () => command.IsFinished || Time.realtimeSinceStartup > r0 + 8f, 60);
            for (int frame = 0; frame < 5; frame++) yield return null;
            Game.Instance.IsPaused = true;
            row["commandResult"] = command.Result.ToString();
            row["acted"] = command.IsActed;
        }

        private UnitEntityData GunslingerCompanion(string name, Vector3 at)
        {
            UnitEntityData unit = StarterCompanion(at);
            Level(unit, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            unit.Descriptor.CustomName = name;
            return unit;
        }

        private IEnumerator<object> GunChemistAcceptanceCraftingSetup()
        {
            Game.Instance.IsPaused = true;
            CraftFixture f = Crafting();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            if (!main.Descriptor.HasFact(f.Gunsmithing)) main.Descriptor.AddFact(f.Gunsmithing);
            if (!main.Descriptor.HasFact(f.Proficiency)) main.Descriptor.AddFact(f.Proficiency);
            UnitEntityData two = GunslingerCompanion(CrafterTwoName, Near(2f, 0f));
            UnitEntityData three = GunslingerCompanion(CrafterThreeName, Near(2f, 1.5f));
            UnitEntityData fault = GunslingerCompanion(FaultCrafterName, Near(2f, 3f));
            UnitEntityData[] crafters = { main, two, three, fault };
            foreach (UnitEntityData crafter in crafters)
                if (crafter.Descriptor.HasFact(f.Marker)) crafter.Descriptor.RemoveFact(f.Marker);
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            if (inventory.Count(f.Kit) < 1) inventory.Add(f.Kit, 1);
            foreach (BlueprintItem item in new[] { f.Flare, f.Dragon })
            {
                int held = inventory.Count(item);
                if (held > 0) inventory.Remove(item, held);
            }
            SetMoney(100);
            var rows = new JObject();
            Record["crafting"] = rows;
            rows["recipes"] = new JObject
            {
                ["main"] = new JArray(main.Descriptor.Abilities.GetAbility(f.CraftFlare) != null, main.Descriptor.Abilities.GetAbility(f.CraftDragon) != null),
                ["two"] = new JArray(two.Descriptor.Abilities.GetAbility(f.CraftFlare) != null, two.Descriptor.Abilities.GetAbility(f.CraftDragon) != null),
                ["twoRecipeFacts"] = two.Descriptor.Abilities.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint, f.CraftFlare))
            };
            rows["start"] = Balances(f, crafters);

            // The economy: Flare by the main character, then Dragon's Breath by the second crafter.
            var row = new JObject();
            rows["mainFlare"] = row;
            foreach (object wait in CraftByCommand(main, f.CraftFlare, row)) yield return wait;
            row["after"] = Balances(f, crafters);
            Expect((long)row["after"]["money"] == 80 && (int)row["after"]["flare"] == 20 && (bool)row["after"]["markers"][main.CharacterName],
                "main Flare: 100 gp did not become 80 gp and 20 Flare with the allowance used");
            row = new JObject();
            rows["mainDragonSameRest"] = row;
            foreach (object wait in CraftByCommand(main, f.CraftDragon, row)) yield return wait;
            row["after"] = Balances(f, crafters);
            Expect(row["availableForCast"] != null && !(bool)row["availableForCast"] && (long)row["after"]["money"] == 80 &&
                (int)row["after"]["dragon"] == 0, "main Dragon's Breath in the same rest was not refused with balances unchanged");
            row = new JObject();
            rows["twoDragon"] = row;
            foreach (object wait in CraftByCommand(two, f.CraftDragon, row)) yield return wait;
            row["after"] = Balances(f, crafters);
            Expect((long)row["after"]["money"] == 0 && (int)row["after"]["dragon"] == 20 && (int)row["after"]["flare"] == 20 &&
                (bool)row["after"]["markers"][two.CharacterName],
                "second crafter: 80 gp did not become 0 gp and 20 Dragon's Breath on its own allowance");

            // Refusals, each with balances unchanged.
            row = new JObject { ["before"] = Balances(f, crafters) };
            rows["insufficientMoney"] = row;
            row["result"] = CompleteCraft(f.CraftFlare, three);
            row["after"] = Balances(f, crafters);
            Expect((string)row["result"]["outcome"] == "refused" && JToken.DeepEquals(row["before"], row["after"]),
                "insufficient money: the craft was not refused with balances unchanged");

            SetMoney(100);
            int kits = inventory.Count(f.Kit);
            inventory.Remove(f.Kit, kits);
            row = new JObject { ["before"] = Balances(f, crafters) };
            rows["missingKit"] = row;
            row["result"] = CompleteCraft(f.CraftFlare, three);
            row["after"] = Balances(f, crafters);
            inventory.Add(f.Kit, kits);
            Expect((string)row["result"]["outcome"] == "refused" && JToken.DeepEquals(row["before"], row["after"]),
                "missing kit: the craft was not refused with balances unchanged");

            UnitEntityData foe = Dummy(three, three.Position + three.OrientationDirection * 4f);
            three.JoinCombat();
            foe.JoinCombat();
            if (!three.Memory.Contains(foe)) three.Memory.Add(foe);
            Game.Instance.Player.UpdateIsInCombat();
            row = new JObject { ["inCombat"] = three.IsInCombat, ["before"] = Balances(f, crafters) };
            rows["inCombat"] = row;
            row["result"] = CompleteCraft(f.CraftFlare, three);
            row["after"] = Balances(f, crafters);
            three.CombatState.LeaveCombat();
            foe.CombatState.LeaveCombat();
            Game.Instance.Player.UpdateIsInCombat();
            Expect((bool)row["inCombat"] && (string)row["result"]["outcome"] == "refused" && JToken.DeepEquals(row["before"], row["after"]),
                "in combat: the craft was not refused with balances unchanged");

            UnitEntityData outsider = PersistentWitness(Near(-2f, 0f));
            outsider.Descriptor.AddFact(f.Gunsmithing);
            row = new JObject { ["partyMember"] = Game.Instance.Player.PartyCharacters.Any(unit => unit.Value == outsider),
                ["before"] = Balances(f, crafters) };
            rows["nonPartyActor"] = row;
            row["result"] = CompleteCraft(f.CraftFlare, outsider);
            row["after"] = Balances(f, crafters);
            Expect(!(bool)row["partyMember"] && (string)row["result"]["outcome"] == "refused" && JToken.DeepEquals(row["before"], row["after"]),
                "non-party actor: the craft was not refused with balances unchanged");

            // A duplicate execution in the same frame crafts once.
            row = new JObject { ["before"] = Balances(f, crafters) };
            rows["duplicateExecution"] = row;
            row["first"] = CompleteCraft(f.CraftFlare, three);
            row["second"] = CompleteCraft(f.CraftFlare, three);
            row["after"] = Balances(f, crafters);
            Expect((string)row["first"]["outcome"] == "crafted" && (string)row["second"]["outcome"] == "refused" &&
                (long)row["after"]["money"] == 80 && (int)row["after"]["flare"] == 40,
                "duplicate execution: not exactly one batch for one debit");

            // The transaction's own fault seams on a disposable crafter.
            SetMoney(100);
            Type admission = Product("KingmakerGunslinger.Gunsmithing.FirearmCraftingFaultAdmission");
            MethodInfo admit = admission.GetMethod("Admit", Any, null, new[] { typeof(UnitDescriptor), typeof(string), typeof(bool) }, null);
            var faults = new JObject();
            rows["faults"] = faults;
            foreach (var plan in new[] {
                new KeyValuePair<string, bool>("after-debit-before-output", false),
                new KeyValuePair<string, bool>("after-first-output", false),
                new KeyValuePair<string, bool>("after-first-output", true) })
            {
                string label = plan.Key + (plan.Value ? "+compensation-fault" : "");
                row = new JObject { ["before"] = Balances(f, fault) };
                faults[label] = row;
                var live = (IDisposable)admit.Invoke(null, new object[] { fault.Descriptor, plan.Key, plan.Value });
                try { row["result"] = CompleteCraft(f.CraftFlare, fault); }
                finally
                {
                    row["tripped"] = (string)Member(live, "TrippedPoints");
                    live.Dispose();
                }
                row["after"] = Balances(f, fault);
                if (fault.Descriptor.HasFact(f.Marker)) fault.Descriptor.RemoveFact(f.Marker);
            }
            JObject failing = (JObject)faults["after-first-output+compensation-fault"];
            Expect((string)failing["tripped"] == "after-first-output+during-compensation" &&
                ((string)failing["result"]["reason"] ?? "").Contains("compensation also failed"),
                "failing compensation: the transaction did not report both causes");
            foreach (string label in new[] { "after-debit-before-output", "after-first-output" })
                Expect((string)faults[label]["result"]["outcome"] == "refused" && JToken.DeepEquals(faults[label]["before"], faults[label]["after"]),
                    "fault " + label + ": the transaction did not compensate exactly (money, stack and allowance unchanged)");

            // The census and the sale route.
            rows["census"] = AcceptanceCensus(f);
            Expect((int)rows["census"]["blueprintReferences"] == 0 && (int)rows["census"]["materializedStock"] == 0,
                "census: a blueprint or a materialized vendor table holds a cartridge");
            rows["sale"] = SaleProbe(inventory, f.Flare, f.Paper);
            SetMoney(0);
            rows["saved"] = Balances(f, crafters);
            yield break;
        }

        /// <summary>
        /// Every loaded blueprint's components (the two recipes excepted), then every shared vendor table materialized through
        /// the native GetTable (initial stock; a table already generated is read as it is), with named merchant tables and the
        /// presence of the existing kit, basic ammunition and Paper Cartridge supplies recorded.
        /// </summary>
        private JObject AcceptanceCensus(CraftFixture f)
        {
            JObject census = SupplyCensus(f.Flare, f.Dragon);
            var tables = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>().ToList();
            var targets = new HashSet<BlueprintItem> { f.Flare, f.Dragon };
            var existing = new HashSet<BlueprintItem> { f.Kit, f.Paper, Ammo("BlackPowder"), Ammo("LeadBall") };
            int stock = 0, existingRows = 0;
            var named = new JObject();
            foreach (var table in tables)
            {
                ItemsCollection items = Game.Instance.Player.SharedVendorTables.GetTable(table);
                if (items == null) continue;
                int hits = items.Items.Count(item => targets.Contains(item.Blueprint));
                stock += hits;
                int supplies = items.Items.Count(item => existing.Contains(item.Blueprint));
                existingRows += supplies;
                named[table.name] = new JObject { ["guid"] = table.AssetGuid, ["rows"] = items.Items.Count,
                    ["cartridges"] = hits, ["existingSupplies"] = supplies, ["kit"] = items.Count(f.Kit),
                    ["paper"] = items.Count(f.Paper), ["powder"] = items.Count(Ammo("BlackPowder")), ["balls"] = items.Count(Ammo("LeadBall")) };
            }
            census["sharedTables"] = tables.Count;
            census["materializedStock"] = stock;
            census["existingSupplyRows"] = existingRows;
            census["namedTables"] = named;
            return census;
        }

        private IEnumerator<object> GunChemistShop()
        {
            var f = Crafting();
            var rows = new JObject();
            Record["shop"] = rows;
            rows["initial"] = AcceptanceCensus(f);
            var player = Game.Instance.Player;
            var inventory = player.Inventory;
            inventory.Add(f.Flare, 2);
            inventory.Add(f.Dragon, 2);
            var tables = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>();
            var table = tables.Single(t => t.name == "C11_OlegVendorTable");
            var stock = player.SharedVendorTables.GetTable(table);
            var witness = SpawnFriendly("ShopWitness", Near(2f, 1f));
            var merchant = witness.Ensure<Kingmaker.UnitLogic.Parts.UnitPartVendor>();
            var vendor = Game.Instance.Vendor;
            if (vendor.IsTrading) throw new InvalidOperationException("Unexpected open trade");
            // Bokken has unit-owned loot rather than a shared table. Generate its published list through the native vendor.
            var bokken = ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Loot.BlueprintUnitLoot>("4778ecb5df5d48742b9be5a204ed4657");
            if (bokken == null) throw new InvalidOperationException("Bokken's published table is absent");
            merchant.AddLoot(bokken);
            vendor.BeginTrading(witness);
            try
            {
                var owned = vendor.StoreItems;
                rows["bokken"] = new JObject { ["guid"] = bokken.AssetGuid, ["table"] = bokken.name,
                    ["rows"] = owned.Items.Count, ["flare"] = owned.Count(f.Flare), ["dragon"] = owned.Count(f.Dragon),
                    ["kit"] = owned.Count(f.Kit), ["paper"] = owned.Count(f.Paper),
                    ["powder"] = owned.Count(Ammo("BlackPowder")), ["balls"] = owned.Count(Ammo("LeadBall")) };
                Expect(owned.Items.Count > 0 && owned.Count(f.Flare) == 0 && owned.Count(f.Dragon) == 0 &&
                    owned.Count(Ammo("BlackPowder")) > 0 && owned.Count(Ammo("LeadBall")) > 0,
                    "Bokken generated no ordinary ammunition or offered a special cartridge");
            }
            finally { vendor.EndTraiding(); }
            merchant.SetSharedInventory(table);
            vendor.BeginTrading(witness);
            try
            {
                rows["stockedRows"] = vendor.StoreItems.Items.Count;
                Expect(ReferenceEquals(stock, vendor.StoreItems) && stock.Items.Count > 0, "Oleg stock was unavailable");
                rows["flare"] = SaleProbe(inventory, f.Flare, f.Paper);
                rows["dragon"] = SaleProbe(inventory, f.Dragon, f.Paper);
                foreach (string key in new[] { "flare", "dragon" })
                    Expect((bool)rows[key]["flareStackFound"] && (bool)rows[key]["flareRefused"] &&
                        (bool)rows[key]["paperControlAccepted"], key + ": refused-sale or Paper control failed");
                Expect(stock.Count(f.Flare) == 0 && stock.Count(f.Dragon) == 0, "sale generated cartridge stock");
            }
            finally { vendor.EndTraiding(); }
            // Run a real published shared-stock addition using its own loot and destination.
            var updates = new JArray();
            rows["stockUpdates"] = updates;
            foreach (var action in UnityEngine.Resources.FindObjectsOfTypeAll<Kingmaker.Designers.EventConditionActionSystem.Actions.ItemAddVendorTable>()
                .Where(a => a.SharedVendor != null && a.VendorUnit == null && a.Loot != null)
                .OrderBy(a => a.SharedVendor.AssetGuid).ThenBy(a => a.Loot.AssetGuid))
            {
                var shop = player.SharedVendorTables.GetTable(action.SharedVendor);
                int before = shop.Items.Sum(i => i.Count);
                action.RunAction();
                int after = shop.Items.Sum(i => i.Count);
                updates.Add(new JObject { ["table"] = action.SharedVendor.name, ["tableId"] = action.SharedVendor.AssetGuid,
                    ["loot"] = action.Loot.AssetGuid, ["before"] = before, ["after"] = after,
                    ["flare"] = shop.Count(f.Flare), ["dragon"] = shop.Count(f.Dragon) });
                if (after > before) break;
            }
            rows["after"] = AcceptanceCensus(f);
            Expect((int)rows["initial"]["blueprintReferences"] == 0 && (int)rows["initial"]["materializedStock"] == 0 &&
                (int)rows["after"]["materializedStock"] == 0 && (int)rows["after"]["existingSupplyRows"] > 0,
                "acquisition census failed");
            Expect(updates.Any(row => (int)row["after"] > (int)row["before"]), "no published stock addition generated items");
            RemoveWitness(witness);
            yield break;
        }

        private IEnumerator<object> GunChemistAcceptanceCraftingCheck()
        {
            Game.Instance.IsPaused = true;
            CraftFixture f = Crafting();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData two = NamedCharacter(CrafterTwoName), three = NamedCharacter(CrafterThreeName);
            UnitEntityData[] crafters = { main, two, three };
            var rows = new JObject();
            Record["craftingCheck"] = rows;
            rows["found"] = new JObject { ["two"] = two != null, ["three"] = three != null };
            if (two == null || three == null) { findings.Add("check: the saved crafters were not found by name"); yield break; }
            rows["loaded"] = Balances(f, crafters);
            JObject loaded = (JObject)rows["loaded"];
            // The setup ends at 0 gp, 60 Flare (20 + 20 + the failing-compensation case's kept output) and 20 Dragon's Breath.
            Expect((long)loaded["money"] == 0 && (int)loaded["flare"] == 60 && (int)loaded["dragon"] == 20 &&
                (bool)loaded["markers"][main.CharacterName] && (bool)loaded["markers"][CrafterTwoName] && (bool)loaded["markers"][CrafterThreeName],
                "fresh load: balances, stacks or crafting markers did not persist");
            rows["censusAfterLoad"] = AcceptanceCensus(f);
            Expect((int)rows["censusAfterLoad"]["materializedStock"] == 0, "after load: a vendor table holds a cartridge");

            var rest = new JObject();
            rows["rest"] = rest;
            foreach (object wait in RestOnce(rest)) yield return wait;
            rows["afterRest"] = Balances(f, crafters);
            JObject after = (JObject)rows["afterRest"];
            Expect((bool)rest["restSucceeded"] && !(bool)after["markers"][main.CharacterName] && !(bool)after["markers"][CrafterTwoName] &&
                !(bool)after["markers"][CrafterThreeName] && (int)after["flare"] == 60 && (int)after["dragon"] == 20 && (long)after["money"] == 0,
                "rest: the allowances were not all restored, or the rest created stock or money");
            SetMoney(100);
            var again = new JObject();
            rows["mainFlareAfterRest"] = again;
            foreach (object wait in CraftByCommand(main, f.CraftFlare, again)) yield return wait;
            again["after"] = Balances(f, crafters);
            Expect((long)again["after"]["money"] == 80 && (int)again["after"]["flare"] == 80,
                "after rest: the main character could not craft its next batch for 20 gp");
        }

        private IEnumerable<object> RestOnce(JObject row)
        {
            Game game = Game.Instance;
            var finished = new RestWatcher();
            IDisposable subscription = Kingmaker.PubSubSystem.EventBus.Subscribe(finished);
            try
            {
                game.IsPaused = false;
                Kingmaker.Controllers.Rest.RestController.Instance.StartScripted(false);
                float started = Time.realtimeSinceStartup;
                yield return Until("the native rest to finish", () => finished.Count > 0 && game.CurrentMode != Kingmaker.GameModes.GameModeType.Rest ||
                    Time.realtimeSinceStartup > started + 90f, 120);
                for (int i = 0; i < 30; i++) yield return null;
                row["restFinishedEvents"] = finished.Count;
                row["restSucceeded"] = finished.Succeeded;
            }
            finally { subscription.Dispose(); game.IsPaused = true; }
        }
    }
}
