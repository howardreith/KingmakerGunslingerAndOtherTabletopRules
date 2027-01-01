using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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

            // The paid infusion: the main character becomes a Gun Chemist, pays with the ring on, puts the ring away, and a friend
            // holds the pistol for a moment. Then the pistol is upgraded once more.
            {
                var row = new JObject();
                Record["infusion"] = row;
                object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
                main.Descriptor.Stats.Intelligence.BaseValue = 20;
                main.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(main, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid), ChemistArchetype(), 12);
                CraftFixture supplies = Crafting();
                bag.Add(supplies.Flare, 5);
                bag.Add(Ammo("BlackPowder"), 20);
                bag.Add(Ammo("LeadBall"), 20);
                if (main.Body.Ring1.HasItem) main.Body.Ring1.RemoveItem();
                main.Body.Ring1.InsertItem(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentRing>(BombRing).CreateEntity());
                ItemEntityWeapon gun = PaidGun(main, "Pistol", "Flare", false, (BlueprintAbilityResource)Member(set, "Resource"), new Hashtable(), row, CraftedCopy(Firearm("Pistol"), "Enhancement1"));
                main.Body.Ring1.RemoveItem();
                // This round's one infused shot is spent, as after a shot with another pistol.
                Product(GunChemistRuntimeType).GetMethod("UseAllowance", Any).Invoke(null, new object[] { main });
                JObject paid = WrittenLayer(gun), allowance = Allowance(main);
                UnitEntityData friend = SpawnFriendly("KeptFriend", Near(2f, 0f));
                friend.IsBrainActive = false;
                yield return Until("the friend", () => friend.IsInState, 10);
                friend.Body.PrimaryHand.InsertItem(gun);
                foreach (object w in Frames(2)) yield return w;
                row["inAnotherHand"] = WrittenLayer(gun);
                friend.Body.PrimaryHand.RemoveItem();
                TakeAway(friend);
                if (!InBag(gun)) bag.Add(gun);
                gun.Identify();
                BlueprintItemWeapon copy = CraftedCopy(gun.Blueprint, "Flaming");
                Setting("CraftingTakesNoTime", true);
                foreach (object w in PressCraft(row, main, CraftData("KMGMagicFirearms"), null, copy, gun)) yield return w;
                Setting("CraftingTakesNoTime", false);
                ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => ReferenceEquals(value.Blueprint, copy));
                row["paid"] = paid;
                row["afterTheUpgrade"] = WrittenLayer(made);
                row["allowance"] = allowance;
                row["allowanceAfterTheUpgrade"] = Allowance(main);
                Expect((string)paid["schema"] == "3" && (string)paid["load"] == "FlareCartridge" && (bool)allowance["used"] && !InBag(gun) && JToken.DeepEquals(paid, row["inAnotherHand"]) && JToken.DeepEquals(paid, row["afterTheUpgrade"]) && JToken.DeepEquals(allowance, row["allowanceAfterTheUpgrade"]),
                    "the paid infusion, its uses or this round's allowance changed with the wielder, the gear or the upgrade: " + row);
                state["infused"] = new JObject { ["guid"] = copy.AssetGuid, ["layer"] = paid, ["allowance"] = allowance };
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
                    BlueprintItemEquipment donor = Looks(item.Blueprint).First(value => ModelOf(value).name != ModelOf(item.Blueprint).name);
                    CraftCall("TransmuteItemAppearance", item, donor);
                    ItemEntityWeapon made = bag.OfType<ItemEntityWeapon>().Single(value => !before.Contains(value));
                    made.Identify();
                    looks[one.Key] = new JObject { ["guid"] = made.Blueprint.AssetGuid, ["donor"] = donor.AssetGuid, ["model"] = ModelOf(donor).name };
                }
                foreach (object w in LooksInTheBag(looks, main, "before-the-save")) yield return w;
            }
            arcana.BaseValue = skill;
            Game.Instance.IsPaused = true;
            state["infused"]["allowance"] = Allowance(main);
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
                    Expect((bool)row["visible"] && ReferenceEquals(slot.ItemImage.sprite, donor.Icon) && !ReferenceEquals(donor.Icon, plain.Icon) && DonorOf(item.Blueprint) == donor.AssetGuid && (string)row["model"] == (string)one.Value["model"], "the " + one.Name + " " + when + " does not show its donor's picture: " + row);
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

            // Everything as it was written, before anything is used. This round's allowance ends with its round, also by itself.
            ItemEntityWeapon infused = saved((string)state["infused"]["guid"]);
            JObject allowance = Allowance(main), wanted = (JObject)state["infused"]["allowance"];
            bool roundOver = Game.Instance.TimeController.GameTime.Ticks >= (long)wanted["until"];
            Record["infusion"] = new JObject { ["saved"] = state["infused"], ["loaded"] = WrittenLayer(infused), ["allowance"] = allowance, ["roundIsOver"] = roundOver, ["ticksSinceTheSave"] = Game.Instance.TimeController.GameTime.Ticks - (long)state["clock"] };
            Expect(JToken.DeepEquals(state["infused"]["layer"], WrittenLayer(infused)) && (int)allowance["uses"] == (int)wanted["uses"] && (roundOver || JToken.DeepEquals(wanted, allowance)), "the paid infusion, its uses or the allowance changed in the save: " + Record["infusion"]);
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
                // The Gun Chemist fires the saved pistol, without reloading or resting. Twice: the second time it is empty.
                {
                    var shots = new JObject();
                    Record["shots"] = shots;
                    main.Position = from;
                    EmptyHands(main);
                    if (InBag(infused)) bag.Remove(infused);
                    main.Body.PrimaryHand.InsertItem(infused);
                    UnitEntityData mark = SpawnHostile(main, Vector3.Lerp(from, to, 0.35f));
                    mark.IsBrainActive = false;
                    observer.Shooters.Add(main);
                    yield return Until("the target", () => mark.IsInState, 10);
                    mark.Stats.HitPoints.BaseValue = 100000;
                    main.Stats.AdditionalAttackBonus.BaseValue += 60;
                    Fight(main, mark);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    JObject ready = WrittenLayer(infused);
                    int uses = Uses(main);
                    foreach (object w in FireHeld(main, mark, shots, "saved round", 12)) yield return w;
                    JObject after = WrittenLayer(infused);
                    long live = Counter(GunChemistRuntimeType, "LiveDischarges");
                    foreach (object w in FireHeld(main, mark, shots, "empty", 12)) yield return w;
                    Game.Instance.IsPaused = true;
                    shots["usesBeforeAndAfter"] = new JArray(uses, Uses(main));
                    shots["layerAfter"] = after;
                    shots["dischargesOfTheEmptyPistol"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
                    Expect(JToken.DeepEquals(ready, state["infused"]["layer"]) && (long)shots["saved round"]["liveDischargesDelta"] == 1 && (long)shots["saved round"]["deliveriesDelta"] == 1 && (int)shots["saved round"]["targetDamage"] > 0 && (string)after["status"] == "Absent" && (int)after["rounds"] == 0 &&
                        uses == (int)wanted["uses"] && Uses(main) == uses && (long)shots["dischargesOfTheEmptyPistol"] == 0, "the saved infusion was not delivered exactly once: " + shots);
                    main.Stats.AdditionalAttackBonus.BaseValue -= 60;
                    foreach (UnitEntityData one in new[] { main, mark }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                    observer.Shooters.Remove(main);
                    EmptyHands(main);
                    TakeAway(mark);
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
                string siblingBefore = CraftOps.Describe(sibling).ToString();
                long purse = Game.Instance.Player.Money;
                int rests = 0;
                for (; rests < 40 && projects.Count > 0; rests++) RestDays(main, 2);
                row["restsOfTwoDays"] = rests;
                row["finished"] = new JObject { ["left"] = projects.Count, ["resultInBag"] = InBag(target), ["copies"] = bag.Count(target.Blueprint), ["sourceInBag"] = InBag(source), ["siblingInBag"] = InBag(sibling), ["stillIndexed"] = index.Contains(source), ["paidAgain"] = purse - Game.Instance.Player.Money, ["description"] = target.Blueprint.Description };
                Expect(projects.Count == 0 && InBag(target) && bag.Count(target.Blueprint) == 1 && !InBag(source) && InBag(sibling) && CraftOps.Describe(sibling).ToString() == siblingBefore && !index.Contains(source) && (long)row["finished"]["paidAgain"] == 0 &&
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
                    wielders.Add(one.Key, unit);
                }
                target = SpawnHostile(wielders["original"], from + along * 2f);
                target.IsBrainActive = false;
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
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                game.IsPaused = false;
                // The bonus is earned in the target's turn. From then on every start of a turn is read, until each wielder had one.
                var trace = new JArray();
                Record["turns"] = trace;
                var ended = new Dictionary<string, int>();
                var turnsBefore = new Dictionary<string, JArray>();
                foreach (string key in wielders.Keys) turnsBefore[key] = new JArray();
                Func<string, int> gain = key => bonus.Read(wielders[key], target) - bare[key];
                bool earned = false;
                TurnController last = null;
                float began = Time.realtimeSinceStartup;
                while (ended.Count < wielders.Count && trace.Count < 24 && Time.realtimeSinceStartup < began + 200f)
                {
                    TurnController turn = controller.CurrentTurn;
                    if (turn == null || ReferenceEquals(turn, last) || turn.Status != TurnController.TurnStatus.Acting && turn.Status != TurnController.TurnStatus.Preparing) { yield return null; continue; }
                    last = turn;
                    string who = wielders.Where(value => value.Value == turn.Unit).Select(value => value.Key).SingleOrDefault();
                    var entry = new JObject { ["turnOf"] = who ?? (turn.Unit == target ? "target" : turn.Unit == main ? "main character" : turn.Unit.CharacterName), ["round"] = R7Round(controller) };
                    trace.Add(entry);
                    if (earned)
                    {
                        entry["bonus"] = new JObject(wielders.Keys.Select(key => new JProperty(key, gain(key))));
                        entry["buff"] = new JObject(wielders.Keys.Select(key => new JProperty(key, OnUnit(wielders[key], buff) != null)));
                        foreach (string key in wielders.Keys.Where(value => !ended.ContainsKey(value)))
                            if (key == who) ended[key] = gain(key); else turnsBefore[key].Add(gain(key));
                    }
                    else if (turn.Unit == target)
                    {
                        foreach (UnitEntityData unit in wielders.Values) Strike(unit, target, unit.Body.PrimaryHand.MaybeWeapon, 10, true);
                        entry["earned"] = new JObject(wielders.Keys.Select(key => new JProperty(key, gain(key))));
                        earned = true;
                        Expect(wielders.Keys.All(key => gain(key) == bonus.Value), "an opportunity attack in the target's turn did not earn the bonus: " + entry);
                    }
                    if (ReferenceEquals(controller.CurrentTurn, turn)) turn.ForceToEnd(true);
                    yield return null;
                }
                Record["inTheTurnsBefore"] = new JObject(turnsBefore.Select(value => new JProperty(value.Key, value.Value)));
                Record["atTheOwnNextTurn"] = new JObject(ended.Select(value => new JProperty(value.Key, value.Value)));
                Expect(earned && ended.Count == wielders.Count && ended.Values.All(value => value == 0) && turnsBefore.Values.All(values => values.All(value => (int)value == bonus.Value)) && turnsBefore.Values.Sum(values => values.Count) > 0,
                    "the bonus does not last exactly until the wielder's next turn: " + Record["inTheTurnsBefore"] + Record["atTheOwnNextTurn"]);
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
