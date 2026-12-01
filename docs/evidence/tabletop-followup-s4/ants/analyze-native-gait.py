"""Infer the two tripod roles from measured advancement, separately from floor contact."""
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import sys


TRIPODS = (("L_Foot0", "L_Foot2", "R_Foot1"), ("L_Foot1", "R_Foot0", "R_Foot2"))
CONTACT_BAND = 0.05


def xz(point):
    return point[0], point[2]


def delta(a, b):
    return tuple(x - y for x, y in zip(a, b))


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def floor_counterfactual(row):
    floor, goal = row["floor"], row["tuckFloor"]
    sole, joint = row["point"], row["footBone"]
    if (row["clearance"] is None or row["footBoneClearance"] is None or
            row["tuckClearance"] is None or floor["colliderInstance"] != goal["colliderInstance"]):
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
    return {"role": phase, "rootAdvanceRatio": projection,
            "soleFloorRelativeXZDisplacementMeters": math.dist(xz(a["point"]), xz(b["point"])),
            "soleFloorClearanceMeters": [a["clearance"], b["clearance"]],
            "soleFloorColliderInstances": [row["floor"]["colliderInstance"] if row["clearance"] is not None
                                           else None for row in (a, b)],
            "drivenJointToWeightedSoleVectorsMeters": [delta(row["point"], row["footBone"]) for row in (a, b)],
            "sameQualifiedFloor": a["clearance"] is not None and b["clearance"] is not None and
                a["floor"]["colliderInstance"] == b["floor"]["colliderInstance"],
            "pose": floor_counterfactual(b) if phase == "stance-intent" else None}


def analyze_stage(stage):
    rows_by_foot = {name: {row["frame"]: row for row in foot["trace"]}
                    for name, foot in stage["feet"].items()}
    intervals = []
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
            "intervals": intervals}


def main():
    path, out = map(Path, sys.argv[1:])
    data = path.read_bytes().replace(b"\r\n", b"\n")
    source = json.loads(data.decode("utf-8-sig"))
    result = {"session": source["session"], "producer": source["source"],
              "scopedInputSha256": hashlib.sha256(data).hexdigest(), "inputLineEndings": "LF, as stored in Git",
              "tripods": TRIPODS,
              "method": "Kinematic roles use advancing root and both stable tarsus and native driven joint, independent "
                        "of sole altitude. Opposing two-of-three classifications identify the two authoring tripods. "
                        "Only consecutive observed Unity frames are included. This resolves the sampled kinematic "
                        "cycles despite variable wall intervals. Skipped, hidden and transitional samples remain "
                        "unknown. The bounded calculation combines the existing lateral tuck with the actual floor "
                        "under that position and measures the length from the actual terminal foot driver. It applies "
                        "only to the measured local surface and length-preserving rotation about that existing joint.",
              "variants": {name: {stage: analyze_stage(data["stages"][stage]) for stage in ("move-out", "move-back")}
                           for name, data in source["variants"].items()}}
    out.write_text(json.dumps(result, separators=(",", ":")) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
