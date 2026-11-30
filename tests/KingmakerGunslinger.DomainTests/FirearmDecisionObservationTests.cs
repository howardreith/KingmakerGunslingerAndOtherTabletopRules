using KmgLoaderCompatHarness;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FirearmDecisionObservationTests
    {
        internal static void UsesResolvedRangeBand()
        {
            const double metersPerFoot = 0.3048;
            const double toleranceMeters = 0.0001;
            const string plannedExtendedBand = "extended";
            Assertions.True(FirearmDecisionObservation.ResolvedBand(39.75 * metersPerFoot, 40, 10, toleranceMeters) != plannedExtendedBand,
                "A 42 ft order that resolves inside 40 ft cannot supply the extended comparison.");
            Assertions.Equal(plannedExtendedBand, FirearmDecisionObservation.ResolvedBand(42 * metersPerFoot, 40, 10, toleranceMeters),
                "The actual 42 ft roll supplies the extended comparison.");
            Assertions.Equal("beyond-extended", FirearmDecisionObservation.ResolvedBand(51.5 * metersPerFoot, 40, 10, toleranceMeters),
                "The actual 51.5 ft roll supplies the beyond-extended comparison.");
            Assertions.Equal("unmeasured", FirearmDecisionObservation.ResolvedBand(double.NaN, 40, 10, toleranceMeters),
                "A no-roll control cannot supply a range band.");
            Assertions.Equal("base", FirearmDecisionObservation.ResolvedBand(40 * metersPerFoot + toleranceMeters / 2, 40, 10, toleranceMeters),
                "Slightly above the base threshold remains within the game's base tolerance.");
            Assertions.Equal("extended", FirearmDecisionObservation.ResolvedBand(40 * metersPerFoot + toleranceMeters * 1.5, 40, 10, toleranceMeters),
                "Beyond base tolerance must be treated as extended.");
            Assertions.Equal("extended", FirearmDecisionObservation.ResolvedBand(50.0002 * metersPerFoot, 40, 10, toleranceMeters),
                "The resolved position still lies inside extended range with the native tolerance.");
            Assertions.Equal("beyond-extended", FirearmDecisionObservation.ResolvedBand(50 * metersPerFoot + toleranceMeters * 1.5, 40, 10, toleranceMeters),
                "The actual position beyond extended range tolerance supplies the last band.");
        }

        internal static void RequiresFlightAndFrameCaptures()
        {
            var all = new[] { 0, 1, 2, 3 };
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(new[] { 0 }, new[] { 0 }, new int[0]),
                "A creation frame cannot establish flight.");
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(all, new[] { 0, 1, 3 }, new[] { 2 }),
                "An observation without its corresponding frame capture cannot establish the complete exhibit.");
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(all, all, new int[0]),
                "Static views across multiple frames do not establish motion.");
            Assertions.True(!FirearmDecisionObservation.HasFlightExhibit(new[] { 0, 1, 2, 3, 4, 5 }, all, new[] { 5 }),
                "Uncaptured motion at frame five cannot establish that the captured exhibit shows flight.");
            Assertions.True(FirearmDecisionObservation.HasFlightExhibit(all, all, new[] { 2, 3 }),
                "Live motion and the matching capture sequence establish a complete exhibit without deciding renderer visibility.");
        }
    }
}
