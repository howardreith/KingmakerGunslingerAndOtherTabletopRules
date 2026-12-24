"""Read-only icon authoring gate. No image generation and no runtime dependency."""
from __future__ import annotations
import argparse
import hashlib
import json
import re
import struct
import sys
import zlib
import xml.etree.ElementTree as ET
from pathlib import Path

CATALOG = "assets-source/original-icons/icon-catalog.json"
PILOT = "assets-source/original-icons/icon-overhaul-v2/pilot/pilot-manifest.json"
PRODUCTION = "assets-source/original-icons/icon-overhaul-v2/production/production-manifest.json"
REFERENCES = "docs/art/icon-reference-records.json"
DISPOSITIONS = {
    "original-required", "intentional-family-share", "native-semantic-reuse",
    "protected-existing", "native-monogram", "hidden-internal", "review-out-of-scope"
}
def read_json(root, path):
    return json.loads((root / path).read_text(encoding="utf-8-sig"))

def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def presentation_delta_matches(text, record):
    text = text.replace("\r\n", "\n")
    # Gameplay extensions must enumerate exact authorized hunks. Reverse them
    # before checking the original presentation baseline, preserving all old art.
    for edit in record.get("authorizedFeatureEdits", []):
        if text.count(edit["after"]) != 1:
            return False
        text = text.replace(edit["after"], edit["before"])
    if text.count(record["after"]) != 1:
        return False
    restored = text.replace(record["after"], record["before"])
    return hashlib.sha256(restored.encode("utf-8")).hexdigest() == record["baselineSha256"]

def assignment_edits_match(text, record):
    """Reverse the exact authorized non-art hunks, then require the ORIGINAL
    pinned hash.

    protectedAssignmentFiles is otherwise a bare whole-file hash, which leaves
    only two options for an art-neutral gameplay edit: re-pin the hash, which
    throws the baseline evidence away, or withdraw the edit. This is the same
    bounded mechanism authorizedPresentationDeltas already uses, applied to the
    whole-file records: the declared hunks are reversed and the result must hash
    to the record's EXISTING sha256, so the baseline is still the thing being
    proved.

    Rejects a hunk that is missing or appears more than once, so a listed edit
    cannot be silently duplicated. Any unlisted change - including an altered
    icon assignment - survives the reversal and breaks the hash.
    """
    text = text.replace("\r\n", "\n")
    for edit in record["authorizedAssignmentEdits"]:
        if text.count(edit["after"]) != 1:
            return False
        text = text.replace(edit["after"], edit["before"])
    return hashlib.sha256(text.encode("utf-8")).hexdigest() == record["sha256"]

def inside(root, value):
    if not isinstance(value, str) or not value or "\\" in value:
        raise ValueError("Expected nonempty repository-relative forward-slash path")
    path = (root / value).resolve()
    if Path(value).is_absolute() or not path.is_relative_to(root.resolve()):
        raise ValueError("Path escapes repository: " + value)
    # Exact spelling is part of the package contract even on case-insensitive Windows.
    cursor = root.resolve()
    for part in Path(value).parts:
        if part not in {p.name for p in cursor.iterdir()}:
            raise ValueError("Missing path or incorrect case: " + value)
        cursor = cursor / part
    return path

def png_info(path):
    data = path.read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("Not PNG: " + str(path))
    offset, ihdr, idat, ended = 8, None, [], False
    while offset < len(data):
        if offset + 12 > len(data):
            raise ValueError("Truncated PNG")
        size = struct.unpack_from(">I", data, offset)[0]
        tag = data[offset + 4:offset + 8]
        chunk = data[offset + 8:offset + 8 + size]
        end = offset + 12 + size
        if end > len(data) or zlib.crc32(tag + chunk) != struct.unpack_from(">I", data, end - 4)[0]:
            raise ValueError("Invalid PNG chunk or CRC")
        if tag == b"IHDR":
            if ihdr is not None or size != 13:
                raise ValueError("Invalid PNG IHDR")
            ihdr = struct.unpack(">IIBBBBB", chunk)
        if tag == b"IDAT":
            idat.append(chunk)
        if tag == b"IEND":
            ended = True
            if end != len(data):
                raise ValueError("Trailing PNG data")
            break
        offset = end
    if not ended or not ihdr or not idat:
        raise ValueError("Incomplete PNG")
    w, h, depth, color, compression, filtering, interlace = ihdr
    if not (0 < w <= 16384 and 0 < h <= 16384):
        raise ValueError("Invalid PNG dimensions")
    if depth == 8 and color in (2, 6) and interlace == 0:
        raw = zlib.decompress(b"".join(idat))
        if len(raw) != h * (1 + w * (3 if color == 2 else 4)):
            raise ValueError("PNG scanline size mismatch")
    return {"size": [w, h], "depth": depth, "color": color, "interlace": interlace}

