using Kingmaker;
using Kingmaker.EntitySystem.Entities;

namespace KingmakerGunslinger.Development
{
    /// <summary>
    /// The members of the live unit pool as an array, for a walk during which units may come or go. Repeated walks of an
    /// unchanged pool share one array. It is written again after any addition or removal, and nothing here keeps it alive.
    /// </summary>
    internal static class LiveUnits
    {
        private static readonly SetSelection<UnitEntityData> Everyone = new SetSelection<UnitEntityData>(unit => true);

        /// <summary>Read it, never write to it. It says who is in the pool and nothing about them.</summary>
        internal static UnitEntityData[] Snapshot() { return Everyone.Of(Game.Instance.State.Units.All); }
    }
}
