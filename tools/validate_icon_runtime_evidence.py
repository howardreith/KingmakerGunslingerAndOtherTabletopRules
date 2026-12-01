"""Compare guarded live icon census with canonical authoring and artifact identities."""
import argparse
import hashlib
import json
import re
import sys
from pathlib import Path
sys.dont_write_bytecode = True
from validate_icon_catalog import CATALOG, read_json

ROOT = Path(__file__).resolve().parents[1]

def census_contract(catalog):
    """The six direct buff bindings have a separate native portrait contract."""
    direct = {row["symbol"]: row for row in catalog["runtimeMapping"].get("visibleBuffAssignments", [])}
    covered = {row["symbol"]: row for row in catalog["consumers"]}
    legacy = {symbol: row for symbol, row in covered.items() if symbol not in direct}
    direct_only = {covered[symbol]["concept"] for symbol in direct} - {row["concept"] for row in legacy.values()}
    exports = {row["key"]: row for row in catalog["concepts"]
               if row.get("runtimeExport") and row["key"] not in direct_only}
    return legacy, exports, direct


def visible_slot_bounds(row):
    screen = row.get("screen")
    size = re.fullmatch(r"([1-9][0-9]*)x([1-9][0-9]*)", screen) if isinstance(screen, str) else None
    rect = row.get("slotScreenRect")
    if not size or not isinstance(rect, dict):
        return False
    x, y, width, height = (rect.get(key) for key in ("x", "y", "width", "height"))
    if any(type(value) not in (int, float) for value in (x, y, width, height)):
        return False
    screen_width, screen_height = map(int, size.groups())
    return (0 <= x and 0 <= y and 0 < width and 0 < height and
            x + width <= screen_width and y + height <= screen_height)


def validate_visible_buff_evidence(catalog, native, package):
    _, _, direct = census_contract(catalog)
    consumers = {row["symbol"]: row for row in catalog["consumers"]}
    from_guid = {consumers[symbol]["guid"]: row for symbol, row in direct.items()}
    presentation = list(native["observations"]["presentation"].values())
    observations = {row["guid"]: row for row in presentation}
    paths = {f'KingmakerGunslinger/assets/icons/{row["cacheKey"]}.png' for row in direct.values()}
    members = {row["path"]: row["sha256"] for row in package["measuredMembers"]}
    errors = []
    if not from_guid or len(observations) != len(presentation) or observations.keys() != from_guid.keys():
        errors.append("NEW-04 native consumer set differs from its declared scope")
    if not members or members.keys() != paths or len(members) != len(package["measuredMembers"]):
        errors.append("NEW-04 measured package member set differs from its declared scope")
    for binding in direct.values():
        installed = f'KingmakerGunslinger/assets/icons/{binding["cacheKey"]}.png'
        if installed in members and hashlib.sha256((ROOT / binding["path"]).read_bytes()).hexdigest() != members[installed]:
            errors.append("NEW-04 packaged pixels differ from the catalog: " + installed)
    for guid in observations.keys() & from_guid.keys():
        row = observations[guid]
        binding = from_guid[guid]
        if (len(row["portrait"]) != 1 or row["portrait"][0]["shownIcon"] != "KMG_Icon_" + binding["cacheKey"] or
                row.get("slotImageActive") is not True or not visible_slot_bounds(row)):
            errors.append("NEW-04 native visibility or exact icon differs: " + binding["symbol"])
        if any(row.get(field) is not True for field in
               ("tooltipNamesExactFact", "tooltipDrawsFactName", "tooltipDrawsExactDescription")):
            errors.append("NEW-04 rendered tooltip name or description differs: " + binding["symbol"])
    if (native["status"] != "PASS" or native["candidateZipSha256"] != package["zipSha256"] or
            native["candidateDllSha256"] != package["dllSha256"]):
        errors.append("NEW-04 native package identity differs")
    return errors


def stable(value):
    """Compare content across processes while retaining identity checks within each run."""
    if isinstance(value, dict):
        return {k: stable(v) for k, v in value.items()
                if k not in {"instanceId", "spriteInstanceId", "textureInstanceId"}}
    if isinstance(value, list):
        return [stable(v) for v in value]
    return value

