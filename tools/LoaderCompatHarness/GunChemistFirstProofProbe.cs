using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist first proof (mission section 4). Setup: a real level-1 Gun Chemist (native level-up controller with the
    /// archetype; spawned from the real default-character blueprint so a fresh process can load it) holds two copies of
    /// the same pistol blueprint in weapon sets 0 and 1. The set-0 pistol is reloaded ordinarily and the set-1 pistol is
    /// reloaded with Infuse Reloads armed, both through the product's own reload transaction. The weapon sets then
    /// switch both ways and the session saves. Check (fresh process, that save): each item keeps its own loaded state and only
    /// the infused one carries the layer, with the creator's exact values; the ordinary one fires first and delivers no
    /// ordnance; the infused one then delivers exactly one ordnance packet and its layer is gone.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string GunChemistArchetypeGuid = "9c4057e8cd07421181e4add54b8cfad3";

        /// <summary>
        /// The archetype a gameplay scenario levels into: the Gun Chemist, or the row named by the "chemist" invariant, so
        /// the same assertions run for a combination.
        /// </summary>
        private BlueprintArchetype ChemistArchetype()
        {
            string guid = ids.TryGetValue("chemist", out string other) ? other : GunChemistArchetypeGuid;
            BlueprintArchetype chosen = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(guid) ??
                throw new InvalidOperationException("no Alchemist archetype " + guid);
            // Which archetype this run really exercised.
            Record["chemistArchetype"] = chosen.name;
            return chosen;
        }
        private const string AlchemistClassGuid = "0937bec61c0dabc468428f496580c721";
        private const string ThrowAnythingGuid = "65c538dcfd91930489ad3ab18ad9204b";
        private const string AlchemistBombsGuid = "c59b2f256f5a70a4d896568658315b7d";
        private const string GunChemistRuntimeType = "KingmakerGunslinger.GunChemist.GunChemistRuntime";

        private IEnumerator<object> GunChemistProofSetup()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            Expect(alchemist != null && archetype != null, "the Alchemist class or the Gun Chemist archetype is not registered");
            Record["published"] = alchemist != null && alchemist.Archetypes.Contains(archetype);
            Expect((bool)Record["published"], "the Gun Chemist is not offered on the Alchemist");

            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 20;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 1);
            Record["chemist"] = DescribeChemist(chemist);

            ItemsCollection inventory = Game.Instance.Player.Inventory;
            object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
            var powder = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ammunition, "BlackPowder");
            var ball = (Kingmaker.Blueprints.Items.BlueprintItem)Member(ammunition, "LeadBall");
            inventory.Add(powder, 5);
            inventory.Add(ball, 5);
            var ordinary = new ItemEntityWeapon(Firearm("Pistol"));
            var infused = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(ordinary);
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(infused);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            Record["sameBlueprint"] = ReferenceEquals(ordinary.Blueprint, infused.Blueprint);
            Record["distinctInstances"] = !ReferenceEquals(ordinary, infused);
            var uses = new JObject { ["start"] = Uses(chemist) };
            Record["uses"] = uses;

            Record["ordinaryReload"] = ProductReload(chemist, powder, ball);
            uses["afterOrdinaryReload"] = Uses(chemist);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            ActivatableAbility toggle = Toggle(chemist);
            Expect(toggle != null && !toggle.IsOn, "Infuse Reloads is missing or on by default");
            toggle.IsOn = true;
            Record["intentArmedBeforeInfusedReload"] = toggle.IsOn;
            Record["infusedReload"] = ProductReload(chemist, powder, ball);
            uses["afterInfusedReload"] = Uses(chemist);
            Record["intentAfterInfusedReload"] = toggle.IsOn;
            Record["afterReloads"] = new JObject { ["ordinary"] = ItemProof(ordinary), ["infused"] = ItemProof(infused) };

            // Switch sets both ways (the item stays in its own set; the layer must stay on the item, not the slot).
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            Record["afterSetSwitches"] = new JObject
            {
                ["activeSet"] = chemist.Body.CurrentHandEquipmentSetIndex,
                ["set0"] = ItemProof(chemist.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem as ItemEntityWeapon),
                ["set1"] = ItemProof(chemist.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem as ItemEntityWeapon)
            };
            Record["gameSecondsAtSave"] = Now();
            Expect((int)uses["afterInfusedReload"] == (int)uses["afterOrdinaryReload"] - 1, "the infused reload did not spend exactly one use");
            Expect((int)uses["afterOrdinaryReload"] == (int)uses["start"], "the ordinary reload spent ordnance");
            Expect((bool)Record["intentAfterInfusedReload"], "Infuse Reloads did not persist after the infused reload");
            Expect((int)uses["start"] == 6, "a level-1 Gun Chemist with Intelligence 20 should start with 6 uses");
            Expect((string)((JObject)Record["afterReloads"])["infused"]["layerStatus"] == "Present", "the infused pistol carries no layer");
            Expect((string)((JObject)Record["afterReloads"])["ordinary"]["layerStatus"] == "Absent", "the ordinary pistol carries a layer");
            yield return GameSeconds(0.2);
        }

        private IEnumerator<object> GunChemistProofCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData[] chemists = Game.Instance.State.Units.Where(unit => unit.Descriptor != null &&
                (bool)Product(GunChemistRuntimeType).GetMethod("IsGunChemist", Any).Invoke(null, new object[] { unit.Descriptor }))
                .ToArray();
            Record["gunChemistsLoaded"] = chemists.Length;
            Expect(chemists.Length == 1, "expected exactly one loaded Gun Chemist, found " + chemists.Length);
            if (chemists.Length != 1) yield break;
            UnitEntityData chemist = chemists[0];
            ItemEntityWeapon ordinary = chemist.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem as ItemEntityWeapon;
            ItemEntityWeapon infused = chemist.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem as ItemEntityWeapon;
            Record["chemist"] = DescribeChemist(chemist);
            Record["afterLoad"] = new JObject { ["infused"] = ItemProof(infused), ["ordinary"] = ItemProof(ordinary),
                ["gameSeconds"] = Now() };

            UnitEntityData target = SpawnHostile(chemist, chemist.Position + chemist.OrientationDirection * 6f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (Kingmaker.Blueprints.GameLogicComponent)null,
                ModifierDescriptor.None);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;

            var shots = new JObject();
            Record["shots"] = shots;
            // The ordinary pistol (set 0) fires first.
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            foreach (object wait in FireHeld(chemist, target, shots, "ordinaryFirst")) yield return wait;
            shots["infusedUntouchedAfterOrdinary"] = ItemProof(infused);
            // Then the infused pistol (set 1).
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            foreach (object wait in FireHeld(chemist, target, shots, "infusedSecond")) yield return wait;
            Record["final"] = new JObject { ["infused"] = ItemProof(infused), ["ordinary"] = ItemProof(ordinary),
                ["roundMarker"] = (bool)Product(GunChemistRuntimeType).GetMethod("UsedAllowance", Any).Invoke(null, new object[] { chemist }) };

            Expect((int)shots["ordinaryFirst"]["itemAfter"]["loadedRounds"] == 0, "the ordinary pistol never fired");
            Expect((long)shots["ordinaryFirst"]["deliveriesDelta"] == 0, "the ordinary pistol delivered ordnance");
            Expect((string)shots["infusedUntouchedAfterOrdinary"]["layerStatus"] == "Present",
                "the infused pistol lost its layer when the ordinary pistol fired");
            Expect((int)shots["infusedSecond"]["itemAfter"]["loadedRounds"] == 0, "the infused pistol never fired");
            Expect((string)shots["infusedSecond"]["itemAfter"]["layerStatus"] == "Absent", "the infused layer survived its shot");
            Expect((string)((JObject)Record["afterLoad"])["infused"]["layerStatus"] == "Present",
                "the infused pistol lost its layer across the fresh process");
            Expect((string)((JObject)Record["afterLoad"])["ordinary"]["layerStatus"] == "Absent",
                "the ordinary pistol gained a layer across the fresh process");
            Expect((long)shots["infusedSecond"]["deliveriesDelta"] == 1, "the infused pistol did not deliver exactly one packet");
            Expect((long)shots["infusedSecond"]["liveDischargesDelta"] == 1, "the infused pistol did not discharge live exactly once");
        }

        private IEnumerable<object> FireHeld(UnitEntityData shooter, UnitEntityData target, JObject shots, string label, int natural = 19)
        {
            var row = new JObject();
            shots[label] = row;
            bool observe = label.StartsWith("cue-", StringComparison.Ordinal);
            var frames = new JArray();
            row["actorId"] = shooter.UniqueId;
            row["targetId"] = target.UniqueId;
            int failed = observe ? Convert.ToInt32(ProductStatic(CueType, "Failed")) : 0;
            int impacts = observe ? Convert.ToInt32(ProductStatic(CueType, "Impacts")) : 0;
            ItemEntityWeapon weapon = shooter.Body.PrimaryHand.MaybeWeapon;
            row["item"] = ItemProof(weapon);
            long deliveries = Counter(GunChemistRuntimeType, "Deliveries");
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            int hpBefore = target.HPLeft;
            var attempts = new JArray();
            row["attempts"] = attempts;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                int shotStart = observer.Shots.Count;
                int cueStart = observe ? Convert.ToInt32(ProductStatic(CueType, "Impacts")) : 0;
                int ringStart = observe ? Convert.ToInt32(ProductStatic(CueType, "Rings")) : 0;
                long deliveryStart = Counter(GunChemistRuntimeType, "Deliveries");
                QueueNatural(natural);
                shooter.CombatState.Cooldown.StandardAction = 0f;
                shooter.CombatState.Cooldown.MoveAction = 0f;
                shooter.Commands.InterruptAll(true);
                var command = new UnitAttack(target) { IsSingleAttack = true };
                command.IgnoreCooldown(null);
                shooter.Commands.Run(command);
                double started = Now();
                if (observe)
                {
                    foreach (var w in CaptureGc(frames, label + "-" + attempt + "-start")) yield return w;
                    yield return Until("impact or end", () => Convert.ToInt32(ProductStatic(CueType, "Active")) > 0 ||
                        command.IsFinished || Now() > started + 7d, 60);
                    row["activeAtContact"] = Convert.ToInt32(ProductStatic(CueType, "Active"));
                    foreach (var w in CaptureGc(frames, label + "-" + attempt + "-contact")) yield return w;
                }
                yield return Until(label + ": the attack command to end", () => command.IsFinished || Now() >= started + 8d, 60);
                yield return GameSeconds(2.0);
                CancelNatural();
                JObject state = FullState(weapon);
                var attemptRow = new JObject { ["result"] = command.Result.ToString(), ["finished"] = command.IsFinished,
                    ["commandId"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command),
                    ["actorId"] = shooter.UniqueId, ["targetId"] = target.UniqueId, ["itemBefore"] = row["item"].DeepClone(),
                    ["loadedRoundsAfter"] = state["loadedRounds"] };
                attempts.Add(attemptRow);
                if (observe)
                {
                    attemptRow["discharges"] = DischargesSince(shotStart, shooter, weapon, command);
                    attemptRow["deliveries"] = Counter(GunChemistRuntimeType, "Deliveries") - deliveryStart;
                    attemptRow["impacts"] = Convert.ToInt32(ProductStatic(CueType, "Impacts")) - cueStart;
                    attemptRow["rings"] = Convert.ToInt32(ProductStatic(CueType, "Rings")) - ringStart;
                    if (!command.IsFinished || attemptRow["discharges"].Any()) break;
                }
                row["commandResult"] = command.Result.ToString();
                // A command the native combat start interrupted before the shot leaves the round loaded; try again.
                if (state["loadedRounds"] != null && (int)state["loadedRounds"] == 0) break;
            }
            if (observe)
            {
                foreach (var w in CaptureGc(frames, label + "-after")) yield return w;
                row["frames"] = frames;
                row["activeAfter"] = Convert.ToInt32(ProductStatic(CueType, "Active"));
                row["impactCount"] = Convert.ToInt32(ProductStatic(CueType, "Impacts")) - impacts;
                row["lastCue"] = (string)ProductStatic(CueType, "Last");
                row["failures"] = Convert.ToInt32(ProductStatic(CueType, "Failed")) - failed;
            }
            row["targetDamage"] = hpBefore - target.HPLeft;
            row["deliveriesDelta"] = Counter(GunChemistRuntimeType, "Deliveries") - deliveries;
            row["liveDischargesDelta"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["lastDelivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
            row["combatLog"] = (string)ProductStatic("KingmakerGunslinger.Diagnostics.NativeCombatLog", "LastMessage");
            row["itemAfter"] = ItemProof(weapon);
        }

        /// <summary>A unit from the real default-character blueprint (no runtime clone), so a fresh process can load it.</summary>
        private UnitEntityData PersistentWitness(Vector3 position)
        {
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, position,
                Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (unit == null || unit.View == null) throw new InvalidOperationException("the game did not spawn the Gun Chemist witness");
            unit.Descriptor.State.Immortality.Retain();
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            observer.Units.Add(unit);
            return unit;
        }

        private static JObject DescribeChemist(UnitEntityData unit)
        {
            UnitDescriptor descriptor = unit.Descriptor;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            ClassData data = descriptor.Progression.GetClassData(alchemist);
            Type runtime = Product(GunChemistRuntimeType);
            return new JObject
            {
                ["uniqueId"] = unit.UniqueId,
                ["alchemistLevel"] = descriptor.Progression.GetClassLevel(alchemist),
                ["archetypes"] = data == null ? null : new JArray(data.Archetypes.Select(value => value.name)),
                ["intelligenceModifier"] = descriptor.Stats.Intelligence.Bonus,
                ["isGunChemist"] = (bool)runtime.GetMethod("IsGunChemist", Any).Invoke(null, new object[] { descriptor }),
                ["throwAnything"] = descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ThrowAnythingGuid)),
                ["bombs"] = descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(AlchemistBombsGuid)),
                ["firearmProficiency"] = descriptor.HasFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency")),
                ["gunsmithing"] = descriptor.HasFact((BlueprintFeature)Member(ProductStatic(Bootstrap, "GunslingerClass"), "Gunsmithing")),
                ["classGrit"] = (bool)Product("KingmakerGunslinger.Grit.GritOwnership").GetMethod("HasClassGrit", Any)
                    .Invoke(null, new object[] { descriptor }),
                ["mayFire"] = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("MayFire", Any)
                    .Invoke(null, new object[] { unit }),
                ["uses"] = (int)runtime.GetMethod("UsesRemaining", Any).Invoke(null, new object[] { descriptor })
            };
        }

        private static int Uses(UnitEntityData unit)
        {
            return (int)Product(GunChemistRuntimeType).GetMethod("UsesRemaining", Any).Invoke(null, new object[] { unit.Descriptor });
        }

        private static ActivatableAbility Toggle(UnitEntityData unit)
        {
            return (ActivatableAbility)Product(GunChemistRuntimeType).GetMethod("IntentToggle", Any)
                .Invoke(null, new object[] { unit.Descriptor });
        }

        /// <summary>The product's own reload of the held firearm (availability evaluation, then the reload transaction).</summary>
        private static JObject ProductReload(UnitEntityData unit, Kingmaker.Blueprints.Items.BlueprintItem powder,
            Kingmaker.Blueprints.Items.BlueprintItem ball)
        {
            Type runtime = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime");
            MethodInfo execute = runtime.GetMethods(Any).Single(method => method.Name == "Execute" &&
                method.GetParameters().Length == 4 && method.GetParameters()[1].ParameterType ==
                typeof(Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon));
            object musket = Member(Member(ProductStatic(Bootstrap, "ProductionFirearms"), "Musket"), "Item");
            try
            {
                object result = execute.Invoke(null, new[] { unit.Descriptor, musket, powder, ball });
                return new JObject
                {
                    ["status"] = Member(result, "Status").ToString(),
                    ["attachmentCommitted"] = (bool)Member(result, "AttachmentCommitted"),
                    ["text"] = result.ToString()
                };
            }
            catch (TargetInvocationException exception)
            {
                return new JObject { ["error"] = exception.InnerException == null ? exception.Message : exception.InnerException.ToString() };
            }
        }

        /// <summary>The exact item's loaded state and its infusion layer, read through the product's own carrier.</summary>
        private static JObject ItemProof(ItemEntityWeapon weapon)
        {
            if (weapon == null) return null;
            JObject proof = FullState(weapon);
            Type carrierType = Product(GunChemistRuntimeType).GetNestedType("Carrier", Any);
            object carrier = carrierType.GetField("Instance", Any).GetValue(null);
            object read = carrierType.GetMethod("Read", Any).Invoke(carrier, new object[] { weapon });
            object record = Member(read, "Record");
            proof["layerStatus"] = Member(read, "Status").ToString();
            proof["layerReason"] = (string)Member(read, "Reason");
            proof["record"] = record == null ? null : record.ToString();
            if (record != null)
                proof["remainingSeconds"] = (long)record.GetType().GetMethod("RemainingSecondsAt", Any)
                    .Invoke(record, new object[] { Game.Instance.TimeController.GameTime.Ticks / (decimal)TimeSpan.TicksPerSecond });
            proof["observedTicks"] = Game.Instance.TimeController.GameTime.Ticks;
            if (record != null)
            {
                proof["applied"] = (decimal)Member(record, "AppliedSeconds");
                proof["expires"] = (decimal)Member(record, "ExpirySeconds");
                proof["schema"] = (int)Member(record, "SchemaVersion");
                proof["deadlineTicks"] = ((TimeSpan)Member(record, "Deadline")).Ticks;
                proof["nativeDeadlines"] = new JArray(weapon.Enchantments.Where(value => value.IsTemporary)
                    .Select(value => value.EndTime.Ticks));
            }
            proof["enchantments"] = new JArray(weapon.Enchantments.Select(value => value.Blueprint.name +
                (value.IsTemporary ? "@" + Math.Round(value.EndTime.TotalSeconds, 1) : "")));
            proof["instanceHash"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(weapon);
            return proof;
        }
    }
}
