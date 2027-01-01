using System;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// Lets work that many callers ask for in one frame run once for each subject. It remembers the latest subject only and does not
    /// keep it alive, so subjects that take turns within a frame are done again rather than missed.
    /// </summary>
    internal sealed class OncePerFrame<T> where T : class
    {
        private readonly WeakReference _subject = new WeakReference(null);
        private int _frame = -1;

        internal bool Claim(T subject, int frame)
        {
            if (frame == _frame && ReferenceEquals(_subject.Target, subject)) return false;
            _frame = frame;
            _subject.Target = subject;
            return true;
        }
    }
}
