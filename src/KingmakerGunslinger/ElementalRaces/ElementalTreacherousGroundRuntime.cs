using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Kingmaker.Visual.FogOfWar;
using KingmakerGunslinger.Spells.BlackTentacles;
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
        // How far an aimed point may lie below the floor's surface.
        internal const float ContactToleranceMeters = .1f;
        // How far it may lie above. A creature can hover a little over the floor after a save is loaded, until it
        // moves (0.4 m was measured), and a click on it aims at its place. The patch then lies on the floor below it.
        internal const float HoverMeters = .5f;
        // Creatures, clicks and effects rest on the floor's colliders. The walkable triangles of an
        // authored area only follow that floor: in one hall they lie up to 0.8 m above or below it.
        // Storeys are farther apart than this. The triangle must still be straight above or below.
        internal const float WalkableOffsetMeters = 1f;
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
            if (!Finite(target.Point) || !TryGround(caster.Position, out origin) ||
                !BlackTentaclesGround.FloorAt(target.Point, ContactToleranceMeters, HoverMeters, out floor) ||
                !TryGround(floor, out ground)) return false;
            // Use the actual native touch command's distance, including the
            // caster's current size. No spell range or metamagic is introduced.
            float reach = new AbilityData(ability, caster.Descriptor).GetApproachDistance();
            return ElementalTreacherousPolicy.Eligible(true, Finite(reach) && reach >= 0 &&
                Vector3.Distance(caster.Position, floor) <= reach,
                LineOfSightGeometry.Instance != null &&
                !LineOfSightGeometry.Instance.HasObstacle(caster.Position, floor, 0),
                ConnectedSurface(origin, ground));
        }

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
                // The closest triangle can lie beside the point when the walkable ground is above or below
                // the floor. Asking again at that triangle's height finds the one straight above or below.
                Vector3 asked = point;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    NNInfo found = new NNInfo(null);
                    float distance = float.PositiveInfinity;
                    // QueryClosest uses the installed native triangle's full 3D
                    // closest point, unlike the game's XZ-only inside-navmesh check.
                    if (mesh != null && mesh.bbTree != null)
                        found = mesh.bbTree.QueryClosest(asked, constraint, out distance);
                    else if (recast != null)
                    {
                        var tiles = recast.GetTiles();
                        if (tiles == null) break;
                        foreach (var tile in tiles)
                            if (tile != null && tile.bbTree != null)
                                found = tile.bbTree.QueryClosest(asked, constraint, ref distance, found);
                    }
                    else break; // unavailable or unsupported geometry fails closed
                    var node = found.constrainedNode as TriangleMeshNode;
                    if (node == null) break;
                    Vector3 contact = node.ClosestPointOnNode(asked);
                    if (!Finite(contact)) break;
                    if (!node.Walkable || !node.ContainsPoint((Int3)asked))
                    {
                        if (Math.Abs(contact.y - point.y) > WalkableOffsetMeters || Math.Abs(contact.y - asked.y) < .001f) break;
                        asked.y = contact.y;
                        continue;
                    }
                    // On a slope the closest point is not the one straight above or below.
                    contact = Straight(node, point);
                    float error = Math.Abs(contact.y - point.y);
                    if (!Finite(contact) || error > WalkableOffsetMeters || error >= best) break;
                    best = error;
                    ground = new ElementalGroundPoint { Graph = graph, Node = node, Position = contact };
                    break;
                }
            }
            return ground.Node != null;
        }

        private static Vector3 Straight(TriangleMeshNode node, Vector3 point)
        {
            Vector3 a = (Vector3)node.GetVertex(0), b = (Vector3)node.GetVertex(1), c = (Vector3)node.GetVertex(2);
            Vector3 normal = Vector3.Cross(b - a, c - a);
            return Math.Abs(normal.y) < 1e-6f ? new Vector3(float.NaN, 0, 0) : new Vector3(point.x,
                a.y - (normal.x * (point.x - a.x) + normal.z * (point.z - a.z)) / normal.y, point.z);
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
