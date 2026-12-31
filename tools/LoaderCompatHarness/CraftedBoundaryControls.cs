using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedForkRevisit": the chests of Hodag Lair that hold or held Moonlit Fork, visited again after the party took the
    /// spear and had it changed. "craftedTooltips": what the game's own tooltip says of a gun that carries all three internal
    /// marks and real qualities. "noCraftingMod": this mod alone, its named weapons at work and nothing of the crafting support.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> CraftedForkRevisit()
        {
            Game.Instance.IsPaused = true;
            Type campaign = Product("KingmakerGunslinger.Blueprints.ElvenBranchedSpearCampaignBlueprints");
            object moved = ((Array)campaign.GetProperty("RelocatedLootSources", CraftAny).GetValue(null, null)).Cast<object>().Single();
            BlueprintItemWeapon fork = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name.EndsWith("MoonlitFork", StringComparison.Ordinal) && value.AssetGuid.Length == 32);
            var chests = new Dictionary<string, BlueprintLoot> { { "present", ResourcesLibrary.TryGetBlueprint<BlueprintLoot>((string)campaign.GetMethod("ActiveTargetGuid", CraftAny).Invoke(null, new[] { Member(moved, "Kind") })) },
                { "former", ResourcesLibrary.TryGetBlueprint<BlueprintLoot>((string)Member(moved, "FormerGuid")) } };
            Record["fork"] = fork.AssetGuid;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            FieldInfo known = typeof(LootComponent.LootPersistentData).GetField("m_KnownItems", CraftAny);
            MethodInfo visit = typeof(LootComponent).GetMethod("OnDataSetted", CraftAny);
            Func<ItemsCollection, int> forks = value => value.OfType<ItemEntityWeapon>().Where(item => item.Blueprint.AssetGuid.StartsWith(fork.AssetGuid, StringComparison.Ordinal)).Sum(item => item.Count);
            // where the spear lay; what became of it; what the chest holds after the visit
            var cases = new[]
            {
                new { Name = "taken and upgraded", Chest = "present", Make = "upgrade", Back = false }, new { Name = "upgraded and put back", Chest = "present", Make = "upgrade", Back = true },
                new { Name = "taken from the former chest and upgraded", Chest = "former", Make = "upgrade", Back = false }, new { Name = "upgraded and put back into the former chest", Chest = "former", Make = "upgrade", Back = true },
                new { Name = "taken, upgraded and lost", Chest = "present", Make = "lost", Back = false }, new { Name = "taken and given a new look", Chest = "present", Make = "look", Back = false }
            };
            foreach (var test in cases)
            {
                if (test.Make == "look" && !HasConversions()) continue;
                var row = new JObject();
                Record[test.Name] = row;
                DroppedLoot view = Game.Instance.EntityCreator.SpawnEntityView(BlueprintRoot.Instance.Prefabs.DroppedLootBag, Game.Instance.Player.MainCharacter.Value.Position + new Vector3(1.5f, 0f, 1.5f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                yield return null;
                LootComponent chest = view.GetComponent<LootComponent>();
                BlueprintLoot table = chests[test.Chest];
                chest.LootTables = new[] { new BlueprintReference(table) };
                // The chest as the area made it: the former one from the days when the spear lay there.
                IEnumerable<LootEntry> entries = (table.Items ?? new LootEntry[0]).Where(value => value != null);
                if (test.Chest == "former") entries = entries.Concat(new[] { new LootEntry { Item = fork, Count = 1 } });
                var data = new LootComponent.LootPersistentData(entries.ToArray());
                var parts = (IList)typeof(MapObjectEntityData).GetField("m_ComponentsData", CraftAny).GetValue(view.Data);
                object part = parts.Cast<object>().Single(value => (string)value.GetType().GetField("ComponentTypeName", CraftAny).GetValue(value) == "LootComponent");
                part.GetType().GetField("Data", CraftAny).SetValue(part, data);
                typeof(MapObjectComponent).GetField("m_Data", CraftAny).SetValue(chest, data);
                row["forksAtFirst"] = forks(data.Loot);
                var spear = (ItemEntityWeapon)data.Loot.Transfer(data.Loot.Single(value => ReferenceEquals(value.Blueprint, fork)), bag);
                spear.Identify();
                ItemEntityWeapon made;
                if (test.Make == "look")
                {
                    var before = new HashSet<ItemEntity>(bag);
                    CraftCall("TransmuteItemAppearance", spear, Looks(spear.Blueprint).First(value => ModelOf(value).name != ModelOf(spear.Blueprint).name));
                    made = bag.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
                }
                else made = CraftNow(spear, CraftedCopy(fork));
                row["owned"] = forks(bag) - held.OfType<ItemEntityWeapon>().Count(value => value.Blueprint.AssetGuid.StartsWith(fork.AssetGuid, StringComparison.Ordinal));
                row["refusal"] = (string)Member(RecoveryView(fork), "Refusal");
                if (test.Back) bag.Transfer(made, data.Loot);
                if (test.Make == "lost") bag.Remove(made);
                var visits = new JArray();
                row["afterEachVisit"] = visits;
                for (int round = 0; round < 3; round++)
                {
                    visit.Invoke(chest, null);
                    var counts = (Dictionary<BlueprintItem, int>)known.GetValue(data);
                    counts.TryGetValue(fork, out int count);
                    visits.Add(new JObject { ["forks"] = forks(data.Loot), ["same"] = !test.Back || data.Loot.Contains(made), ["known"] = count, ["decision"] = (string)ProductStatic("KingmakerGunslinger.Acquisition.RelocatedLootReconciliationPatch", "LastOutcome") });
                }
                int expected = test.Back ? 1 : 0;
                Expect((int)row["forksAtFirst"] == 1 && (int)row["owned"] == 1 && ((string)row["refusal"] ?? "").StartsWith("Owned") && visits.All(value => (int)value["forks"] == expected && (bool)value["same"]), test.Name + ": the chest gives another Moonlit Fork or loses one: " + row);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                // This launch saves nothing, so the bag may stay where it is.
                yield return null;
            }
        }

        private static string TooltipText(ItemEntityWeapon item)
        {
            TooltipData data = UIUtilityItem.FillTooltipData(item, new TooltipData());
            string texts = string.Join("\n", data.Texts.OrderBy(value => value.Key.ToString(), StringComparer.Ordinal).Select(value => value.Key + "=" + value.Value).ToArray());
            return texts + "\n" + typeof(UIUtilityItem).GetMethod("FillEnchantmentDescription", CraftAny, null, new[] { typeof(ItemEntity), typeof(TooltipData) }, null).Invoke(null, new object[] { item, data });
        }

        private IEnumerator<object> CraftedTooltips()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            string[] real = { "Enhancement2", "Frost", "Anarchic" };
            BlueprintItemWeapon crafted = real.Aggregate(Firearm("Pistol"), CraftedCopy);
            var guns = new Dictionary<string, ItemEntityWeapon> { { "plain", new ItemEntityWeapon(Firearm("Pistol")) }, { "upgraded", new ItemEntityWeapon(crafted) } };
            ItemEntityWeapon source = Give(Firearm("Pistol"));
            ProductItems.BindBattered(source, main);
            LoadRound(source);
            Infuse(source, main, 8, 0);
            guns.Add("upgraded with every mark", CraftNow(source, crafted));
            if (HasConversions())
            {
                ItemEntityWeapon second = Give(crafted);
                ProductItems.BindBattered(second, main);
                LoadRound(second);
                Infuse(second, main, 8, 0);
                guns.Add("reforged with every mark", Reforge(second, ReforgeBase("Musket")));
            }
            foreach (KeyValuePair<string, ItemEntityWeapon> one in guns)
            {
                one.Value.Identify();
                string text = TooltipText(one.Value);
                BlueprintItemEnchantment[] own = one.Value.Enchantments.Select(value => value.Blueprint).Where(value => value.GetType().Assembly == Product(RecordType).Assembly || value.ComponentsArray.Any(part => part != null && part.GetType().Assembly == Product(RecordType).Assembly)).ToArray();
                var row = new JObject { ["marks"] = own.Length, ["marksShown"] = own.Count(value => !string.IsNullOrEmpty(value.Name) && text.Contains(value.Name) && !one.Value.Blueprint.Enchantments.Contains(value)), ["nulls"] = System.Text.RegularExpressions.Regex.Matches(text, "<null>").Count,
                    ["qualities"] = new JArray(real.Select(value => (object)(CraftOps.Enchantment(value).Name + ": " + text.Contains(CraftOps.Enchantment(value).Name))).ToArray()), ["text"] = text.Length > 1200 ? text.Substring(0, 1200) : text };
                Record[one.Key] = row;
                bool plain = one.Key == "plain";
                Expect((int)row["nulls"] == 0 && (int)row["marksShown"] == 0 && text.Length > 0 && (plain || ((JArray)row["qualities"]).All(value => ((string)value).EndsWith("True"))) && (!one.Key.EndsWith("mark") || (int)row["marks"] >= 3), one.Key + ": its tooltip shows " + row);
                if (InBag(one.Value)) Game.Instance.Player.Inventory.Remove(one.Value);
            }
            yield return null;
        }

        private IEnumerator<object> NoCraftingMod()
        {
            Game.Instance.IsPaused = true;
            var absent = new JObject();
            Record["craftingSupport"] = absent;
            object now = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsCompatibilityStatusRegistry").GetProperty("Current", CraftAny).GetValue(null, null);
            absent["state"] = Member(now, "Availability").ToString();
            absent["itemTypes"] = (int)Member(now, "ItemTypes");
            absent["loadedAssemblies"] = AppDomain.CurrentDomain.GetAssemblies().Count(value => value.GetName().Name.StartsWith("CraftMagicItems", StringComparison.Ordinal));
            absent["craftedBlueprints"] = ResourcesLibrary.LibraryObject.BlueprintsByAssetId.Keys.Count(value => value.Contains("#CraftMagicItems"));
            Expect((string)absent["state"] == "NotInstalled" && (int)absent["itemTypes"] == 0 && (int)absent["loadedAssemblies"] == 0 && (int)absent["craftedBlueprints"] == 0, "something of the crafting support is there without a crafting mod: " + absent);
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                BlueprintBuff[] forms = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(value => value.ComponentsArray.OfType<Kingmaker.UnitLogic.Buffs.Polymorph>().Any()).OrderBy(value => value.name, StringComparer.Ordinal).ToArray();
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                Expect(named.Length == 4, "expected four named weapon bonuses, found " + named.Length);
                foreach (HeldBonus bonus in named)
                {
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                    bonus.Key += "_inForms";
                    foreach (object w in ThroughForms(bonus, forms, false, from, to)) yield return w;
                }
                copyOf = weapon => weapon;
                foreach (object w in CraftedCleave(from, to)) yield return w;
            }
            finally
            {
                copyOf = null;
                Restore(silenced);
            }
        }
    }
}
