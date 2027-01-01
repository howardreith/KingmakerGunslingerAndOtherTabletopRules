using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KingmakerGunslinger.Acadamae
{
    /// <summary>
    /// Admits each explanation once, and a bounded number in all, before its text is built. The owner is known by its hash
    /// only, so that nothing here keeps a creature alive.
    /// </summary>
    internal sealed class AcadamaeTraceGate
    {
        internal const int Capacity = 64;

        private struct Key : IEquatable<Key>
        {
            internal int Owner;
            internal object Subject;
            internal string Status;

            public bool Equals(Key other)
            {
                return Owner == other.Owner && ReferenceEquals(Subject, other.Subject) &&
                    string.Equals(Status, other.Status, StringComparison.Ordinal);
            }

            public override bool Equals(object other) { return other is Key && Equals((Key)other); }

            public override int GetHashCode()
            {
                return ((Owner * 397) ^ RuntimeHelpers.GetHashCode(Subject)) * 397 ^
                    (Status == null ? 0 : Status.GetHashCode());
            }
        }

        private readonly HashSet<Key> _admitted = new HashSet<Key>();

        /// <summary>True when a claim would be refused, so the work behind the explanation can be left out as well.</summary>
        internal bool IsSpent(int owner, object subject, string status)
        {
            lock (_admitted)
                return _admitted.Count >= Capacity ||
                    _admitted.Contains(new Key { Owner = owner, Subject = subject, Status = status });
        }

        internal bool TryClaim(int owner, object subject, string status)
        {
            lock (_admitted)
                return _admitted.Count < Capacity &&
                    _admitted.Add(new Key { Owner = owner, Subject = subject, Status = status });
        }
    }
}
