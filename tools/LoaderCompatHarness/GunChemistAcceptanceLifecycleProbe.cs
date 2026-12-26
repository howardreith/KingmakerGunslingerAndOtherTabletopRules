using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC01, through Kingmaker's own lifecycle: character creation and every level-up are made with
    /// the native level-up controller and committed with LevelUpController.Commit (the product's starter hooks patch that
    /// commit and LevelUpHelper.AddStartingItems); respecs are Player.RespecCompanion on the fixture main character, driven
    /// by the product's existing respec handler and committed through the native success callback. No product transaction
    /// is called directly. Cases: a fresh level-1 Gun Chemist companion, its level-ups to 20 (grants, exclusions, pool,
    /// Savant, Fast Ordnance, no refill), Intelligence raised and lowered, Gunslinger-then-Gun Chemist and the reverse, an
    /// existing Gunslinger whose starter was removed or transferred before taking Gun Chemist, the main character's first
    /// entry into Gun Chemist by respec, respec out (its infusions lose validity; another creator's infusion is untouched),
    /// respec back (no second starter), a temporarily absent creator's infusion, and ordinary firing with the pool empty.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BombsFeatureGuid = "c59b2f256f5a70a4d896568658315b7d";
        private const string FastBombsFeatureGuid = "128c5fccec5ca724281a4907b1f0ac83";
        private const string NativeBombAbilityGuid = "5fa0111ac60ed194db82d3110a9d0352";

        private static bool HasStarterReceipt(UnitEntityData unit)
        {
            var transaction = Product(StarterTransactionType);
            object provider = transaction.GetField("OwnershipParts", Any).GetValue(null);
            object[] args = { unit, null };
            if (!(bool)provider.GetType().GetMethod("TryGetExisting", Any).Invoke(provider, args)) return false;
            var id = transaction.GetMethod("OwnerId", Any).Invoke(null, new object[] { unit.Descriptor });
            return (bool)args[1].GetType().GetMethod("HasReceipt", Any).Invoke(args[1], new[] { id });
        }

        private IEnumerator<object> GunChemistLegacyStarter()
        {
            Game.Instance.IsPaused = true;
            var main = Game.Instance.Player.MainCharacter.Value;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var rows = new JObject();
            Record["legacyStarter"] = rows;
            var intake = DescribeLifecycle(main);
            rows["beforeLevel"] = intake;
            intake["receipt"] = HasStarterReceipt(main);
            intake["gunslinger"] = main.Descriptor.Progression.GetClassLevel(gunslinger);
            var starter = OwnerBoundStarter(main);
            intake["starter"] = ItemProof(starter as ItemEntityWeapon);
            Expect((int)intake["gunslinger"] > 0 && (bool)intake["receipt"] && (bool)intake["gunsmithing"] &&
                (int)intake["craftFlareFacts"] == 1 && (int)intake["craftDragonFacts"] == 1,
                "legacy: missing receipt, Gunsmithing or either exact recipe before any new level");
            if (starter == null || !HasStarterReceipt(main))
            {
                findings.Add("legacy: missing original owner-bound starter or receipt");
                yield break;
            }
            var inventory = Game.Instance.Player.Inventory;
            inventory.Remove(starter);
            string originalOwner = main.UniqueId;
            rows["owner"] = originalOwner;
            rows["removed"] = !inventory.Items.Contains(starter) && starter.HoldingSlot == null && OwnerBoundStarter(main) == null;
            Expect((bool)rows["removed"], "legacy: starter still present after removal");
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var cartridges = Cartridges();
            using (var ammo = new AmmunitionScope())
            {
                Func<JObject> stock = () => LifecycleStock(kit, ammo, (BlueprintItem)Member(cartridges, "Flare"),
                    (BlueprintItem)Member(cartridges, "DragonsBreath"));
                long grants = Counter(StarterTransactionType, "Grants");
                rows["stockBefore"] = stock();
                foreach (bool back in new[] { false, true })
                {
                    string key = back ? "return" : "exit";
                    foreach (object wait in RespecInto(rows, key, new Pick[0], null, back ? alchemist : null,
                        (controller, evidence) => CompleteRespec(controller, evidence, back ? archetype : null))) yield return wait;
                    main = Game.Instance.Player.MainCharacter.Value;
                    var proof = DescribeLifecycle(main);
                    rows[key + "State"] = proof;
                    proof["receipt"] = HasStarterReceipt(main);
                    proof["gunslinger"] = main.Descriptor.Progression.GetClassLevel(gunslinger);
                    proof["grants"] = Counter(StarterTransactionType, "Grants") - grants;
                    proof["stockDelta"] = StockDelta((JObject)rows["stockBefore"], stock());
                    // Resolve no class-specific starter for a level-zero owner. Inspect the exact
                    // old item and every owner-bound weapon remaining in the actual inventory.
                    var transaction = Product(StarterTransactionType);
                    var all = (ItemEntityWeapon[])transaction.GetMethod("FindOwnerBoundProductionFirearms", Any)
                        .Invoke(null, new object[] { Game.Instance.Player.Inventory, main });
                    proof["originalOwner"] = main.UniqueId == originalOwner;
                    proof["owned"] = new JArray(all.Select(a => ItemProof(a)));
                    proof["absent"] = (bool)proof["originalOwner"] && !Game.Instance.Player.Inventory.Items.Contains(starter) &&
                        starter.HoldingSlot == null && all.Length == 0;
                    Expect(RespecCommitted(rows, key) && (bool)proof["receipt"] && (int)proof["gunslinger"] == 0 &&
                        (bool)proof["isGunChemist"] == back && (bool)proof["absent"] && (long)proof["grants"] == 0 &&
                        ((JObject)proof["stockDelta"]).Properties().All(p => (int)p.Value == 0),
                        "legacy: " + key + " did not commit cleanly or restored an entitlement");
                    if (!RespecCommitted(rows, key)) yield break;
                }
            }
        }

        private bool HasGuid(UnitEntityData unit, string guid)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(guid);
            return blueprint != null && unit.Descriptor.HasFact(blueprint);
        }

        private JObject DescribeLifecycle(UnitEntityData unit)
        {
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            object cartridges = Cartridges();
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var craftFlare = (BlueprintAbility)Member(cartridges, "CraftFlare");
            var craftDragon = (BlueprintAbility)Member(cartridges, "CraftDragonsBreath");
            var gunsmithing = (BlueprintFeature)Member(ProductStatic(Bootstrap, "GunslingerClass"), "Gunsmithing");
            UnitDescriptor d = unit.Descriptor;
            Type runtime = Product(GunChemistRuntimeType);
            return new JObject
            {
                ["characterLevel"] = d.Progression.CharacterLevel,
                ["alchemistLevel"] = (int)runtime.GetMethod("AlchemistLevel", Any).Invoke(null, new object[] { d }),
                ["isGunChemist"] = (bool)runtime.GetMethod("IsGunChemist", Any).Invoke(null, new object[] { d }),
                ["classGrit"] = (bool)Product("KingmakerGunslinger.Grit.GritOwnership").GetMethod("HasClassGrit", Any)
                    .Invoke(null, new object[] { d }),
                ["mayFire"] = MayFire(unit),
                ["ordnance"] = d.HasFact((BlueprintUnitFact)Member(set, "Ordnance")),
                ["gunsmithing"] = d.HasFact(gunsmithing),
                ["gunsmith"] = d.HasFact((BlueprintUnitFact)Member(set, "Gunsmith")),
                ["savantRank"] = d.Progression.Features.GetRank((BlueprintFeature)Member(set, "CartridgeSavant")),
                ["fastOrdnance"] = d.HasFact((BlueprintUnitFact)Member(set, "FastOrdnance")),
                ["bombs"] = HasGuid(unit, BombsFeatureGuid),
                ["bombAbility"] = HasGuid(unit, NativeBombAbilityGuid),
                ["throwAnything"] = HasGuid(unit, ThrowAnythingGuid),
                ["fastBombs"] = HasGuid(unit, FastBombsFeatureGuid),
                ["poisonResistance"] = HasGuid(unit, PoisonResistanceGuid),
                ["poisonImmunity"] = HasGuid(unit, PoisonImmunityGuid),
                ["usesMax"] = resource.GetMaxAmount(d),
                ["usesLeft"] = d.Resources.GetResourceAmount(resource),
                ["craftFlareFacts"] = d.Abilities.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint, craftFlare)),
                ["craftDragonFacts"] = d.Abilities.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint, craftDragon)),
                ["intelligence"] = d.Stats.Intelligence.ModifiedValue
            };
        }

        private JObject LifecycleStock(BlueprintItem kit, AmmunitionScope ammo, BlueprintItem flare, BlueprintItem dragon)
        {
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            return new JObject
            {
                ["kit"] = inventory.Count(kit), ["powder"] = inventory.Count(ammo.Powder), ["balls"] = inventory.Count(ammo.Ball),
                ["paper"] = inventory.Count(ammo.Paper), ["flare"] = inventory.Count(flare), ["dragon"] = inventory.Count(dragon)
            };
        }

        private static JObject StockDelta(JObject before, JObject after)
        {
            var delta = new JObject();
            foreach (var pair in after) delta[pair.Key] = (int)pair.Value - (int)before[pair.Key];
            return delta;
        }

        /// <summary>
        /// Completes a respec's reopened build through the native controller (point buy, attribute points, open selections,
        /// skills and spell selections), recording what was open first; the product's respec harness then fills the rest.
        /// </summary>
        private static bool CompleteRespec(LevelUpController controller, JObject evidence, BlueprintArchetype archetype)
        {
            var actions = new JArray();
            evidence["actions"] = actions;
            JObject Snapshot()
            {
                var state = controller.State;
                return new JObject
                {
                    ["class"] = state.SelectedClass?.name,
                    ["archetype"] = archetype != null && state.SelectedClass != null &&
                        controller.Preview.Progression.GetClassData(state.SelectedClass)?.Archetypes.Contains(archetype) == true,
                    ["points"] = state.StatsDistribution.Points, ["pointBuy"] = state.StatsDistribution.Available,
                    ["extraSpells"] = new JArray(state.SpellSelections.Select(x => x.ExtraSelected?.Count(value => value == null) ?? 0)),
                    ["actions"] = new JArray(controller.LevelUpActions.Select(action => action.GetType().Name)),
                    ["complete"] = state.IsComplete()
                };
            }
            bool TryAction(string name, Func<bool> perform)
            {
                var row = new JObject { ["call"] = name, ["before"] = Snapshot() };
                actions.Add(row);
                try { bool accepted = perform(); row["accepted"] = accepted; return accepted; }
                catch (Exception ex) { row["exception"] = ex.ToString(); throw; }
                finally { row["after"] = Snapshot(); }
            }

            // An out-of-order choice can rebuild both State and Preview. Always read the live controller.
            if (archetype != null && !TryAction("AddArchetype(BlueprintArchetype)", () => controller.AddArchetype(archetype)))
                return false;
            if (controller.State.CanSelectRaceStat)
                TryAction("SelectRaceStat(Intelligence)", () => controller.SelectRaceStat(StatType.Intelligence));
            var order = new[] { StatType.Intelligence, StatType.Dexterity, StatType.Constitution,
                StatType.Wisdom, StatType.Strength, StatType.Charisma };
            for (int guard = 0; guard < 40 && !controller.State.StatsDistribution.IsComplete(); guard++)
                if (!order.Any(stat => controller.State.StatsDistribution.CanAdd(stat) &&
                    TryAction("AddStatPoint(" + stat + ")", () => controller.AddStatPoint(stat)))) break;
            var filler = Product("KingmakerGunslinger.RuntimeTesting.FavoredClassLevelUpHarness").GetMethod("FillOthers", Any);
            evidence["nativeChoices"] = (JObject)filler.Invoke(null, new object[] { controller, new string[0] });
            // Alchemists use ExtraSelected for formula choices even when every normal level slot is absent.
            var spellChoices = new JArray();
            evidence["spells"] = spellChoices;
            for (int choice = 0; choice < 48 && !controller.State.IsComplete(); choice++)
                if (!BrownFurProbe.ChooseCombinationSpell(controller, spellChoices)) break;
            evidence["final"] = Snapshot();
            return true;
        }

        private static bool finishCallOfTheWildCreation;

        private IEnumerator<object> GunChemistAcceptanceLifecycle()
        {
            finishCallOfTheWildCreation = AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            object cartridges = Cartridges();
            var flare = (BlueprintItem)Member(cartridges, "Flare");
            var dragon = (BlueprintItem)Member(cartridges, "DragonsBreath");
            var kit = (BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit");
            var ammo = new AmmunitionScope();
            var rows = new JObject();
            Record["lifecycle"] = rows;
            Func<JObject> stock = () => LifecycleStock(kit, ammo, flare, dragon);
            Func<long> grants = () => Counter(StarterTransactionType, "Grants");

            // 1. A fresh level-1 Gun Chemist through native character creation (CharGen controller, Commit).
            UnitEntityData fresh = StarterCompanion(Near(2f, 0f));
            var row = new JObject { ["stockBefore"] = stock() };
            rows["freshCreation"] = row;
            long g0 = grants();
            LevelWith(fresh, alchemist, 1, new Pick[0], row, false, archetype);
            row["grantsDelta"] = grants() - g0;
            row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
            row["starterHeld"] = StarterCount(fresh);
            row["pointBuyIntelligence"] = fresh.Descriptor.Stats.Intelligence.BaseValue;
            // Fixture: Intelligence 18 after the native point buy, so the level-20 pool is 20 + 4.
            fresh.Descriptor.Stats.Intelligence.BaseValue = 18;
            row["unit"] = DescribeLifecycle(fresh);
            JObject u = (JObject)row["unit"];
            Expect((long)row["grantsDelta"] == 1 && (int)row["stockDelta"]["kit"] == 1 && (int)row["stockDelta"]["powder"] == 20 &&
                (int)row["stockDelta"]["balls"] == 20 && (int)row["stockDelta"]["flare"] == 0 && (int)row["stockDelta"]["dragon"] == 0 &&
                (int)row["stockDelta"]["paper"] == 0 && (int)row["starterHeld"] >= 1,
                "fresh creation: not exactly one starter (pistol, 20 powder, 20 balls, one kit) with no special cartridges");
            Expect((bool)u["isGunChemist"] && (bool)u["ordnance"] && (bool)u["gunsmithing"] && (bool)u["gunsmith"] && (bool)u["mayFire"] &&
                !(bool)u["classGrit"] && !(bool)u["bombs"] && !(bool)u["bombAbility"] && !(bool)u["throwAnything"] &&
                (int)u["craftFlareFacts"] == 1 && (int)u["craftDragonFacts"] == 1,
                "fresh creation: wrong grants (ordnance, Gunsmithing, Gunsmith, firing authority, recipes) or a bomb, Throw Anything or grit leak");

            // 2. Native level-ups 2..20, recording the pool before and after each (no refill).
            var levels = new JObject();
            rows["levels"] = levels;
            for (int level = 2; level <= 20; level++)
            {
                var levelRow = new JObject();
                JObject before = DescribeLifecycle(fresh);
                if ((int)before["usesLeft"] > 0) fresh.Descriptor.Resources.Spend(resource, 1);
                levelRow["usesLeftBefore"] = fresh.Descriptor.Resources.GetResourceAmount(resource);
                long gl = grants();
                LevelWith(fresh, alchemist, level, new Pick[0], levelRow);
                levelRow["grantsDelta"] = grants() - gl;
                levelRow["unit"] = DescribeLifecycle(fresh);
                levels[level.ToString()] = levelRow;
                JObject now = (JObject)levelRow["unit"];
                Expect((int)now["alchemistLevel"] == level && (long)levelRow["grantsDelta"] == 0 && !(bool)now["bombs"] &&
                    !(bool)now["bombAbility"] && !(bool)now["fastBombs"] && !(bool)now["throwAnything"] && !(bool)now["poisonResistance"] &&
                    !(bool)now["classGrit"] && (int)now["craftFlareFacts"] == 1 && (int)now["craftDragonFacts"] == 1,
                    "level " + level + ": a bomb, poison or grit grant leaked, a recipe duplicated, or a second starter was granted");
                Expect((int)now["usesLeft"] == (int)levelRow["usesLeftBefore"],
                    "level " + level + ": the level-up refilled or drained the ordnance pool");
            }
            JObject l20 = (JObject)levels["20"]["unit"];
            Expect((int)l20["usesMax"] == 20 + 4 && (int)l20["savantRank"] == 7 && (bool)l20["fastOrdnance"] && !(bool)l20["poisonImmunity"],
                "level 20: pool, Savant rank 7, Fast Ordnance or the poison line is wrong");
            foreach (int breakpoint in new[] { 2, 5, 8, 11, 14, 17 })
                Expect((int)levels[breakpoint.ToString()]["unit"]["savantRank"] == (breakpoint + 1) / 3,
                    "Savant rank at level " + breakpoint);

            // 3. Intelligence raised and lowered: capacity follows, no refill.
            var intel = new JObject { ["before"] = DescribeLifecycle(fresh) };
            rows["intelligence"] = intel;
            ModifiableValue.Modifier raised = fresh.Descriptor.Stats.Intelligence.AddModifier(4, (GameLogicComponent)null, ModifierDescriptor.Enhancement);
            intel["raised"] = DescribeLifecycle(fresh);
            raised.Remove();
            intel["restored"] = DescribeLifecycle(fresh);
            ModifiableValue.Modifier lowered = fresh.Descriptor.Stats.Intelligence.AddModifier(-8, (GameLogicComponent)null, ModifierDescriptor.Penalty);
            intel["lowered"] = DescribeLifecycle(fresh);
            lowered.Remove();
            intel["afterLowered"] = DescribeLifecycle(fresh);
            Expect((int)intel["raised"]["usesMax"] == (int)intel["before"]["usesMax"] + 2 &&
                (int)intel["raised"]["usesLeft"] == (int)intel["before"]["usesLeft"] &&
                (int)intel["lowered"]["usesMax"] == (int)intel["before"]["usesMax"] - 4 &&
                (int)intel["afterLowered"]["usesMax"] == (int)intel["before"]["usesMax"] &&
                (int)intel["afterLowered"]["usesLeft"] <= (int)intel["before"]["usesLeft"],
                "Intelligence change: capacity did not follow the modifier, or the change refilled the pool");

            // 4. Gunslinger then Gun Chemist, and the reverse; one starter each.
            UnitEntityData slingerFirst = StarterCompanion(Near(2f, 1.5f));
            row = new JObject { ["stockBefore"] = stock() };
            rows["gunslingerThenGunChemist"] = row;
            g0 = grants();
            var first = new JObject();
            LevelWith(slingerFirst, gunslinger, 1, new Pick[0], first);
            row["gunslinger"] = first;
            row["grantsAfterGunslinger"] = grants() - g0;
            row["stockAfterGunslinger"] = StockDelta((JObject)row["stockBefore"], stock());
            var second = new JObject();
            LevelWith(slingerFirst, alchemist, 1, new Pick[0], second, true, archetype);
            row["gunChemist"] = second;
            row["grantsDelta"] = grants() - g0;
            row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
            row["starterHeld"] = StarterCount(slingerFirst);
            row["unit"] = DescribeLifecycle(slingerFirst);
            Expect((long)row["grantsDelta"] == 1 && (int)row["stockDelta"]["kit"] == (int)row["stockAfterGunslinger"]["kit"] &&
                (int)row["stockDelta"]["powder"] == (int)row["stockAfterGunslinger"]["powder"] &&
                (int)row["stockDelta"]["flare"] == 0 && (int)row["stockDelta"]["dragon"] == 0 &&
                (bool)row["unit"]["isGunChemist"] && (bool)row["unit"]["classGrit"] && (int)row["unit"]["craftFlareFacts"] == 1,
                "Gunslinger then Gun Chemist: not exactly one starter, a duplicated kit or ammunition, or a duplicated recipe");

            UnitEntityData chemistFirst = StarterCompanion(Near(2f, 3f));
            row = new JObject { ["stockBefore"] = stock() };
            rows["gunChemistThenGunslinger"] = row;
            g0 = grants();
            first = new JObject();
            LevelWith(chemistFirst, alchemist, 1, new Pick[0], first, false, archetype);
            row["gunChemist"] = first;
            row["stockAfterGunChemist"] = StockDelta((JObject)row["stockBefore"], stock());
            second = new JObject();
            LevelWith(chemistFirst, gunslinger, 1, new Pick[0], second, true);
            row["gunslinger"] = second;
            row["grantsDelta"] = grants() - g0;
            row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
            row["starterHeld"] = StarterCount(chemistFirst);
            row["unit"] = DescribeLifecycle(chemistFirst);
            Expect((long)row["grantsDelta"] == 1 && (int)row["stockDelta"]["kit"] == (int)row["stockAfterGunChemist"]["kit"] &&
                (int)row["stockDelta"]["balls"] == (int)row["stockAfterGunChemist"]["balls"] &&
                (bool)row["unit"]["classGrit"] && (bool)row["unit"]["isGunChemist"] && (int)row["unit"]["craftDragonFacts"] == 1,
                "Gun Chemist then Gunslinger: the native Gunslinger starter was not suppressed, or something duplicated");

            // 5. An existing Gunslinger whose starter was removed, and one whose starter was transferred.
            foreach (string mode in new[] { "removed", "transferred" })
            {
                UnitEntityData existing = StarterCompanion(Near(2f, mode == "removed" ? 4.5f : 6f));
                row = new JObject();
                rows["existingGunslingerStarter" + (mode == "removed" ? "Removed" : "Transferred")] = row;
                first = new JObject();
                LevelWith(existing, gunslinger, 1, new Pick[0], first);
                ItemEntity starter = OwnerBoundStarter(existing);
                row["starterFound"] = starter != null;
                if (starter != null)
                {
                    Game.Instance.Player.Inventory.Remove(starter);
                    if (mode == "transferred" && starter is ItemEntityWeapon)
                        slingerFirst.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem((ItemEntityWeapon)starter);
                }
                row["stockBefore"] = stock();
                g0 = grants();
                second = new JObject();
                LevelWith(existing, alchemist, 1, new Pick[0], second, true, archetype);
                row["gunChemist"] = second;
                row["grantsDelta"] = grants() - g0;
                row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
                row["unit"] = DescribeLifecycle(existing);
                Expect((bool)row["starterFound"] && (long)row["grantsDelta"] == 0 && (int)row["stockDelta"]["kit"] == 0 &&
                    (int)row["stockDelta"]["powder"] == 0 && (int)row["unit"]["craftFlareFacts"] == 1,
                    "existing Gunslinger (starter " + mode + "): taking Gun Chemist granted again or duplicated a recipe");
            }

            // 6. The main character: first entry into Gun Chemist by respec, an infusion it creates, respec out, respec back.
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            row = new JObject { ["before"] = DescribeLifecycle(main), ["stockBefore"] = stock() };
            rows["respecIn"] = row;
            g0 = grants();
            foreach (object wait in RespecInto(rows, "respecInNative", new Pick[0], null, alchemist,
                (controller, evidence) => CompleteRespec(controller, evidence, archetype))) yield return wait;
            if (!RespecCommitted(rows, "respecInNative")) yield break;
            main = Game.Instance.Player.MainCharacter.Value;
            row["grantsDelta"] = grants() - g0;
            row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
            row["unit"] = DescribeLifecycle(main);
            Expect((long)row["grantsDelta"] == 1 && (bool)row["unit"]["isGunChemist"] && (int)row["stockDelta"]["flare"] == 0,
                "respec in: the first entry into Gun Chemist by respec did not grant exactly one starter");

            var craft = Crafting();
            SetMoney(100);
            var allowance = new JObject { ["before"] = Balances(craft, main) };
            rows["respecCrafting"] = allowance;
            foreach (object step in CraftByCommand(main, craft.CraftFlare, allowance)) yield return step;
            allowance["afterCraft"] = Balances(craft, main);
            Expect(main.Descriptor.HasFact(craft.Marker), "respec in: completing the Flare recipe did not use the daily batch");

            // The main character's infusion on a pistol, then the pistol handed to the fresh companion; and the fresh
            // companion's own infusion on another pistol, as a control.
            Game.Instance.IsPaused = true;
            var mainPistol = new ItemEntityWeapon(Firearm("Pistol"));
            var otherPistol = new ItemEntityWeapon(Firearm("Pistol"));
            ammo.Exactly(20, 20, 0);
            main.Descriptor.Resources.Restore(resource);
            fresh.Descriptor.Resources.Restore(resource);
            ItemEntity mainPrior = main.Body.PrimaryHand.MaybeItem;
            if (mainPrior != null) main.Body.PrimaryHand.RemoveItem(false);
            main.Body.PrimaryHand.InsertItem(mainPistol);
            SetState(mainPistol, EmptyNormal());
            Toggle(main).IsOn = true;
            row = new JObject { ["load"] = ProductReload(main, Ammo("BlackPowder"), Ammo("LeadBall")) };
            rows["respecOut"] = row;
            main.Body.PrimaryHand.RemoveItem(false);
            if (mainPrior != null) main.Body.PrimaryHand.InsertItem((ItemEntityWeapon)mainPrior);
            fresh.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(mainPistol);
            fresh.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(otherPistol);
            fresh.Body.CurrentHandEquipmentSetIndex = 0;
            SetState(otherPistol, EmptyNormal());
            Toggle(fresh).IsOn = true;
            row["controlLoad"] = ProductReload(fresh, Ammo("BlackPowder"), Ammo("LeadBall"));
            row["transferredBefore"] = ReferenceEquals(fresh.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem, mainPistol);
            row["usesBeforeOut"] = Uses(main);
            Expect((bool)row["transferredBefore"], "respec out: the recipient does not hold the creator\'s exact pistol");
            row["mainItemBefore"] = ItemProof(mainPistol);
            row["controlItemBefore"] = ItemProof(otherPistol);
            long invalidations = Counter(GunChemistRuntimeType, "RespecInvalidations");
            g0 = grants();
            foreach (object wait in RespecInto(rows, "respecOutNative", new Pick[0], null, null,
                (controller, evidence) => CompleteRespec(controller, evidence, null))) yield return wait;
            main = Game.Instance.Player.MainCharacter.Value;
            row["grantsDelta"] = grants() - g0;
            allowance["afterOut"] = Balances(craft, main);
            Expect(main.Descriptor.HasFact(craft.Marker), "respec out discarded the spent batch");
            row["invalidations"] = Counter(GunChemistRuntimeType, "RespecInvalidations") - invalidations;
            row["unit"] = DescribeLifecycle(main);
            row["mainItemAfter"] = ItemProof(mainPistol);
            row["controlItemAfter"] = ItemProof(otherPistol);
            Expect((string)row["mainItemBefore"]["layerStatus"] == "Present" && (string)row["controlItemBefore"]["layerStatus"] == "Present",
                "respec out: the fixture infusions were not attached");
            Expect(!(bool)row["unit"]["isGunChemist"] && !(bool)row["unit"]["mayFire"] && (long)row["grantsDelta"] == 0 &&
                (long)row["invalidations"] >= 1 && (string)row["mainItemAfter"]["layerStatus"] == "Absent" &&
                (int)row["mainItemAfter"]["loadedRounds"] == 1 && (string)row["controlItemAfter"]["layerStatus"] == "Present",
                "respec out: authority stayed, the creator's infusion stayed valid, the base load was lost, or another creator's infusion was touched");

            row = new JObject { ["stockBefore"] = stock() };
            rows["respecBack"] = row;
            g0 = grants();
            foreach (object wait in RespecInto(rows, "respecBackNative", new Pick[0], null, alchemist,
                (controller, evidence) => CompleteRespec(controller, evidence, archetype))) yield return wait;
            main = Game.Instance.Player.MainCharacter.Value;
            row["grantsDelta"] = grants() - g0;
            row["stockDelta"] = StockDelta((JObject)row["stockBefore"], stock());
            row["unit"] = DescribeLifecycle(main);
            row["mainItemAfter"] = ItemProof(mainPistol);
            Expect((long)row["grantsDelta"] == 0 && (bool)row["unit"]["isGunChemist"] && (int)row["stockDelta"]["kit"] == 0 &&
                (string)row["mainItemAfter"]["layerStatus"] == "Absent",
                "respec back: a second starter was granted, or the stale infusion came back");

            allowance["afterBack"] = Balances(craft, main);
            allowance["sameRestAttempt"] = CompleteCraft(craft.CraftDragon, main);
            allowance["afterAttempt"] = Balances(craft, main);
            Expect(main.Descriptor.HasFact(craft.Marker) && JToken.DeepEquals(allowance["afterBack"], allowance["afterAttempt"]) &&
                (string)allowance["sameRestAttempt"]["outcome"] == "refused", "respec back: the already used crafting allowance was available");

            // 7. A temporarily absent creator: the fresh companion leaves the area; its infusion on a pistol another Gun
            // Chemist holds stays valid and fires live. Then ordinary firing with an empty pool.
            UnitEntityData shooter = chemistFirst;
            shooter.Descriptor.Stats.Dexterity.BaseValue = 18;
            shooter.Stats.AdditionalAttackBonus.BaseValue = 100;
            shooter.IsBrainActive = false;
            observer.Shooters.Add(shooter);
            ItemEntity shooterPrior = shooter.Body.PrimaryHand.MaybeItem;
            fresh.Body.HandsEquipmentSets[0].PrimaryHand.RemoveItem(false);
            if (shooterPrior != null) shooter.Body.PrimaryHand.RemoveItem(false);
            shooter.Body.PrimaryHand.InsertItem(otherPistol);
            UnitEntityData dummy = Dummy(shooter, shooter.Position + shooter.OrientationDirection * 5f);
            fresh.IsInGame = false;
            row = new JObject { ["creatorInGame"] = fresh.IsInGame, ["itemBefore"] = ItemProof(otherPistol) };
            rows["absentCreator"] = row;
            Game.Instance.IsPaused = false;
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            foreach (object wait in FireHeld(shooter, dummy, rows, "absentCreatorShot")) yield return wait;
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["itemAfter"] = ItemProof(otherPistol);
            fresh.IsInGame = true;
            Expect((long)row["liveDischarges"] == 1 && (string)row["itemAfter"]["layerStatus"] == "Absent",
                "absent creator: the absent creator's infusion did not fire live for the holder");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(6.5);

            row = new JObject();
            rows["exhaustedPoolOrdinaryShot"] = row;
            shooter.Descriptor.Resources.Spend(resource, shooter.Descriptor.Resources.GetResourceAmount(resource));
            row["usesLeft"] = shooter.Descriptor.Resources.GetResourceAmount(resource);
            SetState(otherPistol, EmptyNormal());
            row["load"] = ProductReload(shooter, Ammo("BlackPowder"), Ammo("LeadBall"));
            int shots = observer.Shots.Count;
            live = Counter(GunChemistRuntimeType, "LiveDischarges");
            foreach (object wait in FireHeld(shooter, dummy, rows, "exhaustedShot")) yield return wait;
            row["attackRolls"] = observer.Shots.Count - shots;
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["mayFire"] = MayFire(shooter);
            Expect((int)row["usesLeft"] == 0 && (bool)row["mayFire"] && (int)row["attackRolls"] == 1 && (long)row["liveDischarges"] == 0,
                "an empty ordnance pool stopped ordinary firing");

            RemoveWitness(dummy);
            Game.Instance.IsPaused = false;
            yield return Until("the party to leave combat before rest", () => !main.IsInCombat && !shooter.IsInCombat, 30);
            var rest = new JObject { ["before"] = Balances(craft, main) };
            allowance["restAfterRespec"] = rest;
            foreach (object step in RestOnce(rest)) yield return step;
            rest["after"] = Balances(craft, main);
            Expect((bool)rest["restSucceeded"] && !main.Descriptor.HasFact(craft.Marker) &&
                (int)rest["before"]["flare"] == (int)rest["after"]["flare"] &&
                (int)rest["before"]["dragon"] == (int)rest["after"]["dragon"],
                "rest after respec failed to restore the allowance or created stock");
            Game.Instance.IsPaused = true;
        }
    }
}
