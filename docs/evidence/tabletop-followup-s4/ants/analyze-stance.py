"""Read the guarded ant telemetry and attribute contact only to continuous measured samples."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
from statistics import median


FOOT_LABELS = tuple(f"{side}_Foot{leg}" for side in "LR" for leg in range(3))
VARIANTS = ("worker", "soldier", "drone")
STAGES = ("standing", "move-out", "move-back")
BAND = 0.05


def read(file):
    return json.loads(file.read_text(encoding="utf-8-sig"))


def sha256(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def xz_distance(a, b):
    return math.hypot(a[0] - b[0], a[2] - b[2])


def spread(points):
    return max((xz_distance(a, b) for i, a in enumerate(points) for b in points[i + 1:]), default=0)


def floor_info(foot, name):
    native = foot[name].get("nativeHit") or {}
    return {field: native[field] for field in ("collider", "colliderInstance", "groundHit", "groundHitNormal")
            if field in native}


def classify(rows, center):
    """Observed support is geometric. No native footfall event is assumed."""
    window = rows[max(0, center - 2):center + 3]
    sample, foot = rows[center]
    if foot is None or not foot["supportFloor"]["qualified"]:
        return "unknown"
    if sample["stage"] == "standing":
        return "standing-near-surface" if abs(foot["supportFloor"]["clearance"]) <= BAND else "standing-outside-band"
    if len(window) < 5 or center < 2 or any(
            b[0]["unityFrame"] != a[0]["unityFrame"] + 1
            or not (0 < b[0]["realtime"] - a[0]["realtime"] < .16)
            for a, b in zip(window, window[1:])):
        return "indeterminate"
    if any(entry is None or not entry["supportFloor"]["qualified"] for _, entry in window):
        return "indeterminate"
    if len({floor_info(entry, "supportFloor")["colliderInstance"] for _, entry in window}) != 1:
        return "indeterminate"
    if xz_distance(window[0][0]["root"], window[-1][0]["root"]) < .04:
        return "not-enough-root-motion"
    heights = [entry["supportFloor"]["clearance"] for _, entry in window]
    shift = spread([entry["supportPoint"] for _, entry in window])
    if all(abs(height) <= BAND for height in heights) and shift <= .035:
        return "planted-window"
    if all(height > BAND for height in heights) and shift >= .035:
        return "swing-window"
    return "transition-or-indeterminate"


def foot_trace(rows, ordinal):
    observed = [(row, row["feet"][ordinal] if "feet" in row else None) for row in rows]
    by_phase = Counter()
    compact = []
    for center, (row, foot) in enumerate(observed):
        classification = classify(observed, center)
        by_phase[classification] += 1
        sample = {"frame": row["frame"], "unityFrame": row["unityFrame"],
                  "realtime": row["realtime"], "phase": classification}
        if foot is not None:
            clearance = foot["supportFloor"]["clearance"]
            sample.update(
                point=foot["supportPoint"], clearance=clearance,
                clearanceState=("unknown" if clearance is None else "above-band" if clearance > BAND else
                                "below-band" if clearance < -BAND else "in-band"),
                floor=floor_info(foot, "supportFloor"), tuckPoint=foot["sameRigTuckPoint"],
                tuckClearance=foot["sameRigTuckFloor"]["clearance"],
                tuckFloor=floor_info(foot, "sameRigTuckFloor"),
                tarsus=foot["tarsus"], tarsusClearance=foot["tarsusFloor"]["clearance"],
                footBone=foot.get("footBone"),
                footBoneClearance=(foot.get("footBoneFloor") or {}).get("clearance"),
                lowerLegParentToSupport=foot.get("lowerLegParentToSupport", foot.get("jointToSupport")),
                lowerLegParentToTuck=foot.get("lowerLegParentToTuck", foot.get("jointToTuck")),
                lateral=foot["supportLateralFromRoot"], tuckLateral=foot["sameRigTuckLateralFromRoot"])
            if "weightedJointWorld" in foot:
                sample["weightedJointWorld"] = foot["weightedJointWorld"]
        if classification == "planted-window":
            window = [entry for _, entry in observed[center - 2:center + 3]]
            supported = all(entry["sameRigTuckFloor"]["qualified"] and
                            floor_info(entry, "sameRigTuckFloor")["colliderInstance"] ==
                            floor_info(entry, "supportFloor")["colliderInstance"] for entry in window)
            sample["tuckPlantWindow"] = {"floorComparable": supported}
            if supported:
                sample["tuckPlantWindow"].update(
                    spread=spread([entry["sameRigTuckPoint"] for entry in window]),
                    outsideBand=any(abs(entry["sameRigTuckFloor"]["clearance"]) > BAND for entry in window))
        compact.append(sample)
    qualified = [cell for cell in compact if cell["phase"] in ("planted-window", "standing-near-surface")]
    paired = [cell for cell in qualified if cell["tuckClearance"] is not None]
    tuck_windows = [cell["tuckPlantWindow"] for cell in compact if "tuckPlantWindow" in cell]
    comparable = [window for window in tuck_windows if window["floorComparable"]]
    return {"counts": dict(by_phase), "contactCompared": len(paired),
            "tuckOutsideBand": sum(abs(cell["tuckClearance"]) > BAND for cell in paired),
            "tuckComparablePlantWindows": len(comparable),
            "tuckPlantWindowsWithSlide": sum(window["spread"] > .035 for window in comparable),
            "tuckPlantWindowsOutsideBand": sum(window["outsideBand"] for window in comparable),
            "maxTuckShiftWhileSupported": max((xz_distance(cell["point"], cell["tuckPoint"])
                    for cell in qualified), default=None),
            "maxLowerLegParentToSoleDistanceChangeMeters": max((abs(cell["lowerLegParentToTuck"] - cell["lowerLegParentToSupport"])
                    for cell in compact if "lowerLegParentToTuck" in cell), default=None),
            "trace": compact}


def summarize(rows, stage):
    selected = [row for row in rows if row["stage"] == stage]
    visible = [row for row in selected if "feet" in row]
    bake_controls = [row for row in visible if "skinWorldMaxError" in row]
    sample_times = [row["sampleMilliseconds"] for row in selected if "sampleMilliseconds" in row]
    intervals = [later["realtime"] - earlier["realtime"] for earlier, later in zip(selected, selected[1:])]
    return {"frames": len(selected), "visible": len(visible),
            "rendererIdentities": sorted({row["renderer"] for row in visible}),
            "meshIdentities": sorted({row["mesh"] for row in visible}),
            "unknownRendererFrames": [row["frame"] for row in selected if "feet" not in row],
            "rootTrack": [[row["frame"], row["root"], row["velocity"]] for row in selected],
            "viewRightTrack": {str(row["frame"]): row["viewRight"] for row in selected if "viewRight" in row},
            "rendererScales": sorted({tuple(row["rendererScale"]) for row in visible}),
            "independentBakeControlFrames": [row["frame"] for row in bake_controls],
            "maxErrorsAgainstWeightedSkinMeters": {
                field: max((row[field] for row in bake_controls), default=None)
                for field in ("transformPointMaxError", "rotationOnlyMaxError", "skinWorldMaxError")},
            "callbackMillisecondsMedian": median(sample_times) if sample_times else None,
            "nativeFrameIntervalSecondsMedian": median(intervals) if intervals else None,
            "feet": {name: foot_trace(selected, i) for i, name in enumerate(FOOT_LABELS)}}


def fixture_hashes(session, archive):
    """Use the named files retained in the actual session's isolated profile."""
    result = {}
    summary = session / "session-summary.json"
    for archived in sorted(archive.glob("*.zks")):
        staged = session / "profile" / "Saved Games" / archived.name
        expected = sha256(archived)
        instance = sha256(staged) if staged.is_file() else None
        result[archived.name] = {"archiveSha256": expected, "stagedSha256": instance,
                                 "matches": instance == expected}
    if len(result) != 2 or any(not row["matches"] for row in result.values()):
        raise ValueError(f"Could not establish exact staged fixture for {session.name}")
    return {"session": read(summary)["sessionId"], "summarySha256": sha256(summary), "files": result}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("session", type=Path)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--prior", type=Path, action="append", default=[])
    args = parser.parse_args()
    summary = read(args.session / "session-summary.json")
    cohort = [fixture_hashes(root, args.archive) for root in (*args.prior, args.session)]
    launch, = summary["launches"]
    product = args.session / launch["label"] / "product"
    record = {"session": summary["sessionId"], "source": summary["git"],
              "sourceSessionStatus": summary["status"], "scope": "Geometric observations in the actual walk. "
              "Unknown frames cannot establish contact. The same-driver tuck is derived from a standing lateral offset "
              "and is an unpublished geometry probe. The older jointToSupport, jointToTuck and "
              "maxTerminalSegmentLengthChange fields denote lower-leg-parent-to-sole distances, or their absolute difference.",
              "floorBandMeters": BAND, "fixtures": cohort, "variants": {}}
    for variant in VARIANTS:
        trace = product / f"giant-ant-{variant}-foot-contact.json"
        rows = read(trace)
        standing, = [row for row in rows if row["stage"] == "standing"]
        record["variants"][variant] = {"rawTraceSha256": sha256(trace),
            "weightedJointAnchors": {foot["name"]: foot["weightedJointAnchors"] for foot in standing["feet"]
                                     if "weightedJointAnchors" in foot},
            "stages": {stage: summarize(rows, stage) for stage in STAGES}}
    args.output.write_text(json.dumps(record, separators=(",", ":")) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
