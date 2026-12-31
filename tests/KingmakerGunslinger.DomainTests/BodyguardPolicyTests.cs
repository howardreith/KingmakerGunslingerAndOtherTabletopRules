using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.AidAnotherCompatibility;
using KingmakerGunslinger.BodyguardFeats;

namespace KingmakerGunslinger.DomainTests
{
    internal static class BodyguardPolicyTests
    {
        internal static void EligibilityRequiresEveryGate()
        {
            BodyguardEligibilityRequest valid = ValidEligibility();
            Assertions.True(BodyguardEligibilityPolicy.Evaluate(valid).Eligible,
                "Fully eligible Bodyguard request was rejected.");
            var mutations = new Action<BodyguardEligibilityRequest>[]
            {
                value => value.ModuleEnabled = false,
                value => value.HostileAttackRoll = false,
                value => value.TargetIsAlly = false,
                value => value.AttackerIsHostile = false,
                value => value.ProtectorIsAttacker = true,
                value => value.ProtectorIsTarget = true,
                value => value.HasBodyguard = false,
                value => value.BodyguardModeActive = false,
                value => value.Alive = false,
                value => value.Conscious = false,
                value => value.AbleToAct = false,
                value => value.NativeAooAllowed = false,
                value => value.AooRemaining = 0,
                value => value.ProtectorTargetEdgeDistanceFeet = 5.002d,
                value => value.ThreatensAttacker = false
            };
            BodyguardEligibilityFailure[] expected =
            {
                BodyguardEligibilityFailure.ModuleDisabled,
                BodyguardEligibilityFailure.NotHostileAttack,
                BodyguardEligibilityFailure.NotAlly,
                BodyguardEligibilityFailure.AttackerNotHostile,
                BodyguardEligibilityFailure.ProtectorIsAttacker,
                BodyguardEligibilityFailure.ProtectorIsTarget,
                BodyguardEligibilityFailure.FeatureAbsent,
                BodyguardEligibilityFailure.ModeOff,
                BodyguardEligibilityFailure.Dead,
                BodyguardEligibilityFailure.Unconscious,
                BodyguardEligibilityFailure.UnableToAct,
                BodyguardEligibilityFailure.NativeAooDenied,
                BodyguardEligibilityFailure.NoAooRemaining,
                BodyguardEligibilityFailure.NotAdjacent,
                BodyguardEligibilityFailure.AttackerNotThreatened
            };
            for (int index = 0; index < mutations.Length; index++)
            {
                BodyguardEligibilityRequest request = ValidEligibility();
                mutations[index](request);
                Assertions.Equal(expected[index],
                    BodyguardEligibilityPolicy.Evaluate(request).Failure,
                    "Bodyguard eligibility gate changed at index " + index + ".");
            }
        }

        internal static void AdjacencyBoundariesAreEdgeAware()
        {
            foreach (double edgeDistance in new[] { -2d, 0d, 4.999d, 5d, 5.001d })
            {
                BodyguardEligibilityRequest request = ValidEligibility();
                request.ProtectorTargetEdgeDistanceFeet = edgeDistance;
                bool expected = edgeDistance <= 5.001d;
                Assertions.Equal(expected,
                    BodyguardEligibilityPolicy.Evaluate(request).Eligible,
                    "Small/Medium/Large edge-distance boundary changed at " +
                    edgeDistance + ".");
            }
            foreach (double invalid in new[] { double.NaN,
                double.PositiveInfinity, double.NegativeInfinity })
            {
                BodyguardEligibilityRequest request = ValidEligibility();
                request.ProtectorTargetEdgeDistanceFeet = invalid;
                Assertions.Equal(BodyguardEligibilityFailure.NotAdjacent,
                    BodyguardEligibilityPolicy.Evaluate(request).Failure,
                    "Non-finite adjacency did not fail closed.");
            }
        }

