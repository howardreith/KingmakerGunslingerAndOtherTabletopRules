using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>The registry owns newly created blueprints. This synchronous journal owns writes to existing objects
    /// and runtime pointers. Remember the original references before invoking even a fallible setter.</summary>
    internal sealed class RegistrationJournal
    {
        private readonly Stack<Action> _undo = new Stack<Action>();

        internal void Assign<T>(T previous, Action<T> setter, T next)
        {
            _undo.Push(() => setter(previous));
            setter(next);
        }

        /// <summary>For a write that is not a plain assignment. Register the undo before making the change.</summary>
        internal void OnRollback(Action undo)
        {
            _undo.Push(undo);
        }

        // Work on the two catalogs independently. Preserve the order and multiplicity of unrelated entries.
        internal static T[] Choices<T>(T[] current, bool publish, params T[] owned) where T : class
        {
            var result = new List<T>(current ?? Array.Empty<T>());
            result.RemoveAll(entry => Array.Exists(owned, choice => ReferenceEquals(entry, choice)));
            if (publish)
                foreach (var choice in owned)
                    if (!result.Exists(entry => ReferenceEquals(entry, choice))) result.Add(choice);
            return result.ToArray();
        }

        // All foreign rows, including opaque provider entries, retain their order and identity.
        internal static T[] Archetypes<T>(T[] before, T own, bool publish, Func<T, string> identity,
            Predicate<T> combined) where T : class
        {
            var entries = new List<T>();
            foreach (T value in before)
            {
                if (ReferenceEquals(value, null))
                    throw new InvalidOperationException("The Alchemist archetype catalog contains a null identity.");
                if (ReferenceEquals(value, own)) continue;
                if (string.Equals(identity(value), identity(own), StringComparison.Ordinal))
                    throw new InvalidOperationException("The Alchemist archetype catalog contains a foreign Gun Chemist GUID.");
                entries.Add(value);
            }
            if (publish)
            {
                int boundary = entries.FindIndex(combined);
                entries.Insert(boundary < 0 ? entries.Count : boundary, own);
            }
            return entries.ToArray();
        }

        internal static void Run(Action rollbackRegistry, Action<RegistrationJournal> register)
        {
            var changes = new RegistrationJournal();
            changes._undo.Push(rollbackRegistry);
            try
            {
                register(changes);
            }
            catch (Exception failure)
            {
                var errors = new List<Exception> { failure };
                while (changes._undo.Count != 0)
                {
                    try { changes._undo.Pop()(); }
                    catch (Exception error) { errors.Add(error); }
                }
                if (errors.Count > 1) throw new AggregateException("Gun Chemist registration and rollback failed.", errors);
                throw;
            }
            changes._undo.Clear();
        }
    }
}
