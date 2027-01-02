using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "craftedMissingMembers": a crafting mod that lacks one member this mod needs to follow an order to its end, or has two
    /// that fit. This mod's own search runs on a class without the member, or on one with two, and its real patches are
    /// attached again. Orders that were paid before must wait and stay refundable, new ones must cost nothing, and ordinary
    /// crafting must go on. The installed crafting mod itself is not changed.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Two methods of each name, both of the shape this mod looks for.</summary>
        private static class TwoOfEach
        {
            private static void WorkOnProjects(UnitDescriptor caster, bool returning) { }
            private static void WorkOnProjects(UnitDescriptor caster, int returning) { }
            private static void AddBattleLogMessage(string text, object tooltip, UnityEngine.Color? color) { }
            private static void AddBattleLogMessage(string text, object tooltip, bool color) { }
        }

        private static string soughtMember;
        private static Type soughtIn;

        private static void SeekElsewhere(ref Type __0, string __1) { if (__1 == soughtMember) __0 = soughtIn; }

        /// <summary>Takes all of this mod's patches off the crafting mod and attaches them again as at the start of the game.</summary>
        private static void ReinstallSupport()
        {
            Type coordinator = Product(CoordinatorType);
            object contract = coordinator.GetField("_contract", CraftAny).GetValue(null);
            Type harmony = ((FieldInfo)Member(contract, "HarmonyInstanceField")).FieldType;
            string owner = (string)coordinator.GetField("HarmonyOwner", CraftAny).GetValue(null);
            MethodInfo unpatch = harmony.GetMethods().Single(value => value.Name == "UnpatchAll" && value.GetParameters().Length == 1);
            foreach (string group in new[] { "", ".reforge-panel", ".transmute-panel", ".reforged-ability", ".reforged-description" }) unpatch.Invoke(Activator.CreateInstance(harmony, owner + group), new object[] { owner + group });
            coordinator.GetField("_patched", CraftAny).SetValue(null, false);
            coordinator.GetMethod("InstallPatches", CraftAny).Invoke(null, new[] { contract });
        }

        private static JObject SupportLimits()
        {
            object now = Product("KingmakerGunslinger.CraftMagicItemsCompatibility.CraftMagicItemsCompatibilityStatusRegistry").GetProperty("Current", CraftAny).GetValue(null, null);
            Type guard = Product(GuardType), conversions = Product(ConversionGuardType);
            return new JObject { ["projectsOff"] = (string)guard.GetProperty("ProjectsOff", CraftAny).GetValue(null), ["upgradesOff"] = (string)guard.GetProperty("UpgradesOff", CraftAny).GetValue(null), ["reforgeOff"] = (string)conversions.GetProperty("ReforgeOff", CraftAny).GetValue(null),
                ["transmuteOff"] = (string)conversions.GetProperty("TransmuteOff", CraftAny).GetValue(null), ["shown"] = (string)Member(now, "Display") };
        }

        private IEnumerator<object> CraftedMissingMembers()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            ModifiableValue arcana = caster.Stats.GetStat(StatType.SkillKnowledgeArcana), world = caster.Stats.GetStat(StatType.SkillKnowledgeWorld);
            int arcanaBefore = arcana.BaseValue, worldBefore = world.BaseValue;
            arcana.BaseValue = world.BaseValue = 60;
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(500000);
            bool instantBefore = (bool)Member(CraftSettings(), "CraftingTakesNoTime"), freeBefore = (bool)Member(CraftSettings(), "CraftingCostsNoGold");
            Setting("CraftingCostsNoGold", false);
            IList projects = Projects(caster, out object timer), creations = (IList)CraftMain().GetField("ItemCreationProjects", CraftAny).GetValue(null);
            IDictionary index = (IDictionary)CraftMain().GetField("ItemUpgradeProjects", CraftAny).GetValue(null);
            const string Arms = "ArmsAndArmor", Guns = "KMGMagicFirearms";
            BlueprintItemWeapon pistolKind = Firearm("Pistol"), copy = CraftedCopy(pistolKind, "Enhancement1"), musketKind = Firearm("Musket"), musket = CraftedCopy(musketKind, "Enhancement1");
            BlueprintItemWeapon sword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword"), better = CraftedCopy(sword, "Enhancement1");
            Func<object, string> note = project => (string)Member(project, "LastMessage") ?? "";
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.MissingMembers");
            var seek = new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("SeekElsewhere", CraftAny));
            Type guard = Product(GuardType);
            harmony.Patch(guard.GetMethod("Field", CraftAny), seek);
            harmony.Patch(guard.GetMethod("Method", CraftAny), seek);
            JObject complete = SupportLimits();
            Record["as installed"] = complete;
            Action clean = () =>
            {
                CraftPress.Point = null;
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
            };
            var cases = new[]
            {
                new { Member = (string)null, In = (Type)null }, new { Member = "WorkOnProjects", In = typeof(object) }, new { Member = "WorkOnProjects", In = typeof(TwoOfEach) },
                new { Member = "ItemUpgradeProjects", In = typeof(object) }, new { Member = "ItemCreationProjects", In = typeof(object) }, new { Member = "AddBattleLogMessage", In = typeof(object) },
                new { Member = "AddBattleLogMessage", In = typeof(TwoOfEach) }, new { Member = "ownerItem", In = typeof(object) }, new { Member = (string)null, In = (Type)null }
            };
            int number = 0;
            try
            {
                foreach (var test in cases)
                {
                    string key = test.Member == null ? "complete " + number : test.Member + (test.In == typeof(object) ? " missing" : " twice");
                    number++;
                    var row = new JObject();
                    Record[key] = row;
                    bool whole = test.Member == null, bonds = test.Member == "ownerItem", creates = whole || bonds;

                    // Paid while the crafting mod was still the known one.
                    ItemEntityWeapon away = Give(pistolKind), sibling = Give(pistolKind), near = Give(musketKind), plain = Give(sword);
                    LoadRound(away);
                    LoadRound(near);
                    var results = new[] { new ItemEntityWeapon(copy), new ItemEntityWeapon(musket), new ItemEntityWeapon(copy), new ItemEntityWeapon(better) };
                    foreach (ItemEntityWeapon result in results) result.Identify();
                    object lost = Commission(caster, away, results[0], 130, 1, Guns), upgrade = Commission(caster, near, results[1], 110, 1, Guns), fresh = Commission(caster, null, results[2], 120, 1, Guns), ordinary = Commission(caster, plain, results[3], 100, 1, Arms);
                    bag.Remove(away);
                    JObject nearBefore = Held(near), awayBefore = Held(away);

                    soughtMember = test.Member;
                    soughtIn = test.In;
                    ReinstallSupport();
                    JObject limits = SupportLimits();
                    row["support"] = limits;
                    string missing = bonds ? "BondedItemComponent.ownerItem" : test.Member;
                    Expect((string)limits["upgradesOff"] == missing && (string)limits["projectsOff"] == (creates ? null : missing) && (whole ? JToken.DeepEquals(limits, complete) : ((string)limits["shown"]).StartsWith("active, but off with this version: " + (bonds ? "upgrades of" : "crafting of") + " this mod's items", StringComparison.Ordinal)),
                        key + ": the support is not what the missing member asks for: " + limits);

                    // The crafting mod finishes one project in a day. After four rests all that can be finished is; what must wait is
                    // looked at after each of them.
                    CraftPress.Said.Clear();
                    for (int rest = 1; rest <= 4; rest++)
                    {
                        Exception seen = null;
                        // Twice at the same hour, as when two characters rest.
                        try { RestDays(caster, 1); Kingmaker.Controllers.Rest.RestController.ApplyRest(caster.Descriptor); } catch (Exception exception) { seen = exception; }
                        bool nearDone = !InBag(near), freshDone = !projects.Contains(fresh), last = rest == 4;
                        var step = new JObject
                        {
                            ["error"] = seen?.Message, ["lost"] = new JObject { ["kept"] = projects.Contains(lost), ["sameOriginal"] = ReferenceEquals(Member(lost, "UpgradeItem"), away), ["indexed"] = ReferenceEquals(index[away], lost), ["note"] = note(lost), ["resultInBag"] = InBag(results[0]) },
                            ["upgrade"] = new JObject { ["kept"] = projects.Contains(upgrade), ["indexed"] = ReferenceEquals(index[near], upgrade), ["originalInBag"] = InBag(near), ["resultInBag"] = InBag(results[1]), ["note"] = note(upgrade) },
                            ["creation"] = new JObject { ["kept"] = projects.Contains(fresh), ["listed"] = creations.Contains(fresh), ["made"] = bag.Count(copy), ["note"] = note(fresh) },
                            ["ordinary"] = new JObject { ["kept"] = projects.Contains(ordinary), ["originalInBag"] = InBag(plain), ["resultInBag"] = InBag(results[3]) },
                            ["sibling"] = new JObject { ["inBag"] = InBag(sibling), ["tokens"] = Tokens(sibling).Length }
                        };
                        row["rest " + rest] = step;
                        Expect(seen == null && projects.Contains(lost) && (bool)step["lost"]["sameOriginal"] && (bool)step["lost"]["indexed"] && !InBag(results[0]) && JToken.DeepEquals(awayBefore, Held(away)) && InBag(sibling) && Tokens(sibling).Length == 0,
                            key + ": the order for the missing pistol did not wait for it: " + step);
                        Expect((last ? nearDone == whole : whole || !nearDone) && projects.Contains(upgrade) == !nearDone && InBag(results[1]) == nearDone && JToken.DeepEquals(nearBefore, Held(nearDone ? results[1] : near)) && (nearDone || (bool)step["upgrade"]["indexed"]), key + ": the reachable musket: " + step);
                        Expect((last ? freshDone == creates : creates || !freshDone) && bag.Count(copy) == (freshDone ? 1 : 0) && (freshDone || creations.Contains(fresh)), key + ": the new pistol: " + step);
                        Expect(projects.Contains(ordinary) ? !last && InBag(plain) && !InBag(results[3]) : !InBag(plain) && InBag(results[3]), key + ": the ordinary longsword was not finished: " + step);
                    }
                    row["said"] = new JArray(CraftPress.Said);
                    Func<BlueprintItemWeapon, int> announced = item => CraftPress.Said.Count(value => value.Contains("has completed crafting <b>" + item.Name + "</b>"));
                    row["announced"] = new JObject { ["pistol"] = announced(copy), ["musket"] = announced(musket), ["longsword"] = announced(better) };
                    Expect(announced(copy) == (creates ? 1 : 0) && announced(musket) == (whole ? 1 : 0) && announced(better) == 1, key + ": the player is told of something that is not finished: " + row["said"]);
                    row["toldThatItWaits"] = CraftPress.Said.Count(value => value.Contains(note(lost)));
                    // The new pistol waits with the same words if nothing can be made.
                    Expect(note(lost).Length > 0 && note(fresh) == (creates ? "" : note(lost)) && (int)row["toldThatItWaits"] == (creates ? 4 : 8), key + ": a waiting order is not announced once a rest: " + row["said"]);
                    string waits = whole ? "Waiting for the original" : "You can cancel the project for a refund.";
                    Expect(note(lost).Contains(waits) && (whole || note(upgrade).Contains(waits)), key + ": a waiting order does not say so: " + row);

                    // The other event that gives time: those who wait in the capital when the party arrives. The crafter is put on
                    // that list for the moment; the game's own part does nothing while the flag of its capital is not set.
                    {
                        ItemEntityWeapon blunt = Give(sword), sharp = new ItemEntityWeapon(better);
                        object arrivalWork = Commission(caster, blunt, sharp, 90, 1, Arms);
                        var arrival = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.TempMapCode.Capital.CapitalCompanionLogic>();
                        arrival.EnableFlag = UnityEngine.ScriptableObject.CreateInstance<BlueprintUnlockableFlag>();
                        Game.Instance.AdvanceGameTime(TimeSpan.FromDays(1));
                        Game.Instance.Player.RemoteCompanions.Add(caster);
                        Exception seen = null;
                        try { arrival.OnFactActivate(); } catch (Exception exception) { seen = exception; }
                        finally { Game.Instance.Player.RemoteCompanions.RemoveAll(value => value.Value == caster); }
                        row["capital"] = new JObject { ["error"] = seen?.Message, ["ordinaryDone"] = !projects.Contains(arrivalWork) && InBag(sharp) && !InBag(blunt), ["lostKept"] = projects.Contains(lost) && ReferenceEquals(Member(lost, "UpgradeItem"), away) && !InBag(results[0]),
                            ["upgradeKept"] = projects.Contains(upgrade), ["creationKept"] = projects.Contains(fresh), ["sibling"] = InBag(sibling) && Tokens(sibling).Length == 0 };
                        Expect(seen == null && (bool)row["capital"]["ordinaryDone"] && (bool)row["capital"]["lostKept"] && (bool)row["capital"]["upgradeKept"] == !whole && (bool)row["capital"]["creationKept"] == !creates && (bool)row["capital"]["sibling"] && InBag(near) == !whole,
                            key + ": the arrival in the capital: " + row["capital"]);
                        if (InBag(sharp)) bag.Remove(sharp);
                    }

                    // New orders at the crafting mod's own button.
                    Setting("CraftingTakesNoTime", true);
                    var orders = new JObject();
                    row["new orders"] = orders;
                    ItemEntityWeapon second = Give(pistolKind), blade = Give(sword);
                    LoadRound(second);
                    foreach (var order in new[] { new { Key = "upgrade a pistol", Data = Guns, Result = copy, Source = second, Allowed = whole }, new { Key = "make a musket", Data = Guns, Result = musket, Source = (ItemEntityWeapon)null, Allowed = creates }, new { Key = "upgrade a longsword", Data = Arms, Result = better, Source = blade, Allowed = true } })
                    {
                        var step = new JObject();
                        orders[order.Key] = step;
                        long purse = Game.Instance.Player.Money;
                        int had = bag.Count(order.Result);
                        foreach (object w in PressCraft(step, caster, CraftData(order.Data), null, order.Result, order.Source)) yield return w;
                        step["paid"] = purse - Game.Instance.Player.Money;
                        step["made"] = bag.Count(order.Result) - had;
                        Expect(order.Allowed ? (int)step["made"] == 1 && (long)step["paid"] > 0 : (string)step["button"] == null && (int)step["made"] == 0 && (long)step["paid"] == 0 && step["labels"].Any(value => ((string)value).Contains("with this version of the crafting mod, because the cost could be lost")) && (order.Source == null || InBag(order.Source)),
                            key + ", " + order.Key + ": " + step);
                    }
                    Setting("CraftingTakesNoTime", false);

                    // Work that gets past all of this is stopped before it replaces anything.
                    if (!whole)
                    {
                        ItemEntityWeapon third = Give(pistolKind), never = new ItemEntityWeapon(copy);
                        LoadRound(third);
                        Books before = Books.Read(caster, third);
                        Exception stopped = null;
                        try { CraftCall("CraftItem", never, third); } catch (TargetInvocationException exception) { stopped = exception.InnerException; }
                        string[] different = before.Differences(Books.Read(caster, third));
                        row["direct replacement"] = new JObject { ["stopped"] = stopped?.Message, ["different"] = new JArray(different) };
                        Expect(stopped != null && different.Length == 0 && !InBag(never), key + ": a replacement nobody watched was not stopped: " + row["direct replacement"]);
                    }

                    // Giving the orders up returns what was paid, once.
                    var refunds = new JObject();
                    row["refunds"] = refunds;
                    foreach (var order in new[] { new { Key = "missing pistol", Project = lost, Cost = 130 }, new { Key = "musket", Project = upgrade, Cost = 110 }, new { Key = "new pistol", Project = fresh, Cost = 120 } })
                    {
                        if (!projects.Contains(order.Project)) continue;
                        long purse = Game.Instance.Player.Money;
                        CraftCall("CancelCraftingProject", order.Project);
                        refunds[order.Key] = Game.Instance.Player.Money - purse;
                        Expect((long)refunds[order.Key] == order.Cost && !projects.Contains(order.Project), key + ": cancelling the " + order.Key + " returned " + refunds[order.Key]);
                    }
                    Expect(projects.Count == 0 && !index.Contains(away) && !index.Contains(near) && !creations.Contains(fresh) && refunds.Count == (whole ? 1 : bonds ? 2 : 3), key + ": something is left of the cancelled orders: " + row);
                    clean();
                }
            }
            finally
            {
                soughtMember = null;
                harmony.UnpatchAll("KmgLoaderCompatHarness.MissingMembers");
                ReinstallSupport();
                clean();
                Setting("CraftingTakesNoTime", instantBefore);
                Setting("CraftingCostsNoGold", freeBefore);
                arcana.BaseValue = arcanaBefore;
                world.BaseValue = worldBefore;
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
            Record["afterwards"] = SupportLimits();
            Expect(JToken.DeepEquals(complete, Record["afterwards"]), "the support did not come back complete: " + Record["afterwards"]);
        }
    }
}
