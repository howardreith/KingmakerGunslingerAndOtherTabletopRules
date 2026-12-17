using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FirearmAttackOrderLedgerTests
    {
        private sealed class Fixture
        {
            internal readonly FirearmAttackOrderLedger Ledger = new FirearmAttackOrderLedger();
            internal readonly object Actor = new object(), Weapon = new object(), Target = new object();
            // The item's authoritative condition, moved only by production transitions.
            internal FirearmState State = FirearmState.CreateEmpty();
            internal FirearmAttackOrderLedger.Order Accept()
            {
                var order = Ledger.Propose(Actor, Weapon, Target);
                Assertions.True(Ledger.Accept(order, Ledger.Submit(Actor)), "Submitted order accepted.");
                return order;
            }
            internal void Misfire()
            {
                State = FirearmStateMachine.ApplyMisfireDamage(State);
                Ledger.Break(Actor, Weapon);
            }
            internal void QuickClear()
            {
                var decision = new QuickClearService().Evaluate(new QuickClearRequest(
                    QuickClearMode.Standard, true, State.Condition, true, 1));
                Assertions.True(decision.ShouldRepair, "Quick Clear accepts the misfire-Broken firearm.");
                State = FirearmStateMachine.Repair(State);
            }
        }
        internal static void DelayedFailureAfterTransfer()
        {
            foreach (bool sameOrder in new[] { true, false })
            {
                var f = new Fixture();
                f.Misfire();
                var l = f.Ledger;
                var previous = new object();
                var next = new object();
                var order = f.Accept();
                Assertions.True(l.Own(order, previous), "first command accepted");
                var successor = sameOrder ? order : f.Accept();
                long serial = sameOrder ? l.Submit(f.Actor) : l.Submission(f.Actor);
                Assertions.True(l.Own(successor, next), "successor retained");
                l.Interrupted(order, previous);
                l.Interrupted(order, previous);
                Assertions.True(l.MayResume(f.Actor, f.Weapon, successor.Epoch, serial, successor) &&
                    ReferenceEquals(successor.Owner, next), "predecessor cannot revoke successor");
                l.Interrupted(successor, next);
                Assertions.False(l.MayResume(f.Actor, f.Weapon, successor.Epoch, serial, successor),
                    "genuine interruption still cancels");
                Assertions.True(l.IsSuppressed(f.Actor, f.Weapon), "broken item suppressed again");
            }
        }

        internal static void DelayedAutomaticOpening()
        {
            var f = new Fixture();
            var ledger = f.Ledger;
            var serial = ledger.Submit(f.Actor);
            Assertions.True(ledger.MayResume(f.Actor, f.Weapon, 0, serial, null),
                "an immediate autonomous attack needs no player order");
            // A real Stop has no accepted owner to cancel. Neither Stop nor
            // an untracked move necessarily creates a new firearm submission.
            ledger.Cancel(ledger.Current(f.Actor));
            var owner = new object();
            var container = new object();
            Assertions.False(ledger.MayWaitForAllowance(null, owner, container, false),
                "an ownerless opening must not retain its target until the firing marker expires");
            var order = f.Accept();
            ledger.Own(order, owner, container);
            Assertions.True(ledger.MayWaitForAllowance(order, owner, container, false), "accepted real-time owner");
            Assertions.False(ledger.MayWaitForAllowance(order, owner, container, true), "no cross-turn retry");
            Assertions.False(ledger.MayWaitForAllowance(order, owner, new object(), false), "different container");
            ledger.Own(order, new object(), container);
            Assertions.False(ledger.MayWaitForAllowance(order, owner, container, false), "replaced command");
            ledger.Own(order, owner, container);
            ledger.Cancel(order);
            Assertions.False(ledger.MayWaitForAllowance(order, owner, container, false), "Stop");
        }

        internal static void ResumeConstruction()
        {
            var f = new Fixture();
            f.Misfire();
            var order = f.Accept();
            var owner = new object();
            var container = new object();
            var l = f.Ledger;
            long serial = l.Submission(f.Actor);
            l.Own(order, owner, container);
            Assertions.True(l.MayResume(f.Actor, f.Weapon, order.Epoch, serial, order), "accepted callback");
            foreach (bool alternative in new[] { true, false })
            {
                System.Func<EmptyFirearmCommandDisposition> decide = () => AutomaticAttackPolicy.Resolve(
                    EmptyFirearmCommandDisposition.Allow, l.IsSuppressed(f.Actor, f.Weapon) ||
                    l.RequiresOrder(f.Actor, f.Weapon), false, false, () => alternative,
                    l.ClaimContinuation(f.Actor, f.Weapon, f.Target));
                var expected = alternative ? EmptyFirearmCommandDisposition.UseOther :
                    EmptyFirearmCommandDisposition.RejectInterrupted;
                var result = l.Continue(order, f.Actor, f.Weapon, f.Target, order.Epoch, serial, owner, container, () =>
                {
                    Assertions.False(l.ClaimContinuation(f.Actor, f.Weapon, new object()), "wrong target");
                    Assertions.Equal(EmptyFirearmCommandDisposition.Allow, decide(), "accepted successor");
                    Assertions.Equal(expected, decide(), "single use");
                    return owner;
                });
                Assertions.True(result == owner && l.RequiresOrder(f.Actor, f.Weapon), "order requirement retained");
                Assertions.Equal(expected, decide(), "unbound work");
            }
            Assertions.Equal(EmptyFirearmCommandDisposition.RejectNoClassGrit,
                AutomaticAttackPolicy.Resolve(EmptyFirearmCommandDisposition.Allow, true, false,
                    true, () => true, true), "authorization never overrides restrictions or changes hands");
            Assertions.Equal(EmptyFirearmCommandDisposition.RejectWrecked,
                AutomaticAttackPolicy.Resolve(EmptyFirearmCommandDisposition.RejectWrecked, true, false,
                    false, () => true, true), "wrecked is final");
            System.Func<object> fail = () => { throw new System.ArgumentException(); };
            try { l.Continue(order, f.Actor, f.Weapon, f.Target, order.Epoch, serial, owner, container, fail); }
            catch (System.ArgumentException) { }
            Assertions.False(l.ClaimContinuation(f.Actor, f.Weapon, f.Target), "exception cleaned up");
            foreach (int change in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                order = f.Accept();
                l.Own(order, owner, container);
                serial = l.Submission(f.Actor);
                if (change == 0) l.Cancel(order);
                if (change == 1) f.Accept();
                if (change == 2) f.Misfire();
                if (change == 3) l.Submit(f.Actor);
                if (change == 4) l.Own(order, new object(), container);
                if (change == 5) l.Retarget(order, owner, f.Target, new object());
                var current = l.Current(f.Actor);
                Assertions.True(l.Continue(order, change == 6 ? new object() : f.Actor,
                    change == 7 ? new object() : f.Weapon, f.Target, order.Epoch, serial, owner,
                    change == 8 ? new object() : container, fail) == null, "stale factory never invoked");
                Assertions.True(l.Current(f.Actor) == current, "successor untouched");
            }
        }

        internal static void PenaltyClaim()
        {
            var both = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Secondary, PlannedAttackHand.Secondary };
            foreach (bool wrecked in new[] { false, true })
            {
                var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(both, new HandResources(0, !wrecked, false, false),
                    new HandResources(1, true, true, false), 1, false, default(OrdnanceBudget));
                Assertions.Equal(2, plan.AvailableCount, "both earned off-hand attacks");
                Assertions.True(plan.TwoWeaponPenalty, "retain scheduled off-hand penalty");
            }
        }

        internal static void GritOpening()
        {
            var hands = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Secondary };
            var zero = new HandResources(0, true, false, false);
            var potential = new HandResources(0, true, false, false, true, true);
            Assertions.False(zero.CanShoot(2, true), "live eligibility");
            var dead = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, potential, potential, 2, true, default(OrdnanceBudget));
            Assertions.Equal(0, dead.AvailableCount, "no opener at zero grit");
            Assertions.Equal(0, dead.SuppliesSpent, "no imaginary debits");
            foreach (bool lightning in new[] { true, false })
            {
                var held = new HandResources(0, true, false, false, !lightning, lightning);
                var now = new HandResources(0, true, !lightning, lightning);
                var loaded = new HandResources(1, true, false, false);
                var budget = new OrdnanceBudget(false, false, false, true, false,
                    KingmakerGunslinger.GunChemist.InfusionMode.FullAttack, 2);
                var later = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, loaded, held, 2, false, budget);
                Assertions.Equal(1, later.AvailableCount, "no guaranteed recovery");
                Assertions.Equal(PlannedShotSource.Contingent, later.Sources[1], "live recheck survives");
                Assertions.Equal(0, later.NewUses + later.SuppliesSpent, "no reservation");
                Assertions.True(later.OffHandAttackClaimed && !held.CanShoot(1, true) && now.CanShoot(1, true),
                    "only real regain or exemption enables a shot");
                var immediate = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, now, now, 2, true, budget);
                Assertions.Equal(lightning ? 1 : 2, immediate.AvailableCount, "Lightning once, free repeatable");
                var reversed = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, held, loaded, 2, false, budget);
                Assertions.Equal(1, reversed.Kept.Count, "no impossible opening placeholder");
                Assertions.Equal(1, reversed.Kept[0], "other item opens");
                Assertions.True(reversed.TwoWeaponPenalty, "off-hand only");
            }
            foreach (bool standard in new[] { false, true })
            foreach (bool full in new[] { false, true })
            {
                Assertions.Equal(standard, AutomaticAttackPolicy.CanFollowOpeningReload(true, false, true, standard, full), "free");
                Assertions.Equal(standard && full, AutomaticAttackPolicy.CanFollowOpeningReload(false, true, true, standard, full), "move");
            }
        }

        internal static void RefusalText()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var reason in new[] { EmptyFirearmCommandDisposition.RejectInterrupted,
                EmptyFirearmCommandDisposition.RejectWrecked, EmptyFirearmCommandDisposition.RejectUnloaded,
                EmptyFirearmCommandDisposition.RejectNoClassGrit })
            {
                string label = AutomaticAttackPolicy.Refusal(reason);
                Assertions.True(!string.IsNullOrEmpty(label) && !label.Contains("Reject") &&
                    seen.Add(label), "specific player-facing reason");
            }
            Assertions.False(AutomaticAttackPolicy.ReportsChange(true, true, true), "idle");
            Assertions.True(AutomaticAttackPolicy.ReportsChange(true, false, true), "new refusal");
        }

        internal static void PlanReceipt()
        {
            var hands = new[] { PlannedAttackHand.Primary, PlannedAttackHand.Secondary, PlannedAttackHand.Primary };
            var p = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, new HandResources(0, true, true, false),
                new HandResources(1, true, true, false), 1, false, default(OrdnanceBudget));
            Assertions.Equal(2, p.AvailableCount, "two guaranteed");
            Assertions.Equal(3, p.Kept.Count, "spare may be conserved");
            Assertions.Equal(2, p.Kept[2], "original index");
            Assertions.Equal(PlannedShotSource.Contingent, p.Sources[2], "no third promise");
            Assertions.Equal(1, p.SuppliesSpent, "one spare");
        }

        internal static void ProposalIsNotAcceptance()
        {
            var f = new Fixture();
            f.Ledger.Break(f.Actor, f.Weapon);
            var proposal = f.Ledger.Propose(f.Actor, f.Weapon, f.Target);
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon), "Construction retains suppression.");
            Assertions.False(f.Ledger.Accept(proposal, 0), "An unsubmitted command cannot accept.");
            f.Ledger.Cancel(proposal);
            Assertions.False(f.Ledger.Accept(proposal, f.Ledger.Submit(f.Actor)), "A faulted/rejected proposal cannot accept later.");
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon), "No readiness query releases the old order.");
        }
        internal static void AcceptedReloadSurvivesTimeNotAnotherOrder()
        {
            var f = new Fixture();
            f.Ledger.Break(f.Actor, f.Weapon);
            var order = f.Accept();
            long submitted = f.Ledger.Submission(f.Actor);
            for (int laterFrame = 0; laterFrame < 120; laterFrame++)
                Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submitted, order),
                    "A pending accepted reload has no frame or pause expiry.");
            f.Ledger.Submit(f.Actor);
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submitted, order),
                "A later command invalidates the captured callback.");
        }
        internal static void LaterDegradationCancelsAcceptedSequence()
        {
            var f = new Fixture();
            var first = f.Accept();
            f.Ledger.Break(f.Actor, f.Weapon);
            Assertions.False(f.Ledger.IsCurrent(first), "The first break cancels the old accepted order.");
            var second = f.Accept();
            long submitted = f.Ledger.Submission(f.Actor);
            Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submitted, second), "The new Broken order can resume.");
            f.Ledger.Break(f.Actor, f.Weapon);
            Assertions.False(f.Ledger.IsCurrent(second), "The next degradation cancels the new sequence too.");
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submitted, second), "No post-wreck callback survives.");
            Assertions.Equal(2, f.Ledger.Epoch(f.Actor, f.Weapon), "Each committed degradation advances once.");
        }
        internal static void ActorAndItemIsolation()
        {
            var f = new Fixture();
            var otherActor = new object(); var otherWeapon = new object();
            f.Ledger.Break(f.Actor, f.Weapon);
            var other = f.Ledger.Propose(otherActor, f.Weapon, f.Target);
            Assertions.True(f.Ledger.Accept(other, f.Ledger.Submit(otherActor)), "Other actor can issue its own order.");
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon), "Another character cannot release suppression.");
            Assertions.False(f.Ledger.IsSuppressed(f.Actor, otherWeapon), "A different item is not marked broken.");
            Assertions.Equal(0, f.Ledger.Epoch(otherActor, f.Weapon), "Ownership isolates epochs too.");
        }
        internal static void SupersededOrdersCannotResume()
        {
            var f = new Fixture(); f.Ledger.Break(f.Actor, f.Weapon);
            var old = f.Accept();
            var target = new object();
            var fresh = f.Ledger.Propose(f.Actor, f.Weapon, target);
            long submitted = f.Ledger.Submit(f.Actor);
            Assertions.True(f.Ledger.Accept(fresh, submitted), "A deliberate different-target order is accepted.");
            Assertions.False(f.Ledger.IsCurrent(old), "Old same-epoch authority is revoked, not shared.");
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submitted, old), "Even a matching epoch/submission cannot revive the old order.");
            Assertions.True(f.Ledger.IsCurrent(fresh), "The exact new target retains its order.");
            f.Ledger.Cancel(old);
            Assertions.True(f.Ledger.IsCurrent(fresh), "A stale cancellation cannot cancel a newer order.");
            f.Ledger.Cancel(fresh);
            Assertions.False(f.Ledger.IsCurrent(fresh), "Fault cleanup revokes the exact accepted invocation.");
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon), "A fault cannot leave reattack authority alive.");
            var repeat = f.Accept();
            Assertions.True(f.Ledger.IsCurrent(repeat), "A later real submission can explicitly select the same enemy again.");
            f.Ledger.Cancel(fresh);
            Assertions.True(f.Ledger.IsCurrent(repeat), "Late fault cleanup cannot revoke a newer accepted order.");
        }
        internal static void OwnershipRequiresAcceptedCurrentOrder()
        {
            var f = new Fixture();
            var proposal = f.Ledger.Propose(f.Actor, f.Weapon, f.Target);
            Assertions.False(f.Ledger.Own(proposal, new object()), "Construction cannot take ownership.");
            var order = f.Accept(); var command = new object();
            Assertions.True(f.Ledger.Own(order, command), "Accepted native command owns its order.");
            Assertions.True(ReferenceEquals(command, order.Owner), "Ownership uses exact command identity.");
            var next = f.Accept();
            Assertions.False(f.Ledger.Own(order, new object()), "A superseded order cannot take ownership back.");
            Assertions.True(f.Ledger.IsCurrent(next), "Stale ownership cannot affect the newer order.");
        }
        internal static void OwnershipDoesNotAdvanceSubmission()
        {
            var f = new Fixture(); f.Ledger.Break(f.Actor, f.Weapon);
            var order = f.Accept(); long submission = f.Ledger.Submission(f.Actor);
            Assertions.True(f.Ledger.Own(order, new object()), "Record the retained native reload.");
            Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submission, order),
                "Recording ownership does not expire its pending continuation.");
            f.Ledger.Break(f.Actor, f.Weapon);
            Assertions.False(f.Ledger.Own(order, new object()), "Later degradation still revokes ownership.");
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 1, submission, order),
                "No owner record can restore a degraded sequence.");
        }
        internal static void RetargetRequiresCurrentCommandOwnership()
        {
            var f = new Fixture(); var order = f.Accept(); var owner = new object(); var target = new object();
            Assertions.False(f.Ledger.Retarget(order, owner, f.Target, target), "No owner was retained.");
            f.Ledger.Own(order, owner);
            Assertions.False(f.Ledger.Retarget(order, new object(), f.Target, target), "A foreign command cannot retarget.");
            Assertions.False(f.Ledger.Retarget(order, owner, new object(), target), "The old target must be the current target.");
            long submission = f.Ledger.Submission(f.Actor);
            Assertions.True(f.Ledger.Retarget(order, owner, f.Target, target), "The retained native sequence can resolve its next target.");
            Assertions.True(ReferenceEquals(order.Target, target) && ReferenceEquals(order.Owner, owner), "The same owner survives.");
            Assertions.Equal(submission, f.Ledger.Submission(f.Actor), "Retargeting is not a new submitted command.");
        }
        internal static void RetargetCannotReviveDegradedOrSupersededOrders()
        {
            var f = new Fixture(); var order = f.Accept(); var owner = new object();
            f.Ledger.Own(order, owner); f.Ledger.Break(f.Actor, f.Weapon);
            Assertions.False(f.Ledger.Retarget(order, owner, f.Target, new object()), "Native target search cannot undo a committed break.");
            var next = f.Accept(); f.Ledger.Own(next, new object());
            Assertions.False(f.Ledger.Retarget(order, owner, f.Target, new object()), "Stale target search cannot borrow a fresh order.");
            Assertions.True(f.Ledger.IsCurrent(next), "Fresh explicit order is unaffected by stale work.");
        }
        // A. Never-broken Normal firearm.
        internal static void NormalFirearmCompletesWithoutSuppression()
        {
            var f = new Fixture(); var order = f.Accept(); f.Ledger.Own(order, new object());
            Assertions.False(f.Ledger.Complete(order, true, true, f.State.Condition),
                "A surviving native command still carries the order through native retargeting.");
            Assertions.False(f.Ledger.Complete(order, false, false, f.State.Condition),
                "A finished sequence whose target lives keeps its order.");
            Assertions.True(f.Ledger.IsCurrent(order), "Neither live case ends the order.");
            Assertions.True(f.Ledger.Complete(order, false, true, f.State.Condition),
                "A finished order whose target is dead completes.");
            Assertions.True(f.Ledger.Current(f.Actor) == null && !f.Ledger.IsSuppressed(f.Actor, f.Weapon) &&
                !f.Ledger.RequiresOrder(f.Actor, f.Weapon), "Completion never enables suppression.");
            Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 0, f.Ledger.Submission(f.Actor), null),
                "Native automatic work continues as with an ordinary weapon.");
            Assertions.False(f.Ledger.Complete(order, false, true, f.State.Condition), "Completion is not repeated.");
            Assertions.True(f.Ledger.IsCurrent(f.Accept()), "A later explicit order is accepted normally.");
        }
        // B. Currently Broken firearm.
        internal static void BrokenFirearmKeepsExplicitOrder()
        {
            var f = new Fixture(); f.Misfire();
            var order = f.Accept(); f.Ledger.Own(order, new object());
            Assertions.Equal(FirearmCondition.Broken, f.State.Condition, "The item is currently Broken.");
            Assertions.False(f.Ledger.Complete(order, false, true, f.State.Condition),
                "Automatic work cannot end the explicit Broken reattack order.");
            Assertions.False(f.Ledger.Complete(order, false, true, FirearmCondition.Wrecked) ||
                f.Ledger.Complete(order, false, true, FirearmCondition.Unknown),
                "Neither a Wrecked nor an unresolved firearm completes.");
            Assertions.True(f.Ledger.IsCurrent(order) && !f.Ledger.IsSuppressed(f.Actor, f.Weapon) &&
                f.Ledger.RequiresOrder(f.Actor, f.Weapon), "The accepted Broken order is unchanged.");
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 1, f.Ledger.Submission(f.Actor), null),
                "Unordered automatic work stays rejected.");
            f.Ledger.Cancel(order);
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon),
                "When the Broken order ends, a later explicit order is required again.");
            Assertions.True(f.Ledger.IsCurrent(f.Accept()) && !f.Ledger.IsSuppressed(f.Actor, f.Weapon),
                "That later explicit order is the release.");
        }
        // C. Broken, repaired to Normal, then a new order at the nonzero epoch.
        internal static void RepairedFirearmCompletesAtNonzeroEpoch()
        {
            var f = new Fixture(); var first = f.Accept(); f.Misfire(); f.QuickClear();
            Assertions.True(!f.Ledger.IsCurrent(first) && f.State.Condition == FirearmCondition.Normal &&
                f.Ledger.Epoch(f.Actor, f.Weapon) == 1, "Repaired to Normal; the generation is not reset.");
            // The item transition alone never touches the ledger; under POL-01
            // the committed-recovery release is a separate step, covered by
            // FirearmMisfireRecoveryTests. This case is the explicit-order path.
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon),
                "The item transition alone neither resurrects nor releases the cancelled order.");
            var order = f.Accept(); f.Ledger.Own(order, new object());
            Assertions.Equal(1, order.Epoch, "The new explicit order is accepted at the nonzero epoch.");
            Assertions.True(f.Ledger.Complete(order, false, true, f.State.Condition),
                "The repaired Normal firearm's finished order completes.");
            Assertions.True(f.Ledger.Current(f.Actor) == null && !f.Ledger.IsSuppressed(f.Actor, f.Weapon) &&
                !f.Ledger.RequiresOrder(f.Actor, f.Weapon) && f.Ledger.Epoch(f.Actor, f.Weapon) == 1,
                "Completion enables no suppression and keeps the epoch.");
            Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 1, f.Ledger.Submission(f.Actor), null),
                "Later native automatic work is permitted.");
            f.Ledger.Cancel(f.Accept());
            Assertions.False(f.Ledger.IsSuppressed(f.Actor, f.Weapon),
                "The completed firearm is ordinary again: ending a later order does not suppress it.");
            f.Misfire();
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon) && f.Ledger.RequiresOrder(f.Actor, f.Weapon) &&
                f.Ledger.Epoch(f.Actor, f.Weapon) == 2, "A further committed break restores the Broken-sequence rule.");
        }
        // D. Stale or superseded orders cannot complete a newer order.
        internal static void StaleOrdersCannotCompleteNewerOrder()
        {
            var f = new Fixture(); f.Misfire(); f.QuickClear();
            var old = f.Accept(); f.Ledger.Own(old, new object());
            var fresh = f.Accept(); f.Ledger.Own(fresh, new object());
            var proposal = f.Ledger.Propose(f.Actor, f.Weapon, f.Target);
            Assertions.False(f.Ledger.Complete(old, false, true, f.State.Condition) ||
                f.Ledger.Complete(proposal, false, true, f.State.Condition),
                "A superseded order or an unaccepted proposal has nothing to complete.");
            Assertions.True(f.Ledger.IsCurrent(fresh) && f.Ledger.RequiresOrder(f.Actor, f.Weapon),
                "Stale work cannot end the newer order or its explicit authority.");
        }
        // E. Work captured before a degradation stays invalid after it.
        internal static void PreDegradationCallbackStaysInvalid()
        {
            var f = new Fixture(); var order = f.Accept();
            long submitted = f.Ledger.Submission(f.Actor);
            Assertions.True(f.Ledger.MayResume(f.Actor, f.Weapon, 0, submitted, order), "Captured before the break.");
            f.Misfire(); f.QuickClear();
            var repaired = f.Accept(); f.Ledger.Own(repaired, new object());
            Assertions.True(f.Ledger.Complete(repaired, false, true, f.State.Condition), "Repaired order completes.");
            Assertions.False(f.Ledger.MayResume(f.Actor, f.Weapon, 0, submitted, order) ||
                f.Ledger.MayResume(f.Actor, f.Weapon, 0, f.Ledger.Submission(f.Actor), null),
                "Neither the captured order nor unordered epoch-0 work revives after the epoch advanced.");
            Assertions.False(BrokenSequenceInterruptionPolicy.MayResumeCapturedAttack(0,
                f.Ledger.Epoch(f.Actor, f.Weapon)), "The captured reload epoch no longer matches.");
        }
        internal static void DelayedAcceptanceFailsClosed()
        {
            var f = new Fixture();
            var old = f.Ledger.Propose(f.Actor, f.Weapon, f.Target);
            long submitted = f.Ledger.Submit(f.Actor);
            f.Ledger.Break(f.Actor, f.Weapon);
            Assertions.False(f.Ledger.Accept(old, submitted), "Degradation between construction and acceptance rejects the order.");
            var fresh = f.Ledger.Propose(f.Actor, f.Weapon, f.Target);
            submitted = f.Ledger.Submit(f.Actor);
            f.Ledger.Submit(f.Actor);
            Assertions.False(f.Ledger.Accept(fresh, submitted), "A reentrant newer submission wins.");
            Assertions.True(f.Ledger.IsSuppressed(f.Actor, f.Weapon), "Neither stale acceptance releases suppression.");
        }
    }
}
