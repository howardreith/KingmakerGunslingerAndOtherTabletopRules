using System;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using KingmakerGunslinger.ElementalRaces;
using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>The field's shape on real floors: the engine's cylinder is 100 m tall and ignores storeys.</summary>
    internal static class BlackTentaclesGround
    {
        /// <summary>Up to this height difference two points of one 20-foot field are taken as one storey.</summary>
        internal const float LevelMeters = 1.5f;
        private const int FloorMask = 0x200101; // the layers the native movement agent uses for its floor ray
        private static readonly RaycastHit[] Hits = new RaycastHit[24];

        /// <summary>Same storey: nearly level, or joined by a walkable slope or stair the engine can trace.</summary>
        internal static bool SameStorey(Vector3 centre, Vector3 point)
        {
            return Math.Abs(centre.y - point.y) <= LevelMeters || ElementalTreacherousGroundRuntime.SamePatchGround(centre, point);
        }

        /// <summary>The engine's own line of effect, from the field's centre.</summary>
        internal static bool Blocked(Vector3 centre, Vector3 point)
        {
            LineOfSightGeometry geometry = LineOfSightGeometry.Instance;
            return geometry != null && geometry.HasObstacle(centre, point);
        }

        /// <summary>The floor nearest in height to the point, within one storey. Creatures are not floors.</summary>
        internal static bool Floor(Vector3 point, out float height)
        {
            height = point.y;
            bool found = false;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 3f, Vector3.down, Hits, 8f, FloorMask);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.collider == null || hit.collider.GetComponentInParent<UnitEntityView>() != null) continue;
                if (found && Math.Abs(hit.point.y - point.y) >= Math.Abs(height - point.y)) continue;
                height = hit.point.y;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// A floor's surface passes within the tolerance of this very point. The ray is as short as the tolerance: a ray gives one hit
        /// for each collider, so a long one would stop at an upper storey that shares its collider with this floor.
        /// </summary>
        internal static bool OnFloor(Vector3 point, float tolerance)
        {
            int count = Physics.RaycastNonAlloc(point + Vector3.up * tolerance, Vector3.down, Hits, 2f * tolerance, FloorMask);
            for (int i = 0; i < count; i++)
                if (Hits[i].collider != null && Hits[i].collider.GetComponentInParent<UnitEntityView>() == null) return true;
            return false;
        }
    }
}
