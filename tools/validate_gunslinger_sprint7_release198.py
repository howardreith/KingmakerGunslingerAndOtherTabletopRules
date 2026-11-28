"""v0.0.198: Gunslinger remediation Sprint 7 (PR #231, integrating PR #219 and its recovery children) on top of the
pinned-loader build contract (PR #220); exactly the 25 reviewed product files change from v0.0.197, version-only
metadata, no identity change, Stirge withheld."""
from __future__ import annotations
import argparse
import json
from pathlib import Path
import subprocess
import sys
sys.dont_write_bytecode = True
import validate_expanded_summoning_sprint21150 as common
from expanded_summoning_manifest import NATIVE_EXPANDED_OPTIONS, parsed_creatures, suppressed_keys
import expanded_summoning_manifest as manifest

# Reviewed product: master after PR #231. RELEASED is the v0.0.197 tag target.
PRODUCT = "72e4a222d36319f2f5e64dcd8b7ac537f6191c3b"
RELEASED = "329ad1b0738b0060f180df8931d41b3c7fb00430"
VERSION = "0.0.198"
INFORMATIONAL = VERSION + "-gunslinger-remediation-sprint7"
OLD_INFORMATIONAL = "0.0.197-elemental-persistence-coverage"
MANAGER = "0.31.1"
PINS = "scripts/loader-reference-pins.json"
PINNED = {"UnityModManager/UnityModManager.dll": "2e038ff23ab01d538dfef792096e1f5c04802d1edac3660db20d0d54c167c2c4",
          "UnityModManager/0Harmony12.dll": "aa1cd48317254985d8b700cc74953477d1b40c3022ce9aa4c95ed2b8327e1292"}
# The reviewed build path (PR #220's pinned-loader contract and PR #231's package pins): these must equal PRODUCT
# exactly.
BUILD_INPUTS = (PINS, "scripts/ReferenceProvenance.Common.ps1", "scripts/Build-Local.ps1",
                "scripts/validate-package.ps1", "scripts/DevelopmentCandidate.Common.ps1",
                "scripts/Assert-PinnedLoaderReferences.ps1", "scripts/build.ps1", "scripts/package.ps1",
                "scripts/package-documents.json", "tools/build_mod_from_private_references.py")
# The only product files that change from v0.0.197: Sprint 7's models, presentation, cues and observers, and the
# project file (Sprint 7's compile items plus PR #220's pinned-loader targets). The list is exact in both directions.
SOURCES = (
    "assets-source/original-models/sprint17-serpents/SOURCE.md",
    "assets-source/original-models/sprint17-serpents/generate_human_salamander.py",
    "assets-source/original-models/sprint39-nalfeshnee/SOURCE.md",
    "assets-source/original-models/sprint39-nalfeshnee/generate_sprint39_nalfeshnee.py",
    "assets/sprint17-serpents/salamander-human-mesh.json",
    "assets/sprint39-nalfeshnee/nalfeshnee-albedo.png",
    "assets/sprint39-nalfeshnee/nalfeshnee-mesh.json",
    "src/KingmakerGunslinger/Blueprints/ExpandedSummoningSpecialBuilder.cs",
    "src/KingmakerGunslinger/KingmakerGunslinger.csproj",
    "src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningNativeProfilePolicy.cs",
    "src/KingmakerGunslinger/RuntimeTesting/NativeIconScreenEvidence.cs",
    "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningCorrection.cs",
    "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSatyr32.cs",
    "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.ExpandedSummoningSprint26Review.cs",
    "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.Sprint7Presentation.cs",
    "src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonPlaytestR6Presentation.cs",
    "src/KingmakerGunslinger/RuntimeTesting/Sprint7ObserverPolicy.cs",
    "src/KingmakerGunslinger/Summoning/AnkylosaurusTailControl.cs",
    "src/KingmakerGunslinger/Summoning/AnkylosaurusTailImpactPolicy.cs",
    "src/KingmakerGunslinger/Summoning/DustMephitBreathPresentation.cs",
    "src/KingmakerGunslinger/Summoning/MephitBreathPolicy.cs",
    "src/KingmakerGunslinger/Summoning/SalamanderHumanBindingPolicy.cs",
    "src/KingmakerGunslinger/Summoning/SummonAbilityCastCue.cs",
    "src/KingmakerGunslinger/Summoning/SummonActionTooltipPolicy.cs",
    "src/KingmakerGunslinger/Summoning/SummonMovementTargetTooltipPatch.cs",
)
# The merged product tree reviewed in PR #231. It equals the natively qualified development candidate's tree, and the
# candidate's product roots equal PRODUCT exactly (no follow-up after qualification).
PRODUCT_TREE = "8b04d87830cc1befe12e0fc0a25ba80dd1742c1b"
CANDIDATE = "66a0b9c724e7a16e425b5e21ac962cd441eaced6"
ASSEMBLY = "src/KingmakerGunslinger/Properties/AssemblyInfo.cs"
ROOTS = ("src/KingmakerGunslinger", "assets", "assets-source", "blueprints")
RECORD_KEY = "gunslingerSprint7Release198"
RELEASED_IDENTITIES = 7935
WITHHELD = {"stirge"}
PUBLIC_CHOICES = 1208


