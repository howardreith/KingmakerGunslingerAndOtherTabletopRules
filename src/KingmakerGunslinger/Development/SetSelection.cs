using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// The change counter that a <see cref="HashSet{T}"/> keeps to protect its own enumerators. Every addition, removal and clear
    /// moves it on, so an equal counter on the same set object proves that the members are the same. Counting members would not:
    /// one can leave and another arrive within a tick.
    /// </summary>
    internal static class SetGeneration<T>
    {
        /// <summary>Reads the counter without boxing, or null where this runtime has none that behaves as described.</summary>
        internal static readonly Func<HashSet<T>, int> Read = Bind();

        private static Func<HashSet<T>, int> Bind()
        {
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                // Mono, as shipped with the game, and the .NET Framework, which runs the tests.
                FieldInfo field = typeof(HashSet<T>).GetField("_version", flags) ?? typeof(HashSet<T>).GetField("m_version", flags);
                if (field == null || field.FieldType != typeof(int)) return null;
                var method = new DynamicMethod("KmgSetGeneration", typeof(int), new[] { typeof(HashSet<T>) }, typeof(HashSet<T>), true);
                ILGenerator il = method.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, field);
                il.Emit(OpCodes.Ret);
                var read = (Func<HashSet<T>, int>)method.CreateDelegate(typeof(Func<HashSet<T>, int>));
                return Counts(read) ? read : null;
            }
            catch (Exception) { return null; }
        }

        // The name alone proves nothing. Try the changes that the engine's entity pools make, on a set of our own.
        private static bool Counts(Func<HashSet<T>, int> read)
        {
            var set = new HashSet<T>();
            int empty = read(set);
            if (!set.Add(default(T)) || read(set) == empty) return false;
            int one = read(set);
            if (set.Add(default(T)) || !set.Contains(default(T)) || read(set) != one) return false;
            if (!set.Remove(default(T)) || read(set) == one || read(set) == empty) return false;
            int removed = read(set);
            set.Add(default(T));
            int again = read(set);
            if (again == removed || again == one) return false;
            set.Clear();
            return read(set) != again;
        }
    }

    /// <summary>
    /// The members of a live engine set that belong to one kind. The set is walked again only after it has changed. Where the
    /// change counter is unavailable every question walks the set, as before.
    /// <para>The test must depend on nothing that can change while a member stays in the set, such as its blueprint. Never ask it
    /// about a condition, position, hold or buff. Nothing here keeps the set or its members alive.</para>
    /// </summary>
    internal sealed class SetSelection<T> where T : class
    {
        private sealed class Snapshot
        {
            internal WeakReference Set, Chosen;
            internal int Generation;
            internal bool None;
        }

        private readonly Func<T, bool> _belongs;
        private readonly Func<HashSet<T>, int> _generation;
        private Snapshot _latest; // replaced whole, never edited

        internal SetSelection(Func<T, bool> belongs) : this(belongs, SetGeneration<T>.Read) { }

        internal SetSelection(Func<T, bool> belongs, Func<HashSet<T>, int> generation)
        {
            if (belongs == null) throw new ArgumentNullException("belongs");
            _belongs = belongs;
            _generation = generation;
        }

        /// <summary>For a change of the test itself.</summary>
        internal void Forget() { _latest = null; }

        internal bool Any(HashSet<T> set)
        {
            if (set == null) return false;
            if (_generation == null)
            {
                foreach (T member in set) if (_belongs(member)) return true;
                return false;
            }
            Snapshot latest = _latest;
            return Current(latest, set) ? !latest.None : Walk(set).Length != 0;
        }

        /// <summary>In the set's own order. The array is shared: read it, never write to it.</summary>
        internal T[] Of(HashSet<T> set)
        {
            if (set == null) return Array.Empty<T>();
            Snapshot latest = _latest;
            if (_generation != null && Current(latest, set))
            {
                if (latest.None) return Array.Empty<T>();
                var chosen = latest.Chosen.Target as T[];
                if (chosen != null) return chosen;
            }
            return Walk(set);
        }

        private bool Current(Snapshot latest, HashSet<T> set)
        {
            return latest != null && latest.Generation == _generation(set) && ReferenceEquals(latest.Set.Target, set);
        }

        private T[] Walk(HashSet<T> set)
        {
            _latest = null; // a test that throws leaves nothing behind
            int generation = _generation == null ? 0 : _generation(set);
            List<T> found = null;
            foreach (T member in set)
            {
                if (!_belongs(member)) continue;
                if (found == null) found = new List<T>();
                found.Add(member);
            }
            T[] chosen = found == null ? Array.Empty<T>() : found.ToArray();
            if (_generation != null)
                _latest = new Snapshot
                {
                    Set = new WeakReference(set), Generation = generation, None = found == null,
                    Chosen = found == null ? null : new WeakReference(chosen)
                };
            return chosen;
        }
    }
}
