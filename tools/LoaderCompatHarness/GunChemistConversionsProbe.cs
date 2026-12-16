using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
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
            internal int Code;              // the starred modifier (0 = none)
            internal bool Dispelling;       // the unstarred Dispelling Bomb toggle
            internal string Key;
            internal Action<UnitEntityData> Setup;
            internal Func<JObject, UnitEntityData, string> Check;  // null = passed, otherwise the failure
        }

        private const string StaggeredGuid = "df3950af5a783bd4d91ab73eb8fa0fd3";
        private const string BlindSpellEffectGuid = "0ec36e7596a4928489d2049e1e1c76a7";
        private const string DazzledSpellEffectGuid = "df6d1025da07524429afbae248845ecc";

        private static bool HasBuff(UnitEntityData unit, string name)
        {
            return unit.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.name == name);
        }

        private static string Delivery(JObject row) { return (string)row["lastDelivery"] ?? string.Empty; }

        private static int Field(string delivery, string name)
        {
            var match = System.Text.RegularExpressions.Regex.Match(delivery, "(?:^|;)" + name + "=(-?\\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1;
        }

        /// <summary>A controlled spell effect: a native buff from the target's own context, at a chosen caster level.</summary>
        private static Kingmaker.UnitLogic.Buffs.Buff SpellEffect(UnitEntityData target, string guid, int casterLevel)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(guid);
            var context = new Kingmaker.UnitLogic.Mechanics.MechanicsContext(target, target.Descriptor, blueprint);
            typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext).GetField("m_Params",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(context, new Kingmaker.UnitLogic.Abilities.AbilityParams { CasterLevel = casterLevel });
            Kingmaker.UnitLogic.Buffs.Buff buff = target.Descriptor.AddBuff(blueprint, context, TimeSpan.FromMinutes(10));
            if (buff == null) throw new InvalidOperationException("the controlled spell effect " + blueprint.name + " was refused");
            buff.IsFromSpell = true;
            return buff;
        }

        /// <summary>The creator of the probe's infusions (the own-spell exception's dispeller).</summary>
        private static UnitEntityData OwnCaster;

        private static Kingmaker.UnitLogic.Buffs.Buff SpellEffectBy(UnitEntityData caster, UnitEntityData target, string guid,
            int casterLevel)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(guid);
            var context = new Kingmaker.UnitLogic.Mechanics.MechanicsContext(caster, target.Descriptor, blueprint);
            typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext).GetField("m_Params",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(context, new Kingmaker.UnitLogic.Abilities.AbilityParams { CasterLevel = casterLevel });
            Kingmaker.UnitLogic.Buffs.Buff buff = target.Descriptor.AddBuff(blueprint, context, TimeSpan.FromMinutes(10));
            if (buff == null) throw new InvalidOperationException("the controlled spell effect " + blueprint.name + " was refused");
            buff.IsFromSpell = true;
            return buff;
        }

        private static ConversionCase[] ConversionCases()
        {
            return new[]
            {
                new ConversionCase { Label = "acid", Code = 2, Key = "acid-bomb",
                    Check = (row, target) => Delivery(row).Contains("damage=Acid") && HasBuff(target, "AcidBombBuff")
                        ? null : "acid damage and the delayed-acid buff" },
                new ConversionCase { Label = "force", Code = 3, Key = "force-bomb",
                    Check = (row, target) => !Delivery(row).Contains("damage=Force") ? "force damage" :
                        Delivery(row).Contains("rider=prone") && target.Descriptor.State.Prone.Active ? null : "the target is not prone" },
                new ConversionCase { Label = "holy-evil", Code = 4, Key = "holy-bomb",
                    Setup = target => target.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil),
                    Check = (row, target) => Field(Delivery(row), "total") != Field(Delivery(row), "rolled") + 4 ? "full damage to evil" :
                        HasBuff(target, "Staggered") ? null : "an evil target failed and is not staggered" },
                new ConversionCase { Label = "holy-good", Code = 4, Key = "holy-bomb",
                    Setup = target => target.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.LawfulGood),
                    Check = (row, target) => Field(Delivery(row), "total") == 0 && Delivery(row).Contains("rider=not-evil") &&
                        !HasBuff(target, "Staggered") ? null : "a good target took holy damage or was staggered" },
                new ConversionCase { Label = "dispelling-multiple", Dispelling = true, Key = "alchemical-ordnance",
                    Setup = target => { SpellEffect(target, StaggeredGuid, 12); SpellEffect(target, DazzledSpellEffectGuid, 7);
                        SpellEffect(target, BlindSpellEffectGuid, 3); },
                    Check = DispelCheck },
                // Review F13: an own effect (cast by the infusion's creator) at caster level 25 cannot be beaten by any roll
                // (12 + 20 < 36) but is dispelled automatically; the foreign effect above it at caster level 26 stays.
                new ConversionCase { Label = "dispelling-own-effect", Dispelling = true, Key = "alchemical-ordnance",
                    Setup = target => { SpellEffect(target, StaggeredGuid, 26); SpellEffectBy(OwnCaster, target, DazzledSpellEffectGuid, 25); },
                    Check = (row, target) =>
                    {
                        string delivery = Delivery(row);
                        bool ownGone = !target.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == DazzledSpellEffectGuid &&
                            ((Kingmaker.UnitLogic.Buffs.Buff)fact).IsFromSpell);
                        bool foreignKept = target.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == StaggeredGuid &&
                            ((Kingmaker.UnitLogic.Buffs.Buff)fact).IsFromSpell);
                        return delivery.Contains("own=1") && delivery.Contains(":own") && ownGone && foreignKept ? null :
                            "the chemist's own effect was not dispelled automatically, or the foreign one did not stay";
                    } },
                new ConversionCase { Label = "dispelling-with-blinding", Code = 5, Dispelling = true, Key = "blinding-bomb",
                    Setup = target => SpellEffect(target, StaggeredGuid, 1),
                    Check = (row, target) => Field(Delivery(row), "total") != 0 ? "Dispelling with Blinding dealt alchemical damage" :
                        !Delivery(row).Contains("dispel=d20=") ? "the dispel did not run with Blinding" :
                        HasBuff(target, "BlindnessBuff") ? null : "the Blinding rider is missing" },
                new ConversionCase { Label = "blinding", Code = 5, Key = "blinding-bomb",
                    Check = (row, target) => HasBuff(target, "BlindnessBuff") ? null : "blindness" },
                new ConversionCase { Label = "tanglefoot", Code = 6, Key = "tanglefoot-bomb",
                    Check = (row, target) => HasBuff(target, "TanglefootBuff") && HasBuff(target, "TanglefootBombBuff") ? null :
                        "entangle and glue" },
                new ConversionCase { Label = "choking", Code = 7, Key = "choking-bomb",
                    Setup = target => target.Descriptor.Stats.Constitution.BaseValue = 1,
                    Check = (row, target) => Field(Delivery(row), "total") != 0 ? "Choking dealt damage" :
                        HasBuff(target, "ChokingBombBuff") ? null : "nausea" },
                new ConversionCase { Label = "curse-weakness", Code = 11, Key = "cursed-bomb.weakness",
                    Check = (row, target) => HasBuff(target, "BestowCurseWeaknessBuff") ? null : "curse" },
                new ConversionCase { Label = "explosive", Code = 12, Key = "explosive-bomb",
                    Check = (row, target) => HasBuff(target, "ExplosiveBombBuff") ? null : "burning" },
            };
        }

        /// <summary>
        /// One check for the hit (review F3): with effects at caster levels 12, 7 and 3 and the creator's Alchemist level 12,
        /// the d20 the dispel reports decides exactly which single effect must be gone (the highest one the check beats) and
        /// that the others remain.
        /// </summary>
        private static string DispelCheck(JObject row, UnitEntityData target)
        {
            string delivery = Delivery(row);
            if (Field(delivery, "total") != 0 || !delivery.Contains("damage=exchanged")) return "Dispelling dealt alchemical damage";
            int d20 = Field(delivery, "dispel=d20");
            if (d20 < 1) return "the dispel reported no d20";
            int[] levels = { 12, 7, 3 };
            string[] guids = { StaggeredGuid, DazzledSpellEffectGuid, BlindSpellEffectGuid };
            int expected = Array.FindIndex(levels, level => 12 + d20 >= 11 + level);
            row["dispelExpectedIndex"] = expected;
            for (int index = 0; index < levels.Length; index++)
            {
                bool present = target.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == guids[index] &&
                    ((Kingmaker.UnitLogic.Buffs.Buff)fact).IsFromSpell);
                if (present == (index == expected))
                    return "after d20 " + d20 + " the effect at caster level " + levels[index] + " is " + (present ? "present" : "gone");
            }
            return null;
        }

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
            Expect((int)Record["published"]["families"] == 9 && (int)Record["published"]["toggles"] == 11 &&
                (int)Record["published"]["inDiscoverySelection"] == 9, "the nine conversions are not published");
            var dispellingBlueprint = (BlueprintActivatableAbility)Member(set, "DispellingToggle");

            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 12);
            foreach (BlueprintFeature feature in features.Values) chemist.Descriptor.AddFact(feature);
            chemist.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("5c396342f614dd644a48c3af08d79701"));
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            Record["chemist"] = DescribeChemist(chemist);
            OwnCaster = chemist;

            // Exclusivity: switching Force on switches Acid off.
            ActivatableAbility acidToggle = Owned(chemist, (BlueprintActivatableAbility)toggles[2]);
            ActivatableAbility forceToggle = Owned(chemist, (BlueprintActivatableAbility)toggles[3]);
            acidToggle.IsOn = true;
            forceToggle.IsOn = true;
            Record["exclusive"] = new JObject { ["acidOn"] = acidToggle.IsOn, ["forceOn"] = forceToggle.IsOn };
            Expect(!acidToggle.IsOn && forceToggle.IsOn, "two starred modifiers stayed armed together");
            // Review F2: Dispelling stays armed with Force (compatible) and switches Acid off (incompatible), both ways.
            ActivatableAbility dispellingToggle = Owned(chemist, dispellingBlueprint);
            dispellingToggle.IsOn = true;
            bool withForce = dispellingToggle.IsOn && forceToggle.IsOn;
            Record["areaAdviceWithForce"]=dispellingBlueprint.Description;
            acidToggle.IsOn = true;
            Record["exclusive"]["dispellingWithForce"] = withForce;
            Record["exclusive"]["acidSwitchesDispellingOff"] = acidToggle.IsOn && !dispellingToggle.IsOn && !forceToggle.IsOn;
            dispellingToggle.IsOn = true;
            Record["exclusive"]["dispellingSwitchesAcidOff"] = dispellingToggle.IsOn && !acidToggle.IsOn;
            Record["areaAdviceAlone"]=dispellingBlueprint.Description;
            foreach(string key in new[]{"areaAdviceWithForce","areaAdviceAlone"})
                Expect(((string)Record[key]??"").Contains("Scatter and Dragon’s Breath cannot dispel.") &&
                    ((string)Record[key]).Contains("direct hit"), "missing area warning "+key);
            Expect(withForce && (bool)Record["exclusive"]["acidSwitchesDispellingOff"] &&
                (bool)Record["exclusive"]["dispellingSwitchesAcidOff"], "Dispelling's compatibility was not enforced");
            forceToggle.IsOn = false;
            acidToggle.IsOn = false;
            dispellingToggle.IsOn = false;

            ItemsCollection inventory = Game.Instance.Player.Inventory;
            // Enough for the warm-up, every case's attempts (up to three each) and the Precise Bomb shot.
            inventory.Add(Ammo("BlackPowder"), 60);
            inventory.Add(Ammo("LeadBall"), 60);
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
            foreach (ConversionCase test in ConversionCases())
            {
                index++;
                // One fixed, reachable spot for every case (the previous case's dummy is removed afterwards). Saving-throw
                // abilities of 1 leave only a natural 20 to save; a save is retried, so each rider is shown applied.
                UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                target.Descriptor.Stats.Dexterity.BaseValue = 1;
                target.Descriptor.Stats.Constitution.BaseValue = 1;
                target.Descriptor.Stats.Wisdom.BaseValue = 1;
                yield return GameSeconds(0.3);
                if (test.Setup != null) test.Setup(target);
                ActivatableAbility toggle = test.Code == 0 ? null : Owned(chemist, (BlueprintActivatableAbility)toggles[test.Code]);
                JObject reload = null;
                JObject row = null;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    // A shot that never fired leaves its round: empty the pistol so the next reload is a fresh infusion.
                    if ((int)FullState(pistol)["loadedRounds"] > 0) SetState(pistol, EmptyNormal());
                    // Fixture: a full pool for every case (level-ups raise the maximum without refilling it).
                    chemist.Descriptor.Resources.Restore(resource);
                    foreach (ActivatableAbility armed in chemist.Descriptor.ActivatableAbilities.Enumerable.ToArray())
                        if (armed.IsOn && armed.Blueprint.name.StartsWith("KMG_GunChemist_Conversion_")) armed.IsOn = false;
                    if (toggle != null) toggle.IsOn = true;
                    dispellingToggle.IsOn = test.Dispelling;
                    intent.IsOn = true;
                    reload = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    long missed = Counter(GunChemistRuntimeType, "ConsumedWithoutHit");
                    foreach (object wait in FireHeld(chemist, target, shots, test.Label)) yield return wait;
                    row = (JObject)shots[test.Label];
                    row["shotAttempt"] = attempt;
                    bool delivered = (int)row["deliveriesDelta"] == 1;
                    bool naturalTwentySave = Delivery(row).Contains("rider=saved");
                    if (delivered && !naturalTwentySave) break;
                    row["retryReason"] = !delivered
                        ? (Counter(GunChemistRuntimeType, "ConsumedWithoutHit") != missed ? "missed" : "did-not-fire")
                        : "natural-20-save";
                    yield return GameSeconds(6.5);
                }
                row["reload"] = reload["status"];
                row["targetBuffs"] = new JArray(target.Descriptor.Buffs.RawFacts.Select(fact => fact.Blueprint.name));
                row["targetProne"] = target.Descriptor.State.Prone.Active;
                string delivery = Delivery(row);
                Expect((int)row["deliveriesDelta"] == 1 && delivery.Contains("conversion=" + test.Key),
                    test.Label + ": the shot did not deliver its conversion exactly once");
                string failure = test.Check(row, target);
                row["check"] = failure ?? "passed";
                Expect(failure == null, test.Label + ": " + failure);
                RemoveWitness(target);
                for (int frame = 0; frame < 5; frame++) yield return null;
                yield return GameSeconds(6.5);
            }

            // Exploding Bullet with Precise Bomb: the shooter stands next to the target and is left out of the splash.
            var exploding = (BlueprintFeature)Member(set, "ExplodingBullet");
            chemist.Descriptor.AddFact(exploding);
            UnitEntityData close = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 1.4f);
            UnitEntityData beside = Dummy(chemist, close.Position + new Vector3(1.0f, 0f, 0f));
            var guest=Neutral25(chemist,close.Position-new Vector3(1f,0,0));
            var friend=SpawnFriendly("PreciseFriend",close.Position+new Vector3(0,0,1f));
            Pin(friend,true);
            yield return GameSeconds(0.3);
            ActivatableAbility explodingToggle = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            chemist.Descriptor.Resources.Restore(resource);
            explodingToggle.IsOn = true;
            intent.IsOn = true;
            if ((int)FullState(pistol)["loadedRounds"] > 0) SetState(pistol, EmptyNormal());
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            int friendBefore=friend.Descriptor.Damage, guestBefore=guest?.Descriptor.Damage??0;
            int firstPacket=observer.Damage.Count;
            foreach (object wait in FireHeld(chemist, close, shots, "precise")) yield return wait;
            string precise = (string)shots["precise"]["lastDelivery"] ?? string.Empty;
            shots["precise"]["besideName"] = beside.CharacterName;
            shots["precise"]["positions"]=new JArray(Relations25(chemist,close),Relations25(chemist,beside),
                Relations25(chemist,friend),Relations25(chemist,guest));
            var adjacent=observer.Damage.Skip(firstPacket).Where(d=>(string)d["sourceId"]==chemist.UniqueId &&
                !(bool)d["hasAttackRoll"]).ToArray();
            shots["precise"]["adjacent"]=new JArray(adjacent);
            Expect(guest!=null && !chemist.IsAlly(guest) && !chemist.IsEnemy(guest) && guest.IsInGame &&
                chemist.IsAlly(friend) && chemist.IsEnemy(beside) && friend.Descriptor.Damage==friendBefore &&
                guest.Descriptor.Damage==guestBefore && adjacent.Count(d=>(string)d["targetId"]==beside.UniqueId &&
                (int)d["applied"]>0)==1 && !adjacent.Any(d=>(string)d["targetId"]==friend.UniqueId ||
                (string)d["targetId"]==guest.UniqueId) && precise.Split(new[]{":precise-excluded"},StringSplitOptions.None).Length>=4,
                "Precise Bullet recipients were not independently established");
            Expect(precise.Contains("explodingBullet=") && precise.Contains(chemist.CharacterName + ":precise-excluded"),
                "Precise Bomb did not leave the shooter out of the Exploding Bullet splash");
            yield return GameSeconds(6.5);

            // Review F1: Dragon's Breath carrying a Holy infusion and Precise Bomb. The ordnance portion follows the splash
            // branch: an evil creature takes the full minimum (10) as holy damage, a good one none, and an ally in the cone is
            // left out of the ordnance; the cartridge packet and its save are separate.
            explodingToggle.IsOn = false;
            // The Exploding Bullet dummies stand inside the cone's reach: removed so only the three cone creatures remain.
            RemoveWitness(close);
            RemoveWitness(beside);
            RemoveWitness(friend);
            if(guest!=null) RemoveWitness(guest);
            for (int frame = 0; frame < 5; frame++) yield return null;
            object cartridges = Cartridges();
            inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 2);
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            var blunderbuss = new ItemEntityWeapon(Firearm("Blunderbuss"));
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(blunderbuss);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            chemist.Descriptor.Resources.Restore(resource);
            useDragon.IsOn = true;
            Owned(chemist, (BlueprintActivatableAbility)toggles[4]).IsOn = true;
            intent.IsOn = true;
            Record["dragonsBreathReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            UnitEntityData evil = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 2.5f);
            UnitEntityData good = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 3.5f + new Vector3(0.6f, 0f, 0f));
            UnitEntityData ally = SpawnFriendly("ConeAlly", chemist.Position + chemist.OrientationDirection * 3f - new Vector3(0.6f, 0f, 0f));
            evil.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
            var neutral=Neutral25(chemist,chemist.Position+chemist.OrientationDirection*2.6f+
                Vector3.Cross(chemist.OrientationDirection,Vector3.up).normalized*1.3f);
            if(neutral!=null) neutral.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
            ally.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
            good.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.LawfulGood);
            yield return GameSeconds(0.3);
            int neutralBefore=neutral?.Descriptor.Damage??0;
            var relations=new JArray(Relations25(chemist,evil),Relations25(chemist,good),Relations25(chemist,ally),
                Relations25(chemist,neutral));
            int[] taken = { evil.Descriptor.Damage, good.Descriptor.Damage, ally.Descriptor.Damage };
            UnityEngine.Random.InitState(SeedD6Pair(3, 5));
            string error = null;
            try
            {
                Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null,
                    new object[] { chemist, chemist.Position + chemist.OrientationDirection * 4f });
            }
            catch (System.Reflection.TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
            string resolution = (string)ProductStatic(ResolutionRuntimeType, "LastResolution") ?? string.Empty;
            Record["dragonsBreathHoly"] = new JObject
            {
                ["error"] = error, ["resolution"] = resolution,
                ["damageTaken"] = new JArray(evil.Descriptor.Damage - taken[0], good.Descriptor.Damage - taken[1],
                    ally.Descriptor.Damage - taken[2])
            };
            Expect(error == null && resolution.Contains("infused=True"), "the Holy-infused Dragon's Breath did not resolve");
            // The cone can also reach fixture allies, which Precise Bomb excludes too. Judged on the three controlled creatures'
            // damage taken: each takes its cartridge packet (12, or 6 on a save); only the evil one adds 10 holy ordnance.
            int[] cone = ((JArray)Record["dragonsBreathHoly"]["damageTaken"]).Select(value => (int)value).ToArray();
            Func<int, bool> cartridgeOnly = amount => amount == 12 || amount == 6;
            Record["dragonsBreathHoly"]["relations"]=relations;
            int neutralDamage=(neutral?.Descriptor.Damage??0)-neutralBefore;
            Record["dragonsBreathHoly"]["neutralDamage"]=neutralDamage;
            Expect(neutral!=null && !chemist.IsAlly(neutral) && !chemist.IsEnemy(neutral) &&
                chemist.IsAlly(ally) && chemist.IsEnemy(evil) && cartridgeOnly(neutralDamage) &&
                resolution.Split(new[]{"precise-excluded"},StringSplitOptions.None).Length>=3,
                "Holy cone missing confirmed neutral cartridge-only neighbor");
            Record["dragonsBreathHoly"]["checks"] = new JObject { ["evilOrdnance"] = cartridgeOnly(cone[0] - 10),
                ["goodNoOrdnance"] = cartridgeOnly(cone[1]), ["allyNoOrdnance"] = cartridgeOnly(cone[2]) };
            Expect(System.Text.RegularExpressions.Regex.Matches(resolution, ":ordnance=10/10").Count == 1 &&
                resolution.Contains("precise-excluded") && cartridgeOnly(cone[0] - 10) && cartridgeOnly(cone[1]) &&
                cartridgeOnly(cone[2]),
                "the Dragon's Breath ordnance did not follow the Holy splash branch with Precise Bomb");
            Game.Instance.IsPaused = true;
        }

        // A different faction alone is insufficient. Use only a disposable copy
        // that the live wielder considers neither an enemy nor an ally.
        private UnitEntityData Neutral25(UnitEntityData wielder, Vector3 at)
        {
            foreach (var faction in ResourcesLibrary.GetBlueprints<BlueprintUnit>()
                .OrderBy(b => b.AssetGuid,StringComparer.Ordinal).Select(b => b.Faction)
                .Where(f => f != null).Distinct())
            {
                var clone=UnityEngine.Object.Instantiate(Kingmaker.Blueprints.Root.BlueprintRoot.Instance.DefaultPlayerCharacter);
                clone.name="KmgLoaderCompat_Neutral_"+(++unitIndex);
                clone.Faction=faction;
                clone.IsCheater=false;
                clones.Add(clone);
                var unit=Game.Instance.EntityCreator.SpawnUnit(clone,at,Quaternion.identity,Game.Instance.State.LoadedAreaState.MainState);
                if(unit==null) continue;
                unit.IsBrainActive=false;
                if(unit.View!=null && !wielder.IsEnemy(unit) && !wielder.IsAlly(unit))
                {
                    spawned.Add(unit);
                    observer.Units.Add(unit);
                    Pin(unit,true);
                    return unit;
                }
                Unqueue(unit);
                unit.Dispose();
            }
            findings.Add("No neutral native faction witness");
            return null;
        }

        private static JObject Relations25(UnitEntityData source,UnitEntityData unit)
        {
            if(unit==null) return null;
            return new JObject { ["source"]=source.UniqueId,["id"]=unit.UniqueId,
                ["faction"]=unit.Blueprint.Faction?.AssetGuid,["enemy"]=source.IsEnemy(unit),
                ["ally"]=source.IsAlly(unit),["inGame"]=unit.IsInGame,["position"]=unit.Position.ToString() };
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