def production_brief_errors(brief, concept, consumers, concepts):
    """Check that the creative brief describes the catalog's real UI contract."""
    key = concept["key"]
    errors = []
    for field in ["behavior", "prompt", "subjectAndSilhouette"]:
        if not isinstance(brief.get(field), str) or not brief[field].strip():
            errors.append("Missing production brief " + field + ": " + key)
    if brief.get("artFamily") != concept["family"] or brief.get("reviewGroup") != concept.get("reviewGroup"):
        errors.append("Production brief family mismatch: " + key)
    if brief.get("exportProfile") != concept["exportProfile"]:
        errors.append("Production brief export profile mismatch: " + key)
    expected_surfaces = sorted({c["surface"] for c in consumers if c["concept"] == key})
    if not expected_surfaces or brief.get("uiSurfaces") != expected_surfaces:
        errors.append("Production brief UI surfaces mismatch: " + key)
    confused = brief.get("confusedWith")
    if not isinstance(confused, list) or not confused or any(c == key or c not in concepts for c in confused):
        errors.append("Production brief lacks valid confusion comparisons: " + key)
    forbidden = brief.get("forbiddenInterpretations")
    if not isinstance(forbidden, list) or not forbidden or any(not isinstance(v, str) or not v.strip() for v in forbidden):
        errors.append("Production brief lacks forbidden interpretations: " + key)
    return errors

def compiled_authority_errors(root, catalog, project_text=None):
    """An authoring source file on disk must also reach the actual mod DLL."""
    project = root / "src/KingmakerGunslinger/KingmakerGunslinger.csproj"
    tree = ET.fromstring(project.read_text(encoding="utf-8-sig") if project_text is None else project_text)
    compiled = {(project.parent / node.attrib["Include"].replace("\\", "/")).resolve()
                for node in tree.findall(".//{http://schemas.microsoft.com/developer/msbuild/2003}Compile")}
    sources = {entry["source"] for entry in catalog["uiEntries"]}
    sources.update(entry["factSlotPresentation"]["source"] for entry in catalog["uiEntries"] if entry.get("factSlotPresentation"))
    if catalog.get("runtimeMapping"):
        sources.add(catalog["runtimeMapping"]["source"])
    return ["Icon authority is absent from compiled project: " + source for source in sorted(sources)
            if (root / source).resolve() not in compiled]

