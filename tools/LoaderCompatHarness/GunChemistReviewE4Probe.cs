using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist review corrections owned by effort 4, one launch, two steps.
    /// Step "starter" (F8): real party companions and the product's own starter transaction, as the level-up commit,
    /// committed character creation and the respec success callback call it. Fresh pure Gun Chemist creation grants once
    /// on the creation path; a first-time 0-to-8 respec into Gun Chemist grants; an existing receipt with the original
    /// starter absent or transferred grants nothing; Gunslinger-then-Gun Chemist and Gun Chemist-then-Gunslinger grant
    /// once each, and the later native Gunslinger starter is suppressed by the receipt.
    /// Step "orders" (F6, F5): a real Clear Misfire order queued while paused keeps its bound pistol through a selector
    /// change, and is cancelled with nothing spent when that pistol is replaced by an identical one. A non-chemist
    /// Gunslinger firing a transferred infused firearm whose Broken-to-Wrecked misfire explodes adds the ordnance
    /// contribution exactly once per affected creature for Dragon's Breath, Scatter Shot and Dead Shot; an uninfused
    /// explosion and an infused non-explosive misfire add none.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string StarterTransactionType = "KingmakerGunslinger.Gunsmithing.GunslingerStartingFirearmGrantTransaction";
        private const string StarterResolverType = "KingmakerGunslinger.Gunsmithing.GunslingerStartingFirearmResolver";

        private IEnumerator<object> GunChemistReviewStarter()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            Type tx = Product(StarterTransactionType);
            var rows = new JObject();
            Record["starter"] = rows;

            // Fresh pure Gun Chemist creation through the committed-creation path.
            UnitEntityData fresh = StarterCompanion(Near(2f, 0f));
            var creation = new JObject();
            rows["freshCreation"] = creation;
            long grants = Counter(StarterTransactionType, "Grants");
            object snapshot = Capture(tx, fresh);
            creation["priorLevel"] = (int)Member(snapshot, "PriorLevel");
            tx.GetMethod("BeginCommit", Any).Invoke(null, new[] { snapshot, (object)true });
            object observation = null;
            try
            {
                LevelFrom(fresh, alchemist, archetype, 1, true);
                observation = tx.GetMethod("BeginNativeGrant", Any).Invoke(null, new object[] { fresh.Descriptor });
                creation["observed"] = observation != null;
                creation["suppressesNative"] = observation != null && (bool)Member(observation, "SuppressNative");
                creation["committedCreation"] = observation != null && (bool)Member(observation, "CommittedCharacterCreation");
                creation["nativeCompleted"] = (bool)tx.GetMethod("CompleteNativeGrant", Any).Invoke(null, new[] { observation });
            }
            finally { tx.GetMethod("EndCommit", Any).Invoke(null, new[] { snapshot }); }
            creation["transitionCompleted"] = Complete(tx, snapshot, fresh);
            creation["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            creation["starterHeld"] = StarterCount(fresh);
            Expect((int)creation["priorLevel"] == 0 && (bool)creation["observed"] && !(bool)creation["suppressesNative"] &&
                (bool)creation["committedCreation"], "pure Gun Chemist creation was not observed on the creation path");
            Expect((long)creation["grantsDelta"] == 1 && (int)creation["starterHeld"] >= 1,
                "fresh Gun Chemist creation did not grant exactly one starter");

            // First-time 0-to-8 respec into Gun Chemist.
            UnitEntityData respec = StarterCompanion(Near(2f, 1.5f));
            var first = new JObject();
            rows["firstRespec"] = first;
            grants = Counter(StarterTransactionType, "Grants");
            snapshot = Capture(tx, respec);
            LevelFrom(respec, alchemist, archetype, 8, true);
            first["completed"] = Complete(tx, snapshot, respec);
            first["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            Expect((long)first["grantsDelta"] == 1, "a first-time 0-to-8 respec into Gun Chemist did not grant the starter");

            // Existing receipt, original starter absent (removed from the shared inventory): nothing more.
            ItemEntity respecStarter = OwnerBoundStarter(respec);
            var absent = new JObject();
            rows["receiptStarterAbsent"] = absent;
            absent["starterFound"] = respecStarter != null;
            if (respecStarter != null) Game.Instance.Player.Inventory.Remove(respecStarter);
            grants = Counter(StarterTransactionType, "Grants");
            absent["completed"] = Complete(tx, NewSnapshot(tx, respec, 0), respec);
            absent["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            Expect((long)absent["grantsDelta"] == 0, "an existing receipt with the starter absent granted again");

            // Existing receipt, original starter transferred (equipped by another character): nothing more.
            ItemEntity freshStarter = OwnerBoundStarter(fresh);
            var transferred = new JObject();
            rows["receiptStarterTransferred"] = transferred;
            transferred["starterFound"] = freshStarter != null;
            if (freshStarter is ItemEntityWeapon)
            {
                Game.Instance.Player.Inventory.Remove(freshStarter);
                respec.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem((ItemEntityWeapon)freshStarter);
            }
            grants = Counter(StarterTransactionType, "Grants");
            transferred["completed"] = Complete(tx, NewSnapshot(tx, fresh, 0), fresh);
            transferred["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            Expect((long)transferred["grantsDelta"] == 0, "an existing receipt with the starter transferred granted again");

            // Gunslinger first, then Gun Chemist.
            UnitEntityData slingerFirst = StarterCompanion(Near(2f, 3f));
            var orderA = new JObject();
            rows["gunslingerThenGunChemist"] = orderA;
            grants = Counter(StarterTransactionType, "Grants");
            snapshot = Capture(tx, slingerFirst);
            LevelFrom(slingerFirst, gunslinger, null, 1, true);
            orderA["gunslingerCompleted"] = Complete(tx, snapshot, slingerFirst);
            snapshot = Capture(tx, slingerFirst);
            LevelFrom(slingerFirst, alchemist, archetype, 1, false);
            orderA["gunChemistCompleted"] = Complete(tx, snapshot, slingerFirst);
            orderA["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            Expect((long)orderA["grantsDelta"] == 1, "Gunslinger then Gun Chemist did not grant exactly one starter");

            // Gun Chemist first, then Gunslinger; the native Gunslinger starter is suppressed by the receipt.
            UnitEntityData chemistFirst = StarterCompanion(Near(2f, 4.5f));
            var orderB = new JObject();
            rows["gunChemistThenGunslinger"] = orderB;
            grants = Counter(StarterTransactionType, "Grants");
            snapshot = Capture(tx, chemistFirst);
            LevelFrom(chemistFirst, alchemist, archetype, 1, true);
            orderB["gunChemistCompleted"] = Complete(tx, snapshot, chemistFirst);
            snapshot = Capture(tx, chemistFirst);
            LevelFrom(chemistFirst, gunslinger, null, 1, false);
            orderB["gunslingerCompleted"] = Complete(tx, snapshot, chemistFirst);
            object later = tx.GetMethod("BeginNativeGrant", Any).Invoke(null, new object[] { chemistFirst.Descriptor });
            orderB["nativeGunslingerSuppressed"] = later != null && (bool)Member(later, "SuppressNative");
            orderB["grantsDelta"] = Counter(StarterTransactionType, "Grants") - grants;
            Expect((long)orderB["grantsDelta"] == 1 && (bool)orderB["nativeGunslingerSuppressed"],
                "Gun Chemist then Gunslinger did not grant exactly one starter with the native one suppressed");
            yield break;
        }

        /// <summary>A real party companion (the engine's persistent-party path), so it is player-controlled.</summary>
        private static UnitEntityData StarterCompanion(Vector3 at)
        {
            MethodInfo add = typeof(Game).GetMethod("AddUnitToPersistentSate", BindingFlags.Instance | BindingFlags.NonPublic);
            var unit = (UnitEntityData)add.Invoke(Game.Instance, new object[] { Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter });
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.AttachToViewOnLoad(null);
            Game.Instance.Player.AddCompanion(unit);
            unit.IsInGame = true;
            unit.Position = at;
            if (unit.View == null) throw new InvalidOperationException("the starter companion has no view");
            return unit;
        }

        private static object Capture(Type tx, UnitEntityData unit)
        {
            return tx.GetMethod("CaptureTransition", Any).Invoke(null, new object[] { unit.Descriptor });
        }

        private static bool Complete(Type tx, object snapshot, UnitEntityData unit)
        {
            return (bool)tx.GetMethod("CompleteTransition", Any).Invoke(null, new[] { snapshot, (object)unit.Descriptor });
        }

        private static object NewSnapshot(Type tx, UnitEntityData unit, int priorLevel)
        {
            Type snapshotType = Product("KingmakerGunslinger.Gunsmithing.GunslingerLevelTransitionSnapshot");
            return snapshotType.GetConstructors(Any).Single().Invoke(new object[] { unit.Descriptor, priorLevel });
        }

        private static int StarterCount(UnitEntityData unit)
        {
            object expected = Product(StarterResolverType).GetMethod("Resolve", Any).Invoke(null, new object[] { unit.Descriptor });
            return Game.Instance.Player.Inventory.Count((BlueprintItem)Member(expected, "Item"));
        }

        /// <summary>The production firearm in the shared inventory bound to this owner (the starter), if any.</summary>
        private static ItemEntity OwnerBoundStarter(UnitEntityData owner)
        {
            object expected = Product(StarterResolverType).GetMethod("Resolve", Any).Invoke(null, new object[] { owner.Descriptor });
            var item = (BlueprintItem)Member(expected, "Item");
            Type origin = Product("KingmakerGunslinger.Gunsmithing.BatteredFirearmOriginRuntime");
            MethodInfo tryGetOwner = origin == null ? null : origin.GetMethod("TryGetOwner", Any);
            return Game.Instance.Player.Inventory.Items.FirstOrDefault(value =>
            {
                if (!ReferenceEquals(value.Blueprint, item) || tryGetOwner == null) return false;
                var args = new object[] { value, null };
                return (bool)tryGetOwner.Invoke(null, args) && ReferenceEquals(args[1], owner);
            });
        }

        /// <summary>Class levels through the native level-up controller; a second class uses level-up mode.</summary>
        private static void LevelFrom(UnitEntityData unit, BlueprintCharacterClass characterClass, BlueprintArchetype archetype,
            int levels, bool firstClass)
        {
            if (firstClass) { Level(unit, characterClass, archetype, levels); return; }
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null,
                    null, LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass, false))
                        throw new InvalidOperationException("the level-up controller refused " + characterClass.name);
                    if (archetype != null && level == 1 && !controller.AddArchetype(archetype))
                        throw new InvalidOperationException("the level-up controller refused the archetype " + archetype.name);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally { controller.Cancel(); }
            }
        }

        private IEnumerator<object> GunChemistReviewOrders()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            inventory.Add(Ammo("BlackPowder"), 20);
            inventory.Add(Ammo("LeadBall"), 20);

            // F6: Clear Misfire bound to the pistol chosen at the order.
            var clear = new JObject();
            Record["clearMisfireOrders"] = clear;
            var primary = new ItemEntityWeapon(Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(primary);
            chemist.Body.HandsEquipmentSets[0].SecondaryHand.InsertItem(secondary);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility selector = SelectionToggle(chemist);
            clear["selectorPresent"] = selector != null;
            Ability clearFact = chemist.Descriptor.Abilities.GetAbility((BlueprintAbility)Member(set, "ClearMisfire"));
            Expect(selector != null && clearFact != null, "the dual-pistol selector or Clear Misfire is missing");
            if (selector == null || clearFact == null) yield break;

            // Selector change after the order: the bound (main-hand) pistol is cleared, the other is untouched.
            chemist.Descriptor.Resources.Restore(resource);
            SetBroken(primary); SetBroken(secondary);
            selector.IsOn = false;
            int uses = Uses(chemist);
            var order = new UnitUseAbility(new AbilityData(clearFact), new TargetWrapper(chemist));
            chemist.Commands.Run(order);
            // Same frame, before the order can tick: the selection now prefers the off-hand pistol.
            selector.IsOn = true;
            clear["selectorAfterOrder"] = PrefersOffHand(chemist);
            Game.Instance.IsPaused = false;
            float r0 = Time.realtimeSinceStartup;
            yield return Until("the selector-change Clear Misfire order", () => order.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
            Game.Instance.IsPaused = true;
            clear["selectorChange"] = new JObject
            {
                ["result"] = order.Result.ToString(), ["acted"] = order.IsActed,
                ["primary"] = FullState(primary)["condition"], ["secondary"] = FullState(secondary)["condition"],
                ["usesSpent"] = uses - Uses(chemist)
            };
            Expect((string)clear["selectorChange"]["primary"] == "Normal" && (string)clear["selectorChange"]["secondary"] == "Broken" &&
                (int)clear["selectorChange"]["usesSpent"] == 1,
                "Clear Misfire did not act on the pistol bound at the order after the selector changed");

            // Replacement with an identical pistol before execution: the order is cancelled and nothing is spent.
            chemist.Descriptor.Resources.Restore(resource);
            selector.IsOn = false;
            SetBroken(primary); SetBroken(secondary);
            uses = Uses(chemist);
            order = new UnitUseAbility(new AbilityData(clearFact), new TargetWrapper(chemist));
            chemist.Commands.Run(order);
            // Same frame, before the order can tick: the bound pistol is replaced by an identical one.
            var identical = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.RemoveItem(false);
            inventory.Add(primary);
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(identical);
            SetBroken(identical);
            Game.Instance.IsPaused = false;
            r0 = Time.realtimeSinceStartup;
            yield return Until("the replaced-item Clear Misfire order", () => order.IsFinished || Time.realtimeSinceStartup > r0 + 10f, 60);
            Game.Instance.IsPaused = true;
            clear["identicalReplacement"] = new JObject
            {
                ["result"] = order.Result.ToString(), ["acted"] = order.IsActed,
                ["replacement"] = FullState(identical)["condition"], ["original"] = FullState(primary)["condition"],
                ["secondary"] = FullState(secondary)["condition"], ["usesSpent"] = uses - Uses(chemist)
            };
            Expect(!(bool)clear["identicalReplacement"]["acted"] && (int)clear["identicalReplacement"]["usesSpent"] == 0 &&
                (string)clear["identicalReplacement"]["replacement"] == "Broken" &&
                (string)clear["identicalReplacement"]["original"] == "Broken" &&
                (string)clear["identicalReplacement"]["secondary"] == "Broken",
                "a Clear Misfire order whose pistol was replaced by an identical one acted or spent a use");
            chemist.Body.HandsEquipmentSets[0].SecondaryHand.RemoveItem(false);

            // F5: transferred infusion through explosions, once per affected creature.
            UnitEntityData slinger = Gunslinger("TransferWielder", Near(-3f, 0f), 7, 16);
            slinger.IsBrainActive = false;
            var explosions = new JObject();
            Record["explosions"] = explosions;
            Vector3 ahead = slinger.Position + slinger.OrientationDirection * 3f;
            UnitEntityData foeA = Dummy(slinger, ahead);
            UnitEntityData foeB = Dummy(slinger, ahead + new Vector3(0.8f, 0f, 0.4f));
            yield return GameSeconds(0.3);

            // Dead Shot: an infused pistol, Broken, misfires to Wrecked.
            ItemEntityWeapon deadShotPistol = InfusedHandOver(chemist, slinger, "Pistol", resource);
            explosions["deadShot"] = Explode(slinger, deadShotPistol, () =>
                Product("KingmakerGunslinger.Deeds.DeadShotRuntime").GetMethod("ExecuteForRuntimeTest", Any, null,
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(int[]) }, null)
                    .Invoke(null, new object[] { slinger, foeA, new[] { 1, 1 } }), foeA, foeB);
            yield return GameSeconds(6.5);

            // Scatter Shot: an infused blunderbuss, Broken, every roll misfires. The forced-roll count comes from the same
            // resolved native target plan the runtime uses, and both witnesses must be in it (review F11).
            ItemEntityWeapon scatterGun = InfusedHandOver(chemist, slinger, "Blunderbuss", resource);
            Type scatterRuntime = Product("KingmakerGunslinger.Scatter.ScatterShotRuntime");
            object resolver = scatterRuntime.GetField("Targets", Any).GetValue(null);
            var native = ((System.Collections.IEnumerable)resolver.GetType().GetMethods(Any).Single(method =>
                    method.Name == "Resolve" && method.GetParameters().Length == 2 &&
                    method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                .Invoke(resolver, new object[] { slinger, foeA })).Cast<UnitEntityData>().Where(unit => unit != null).ToArray();
            // The exact plan the runtime builds from those targets (same candidate construction, same plan service).
            Type candidateType = Product("KingmakerGunslinger.Scatter.ScatterTargetCandidate");
            Type geometryType = Product("KingmakerGunslinger.Scatter.ScatterGeometryDisposition");
            var candidates = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(candidateType));
            foreach (UnitEntityData unit in native)
                candidates.Add(candidateType.GetConstructors(Any).Single().Invoke(new object[] { unit, unit.UniqueId,
                    string.IsNullOrWhiteSpace(unit.CharacterName) ? unit.ToString() : unit.CharacterName,
                    unit.DistanceTo(slinger.Position), Enum.Parse(geometryType, "Inside") }));
            object plans = scatterRuntime.GetField("Plans", Any).GetValue(null);
            object plan = plans.GetType().GetMethod("Build", Any).Invoke(plans, new object[] { slinger, candidates });
            var planned = ((System.Collections.IEnumerable)Member(plan, "Targets")).Cast<object>()
                .Select(candidate => (UnitEntityData)Member(candidate, "Unit")).ToArray();
            explosions["scatterNativeTargets"] = native.Length;
            explosions["scatterPlan"] = new JArray(planned.Select(unit => unit.UniqueId + ":" + unit.CharacterName));
            Expect(planned.Contains(foeA) && planned.Contains(foeB), "the scatter plan does not include both witnesses");
            int[] misfires = Enumerable.Repeat(1, planned.Length).ToArray();
            int naturalOneSeed = SeedD20(1);
            explosions["scatter"] = Explode(slinger, scatterGun, () =>
                scatterRuntime.GetMethods(Any).Single(method => method.Name == "Execute" &&
                    method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                    .Invoke(null, new object[] { slinger, foeA,
                        (Action<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon>)(attack =>
                        {
                            UnityEngine.Random.InitState(naturalOneSeed);
                            Kingmaker.RuleSystem.Rulebook.Trigger(attack);
                        }),
                        misfires }), foeA, foeB);
            explosions["scatter"]["forcedRolls"] = misfires.Length;
            yield return GameSeconds(6.5);

            // Dragon's Breath: an infused Dragon's Breath load, Broken, raw 1 misfires.
            object cartridges = Cartridges();
            inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 4);
            ActivatableAbility chemistDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            chemistDragon.IsOn = true;
            ItemEntityWeapon dragonGun = InfusedHandOver(chemist, slinger, "Blunderbuss", resource);
            chemistDragon.IsOn = false;
            explosions["dragonsBreath"] = Explode(slinger, dragonGun, () =>
            {
                UnityEngine.Random.InitState(SeedD6Pair(1, 4));
                Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null,
                    new object[] { slinger, slinger.Position + slinger.OrientationDirection * 3f });
                return null;
            }, foeA, foeB);
            yield return GameSeconds(6.5);

            // Controls: an uninfused explosion, and an infused misfire that only breaks (Normal to Broken).
            var plain = new ItemEntityWeapon(Firearm("Pistol"));
            slinger.Body.HandsEquipmentSets[0].PrimaryHand.RemoveItem(false);
            slinger.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(plain);
            slinger.Body.CurrentHandEquipmentSetIndex = 0;
            ProductReload(slinger, Ammo("BlackPowder"), Ammo("LeadBall"));
            SetLoadedState(plain, "Broken");
            explosions["uninfusedControl"] = Explode(slinger, plain, () =>
                Product("KingmakerGunslinger.Deeds.DeadShotRuntime").GetMethod("ExecuteForRuntimeTest", Any, null,
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(int[]) }, null)
                    .Invoke(null, new object[] { slinger, foeA, new[] { 1, 1 } }), foeA, foeB);
            yield return GameSeconds(6.5);
            ItemEntityWeapon breaks = InfusedHandOver(chemist, slinger, "Pistol", resource, "Normal");
            explosions["nonExplosiveControl"] = Explode(slinger, breaks, () =>
                Product("KingmakerGunslinger.Deeds.DeadShotRuntime").GetMethod("ExecuteForRuntimeTest", Any, null,
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(int[]) }, null)
                    .Invoke(null, new object[] { slinger, foeA, new[] { 1, 1 } }), foeA, foeB);

            // Review F14: a caught execution error is a failure, and every case (controls included) must show it discharged.
            foreach (string route in new[] { "deadShot", "scatter", "dragonsBreath", "uninfusedControl", "nonExplosiveControl" })
            {
                JObject row = (JObject)explosions[route];
                Expect(row["error"] == null || row["error"].Type == JTokenType.Null,
                    route + ": the firing operation failed: " + row["error"]);
                Expect((int)row["itemBefore"]["loadedRounds"] == 1 && (int)row["itemAfter"]["loadedRounds"] == 0,
                    route + ": the shot did not discharge its round");
            }
            foreach (string route in new[] { "deadShot", "scatter", "dragonsBreath" })
            {
                JObject row = (JObject)explosions[route];
                Expect((long)row["explosionTargets"] > 0 && (long)row["contributions"] == (long)row["explosionTargets"],
                    route + ": the transferred contribution was not added exactly once per affected creature");
                Expect((int)row["damageTaken"] > 0, route + ": the explosion dealt no damage");
            }
            JObject uninfused = (JObject)explosions["uninfusedControl"];
            Expect((string)uninfused["itemAfter"]["condition"] == "Wrecked" && (long)uninfused["explosionTargets"] > 0 &&
                (long)uninfused["contributions"] == 0,
                "the uninfused control did not explode (empty and Wrecked, with targets) without a contribution");
            JObject nonExplosive = (JObject)explosions["nonExplosiveControl"];
            Expect((string)nonExplosive["itemBefore"]["layerStatus"] == "Present" &&
                (string)nonExplosive["itemAfter"]["layerStatus"] == "Absent" &&
                (string)nonExplosive["itemAfter"]["condition"] == "Broken" &&
                (long)nonExplosive["explosionTargets"] == 0 && (long)nonExplosive["contributions"] == 0,
                "the infused non-explosive control did not discharge to Broken, consume its infusion and stay without explosion");
        }

        /// <summary>The chemist infuses a fresh firearm's load, sets its condition, and hands it to the wielder.</summary>
        private ItemEntityWeapon InfusedHandOver(UnitEntityData chemist, UnitEntityData wielder, string kind,
            BlueprintAbilityResource resource, string condition = "Broken")
        {
            chemist.Descriptor.Resources.Restore(resource);
            var weapon = new ItemEntityWeapon(Firearm(kind));
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.RemoveItem(false);
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(weapon);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            Toggle(chemist).IsOn = true;
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            SetLoadedState(weapon, condition);
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.RemoveItem(false);
            wielder.Body.HandsEquipmentSets[0].PrimaryHand.RemoveItem(false);
            wielder.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(weapon);
            wielder.Body.CurrentHandEquipmentSetIndex = 0;
            return weapon;
        }

        private JObject Explode(UnitEntityData wielder, ItemEntityWeapon weapon, Func<object> fire, params UnitEntityData[] foes)
        {
            var row = new JObject { ["itemBefore"] = ItemProof(weapon) };
            Type diagnostics = Product("KingmakerGunslinger.Explosions.FirearmExplosionRuntimeDiagnostics");
            long targets = (long)diagnostics.GetProperty("TargetApplied", Any).GetValue(null, null);
            long contributions = Counter(GunChemistRuntimeType, "TransferredContributions");
            int[] taken = foes.Select(unit => unit.Descriptor.Damage).ToArray();
            int wielderTaken = wielder.Descriptor.Damage;
            try { fire(); }
            catch (TargetInvocationException exception) { row["error"] = (exception.InnerException ?? exception).Message; }
            row["explosionTargets"] = (long)diagnostics.GetProperty("TargetApplied", Any).GetValue(null, null) - targets;
            row["contributions"] = Counter(GunChemistRuntimeType, "TransferredContributions") - contributions;
            row["damageTaken"] = foes.Select((unit, index) => unit.Descriptor.Damage - taken[index]).Sum() +
                (wielder.Descriptor.Damage - wielderTaken);
            row["itemAfter"] = ItemProof(weapon);
            return row;
        }

        /// <summary>A native seed whose next d20 is the given face (as the product's runtime scatter test seeds it).</summary>
        private static int SeedD20(int face)
        {
            for (int seed = 1; seed <= 200000; seed++)
            {
                UnityEngine.Random.InitState(seed);
                if (Kingmaker.RuleSystem.RulebookEvent.Dice.D20 == face) return seed;
            }
            throw new InvalidOperationException("no native seed produced d20 face " + face);
        }

        private static void SetBroken(ItemEntityWeapon weapon)
        {
            SetLoadedState(weapon, "Broken", 0);
        }

        /// <summary>The item's actual state with the given condition, keeping its loaded rounds (or the given count).</summary>
        private static void SetLoadedState(ItemEntityWeapon weapon, string condition, int? rounds = null)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            object current = Member(Member(service.GetType().GetMethod("GetOrCreate", Any).Invoke(service, new object[] { weapon }),
                "Repository"), "State");
            int loaded = rounds ?? (int)Member(current, "LoadedRounds");
            object ammunition = loaded == 0 ? null : Member(current, "LoadedAmmunition");
            object state = stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] {
                stateType.GetField("CurrentSchemaVersion", Any).GetValue(null), loaded, ammunition,
                Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), condition) });
            SetState(weapon, state);
        }
    }
}
