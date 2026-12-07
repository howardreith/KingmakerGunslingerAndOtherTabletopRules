using Kingmaker.Items;
using Kingmaker.UnitLogic;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Live handling capabilities that change draw and holster costs. Each is read from the unit's current facts when the
    /// handling action happens, never cached across actions.
    /// </summary>
    internal static class FirearmHandlingCapabilities
    {
        /// <summary>Quick Draw (the provider's canonical feat, or this mod's fallback): drawing a weapon is free.</summary>
        internal static System.Func<UnitDescriptor, bool> QuickDrawSource { get; set; }

        /// <summary>Gun Twirling's passive benefit: holster a one-handed firearm for free with Quick Draw and 1 grit.</summary>
        internal static System.Func<UnitDescriptor, ItemEntityWeapon, bool> FreeFirearmHolsterSource { get; set; }

        internal static bool HasFreeWeaponDraw(UnitDescriptor unit)
        {
            System.Func<UnitDescriptor, bool> source = QuickDrawSource;
            return unit != null && source != null && source(unit);
        }

        /// <summary>Gun Twirling's passive benefit judged as if the unit had 1 grit (for planning a whole sequence).</summary>
        internal static System.Func<UnitDescriptor, ItemEntityWeapon, bool> FreeFirearmHolsterWithGritSource { get; set; }

        /// <summary>Whether the unit has a grit pool it can regain during a firing sequence (grit maximum above zero).</summary>
        internal static System.Func<UnitDescriptor, bool> CanRegainGritSource { get; set; }

        [System.ThreadStatic] private static int _planningDepth;

        /// <summary>
        /// While the returned scope is open on this thread, the free holster also counts when it needs only grit the unit
        /// can regain during the sequence (a firearm critical or killing blow). Used only to plan which scheduled attacks
        /// to keep; every handling action still reads the live state when it happens.
        /// </summary>
        internal static System.IDisposable PlanningSequence()
        {
            _planningDepth++;
            return new PlanningScope();
        }

        private sealed class PlanningScope : System.IDisposable
        {
            private bool _disposed;
            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _planningDepth--;
            }
        }

        /// <summary>Inside a planning scope, whether the unit can regain grit during the sequence it is planning.</summary>
        internal static bool PlanningWithRegainableGrit(UnitDescriptor unit)
        {
            System.Func<UnitDescriptor, bool> regain = CanRegainGritSource;
            return _planningDepth > 0 && unit != null && regain != null && regain(unit);
        }

        internal static bool HasFreeFirearmHolster(UnitDescriptor unit, ItemEntityWeapon firearm)
        {
            System.Func<UnitDescriptor, ItemEntityWeapon, bool> source = FreeFirearmHolsterSource;
            if (unit == null || firearm == null) return false;
            if (source != null && source(unit, firearm)) return true;
            if (_planningDepth <= 0) return false;
            System.Func<UnitDescriptor, ItemEntityWeapon, bool> withGrit = FreeFirearmHolsterWithGritSource;
            System.Func<UnitDescriptor, bool> regain = CanRegainGritSource;
            return withGrit != null && regain != null && regain(unit) && withGrit(unit, firearm);
        }
    }
}
