using System;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerGunslinger.ElementalRaces;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// Who is in the air. The tentacles reach up from the floor, so such a creature is outside. Two sources count: this
    /// project's own mechanical flight, the active and unsuppressed Wings of Air effect, and the altitude at which the separate
    /// Kingmaker Flight mod holds a creature, if that mod is there. Read only. Wings as a body part, the feature that can grant
    /// them, hover art and immunity to difficult ground prove nothing. Without either source a creature stands on the ground.
    /// </summary>
    internal static class BlackTentaclesFlight
    {
        private static Func<UnitEntityData, float?> s_altitude;
        private static bool s_searched;

        internal static bool Bound { get { return s_altitude != null; } }

        internal static bool Airborne(UnitEntityData unit)
        {
            if (AerialObserverFlightContract.HasExactFlight(unit.Descriptor, ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(AerialObserverFlightContract.CarrierGuid))) return true;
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