        /// <summary>The runtime asks reach, toggle and feat before anything else. That may only leave out what the rule refuses.</summary>
        internal static void EarlyRefusalsAgreeWithTheRule()
        {
            double[] distances = { -1d, 0d, 4.999d, 5d, 5.001d, 5.0011d, 5.00111d, 5.01d, 6d, 1000d, double.NaN,
                double.PositiveInfinity, double.NegativeInfinity };
            bool[] both = { false, true };
            int eligible = 0;
            foreach (double distance in distances)
            foreach (bool mode in both)
            foreach (bool feat in both)
            {
                BodyguardEligibilityRequest request = ValidEligibility();
                request.AdjacencyFeet = 5d;
                request.DistanceToleranceFeet = 0.0011d;
                request.ProtectorTargetEdgeDistanceFeet = distance;
                request.BodyguardModeActive = mode;
                request.HasBodyguard = feat;
                bool passes = BodyguardEligibilityPolicy.IsAdjacent(distance, 5d, 0.0011d) && mode && feat;
                Assertions.Equal(BodyguardEligibilityPolicy.Evaluate(request).Eligible, passes,
                    "an early refusal differs from the rule at " + distance + ", mode " + mode + ", feat " + feat);
                if (passes) eligible++;
            }
            Assertions.Equal(6, eligible, "distances inside the tolerated reach");
            Assertions.False(BodyguardEligibilityPolicy.IsAdjacent(1d, -1d, 5d), "a negative reach is no reach");
            Assertions.False(BodyguardEligibilityPolicy.IsAdjacent(1d, 5d, double.NaN), "an unknown tolerance is no reach");
        }

        internal static void ThreatAndNativeAooRemainAuthoritative()
        {
            BodyguardEligibilityRequest rangedDistant = ValidEligibility();
            rangedDistant.ThreatensAttacker = false;
            Assertions.Equal(BodyguardEligibilityFailure.AttackerNotThreatened,
                BodyguardEligibilityPolicy.Evaluate(rangedDistant).Failure,
                "A distant ranged attacker became Bodyguard-eligible from ally adjacency alone.");
            BodyguardEligibilityRequest rangedNear = ValidEligibility();
            Assertions.True(BodyguardEligibilityPolicy.Evaluate(rangedNear).Eligible,
                "A ranged attacker inside native melee threat was rejected.");
            BodyguardEligibilityRequest threatOnly = ValidEligibility();
            threatOnly.ProtectorTargetEdgeDistanceFeet = 5.1d;
            Assertions.Equal(BodyguardEligibilityFailure.NotAdjacent,
                BodyguardEligibilityPolicy.Evaluate(threatOnly).Failure,
                "Threat without ally adjacency was accepted.");
            BodyguardEligibilityRequest flatFootedDenied = ValidEligibility();
            flatFootedDenied.NativeAooAllowed = false;
            Assertions.Equal(BodyguardEligibilityFailure.NativeAooDenied,
                BodyguardEligibilityPolicy.Evaluate(flatFootedDenied).Failure,
                "Native flat-footed AoO denial was overridden.");
            BodyguardEligibilityRequest combatReflexesAllowed = ValidEligibility();
            combatReflexesAllowed.NativeAooAllowed = true;
            Assertions.True(BodyguardEligibilityPolicy.Evaluate(
                combatReflexesAllowed).Eligible,
                "Native Combat Reflexes flat-footed permission was overridden.");
        }

