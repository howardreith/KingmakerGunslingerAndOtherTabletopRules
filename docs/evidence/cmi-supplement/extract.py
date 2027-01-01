"""Reviewable extracts of the Craft Magic Items sessions.

Reads the lab's own machine-written records of one session (session-summary.json, each launch's launch-summary.json,
loader-identity.json and harness-result.json) and writes one JSON file: which files ran, in which environment, what every
step observed, what it found wrong, and whether the owner's files came back. Every source record is named with its SHA-256.
Left out: absolute paths, account data, native attack and damage dumps, raw logs, saves. A failed session keeps its verdict.

Usage: python -I -B docs/evidence/cmi-supplement/extract.py <evidence root> <output folder> <session id>...
"""
import hashlib
import io
import json
import os
import re
import sys

BULKY = {"attackRollsOnWatchedUnits", "attackRollsByShooters", "damageOnWatchedUnits", "buffEvents", "termination", "endedBecause", "screenshots"}
PATH = re.compile(r"[A-Za-z]:\\[^\"'\s;,|]+")


def read(path):
    with open(path, "rb") as stream:
        raw = stream.read()
    return json.loads(raw.decode("utf-8-sig")), hashlib.sha256(raw).hexdigest()


def clean(value):
    if isinstance(value, dict):
        # Of the window's labels, the item descriptions are left out.
        return {key: [one for one in item if len(one) < 120] if key == "labels" else clean(item) for key, item in value.items() if key not in BULKY}
    if isinstance(value, list):
        return [clean(item) for item in value]
    if isinstance(value, str):
        value = PATH.sub(lambda match: "<lab>/" + match.group(0).replace("\\", "/").rstrip("/").split("/")[-1], value)
        return value if len(value) <= 1200 else value[:1200] + " ... (" + str(len(value)) + " characters)"
    return value


def launch(folder, summary):
    label = summary["label"]
    sources, out = {}, {"launch": label, "verdict": summary["verdict"], "seconds": summary.get("seconds"), "problems": clean(summary.get("problems") or [])}
    place = os.path.join(folder, label)
    for name in ("launch-summary.json", "harness/loader-identity.json", "harness/harness-result.json"):
        path = os.path.join(place, name)
        if not os.path.exists(path):
            continue
        record, sources[name] = read(path)
        if name.endswith("loader-identity.json"):
            out["loader"] = {"unityModManager": record["unityModManager"]["version"], "harmony12": record["harmony12"]["version"], "harmony2": [one["version"] for one in record["harmony2"]]}
            out["modsInLoadOrder"] = [{"id": one["id"], "version": one["version"], "active": one["active"], "loaded": one["loaded"], "errorOnLoading": one["errorOnLoading"], "entryMethod": one["entryMethod"],
                                       "mvid": (one.get("assembly") or {}).get("mvid"), "sha256": (one.get("assembly") or {}).get("sha256")} for one in record["modEntries"]]
        elif name.endswith("harness-result.json"):
            out["steps"] = [{"step": one["step"], "status": one["status"], "failure": clean(one.get("failure"))} for one in record["steps"]]
            out["observations"] = {key: clean(value) for key, value in record.items() if key.startswith("kmg") and isinstance(value, dict)}
    out["sources"] = sources
    return out


def session(folder):
    summary, digest = read(os.path.join(folder, "session-summary.json"))
    admission = summary.get("admission") or {}
    # A session from the test laptop comes with the record of the job that ran it.
    job_path = os.path.join(folder, "kmtest-summary.json")
    job = read(job_path)[0] if os.path.exists(job_path) else None
    return {
        "session": summary["sessionId"], "status": summary["status"], "machine": job["machine"] if job else "DATA", "sourceSha256": digest,
        "kmtest": {key: job.get(key) for key in ("runId", "status", "reason", "commit", "restoration")} if job else None,
        "candidate": {key: admission.get(key) for key in ("mode", "version", "producerCommit", "packageSha256", "dllSha256", "dllMvid")},
        "stagedMods": {name: {key: one.get(key) for key in ("version", "dllSha256") if one.get(key)} for name, one in summary["stagedMods"].items()},
        "loader": {"unityModManager": summary["loaderInstall"]["ummVersion"], "harmony": summary["loaderInstall"]["harmonyVersion"], "files": summary["loaderInstall"]["files"]},
        "restoration": {key: summary.get(key) for key in ("runtimeLease", "transactionId", "ownership", "registryRestored", "ownerIntegrity", "ownerSavesUnchanged", "ownerInstallUnchanged", "transactionSucceeded", "hostConflict")},
        "launches": [launch(folder, one) for one in summary["launches"]],
    }


def main(root, target, names):
    os.makedirs(target, exist_ok=True)
    for name in names:
        path = os.path.join(target, name + ".json")
        with io.open(path, "w", encoding="utf-8", newline="\n") as stream:
            stream.write(json.dumps(session(os.path.join(root, name)), indent=1, ensure_ascii=False) + "\n")
        print(name, os.path.getsize(path) // 1024, "KB")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3:])