def runtime_mapping_errors(root, catalog, source_text=None):
    """Check compiled exact bindings and the source/installed destination contract."""
    mapping = catalog.get("runtimeMapping")
    concepts = {c["key"]: c for c in catalog["concepts"]}
    if not mapping:
        return ["Integrated exports lack compiled mapping authority"] if any(c.get("runtimeExport") for c in concepts.values()) else []
    errors = compiled_authority_errors(root, catalog)
    if source_text is None:
        source_text = inside(root, mapping["source"]).read_text(encoding="utf-8-sig")
    observed = re.findall(r'new Binding\("([^"]+)", "([^"]+)", typeof\((\w+)\)\)', source_text)
    painted = {(c["symbol"], c["concept"], c["type"]) for c in catalog["consumers"]
               if concepts[c["concept"]]["family"] == "painted-magical"}
    emblem_keys = mapping.get("additionalEmblemConcepts", [])
    if len(emblem_keys) != len(set(emblem_keys)) or any(
            key not in concepts or concepts[key]["family"] != "combat-emblem" or
            concepts[key]["exportProfile"] != "combat-emblem-64" for key in emblem_keys):
        errors.append("Additional emblem mapping must name distinct combat-emblem-64 concepts")
    emblems = {(c["symbol"], c["concept"], c["type"]) for c in catalog["consumers"]
               if c["concept"] in emblem_keys}
    expected = painted | emblems
    if len(observed) != len(set(observed)) or set(observed) != expected or source_text.count("new Binding(") != len(observed):
        errors.append("Compiled owned icon bindings disagree with exact catalog consumers")
    keys = {row[1] for row in expected}
    if mapping["paintedConsumerCount"] != len(painted) or mapping["paintedConceptCount"] != len({row[1] for row in painted}):
        errors.append("Integrated icon coverage counts disagree")
    if mapping.get("additionalEmblemConsumerCount", 0) != len(emblems) or set(emblem_keys) != {row[1] for row in emblems}:
        errors.append("Additional emblem coverage counts disagree")
    for key in keys:
        runtime = concepts[key].get("runtimeExport", {})
        if runtime != {"path": f"assets/game/icons/{key}.png", "installedPath": f"assets/icons/{key}.png", "cacheKey": key}:
            errors.append("Integrated icon path/cache contract mismatch: " + key)
    visible_buffs = mapping.get("visibleBuffAssignments", [])
    # These addresses are typed, registered object references in the core
    # cache's Apply stage, separate from late symbolic OwnedIconAssignments.
    cache = (root / "src/KingmakerGunslinger/Blueprints/ProjectAssetIcons.cs").read_text(encoding="utf-8-sig")
    source_targets = re.findall(
        r'factAccess\.SetIcon\(\s*((?:gunslinger\.(?:Deadeye|BleedingWound)|easternWeapons\.Named\.Buffs\.FallingPetal)[^,\n]*),\s*(?:Require\("([^"]+)"\)|(fallingPetal\.Item\.Icon))\)',
        cache)
    expected_targets = [(row["target"], "" if row.get("sharedFrom") else row["cacheKey"],
                         "fallingPetal.Item.Icon" if row.get("sharedFrom") else "") for row in visible_buffs]
    consumers = {row["symbol"]: row for row in catalog["consumers"]}
    if source_targets != expected_targets or len({row["symbol"] for row in visible_buffs}) != len(visible_buffs):
        errors.append("Selected visible buff cache bindings disagree with the catalog")
    for row in visible_buffs:
        consumer = consumers.get(row["symbol"], {})
        concept = concepts.get(consumer.get("concept"), {})
        cache_key = row["cacheKey"]
        runtime = concept.get("runtimeExport", {})
        source = catalog["currentArtSources"].get(consumer.get("currentArt"), {})
        if (consumer.get("type") != "BlueprintBuff" or
                row["path"] != f"assets/game/icons/{cache_key}.png" or
                (runtime and runtime != {"cacheKey": cache_key, "path": row["path"],
                                         "installedPath": f"assets/icons/{cache_key}.png"}) or
                (not runtime and (consumer.get("disposition") != "intentional-family-share" or
                                  source.get("source") != row["path"]))):
            errors.append("Selected visible buff path or cache authority differs: " + row["symbol"])
        if row.get("sharedFrom") and (
                row["target"] != "easternWeapons.Named.Buffs.FallingPetal" or
                row["sharedFrom"] != "KMG.EasternWeapons.Wakizashi.FallingPetal" or
                "var fallingPetal = easternWeapons.Named.Require(EasternWeaponNamedKind.FallingPetal);" not in cache):
            errors.append("Falling Petal must inherit the exact named weapon's final sprite")
    census = (root / "src/KingmakerGunslinger/RuntimeTesting/IconConsumerCensus.cs").read_text(encoding="utf-8-sig")
    prefix_region = census.split("string[] CoveragePrefixes = {", 1)[1].split("};", 1)[0]
    if re.findall(r'"([^"]+)"', prefix_region) != catalog["coveragePrefixes"]:
        errors.append("Live icon census prefixes disagree with catalog")
    additional_region = census.split("string[] AdditionalSymbols = {", 1)[1].split("};", 1)[0]
    if re.findall(r'"([^"]+)"', additional_region) != catalog["additionalRequiredSymbols"]:
        errors.append("Live icon census additional identities disagree with catalog")
    reuse = re.findall(r'new\[\] \{ "([^"]+)", "([^"]+)" \}', census)
    expected_reuse = [(c["symbol"], catalog["currentArtSources"][c["currentArt"]]["nativeDonorGuid"])
                      for c in catalog["consumers"] if c["disposition"] == "native-semantic-reuse"]
    if reuse != expected_reuse:
        errors.append("Live native icon reuse rules disagree with catalog")
    return errors

