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
        /// Known issues S08-C and S08-D: shots just below, on and above each early firearm's range, by the centers and by the edges, and the
        /// two deeds alone, together in both orders, with True Grit and with the last point of grit. Two medium units add 3.28 ft
        /// between their centers. The band of a roll is recorded; it is judged only where the distance leaves no doubt.
        /// </summary>
        private IEnumerator<object> CombinedDeedsAtSixtyFeet()
        {
            var steadyAim = Blueprint<BlueprintAbility>("ability");
            var steadyBuff = Blueprint<BlueprintBuff>("buff");
            var deadeye = Blueprint<BlueprintAbility>("deadeyeAbility");
            var deadeyeBuff = Blueprint<BlueprintBuff>("deadeyeBuff");
            var archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(steadyBuff, deadeyeBuff);
            double tolerance = (double)Product("KingmakerGunslinger.Rules.FirearmArmorClassService").GetField("RangeBoundaryToleranceMeters", Any).GetRawConstantValue();
            var observations = new JObject();
            Record["observations"] = observations;
            var cases = new List<DeedRangeCase>();
            foreach (var gun in new[] { new { Kind = "Musket", Feet = 40d }, new { Kind = "Pistol", Feet = 20d }, new { Kind = "Blunderbuss", Feet = 10d } })
            {
                foreach (double past in new[] { -2d, 0d, 2d, 3.28d, 4d })
                    cases.Add(new DeedRangeCase(gun.Kind + " " + (gun.Feet + past) + " ft, no deed", gun.Feet + past, Size.Medium, false, false, past < 0 ? "base" : past == 2d ? "extended" : past > 3.5d ? null : "?") { Kind = gun.Kind });
                cases.Add(new DeedRangeCase(gun.Kind + " " + (gun.Feet + 2d) + " ft, Deadeye", gun.Feet + 2d, Size.Medium, false, true, "extended") { Kind = gun.Kind });
            }
            cases.AddRange(new[]
            {
                new DeedRangeCase("Musket 42 ft, Steady Aim", 42d, Size.Medium, true, false, "extended") { SecondShot = true },
                new DeedRangeCase("Musket 42 ft, Steady Aim then Deadeye", 42d, Size.Medium, true, true, "extended") { SecondShot = true },
                new DeedRangeCase("Musket 42 ft, Deadeye then Steady Aim", 42d, Size.Medium, true, true, "extended") { DeadeyeFirst = true },
                new DeedRangeCase("Musket 42 ft, both with True Grit", 42d, Size.Medium, true, true, "extended") { TrueGrit = true },
                new DeedRangeCase("Musket 42 ft, Steady Aim then the last grit for Deadeye", 42d, Size.Medium, true, true, "extended") { Grit = 1 },
                new DeedRangeCase("Musket 42 ft, the last grit for Deadeye, then Steady Aim", 42d, Size.Medium, true, true, "extended") { Grit = 1, DeadeyeFirst = true },
                new DeedRangeCase("Musket 51.5 ft to a Colossal target, no deed", 51.5d, Size.Colossal, false, false, "beyond-extended"),
                new DeedRangeCase("Musket 51.5 ft to a Colossal target, Deadeye", 51.5d, Size.Colossal, false, true, "beyond-extended"),
                new DeedRangeCase("Musket 60 ft by the edges, no deed", 63.28d, Size.Medium, false, false, null),
                new DeedRangeCase("Musket 60 ft by the edges, Steady Aim", 63.28d, Size.Medium, true, false, null),
                new DeedRangeCase("Musket 60 ft by the edges, Deadeye", 63.28d, Size.Medium, false, true, "beyond-extended") { SecondShot = true },
                new DeedRangeCase("Musket 60 ft by the edges, Steady Aim then Deadeye", 63.28d, Size.Medium, true, true, "beyond-extended"),
                new DeedRangeCase("Musket 60 ft by the edges, Deadeye then Steady Aim", 63.28d, Size.Medium, true, true, "beyond-extended") { DeadeyeFirst = true },
                new DeedRangeCase("Musket 60 ft by the edges, both with True Grit", 63.28d, Size.Medium, true, true, "beyond-extended") { TrueGrit = true }
            });
            using (QuietArea())
            using (tentacles.Hold("deed witnesses", () => { observer.ArmedState = observer.SecondaryArmedState = null; observer.SteadyAimWitness = observer.DeadeyeWitness = null; CancelNatural(); }))
            {
                observer.ArmedState = steadyBuff;
                observer.SecondaryArmedState = deadeyeBuff;
                foreach (DeedRangeCase item in cases)
                {
                    DeedRangeCase scenario = item;
                    var row = new JObject();
                    observations[scenario.Name] = row;
                    using (HoldNewUnits(scenario.Name))
                        foreach (object wait in Round2Step(scenario.Name, observations, () => ObserveDeedRange(scenario, row, steadyAim, steadyBuff, deadeye, deadeyeBuff, archetype, tolerance))) yield return wait;
                    Expect(observations[scenario.Name + "Fault"] == null, scenario.Name + ": " + observations[scenario.Name + "Fault"]);
                }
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
            internal bool DeadeyeFirst, TrueGrit, SecondShot;
            internal string Kind = "Musket";
            internal int? Grit;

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
            // Steady Aim belongs to the Musket Master; True Grit is a level-20 choice. The other guns are shot by a plain Gunslinger.
            UnitEntityData actor = Gunslinger("CombinedDeedsMusketMaster", from, scenario.TrueGrit ? 20 : 1, 20, scenario.Kind == "Musket" ? archetype : null);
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
            var weapon = Equip(actor, Firearm(scenario.Kind));
            if (scenario.TrueGrit)
                foreach (string name in new[] { "SteadyAim", "Deadeye" }) actor.Descriptor.AddFact(ResourcesLibrary.GetBlueprints<BlueprintFeature>().Single(value => value.name == "KMG_TrueGrit_" + name));
            if (scenario.Grit.HasValue) actor.Descriptor.Resources.Spend(Blueprint<BlueprintAbilityResource>("grit"), Grit(actor) - scenario.Grit.Value);
            row["weaponGuid"] = weapon.Blueprint.AssetGuid;
            row["requestedCenterFeet"] = scenario.OrderedFeet;
            row["targetSpotClearOfOtherUnits"] = clear;
            yield return GameSeconds(0.5);

            int initialGrit = Grit(actor);
            row["initialGrit"] = initialGrit;
            bool steadyWanted = scenario.SteadyAim;
            Buff steady = null, eye = null;
            foreach (bool deadeyeStep in new[] { scenario.DeadeyeFirst, !scenario.DeadeyeFirst })
            {
                if (!deadeyeStep && scenario.SteadyAim)
                {
                    var activation = new JObject();
                    row["steadyAimActivation"] = activation;
                    if (Grit(actor) == 0)
                    {
                        // Deadeye has just taken the last point: the button refuses, and the shot goes on without Steady Aim.
                        activation["refusedAtZeroGrit"] = !Available(actor, steadyAim);
                        Expect((bool)activation["refusedAtZeroGrit"], scenario.Name + ": Steady Aim could be used without grit");
                        steadyWanted = false;
                        continue;
                    }
                    foreach (object wait in Arm(actor, steadyAim, steadyBuff, activation)) yield return wait;
                    Expect((bool)activation["deliveryEnded"], scenario.Name + ": Steady Aim delivery did not end");
                    // Held from here on, so that a later activation cannot put another instance in its place unseen.
                    steady = OnUnit(actor, steadyBuff);
                    observer.SteadyAimWitness = steady == null ? null : new CombinedBuffWitness(actor, steady, scenario.Name + "/steady-aim");
                }
                if (deadeyeStep && scenario.Deadeye)
                {
                    var activation = new JObject();
                    row["deadeyeActivation"] = activation;
                    foreach (object wait in DeadeyeArm(actor, deadeye, deadeyeBuff, activation)) yield return wait;
                    Expect((bool)activation["deliveryEnded"] && (int)activation["gritBefore"] - (int)activation["gritAfter"] == (scenario.TrueGrit ? 0 : 1),
                        scenario.Name + ": Deadeye delivery or flat activation debit was not established");
                    eye = OnUnit(actor, deadeyeBuff);
                    observer.DeadeyeWitness = eye == null ? null : new CombinedBuffWitness(actor, eye, scenario.Name + "/deadeye");
                }
            }
            row["gritBeforeTheShot"] = Grit(actor);
            row["steadyAimBeforeShot"] = TimeLeft(steady);
            row["deadeyeBeforeShot"] = TimeLeft(eye);
            row["orderedGeometry"] = ShotGeometry.Measure(actor, target, actor.DistanceTo(target));
            var shot = new JObject();
            row["shot"] = shot;
            bool approachControl = scenario.ExpectedBand == null;
            foreach (object wait in Shoot(actor, target, weapon, 19, shot, observeNoRollGameSeconds: approachControl ? (double?)8 : null, singleAttack: scenario.TrueGrit))
                yield return wait;
            row["sameSteadyAimInstanceAfterCommand"] = steady != null && ReferenceEquals(steady, OnUnit(actor, steadyBuff));
            row["sameDeadeyeInstanceAfterCommand"] = eye != null && ReferenceEquals(eye, OnUnit(actor, deadeyeBuff));
            row["totalGritDebit"] = initialGrit - Grit(actor);
            row["geometryAfterTheShot"] = ShotGeometry.Measure(actor, target, actor.DistanceTo(target));
            row["shooterCanMove"] = actor.Descriptor.State.CanMove;
            row["shooterHoldsItsPlace"] = actor.HoldState;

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
                Expect((bool)roll["armedWhenRollStarted"] == steadyWanted &&
                    (bool)roll["secondaryArmedWhenRollStarted"] == scenario.Deadeye &&
                    !(bool)roll["armedWhenRollEnded"] && !(bool)roll["secondaryArmedWhenRollEnded"] &&
                    (int)shot["gritBefore"] == (int)shot["gritAfter"],
                    scenario.Name + ": roll was unarmed, failed to consume a state, or changed grit");
                if (!approachControl && scenario.ExpectedBand != "?")
                    Expect(band == scenario.ExpectedBand, scenario.Name + ": expected a roll in the " +
                        scenario.ExpectedBand + " band and observed " + band);
                Expect(!steadyWanted || (observer.SteadyAimWitness?.ConsumedBy((int)roll["sequence"]) == true),
                    scenario.Name + ": the command roll could not account for removal of the exact Steady Aim instance");
                Expect(!scenario.Deadeye || (observer.DeadeyeWitness?.ConsumedBy((int)roll["sequence"]) == true),
                    scenario.Name + ": the command roll could not account for removal of the exact Deadeye instance");
            }

            observer.SteadyAimWitness = null;
            observer.DeadeyeWitness = null;
            if (scenario.SecondShot)
            {
                var second = new JObject();
                row["secondShot"] = second;
                // Past the gun's own reach a second shot without a deed has to come closer first, so it may not be made at all.
                bool outOfReach = scenario.OrderedFeet > 44d;
                foreach (object wait in Shoot(actor, target, weapon, 19, second, observeNoRollGameSeconds: outOfReach ? (double?)8 : null)) yield return wait;
                var next = second["roll"] as JObject;
                if (outOfReach && next == null)
                {
                    Expect((bool)second["boundedWithoutRoll"] && !(bool)second["commandStarted"] && (int)second["gritBefore"] == (int)second["gritAfter"], scenario.Name + ": the second order started or cost grit without a shot");
                    row["secondShotWithin"] = "not shot: out of the gun's own reach without the deed";
                }
                else
                Expect(next != null && !(bool)next["armedWhenRollStarted"] && !(bool)next["secondaryArmedWhenRollStarted"] && (int)next["rangeBonusFeet"] == 0 &&
                    (string)next["productArmorClassMessage"] != "Firearm: Touch AC (Deadeye)." && (int)second["gritBefore"] == (int)second["gritAfter"], scenario.Name + ": the second shot still had a deed's benefit or cost grit");
            }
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
