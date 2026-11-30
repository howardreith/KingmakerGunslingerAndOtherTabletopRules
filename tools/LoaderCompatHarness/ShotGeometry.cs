using System;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static class ShotGeometry
    {
        private const double MetersPerFoot = 0.3048;

        internal static JObject Measure(UnitEntityData shooter, UnitEntityData target, double centerMeters)
        {
            return new JObject
            {
                ["shooterPositionMeters"] = Point(shooter.Position),
                ["targetPositionMeters"] = Point(target.Position),
                ["shooterSize"] = shooter.Descriptor.State.Size.ToString(),
                ["targetSize"] = target.Descriptor.State.Size.ToString(),
                ["shooterCorpulenceMeters"] = shooter.Corpulence,
                ["targetCorpulenceMeters"] = target.Corpulence,
                ["centerFeet"] = Math.Round(centerMeters / MetersPerFoot, 4),
                ["edgeFeet"] = Math.Round(FiringDistanceObservation.EdgeMeters(centerMeters, shooter.Corpulence,
                    target.Corpulence) / MetersPerFoot, 4)
            };
        }

        internal static JArray Point(Vector3 point) => new JArray(point.x, point.y, point.z);
    }
}
