"""Infer the two tripod roles from measured advancement, separately from floor contact."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import sys


TRIPODS = (("L_Foot0", "L_Foot2", "R_Foot1"), ("L_Foot1", "R_Foot0", "R_Foot2"))
CONTACT_BAND = 0.05
MAX_TURN_RATIO = 0.10


def xz(point):
    return point[0], point[2]


def delta(a, b):
    return tuple(x - y for x, y in zip(a, b))


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def fitted_right_axis(rows, root):
    # Legacy R06 records dot(point - root, View.transform.right), not the axis itself.
    samples = [(*delta(xz(row["point"]), xz(root)), row["lateral"]) for row in rows]
    xx, xz_sum, zz, xl, zl = map(sum, zip(*((x*x, x*z, z*z, x*lateral, z*lateral)
                                           for x, z, lateral in samples)))
    determinant = xx * zz - xz_sum * xz_sum
    if determinant < .01:
        return None
    axis = ((zz * xl - xz_sum * zl) / determinant, (xx * zl - xz_sum * xl) / determinant)
    scale = math.hypot(*axis)
    residual = max(abs(dot((x, z), axis) - lateral) for x, z, lateral in samples)
    if abs(scale - 1.) > .001 or residual > .001:
        return None
    return tuple(value / scale for value in axis)


def planar_right(recorded):
    if not recorded or abs(recorded[1]) > .001:
        return None
    scale = math.hypot(*xz(recorded))
    if abs(scale - 1.) > .001:
        return None
    return tuple(value / scale for value in xz(recorded))


def turn_bound(first, second, root_a, root_b, travel, observed_axes):
    if observed_axes is None:
        a, b = fitted_right_axis(first, root_a), fitted_right_axis(second, root_b)
        source = "fitted from R06 native lateral projections"
    else:
        a, b = map(planar_right, observed_axes)
        source = "direct native view-right vectors"
    if a is None or b is None:
        return None
    chord = math.dist(a, b)
    radius = max(math.dist(xz(row[point]), xz(root))
                 for rows, root in ((first, root_a), (second, root_b))
                 for row in rows for point in ("tarsus", "footBone"))
    return {"axisSource": source, "firstRightXZ": a, "secondRightXZ": b,
            "absoluteYawChangeDegrees": math.degrees(2 * math.asin(min(1., chord / 2))),
            "maximumHorizontalRolePointRadiusMeters": radius,
            "maximumTurnDisplacementRelativeToRootAdvance": chord * radius / travel}


def floor_counterfactual(row):
    floor, goal = row["floor"], row["tuckFloor"]
    sole, joint = row["point"], row["footBone"]
    if (row["clearance"] is None or row["footBoneClearance"] is None or
            row["tuckClearance"] is None or floor["colliderInstance"] != goal["colliderInstance"] or
            abs(row["tuckLateral"]) >= abs(row["lateral"])):
        return None
    target, normal = goal["groundHit"], goal["groundHitNormal"]
    actual_length = math.dist(sole, joint)
    narrowed_target_length = math.dist(joint, target)
    reach_to_plane = abs(dot(delta(joint, target), normal)) / math.hypot(*normal)
    return {
        "floorCollider": goal,
        "visibleSole": sole, "drivenFootJoint": joint, "computedNarrowedGroundTarget": target,
        "currentDrivenJointToSoleMeters": actual_length,
        "newDrivenJointToNarrowedTargetMeters": narrowed_target_length,
        "minimumLengthToMeasuredLocalPlaneMeters": reach_to_plane,
        "sameLengthShortfallToLocalPlaneMeters": reach_to_plane - actual_length,
        "requiredDistalLengthIncreaseMeters": narrowed_target_length - actual_length,
        "requiredSoleWorldShiftMeters": math.dist(sole, target),
        "narrowingLateralMeters": abs(row["tuckLateral"] - row["lateral"]),
        "soleHeightAtThisPoseMeters": row["clearance"],
    }


def role(a, b, advance, travel):
    if "footBone" not in a or "footBone" not in b:
        return None
    projection = {}
    for point in ("tarsus", "footBone"):
        travelled = delta(xz(b[point]), xz(a[point]))
        projection[point] = dot(travelled, advance) / (travel * travel)
    values = projection.values()
    if all(-.30 <= value <= .80 for value in values):
        phase = "stance-intent"
    elif all(value >= 1.20 for value in values):
        phase = "swing-intent"
    else:
        phase = "transition-or-indeterminate"
    row = {"role": phase, "rootAdvanceRatio": projection,
            "soleFloorRelativeXZDisplacementMeters": math.dist(xz(a["point"]), xz(b["point"])),
            "soleFloorClearanceMeters": [a["clearance"], b["clearance"]],
            "soleFloorColliderInstances": [row["floor"]["colliderInstance"] if row["clearance"] is not None
                                           else None for row in (a, b)],
            "drivenJointToWeightedSoleVectorsMeters": [delta(row["point"], row["footBone"]) for row in (a, b)],
            "sameQualifiedFloor": a["clearance"] is not None and b["clearance"] is not None and
                a["floor"]["colliderInstance"] == b["floor"]["colliderInstance"],
            "pose": floor_counterfactual(b) if phase == "stance-intent" else None}
    if "weightedJointWorld" in a and "weightedJointWorld" in b:
        points = [a["weightedJointWorld"], b["weightedJointWorld"]]
        lengths = [[math.dist(p[i], p[i + 1]) for i in (0, 1)] for p in points]
        row["weightedJoint"] = {"world": points, "edgeLengthsMeters": lengths,
                                "edgeLengthChangeMeters": delta(lengths[1], lengths[0])}
    return row


def analyze_stage(stage):
    rows_by_foot = {name: {row["frame"]: row for row in foot["trace"]}
                    for name, foot in stage["feet"].items()}
    intervals = []
    recorded = stage.get("viewRightTrack") or None
    for a, b in zip(stage["rootTrack"], stage["rootTrack"][1:]):
        advance = delta(xz(b[1]), xz(a[1]))
        travel = math.hypot(*advance)
        sample_a, sample_b = (rows_by_foot["L_Foot0"][r[0]] for r in (a, b))
        result = {"frames": [a[0], b[0]], "unityFrames": [sample_a["unityFrame"], sample_b["unityFrame"]],
                  "wallIntervalSeconds": sample_b["realtime"] - sample_a["realtime"],
                  "nativeRootAdvanceMeters": travel}
        intervals.append(result)
        if b[0] != a[0] + 1 or sample_b["unityFrame"] != sample_a["unityFrame"] + 1:
            result["classification"] = "unknown-missing-frame"
            continue
        if a[0] in stage["unknownRendererFrames"] or b[0] in stage["unknownRendererFrames"]:
            result["classification"] = "unknown-original-renderer"
            continue
        if travel < .035 or travel > .15:
            result["classification"] = "outside-measurable-gait-advance"
            continue
        turn = turn_bound([rows[a[0]] for rows in rows_by_foot.values()],
                          [rows[b[0]] for rows in rows_by_foot.values()], a[1], b[1], travel,
                          None if recorded is None else (recorded.get(str(a[0])), recorded.get(str(b[0]))))
        result["bodyTurn"] = turn
        if turn is None or turn["maximumTurnDisplacementRelativeToRootAdvance"] > MAX_TURN_RATIO:
            result["classification"] = "unknown-body-turn-contribution"
            continue
        feet = {name: role(rows[a[0]], rows[b[0]], advance, travel) for name, rows in rows_by_foot.items()}
        result["feet"] = feet
        groups = [Counter(feet[leg]["role"] for leg in group if feet[leg] is not None) for group in TRIPODS]
        supported = [index for index in range(2) if groups[index]["stance-intent"] >= 2 and
                     groups[1-index]["swing-intent"] >= 2]
        if len(supported) == 1:
            result["classification"] = "opposing-tripods"
            result["stanceTripod"] = supported[0]
        else:
            result["classification"] = "transition-or-indeterminate"

    blocks = []
    for interval in intervals:
        if "stanceTripod" not in interval:
            continue
        start, end = interval["frames"]
        if blocks and blocks[-1]["stanceTripod"] == interval["stanceTripod"] and blocks[-1]["end"] == start:
            blocks[-1]["end"] = end
            blocks[-1]["consecutiveIntervals"] += 1
        else:
            blocks.append({"stanceTripod": interval["stanceTripod"], "start": start, "end": end,
                           "consecutiveIntervals": 1})
    intended_stances = [foot for r in intervals if "stanceTripod" in r
                        for name in TRIPODS[r["stanceTripod"]] for foot in [r["feet"][name]]
                        if foot is not None and foot["role"] == "stance-intent" and foot["sameQualifiedFloor"]]
    poses = [foot["pose"] for foot in intended_stances if foot["pose"] is not None]
    clearance = [value for foot in intended_stances for value in foot["soleFloorClearanceMeters"]]
    bridge = [foot["weightedJoint"] for foot in intended_stances if "weightedJoint" in foot]

    def range_of(values):
        values = list(values)
        return [min(values), max(values)] if values else None

    return {"intervalClassifications": dict(Counter(row["classification"] for row in intervals)),
            "tripodBlocks": blocks,
            "measuredStanceFootIntervals": len(intended_stances),
            "stanceClearanceMeters": range_of(clearance),
            "measuredContactIntervals": sum(all(abs(value) <= CONTACT_BAND for value in foot["soleFloorClearanceMeters"])
                                             for foot in intended_stances),
            "soleFloorRelativeXZDisplacementMeters": range_of(foot["soleFloorRelativeXZDisplacementMeters"]
                                                           for foot in intended_stances),
            "boundedNarrowedGroundPoses": len(poses),
            "minimumGeometricShortfallRangeMeters": range_of(pose["sameLengthShortfallToLocalPlaneMeters"] for pose in poses),
            "requiredDistalLengthIncreaseRangeMeters": range_of(pose["requiredDistalLengthIncreaseMeters"] for pose in poses),
            "targetWorldDisplacementRangeMeters": range_of(pose["requiredSoleWorldShiftMeters"] for pose in poses),
            "weightedJointStanceIntervals": len(bridge),
            "maxWeightedEdgeLengthChangeMeters": [max(abs(row["edgeLengthChangeMeters"][i]) for row in bridge)
                                                  for i in (0, 1)] if bridge else None,
            "intervals": intervals}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("scoped_trace", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--summary-only", action="store_true")
    args = parser.parse_args()
    data = args.scoped_trace.read_bytes().replace(b"\r\n", b"\n")
    source = json.loads(data.decode("utf-8-sig"))
    result = {"session": source["session"], "producer": source["source"],
              "scopedInputSha256": hashlib.sha256(data).hexdigest(), "inputLineEndings": "LF, as stored in Git",
              "tripods": TRIPODS, "maximumTurnRatio": MAX_TURN_RATIO,
              "method": "Kinematic roles use advancing root and both stable tarsus and native driven joint, independent "
                        "of sole altitude. Opposing two-of-three classifications identify the two authoring tripods. "
                        "Only consecutive observed Unity frames with a valid recorded or reconstructed right axis are included. "
                        "Require possible rotation displacement at the measured role-point radius to be at most a tenth "
                        "of actual root advance, half the role threshold margin about 1.0. This resolves the sampled kinematic "
                        "cycles despite variable wall intervals. Skipped, hidden and transitional samples remain "
                        "unknown. The weighted mesh connection uses the same two existing triangle edges through a hybrid "
                        "lower-leg-and-foot vertex on the new native observations. Legacy records lack that connection. "
                        "The bounded calculation combines the standing-derived tuck with the actual floor "
                        "under that position and measures the length from the actual terminal foot driver. It applies "
                        "only to the measured local surface and length-preserving rotation about that existing joint.",
              "variants": {name: {stage: analyze_stage(data["stages"][stage]) for stage in ("move-out", "move-back")}
                           for name, data in source["variants"].items()}}
    if args.summary_only:
        for stages in result["variants"].values():
            for stage in stages.values():
                intervals = stage.pop("intervals")
                stage["turnExclusionExamples"] = [row for row in intervals if row.get("bodyTurn") and
                    row["bodyTurn"]["absoluteYawChangeDegrees"] > 10 and
                    row["classification"] == "unknown-body-turn-contribution"]
    args.output.write_text(json.dumps(result, separators=(",", ":")) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
