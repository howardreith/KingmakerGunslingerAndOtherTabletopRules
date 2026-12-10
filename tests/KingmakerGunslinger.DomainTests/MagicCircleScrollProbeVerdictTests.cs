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
