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