def check_product(changed, untracked):
    if set(changed) - {ASSEMBLY} or untracked:
        raise AssertionError("Product/project/assets/identities differ from reviewed source: " +
                             ", ".join(sorted(set(changed) - {ASSEMBLY}) + sorted(untracked)))


def check_release_delta(root, released_info, product_info, released_pins, product_pins, current_pins):
    """The reviewed product differs from v0.0.197 exactly in SOURCES; Info and the loader pins are unchanged; the
    product tree equals the natively qualified candidate's."""
    if product_info != released_info or released_info.get("ManagerVersion") != MANAGER:
        raise AssertionError("Info.json changed between v0.0.197 and the reviewed product")
    delta = subprocess.check_output(
        ["git", "diff", "--name-only", "--no-renames", RELEASED, PRODUCT, "--",
         *ROOTS, "Directory.Build.props"], cwd=root).decode().splitlines()
    if sorted(delta) != sorted(SOURCES):
        raise AssertionError("Product change since v0.0.197 is not exactly the reviewed Sprint 7 sources: +" +
                             ", ".join(sorted(set(delta) - set(SOURCES))) + " -" +
                             ", ".join(sorted(set(SOURCES) - set(delta))))
    tree = subprocess.check_output(["git", "rev-parse", PRODUCT + ":src/KingmakerGunslinger"],
                                   cwd=root).decode().strip()
    candidate_tree = subprocess.check_output(["git", "rev-parse", CANDIDATE + ":src/KingmakerGunslinger"],
                                             cwd=root).decode().strip()
    if tree != PRODUCT_TREE or candidate_tree != PRODUCT_TREE:
        raise AssertionError("The reviewed product tree or the qualified candidate's tree differs from " + PRODUCT_TREE)
    followup = subprocess.check_output(
        ["git", "diff", "--name-only", "--no-renames", CANDIDATE, PRODUCT, "--", *ROOTS, "Directory.Build.props"],
        cwd=root).decode().splitlines()
    if followup:
        raise AssertionError("The product differs from the natively qualified candidate: " + ", ".join(followup))
    pinned = {r.get("relativePath"): r.get("sha256") for r in product_pins.get("references", [])}
    if product_pins != released_pins or product_pins.get("minimumManagerVersion") != MANAGER or pinned != PINNED:
        raise AssertionError("The loader pins differ from the verified UMM 0.31.1 references of v0.0.197")
    if current_pins != product_pins:
        raise AssertionError("Loader pins differ from the reviewed product")
    drift = subprocess.check_output(
        ["git", "diff", "--name-only", "--no-renames", PRODUCT, "--", *BUILD_INPUTS],
        cwd=root).decode().splitlines()
    if drift:
        raise AssertionError("Reviewed build inputs changed: " + ", ".join(drift))


