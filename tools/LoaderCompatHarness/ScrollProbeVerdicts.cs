using System.Collections.Generic;

namespace KmgLoaderCompatHarness
{
    // What the scroll probe requires of its control observations before it accepts a refusal or a belt route. Nothing
    // here touches the game, so the rules can be exercised without it (tests: magic-circle.scroll-probe-* in the domain
    // suite). Each method returns named checks in order; a case holds only when every check is true.
    internal static class ScrollProbeVerdicts
    {
        private static KeyValuePair<string, bool> Check(string name, bool value)
        {
            return new KeyValuePair<string, bool>(name, value);
        }

        public static bool AllHold(IEnumerable<KeyValuePair<string, bool>> checks)
        {
            foreach (KeyValuePair<string, bool> check in checks)
                if (!check.Value) return false;
            return true;
        }

        /// <summary>
        /// An inventory refusal: the reader's own menu for that slot opened and showed no enabled Use, so nothing was
        /// clicked, cast or spent. A menu that did not open proves nothing about what it offers.
        /// </summary>
        public static List<KeyValuePair<string, bool>> InventoryRefusal(bool stashSlotShown, bool inventoryCharacterIsReader, bool tooltipSaysCannotBeUsed,
            bool menuOpened, bool useShown, bool useEnabled, bool useClicked, int castRules, int circlesOnBearer, bool nothingSpent)
        {
            return new List<KeyValuePair<string, bool>>
            {
                Check("stashSlotShown", stashSlotShown), Check("inventoryCharacterIsReader", inventoryCharacterIsReader),
                Check("tooltipSaysCannotBeUsed", tooltipSaysCannotBeUsed), Check("menuOpened", menuOpened),
                Check("openedMenuOffersNoUse", menuOpened && !(useShown && useEnabled)), Check("nothingClicked", !useClicked),
                Check("noCastRule", castRules == 0), Check("noCircle", circlesOnBearer == 0), Check("nothingSpent", nothingSpent)
            };
        }

        /// <summary>
        /// After the grouped spell was copied, the second alignment's own menu opened and showed no enabled copy button.
        /// The slot is the one found for that scroll after the first scroll was consumed, and it must be bound to that
        /// scroll both when it is clicked and when the opened menu is read: a widget the stash has rebound to another
        /// item proves nothing about the second scroll.
        /// </summary>
        public static List<KeyValuePair<string, bool>> NoSecondCopy(bool secondSlotFoundAfterFirstCopy, bool boundToSecondScrollAtClick, bool secondMenuOpened,
            bool boundToSecondScrollWhenMenuRead, bool copyShownEnabled)
        {
            bool own = secondSlotFoundAfterFirstCopy && boundToSecondScrollAtClick && secondMenuOpened && boundToSecondScrollWhenMenuRead;
            return new List<KeyValuePair<string, bool>>
            {
                Check("secondScrollSlotFoundAfterFirstCopy", secondSlotFoundAfterFirstCopy),
                Check("slotBoundToSecondScrollAtClick", boundToSecondScrollAtClick), Check("secondScrollMenuOpened", secondMenuOpened),
                Check("slotBoundToSecondScrollWhenMenuRead", boundToSecondScrollWhenMenuRead),
                Check("secondScrollsOwnMenuOffersNoCopy", own && !copyShownEnabled)
            };
        }

        /// <summary>
        /// An actor's commands across a step of the probe: every active slot holds what it held (slot by slot), and the
        /// queue holds its earlier entries in their order followed by exactly the entries the step appended. A command
        /// the step appended must be a queue entry, not an active command.
        /// </summary>
        public static List<KeyValuePair<string, bool>> CommandsPreserved(IList<string> activeBefore, IList<string> queueBefore, IList<string> activeAfter,
            IList<string> queueAfter, IList<string> appended)
        {
            var expected = new List<string>(queueBefore);
            expected.AddRange(appended);
            bool appendedQueuedOnly = true;
            foreach (string command in appended)
                if (activeAfter.Contains(command) || !queueAfter.Contains(command)) appendedQueuedOnly = false;
            return new List<KeyValuePair<string, bool>>
            {
                Check("activeSlotsUnchanged", Same(activeBefore, activeAfter)),
                Check("queueKeepsItsEntriesInOrder", Same(expected, queueAfter)),
                Check("appendedCommandsAreQueueEntries", appendedQueuedOnly)
            };
        }