# Consumers a concept's own name cannot imply. Each is a deliberate extra use of
# that concept's art; anything else outside the roster pattern is a defect.
SUMMON_EXTRA_CONSUMERS = {
    "remove-stirge": ["KMG.Summoning.Special.Stirge.Remove"],
    "salamander": ["KMG.Summoning.Special.Salamander.CombatTraits",
                   "KMG.Summoning.Special.Salamander.UnitType"],
    "constrictor-snake": ["KMG.Summoning.Special.ConstrictorSnake.CombatTraits"],
    "hill-giant": ["KMG.Summoning.Giant.HillUnitType"],
    "stone-giant": ["KMG.Summoning.Giant.StoneUnitType"],
    "fire-giant": ["KMG.Summoning.Giant.FireUnitType"],
    "trumpet-blast": ["KMG.Summoning.OutsiderCelestial.TrumpetArchon.TrumpetBlast",
                      "KMG.Summoning.OutsiderCelestial.TrumpetArchon.TrumpetParalyzed"],
    "lullaby": ["KMG.Summoning.FeyCelestial.LillendAzata.Lullaby",
                "KMG.Summoning.FeyCelestial.LillendAzata.LullabyBuff"],
}
SUMMON_ROSTER_SYMBOL = re.compile(
    r"KMG\.Summoning\.(?:Unit\.([A-Za-z0-9]+)|Natural\.([A-Za-z0-9]+)\.UnitType"
    r"|Ability\.(?:SM|SNA)\.Tier\d\.([A-Za-z0-9]+)\.[A-Za-z0-9.]+"
    r"|NativeOption\.(?:SM|SNA)\.Tier\d\.([A-Za-z0-9]+)\.[A-Za-z0-9]+)")

def summon_consumer_errors(icons, registry_entries):
    """Compare the summon manifest with the active ledger in both directions."""
    errors = []
    names = {}
    for icon in icons:
        token = "".join(part[:1].upper() + part[1:] for part in icon["key"].split("-") if part)
        if token in names:
            errors.append("Duplicate summon concept: " + icon["key"])
        names[token] = icon["key"]
    active = {e["symbol"] for e in registry_entries if e.get("status") == "active"}
    required = {}
    for symbol in active:
        match = SUMMON_ROSTER_SYMBOL.fullmatch(symbol)
        if not match:
            continue
        token = next(group for group in match.groups() if group)
        if token in names:
            required[symbol] = names[token]
        elif not match.group(2):  # A shared creature type (GiantAnt) may serve several concepts.
            errors.append("Summon consumer has no art concept: " + symbol)
    for key, symbols in SUMMON_EXTRA_CONSUMERS.items():
        if key not in names.values():
            errors.append("Extra summon consumer names no concept: " + key)
        for symbol in symbols:
            required[symbol] = key
    recorded = {}
    for icon in icons:
        for symbol in icon["blueprintSymbols"]:
            if symbol in recorded:
                errors.append("Duplicate summon consumer: " + symbol)
            recorded[symbol] = icon["key"]
            if symbol not in active:
                errors.append("Stale delegated summon consumer: " + symbol)
            elif symbol not in required:
                errors.append("Unexpected summon consumer: " + symbol + " on " + icon["key"])
            elif required[symbol] != icon["key"]:
                errors.append("Summon consumer on the wrong concept: " + symbol + " on " + icon["key"])
    for symbol in sorted(set(required) - set(recorded)):
        errors.append("Missing summon consumer: " + symbol + " on " + required[symbol])
    return errors

