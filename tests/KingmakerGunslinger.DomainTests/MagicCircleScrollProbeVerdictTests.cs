using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    // The scroll probe's own acceptance rules for refusals and for the belt controls (tools/LoaderCompatHarness/
    // ScrollProbeVerdicts.cs): a control that was never observed must not count as an observed refusal or route.
    internal static class MagicCircleScrollProbeVerdictTests
    {
        internal static void InventoryRefusalNeedsAnOpenedMenu()
        {
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, false, false, false, 0, 0, true)),
                "An opened menu without Use, no click, no cast and nothing spent is a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, false, false, false, false, 0, 0, true)),
                "A menu that did not open is not a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, true, true, false, 0, 0, true)),
                "An enabled Use is not a refusal.");
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, true, false, false, 0, 0, true)),
                "A shown but disabled Use is a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, false, false, true, 0, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, false, false, false, 1, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, false, false, false, 0, 1, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, true, true, false, false, false, 0, 0, false)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, false, true, true, false, false, false, 0, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(true, true, false, true, false, false, false, 0, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.InventoryRefusal(false, true, true, true, false, false, false, 0, 0, true)),
                "A click, a cast rule, a circle, a spent scroll, another inventory character, another tooltip or a missing slot each defeat it.");
        }

        internal static void SecondCopyNeedsAnOpenedMenu()
        {
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, true, true, false)),
                "The second scroll's own opened menu without a copy button passes.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, false, true, false)), "A second menu that did not open does not pass.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, true, true, true)), "An offered second copy does not pass.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(false, true, true, true, false)),
                "A second slot that was not found again after the first copy does not pass.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, false, true, true, false)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, true, false, false)),
                "A widget bound to another item when it is clicked, or rebound before its menu is read, does not pass even though its menu shows no copy.");
        }

        internal static void CommandWitnessPreservesTheQueue()
        {
            string[] active = { "-", "c1:UnitAttack", "-", "-" }, queue = { "c2:UnitUseAbility" }, none = new string[0];
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, active, new[] { "c2:UnitUseAbility", "w1:UnitMoveTo" }, new[] { "w1:UnitMoveTo" })),
                "An appended queue entry behind the existing queued action, with the active slots untouched, passes (the movement slot is free).");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, new[] { "-", "c1:UnitAttack", "-", "w1:UnitMoveTo" }, none, new[] { "w1:UnitMoveTo" })),
                "A witness that ran at once in the free movement slot and cleared the existing queue fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, active, new[] { "w1:UnitMoveTo" }, new[] { "w1:UnitMoveTo" })),
                "A lost queued action fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, active, new[] { "w1:UnitMoveTo", "c2:UnitUseAbility" }, new[] { "w1:UnitMoveTo" })),
                "A changed queue order fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, new[] { "-", "-", "-", "-" }, queue, none)),
                "An interrupted active command fails.");
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, active, queue, none)), "Unchanged commands pass.");
        }

        internal static void WitnessesEndBeforeTimeResumes()
        {
            // The actor already has a queued move of its own to another place, and a free movement slot.
            string[] active = { "-", "-", "-", "-" }, queue = { "c2:UnitMoveTo@(5.0,0.0,3.0)" };
            string[] witnesses = { "c8:UnitMoveTo@(1.0,0.0,1.0)", "c9:UnitMoveTo@(1.0,0.0,1.0)" };
            string[] queued = { "c2:UnitMoveTo@(5.0,0.0,3.0)", "c8:UnitMoveTo@(1.0,0.0,1.0)", "c9:UnitMoveTo@(1.0,0.0,1.0)" };
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.CommandsPreserved(active, queue, active, queued, witnesses)),
                "Both witnesses queue behind the actor's own move.");
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, queue, witnesses)),
                "With both witnesses withdrawn the actor's own move to its own destination is all that remains.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, queued, witnesses)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, new[] { queue[0], witnesses[1] }, witnesses)),
                "A witness still queued when time resumes would move the actor back after its own move: it fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, new[] { "-", "-", "-", witnesses[0] }, queue, witnesses)),
                "A witness in an active slot fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, new string[0], witnesses)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, new[] { "c2:UnitMoveTo@(1.0,0.0,1.0)" }, witnesses)),
                "Losing the actor's own move, or changing its destination, fails.");
        }

        internal static void ActorsOwnMoveMayRunAfterWithdrawal()
        {
            // The actor has a queued move of its own to another place, and a free movement slot (slot 3).
            string[] active = { "-", "-", "-", "-" }, queue = { "c2:UnitMoveTo@(5.0,0.0,3.0)" }, empty = new string[0];
            string[] witnesses = { "c8:UnitMoveTo@(1.0,0.0,1.0)", "c9:UnitMoveTo@(1.0,0.0,1.0)" };
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, active, queue, witnesses)),
                "At the paused withdrawal the actor's own move is still queued with its own destination.");
            // Time resumes: the engine promotes the actor's own move into the free movement slot.
            string[] moving = { "-", "-", "-", "c2:UnitMoveTo@(5.0,0.0,3.0)" };
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesNeverRan(moving, empty, witnesses, false)),
                "The actor's own move becoming active after time resumes passes.");
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesNeverRan(active, empty, witnesses, false)),
                "The actor's own move having completed after time resumes passes.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesWithdrawn(active, queue, moving, empty, witnesses)),
                "The exact comparison with intake, which belongs to the paused boundary, would reject that legitimate movement.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesNeverRan(moving, new[] { witnesses[1] }, witnesses, false)),
                "A witness left queued after time resumes fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesNeverRan(new[] { "-", "-", "-", witnesses[0] }, empty, witnesses, false)),
                "A witness in the movement slot fails.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.WitnessesNeverRan(active, empty, witnesses, true)),
                "A witness that started fails even when it is no longer held.");
        }

        internal static void InterruptedReleaseJudgesActorsFirstSeenBeforeTheClick()
        {
            string[] probe = { "reader" }, control = { "bp-control" };
            // The ally entered the scene after the run's intake; the snapshot before the control click is its only baseline.
            System.Collections.Generic.List<string> judged = ScrollProbeVerdicts.ActorsJudgedAtRelease(new[] { "main", "npc" }, new[] { "main", "npc", "late-ally", "reader" });
            Assertions.True(judged.Count == 4 && judged.Contains("late-ally"), "Release selects the actors of intake and of the pending control's snapshot, each once.");
            Assertions.True(ScrollProbeVerdicts.ActorsJudgedAtRelease(new[] { "main", "npc" }, null).Count == 2, "With no control pending the intake actors are selected.");
            var original = new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "late-ally", 9000);
            var other = new ScrollProbeVerdicts.BuffObservation("i2", "bp-other", "late-ally", 5000);
            var replacement = new ScrollProbeVerdicts.BuffObservation("i3", "bp-control", "reader", 9000);
            var extended = new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "late-ally", 12000);
            System.Func<ScrollProbeVerdicts.BuffObservation[], ScrollProbeVerdicts.BuffObservation[], int> faults = (beforeCleanup, afterCleanup) =>
                ScrollProbeVerdicts.ReleaseIsolationFaults(new[]
                {
                    new ScrollProbeVerdicts.ReleaseActor
                    {
                        Name = "late-ally", Survives = true, AtIntake = null, BeforePendingControl = new[] { original, other }, BeforeCleanup = beforeCleanup,
                        AfterCleanup = afterCleanup
                    },
                    // The reader is in the snapshot too; it is the probe's own and gone after cleanup.
                    new ScrollProbeVerdicts.ReleaseActor { Name = "reader", Survives = false, BeforePendingControl = new ScrollProbeVerdicts.BuffObservation[0] }
                }, probe, control).Count;
            Assertions.True(faults(new[] { other, replacement }, new[] { other }) != 0,
                "A same-blueprint replacement on the late ally fails isolation although cleanup removed the replacement.");
            Assertions.True(faults(new[] { extended, other }, new[] { extended, other }) != 0, "An in-place extension of the late ally's effect fails isolation.");
            Assertions.True(faults(new[] { original, other }, new[] { original, other }) == 0, "An untouched late ally passes.");
            Assertions.True(faults(null, new[] { original, other }) != 0 && faults(new[] { original, other }, null) != 0,
                "A surviving actor with a baseline that was not read before or after cleanup is a fault, not a skipped actor.");
            Assertions.True(ScrollProbeVerdicts.ReleaseIsolationFaults(new[]
            {
                new ScrollProbeVerdicts.ReleaseActor { Name = "bystander", Survives = true, BeforeCleanup = new[] { replacement }, AfterCleanup = new[] { replacement } }
            }, probe, control).Count == 0, "An actor with no baseline at all is not judged.");
            // An intake actor in the same release is judged against both of its baselines.
            Assertions.True(ScrollProbeVerdicts.ReleaseIsolationFaults(new[]
            {
                new ScrollProbeVerdicts.ReleaseActor
                {
                    Name = "main", Survives = true, AtIntake = new[] { original, other }, BeforePendingControl = new[] { original, other },
                    BeforeCleanup = new[] { other, replacement }, AfterCleanup = new[] { other }
                }
            }, probe, control).Count == 2, "An intake actor's lost effect is reported against intake and against the pending control's snapshot.");
        }

        internal static void InterruptedReleaseKeepsCasterOwnership()
        {
            string[] probe = { "reader", "fighter" }, control = { "bp-control", "bp-recipient" };
            // An earlier probe cast left a circle recipient on the ally; the ally's own effects were none at intake.
            var probeOwned = new ScrollProbeVerdicts.BuffObservation("i1", "bp-recipient", "fighter", 30000);
            var allyOwned = new ScrollProbeVerdicts.BuffObservation("i2", "bp-recipient", "ally-caster", 9000);
            var none = new ScrollProbeVerdicts.BuffObservation[0];
            System.Func<ScrollProbeVerdicts.BuffObservation[], ScrollProbeVerdicts.BuffObservation[], ScrollProbeVerdicts.BuffObservation[], ScrollProbeVerdicts.BuffObservation[], int> faults =
                (intake, beforeClick, beforeCleanup, afterCleanup) => ScrollProbeVerdicts.ReleaseIsolationFaults(new[]
                {
                    new ScrollProbeVerdicts.ReleaseActor
                    {
                        Name = "ally", Survives = true, AtIntake = intake, BeforePendingControl = beforeClick, BeforeCleanup = beforeCleanup, AfterCleanup = afterCleanup
                    }
                }, probe, control).Count;
            Assertions.True(faults(none, new[] { probeOwned }, new[] { probeOwned }, none) == 0,
                "An empty intake, a probe-owned recipient before the click and before cleanup, and an empty final state: the actor is restored.");
            Assertions.True(faults(null, new[] { probeOwned }, new[] { probeOwned }, none) == 0, "The same holds for an ally first seen before the click.");
            Assertions.True(faults(new[] { allyOwned }, new[] { allyOwned, probeOwned }, new[] { allyOwned, probeOwned }, new[] { allyOwned }) == 0,
                "Removing the probe's recipient while the ally's own effect of the same blueprint stays passes.");
            Assertions.True(faults(new[] { allyOwned }, new[] { allyOwned, probeOwned }, new[] { probeOwned }, none) != 0 &&
                faults(null, new[] { allyOwned, probeOwned }, new[] { probeOwned }, none) != 0,
                "Losing the ally-owned original of the same blueprint fails, against intake and against the snapshot alone.");
            Assertions.True(faults(null, new[] { allyOwned, probeOwned }, new[] { new ScrollProbeVerdicts.BuffObservation("i2", "bp-recipient", "ally-caster", 12000), probeOwned },
                new[] { new ScrollProbeVerdicts.BuffObservation("i2", "bp-recipient", "ally-caster", 12000) }) != 0, "Re-timing the ally-owned original fails.");
            Assertions.True(faults(none, new[] { probeOwned }, new[] { probeOwned }, new[] { probeOwned }) != 0,
                "A probe-owned effect left after cleanup fails, also when the snapshot before the click already held it.");
            ScrollProbeVerdicts.BuffChangeReport removed = ScrollProbeVerdicts.BuffChanges(new[] { probeOwned, allyOwned }, new[] { allyOwned }, probe, control);
            Assertions.True(removed.Attributable.Count == 1 && removed.Unrestorable.Count == 0 && removed.SceneOwn.Count == 0,
                "The loss of an earlier probe-owned instance is the probe's change and takes nothing of the actor's own.");
            ScrollProbeVerdicts.BuffChangeReport lost = ScrollProbeVerdicts.BuffChanges(new[] { probeOwned, allyOwned }, new[] { probeOwned }, probe, new string[0]);
            Assertions.True(lost.Unrestorable.Count == 1,
                "The ally-owned original of a blueprint the probe already owned an instance of is protected even when the blueprint was not announced.");
        }

        internal static void InterruptedControlCastStillFailsIsolation()
        {
            string[] probe = { "reader" }, control = { "bp-control" }, unannounced = new string[0];
            var original = new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "ally-caster", 9000);
            var other = new ScrollProbeVerdicts.BuffObservation("i2", "bp-other", "ally-caster", 5000);
            var replacement = new ScrollProbeVerdicts.BuffObservation("i3", "bp-control", "reader", 9000);
            // The step ends between the Use click and the cast's own check. Release reads the ally before cleanup (the
            // replacement is there) and after cleanup (the replacement has been removed; the original is simply gone).
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { other, replacement }, new[] { other }, probe, control).Count != 0,
                "A same-blueprint replacement fails isolation although cleanup removed the replacement.");
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { other, replacement }, new[] { other }, probe, unannounced).Count != 0,
                "It is found from the replacement seen before cleanup even if the blueprint had not been announced.");
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { other }, new[] { other }, probe, control).Count != 0,
                "An original of an announced blueprint that is gone fails isolation even with no replacement left to see.");
            var extended = new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "ally-caster", 12000);
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { extended, other }, new[] { extended, other }, probe, control).Count != 0,
                "An in-place extension of the original's deadline fails isolation.");
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { original, other, new ScrollProbeVerdicts.BuffObservation("i4", "bp-circle", "reader", 3000) },
                new[] { original, other }, probe, control).Count == 0, "A new buff of the probe that cleanup removed, with the earlier buffs untouched, restores isolation.");
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { original, other }, new[] { original, other }, new[] { original, other, new ScrollProbeVerdicts.BuffObservation("i4", "bp-circle", "reader", 3000) },
                probe, control).Count != 0, "A probe buff still present after cleanup fails isolation.");
            Assertions.True(ScrollProbeVerdicts.ReleaseBuffFaults(new[] { other }, new[] { other, new ScrollProbeVerdicts.BuffObservation("i5", "bp-fade", "self", 100) },
                new[] { other, new ScrollProbeVerdicts.BuffObservation("i5", "bp-fade", "self", 100) }, probe, control).Count == 0, "The scene's own new buff is no fault.");
        }

        internal static void ControlBuffComparisonIsByInstance()
        {
            string[] probe = { "reader" }, control = { "bp-control" };
            var original = new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "ally-caster", 9000);
            var other = new ScrollProbeVerdicts.BuffObservation("i2", "bp-other", "ally-caster", 5000);
            ScrollProbeVerdicts.BuffChangeReport same = ScrollProbeVerdicts.BuffChanges(new[] { original, other }, new[] { other, original }, probe, control);
            Assertions.True(same.Unchanged && same.Unrestorable.Count == 0, "The same instances with the same casters and expiries are unchanged, in any order.");
            ScrollProbeVerdicts.BuffChangeReport replaced = ScrollProbeVerdicts.BuffChanges(new[] { original, other },
                new[] { other, new ScrollProbeVerdicts.BuffObservation("i3", "bp-control", "reader", 9000) }, probe, control);
            Assertions.True(replaced.Attributable.Count == 2 && replaced.Unrestorable.Count == 1,
                "A reader-owned instance of the same blueprint in place of the original is the probe's change, and the original cannot be restored.");
            ScrollProbeVerdicts.BuffChangeReport replacedUnknown = ScrollProbeVerdicts.BuffChanges(new[] { original }, new[] { new ScrollProbeVerdicts.BuffObservation("i3", "bp-control", "reader", 9000) },
                probe, new string[0]);
            Assertions.True(replacedUnknown.Unrestorable.Count == 1, "The replacement is recognised from the probe caster's new instance even when the blueprint was not announced.");
            ScrollProbeVerdicts.BuffChangeReport extended = ScrollProbeVerdicts.BuffChanges(new[] { original, other },
                new[] { new ScrollProbeVerdicts.BuffObservation("i1", "bp-control", "ally-caster", 12000), other }, probe, control);
            Assertions.True(extended.Attributable.Count == 1 && extended.Unrestorable.Count == 1, "An extension of the original's deadline in place is the probe's change and cannot be restored.");
            ScrollProbeVerdicts.BuffChangeReport gained = ScrollProbeVerdicts.BuffChanges(new[] { other },
                new[] { other, new ScrollProbeVerdicts.BuffObservation("i4", "bp-control", "reader", 7000) }, probe, control);
            Assertions.True(gained.Attributable.Count == 1 && gained.Unrestorable.Count == 0 && !gained.Unchanged, "A new buff from the reader is the probe's and removable.");
            ScrollProbeVerdicts.BuffChangeReport scene = ScrollProbeVerdicts.BuffChanges(new[] { other },
                new[] { other, new ScrollProbeVerdicts.BuffObservation("i5", "bp-fade", "self", 100) }, probe, control);
            Assertions.True(scene.Attributable.Count == 0 && scene.SceneOwn.Count == 1 && !scene.Unchanged,
                "Another caster's new buff is the scene's own, yet the actor is not unchanged.");
        }

        internal static void BeltGroupOpensOnlyThroughAReachableHeader()
        {
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, true, true, true, true, true, true)),
                "A closed group opened by a click on its active, interactable header passes.");
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, true, false, false, false, false, true, true)),
                "A group that was already open needs no header click.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, false, false, false, false, true, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, true, false, true, true, true, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, true, true, false, true, true, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, true, true, true, false, true, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, false, true, true, true, true, false, true)),
                "A closed group with a missing, inactive or non-interactable header, an undelivered click, or a group that stayed closed fails, even if it is open afterwards by other means.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, true, true, false, false, false, false, true, false)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(false, true, true, false, false, false, false, true, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltGroup(true, false, true, false, false, false, false, true, true)),
                "A missing slot, another selected character or a group that is not shown fails.");
        }

        internal static void BeltRefusalNeedsADeliveredClickAndNoSelection()
        {
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, true, false, 0, 0, true)),
                "A shown, disabled slot whose delivered click selects nothing is a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, false, false, 0, 0, true)), "An undelivered click is not a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, true, true, 0, 0, true)), "Any ability selected after the click is not a refusal.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, true, true, false, 0, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(false, false, true, false, 0, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, true, false, 1, 0, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, true, false, 0, 1, true)) &&
                !ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.BeltRefusal(true, false, true, false, 0, 0, false)),
                "An enabled or missing slot, a cast rule, a circle or a spent scroll each defeat it.");
        }
    }
}