def check_metadata(old_info, info, old_props, props, old_assembly, assembly):
    if info != dict(old_info, Version=VERSION):
        raise AssertionError("Only Info version may change")
    if info.get("ManagerVersion") != MANAGER:
        raise AssertionError("Info ManagerVersion must stay " + MANAGER)
    expected_props = old_props.replace(
        "<KmgVersion>" + old_info["Version"] + "</KmgVersion>",
        "<KmgVersion>" + VERSION + "</KmgVersion>").replace(
            "<KmgInformationalVersion>" + OLD_INFORMATIONAL + "</KmgInformationalVersion>",
            "<KmgInformationalVersion>" + INFORMATIONAL + "</KmgInformationalVersion>")
    expected_assembly = old_assembly
    for attribute, before, after in (
            ("AssemblyVersion", old_info["Version"], VERSION),
            ("AssemblyFileVersion", old_info["Version"], VERSION),
            ("AssemblyInformationalVersion", OLD_INFORMATIONAL, INFORMATIONAL)):
        token = attribute + '("' + before + '")'
        if expected_assembly.count(token) != 1:
            raise AssertionError("Ambiguous version metadata")
        expected_assembly = expected_assembly.replace(
            token, attribute + '("' + after + '")')
    if (props.splitlines() != expected_props.splitlines() or
            assembly.splitlines() != expected_assembly.splitlines()):
        raise AssertionError("Non-version build metadata changed")


def check_ledger(released, product, current):
    """All v0.0.197 identities kept exactly and in order; none appended."""
    if current != product:
        raise AssertionError("Identities differ from exact reviewed product")
    old_entries = released["entries"]
    new_entries = current["entries"]
    if len(old_entries) != RELEASED_IDENTITIES:
        raise AssertionError("Released identity baseline differs")
    if new_entries != old_entries:
        raise AssertionError("Every released identity must be preserved exactly and in order, and none appended")
    if dict(released, entries=None) != dict(current, entries=None):
        raise AssertionError("Ledger metadata changed")


def released_creatures(root):
    text = common.blob(root, RELEASED,
        "src/KingmakerGunslinger/Summoning/ExpandedSummoningCatalog.cs").decode("utf-8-sig")
    return [dict(key=k, name=n, monster=None if m == "null" else int(m),
        templated=t == "true", ally=None if a == "null" else int(a), visual=v or n)
        for k, n, m, t, a, v in manifest.ENTRY.findall(text)]


def check_census(creatures, hidden, baseline):
    if set(hidden) != WITHHELD:
        raise AssertionError("Exactly the owner-withdrawn Stirge may be withheld")
    if creatures != baseline:
        raise AssertionError("Released creature identities, ordering or routes changed")
    monster = [c for c in creatures if c["monster"] is not None]
    ally = [c for c in creatures if c["ally"] is not None]
    totals = (len(creatures), len(monster), sum(10 - c["monster"] for c in monster),
              len(ally), sum(10 - c["ally"] for c in ally))
    withheld = sum(10 - c["ally"] for c in ally if c["key"] in WITHHELD) + \
        sum(10 - c["monster"] for c in monster if c["key"] in WITHHELD)
    if totals != (134, 112, 600, 105, 588) or \
            totals[2] + totals[4] + len(NATIVE_EXPANDED_OPTIONS) - withheld != PUBLIC_CHOICES:
        raise AssertionError("Released roster/route census differs")