        /// <summary>
        /// The witnesses' lifetime ends before game time advances: afterwards the actor holds exactly the active slots
        /// and the ordered queue it held at intake (each command named with its kind and, for a move, its
        /// destination), and no witness is held anywhere. A witness left queued could later move the actor.
        /// </summary>
        public static List<KeyValuePair<string, bool>> WitnessesWithdrawn(IList<string> activeAtIntake, IList<string> queueAtIntake, IList<string> activeAfter,
            IList<string> queueAfter, IList<string> witnesses)
        {
            bool noneHeld = true;
            foreach (string witness in witnesses)
                if (activeAfter.Contains(witness) || queueAfter.Contains(witness)) noneHeld = false;
            return new List<KeyValuePair<string, bool>>
            {
                Check("activeSlotsAsAtIntake", Same(activeAtIntake, activeAfter)), Check("queueAsAtIntakeInOrder", Same(queueAtIntake, queueAfter)),
                Check("noWitnessHeld", noneHeld)
            };
        }

        private static bool Same(IList<string> left, IList<string> right)
        {
            if (left.Count != right.Count) return false;
            for (int index = 0; index < left.Count; index++)
                if (!string.Equals(left[index], right[index], System.StringComparison.Ordinal)) return false;
            return true;
        }

        /// <summary>One buff on an actor: which instance, of which blueprint, from which caster, ending when (absolute game time).</summary>
        public struct BuffObservation
        {
            public string Instance, Blueprint, Caster, Name;
            public long EndTicks;

            public BuffObservation(string instance, string blueprint, string caster, long endTicks, string name = null)
            {
                Instance = instance; Blueprint = blueprint; Caster = caster; EndTicks = endTicks; Name = name ?? blueprint;
            }
        }

        public sealed class BuffChangeReport
        {
            /// <summary>Changes the probe's casts made to the actor.</summary>
            public readonly List<string> Attributable = new List<string>();
            /// <summary>Of those, the ones removing the probe's own buffs cannot undo: an earlier effect lost, replaced or re-timed.</summary>
            public readonly List<string> Unrestorable = new List<string>();
            /// <summary>Changes of the scene's own: another caster's new buff, or the loss of a buff the probe's casts do not apply.</summary>
            public readonly List<string> SceneOwn = new List<string>();
            public bool Unchanged { get { return Attributable.Count == 0 && SceneOwn.Count == 0; } }
        }

        /// <summary>
        /// Compares an actor's buffs by instance. A new instance from a probe caster is the probe's. An earlier instance
        /// that is gone is the probe's when its blueprint is one the probe's casts apply or a probe caster's new instance
        /// of the same blueprint took its place (a replacement); so is an earlier instance of such a blueprint whose
        /// expiry or caster changed (a refresh in place). Anything else is the scene's own.
        /// </summary>
        public static BuffChangeReport BuffChanges(IList<BuffObservation> before, IList<BuffObservation> after, ICollection<string> probeCasters,
            ICollection<string> probeBlueprints)
        {
            var report = new BuffChangeReport();
            var earlier = new Dictionary<string, BuffObservation>();
            foreach (BuffObservation buff in before) earlier[buff.Instance] = buff;
            var later = new Dictionary<string, BuffObservation>();
            foreach (BuffObservation buff in after) later[buff.Instance] = buff;
            var replacedBlueprints = new HashSet<string>();
            foreach (BuffObservation buff in after)
            {
                if (earlier.ContainsKey(buff.Instance)) continue;
                if (buff.Caster != null && probeCasters.Contains(buff.Caster))
                {
                    report.Attributable.Add("gained " + buff.Name + " from a probe character");
                    replacedBlueprints.Add(buff.Blueprint);
                }
                else report.SceneOwn.Add("gained " + buff.Name + " (caster " + (buff.Caster ?? "none") + ")");
            }

            foreach (BuffObservation buff in before)
            {
                BuffObservation now;
                bool probes = probeBlueprints.Contains(buff.Blueprint) || replacedBlueprints.Contains(buff.Blueprint);
                if (!later.TryGetValue(buff.Instance, out now))
                {
                    if (probes)
                    {
                        report.Attributable.Add("lost its earlier " + buff.Name);
                        report.Unrestorable.Add("its earlier " + buff.Name + " is gone");
                    }
                    else report.SceneOwn.Add("lost " + buff.Name);
                }
                else if (now.EndTicks != buff.EndTicks || !string.Equals(now.Caster, buff.Caster, System.StringComparison.Ordinal))
                {
                    if (probes)
                    {
                        report.Attributable.Add("its earlier " + buff.Name + " was re-timed or re-cast in place");
                        report.Unrestorable.Add("its earlier " + buff.Name + " has another expiry or caster");
                    }
                    else report.SceneOwn.Add(buff.Name + " changed its expiry or caster");
                }
            }

            return report;
        }

