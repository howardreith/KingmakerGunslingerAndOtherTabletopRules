using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedKeptSaveSetup" makes what a player would have before closing the game: a paid order for a named weapon that
    /// was changed before, a pistol with an infusion that its Gun Chemist paid for, a crafted Mountain-Sunder, and weapons with
    /// another look. What they are is written beside the save. "craftedKeptSaveCheck" reads the same in a new process and uses
    /// the saved items themselves. "craftedNextTurn" follows Boughkeeper's bonus through turns.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string KeptState = "kmgkept";

        private static Buff AllowanceMarker(UnitEntityData unit) => (Buff)Product(GunChemistRuntimeType).GetMethod("ShotMarker", Any).Invoke(null, new object[] { unit });

        private static JObject Allowance(UnitEntityData unit)
        {
            Buff marker = AllowanceMarker(unit);
            return new JObject { ["uses"] = Uses(unit), ["used"] = marker != null, ["until"] = marker == null ? 0 : marker.EndTime.Ticks };
        }

        /// <summary>A copy of a copy: with another type in between where the crafting mod offers that.</summary>
        private static BlueprintItemWeapon TwiceChanged(BlueprintItemWeapon named, string into)
        {
            BlueprintItemWeapon once = CraftedCopy(named);
            return CraftedCopy(HasConversions() ? Reforge(new ItemEntityWeapon(once), ReforgeBase(into)).Blueprint : once);
        }

        /// <summary>As it reads from a file, so that both sides of a save compare alike.</summary>
        private static JObject WrittenLayer(ItemEntityWeapon item) => JObject.Parse(Layer(item).ToString());

        private static int PlaceOf(ItemEntity item) => Game.Instance.Player.Inventory.Items.IndexOf(item);

        private IEnumerator<object> CraftedKeptSaveSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var state = new JObject();
            Record["saved"] = state;
            Game.Instance.Player.GainMoney(500000);
            Setting("CraftingCostsNoGold", false);
            Setting("CraftingTakesNoTime", false);
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue += 60 - arcana.ModifiedValue;
            EmptyHands(main);

            // Two paid infusions: the main character becomes a Gun Chemist, pays with the ring on and puts the ring away. A friend holds
            // each gun for a moment, then it is upgraded once more. One is for the chemist, the other for somebody else.
            {
                object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
                main.Descriptor.Stats.Intelligence.BaseValue = 30;
                main.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(main, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ChemistArchetype(), 12);
                CraftFixture supplies = Crafting();
                bag.Add(supplies.Flare, 5);
                bag.Add(Ammo("BlackPowder"), 20);
                bag.Add(Ammo("LeadBall"), 20);
                UnitEntityData friend = SpawnFriendly("KeptFriend", Near(2f, 0f));
                friend.IsBrainActive = false;
                yield return Until("the friend", () => friend.IsInState, 10);
                if (main.Body.Ring1.HasItem) main.Body.Ring1.RemoveItem();
                main.Body.Ring1.InsertItem(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentRing>(BombRing).CreateEntity());
                var guns = new Dictionary<string, ItemEntityWeapon>();
                // The uses are filled once, before the first payment, and never again: not for the second gun and not for the third.
                var pool = (BlueprintAbilityResource)Member(set, "Resource");
                main.Descriptor.Resources.Restore(pool);
                int filled = Uses(main);
                foreach (string kind in new[] { "Pistol", "Musket", "third" })
                {
                    var row = new JObject();
                    Record["infused " + kind] = row;
                    string gun = kind == "third" ? "Pistol" : kind;
                    guns[kind] = PaidGun(main, gun, kind == "Pistol" ? "Flare" : "Lead", false, pool, new Hashtable(), row, CraftedCopy(Firearm(gun), "Enhancement1"), false);
                }
                main.Body.Ring1.RemoveItem();
                int spent = guns.Keys.Sum(value => (int)Record["infused " + value]["usesPaid"]);
                Record["uses"] = new JObject { ["filled"] = filled, ["paid"] = spent, ["left"] = Uses(main) };
                Expect(spent >= 3 && Uses(main) == filled - spent, "the three payments do not add up: " + Record["uses"]);

                // This round's one infused shot is fired with the third pistol.
                {
                    var shots = new JObject();
                    Record["third pistol"] = shots;
                    FindProjectileLane(out Vector3 from, out Vector3 to);
                    List<UnitEntityData> silenced = SilenceOthers();
                    Vector3 stood = main.Position;
                    UnitEntityData mark = SpawnHostile(main, Vector3.Lerp(from, to, 0.35f));
                    mark.IsBrainActive = false;
                    yield return Until("the target", () => mark.IsInState, 10);
                    mark.Stats.HitPoints.BaseValue = 100000;
                    yield return Until("the round of the last payment to end", () => AllowanceMarker(main) == null, 60);
                    main.Position = from;
                    EmptyHands(main);
                    main.Body.PrimaryHand.InsertItem(guns["third"]);
                    observer.Shooters.Add(main);
                    main.Stats.AdditionalAttackBonus.BaseValue += 60;
                    Fight(main, mark);
                    Game.Instance.IsPaused = false;
                    foreach (object w in FireHeld(main, mark, shots, "shot", 12)) yield return w;
                    Game.Instance.IsPaused = true;
                    main.Stats.AdditionalAttackBonus.BaseValue -= 60;
                    observer.Shooters.Remove(main);
                    // The whole party joined this fight, and the game does not save while one of them is still in it.
                    foreach (UnitEntityData one in Game.Instance.State.Units.Where(value => value.IsInCombat).ToList()) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                    TakeAway(mark);
                    Game.Instance.Player.UpdateIsInCombat();
                    EmptyHands(main);
                    main.Position = stood;
                    Restore(silenced);
                    shots["allowance"] = Allowance(main);
                    Expect((long)shots["shot"]["liveDischargesDelta"] == 1 && (bool)shots["allowance"]["used"] && Uses(main) == filled - spent, "the shot with the third pistol did not use up this round's infused shot: " + shots);
                    if (InBag(guns["third"])) bag.Remove(guns["third"]);
                    guns.Remove("third");
                }
                state["infused"] = new JObject();
                foreach (KeyValuePair<string, ItemEntityWeapon> one in guns)
                {
                    JObject row = (JObject)Record["infused " + one.Key], paid = WrittenLayer(one.Value), allowance = Allowance(main);
                    object record = Infusion(one.Value);
                    string delivers = "creator=" + main.UniqueId + "|dice=" + Member(record, "Dice") + ";bonus=" + Member(record, "DamageBonus");
                    friend.Body.PrimaryHand.InsertItem(one.Value);
                    foreach (object w in Frames(2)) yield return w;
                    row["inAnotherHand"] = WrittenLayer(one.Value);
                    friend.Body.PrimaryHand.RemoveItem();
                    if (!InBag(one.Value)) bag.Add(one.Value);
                    one.Value.Identify();
                    BlueprintItemWeapon copy = CraftedCopy(one.Value.Blueprint, "Flaming");
                    Setting("CraftingTakesNoTime", true);
                    foreach (object w in PressCraft(row, main, CraftData("KMGMagicFirearms"), null, copy, one.Value)) yield return w;
                    Setting("CraftingTakesNoTime", false);
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => ReferenceEquals(value.Blueprint, copy));
                    row["paid"] = paid;
                    row["afterTheUpgrade"] = WrittenLayer(made);
                    row["allowance"] = allowance;
                    row["allowanceAfterTheUpgrade"] = Allowance(main);
                    Expect((string)paid["schema"] == "3" && (string)paid["load"] == (one.Key == "Pistol" ? "FlareCartridge" : "LooseBasic") && (bool)allowance["used"] && !InBag(one.Value) && JToken.DeepEquals(paid, row["inAnotherHand"]) && JToken.DeepEquals(paid, row["afterTheUpgrade"]) && JToken.DeepEquals(allowance, row["allowanceAfterTheUpgrade"]),
                        "the paid infusion, its uses or this round's allowance changed with the wielder, the gear or the upgrade: " + row);
                    state["infused"][one.Key] = new JObject { ["guid"] = copy.AssetGuid, ["layer"] = paid, ["delivers"] = delivers };
                }
                TakeAway(friend);
            }

            // The order: one of two identical weapons, paid at the crafting mod's own button.
            {
                var row = new JObject();
                Record["order"] = row;
                BlueprintItemWeapon twice = TwiceChanged(SavedNamed(), "Longsword"), target = CraftedCopy(twice);
                ItemEntityWeapon sibling = Give(twice), source = Give(twice);
                long purse = Game.Instance.Player.Money;
                foreach (object w in PressCraft(row, main, CraftData("ArmsAndArmor"), null, target, source)) yield return w;
                long paid = purse - Game.Instance.Player.Money;
                IList projects = Projects(main, out object timer);
                Expect(projects.Count == 1 && paid > 0 && ReferenceEquals(Member(projects[0], "UpgradeItem"), source) && InBag(source) && bag.Count(target) == 0, "the changed katana was not ordered once: " + row);
                state["order"] = new JObject { ["source"] = twice.AssetGuid, ["target"] = target.AssetGuid, ["sourcePlace"] = PlaceOf(source), ["siblingPlace"] = PlaceOf(sibling), ["paid"] = paid, ["spent"] = Convert.ToInt64(Member(projects[0], "GoldSpent")) };
            }

            state["sunder"] = Give(TwiceChanged(SunderNodachi(), "Greatsword")).Blueprint.AssetGuid;

            if (HasConversions())
            {
                var looks = new JObject();
                state["looks"] = looks;
                foreach (KeyValuePair<string, BlueprintItemWeapon> one in new Dictionary<string, BlueprintItemWeapon> { { "pistol", Firearm("Pistol") }, { "katana", CraftedCopy(SavedNamed()) } })
                {
                    ItemEntityWeapon item = Give(one.Value);
                    var before = new HashSet<ItemEntity>(bag);
                    // One with a picture of its own, where there is one: all pistols have the same picture.
                    BlueprintItemEquipment donor = Looks(item.Blueprint).Where(value => ModelOf(value).name != ModelOf(item.Blueprint).name).OrderBy(value => ReferenceEquals(value.Icon, item.Blueprint.Icon)).First();
                    CraftCall("TransmuteItemAppearance", item, donor);
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
                    made.Identify();
                    looks[one.Key] = new JObject { ["guid"] = made.Blueprint.AssetGuid, ["donor"] = donor.AssetGuid, ["model"] = ModelOf(donor).name };
                }
                foreach (object w in LooksInTheBag(looks, main, "before-the-save")) yield return w;
            }
            arcana.BaseValue = skill;
            Game.Instance.IsPaused = true;
            Expect(Game.Instance.SaveManager.IsSaveAllowed(), "the game does not allow saving now; party in combat: " + Game.Instance.Player.IsInCombat);
            state["allowance"] = Allowance(main);
            state["money"] = Game.Instance.Player.Money;
            state["clock"] = Game.Instance.TimeController.GameTime.Ticks;
            File.WriteAllText(StateFile(KeptState), state.ToString(Formatting.None));
        }

        /// <summary>Each item's own slot in the inventory shows its donor's picture.</summary>
        private IEnumerable<object> LooksInTheBag(JObject looks, UnitEntityData main, string when)
        {
            var rows = new JObject();
            Record["inventory " + when] = rows;
            var photos = new JArray();
            rows["photos"] = photos;
            foreach (object w in OpenInventoryFor(main, rows)) yield return w;
            CloseTurnTutorial();
            try
            {
                foreach (JProperty one in looks.Properties())
                {
                    var row = new JObject();
                    rows[one.Name] = row;
                    ItemEntityWeapon item = Game.Instance.Player.Inventory.OfType<ItemEntityWeapon>().Single(value => value.Blueprint.AssetGuid == (string)one.Value["guid"]);
                    BlueprintItem donor = ResourcesLibrary.TryGetBlueprint<BlueprintItem>((string)one.Value["donor"]);
                    Kingmaker.UI.ServiceWindow.ItemSlot slot = null;
                    float sought = Time.realtimeSinceStartup;
                    yield return Until("the slot of the " + one.Name, () => (slot = StashSlot(item)) != null || Time.realtimeSinceStartup > sought + 6f, 10);
                    Expect(slot != null, one.Name + " " + when + " has no slot in the inventory");
                    if (slot == null) continue;
                    RevealIconRow(slot.transform);
                    foreach (object w in Frames(10)) yield return w;
                    BlueprintItemWeapon plain = one.Name == "pistol" ? Firearm("Pistol") : SavedNamed();
                    row["shown"] = slot.ItemImage.sprite == null ? null : slot.ItemImage.sprite.name;
                    row["donors"] = donor.Icon.name;
                    row["plain"] = plain.Icon.name;
                    row["visible"] = slot.ItemImage.isActiveAndEnabled;
                    row["model"] = ModelOf(item.Blueprint).name;
                    Expect((bool)row["visible"] && ReferenceEquals(slot.ItemImage.sprite, donor.Icon) && ReferenceEquals(donor.Icon, plain.Icon) == (one.Name == "pistol") && (string)row["model"] != ModelOf(plain).name && DonorOf(item.Blueprint) == donor.AssetGuid && (string)row["model"] == (string)one.Value["model"], "the " + one.Name + " " + when + " does not show its donor's picture: " + row);
                    var tip = slot.GetComponentInChildren<Kingmaker.UI.Tooltip.TooltipTrigger>(true) ?? slot.GetComponentInParent<Kingmaker.UI.Tooltip.TooltipTrigger>();
                    if (tip != null) tip.ShowTooltipManual(true);
                    foreach (object w in Frames(24)) yield return w;
                    foreach (object w in CaptureGc(photos, "crafted-look-" + one.Name + "-" + when)) yield return w;
                    if (tip != null) tip.ShowTooltipManual(false);
                }
            }
            finally { CloseServiceWindow(); }
            foreach (object w in Frames(10)) yield return w;
        }

        private IEnumerator<object> CraftedKeptSaveCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            JObject state = JObject.Parse(File.ReadAllText(StateFile(KeptState)));
            Func<string, ItemEntityWeapon> saved = guid => bag.OfType<ItemEntityWeapon>().Single(value => value.Blueprint.AssetGuid == guid);

            // Everything as it was written, before anything is used, and before this round's allowance ends by itself.
            var infused = ((JObject)state["infused"]).Properties().ToDictionary(value => value.Name, value => saved((string)value.Value["guid"]));
            JObject allowance = JObject.Parse(Allowance(main).ToString()), wanted = (JObject)state["allowance"];
            Record["infusion"] = new JObject { ["saved"] = state["infused"], ["loaded"] = new JObject(infused.Select(value => new JProperty(value.Key, WrittenLayer(value.Value)))), ["allowanceSaved"] = wanted, ["allowance"] = allowance, ["ticksSinceTheSave"] = Game.Instance.TimeController.GameTime.Ticks - (long)state["clock"] };
            Expect(infused.Count == 2 && infused.All(value => JToken.DeepEquals(state["infused"][value.Key]["layer"], WrittenLayer(value.Value))) && (bool)wanted["used"] && JToken.DeepEquals(wanted, allowance), "a paid infusion, its uses or the allowance changed in the save: " + Record["infusion"]);
            long money = Game.Instance.Player.Money;
            Expect(money == (long)state["money"], "the purse holds " + money + " instead of " + state["money"]);

            JObject order = (JObject)state["order"];
            IList projects = Projects(main, out object timer);
            var index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            var row = new JObject { ["projects"] = projects.Count };
            Record["order"] = row;
            Expect(projects.Count == 1, "the saved order is gone or there are others: " + row);
            object project = projects[0];
            var source = (ItemEntityWeapon)Member(project, "UpgradeItem");
            var target = (ItemEntityWeapon)Member(project, "ResultItem");
            var sibling = (ItemEntityWeapon)bag.Items[(int)order["siblingPlace"]];
            row["sourcePlace"] = PlaceOf(source);
            row["sourceAndTarget"] = new JArray(source.Blueprint.AssetGuid, target.Blueprint.AssetGuid);
            row["indexed"] = ReferenceEquals(index[source], project);
            row["spent"] = Convert.ToInt64(Member(project, "GoldSpent"));
            Expect(PlaceOf(source) == (int)order["sourcePlace"] && source.Blueprint.AssetGuid == (string)order["source"] && ReferenceEquals(sibling.Blueprint, source.Blueprint) && !ReferenceEquals(sibling, source) && target.Blueprint.AssetGuid == (string)order["target"] && (bool)row["indexed"] && (long)row["spent"] == (long)order["spent"],
                "the order is not for the same one of the two katanas: " + row);

            if (state["looks"] != null) foreach (object w in LooksInTheBag((JObject)state["looks"], main, "after-the-restart")) yield return w;
            Game.Instance.IsPaused = true;

            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            Vector3 stood = main.Position;
            try
            {
                // Without reloading or resting, a Gunslinger who never paid for anything fires the saved musket in the round in which the
                // chemist has no infused shot left. In the next round the chemist fires the saved pistol. Each then fires the same gun empty.
                {
                    var shots = new JObject();
                    Record["shots"] = shots;
                    EmptyHands(main);
                    UnitEntityData other = SpawnFriendly("KeptGunslinger", from);
                    other.Descriptor.Stats.Dexterity.BaseValue = 18;
                    Level(other, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
                    other.IsBrainActive = false;
                    UnitEntityData mark = SpawnHostile(other, Vector3.Lerp(from, to, 0.35f));
                    mark.IsBrainActive = false;
                    yield return Until("the shooter and the target", () => mark.IsInState && other.IsInState, 10);
                    mark.Stats.HitPoints.BaseValue = 100000;
                    int uses = Uses(main);
                    foreach (KeyValuePair<string, UnitEntityData> one in new Dictionary<string, UnitEntityData> { { "Musket", other }, { "Pistol", main } })
                    {
                        ItemEntityWeapon gun = infused[one.Key];
                        UnitEntityData shooter = one.Value;
                        if (shooter == main) { other.CombatState.LeaveCombat(); other.Position = stood; }
                        shooter.Position = from;
                        if (InBag(gun)) bag.Remove(gun);
                        EmptyHands(shooter);
                        shooter.Body.PrimaryHand.InsertItem(gun);
                        observer.Shooters.Add(shooter);
                        shooter.Stats.AdditionalAttackBonus.BaseValue += 60;
                        Fight(shooter, mark);
                        Game.Instance.IsPaused = false;
                        // The chemist's allowance comes back with the round.
                        if (shooter == main) yield return Until("the next round", () => AllowanceMarker(main) == null, 60);
                        JObject ready = WrittenLayer(gun);
                        foreach (object w in FireHeld(shooter, mark, shots, one.Key, 12)) yield return w;
                        JObject shot = (JObject)shots[one.Key], after = WrittenLayer(gun);
                        shot["ready"] = ready;
                        string[] delivers = ((string)state["infused"][one.Key]["delivers"]).Split('|');
                        string delivered = (string)shot["lastDelivery"] ?? "";
                        Match gear = Regex.Match(delivered, ";gear=([0-9]+)");
                        shot["gearBonus"] = gear.Success ? int.Parse(gear.Groups[1].Value) : -1;
                        Expect(JToken.DeepEquals(ready, state["infused"][one.Key]["layer"]) && (long)shot["liveDischargesDelta"] == 1 && (long)shot["deliveriesDelta"] == 1 && (int)shot["targetDamage"] > 0 && delivers.All(value => delivered.Contains(value)) && delivered.Contains("target=" + mark.UniqueId) &&
                            (int)shot["gearBonus"] > 0 && (string)after["status"] == "Absent" && (int)after["rounds"] == 0 && Uses(main) == uses, "the saved " + one.Key + " did not deliver what was paid for exactly once: " + shot);
                        long live = Counter(GunChemistRuntimeType, "LiveDischarges"), given = Counter(GunChemistRuntimeType, "Deliveries");
                        foreach (object w in FireHeld(shooter, mark, shots, "empty " + one.Key, 12)) yield return w;
                        Game.Instance.IsPaused = true;
                        Expect(Counter(GunChemistRuntimeType, "LiveDischarges") == live && Counter(GunChemistRuntimeType, "Deliveries") == given, "an empty " + one.Key + " delivered again: " + shots);
                        shooter.Stats.AdditionalAttackBonus.BaseValue -= 60;
                        shooter.Commands.InterruptAll(true);
                        observer.Shooters.Remove(shooter);
                        EmptyHands(shooter);
                    }
                    shots["usesBeforeAndAfter"] = new JArray(uses, Uses(main));
                    foreach (UnitEntityData one in new[] { main, other, mark }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                    TakeAway(other, mark);
                    Game.Instance.Player.UpdateIsInCombat();
                    main.Position = stood;
                }

                // The saved Mountain-Sunder itself: three of four neighbours, and one packet of force damage a round.
                ItemEntityWeapon sunder = saved((string)state["sunder"]);
                copyKind = "saved: ";
                copyOf = weapon => sunder.Blueprint;
                entityOf = weapon => sunder;
                foreach (object w in CraftedCleave(from, to)) yield return w;
                copyKind = "";
                copyOf = null;
                entityOf = null;

                // Ordinary rests finish the order with the same item that was waiting in it.
                arcana.BaseValue += 60 - arcana.ModifiedValue;
                Setting("CraftingTakesNoTime", false);
                Func<string> untouched = () =>
                {
                    JObject described = CraftOps.Describe(sibling);
                    // How many there are of this kind, and the finished source was one of them.
                    described.Remove("inventoryCount");
                    return described.ToString();
                };
                string siblingBefore = untouched();
                long purse = Game.Instance.Player.Money;
                int rests = 0;
                for (; rests < 40 && projects.Count > 0; rests++) RestDays(main, 2);
                row["restsOfTwoDays"] = rests;
                row["finished"] = new JObject { ["left"] = projects.Count, ["resultInBag"] = InBag(target), ["copies"] = bag.Count(target.Blueprint), ["sourceInBag"] = InBag(source), ["siblingInBag"] = InBag(sibling), ["stillIndexed"] = index.Contains(source), ["paidAgain"] = purse - Game.Instance.Player.Money, ["description"] = target.Blueprint.Description };
                Expect(projects.Count == 0 && InBag(target) && bag.Count(target.Blueprint) == 1 && !InBag(source) && InBag(sibling) && untouched() == siblingBefore && !index.Contains(source) && (long)row["finished"]["paidAgain"] == 0 &&
                    (!HasConversions() || target.Blueprint.Description.StartsWith("Reforged from " + SavedNamed().Name, StringComparison.Ordinal)), "the saved order did not finish once, for the ordered katana alone: " + row);
                for (int rest = 0; rest < 2; rest++) RestDays(main, 2);
                Expect(bag.Count(target.Blueprint) == 1 && Game.Instance.Player.Money == purse, "the finished order went on");
                HeldBonus moonlit = NamedWeaponBonuses().Single(value => ReferenceEquals(value.Weapon, SavedNamed()));
                copyKind = "finished order: ";
                copyOf = weapon => target.Blueprint;
                entityOf = weapon => target;
                foreach (object w in CraftedStat(moonlit, from, to)) yield return w;
            }
            finally
            {
                entityOf = null;
                copyKind = "";
                copyOf = null;
                arcana.BaseValue = skill;
                main.Position = stood;
                Restore(silenced);
            }
        }

        /// <summary>
        /// All turns of a round start at the same moment of the game's clock, so an effect of 6 s ends in the next round. When the target
        /// acts after the wielders that is the wielder's next turn. When it acts before them, the wielder first has a turn in the same
        /// round, which the effect outlasts. One fight has both: in its first round the target acts first, later the initiative puts it last.
        /// The game's own effect of 6 s is the control in both.
        /// </summary>
        private IEnumerator<object> CraftedNextTurn()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            HeldBonus bonus = NamedWeaponBonuses().Single(value => value.Key.Contains("Boughkeeper"));
            var buff = (BlueprintBuff)ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Facts.BlueprintUnitFact>().Single(value => value.name == bonus.Key);
            var weapons = new Dictionary<string, BlueprintItemWeapon> { { "original", bonus.Weapon }, { "copy", CraftedCopy(bonus.Weapon) } };
            if (HasConversions()) weapons.Add("reforged", TwiceChanged(bonus.Weapon, "Longspear"));
            Vector3 along = (to - from).normalized, across = Vector3.Cross(along, Vector3.up).normalized;
            var wielders = new Dictionary<string, UnitEntityData>();
            UnitEntityData main = game.Player.MainCharacter.Value, target = null;
            try
            {
                foreach (KeyValuePair<string, BlueprintItemWeapon> one in weapons)
                {
                    UnitEntityData unit = SpawnFriendly("NextTurn_" + one.Key, from + across * (wielders.Count - 1) * 1.5f);
                    Level(unit, ClassOf(FighterClass), null, 1);
                    unit.IsBrainActive = false;
                    unit.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
                    unit.Stats.Initiative.BaseValue = 20;
                    wielders.Add(one.Key, unit);
                }
                target = SpawnHostile(wielders["original"], from + along * 2f);
                target.IsBrainActive = false;
                target.Stats.Initiative.BaseValue = -20;
                yield return Until("the wielders", () => target.IsInState && wielders.Values.All(value => value.IsInState), 10);
                target.Stats.HitPoints.BaseValue = 100000;
                var bare = new Dictionary<string, int>();
                foreach (KeyValuePair<string, UnitEntityData> one in wielders)
                {
                    Equip(one.Value, weapons[one.Key]);
                    bare[one.Key] = bonus.Read(one.Value, target);
                }
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                foreach (UnitEntityData unit in wielders.Values) Fight(unit, target);
                main.JoinCombat();
                if (!target.Memory.Contains(main)) target.Memory.Add(main);
                game.Player.UpdateIsInCombat();
                // The order of the first round is that of the waiting times when the fight changes to turns.
                foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat)) unit.CombatState.Cooldown.Initiative = unit == target ? 0f : 0.5f;
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                // A fight that changes to turns keeps the time each unit still had to wait, and that wait shifts all its later turns.
                // The engine ends an effect of 6 s by that clock, so here everybody starts at the same moment, as in a fight begun in turns.
                Action together = () =>
                {
                    foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat))
                    {
                        unit.CombatState.Cooldown.Initiative = 0f;
                        unit.CombatState.Cooldown.StandardAction = 0f;
                        unit.CombatState.Cooldown.MoveAction = 0f;
                    }
                };
                together();
                // An effect of the game itself, given for the same 6 s at the same moment: it must end in the same turn.
                BlueprintBuff native = ResourcesLibrary.GetBlueprints<BlueprintBuff>().First(value => value.name == "GuidanceBuff");
                var firstRound = new Dictionary<string, double>();
                game.IsPaused = false;
                Func<string, int> gain = key => bonus.Read(wielders[key], target) - bare[key];
                TurnController last = null;
                float began = Time.realtimeSinceStartup;
                foreach (string when in new[] { "targetBeforeTheWielders", "targetAfterTheWielders" })
                {
                    // The bonus is earned in the target's turn. From then on every start of a turn is read, until each wielder had one in a later round.
                    var order = new JObject();
                    Record[when] = order;
                    var trace = new JArray();
                    order["turns"] = trace;
                    var ended = new Dictionary<string, int>();
                    var nativeEnded = new Dictionary<string, bool>();
                    var turnsBefore = wielders.Keys.ToDictionary(key => key, key => new JArray());
                    // The wielder's own turn in the round in which the bonus was earned.
                    var sameRound = new Dictionary<string, int>();
                    int earnedIn = 0;
                    while (ended.Count < wielders.Count && trace.Count < 24 && Time.realtimeSinceStartup < began + 200f)
                    {
                        TurnController turn = controller.CurrentTurn;
                        if (turn == null && last == null) together();
                        if (turn == null || ReferenceEquals(turn, last) || turn.Status != TurnController.TurnStatus.Acting && turn.Status != TurnController.TurnStatus.Preparing) { yield return null; continue; }
                        last = turn;
                        string who = wielders.Where(value => value.Value == turn.Unit).Select(value => value.Key).SingleOrDefault();
                        int round = controller.RoundNumber;
                        var entry = new JObject { ["turnOf"] = who ?? (turn.Unit == target ? "target" : turn.Unit == main ? "main character" : turn.Unit.CharacterName), ["round"] = round, ["startedAt"] = controller.TurnStartTime.TotalSeconds };
                        trace.Add(entry);
                        if (round == 1 && (who != null || turn.Unit == target)) firstRound[who ?? "target"] = controller.TurnStartTime.TotalSeconds;
                        if (earnedIn > 0)
                        {
                            entry["bonus"] = new JObject(wielders.Keys.Select(key => new JProperty(key, gain(key))));
                            entry["buff"] = new JObject(wielders.Keys.Select(key => new JProperty(key, OnUnit(wielders[key], buff) != null)));
                            entry["native"] = new JObject(wielders.Keys.Select(key => new JProperty(key, OnUnit(wielders[key], native) != null)));
                            if (who != null && round == earnedIn) sameRound[who] = gain(who);
                            if (who != null && round > earnedIn && !ended.ContainsKey(who)) nativeEnded[who] = OnUnit(wielders[who], native) == null;
                            foreach (string key in wielders.Keys.Where(value => !ended.ContainsKey(value)))
                                if (key == who && round > earnedIn) ended[key] = gain(key); else turnsBefore[key].Add(gain(key));
                            Expect(wielders.Keys.All(key => gain(key) == (OnUnit(wielders[key], native) != null ? bonus.Value : 0)), "the bonus and the game's own 6 s effect do not last equally long: " + entry);
                        }
                        else if (turn.Unit == target)
                        {
                            Expect(wielders.Keys.All(key => gain(key) == 0), "a wielder had the bonus before the opportunity attack: " + entry);
                            foreach (UnitEntityData unit in wielders.Values) Strike(unit, target, unit.Body.PrimaryHand.MaybeWeapon, 10, true);
                            entry["earned"] = new JObject(wielders.Keys.Select(key => new JProperty(key, gain(key))));
                            foreach (UnitEntityData unit in wielders.Values) unit.Descriptor.Buffs.AddBuff(native, unit, TimeSpan.FromSeconds(6d));
                            entry["endsAt"] = new JObject(wielders.Select(one => new JProperty(one.Key, new JArray(OnUnit(one.Value, buff).EndTime.TotalSeconds, OnUnit(one.Value, native).EndTime.TotalSeconds))));
                            earnedIn = round;
                            Expect(wielders.Keys.All(key => gain(key) == bonus.Value), "an opportunity attack in the target's turn did not earn the bonus: " + entry);
                        }
                        if (ReferenceEquals(controller.CurrentTurn, turn)) turn.ForceToEnd(true);
                        yield return null;
                    }
                    order["inTheTurnsBefore"] = new JObject(turnsBefore.Select(value => new JProperty(value.Key, value.Value)));
                    order["atTheOwnTurnInTheSameRound"] = new JObject(sameRound.Select(value => new JProperty(value.Key, value.Value)));
                    order["atTheOwnTurnInTheNextRound"] = new JObject(ended.Select(value => new JProperty(value.Key, value.Value)));
                    order["nativeEndedAtTheOwnTurnInTheNextRound"] = new JObject(nativeEnded.Select(value => new JProperty(value.Key, value.Value)));
                    Expect(sameRound.Count == (when == "targetBeforeTheWielders" ? wielders.Count : 0), "the order of the turns is not " + when + ": " + trace);
                    Expect(nativeEnded.Count == wielders.Count && nativeEnded.Values.All(value => value), "the game's own 6 s effect does not end at the wielder's turn in the next round: " + trace);
                    Expect(earnedIn > 0 && ended.Count == wielders.Count && ended.Values.All(value => value == 0) && turnsBefore.Values.All(values => values.All(value => (int)value == bonus.Value)) && turnsBefore.Values.Sum(values => values.Count) > 0,
                        "the bonus does not last exactly until the wielder's turn in the next round: " + order["inTheTurnsBefore"] + order["atTheOwnTurnInTheNextRound"]);
                }
                Expect(firstRound.Count == wielders.Count + 1 && firstRound.Values.Distinct().Count() == 1, "the turns of the first round do not start at the same moment: " + new JObject(firstRound.Select(value => new JProperty(value.Key, value.Value))));
            }
            finally
            {
                foreach (UnitEntityData unit in wielders.Values.Concat(new[] { target, main })) if (unit != null && unit.CombatState != null) { unit.Commands.InterruptAll(true); unit.CombatState.LeaveCombat(); }
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                game.IsPaused = true;
                TakeAway(wielders.Values.Concat(new[] { target }).Where(value => value != null).ToArray());
                Restore(silenced);
            }
        }
    }
}
