using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 5 (GC08 subset), single launch. A real level-12 Gun Chemist (Intelligence 18, ordnance 6d6+4,
    /// DC 20) learns every converted discovery and native Precise Bomb. Switching one starred toggle on switches the
    /// previous one off. One infused pistol shot per converted modifier, each at a fresh target, a round apart: the
    /// product's delivery record names the conversion, its damage (none for Dispelling and Choking) and its direct rider,
    /// and the target carries the exact native rider buff unless it saved. Exploding Bullet with Precise Bomb leaves the
    /// shooter, standing next to the target, out of the splash.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class ConversionCase
        {
            internal string Label;
            internal int Code;
            internal string Key;
            internal bool NoDamage;
            internal string[] Buffs;
        }

        private static readonly ConversionCase[] ConversionCases =
        {
            new ConversionCase { Label = "acid", Code = 2, Key = "acid-bomb", Buffs = new[] { "AcidBombBuff" } },
            new ConversionCase { Label = "force", Code = 3, Key = "force-bomb", Buffs = new string[0] },
            new ConversionCase { Label = "holy", Code = 4, Key = "holy-bomb", Buffs = new string[0] },
            new ConversionCase { Label = "dispelling", Code = 5, Key = "dispelling-bomb", NoDamage = true, Buffs = new string[0] },
            new ConversionCase { Label = "blinding", Code = 6, Key = "blinding-bomb", Buffs = new[] { "BlindnessBuff" } },
            new ConversionCase { Label = "tanglefoot", Code = 7, Key = "tanglefoot-bomb",
                Buffs = new[] { "TanglefootBuff", "TanglefootBombBuff" } },
            new ConversionCase { Label = "choking", Code = 8, Key = "choking-bomb", NoDamage = true,
                Buffs = new[] { "ChokingBombBuff" } },
            new ConversionCase { Label = "curse-weakness", Code = 12, Key = "cursed-bomb.weakness",
                Buffs = new[] { "BestowCurseWeaknessBuff" } },
            new ConversionCase { Label = "explosive", Code = 13, Key = "explosive-bomb", Buffs = new[] { "ExplosiveBombBuff" } },
        };

        private IEnumerator<object> GunChemistConversions()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            if (set == null) throw new InvalidOperationException("the Gun Chemist did not start (see [gun-chemist][initialize-failed])");
            var features = (IDictionary)Member(set, "ConversionFeatures");
            var toggles = (IDictionary)Member(set, "ConversionToggles");
            var discoveries = ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection>(
                "cd86c437488386f438dcc9ae727ea2a6");
            Record["published"] = new JObject
            {
                ["families"] = features.Count,
                ["toggles"] = toggles.Count,
                ["inDiscoverySelection"] = features.Values.Cast<BlueprintFeature>().Count(value => discoveries.AllFeatures.Contains(value)),
                ["hiddenWhenUnavailable"] = features.Values.Cast<BlueprintFeature>().All(value => value.HideNotAvailibleInUI),
                ["nativeNamesAndIcons"] = new JArray(features.Values.Cast<BlueprintFeature>().Select(value =>
                    value.Name + (value.Icon == null ? ":no-icon" : ":icon")))
            };
            Expect((int)Record["published"]["families"] == 9 && (int)Record["published"]["toggles"] == 12 &&
                (int)Record["published"]["inDiscoverySelection"] == 9, "the nine conversions are not published");

            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 12);
            foreach (BlueprintFeature feature in features.Values) chemist.Descriptor.AddFact(feature);
            chemist.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("5c396342f614dd644a48c3af08d79701"));
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            Record["chemist"] = DescribeChemist(chemist);

            // Exclusivity: switching Force on switches Acid off.
            ActivatableAbility acidToggle = Owned(chemist, (BlueprintActivatableAbility)toggles[2]);
            ActivatableAbility forceToggle = Owned(chemist, (BlueprintActivatableAbility)toggles[3]);
            acidToggle.IsOn = true;
            forceToggle.IsOn = true;
            Record["exclusive"] = new JObject { ["acidOn"] = acidToggle.IsOn, ["forceOn"] = forceToggle.IsOn };
            Expect(!acidToggle.IsOn && forceToggle.IsOn, "two starred modifiers stayed armed together");
            forceToggle.IsOn = false;

            ItemsCollection inventory = Game.Instance.Player.Inventory;
            inventory.Add(Ammo("BlackPowder"), 14);
            inventory.Add(Ammo("LeadBall"), 14);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility intent = Toggle(chemist);
            var resource = (Kingmaker.Blueprints.BlueprintAbilityResource)Member(set, "Resource");
            Game.Instance.IsPaused = false;
            var shots = new JObject();
            Record["shots"] = shots;
            // Warm-up: one ordinary shot starts combat, so the first converted shot is not the combat-start attack.
            UnitEntityData warmup = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 6f + new Vector3(0f, 0f, 4f));
            yield return GameSeconds(0.3);
            intent.IsOn = false;
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            foreach (object wait in FireHeld(chemist, warmup, shots, "warmup")) yield return wait;
            yield return GameSeconds(6.5);
            int index = 0;
            foreach (ConversionCase test in ConversionCases)
            {
                index++;
                UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 6f +
                    new Vector3(2.5f * index - 12f, 0f, 0f));
                yield return GameSeconds(0.3);
                ActivatableAbility toggle = Owned(chemist, (BlueprintActivatableAbility)toggles[test.Code]);
                JObject reload = null;
                JObject row = null;
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    // Fixture: a full pool for every case (level-ups raise the maximum without refilling it).
                    chemist.Descriptor.Resources.Restore(resource);
                    toggle.IsOn = true;
                    intent.IsOn = true;
                    reload = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    long missed = Counter(GunChemistRuntimeType, "ConsumedWithoutHit");
                    foreach (object wait in FireHeld(chemist, target, shots, test.Label)) yield return wait;
                    row = (JObject)shots[test.Label];
                    row["shotAttempt"] = attempt;
                    if (Counter(GunChemistRuntimeType, "ConsumedWithoutHit") == missed) break;
                    row["missedFirst"] = true;
                    yield return GameSeconds(6.5);
                }
                row["reload"] = reload["status"];
                row["armedAtReload"] = toggle.IsOn;
                row["targetBuffs"] = new JArray(target.Descriptor.Buffs.RawFacts.Select(fact => fact.Blueprint.name));
                row["targetProne"] = target.Descriptor.State.Prone.Active;
                string delivery = (string)row["lastDelivery"] ?? string.Empty;
                bool saved = delivery.Contains("rider=saved");
                bool buffsPresent = test.Buffs.All(name => ((JArray)row["targetBuffs"]).Any(value => (string)value == name));
                row["riderSaved"] = saved;
                row["riderBuffsPresent"] = buffsPresent;
                Expect((int)row["deliveriesDelta"] == 1 && delivery.Contains("conversion=" + test.Key),
                    test.Label + ": the shot did not deliver its conversion exactly once");
                Expect(!test.NoDamage || delivery.Contains("total=0"), test.Label + ": an exchanged discovery dealt damage");
                Expect(saved || buffsPresent, test.Label + ": the native rider buff is missing without a save");
                yield return GameSeconds(6.5);
            }

            // Exploding Bullet with Precise Bomb: the shooter stands next to the target and is left out of the splash.
            var exploding = (BlueprintFeature)Member(set, "ExplodingBullet");
            chemist.Descriptor.AddFact(exploding);
            UnitEntityData close = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 1.4f);
            UnitEntityData beside = Dummy(chemist, close.Position + new Vector3(1.0f, 0f, 0f));
            yield return GameSeconds(0.3);
            ActivatableAbility explodingToggle = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            chemist.Descriptor.Resources.Restore(resource);
            explodingToggle.IsOn = true;
            intent.IsOn = true;
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            foreach (object wait in FireHeld(chemist, close, shots, "precise")) yield return wait;
            string precise = (string)shots["precise"]["lastDelivery"] ?? string.Empty;
            shots["precise"]["besideName"] = beside.CharacterName;
            Expect(precise.Contains("explodingBullet=") && precise.Contains(chemist.CharacterName + ":precise-excluded"),
                "Precise Bomb did not leave the shooter out of the Exploding Bullet splash");
            Game.Instance.IsPaused = true;
        }

        private static ActivatableAbility Owned(UnitEntityData unit, BlueprintActivatableAbility blueprint)
        {
            ActivatableAbility found = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value =>
                ReferenceEquals(value.Blueprint, blueprint));
            if (found == null) throw new InvalidOperationException("the witness lacks the toggle " + blueprint.name);
            return found;
        }
    }
}
