using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Ring of Circumstances, Spell DC option: the save a target really rolls against a thrown Force Bomb and against a
    /// Force Bomb round infused with the same gear at the same Intelligence.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string RingItem = "dde6fa4881bed584aa5647cb0d16dd45", RingDcOption = "0810beaa61d766148bad72f83af0cec3", RingDcBuff = "f7de309109e6ef24bbab17dce8fd547d",
            RingIntelligenceOption = "7d60d5624d6bf144da0c0696fa35b47d", RingArmorOption = "83e814f050ac97744b9e16e12bbf07df", RingResource = "f1aeea35af82bf24b9e8b0de04c924b6", BombGloves = "7cd1af0658cea0348b9ee109b8a36f24",
            BombFocus = "f864101ab0cdb4b418c7d62d2b24eee5", ForceBombFeature = "bfbaa0dd74b9909459e462cd8b091177", ForceBombAbility = "557898e059f5ff644848b0a4df087391";

        private static ItemEntity Gear(string guid)
        {
            ItemEntity made = ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipment>(guid));
            made.Identify();
            return made;
        }

        /// <summary>The ring's options need its daily resource, which a new ring receives at the next rest and no option spends.</summary>
        private static void WearRing(UnitEntityData unit)
        {
            unit.Body.Ring1.InsertItem(Gear(RingItem));
            unit.Descriptor.Resources.Restore(ResourcesLibrary.TryGetBlueprint<BlueprintAbilityResource>(RingResource));
        }

        private static ActivatableAbility RingOption(UnitEntityData unit, string guid)
        {
            return Owned(unit, ResourcesLibrary.TryGetBlueprint<BlueprintActivatableAbility>(guid));
        }

        private static bool RingDcOn(UnitEntityData unit)
        {
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(RingDcBuff);
            return unit.Descriptor.Buffs.Enumerable.Any(value => ReferenceEquals(value.Blueprint, buff) && value.Active && !value.IsSuppressed);
        }

        /// <summary>The Reflex saves of one unit since the watch was cleared; nobody else attacks in that time.</summary>
        private JArray ReflexSaves(UnitEntityData unit)
        {
            return new JArray(repairWatch.Saves.Where(value => (string)value["who"] == unit.UniqueId && (string)value["type"] == "Reflex").Select(value => (int)value["dc"]));
        }

        private IEnumerator<object> FollowUpRing()
        {
            Game.Instance.IsPaused = true;
            BlueprintBuff buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(RingDcBuff);
            Record["mechanism"] = new JObject { ["item"] = ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipment>(RingItem)?.name, ["option"] = ResourcesLibrary.TryGetBlueprint<BlueprintActivatableAbility>(RingDcOption)?.name,
                ["buff"] = buff?.name, ["optionBuff"] = ResourcesLibrary.TryGetBlueprint<BlueprintActivatableAbility>(RingDcOption)?.Buff?.name,
                ["components"] = new JArray(buff.ComponentsArray.Select(value => value.GetType().Name + (value is Kingmaker.Designers.Mechanics.Facts.IncreaseSpellSchoolDC school ? ":" + school.School + "+" + school.BonusDC : ""))) };
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var bombs = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityResource>("1633025edc9d53f4691481b48248edd7");
            var forceBomb = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ForceBombAbility);
            UnitEntityData chemist = SpawnFriendly("RingChemist", Near(3f, 0f)), bomber = SpawnFriendly("RingBomber", Near(3f, 2f)), wielder = SpawnFriendly("RingWielder", Near(3f, -2f));
            foreach (UnitEntityData unit in new[] { chemist, bomber, wielder })
            {
                unit.IsBrainActive = false;
                unit.Descriptor.Stats.Intelligence.BaseValue = unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                unit.Stats.AdditionalAttackBonus.BaseValue = 100;
                observer.Shooters.Add(unit);
            }
            // The Gun Chemist, or the combination named by the step's "chemist" invariant.
            BlueprintArchetype archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(ids.TryGetValue("chemist", out string named) ? named : GunChemistArchetypeGuid);
            Record["chemistArchetype"] = archetype?.name;
            if (archetype == null) throw new InvalidOperationException("no Alchemist archetype " + named);
            Level(chemist, alchemist, archetype, 8);
            Level(bomber, alchemist, null, 8);
            Level(wielder, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            chemist.Descriptor.AddFact((BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"]);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            bomber.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ForceBombFeature));
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(90, 90, 0);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            HandsEquipmentSet hands = chemist.Body.HandsEquipmentSets[0], other = wielder.Body.HandsEquipmentSets[0];
            hands.PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility intent = Toggle(chemist), force = Owned(chemist, (BlueprintActivatableAbility)((IDictionary)Member(set, "ConversionToggles"))[3]),
                exploding = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            Vector3 forward = chemist.OrientationDirection;
            // Without this the companions in the room and the main character join the fight, and stand in the bombs' splash.
            var silenced = SilenceOthers();
            repairReleases.Add(() => Restore(silenced));
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            WatchRepairs(chemist);
            var rows = new JObject();
            Record["cases"] = rows;
            var shots = new JObject();
            Record["shots"] = shots;
            double lastInfusion = -100;
            JObject layer = null;

            // One infused reload a round, through the product's own reload.
            Func<bool, IEnumerable<object>> infuse = asForce => InfuseRound(chemist, pistol, resource, ammo, intent, force, exploding, asForce, () => lastInfusion, value => lastInfusion = value, value => layer = value);
            Func<string, int> number = key => layer == null || (string)layer["record"] == null ? 0 : int.Parse(((string)layer["record"]).Split(';').First(value => value.StartsWith(key + "=")).Substring(key.Length + 1).Split('d')[0]);

            // Name, ring worn, Spell DC on, other option on, Ability Focus and gloves, buff suppressed, and the DC of the reporter's table (0: by actual Intelligence).
            var cases = new[]
            {
                new { Name = "no-ring", Worn = false, Dc = false, Other = (string)null, Bomb = false, Suppressed = false, Expected = 18 },
                new { Name = "ring-option-off", Worn = true, Dc = false, Other = (string)null, Bomb = false, Suppressed = false, Expected = 18 },
                new { Name = "ring-armor-option", Worn = true, Dc = false, Other = RingArmorOption, Bomb = false, Suppressed = false, Expected = 18 },
                new { Name = "ring-dc", Worn = true, Dc = true, Other = (string)null, Bomb = false, Suppressed = false, Expected = 19 },
                new { Name = "ring-dc-suppressed", Worn = true, Dc = true, Other = (string)null, Bomb = false, Suppressed = true, Expected = 18 },
                new { Name = "bomb-gear", Worn = false, Dc = false, Other = (string)null, Bomb = true, Suppressed = false, Expected = 22 },
                new { Name = "bomb-gear+ring-dc", Worn = true, Dc = true, Other = (string)null, Bomb = true, Suppressed = false, Expected = 23 },
                new { Name = "ring-intelligence", Worn = true, Dc = false, Other = RingIntelligenceOption, Bomb = false, Suppressed = false, Expected = 0 },
                new { Name = "ring-intelligence+dc", Worn = true, Dc = true, Other = RingIntelligenceOption, Bomb = false, Suppressed = false, Expected = 0 },
                new { Name = "ring-taken-off", Worn = false, Dc = false, Other = (string)null, Bomb = false, Suppressed = false, Expected = 18 }
            };
            foreach (var test in cases)
            {
                var row = new JObject();
                rows[test.Name] = row;
                var worn = new List<ItemSlot>();
                var feats = new List<KeyValuePair<UnitEntityData, Kingmaker.UnitLogic.Feature>>();
                foreach (UnitEntityData unit in new[] { chemist, bomber })
                {
                    if (test.Worn) { WearRing(unit); worn.Add(unit.Body.Ring1); }
                    if (test.Bomb)
                    {
                        unit.Body.Gloves.InsertItem(Gear(BombGloves));
                        worn.Add(unit.Body.Gloves);
                        feats.Add(new KeyValuePair<UnitEntityData, Kingmaker.UnitLogic.Feature>(unit, AddFeat(unit, BombFocus)));
                    }
                }
                yield return null;
                foreach (UnitEntityData unit in new[] { chemist, bomber })
                {
                    if (test.Other != null) RingOption(unit, test.Other).IsOn = true;
                    if (test.Dc) RingOption(unit, RingDcOption).IsOn = true;
                }
                yield return GameSeconds(0.4);
                if (test.Suppressed) foreach (UnitEntityData unit in new[] { chemist, bomber }) unit.Descriptor.Ensure<UnitPartBuffSuppress>().Suppress(buff);
                foreach (UnitEntityData unit in new[] { chemist, bomber })
                    row[ReferenceEquals(unit, chemist) ? "gunChemist" : "alchemist"] = new JObject { ["intelligence"] = unit.Descriptor.Stats.Intelligence.ModifiedValue, ["dcBuff"] = RingDcOn(unit),
                        ["options"] = new JArray(unit.Descriptor.ActivatableAbilities.Enumerable.Where(value => value.IsOn && value.Blueprint.name.StartsWith("RingOf")).Select(value => value.Blueprint.name)) };
                int expected = 14 + chemist.Descriptor.Stats.Intelligence.Bonus + (test.Bomb ? 4 : 0) + (test.Dc && !test.Suppressed ? 1 : 0);
                row["expected"] = expected;
                row["mode"] = Game.Instance.CurrentMode.ToString();
                Expect(test.Expected == 0 || test.Expected == expected, test.Name + ": the table's DC does not fit this character: " + expected);
                Expect(RingDcOn(chemist) == (test.Dc && !test.Suppressed) && RingDcOn(bomber) == (test.Dc && !test.Suppressed), test.Name + ": the ring's option is not in the intended state");
                Expect(chemist.Descriptor.Stats.Intelligence.Bonus == bomber.Descriptor.Stats.Intelligence.Bonus, test.Name + ": the two characters differ in Intelligence");

                // The control: a thrown Force Bomb.
                bomber.Descriptor.Resources.Restore(bombs);
                UnitEntityData bombed = null;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    bombed = Dummy(bomber, chemist.Position + forward * 6f);
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    QueueNatural(19);
                    bomber.CombatState.Cooldown.StandardAction = bomber.CombatState.Cooldown.MoveAction = 0f;
                    var data = new AbilityData(bomber.Descriptor.Abilities.GetAbility(forceBomb));
                    row["bombParameters"] = data.CalculateParams().DC;
                    var thrown = new UnitUseAbility(data, new TargetWrapper(bombed));
                    thrown.IgnoreCooldown(null);
                    bomber.Commands.Run(thrown);
                    double began = Now();
                    yield return Until(test.Name + ": the bomb", () => ReflexSaves(bombed).Count > 0 || Now() >= began + 6d, 40);
                    yield return GameSeconds(0.5);
                    CancelNatural();
                    row["bombSaves"] = ReflexSaves(bombed);
                    RemoveWitness(bombed);
                    if (((JArray)row["bombSaves"]).Count > 0) break;
                }
                Expect(((JArray)row["bombSaves"]).Count > 0 && ((JArray)row["bombSaves"]).All(value => (int)value == expected), test.Name + ": the thrown bomb's saves are " + row["bombSaves"].ToString(Newtonsoft.Json.Formatting.None) + ", not " + expected);

                // The infused round.
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    foreach (object wait in infuse(true)) yield return wait;
                    row["record"] = layer["record"];
                    row["recordDc"] = number("dc");
                    UnitEntityData target = Dummy(chemist, chemist.Position + forward * 5f);
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    foreach (object wait in FireHeld(chemist, target, shots, test.Name)) yield return wait;
                    row["ordnanceSaves"] = ReflexSaves(target);
                    RemoveWitness(target);
                    if ((int)shots[test.Name]["deliveriesDelta"] == 1) break;
                }
                bool raised = ((JArray)row["ordnanceSaves"]).Count == 1 && (int)row["ordnanceSaves"][0] == expected;
                if (Candidate) Expect(raised && (int)row["recordDc"] == expected, test.Name + ": the infused round's saves are " + row["ordnanceSaves"].ToString(Newtonsoft.Json.Formatting.None) + " and its record " + row["recordDc"] + ", not " + expected);
                else Expect(raised != (test.Dc && !test.Suppressed), test.Name + ": the released behavior is not the reported one: " + row);
                Expect(number("dice") == 4 && number("int") == chemist.Descriptor.Stats.Intelligence.Bonus, test.Name + ": the dice or the damage bonus changed: " + row["record"]);

                if (test.Suppressed) foreach (UnitEntityData unit in new[] { chemist, bomber }) unit.Descriptor.Ensure<UnitPartBuffSuppress>().Release(buff);
                foreach (ItemSlot slot in worn) TakeOff(slot);
                foreach (var pair in feats) pair.Key.Descriptor.RemoveFact(pair.Value);
                yield return GameSeconds(0.3);
                Expect(!RingDcOn(chemist) && !RingDcOn(bomber), test.Name + ": the ring's option outlives the ring");
            }

            // From here on the released build has nothing more to show.
            if (!Candidate) { Game.Instance.IsPaused = true; yield break; }
            WearRing(chemist);
            WearRing(wielder);
            yield return null;
            ActivatableAbility option = RingOption(chemist, RingDcOption);
            RingOption(wielder, RingDcOption).IsOn = true;

            // Exploding Bullet: the creature beside the target rolls the save.
            foreach (bool on in new[] { false, true })
            {
                string name = on ? "splash-dc" : "splash-off";
                var row = new JObject();
                rows[name] = row;
                option.IsOn = on;
                yield return GameSeconds(0.4);
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    foreach (object wait in infuse(false)) yield return wait;
                    row["record"] = layer["record"];
                    UnitEntityData target = Dummy(chemist, chemist.Position + forward * 5f), beside = Dummy(chemist, target.Position + new Vector3(1f, 0f, 0f));
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    foreach (object wait in FireHeld(chemist, target, shots, name)) yield return wait;
                    row["targetSaves"] = ReflexSaves(target);
                    row["splashSaves"] = ReflexSaves(beside);
                    RemoveWitness(target);
                    RemoveWitness(beside);
                    if ((int)shots[name]["deliveriesDelta"] == 1) break;
                }
                Judge(((JArray)row["splashSaves"]).Count == 1 && (int)row["splashSaves"][0] == (on ? 19 : 18), name + ": the splash save is wrong: " + row);
            }

            // Switched after the infusion: the loaded round keeps its DC, the next one follows the option. The last round is lent to a character whose own ring is on.
            var steps = new[]
            {
                new { Name = "on-then-off", Before = true, After = false, Lent = false, Expected = 19 },
                new { Name = "off-then-on", Before = false, After = true, Lent = false, Expected = 18 },
                new { Name = "still-on", Before = true, After = true, Lent = false, Expected = 19 },
                new { Name = "lent-on", Before = true, After = false, Lent = true, Expected = 19 },
                new { Name = "lent-off", Before = false, After = false, Lent = true, Expected = 18 }
            };
            foreach (var step in steps)
            {
                var row = new JObject();
                rows[step.Name] = row;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    option.IsOn = step.Before;
                    yield return GameSeconds(0.4);
                    row["onWhenInfused"] = RingDcOn(chemist);
                    foreach (object wait in infuse(true)) yield return wait;
                    row["recordDc"] = number("dc");
                    option.IsOn = step.After;
                    yield return GameSeconds(0.4);
                    row["onWhenFired"] = RingDcOn(chemist);
                    UnitEntityData shooter = step.Lent ? wielder : chemist;
                    if (step.Lent)
                    {
                        hands.PrimaryHand.RemoveItem(false);
                        if (other.PrimaryHand.HasItem) other.PrimaryHand.RemoveItem(false);
                        if (other.SecondaryHand.HasItem) other.SecondaryHand.RemoveItem(false);
                        other.PrimaryHand.InsertItem(pistol);
                        wielder.Body.CurrentHandEquipmentSetIndex = 0;
                        yield return GameSeconds(0.5);
                        row["wielderOptionOn"] = RingDcOn(wielder);
                    }
                    row["heldDc"] = ((string)ItemProof(pistol)["record"] ?? "").Split(';').FirstOrDefault(value => value.StartsWith("dc="));
                    UnitEntityData target = Dummy(shooter, chemist.Position + forward * 5f);
                    yield return GameSeconds(0.3);
                    repairWatch.Clear();
                    foreach (object wait in FireHeld(shooter, target, shots, step.Name)) yield return wait;
                    row["saves"] = ReflexSaves(target);
                    RemoveWitness(target);
                    if (step.Lent)
                    {
                        other.PrimaryHand.RemoveItem(false);
                        hands.PrimaryHand.InsertItem(pistol);
                        yield return GameSeconds(0.3);
                    }
                    if ((int)shots[step.Name]["deliveriesDelta"] == 1) break;
                }
                Judge((bool)row["onWhenInfused"] == step.Before && (bool)row["onWhenFired"] == step.After && (!step.Lent || (bool)row["wielderOptionOn"]), step.Name + ": the options are not in the intended state: " + row);
                Judge((int)row["recordDc"] == step.Expected && ((JArray)row["saves"]).Count == 1 && (int)row["saves"][0] == step.Expected, step.Name + ": the save is not " + step.Expected + ": " + row);
            }
            Game.Instance.IsPaused = true;
        }

        private IEnumerable<object> InfuseRound(UnitEntityData chemist, ItemEntityWeapon pistol, BlueprintAbilityResource resource, AmmunitionScope ammo, ActivatableAbility intent, ActivatableAbility force,
            ActivatableAbility exploding, bool asForce, Func<double> last, Action<double> infused, Action<JObject> layer)
        {
            double wait = last() + 6.5d - Now();
            if (wait > 0d) yield return GameSeconds(wait);
            // A new pistol has no state yet.
            if (((int?)FullState(pistol)["loadedRounds"] ?? 0) > 0) SetState(pistol, EmptyNormal());
            chemist.Descriptor.Resources.Restore(resource);
            force.IsOn = asForce;
            exploding.IsOn = !asForce;
            intent.IsOn = true;
            int uses = Uses(chemist);
            ProductReload(chemist, ammo.Powder, ammo.Ball);
            infused(Now());
            JObject proof = ItemProof(pistol);
            layer(proof);
            Expect(Uses(chemist) == uses - 1 && (string)proof["record"] != null, "the round was not infused for one use: " + proof["layerReason"]);
        }
    }
}