        internal static void AidAnotherNaturalAndTotalRulesAreExact()
        {
            Assertions.True(!new BodyguardAidResult("p", 10, -1).Success,
                "Aid total 9 must fail.");
            Assertions.True(new BodyguardAidResult("p", 10, 0).Success,
                "Aid total 10 must succeed.");
            Assertions.True(!new BodyguardAidResult("p", 1, 99).Success,
                "Natural 1 must fail regardless of total.");
            Assertions.True(new BodyguardAidResult("p", 20, -99).Success,
                "Natural 20 must succeed regardless of total.");
            BodyguardAidResult helpful = new BodyguardAidResult("helpful", 10,
                0, Grant(true, false, 2));
            Assertions.True(helpful.Success && helpful.Total == 10 &&
                helpful.ResolvedSuccessfulGrant == 5 &&
                helpful.ActualArmorClassContribution == 5,
                "Helpful/external grant resolution changed the Aid attack roll.");
            BodyguardAidResult failedHelpful = new BodyguardAidResult(
                "failed-helpful", 1, 99, Grant(false, true, 2));
            Assertions.True(!failedHelpful.Success &&
                failedHelpful.ResolvedSuccessfulGrant == 6 &&
                failedHelpful.ActualArmorClassContribution == 0,
                "A failed enhanced Aid attempt contributed AC.");
            Assertions.Equal(10, BodyguardAidPolicy.TargetArmorClass,
                "Aid Another target AC changed.");
            Assertions.Equal(2, BodyguardAidPolicy.SuccessArmorClassBonus,
                "Bodyguard AC contribution changed.");
        }

        internal static void ResourceSpendPrecedesAndControlsAidRoll()
        {
            var order = new List<string>();
            BodyguardAttemptExecution success =
                BodyguardAttemptCoordinator.Execute("protector", 4,
                    () => { order.Add("spend"); return true; },
                    () => { order.Add("roll"); return 6; },
                    () => { order.Add("grant"); return Grant(true, false, 0); });
            Assertions.True(order.SequenceEqual(new[] { "spend", "roll",
                    "grant" }),
                "Aid result was inspected before native AoO expenditure.");
            Assertions.True(success.Spent && success.RollAttempted &&
                success.Result != null && success.Result.Success &&
                success.Result.Total == 10 &&
                success.Result.ActualArmorClassContribution == 3,
                "Committed AoO did not preserve its attack roll and resolved grant.");

            int deniedRolls = 0;
            BodyguardAttemptExecution denied =
                BodyguardAttemptCoordinator.Execute("protector", 99,
                    () => false, () => { deniedRolls++; return 20; });
            Assertions.True(!denied.Spent && !denied.RollAttempted &&
                denied.Result == null && deniedRolls == 0,
                "A failed native AoO spend still rolled Aid Another.");

            BodyguardAttemptExecution failedAid =
                BodyguardAttemptCoordinator.Execute("protector", 0,
                    () => true, () => 9);
            Assertions.True(failedAid.Spent && failedAid.RollAttempted &&
                failedAid.Result != null && !failedAid.Result.Success,
                "A failed Aid check did not retain its committed AoO spend.");

            BodyguardAttemptExecution fault =
                BodyguardAttemptCoordinator.Execute("protector", 0,
                    () => true, () => { throw new InvalidOperationException(
                        "fixture"); });
            Assertions.True(fault.Spent && fault.RollAttempted &&
                fault.Result == null && fault.Fault is InvalidOperationException,
                "An Aid-roll exception incorrectly refunded or erased the spend.");
        }

        internal static void AidStackingAndOneAttemptAreExact()
        {
            BodyguardAidResult[] attempts =
            {
                new BodyguardAidResult("a", 10, 0),
                new BodyguardAidResult("b", 1, 99),
                new BodyguardAidResult("c", 20, -99,
                    Grant(true, false, 0))
            };
            Assertions.Equal(5, BodyguardAidPolicy.StackArmorClassBonus(attempts),
                "Ordinary +2 and combat Helpful +3 did not stack to +5.");
            Assertions.Equal(0, BodyguardAidPolicy.StackArmorClassBonus(
                Array.Empty<BodyguardAidResult>()), "Zero successes must add +0.");
            Assertions.Equal(6, BodyguardAidPolicy.StackArmorClassBonus(new[]
            {
                new BodyguardAidResult("a", 10, 0),
                new BodyguardAidResult("b", 10, 0),
                new BodyguardAidResult("c", 10, 0)
            }), "Three distinct successes must stack to +6.");
            Assertions.Equal(7, BodyguardAidPolicy.StackArmorClassBonus(new[]
            {
                new BodyguardAidResult("combat", 10, 0,
                    Grant(true, false, 0)),
                new BodyguardAidResult("halfling", 10, 0,
                    Grant(false, true, 0))
            }), "Combat Helpful +3 and halfling Helpful +4 did not stack to +7.");
            Assertions.Equal(6, new BodyguardAidResult("dual", 10, 0,
                Grant(true, true, 2)).ActualArmorClassContribution,
                "Dual Helpful plus a Benevolent-style +2 did not collapse to +6.");
            bool duplicateRejected = false;
            try
            {
                BodyguardAidPolicy.StackArmorClassBonus(new[]
                {
                    new BodyguardAidResult("a", 10, 0),
                    new BodyguardAidResult("a", 20, 0)
                });
            }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Assertions.True(duplicateRejected,
                "One protector contributed more than once to one attack.");
        }

