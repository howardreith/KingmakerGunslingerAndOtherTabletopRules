using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Acadamae;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The resolver as the cast hook uses it, over a scripted engine. Asking for a level, or whether a cast takes a full round,
    /// follows the chain as the game does, so on a cycle it fails here where the game would never return.
    /// </summary>
    internal static class AcadamaeInvocationResolverTests
    {
        private sealed class Book { internal bool Spontaneous; internal readonly List<Slot> Slots = new List<Slot>(); }
        private sealed class Slot { internal bool Available = true; internal Spell Spell; internal int Level; }

        private sealed class Spell
        {
            internal string Blueprint;
            internal Spell From;
            internal Book Book;
            internal Slot Bound;
            internal int Level;
            internal bool Summoning;
        }

        private sealed class Engine : IAcadamaeEngine<Spell, Book, Slot>
        {
            internal int Followed, Sources, Bindings;
            public Spell ConvertedFrom(Spell ability) { Sources++; return ability.From; }
            public Book Spellbook(Spell ability) { return ability.Book; }
            public bool IsSpontaneous(Book book) { return book.Spontaneous; }
            public bool HasBlueprint(Spell ability) { return ability.Blueprint != null; }
            public bool SameBlueprint(Spell left, Spell right) { return left.Blueprint == right.Blueprint; }
            public bool Summons(Spell ability) { return ability.Summoning; }
            public Slot BoundSlot(Spell ability) { return ability.Bound; }
            public void Bind(Spell ability, Slot slot) { Bindings++; ability.Bound = slot; }
            public Spell ReadySpell(Slot slot) { return slot.Available ? slot.Spell : null; }
            public IEnumerable<Slot> MemorizedSlots(Book book, int level) { return book.Slots.Where(slot => slot.Level == level); }
            public int SpellLevel(Spell ability) { return End(ability).Level; }
            public bool RequiresFullRound(Spell ability) { return End(ability).Summoning; }

            private Spell End(Spell ability)
            {
                Followed++;
                int steps = 0;
                while (ability.From != null)
                {
                    ability = ability.From;
                    if (++steps > 10000) throw new InvalidOperationException("the game would never return");
                }
                return ability;
            }
        }

        private static readonly int Limit = AcadamaeConversionChain.MaximumLinks;

        // The first is what the player ordered. The last is the prepared summon it was converted from, with its slot.
        private static Spell[] Chain(int length)
        {
            var book = new Book();
            Spell[] links = Enumerable.Range(0, length).Select(index => new Spell { Blueprint = "link" + index, Book = book, Level = 3 }).ToArray();
            for (int index = 0; index + 1 < length; index++) links[index].From = links[index + 1];
            links[length - 1].Summoning = true;
            book.Slots.Add(new Slot { Spell = new Spell { Blueprint = "other", Book = book, Level = 3 }, Level = 3 });
            book.Slots.Add(new Slot { Spell = links[length - 1], Level = 3 });
            return links;
        }

        private static AcadamaeInvocation<Spell, Book, Slot> Order(Engine engine, Spell ability, bool mode, out bool fullRound)
        {
            return new AcadamaeInvocationResolver<Spell, Book, Slot>(engine).ResolveForCast(ability, mode, out fullRound);
        }

        internal static void AnIncompleteChainAsksNothingAndBindsNothing()
        {
            var cases = new Dictionary<string, Tuple<Spell, AcadamaeChainState>>();
            cases["one link too many"] = Tuple.Create(Chain(Limit + 1)[0], AcadamaeChainState.Overlong);
            cases["far too long"] = Tuple.Create(Chain(5000)[0], AcadamaeChainState.Overlong);
            Spell[] own = Chain(1);
            own[0].From = own[0];
            cases["its own source"] = Tuple.Create(own[0], AcadamaeChainState.Cyclic);
            Spell[] whole = Chain(Limit);
            whole[Limit - 1].From = whole[0];
            cases["a cycle of the longest length"] = Tuple.Create(whole[0], AcadamaeChainState.Cyclic);
            // The walk ends before it can see the cycle. Its answer is the same as for any other chain without a known end.
            Spell[] beyond = Chain(Limit + 8);
            beyond[Limit + 7].From = beyond[Limit + 3];
            cases["a cycle past the bound"] = Tuple.Create(beyond[0], AcadamaeChainState.Overlong);
            foreach (KeyValuePair<string, Tuple<Spell, AcadamaeChainState>> row in cases)
            {
                Spell first = row.Value.Item1;
                var stale = new Slot { Spell = first, Level = 3 };
                foreach (Slot bound in new[] { null, stale })
                {
                    first.Bound = bound;
                    var engine = new Engine();
                    bool fullRound;
                    AcadamaeInvocation<Spell, Book, Slot> found = Order(engine, first, true, out fullRound);
                    Assertions.Equal(row.Value.Item2, found.ChainState, row.Key);
                    Assertions.Equal(0, engine.Followed, row.Key + ": the engine is asked nothing that follows the chain");
                    Assertions.Equal(0, engine.Bindings, row.Key + ": no slot is bound");
                    Assertions.True(ReferenceEquals(bound, first.Bound), row.Key + ": and none is replaced");
                    Assertions.True(!found.IsResolved && !found.IsPrepared && !fullRound && found.Slot == null && found.SpellLevel < 0, row.Key + " is refused");
                    Assertions.True(engine.Sources <= Limit && found.Chain.Count <= Limit, row.Key + ": the walk and its text are bounded");
                }
            }
        }

        /// <summary>
        /// The order's own chain ends, but the slot holds another object of the same spell and book whose chain does not, or may not.
        /// Such a slot pays for nothing, and nothing that follows its chain is asked.
        /// </summary>
        internal static void ASlotWhoseSpellHasNoKnownEndPaysForNothing()
        {
            foreach (string kind in new[] { "its own source", "a cycle of two", "a cycle past the bound", "one link too many" })
                foreach (bool bound in new[] { false, true })
                    foreach (bool fallback in new[] { false, true })
                        foreach (bool mode in new[] { false, true })
                        {
                            string name = kind + (bound ? ", bound" : ", memorized") + (fallback ? ", with a good slot after it" : "") + (mode ? ", mode on" : ", mode off");
                            Spell[] order = Chain(2);
                            Book book = order[0].Book;
                            Slot bad = book.Slots[1];
                            bad.Spell = Unsafe(kind, order[1], book);
                            if (bound) order[0].Bound = bad;
                            Slot good = null;
                            if (fallback) book.Slots.Add(good = new Slot { Level = 3, Spell = new Spell { Blueprint = order[1].Blueprint, Book = book, Level = 3, Summoning = true } });
                            var engine = new Engine();
                            bool fullRound;
                            AcadamaeInvocation<Spell, Book, Slot> found = Order(engine, order[0], mode, out fullRound);
                            Assertions.True(found.IsResolved && fullRound, name + ": the order itself is sound");
                            Assertions.Equal(3, found.SpellLevel, name + ": and has its own level");
                            Assertions.Equal(fallback, found.IsPrepared, name + ": only a sound slot pays");
                            Assertions.True(ReferenceEquals(good, found.Slot), name + ": the slot");
                            if (fallback) Assertions.True(ReferenceEquals(good.Spell, found.Canonical), name + ": a distinct sound object of the same spell is accepted");
                            Assertions.Equal(fallback && mode && !bound ? 1 : 0, engine.Bindings, name + ": bindings");
                            Assertions.True(ReferenceEquals(bound ? bad : mode ? good : null, order[0].Bound), name + ": what is bound is left to its owner");
                        }

            // An unsafe spell of another blueprint is no candidate, and is not even walked.
            Spell[] plain = Chain(2);
            Spell stranger = plain[0].Book.Slots[0].Spell;
            stranger.From = stranger;
            bool full;
            Assertions.True(Order(new Engine(), plain[0], true, out full).IsPrepared, "a broken stranger in the book does no harm");
        }

        private static Spell Unsafe(string kind, Spell like, Book book)
        {
            Func<Spell> link = () => new Spell { Blueprint = like.Blueprint, Book = book, Level = 3, Summoning = true };
            if (kind == "its own source") { Spell own = link(); own.From = own; return own; }
            if (kind == "a cycle of two") { Spell one = link(), other = link(); one.From = other; other.From = one; return one; }
            Spell[] links = Enumerable.Range(0, kind == "one link too many" ? Limit + 1 : Limit + 8).Select(index => link()).ToArray();
            for (int index = 0; index + 1 < links.Length; index++) links[index].From = links[index + 1];
            if (kind == "a cycle past the bound") links[links.Length - 1].From = links[Limit + 3];
            return links[0];
        }

        internal static void ACompleteChainBindsTheSlotThatPays()
        {
            foreach (int length in new[] { 1, 2, Limit })
            {
                Spell[] links = Chain(length);
                Slot expected = links[0].Book.Slots[1];
                var engine = new Engine();
                bool fullRound;
                AcadamaeInvocation<Spell, Book, Slot> found = Order(engine, links[0], true, out fullRound);
                Assertions.True(found.IsResolved && found.IsPrepared && found.IsSummoning && fullRound, length + " links are a prepared full-round summon");
                Assertions.Equal(3, found.SpellLevel, "its level");
                Assertions.True(ReferenceEquals(expected, found.Slot) && ReferenceEquals(expected, links[0].Bound), "the slot is bound to the order");
                Assertions.True(ReferenceEquals(links[length - 1], found.Canonical), "the prepared spell itself");
                Assertions.Equal(1, engine.Bindings, "once");
                Assertions.Equal("converted-chain-param", found.SlotResolution, "the second look reads the binding");
            }

            // The mode off: nothing is bound, the cast is still described.
            Spell[] off = Chain(2);
            bool full;
            Assertions.True(Order(new Engine(), off[0], false, out full).IsPrepared && full && off[0].Bound == null, "without the mode nothing is bound");

            // The bound slot has since been prepared with another spell. A second slot with this spell pays instead.
            Spell[] moved = Chain(2);
            Slot first = moved[0].Book.Slots[1], second = new Slot { Spell = moved[1], Level = 3 };
            moved[0].Bound = first;
            first.Spell = new Spell { Blueprint = "other", Book = moved[0].Book, Level = 3 };
            moved[0].Book.Slots.Add(second);
            var asked = new Engine();
            AcadamaeInvocation<Spell, Book, Slot> again = Order(asked, moved[0], true, out full);
            Assertions.True(ReferenceEquals(second, again.Slot), "the slot that holds the spell now");
            Assertions.Equal("memorized-blueprint-identity", again.SlotResolution, "found among the prepared ones");
            Assertions.Equal(0, asked.Bindings, "an existing binding is left to its owner");
            second.Available = false;
            Assertions.False(Order(new Engine(), moved[0], true, out full).IsPrepared, "a spent slot pays for nothing");

            // Spontaneous casters have no slot to bind.
            Spell[] free = Chain(2);
            free[0].Book.Spontaneous = true;
            var spontaneous = new Engine();
            Assertions.True(Order(spontaneous, free[0], true, out full).IsResolved && spontaneous.Bindings == 0, "a spontaneous spell binds nothing");
        }
    }
}
