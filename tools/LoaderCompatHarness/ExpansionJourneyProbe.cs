using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS12, the combined build. One character goes the whole way with the game's own level-up, shops and commands: a blunderbuss to
    /// start, both new firearms bought, fired, broken and repaired, every new choice up to level 20, and a save. A save of the released
    /// version is loaded and played on. With Call of the Wild and Favored Class their two lists offer the new firearms.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string Traveller = "KMG Traveller", Veteran17 = "KMG Veteran", PaidShooter = "KMG Paid";
        private const string MartialPerformanceList = "19d1ff4cf70845d094b0ec231473e97f";
        private const string DwarfRace = "c4faf439f0e70bd40b5e36ee80d06be7", HumanRaceId = "0a5d473ead98b0646b94495af250fdc4";

        private static Pick FocusPick(string kind) => new Pick(BasicFeatSelection, WeaponFocusParametrized, DoubleFeature(kind, "Focus").AssetGuid);

        /// <summary>One shot by the game's weapon attack rule from a firearm that is loaded for it.</summary>
        private JObject RuleShot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon gun, object state, int natural)
        {
            SetState(gun, state);
            target.Descriptor.Damage = 0;
            int before = observer.Shots.Count, grit = Grit(shooter);
            int plain = (int)BrokenNumbers(shooter, target, gun)["attack"];
            QueueNatural(natural);
            try { Rulebook.Trigger(new RuleAttackWithWeapon(shooter, target, gun, 0)); }
            finally { CancelNatural(); }
            if (observer.Shots.Count == before) return new JObject { ["rolls"] = 0 };
            JObject roll = observer.Shots[before].Value;
            return new JObject
            {
                ["rolls"] = observer.Shots.Count - before, ["natural"] = roll["natural"], ["defense"] = roll["selected"], ["toPlainAttack"] = (int)roll["attackBonus"] - plain,
                ["hit"] = roll["hit"], ["withoutMisfire"] = roll["completedWithoutMisfire"], ["grit"] = Grit(shooter) - grit
            };
        }

        /// <summary>The repair outside combat with the game's own command.</summary>
        private IEnumerable<object> RepairNow(UnitEntityData unit, ItemEntityWeapon gun, JObject row)
        {
            var repair = (BlueprintAbility)ProductStatic(Bootstrap, "RepairTestMusketAbility");
            row["before"] = FullState(gun);
            row["inCombat"] = Game.Instance.Player.IsInCombat;
            UnitUseAbility command = Use(unit, repair, unit, row);
            double began = Now();
            yield return Until("the repair", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > began + 12, 30);
            yield return GameSeconds(0.3);
            row["result"] = command.Result.ToString();
            row["after"] = FullState(gun);
        }

        private UnitEntityData Sturdy(UnitEntityData enemyOf, Vector3 at)
        {
            UnitEntityData target = SpawnHostile(enemyOf, at);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            // So that touch and normal armor class differ.
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            return target;
        }

        // ---- GS12-A: one character, from the first choice to level 20 ----

        private IEnumerator<object> JourneyPlay()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            UnitEntityData unit = StarterCompanion(Near(2f, 0f));
            unit.IsBrainActive = false;
            unit.Descriptor.CustomName = Traveller;
            SetStats(unit, 12, 18, 14, 10, 16, 10);
            JObject ledger = StarterLedger(unit), first = Row2(Record, "level 1");
            LevelWith(unit, slinger, 1, new[] { StarterPick("Blunderbuss")[0], new Pick(BasicFeatSelection, PointBlankShotFeat) }, first);
            ExpectStarter("level 1", unit, ledger, StarterLedger(unit), "Blunderbuss");
            ItemEntityWeapon starter = unit.Body.PrimaryHand.MaybeWeapon ?? unit.Body.SecondaryHand.MaybeWeapon;
            Expect(starter != null && ReferenceEquals(starter.Blueprint, Firearm("Blunderbuss")), "the chosen blunderbuss is not in hand");
            if (starter == null) yield break;

            // Both new firearms from Oleg, with money.
            UnitEntityData oleg = Shopkeeper(OlegTable);
            yield return Until("the merchant", () => { game.IsPaused = false; return oleg.IsInState; }, 15);
            oleg.IsBrainActive = false;
            game.Player.GainMoney(20000);
            JObject bought = Row2(Record, "bought");
            foreach (string kind in DoubleKinds)
            {
                bought[kind] = Trade(oleg, OlegTable, DoubleGun(kind), null);
                Expect((string)bought[kind]["got"] == DoubleGun(kind).name && (long)bought[kind]["paid"] > 0, kind + " was not bought");
            }
            oleg.Descriptor.Remove<UnitPartVendor>();
            oleg.Destroy();
            yield return Until("the merchant to leave", () => { game.IsPaused = false; return !oleg.IsInState; }, 15);

            // The starter breaks in a fight and is repaired after it. Then the same with a bought pistol and Fire Both Barrels.
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            ammunition.Exactly(30, 30, 0);
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 near = from + (to - from).normalized * 2.4f;
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            JObject use = Row2(Record, "use");
            foreach (string kind in new[] { "Blunderbuss", "DoubleBarreledPistol", "DoubleBarreledMusket" })
            {
                JObject row = Row2(use, kind);
                unit.Position = from;
                UnitEntityData target = Sturdy(unit, near);
                observer.Shooters.Add(unit);
                unit.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
                ItemEntityWeapon gun = starter;
                if (kind != "Blunderbuss")
                {
                    gun = game.Player.Inventory.Items.OfType<ItemEntityWeapon>().Single(item => ReferenceEquals(item.Blueprint, DoubleGun(kind)));
                    if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem(false);
                    unit.Body.PrimaryHand.InsertItem(gun);
                }
                unit.View.HandsEquipment.UpdateAll();
                for (int barrel = 0; barrel < (kind == "Blunderbuss" ? 1 : 2); barrel++)
                    foreach (object wait in ReloadOnce(unit, reload, Row2(row, "reload " + (barrel + 1)))) yield return wait;
                row["loaded"] = kind == "Blunderbuss" ? (string)FullState(gun)["loadedRounds"] : Barrels(gun);
                Expect((string)row["loaded"] == (kind == "Blunderbuss" ? "1" : "ball/ball next 1, Normal"), kind + " after reloading: " + row["loaded"]);
                if (kind == "Blunderbuss")
                {
                    Fight(unit, target);
                    yield return GameSeconds(0.3);
                    foreach (object wait in BrokenShot(unit, target, gun, 15, Row2(row, "a hit"))) yield return wait;
                    Expect((int)row["a hit"]["rolls"] == 1 && (bool?)row["a hit"]["hit"] == true, kind + ": no hit");
                    foreach (object wait in ReloadOnce(unit, reload, Row2(row, "reload in the fight"))) yield return wait;
                    foreach (object wait in BrokenShot(unit, target, gun, 1, Row2(row, "a misfire"))) yield return wait;
                }
                else
                {
                    foreach (object wait in FireBothOnce(unit, target, gun, Row2(row, "both barrels"), 15, 1)) yield return wait;
                    ExpectBoth((JObject)row["both barrels"], kind, "empty, Broken");
                }
                Expect((string)FullState(gun)["condition"] == "Broken", kind + ": the misfire did not break it");
                unit.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 0;
                foreach (object wait in EndDuel(target)) yield return wait;
                unit.Commands.InterruptAll(true);
                foreach (object wait in RepairNow(unit, gun, Row2(row, "repair"))) yield return wait;
                Expect((string)row["repair"]["after"]["condition"] == "Normal", kind + ": Repair Firearm did not repair it");
            }

            // Every new choice by the game's own level-up.
            game.IsPaused = true;
            BlueprintFeature trueGrit = ((BlueprintFeatureSelection)Member(Slinger("TrueGrit"), "Selection")).AllFeatures.First(value => value.name.EndsWith("Deadeye", StringComparison.Ordinal));
            string trueGritList = ((BlueprintFeatureSelection)Member(Slinger("TrueGrit"), "Selection")).AssetGuid;
            var picks = new Dictionary<int, Pick[]>
            {
                [3] = new[] { new Pick(BasicFeatSelection, RapidShotFeat) },
                [4] = new[] { new Pick(CombatFeatSelection, TwoWeaponFightingFeat) },
                [5] = new[] { TrainingPick("Blunderbuss"), FocusPick("DoubleBarreledPistol") },
                [7] = new[] { new Pick(BasicFeatSelection, OneSnapShot.AssetGuid) },
                [8] = new[] { new Pick(CombatFeatSelection, SwordAndPistolFeat) },
                [9] = new[] { TrainingPick("DoubleBarreledPistol") },
                [11] = new[] { new Pick(BasicFeatSelection, SignatureFeat), new Pick(SignatureFeat, SignatureChoice("Deadeye").AssetGuid) },
                [13] = new[] { TrainingPick("DoubleBarreledMusket") },
                [17] = new[] { TrainingPick("Pistol") },
                [20] = new[] { new Pick(trueGritList, trueGrit.AssetGuid) }
            };
            JObject levels = Row2(Record, "levels");
            for (int level = 2; level <= 20; level++)
            {
                JObject step = new JObject();
                LevelWith(unit, slinger, level, picks.ContainsKey(level) ? picks[level] : new Pick[0], step);
                if (!picks.ContainsKey(level)) continue;
                levels[level.ToString()] = step["picks"];
                Expect(step["picks"].All(pick => (bool)pick["selected"]), "level " + level + " did not take its choice: " + step["picks"].ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
            JudgeTraveller(unit, Row2(Record, "level 20"));

            // A long shot with the bought musket: fourth increment, normal armor class. Deadeye costs 3, less one for each feat.
            game.IsPaused = false;
            ItemEntityWeapon musket = unit.Body.PrimaryHand.MaybeWeapon;
            UnitEntityData far = Sturdy(unit, near);
            PlaceTarget(unit, far, 130d);
            Fight(unit, far);
            yield return GameSeconds(0.2);
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            SetGrit(unit, grit, 5);
            JObject shots = Row2(Record, "at 130 feet");
            shots["pointer"] = ShotLabel(unit, far);
            shots["plain"] = RuleShot(unit, far, musket, TwoRounds("ball", "ball", 1), 15);
            unit.Descriptor.AddBuff(Blueprint<BlueprintBuff>("buff"), unit, TimeSpan.FromSeconds(6));
            shots["Deadeye"] = RuleShot(unit, far, musket, TwoRounds("ball", "ball", 1), 15);
            Expect((string)shots["plain"]["defense"] == "ordinary" && (int)shots["plain"]["toPlainAttack"] == -6 && (int)shots["plain"]["grit"] == 0, "the plain shot at 130 feet: " + shots["plain"].ToString(Newtonsoft.Json.Formatting.None));
            Expect((string)shots["Deadeye"]["defense"] == "touch" && (int)shots["Deadeye"]["toPlainAttack"] == -6 && (int)shots["Deadeye"]["grit"] == -1, "Deadeye at 130 feet: " + shots["Deadeye"].ToString(Newtonsoft.Json.Formatting.None));
            foreach (object wait in EndDuel(far)) yield return wait;
            SetState(musket, TwoRounds("ball", "paper", 2));
            observer.Shooters.Remove(unit);
            game.IsPaused = true;
        }

        private void JudgeTraveller(UnitEntityData unit, JObject row)
        {
            row["training"] = TrainingHeld(unit);
            row["record"] = TrainingRecord(unit);
            row["signature"] = SignaturesOf(unit.Descriptor);
            row["snapShot"] = Owned(unit, OneSnapShot.AssetGuid);
            row["swordAndPistol"] = Owned(unit, SwordAndPistolFeat);
            row["focus"] = Has(unit.Descriptor, WeaponFocusParametrized, "DoubleBarreledPistol");
            row["missedTraining"] = HasMakeUp(unit);
            Expect(List(row["training"]) == "Pistol,Blunderbuss,DoubleBarreledPistol,DoubleBarreledMusket" && row["record"].Count() == 4 && !(bool)row["missedTraining"], "Gun Training: " + List(row["training"]));
            Expect(List(row["signature"]) == "Deadeye" && (int)row["snapShot"] == 1 && (int)row["swordAndPistol"] == 1 && (bool)row["focus"], "the feats: " + row.ToString(Newtonsoft.Json.Formatting.None));
        }

        private IEnumerator<object> JourneyLoaded()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = Named(Traveller);
            JudgeTraveller(unit, Row2(Record, "loaded"));
            ItemEntityWeapon musket = unit.Body.PrimaryHand.MaybeWeapon;
            ExpectBarrels(Record, "musket", musket, "ball/paper next 2, Normal", "the saved musket");
            JObject ledger = StarterLedger(unit);
            Record["ledger"] = ledger;
            Expect((long)ledger["grants"] == 0 && (bool)ledger["owners"][unit.UniqueId]["received"] && ledger["owners"][unit.UniqueId]["bound"].Count() == 1, "the starter after the load");
            Record["Oleg"] = Counter(OlegTable);
            Expect(!Record["Oleg"]["guns"].Any(), "a bought firearm is back at Oleg's");
            yield return null;
        }

        // ---- GS12-B: a save of the released version ----

        /// <summary>The named firearms of the campaign.</summary>
        private static BlueprintItemWeapon[] NamedGuns() => ((Array)Member(ProductStatic(Bootstrap, "MagicFirearms"), "Entries")).Cast<object>()
            .Where(entry => (bool)Member(Member(entry, "Spec"), "IsNamedCampaignUnique")).Select(entry => (BlueprintItemWeapon)Member(entry, "Item")).ToArray();

        private static ItemsCollection GoodsOf(string table) => Game.Instance.Player.SharedVendorTables.GetTable(ResourcesLibrary.TryGetBlueprint<BlueprintSharedVendorTable>(table));

        /// <summary>
        /// Runs in the released version and uses only what that version has: a level 17 Gunslinger with three trained types and a broken
        /// starter, a shooter who has paid for Deadeye, every named firearm, loaded firearms, a shortcut, and two shops that were visited.
        /// </summary>
        private IEnumerator<object> OlderPlay()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            BlueprintAbility deadeye = Blueprint<BlueprintAbility>("ability");
            UnitEntityData veteran = StarterCompanion(Near(2f, 0f)), paid = StarterCompanion(Near(2f, 2f));
            veteran.Descriptor.CustomName = Veteran17;
            paid.Descriptor.CustomName = PaidShooter;
            foreach (UnitEntityData unit in new[] { veteran, paid }) { unit.IsBrainActive = false; SetStats(unit, 12, 18, 14, 10, 16, 10); }
            var kinds = new Dictionary<int, string> { [5] = "Pistol", [9] = "Musket", [13] = "Blunderbuss" };
            JObject levels = Row2(Record, "levels");
            for (int level = 1; level <= 17; level++)
            {
                var step = new JObject();
                LevelWith(veteran, slinger, level, kinds.ContainsKey(level) ? new[] { TrainingPick(kinds[level]) } : new Pick[0], step);
                if (kinds.ContainsKey(level)) { levels[level.ToString()] = step["picks"]; Expect(step["picks"].All(pick => (bool)pick["selected"]), "level " + level + " took no training"); }
            }
            LevelWith(paid, slinger, 1, new Pick[0], new JObject());
            ItemEntityWeapon starter = veteran.Body.PrimaryHand.MaybeWeapon ?? veteran.Body.SecondaryHand.MaybeWeapon;
            Expect(starter != null && ReferenceEquals(starter.Blueprint, Firearm("Pistol")), "the released version gives a pistol");
            SetState(starter, StateOf(1, "Broken"));
            SetRounds(Equip(paid, Firearm("Pistol")), true);
            var named = new JArray();
            Record["named"] = named;
            foreach (BlueprintItemWeapon blueprint in NamedGuns())
            {
                var item = (ItemEntityWeapon)ItemsEntityFactory.CreateEntity(blueprint);
                game.Player.Inventory.Add(item);
                named.Add(blueprint.name);
            }
            Expect(named.Count > 0, "no named firearm");
            ItemEntityWeapon loose = (ItemEntityWeapon)ItemsEntityFactory.CreateEntity(Firearm("Musket"));
            game.Player.Inventory.Add(loose);
            SetState(loose, StateOf(1, "Normal"));
            veteran.UISettings.GetSlot(5, veteran);
            veteran.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = veteran, Ability = veteran.Descriptor.Abilities.GetAbility(deadeye).Data }, 3);
            int oleg = GoodsOf(OlegTable).Sum(item => item.Count), capital = GoodsOf(Id("capital")).Sum(item => item.Count);
            // The save itself carries what the later version has to find.
            veteran.Descriptor.CustomName = Veteran17 + "|" + oleg + "|" + capital + "|" + named.Count;
            Record["goods"] = new JArray(oleg, capital);
            yield return GameSeconds(0.5);
            SetGrit(paid, Blueprint<BlueprintAbilityResource>("grit"), 3);
            foreach (object wait in DeadeyeArm(paid, deadeye, Blueprint<BlueprintBuff>("buff"), Row2(Record, "Deadeye"))) yield return wait;
            game.IsPaused = true;
            Record["grit"] = Grit(paid);
            Record["armed"] = LiveDeadeye(paid, Blueprint<BlueprintBuff>("buff")).Length;
            Expect((int)Record["grit"] == 2 && (int)Record["armed"] == 1, "the released version has not armed Deadeye for 1 grit");
        }

        private IEnumerator<object> OlderLoaded()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            UnitEntityData veteran = game.Player.AllCharacters.Single(unit => (unit.Descriptor.CustomName ?? "").StartsWith(Veteran17, StringComparison.Ordinal)), paid = Named(PaidShooter);
            string[] saved = veteran.Descriptor.CustomName.Split('|');
            bool again = Id("visit") == "again";
            JObject shops = Row2(Record, "shops");
            foreach (var shop in DoubleShops)
            {
                JObject counted = Counter(shop.Item2);
                shops[shop.Item1] = counted;
                Expect(JToken.DeepEquals(counted["guns"], Guns(shop.Item3)) && (int)counted["otherGoods"] == int.Parse(saved[shop.Item1 == "Oleg" ? 1 : 2]),
                    shop.Item1 + ": not one of each new firearm beside the old stock: " + counted.ToString(Newtonsoft.Json.Formatting.None));
            }

            JObject row = Row2(Record, "veteran");
            JObject ledger = StarterLedger(veteran);
            row["ledger"] = ledger;
            row["training"] = TrainingHeld(veteran);
            row["missedTraining"] = HasMakeUp(veteran);
            var slot = veteran.UISettings.GetSlot(3, veteran) as MechanicActionBarSlotAbility;
            row["shortcut"] = slot == null || slot.Ability == null ? null : slot.Ability.Blueprint.name;
            ItemEntityWeapon starter = game.Player.Inventory.Items.OfType<ItemEntityWeapon>().Concat(game.Player.AllCharacters.Select(unit => unit.Body.PrimaryHand.MaybeWeapon)).Where(item => item != null).Distinct()
                .Single(item => ReferenceEquals(item.Blueprint, Firearm("Pistol")) && ReferenceEquals(ProductItems.BatteredOwner(item), veteran));
            row["starter"] = FullState(starter);
            Expect((long)ledger["grants"] == 0 && (bool)ledger["owners"][veteran.UniqueId]["received"] && !ledger["owners"][veteran.UniqueId]["choices"].Any() && ledger["owners"][veteran.UniqueId]["bound"].Count() == 1,
                "the load changed the old starter or asked for a choice");
            Expect((string)row["starter"]["condition"] == "Broken" && (int)row["starter"]["loadedRounds"] == 1, "the old starter is no longer loaded and Broken");
            Expect((string)row["shortcut"] == Blueprint<BlueprintAbility>("ability").name, "the Deadeye shortcut is lost");

            var named = new JArray(NamedGuns().Select(blueprint => (object)new JObject
            {
                ["name"] = blueprint.name, ["count"] = game.Player.Inventory.Count(blueprint),
                ["enchantmentsKept"] = game.Player.Inventory.Items.OfType<ItemEntityWeapon>().Where(item => ReferenceEquals(item.Blueprint, blueprint)).All(item => blueprint.Enchantments.All(value => item.Enchantments.Any(live => ReferenceEquals(live.Blueprint, value))))
            }).ToArray());
            Record["named"] = named;
            Expect(named.Count == int.Parse(saved[3]) && named.All(value => (int)value["count"] == 1 && (bool)value["enchantmentsKept"]), "a named firearm changed");
            ItemEntityWeapon loose = game.Player.Inventory.Items.OfType<ItemEntityWeapon>().First(item => ReferenceEquals(item.Blueprint, Firearm("Musket")) && ProductItems.BatteredOwner(item) == null);
            Record["musket in the bags"] = FullState(loose);
            Expect((int)Record["musket in the bags"]["loadedRounds"] == 1 && (string)Record["musket in the bags"]["condition"] == "Normal", "the loaded musket in the bags changed");

            if (again)
            {
                Expect(!(bool)row["missedTraining"] && List(row["training"]) == "Pistol,Musket,Blunderbuss,DoubleBarreledMusket", "the made-up training after another load");
                yield break;
            }

            // The shot that was paid for under the old price costs nothing more. First, because its state runs out.
            JObject old = Row2(Record, "paid Deadeye");
            old["state"] = SavedDeadeye(paid);
            Expect((int)old["state"]["paid"] == 1 && (int)old["state"]["unpaid"] == 0 && (int)old["state"]["grit"] == 2, "the paid Deadeye changed in the load: " + old["state"].ToString(Newtonsoft.Json.Formatting.None));
            FindProjectileLane(out Vector3 from, out Vector3 to);
            paid.Position = from;
            UnitEntityData target = Sturdy(paid, from + (to - from).normalized * 2.4f);
            observer.Shooters.Add(paid);
            PlaceTarget(paid, target, 30d);
            ItemEntityWeapon pistol = paid.Body.PrimaryHand.MaybeWeapon;
            old["shot at 30 feet"] = RuleShot(paid, target, pistol, StateOf(1, "Normal"), 15);
            old["left"] = LiveDeadeye(paid, Blueprint<BlueprintBuff>("paidBuff")).Length;
            Expect((string)old["shot at 30 feet"]["defense"] == "touch" && (int)old["shot at 30 feet"]["grit"] == 0 && (int)old["left"] == 0, "the paid shot: " + old["shot at 30 feet"].ToString(Newtonsoft.Json.Formatting.None));
            foreach (object wait in EndDuel(target)) yield return wait;
            observer.Shooters.Remove(paid);

            // The fourth choice, lost in the released version, is made now, once.
            Expect((bool)row["missedTraining"] && row["training"].Count() == 3, "the missed training is not offered");
            foreach (object wait in AnswerMakeUp(veteran, "DoubleBarreledMusket", true, Row2(row, "choice"))) yield return wait;
            Expect((bool?)row["choice"]["stillOffered"] == false && row["choice"]["held"].Count() == 4, "the missed training was not made up");
            game.IsPaused = true;
        }

        // ---- the lists of two other mods ----

        /// <summary>The favored class misfire bonus and Martial Performance each name both new firearms, and each helps only its own.</summary>
        private IEnumerator<object> OptionalLists()
        {
            Game.Instance.IsPaused = true;
            BlueprintFeatureSelection[] selections = ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().ToArray();
            object set = ProductStatic(Bootstrap, "FavoredClassLeaves");
            var martial = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(MartialPerformanceList);
            UnitEntityData dwarf = Mercenary("Dwarf", Near(2f, 0f)), human = Mercenary("Human", Near(2f, 2f));
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            foreach (var one in new[] { Tuple.Create(dwarf, DwarfRace), Tuple.Create(human, HumanRaceId) })
            {
                one.Item1.Descriptor.Progression.SetRace(ResourcesLibrary.TryGetBlueprint<BlueprintRace>(one.Item2));
                LevelWith(one.Item1, slinger, 1, StarterPick("Pistol"), new JObject());
            }
            FindProjectileLane(out Vector3 from, out Vector3 to);
            UnitEntityData shooter = Gunslinger("OptionalLists", from, 5, 14), target = Sturdy(shooter, from + (to - from).normalized * 2.4f);
            shooter.IsBrainActive = false;
            observer.Shooters.Add(shooter);
            yield return GameSeconds(0.2);
            Game.Instance.IsPaused = false;
            JObject rows = Row2(Record, "lists");
            foreach (string kind in DoubleKinds)
            {
                JObject row = Row2(rows, kind);
                object pair = set.GetType().GetMethod("Pair", Any).Invoke(set, new object[] { "gunslinger.misfire-by-firearm-type", kind });
                if (pair == null) { findings.Add(kind + ": no favored class counter"); continue; }
                BlueprintFeature full = (BlueprintFeature)Member(pair, "Full"), partial = (BlueprintFeature)Member(pair, "Partial");
                row["favored"] = new JArray(new[] { partial, full }.Select(leaf => (object)new JObject
                {
                    ["name"] = leaf.Name, ["text"] = leaf.Description, ["icon"] = leaf.Icon == null ? null : leaf.Icon.name, ["ranks"] = leaf.Ranks,
                    ["lists"] = selections.Count(list => list.AllFeatures != null && list.AllFeatures.Contains(leaf)),
                    ["dwarf"] = leaf.ComponentsArray.Where(value => value.GetType().Name == "PrerequisiteFavoredClassAncestry").Cast<Prerequisite>().All(value => value.Check(null, dwarf.Descriptor, null)),
                    ["human"] = leaf.ComponentsArray.Where(value => value.GetType().Name == "PrerequisiteFavoredClassAncestry").Cast<Prerequisite>().All(value => value.Check(null, human.Descriptor, null))
                }).ToArray());
                Expect(row["favored"].All(leaf => (string)leaf["icon"] != null && (int)leaf["lists"] == 1 && (bool)leaf["dwarf"] && !(bool)leaf["human"]), kind + ": the favored class choice is not in one list, for its races");

                // Four choices for this type: its misfire value is 1 lower, and no other firearm's.
                int edge = kind == "DoubleBarreledPistol" ? 2 : 3;
                string other = DoubleKinds.Single(value => value != kind);
                ItemEntityWeapon gun = HoldGun(shooter, kind);
                row["misfires before"] = RuleShot(shooter, target, gun, TwoRounds("ball", "ball", 1), edge);
                Kingmaker.UnitLogic.Feature earned = shooter.Descriptor.Progression.Features.AddFeature(full, null);
                row["misfires after"] = RuleShot(shooter, target, gun, TwoRounds("ball", "ball", 1), edge);
                row["one lower still misfires"] = RuleShot(shooter, target, gun, TwoRounds("ball", "ball", 1), edge - 1);
                ItemEntityWeapon second = HoldGun(shooter, other);
                row["the other firearm"] = RuleShot(shooter, target, second, TwoRounds("ball", "ball", 1), other == "DoubleBarreledPistol" ? 2 : 3);
                shooter.Descriptor.Progression.Features.RemoveFact(earned);
                Expect(!(bool)row["misfires before"]["withoutMisfire"] && (bool)row["misfires after"]["withoutMisfire"] && !(bool)row["one lower still misfires"]["withoutMisfire"] && !(bool)row["the other firearm"]["withoutMisfire"],
                    kind + ": the favored class bonus: " + new JArray(row["misfires before"], row["misfires after"], row["one lower still misfires"], row["the other firearm"]).ToString(Newtonsoft.Json.Formatting.None));

                BlueprintFeature performance = martial == null ? null : martial.AllFeatures.SingleOrDefault(value => value.name == "KMG_MartialPerformance_" + kind);
                row["performance"] = performance == null ? null : new JObject { ["name"] = performance.Name, ["icon"] = performance.Icon == null ? null : performance.Icon.name };
                Expect(performance != null && performance.Icon != null && performance.Name.Contains(DoubleGun(kind).Name), kind + ": not in Martial Performance");
                if (performance == null) continue;
                second = HoldGun(shooter, other);
                int otherBefore = (int)BrokenNumbers(shooter, target, second)["attack"];
                gun = HoldGun(shooter, kind);
                int before = (int)BrokenNumbers(shooter, target, gun)["attack"];
                Kingmaker.UnitLogic.Feature performed = shooter.Descriptor.Progression.Features.AddFeature(performance, null);
                row["gain"] = (int)BrokenNumbers(shooter, target, gun)["attack"] - before;
                second = HoldGun(shooter, other);
                row["gain with the other"] = (int)BrokenNumbers(shooter, target, second)["attack"] - otherBefore;
                shooter.Descriptor.Progression.Features.RemoveFact(performed);
                Expect((int)row["gain"] == 1 && (int)row["gain with the other"] == 0, kind + ": Martial Performance gives " + row["gain"] + " and " + row["gain with the other"]);
            }
            foreach (object wait in EndDuel(target)) yield return wait;
            Game.Instance.IsPaused = true;
        }
    }
}
