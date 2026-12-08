import hashlib, json, os, sys

root = sys.argv[1]
out = sys.argv[2]
names = sorted(n for n in os.listdir(root) if "dual-pistols" in n and n >= "20261206T183843Z")
# Dropped outright: bulky diagnostics with no per-shot presentation or rules content.
DROP = {"turnsSeenWhileWaiting", "samples", "frameLog", "trace", "rangeGeometry", "termination"}

# Per-shot streams kept in compact form, so each discharge can be followed through its hidden flight to the hit or miss
# and the damage it dealt: flight samples, the shooters' attack rolls, the watched units' damage and incoming rolls.
STREAMS = {
    "flightFrames": ["launch", "frame", "sinceLaunchFrames", "viewPixels", "displacedMeters", "renderers"],
    "attackRollsByShooters": ["sequence", "gameSeconds", "initiator", "target", "weapon", "natural", "result", "hit",
                              "criticalConfirmed", "completedWithoutMisfire", "distanceFeet", "selectedArmorClass",
                              "attackBonusPenalty", "productArmorClassMessage"],
    "damageOnWatchedUnits": ["sequence", "gameSeconds", "kind", "source", "target", "fromShooter", "hasAttackRoll",
                             "packetKind", "rolled", "final", "amount", "applied", "targetHitPointsLeft"],
    "attackRollsOnWatchedUnits": ["gameSeconds", "initiator", "target", "targetArmorClass", "targetFlatFooted", "hit"],
}
STREAM_LIMIT = 400


def sha(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def renderer(value):
    if not isinstance(value, dict):
        return value
    return "%s:%s:enabled=%s:active=%s" % (value.get("name"), value.get("type"), value.get("enabled"), value.get("active"))


def compact(entry, keys):
    if not isinstance(entry, dict):
        return trim(entry)
    row = {}
    for key in keys:
        if key not in entry:
            continue
        value = entry[key]
        if key == "renderers" and isinstance(value, list):
            value = [renderer(r) for r in value]
        elif key == "viewPixels" and isinstance(value, list):
            value = [round(v, 1) if isinstance(v, float) else v for v in value]
        row[key] = trim(value)
    return row


def stream(key, value):
    kept = [compact(entry, STREAMS[key]) for entry in value[:STREAM_LIMIT]]
    if len(value) > STREAM_LIMIT:
        return {"truncatedListLength": len(value), "first": kept}
    return kept


def trim(value, depth=0):
    if isinstance(value, dict):
        out = {}
        for k, v in value.items():
            if k in DROP:
                continue
            if k in STREAMS and isinstance(v, list):
                out[k] = stream(k, v)
            elif k == "frames" and isinstance(v, list):
                # A per-frame list (a count under the same key is kept).
                out[k] = {"droppedFrameListLength": len(v)}
            else:
                out[k] = trim(v, depth + 1)
        return out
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
    "schema": "kmg.dual-pistols.native-runs.v2",
    "boundary": "Development candidates in the authorized loader-compat game copy (Kingmaker 2.1.7b) on the loader profile each session names: umm-0.31.1 (component-assembled UMM 0.31.1) or owner-0.33.0 (a byte copy of the owner's UMM 0.33.0 installation, the mission's target). Fixture KMCS_AFTER_NORMAL_012_MODONLY.zks, except dual-pistols-transition-b, which loads the save written by dual-pistols-transition-a (copied into a derived disposable fixture folder in this lab); the quick-draw-provider and transition-b sessions add CallOfTheWild and ProperFlanking2. Harness observations, not release qualification. Raw evidence stays machine-local; the digests bind these extracts to it. Per-shot streams are kept in compact form (flight samples per launch, the shooters' attack rolls, damage and incoming rolls on watched units, up to 400 entries each) so a discharge can be followed to its hit or miss and damage; range geometry, cleanup reports and long per-frame arrays are dropped, and machine paths reduced to file names",
    "sessions": sessions,
}
with open(out, "w", encoding="utf-8", newline="\n") as f:
    json.dump(receipt, f, indent=1, ensure_ascii=False)
    f.write("\n")
print(len(sessions), os.path.getsize(out))
