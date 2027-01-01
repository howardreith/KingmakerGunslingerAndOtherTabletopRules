using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedRestoreFailures": a paid upgrade of a pistol that is in the hand, or bonded to its crafter, fails while the new
    /// pistol is taking its place. The undo itself meets a second error in some cases. Every case is checked at the button and
    /// at the end of a timed project, and a timed one is then finished or cancelled.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BondBuff = "1efa689e594ca82428b8fff1a739c9be#CraftMagicItems(bondedItem)";

        private static object BondOf(UnitEntityData caster) => CraftCall("GetBondedItemComponentForCaster", caster.Descriptor, false);

        private static object Bonded(UnitEntityData caster, string name)
        {
            object bond = BondOf(caster);
            return bond == null ? null : BondField(bond, name).GetValue(bond);
        }

        /// <summary>Both at once: with one of them left the crafting mod answers the next change of equipment.</summary>
        private static void Unbind(UnitEntityData caster)
        {
            object bond = BondOf(caster);
            if (bond == null) return;
            BondField(bond, "ownerItem").SetValue(bond, null);
            BondField(bond, "everyoneElseItem").SetValue(bond, null);
        }

        private IEnumerator<object> CraftedRestoreFailures()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var kept = new HashSet<ItemEntity>(bag);
            HandSlot hand = caster.Body.PrimaryHand;
            ItemEntity worn = hand.MaybeItem;
            if (worn != null) hand.RemoveItem();
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana);
            int skill = arcana.BaseValue;
            arcana.BaseValue = 60;
            object settings = CraftSettings();
            FieldInfo instant = settings.GetType().GetField("CraftingTakesNoTime", CraftAny), free = settings.GetType().GetField("CraftingCostsNoGold", CraftAny);
            bool instantBefore = (bool)instant.GetValue(settings), freeBefore = (bool)free.GetValue(settings), bondBefore = BondOf(caster) != null;
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            instant.SetValue(settings, true);
            free.SetValue(settings, false);
            IList projects = Projects(caster, out object timer);
            IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            BlueprintItemWeapon plain = Firearm("Pistol"), copy = CraftedCopy(plain, "Enhancement1");
            // A weapon that was bonded and upgraded before is a copy itself by now.
            BlueprintItemWeapon further = CraftedCopy(copy, "Flaming"), first = copy;
            const string Moved = "It is unchanged, but it is in the inventory now and no longer equipped.";
            Action clean = () =>
            {
                Unbind(caster);
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                if (hand.HasItem) hand.RemoveItem();
                foreach (ItemEntity left in bag.Where(value => !kept.Contains(value)).ToArray()) bag.Remove(left);
            };
            // "same": the crafter's own and everybody else's view of the bonded item are one item, as right after the bonding.
            // "earlier": it was upgraded since, so for everybody else it is still the plain item, which is in no bag.
            string[] bonds = { "none", "same", "earlier" };
            var cases = new[] { new { Place = "hand", Fault = "entered" }, new { Place = "hand", Fault = "stuck" }, new { Place = "hand", Fault = "unslotted" }, new { Place = "hand", Fault = "stored" },
                new { Place = "bag", Fault = "removed" }, new { Place = "bag", Fault = "restoring" }, new { Place = "bag", Fault = "blocked" } };
            try
            {
                foreach (string how in new[] { "button", "project, then finished", "project, then cancelled" })
                    foreach (string bond in bonds)
                        foreach (var test in cases)
                        {
                            bool timed = how != "button", equipped = test.Place == "hand", done = test.Fault == "stored", moved = test.Fault == "unslotted";
                            if (done && how == "project, then cancelled") continue;
                            string key = how + "/" + bond + "/" + test.Place + "/" + test.Fault;
                            var row = new JObject();
                            Record[key] = row;
                            BlueprintItemWeapon original = bond == "earlier" ? first : plain;
                            copy = bond == "earlier" ? further : first;
                            ItemEntityWeapon pistol = Give(original), twin = Give(original);
                            LoadRound(pistol);
                            Infuse(pistol, caster, 8, 0);
                            if (equipped) hand.InsertItem(pistol);
                            if (bond != "none")
                            {
                                CraftCall("BondWithObject", caster, pistol);
                                if (bond == "earlier") BondField(BondOf(caster), "everyoneElseItem").SetValue(BondOf(caster), new ItemEntityWeapon(plain));
                            }
                            ItemEntityWeapon made = timed ? new ItemEntityWeapon(copy) : null;
                            made?.Identify();
                            object project = timed ? Commission(caster, pistol, made, 110, 1, "KMGMagicFirearms") : null;
                            JObject records = Held(pistol);
                            Books before = Books.Read(caster, pistol, twin);
                            CraftPress.Arm(test.Fault, copy);
                            CraftPress.Originals.Add(pistol);
                            Exception seen = null;
                            if (timed)
                            {
                                CraftPress.Said.Clear();
                                try { Work(caster); } catch (TargetInvocationException exception) { seen = exception.InnerException; }
                                row["thrown"] = CraftPress.Thrown;
                                row["said"] = new JArray(CraftPress.Said);
                                row["seenByCraftingMod"] = seen?.Message;
                                CraftPress.Point = null;
                            }
                            else foreach (object w in PressCraft(row, caster, CraftData("KMGMagicFirearms"), null, copy, pistol)) yield return w;
                            Books after = Books.Read(caster, pistol, twin);
                            string[] different = before.Differences(after);
                            if (!timed) made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => value.Blueprint == copy);
                            string note = project == null ? null : (string)Member(project, "LastMessage") ?? "";
                            row["different"] = new JArray(different);
                            row["paid"] = before.Money - after.Money;
                            row["original"] = new JObject { ["inBag"] = InBag(pistol), ["inHand"] = ReferenceEquals(hand.MaybeItem, pistol), ["records"] = Held(pistol) };
                            row["result"] = made == null ? null : new JObject { ["inBag"] = InBag(made), ["inHand"] = ReferenceEquals(hand.MaybeItem, made), ["tokens"] = Tokens(made).Length, ["infused"] = Infusion(made) != null };
                            row["bondNames"] = bond == "none" ? null : ReferenceEquals(Bonded(caster, "ownerItem"), pistol) ? "original" : made != null && ReferenceEquals(Bonded(caster, "ownerItem"), made) ? "result" : "something else";
                            row["project"] = project == null ? null : new JObject { ["kept"] = projects.Contains(project), ["indexed"] = ReferenceEquals(index[pistol], project), ["note"] = note };
                            string told = string.Join("\n", CraftPress.Said);
                            Expect((int)row["thrown"] >= (test.Fault == "stuck" || test.Fault == "unslotted" ? 2 : 1) && seen == null, key + ": the seeded fault did not work: " + row);
                            if (done)
                                Expect(made != null && ReferenceEquals(hand.MaybeItem, made) && !InBag(pistol) && JToken.DeepEquals(records, Held(made)) && (string)row["bondNames"] == (bond == "none" ? null : "result") &&
                                    (timed ? projects.Count == 0 && !index.Contains(pistol) : (long)row["paid"] > 0 && !told.Contains(GuardRefund)), key + ": the delivered pistol is not complete: " + row);
                            else
                            {
                                // A slot that refuses the original changes where it is and nothing else.
                                Expect(moved ? different.Except(new[] { "weapon sets" }).All(value => value.StartsWith("item records", StringComparison.Ordinal)) && !hand.HasItem && InBag(pistol)
                                        : different.Length == 0, key + ": the failed upgrade was not undone: " + row);
                                Expect(JToken.DeepEquals(records, Held(pistol)) && (made == null || !InBag(made) && Tokens(made).Length == 0 && Infusion(made) == null) && bag.Count(copy) == 0 && (bond == "none" || (string)row["bondNames"] == "original"),
                                    key + ": the pistol, its records or its bond did not come back: " + row);
                                string line = timed ? note : told;
                                Expect(line.Contains(moved ? Moved : "It is unchanged.") && (timed ? line.Contains("The project is kept") && (bool)row["project"]["kept"] && (bool)row["project"]["indexed"] : line.Contains(GuardRefund)),
                                    key + ": the player is not told what happened: " + row);
                            }

                            // The player goes on: the work is done the next day, or the order is given up.
                            if (timed && !done)
                            {
                                long purse = Game.Instance.Player.Money;
                                if (how.EndsWith("finished", StringComparison.Ordinal))
                                {
                                    Work(caster);
                                    row["nextDay"] = new JObject { ["left"] = projects.Count, ["original"] = InBag(pistol), ["inBag"] = InBag(made), ["inHand"] = ReferenceEquals(hand.MaybeItem, made), ["records"] = Held(made), ["copies"] = bag.Count(copy),
                                        ["bondNamesIt"] = bond == "none" ? (bool?)null : ReferenceEquals(Bonded(caster, "ownerItem"), made), ["paidAgain"] = purse - Game.Instance.Player.Money };
                                    Expect(projects.Count == 0 && !index.Contains(pistol) && !InBag(pistol) && InBag(made) && bag.Count(copy) == 1 && ReferenceEquals(hand.MaybeItem, made) == (equipped && !moved) && JToken.DeepEquals(records, row["nextDay"]["records"]) &&
                                        (bond == "none" || (bool)row["nextDay"]["bondNamesIt"]) && (long)row["nextDay"]["paidAgain"] == 0, key + ": the next day did not finish the upgrade: " + row);
                                }
                                else
                                {
                                    CraftCall("CancelCraftingProject", project);
                                    row["refund"] = Game.Instance.Player.Money - purse;
                                    Expect((long)row["refund"] == 110 && projects.Count == 0 && !index.Contains(pistol) && InBag(pistol) && JToken.DeepEquals(records, Held(pistol)) && (bond == "none" || ReferenceEquals(Bonded(caster, "ownerItem"), pistol)), key + ": the order was not refunded: " + row);
                                }
                            }
                            // At the button the player simply presses again.
                            if (!timed && !done)
                            {
                                long purse = Game.Instance.Player.Money;
                                var again = new JObject();
                                row["again"] = again;
                                foreach (object w in PressCraft(again, caster, CraftData("KMGMagicFirearms"), null, copy, pistol)) yield return w;
                                made = bag.OfType<ItemEntityWeapon>().SingleOrDefault(value => value.Blueprint == copy);
                                again["paid"] = purse - Game.Instance.Player.Money;
                                again["original"] = InBag(pistol);
                                again["inHand"] = made != null && ReferenceEquals(hand.MaybeItem, made);
                                again["bondNamesIt"] = bond == "none" ? (bool?)null : made != null && ReferenceEquals(Bonded(caster, "ownerItem"), made);
                                Expect(made != null && !InBag(pistol) && (bool)again["inHand"] == (equipped && !moved) && JToken.DeepEquals(records, Held(made)) && (long)again["paid"] > 0 && (bond == "none" || (bool)again["bondNamesIt"]), key + ": pressing again did not upgrade it once: " + row);
                            }
                            Expect(InBag(twin) && Tokens(twin).Length == 0, key + ": the identical second pistol was touched: " + row);
                            clean();
                        }
            }
            finally
            {
                CraftPress.Point = null;
                clean();
                var buff = (BlueprintBuff)ResourcesLibrary.TryGetBlueprint(BondBuff);
                if (!bondBefore && buff != null && caster.Descriptor.Buffs.HasFact(buff)) caster.Descriptor.RemoveFact(buff);
                if (worn != null) hand.InsertItem(worn);
                arcana.BaseValue = skill;
                instant.SetValue(settings, instantBefore);
                free.SetValue(settings, freeBefore);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }
    }
}
