"""Focused corruption fixtures for the icon authoring gate; never mutate originals."""
import copy
import hashlib
import re
import sys
import unittest
from functools import lru_cache
from unittest.mock import patch
from pathlib import Path
sys.dont_write_bytecode = True
import validate_icon_catalog as validator
from validate_icon_catalog import CATALOG, PILOT, PRODUCTION, REFERENCES, read_json, validate, presentation_delta_matches, production_brief_errors, runtime_mapping_errors
from validate_icon_runtime_evidence import census_contract, validate_visible_buff_evidence
ROOT = Path(__file__).resolve().parents[1]

class IconCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        # These corruption fixtures alter only in-memory documents. Inspect each
        # immutable disk asset once per test process; all expected-hash, path and
        # identity comparisons still run for every independently mutated document.
        # Standalone repository validation remains uncached.
        for name in ("inside", "sha256", "png_info"):
            cached = patch.object(validator, name, lru_cache(maxsize=None)(getattr(validator, name)))
            cached.start()
            cls.addClassCleanup(cached.stop)
        cls.catalog = read_json(ROOT, CATALOG)
        cls.pilot = read_json(ROOT, PILOT)
        cls.production = read_json(ROOT, PRODUCTION)
        cls.references = read_json(ROOT, REFERENCES)

    def rejects(self, phrase, **documents):
        errors = validate(ROOT, **documents)
        self.assertTrue(any(phrase in error for error in errors), errors)

    def test_player_text_preserves_assignment_baselines(self):
        # Keep the original Round 2 hashes independently of the revised source pins.
        cases = [
            ("FirearmFeatBlueprints.cs", "5528f2b8d42334e852a9d5f12d6bcbcb975046c420c8cb6b6212c1341a09388d", "Configure(selection,"),
            ("GunTrainingBlueprints.cs", "cd1d5cb477ae63c5357a1f61bb6ee9718e4b5cc338cf2d29c01a6a8e66053f0e", "Configure(selection,"),
            ("ShieldOtherBlueprints.cs", "45945a5c9370442dad1582e840e49dac184d3de9205b006bedc4ccf6f97e3673", "icon);"),
        ]
        for name, sha, token in cases:
            with self.subTest(name=name):
                record, = [r for r in self.catalog["protectedAssignmentFiles"] if r["path"].endswith("/" + name)]
                self.assertEqual(sha, record["sha256"])
                text = (ROOT / record["path"]).read_text(encoding="utf-8")
                self.assertTrue(validator.assignment_edits_match(text, record))
                changed = text.replace(token, "null);" if token == "icon);" else "Configure(other,", 1)
                self.assertFalse(validator.assignment_edits_match(changed, record))
                first = record["authorizedAssignmentEdits"][0]["after"]
                self.assertFalse(validator.assignment_edits_match(text.replace(first, "", 1), record))
                self.assertFalse(validator.assignment_edits_match(text + first, record))

        native, = [r for r in self.catalog["authorizedPresentationDeltas"]
                   if r["path"].endswith("/NativeFirearmFeatIntegration.cs")]
        text = (ROOT / native["path"]).read_text(encoding="utf-8")
        self.assertTrue(presentation_delta_matches(text, native))
        changed = text.replace("kinds[index]), null,", "kinds[index]), parameter.Icon,", 1)
        self.assertFalse(presentation_delta_matches(changed, native))

    def test_current_candidate_is_technically_consistent(self):
        self.assertEqual([], validate(ROOT))

    def test_visible_buff_bindings_cannot_lose_catalog_authority(self):
        missing = copy.deepcopy(self.catalog)
        del missing["runtimeMapping"]["visibleBuffAssignments"]
        self.rejects("Selected visible buff cache bindings disagree", catalog=missing)

    def test_visible_buff_export_refuses_wrong_installed_path(self):
        stale = copy.deepcopy(self.catalog)
        concept = next(row for row in stale["concepts"] if row["key"] == "bleeding-wound-hp")
        concept["runtimeExport"]["installedPath"] = "assets/icons/bleeding-wound-health.png"
        self.rejects("Selected visible buff path or cache authority differs", catalog=stale)

    def test_visible_buffs_have_a_closed_native_evidence_scope(self):
        legacy, legacy_exports, direct = census_contract(self.catalog)
        consumers = {row["symbol"]: row for row in self.catalog["consumers"]}
        self.assertEqual(set(consumers), legacy.keys() | direct.keys())
        self.assertEqual(set(), legacy.keys() & direct.keys())
        for symbol in direct:
            self.assertNotIn(consumers[symbol]["concept"], legacy_exports)
        presentation = {}
        members = []
        for symbol, spec in direct.items():
            presentation[symbol] = {"guid": consumers[symbol]["guid"], "slotImageActive": True,
                                    "portrait": [{"shownIcon": "KMG_Icon_" + spec["cacheKey"]}],
                                    "screen": "1920x1080",
                                    "slotScreenRect": {"x": 676.9, "y": 955.4, "width": 19, "height": 19},
                                    "tooltipNamesExactFact": True, "tooltipDrawsFactName": True,
                                    "tooltipDrawsExactDescription": True}
            members.append({"path": f'KingmakerGunslinger/assets/icons/{spec["cacheKey"]}.png',
                            "sha256": hashlib.sha256((ROOT / spec["path"]).read_bytes()).hexdigest()})
        native = {"status": "PASS", "candidateZipSha256": "zip", "candidateDllSha256": "dll",
                  "observations": {"presentation": presentation}}
        package = {"zipSha256": "zip", "dllSha256": "dll", "measuredMembers": members}
        self.assertEqual([], validate_visible_buff_evidence(self.catalog, native, package))
        missing = copy.deepcopy(native)
        del missing["observations"]["presentation"][next(iter(direct))]
        self.assertIn("NEW-04 native consumer set differs from its declared scope",
                      validate_visible_buff_evidence(self.catalog, missing, package))
        inactive = copy.deepcopy(native)
        inactive["observations"]["presentation"][next(iter(direct))]["slotImageActive"] = False
        self.assertTrue(any("native visibility" in error for error in
                            validate_visible_buff_evidence(self.catalog, inactive, package)))
        for field in ("tooltipDrawsFactName", "tooltipDrawsExactDescription"):
            with self.subTest(field=field):
                absent_text = copy.deepcopy(native)
                absent_text["observations"]["presentation"][next(iter(direct))][field] = False
                self.assertTrue(any("rendered tooltip" in error for error in
                                    validate_visible_buff_evidence(self.catalog, absent_text, package)))
        for x in (-1, 1920, 1910, float("nan")):
            with self.subTest(x=x):
                off_screen = copy.deepcopy(native)
                off_screen["observations"]["presentation"][next(iter(direct))]["slotScreenRect"]["x"] = x
                self.assertTrue(any("native visibility" in error for error in
                                    validate_visible_buff_evidence(self.catalog, off_screen, package)))
        members.pop()
        self.assertIn("NEW-04 measured package member set differs from its declared scope",
                      validate_visible_buff_evidence(self.catalog, native, package))

    def test_registry_authority_pin_matches_exact_disk_bytes(self):
        import hashlib
        authority = self.catalog["baseline"]
        actual = hashlib.sha256((ROOT / authority["registryPath"]).read_bytes()).hexdigest()
        self.assertEqual(actual, authority["registrySha256"])
        stale = copy.deepcopy(self.catalog)
        stale["baseline"]["registrySha256"] = "c3bedfa7fb8b9cab7f39ff775e73de4339c3870b662660008e2f67ec4246e87c"
        self.rejects("Hash mismatch: blueprints/blueprints.json", catalog=stale)

    def test_current_delegated_authority_pin_rejects_stale_metadata(self):
        import hashlib
        path = "assets-source/original-icons/expanded-summoning/icon-manifest.json"
        authority = next(d for d in self.catalog["delegatedManifests"] if d["path"] == path)
        actual = hashlib.sha256((ROOT / path).read_bytes()).hexdigest()
        # New authorized creatures extend this manifest. Bind its current bytes
        # exactly; a concluded sprint's whole-file hash cannot admit an append.
        self.assertEqual(actual, authority["sha256"])
        stale = copy.deepcopy(self.catalog)
        next(d for d in stale["delegatedManifests"] if d["path"] == path)["sha256"] = "08e26335a0256ed34af2bbbaae70d3e7e354f63a7bb47033d9d368485f332284"
        self.rejects("Hash mismatch: " + path, catalog=stale)

    def test_summon_consumers_match_the_active_ledger_both_ways(self):
        summoning = read_json(ROOT, "assets-source/original-icons/expanded-summoning/icon-manifest.json")
        nalfeshnee = next(i for i in summoning["icons"] if i["key"] == "nalfeshnee")
        self.assertEqual(["KMG.Summoning.Ability.SM.Tier9.Nalfeshnee.One", "KMG.Summoning.Unit.Nalfeshnee"],
                         sorted(nalfeshnee["blueprintSymbols"]))
        def changed(edit):
            copied = copy.deepcopy(summoning)
            edit({i["key"]: i["blueprintSymbols"] for i in copied["icons"]})
            return copied
        unit = "KMG.Summoning.Unit.Nalfeshnee"
        # An empty list is the defect that shipped unnoticed.
        self.rejects("Missing summon consumer: " + unit, summoning=changed(lambda r: r["nalfeshnee"].clear()))
        self.rejects("Duplicate summon consumer: " + unit, summoning=changed(lambda r: r["dretch"].append(unit)))
        def move(rows):
            rows["nalfeshnee"].remove(unit)
            rows["dretch"].append(unit)
        self.rejects("Summon consumer on the wrong concept: " + unit, summoning=changed(move))
        self.rejects("Stale delegated summon consumer: KMG.Summoning.Unit.Absent",
                     summoning=changed(lambda r: r["dretch"].append("KMG.Summoning.Unit.Absent")))
        self.rejects("Missing summon consumer: KMG.Summoning.Special.Stirge.Remove",
                     summoning=changed(lambda r: r["remove-stirge"].clear()))

    def test_crocodilian_emblems_retain_the_approved_size_family(self):
        for key in ("crocodilian-sprint", "crocodilian-death-roll", "dire-crocodile-swallowed"):
            record = next(row for row in self.production["records"] if row["key"] == key)
            self.assertEqual([512, 512], record["sourceSize"])
            self.assertEqual([64, 64], record["exportSize"])
            self.assertIsNone(record["approvedHash"])
        production = copy.deepcopy(self.production)
        next(row for row in production["records"] if row["key"] == "crocodilian-sprint")["exportSize"] = [128, 128]
        self.rejects("Export profile mismatch: crocodilian-sprint", production=production)

    def test_crocodilian_emblem_bindings_cannot_lose_a_status_consumer(self):
        source = (ROOT / self.catalog["runtimeMapping"]["source"]).read_text(encoding="utf-8")
        source = "\n".join(line for line in source.splitlines()
                           if 'new Binding("KMG.Summoning.Special.DireCrocodile.SprintCooldown"' not in line)
        self.assertIn("Compiled owned icon bindings disagree with exact catalog consumers",
                      runtime_mapping_errors(ROOT, self.catalog, source))

    def test_crocodilian_emblem_scope_does_not_change_painted_history(self):
        mapping = self.catalog["runtimeMapping"]
        # The Turn Undead mission adds exactly one painted concept with nine
        # action consumers; the earlier painted history is otherwise unchanged.
        turn_undead = [c for c in self.catalog["consumers"] if c["concept"] == "turn-undead-action"]
        self.assertEqual(9, len(turn_undead))
        # The Gun Chemist mission adds its own reviewed group of painted concepts and their exact consumers.
        gun_chemist = {c["key"] for c in self.catalog["concepts"] if c.get("reviewGroup") == "gun-chemist"}
        gun_chemist_consumers = [c for c in self.catalog["consumers"] if c["concept"] in gun_chemist]
        self.assertEqual(15, len(gun_chemist))
        self.assertEqual(22, len(gun_chemist_consumers))
        recipes = {
            'KMG.GunChemist.CraftAmmunition': ('ad3bd5d24e5844d89181eb660efad9c2', 'craft-ammunition'),
            'KMG.Gunsmithing.CraftBasicAmmunition': ('8d7bb3a3e9444600b636fa58076a219b', 'craft-basic-ammunition'),
            'KMG.Gunsmithing.CraftPaperCartridges': ('936ffac5400b46b3a72fe503e0947288', 'craft-paper-cartridges'),
            'KMG.GunChemist.CraftFlareCartridges': ('a925d532c00d46d69056d38cce4813d5', 'craft-flare-cartridges'),
            'KMG.GunChemist.CraftDragonsBreathCartridges': ('4aa939484d6e4300a4ca821780d8a731', 'craft-dragons-breath-cartridges'),
        }
        self.assertEqual(recipes, {c["symbol"]: (c["guid"], c["concept"]) for c in gun_chemist_consumers
                                   if c["concept"].startswith("craft-")})
        for donor in ("flare-cartridge", "dragons-breath-cartridge"):
            self.assertEqual({"BlueprintItem", "BlueprintActivatableAbility"},
                             {c["type"] for c in gun_chemist_consumers if c["concept"] == donor})
        # Black Tentacles adds the owner's spell painting for the spell and two statuses, another for a held creature, and the scroll.
        tentacles = {c["key"] for c in self.catalog["concepts"] if c.get("reviewGroup") == "black-tentacles"}
        tentacle_consumers = [c for c in self.catalog["consumers"] if c["concept"] in tentacles]
        self.assertEqual({"black-tentacles", "held-by-black-tentacles", "scroll-of-black-tentacles"}, tentacles)
        self.assertEqual(5, len(tentacle_consumers))
        # The double-barreled firearms add one item painting each, and the emblems of their two actions.
        double_barreled = {c["concept"]: (c["symbol"], c["type"]) for c in self.catalog["consumers"]
                           if c["currentArt"] == "double-barreled-firearms"}
        self.assertEqual({"double-barreled-pistol": ("KMG.Firearms.DoubleBarreledPistolItem", "BlueprintItemWeapon"),
                          "double-barreled-musket": ("KMG.Firearms.DoubleBarreledMusketItem", "BlueprintItemWeapon"),
                          "switch-barrel": ("KMG.Firearms.SwitchBarrel", "BlueprintAbility"),
                          "fire-both-barrels": ("KMG.Firearms.FireBothBarrels", "BlueprintAbility")}, double_barreled)
        self.assertEqual(104, mapping["paintedConceptCount"] - 1 - len(gun_chemist) - len(tentacles) - 2)
        self.assertEqual(165, mapping["paintedConsumerCount"] - len(turn_undead) - len(gun_chemist_consumers) - len(tentacle_consumers) - 2)
        self.assertEqual(9, sum(c["concept"] in {"crocodilian-sprint", "crocodilian-death-roll", "dire-crocodile-swallowed"}
                                for c in self.catalog["consumers"]))
        self.assertEqual(mapping["additionalEmblemConsumerCount"],
                         sum(c["concept"] in mapping["additionalEmblemConcepts"] for c in self.catalog["consumers"]))
        catalog = copy.deepcopy(self.catalog)
        catalog["runtimeMapping"]["additionalEmblemConcepts"].remove("dire-crocodile-swallowed")
        self.rejects("Additional emblem coverage counts disagree", catalog=catalog)

    def test_turn_undead_bindings_are_exact_and_role_separated(self):
        source = (ROOT / self.catalog["runtimeMapping"]["source"]).read_text(encoding="utf-8")
        bindings = re.findall(r'new Binding\("(KMG\.Feats\.TurnUndead\.[^"]+)", "([^"]+)", typeof\((\w+)\)\)', source)
        self.assertEqual([("KMG.Feats.TurnUndead.Feat", "turn-undead-feat", "BlueprintFeature")],
                         [b for b in bindings if b[1] == "turn-undead-feat"])
        self.assertEqual(9, sum(b[1] == "turn-undead-action" and b[2] == "BlueprintAbility" for b in bindings))
        self.assertEqual(10, len(bindings))
        swapped = source.replace('new Binding("KMG.Feats.TurnUndead.Feat", "turn-undead-feat"',
                                 'new Binding("KMG.Feats.TurnUndead.Feat", "turn-undead-action"')
        self.assertNotEqual(source, swapped)
        self.assertIn("Compiled owned icon bindings disagree with exact catalog consumers",
                      runtime_mapping_errors(ROOT, self.catalog, swapped))
        dropped = "\n".join(line for line in source.splitlines()
                            if 'new Binding("KMG.Feats.TurnUndead.Empyreal.MenuChild"' not in line)
        self.assertIn("Compiled owned icon bindings disagree with exact catalog consumers",
                      runtime_mapping_errors(ROOT, self.catalog, dropped))

    def test_source_file_without_compile_item_is_rejected(self):
        project = (ROOT / 'src/KingmakerGunslinger/KingmakerGunslinger.csproj').read_text(encoding='utf-8-sig')
        self.assertEqual([], validator.compiled_authority_errors(ROOT, self.catalog, project))
        omitted = project.replace('    <Compile Include="Feats\\FirearmNativeFactSlotMonogram.cs" />', '')
        self.assertTrue(any('FirearmNativeFactSlotMonogram.cs' in error
                            for error in validator.compiled_authority_errors(ROOT, self.catalog, omitted)))

    def test_omitted_consumer_is_not_silently_hidden(self):
        catalog = copy.deepcopy(self.catalog)
        catalog["consumers"] = [c for c in catalog["consumers"]
            if c["symbol"] != "KMG.ElementalRaces.Traits.Undine.NereidFascination.ShakeFreeAbility"]
        self.rejects("Missing consumer:", catalog=catalog)

    def test_new_registered_target_requires_disposition(self):
        registry = read_json(ROOT, "blueprints/blueprints.json")
        registry["entries"].append({"symbol": "KMG.ElementalRaces.Tests.NewVisibleChoice",
            "guid": "1234567890abcdef1234567890abcdef", "plannedType": "BlueprintAbility"})
        self.rejects("Missing consumer:", registry=registry)

    def test_mismatched_export_is_rejected(self):
        pilot = copy.deepcopy(self.pilot)
        pilot["records"][0]["exportSha256"] = "0" * 64
        self.rejects("Hash mismatch:", pilot=pilot)

    def test_stale_protected_hash_is_rejected(self):
        catalog = copy.deepcopy(self.catalog)
        catalog["protectedFiles"][0]["sha256"] = "0" * 64
        self.rejects("Hash mismatch:", catalog=catalog)

    def _assignment_record(self, catalog):
        return next(r for r in catalog["protectedAssignmentFiles"]
                    if r.get("authorizedAssignmentEdits"))

    def test_authorized_assignment_edit_is_rejected_outside_its_group(self):
        catalog = copy.deepcopy(self.catalog)
        donor = self._assignment_record(catalog)
        catalog["protectedFiles"][0]["authorizedAssignmentEdits"] =             copy.deepcopy(donor["authorizedAssignmentEdits"])
        self.rejects("authorizedAssignmentEdits is only valid on protectedAssignmentFiles:",
                     catalog=catalog)

    def test_authorized_assignment_edit_requires_a_recorded_authorization(self):
        catalog = copy.deepcopy(self.catalog)
        self._assignment_record(catalog)["authorization"] = "   "
        self.rejects("authorizedAssignmentEdits requires a recorded authorization:",
                     catalog=catalog)

    def test_malformed_authorized_assignment_edit_is_rejected(self):
        catalog = copy.deepcopy(self.catalog)
        record = self._assignment_record(catalog)
        record["authorizedAssignmentEdits"] = [
            {"before": "same", "after": "same"}]
        self.rejects("Malformed authorizedAssignmentEdits:", catalog=catalog)

    def test_absent_authorized_assignment_hunk_is_rejected(self):
        catalog = copy.deepcopy(self.catalog)
        record = self._assignment_record(catalog)
        record["authorizedAssignmentEdits"][0]["after"] = "text that is not in the file"
        self.rejects("Change outside authorized assignment edit:", catalog=catalog)

    def test_duplicated_authorized_assignment_hunk_is_rejected(self):
        catalog = copy.deepcopy(self.catalog)
        record = self._assignment_record(catalog)
        record["authorizedAssignmentEdits"] =             record["authorizedAssignmentEdits"] + copy.deepcopy(
                record["authorizedAssignmentEdits"])
        self.rejects("Change outside authorized assignment edit:", catalog=catalog)

    def test_authorized_assignment_edit_still_proves_the_pinned_baseline(self):
        catalog = copy.deepcopy(self.catalog)
        self._assignment_record(catalog)["sha256"] = "0" * 64
        self.rejects("Change outside authorized assignment edit:", catalog=catalog)

    def test_approval_needs_exact_pixels_and_owner_evidence(self):
        catalog = copy.deepcopy(self.catalog)
        record = self.pilot["records"][0]
        concept = next(c for c in catalog["concepts"] if c["key"] == record["key"])
        concept["visualReview"] = {"status": "approved",
            "reviewedExportSha256": "0" * 64, "evidence": None}
        self.rejects("Stale visual approval hash:", catalog=catalog)
        self.rejects("Approval lacks owner evidence:", catalog=catalog)

    def test_distinct_actions_cannot_hide_identical_art(self):
        pilot = copy.deepcopy(self.pilot)
        parent = next(r for r in pilot["records"] if r["key"] == "hydraulic-maneuver")
        child = next(r for r in pilot["records"] if r["key"] == "hydraulic-trip")
        for field in ["export", "exportSha256", "exportSize"]:
            child[field] = parent[field]
        self.rejects("Distinct concepts duplicate artwork:", pilot=pilot)

    def test_manifest_approval_cannot_follow_changed_pixels(self):
        pilot = copy.deepcopy(self.pilot)
        pilot["records"][0]["approvedHash"] = "0" * 64
        self.rejects("Stale manifest approval hash:", pilot=pilot)

    def test_production_is_not_approved_by_family_direction(self):
        production = copy.deepcopy(self.production)
        production["records"][0]["visualStatus"] = "approved"
        production["records"][0]["approvedHash"] = production["records"][0]["exportSha256"]
        catalog = copy.deepcopy(self.catalog)
        concept = next(c for c in catalog["concepts"] if c["key"] == production["records"][0]["key"])
        concept["visualReview"] = {"status": "awaiting-owner-production-review",
            "reviewedExportSha256": None, "evidence": None}
        self.rejects("Pilot approval not recorded in catalog:", production=production, catalog=catalog)

    def test_missing_production_record_leaves_unresolved_authority(self):
        production = copy.deepcopy(self.production)
        production["records"].pop()
        self.rejects("Unresolved asset authority:", production=production)

    def test_completed_scope_cannot_drop_both_record_and_authority(self):
        catalog = copy.deepcopy(self.catalog)
        production = copy.deepcopy(self.production)
        removed = production["records"].pop()
        next(c for c in catalog["concepts"] if c["key"] == removed["key"])["assetAuthority"] = None
        self.rejects("Completed art scope has missing candidate:", catalog=catalog, production=production)

    def test_creative_brief_cannot_omit_a_real_ui_surface(self):
        record = next(r for r in self.production["records"] if r["key"] == "unerring-weapon-primary")
        brief = read_json(ROOT, record["brief"])
        brief["uiSurfaces"] = []
        concepts = {c["key"]: c for c in self.catalog["concepts"]}
        errors = production_brief_errors(brief, concepts[record["key"]], self.catalog["consumers"], concepts)
        self.assertTrue(any("UI surfaces mismatch" in e for e in errors), errors)

    def test_creative_brief_requires_real_confusable_siblings(self):
        record = next(r for r in self.production["records"] if r["key"] == "cloud-gazer")
        brief = read_json(ROOT, record["brief"])
        brief["confusedWith"] = ["invented-content"]
        concepts = {c["key"]: c for c in self.catalog["concepts"]}
        errors = production_brief_errors(brief, concepts[record["key"]], self.catalog["consumers"], concepts)
        self.assertTrue(any("confusion comparisons" in e for e in errors), errors)

    def test_compiled_mapping_cannot_omit_a_child_action(self):
        source = (ROOT / self.catalog["runtimeMapping"]["source"]).read_text(encoding="utf-8")
        source = "\n".join(line for line in source.splitlines()
                           if 'new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.DisarmAbility"' not in line)
        self.assertIn("Compiled owned icon bindings disagree with exact catalog consumers",
                      runtime_mapping_errors(ROOT, self.catalog, source))

    def test_compiled_mapping_cannot_repaint_a_native_spell_clone(self):
        source = (ROOT / self.catalog["runtimeMapping"]["source"]).read_text(encoding="utf-8")
        source += '\nnew Binding("KMG.ElementalRaces.Ifrit.BurningHandsAbility", "general-ifrit", typeof(BlueprintAbility))'
        self.assertIn("Compiled owned icon bindings disagree with exact catalog consumers",
                      runtime_mapping_errors(ROOT, self.catalog, source))

    def test_integrated_export_cannot_use_source_path_as_install_path(self):
        catalog = copy.deepcopy(self.catalog)
        record = next(c for c in catalog["concepts"] if c["key"] == "teleport")
        record["runtimeExport"]["installedPath"] = record["runtimeExport"]["path"]
        self.assertIn("Integrated icon path/cache contract mismatch: teleport",
                      runtime_mapping_errors(ROOT, catalog))

    def test_pilot_exporter_cannot_erase_catalog_approval(self):
        pilot = copy.deepcopy(self.pilot)
        pilot["records"][0]["visualStatus"] = "awaiting-owner-pilot-review"
        pilot["records"][0]["approvedHash"] = None
        self.rejects("Catalog approval not frozen in manifest:", pilot=pilot)

    def test_saved_parameter_guid_cannot_drift(self):
        catalog = copy.deepcopy(self.catalog)
        catalog["uiEntries"][0]["parameterGuid"] = "0" * 32
        self.rejects("UI parameter identity mismatch:", catalog=catalog)

    def test_reserved_diagnostic_cannot_claim_ordinary_registration(self):
        catalog = copy.deepcopy(self.catalog)
        probe = next(c for c in catalog["consumers"] if c["symbol"] == "KMG.ElementalRaces.Diagnostics.ProbeRace")
        probe["runtimePresence"] = "registered"
        self.rejects("Runtime registration contract mismatch:", catalog=catalog)

    def test_active_consumer_cannot_skip_live_census(self):
        catalog = copy.deepcopy(self.catalog)
        feature = next(c for c in catalog["consumers"] if c["symbol"] == "KMG.ElementalRaces.Ifrit.Race")
        feature["runtimePresence"] = "reserved-diagnostic-not-registered"
        self.rejects("Runtime registration contract mismatch:", catalog=catalog)

    def test_visual_resource_cannot_claim_blueprint_registration(self):
        catalog = copy.deepcopy(self.catalog)
        resource = next(c for c in catalog["consumers"] if c["type"] == "EquipmentEntity")
        resource["runtimePresence"] = "registered"
        self.rejects("Runtime registration contract mismatch:", catalog=catalog)

    def test_gameplay_extension_retains_exact_protected_mapping(self):
        delta = next(d for d in self.catalog["authorizedPresentationDeltas"]
                     if d["path"].endswith("BlueprintBootstrap.cs"))
        text = (ROOT/delta["path"]).read_text(encoding="utf-8")
        self.assertTrue(presentation_delta_matches(text, delta))
        mutated = text.replace("OwnedIconAssignments.Apply(library, manifest, teleportation != null)",
                               "OwnedIconAssignments.Apply(library, manifest, false)")
        self.assertNotEqual(text, mutated)
        self.assertFalse(presentation_delta_matches(mutated, delta))
        unauthorized = text.replace("MagicCircleBlueprints.Register(library", "MagicCircleBlueprints.Register(null")
        self.assertNotEqual(text, unauthorized)
        self.assertFalse(presentation_delta_matches(unauthorized, delta))

    def test_presentation_exception_preserves_all_other_code(self):
        delta = self.catalog["authorizedPresentationDeltas"][0]
        text = (ROOT/delta["path"]).read_text(encoding="utf-8")
        self.assertTrue(presentation_delta_matches(text, delta))
        mutated = text.replace("result.OrderBy(", "result.OrderByDescending(")
        self.assertNotEqual(text, mutated)
        self.assertFalse(presentation_delta_matches(mutated, delta))

    def test_brown_fur_ready_notification_is_an_exact_non_art_extension(self):
        delta = next(d for d in self.catalog["authorizedPresentationDeltas"]
                     if d["path"].endswith("BlueprintBootstrap.cs"))
        edit = next(e for e in delta["authorizedFeatureEdits"]
                    if "OnPackageBlueprintLibraryReady" in e["after"])
        text = (ROOT/delta["path"]).read_text(encoding="utf-8")
        self.assertTrue(presentation_delta_matches(text, delta))
        for replacement in ("", "BrownFur.UnverifiedReady();",
                            "BrownFur.BrownFurOptionalExtensionCoordinator.OnPackageBlueprintLibraryReady();\n                return false;"):
            changed = text.replace("BrownFur.BrownFurOptionalExtensionCoordinator.OnPackageBlueprintLibraryReady();", replacement)
            self.assertFalse(presentation_delta_matches(changed, delta))
        without_authorization = copy.deepcopy(delta)
        without_authorization["authorizedFeatureEdits"].remove(edit)
        self.assertFalse(presentation_delta_matches(text, without_authorization))

if __name__ == "__main__":
    # PowerShell 5 wraps native stderr as NativeCommandError when logs redirect
    # streams. Ordinary passing test progress belongs on stdout; failures still
    # produce unittest's nonzero process exit code.
    unittest.main(testRunner=unittest.TextTestRunner(stream=sys.stdout, verbosity=2))
