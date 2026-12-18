using System;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// The one question asked of the separate Kingmaker Flight mod, if it is there: how high does it hold this creature?
    /// The tentacles reach up from the floor, so a creature it holds in the air is outside. Read only. Without that mod, with
    /// another version of its method or after a failure, every creature stands on the ground as in the plain game.
    /// </summary>
    internal static class BlackTentaclesFlight
    {
        private static Func<UnitEntityData, float?> s_altitude;
        private static bool s_searched;

        internal static bool Bound { get { return s_altitude != null; } }

        internal static bool Airborne(UnitEntityData unit)
        {
            if (!s_searched)
            {
                s_searched = true;
                s_altitude = Bind(AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(value => value.GetName().Name == "KingmakerFlight"));
            }
            if (s_altitude == null) return false;
            try { return s_altitude(unit) > 0f; }
            catch (Exception exception)
            {
                s_altitude = null;
                BlackTentaclesRuntime.Report("flight.failed", "Kingmaker Flight did not answer; the tentacles treat every creature as grounded in this session.", exception);
                return false;
            }
        }

        internal static Func<UnitEntityData, float?> Bind(Assembly flight)
        {
            Type api = flight == null ? null : flight.GetType("KingmakerFlight.Native.FlightApi", false);
            MethodInfo method = api == null ? null : api.GetMethod("OwnedAltitude", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(UnitEntityData) }, null);
            return method == null || method.ReturnType != typeof(float?) ? null
                : (Func<UnitEntityData, float?>)Delegate.CreateDelegate(typeof(Func<UnitEntityData, float?>), method);
        }
    }
}
