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
            Assertions.True(ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, false)), "An opened second menu without a copy button passes.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, false, false)), "A second menu that did not open does not pass.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(true, true, true)), "An offered second copy does not pass.");
            Assertions.True(!ScrollProbeVerdicts.AllHold(ScrollProbeVerdicts.NoSecondCopy(false, true, false)), "A missing second slot does not pass.");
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
