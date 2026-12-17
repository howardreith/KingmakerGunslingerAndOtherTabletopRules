using KingmakerGunslinger.Spells.Teleportation;
using KingmakerGunslinger.RuntimeTesting;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class TeleportationContextTests
    {
        private static string English(string key, string value) { return value; }
        private static WorldMapPointSpellAction ScrollRow(int uses)
        {
            return new WorldMapPointSpellAction(Point(), Origin, new TeleportCastSourceSnapshot("reader", 0, "caster-a",
                "0123456789abcdef0123456789abcdef", "Scroll", TeleportSpellKind.Teleport,
                TeleportCastSourceKind.Scroll, 5, 9, uses,
                TeleportCastSourceFacts.ActiveParty | TeleportCastSourceFacts.LivingAvailableCaster |
                TeleportCastSourceFacts.ScrollStock | TeleportCastSourceFacts.ExactSpell |
                TeleportCastSourceFacts.RealResource), false);
        }
        internal static void PreparedRowIncludesCurrentCount()
        {
            var row = new WorldMapPointSpellAction(Point(), Origin, Source(uses: 2), false);
            Assertions.Equal("Teleport  caster-a (2 prepared)", TeleportContextPresentation.Row(row, English), "One summarized prepared source row.");
        }
        internal static void SpontaneousRowsIncludeCorrectLevelAndPlural()
        {
            foreach (int count in new[] { 1, 2 })
            {
                var row = new WorldMapPointSpellAction(Point(), Origin,
                    Source(TeleportSpellKind.GreaterTeleport, uses: count, kind: TeleportCastSourceKind.Spontaneous), false);
                Assertions.Equal("Greater Teleport  caster-a (" + count + " seventh-level slot" + (count == 1 ? ")" : "s)"),
                    TeleportContextPresentation.Row(row, English), "Correct-level spontaneous pool and plural.");
            }
        }
        internal static void AmbiguousCasterRowsNameTheBook()
        {
            var row = new WorldMapPointSpellAction(Point(), Origin, Source(), true);
            Assertions.True(TeleportContextPresentation.Row(row, English).Contains("caster-a, Wizard"), "Distinct book labels disambiguate one caster.");
        }
        internal static void CompactRowUsesTitleAndDetailLines()
        {
            var row = new WorldMapPointSpellAction(Point(), Origin, Source(uses: 2), false);
            Assertions.Equal("Cast Teleport\ncaster-a · 2 prepared", TeleportContextPresentation.CompactRow(row, English),
                "Compact desktop row: full spell name title over caster/cost detail.");
        }
        internal static void CompactSpontaneousRowNamesLevelAndBookWhenAmbiguous()
        {
            var row = new WorldMapPointSpellAction(Point(), Origin,
                Source(TeleportSpellKind.GreaterTeleport, uses: 2, kind: TeleportCastSourceKind.Spontaneous), true);
            Assertions.Equal("Cast Greater Teleport\ncaster-a, Wizard · 2 seventh-level slots", TeleportContextPresentation.CompactRow(row, English),
                "Spontaneous compact row keeps level plural and disambiguating book.");
        }
        internal static void ScrollRowsUseSharedStockWording()
        {
            var scroll = ScrollRow(uses: 3);
            Assertions.Equal("Use Scroll of Teleport\n3 available", TeleportContextPresentation.CompactRow(scroll, English),
                "One compact scroll title and shared stock, without the automatically chosen reader.");
            var single = ScrollRow(uses: 1);
            Assertions.Equal("Use Scroll of Teleport\n1 available", TeleportContextPresentation.CompactRow(single, English),
                "A single scroll uses the same compact stock wording.");
            string confirmation = TeleportContextPresentation.Confirmation(scroll, TeleportFamiliarity.VeryFamiliar, English);
            Assertions.False(confirmation.Contains("caster-a") || confirmation.Contains("Caster:"), "Routine confirmation omits the automatic reader.");
            Assertions.Equal("Use Scroll of Teleport (3 available)", TeleportContextPresentation.Row(scroll, English), "Controller uses the same compact source label.");
            Assertions.True(confirmation.Contains("Scroll caster level: 9.") &&
                confirmation.Contains("This consumes one Teleport scroll and no spell slot."),
                "Scroll confirmation states the one-scroll cost and no slot.");
        }
        internal static void ScrollSourcesNeedNoSpellbookFacts()
        {
            var required = TeleportCastSourceFacts.ActiveParty | TeleportCastSourceFacts.LivingAvailableCaster |
                TeleportCastSourceFacts.ScrollStock | TeleportCastSourceFacts.ExactSpell | TeleportCastSourceFacts.RealResource;
            var scroll = new TeleportCastSourceSnapshot("reader", 0, "reader-a", "0123456789abcdef0123456789abcdef", "Scroll",
                TeleportSpellKind.Teleport, TeleportCastSourceKind.Scroll, 5, 9, 2, required);
            Assertions.True(TeleportCastAvailabilityPolicy.Usable(scroll), "A reader with shared stock is a usable scroll source.");
            var withBook = new TeleportCastSourceSnapshot("reader", 0, "reader-a", "0123456789abcdef0123456789abcdef", "Scroll",
                TeleportSpellKind.Teleport, TeleportCastSourceKind.Scroll, 5, 9, 2, required | TeleportCastSourceFacts.OwnedSpellbook);
            Assertions.False(TeleportCastAvailabilityPolicy.Usable(withBook), "Scroll sources never claim spellbook facts.");
            var noStock = new TeleportCastSourceSnapshot("reader", 0, "reader-a", "0123456789abcdef0123456789abcdef", "Scroll",
                TeleportSpellKind.Teleport, TeleportCastSourceKind.Scroll, 5, 9, 2,
                required & ~TeleportCastSourceFacts.ScrollStock);
            Assertions.False(TeleportCastAvailabilityPolicy.Usable(noStock), "Scroll sources require the shared stock fact.");
            Assertions.Equal("reader/0123456789abcdef0123456789abcdef/" + ((int)TeleportSpellKind.Teleport).ToString(System.Globalization.CultureInfo.InvariantCulture),
                scroll.Key, "Scroll source key binds reader and scroll identity.");
        }
        internal static void SettlementLabelDistinguishesNativeTeleport()
        { Assertions.Equal("Settlement Teleport", TeleportContextPresentation.SettlementTeleportLabel(English), "Native settlement label text."); }
        internal static void ArrivalMessagesUseOutcomeAppropriateSentences()
        {
            foreach (var outcome in new[] { TeleportOutcomeKind.OnTarget, TeleportOutcomeKind.OffTarget,
                TeleportOutcomeKind.SimilarLocation })
            foreach (string name in new[] { "Shrike Ford", null, "  " })
            {
                string notice = TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, outcome, name, English);
                Assertions.True(PlayerTextChecks.Arrival(new[] { notice }, outcome, name), "Read the exact outcome and destination.");
                Assertions.False(PlayerTextChecks.Arrival(new[] { notice, notice }, outcome, name), "Reject duplicates.");
                Assertions.False(PlayerTextChecks.Arrival(new[] { notice + " failed to activate" }, outcome, name), "Reject activation failures.");
                Assertions.False(PlayerTextChecks.Arrival(new[] { notice }, outcome == TeleportOutcomeKind.OnTarget ?
                    TeleportOutcomeKind.OffTarget : TeleportOutcomeKind.OnTarget, name), "Reject an incorrect outcome.");
            }
            Assertions.Equal("Teleport: On target. The party arrived at Oleg's Trading Post.",
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OnTarget, "Oleg's Trading Post", English),
                "Named on-target arrival keeps the location name.");
            Assertions.Equal("Teleport — On target.",
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OnTarget, null, English),
                "Unnamed on-target arrival names the target location.");
            Assertions.Equal("Teleport — Off target.",
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OffTarget, "  ", English),
                "Unnamed off-target arrival is a complete sentence, not a substituted noun.");
            Assertions.Equal("Teleport — Badly off target.",
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.SimilarLocation, "", English),
                "Unnamed similar-location arrival keeps its distinct outcome label.");
            Assertions.Equal("Teleport: Off target. The party arrived at Shrike Ford.",
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OffTarget, "Shrike Ford", English),
                "A useful alternate name is retained instead of discarded.");
            foreach (string message in new[] {
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OnTarget, null, English),
                TeleportContextPresentation.ArrivalMessage(TeleportSpellKind.Teleport, TeleportOutcomeKind.OffTarget, null, English) })
                Assertions.False(message.Contains("a previously visited world-map point") || message.Contains("arrived at somewhere"),
                    "No legacy fallback phrase or noun substitution appears.");
        }
        internal static void GreaterTeleportSuccessAnnouncementIsSuppressed()
        {
            Assertions.True(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.GreaterTeleport, TeleportExecutionStatus.Arrived),
                "Verified Greater Teleport arrival announces nothing.");
            Assertions.False(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.GreaterTeleport, TeleportExecutionStatus.NoLegalAlternate),
                "Rules failures still announce.");
            Assertions.False(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.GreaterTeleport, TeleportExecutionStatus.DefensiveMishapLimit),
                "Mishap-limit failures still announce.");
            Assertions.False(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.Teleport, TeleportExecutionStatus.Arrived),
                "Ordinary Teleport still reports its outcome.");
            Assertions.True(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.WordOfRecall, TeleportExecutionStatus.Arrived),
                "Verified Recall arrival is quiet");
            Assertions.False(TeleportContextPresentation.SuppressSuccessAnnouncement(TeleportSpellKind.WordOfRecall, TeleportExecutionStatus.NoLegalAlternate),
                "Recall failures remain actionable");
        }
        internal static void ScrollFailureNamesTheActualReaderAndVerifiedExpenditure()
        {
            var scroll = ScrollRow(1).Source;
            Assertions.Equal("No scroll was consumed.", TeleportContextPresentation.FailureCost(scroll,
                TeleportExpenditure.None, false, false, English), "Preserved scroll.");
            Assertions.Equal("One charge was used.", TeleportContextPresentation.FailureCost(scroll,
                TeleportExpenditure.ExactlyOne, true, false, English), "Only a charge was used.");
            Assertions.Equal("Your prepared spell was restored.", TeleportContextPresentation.FailureCost(Source(),
                TeleportExpenditure.None, false, true, English), "Confirmed restoration.");
            Assertions.Equal("A spell slot may have been spent.", TeleportContextPresentation.FailureCost(
                Source(kind: TeleportCastSourceKind.Spontaneous), TeleportExpenditure.Ambiguous, false, false, English),
                "Ambiguous spontaneous cost.");
            foreach (TeleportExpenditure spent in System.Enum.GetValues(typeof(TeleportExpenditure)))
            {
                string message = TeleportContextPresentation.ScrollActivationFailure("Reader A",
                    TeleportSpellKind.WordOfRecall, spent, English);
                Assertions.True(message.StartsWith("Reader A failed to activate the Scroll of Word of Recall."), "Actual reader and spell are named.");
                Assertions.False(message.Contains("{0}") || message.Contains("arrived"), "No unresolved template or false arrival.");
                Assertions.Equal(spent == TeleportExpenditure.None, message.Contains("No scroll was consumed."), "No-consumption claim requires exact evidence.");
                Assertions.Equal(spent == TeleportExpenditure.ExactlyOne, message.Contains("One scroll was consumed."), "Consumption claim requires exact evidence.");
                Assertions.Equal(spent == TeleportExpenditure.Ambiguous, message.Contains("may have been used"), "Uncertainty is explicit.");
            }
        }
        internal static void ConfirmationShowsExactOddsAndOrdinaryCount()
        {
            foreach (bool first in new[] { false, true })
            {
                var cache = new System.Collections.Generic.Dictionary<string, string>();
                TeleportContextPresentation.Translate lookup = (key, english) =>
                {
                    if (!cache.ContainsKey(key)) cache.Add(key, english);
                    return cache[key];
                };
                foreach (bool risk in new[] { first, !first })
                {
                    string table = TeleportContextPresentation.Odds(risk ? 94 : 95, 3, 2, risk ? 1 : 0, lookup);
                    Assertions.Equal(risk, table.Contains("1d10") && table.Contains("Roll again."), "Only risky journeys repeat.");
                    string cost = TeleportContextPresentation.PreservationWarning(risk ? TeleportScrollCostKind.Charge :
                        TeleportScrollCostKind.Scroll, lookup);
                    Assertions.True(cost.Contains(risk ? "one charge unless preserved" : "one scroll unless preserved"),
                        "A cached price must still describe the correct resource.");
                }
            }
            string desktop = TeleportContextPresentation.Confirmation(
                new WorldMapPointSpellAction(Point(visits: 1), Origin, Source(), false), TeleportFamiliarity.ViewedOnce, English);
            Assertions.True(PlayerTextChecks.DesktopTeleport(desktop), "Desktop reads the built one-visit table.");
            Assertions.False(PlayerTextChecks.DesktopTeleport(desktop.Replace("12%", "8%")), "Reject a duplicated percentage.");
            Assertions.False(PlayerTextChecks.DesktopTeleport(desktop.Replace("visits 1", "visits 10")), "Reject ten visits.");
            string controller = TeleportContextPresentation.Confirmation(
                new WorldMapPointSpellAction(Point(visits: 2), Origin, Source(), false), TeleportFamiliarity.SeenCasually, English);
            Assertions.True(PlayerTextChecks.ControllerTeleport(controller), "Controller reads the built two-visit table.");
            Assertions.False(PlayerTextChecks.ControllerTeleport(controller.Replace("88%", "89%")), "Reject incorrect odds.");
            var row = new WorldMapPointSpellAction(Point(visits: 3), Origin, Source(), false);
            string value = TeleportContextPresentation.Confirmation(row, TeleportFamiliarity.StudiedCarefully, English);
            foreach (string expected in new[] { "Cast Teleport?", "Caster: caster-a", "Destination: A displayed name", "Available: 1 prepared",
                "Studied carefully", "Overland visits 3", "On target 94%\nOff target 3%\nBadly off target 2%\nMishap 1%",
                "Each mishap deals 1d10 damage to the whole party, including pets. Roll again.",
                "This consumes one prepared Teleport." }) Assertions.True(value.Contains(expected), "Selected source/destination/table evidence: " + expected);
        }
        internal static void ExactSpellConfirmationHasNoDestinationOdds()
        {
            var row = ActionRow(TeleportSpellKind.GreaterTeleport, TeleportCastSourceKind.Spontaneous);
            string value = TeleportContextPresentation.Confirmation(row, TeleportFamiliarity.Unvisited, English);
            Assertions.True(value.Contains("arrives exactly at the selected world-map point") && value.Contains("one seventh-level spell slot"), "Exact arrival and real resource statement.");
            Assertions.False(value.Contains("On target ") || value.Contains("Mishap "), "Exact spells never request a d100 familiarity table.");
        }
        internal static void RecallConfirmationNamesSelectedDestination()
        {
            var row = new WorldMapPointSpellAction(Point(WordOfRecallDestinationPolicy.OlegId), Origin,
                Source(TeleportSpellKind.WordOfRecall), false);
            string value = TeleportContextPresentation.Confirmation(row, TeleportFamiliarity.VeryFamiliar, English);
            Assertions.True(value.Contains("Cast Word of Recall?") && value.Contains("Destination: A displayed name") &&
                value.Contains("one prepared Word of Recall"), "Confirmation binds the resolved native point and prepared Recall use.");
        }
    }
}
