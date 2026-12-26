using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 4 (GC01, GC06, GC08 subsets), single launch. A real level-8 Gun Chemist (Intelligence 18): the
    /// archetype's level entries carry Gunsmith, Repeat Fire and Savant; Clear Misfire refuses a Normal pistol, then
    /// clears an infused pistol whose actual state was set Broken, spending one use and keeping its round and layer;
    /// after one live infused shot a second infused pistol's shot is refused before any action; Exploding Bullet armed at
    /// the infusion splashes each other adjacent creature (not the target) at the ordnance DC 18.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ClearMisfireRuntimeType = "KingmakerGunslinger.GunChemist.ClearMisfireRuntime";

        private IEnumerator<object> GunChemistClassFeatures()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var repeatFire = (BlueprintFeatureSelection)Member(set, "RepeatFire");
            var gunsmith = (BlueprintFeature)Member(set, "Gunsmith");
            var exploding = (BlueprintFeature)Member(set, "ExplodingBullet");
            var stability = (BlueprintFeature)Member(set, "ChemicalStability");
            var discoveries = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>("cd86c437488386f438dcc9ae727ea2a6");
            Record["progression"] = new JObject
            {
                ["gunsmithAtLevel1"] = Asset<BlueprintArchetype>(GunChemistArchetypeGuid).AddFeatures.Any(entry => entry.Level == 1 && entry.Features.Contains(gunsmith)),
                ["repeatFireAtLevel6"] = Asset<BlueprintArchetype>(GunChemistArchetypeGuid).AddFeatures.Any(entry => entry.Level == 6 && entry.Features.Contains(repeatFire)),
                ["repeatFireOptions"] = new JArray(repeatFire.AllFeatures.Select(value => value.name)),
                ["discoveriesPublished"] = discoveries.AllFeatures.Contains(exploding) && discoveries.AllFeatures.Contains(stability)
            };
            Expect((bool)Record["progression"]["gunsmithAtLevel1"] && (bool)Record["progression"]["repeatFireAtLevel6"],
                "Gunsmith or Repeat Fire is missing from the archetype's level entries");
            Expect((bool)Record["progression"]["discoveriesPublished"], "the Gun Chemist discoveries are not offered");

            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.Descriptor.AddFact(exploding);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            Record["chemist"] = DescribeChemist(chemist);
            Expect((bool)Record["chemist"]["gunsmithing"], "the level-8 Gun Chemist lacks Gunsmithing");

            // Clear Misfire: refused on a Normal pistol, then clears an infused, misfire-Broken pistol.
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            inventory.Add(Ammo("BlackPowder"), 6);
            inventory.Add(Ammo("LeadBall"), 6);
            var first = new ItemEntityWeapon(Firearm("Pistol"));
            var second = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(first);
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(second);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility intent = Toggle(chemist);
            var clear = new JObject();
            Record["clearMisfire"] = clear;
            clear["normalRefused"] = InvokeClear(chemist);
            intent.IsOn = true;
            clear["infusedReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            object loaded = Member(Member(FirearmRuntimeService(first), "Repository"), "State");
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object broken = stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] {
                stateType.GetField("CurrentSchemaVersion", Any).GetValue(null), Member(loaded, "LoadedRounds"),
                Member(loaded, "LoadedAmmunition"), Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Broken") });
            SetState(first, broken);
            int usesBefore = Uses(chemist);
            clear["before"] = ItemProof(first);
            clear["cleared"] = InvokeClear(chemist);
            clear["after"] = ItemProof(first);
            clear["usesSpent"] = usesBefore - Uses(chemist);
            Expect((string)clear["normalRefused"] == "NotBroken", "Clear Misfire did not refuse a Normal pistol");
            Expect((string)clear["cleared"] == "Allowed" && (string)clear["after"]["condition"] == "Normal" &&
                (int)clear["after"]["loadedRounds"] == 1 && (string)clear["after"]["layerStatus"] == "Present" &&
                (int)clear["usesSpent"] == 1, "Clear Misfire did not clear exactly once while keeping the round and layer");

            // One live infused discharge per round: fire the first pistol, then the infused second pistol is refused.
            UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 6f);
            UnitEntityData adjacentA = Dummy(chemist, target.Position + new Vector3(1.2f, 0f, 0f));
            UnitEntityData adjacentB = Dummy(chemist, target.Position + new Vector3(-1.2f, 0f, 0.3f));
            UnitEntityData distant = Dummy(chemist, target.Position + new Vector3(0f, 0f, 6f));
            yield return GameSeconds(0.3);
            foreach(var w in EligiblePreparation(chemist,clear,"explodingWindow"))yield return w;
            int beforeSecond=Uses(chemist);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            ActivatableAbility explodingToggle = chemist.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value =>
                ReferenceEquals(value.Blueprint, Member(set, "ExplodingBulletToggle")));
            if (explodingToggle != null) explodingToggle.IsOn = true;
            intent.IsOn = true;
            Record["explodingReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            Record["explodingLayer"] = ItemProof(second);
            Record["firstAtSecond"]=ItemProof(first);
            Expect(beforeSecond-Uses(chemist)==1 && LivePreparation(Record["explodingLayer"]) &&
                LivePreparation(Record["firstAtSecond"]) && (long?)Record["firstAtSecond"]["deadlineTicks"]==
                (long?)clear["after"]["deadlineTicks"],"two class-feature preparations or original expiry");
            // Damage actually taken (the dummies' padded maximum makes hit-point deltas unreliable).
            int[] taken = { target.Descriptor.Damage, adjacentA.Descriptor.Damage, adjacentB.Descriptor.Damage, distant.Descriptor.Damage };
            var shots = new JObject();
            Record["shots"] = shots;
            foreach (object wait in FireHeld(chemist, target, shots, "explodingShot")) yield return wait;
            shots["damage"] = new JArray(target.Descriptor.Damage - taken[0], adjacentA.Descriptor.Damage - taken[1],
                adjacentB.Descriptor.Damage - taken[2], distant.Descriptor.Damage - taken[3]);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            var deny = new object[] { chemist, null };
            bool denied = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("DeniesFiring", Any)
                .Invoke(null, deny);
            shots["secondLiveRefused"] = new JObject { ["denied"] = denied, ["reason"] = (string)deny[1],
                ["itemStillInfused"] = (string)ItemProof(first)["layerStatus"] };
            Expect(((string)shots["explodingShot"]["lastDelivery"] ?? "").Contains("explodingBullet="),
                "Exploding Bullet did not splash");
            Expect((int)shots["damage"][3] == 0, "a creature beyond 5 feet was splashed");
            Expect((int)shots["damage"][1] > 0 && (int)shots["damage"][2] > 0 && (int)shots["damage"][0] > 0,
                "the target or an adjacent creature took no damage");
            Expect(denied && (string)shots["secondLiveRefused"]["itemStillInfused"] == "Present",
                "a second live infused shot in the same round was not refused with its layer kept");
        }

        private static string InvokeClear(UnitEntityData unit)
        {
            try
            {
                // The caster-only overload, selected by its exact signature (review F10).
                MethodInfo execute = Product(ClearMisfireRuntimeType).GetMethod("Execute", Any, null,
                    new[] { typeof(UnitDescriptor) }, null);
                if (execute == null) throw new MissingMethodException(ClearMisfireRuntimeType, "Execute(UnitDescriptor)");
                return execute.Invoke(null, new object[] { unit.Descriptor }).ToString();
            }
            catch (TargetInvocationException exception) { return "error:" + (exception.InnerException ?? exception).Message; }
        }

        private static object FirearmRuntimeService(ItemEntityWeapon weapon)
        {
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            var arguments = new object[] { weapon, null, null };
            service.GetType().GetMethod("TryGetExisting", Any).Invoke(service, arguments);
            return arguments[1];
        }
    }
}
