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

        /// <summary>After the grouped spell was copied, the second alignment's own menu opened and showed no enabled copy button.</summary>
        public static List<KeyValuePair<string, bool>> NoSecondCopy(bool secondSlotShown, bool secondMenuOpened, bool copyShownEnabled)
        {
            return new List<KeyValuePair<string, bool>>
            {
                Check("secondScrollSlotShown", secondSlotShown), Check("secondScrollMenuOpened", secondMenuOpened),
                Check("openedSecondMenuOffersNoCopy", secondMenuOpened && !copyShownEnabled)
            };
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
