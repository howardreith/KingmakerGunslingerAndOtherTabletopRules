#!/usr/bin/env python3
"""Read-only comparison with the adjacent summon portrait audit. No game or pixel tests."""
import argparse
import csv
import hashlib
import json
import struct
from collections import Counter
from pathlib import Path

DATA = Path(__file__).resolve().parent / "data"
ART = "assets-source/original-icons/expanded-summoning"
GAME = "assets/game/icons/expanded-summoning"
GAPS = {"KMG.Summoning.Unit.Nalfeshnee", "KMG.Summoning.Ability.SM.Tier9.Nalfeshnee.One"}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def rows(name):
    with (DATA / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def match(label, actual, expected):
    for field, value in expected.items():
        require(actual.get(field) == value, f"{label}: check {field}, expected {value}")


def exact(label, items, expected):
    delta = Counter(items)
    delta.subtract(list(expected))
    for item, count in delta.items():
        if count:
            issue = "missing" if count < 0 else "duplicate or unexpected"
            raise ValueError(f"{label}: {issue} {item}")


def png_hash(path, size, colors):
    data = path.read_bytes()
    header = b"\x89PNG\r\n\x1a\n\0\0\0\rIHDR" + struct.pack(">IIB", size, size, 8)
    require(len(data) > 33 and data.startswith(header) and data[25] in colors,
            f"{path}: expected {size}x{size} 8-bit PNG, color type in {colors}")
    return hashlib.sha256(data).hexdigest()


def manifest(path, keys):
    data = read(path)
    match(path, data, {"schemaVersion": 1, "count": len(keys)})
    exact(path, [row["key"] for row in data["icons"]], keys)
    return {row["key"]: row for row in data["icons"]}


def consumers(repo, base, units, source, candidate):
    ledger = read(repo / "blueprints/blueprints.json")["entries"]
    symbols = Counter(r["symbol"] for r in ledger)
    guids = Counter(r["guid"] for r in ledger)
    registry = {r["symbol"]: r for r in ledger}
    required = {k: dict(base["extra_consumers"][k]) for k in source}

    def check(symbol, guid, kind="BlueprintAbility"):
        require(symbols[symbol] == guids[guid] == 1, f"{symbol}: missing or duplicate symbol/GUID")
        fields = {"status": "active", "guid": guid}
        if kind:
            fields["plannedType"] = kind
        match(symbol, registry[symbol], fields)

    for key, unit in units.items():
        if unit["unit_owner"] == "owned":
            symbol = "KMG.Summoning.Unit." + key.title().replace("-", "")
            check(symbol, unit["unit_guid"], "BlueprintUnit")
            required[key][symbol] = unit["unit_guid"]

    routes = rows("spell-routes.csv")
    aliases = rows("class-adapters.csv")
    require((len(routes), len(aliases)) == (1263, 4073), "Restore the two complete route tables")
    canonical = {}
    for row in routes:
        key, symbol = row["key"], row["ability_symbol_or_provider_name"]
        match(symbol, units[key], {"unit_guid": row["expected_unit_guid"]})
        if row["route"] == "spider-original":
            require(row["ability_id"] == base["spider_prefix"] + symbol, f"{symbol}: provider ID")
            continue
        canonical[row["ability_id"]] = (key, row["family"], row["tier"])
        for suffix, column in [("", "ability_id"), (".Celestial", "celestial_id"), (".Fiendish", "fiendish_id")]:
            if row[column]:
                check(symbol + suffix, row[column])
                if key in required:
                    required[key][symbol + suffix] = row[column]
    for row in aliases:
        check(row["symbol"], row["adapter_id"])
        if row["key"]:
            match(row["symbol"], units[row["key"]], {"unit_guid": row["expected_unit_guid"]})
            target = (row["key"], row["family"], row["tier"])
            require(canonical.get(row["canonical_id"]) == target, f"{row['symbol']}: wrong canonical route")
    for key, expected in required.items():
        for symbol, guid in base["extra_consumers"][key].items():
            check(symbol, guid, None)
        actual = source[key]["blueprintSymbols"]
        if key == "nalfeshnee" and not candidate:
            for symbol in sorted(GAPS.difference(actual)):
                print("KNOWN baseline omission in Nalfeshnee consumers:", symbol)
                expected.pop(symbol)
        exact(key + " consumers", actual, expected)


def verify(repo, candidate):
    base = read(DATA / "baseline.json")
    units = {r["key"]: r for r in rows("creatures.csv")}
    runtime = base["all_runtime_sha256"]
    edits = {k for k, r in units.items() if r["decision"] == "repaint"}
    require((len(units), len(runtime), len(edits)) == (149, 148, 27), "Restore audit data")
    exact("repaints", edits, base["original_source_sha256"])
    paintings = read(DATA / "artwork.json")["paintings"]
    exact("raw paintings", [p["key"] for p in paintings],
          edits | {k for k, r in units.items() if r["decision"] == "provider"})
    supplied = {p["key"]: p for p in paintings}
    for key, painting in supplied.items():
        require(int(units[key]["suggested_x"]) == painting["crop_x"], f"{key}: crop data mismatch")
    require(len({r["unit_guid"] for r in units.values()}) == len(units), "Duplicate unit IDs")
    originals = {r["sourceSha256"] for r in base["source_metadata"].values()}
    author = ART + "/icon-manifest.json"
    source = manifest(repo / author, runtime)
    game = manifest(repo / GAME / "icon-manifest.json", runtime)
    exact(GAME, [p.name for p in (repo / GAME).iterdir() if p.suffix.lower() == ".png"],
          [key + ".png" for key in runtime])
    consumers(repo, base, units, source, candidate)
    seen = set()
    skipped = 0
    for key, old in runtime.items():
        art, path = source[key], f"{GAME}/{key}.png"
        meta = dict(base["source_metadata"][key])
        digest = png_hash(repo / path, 128, (6,))
        shared = dict(width=128, height=128, format="RGBA PNG", scope=meta["scope"])
        match(path, game[key], dict(shared, file=key+".png", sha256=digest))
        if candidate and key in edits:
            require(digest not in runtime.values(), f"{key}: export the new art")
            edit = f"{ART}/edits/{key}/{key}.png"
            meta.update(originalSourceFile=meta["sourceFile"], originalSourceSha256=base["original_source_sha256"][key],
                        sourceFile=edit, sourceSha256=png_hash(repo / edit, 1254, (2, 6)))
            intake = {"repo_edit": edit, "output": path, "png_sha256": meta["sourceSha256"],
                      "old_output_sha256": old}
            match(key + " intake", intake, {name: supplied[key][name] for name in intake})
            require(meta["sourceSha256"] not in originals, f"{key}: edit repeats original")
        else:
            require(digest == old, f"{path}: changed outside the allowed repaint set")
        meta.update(shared, productionFile=path, outputSha256=digest)
        match(key, art, meta)
        for field in ("originalSourceFile", "originalSourceSha256"):
            require((field in meta) == (field in art), f"{key}: unexpected {field}")
        for field, hash_field in (("sourceFile", "sourceSha256"), ("originalSourceFile", "originalSourceSha256")):
            if field in meta and not (candidate and key in edits and field == "sourceFile"):
                file = repo / meta[field]
                if file.exists():
                    require(sha(file) == meta[hash_field], f"{file}: source hash mismatch")
                else:
                    skipped += 1
        for value in (digest, art["sourceSha256"]):
            require(value not in seen, f"{key}: duplicate PNG digest {value}")
            seen.add(value)

    catalog = read(repo / "assets-source/original-icons/icon-catalog.json")
    delegated = [r["sha256"] for r in catalog["delegatedManifests"] if r["path"] == author]
    require(delegated == [sha(repo / author)], f"Check delegated manifest pin for {author}")
    pins = [r for r in catalog["protectedFiles"] if r["path"].startswith(GAME + "/")]
    expected = {f"{GAME}/{k}.png" for k, u in units.items() if u["catalog_pinned"] == "yes"}
    exact("catalog pins", [r["path"] for r in pins], expected)
    for row in pins:
        require(sha(repo / row["path"]) == row["sha256"], f"Stale catalog pin for {row['path']}")
    print(f"PASS static checks for 148 exports, 1263 spell routes and 4073 adapters. "
          f"Skipped {skipped} absent archival files. No in-game check.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, required=True)
    parser.add_argument("--phase", choices=["baseline", "candidate"], required=True)
    args = parser.parse_args()
    try:
        verify(args.repo, args.phase == "candidate")
    except (OSError, ValueError, KeyError, TypeError, AttributeError, csv.Error) as exc:
        parser.exit(1, f"FAIL {args.phase} - {exc}\n")
