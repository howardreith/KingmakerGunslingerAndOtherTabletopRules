using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> CombinedFirearmDeeds()
        {
            var steadyAim = Blueprint<BlueprintAbility>("ability");
            var steadyBuff = Blueprint<BlueprintBuff>("buff");
            var deadeye = Blueprint<BlueprintAbility>("deadeyeAbility");
            var deadeyeBuff = Blueprint<BlueprintBuff>("deadeyeBuff");
            var archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(steadyBuff, deadeyeBuff);
            observer.ArmedState = steadyBuff;
            observer.SecondaryArmedState = deadeyeBuff;
            Record["steadyAimAbilityGuid"] = steadyAim.AssetGuid;
            Record["deadeyeAbilityGuid"] = deadeye.AssetGuid;
            Record["fixtureControls"] = "Native level-one archetype; detached inert target; size altered only in the named geometry control; controlled d20 and one diagnostic lead ball.";
            var observations = new JObject();
            Record["observations"] = observations;

            var cases = new[]
            {
                new DeedRangeCase("both-inside-base", 38d, Size.Medium, true, true),
                new DeedRangeCase("unarmed-edge-control", 42d, Size.Medium, false, false),
                new DeedRangeCase("steady-aim-edge-control", 42d, Size.Medium, true, false),
                new DeedRangeCase("deadeye-edge-control", 42d, Size.Medium, false, true),
                new DeedRangeCase("both-in-extended", 42d, Size.Medium, true, true),
                new DeedRangeCase("both-ordered-beyond-extended", 54d, Size.Medium, true, true),
                new DeedRangeCase("steady-aim-beyond-control", 51.5d, Size.Colossal, true, false),
                new DeedRangeCase("both-resolved-beyond-extended", 51.5d, Size.Colossal, true, true)
            };
            foreach (DeedRangeCase scenario in cases)
            {
                var row = new JObject();
                observations[scenario.Name] = row;
                foreach (object wait in ObserveDeedRange(scenario, row, steadyAim, steadyBuff, deadeye, deadeyeBuff, archetype))
                    yield return wait;
            }
        }

        private sealed class DeedRangeCase
        {
            internal readonly string Name;
            internal readonly double OrderedFeet;
            internal readonly Size TargetSize;
            internal readonly bool SteadyAim;
            internal readonly bool Deadeye;

            internal DeedRangeCase(string name, double orderedFeet, Size targetSize, bool steadyAim, bool deadeye)
            {
                Name = name;
                OrderedFeet = orderedFeet;
                TargetSize = targetSize;
                SteadyAim = steadyAim;
                Deadeye = deadeye;
            }
        }

        private IEnumerable<object> ObserveDeedRange(DeedRangeCase scenario, JObject row, BlueprintAbility steadyAim,
            BlueprintBuff steadyBuff, BlueprintAbility deadeye, BlueprintBuff deadeyeBuff, BlueprintArchetype archetype)
        {
            Game.Instance.IsPaused = true;
            double meters = scenario.OrderedFeet / FeetPerMeter;
            bool clear = ClearLine(meters, true, out Vector3 from, out Vector3 to);
            if (!clear && !ClearLine(meters, false, out from, out to))
                throw new InvalidOperationException("No walkable musket firing lane for " + scenario.Name);
            UnitEntityData actor = Gunslinger("CombinedDeedsMusketMaster", from, 1, 20, archetype);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            if (scenario.TargetSize == Size.Colossal) actor.Descriptor.State.Size = Size.Huge;
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.State.Size = scenario.TargetSize;
            target.Descriptor.Stats.Dexterity.BaseValue = 10;
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            target.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, ModifierDescriptor.NaturalArmor);
            observer.Shooters.Add(actor);
            var weapon = Equip(actor, Firearm("Musket"));
            row["weaponGuid"] = weapon.Blueprint.AssetGuid;
            row["requestedCenterFeet"] = scenario.OrderedFeet;
            row["targetSpotClearOfOtherUnits"] = clear;
            yield return GameSeconds(0.5);

            int initialGrit = Grit(actor);
            if (scenario.SteadyAim)
            {
                var activation = new JObject();
                row["steadyAimActivation"] = activation;
                foreach (object wait in Arm(actor, steadyAim, steadyBuff, activation)) yield return wait;
                Expect((bool)activation["deliveryEnded"], scenario.Name + ": Steady Aim delivery did not end");
            }
            Buff steady = OnUnit(actor, steadyBuff);
            if (scenario.Deadeye)
            {
                var activation = new JObject();
                row["deadeyeActivation"] = activation;
                foreach (object wait in DeadeyeArm(actor, deadeye, deadeyeBuff, activation)) yield return wait;
                Expect((bool)activation["deliveryEnded"] && (int)activation["gritBefore"] - (int)activation["gritAfter"] == 1,
                    scenario.Name + ": Deadeye delivery or flat activation debit was not established");
            }
            Buff eye = OnUnit(actor, deadeyeBuff);
            row["steadyAimBeforeShot"] = TimeLeft(steady);
            row["deadeyeBeforeShot"] = TimeLeft(eye);
            row["orderedGeometry"] = ShotGeometry.Measure(actor, target, actor.DistanceTo(target));
            var shot = new JObject();
            row["shot"] = shot;
            bool approachControl = scenario.Name == "both-ordered-beyond-extended";
            foreach (object wait in Shoot(actor, target, weapon, 19, shot, observeNoRollGameSeconds: approachControl ? (double?)8 : null))
                yield return wait;
            row["sameSteadyAimInstanceAfterCommand"] = steady != null && ReferenceEquals(steady, OnUnit(actor, steadyBuff));
            row["sameDeadeyeInstanceAfterCommand"] = eye != null && ReferenceEquals(eye, OnUnit(actor, deadeyeBuff));
            row["totalGritDebit"] = initialGrit - Grit(actor);

            var roll = shot["roll"] as JObject;
            if (approachControl && roll == null)
            {
                Expect((bool)shot["commandTakenByTheUnit"] && (bool)shot["boundedWithoutRoll"] &&
                    (int)shot["attackRollsResolved"] == 0, scenario.Name + ": no attributable order or bounded outcome");
            }
            else
            {
                Expect(roll != null && (bool?)shot["rollIsTheCommandsOwn"] == true && (int)shot["attackRollsResolved"] == 1 &&
                    (bool)roll["completedWithoutMisfire"] && (bool)roll["hit"], scenario.Name + ": no attributable hit");
            }
            if (roll != null)
            {
                double feet = (double)roll["rangeGeometry"]["centerFeet"];
                int increment = (int)roll["weaponRangeFeet"];
                int bonus = (int)roll["rangeBonusFeet"];
                row["resolvedCenterBand"] = feet <= increment ? "base" : feet <= increment + 10 ? "extended" : "beyond-extended";
                row["steadyAimContributedRange"] = bonus != 0;
                row["deadeyeContributedTouch"] = (string)roll["productArmorClassMessage"] == "Firearm: Touch AC (Deadeye).";
                Expect((bool)roll["armedWhenRollStarted"] == scenario.SteadyAim &&
                    (bool)roll["secondaryArmedWhenRollStarted"] == scenario.Deadeye &&
                    !(bool)roll["armedWhenRollEnded"] && !(bool)roll["secondaryArmedWhenRollEnded"] &&
                    (int)shot["gritBefore"] == (int)shot["gritAfter"],
                    scenario.Name + ": roll was unarmed, failed to consume a state, or changed grit");
                if (scenario.TargetSize == Size.Colossal)
                    Expect((string)row["resolvedCenterBand"] == "beyond-extended", scenario.Name +
                        ": the native command did not resolve beyond the extended center increment");
            }

            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            actor.Dispose();
            target.Dispose();
            spawned.Remove(actor);
            spawned.Remove(target);
        }
    }
}
