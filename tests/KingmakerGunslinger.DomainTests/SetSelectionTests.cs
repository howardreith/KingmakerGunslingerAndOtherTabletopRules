using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>The index behind the Black Tentacles field questions. Every case also runs without the change counter.</summary>
    internal static class SetSelectionTests
    {
        private sealed class Member
        {
            internal readonly bool Field;
            internal Member(bool field) { Field = field; }
        }

        private static int s_visits;
        private static bool IsField(Member member) { s_visits++; return member != null && member.Field; }

        private static int Visits(Action body)
        {
            s_visits = 0;
            body();
            return s_visits;
        }

        internal static void CounterFollowsEveryChange()
        {
            Func<HashSet<Member>, int> read = SetGeneration<Member>.Read;
            Assertions.True(read != null, "this runtime has the counter");
            var set = new HashSet<Member>();
            Member a = new Member(true), b = new Member(true);
            var seen = new HashSet<int> { read(set) };
            foreach (Action change in new Action[] { () => set.Add(a), () => set.Remove(a), () => set.Add(b), () => set.Clear(), () => set.Add(a),
                () => { set.Remove(a); set.Add(b); }, () => set.RemoveWhere(value => true), () => set.UnionWith(new[] { a, b }) })
            {
                change();
                Assertions.True(seen.Add(read(set)), "a change gives a counter not seen before");
            }
            int before = read(set);
            Assertions.False(set.Add(a), "already there");
            Assertions.Equal(before, read(set), "a refused addition changes nothing");
        }

        internal static void KnownEmptyVisitsNothing()
        {
            var set = new HashSet<Member>(Enumerable.Range(0, 30).Select(i => new Member(false)));
            var index = new SetSelection<Member>(IsField);
            Assertions.Equal(30, Visits(() => Assertions.False(index.Any(set), "none")), "the first question walks the set once");
            Assertions.Equal(0, Visits(() =>
            {
                for (int i = 0; i < 1000; i++) if (index.Any(set) || index.Of(set).Length != 0) throw new InvalidOperationException("none");
            }), "later questions visit no member");
            Assertions.True(ReferenceEquals(index.Of(set), index.Of(set)), "and build no array");
        }

        internal static void AChangeIsSeenAtOnce()
        {
            foreach (bool counted in new[] { true, false })
            {
                var index = new SetSelection<Member>(IsField, counted ? SetGeneration<Member>.Read : null);
                Member plain = new Member(false), first = new Member(true), second = new Member(true);
                var set = new HashSet<Member> { plain };
                Assertions.False(index.Any(set), "none yet");
                set.Add(first);
                Assertions.True(index.Any(set), "a new field in the same tick");
                Assertions.True(ReferenceEquals(first, index.Of(set).Single()), "is the one returned");
                // The number of members stays the same.
                set.Remove(first);
                set.Add(second);
                Assertions.True(ReferenceEquals(second, index.Of(set).Single()), "a replacement of equal count");
                set.Remove(second);
                set.Add(new Member(false));
                Assertions.False(index.Any(set), "the last field gone, an unrelated area in its place");
                Assertions.Equal(0, index.Of(set).Length, "and none returned");
                set.Add(first);
                set.Add(second);
                Assertions.True(index.Of(set).SequenceEqual(set.Where(member => member.Field)), "several, in the set's own order");
                set.Clear();
                Assertions.False(index.Any(set), "a cleared world");
            }
        }

        internal static void AnotherWorldIsNeverMistakenForThisOne()
        {
            var index = new SetSelection<Member>(IsField);
            var old = new HashSet<Member> { new Member(false) };
            var loaded = new HashSet<Member> { new Member(true) };
            Assertions.Equal(SetGeneration<Member>.Read(old), SetGeneration<Member>.Read(loaded), "both counters are equal");
            Assertions.False(index.Any(old), "the old world has none");
            Assertions.True(index.Any(loaded), "the loaded world has one");
            Assertions.False(index.Any(old), "and back");
            Assertions.False(index.Any(null), "no world");
            Assertions.Equal(0, index.Of(null).Length, "no world, no fields");
        }

        internal static void AFailedWalkLeavesNothingBehind()
        {
            bool fail = false, field = true;
            var index = new SetSelection<Member>(member => { if (fail) throw new InvalidOperationException("probe"); return field; });
            var set = new HashSet<Member> { new Member(false) };
            Assertions.True(index.Any(set), "found");
            set.Add(new Member(false));
            fail = true;
            bool thrown = false;
            try { index.Any(set); }
            catch (InvalidOperationException) { thrown = true; }
            Assertions.True(thrown, "the failure reaches the caller");
            fail = false;
            Assertions.Equal(2, index.Of(set).Length, "the next question walks the set again");
            field = false;
            index.Forget();
            Assertions.False(index.Any(set), "a new test is asked anew");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference Ask(SetSelection<Member> index)
        {
            var member = new Member(true);
            Assertions.True(index.Any(new HashSet<Member> { member }), "found");
            return new WeakReference(member);
        }

        internal static void AnUnloadedWorldIsNotKeptAlive()
        {
            var index = new SetSelection<Member>(IsField);
            WeakReference member = Ask(index);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assertions.False(member.IsAlive, "the index does not hold a field of a world that is gone");
            GC.KeepAlive(index);
            // The array can be collected while its world lives on. It is then built again.
            var set = new HashSet<Member> { new Member(true) };
            Assertions.Equal(1, index.Of(set).Length, "found");
            GC.Collect();
            Assertions.Equal(1, index.Of(set).Length, "found again after a collection");
        }
    }
}
