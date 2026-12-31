using System;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// The course of one strike pose in time: the approach, the hold at the hit and the return. Time alone ends a strike, so a
    /// target whose body is missing, or never comes back, is let go at the same moment as any other. Nothing here reads the body.
    /// </summary>
    internal sealed class StrikeCourse<T> where T : class
    {
        private readonly bool _endsWhenWeightless;
        private float _startedAt = -1f, _impactAt = -1f, _releasedAt = -1f;
        private bool _wasHeld;

        /// <param name="endsWhenWeightless">The pose is over as soon as it has no weight, also in its first frame.</param>
        internal StrikeCourse(bool endsWhenWeightless) { _endsWhenWeightless = endsWhenWeightless; }

        internal T Target { get; private set; }

        internal void Begin(T target, float now)
        {
            End();
            Target = target;
            _startedAt = now;
        }

        /// <summary>The hit. It begins the strike if this one was not announced, or was announced against another target.</summary>
        /// <returns>True when a strike was begun here.</returns>
        internal bool Impact(T target, float now)
        {
            bool begun = Target == null || !ReferenceEquals(Target, target);
            if (begun) Begin(target, now);
            _impactAt = now;
            return begun;
        }

        /// <summary>How far the pose is applied now, from 0 to 1. Lets the target go when the strike is over.</summary>
        /// <param name="held">The attacker is attached to this target, which keeps the pose until it lets go.</param>
        internal float Weight(float now, bool held)
        {
            if (Target == null) return 0f;
            if (held)
            {
                _wasHeld = true;
                _releasedAt = -1f;
                return 1f;
            }
            float weight;
            if (_wasHeld)
            {
                if (_releasedAt < 0f) _releasedAt = now;
                weight = Math.Max(0f, 1f - (now - _releasedAt) / EagleAttackLungePolicy.ReturnSeconds);
            }
            else weight = EagleAttackLungePolicy.Weight(now - _startedAt, _impactAt < 0f ? -1f : now - _impactAt);
            if (weight <= 0f && (_endsWhenWeightless || _impactAt >= 0f || now - _startedAt >
                    EagleAttackLungePolicy.PreImpactLimitSeconds + EagleAttackLungePolicy.ReturnSeconds)) End();
            return weight;
        }

        internal void End()
        {
            Target = null;
            _startedAt = _impactAt = _releasedAt = -1f;
            _wasHeld = false;
        }
    }
}
