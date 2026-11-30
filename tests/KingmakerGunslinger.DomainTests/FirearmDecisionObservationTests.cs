using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FirearmDecisionObservationTests
    {
        internal static void UsesResolvedRangeBand()
        {
            const string plannedExtendedBand = "extended";
            Assertions.True(FirearmDecisionObservation.ResolvedBand(39.75, 40, 10) != plannedExtendedBand,
                "A 42 ft order that resolves inside 40 ft cannot supply the extended comparison.");
            Assertions.Equal(plannedExtendedBand, FirearmDecisionObservation.ResolvedBand(42, 40, 10),
                "The actual 42 ft roll supplies the extended comparison.");
            Assertions.Equal("beyond-extended", FirearmDecisionObservation.ResolvedBand(51.5, 40, 10),
                "The actual 51.5 ft roll supplies the beyond-extended comparison.");
            Assertions.Equal("unmeasured", FirearmDecisionObservation.ResolvedBand(double.NaN, 40, 10),
                "A no-roll control cannot supply a range band.");
        }

        internal static void RequiresFlightAndFrameCaptures()
        {
            var all = new[] { 0, 1, 2, 3 };
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(new[] { 0 }, new[] { 0 }, false),
                "A creation frame cannot establish flight.");
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(all, new[] { 0, 1, 3 }, true),
                "An observation without its corresponding frame capture cannot establish the complete exhibit.");
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(all, all, false),
                "Static views across multiple frames do not establish motion.");
            Assertions.True(FirearmDecisionObservation.HasFlightExhibit(all, all, true),
                "Live motion and the matching capture sequence establish a complete exhibit without deciding renderer visibility.");
        }
    }
}
