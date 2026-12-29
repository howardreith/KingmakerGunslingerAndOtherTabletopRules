using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// Answers that follow from something another mod could still edit in place, where the edit cannot be seen from outside. Each
    /// one is worked out again after a number of frames, and at once when its stamp is another object. What only shows a state may
    /// use a kept answer. What acts on it asks for a new one, which then replaces the kept one.
    /// </summary>
    internal sealed class TimedAnswers<TSubject, TAnswer> where TSubject : class
    {
        private struct Answer { internal object Stamp; internal int Frame; internal TAnswer Value; }

        private readonly Dictionary<TSubject, Answer> _answers = new Dictionary<TSubject, Answer>();
        private readonly Func<TSubject, object> _stamp;
        private readonly Func<TSubject, TAnswer> _find;
        private readonly int _frames;

        internal TimedAnswers(Func<TSubject, object> stamp, Func<TSubject, TAnswer> find, int frames)
        {
            _stamp = stamp ?? throw new ArgumentNullException("stamp");
            _find = find ?? throw new ArgumentNullException("find");
            _frames = frames;
        }

        internal TAnswer Kept(TSubject subject, int frame)
        {
            Answer known;
            // The distance, so that a counter that starts again does not keep an answer for good.
            return _answers.TryGetValue(subject, out known) && ReferenceEquals(known.Stamp, _stamp(subject)) &&
                Math.Abs((long)frame - known.Frame) < _frames ? known.Value : Fresh(subject, frame);
        }

        internal TAnswer Fresh(TSubject subject, int frame)
        {
            object stamp = _stamp(subject);
            TAnswer value = _find(subject);
            _answers[subject] = new Answer { Stamp = stamp, Frame = frame, Value = value };
            return value;
        }

        internal void Forget() { _answers.Clear(); }
    }
}
