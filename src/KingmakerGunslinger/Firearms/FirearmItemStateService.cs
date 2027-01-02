using System;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Validates exact firearm identity before any repository operation. This is the
    /// runtime service boundary that prevents native Heavy Crossbows and blueprints
    /// from accidentally receiving firearm state.
    /// </summary>
    internal sealed class FirearmItemStateService
    {
        private readonly IFirearmRuntimeItemResolver _resolver;
        private readonly IFirearmStateRepository _repository;

        internal FirearmItemStateService(
            IFirearmRuntimeItemResolver resolver,
            IFirearmStateRepository repository)
        {
            _resolver = resolver ?? throw new ArgumentNullException("resolver");
            _repository = repository ?? throw new ArgumentNullException("repository");
        }

        internal IFirearmStateRepository Repository
        {
            get { return _repository; }
        }

        internal bool TryGetOrCreate(
            object candidate,
            out FirearmItemStateSnapshot snapshot,
            out string rejectionReason)
        {
            ResolvedFirearmItem firearm;
            if (!_resolver.TryResolve(candidate, out firearm, out rejectionReason))
            {
                snapshot = null;
                return false;
            }

            snapshot = null;
            FirearmStateRepositorySnapshot state;
            try { state = _repository.GetOrCreate(firearm.ItemInstance); }
            catch (Exception exception)
            {
                if (!Unreadable(exception)) throw;
                rejectionReason = Unreadable(exception.Message);
                return false;
            }
            string mismatch = FirearmStateShape.Mismatch(firearm.Definition, state.State);
            if (mismatch != null)
            {
                rejectionReason = Unreadable(mismatch);
                return false;
            }
            snapshot = Join(firearm, state);
            rejectionReason = null;
            return true;
        }

        internal bool TryGetExisting(
            object candidate,
            out FirearmItemStateSnapshot snapshot,
            out string rejectionReason)
        {
            ResolvedFirearmItem firearm;
            if (!_resolver.TryResolve(candidate, out firearm, out rejectionReason))
            {
                snapshot = null;
                return false;
            }

            FirearmStateRepositorySnapshot repositorySnapshot;
            bool exists;
            try { exists = _repository.TryGet(firearm.ItemInstance, out repositorySnapshot); }
            catch (Exception exception)
            {
                if (!Unreadable(exception)) throw;
                snapshot = null;
                rejectionReason = Unreadable(exception.Message);
                return false;
            }
            string mismatch = exists ? FirearmStateShape.Mismatch(firearm.Definition, repositorySnapshot.State) : null;
            if (mismatch != null)
            {
                snapshot = null;
                rejectionReason = Unreadable(mismatch);
                return false;
            }
            if (!exists)
            {
                snapshot = null;
                rejectionReason = "The exact firearm item has no existing firearm-state entry.";
                return false;
            }

            snapshot = Join(firearm, repositorySnapshot);
            rejectionReason = null;
            return true;
        }

        internal FirearmItemStateSnapshot GetOrCreate(object candidate)
        {
            FirearmItemStateSnapshot snapshot;
            string reason;
            if (!TryGetOrCreate(candidate, out snapshot, out reason))
            {
                throw new InvalidOperationException(reason);
            }

            return snapshot;
        }

        internal FirearmItemStateSnapshot Set(
            object candidate,
            FirearmState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }

            ResolvedFirearmItem firearm = ResolveRequired(candidate);
            RequireShape(firearm, _repository.GetOrCreate(firearm.ItemInstance).State);
            return Join(firearm, _repository.Set(firearm.ItemInstance, RequireShape(firearm, state)));
        }

        internal FirearmItemStateSnapshot Transition(
            object candidate,
            Func<FirearmState, FirearmState> transition)
        {
            if (transition == null)
            {
                throw new ArgumentNullException("transition");
            }

            ResolvedFirearmItem firearm = ResolveRequired(candidate);
            return Join(
                firearm,
                _repository.Transition(firearm.ItemInstance,
                    current => RequireShape(firearm, transition(RequireShape(firearm, current)))));
        }

        /// <summary>Why this firearm's own saved record cannot be used, or null. The record itself is never changed here.</summary>
        internal string UnreadableReason(object candidate)
        {
            ResolvedFirearmItem firearm;
            FirearmItemStateSnapshot ignored;
            string reason;
            return !_resolver.TryResolve(candidate, out firearm, out reason) || TryGetOrCreate(candidate, out ignored, out reason) ? null : reason;
        }

        private static bool Unreadable(Exception exception)
        {
            return exception is System.IO.InvalidDataException || exception is NotSupportedException;
        }

        private static string Unreadable(string detail)
        {
            return "The firearm's saved load record cannot be read, so it can be neither fired nor reloaded: " + detail;
        }

        private static FirearmState RequireShape(ResolvedFirearmItem firearm, FirearmState state)
        {
            string mismatch = state == null ? null : FirearmStateShape.Mismatch(firearm.Definition, state);
            if (mismatch != null) throw new InvalidOperationException(Unreadable(mismatch));
            return state;
        }

        internal bool Forget(object candidate)
        {
            ResolvedFirearmItem firearm;
            string ignored;
            return _resolver.TryResolve(candidate, out firearm, out ignored) &&
                _repository.Remove(firearm.ItemInstance);
        }

        private ResolvedFirearmItem ResolveRequired(object candidate)
        {
            ResolvedFirearmItem firearm;
            string reason;
            if (!_resolver.TryResolve(candidate, out firearm, out reason))
            {
                throw new InvalidOperationException(reason);
            }

            return firearm;
        }

        private static FirearmItemStateSnapshot Join(
            ResolvedFirearmItem firearm,
            FirearmStateRepositorySnapshot repository)
        {
            return new FirearmItemStateSnapshot(firearm, repository);
        }
    }
}
