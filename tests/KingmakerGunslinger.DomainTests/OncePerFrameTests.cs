using System;
using System.Runtime.CompilerServices;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.DomainTests
{
    internal static class OncePerFrameTests
    {
        internal static void EachSubjectGetsItsTurn()
        {
            var turn = new OncePerFrame<object>();
            object first = new object(), second = new object();
            Assertions.True(turn.Claim(first, 0), "The first question of a session is answered.");
            for (int icon = 0; icon < 20; icon++) Assertions.False(turn.Claim(first, 0), "Another icon of the same frame asks nothing.");
            Assertions.True(turn.Claim(second, 0), "Another owner in the same frame has a turn.");
            Assertions.True(turn.Claim(first, 0), "Owners that alternate are asked again rather than missed.");
            Assertions.True(turn.Claim(first, 1), "The next frame asks again.");
            Assertions.True(turn.Claim(first, 0), "So does a frame count that went back.");
            WeakReference gone = Leave(turn);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assertions.False(gone.IsAlive, "A subject is not kept alive.");
            Assertions.True(turn.Claim(first, 7), "A subject that is gone blocks nobody.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference Leave(OncePerFrame<object> turn)
        {
            var subject = new object();
            turn.Claim(subject, 7);
            return new WeakReference(subject);
        }
    }
}
