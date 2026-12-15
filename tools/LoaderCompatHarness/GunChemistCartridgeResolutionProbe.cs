using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 3 (GC09, GC10 subsets): a real level-8 Gun Chemist (Intelligence 14) shows Cartridge Savant at
    /// the native level entries, no Poison Resistance or Immunity, and cartridge DC 18. A Flare hit is halved once and
    /// applies the direct target's and the 20-foot burst's Fortitude outcomes; a Flare blunderbuss refuses Scatter Shot;
    /// a Dragon's Breath load refuses ordinary shots; a seeded shared roll of 3 and 5 gives one 10-point cartridge packet
    /// (DC 18) to each cone creature; a seeded 1 and 5 misfires once with no cone. Single launch, no persistence.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ResolutionRuntimeType = "KingmakerGunslinger.GunChemist.CartridgeResolutionRuntime";
        private const string PoisonResistanceGuid = "c9022272c87bd66429176ce5c597989c";
        private const string PoisonImmunityGuid = "202af59b918143a4ab7c33d72c8eb6d5";

        private IEnumerator<object> GunChemistCartridgeResolution()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 14;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            object gunChemist = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var savant = (BlueprintFeature)Member(gunChemist, "CartridgeSavant");
            Kingmaker.UnitLogic.Feature savantFact = chemist.Descriptor.Progression.Features.Enumerable
                .FirstOrDefault(value => ReferenceEquals(value.Blueprint, savant));
            Record["chemist"] = new JObject
            {
                ["alchemistLevel"] = chemist.Descriptor.Progression.GetClassLevel(alchemist),
                ["savantRank"] = savantFact == null ? 0 : savantFact.GetRank(),
                ["poisonResistance"] = chemist.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(PoisonResistanceGuid)),
                ["poisonImmunity"] = chemist.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(PoisonImmunityGuid)),
                ["cartridgeDc"] = (int)Product(ResolutionRuntimeType).GetMethod("CartridgeDc", Any).Invoke(null, new object[] { chemist }),
                ["mayFire"] = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("MayFire", Any)
                    .Invoke(null, new object[] { chemist })
            };
            Expect((int)Record["chemist"]["savantRank"] == 3, "level 8 should hold three Cartridge Savant ranks (2, 5, 8)");
            Expect(!(bool)Record["chemist"]["poisonResistance"] && !(bool)Record["chemist"]["poisonImmunity"],
                "Poison Resistance or Immunity was granted");
            Expect((int)Record["chemist"]["cartridgeDc"] == 18, "the level-8 cartridge DC should be 18");

            object cartridges = Cartridges();
            var flareItem = (BlueprintItem)Member(cartridges, "Flare");
            var dragonItem = (BlueprintItem)Member(cartridges, "DragonsBreath");
            ActivatableAbility useFlare = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseFlare"));
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            Game.Instance.Player.Inventory.Add(flareItem, 4);
            Game.Instance.Player.Inventory.Add(dragonItem, 4);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;

            // Flare on a pistol: a hit, the direct target and two burst creatures within 20 feet, one beyond.
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            useFlare.IsOn = true;
            Record["flareReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            Vector3 aim = chemist.Position + chemist.OrientationDirection * 6f;
            UnitEntityData direct = Dummy(chemist, aim);
            UnitEntityData nearA = Dummy(chemist, aim + new Vector3(2f, 0f, 0f));
            UnitEntityData nearB = Dummy(chemist, aim + new Vector3(-2f, 0f, 1f));
            UnitEntityData far = Dummy(chemist, aim + new Vector3(0f, 0f, 12f));
            yield return GameSeconds(0.3);
            long halved = Counter(ResolutionRuntimeType, "FlareHalved");
            var flare = new JObject();
            Record["flare"] = flare;
            for (int attempt = 1; attempt <= 3 && FullState(pistol)["loadedRounds"] != null && (int)FullState(pistol)["loadedRounds"] == 1; attempt++)
            {
                QueueNatural(19);
                chemist.CombatState.Cooldown.StandardAction = 0f;
                chemist.Commands.InterruptAll(true);
                var command = new UnitAttack(direct) { IsSingleAttack = true };
                command.IgnoreCooldown(null);
                chemist.Commands.Run(command);
                double started = Now();
                yield return Until("the Flare attack to end", () => command.IsFinished || Now() >= started + 8d, 60);
                yield return GameSeconds(2.0);
                CancelNatural();
                flare["attempt" + attempt] = command.Result.ToString();
            }
            flare["fired"] = (int)FullState(pistol)["loadedRounds"] == 0;
            flare["halvedDelta"] = Counter(ResolutionRuntimeType, "FlareHalved") - halved;
            flare["resolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
            flare["conditions"] = new JObject { ["direct"] = Conditions(direct), ["nearA"] = Conditions(nearA),
                ["nearB"] = Conditions(nearB), ["far"] = Conditions(far) };
            Expect((bool)flare["fired"], "the Flare round never fired");
            Expect((long)flare["halvedDelta"] == 1, "the Flare hit was not halved exactly once");
            Expect(((string)flare["resolution"] ?? "").StartsWith("flare;dc=18"), "the Flare resolution did not use DC 18");
            Expect((string)flare["conditions"]["far"] == "none", "a creature beyond 20 feet was affected");

            // Flare refuses the cone; Dragon's Breath refuses ordinary shots and keeps its load.
            var blunderbuss = new ItemEntityWeapon(Firearm("Blunderbuss"));
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(blunderbuss);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            Record["blunderbussFlareReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            var scatterReason = new object[] { chemist.Descriptor, null };
            bool scatterAvailable = (bool)Product("KingmakerGunslinger.Scatter.ScatterShotRuntime").GetMethods(Any)
                .Single(method => method.Name == "IsAvailable" && method.GetParameters()[0].ParameterType == typeof(UnitDescriptor))
                .Invoke(null, scatterReason);
            Record["flareScatter"] = new JObject { ["available"] = scatterAvailable, ["reason"] = (string)scatterReason[1],
                ["loadKept"] = FullState(blunderbuss)["loadedAmmunition"] };
            Expect(!scatterAvailable, "Scatter Shot accepted a Flare load");
            SetState(blunderbuss, EmptyNormal()); // discard the Flare load for the Dragon's Breath steps
            useDragon.IsOn = true;
            Record["dragonReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            var deny = new object[] { chemist, null };
            bool denies = (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("DeniesFiring", Any)
                .Invoke(null, deny);
            Record["dragonOrdinaryShot"] = new JObject { ["denied"] = denies, ["reason"] = (string)deny[1] };
            Expect(denies, "an ordinary shot from a Dragon's Breath load was not refused");

            // Seeded shared rolls: 3 and 5 (packet 10 with Savant +2, DC 18), then 1 and 5 (misfire, no cone).
            UnitEntityData coneA = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 2.5f);
            UnitEntityData coneB = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 3.5f + new Vector3(0.6f, 0f, 0f));
            yield return GameSeconds(0.3);
            Record["dragonHit"] = DragonsBreath(chemist, blunderbuss, 3, 5, coneA, coneB);
            Expect(((string)Record["dragonHit"]["resolution"] ?? "").Contains("packet=10;dc=18"),
                "the 3 and 5 roll did not give a 10-point packet at DC 18");
            Expect((int)Record["dragonHit"]["loadedAfter"] == 0, "the Dragon's Breath load was not expended once");
            Record["dragonHit"]["appliedToDummies"] = DummyAppliedSum((string)Record["dragonHit"]["resolution"] ?? string.Empty);
            Expect(((JArray)Record["dragonHit"]["damage"]).Sum(value => (int)value) == (int)Record["dragonHit"]["appliedToDummies"],
                "the cone creatures' damage taken differs from the resolution's applied amounts");
            Record["dragonMisfireReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            Record["dragonMisfire"] = DragonsBreath(chemist, blunderbuss, 1, 5, coneA, coneB);
            Expect(((string)Record["dragonMisfire"]["resolution"] ?? "").Contains("misfire"), "1 and 5 did not misfire");
            Expect((string)Record["dragonMisfire"]["conditionAfter"] != "Normal", "the misfire did not degrade the Blunderbuss");
        }

        private JObject DragonsBreath(UnitEntityData caster, ItemEntityWeapon blunderbuss, int first, int second,
            params UnitEntityData[] targets)
        {
            // Damage actually taken (the dummies' padded maximum makes hit-point deltas unreliable).
            int[] taken = targets.Select(unit => unit.Descriptor.Damage).ToArray();
            // Every unit (the cone can also reach nearby fixture companions): the resolution's applied total covers them all.
            UnitEntityData[] everyone = Game.Instance.State.Units.ToArray();
            int[] everyoneTaken = everyone.Select(unit => unit.Descriptor.Damage).ToArray();
            int seed = SeedD6Pair(first, second);
            UnityEngine.Random.InitState(seed);
            string error = null;
            try
            {
                Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null,
                    new object[] { caster, caster.Position + caster.OrientationDirection * 4f });
            }
            catch (TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
            JObject state = FullState(blunderbuss);
            return new JObject
            {
                ["seed"] = seed,
                ["error"] = error,
                ["resolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution"),
                ["damage"] = new JArray(targets.Select((unit, index) => unit.Descriptor.Damage - taken[index])),
                ["damageAllUnits"] = everyone.Select((unit, index) => unit.Descriptor.Damage - everyoneTaken[index]).Sum(),
                ["appliedFromResolution"] = AppliedSum((string)ProductStatic(ResolutionRuntimeType, "LastResolution") ?? string.Empty),
                ["loadedAfter"] = state["loadedRounds"] == null ? -1 : (int)state["loadedRounds"],
                ["conditionAfter"] = (string)state["condition"]
            };
        }

        /// <summary>The applied cartridge and ordnance damage of the resolution entries for the unnamed probe dummies.</summary>
        private static int DummyAppliedSum(string resolution)
        {
            int sum = 0;
            foreach (string entry in resolution.Split(','))
            {
                if (!entry.Contains("-unit name not set-:saved=")) continue;
                foreach (System.Text.RegularExpressions.Match match in
                    System.Text.RegularExpressions.Regex.Matches(entry, @"(?:cartridge|ordnance)=\d+/(\d+)"))
                    sum += int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            }
            return sum;
        }

        private static int SeedD6Pair(int first, int second)
        {
            for (int seed = 1; seed <= 200000; seed++)
            {
                UnityEngine.Random.InitState(seed);
                if (RulebookEvent.Dice.D6 == first && RulebookEvent.Dice.D6 == second) return seed;
            }
            throw new InvalidOperationException("no native seed produced d6 faces " + first + " and " + second);
        }

        private UnitEntityData Dummy(UnitEntityData enemyOf, Vector3 at)
        {
            UnitEntityData unit = SpawnHostile(enemyOf, at);
            unit.IsBrainActive = false;
            unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
            unit.Descriptor.Stats.HitPoints.AddModifier(5000, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.None);
            return unit;
        }

        private static string Conditions(UnitEntityData unit)
        {
            var blind = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("0ec36e7596a4928489d2049e1e1c76a7");
            var dazzled = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("df6d1025da07524429afbae248845ecc");
            bool isBlind = unit.Descriptor.Buffs.RawFacts.Any(fact => ReferenceEquals(fact.Blueprint, blind));
            bool isDazzled = unit.Descriptor.Buffs.RawFacts.Any(fact => ReferenceEquals(fact.Blueprint, dazzled));
            return isBlind ? (isDazzled ? "blinded+dazzled" : "blinded") : isDazzled ? "dazzled" : "none";
        }

        private static object EmptyNormal()
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            return stateType.GetMethod("CreateEmpty", Any).Invoke(null, null);
        }
    }
}
