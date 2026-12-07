import hashlib, json, os, sys

root = sys.argv[1]
out = sys.argv[2]
names = sorted(n for n in os.listdir(root) if "dual-pistols" in n and n >= "20261206T183843Z")
DROP = {"turnsSeenWhileWaiting", "flightFrames", "frames", "samples", "frameLog", "trace", "attackRollsByShooters", "damageOnWatchedUnits", "attackRollsOnWatchedUnits", "rangeGeometry", "termination"}


def sha(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def trim(value, depth=0):
    if isinstance(value, dict):
        return {k: trim(v, depth + 1) for k, v in value.items() if k not in DROP}
    if isinstance(value, list):
        if len(value) > 40:
            return {"truncatedListLength": len(value), "first": [trim(v, depth + 1) for v in value[:5]]}
        return [trim(v, depth + 1) for v in value]
    if isinstance(value, str) and (":\\" in value or ":/" in value):
        return os.path.basename(value.replace("\\", "/"))
    return value


sessions = {}
for name in names:
    base = os.path.join(root, name)
    summary_path = os.path.join(base, "session-summary.json")
    if not os.path.exists(summary_path):
        continue
    summary = json.load(open(summary_path, encoding="utf-8-sig"))
    row = {
        "sessionSummarySha256": sha(summary_path),
        "status": summary.get("status"),
        "loaderProfile": summary.get("loaderProfile"),
        "candidatePackage": os.path.basename(str(summary.get("candidateZip", "")).replace("\\", "/")),
        "candidatePackageSha256": summary.get("candidateZipSha256"),
        "candidateDllSha256": summary.get("candidateDllSha256"),
        "producerCommit": summary.get("git"),
        "ownerSavesUnchanged": summary.get("ownerSavesUnchanged"),
        "ownerInstallUnchanged": summary.get("ownerInstallUnchanged"),
        "transactionSucceeded": summary.get("transactionSucceeded"),
        "launches": {},
    }
    for launch in sorted(os.listdir(base)):
        result = os.path.join(base, launch, "harness", "harness-result.json")
        if not os.path.exists(result):
            continue
        data = json.load(open(result, encoding="utf-8-sig"))
        row["launches"][launch] = {
            "harnessResultSha256": sha(result),
            "steps": [{"status": s.get("status"), "failure": trim((s.get("failure") or "")[:400]) or None} for s in data.get("steps", [])],
            "observations": {k: trim(v) for k, v in data.items() if k.startswith("kmgDeedLifecycle_")},
        }
    sessions[name] = row

receipt = {
    "schema": "kmg.dual-pistols.native-runs.v1",
    "boundary": "Development candidates in the authorized loader-compat game copy (Kingmaker 2.1.7b) on the loader profile each session names: umm-0.31.1 (component-assembled UMM 0.31.1) or owner-0.33.0 (a byte copy of the owner's UMM 0.33.0 installation, the mission's target). Fixture KMCS_AFTER_NORMAL_012_MODONLY.zks, except dual-pistols-transition-b, which loads the save written by dual-pistols-transition-a (copied into a derived disposable fixture folder in this lab); the quick-draw-provider and transition-b sessions add CallOfTheWild and ProperFlanking2. Harness observations, not release qualification. Raw evidence stays machine-local; the digests bind these extracts to it. Raw observer streams (all attack and damage events, range geometry, cleanup) and long per-frame arrays are dropped, and machine paths reduced to file names",
    "sessions": sessions,
}
with open(out, "w", encoding="utf-8", newline="\n") as f:
    json.dump(receipt, f, indent=1, ensure_ascii=False)
    f.write("\n")
print(len(sessions), os.path.getsize(out))
