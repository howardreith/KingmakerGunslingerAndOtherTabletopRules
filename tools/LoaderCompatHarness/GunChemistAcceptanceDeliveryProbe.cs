using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC06 (delivery). A level-8 Gun Chemist (Int 18: ordnance 4d6+4, DC 18) with a pistol. A real
    /// native swarm (a unit blueprint whose facts carry the native SwarmDamageResistance) takes an ordinary shot, an
    /// expired-layer shot and a live infused shot, each a forced natural 19: only the live one gets its base damage past the
    /// swarm rule, plus its ordnance. A dummy given a native fire-immunity fact takes a live shot: the base applies and the
    /// ordnance does not. A forced natural 20 critical and a Vital Strike each deliver one unmultiplied ordnance packet. A
    /// live shot at a forced natural 1 with Chemical Stability does not misfire (threshold zero); without it, it does. A
    /// non-chemist Gunslinger firing a transferred live load misfires at the raised threshold where the chemist does not.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private BlueprintUnit NativeSwarmBlueprint(out string factName)
        {
            factName = null;
            foreach (BlueprintUnit unit in ResourcesLibrary.GetBlueprints<BlueprintUnit>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
            {
                if (unit == null || unit.AddFacts == null || unit.Faction == null || unit.Faction.Peaceful) continue;
                foreach (BlueprintUnitFact fact in unit.AddFacts)
                {
                    var swarm = fact == null ? null : fact.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.SwarmDamageResistance>().FirstOrDefault();
                    if (swarm != null && swarm.DiminutiveOrLower) { factName = fact.name; return unit; }
                }
            }
            return null;
        }

        private static JObject DeliveryActor(UnitEntityData unit, UnitEntityData target, BlueprintAbilityResource resource)
        {
            return new JObject
            {
                ["actor"] = unit.UniqueId, ["target"] = target.UniqueId, ["distance"] = Vector3.Distance(unit.Position, target.Position),
                ["gameSeconds"] = Now(), ["mode"] = Game.Instance.CurrentMode.ToString(), ["paused"] = Game.Instance.IsPaused,
                ["inCombat"] = unit.IsInCombat, ["canAct"] = unit.Descriptor.State.CanAct,
                ["conditions"] = new JArray(Enum.GetValues(typeof(UnitCondition)).Cast<UnitCondition>()
                    .Where(c => unit.Descriptor.State.HasCondition(c)).Select(c => c.ToString())),
                ["buffs"] = new JArray(unit.Descriptor.Buffs.Enumerable.Select(b => b.Blueprint.name)),
                ["uses"] = unit.Descriptor.Resources.GetResourceAmount(resource),
                ["standardCooldown"] = unit.CombatState.Cooldown.StandardAction
            };
        }

        private BlueprintUnitFact NativeFireImmunity()
        {
            return ResourcesLibrary.GetBlueprints<BlueprintUnitFact>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal)
                .FirstOrDefault(fact => fact != null && fact.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.AddEnergyImmunity>()
                    .Any(component => component.Type == Kingmaker.Enums.Damage.DamageEnergyType.Fire) &&
                    fact.ComponentsArray.Length == 1);
        }

        /// <summary>One forced-natural single shot from the held pistol, loaded as asked; damage measured on the target.</summary>
        private IEnumerable<object> DeliveryShot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon pistol,
            BlueprintAbilityResource resource, ActivatableAbility next, bool infused, int natural, JObject row, Func<UnitCommand> command = null,
            bool reload = true)
        {
            Game.Instance.IsPaused = true;
            if (reload)
            {
                shooter.Descriptor.Resources.Restore(resource);
                SetState(pistol, EmptyNormal());
                // A control without the archetype has no ordnance toggle.
                if (next != null) next.IsOn = infused;
                row["load"] = ProductReload(shooter, Ammo("BlackPowder"), Ammo("LeadBall"));
                if (next != null) next.IsOn = false;
            }
            row["actorBefore"] = DeliveryActor(shooter, target, resource);
            row["itemBefore"] = ItemProof(pistol);
            int damage = target.Descriptor.Damage;
            int damageEvents = observer.Damage.Count;
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            long deliveries = Counter(GunChemistRuntimeType, "Deliveries");
            int shots = observer.Shots.Count;
            shooter.CombatState.Cooldown.StandardAction = 0f;
            shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.Commands.InterruptAll(true);
            QueueNatural(natural);
            UnitCommand order = command != null ? command() : new UnitAttack(target) { IsSingleAttack = true };
            order.IgnoreCooldown(null);
            Game.Instance.IsPaused = false;
            shooter.Commands.Run(order);
            float r0 = Time.realtimeSinceStartup;
            yield return Until("the delivery shot", () => order.IsFinished || Time.realtimeSinceStartup > r0 + 8f, 60);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(1.5);
            CancelNatural();
            // The game keeps running: the scenario's round waits are game-time waits.
            var made = observer.Shots.Skip(shots).Where(shot => shot.Key.Initiator == shooter).ToList();
            row["actorAfter"] = DeliveryActor(shooter, target, resource);
            row["started"] = order.IsStarted;
            row["acted"] = order.IsActed;
            row["finished"] = order.IsFinished;
            row["commandResult"] = order.Result.ToString();
            row["attackRolls"] = made.Count;
            row["actualRolls"] = new JArray(made.Select(x => new JObject { ["target"] = x.Key.Target.UniqueId,
                ["hit"] = x.Key.IsHit, ["exactItem"] = ReferenceEquals(x.Key.Weapon, pistol) }));
            row["naturals"] = new JArray(made.Select(shot => (int)shot.Key.Roll));
            row["critical"] = made.Any(shot => shot.Key.IsCriticalConfirmed);
            row["damageTaken"] = target.Descriptor.Damage - damage;
            var applied = observer.Damage.Skip(damageEvents).OfType<JObject>().Where(evt =>
                (string)evt["sourceId"] == shooter.UniqueId && (string)evt["targetId"] == target.UniqueId && (string)evt["kind"] == "hitPoints").ToArray();
            row["ownWeaponDamage"] = applied.Where(evt => (bool)evt["hasAttackRoll"]).Sum(evt => (int)evt["applied"]);
            row["ownSeparateDamage"] = applied.Where(evt => !(bool)evt["hasAttackRoll"]).Sum(evt => (int)evt["applied"]);
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["deliveries"] = Counter(GunChemistRuntimeType, "Deliveries") - deliveries;
            row["lastDelivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
            row["itemAfter"] = ItemProof(pistol);
        }

        private static int DeliveryTotal(JObject row)
        {
            var match = System.Text.RegularExpressions.Regex.Match((string)row["lastDelivery"] ?? "", "(?:^|;)total=(-?\\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : -1;
        }

        private IEnumerator<object> GunChemistAcceptanceDelivery(bool clockAndSwarm = false)
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            var ammo = new AmmunitionScope();
            ammo.Exactly(40, 40, 0);
            ActivatableAbility next = Toggle(chemist);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            Vector3 spot = chemist.Position + chemist.OrientationDirection * 5f;
            var rows = new JObject();
            Record["delivery"] = rows;
            if (clockAndSwarm) rows["isolated"] = IsolateAttackWitnesses(chemist);
            try
            {
                // Warm-up against a dummy (starts combat).
                UnitEntityData warm = Dummy(chemist, spot + new Vector3(0f, 0f, 3f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                var warmRow = new JObject();
                foreach (object wait in DeliveryShot(chemist, warm, pistol, resource, next, false, 19, warmRow)) yield return wait;
                RemoveWitness(warm);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // The native swarm.
                BlueprintUnit swarmBlueprint = NativeSwarmBlueprint(out string swarmFact);
                rows["swarmBlueprint"] = swarmBlueprint == null ? null : swarmBlueprint.name + "/" + swarmFact;
                Expect(swarmBlueprint != null, "no native diminutive swarm blueprint was found");
                if (swarmBlueprint != null)
                {
                    UnitEntityData swarm = Game.Instance.EntityCreator.SpawnUnit(swarmBlueprint, chemist.Position + chemist.OrientationDirection * 12f, Quaternion.identity,
                        Game.Instance.State.LoadedAreaState.MainState);
                    spawned.Add(swarm);
                    observer.Units.Add(swarm);
                    swarm.IsBrainActive = false;
                    swarm.Descriptor.State.AddCondition(UnitCondition.CantMove);
                    swarm.Descriptor.State.Immortality.Retain();
                    swarm.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    rows["swarmEnemy"] = swarm.IsEnemy(chemist);
                    foreach (string label in new[] { "swarmOrdinary", "swarmExpired", "swarmLive" })
                    {
                        int priorEffects=Convert.ToInt32(ProductStatic(CueType,"Impacts"));
                        int priorRings=Convert.ToInt32(ProductStatic(CueType,"Rings"));
                        var row = new JObject();
                        rows[label] = row;
                        if (label == "swarmExpired")
                        {
                            Game.Instance.IsPaused = true;
                            // No game-time jump (after AdvanceGameTime the chemist's later commands never started): the
                            // creator infuses at Intelligence 10, the minimum lifetime, and real game time runs past it.
                            chemist.Descriptor.Resources.Restore(resource);
                            SetState(pistol, EmptyNormal());
                            chemist.Descriptor.Stats.Intelligence.BaseValue = 10;
                            next.IsOn = true;
                            row["infusedLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                            next.IsOn = false;
                            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
                            var paid = ItemProof(pistol);
                            row["beforeExpiry"] = paid;
                            Expect((bool)row["infusedLoad"]["attachmentCommitted"] && (string)paid["layerStatus"] == "Present" &&
                                (int)paid["loadedRounds"] == 1 && (decimal)paid["expires"] - (decimal)paid["applied"] == 12m &&
                                ((JArray)paid["nativeDeadlines"]).Values<long>().Contains((long)paid["deadlineTicks"]),
                                "expired control did not start with a real twelve-second infusion");
                            long remaining = (long)ItemProof(pistol)["remainingSeconds"];
                            row["lifetimeSeconds"] = remaining;
                            Game.Instance.IsPaused = false;
                            yield return GameSeconds(remaining + 3);
                            row["layerAfterAdvance"] = ItemProof(pistol)["layerStatus"];
                            foreach (object wait in DeliveryShot(chemist, swarm, pistol, resource, next, false, 19, row, null, false))
                                yield return wait;
                        }
                        else
                            foreach (object wait in DeliveryShot(chemist, swarm, pistol, resource, next, label == "swarmLive", 19, row))
                                yield return wait;
                        Game.Instance.IsPaused = false;
                        row["effects"]=Convert.ToInt32(ProductStatic(CueType,"Impacts"))-priorEffects;
                        row["lastEffect"]=(string)ProductStatic(CueType,"Last");
                        row["rings"]=Convert.ToInt32(ProductStatic(CueType,"Rings"))-priorRings;
                        row["activeAfter"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                        Expect((int)row["effects"]==(label=="swarmLive"?1:0) && (int)row["rings"]==0 &&
                            (int)row["activeAfter"]==0 && (label!="swarmLive" ||
                            (string)row["lastEffect"]=="Fire/"+swarm.UniqueId+"/"+chemist.UniqueId+"/0"),
                            "swarm effect "+label);
                        Expect((int)row["attackRolls"] == 1 && (bool)row["actualRolls"][0]["hit"] &&
                            (bool)row["actualRolls"][0]["exactItem"] && (string)row["actualRolls"][0]["target"] == swarm.UniqueId &&
                            (int)row["itemBefore"]["instanceHash"] == (int)row["itemAfter"]["instanceHash"] &&
                            (int)row["itemBefore"]["loadedRounds"] == 1 && (int)row["itemAfter"]["loadedRounds"] == 0 &&
                            (label == "swarmLive" ? (long)row["deliveries"] == 1 :
                                (long)row["deliveries"] == 0 && (int)row["ownSeparateDamage"] == 0 &&
                                (string)row["itemBefore"]["layerStatus"] == "Absent"), label + ": missing exact hit or debit");
                        if ((int)row["attackRolls"] == 0)
                        {
                            findings.Add(label + ": no attack roll. See actor, command, load and clock snapshots.");
                            yield break;
                        }
                        yield return GameSeconds(6.5);
                    }
                    Expect((int)rows["swarmExpired"]["attackRolls"] == 1 && (int)rows["swarmExpired"]["damageTaken"] == 0 &&
                        (long)rows["swarmExpired"]["liveDischarges"] == 0 && (string)rows["swarmExpired"]["layerAfterAdvance"] != "Present",
                        "swarm: the expired-layer shot was not an ordinary one stopped by the swarm rule");
                    Expect((int)rows["swarmOrdinary"]["attackRolls"] == 1 && (int)rows["swarmOrdinary"]["damageTaken"] == 0 &&
                        (long)rows["swarmOrdinary"]["liveDischarges"] == 0,
                        "swarm: the ordinary shot was not stopped by the native swarm rule");
                    Expect((long)rows["swarmLive"]["liveDischarges"] == 1 &&
                        (int)rows["swarmLive"]["ownWeaponDamage"] > 0 && (int)rows["swarmLive"]["ownSeparateDamage"] == DeliveryTotal((JObject)rows["swarmLive"]) && DeliveryTotal((JObject)rows["swarmLive"]) > 0,
                        "swarm: the live infused shot's base damage did not get past the swarm rule with its ordnance");
                    RemoveWitness(swarm);
                }

                // Fire immunity: the base applies, the ordnance does not.
                BlueprintUnitFact immunity = NativeFireImmunity();
                rows["fireImmunityFact"] = immunity == null ? null : immunity.name;
                UnitEntityData immune = Dummy(chemist, spot);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                if (immunity != null) immune.Descriptor.AddFact(immunity);
                var fire = new JObject();
                rows["fireImmune"] = fire;
                foreach (object wait in DeliveryShot(chemist, immune, pistol, resource, next, true, 19, fire)) yield return wait;
                Expect(immunity != null && (long)fire["liveDischarges"] == 1 && DeliveryTotal(fire) > 0 && (int)fire["ownSeparateDamage"] == 0 && (int)fire["ownWeaponDamage"] > 0,
                    "fire immunity: the ordnance was not stopped while the base damage applied");
                if (clockAndSwarm)
                {
                    var message = (string)ProductStatic("KingmakerGunslinger.Diagnostics.NativeCombatLog", "LastMessage");
                    fire["published"] = message;
                    Expect(message != null && message.Contains("for 0 fire damage (") && !message.Contains("Dispelling Bomb"),
                        "immunity should report real zero damage");
                    var photos = new JArray();
                    fire["screenshots"] = photos;
                    foreach (object w in CaptureGc(photos, "immune-zero")) yield return w;
                }
                RemoveWitness(immune);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                if (clockAndSwarm)
                {
                    // Keep jumps after all native commands. A time advance in combat can strand the
                    // next command. The expired shot above uses a separate naturally elapsed layer.
                    Game.Instance.IsPaused = true;
                    PrepareLoad(chemist, pistol, resource, next, true);
                    var paid = ItemProof(pistol);
                    var row = new JObject { ["paid"] = paid };
                    rows["clock"] = row;
                    Expect((string)paid["layerStatus"] == "Present" &&
                        (decimal)paid["expires"] - (decimal)paid["applied"] == 24m &&
                        (long)paid["deadlineTicks"] % TimeSpan.TicksPerSecond != 0 &&
                        ((JArray)paid["nativeDeadlines"]).Values<long>().Contains((long)paid["deadlineTicks"]),
                        "missing fractional Intelligence 18 layer");
                        var times = new JArray();
                        row["boundaries"] = times;
                        foreach (int offset in new[] { -1, 0, 1 })
                        {
                            long expected = (long)paid["deadlineTicks"] + offset;
                            long delta = expected - Game.Instance.TimeController.GameTime.Ticks;
                            if (delta > 0) Game.Instance.AdvanceGameTime(TimeSpan.FromTicks(delta));
                            long actual = Game.Instance.TimeController.GameTime.Ticks;
                            var preview = Product(GunChemistRuntimeType).GetMethod("PreviewLayer", Any)
                                .Invoke(null, new object[] { pistol });
                            var snapshot = ItemProof(pistol);
                            times.Add(new JObject { ["expected"] = expected, ["actual"] = actual,
                                ["live"] = preview != null, ["item"] = snapshot });
                            Expect(actual == expected && (preview != null) == (offset < 0) &&
                                (int)snapshot["loadedRounds"] == 1, "native fractional boundary at " + offset);
                        }
                    yield break;
                }
                // A critical (forced natural 20): one ordnance packet, not multiplied.
                UnitEntityData critTarget = Dummy(chemist, spot);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                var crit = new JObject();
                rows["critical"] = crit;
                foreach (object wait in DeliveryShot(chemist, critTarget, pistol, resource, next, true, 20, crit)) yield return wait;
                int critTotal = DeliveryTotal(crit);
                Expect((bool)crit["critical"] && (long)crit["deliveries"] == 1 && critTotal >= 8 && critTotal <= 28,
                    "critical: the ordnance packet was missing, repeated or multiplied (4d6+4 is 8..28)");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // Vital Strike: one ordnance packet, not multiplied.
                var vitalFeature = ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(value => value.name == "VitalStrikeFeature");
                var vitalAbility = ResourcesLibrary.GetBlueprints<BlueprintAbility>().FirstOrDefault(value => value.name == "VitalStrikeAbility");
                rows["vitalStrikeBlueprints"] = (vitalFeature != null) + "/" + (vitalAbility != null);
                if (vitalFeature != null) chemist.Descriptor.AddFact(vitalFeature);
                Ability vital = vitalAbility == null ? null : chemist.Descriptor.Abilities.GetAbility(vitalAbility);
                var vitalRow = new JObject { ["granted"] = vital != null };
                rows["vitalStrike"] = vitalRow;
                if (vital != null)
                {
                    var threatHand = chemist.GetThreatHand();
                    vitalRow["threatWeapon"] = threatHand?.MaybeWeapon?.Blueprint.name;
                    bool usesPistol = ReferenceEquals(threatHand?.MaybeWeapon, pistol);
                    foreach (object wait in DeliveryShot(chemist, critTarget, pistol, resource, next, true, 19, vitalRow,
                        () => new UnitUseAbility(new AbilityData(vital), new Kingmaker.Utility.TargetWrapper(critTarget)))) yield return wait;
                    int vitalTotal = DeliveryTotal(vitalRow);
                    if (usesPistol)
                        Expect((long)vitalRow["deliveries"] == 1 && vitalTotal >= 8 && vitalTotal <= 28, "Vital Strike multiplied or lost ordnance");
                    else
                        Expect((long)vitalRow["deliveries"] == 0 && (int)vitalRow["itemAfter"]["loadedRounds"] == 1 &&
                            (string)vitalRow["itemAfter"]["layerStatus"] == "Present", "melee-only Vital Strike consumed the pistol");
                }
                else Expect(false, "Vital Strike: the native ability was not available to the fixture");
                RemoveWitness(critTarget);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // Misfire thresholds: natural 1, live, with and without Chemical Stability.
                foreach (object step in StabilityRolls(rows, chemist, pistol, resource, next, set)) yield return step;
            }
            finally
            {
                ammo.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private IEnumerable<object> StabilityRolls(JObject rows, UnitEntityData chemist, ItemEntityWeapon pistol,
            BlueprintAbilityResource resource, ActivatableAbility next, object set)
        {
            var stability = (BlueprintFeature)Member(set, "ChemicalStability");
            foreach (bool stable in new[] { false, true })
            {
                Game.Instance.IsPaused = true;
                var target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                if (stable) chemist.Descriptor.AddFact(stability);
                SetState(pistol, EmptyNormal());
                chemist.Descriptor.Resources.Restore(resource);
                next.IsOn = true;
                var row = new JObject { ["route"] = "RuleAttackWithWeapon", ["target"] = target.UniqueId,
                    ["chemicalStability"] = chemist.Descriptor.HasFact(stability),
                    ["load"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall")),
                    ["before"] = ItemProof(pistol) };
                rows[stable ? "naturalOneChemicalStability" : "naturalOneControl"] = row;
                var attack = new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(chemist, target, pistol, 0);
                QueueNatural(1);
                try { Kingmaker.RuleSystem.Rulebook.Trigger(attack); }
                finally { CancelNatural(); }
                row["natural"] = attack.AttackRoll == null ? (int?)null : (int)attack.AttackRoll.Roll;
                row["after"] = ItemProof(pistol);
                Expect((int?)row["natural"] == 1 && (string)row["before"]["layerStatus"] == "Present" &&
                    (int)row["after"]["loadedRounds"] == 0 && (string)row["after"]["layerStatus"] == "Absent" &&
                    (string)row["after"]["condition"] == (stable ? "Normal" : "Broken"), "actual natural one: item state disagrees with Chemical Stability");
                RemoveWitness(target);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
            }
        }

        private IEnumerator<object> GunChemistStability()
        {
            var actor = CartridgeChemist(18, out var pistol, out var unused);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var rows = new JObject();
            Record["stability"] = rows;
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(8, 8, 0);
                foreach (object step in StabilityRolls(rows, actor, pistol,
                    (BlueprintAbilityResource)Member(set, "Resource"), Toggle(actor), set)) yield return step;
            }
        }
    }
}