        internal static void ArmorClassAttributionIsTruthfulAndScoped()
        {
            BodyguardArmorClassAttributionPlan one =
                BodyguardArmorClassAttributionPolicy.Create(13, new[]
                {
                    new BodyguardAidResult("protector-one", 10, 0)
                });
            Assertions.Equal(13, one.NativeArmorClass,
                "Bodyguard changed the native AC baseline.");
            Assertions.Equal(2, one.TotalBonus,
                "One successful Bodyguard did not contribute exactly +2.");
            Assertions.Equal(15, one.FinalArmorClass,
                "The observed 13 AC case no longer resolves to 15.");
            Assertions.Equal(1, one.Contributions.Count,
                "One success did not produce one truthful source entry.");
            Assertions.Equal("protector-one",
                one.Contributions[0].ProtectorId,
                "The Bodyguard source lost its protector correlation.");
            Assertions.Equal(2, one.Contributions[0].Bonus,
                "The Bodyguard source value changed.");

            BodyguardArmorClassAttributionPlan two =
                BodyguardArmorClassAttributionPolicy.Create(13, new[]
                {
                    new BodyguardAidResult("protector-one", 20, -99),
                    new BodyguardAidResult("protector-two", 10, 0)
                });
            Assertions.Equal(4, two.TotalBonus,
                "Two successful Bodyguards did not stack to +4.");
            Assertions.Equal(17, two.FinalArmorClass,
                "Two successful Bodyguards double-counted or lost AC.");
            Assertions.True(two.Contributions.Count == 2 &&
                two.Contributions.All(value => value.Bonus == 2),
                "Two successful protectors lack two truthful +2 sources.");

            BodyguardArmorClassAttributionPlan variable =
                BodyguardArmorClassAttributionPolicy.Create(13, new[]
                {
                    new BodyguardAidResult("combat-helpful", 10, 0,
                        Grant(true, false, 0)),
                    new BodyguardAidResult("halfling-helpful", 10, 0,
                        Grant(false, true, 0))
                });
            Assertions.True(variable.TotalBonus == 7 &&
                variable.FinalArmorClass == 20 &&
                variable.Contributions.Select(value => value.Bonus)
                    .SequenceEqual(new[] { 3, 4 }),
                "Variable Bodyguard grants were double-counted, flattened, or misattributed.");

            BodyguardArmorClassAttributionPlan failure =
                BodyguardArmorClassAttributionPolicy.Create(13, new[]
                {
                    new BodyguardAidResult("protector-one", 1, 99)
                });
            Assertions.True(failure.TotalBonus == 0 &&
                failure.FinalArmorClass == 13 &&
                failure.Contributions.Count == 0,
                "A failed Aid attempt produced AC or source attribution.");

            BodyguardArmorClassAttributionPlan firearmTouch =
                BodyguardArmorClassAttributionPolicy.Create(11, new[]
                {
                    new BodyguardAidResult("protector-one", 10, 0)
                });
            Assertions.True(firearmTouch.NativeArmorClass == 11 &&
                firearmTouch.TotalBonus == 2 &&
                firearmTouch.FinalArmorClass == 13,
                "Bodyguard did not preserve the already-selected firearm touch AC baseline.");
        }

