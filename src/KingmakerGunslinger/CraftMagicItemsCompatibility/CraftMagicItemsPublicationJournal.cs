using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>
    /// Everything one registration puts into the crafting mod's own lists. The
    /// way back is noted before each change, so an error at any point takes
    /// back exactly what was added. Entries that were there before, or that
    /// something else added since, stay.
    /// </summary>
    internal sealed class CraftMagicItemsPublicationJournal
    {
        private readonly Stack<Action> _undo = new Stack<Action>();

        /// <summary>Adds an entry to a keyed list, and the key when it is
        /// missing. The provider's own method can do the adding.</summary>
        internal void AddToList(IDictionary index, object key, object value,
            Action add)
        {
            var list = index.Contains(key) ? index[key] as IList : null;
            if (list != null && Holds(list, value)) return;
            bool newKey = !index.Contains(key);
            _undo.Push(() =>
            {
                var now = index.Contains(key) ? index[key] as IList : null;
                if (now == null) return;
                for (int place = now.Count - 1; place >= 0; place--)
                    if (ReferenceEquals(now[place], value)) now.RemoveAt(place);
                if (newKey && now.Count == 0) index.Remove(key);
            });
            add();
        }

        /// <summary>Adds a key. False means that another value holds it.
        /// </summary>
        internal bool TryAddKey(IDictionary index, object key, object value)
        {
            if (index.Contains(key)) return ReferenceEquals(index[key], value);
            _undo.Push(() =>
            {
                if (index.Contains(key) && ReferenceEquals(index[key], value))
                    index.Remove(key);
            });
            index.Add(key, value);
            return true;
        }

        /// <summary>Notes that an array is about to be replaced by a longer
        /// one. If it was replaced again since, only the added rows go.
        /// </summary>
        internal void ReplacesArray(Func<Array> read, Action<Array> write,
            Array replacement)
        {
            Array original = read();
            object[] before = original == null ? new object[0] :
                original.Cast<object>().ToArray();
            object[] added = replacement.Cast<object>().Where(value =>
                !Holds(before, value)).ToArray();
            _undo.Push(() =>
            {
                Array now = read();
                if (now == null) return;
                if (ReferenceEquals(now, replacement))
                {
                    write(original);
                    return;
                }
                object[] kept = now.Cast<object>().Where(value =>
                    !Holds(added, value)).ToArray();
                if (kept.Length == now.Length) return;
                Array result = Array.CreateInstance(now.GetType()
                    .GetElementType(), kept.Length);
                for (int place = 0; place < kept.Length; place++)
                    result.SetValue(kept[place], place);
                write(result);
            });
        }

        /// <summary>Takes everything back, the last change first. One failed
        /// step does not stop the others; the errors are returned.</summary>
        internal Exception[] Rollback()
        {
            var errors = new List<Exception>();
            while (_undo.Count != 0)
                try { _undo.Pop()(); }
                catch (Exception exception) { errors.Add(exception); }
            return errors.ToArray();
        }

        private static bool Holds(IEnumerable list, object value)
        {
            return list.Cast<object>().Any(entry => ReferenceEquals(entry,
                value));
        }
    }
}
