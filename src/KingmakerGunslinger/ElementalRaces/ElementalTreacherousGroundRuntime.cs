using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Pathfinding;
using UnityEngine;

namespace KingmakerGunslinger.ElementalRaces
{
    internal struct ElementalGroundPoint
    {
        internal NavGraph Graph;
        internal TriangleMeshNode Node;
        internal Vector3 Position;
    }

    // Owner-delegated CRPG adaptation: actual walkable ground, including built
    // floors. This does not classify material or claim that navigation is earth.
    internal static class ElementalTreacherousGroundRuntime
    {
        // Contact tolerance for native millimetre-quantized triangles. Never
        // project an arbitrary height or a point outside the triangle footprint.
        internal const float ContactToleranceMeters = .1f;
        // For this ability, ground is a real floor with walkable triangles straight above or below it. Creatures, clicks and effects rest
        // on the floor's colliders; the triangles of an authored area only follow them, in one hall up to 0.8 m higher or lower. Storeys are
        // farther apart than this.
        internal const float WalkableOffsetMeters = 1f;
        // How far a place may lie above its floor. A creature can hover a little after a save is loaded, until it moves (0.45 m was
        // measured), and a click on it aims at its place. Below the floor only the contact tolerance counts.
        internal const float HoverMeters = .5f;
        private const int FloorMask = 0x200101; // the layers the native movement agent uses for its floor ray
        private static readonly RaycastHit[] Hits = new RaycastHit[24];
        private const float EndpointToleranceMeters = .005f;

        internal static bool TryTarget(UnitEntityData caster, TargetWrapper target,
            BlueprintAbility ability, out ElementalGroundPoint ground, out Vector3 floor)
        {
            ground = default(ElementalGroundPoint);
            floor = default(Vector3);
            if (caster == null || caster.View == null || caster.Descriptor.State.IsDead ||
                target == null || target.Unit != null || ability == null ||
                ability.Range != AbilityRange.Touch || ability.Type != AbilityType.Supernatural)
                return false;
            ElementalGroundPoint origin;
            if (!TryStanding(caster.Position, out origin) || !TryFloor(target.Point, out floor) ||
                !TryWalkable(floor, out ground)) return false;
            // Use the actual native touch command's distance, including the
            // caster's current size. No spell range or metamagic is introduced.
            float reach = new AbilityData(ability, caster.Descriptor).GetApproachDistance();
            return ElementalTreacherousPolicy.Eligible(true, Finite(reach) && reach >= 0 &&
                Vector3.Distance(caster.Position, floor) <= reach,
                LineOfSightGeometry.Instance != null &&
                !LineOfSightGeometry.Instance.HasObstacle(caster.Position, floor, 0),
                ConnectedSurface(origin, ground));
        }

        // Whether someone at this position stands on the patch's ground.
        internal static bool OnPatch(Vector3 patch, Vector3 position)
        {
            ElementalGroundPoint first, second;
            return TryStanding(patch, out first) && TryStanding(position, out second) && ConnectedSurface(first, second);
        }

        // The ground of someone who stands or hovers at this position. Where the area has no floor collider, the walkable triangle itself counts.
        internal static bool TryStanding(Vector3 position, out ElementalGroundPoint ground)
        {
            Vector3 floor;
            return TryFloor(position, out floor) ? TryWalkable(floor, out ground) : TryGround(position, out ground);
        }