        internal static void AttackSelectionIsPreRollAndStable()
        {
            var low = new object();
            var highLate = new object();
            var highEarly = new object();
            BodyguardAttackCandidate<object>[] candidates =
            {
                new BodyguardAttackCandidate<object>(highLate, "z", 12, 3, true),
                new BodyguardAttackCandidate<object>(low, "a", 8, 0, true),
                new BodyguardAttackCandidate<object>(highEarly, "b", 12, 1, true)
            };
            Assertions.True(ReferenceEquals(highEarly,
                BodyguardAttackSelectionPolicy.Select(candidates).Attack),
                "Highest target-aware bonus/stable slot did not win.");
            Assertions.True(ReferenceEquals(highEarly,
                BodyguardAttackSelectionPolicy.Select(candidates.Reverse()).Attack),
                "Input enumeration order changed the qualifying attack.");
            BodyguardAttackCandidate<object> tieA =
                new BodyguardAttackCandidate<object>(low, "a", 12, 1, true);
            BodyguardAttackCandidate<object> tieB =
                new BodyguardAttackCandidate<object>(highLate, "b", 12, 1, true);
            Assertions.True(ReferenceEquals(low,
                BodyguardAttackSelectionPolicy.Select(new[] { tieB, tieA }).Attack),
                "Persistent attack identity did not break an exact slot tie.");
            Assertions.True(BodyguardAttackSelectionPolicy.Select(new[]
            {
                new BodyguardAttackCandidate<object>(low, "a", 99, 0, false)
            }) == null, "A nonthreatening attack was selected.");
        }

        internal static void AttackFramePreauthorizesAndDeduplicates()
        {
            var frame = new BodyguardAttackFrame("attack", "enemy", "ally");
            Assertions.True(frame.TryRecordAttempt(new BodyguardAidResult(
                "protector", 10, 0)), "First Bodyguard attempt was rejected.");
            Assertions.True(!frame.TryRecordAttempt(new BodyguardAidResult(
                "protector", 20, 0)), "Duplicate callback rerolled Bodyguard.");
            frame.FinishBodyguard();
            object ac = new object();
            bool firstArmorClassCallback = frame.TryApplyArmorClass(ac);
            BodyguardArmorClassAttributionPlan applied =
                BodyguardArmorClassAttributionPolicy.Create(13, frame.Attempts);
            bool duplicateArmorClassCallback = frame.TryApplyArmorClass(ac);
            int attributedSourceCount = firstArmorClassCallback ?
                applied.Contributions.Count : 0;
            int attributedArmorClass = firstArmorClassCallback ?
                applied.FinalArmorClass : 13;
            Assertions.True(firstArmorClassCallback &&
                !duplicateArmorClassCallback,
                "Duplicate AC callback duplicated a Bodyguard contribution.");
            Assertions.True(attributedSourceCount == 1 &&
                attributedArmorClass == 15,
                "Duplicate AC callback changed either the AC total or source count.");
            Assertions.Equal(2, frame.ArmorClassBonus,
                "Frame Bodyguard contribution changed.");
            Assertions.True(frame.TryResolveAttack(false),
                "Attack result could not be recorded after preauthorization.");
            Assertions.True(!frame.TryResolveAttack(true),
                "Duplicate attack-resolution callback changed the result.");
            frame.Complete();
            Assertions.Equal(BodyguardAttackStage.Completed, frame.Stage,
                "Completed frame did not terminate.");

            var overwhelmingHit = new BodyguardAttackFrame("attack-2", "enemy", "ally");
            overwhelmingHit.TryRecordAttempt(new BodyguardAidResult("protector", 1, 99));
            overwhelmingHit.FinishBodyguard();
            overwhelmingHit.TryResolveAttack(true);
            Assertions.Equal(1, overwhelmingHit.Attempts.Count,
                "Bodyguard was not spent when its bonus could not prevent a hit.");
            var alreadyMiss = new BodyguardAttackFrame("attack-3", "enemy", "ally");
            alreadyMiss.TryRecordAttempt(new BodyguardAidResult("protector", 10, 0));
            alreadyMiss.FinishBodyguard();
            alreadyMiss.TryResolveAttack(false);
            Assertions.Equal(1, alreadyMiss.Attempts.Count,
                "Bodyguard was not spent when the attack already missed.");
        }

