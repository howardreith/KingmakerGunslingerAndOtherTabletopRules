using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedNamedGuns": a named weapon becomes a firearm in the Supplement's own window, keeps its ability and its history
    /// and works as that firearm; nothing becomes a named weapon. "craftedIdentities": real identities of such weapons and
    /// damaged ones, with what this mod says about each and whether the ability is really on the wielder.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>From the crafting mod's ArmsArmorRecipes.json.</summary>
        private const string Impact = "d8e1ebc1062d8cc42abff78783856b0d#CraftMagicItems(Component[0]=CraftMagicItems.WeaponSizeChange#CraftMagicItems,Component[0].SizeCategoryChange=1,nameId=craftMagicItems-enchantment-impact-name,descriptionId=craftMagicItems-enchantment-impact-description)";

        private static int OwnedCopies(BlueprintItemWeapon named) => ((ICollection)Member(RecoveryView(named), "OwnedCopies")).Count;

        private static AddFactToEquipmentWielder GrantOf(BlueprintItemWeapon named) => named.ComponentsArray.OfType<AddFactToEquipmentWielder>().SingleOrDefault();

        private IEnumerator<object> CraftedNamedGuns()
        {
            Game.Instance.IsPaused = true;
            Expect(HasConversions(), "this crafting mod changes no types");
            ItemsCollection bag = Game.Instance.Player.Inventory;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var held = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            var ammunition = new AmmunitionScope();
            try
            {
                HeldBonus bonus = NamedWeaponBonuses().First(value => !value.OneHanded && GrantOf(value.Weapon) != null);
                BlueprintItemWeapon named = bonus.Weapon;
                foreach (string into in new[] { "Pistol", "Musket", "Blunderbuss" })
                {
                    string key = named.Name + " into " + into;
                    var row = new JObject();
                    Record[key] = row;
                    // The named weapon itself, and one that was upgraded before.
                    ItemEntityWeapon source = Give(into == "Pistol" ? named : CraftedCopy(named));
                    BlueprintItemWeapon target = ReforgeBase(into);
                    int owned = OwnedCopies(named);
                    var order = new Order();
                    foreach (object w in InWindow(row, source, into, true, order)) yield return w;
                    row["price"] = target.Cost;
                    row["buttons"] = new JArray(order.Buttons);
                    Expect(order.Made != null && !InBag(source) && order.Paid == target.Cost && target.Cost > 0, key + " was not made once for its price: " + row);
                    if (order.Made == null) continue;
                    ItemEntityWeapon gun = order.Made;
                    BlueprintItemWeapon made = gun.Blueprint;
                    Expect(order.Labels.Any(value => value.Contains("Keeps: the ability of " + named.Name)), key + ": the preview does not name the ability: " + row);
                    row["name"] = made.Name;
                    row["description"] = made.Description;
                    row["gun"] = Held(gun);
                    Expect(made.Type == target.Type && made.Name == named.Name && made.Description.StartsWith("Reforged from " + named.Name, StringComparison.Ordinal) && Fixed(made).SequenceEqual(Fixed(source.Blueprint)),
                        key + ": the wrong gun, name, history or enchantments: " + row);
                    Expect(Tokens(gun).Length == 0 && (string)row["gun"]["load"] == "empty" && (string)row["gun"]["condition"] == "Normal" && (string)row["gun"]["owner"] == null && Infusion(gun) == null, key + ": the new gun is not empty, sound and nobody's: " + row);
                    // Campaign recovery: the gun stands for the named weapon.
                    object view = RecoveryView(named);
                    row["recovery"] = new JObject { ["ownedBefore"] = owned, ["ownedAfter"] = ((ICollection)Member(view, "OwnedCopies")).Count, ["refusal"] = (string)Member(view, "Refusal") };
                    bag.Remove(gun);
                    row["recovery"]["withoutIt"] = OwnedCopies(named);
                    bag.Add(gun);
                    Expect((int)row["recovery"]["ownedAfter"] == owned && owned > 0 && (int)row["recovery"]["withoutIt"] < owned && ((string)row["recovery"]["refusal"] ?? "").StartsWith("Owned", StringComparison.Ordinal) && ((string)row["recovery"]["refusal"]).Contains(made.AssetGuid), key + ": the gun does not count as the named weapon: " + row["recovery"]);

                    // Its ability, with the weapon in the hand, put away, in the other set and taken up again.
                    copyKind = into + ": ";
                    copyOf = weapon => made;
                    entityOf = weapon => gun;
                    foreach (object w in CraftedStat(bonus, from, to)) yield return w;
                    copyKind = "";
                    copyOf = null;
                    entityOf = null;

                    // And as a gun: a Gunslinger loads it with one powder and one ball and fires that round.
                    UnitEntityData shooter = SpawnFriendly("NamedGun_" + into, from);
                    shooter.Descriptor.Stats.Dexterity.BaseValue = 18;
                    Level(shooter, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
                    shooter.IsBrainActive = false;
                    UnitEntityData mark = SpawnHostile(shooter, Vector3.Lerp(from, to, 0.35f));
                    mark.IsBrainActive = false;
                    observer.Shooters.Add(shooter);
                    yield return Until("the shooter", () => shooter.IsInState && mark.IsInState, 10);
                    mark.Stats.HitPoints.BaseValue = 100000;
                    if (InBag(gun)) bag.Remove(gun);
                    EmptyHands(shooter);
                    shooter.Body.PrimaryHand.InsertItem(gun);
                    foreach (object w in Frames(2)) yield return w;
                    row["abilityOnTheShooter"] = shooter.Descriptor.HasFact(GrantOf(named).Fact);
                    ammunition.Exactly(3, 3, 0);
                    foreach (object w in UseOnSelf(shooter, "ReloadTestMusketAbility", row)) yield return w;
                    row["loaded"] = new JArray((int?)FullState(gun)["loadedRounds"] ?? 0, ammunition.Counts());
                    Expect((int)row["loaded"][0] == 1 && (int)row["loaded"][1]["blackPowder"] == 2 && (int)row["loaded"][1]["leadBalls"] == 2, key + ": the gun was not loaded for one powder and one ball: " + row["loaded"]);
                    Fight(shooter, mark);
                    Game.Instance.IsPaused = false;
                    foreach (object w in FireHeld(shooter, mark, row, "shot", 12)) yield return w;
                    Game.Instance.IsPaused = true;
                    Expect((bool)row["abilityOnTheShooter"] && ((int?)FullState(gun)["loadedRounds"] ?? 0) == 0 && (int)row["shot"]["targetDamage"] > 0, key + ": the gun did not fire its round: " + row["shot"]);
                    foreach (UnitEntityData one in new[] { shooter, mark }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                    EmptyHands(shooter);
                    if (InBag(gun)) bag.Remove(gun);
                    observer.Shooters.Remove(shooter);
                    TakeAway(shooter, mark);
                    Game.Instance.Player.UpdateIsInCombat();
                    yield return null;
                }

                // The other way round nothing may become a named weapon or a gun that is not for sale, whatever calls the method.
                var refused = new JObject();
                Record["into a named weapon"] = refused;
                BlueprintItemWeapon rifle = (BlueprintItemWeapon)Member(Member(ProductStatic(Bootstrap, "ProductionFirearms"), "AdvancedRifle"), "Item");
                foreach (KeyValuePair<string, BlueprintItemWeapon> one in new Dictionary<string, BlueprintItemWeapon> { { "longsword", CraftedCopy(ReforgeBase("Longsword"), "Enhancement1") }, { "pistol", CraftedCopy(Firearm("Pistol"), "Enhancement1") }, { "another named weapon", SunderNodachi() } })
                    foreach (BlueprintItemWeapon target in new[] { named, rifle })
                    {
                        string key = one.Key + " into " + target.Name;
                        ItemEntityWeapon source = Give(one.Value);
                        string why = (string)Product(BridgeType).GetMethod("ReforgeRefusal", CraftAny).Invoke(null, new object[] { source, target });
                        Books before = Books.Read(main, source);
                        CraftCall("ReforgeItem", source, target, new List<BlueprintItemEnchantment>(source.Blueprint.Enchantments), target.Cost);
                        string[] different = before.Differences(Books.Read(main, source));
                        refused[key] = new JObject { ["refusal"] = why, ["different"] = new JArray(different) };
                        Expect(why != null && different.Length == 0 && InBag(source), key + " was not refused without a change: " + refused[key]);
                        bag.Remove(source);
                    }
            }
            finally
            {
                copyKind = "";
                copyOf = null;
                entityOf = null;
                ammunition.Dispose();
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
                Restore(silenced);
            }
        }

        private IEnumerator<object> CraftedIdentities()
        {
            Game.Instance.IsPaused = true;
            Expect(HasConversions(), "this crafting mod changes no types");
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            UnitEntityData unit = SpawnFriendly("Identities", Near(2f, 0f));
            unit.IsBrainActive = false;
            yield return Until("the wielder", () => unit.IsInState, 10);
            try
            {
                BlueprintItemWeapon[] granting = NamedWeaponBonuses().Select(value => value.Weapon).Where(value => GrantOf(value) != null).ToArray();
                Expect(granting.Length == 2, "two named weapons should grant their ability through the item, found " + granting.Length);
                foreach (BlueprintItemWeapon named in granting)
                {
                    var rows = new JObject();
                    Record[named.Name] = rows;
                    AddFactToEquipmentWielder grant = GrantOf(named);
                    string definition = Definition(named);
                    BlueprintItemWeapon other = granting.Single(value => value != named), plain = ReforgeBase("Longsword");

                    // Made by the crafting mod itself.
                    ItemEntityWeapon source = Give(CraftedCopy(named));
                    var before = new HashSet<ItemEntity>(bag);
                    CraftCall("ReforgeItem", source, plain, new List<BlueprintItemEnchantment>(source.Blueprint.Enchantments), plain.Cost);
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
                    string real = made.Blueprint.AssetGuid, nested = CraftedCopy(made.Blueprint).AssetGuid;
                    bag.Remove(made);
                    string key = ",descriptionId=KMG.CraftMagicItems.Reforged." + named.AssetGuid;
                    Expect(real.Contains(key) && nested.Contains(key), "the reforged weapon's identity does not name " + named.Name + ": " + real);
                    string first = named.Enchantments.First(value => real.Contains(value.AssetGuid)).AssetGuid;
                    string ring = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipmentRing>().Where(value => value.AssetGuid.Length == 32).OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First().AssetGuid;
                    var good = new Dictionary<string, string> { { "upgraded", source.Blueprint.AssetGuid }, { "reforged", real }, { "reforged and upgraded", nested },
                        // Impact as the crafting mod ships it: one of its fields has no name.
                        { "upgraded with Impact", CraftOps.CustomGuid(source.Blueprint.AssetGuid, Impact) }, { "reforged, with Impact", CraftOps.CustomGuid(made.Blueprint.AssetGuid, Impact) } };
                    var bad = new Dictionary<string, string>
                    {
                        { "number too large", real.Replace(key, ",CL=99999999999999" + key) }, { "number that is none", real.Replace(key, ",CL=1x" + key) }, { "too large in a nested one", nested.Replace(key, ",SL=99999999999999" + key) },
                        { "price that is none", real.Replace(",name=", ",priceAdjust=--5,name=") }, { "unknown material", real.Replace(",name=", ",material=Gold,name=") },
                        { "enchantment that is no identity", real.Replace(first, new string('z', 32)) }, { "enchantment cut short", real.Replace(first, first.Substring(0, 20)) }, { "open enchantment", real.Replace(first, first + "#CraftMagicItems(") },
                        { "another named root", other.AssetGuid + real.Substring(32) }, { "a ring as root", ring + real.Substring(32) }, { "no root", real.Substring(32) },
                        { "no end", real.Substring(0, real.Length - 1) }, { "key cut short", real.Substring(0, real.Length - 9) + ")" }, { "key twice", real.Replace(key, key + key) }, { "key of no weapon", real.Replace(named.AssetGuid, new string('0', 32)) },
                        { "key typed as a name", plain.AssetGuid + "#CraftMagicItems(enchantments=(" + CraftOps.Enchantment("Frost").AssetGuid + "),name=" + key + ")\u2714)" }
                    };
                    // The crafting mod's own pattern practically never ends on these, with or without this mod, so the game would stop.
                    // Only this mod's reading is asked.
                    var endless = new HashSet<string> { "number that is none", "price that is none", "unknown material", "open enchantment", "no end", "key twice" };
                    Expect(endless.All(bad.ContainsKey), "the list of unreadable identities does not fit");
                    bag.Remove(source);
                    int owned = OwnedCopies(named);
                    // The report may name one item more than once; the original in the same place says how often.
                    ItemEntityWeapon original = Give(named);
                    int each = OwnedCopies(named) - owned;
                    bag.Remove(original);
                    rows["linesForTheOriginal"] = each;
                    Expect(each > 0 && OwnedCopies(named) == owned, named.Name + " itself is not counted: " + each);
                    // What this mod does with one item while it is owned and worn.
                    Func<BlueprintItemEquipment, JObject> worn = piece =>
                    {
                        ItemEntity item = bag.Add(piece.CreateEntity());
                        item.Identify();
                        var seen = new JObject { ["ancestor"] = AncestorOf(item), ["countedAsOwned"] = OwnedCopies(named) - owned, ["grantsOnTheItem"] = piece.ComponentsArray.OfType<AddFactToEquipmentWielder>().Count(value => ReferenceEquals(value.Fact, grant.Fact)) };
                        bag.Remove(item);
                        EmptyHands(unit);
                        ItemSlot slot = item is ItemEntityWeapon ? (ItemSlot)unit.Body.PrimaryHand : unit.Body.Ring1;
                        slot.InsertItem(item);
                        seen["worn"] = ReferenceEquals(slot.MaybeItem, item);
                        seen["abilityOnTheWielder"] = unit.Descriptor.HasFact(grant.Fact);
                        slot.RemoveItem();
                        if (InBag(item)) bag.Remove(item);
                        return seen;
                    };
                    // The crafting mod builds no item from most of the damaged identities. This is the item it would hand to this mod
                    // if it did: a plain longsword with that identity, given to this mod's own step for built items.
                    Func<string, BlueprintItemWeapon> stand = identity =>
                    {
                        BlueprintItemWeapon sword = UnityEngine.Object.Instantiate(plain);
                        typeof(BlueprintScriptableObject).GetField("m_AssetGuid", CraftAny).SetValue(sword, identity);
                        Product(ConversionGuardType).GetMethod("RestoreNamedAbility", CraftAny).Invoke(null, new object[] { sword, identity });
                        return sword;
                    };
                    JObject control = worn(stand(real));
                    rows["control: a longsword with the real identity"] = control;
                    Expect((string)control["ancestor"] == named.Name && (int)control["countedAsOwned"] == each && (int)control["grantsOnTheItem"] == 1 && (bool)control["worn"] && (bool)control["abilityOnTheWielder"], named.Name + ": the substitute for built items does not work: " + control);
                    foreach (KeyValuePair<string, string> one in good.Concat(bad))
                    {
                        bool valid = good.ContainsKey(one.Key);
                        var row = new JObject { ["identity"] = one.Value };
                        rows[one.Key] = row;
                        BlueprintScriptableObject built = null;
                        // Twice: a first failure must not leave half an item behind for the second reading.
                        row["askedOfTheCraftingMod"] = !endless.Contains(one.Key);
                        for (int time = 0; time < 2 && !endless.Contains(one.Key); time++)
                            try { built = ResourcesLibrary.TryGetBlueprint(one.Value); }
                            catch (Exception exception) { row["error" + time] = exception.GetType().Name + ": " + exception.Message; }
                        var weapon = built as BlueprintItemWeapon;
                        row["built"] = built == null ? null : built.GetType().Name + " " + built.AssetGuid;
                        // For a reforged weapon the identity alone is asked, as when it is built; for an item also what it came from.
                        row["reforgedFrom"] = ((BlueprintItemWeapon)Product(BridgeType).GetMethod("ReforgedFrom", CraftAny).Invoke(null, new object[] { one.Value }))?.Name;
                        var piece = built as BlueprintItemEquipment;
                        row["wornItem"] = piece != null ? "the crafting mod's" : "a longsword with this identity, made for this test";
                        JObject seen = worn(piece ?? stand(one.Value));
                        row.Merge(seen);
                        int granted = (int)seen["grantsOnTheItem"], counted = (int)seen["countedAsOwned"];
                        bool fact = (bool)seen["abilityOnTheWielder"];
                        string ancestor = (string)seen["ancestor"];
                        Expect((bool)seen["worn"], named.Name + ", " + one.Key + " was not worn: " + row);
                        if (valid) Expect(weapon != null && ancestor == named.Name && (string)row["reforgedFrom"] == (one.Key.StartsWith("upgraded", StringComparison.Ordinal) ? null : named.Name) && granted == 1 && fact && counted == each, named.Name + ", " + one.Key + ": " + row);
                        // A ring is never a weapon, so its identity may be read; it gets nothing from that.
                        else Expect(ancestor == null && granted == 0 && !fact && counted == 0 && ((string)row["reforgedFrom"] == null || one.Key == "a ring as root" && weapon == null), named.Name + ", " + one.Key + " was taken for the named weapon: " + row);
                    }
                    Expect(definition == Definition(named) && ResourcesLibrary.TryGetBlueprint(real) is BlueprintItemWeapon, named.Name + " or its real copy changed with the damaged identities");
                }
            }
            finally
            {
                EmptyHands(unit);
                TakeAway(unit);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }
    }
}
