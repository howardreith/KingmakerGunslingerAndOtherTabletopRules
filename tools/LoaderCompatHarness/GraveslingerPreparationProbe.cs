using System;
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
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS10: Ghostbane Bullets as items. Preparing them through the ability and its question, stacks of two makers in the inventory,
    /// the stash and a shop, what each barrel holds, the end of the 24 hours, rest, retraining and a save.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string GraveContent = "KingmakerGunslinger.Graveslinger.GraveslingerBlueprints", GraveMark = "KingmakerGunslinger.Graveslinger.GhostbaneMark",
            GraveRecordType = "KingmakerGunslinger.Graveslinger.GhostbaneRecord", GravePreparation = "KingmakerGunslinger.Graveslinger.GhostbanePreparation",
            GraveRuntime = "KingmakerGunslinger.Graveslinger.GhostbaneRuntime", GraveStock = "KingmakerGunslinger.Graveslinger.GhostbaneStock";

        private static object Grave(string member) => ProductStatic(GraveContent, member);

        private static BlueprintItem GraveBullet => (BlueprintItem)Grave("Bullet");

        private static BlueprintArchetype Graveslinger => (BlueprintArchetype)Grave("Archetype");

        private static object GraveBarrel(int barrel) => Product(GraveMark).GetMethod("Barrel", Any).Invoke(null, new object[] { barrel });

        private static object GraveRead(object mark, ItemEntity item) => mark.GetType().GetMethod("Read", Any).Invoke(mark, new object[] { item });

        private static object GraveRecord(string maker, long expiry) =>
            Product(GraveRecordType).GetConstructors(Any).Single(value => value.GetParameters().Length == 2).Invoke(new object[] { maker, expiry });

        private static long GraveNow => Game.Instance.Player.GameTime.Ticks;

        private static JObject GraveStack(ItemEntity stack)
        {
            object record = GraveRead(ProductStatic(GraveMark, "Stack"), stack);
            return new JObject
            {
                ["count"] = stack.Count, ["maker"] = record == null ? null : GraveName((string)Member(record, "MakerId")),
                ["minutesLeft"] = record == null ? null : (JToken)Math.Round(TimeSpan.FromTicks((long)Member(record, "ExpiryTicks") - GraveNow).TotalMinutes, 1)
            };
        }

        private static string GraveName(string id) => Game.Instance.Player.AllCharacters.FirstOrDefault(unit => unit.UniqueId == id)?.CharacterName ?? "absent";

        private static ItemEntity[] GraveItems(ItemsCollection collection) => collection.Items.Where(item => ReferenceEquals(item.Blueprint, GraveBullet)).ToArray();

        private static JArray GraveStacks(ItemsCollection collection) => new JArray(GraveItems(collection).Select(item => (object)GraveStack(item)).ToArray());

        private static string GraveLine(JToken stacks) => string.Join("; ", stacks.Select(value => value["count"] + " by " + (string)value["maker"]).OrderBy(value => value, StringComparer.Ordinal).ToArray());

        private static JObject GraveStock2() => new JObject
        {
            ["leadBalls"] = Game.Instance.Player.Inventory.Count(Ammo("LeadBall")), ["powder"] = Game.Instance.Player.Inventory.Count(Ammo("BlackPowder")), ["stacks"] = GraveStacks(Game.Instance.Player.Inventory),
            ["minutes"] = Math.Round(Game.Instance.Player.GameTime.TotalMinutes, 1)
        };

        /// <summary>What both barrels hold, and the sentence about a prepared bullet in each.</summary>
        private static string GraveBarrels(ItemEntityWeapon gun)
        {
            object state = GraveState(gun);
            MethodInfo describe = Product(GraveRuntime).GetMethod("DescribeBarrel", Any);
            bool two = Member(state, "Barrels") != null || gun.Blueprint.name.IndexOf("DoubleBarreled", StringComparison.Ordinal) >= 0;
            return string.Join(" | ", Enumerable.Range(0, two ? 2 : 1).Select(barrel =>
                (bool)state.GetType().GetMethod("IsBarrelEmpty", Any).Invoke(state, new object[] { barrel }) ? "empty" :
                    (string)describe.Invoke(null, new[] { gun, state, (object)barrel }) ?? "ordinary").ToArray());
        }

        private static object GraveState(ItemEntityWeapon gun)
        {
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            var arguments = new object[] { gun, null, null };
            MethodInfo read = service.GetType().GetMethods(Any).Single(method => method.Name == "TryGetExisting" && method.GetParameters().Length == 3);
            if (!(bool)read.Invoke(service, arguments)) throw new InvalidOperationException("the firearm has no state: " + arguments[2]);
            return Member(Member(arguments[1], "Repository"), "State");
        }

        private static void GraveBalls(int count)
        {
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            int now = inventory.Count(Ammo("LeadBall"));
            if (now > count) inventory.Remove(Ammo("LeadBall"), now - count);
            else if (now < count) inventory.Add(Ammo("LeadBall"), count - now);
        }

        private UnitEntityData GraveMaker(string name, int levels, int wisdom, Vector3 at, BlueprintArchetype archetype)
        {
            UnitEntityData unit = StarterCompanion(at);
            unit.IsBrainActive = false;
            unit.Descriptor.CustomName = name;
            Level(unit, Blueprint<BlueprintCharacterClass>("class"), archetype, levels);
            unit.Descriptor.Stats.Wisdom.BaseValue = wisdom;
            unit.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            return unit;
        }

        /// <summary>Whether the button can be pressed, and why not.</summary>
        private static string GraveOffer(UnitEntityData unit)
        {
            Ability fact = unit.Descriptor.Abilities.GetAbility((BlueprintAbility)Grave("Prepare"));
            if (fact == null) return "no such ability";
            return new AbilityData(fact).IsAvailable ? "offered" : (string)Product(GravePreparation).GetMethod("Refusal", Any).Invoke(null, new object[] { unit.Descriptor });
        }

        /// <summary>The ability as an order, its question, and one of the two buttons.</summary>
        private IEnumerable<object> GravePrepareNow(UnitEntityData unit, bool accept, JObject row)
        {
            row["before"] = GraveStock2();
            row["offer"] = GraveOffer(unit);
            bool paused = Game.Instance.IsPaused;
            Game.Instance.IsPaused = false;
            var command = new UnitUseAbility(new AbilityData(unit.Descriptor.Abilities.GetAbility((BlueprintAbility)Grave("Prepare"))), new Kingmaker.Utility.TargetWrapper(unit));
            command.IgnoreCooldown(null);
            unit.Commands.Run(command);
            Func<Kingmaker.UI.DialogMessageBox> box = () => Kingmaker.UI.DialogMessageBox.Instance;
            float limit = Time.realtimeSinceStartup + 15f;
            yield return Until("the question", () => box() != null && box().IsShown || Time.realtimeSinceStartup > limit, 20);
            for (int frame = 0; frame < 20; frame++) yield return null;
            if (box() == null || !box().IsShown) { findings.Add("the question about the bullets did not open"); yield break; }
            row["question"] = ((TMPro.TextMeshProUGUI)Member(box(), "m_Messagelabel")).text;
            row["whileAsking"] = GraveStock2();
            foreach (object wait in CaptureNamed(new JArray(), "ghostbane-question-" + (accept ? "yes" : "no"))) yield return wait;
            ((UnityEngine.UI.Button)Member(box(), accept ? "m_ButtonYes" : "m_ButtonNo")).onClick.Invoke();
            for (int frame = 0; frame < 30; frame++) yield return null;
            Game.Instance.IsPaused = paused;
            row["after"] = GraveStock2();
            row["offerAfter"] = GraveOffer(unit);
        }

        private void GraveExpectBatch(JObject row, string title, int made, int ballsLeft, string stacks)
        {
            double minutes = (double)row["after"]["minutes"] - (double)row["before"]["minutes"];
            Expect((int)row["before"]["leadBalls"] - (int)row["after"]["leadBalls"] == made && (int)row["after"]["leadBalls"] == ballsLeft && GraveLine(row["after"]["stacks"]) == stacks &&
                (int)row["before"]["powder"] == (int)row["after"]["powder"], title + ": " + row["after"].ToString(Newtonsoft.Json.Formatting.None));
            Expect(made == 0 ? minutes < 1 : minutes >= 10 && minutes < 11, title + " took " + minutes + " minutes");
            Expect(JToken.DeepEquals(row["before"]["leadBalls"], row["whileAsking"]["leadBalls"]) && JToken.DeepEquals(GraveLine(row["before"]["stacks"]), GraveLine(row["whileAsking"]["stacks"])),
                title + ": something was spent before the answer");
        }

        private static ActivatableAbility GraveToggle(UnitEntityData unit) =>
            unit.Descriptor.ActivatableAbilities.Enumerable.First(value => ReferenceEquals(value.Blueprint, Grave("UseGhostbane")));

        // ---- preparing, stacks, barrels and time ----

        private IEnumerator<object> GravePrepare()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            ItemsCollection inventory = game.Player.Inventory, stash = game.Player.SharedStash;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            UnitEntityData one = GraveMaker("Grave One", 1, 10, Near(2f, 0f), Graveslinger), two = GraveMaker("Grave Two", 6, 18, Near(2f, 1.2f), Graveslinger),
                plain = GraveMaker("Grave Plain", 6, 18, Near(2f, -1.2f), null), stranger = Gunslinger("GraveStranger", Near(3f, 2f), 6, 18, Graveslinger);
            stranger.IsBrainActive = false;
            yield return Until("the makers", () => { game.IsPaused = false; return new[] { one, two, plain, stranger }.All(unit => unit.IsInState); }, 15);
            JObject rows = Row2(Record, "preparing");

            // Who may, and when.
            ammunition.Exactly(20, 0, 0);
            JObject offers = Row2(rows, "offers");
            offers["no lead balls"] = GraveOffer(two);
            GraveBalls(3);
            offers["ready"] = GraveOffer(two);
            offers["a gunslinger without the archetype"] = GraveOffer(plain);
            offers["not in the party"] = GraveOffer(stranger);
            UnitEntityData foe = SpawnHostile(two, Near(6f, 0f));
            foe.IsBrainActive = false;
            yield return Until("the foe", () => foe.IsInState, 15);
            Fight(two, foe);
            game.Player.UpdateIsInCombat();
            yield return GameSeconds(0.3);
            offers["in combat"] = GraveOffer(two);
            foreach (object wait in EndDuel(foe)) yield return wait;
            two.CombatState.LeaveCombat();
            game.Player.UpdateIsInCombat();
            yield return GameSeconds(0.5);
            offers["after combat"] = GraveOffer(two);
            Expect((string)offers["no lead balls"] == "No Lead Balls to prepare." && (string)offers["ready"] == "offered" && (string)offers["a gunslinger without the archetype"] == "no such ability" &&
                (string)offers["not in the party"] == "Only a party member you control can prepare bullets." && (string)offers["in combat"] == "Cannot prepare bullets in combat." && (string)offers["after combat"] == "offered",
                "who can prepare bullets: " + offers.ToString(Newtonsoft.Json.Formatting.None));

            // No is free, Yes never takes more than there is, and the limit of 1 and of 10 hold. Then only a rest helps.
            JObject no = Row2(rows, "three balls, no"), three = Row2(rows, "three balls, yes"), single = Row2(rows, "limit 1"), ten = Row2(rows, "limit 10");
            foreach (object wait in GravePrepareNow(two, false, no)) yield return wait;
            GraveExpectBatch(no, "the answer No", 0, 3, "");
            Expect((string)no["offerAfter"] == "offered", "the answer No used the preparation");
            foreach (object wait in GravePrepareNow(two, true, three)) yield return wait;
            GraveExpectBatch(three, "three balls", 3, 0, "3 by Grave Two");
            Expect((string)three["offerAfter"] == "You can prepare more Ghostbane Bullets after resting.", "a second preparation is " + three["offerAfter"]);
            GraveBalls(25);
            foreach (object wait in GravePrepareNow(one, true, single)) yield return wait;
            GraveExpectBatch(single, "the limit 1", 1, 24, "1 by Grave One; 3 by Grave Two");
            foreach (object wait in R7NativeRest(two, grit, Row2(rows, "rest"))) yield return wait;
            game.IsPaused = false;
            rows["offers after the rest"] = new JArray(GraveOffer(one), GraveOffer(two));
            Expect(List(rows["offers after the rest"]) == "offered,offered", "a rest did not give the preparation back: " + List(rows["offers after the rest"]));
            GraveBalls(30);
            foreach (object wait in GravePrepareNow(two, true, ten)) yield return wait;
            GraveExpectBatch(ten, "the limit 10", 10, 20, "1 by Grave One; 10 by Grave Two; 3 by Grave Two");

            foreach (object wait in GraveHandling(one, two)) yield return wait;
            foreach (object wait in GraveLoading(one, two, plain, ammunition)) yield return wait;
        }

        /// <summary>Maker and time stay with the bullets however they are moved, and bullets of different batches never mix.</summary>
        private IEnumerable<object> GraveHandling(UnitEntityData one, UnitEntityData two)
        {
            Game game = Game.Instance;
            ItemsCollection inventory = game.Player.Inventory, stash = game.Player.SharedStash;
            JObject row = Row2(Record, "handling");
            string maker = GraveName(two.UniqueId);
            ItemEntity[] stacks = GraveItems(inventory);
            ItemEntity ten = stacks.Single(item => item.Count == 10), three = stacks.Single(item => item.Count == 3), own = stacks.Single(item => item.Count == 1);
            row["text"] = ten.Description;
            row["merge"] = new JArray(ten.CanBeMerged(three), ten.CanBeMerged(own), three.CanBeMerged(own));
            Expect(row["merge"].All(value => !(bool)value), "bullets of two batches can be one stack");
            Expect(((string)row["text"]).Contains("prepared by " + maker), "the bullet's text names no maker: " + row["text"]);
            double left = (double)GraveStack(ten)["minutesLeft"];

            // Six of the ten into the stash and back, in one stack again.
            inventory.Transfer(ten, 6, stash);
            row["six in the stash"] = new JObject { ["inventory"] = GraveStacks(inventory), ["stash"] = GraveStacks(stash) };
            Expect(GraveLine(GraveStacks(stash)) == "6 by " + maker && GraveLine(GraveStacks(inventory)) == "1 by Grave One; 3 by " + maker + "; 4 by " + maker, "a divided stack lost its record");
            Expect(GraveItems(stash).All(item => Math.Abs((double)GraveStack(item)["minutesLeft"] - left) < 2), "a divided stack has another time");
            stash.Transfer(GraveItems(stash).Single(), inventory);
            row["back"] = GraveStacks(inventory);
            Expect(GraveLine(row["back"]) == "1 by Grave One; 10 by " + maker + "; 3 by " + maker, "the bullets from the stash did not join their own stack");

            // A shop pays what it pays for lead balls, and a bullet that was bought back is still the maker's.
            UnitEntityData seller = Shopkeeper(OlegTable);
            yield return Until("the merchant", () => { game.IsPaused = false; return seller.IsInState; }, 15);
            seller.IsBrainActive = false;
            game.Player.GainMoney(1000);
            ItemsCollection goods = game.Player.SharedVendorTables.GetTable(ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>(OlegTable));
            inventory.Add(Ammo("LeadBall"), 1);
            ItemEntity ball = inventory.Items.First(item => ReferenceEquals(item.Blueprint, Ammo("LeadBall")));
            game.Vendor.BeginTrading(seller);
            row["price"] = new JArray(game.Vendor.GetItemSellPrice(GraveItems(inventory).First()), game.Vendor.GetItemSellPrice(ball));
            game.Vendor.AddForSell(GraveItems(inventory).Single(item => item.Count == 3), 3);
            game.Vendor.Deal();
            row["sold"] = new JObject { ["shop"] = GraveStacks(goods), ["inventory"] = GraveStacks(inventory) };
            ItemEntity sold = GraveItems(goods).FirstOrDefault();
            if (sold != null) { game.Vendor.AddForBuy(sold, 2); game.Vendor.Deal(); }
            game.Vendor.EndTraiding();
            row["bought back"] = new JObject { ["shop"] = GraveStacks(goods), ["inventory"] = GraveStacks(inventory) };
            Expect((long)row["price"][0] == (long)row["price"][1], "a Ghostbane Bullet sells for " + row["price"][0] + ", a Lead Ball for " + row["price"][1]);
            Expect(GraveLine(row["sold"]["shop"]) == "3 by " + maker && GraveLine(row["bought back"]["shop"]) == "1 by " + maker &&
                GraveLine(row["bought back"]["inventory"]) == "1 by Grave One; 10 by " + maker + "; 2 by " + maker, "selling and buying changed the bullets");
        }

        /// <summary>Each barrel keeps its own round until it is fired or its time is over.</summary>
        private IEnumerable<object> GraveLoading(UnitEntityData one, UnitEntityData two, UnitEntityData plain, AmmunitionScope ammunition)
        {
            Game game = Game.Instance;
            ItemsCollection inventory = game.Player.Inventory;
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            JObject rows = Row2(Record, "loading");
            string maker = GraveName(two.UniqueId);
            Func<int> own = () => GraveItems(inventory).Where(item => (string)GraveStack(item)["maker"] == maker).Sum(item => item.Count);
            ItemEntityWeapon gun = HoldDouble(two, DoubleGun("DoubleBarreledPistol"), TwoRounds(null, null, 1));
            gun.Identify();

            // Stopped before it ends, a reload takes nothing.
            GraveToggle(two).IsOn = true;
            yield return GameSeconds(0.3);
            JObject stopped = Row2(rows, "stopped");
            int bullets = own(), powder = inventory.Count(ammunition.Powder), balls = inventory.Count(ammunition.Ball);
            two.CombatState.Cooldown.StandardAction = two.CombatState.Cooldown.MoveAction = 0f;
            Use(two, reload, two, stopped);
            yield return null;
            two.Commands.InterruptAll(true);
            yield return GameSeconds(0.5);
            stopped["left"] = new JArray(own(), inventory.Count(ammunition.Powder), inventory.Count(ammunition.Ball));
            stopped["barrels"] = GraveBarrels(gun);
            Expect(List(stopped["left"]) == bullets + "," + powder + "," + balls && (string)stopped["barrels"] == "empty | empty", "a stopped reload took something: " + stopped.ToString(Newtonsoft.Json.Formatting.None));

            // First a prepared bullet, then an ordinary ball beside it.
            JObject first = Row2(rows, "prepared"), second = Row2(rows, "ordinary beside it");
            foreach (object wait in ReloadOnce(two, reload, first)) yield return wait;
            first["left"] = new JArray(own(), inventory.Count(ammunition.Powder), inventory.Count(ammunition.Ball));
            first["barrels"] = GraveBarrels(gun);
            GraveToggle(two).IsOn = false;
            yield return GameSeconds(0.3);
            foreach (object wait in ReloadOnce(two, reload, second)) yield return wait;
            second["left"] = new JArray(own(), inventory.Count(ammunition.Powder), inventory.Count(ammunition.Ball));
            second["barrels"] = GraveBarrels(gun);
            Expect(List(first["left"]) == (bullets - 1) + "," + (powder - 1) + "," + balls && ((string)first["barrels"]).StartsWith("Ghostbane, prepared by " + maker, StringComparison.Ordinal) && ((string)first["barrels"]).EndsWith("| empty", StringComparison.Ordinal),
                "the prepared round: " + first.ToString(Newtonsoft.Json.Formatting.None));
            Expect(List(second["left"]) == (bullets - 1) + "," + (powder - 2) + "," + (balls - 1) && ((string)second["barrels"]).EndsWith("| ordinary", StringComparison.Ordinal),
                "the ordinary round beside it: " + second.ToString(Newtonsoft.Json.Formatting.None));
            // The one that ends first went first.
            rows["stacks after loading"] = GraveStacks(inventory);
            Expect(GraveLine(rows["stacks after loading"]) == "1 by Grave One; 1 by " + maker + "; 10 by " + maker, "the older batch is not used first: " + GraveLine(rows["stacks after loading"]));

            // Nobody loads another's bullets.
            JObject other = Row2(rows, "another maker's bullets");
            ItemEntity mine = GraveItems(inventory).Single(item => (string)GraveStack(item)["maker"] == "Grave One");
            inventory.Remove(mine, 1);
            HoldDouble(one, DoubleGun("DoubleBarreledPistol"), TwoRounds(null, null, 1));
            GraveToggle(one).IsOn = true;
            yield return GameSeconds(0.3);
            other["reload"] = Available(one, reload);
            other["bullets"] = own();
            Expect(!(bool)other["reload"], "a Graveslinger can load bullets that another one made");

            // The last minute and the instant after it, without a shot, in the inventory and in the barrel.
            JObject time = Row2(rows, "time");
            object loaded = GraveRead(GraveBarrel(0), gun);
            TimeSpan left = TimeSpan.FromTicks((long)Member(loaded, "ExpiryTicks") - GraveNow);
            time["hoursLeft"] = Math.Round(left.TotalHours, 2);
            int lead = inventory.Count(ammunition.Ball);
            game.IsPaused = true;
            game.AdvanceGameTime(left - TimeSpan.FromMinutes(1));
            yield return GameFrames(5);
            time["one minute before"] = new JObject { ["barrels"] = GraveBarrels(gun), ["live"] = GraveLive(gun), ["own"] = own() };
            game.AdvanceGameTime(TimeSpan.FromMinutes(1));
            time["at the end"] = new JObject { ["barrels"] = GraveBarrels(gun), ["live"] = GraveLive(gun) };
            yield return ReachRealSeconds(2.5f);
            time["stock"] = GraveStacks(inventory);
            time["returned"] = inventory.Count(ammunition.Ball) - lead;
            Expect((bool)time["one minute before"]["live"] && (int)time["one minute before"]["own"] == 11 && !(bool)time["at the end"]["live"] && (string)time["at the end"]["barrels"] == "ordinary | ordinary",
                "the last minute of the bullets: " + time.ToString(Newtonsoft.Json.Formatting.None));
            // The older batch ended, the younger one did not.
            Expect((int)time["returned"] == 1 && GraveLine(time["stock"]) == "10 by " + maker, "the end of the older batch: " + time.ToString(Newtonsoft.Json.Formatting.None));
            game.AdvanceGameTime(TimeSpan.FromHours(24));
            yield return ReachRealSeconds(2.5f);
            time["after all"] = new JObject { ["stock"] = GraveStacks(inventory), ["returned"] = inventory.Count(ammunition.Ball) - lead };
            Expect((int)time["after all"]["returned"] == 11 && time["after all"]["stock"].Count() == 0, "the younger batch did not become Lead Balls");
            game.IsPaused = false;
        }

        private static bool GraveLive(ItemEntityWeapon gun) => Product(GraveRuntime).GetMethod("LoadedLive", Any).Invoke(null, new object[] { gun }) != null;

        // ---- beside the Gun Chemist's ordnance ----

        /// <summary>A Graveslinger who is also a Gun Chemist: two preparations between two rests, and one kind of round at a time.</summary>
        private IEnumerator<object> GraveBesideOrdnance()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            ItemsCollection inventory = game.Player.Inventory;
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            CraftFixture craft = Crafting();
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            UnitEntityData unit = GraveMaker("Grave Chemist", 3, 14, Near(2f, 0f), Graveslinger);
            BlueprintCharacterClass alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            for (int level = 1; level <= 3; level++) LevelWith(unit, alchemist, level, new Pick[0], new JObject(), true, level == 1 ? ChemistArchetype() : null, false, true);
            yield return Until("the character", () => { game.IsPaused = false; return unit.IsInState; }, 15);
            ammunition.Exactly(40, 40, 0);
            if (inventory.Count(craft.Kit) == 0) inventory.Add(craft.Kit, 1);
            game.Player.GainMoney(1000);
            JObject rows = Row2(Record, "allowances");
            Func<JObject> read = () => new JObject { ["ghostbane"] = GraveOffer(unit), ["flare"] = Available(unit, craft.CraftFlare), ["bullets"] = GraveItems(inventory).Sum(item => item.Count), ["cartridges"] = inventory.Count(craft.Flare) };
            rows["fresh"] = read();
            foreach (object wait in GravePrepareNow(unit, true, Row2(rows, "bullets"))) yield return wait;
            rows["after the bullets"] = read();
            JObject made = Row2(rows, "cartridges");
            UnitUseAbility command = Use(unit, craft.CraftFlare, unit, made);
            yield return Finished(command);
            yield return GameSeconds(0.5);
            rows["after the cartridges"] = read();
            foreach (object wait in R7NativeRest(unit, grit, Row2(rows, "rest"))) yield return wait;
            game.IsPaused = false;
            rows["after the rest"] = read();
            // Gunslinger level 3 and Wisdom +2. The alchemist levels don't count.
            Expect((string)rows["fresh"]["ghostbane"] == "offered" && (bool)rows["fresh"]["flare"] && (string)rows["after the bullets"]["ghostbane"] != "offered" && (bool)rows["after the bullets"]["flare"] &&
                (int)rows["after the bullets"]["bullets"] == 5 && (int)rows["after the cartridges"]["cartridges"] > (int)rows["fresh"]["cartridges"] && !(bool)rows["after the cartridges"]["flare"] &&
                (int)rows["after the cartridges"]["bullets"] == 5 && (string)rows["after the rest"]["ghostbane"] == "offered" && (bool)rows["after the rest"]["flare"],
                "the two preparations: " + new JArray(rows["fresh"], rows["after the bullets"], rows["after the cartridges"], rows["after the rest"]).ToString(Newtonsoft.Json.Formatting.None));

            // Each reload uses what is turned on, and the other supply stays.
            JObject loads = Row2(Record, "rounds");
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            ActivatableAbility flare = unit.Descriptor.ActivatableAbilities.Enumerable.First(value => value.Blueprint.name.IndexOf("Flare", StringComparison.Ordinal) >= 0), ghostbane = GraveToggle(unit);
            ItemEntityWeapon gun = HoldDouble(unit, DoubleGun("DoubleBarreledPistol"), TwoRounds(null, null, 1));
            foreach (ActivatableAbility mode in new[] { ghostbane, flare })
            {
                mode.IsOn = true;
                yield return GameSeconds(0.3);
                JObject load = Row2(loads, mode.Blueprint.name);
                load["on"] = new JArray(ghostbane.IsOn, flare.IsOn);
                load["before"] = read();
                foreach (object wait in ReloadOnce(unit, reload, load)) yield return wait;
                load["after"] = read();
                load["barrels"] = GraveBarrels(gun);
                load["state"] = Barrels(gun);
            }
            JToken withBullet = loads[ghostbane.Blueprint.name], withFlare = loads[flare.Blueprint.name];
            Expect(List(withBullet["on"]) == "True,False" && List(withFlare["on"]) == "False,True", "both supplies are on at once");
            Expect((int)withBullet["after"]["bullets"] == 4 && (int)withBullet["after"]["cartridges"] == (int)withBullet["before"]["cartridges"] &&
                (int)withFlare["after"]["bullets"] == 4 && (int)withFlare["after"]["cartridges"] == (int)withFlare["before"]["cartridges"] - 1, "a reload took the wrong supply");
            Expect(((string)withFlare["barrels"]).StartsWith("Ghostbane, prepared by", StringComparison.Ordinal) && ((string)withFlare["barrels"]).EndsWith("| ordinary", StringComparison.Ordinal) && ((string)withFlare["state"]).Contains("flare"),
                "the prepared bullet did not stay beside the flare: " + withFlare["barrels"] + ", " + withFlare["state"]);
        }

        // ---- retraining ----

        /// <summary>Retraining out of the archetype turns the bullets back; retraining does not give a second preparation.</summary>
        private IEnumerator<object> GraveRespec()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            ItemsCollection inventory = game.Player.Inventory;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class"), fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            ammunition.Exactly(20, 20, 0);
            var rows = new JObject();
            Record["respecs"] = rows;
            Func<UnitEntityData> main = () => game.Player.MainCharacter.Value;
            foreach (object wait in RespecInto(rows, "to Graveslinger", new Pick[0], Graveslinger, slinger)) yield return wait;
            JObject prepared = Row2(Record, "prepared");
            foreach (object wait in GravePrepareNow(main(), true, prepared)) yield return wait;
            int made = prepared["after"] == null ? 0 : GraveItems(inventory).Sum(item => item.Count);
            ItemEntityWeapon gun = Equip(main(), Firearm("Pistol"));
            GraveLoad(gun, main().UniqueId, GraveNow + TimeSpan.FromHours(20).Ticks);
            Record["loaded"] = GraveBarrels(gun);
            game.IsPaused = true;
            foreach (object wait in RespecInto(rows, "to Graveslinger again", new Pick[0], Graveslinger, slinger)) yield return wait;
            Record["same archetype"] = new JObject { ["offer"] = GraveOffer(main()), ["bullets"] = GraveItems(inventory).Sum(item => item.Count) };
            Expect(made >= 1 && (string)Record["same archetype"]["offer"] == "You can prepare more Ghostbane Bullets after resting." && (int)Record["same archetype"]["bullets"] == made,
                "retraining into the same archetype: " + Record["same archetype"].ToString(Newtonsoft.Json.Formatting.None));
            int balls = inventory.Count(ammunition.Ball);
            foreach (object wait in RespecInto(rows, "to fighter", new Pick[0], null, fighter)) yield return wait;
            ItemEntityWeapon kept = inventory.Items.OfType<ItemEntityWeapon>().Concat(new[] { main().Body.PrimaryHand.MaybeWeapon }).FirstOrDefault(item => ReferenceEquals(item, gun)) ?? gun;
            Record["another class"] = new JObject { ["offer"] = GraveOffer(main()), ["bullets"] = GraveItems(inventory).Sum(item => item.Count), ["returned"] = inventory.Count(ammunition.Ball) - balls,
                ["barrel"] = GraveBarrels(kept), ["features"] = new JArray(GraveFeatures.Where(name => main().Descriptor.HasFact((BlueprintUnitFact)Grave(name))).ToArray()) };
            JToken left = Record["another class"];
            Expect((string)left["offer"] == "no such ability" && (int)left["bullets"] == 0 && (int)left["returned"] == made && (string)left["barrel"] == "ordinary" && left["features"].Count() == 0,
                "retraining into another class: " + left.ToString(Newtonsoft.Json.Formatting.None));
            foreach (object wait in RespecInto(rows, "back to Graveslinger", new Pick[0], Graveslinger, slinger)) yield return wait;
            Record["back"] = new JObject { ["offer"] = GraveOffer(main()), ["bullets"] = GraveItems(inventory).Sum(item => item.Count) };
            Expect((string)Record["back"]["offer"] == "You can prepare more Ghostbane Bullets after resting." && (int)Record["back"]["bullets"] == 0, "back in the archetype: " + Record["back"].ToString(Newtonsoft.Json.Formatting.None));
            GraveUnmark(main());
        }

        private static void GraveUnmark(UnitEntityData unit)
        {
            var marker = (BlueprintFeature)Grave("Prepared");
            if (unit.Descriptor.HasFact(marker)) unit.Descriptor.RemoveFact(marker);
        }

        private static readonly string[] GraveFeatures = { "GhostbaneShot", "Awareness", "Anchor", "Hunter", "Stagger" };

        /// <summary>One prepared round straight into the barrel. The reload itself is checked on its own.</summary>
        private static void GraveLoad(ItemEntityWeapon gun, string maker, long expiry)
        {
            object round = Member(ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", "GhostbaneBullet"), "LoadedAmmunition");
            Type type = Product("KingmakerGunslinger.Firearms.FirearmState");
            object normal = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal");
            SetState(gun, type.GetConstructors(Any).Single(value => value.GetParameters().Length == 4).Invoke(new[] { type.GetField("CurrentSchemaVersion", Any).GetValue(null), 1, round, normal }));
            object mark = GraveBarrel(0);
            mark.GetType().GetMethod("Write", Any).Invoke(mark, new[] { gun, GraveRecord(maker, expiry) });
        }

        /// <summary>A double pistol with a prepared bullet in the first barrel and the named round, or none, in the second.</summary>
        private static void GraveLoadTwo(ItemEntityWeapon gun, string maker, long expiry, string second)
        {
            object round = Member(ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", "GhostbaneBullet"), "LoadedAmmunition");
            object barrels = Product("KingmakerGunslinger.Firearms.FirearmBarrels").GetConstructors(Any).Single().Invoke(new[] { round, second == "ghost" ? round : Ammo2(second), (object)0 });
            SetState(gun, Product("KingmakerGunslinger.Firearms.FirearmState").GetMethod("WithBarrels", Any).Invoke(null, new[] { barrels, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal") }));
            for (int barrel = 0; barrel < (second == "ghost" ? 2 : 1); barrel++)
            {
                object mark = GraveBarrel(barrel);
                mark.GetType().GetMethod("Write", Any).Invoke(mark, new[] { gun, GraveRecord(maker, expiry) });
            }
        }

        // ---- a save ----

        private const string SavedGraveOne = "KMG Grave One", SavedGraveTwo = "KMG Grave Two";

        /// <summary>Two makers, bullets in the inventory, the stash and a barrel, one used preparation, and a held ghost.</summary>
        private IEnumerator<object> GraveSaveSetup()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            ItemsCollection inventory = game.Player.Inventory;
            UnitEntityData one = GraveMaker(SavedGraveOne, 2, 10, Near(2f, 0f), Graveslinger), two = GraveMaker(SavedGraveTwo, 7, 16, Near(2f, 1.2f), Graveslinger);
            yield return Until("the makers", () => { game.IsPaused = false; return one.IsInState && two.IsInState; }, 15);
            inventory.Add(Ammo("BlackPowder"), 20);
            GraveBalls(0);
            foreach (ItemEntity old in GraveItems(inventory)) inventory.Remove(old, old.Count);
            GraveBalls(5);
            foreach (object wait in GravePrepareNow(two, true, Row2(Record, "prepare"))) yield return wait;
            GraveBalls(0);
            MethodInfo add = Product(GraveStock).GetMethod("Add", Any);
            add.Invoke(null, new object[] { game.Player.SharedStash, GraveRecord(one.UniqueId, GraveNow + TimeSpan.FromHours(3).Ticks), 2 });
            ItemEntityWeapon gun = HoldDouble(two, DoubleGun("DoubleBarreledPistol"), TwoRounds(null, null, 1));
            GraveToggle(two).IsOn = true;
            yield return GameSeconds(0.3);
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            foreach (object wait in ReloadOnce(two, reload, Row2(Record, "reload"))) yield return wait;
            UnitEntityData ghost = GraveGhost(two, Near(5f, 0f), false);
            yield return Until("the ghost", () => ghost.IsInState, 15);
            ghost.IsBrainActive = false;
            Record["ghost"] = ghost.Blueprint.name;
            ghost.Descriptor.AddBuff((Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored"), two, TimeSpan.FromSeconds(6));
            game.IsPaused = true;
            foreach (UnitEntityData unit in game.State.Units.Where(value => value.IsInCombat).ToArray()) unit.CombatState.LeaveCombat();
            game.Player.UpdateIsInCombat();
            Record["saved"] = GraveSaved();
            Expect(GraveLine(Record["saved"]["inventory"]) == "4 by " + SavedGraveTwo && GraveLine(Record["saved"]["stash"]) == "2 by " + SavedGraveOne &&
                (string)Record["saved"]["offers"][0] != (string)Record["saved"]["offers"][1], "the save's own state: " + Record["saved"].ToString(Newtonsoft.Json.Formatting.None));
            Expect((bool)Record["saved"]["ghostHeld"], "the ghost is not semicorporeal before the save");
        }

        private JObject GraveSaved()
        {
            UnitEntityData one = Named(SavedGraveOne), two = Named(SavedGraveTwo);
            UnitEntityData ghost = Game.Instance.State.Units.FirstOrDefault(unit => OnUnit(unit, (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored")) != null);
            return new JObject
            {
                ["inventory"] = GraveStacks(Game.Instance.Player.Inventory), ["stash"] = GraveStacks(Game.Instance.Player.SharedStash), ["offers"] = new JArray(GraveHas(one), GraveHas(two)),
                ["barrels"] = GraveBarrels(two.Body.PrimaryHand.MaybeWeapon), ["live"] = GraveLive(two.Body.PrimaryHand.MaybeWeapon), ["on"] = GraveToggle(two).IsOn,
                ["ghostHeld"] = ghost != null, ["holdLeft"] = ghost == null ? null : TimeLeft(OnUnit(ghost, (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored"))),
                ["features"] = new JArray(GraveFeatures.Where(name => two.Descriptor.HasFact((BlueprintUnitFact)Grave(name))).ToArray()), ["archetype"] = two.Descriptor.Progression.Classes.First().Archetypes.FirstOrDefault()?.Name
            };
        }

        private static string GraveHas(UnitEntityData unit) => unit.Descriptor.HasFact((BlueprintUnitFact)Grave("Prepared")) ? "used" : "not used";

        /// <summary>Everything is as it was saved, also while new Gunslinger content is switched off, and it still works.</summary>
        private IEnumerator<object> GraveSaveLoaded()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            yield return GameFrames(5);
            UnitEntityData one = Named(SavedGraveOne), two = Named(SavedGraveTwo);
            one.IsBrainActive = two.IsBrainActive = false;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            JObject loaded = GraveSaved();
            Record["loaded"] = loaded;
            Record["offeredToNewCharacters"] = slinger.Archetypes.Contains(Graveslinger);
            Expect((bool)Record["offeredToNewCharacters"] == (Id("offered") == "yes"), "the archetype is offered to new characters: " + Record["offeredToNewCharacters"]);
            Expect(GraveLine(loaded["inventory"]) == "4 by " + SavedGraveTwo && GraveLine(loaded["stash"]) == "2 by " + SavedGraveOne && List(loaded["offers"]) == "not used,used", "the saved bullets: " + loaded.ToString(Newtonsoft.Json.Formatting.None));
            Expect(((string)loaded["barrels"]).StartsWith("Ghostbane, prepared by " + SavedGraveTwo, StringComparison.Ordinal) && (bool)loaded["live"] && (string)loaded["archetype"] == "Graveslinger" &&
                List(loaded["features"]) == "GhostbaneShot,Awareness,Anchor", "the saved character: " + loaded.ToString(Newtonsoft.Json.Formatting.None));
            Expect((bool)loaded["ghostHeld"], "the semicorporeal state was not saved");

            // The hold ends by itself, and the ghost has its whole defense again.
            UnitEntityData ghost = game.State.Units.FirstOrDefault(unit => OnUnit(unit, (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored")) != null);
            if (ghost != null)
            {
                ghost.IsBrainActive = false;
                yield return Ended((Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored"), ghost);
                Record["hold ended"] = OnUnit(ghost, (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Grave("Anchored")) == null;
                Expect((bool)Record["hold ended"], "the semicorporeal state did not end after the load");
            }
            // Another reload from the loaded stack, and the time of the stash's batch.
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            GraveToggle(two).IsOn = true;
            yield return GameSeconds(0.3);
            JObject again = Row2(Record, "reload");
            foreach (object wait in ReloadOnce(two, reload, again)) yield return wait;
            again["barrels"] = GraveBarrels(two.Body.PrimaryHand.MaybeWeapon);
            again["inventory"] = GraveStacks(game.Player.Inventory);
            Expect(GraveLine(again["inventory"]) == "3 by " + SavedGraveTwo && !((string)again["barrels"]).Contains("empty") && !((string)again["barrels"]).Contains("ordinary"), "a reload after the load: " + again.ToString(Newtonsoft.Json.Formatting.None));
            game.IsPaused = true;
            game.AdvanceGameTime(TimeSpan.FromHours(4));
            yield return ReachRealSeconds(2.5f);
            Record["four hours later"] = new JObject { ["stash"] = GraveStacks(game.Player.SharedStash), ["inventory"] = GraveStacks(game.Player.Inventory), ["stashBalls"] = game.Player.SharedStash.Count(Ammo("LeadBall")) };
            Expect(Record["four hours later"]["stash"].Count() == 0 && (int)Record["four hours later"]["stashBalls"] >= 2 && GraveLine(Record["four hours later"]["inventory"]) == "3 by " + SavedGraveTwo, "four hours after the load: " + Record["four hours later"].ToString(Newtonsoft.Json.Formatting.None));
        }
    }
}
