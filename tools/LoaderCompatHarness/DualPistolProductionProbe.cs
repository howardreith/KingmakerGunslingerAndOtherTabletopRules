using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Dual-pistol production checks on a development candidate: native UnitAttack commands for a level-1 Gunslinger
    /// holding two copies of the mundane early pistol, through the product's dual-pistol attack integration. Each case
    /// sets each pistol's state through the product state service and records every attack roll (hand, item, total
    /// bonus), every projectile launch (owning hand, renderer state) and each pistol's rounds after the command. The
    /// harness reads; the product decides. A native light-crossbow shot after the firearm cases shows whether a pooled
    /// bolt view kept any hidden renderer.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class DualCase
        {
            internal string Name;
            internal bool PrimaryLoaded, SecondaryLoaded, Single, Factory;
        }

        private IEnumerator<object> DualPistolProduction()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var cases = new[]
            {
                new DualCase { Name = "both-loaded-full", PrimaryLoaded = true, SecondaryLoaded = true },
                new DualCase { Name = "off-hand-empty-full", PrimaryLoaded = true, SecondaryLoaded = false },
                new DualCase { Name = "primary-empty-full", PrimaryLoaded = false, SecondaryLoaded = true },
                new DualCase { Name = "primary-empty-single", PrimaryLoaded = false, SecondaryLoaded = true, Single = true },
                new DualCase { Name = "both-empty-direct", PrimaryLoaded = false, SecondaryLoaded = false },
                new DualCase { Name = "both-empty-factory", PrimaryLoaded = false, SecondaryLoaded = false, Factory = true }
            };
            var results = new JObject();
            Record["cases"] = results;
            foreach (DualCase item in cases)
            {
                var row = new JObject();
                results[item.Name] = row;
                foreach (object wait in RunDualCase(item, from, to, row)) yield return wait;
            }

            var reload = new JObject();
            Record["reloadHands"] = reload;
            foreach (object wait in ReloadHandCases(from, to, reload)) yield return wait;

            var control = new JObject();
            Record["native-crossbow-after-firearms"] = control;
            var crossbow = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid);
            foreach (object wait in ObserveProjectile("native-crossbow-after", crossbow, false, from, to, control)) yield return wait;

            Record["projectileCastFxCensus"] = ProjectileCastFxCensus();
            Record["productCounters"] = new JObject
            {
                ["filteredAttacks"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "FilteredAttacks"),
                ["skippedAttacks"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "SkippedAttacks"),
                ["penaltiesWithheld"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "PenaltiesWithheld"),
                ["refusedCommands"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "RefusedCommands"),
                ["hiddenProjectileViews"] = Counter("KingmakerGunslinger.Assets.FirearmProjectileVisualPatch", "HiddenViews"),
                ["restoredProjectileViews"] = Counter("KingmakerGunslinger.Assets.FirearmProjectileVisualPatch", "RestoredViews")
            };
            yield return Until("the requested game screenshots to be written", () => MissingScreenshots() == null, 30);
            Expect(MissingScreenshots() == null, MissingScreenshots());
        }

        private static void SetRounds(ItemEntityWeapon weapon, bool loaded)
        {
            if (loaded)
            {
                LoadRound(weapon);
                return;
            }
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object empty = stateType.GetMethod("CreateEmpty", Any).Invoke(null, null);
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            MethodInfo set = service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2);
            set.Invoke(service, new[] { (object)weapon, empty });
        }

        private UnitEntityData DualWitness(string label, Vector3 from, Vector3 to, out UnitEntityData target,
            out ItemEntityWeapon primary, out ItemEntityWeapon secondary)
        {
            UnitEntityData actor = Gunslinger(label, from, 1, 20);
            target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            primary = Equip(actor, Firearm("Pistol"));
            secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            return actor;
        }

        private void ReleaseWitness(UnitEntityData actor, UnitEntityData target)
        {
            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            RemoveWitness(actor);
            RemoveWitness(target);
            spawned.Remove(actor);
            spawned.Remove(target);
        }

        private IEnumerable<object> RunDualCase(DualCase item, Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("DualProduction", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            Camera camera = Camera.main;
            DualProjectileTrace trace = null;
            try
            {
                SetRounds(primary, item.PrimaryLoaded);
                SetRounds(secondary, item.SecondaryLoaded);
                row["sameBlueprint"] = ReferenceEquals(primary.Blueprint, secondary.Blueprint);
                row["distinctItems"] = !ReferenceEquals(primary, secondary);
                row["loadedBefore"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
                yield return GameSeconds(0.4);
                trace = new DualProjectileTrace(actor, camera, name => Capture("production-" + item.Name + "-" + name));
                row["launches"] = trace.Launches;
                row["flightFrames"] = trace.Frames;
                int before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.Commands.InterruptAll(true);
                UnitCommand command;
                if (item.Factory)
                {
                    command = UnitAttack.CreateAttackCommand(actor, target);
                    row["factoryReturnedCommand"] = command != null;
                    row["factoryCommandType"] = command == null ? null : command.GetType().Name;
                }
                else
                {
                    var attack = new UnitAttack(target);
                    if (item.Single) attack.IsSingleAttack = true;
                    command = attack;
                }

                if (command != null)
                {
                    QueueNatural(19);
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    double started = Now();
                    yield return Until(item.Name + " command to end", () =>
                    {
                        trace.SampleFlight();
                        return command.IsFinished || Now() >= started + 8d;
                    }, 60);
                    CancelNatural();
                    trace.SampleFlight();
                    row["commandStarted"] = command.IsStarted;
                    row["commandFinished"] = command.IsFinished;
                    row["commandResult"] = command.Result.ToString();
                    var unitAttack = command as UnitAttack;
                    if (unitAttack != null)
                    {
                        row["isFullAttack"] = unitAttack.IsFullAttack;
                        row["plannedAttacks"] = new JArray(unitAttack.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                    }
                }

                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(shot => new JObject
                {
                    ["hand"] = Hand(actor, shot.Key.Weapon),
                    ["isFullAttack"] = shot.Key.RuleAttackWithWeapon != null && shot.Key.RuleAttackWithWeapon.IsFullAttack,
                    ["attackBonusWithoutAdditional100"] = shot.Key.AttackBonus - 100,
                    ["result"] = shot.Key.Result.ToString()
                }));
                row["loadedAfter"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
                row["readerError"] = trace.Error;
                yield return GameSeconds(1.0);
                row["launchViewsAfterRelease"] = new JArray(trace.LaunchViewsAfterRelease());
            }
            finally
            {
                CancelNatural();
                trace?.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> ReloadHandCases(Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("DualReloadHands", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            try
            {
                SetRounds(primary, false);
                SetRounds(secondary, false);
                row["bothHeldBothEmpty"] = EvaluateReload(actor);
                SetRounds(primary, true);
                row["bothHeldPrimaryLoaded"] = EvaluateReload(actor);
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.View.HandsEquipment.UpdateAll();
                SetRounds(primary, false);
                row["singlePistolFreeHand"] = EvaluateReload(actor);
                yield return GameSeconds(0.2);
            }
            finally
            {
                if (secondary.Wielder == null) secondary.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        private static JObject EvaluateReload(UnitEntityData actor)
        {
            object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
            MethodInfo evaluate = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime").GetMethods(Any)
                .Single(method => method.Name == "Evaluate" && method.GetParameters().Length == 4);
            object availability = evaluate.Invoke(null, new[] { actor.Descriptor,
                Member(Member(ProductStatic(Bootstrap, "ProductionFirearms"), "Musket"), "Item"),
                Member(ammunition, "BlackPowder"), Member(ammunition, "LeadBall") });
            object plan = Member(availability, "Plan");
            var weapon = Member(availability, "Weapon") as ItemEntityWeapon;
            return new JObject
            {
                ["available"] = (bool)Member(availability, "IsAvailable"),
                ["reason"] = (string)Member(availability, "Reason"),
                ["technicalReason"] = (string)Member(availability, "TechnicalReason"),
                ["targetHand"] = weapon == null ? null : Hand(actor, weapon),
                ["planAction"] = plan == null ? null : Member(plan, "Action").ToString(),
                ["handDecision"] = Member(availability, "HandDecision").ToString()
            };
        }

        private static JArray ProjectileCastFxCensus()
        {
            var rows = new JArray();
            foreach (var projectile in ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.BlueprintProjectile>())
            {
                string cast = projectile.CastFx == null ? null : projectile.CastFx.AssetId;
                if (string.IsNullOrEmpty(cast)) continue;
                rows.Add(new JObject { ["projectile"] = projectile.name, ["guid"] = projectile.AssetGuid, ["castFx"] = cast,
                    ["sourceBone"] = projectile.SourceBone, ["castDuration"] = projectile.CastEffectDuration });
            }
            return rows;
        }
    }
}