        internal static void AttackFramesRemainNestedAndFaultSafe()
        {
            var parent = new BodyguardAttackFrame("parent", "enemy", "ally");
            var synthetic = new BodyguardAttackFrame("synthetic", "protector", "enemy");
            parent.TryRecordAttempt(new BodyguardAidResult("p", 10, 0));
            synthetic.TryRecordAttempt(new BodyguardAidResult("q", 1, 0));
            Assertions.Equal(2, parent.ArmorClassBonus,
                "Nested synthetic frame corrupted its parent.");
            Assertions.Equal(0, synthetic.ArmorClassBonus,
                "Nested frame reused its parent's AC contribution.");
            parent.FinishBodyguard();
            parent.TryResolveAttack(true);
            Assertions.True(parent.TryIntercept("p"),
                "Successful parent Bodyguard could not intercept.");
            parent.Fault();
            Assertions.Equal("ally", parent.FinalTargetId,
                "Fault cleanup did not restore the original target.");
            Assertions.True(parent.InterceptorId == null,
                "Fault cleanup retained an interceptor.");

            foreach (AidAnotherGrantResolution grant in new[]
            {
                Grant(false, false, 0), Grant(true, false, 0),
                Grant(false, true, 0), Grant(true, false, 2)
            })
            {
                var interception = new BodyguardAttackFrame(
                    "intercept-" + grant.FinalGrant, "enemy", "ally");
                interception.TryRecordAttempt(new BodyguardAidResult(
                    "protector", 10, 0, grant));
                interception.FinishBodyguard();
                interception.TryResolveAttack(true);
                Assertions.True(interception.TryIntercept("protector") &&
                    interception.ArmorClassBonus == grant.FinalGrant,
                    "In Harm's Way changed for Bodyguard grant +" +
                    grant.FinalGrant + ".");
            }
        }

        internal static void InterceptorEligibilityGatesAreExact()
        {
            BodyguardInterceptorCandidate valid = Candidate("p", 0);
            Assertions.Equal(1, BodyguardInterceptionPolicy.OrderEligible(true, true,
                false, new[] { valid }).Length,
                "One eligible interceptor was not selected.");
            Assertions.Equal(0, BodyguardInterceptionPolicy.OrderEligible(false, true,
                false, new[] { valid }).Length, "Module OFF intercepted.");
            Assertions.Equal(0, BodyguardInterceptionPolicy.OrderEligible(true, false,
                false, new[] { valid }).Length, "A missed attack intercepted.");
            Assertions.Equal(0, BodyguardInterceptionPolicy.OrderEligible(true, true,
                true, new[] { valid }).Length, "An already-intercepted attack chained.");
            var gates = new[]
            {
                new BodyguardInterceptorCandidate("p", 0, false, true, true, true, true),
                new BodyguardInterceptorCandidate("p", 0, true, false, true, true, true),
                new BodyguardInterceptorCandidate("p", 0, true, true, false, true, true),
                new BodyguardInterceptorCandidate("p", 0, true, true, true, false, true),
                new BodyguardInterceptorCandidate("p", 0, true, true, true, true, false)
            };
            foreach (BodyguardInterceptorCandidate candidate in gates)
                Assertions.Equal(0, BodyguardInterceptionPolicy.OrderEligible(true,
                    true, false, new[] { candidate }).Length,
                "An In Harm's Way eligibility gate was bypassed.");
        }