        // The floor nearest to this very point. The ray starts only a little above it: a ray gives one hit for each collider, so a long
        // one would stop at an upper storey that shares its collider with this floor. Creatures are not floors.
        internal static bool TryFloor(Vector3 point, out Vector3 floor)
        {
            floor = point;
            if (!Finite(point)) return false;
            bool found = false;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * ContactToleranceMeters, Vector3.down, Hits,
                ContactToleranceMeters + HoverMeters, FloorMask);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.collider == null || hit.collider.GetComponentInParent<UnitEntityView>() != null) continue;
                if (found && Math.Abs(hit.point.y - point.y) >= Math.Abs(floor.y - point.y)) continue;
                floor = new Vector3(point.x, hit.point.y, point.z);
                found = true;
            }
            return found;
        }

        // The walkable triangle straight above or below this floor that is nearest in height.
        internal static bool TryWalkable(Vector3 floor, out ElementalGroundPoint ground)
        {
            ground = default(ElementalGroundPoint);
            if (!Finite(floor) || AstarPath.active == null || AstarPath.active.graphs == null) return false;
            var column = new Column(floor);
            foreach (NavGraph graph in AstarPath.active.graphs)
            {
                if (!(graph is IRaycastableGraph)) continue;
                TriangleMeshNode before = column.Node;
                var mesh = graph as NavMeshGraph;
                var recast = graph as RecastGraph;
                if (mesh != null && mesh.bbTree != null) mesh.bbTree.QueryInside(floor, column);
                else if (recast != null && recast.GetTiles() != null)
                    foreach (var tile in recast.GetTiles())
                        if (tile != null && tile.bbTree != null) tile.bbTree.QueryInside(floor, column);
                if (!ReferenceEquals(before, column.Node))
                    ground = new ElementalGroundPoint { Graph = graph, Node = column.Node, Position = column.Contact };
            }
            return ground.Node != null;
        }

        // The native query asks this for every triangle whose outline, seen from above, contains the point. It never takes one, so it is
        // shown them all; a nearer triangle beside the point is not among them.
        private sealed class Column : NNConstraint
        {
            private readonly Vector3 _floor;
            private float _error = WalkableOffsetMeters;
            internal TriangleMeshNode Node;
            internal Vector3 Contact;
            internal Column(Vector3 floor) { _floor = floor; }
            public override bool Suitable(GraphNode node)
            {
                var triangle = node as TriangleMeshNode;
                if (triangle == null || !triangle.Walkable) return false;
                Vector3 contact = Straight(triangle, _floor);
                float error = Math.Abs(contact.y - _floor.y);
                if (!Finite(contact) || error > _error || (Node != null && error == _error)) return false;
                _error = error;
                Node = triangle;
                Contact = contact;
                return false;
            }
        }

        // The point of the triangle's plane straight above or below. On a slope that is not the closest one.
        private static Vector3 Straight(TriangleMeshNode node, Vector3 point)
        {
            Vector3 a = (Vector3)node.GetVertex(0), b = (Vector3)node.GetVertex(1), c = (Vector3)node.GetVertex(2);
            Vector3 normal = Vector3.Cross(b - a, c - a);
            return Math.Abs(normal.y) < 1e-6f ? new Vector3(float.NaN, 0, 0) : new Vector3(point.x,
                a.y - (normal.x * (point.x - a.x) + normal.z * (point.z - a.z)) / normal.y, point.z);
        }

        // Contact with a walkable triangle itself. Black Tentacles asks this for slopes and stairs.
        internal static bool SamePatchGround(Vector3 center, Vector3 position)
        {
            ElementalGroundPoint first, second;
            return TryGround(center, out first) && TryGround(position, out second) &&
                ConnectedSurface(first, second);
        }

        internal static bool TryGround(Vector3 point, out ElementalGroundPoint ground)
        {
            ground = default(ElementalGroundPoint);
            if (!Finite(point) || AstarPath.active == null || AstarPath.active.graphs == null) return false;
            // This constraint is request-owned. The native shared constraint,
            // graph flags, navigation and audio grids are never mutated.
            var constraint = new NNConstraint { constrainWalkability = true, walkable = true,
                constrainArea = false, constrainTags = false, constrainDistance = false,
                distanceXZ = false, distanceXZkeepY = false };
            float best = float.PositiveInfinity;
            foreach (NavGraph graph in AstarPath.active.graphs)
            {
                if (!(graph is IRaycastableGraph)) continue;
                var mesh = graph as NavMeshGraph;
                var recast = graph as RecastGraph;
                NNInfo found = new NNInfo(null);
                float distance = float.PositiveInfinity;
                // QueryClosest uses the installed native triangle's full 3D
                // closest point, unlike the game's XZ-only inside-navmesh check.
                if (mesh != null && mesh.bbTree != null)
                    found = mesh.bbTree.QueryClosest(point, constraint, out distance);
                else if (recast != null)
                {
                    var tiles = recast.GetTiles();
                    if (tiles == null) continue;
                    foreach (var tile in tiles)
                        if (tile != null && tile.bbTree != null)
                            found = tile.bbTree.QueryClosest(point, constraint, ref distance, found);
                }
                else continue; // unavailable or unsupported geometry fails closed
                var node = found.constrainedNode as TriangleMeshNode;
                if (node == null || !node.Walkable || !node.ContainsPoint((Int3)point)) continue;
                Vector3 contact = node.ClosestPointOnNode(point);
                float error = (point - contact).sqrMagnitude;
                if (!Finite(contact) || error > ContactToleranceMeters * ContactToleranceMeters || error >= best) continue;
                best = error;
                ground = new ElementalGroundPoint { Graph = graph, Node = node, Position = contact };
            }
            return ground.Node != null;
        }

        internal static bool ConnectedSurface(ElementalGroundPoint origin, ElementalGroundPoint target)
        {
            if (origin.Node == null || target.Node == null || !origin.Node.Walkable || !target.Node.Walkable ||
                !ReferenceEquals(origin.Graph, target.Graph)) return false;
            var raycast = origin.Graph as IRaycastableGraph;
            if (raycast == null) return false;
            // Installed Linecast follows real triangle portals but its terminal
            // ContainsPoint is XZ-only. Verify the terminal triangle's 3D point
            // explicitly, so a clear line on another floor cannot qualify.
            var trace = new List<GraphNode>();
            GraphHitInfo hit;
            if (raycast.Linecast(origin.Position, target.Position, origin.Node, out hit, trace)) return false;
            var terminal = (trace.Count == 0 ? hit.node : trace[trace.Count - 1]) as TriangleMeshNode;
            if (terminal == null || !terminal.Walkable ||
                (terminal.ClosestPointOnNode(target.Position) - target.Position).sqrMagnitude >
                    EndpointToleranceMeters * EndpointToleranceMeters) return false;
            foreach (var node in trace) if (node == null || !node.Walkable) return false;
            return true;
        }

        private static bool Finite(Vector3 value) { return Finite(value.x) && Finite(value.y) && Finite(value.z); }
        private static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}
