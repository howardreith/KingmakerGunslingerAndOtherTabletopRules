using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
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
            double toleranceMeters = (double)Product("KingmakerGunslinger.Rules.FirearmArmorClassService")
                .GetField("RangeBoundaryToleranceMeters", Any).GetRawConstantValue();
            Record["productRangeBoundaryToleranceMeters"] = toleranceMeters;
            Record["fixtureControls"] = "Native level-one archetype; detached inert target; size altered only in the named geometry control; controlled d20 and one diagnostic lead ball.";
            var observations = new JObject();
            Record["observations"] = observations;

            var cases = new[]
            {
                new DeedRangeCase("both-inside-base", 38d, Size.Medium, true, true, "base"),
                new DeedRangeCase("unarmed-edge-control", 42d, Size.Medium, false, false, "extended"),
                new DeedRangeCase("steady-aim-edge-control", 42d, Size.Medium, true, false, "extended"),
                new DeedRangeCase("deadeye-edge-control", 42d, Size.Medium, false, true, "extended"),
                new DeedRangeCase("both-in-extended", 42d, Size.Medium, true, true, "extended"),
                new DeedRangeCase("both-ordered-beyond-extended", 54d, Size.Medium, true, true, null),
                new DeedRangeCase("steady-aim-beyond-control", 51.5d, Size.Colossal, true, false, "beyond-extended"),
                new DeedRangeCase("both-resolved-beyond-extended", 51.5d, Size.Colossal, true, true, "beyond-extended")
            };
            foreach (DeedRangeCase scenario in cases)
            {
                var row = new JObject();
                observations[scenario.Name] = row;
                foreach (object wait in ObserveDeedRange(scenario, row, steadyAim, steadyBuff, deadeye, deadeyeBuff, archetype, toleranceMeters))
                    yield return wait;
            }
        }

        /// <summary>
        /// Known issue S08-D: 60 ft edge to edge, beyond Steady Aim's reach and inside Deadeye's, with both arming orders, and
        /// the reversed order at 42 ft. The two medium units add 3.28 ft between their centers.
        /// </summary>
        private IEnumerator<object> CombinedDeedsAtSixtyFeet()
        {
            var steadyAim = Blueprint<BlueprintAbility>("ability");
            var steadyBuff = Blueprint<BlueprintBuff>("buff");
            var deadeye = Blueprint<BlueprintAbility>("deadeyeAbility");
            var deadeyeBuff = Blueprint<BlueprintBuff>("deadeyeBuff");
            var archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(steadyBuff, deadeyeBuff);
            observer.ArmedState = steadyBuff;
            observer.SecondaryArmedState = deadeyeBuff;
            double tolerance = (double)Product("KingmakerGunslinger.Rules.FirearmArmorClassService").GetField("RangeBoundaryToleranceMeters", Any).GetRawConstantValue();
            var observations = new JObject();
            Record["observations"] = observations;
            foreach (DeedRangeCase scenario in new[]
            {
                new DeedRangeCase("both-at-42-deadeye-first", 42d, Size.Medium, true, true, "extended") { DeadeyeFirst = true },
                new DeedRangeCase("deadeye-at-60-edge", 63.28d, Size.Medium, false, true, "beyond-extended"),
                new DeedRangeCase("both-at-60-edge", 63.28d, Size.Medium, true, true, "beyond-extended"),
                new DeedRangeCase("both-at-60-edge-deadeye-first", 63.28d, Size.Medium, true, true, "beyond-extended") { DeadeyeFirst = true }
            })
            {
                var row = new JObject();
                observations[scenario.Name] = row;
                foreach (object wait in ObserveDeedRange(scenario, row, steadyAim, steadyBuff, deadeye, deadeyeBuff, archetype, tolerance)) yield return wait;
            }
        }

        private sealed class DeedRangeCase
        {
            internal readonly string Name;
            internal readonly double OrderedFeet;
            internal readonly Size TargetSize;
            internal readonly bool SteadyAim;
            internal readonly bool Deadeye;
            internal readonly string ExpectedBand;
            internal bool DeadeyeFirst;

            internal DeedRangeCase(string name, double orderedFeet, Size targetSize, bool steadyAim, bool deadeye, string expectedBand)
            {
                Name = name;
                OrderedFeet = orderedFeet;
                TargetSize = targetSize;
                SteadyAim = steadyAim;
                Deadeye = deadeye;
                ExpectedBand = expectedBand;
            }
        }

        private IEnumerable<object> ObserveDeedRange(DeedRangeCase scenario, JObject row, BlueprintAbility steadyAim,
            BlueprintBuff steadyBuff, BlueprintAbility deadeye, BlueprintBuff deadeyeBuff, BlueprintArchetype archetype, double toleranceMeters)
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
            foreach (bool deadeyeStep in new[] { scenario.DeadeyeFirst, !scenario.DeadeyeFirst })
            {
                if (!deadeyeStep && scenario.SteadyAim)
                {
                    var activation = new JObject();
                    row["steadyAimActivation"] = activation;
                    foreach (object wait in Arm(actor, steadyAim, steadyBuff, activation)) yield return wait;
                    Expect((bool)activation["deliveryEnded"], scenario.Name + ": Steady Aim delivery did not end");
                }
                if (deadeyeStep && scenario.Deadeye)
                {
                    var activation = new JObject();
                    row["deadeyeActivation"] = activation;
                    foreach (object wait in DeadeyeArm(actor, deadeye, deadeyeBuff, activation)) yield return wait;
                    Expect((bool)activation["deliveryEnded"] && (int)activation["gritBefore"] - (int)activation["gritAfter"] == 1,
                        scenario.Name + ": Deadeye delivery or flat activation debit was not established");
                }
            }
            Buff steady = OnUnit(actor, steadyBuff);
            observer.SteadyAimWitness = steady == null ? null : new CombinedBuffWitness(actor, steady, scenario.Name + "/steady-aim");
            Buff eye = OnUnit(actor, deadeyeBuff);
            observer.DeadeyeWitness = eye == null ? null : new CombinedBuffWitness(actor, eye, scenario.Name + "/deadeye");
            row["steadyAimBeforeShot"] = TimeLeft(steady);
            row["deadeyeBeforeShot"] = TimeLeft(eye);
            row["orderedGeometry"] = ShotGeometry.Measure(actor, target, actor.DistanceTo(target));
            var shot = new JObject();
            row["shot"] = shot;
            bool approachControl = scenario.ExpectedBand == null;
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
                double resolvedMeters = (double)roll["centerDistanceMetersUnrounded"];
                int increment = (int)roll["weaponRangeFeet"];
                int bonus = (int)roll["rangeBonusFeet"];
                string band = FirearmDecisionObservation.ResolvedBand(resolvedMeters, increment, 10, toleranceMeters);
                row["resolvedCenterBand"] = band;
                row["expectedCenterBand"] = scenario.ExpectedBand;
                row["steadyAimContributedRange"] = bonus != 0;
                row["deadeyeContributedTouch"] = (string)roll["productArmorClassMessage"] == "Firearm: Touch AC (Deadeye).";
                Expect((bool)roll["armedWhenRollStarted"] == scenario.SteadyAim &&
                    (bool)roll["secondaryArmedWhenRollStarted"] == scenario.Deadeye &&
                    !(bool)roll["armedWhenRollEnded"] && !(bool)roll["secondaryArmedWhenRollEnded"] &&
                    (int)shot["gritBefore"] == (int)shot["gritAfter"],
                    scenario.Name + ": roll was unarmed, failed to consume a state, or changed grit");
                if (!approachControl)
                    Expect(band == scenario.ExpectedBand, scenario.Name + ": expected a roll in the " +
                        scenario.ExpectedBand + " band and observed " + band);
                Expect(!scenario.SteadyAim || (observer.SteadyAimWitness?.ConsumedBy((int)roll["sequence"]) == true),
                    scenario.Name + ": the command roll could not account for removal of the exact Steady Aim instance");
                Expect(!scenario.Deadeye || (observer.DeadeyeWitness?.ConsumedBy((int)roll["sequence"]) == true),
                    scenario.Name + ": the command roll could not account for removal of the exact Deadeye instance");
            }

            observer.SteadyAimWitness = null;
            observer.DeadeyeWitness = null;
            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            actor.Dispose();
            target.Dispose();
            spawned.Remove(actor);
            spawned.Remove(target);
        }

        private sealed class CombinedBuffWitness
        {
            private readonly UnitEntityData actor;
            private readonly string identity;
            private readonly long originalDeadline;
            private RuleAttackRoll roll;
            private bool atStart;
            private bool atEnd;
            private int? removalSequence;
            private double? removedAtGameSeconds;
            private int removals;

            internal Buff Fact { get; }

            internal CombinedBuffWitness(UnitEntityData actor, Buff fact, string identity)
            {
                this.actor = actor;
                Fact = fact;
                this.identity = identity;
                originalDeadline = fact.EndTime.Ticks;
            }

            private bool IsStillPresent()
            {
                return actor.Descriptor.Buffs.RawFacts.Any(fact => ReferenceEquals(fact, Fact));
            }

            internal void CaptureStart(RuleAttackRoll candidate)
            {
                if (!ReferenceEquals(candidate.Initiator, actor)) return;
                roll = candidate;
                atStart = IsStillPresent() && removals == 0;
            }

            internal void CaptureEnd(RuleAttackRoll candidate, JObject row, string key)
            {
                if (!ReferenceEquals(candidate, roll)) return;
                atEnd = IsStillPresent();
                row[key] = new JObject
                {
                    ["instance"] = identity,
                    ["blueprintGuid"] = Fact.Blueprint.AssetGuid,
                    ["nativeDeadlineTicks"] = originalDeadline,
                    ["sameInstanceAtRollStart"] = atStart,
                    ["sameInstanceAtRollEnd"] = atEnd,
                    ["exactRemovalCountAtRollEnd"] = removals,
                    ["exactRemovalSequence"] = removalSequence,
                    ["exactRemovedAtGameSeconds"] = removedAtGameSeconds
                };
            }

            internal void MarkRemoved(int sequence)
            {
                removals++;
                removalSequence = sequence;
                removedAtGameSeconds = Math.Round(Now(), 3);
            }

            internal bool ConsumedBy(int rollEndSequence)
            {
                return atStart && !atEnd && removals == 1 &&
                    removalSequence.HasValue && removalSequence.Value < rollEndSequence;
            }
        }
    }
}