        internal static void InterceptorGateDiagnosticsAreExact()
        {
            InHarmsWayCandidateGateInput valid = ValidInterceptionGate();
            InHarmsWayCandidateGateDecision eligible =
                InHarmsWayCandidateGate.Evaluate(valid);
            Assertions.True(eligible.Eligible && eligible.Reason == "eligible",
                "A fully eligible In Harm's Way candidate was rejected.");

            InHarmsWayCandidateGateInput humanOffTurn =
                ValidInterceptionGate();
            humanOffTurn.HasSwiftAction = false;
            humanOffTurn.SwiftCooldown = 1.5f;
            InHarmsWayCandidateGateDecision humanOffTurnDecision =
                InHarmsWayCandidateGate.Evaluate(humanOffTurn);
            Assertions.True(humanOffTurnDecision.Eligible,
                "The human 0.0.94 off-turn state was rejected from native " +
                "turn-end cooldown bookkeeping rather than a spent " +
                "immediate action.");

            InHarmsWayCandidateGateInput missingFeat =
                ValidInterceptionGate();
            missingFeat.HasInHarmsWayFeat = false;
            AssertGate(missingFeat, "missing-in-harms-way-feat");

            InHarmsWayCandidateGateInput markerMissing =
                ValidInterceptionGate();
            markerMissing.InHarmsWayMarkerPresent = false;
            AssertGate(markerMissing, "activatable-marker-divergence");

            InHarmsWayCandidateGateInput markerWithoutMode =
                ValidInterceptionGate();
            markerWithoutMode.InHarmsWayActivatableIsOn = false;
            AssertGate(markerWithoutMode, "activatable-marker-divergence");

            InHarmsWayCandidateGateInput modeOff = ValidInterceptionGate();
            modeOff.InHarmsWayActivatableIsOn = false;
            modeOff.InHarmsWayMarkerPresent = false;
            AssertGate(modeOff, "in-harms-way-mode-off");

            InHarmsWayCandidateGateInput unknownMarker =
                ValidInterceptionGate();
            unknownMarker.InHarmsWayActivatableIsOn = null;
            unknownMarker.InHarmsWayMarkerPresent = false;
            AssertGate(unknownMarker, "marker-missing");

            InHarmsWayCandidateGateInput unable = ValidInterceptionGate();
            unable.CanAct = false;
            AssertGate(unable, "protector-unable-to-act");

            InHarmsWayCandidateGateInput cooldown = ValidInterceptionGate();
            cooldown.SwiftCooldown = 0.25f;
            cooldown.HasSwiftAction = false;
            cooldown.ImmediateActionAvailable = false;
            cooldown.ImmediateActionReason = "swift-cooldown-active";
            AssertGate(cooldown, "swift-cooldown-active");

            InHarmsWayCandidateGateInput noSwift = ValidInterceptionGate();
            noSwift.HasSwiftAction = false;
            noSwift.ImmediateActionAvailable = false;
            noSwift.ImmediateActionReason =
                "swift-action-spent-this-turn";
            AssertGate(noSwift, "swift-action-spent-this-turn");

            InHarmsWayCandidateGateInput flatFooted =
                ValidInterceptionGate();
            flatFooted.ImmediateActionAvailable = false;
            flatFooted.ImmediateActionReason = "protector-flat-footed";
            AssertGate(flatFooted, "protector-flat-footed");

            InHarmsWayCandidateGateInput debt = ValidInterceptionGate();
            debt.ImmediateActionAvailable = false;
            debt.ImmediateActionReason =
                "immediate-debt-pending-next-turn";
            AssertGate(debt, "immediate-debt-pending-next-turn");

            InHarmsWayCandidateGateInput intercepted =
                ValidInterceptionGate();
            intercepted.AlreadyIntercepted = true;
            AssertGate(intercepted, "already-intercepted");

            InHarmsWayCandidateGateInput unavailable =
                ValidInterceptionGate();
            unavailable.DeliveryContractAvailable = false;
            AssertGate(unavailable, "delivery-contract-unavailable");
        }