def compare_control(candidate, control):
    errors = []
    def require(condition, message):
        if not condition:
            errors.append(message)
    require(candidate["controlRun"] is False and control["controlRun"] is True and
            candidate["runId"] != control["runId"], "Two distinct candidate/control runs are required")
    require(candidate["profile"] == control["profile"], "Candidate/control module profiles differ")
    for key in ("loadedModuleSha256", "moduleVersionId"):
        require(candidate["runtimeIdentity"][key] == control["runtimeIdentity"][key], "Candidate/control executing artifact differs: " + key)
    a = {r["symbol"]: r for r in candidate["inventory"]}
    b = {r["symbol"]: r for r in control["inventory"]}
    require(a.keys() == b.keys(), "Candidate/control inventory differs")
    for symbol in a.keys() & b.keys():
        left, right = a[symbol], b[symbol]
        require((left["guid"], left["type"]) == (right["guid"], right["type"]), "Control identity differs: " + symbol)
        if left.get("registrationKind") != "blueprint-library":
            continue
        require(stable(left["before"]) == stable(right["before"]), "Control starting icon differs: " + symbol)
        for field in ("beforeGraph", "afterGraph", "beforeComponents", "afterComponents"):
            require(stable(left[field]) == stable(right[field]), "Candidate/control graph or components differ: " + symbol + ":" + field)
    a = {r["guid"]: r for r in candidate["protectedAssignments"]}
    b = {r["guid"]: r for r in control["protectedAssignments"]}
    require(len(a) == len(candidate["protectedAssignments"]) and len(b) == len(control["protectedAssignments"]) and
            a.keys() == b.keys(), "Candidate/control protected assignment set differs")
    for guid in a.keys() & b.keys():
        require(stable(a[guid]) == stable(b[guid]), "Candidate/control protected assignment differs: " + guid)
    return errors

