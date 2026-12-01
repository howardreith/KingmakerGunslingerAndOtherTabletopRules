using System;
using System.Collections.Generic;

namespace KmgLoaderCompatHarness
{
    internal enum SwallowReachEdge
    {
        CombatEntered,
        CombatExited,
        Swallowed
    }

    internal static class SwallowSaveTerminal
    {
        internal static bool Complete(bool callbackReceived, bool commitPending, bool loadPending)
        {
            return callbackReceived && !commitPending && !loadPending;
        }

        internal static bool CombatExitPrecedesSwallow(IEnumerable<SwallowReachEdge> edges)
        {
            bool outOfCombat = false;
            foreach (SwallowReachEdge edge in edges)
            {
                if (edge == SwallowReachEdge.Swallowed) return outOfCombat;
                outOfCombat = edge == SwallowReachEdge.CombatExited;
            }
            return false;
        }

        internal static bool ActivePayloadPreserved(bool activeBefore, bool activeAfter,
            bool sameInstance, bool correctOwner)
        {
            return activeBefore && activeAfter && sameInstance && correctOwner;
        }
    }

    internal sealed class SwallowTemporaryAbility<TAbility, TParameters> where TAbility : class
    {
        private readonly Func<TAbility> find;
        private readonly Action<TAbility> remove;
        private readonly Action<TAbility, TParameters> set;
        private readonly bool added;
        private readonly TParameters prior;

        internal SwallowTemporaryAbility(Func<TAbility> find, Func<TAbility> grant, Action<TAbility> remove,
            Func<TAbility, TParameters> get, Action<TAbility, TParameters> set)
        {
            this.find = find;
            this.remove = remove;
            this.set = set;
            TAbility existing = find();
            added = existing == null;
            Ability = existing ?? grant();
            if (Ability == null) throw new InvalidOperationException("The temporary Standard spell grant failed.");
            if (!added) prior = get(existing);
        }

        internal TAbility Ability { get; }

        internal void Release()
        {
            if (!ReferenceEquals(find(), Ability)) return;
            if (added) remove(Ability);
            else set(Ability, prior);
        }
    }
}
