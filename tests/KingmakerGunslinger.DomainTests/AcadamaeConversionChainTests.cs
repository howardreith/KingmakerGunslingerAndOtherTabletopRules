using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Acadamae;

namespace KingmakerGunslinger.DomainTests
{
    internal static class AcadamaeConversionChainTests
    {
        /// <summary>Equality and hash follow the chain, as the engine's own ability does, so asking either on a cycle would never end.</summary>
        private sealed class Link
        {
            internal Link From;
            internal static int Reads, Comparisons;
            public override bool Equals(object other) { Comparisons++; throw new InvalidOperationException("compared by value"); }
            public override int GetHashCode() { Comparisons++; throw new InvalidOperationException("hashed by value"); }
        }

        private static readonly Func<Link, Link> Next = link => { Link.Reads++; return link.From; };

        private static AcadamaeChainState Collect(Link first, List<Link> links)
        {
            Link.Reads = Link.Comparisons = 0;
            AcadamaeChainState state = AcadamaeConversionChain.Collect(first, Next, links);
            Assertions.Equal(0, Link.Comparisons, "a link was compared or hashed by value");
            return state;
        }

        private static Link Chain(int length)
        {
            Link link = null;
            for (int index = 0; index < length; index++) link = new Link { From = link };
            return link;
        }

        internal static void ChainsAreCollectedInOrderOnce()
        {
            foreach (int length in new[] { 0, 1, 2, 5, AcadamaeConversionChain.MaximumLinks })
            {
                var links = new List<Link>();
                Link first = Chain(length);
                Assertions.Equal(AcadamaeChainState.Complete, Collect(first, links), "a finite chain of " + length + " was refused");
                Assertions.Equal(length, links.Count, "links of a chain of " + length);
                Assertions.Equal(length, Link.Reads, "each link is followed once");
                for (Link expected = first, seen = null; expected != null; expected = expected.From)
                {
                    seen = links[0];
                    links.RemoveAt(0);
                    Assertions.True(ReferenceEquals(expected, seen), "the chain changed its order");
                }
            }
        }

        internal static void CyclesAndLongChainsEnd()
        {
            for (int length = 1; length <= AcadamaeConversionChain.MaximumLinks; length++)
            {
                Link first = Chain(length), last = first;
                while (last.From != null) last = last.From;
                last.From = first;
                var links = new List<Link>();
                Assertions.Equal(AcadamaeChainState.Cyclic, Collect(first, links), "a cycle of " + length + " was not recognised");
                Assertions.Equal(length, links.Count, "links of a cycle of " + length);
            }
            var tail = new Link();
            tail.From = tail;
            var led = new List<Link>();
            Assertions.Equal(AcadamaeChainState.Cyclic, Collect(new Link { From = tail }, led), "a cycle behind a first link was not recognised");
            Assertions.Equal(2, led.Count, "links before the cycle closes");

            var many = new List<Link>();
            Assertions.Equal(AcadamaeChainState.Overlong, Collect(Chain(5000), many), "an overlong chain was not recognised");
            Assertions.Equal(AcadamaeConversionChain.MaximumLinks, many.Count, "an overlong chain is cut at the bound");
            Assertions.Equal(AcadamaeConversionChain.MaximumLinks, Link.Reads, "nothing past the bound is read");
        }

        internal static void ExplanationsAreClaimedBeforeTheyAreWritten()
        {
            var gate = new AcadamaeTraceGate();
            object spell = new object(), other = new object();
            int written = 0;
            for (int repeat = 0; repeat < 100; repeat++)
                if (gate.TryClaim(7, spell, new string("mode-disabled".ToCharArray()))) written++;
            Assertions.Equal(1, written, "one repeated explanation is written once");
            Assertions.True(gate.IsSpent(7, spell, "mode-disabled"), "a written explanation is spent");
            Assertions.False(gate.IsSpent(8, spell, "mode-disabled"), "another caster is a different explanation");
            Assertions.False(gate.IsSpent(7, other, "mode-disabled"), "another spell is a different explanation");
            Assertions.False(gate.IsSpent(7, spell, "not-prepared"), "another reason is a different explanation");
            Assertions.True(gate.TryClaim(7, null, null), "a missing spell must not throw");

            var full = new AcadamaeTraceGate();
            Assertions.Equal(AcadamaeTraceGate.Capacity,
                Enumerable.Range(0, 1000).Count(owner => full.TryClaim(owner, spell, "eligible")), "the total is bounded");
            Assertions.True(full.IsSpent(5000, other, "new"), "a full gate refuses everything, so the work can be left out");
            Assertions.False(full.TryClaim(5000, other, "new"), "a full gate admits nothing");
        }
    }
}
