using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.DomainTests
{
    internal static class RecentNotesTests
    {
        private sealed class Foe { internal byte[] Area = new byte[1024]; }
        private sealed class Note { internal int Place; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference[] Fight(Action<Foe> remember)
        {
            var foes = Enumerable.Range(0, 5).Select(index => new Foe()).ToArray();
            foreach (Foe foe in foes) remember(foe);
            return foes.Select(foe => new WeakReference(foe)).ToArray();
        }

        private static int Alive(WeakReference[] foes)
        {
            for (int pass = 0; pass < 3; pass++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
            return foes.Count(foe => foe.IsAlive);
        }

        /// <summary>The party leaves the area and never threatens anybody again. The wielder lives on.</summary>
        internal static void AnAreaIsReleasedWithoutAnotherQuestion()
        {
            // As before: a dictionary by foe, cleaned only when somebody new is threatened.
            var kept = new Dictionary<Foe, Note>();
            WeakReference[] before = Fight(foe => kept[foe] = new Note());
            Assertions.Equal(5, Alive(before), "the dictionary holds the foes of an area that is gone");
            GC.KeepAlive(kept);

            var notes = new RecentNotes<Foe, Note>();
            WeakReference[] after = Fight(foe => notes.Write(foe, 10, 0.5));
            Assertions.Equal(5, notes.Kept, "five notes");
            Assertions.Equal(0, Alive(after), "nobody is held, although nothing was asked or cleaned");
            notes.Write(new Foe(), 10.1, 0.5);
            Assertions.Equal(1, notes.Kept, "the empty notes go with the next one");
            GC.KeepAlive(notes);
        }

        internal static void ADepartureFindsTheLastMoment()
        {
            var notes = new RecentNotes<Foe, Note>();
            Foe near = new Foe(), far = new Foe();
            Assertions.True(notes.Read(near, 10, 0.5) == null, "never threatened");
            notes.Write(near, 10, 0.5).Place = 3;
            Assertions.Equal(3, notes.Read(near, 10, 0.5).Place, "in the same moment");
            Assertions.Equal(3, notes.Read(near, 10.5, 0.5).Place, "and at the end of its time");
            Assertions.True(notes.Read(near, 10.51, 0.5) == null, "but not after it");
            Assertions.True(notes.Read(near, 9, 0.5) == null, "nor when an older save has set the clock back");
            Assertions.True(notes.Read(far, 10, 0.5) == null, "another foe has its own");
            notes.Write(near, 20, 0.5).Place = 4;
            notes.Write(far, 20.3, 0.5).Place = 5;
            Assertions.Equal(2, notes.Kept, "one note for each");
            Assertions.True(notes.Read(near, 20.4, 0.5).Place == 4 && notes.Read(far, 20.4, 0.5).Place == 5, "both can leave in the same moment");
            GC.KeepAlive(near);
            GC.KeepAlive(far);
        }
    }
}