def validate(root, catalog=None, pilot=None, references=None, registry=None, production=None, summoning=None):
    """Optional in-memory documents support corruption tests without mutating files."""
    root = Path(root).resolve()
    catalog = read_json(root, CATALOG) if catalog is None else catalog
    pilot = read_json(root, PILOT) if pilot is None else pilot
    production = read_json(root, PRODUCTION) if production is None else production
    references = read_json(root, REFERENCES) if references is None else references
    registry = read_json(root, "blueprints/blueprints.json") if registry is None else registry
    errors = []
    def require(ok, message):
        if not ok:
            errors.append(message)
    def file_check(path, expected=None, size=None):
        try:
            target = inside(root, path)
            if expected is not None:
                require(bool(re.fullmatch("[0-9a-f]{64}", expected)), "Invalid hash: " + path)
                require(sha256(target) == expected, "Hash mismatch: " + path)
            if size is not None:
                require(png_info(target)["size"] == size, "PNG dimensions: " + path)
            return target
        except (ValueError, OSError, zlib.error, struct.error) as exc:
            errors.append(str(exc))
            return None

    require(catalog.get("schemaVersion") == 1, "Unsupported catalog schema")
    for path in [catalog["guide"], catalog["referenceIndex"], REFERENCES,
                 "reports/icon-overhaul/PILOT-REVIEW.html"]:
        file_check(path)
    for path in ["AGENTS.md", "README.md"]:
        text = (root/path).read_text(encoding="utf-8-sig")
        require("docs/ICON-ART-GUIDE.md" in text, "Guide discovery missing: " + path)
    for group in ["delegatedManifests", "protectedFiles", "protectedAssignmentFiles"]:
        require(bool(catalog[group]), "Empty " + group)
        seen = set()
        for record in catalog[group]:
            require(record["path"] not in seen, "Duplicate " + group + ": " + record["path"])
            seen.add(record["path"])
            # A record may declare exact authorized non-art hunks. Only
            # protectedAssignmentFiles may do so, and the pinned sha256 is still
            # the baseline that has to be reproduced after reversing them.
            edits = record.get("authorizedAssignmentEdits")
            if not edits:
                file_check(record["path"], record["sha256"])
                continue
            # Every precondition must hold BEFORE the file is read as text: a
            # record in the wrong group may well be a PNG, and reading it as
            # UTF-8 would raise rather than report.
            if group != "protectedAssignmentFiles":
                errors.append(
                    "authorizedAssignmentEdits is only valid on protectedAssignmentFiles: "
                    + record["path"])
                file_check(record["path"], record["sha256"])
                continue
            if not (isinstance(edits, list) and bool(edits)
                    and all(isinstance(e, dict) and isinstance(e.get("before"), str)
                            and isinstance(e.get("after"), str) and e["before"] != e["after"]
                            and e["after"].strip() for e in edits)):
                errors.append("Malformed authorizedAssignmentEdits: " + record["path"])
                continue
            if not (isinstance(record.get("authorization"), str)
                    and record["authorization"].strip()):
                errors.append(
                    "authorizedAssignmentEdits requires a recorded authorization: "
                    + record["path"])
                continue
            target = file_check(record["path"])
            if target:
                try:
                    text = target.read_text(encoding="utf-8")
                except (ValueError, OSError) as exc:
                    errors.append("Unreadable authorized assignment source: "
                                  + record["path"] + ": " + str(exc))
                    continue
                require(assignment_edits_match(text, record),
                        "Change outside authorized assignment edit: " + record["path"])
    file_check(catalog["baseline"]["registryPath"], catalog["baseline"]["registrySha256"])
    for delta in catalog["authorizedPresentationDeltas"]:
        target = file_check(delta["path"])
        if target:
            require(presentation_delta_matches(target.read_text(encoding="utf-8"), delta),
                    "Change outside authorized presentation delta: " + delta["path"])
    entries = {e["symbol"]: e for e in registry["entries"]}
    errors.extend(runtime_mapping_errors(root, catalog))
    required = {s for s in entries if any(s.startswith(p) for p in catalog["coveragePrefixes"])}
    required.update(catalog["additionalRequiredSymbols"])
    consumers = catalog["consumers"]
    actual = {c["symbol"] for c in consumers}
    require(len(actual) == len(consumers), "Duplicate consumer")
    require(not required - actual, "Missing consumer: " + ", ".join(sorted(required - actual)))
    concepts = {c["key"]: c for c in catalog["concepts"]}
    require(len(concepts) == len(catalog["concepts"]), "Duplicate concept")
    for consumer in consumers:
        symbol = consumer["symbol"]
        original = entries.get(symbol)
        require(original is not None, "Unknown consumer: " + symbol)
        if original:
            require(consumer["guid"] == original["guid"] and consumer["type"] == original["plannedType"],
                    "Identity mismatch: " + symbol)
            expected_presence = ("resource-cache" if original["plannedType"] == "EquipmentEntity" else "registered") if original["status"] == "active" else "reserved-diagnostic-not-registered"
            require(consumer.get("runtimePresence", "registered") == expected_presence,
                    "Runtime registration contract mismatch: " + symbol)
            if expected_presence == "reserved-diagnostic-not-registered":
                require(symbol == "KMG.ElementalRaces.Diagnostics.ProbeRace" and original["status"] == "reserved" and
                        consumer["disposition"] == "hidden-internal", "Unexpected absent consumer exception: " + symbol)
            if expected_presence == "resource-cache":
                require(consumer["disposition"] == "protected-existing" and consumer["concept"] == "protected-appearance",
                        "Appearance resource protection missing: " + symbol)
        require(consumer["disposition"] in DISPOSITIONS, "Invalid disposition: " + symbol)
        require(consumer["concept"] in concepts, "Unknown concept: " + symbol)
        require(consumer["currentArt"] in catalog["currentArtSources"], "Unknown art source: " + symbol)
        for field in ["reason", "publication", "surface", "name", "module"]:
            require(bool(consumer.get(field)), "Missing consumer " + field + ": " + symbol)
    for record in catalog["currentArtSources"].values():
        file_check(record["source"])
    for record in references["projectReferences"]:
        file_check(record["path"], record["sha256"], record["size"])
        require(bool(record["approvalScope"]), "Reference lacks approval scope: " + record["id"])
    for record in references["nativeReferences"]:
        require(record["publication"] == "local-reference-only", "Native reference publication is forbidden")
        require(bool(re.fullmatch("[0-9a-f]{64}", record["sha256"])), "Invalid local reference hash")
    require(references["candidateReferenceAuthority"] == PILOT, "Competing candidate reference authority")

    all_records = pilot["records"] + production["records"]
    records = {r["key"]: r for r in all_records}
    require(len(records) == len(all_records), "Duplicate asset key")
    authorities = {r["key"]: manifest for manifest, document in
                   [(PILOT, pilot), (PRODUCTION, production)] for r in document["records"]}
    exported_hashes = {}
    for key, record in records.items():
        manifest = authorities[key]
        file_check(record["source"], record["sourceSha256"], record["sourceSize"])
        path = file_check(record["export"], record["exportSha256"], record["exportSize"])
        require(record["source"] != record["export"], "Export overwrites original: " + key)
        if path:
            try:
                info = png_info(path)
                require(info["depth"] == 8 and info["color"] == 6 and info["interlace"] == 0,
                        "Runtime export must be 8-bit noninterlaced RGBA: " + key)
            except (ValueError, zlib.error, struct.error) as exc:
                errors.append(str(exc))
        profile = concepts.get(key, {}).get("exportProfile")
        require(profile in {"combat-emblem-64", "project-painted-128"},
                "Unsupported authored export profile: " + key)
        require(record["exportSize"] == ([64, 64] if profile == "combat-emblem-64" else [128, 128]),
                "Export profile mismatch: " + key)
        require(record["export"] == str(Path(manifest).parent / "exports" / (key + ".png")).replace("\\", "/"),
                "Candidate silently promoted or renamed: " + key)
        if manifest == PRODUCTION:
            brief_path = file_check(record["brief"])
            if brief_path:
                brief = read_json(root, record["brief"])
                require(brief["key"] == key and brief["source"] == record["source"] and
                        brief["sourceSha256"] == record["sourceSha256"], "Production brief/source mismatch: " + key)
                if key in concepts:
                    errors.extend(production_brief_errors(brief, concepts[key], consumers, concepts))
                for source in brief["implementationReferences"]:
                    file_check(source)
                for reference in brief["referenceImages"]:
                    file_check(reference["path"])
                    require(bool(reference["role"]), "Missing reference role: " + key)
                for revision in brief.get("revisions", []):
                    file_check(revision["path"], revision["sha256"])
        same = exported_hashes.setdefault(record["exportSha256"], key)
        require(same == key, "Distinct concepts duplicate artwork: " + same + " / " + key)
        concept = concepts.get(key)
        require(concept is not None, "Uncataloged artwork: " + key)
        if concept:
            require(concept["assetAuthority"] == {"manifest": manifest, "key": key},
                    "Competing asset authority: " + key)
            review = concept["visualReview"]
            if review["status"] == "approved":
                require(record["visualStatus"] == "approved",
                        "Catalog approval not frozen in manifest: " + key)
                require(review["reviewedExportSha256"] == record["exportSha256"],
                        "Stale visual approval hash: " + key)
                require(bool(review.get("evidence")), "Approval lacks owner evidence: " + key)
                if review.get("evidence"):
                    file_check(review["evidence"])
            else:
                require(review["reviewedExportSha256"] is None,
                        "Unapproved image has an approval hash: " + key)
        if record["visualStatus"] != "approved":
            require(record["approvedHash"] is None, "Candidate auto-approved: " + key)
        else:
            require(concept and concept["visualReview"]["status"] == "approved",
                    "Pilot approval not recorded in catalog: " + key)
            require(record["approvedHash"] == record["exportSha256"],
                    "Stale manifest approval hash: " + key)
    for key, concept in concepts.items():
        require(bool(concept["sharingReason"]), "Missing sharing reason: " + key)
        authority = concept.get("assetAuthority")
        if catalog.get("artProductionStatus") in {"complete-main-scope-candidates", "complete-main-scope-owner-approved-images"} and concept["family"] in {"painted-magical", "combat-emblem"}:
            require(bool(authority), "Completed art scope has missing candidate: " + key)
        if authority:
            require(authority["key"] in records and authority["key"] == key and
                    authority["manifest"] == authorities.get(key),
                    "Unresolved asset authority: " + key)
            runtime = concept.get("runtimeExport")
            if runtime and key in records:
                file_check(runtime["path"], records[key]["exportSha256"], records[key]["exportSize"])
        require(bool(concept["technicalStatus"]) and bool(concept["visualReview"]["status"]),
                "Technical/visual status missing: " + key)

    ui_ids = set()
    for entry in catalog["uiEntries"]:
        require(entry["id"] not in ui_ids, "Duplicate UI entry: " + entry["id"])
        ui_ids.add(entry["id"])
        original = entries.get(entry["parameterSymbol"])
        require(original is not None and original["guid"] == entry["parameterGuid"],
                "UI parameter identity mismatch: " + entry["id"])
        require(entry["nativeAcronym"] == entry["name"][0] and entry["name"] in {"Blunderbuss", "Musket", "Pistol"},
                "Unexpected firearm publication: " + entry["id"])
        file_check(entry["source"])
    require(len(ui_ids) == 15, "Expected 5 parametrized families x 3 native firearm entries")

    # Delegate summoning placement ownership rather than copying its 693-entry mapping.
    summoning = read_json(root, "assets-source/original-icons/expanded-summoning/icon-manifest.json") if summoning is None else summoning
    errors.extend(summon_consumer_errors(summoning["icons"], registry["entries"]))
    prompts = read_json(root, "assets-source/original-icons/icon-overhaul-v2/pilot/production-prompts.json")
    for revision in prompts["revisionInputs"]:
        file_check(revision["path"], revision["sha256"])
    return errors

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    try:
        errors = validate(args.root)
    except (KeyError, TypeError, ValueError, OSError) as exc:
        errors = ["Invalid icon catalog: " + str(exc)]
    if errors:
        for error in errors:
            print("FAIL:", error)
        return 1
    print("PASS: icon catalog coverage, identities, references, candidate PNGs, delegated manifests and protected bytes/assignment source.")
    print("Visual approval and native UI/runtime qualification remain separate gates.")
    return 0

if __name__ == "__main__":
    sys.exit(main())