def validate(census, build, catalog):
    errors = []
    def require(condition, message):
        if not condition:
            errors.append(message)
    require(census["schemaVersion"] == 2 and census["requiresPairedControlComparison"] is True,
            "Paired-control evidence contract is missing")
    concepts = {c["key"]: c for c in catalog["concepts"]}
    expected, integrated, _ = census_contract(catalog)
    rows = {c["symbol"]: c for c in census["inventory"]}
    require(len(rows) == len(census["inventory"]) and rows.keys() == expected.keys(), "Live consumer set differs from catalog")
    for symbol, row in rows.items():
        spec = expected.get(symbol)
        if not spec:
            continue
        require((row["guid"], row["type"]) == (spec["guid"], spec["type"]), "Live identity differs: " + symbol)
        if spec.get("runtimePresence") == "reserved-diagnostic-not-registered":
            require(row["registered"] is False and row["absenceReason"] == spec["runtimePresence"] and
                    row["beforeAbsent"] is True and row["afterAbsent"] is True,
                    "Reserved diagnostic was registered: " + symbol)
            continue
        require(row["registered"] is True, "Required consumer is absent: " + symbol)
        if spec.get("runtimePresence") == "resource-cache":
            require(row["registrationKind"] == "resource-cache" and row["sameResourceReference"] is True and
                    row["before"] == row["after"] and row["before"]["isNull"] is False and
                    row["inBlueprintLibrary"] is False and row["hasIconContract"] is False,
                    "Protected appearance resource changed: " + symbol)
            continue
        require(row["registrationKind"] == "blueprint-library", "Wrong registration mechanism: " + symbol)
        require(row["originalComponentReferencesPreserved"] is True and
                row["beforeComponents"] == row["afterComponents"][:len(row["beforeComponents"])],
                "An original component changed or moved: " + symbol)
        concept = concepts[spec["concept"]]
        if concept.get("runtimeExport") and not census["controlRun"]:
            icon = row["after"]
            size = 64 if concept["exportProfile"] == "combat-emblem-64" else 128
            require(not icon["isNull"] and icon["name"] == "KMG_Icon_" + concept["runtimeExport"]["cacheKey"], "Wrong live icon: " + symbol)
            require(icon.get("textureWidth") == size and icon.get("textureHeight") == size and
                    icon.get("rect") == [0, 0, size, size] and icon.get("pixelsPerUnit") == 100,
                    "Live sprite geometry differs: " + symbol)
        elif concept.get("runtimeExport"):
            require(row["before"] == row["after"], "Control mapping was not disabled: " + symbol)
    for stage in ("immediate", "late"):
        observed = census[stage]
        require(observed["mappedConsumers"] == catalog["runtimeMapping"]["paintedConsumerCount"], "Mapped count differs at " + stage)
        require(observed["reservedAbsent"] is True, "Reserved diagnostic leaked at " + stage)
        kinds = ("mapped", "protected", "graphs", "resources") if stage == "immediate" else ("mapped", "resources")
        for kind in kinds:
            require(observed[kind + "Exact"] is True, kind + " assignments/graph failed at " + stage)
        require(observed["originalComponentsPreserved"] is True, "Original components changed at " + stage)
    require(bool(census["protectedAssignments"]), "Protected live assignments are absent")
    # All immediate assignments must be identical above. Every late transition
    # is compared with the same-artifact no-mapping control, without exceptions
    # for particular foreign mods, identities or component types.
    reuse = {r["symbol"]: r for r in census["nativeReuse"]}
    expected_reuse = {s: c for s, c in expected.items() if c["disposition"] == "native-semantic-reuse"}
    require(reuse.keys() == expected_reuse.keys() and len(reuse) == len(census["nativeReuse"]), "Native reuse consumer set differs")
    for symbol, row in reuse.items():
        spec = expected_reuse.get(symbol)
        if spec:
            require(row["sameSpriteReference"] is True and row["donorGuid"] ==
                    catalog["currentArtSources"][spec["currentArt"]]["nativeDonorGuid"], "Wrong native donor reuse: " + symbol)
    exports = {r["key"]: r for r in census["exports"]}
    require(exports.keys() == integrated.keys() and len(exports) == len(census["exports"]), "Live export set differs")
    for key, row in exports.items():
        if key not in integrated:
            continue
        concept = integrated[key]
        manifest = read_json(ROOT, concept["assetAuthority"]["manifest"])
        record = next(r for r in manifest["records"] if r["key"] == key)
        require(row["installedPath"] == concept["runtimeExport"]["installedPath"] and
                row["installedSha256"] == record["exportSha256"], "Installed export differs: " + key)
    identity = census["runtimeIdentity"]
    require(identity["loadedModuleSha256"] == build["dllSha256"], "Executing DLL differs from qualified artifact")
    require(identity["moduleVersionId"] == build["dllMvid"], "Executing MVID differs from qualified artifact")
    require(census["saveStateTouched"] is False, "Icon census touched save state")
    return errors

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--census", type=Path)
    parser.add_argument("--build-manifest", type=Path)
    parser.add_argument("--control", type=Path)
    parser.add_argument("--new04", type=Path)
    parser.add_argument("--package-evidence", type=Path)
    args = parser.parse_args()
    using_new04 = args.new04 is not None
    if using_new04:
        if not args.package_evidence or any((args.census, args.build_manifest, args.control)):
            parser.error("--new04 requires --package-evidence and cannot be combined with census mode")
    elif not all((args.census, args.build_manifest, args.control)) or args.package_evidence:
        parser.error("census mode requires --census, --build-manifest and --control")
    try:
        catalog = read_json(ROOT, CATALOG)
        if using_new04:
            native = json.loads(args.new04.read_text(encoding="utf-8-sig"))
            package = json.loads(args.package_evidence.read_text(encoding="utf-8-sig"))
            errors = validate_visible_buff_evidence(catalog, native, package)
        else:
            census = json.loads(args.census.read_text(encoding="utf-8-sig"))
            build = json.loads(args.build_manifest.read_text(encoding="utf-8-sig"))
            control = json.loads(args.control.read_text(encoding="utf-8-sig"))
            errors = validate(census, build, catalog) + validate(control, build, catalog) + compare_control(census, control)
    except (KeyError, TypeError, ValueError, OSError) as exc:
        errors = ["Invalid live icon evidence: " + str(exc)]
    for error in errors:
        print("FAIL:", error)
    if not errors and using_new04:
        print("PASS: NEW-04 scoped native icons and measured package member inventory.")
    elif not errors:
        print("PASS: candidate/control live consumers, mappings, native reuse, protected transitions, graphs, exports and executing artifact.")
        print("Native UI placement and owner visual approval remain separate gates.")
    return bool(errors)

if __name__ == "__main__":
    raise SystemExit(main())
