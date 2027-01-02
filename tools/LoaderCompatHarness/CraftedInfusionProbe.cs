using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedPaidInfusion": a level 12 Gun Chemist pays for every infusion with the product's own reload, for each firearm
    /// and cartridge, plain and with a discovery and a ring behind it. Each gun then goes through one of the crafting mod's
    /// operations and is fired beside a gun that went through none.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BombRing = "a4aa862b9e7771d4fae3402aa905ae3b";

        /// <summary>Everything about a paid layer that must be the same on the new item.</summary>
        private static JObject Layer(ItemEntityWeapon item)
        {
            JObject proof = ItemProof(item);
            return new JObject { ["status"] = proof["layerStatus"], ["record"] = proof["record"], ["schema"] = proof["schema"], ["deadline"] = proof["deadlineTicks"], ["nativeDeadlines"] = proof["nativeDeadlines"],
                ["load"] = LoadedWith(item), ["rounds"] = proof["loadedRounds"], ["condition"] = proof["condition"], ["tokens"] = new JArray(Tokens(item)) };
        }

        private ItemEntityWeapon PaidGun(UnitEntityData chemist, string kind, string cartridge, bool rider, BlueprintAbilityResource pool, IDictionary toggles, JObject row, BlueprintItemWeapon model = null, bool refill = true)
        {
            // One infused shot in a round: the next gun is for the next round.
            Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(6.5));
            if (refill) chemist.Descriptor.Resources.Restore(pool);
            ItemEntityWeapon gun = Equip(chemist, model ?? Firearm(kind));
            SetState(gun, EmptyNormal());
            foreach (DictionaryEntry one in toggles) Owned(chemist, (BlueprintActivatableAbility)one.Value).IsOn = rider && Convert.ToInt32(one.Key) == 5;
            foreach (string use in new[] { "UseFlare", "UseDragonsBreath" })
                Activatable(chemist, (BlueprintActivatableAbility)Member(Cartridges(), use)).IsOn = cartridge == use.Substring(3);
            Toggle(chemist).IsOn = true;
            int uses = Uses(chemist);
            JObject load = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            Toggle(chemist).IsOn = false;
            row["load"] = load;
            row["usesPaid"] = uses - Uses(chemist);
            row["uses"] = new JArray(uses, Uses(chemist));
            chemist.Body.PrimaryHand.RemoveItem();
            if (InBag(gun)) Game.Instance.Player.Inventory.Remove(gun);
            Expect((int)row["usesPaid"] >= 1 && Infusion(gun) != null && LoadedWith(gun) != "empty", "the Gun Chemist did not pay for an infused " + cartridge + " round in the " + kind + ": " + row);
            return gun;
        }

        /// <summary>One operation of the crafting mod on a gun, by its own button or its own window.</summary>
        private IEnumerable<object> Through(string route, UnitEntityData crafter, ItemEntityWeapon gun, JObject row, Action<ItemEntityWeapon> done)
        {
            ItemsCollection bag = Game.Instance.Player.Inventory;
            if (route == "untouched") { done(gun); yield break; }
            bag.Add(gun);
            gun.Identify();
            if (route == "at once" || route == "by work")
            {
                BlueprintItemWeapon copy = CraftedCopy(gun.Blueprint, "Enhancement1");
                Setting("CraftingTakesNoTime", route == "at once");
                foreach (object w in PressCraft(row, crafter, CraftData("KMGMagicFirearms"), null, copy, gun)) yield return w;
                Setting("CraftingTakesNoTime", false);
                // One short rest: the infusion has to outlive the work.
                if (route == "by work") Work(crafter);
                ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => ReferenceEquals(value.Blueprint, copy));
                if (made != null) bag.Remove(made);
                Expect(made != null && !InBag(gun), route + ": the infused gun was not upgraded: " + row);
                done(made);
                yield break;
            }
            var order = new Order();
            string into = route == "new look" ? null : gun.Blueprint.Type == Firearm("Pistol").Type ? "Musket" : gun.Blueprint.Type == Firearm("Musket").Type ? "Blunderbuss" : "Blunderbuss";
            foreach (object w in InWindow(row, gun, into, true, order)) yield return w;
            if (order.Made != null) bag.Remove(order.Made);
            Expect(order.Made != null && !InBag(gun), route + ": the infused gun got no result: " + row);
            done(order.Made);
        }

        /// <summary>Dragon's Breath is a cone, not an attack. Fixed dice, so the crafted gun and the untouched one roll the same.</summary>
        private static void FireCone(UnitEntityData shooter, UnitEntityData target, JObject shots, string label)
        {
            ItemEntityWeapon weapon = shooter.Body.PrimaryHand.MaybeWeapon;
            var row = new JObject { ["item"] = ItemProof(weapon) };
            shots[label] = row;
            row["refusal"] = (string)Product(ResolutionRuntimeType).GetMethod("DragonsBreathOrderRefusal", Any).Invoke(null, new object[] { shooter.Descriptor });
            long live = Counter(GunChemistRuntimeType, "LiveDischarges"), cones = Counter(ResolutionRuntimeType, "DragonsBreathCones");
            int damage = target.Descriptor.Damage;
            UnityEngine.Random.InitState(SeedD6Pair(3, 5));
            try { Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null, new object[] { shooter, target.Position }); }
            catch (TargetInvocationException exception) { row["error"] = (exception.InnerException ?? exception).Message; }
            row["targetDamage"] = target.Descriptor.Damage - damage;
            row["deliveriesDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathCones") - cones;
            row["liveDischargesDelta"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["lastDelivery"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
            row["itemAfter"] = ItemProof(weapon);
        }

        private IEnumerator<object> CraftedPaidInfusion()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue += 200 - arcana.ModifiedValue;
            bool instantBefore = (bool)Member(CraftSettings(), "CraftingTakesNoTime"), freeBefore = (bool)Member(CraftSettings(), "CraftingCostsNoGold");
            Setting("CraftingCostsNoGold", false);
            var ammunition = new AmmunitionScope();
            ammunition.Exactly(80, 80, 0);
            UnitEntityData chemist = SpawnFriendly("CraftedChemist", from), mark = null, dodger = null;
            // The same die for every save, and a mark that fails them: a lucky save is no difference between two guns.
            var saves = new CartridgeSaves();
            Kingmaker.PubSubSystem.EventBus.Subscribe(saves);
            try
            {
                object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
                var pool = (BlueprintAbilityResource)Member(set, "Resource");
                var toggles = (IDictionary)Member(set, "ConversionToggles");
                chemist.Descriptor.Stats.Intelligence.BaseValue = 20;
                chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ChemistArchetype(), 12);
                foreach (BlueprintFeature feature in ((IDictionary)Member(set, "ConversionFeatures")).Values) chemist.Descriptor.AddFact(feature);
                chemist.IsBrainActive = false;
                chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
                observer.Shooters.Add(chemist);
                mark = Dummy(chemist, from + (to - from).normalized * 4f);
                dodger = Dummy(chemist, from + (to - from).normalized * 6f);
                foreach (ModifiableValue save in new ModifiableValue[] { mark.Stats.SaveFortitude, mark.Stats.SaveReflex, mark.Stats.SaveWill })
                    save.AddModifier(-100, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                saves.Tracked.Add(mark);
                saves.Tracked.Add(dodger);
                dodger.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                yield return Until("the Gun Chemist", () => chemist.IsInState && mark.IsInState && dodger.IsInState, 10);
                CraftFixture supplies = Crafting();
                bag.Add(supplies.Flare, 60);
                bag.Add(supplies.Dragon, 60);
                BlueprintItemEquipmentRing ring = ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentRing>(BombRing);
                Expect(ring != null, "the ring that adds bomb damage was not found");

                var kinds = new[]
                {
                    new { Kind = "Pistol", Cartridge = "Lead", Rider = false, Ring = false }, new { Kind = "Pistol", Cartridge = "Flare", Rider = false, Ring = false },
                    new { Kind = "Musket", Cartridge = "Flare", Rider = true, Ring = false }, new { Kind = "Musket", Cartridge = "Lead", Rider = true, Ring = true },
                    new { Kind = "Blunderbuss", Cartridge = "Flare", Rider = false, Ring = true }, new { Kind = "Blunderbuss", Cartridge = "DragonsBreath", Rider = true, Ring = true }
                };
                string[] routes = HasConversions() ? new[] { "untouched", "at once", "by work", "new look", "reforged" } : new[] { "untouched", "at once", "by work" };
                foreach (var kind in kinds)
                {
                    string name = kind.Kind + " " + kind.Cartridge + (kind.Rider ? " with Blinding Bomb" : "") + (kind.Ring ? " with the ring" : "");
                    var rows = new JObject();
                    Record[name] = rows;
                    string untouched = null;
                    foreach (string route in routes)
                    {
                        // Dragon's Breath fits a blunderbuss only, so a blunderbuss with it has nothing to be reforged into.
                        if (route == "reforged" && kind.Kind == "Blunderbuss") continue;
                        // Only pistols come in more than one look.
                        if (route == "new look" && kind.Kind != "Pistol") continue;
                        var row = new JObject();
                        rows[route] = row;
                        Game.Instance.IsPaused = true;
                        if (kind.Ring && !chemist.Body.Ring1.HasItem) chemist.Body.Ring1.InsertItem(ring.CreateEntity());
                        if (!kind.Ring && chemist.Body.Ring1.HasItem) chemist.Body.Ring1.RemoveItem();
                        ItemEntityWeapon gun = PaidGun(chemist, kind.Kind, kind.Cartridge, kind.Rider, pool, toggles, row), made = null;
                        if (chemist.Body.Ring1.HasItem) chemist.Body.Ring1.RemoveItem();
                        JObject before = Layer(gun);
                        foreach (object w in Through(route, main, gun, row, value => made = value)) yield return w;
                        if (made == null) continue;
                        row["layerBefore"] = before;
                        row["layerAfter"] = Layer(made);
                        Expect(JToken.DeepEquals(before, row["layerAfter"]) && ((string)before["schema"] == "3") == kind.Ring, name + ", " + route + ": the paid infusion changed: " + row);
                        // The hit is compared with the untouched gun; a miss and a misfire once for every route.
                        foreach (string shot in kind.Rider ? new[] { "hit" } : new[] { "hit", "miss", "misfire" })
                        {
                            if (shot != "hit")
                            {
                                if (chemist.Body.PrimaryHand.HasItem) chemist.Body.PrimaryHand.RemoveItem();
                                foreach (ItemEntityWeapon left in bag.OfType<ItemEntityWeapon>().Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                                gun = PaidGun(chemist, kind.Kind, kind.Cartridge, kind.Rider, pool, toggles, new JObject());
                                foreach (object w in Through(route, main, gun, new JObject(), value => made = value)) yield return w;
                                if (made == null) continue;
                            }
                            if (chemist.Body.PrimaryHand.HasItem) chemist.Body.PrimaryHand.RemoveItem();
                            chemist.Body.PrimaryHand.InsertItem(made);
                            UnitEntityData target = shot == "miss" ? dodger : mark;
                            Fight(chemist, target);
                            Game.Instance.IsPaused = false;
                            bool cone = kind.Cartridge == "DragonsBreath";
                            if (cone) { foreach (object w in Frames(6)) yield return w; FireCone(chemist, target, row, shot); yield return GameSeconds(2.0); }
                            else foreach (object w in FireHeld(chemist, target, row, shot, shot == "misfire" ? 1 : 10)) yield return w;
                            Game.Instance.IsPaused = true;
                            string rider = Conditions(target);
                            foreach (UnitEntityData one in new[] { chemist, target }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                            Game.Instance.Player.UpdateIsInCombat();
                            foreach (var buff in target.Descriptor.Buffs.RawFacts.ToArray()) target.Descriptor.RemoveFact(buff);
                            JToken fired = row[shot];
                            string delivery = (string)fired["lastDelivery"] ?? "";
                            var gear = System.Text.RegularExpressions.Regex.Match(delivery, ";gear=(\\d+)");
                            string outcome = "discharges " + fired["liveDischargesDelta"] + ", deliveries " + fired["deliveriesDelta"] + ", hurt " + ((int)fired["targetDamage"] > 0) + ", rounds " + fired["itemAfter"]["loadedRounds"] +
                                ", condition " + fired["itemAfter"]["condition"] + ", layer " + fired["itemAfter"]["layerStatus"] + ", effect " + rider + (cone ? ", refused " + ((string)fired["refusal"] != null) + ", " + delivery : shot == "hit" ? ", gear " + gear.Groups[1].Value : "");
                            rows[route + " " + shot] = outcome;
                            Expect((long)fired["liveDischargesDelta"] == 1 && (!cone || (string)fired["refusal"] == null && delivery.Contains("infused=True")) && (int)fired["itemAfter"]["loadedRounds"] == 0 && (string)fired["itemAfter"]["layerStatus"] == "Absent" && (shot != "misfire" || (string)fired["itemAfter"]["condition"] == "Broken"),
                                name + ", " + route + ", " + shot + ": the round and its infusion were not spent once: " + outcome);
                            if (route == "untouched") { if (shot == "hit") untouched = outcome; }
                            // A reforged gun keeps its record; the new gun's own shot may scatter, so only its spending is compared.
                            else if (route != "reforged") Expect(outcome == (string)rows["untouched " + shot], name + ", " + route + ", " + shot + ": " + outcome + "; the untouched gun: " + rows["untouched " + shot]);
                        }
                        if (chemist.Body.PrimaryHand.HasItem) chemist.Body.PrimaryHand.RemoveItem();
                        foreach (ItemEntityWeapon left in bag.OfType<ItemEntityWeapon>().Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                    }
                }

                // A record as versions before 0.0.215 wrote it.
                {
                    var row = new JObject();
                    Record["older record"] = row;
                    var gun = new ItemEntityWeapon(Firearm("Pistol"));
                    LoadRound(gun);
                    Infuse(gun, chemist, 8, 0);
                    object now = Infusion(gun);
                    Type type = Product(RecordType);
                    object old = type.GetConstructors(CraftAny).Single(value => value.GetParameters().Length == 12).Invoke(new[] { 1, Member(now, "CreatorId"), Member(now, "AlchemistLevel"), Member(now, "IntelligenceModifier"), Member(now, "Dice"), Member(now, "SaveDc"),
                        Member(now, "ModifierCode"), Member(now, "RiderFlags"), Member(now, "AppliedSeconds"), Member(now, "MinimumEndSeconds"), Member(now, "ExpirySeconds"), null });
                    var older = new ItemEntityWeapon(Firearm("Pistol"));
                    LoadRound(older);
                    InfusionCarrier().GetType().GetMethod("Attach", CraftAny).Invoke(InfusionCarrier(), new[] { older, old, chemist });
                    JObject before = Layer(older);
                    ItemEntityWeapon made = null;
                    foreach (object w in Through("at once", main, older, row, value => made = value)) yield return w;
                    row["before"] = before;
                    row["after"] = made == null ? null : Layer(made);
                    Expect((string)before["schema"] == "1" && (string)before["status"] == "Present" && JToken.DeepEquals(before, row["after"]), "a record of an older version changed: " + row);
                }

                // Time runs out before the work starts, and while it is being done.
                foreach (string when in new[] { "before the upgrade", "during the work" })
                {
                    var row = new JObject();
                    Record["expired " + when] = row;
                    ItemEntityWeapon gun = PaidGun(chemist, "Pistol", "Flare", false, pool, toggles, row);
                    bag.Add(gun);
                    BlueprintItemWeapon copy = CraftedCopy(gun.Blueprint, "Enhancement1");
                    long left = (long)ItemProof(gun)["remainingSeconds"];
                    row["remainingSeconds"] = left;
                    if (when == "during the work")
                    {
                        Setting("CraftingTakesNoTime", false);
                        foreach (object w in PressCraft(row, main, CraftData("KMGMagicFirearms"), null, copy, gun)) yield return w;
                        for (int rest = 0; rest < 4 && !bag.OfType<ItemEntityWeapon>().Any(value => ReferenceEquals(value.Blueprint, copy)); rest++) RestDays(main, 2);
                    }
                    else
                    {
                        Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(left + 1));
                        Setting("CraftingTakesNoTime", true);
                        foreach (object w in PressCraft(row, main, CraftData("KMGMagicFirearms"), null, copy, gun)) yield return w;
                        Setting("CraftingTakesNoTime", false);
                    }
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => ReferenceEquals(value.Blueprint, copy));
                    row["after"] = made == null ? null : Layer(made);
                    Expect(made != null && !InBag(gun) && (string)row["after"]["status"] == "Absent" && (string)row["after"]["load"] == "FlareCartridge" && (int)row["after"]["rounds"] == 1, "expired " + when + ": the round or its deadline was wrong: " + row);
                    if (made != null) bag.Remove(made);
                }

                // No recipe, no resale and no stock for what only a Gun Chemist makes.
                var closed = new JObject();
                Record["cartridge economy"] = closed;
                object[] recipes = ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().Where(value => value.GetType().GetProperty("Recipes", CraftAny) != null || value.GetType().GetField("Recipes", CraftAny) != null)
                    .SelectMany(value => ((IEnumerable)Member(value, "Recipes") ?? new object[0]).Cast<object>()).ToArray();
                foreach (BlueprintItem item in new[] { supplies.Flare, supplies.Dragon })
                    closed[item.name] = new JObject { ["recipes"] = recipes.Count(value => ReferenceEquals(Member(value, "ResultItem"), item)), ["bases"] = ((Array)CraftMain().GetField("ItemCraftingData", CraftAny).GetValue(null)).Cast<object>().Count(value => ((IEnumerable)Member(value, "NewItemBaseIDs") ?? new object[0]).Cast<object>().Any(one => ReferenceEquals(one, item))),
                        ["sellPrice"] = Game.Instance.Vendor.GetItemSellPrice(item.CreateEntity()) };
                Expect(closed.Properties().All(value => (int)value.Value["recipes"] == 0 && (int)value.Value["bases"] == 0 && (long)value.Value["sellPrice"] <= 1), "a Gun Chemist's cartridges entered the crafting mod's lists or a merchant's purse: " + closed);
            }
            finally
            {
                Setting("CraftingTakesNoTime", instantBefore);
                Setting("CraftingCostsNoGold", freeBefore);
                arcana.BaseValue = skill;
                Kingmaker.PubSubSystem.EventBus.Unsubscribe(saves);
                observer.Shooters.Remove(chemist);
                EmptyHands(chemist);
                if (chemist.Body.Ring1.HasItem) chemist.Body.Ring1.RemoveItem();
                TakeAway(new[] { chemist, mark, dodger }.Where(value => value != null).ToArray());
                IList projects = Projects(main, out object timer);
                foreach (object project in projects.Cast<object>().ToArray()) projects.Remove(project);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                ammunition.Dispose();
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
                Restore(silenced);
            }
        }
    }
}
