using System;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// A question put to the game from a hook on a getter that finding the answer reads again. The mark is set before anything
    /// else is asked, so that a question inside the question ends at once, also when the first lookup is what asks it. A lookup
    /// that fails is reported and answers no. It never reaches the engine's getter, and the next question starts anew.
    /// </summary>
    internal static class GuardedQuestion
    {
        /// <param name="asking">The mark. One per thread, owned by the hook.</param>
        /// <param name="possible">The cheap test that usually ends the matter.</param>
        internal static bool Ask<T>(ref bool asking, T subject, Func<bool> possible, Func<T, bool> answer, Action<Exception> failed)
        {
            if (asking) return false;
            asking = true;
            try { return possible() && answer(subject); }
            catch (Exception exception) { failed(exception); return false; }
            finally { asking = false; }
        }
    }
}