        /// <summary>
        /// What release must report about one surviving actor's buffs. The actor is read twice: before cleanup takes
        /// anything away, and after. Before cleanup a probe caster's replacement of an earlier buff is still there
        /// to be seen, so an earlier effect that was replaced, removed or re-timed is found even when the cast that
        /// did it was interrupted before its own check ran and cleanup then removes the replacement. After cleanup
        /// anything of the probe's that is still on the actor is reported as well. The blueprints the probe's casts
        /// apply are known before any cast is dispatched.
        /// </summary>
        public static List<string> ReleaseBuffFaults(IList<BuffObservation> atIntake, IList<BuffObservation> beforeCleanup, IList<BuffObservation> afterCleanup,
            ICollection<string> probeCasters, ICollection<string> probeBlueprints)
        {
            var faults = new List<string>();
            foreach (string change in BuffChanges(atIntake, beforeCleanup, probeCasters, probeBlueprints).Unrestorable)
                if (!faults.Contains(change)) faults.Add(change);
            BuffChangeReport after = BuffChanges(atIntake, afterCleanup, probeCasters, probeBlueprints);
            foreach (string change in after.Unrestorable)
                if (!faults.Contains(change)) faults.Add(change);
            foreach (string change in after.Attributable)
                if (change.StartsWith("gained ", System.StringComparison.Ordinal) && !faults.Contains(change)) faults.Add(change + " (still present after cleanup)");
            return faults;
        }

        /// <summary>
        /// The belt's quick-items group: shown for the selected reader, open, and, if it had to be opened, opened by a
        /// pointer click that the group's own active, interactable header button received. The slot for the reader's
        /// scroll must be an active slot of that group.
        /// </summary>
        public static List<KeyValuePair<string, bool>> BeltGroup(bool selectedCharacterIsReader, bool groupShown, bool groupWasOpen, bool headerFound,
            bool headerActive, bool headerInteractable, bool headerClickDispatched, bool groupOpenNow, bool slotShownInGroup)
        {
            bool openedThroughHeader = headerFound && headerActive && headerInteractable && headerClickDispatched && groupOpenNow;
            return new List<KeyValuePair<string, bool>>
            {
                Check("selectedCharacterIsReader", selectedCharacterIsReader), Check("quickItemsGroupShown", groupShown),
                Check("quickItemsGroupOpenOrOpenedThroughItsHeader", groupShown && (groupWasOpen ? groupOpenNow : openedThroughHeader)),
                Check("beltSlotShownInGroup", groupShown && groupOpenNow && slotShownInGroup)
            };
        }

        /// <summary>
        /// A belt refusal: the slot is shown disabled, it received the click, and afterwards no ability at all is selected
        /// for targeting; nothing was cast or spent.
        /// </summary>
        public static List<KeyValuePair<string, bool>> BeltRefusal(bool slotShownInGroup, bool slotEnabled, bool slotClickDispatched, bool anyAbilitySelectedAfterClick,
            int castRules, int circlesOnBearer, bool nothingSpent)
        {
            return new List<KeyValuePair<string, bool>>
            {
                Check("slotDisabled", slotShownInGroup && !slotEnabled), Check("slotClicked", slotClickDispatched),
                Check("noAbilitySelectedAfterClick", !anyAbilitySelectedAfterClick), Check("noCastRule", castRules == 0),
                Check("noCircle", circlesOnBearer == 0), Check("nothingSpent", nothingSpent)
            };
        }
    }
}
