using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Textures whose owner is gone but which something may still draw with. A texture is destroyed only in a tick whose own sweep
    /// found nothing that uses it. One that is still in use when its deadline passes is let go and never destroyed. One sweep
    /// answers for all waiting textures.
    /// </summary>
    internal sealed class TextureRetirementQueue<T> where T : class
    {
        private sealed class Entry
        {
            internal T Texture;
            internal float PromptUntil, Deadline;
        }

        private sealed class ByReference : IEqualityComparer<T>
        {
            public bool Equals(T left, T right) { return ReferenceEquals(left, right); }
            public int GetHashCode(T value) { return RuntimeHelpers.GetHashCode(value); }
        }

        internal const float DeadlineSeconds = 10f;
        // Nearly every texture is free one frame after its owner. For what is not, a look every frame would only repeat the answer.
        internal const float PromptSeconds = 0.25f;
        internal const float SpacingSeconds = 0.25f;

        private readonly List<Entry> _waiting = new List<Entry>();
        private float _nextSweep;

        internal int Outstanding { get { return _waiting.Count; } }
        internal int Sweeps { get; private set; }
        internal int Destroyed { get; private set; }
        internal int LeftInUse { get; private set; }

        internal void Add(T texture, float now)
        {
            if (texture == null) return;
            _waiting.Add(new Entry { Texture = texture, PromptUntil = now + PromptSeconds, Deadline = now + DeadlineSeconds });
            _nextSweep = now;
        }

        /// <param name="alive">False for a texture that something else has destroyed.</param>
        /// <param name="collectUsed">Adds to its second argument every texture of the first that anything still uses.</param>
        internal void Tick(float now, Func<T, bool> alive, Action<HashSet<T>, HashSet<T>> collectUsed, Action<T> destroy)
        {
            bool due = now >= _nextSweep;
            for (int index = _waiting.Count - 1; index >= 0; index--)
            {
                Entry entry = _waiting[index];
                if (!alive(entry.Texture)) _waiting.RemoveAt(index);
                else if (now <= entry.PromptUntil || now >= entry.Deadline) due = true;
            }
            if (!due || _waiting.Count == 0) return;

            var wanted = new HashSet<T>(new ByReference());
            var used = new HashSet<T>(new ByReference());
            foreach (Entry entry in _waiting) wanted.Add(entry.Texture);
            // A sweep that throws leaves every texture waiting.
            collectUsed(wanted, used);
            Sweeps++;
            _nextSweep = now + SpacingSeconds;
            for (int index = _waiting.Count - 1; index >= 0; index--)
            {
                Entry entry = _waiting[index];
                if (!used.Contains(entry.Texture))
                {
                    destroy(entry.Texture);
                    _waiting.RemoveAt(index);
                    Destroyed++;
                }
                else if (now >= entry.Deadline)
                {
                    _waiting.RemoveAt(index);
                    LeftInUse++;
                }
            }
        }
    }
}