        internal static void InterceptorOrderingIsStable()
        {
            BodyguardInterceptorCandidate partySecond = Candidate("a", 1);
            BodyguardInterceptorCandidate partyFirstZ = Candidate("z", 0);
            BodyguardInterceptorCandidate partyFirstA = Candidate("a", 0);
            BodyguardInterceptorCandidate[] ordered =
                BodyguardInterceptionPolicy.OrderEligible(true, true, false,
                    new[] { partySecond, partyFirstZ, partyFirstA });
            Assertions.True(ordered.SequenceEqual(new[] { partyFirstA,
                partyFirstZ, partySecond }),
                "Party order and persistent identity arbitration changed.");
            BodyguardInterceptorCandidate[] reversed =
                BodyguardInterceptionPolicy.OrderEligible(true, true, false,
                    new[] { partyFirstA, partyFirstZ, partySecond }.Reverse());
            Assertions.True(ordered.SequenceEqual(reversed),
                "Candidate enumeration order changed interceptor arbitration.");
        }

        private static BodyguardEligibilityRequest ValidEligibility()
        {
            return new BodyguardEligibilityRequest
            {
                ModuleEnabled = true,
                HostileAttackRoll = true,
                TargetIsAlly = true,
                AttackerIsHostile = true,
                HasBodyguard = true,
                BodyguardModeActive = true,
                Alive = true,
                Conscious = true,
                AbleToAct = true,
                NativeAooAllowed = true,
                AooRemaining = 1,
                ProtectorTargetEdgeDistanceFeet = 5d,
                AdjacencyFeet = 5d,
                DistanceToleranceFeet = 0.001d,
                ThreatensAttacker = true
            };
        }

        private static BodyguardInterceptorCandidate Candidate(string id, int order)
        { return new BodyguardInterceptorCandidate(id, order, true, true, true,
            true, true); }

        private static InHarmsWayCandidateGateInput ValidInterceptionGate()
        {
            return new InHarmsWayCandidateGateInput
            {
                PersistentId = "protector",
                PartyOrder = 0,
                ModuleEnabled = true,
                AttackHit = true,
                BodyguardAttempted = true,
                BodyguardSucceeded = true,
                BodyguardContribution = 4,
                HasBodyguardFeat = true,
                HasInHarmsWayFeat = true,
                HasBodyguardActivatable = true,
                HasInHarmsWayActivatable = true,
                BodyguardActivatableIsOn = true,
                InHarmsWayActivatableIsOn = true,
                BodyguardMarkerPresent = true,
                InHarmsWayMarkerPresent = true,
                Alive = true,
                Conscious = true,
                CanAct = true,
                HasSwiftAction = true,
                SwiftCooldown = 0f,
                ImmediateActionAvailable = true,
                ImmediateActionReason = "available",
                DeliveryContractAvailable = true
            };
        }

        private static void AssertGate(InHarmsWayCandidateGateInput input,
            string expected)
        {
            InHarmsWayCandidateGateDecision decision =
                InHarmsWayCandidateGate.Evaluate(input);
            Assertions.True(!decision.Eligible && decision.Reason == expected,
                "Expected In Harm's Way rejection '" + expected +
                "' but observed '" + decision.Reason + "'.");
        }

        private static AidAnotherGrantResolution Grant(bool combat,
            bool halfling, int unrelated)
        {
            return AidAnotherGrantResolver.Resolve(new AidAnotherGrantRequest
            {
                BaseGrant = AidAnotherGrantResolver.NormalBaseGrant,
                CombatHelpfulOwned = combat,
                HalflingHelpfulOwned = halfling,
                NonHelpfulIncrement = unrelated,
                SourceMode = AidAnotherGrantSourceMode.CotwCanonical
            });
        }
    }
}