def check_inherited_template_policy(root):
    """v0.0.192's DEF-05 policy stays: no twelve-name list returns."""
    path = "src/KingmakerGunslinger/Blueprints/ExpandedSummoningAbilityBuilder.cs"
    if "InheritedTemplateRemovalCreatures" in (root / path).read_text(encoding="utf-8-sig"):
        raise AssertionError("The inherited-template name list must stay replaced by the DEF-05 policy")
    if not (root / "src/KingmakerGunslinger/Summoning/InheritedTemplatePolicy.cs").is_file():
        raise AssertionError("The DEF-05 inherited-template policy is missing")


def check_static(product, current):
    record = current.get(RECORD_KEY)
    expected = dict(product, version=VERSION, milestone=INFORMATIONAL)
    expected[RECORD_KEY] = record
    if current != expected or not isinstance(record, dict) or \
            record.get("releaseVersion") != VERSION or \
            record.get("releaseInformationalVersion") != INFORMATIONAL or \
            record.get("baseStableVersion") != "0.0.197" or \
            record.get("reviewedProductSource") != PRODUCT or \
            record.get("qualifiedDevelopmentCandidate") != CANDIDATE or \
            record.get("appendedIdentities") != 0 or \
            record.get("releasedIdentityChanges") != 0 or \
            record.get("visibleChoiceTotal") != PUBLIC_CHOICES:
        raise AssertionError("Static evidence history or selected release record differs")


def validate(root):
    def blob(commit, path):
        return common.blob(root, commit, path).decode("utf-8-sig")
    changed = subprocess.check_output(
        ["git", "diff", "--name-only", "--no-renames", PRODUCT, "--", *ROOTS],
        cwd=root).decode().splitlines()
    untracked = subprocess.check_output(
        ["git", "ls-files", "--others", "--exclude-standard", "--", *ROOTS],
        cwd=root).decode().splitlines()
    check_product(changed, untracked)
    check_release_delta(root, json.loads(blob(RELEASED, "Info.json")),
        json.loads(blob(PRODUCT, "Info.json")), json.loads(blob(RELEASED, PINS)),
        json.loads(blob(PRODUCT, PINS)), common.document(root, PINS))
    # Version metadata is checked against v0.0.197, whose values the reviewed product still carries.
    check_metadata(json.loads(blob(RELEASED, "Info.json")),
        common.document(root, "Info.json"), blob(RELEASED, "Directory.Build.props"),
        (root / "Directory.Build.props").read_text(encoding="utf-8-sig"),
        blob(RELEASED, ASSEMBLY), (root / ASSEMBLY).read_text(encoding="utf-8-sig"))
    path = "blueprints/blueprints.json"
    check_ledger(json.loads(blob(RELEASED, path)), json.loads(blob(PRODUCT, path)),
        common.document(root, path))
    check_static(json.loads(blob(PRODUCT, "validation/static-validation.json")),
        common.document(root, "validation/static-validation.json"))
    check_census(parsed_creatures(), suppressed_keys(), released_creatures(root))
    check_inherited_template_policy(root)
    result = subprocess.run([sys.executable, "-B",
        str(root / "tools/expanded_summoning_manifest.py")], cwd=root,
        capture_output=True, text=True)
    if result.returncode:
        raise AssertionError(result.stdout + result.stderr)
    print("Gunslinger Sprint 7 release198 PASS: exactly the 25 reviewed product files changed from v0.0.197, the reviewed product tree equal to the natively qualified development candidate 66a0b9c724, Info and loader pins unchanged, build inputs equal to the reviewed product, exact reviewed master product and assets, all 7935 released identities preserved, none appended, 1208 public choices with Stirge withheld, the DEF-05 inherited-template policy kept, version-only product metadata")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path,
        default=Path(__file__).resolve().parents[1])
    try:
        validate(parser.parse_args().root.resolve())
    except (AssertionError, ValueError, KeyError, OSError,
            subprocess.CalledProcessError) as error:
        print("Gunslinger Sprint 7 release198 FAIL: " + str(error), file=sys.stderr)
        raise SystemExit(1)
