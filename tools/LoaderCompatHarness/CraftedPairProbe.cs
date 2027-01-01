using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Two pistols in two hands, one of them ordered from the crafting mod's own button. "craftedPair" changes hands between
    /// the order and its end; "craftedPairShots" fires and reloads both; "craftedPairSaveSetup" and "craftedPairSaveCheck"
    /// carry an equipped, unfinished order through a new game process, where a rest finishes it.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static HandSlot[] Hands(UnitEntityData unit) => new[] { unit.Body.PrimaryHand, unit.Body.SecondaryHand };

        private static void EmptyHands(UnitEntityData unit)
        {
            foreach (HandsEquipmentSet set in unit.Body.HandsEquipmentSets)
                foreach (HandSlot hand in new[] { set.PrimaryHand, set.SecondaryHand }) if (hand.HasItem) hand.RemoveItem();
        }

        /// <summary>The player's "Use Off-Hand Pistol" switch.</summary>
        private static bool ChooseOffHand(UnitEntityData unit, bool on)
        {
            var toggle = (Kingmaker.Blueprints.Facts.BlueprintUnitFact)ProductStatic("KingmakerGunslinger.Actions.DualPistolSelection", "Ability");
            ActivatableAbility[] found = unit.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>().Where(value => ReferenceEquals(value.Blueprint, toggle)).ToArray();
            foreach (ActivatableAbility one in found) one.IsOn = on;
            return found.Length == 1;
        }

        private static bool OffHandChosen(UnitEntityData unit) => unit.Descriptor.HasFact((BlueprintBuff)ProductStatic("KingmakerGunslinger.Actions.DualPistolSelection", "Marker"));

        private IEnumerator<object> CraftedPair()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory, stash = Game.Instance.Player.SharedStash;
            var held = new HashSet<ItemEntity>(bag);
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue += 60 - arcana.ModifiedValue;
            bool instantBefore = (bool)Member(CraftSettings(), "CraftingTakesNoTime"), freeBefore = (bool)Member(CraftSettings(), "CraftingCostsNoGold");
            Setting("CraftingCostsNoGold", false);
            ItemEntity[] worn = main.Body.HandsEquipmentSets.SelectMany(set => new[] { set.PrimaryHand.MaybeItem, set.SecondaryHand.MaybeItem }).ToArray();
            int current = main.Body.CurrentHandEquipmentSetIndex;
            EmptyHands(main);
            IList projects = Projects(main, out object timer);
            object firearms = CraftData("KMGMagicFirearms");
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1");
            try
            {
                foreach (string condition in new[] { "Normal", "Broken", "Wrecked" })
                    foreach (string where in new[] { "main", "off" })
                        foreach (string change in new[] { "at once", "same hands", "off-hand chosen", "hands swapped", "other set" })
                        {
                            string key = condition + " pistol, " + where + " hand, " + change;
                            var row = new JObject();
                            Record[key] = row;
                            main.Body.CurrentHandEquipmentSetIndex = 0;
                            ItemEntityWeapon a = Give(plain), b = Give(plain);
                            // B is loaded with something else than A, so a mix-up of the two is seen.
                            if (condition == "Normal") LoadRound(a); else SetState(a, StateOf(0, condition));
                            LoadDragonsBreath(b, "FlareCartridge");
                            HandSlot[] hands = Hands(main);
                            HandSlot handA = where == "main" ? hands[0] : hands[1], handB = where == "main" ? hands[1] : hands[0];
                            handA.InsertItem(a);
                            handB.InsertItem(b);
                            foreach (object w in Frames(2)) yield return w;
                            row["offHandSwitchGranted"] = ChooseOffHand(main, false);
                            JObject beforeA = Held(a), beforeB = Held(b);
                            Setting("CraftingTakesNoTime", change == "at once");
                            foreach (object w in PressCraft(row, main, firearms, null, copy, a)) yield return w;
                            object project = projects.Cast<object>().SingleOrDefault();
                            if (change != "at once")
                            {
                                row["queuedForA"] = project != null && ReferenceEquals(Member(project, "UpgradeItem"), a) && ReferenceEquals(handA.MaybeItem, a) && ReferenceEquals(handB.MaybeItem, b);
                                Expect((bool)row["queuedForA"], key + ": the order is not for the pistol it was given: " + row);
                                if (change == "off-hand chosen") { ChooseOffHand(main, true); foreach (object w in Frames(3)) yield return w; row["offHandChosen"] = OffHandChosen(main); Expect((bool)row["offHandChosen"], key + ": the off-hand pistol could not be chosen"); }
                                if (change == "hands swapped")
                                {
                                    handA.RemoveItem();
                                    handB.RemoveItem();
                                    handA.InsertItem(b);
                                    handB.InsertItem(a);
                                    HandSlot kept = handA; handA = handB; handB = kept;
                                }
                                if (change == "other set") main.Body.CurrentHandEquipmentSetIndex = 1;
                                foreach (object w in Frames(2)) yield return w;
                                for (int rest = 0; rest < 6 && projects.Count > 0; rest++) RestDays(main, 5);
                            }
                            var made = handA.MaybeItem as ItemEntityWeapon;
                            row["handA"] = made?.Blueprint.AssetGuid;
                            row["handB"] = ReferenceEquals(handB.MaybeItem, b);
                            row["madeState"] = made == null ? null : Held(made);
                            row["otherState"] = Held(b);
                            Expect(projects.Count == 0 && made != null && ReferenceEquals(made.Blueprint, copy) && !InBag(a) && (bool)row["handB"] && JToken.DeepEquals(beforeA, row["madeState"]) && JToken.DeepEquals(beforeB, row["otherState"]),
                                key + ": the wrong pistol was replaced or something of either changed: " + row);
                            ChooseOffHand(main, false);
                            EmptyHands(main);
                            foreach (object project2 in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project2);
                            foreach (ItemEntity left in bag.Where(value => !held.Contains(value) && !worn.Contains(value)).ToArray()) bag.Remove(left);
                        }
                main.Body.CurrentHandEquipmentSetIndex = 0;

                // While the order waits: the pistol is fired and breaks, and its slot is locked when the work ends. The paid work
                // still ends in that hand.
                {
                    var row = new JObject();
                    Record["changed while it waits"] = row;
                    ItemEntityWeapon a = Give(plain), b = Give(plain);
                    LoadRound(a);
                    HandSlot[] hands = Hands(main);
                    hands[0].InsertItem(a);
                    hands[1].InsertItem(b);
                    Setting("CraftingTakesNoTime", false);
                    foreach (object w in PressCraft(row, main, firearms, null, copy, a)) yield return w;
                    SetState(a, StateOf(0, "Broken"));
                    hands[0].Lock.Retain();
                    RestDays(main, 30);
                    object project = projects.Cast<object>().SingleOrDefault();
                    row["whileLocked"] = new JObject { ["projects"] = projects.Count, ["message"] = project == null ? null : (string)Member(project, "LastMessage"), ["stillHeld"] = ReferenceEquals(hands[0].MaybeItem, a) };
                    hands[0].Lock.Release();
                    var made = hands[0].MaybeItem as ItemEntityWeapon;
                    row["afterwards"] = made == null ? null : Held(made);
                    Expect(projects.Count == 0 && made != null && ReferenceEquals(made.Blueprint, copy) && !InBag(a) && (string)row["afterwards"]["condition"] == "Broken" && (string)row["afterwards"]["load"] == "empty" && ReferenceEquals(hands[1].MaybeItem, b),
                        "the state at the end of the work was not kept: " + row);
                    EmptyHands(main);
                    foreach (ItemEntity left in bag.Where(value => !held.Contains(value) && !worn.Contains(value)).ToArray()) bag.Remove(left);
                }
            }
            finally
            {
                Setting("CraftingTakesNoTime", instantBefore);
                Setting("CraftingCostsNoGold", freeBefore);
                arcana.BaseValue = skill;
                foreach (object project in projects.Cast<object>().ToArray()) projects.Remove(project);
                EmptyHands(main);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value) && !worn.Contains(value)).ToArray()) bag.Remove(left);
                int place = 0;
                foreach (HandsEquipmentSet set in main.Body.HandsEquipmentSets)
                    foreach (HandSlot hand in new[] { set.PrimaryHand, set.SecondaryHand }) { if (worn[place] != null) hand.InsertItem(worn[place]); place++; }
                main.Body.CurrentHandEquipmentSetIndex = current;
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }

        /// <summary>
        /// Two upgraded pistols are fired and reloaded one by one through the player's own orders, with the off-hand switch
        /// off and on. Then a battered upgraded pistol goes to someone else: Broken for them, sound for its owner.
        /// </summary>
        private IEnumerator<object> CraftedPairShots()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            var ammunition = new AmmunitionScope();
            try
            {
                UnitEntityData shooter = SpawnFriendly("CraftedPairShooter", from), friend = SpawnFriendly("CraftedPairFriend", from + Vector3.Cross(Vector3.up, (to - from).normalized) * 2f);
                foreach (UnitEntityData one in new[] { shooter, friend })
                {
                    one.Descriptor.Stats.Dexterity.BaseValue = 18;
                    Level(one, ClassOf("abca4797366d4df0831a418eee39069a"), null, 5);
                    one.IsBrainActive = false;
                    observer.Shooters.Add(one);
                }
                UnitEntityData mark = SpawnHostile(shooter, Vector3.Lerp(from, to, 0.35f));
                mark.IsBrainActive = false;
                yield return Until("the shooters", () => shooter.IsInState && friend.IsInState && mark.IsInState, 10);
                mark.Stats.HitPoints.BaseValue = 100000;
                ItemEntityWeapon a = Upgraded(new ItemEntityWeapon(Firearm("Pistol")), "Enhancement1"), b = Upgraded(new ItemEntityWeapon(Firearm("Pistol")), "Flaming");
                shooter.Body.PrimaryHand.InsertItem(a);
                shooter.Body.SecondaryHand.InsertItem(b);
                foreach (object w in Frames(2)) yield return w;
                Func<ItemEntityWeapon, int> rounds = item => (int?)FullState(item)["loadedRounds"] ?? 0;
                foreach (bool off in new[] { false, true })
                {
                    string key = off ? "off hand" : "main hand";
                    var row = new JObject();
                    Record[key] = row;
                    ItemEntityWeapon chosen = off ? b : a, other = off ? a : b;
                    SetState(chosen, StateOf(0, "Normal"));
                    SetState(other, StateOf(0, "Normal"));
                    Expect(ChooseOffHand(shooter, off), "the off-hand switch is not there for two upgraded pistols");
                    foreach (object w in Frames(3)) yield return w;
                    // A reload needs a free hand; the product puts one pistol away for it or refuses. The other gun is taken out here.
                    ammunition.Exactly(3, 3, 0);
                    foreach (object w in UseOnSelf(shooter, "ReloadTestMusketAbility", row)) yield return w;
                    row["withBothHeld"] = new JArray(rounds(chosen), rounds(other), ammunition.Counts());
                    if (rounds(chosen) == 0)
                    {
                        HandSlot otherHand = off ? shooter.Body.PrimaryHand : shooter.Body.SecondaryHand;
                        otherHand.RemoveItem();
                        foreach (object w in Frames(2)) yield return w;
                        if (off) ChooseOffHand(shooter, true);
                        foreach (object w in UseOnSelf(shooter, "ReloadTestMusketAbility", row)) yield return w;
                        row["withOneHeld"] = new JArray(rounds(chosen), rounds(other), ammunition.Counts());
                        otherHand.InsertItem(other);
                        foreach (object w in Frames(2)) yield return w;
                        ChooseOffHand(shooter, off);
                        foreach (object w in Frames(2)) yield return w;
                    }
                    Expect(rounds(chosen) == 1 && rounds(other) == 0 && (int)ammunition.Counts()["blackPowder"] == 2 && (int)ammunition.Counts()["leadBalls"] == 2, "the " + key + " pistol was not the one that was loaded, for one powder and one ball: " + row);

                    // An ordinary attack order: only the loaded, chosen pistol can fire.
                    Fight(shooter, mark);
                    Game.Instance.IsPaused = false;
                    int before = observer.Shots.Count;
                    foreach (object w in FireHeld(shooter, mark, row, "shot", 12)) yield return w;
                    var fired = observer.Shots.Skip(before).Where(shot => shot.Key.Initiator == shooter).Select(shot => shot.Key.Weapon).ToArray();
                    row["firedChosen"] = new JArray(fired.Select(value => ReferenceEquals(value, chosen)));
                    row["roundsAfter"] = new JArray(rounds(a), rounds(b));
                    Game.Instance.IsPaused = true;
                    foreach (UnitEntityData one in new[] { shooter, mark }) { one.Commands.InterruptAll(true); one.CombatState.LeaveCombat(); }
                    Game.Instance.Player.UpdateIsInCombat();
                    Expect(fired.Length == 1 && ReferenceEquals(fired[0], chosen) && rounds(a) == 0 && rounds(b) == 0, "the " + key + " pistol did not fire its one round alone: " + row);
                }

                // The battered starting pistol, upgraded, in the hands of someone else.
                {
                    var row = new JObject();
                    Record["battered pistol handed over"] = row;
                    EmptyHands(shooter);
                    EmptyHands(friend);
                    var starter = new ItemEntityWeapon(Firearm("Pistol"));
                    ProductItems.BindBattered(starter, shooter);
                    ItemEntityWeapon better = Upgraded(starter, "Enhancement1");
                    LoadRound(better);
                    long scrap = ProductItems.FixedScrapValue();
                    foreach (UnitEntityData one in new[] { shooter, friend, shooter })
                    {
                        string who = ReferenceEquals(one, shooter) ? row["owner"] == null ? "owner" : "ownerAgain" : "friend";
                        EmptyHands(shooter);
                        EmptyHands(friend);
                        if (InBag(better)) Game.Instance.Player.Inventory.Remove(better);
                        one.Body.PrimaryHand.InsertItem(better);
                        foreach (object w in Frames(2)) yield return w;
                        var step = new JObject { ["condition"] = (string)FullState(better)["condition"] ?? "Normal", ["owner"] = ProductItems.BatteredOwner(better)?.UniqueId, ["sellPrice"] = Game.Instance.Vendor.GetItemSellPrice(better) };
                        // A natural 3 misfires only for a gun that counts as Broken in these hands.
                        SetState(better, StateOf(1, "Normal"));
                        Fight(one, mark);
                        Game.Instance.IsPaused = false;
                        foreach (object w in FireHeld(one, mark, step, "naturalThree", 3)) yield return w;
                        Game.Instance.IsPaused = true;
                        foreach (UnitEntityData two in new[] { one, mark }) { two.Commands.InterruptAll(true); two.CombatState.LeaveCombat(); }
                        Game.Instance.Player.UpdateIsInCombat();
                        step["conditionAfter"] = (string)FullState(better)["condition"];
                        SetState(better, StateOf(1, "Normal"));
                        row[who] = step;
                        Expect((string)step["owner"] == shooter.UniqueId && (long)step["sellPrice"] == scrap, "the upgraded battered pistol lost its owner or became worth more: " + step);
                    }
                    // Loaded lead misfires on 1 in sound hands and on 1 to 5 when the gun counts as Broken.
                    Expect((string)row["owner"]["conditionAfter"] == "Normal" && (string)row["ownerAgain"]["conditionAfter"] == "Normal" && (string)row["friend"]["conditionAfter"] != "Normal",
                        "the upgraded battered pistol is not sound for its owner and Broken for others: " + row);
                    EmptyHands(shooter);
                    EmptyHands(friend);
                }
                foreach (UnitEntityData one in new[] { shooter, friend }) observer.Shooters.Remove(one);
                TakeAway(shooter, friend, mark);
            }
            finally
            {
                ammunition.Dispose();
                Restore(silenced);
            }
        }

        private static JObject PairBeforeTheSave(UnitEntityData unit)
        {
            HandsEquipmentSet[] sets = unit.Body.HandsEquipmentSets.Take(2).ToArray();
            // As it reads from a file, so that both sides of a save compare alike.
            return JObject.Parse(new JObject { ["first set, main hand"] = Held((ItemEntityWeapon)sets[0].PrimaryHand.MaybeItem), ["first set, off hand"] = Held((ItemEntityWeapon)sets[0].SecondaryHand.MaybeItem),
                ["second set, main hand"] = Held((ItemEntityWeapon)sets[1].PrimaryHand.MaybeItem), ["second set, off hand"] = Held((ItemEntityWeapon)sets[1].SecondaryHand.MaybeItem) }.ToString());
        }

        private static IEnumerable<string> PairLoads(JObject pair) => pair.Properties().Select(value => (string)value.Value["load"]);

        private IEnumerator<object> CraftedPairSaveSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Game.Instance.Player.GainMoney(50000);
            Setting("CraftingTakesNoTime", false);
            Setting("CraftingCostsNoGold", false);
            EmptyHands(main);
            main.Body.CurrentHandEquipmentSetIndex = 0;
            ItemEntityWeapon a = Give(Firearm("Pistol")), b = Give(Firearm("Pistol"));
            LoadRound(a);
            LoadDragonsBreath(b, "FlareCartridge");
            Hands(main)[0].InsertItem(b);
            Hands(main)[1].InsertItem(a);
            var row = new JObject();
            Record["order"] = row;
            foreach (object w in PressCraft(row, main, CraftData("KMGMagicFirearms"), null, CraftedCopy(a.Blueprint, "Enhancement1"), a)) yield return w;
            IList projects = Projects(main, out object timer);
            Expect(projects.Count == 1 && ReferenceEquals(Member(projects[0], "UpgradeItem"), a) && ReferenceEquals(Hands(main)[1].MaybeItem, a), "the equipped off-hand pistol was not ordered: " + row);
            ItemEntityWeapon c = Give(Firearm("Pistol")), d = Give(Firearm("Pistol"));
            LoadRound(c);
            LoadDragonsBreath(d, "FlareCartridge");
            HandsEquipmentSet other = main.Body.HandsEquipmentSets[1];
            other.PrimaryHand.InsertItem(c);
            other.SecondaryHand.InsertItem(d);
            foreach (object w in Frames(2)) yield return w;
            JObject pair = PairBeforeTheSave(main);
            Record["immediatelyBeforeTheSave"] = pair;
            Expect(PairLoads(pair).SequenceEqual(new[] { "FlareCartridge", "LooseBasic", "LooseBasic", "FlareCartridge" }) && pair.Properties().All(value => value.Value["tokens"].Count() == 1), "the pistols are not loaded as they should be saved: " + pair);
            System.IO.File.WriteAllText(StateFile("kmgpair"), pair.ToString(Newtonsoft.Json.Formatting.None));
        }

        private IEnumerator<object> CraftedPairSaveCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ModifiableValue arcana = main.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue += 60 - arcana.ModifiedValue;
            Setting("CraftingTakesNoTime", false);
            try
            {
                IList projects = Projects(main, out object timer);
                HandSlot[] hands = Hands(main);
                var before = (ItemEntityWeapon)hands[1].MaybeItem;
                var sibling = (ItemEntityWeapon)hands[0].MaybeItem;
                var row = new JObject { ["projects"] = projects.Count, ["inputIsTheOneInTheHand"] = projects.Count == 1 && ReferenceEquals(Member(projects[0], "UpgradeItem"), before), ["loads"] = new JArray(LoadedWith(sibling), LoadedWith(before)) };
                Record["loaded"] = row;
                JObject saved = JObject.Parse(System.IO.File.ReadAllText(StateFile("kmgpair"))), loaded = PairBeforeTheSave(main);
                Record["saved"] = saved;
                Record["afterTheLoad"] = loaded;
                Expect(JToken.DeepEquals(saved, loaded) && PairLoads(loaded).SequenceEqual(new[] { "FlareCartridge", "LooseBasic", "LooseBasic", "FlareCartridge" }), "a round changed in the save: " + loaded);
                Expect((bool)row["inputIsTheOneInTheHand"], "after the load the order is not for the pistol in the off hand: " + row);
                JObject one = Held(before), two = Held(sibling);
                for (int rest = 0; rest < 6 && projects.Count > 0; rest++) RestDays(main, 5);
                var made = hands[1].MaybeItem as ItemEntityWeapon;
                row["finished"] = made == null ? null : Held(made);
                row["sibling"] = Held((ItemEntityWeapon)hands[0].MaybeItem);
                Expect(projects.Count == 0 && made != null && ReferenceEquals(made.Blueprint, CraftedCopy(Firearm("Pistol"), "Enhancement1")) && JToken.DeepEquals(one, row["finished"]) && JToken.DeepEquals(two, row["sibling"]) && ReferenceEquals(hands[0].MaybeItem, sibling),
                    "the order did not finish in its own hand after the load: " + row);
                JObject finished = PairBeforeTheSave(main);
                Record["afterTheWork"] = finished;
                Expect(JToken.DeepEquals(saved, finished), "a round changed with the finished work: " + finished);
            }
            finally { arcana.BaseValue = skill; }
            yield return null;
        }
    }
}
