using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Shields;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedLifecycle": an upgraded battered pistol misfires, is upgraded again while Broken, reloaded and fired
    /// through the player's own ability; Reliable and Seeking on copies; and ordinary equipment through the same method.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> CraftedLifecycle()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            var ammunition = new AmmunitionScope();
            try
            {
                SpecialCartridges();
                try { OrdinaryCrafts(); }
                catch (Exception exception) { findings.Add("ordinary crafts: " + exception); }
                foreach (object w in MisfireRepairReload(ammunition, from, to)) yield return w;
            }
            finally
            {
                ammunition.Dispose();
                Restore(silenced);
            }
        }

        /// <summary>
        /// "craftedRepair" runs before any fight, because combat refuses and interrupts a repair: the player's own ability
        /// on a Broken ordinary pistol, and on a Broken pistol that was then upgraded.
        /// </summary>
        private IEnumerator<object> CraftedRepair()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out _);
            List<UnitEntityData> silenced = SilenceOthers();
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            int kits = Game.Instance.Player.Inventory.Count(kit);
            if (kits == 0) Game.Instance.Player.Inventory.Add(kit, 1);
            try
            {
                UnitEntityData smith = SpawnFriendly("CraftedSmith", from);
                Level(smith, ClassOf("abca4797366d4df0831a418eee39069a"), null, 1);
                smith.IsBrainActive = false;
                yield return Until("the smith", () => smith.IsInState, 10);
                var ordinary = new ItemEntityWeapon(Firearm("Pistol"));
                SetState(ordinary, StateOf(0, "Broken"));
                var worn = new ItemEntityWeapon(Firearm("Pistol"));
                SetState(worn, StateOf(0, "Broken"));
                // Another added quality than the pistol of craftedSaveSetup, so the save can tell them apart.
                ItemEntityWeapon copy = Upgraded(worn, "Frost");
                foreach (KeyValuePair<string, ItemEntityWeapon> gun in new Dictionary<string, ItemEntityWeapon> { { "ordinary", ordinary }, { "copy", copy } })
                {
                    var row = new JObject();
                    Record[gun.Key] = row;
                    if (smith.Body.PrimaryHand.HasItem) smith.Body.PrimaryHand.RemoveItem();
                    smith.Body.PrimaryHand.InsertItem(gun.Value);
                    row["before"] = FullState(gun.Value)["condition"];
                    foreach (object w in UseOnSelf(smith, "RepairTestMusketAbility", row)) yield return w;
                    row["after"] = FullState(gun.Value)["condition"];
                    Expect((string)row["before"] == "Broken" && (string)row["after"] == "Normal", "the " + gun.Key + " pistol was not repaired: " + row);
                }
                // The hand is emptied first: a unit that goes away takes the enchantments of what it holds with it.
                ItemsCollection bag = Game.Instance.Player.Inventory;
                smith.Body.PrimaryHand.RemoveItem();
                TakeAway(smith);
                if (InBag(ordinary)) bag.Remove(ordinary);
                if (!InBag(copy)) bag.Add(copy);
                Record["keptForTheSave"] = CraftOps.Describe(copy);
                Expect(bag.Count(copy.Blueprint) == 1 && copy.Enchantments.Any(value => value.Blueprint.name == "Frost"), "the repaired copy was not ready to be saved");
            }
            finally
            {
                if (kits == 0) Game.Instance.Player.Inventory.Remove(kit, 1);
                Restore(silenced);
            }
        }

        private IEnumerable<object> UseOnSelf(UnitEntityData unit, string ability, JObject record)
        {
            var step = new JObject { ["partyInCombatBefore"] = Game.Instance.Player.IsInCombat };
            record[ability] = step;
            Game.Instance.IsPaused = false;
            UnitUseAbility use = Use(unit, (BlueprintAbility)ProductStatic(Bootstrap, ability), unit, step);
            double began = Now();
            yield return Until(ability + " to end", () => (use.IsFinished && (use.ExecutionProcess == null || use.ExecutionProcess.IsEnded)) || Now() > began + 30d, 90);
            yield return GameSeconds(0.5);
            step["use"] = Used(use);
            step["partyInCombatAfter"] = Game.Instance.Player.IsInCombat;
            Game.Instance.IsPaused = true;
        }

        private static ItemEntityWeapon Upgraded(ItemEntityWeapon source, string enchantment)
        {
            if (!InBag(source)) Game.Instance.Player.Inventory.Add(source);
            ItemEntityWeapon made = CraftNow(source, CraftedCopy(source.Blueprint, enchantment));
            if (!InBag(made) || InBag(source)) throw new InvalidOperationException("the crafting mod did not replace " + source.Blueprint.name);
            Game.Instance.Player.Inventory.Remove(made);
            return made;
        }

        /// <summary>The two cartridges only a Gun Chemist makes stay in the gun that is upgraded, with their paid infusion.</summary>
        private void SpecialCartridges()
        {
            var rows = new JObject();
            Record["specialCartridges"] = rows;
            foreach (KeyValuePair<string, string> one in new Dictionary<string, string> { { "Pistol", "FlareCartridge" }, { "Blunderbuss", "DragonsBreathCartridge" } })
            {
                var gun = new ItemEntityWeapon(Firearm(one.Key));
                LoadDragonsBreath(gun, one.Value);
                object paid = Infuse(gun, Game.Instance.Player.MainCharacter.Value, 8, 0);
                string load = LoadedWith(gun);
                string[] tokens = Tokens(gun);
                ItemEntityWeapon copy = Upgraded(gun, "Enhancement1");
                rows[one.Key] = new JObject { ["before"] = load, ["after"] = LoadedWith(copy), ["sameInfusion"] = paid.Equals(Infusion(copy)), ["condition"] = FullState(copy)["condition"] };
                Expect(load != "empty" && load == LoadedWith(copy) && tokens.Length == 1 && tokens.SequenceEqual(Tokens(copy)) && paid.Equals(Infusion(copy)),
                    "the " + one.Key + " lost its special cartridge or its infusion: " + rows[one.Key]);
            }
        }

        private IEnumerable<object> MisfireRepairReload(AmmunitionScope ammunition, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record["lifecycle"] = row;
            var shots = new JObject();
            row["shots"] = shots;
            UnitEntityData shooter = SpawnFriendly("CraftedReloader", from);
            shooter.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(shooter, ClassOf("abca4797366d4df0831a418eee39069a"), null, 1);
            shooter.IsBrainActive = false;
            UnitEntityData mark = SpawnHostile(shooter, Vector3.Lerp(from, to, 0.35f));
            mark.IsBrainActive = false;
            observer.Shooters.Add(shooter);
            yield return Until("the reloader", () => shooter.IsInState && mark.IsInState, 10);
            mark.Stats.HitPoints.BaseValue = 100000;
            Action<ItemEntityWeapon> hold = item =>
            {
                if (shooter.Body.PrimaryHand.HasItem) shooter.Body.PrimaryHand.RemoveItem();
                shooter.Body.PrimaryHand.InsertItem(item);
            };
            Func<ItemEntityWeapon, JObject> read = item => new JObject { ["blueprint"] = item.Blueprint.AssetGuid, ["condition"] = FullState(item)["condition"], ["rounds"] = FullState(item)["loadedRounds"],
                ["owner"] = ProductItems.BatteredOwner(item)?.UniqueId, ["sellPrice"] = Game.Instance.Vendor.GetItemSellPrice(item) };
            Action peace = () =>
            {
                Game.Instance.IsPaused = true;
                foreach (UnitEntityData one in new[] { shooter, mark }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                Game.Instance.Player.UpdateIsInCombat();
            };

            // The starting pistol: bound to its owner, worth only its scrap price.
            var plain = new ItemEntityWeapon(Firearm("Pistol"));
            ProductItems.BindBattered(plain, shooter);
            LoadRound(plain);
            row["plain"] = read(plain);
            ItemEntityWeapon first = Upgraded(plain, "Enhancement1");
            row["upgraded"] = read(first);
            var sound = new ItemEntityWeapon(first.Blueprint);
            row["soundCopySellPrice"] = Game.Instance.Vendor.GetItemSellPrice(sound);
            long scrap = ProductItems.FixedScrapValue();
            Expect((long)row["plain"]["sellPrice"] == scrap && (long)row["upgraded"]["sellPrice"] == scrap && (long)row["soundCopySellPrice"] > scrap && (string)row["upgraded"]["owner"] == shooter.UniqueId,
                "the battered pistol's owner or its scrap price changed with the upgrade");

            hold(first);
            Fight(shooter, mark);
            Game.Instance.IsPaused = false;
            foreach (object w in FireHeld(shooter, mark, shots, "misfire", 1)) yield return w;
            peace();
            row["afterMisfire"] = read(first);
            Expect((string)row["afterMisfire"]["condition"] == "Broken" && (int)row["afterMisfire"]["rounds"] == 0, "a natural 1 did not break the upgraded pistol: " + row["afterMisfire"]);

            // Upgrading a Broken pistol is not a repair.
            shooter.Body.PrimaryHand.RemoveItem();
            ItemEntityWeapon second = Upgraded(first, "Flaming");
            row["upgradedBroken"] = read(second);
            Expect((string)row["upgradedBroken"]["condition"] == "Broken" && (string)row["upgradedBroken"]["owner"] == shooter.UniqueId && (long)row["upgradedBroken"]["sellPrice"] == scrap,
                "upgrading the Broken pistol changed its condition or owner: " + row["upgradedBroken"]);

            // The player's own reload ability on the Broken copy.
            hold(second);
            ammunition.Exactly(3, 3, 0);
            foreach (object w in UseOnSelf(shooter, "ReloadTestMusketAbility", row)) yield return w;
            row["afterReload"] = read(second);
            row["supplies"] = ammunition.Counts();
            Expect((int)row["afterReload"]["rounds"] == 1 && (int)row["supplies"]["blackPowder"] == 2 && (int)row["supplies"]["leadBalls"] == 2,
                "the upgraded pistol was not reloaded for one powder and one ball");

            // Two rolls the added quality decides: Reliable against a natural 1, and Seeking against Blur.
            Fight(shooter, mark);
            Game.Instance.IsPaused = false;
            foreach (object w in FireHeld(shooter, mark, shots, "reloaded", 10)) yield return w;
            Expect((int)shots["reloaded"]["itemAfter"]["loadedRounds"] == 0 && (int)shots["reloaded"]["targetDamage"] > 0, "the reloaded pistol did not fire and hit");
            BlueprintWeaponEnchantment reliable = ResourcesLibrary.TryGetBlueprint<BlueprintWeaponEnchantment>("ea10817126e14703878d00e84329244e");
            BlueprintWeaponEnchantment seeking = CraftOps.Enchantment("KMG_Seeking_WeaponEnchantment");
            ItemEntityWeapon sure = Upgraded(Upgraded(new ItemEntityWeapon(Firearm("Pistol")), "Enhancement1"), reliable.name);
            LoadRound(sure);
            hold(sure);
            foreach (object w in FireHeld(shooter, mark, shots, "reliable", 1)) yield return w;
            Expect((int)shots["reliable"]["itemAfter"]["loadedRounds"] == 0 && (string)shots["reliable"]["itemAfter"]["condition"] == "Normal", "a natural 1 broke the Reliable pistol");

            ItemEntityWeapon enhanced = Upgraded(new ItemEntityWeapon(Firearm("Pistol")), "Enhancement1"), seeker = Upgraded(new ItemEntityWeapon(enhanced.Blueprint), seeking.name);
            Game.Instance.IsPaused = true;
            mark.Descriptor.Buffs.AddBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("dd3ad347240624d46a11a092b4dd4674"), shooter, TimeSpan.FromHours(1));
            Type forced = Product("KingmakerGunslinger.Enchantments.SeekingConcealmentRuntime");
            var blurred = new JObject();
            row["blurredTarget"] = blurred;
            foreach (KeyValuePair<string, ItemEntityWeapon> gun in new Dictionary<string, ItemEntityWeapon> { { "plainCopy", enhanced }, { "seekingCopy", seeker } })
            {
                hold(gun.Value);
                LoadRound(gun.Value);
                var roll = new RuleAttackRoll(shooter, mark, gun.Value, -100);
                QueueNatural(19);
                forced.GetMethod("QueueForcedRoll", CraftAny).Invoke(null, new object[] { gun.Value, 1 });
                try { Rulebook.Trigger(roll); }
                finally { forced.GetMethod("CancelForcedRoll", CraftAny).Invoke(null, null); CancelNatural(); }
                blurred[gun.Key] = new JObject { ["checked"] = roll.ConcealmentCheck != null, ["result"] = roll.Result.ToString() };
            }
            Expect((bool)blurred["plainCopy"]["checked"] && (string)blurred["plainCopy"]["result"] == "Concealment" && (string)blurred["seekingCopy"]["result"] != "Concealment",
                "Seeking on a copy did not decide the concealment roll: " + blurred);
            peace();
            observer.Shooters.Remove(shooter);
            TakeAway(shooter, mark);
        }

        /// <summary>
        /// "craftedProviderSwitch": the player's switch for the crafting mod, off and on in the running game. This mod's part
        /// follows it, and comes back once and complete. With "off": "eastern" the Eastern Weapons module is off in this
        /// process: a katana is not made from nothing, and an owned one keeps its copy.
        /// </summary>
        private IEnumerator<object> CraftedProviderSwitch()
        {
            UnityModManagerNet.UnityModManager.ModEntry entry = UnityModManagerNet.UnityModManager.modEntries.Single(value => value.Assembly == CraftMain().Assembly);
            Type registry = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsCompatibilityStatusRegistry");
            Func<JObject> read = () =>
            {
                object now = registry.GetProperty("Current", CraftAny).GetValue(null, null);
                return new JObject { ["state"] = Member(now, "Availability").ToString(), ["types"] = (int)Member(now, "ItemTypes"), ["bases"] = (int)Member(now, "CreationBases"), ["recipes"] = (int)Member(now, "Recipes") };
            };
            var rows = new JObject { ["provider"] = entry.Info.Id + " " + entry.Info.Version, ["before"] = read() };
            Record["providerSwitch"] = rows;
            for (int round = 1; round <= 2; round++)
            {
                entry.Active = false;
                yield return null;
                rows["off" + round] = read();
                entry.Active = true;
                for (int frame = 0; frame < 10; frame++) yield return null;
                rows["on" + round] = read();
                Expect((string)rows["off" + round]["state"] == "InstalledDisabled" && JToken.DeepEquals(rows["before"], rows["on" + round]), "switching the crafting mod off and on: " + rows);
            }
            Expect((string)rows["before"]["state"] == "Active" && (int)rows["before"]["bases"] > 0, "the crafting support was not active: " + rows["before"]);

            BlueprintItemWeapon katana = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>("aba40a9e8302b31e4daa2acf6ab48a46");
            Type bridge = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsReflectionBridge");
            var bases = (IEnumerable)Member(bridge.GetField("_exoticData", CraftAny).GetValue(null), "NewItemBaseIDs");
            bool offered = bases.Cast<object>().Any(value => ReferenceEquals(value, katana));
            ids.TryGetValue("off", out string module);
            bool off = module == "eastern";
            // Each module takes away its own new items and no other's.
            var offeredBy = new JObject();
            rows["offeredByModule"] = offeredBy;
            foreach (KeyValuePair<string, string> one in new Dictionary<string, string> { { "gunslinger", "CraftMundaneKMGFirearms" }, { "eastern", null }, { "spears", null } })
            {
                object[] all = ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().ToArray();
                bool there = one.Key == "gunslinger" ? all.Any(value => (string)Member(value, "Name") == one.Value) : one.Key == "eastern" ? offered :
                    bases.Cast<BlueprintItem>().Any(value => value != null && value.name.IndexOf("BranchedSpear", StringComparison.OrdinalIgnoreCase) >= 0);
                offeredBy[one.Key] = there;
                Expect(there != (module == one.Key), "with " + (module ?? "no module") + " off, new items of \"" + one.Key + "\" are " + (there ? "" : "not ") + "offered");
            }
            rows["katanaOffered"] = offered;
            Expect(offered != off, "a new katana is " + (offered ? "" : "not ") + "offered");
            ItemEntityWeapon owned = Upgraded(new ItemEntityWeapon(katana), "Enhancement1");
            rows["ownedKatana"] = owned.Blueprint.AssetGuid;
            Expect(ReferenceEquals(owned.Blueprint.Type, katana.Type), "the upgraded katana is another type");
        }

        /// <summary>A longsword, a mail shirt, a shield and two scrolls: none is a firearm, so the crafting mod's own result must stand.</summary>
        private void OrdinaryCrafts()
        {
            var rows = new JObject();
            Record["ordinaryCrafts"] = rows;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            MethodInfo craft = CraftMain().GetMethod("CraftItem", CraftAny);
            object patcher = CraftMain().GetField("blueprintPatcher", CraftAny).GetValue(null);
            Func<Type, string, BlueprintScriptableObject> named = (type, name) => ResourcesLibrary.GetBlueprints<BlueprintScriptableObject>()
                .FirstOrDefault(value => type.IsInstanceOfType(value) && value.name == name) ?? throw new InvalidOperationException("no " + type.Name + " named " + name);
            Func<BlueprintItem, bool> usual = value => value.AssetGuid.Length == 32 && !value.name.StartsWith("KMG_", StringComparison.Ordinal);
            BlueprintItem sword = (BlueprintItem)named(typeof(BlueprintItemWeapon), "StandardLongsword");
            BlueprintItemArmor mail = ResourcesLibrary.GetBlueprints<BlueprintItemArmor>().Where(value => usual(value)).OrderBy(value => value.name, StringComparer.Ordinal).First(value => value.Type != null && !value.Type.IsShield && value.Cost > 0 && value.Enchantments.Count == 0);
            BlueprintItemShield shield = ResourcesLibrary.GetBlueprints<BlueprintItemShield>().Where(value => usual(value)).OrderBy(value => value.name, StringComparer.Ordinal)
                .First(value => value.Cost > 0 && value.WeaponComponent == null && value.ArmorComponent != null && value.ArmorComponent.Enchantments.Count == 0 && value.ArmorComponent.AssetGuid.Length == 32);
            // The +1 armor and +1 shield entries of the crafting mod's own recipe file.
            const string armorBonus = "a9ea95c5e02f9b7468447bc1010fe152", shieldBonus = "e90c252e08035294eba39bafce76c119";
            foreach (KeyValuePair<BlueprintItem, string> one in new Dictionary<BlueprintItem, string> { { sword, CraftOps.CustomGuid(sword.AssetGuid, CraftOps.Enchantment("Enhancement1").AssetGuid) },
                { mail, CraftOps.CustomGuid(mail.AssetGuid, armorBonus) }, { shield, CraftOps.CustomGuid(shield.AssetGuid, shieldBonus) } })
            {
                BlueprintItem copy = ResourcesLibrary.TryGetBlueprint<BlueprintItem>(one.Value);
                ItemEntity source = bag.Add(one.Key.CreateEntity()), made = copy == null ? null : copy.CreateEntity();
                var row = new JObject { ["copy"] = one.Value, ["built"] = copy != null };
                rows[one.Key.name] = row;
                if (made != null)
                {
                    craft.Invoke(null, new object[] { made, source });
                    row["resultInBag"] = InBag(made);
                    row["sourceInBag"] = InBag(source);
                    row["enchantments"] = new JArray((made is ItemEntityShield held ? held.ArmorComponent.Enchantments.Concat(made.Enchantments) : made.Enchantments).Select(value => value.Blueprint.name + " " + value.Blueprint.AssetGuid));
                }
                Expect(made != null && InBag(made) && !InBag(source) && ((JArray)row["enchantments"]).Any(value => new[] { armorBonus, shieldBonus, "d42fc23b92c640846ac137dc26e000d4" }.Any(((string)value).EndsWith)), "the ordinary upgrade of " + one.Key.name + " failed: " + row);
                foreach (ItemEntity left in new[] { made, source }) if (left != null && InBag(left)) bag.Remove(left);
            }
            BlueprintItemEquipmentUsable[] scrolls = ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>().Where(value => value.Type == UsableItemType.Scroll && value.Ability != null && value.AssetGuid.Length == 32).ToArray();
            foreach (KeyValuePair<string, Func<BlueprintItemEquipmentUsable, bool>> want in new Dictionary<string, Func<BlueprintItemEquipmentUsable, bool>> {
                { "ownSpellScroll", value => value.Ability.name.IndexOf("BlackTentacles", StringComparison.Ordinal) >= 0 }, { "ordinarySpellScroll", value => value.Ability.name == "MagicMissile" } })
            {
                BlueprintItemEquipmentUsable scroll = scrolls.FirstOrDefault(want.Value);
                var row = new JObject { ["scroll"] = scroll?.name, ["spell"] = scroll?.Ability.name };
                rows[want.Key] = row;
                if (scroll == null) { findings.Add("no scroll for " + want.Key); continue; }
                string guid = (string)patcher.GetType().GetMethod("BuildCustomSpellItemGuid", CraftAny).Invoke(patcher, new object[] { scroll.AssetGuid, scroll.CasterLevel + 2, -1, null });
                var made = ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentUsable>(guid);
                row["copy"] = guid;
                row["casterLevels"] = made == null ? null : new JArray(scroll.CasterLevel, made.CasterLevel);
                var offered = (IEnumerable)CraftMain().GetMethod("FindItemBlueprintsForSpell", CraftAny).Invoke(null, new object[] { scroll.Ability, UsableItemType.Scroll });
                row["offeredByCraftingMod"] = offered == null ? 0 : offered.Cast<object>().Count();
                ItemEntity item = made == null ? null : made.CreateEntity();
                if (item != null) craft.Invoke(null, new object[] { item, null });
                int held = made == null ? 0 : bag.Count(made);
                row["made"] = held;
                Expect(held == 1 && ReferenceEquals(made.Ability, scroll.Ability) && made.CasterLevel == scroll.CasterLevel + 2, want.Key + " was not crafted: " + row);
                if (held > 0) bag.Remove(made, held);
            }
        }
    }
}
