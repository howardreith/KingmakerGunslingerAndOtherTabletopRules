using System;
using System.Linq;
using KingmakerGunslinger.Spells.Teleportation;

namespace KingmakerGunslinger.DomainTests
{
    internal static class TeleportationReaderTests
    {
        private static TeleportCastSourceSnapshot Reader(string id, int order, TeleportScrollActivationChance chance)
        { return new TeleportCastSourceSnapshot(id, order, id, "11111111111111111111111111111111", "Scroll", TeleportSpellKind.WordOfRecall,
            TeleportCastSourceKind.Scroll, 6, 11, 3, TeleportCastSourceFacts.RequiredScroll, chance, "recall-6-11"); }
        private static TeleportScrollActivationChance Umd(int modifier, int failure = 0)
        { return TeleportScrollActivationChance.Native(true, modifier, 26, failure, false, 0, "native UMD DC 26"); }
        internal static void NativeChecksDetermineSuccess()
        {
            Assertions.Equal(0m, Umd(5).Probability, "Even twenty cannot meet DC 26 with modifier 5.");
            Assertions.Equal(0.05m, Umd(6).Probability, "Only twenty meets DC 26 with modifier 6.");
            Assertions.Equal(0.75m, Umd(20).Probability, "Six through twenty meet native DC 26.");
            Assertions.Equal(1m, Umd(25).Probability, "Native skill checks have no automatic natural-one failure.");
            Assertions.Equal(0.375m, Umd(20, 50).Probability, "A subsequent item failure check applies to successful UMD activation.");
            Assertions.Equal(1m, TeleportScrollActivationChance.Native(true, 16, 26, 0, true, 0, "take ten").Probability,
                "Native take-ten for this scroll category guarantees success only when ten meets the DC.");
            Assertions.Equal(0.5m, TeleportScrollActivationChance.Native(true, 15, 26, 0, true, 0, "take ten").Probability,
                "Take-ten that cannot pass retains the native d20 check.");
            Assertions.Equal(0.85m, TeleportScrollActivationChance.Native(true, 20, 26, 0, false, 2, "conditional bonus").Probability,
                "Native conditional success bonus rescues the two additional successful die faces.");
        }
        internal static void GuaranteedReaderBeatsFallibleAndWinsTies()
        {
            var fallible = Reader("first", 0, Umd(24));
            var guaranteed = Reader("second", 1, TeleportScrollActivationChance.Native(false, 0, 26, 0, false, 0, "no check"));
            Assertions.True(ReferenceEquals(guaranteed, TeleportScrollReaderPolicy.Select(new[] { fallible, guaranteed })),
                "A proven no-check reader beats a fallible reader irrespective of party order.");
            var highUmd = Reader("first", 0, Umd(40));
            Assertions.True(ReferenceEquals(guaranteed, TeleportScrollReaderPolicy.Select(new[] { highUmd, guaranteed })),
                "Equal guaranteed probability prefers the no-check route.");
        }
        internal static void BestActualChanceBeatsHighestDisplayedSkill()
        {
            var highSkill = Reader("high", 0, Umd(40, 60));
            var betterChance = Reader("other", 1, Umd(20));
            Assertions.True(ReferenceEquals(betterChance, TeleportScrollReaderPolicy.Select(new[] { highSkill, betterChance })),
                "The item failure chance can make the highest UMD reader worse.");
            var noUmdButFailure = Reader("class-list", 0, TeleportScrollActivationChance.Native(false, 0, 26, 50, false, 0, "item failure"));
            Assertions.False(noUmdButFailure.ActivationChance.NoCheck, "Class-list membership alone is not a no-check route under an item failure effect.");
            Assertions.True(ReferenceEquals(betterChance, TeleportScrollReaderPolicy.Select(new[] { noUmdButFailure, betterChance })),
                "Native activation chance determines the best reader, not class-list membership alone.");
        }
        internal static void TiesRemainStableAndUnsupportedChancesAreNotInvented()
        {
            var later = Reader("later", 2, Umd(18)); var first = Reader("first", 0, Umd(18));
            for (int i = 0; i < 10; i++)
                Assertions.True(ReferenceEquals(first, TeleportScrollReaderPolicy.Select(i % 2 == 0 ? new[] { later, first } : new[] { first, later })),
                    "Equal probability keeps party-order focus independent of enumeration order.");
            var unknown = Reader("unknown", 1, TeleportScrollActivationChance.Unsupported("unverified active activation hook"));
            Assertions.True(TeleportScrollReaderPolicy.Select(new[] { first, unknown }) == null,
                "Unverified activation behavior does not receive a guessed probability.");
            Assertions.True(ReferenceEquals(unknown, TeleportScrollReaderPolicy.Select(new[] { unknown })),
                "A sole eligible reader needs no probability comparison.");
            Assertions.Equal(3, first.Uses, "Repeated ranking cannot mutate its immutable resource snapshot.");
        }
    }
    internal static partial class TeleportationContextTests
    {
        private static TeleportCastSourceSnapshot GroupReader(string id, int order, string group, int modifier,
            TeleportSpellKind spell = TeleportSpellKind.Teleport, int casterLevel = 9, int uses = 3)
        { return new TeleportCastSourceSnapshot(id, order, id, "11111111111111111111111111111111", "Scroll", spell,
            TeleportCastSourceKind.Scroll, 5, casterLevel, uses, TeleportCastSourceFacts.RequiredScroll,
            TeleportScrollActivationChance.Native(modifier < 100, modifier, 25, 0, false, 0, "fixture native inputs"), group); }
        internal static void OrdinaryTeleportIsJudgedOncePerComposition()
        {
            var teleports = Enumerable.Range(0, 6).Select(index => GroupReader("reader" + index, index, "variant", 10 + index)).ToArray();
            var greater = Source(TeleportSpellKind.GreaterTeleport);
            var recall = Source(TeleportSpellKind.WordOfRecall);
            var all = teleports.Concat(new[] { greater, recall }).ToArray();
            int asked = 0;
            var offered = WorldMapPointSpellActionComposer.Offerable(all, true, () => { asked++; return true; }).ToArray();
            Assertions.True(offered.SequenceEqual(all), "Every usable source stays, in the same order.");
            Assertions.Equal(1, asked, "Six Teleport sources share one roster walk.");
            asked = 0;
            offered = WorldMapPointSpellActionComposer.Offerable(all, false, () => { asked++; return false; }).ToArray();
            Assertions.True(offered.SequenceEqual(new[] { greater }), "A refused Teleport and an unknown Recall are both left out.");
            Assertions.Equal(1, asked, "A refusal is asked for once as well.");
            asked = 0;
            WorldMapPointSpellActionComposer.Offerable(new[] { greater, recall }, true, () => { asked++; return true; }).ToArray();
            Assertions.Equal(0, asked, "Without an ordinary Teleport source the roster is not walked.");
            bool ready = true;
            foreach (bool expected in new[] { true, false, true })
            {
                ready = expected;
                Assertions.Equal(expected ? 6 : 0, WorldMapPointSpellActionComposer.Offerable(teleports, true, () => ready).Count(),
                    "The next composition asks again; no answer survives.");
            }
            Assertions.Throws<InvalidOperationException>(() => WorldMapPointSpellActionComposer.Offerable(teleports, true,
                () => { throw new InvalidOperationException("roster"); }).ToArray(), "An unreadable roster is still an error.");
        }
        internal static void SharedFamiliarityReadingFollowsTheSavedText()
        {
            var reading = new TeleportFamiliarityState.Reading();
            string one = "1|1|" + Target + ":1", two = "1|1|" + Target + ":2";
            var first = reading.For(one);
            Assertions.True(ReferenceEquals(first, reading.For(new string(one.ToCharArray()))), "The same saved text is parsed once.");
            Assertions.Equal(1, first.Count(Target), "The reading answers for its text.");
            Assertions.Equal(2, reading.For(two).Count(Target), "An arrival changes the text and so the reading, at once.");
            Assertions.Equal(1, reading.For(one).Count(Target), "Going back to an older save gives the older count.");
            Assertions.Throws<InvalidOperationException>(() => reading.For(one).RecordOrdinaryArrival(Target), "A reader cannot count an arrival.");
            Assertions.Throws<InvalidOperationException>(() => new TeleportFamiliarityState.Reading().For("1|0").MigrateLegacy(new[] { Target }),
                "A reader cannot migrate the ledger.");
            Assertions.Equal(one, reading.For(one).Serialize(), "A refused write leaves the reading as it was.");
            for (int attempt = 0; attempt < 2; attempt++)
                Assertions.Throws<FormatException>(() => reading.For("2|1"), "A broken text fails every time.");
            Assertions.Equal(1, reading.For(one).Count(Target), "A failure is not kept in place of a good reading.");
            var own = TeleportFamiliarityState.Parse(one);
            own.RecordOrdinaryArrival(Target);
            Assertions.Equal(2, own.Count(Target), "A writer's own copy still counts.");
        }
        private class HandlerBase { private int Chance = 5; internal int Read() { return Chance; } }
        private sealed class Handler : HandlerBase { private int chance = 7; internal new int Read() { return chance; } }
        private sealed class ShadowingHandler : HandlerBase { private int Chance = 9; internal new int Read() { return Chance; } }
        internal static void HandlerMetadataAnswersAreUnchanged()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Assertions.Equal(7, (int)TeleportHandlerReflection.Field(typeof(Handler), "chance").GetValue(new Handler()), "Own field.");
                Assertions.Equal(5, (int)TeleportHandlerReflection.Field(typeof(Handler), "Chance").GetValue(new Handler()), "Inherited private field.");
                Assertions.Equal(9, (int)TeleportHandlerReflection.Field(typeof(ShadowingHandler), "Chance").GetValue(new ShadowingHandler()),
                    "The nearest declaration wins.");
                Assertions.Throws<MissingFieldException>(() => TeleportHandlerReflection.Field(typeof(Handler), "gone"), "A missing field is an error every time.");
                Assertions.Equal(typeof(Handler).Assembly.GetName().Name + ":Handler", TeleportHandlerReflection.ContractName(typeof(Handler)),
                    "Another assembly keeps its own name.");
                Assertions.True(TeleportHandlerReflection.Loaded("KmgPerfAbsentAssembly") == null, "An absent assembly is null.");
                Assertions.True(ReferenceEquals(typeof(Handler).Assembly,
                    TeleportHandlerReflection.Loaded(typeof(Handler).Assembly.GetName().Name)), "A loaded assembly is found.");
            }
            string late = "KmgPerfLateAssembly";
            Assertions.True(TeleportHandlerReflection.Loaded(late) == null, "Not loaded yet.");
            AppDomain.CurrentDomain.DefineDynamicAssembly(new System.Reflection.AssemblyName(late), System.Reflection.Emit.AssemblyBuilderAccess.Run);
            Assertions.True(TeleportHandlerReflection.Loaded(late) != null, "An assembly loaded later is seen on the next call.");
            AppDomain.CurrentDomain.DefineDynamicAssembly(new System.Reflection.AssemblyName(late), System.Reflection.Emit.AssemblyBuilderAccess.Run);
            for (int pass = 0; pass < 2; pass++)
                Assertions.Throws<InvalidOperationException>(() => TeleportHandlerReflection.Loaded(late), "Two of the name stay an error.");
        }
        internal static void EquivalentScrollReadersProduceOneStockRow()
        {
            var low = GroupReader("low", 0, "variant", 10); var best = GroupReader("best", 1, "variant", 100);
            var result = Compose(Point(), new[] { low, best, low });
            Assertions.Equal(1, result.SpellActions.Count, "Equivalent shared stock produces one action despite several eligible readers.");
            var row = result.SpellActions.Single();
            Assertions.True(ReferenceEquals(best, row.Source) && row.ReaderResolved, "The group binds a specific best native reader.");
            Assertions.Equal(3, row.Source.Uses, "Shared inventory is counted once.");
            Assertions.Equal("Use Scroll of Teleport\n3 available", TeleportContextPresentation.CompactRow(row, English), "No routine reader detail.");
        }
        internal static void ScrollReaderChangesPreserveActionIdentity()
        {
            var first = GroupReader("first", 0, "variant", 20); var later = GroupReader("later", 1, "variant", 15);
            var before = Compose(Point(), new[] { first, later }).SpellActions.Single();
            var after = Compose(Point(), new[] { later }).SpellActions.Single();
            Assertions.Equal(before.Key, after.Key, "Reader availability changes keep the same UI action and controller focus key.");
            Assertions.False(before.Source.Key == after.Source.Key, "The actual transaction keeps its real reader identity.");
            NativeOnly(Compose(Point(), new[] { GroupReader("none", 0, "variant", 20, uses: 0) }));
        }
        internal static void BestReaderIsSelectedForEachSpellAndVariant()
        {
            var rows = Compose(Point(WordOfRecallDestinationPolicy.OlegId), new[] {
                GroupReader("a", 0, "teleport-low", 10), GroupReader("b", 1, "teleport-low", 20),
                GroupReader("a", 0, "teleport-high", 21, casterLevel: 11), GroupReader("b", 1, "teleport-high", 9, casterLevel: 11),
                GroupReader("a", 0, "recall", 100, TeleportSpellKind.WordOfRecall), GroupReader("b", 1, "recall", 20, TeleportSpellKind.WordOfRecall)
            }).SpellActions;
            Assertions.Equal(3, rows.Count, "Each distinct spell/variant has one action.");
            Assertions.Equal("b", rows.Single(value => value.Source.ScrollGroupId == "teleport-low").Source.CasterId, "First variant chooses its best native chance.");
            Assertions.Equal("a", rows.Single(value => value.Source.ScrollGroupId == "teleport-high").Source.CasterId, "Another variant chooses independently.");
            Assertions.Equal("a", rows.Single(value => value.Source.Spell == TeleportSpellKind.WordOfRecall).Source.CasterId, "Recall uses its own native reader eligibility and chance.");
            Assertions.True(rows.Where(value => value.Source.Spell == TeleportSpellKind.Teleport).All(value => value.ScrollVariant > 0), "Only materially distinct choices need compact variant qualifiers.");
            Assertions.Equal(0, rows.Single(value => value.Source.Spell == TeleportSpellKind.WordOfRecall).ScrollVariant, "The sole Recall variant has no redundant qualifier.");
        }
        internal static void UnsupportedReaderComparisonStaysExplicit()
        {
            var known = GroupReader("known", 0, "variant", 15);
            var unknown = new TeleportCastSourceSnapshot("unknown", 1, "unknown", known.BookId, "Scroll", known.Spell,
                known.Kind, known.SpellLevel, known.CasterLevel, known.Uses, known.Facts,
                TeleportScrollActivationChance.Unsupported("unverified active effect"), "variant");
            var row = Compose(Point(), new[] { known, unknown }).SpellActions.Single();
            Assertions.False(row.ReaderResolved, "Unscored activation behavior cannot silently choose a heuristic reader.");
            int stock = row.Source.Uses;
            const string binding = "TeleportContextPresentation.ScrollReaderWarning(executable, TeleportationText.Get)";
            string runtimeDirectory = System.IO.Path.Combine(Environment.CurrentDirectory,
                "src", "KingmakerGunslinger", "Spells", "Teleportation");
            foreach (bool controllerFirst in new[] { true, false })
            {
                var cache = new System.Collections.Generic.Dictionary<string, string>();
                TeleportContextPresentation.Translate lookup = (key, english) =>
                {
                    if (!cache.ContainsKey(key)) cache.Add(key, english);
                    return cache[key];
                };
                foreach (bool controller in new[] { controllerFirst, !controllerFirst })
                {
                    string file = controller ? "WorldMapPointConsoleSpellActionRuntime.cs" : "WorldMapPointSpellActionRuntime.cs";
                    string source = System.IO.File.ReadAllText(System.IO.Path.Combine(runtimeDirectory, file));
                    Assertions.True(source.Contains(binding) && !source.Contains("ScrollReaderUnsupportedRow"),
                        file + " must use the shared lookup without a private fallback.");
                    string warning = TeleportContextPresentation.ScrollReaderWarning(row.ReaderResolved, lookup);
                    Assertions.Equal(RuntimeTesting.PlayerTextChecks.UnsupportedScrollReader, warning,
                        controller ? "Controller disabled row." : "Desktop disabled row.");
                    Assertions.False(RuntimeTesting.PlayerTextChecks.NoReader(warning), "A tied group differs from a missing reader.");
                    Assertions.Equal(stock, row.Source.Uses, "Displaying a disabled row spends nothing.");
                }
                Assertions.Equal("ScrollReaderUnsupportedRow", cache.Keys.Single(), "Both surfaces share one localization key.");
                Assertions.Equal("", TeleportContextPresentation.ScrollReaderWarning(true, lookup), "A resolved row clears its warning.");
            }
            var guaranteed = GroupReader("guaranteed", 2, "variant", 100);
            var resolved = Compose(Point(), new[] { known, unknown, guaranteed }).SpellActions.Single();
            Assertions.True(resolved.ReaderResolved && ReferenceEquals(guaranteed, resolved.Source), "A proven no-check success has the maximum possible activation chance.");
            Assertions.Equal(row.Key, resolved.Key, "Resolving current effects does not replace the UI identity.");

            // GS-AUD-0035. The group is still OFFERED when no best reader can
            // be bound - hiding it would conceal a scroll the player owns - and
            // ReaderResolved is what the destination panel reads to present the
            // row as visibly disabled with its reason, on both the desktop and
            // gamepad paths. So this flag is a UI contract, not only a cast
            // precondition: exactly one stable row, marked non-executable.
            Assertions.Equal(1, Compose(Point(), new[] { known, unknown })
                .SpellActions.Count(), "An unrankable group keeps exactly one stable row.");
            Assertions.True(row.Source != null,
                "A disabled row still names a concrete group source for its label.");
            // And the same group becomes executable again, without changing
            // identity, once a best reader can be bound - which is what lets the
            // panel re-enable the row on refresh rather than rebuild the list.
            Assertions.True(!row.ReaderResolved && resolved.ReaderResolved,
                "The same row identity must be able to move from disabled to executable.");
        }
    }

}
