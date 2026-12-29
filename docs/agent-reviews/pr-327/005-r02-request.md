<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r02-request part=1/1 sha256=38e8ac1ef45be251a6c0cb37069ef5b3d0760a198932075ff7c19d4b739da95b -->
### Claude — review request — round 2 — candidate `f7e7856e76`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r02-2cd017` |
| Checkpoint | `final` (final) |
| Candidate H | `f7e7856e76da22e69fc2dcf8646e72d7bfec4a2a` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `localized-compatibility-mission` sha256 `09266cccc1` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f` |
| Developer observed | foreground session `78abd8fa-1dbb-43d8-9294-f6738f867334`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Second round. The product now judges the running provider, the registrations the game really uses and the finished objects, each only for the feature that depends on it. The owner amendment asked for one more point: the action bar repair stayed marked as installed after another mod made it step aside, and an old refusal reason survived a later good rebuild. Commit 384d50c73 reports whether the repair is in effect; offline.json holds the whole sequence, run twice against the original and the rebuilt file, with an eligible conversion before and after it. Commit 539a3763d changes test code only: the guarded request had refused the declared provider pair, so both reward observers could not start with a rebuilt pair; a domain test covers it now. In the game a refresh without conversions and an eligible conversion are now separate records. The game sessions of the first round are bound to superseded code; all affected ones were run again on the candidate of 539a3763db18, on DATA. Of the 24 sessions 23 pass; the wrongly declared pair has to fail and does. Two earlier runs on 384d50c73 failed: the test sorcerer had no spell slots, and the refused request. Self-review: I read the whole product change since the first round again, with the failure paths of the shared provider and hook checks, and compared the guide's tables with the extracted rows; one count in the guide was corrected and the code needed no change. Known limits: the reported Chinese files are not here (A14 NOT RUN), no person judged the screens, the action bar was not used by hand or with a controller (A13 PARTIAL), 0.0.221 was not run with rebuilt files. Nothing was merged, released, installed permanently or sent to the reporter.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-localized-compatibility-20261228121313-f22e --gate focused -- -Filter . | yes | pass | 104.3 s | Focused gate with the filter '.', on f7e7856e7 (focused#24b3817b65): production compiled; the log has 3,545 PASS lines and 0 FAIL lines; blueprints.ledger-symbolic-link was not applicable on this machine. It is not the complete suite of a release. |
| scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1 | no | pass | offline, not timed | PASS=287 FAIL=0, 143 of 143 required cases present. Offline. |
| scripts/Test-ProviderContracts.ps1 and scripts/Test-CotwSpontaneousSlotCompatibility.ps1 | no | pass | see offline.json | 24 of 24 rows in offline.json, outside the game against the packaged DLL. |
| loader-compat session 20261229T063443Z-umm-0.32.4-localized-compat-original | no | pass | 582 s in the game | DATA, disposable game copy. original / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T065156Z-umm-0.32.4-localized-compat-equivalent | no | pass | 574 s in the game | DATA, disposable game copy. rebuilt / rebuilt. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T070153Z-umm-0.32.4-localized-compat-misdeclared | no | fail | 90 s in the game | DATA, disposable game copy. rebuilt / rebuilt, declared as the original pair on purpose: this FAIL is the wanted result. Launches: 01-observe-favored-class-contract FAIL. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T070344Z-umm-0.32.4-localized-compat-equivalent | no | pass | 575 s in the game | DATA, disposable game copy. original / rebuilt. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T071342Z-umm-0.32.4-localized-compat-equivalent | no | pass | 569 s in the game | DATA, disposable game copy. rebuilt / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T074230Z-umm-0.32.4-localized-compat-race | no | pass | 102 s in the game | DATA, disposable game copy. Favored Class race check reversed. Launches: 01-decisions PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T074436Z-umm-0.32.4-localized-compat-predicate | no | pass | 195 s in the game | DATA, disposable game copy. Favored Class combination rule changed. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T074813Z-umm-0.32.4-localized-compat-helpers | no | pass | 102 s in the game | DATA, disposable game copy. Call of the Wild rank check, slot helper and Rage check changed. Launches: 01-decisions PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T075017Z-umm-0.32.4-localized-compat-seed | no | pass | 102 s in the game | DATA, disposable game copy. Favored Class menu identity changed. Launches: 01-decisions PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T075222Z-umm-0.32.4-localized-compat-slot-fixed | no | pass | 102 s in the game | DATA, disposable game copy. action bar fault already corrected. Launches: 01-decisions PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T075426Z-umm-0.32.4-localized-compat-slot-helper | no | pass | 101 s in the game | DATA, disposable game copy. action bar fault already corrected, but the slot helper changed. Launches: 01-decisions PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T075630Z-umm-0.32.4-localized-compat-publication | no | pass | 227 s in the game | DATA, disposable game copy. rebuilt / rebuilt, registration cases in English and in Chinese. Launches: 01-publication-enGB PASS, 02-publication-zhCN PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T080038Z-umm-0.32.4-localized-compat-publication | no | pass | 229 s in the game | DATA, disposable game copy. original / original, the same. Launches: 01-publication-enGB PASS, 02-publication-zhCN PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T080445Z-umm-0.32.4-localized-compat-presentation | no | pass | 295 s in the game | DATA, disposable game copy. original / original, creator with the combined archetype in English and in Chinese. Launches: 01-presentation-enGB PASS, 02-presentation-zhCN PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T080958Z-umm-0.32.4-gun-chemist-stack-poison | no | pass | 274 s in the game | DATA, disposable game copy. rebuilt / rebuilt, both pools at level 8. Launches: 01-poison PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T082752Z-umm-0.32.4-gun-chemist-stack-levels | no | pass | 106 s in the game | DATA, disposable game copy. rebuilt / rebuilt, Toxicant / Gun Chemist levels. Launches: 01-levels PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T082959Z-umm-0.32.4-gun-chemist-stack-persistence | no | pass | 601 s in the game | DATA, disposable game copy. rebuilt / rebuilt, Toxicant / Gun Chemist saves, retraining, module off and on. Launches: 01-setup PASS, 02-check PASS, 03-disable-gunslinger PASS, 04-module-off PASS, 05-enable-gunslinger PASS, 06-restored PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T084021Z-umm-0.32.4-localized-compat-rage-powers | no | pass | 106 s in the game | DATA, disposable game copy. original / original, rage powers. Launches: 01-rage-powers PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T084225Z-umm-0.32.4-localized-compat-rage-powers | no | pass | 105 s in the game | DATA, disposable game copy. rebuilt / rebuilt, rage powers. Launches: 01-rage-powers PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T084431Z-umm-0.32.4-localized-compat-gameplay | no | pass | 187 s in the game | DATA, disposable game copy. rebuilt / rebuilt, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T084758Z-umm-0.32.4-localized-compat-gameplay | no | pass | 187 s in the game | DATA, disposable game copy. original / original, the same. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T085123Z-umm-0.32.4-localized-compat-rewards-saved | no | pass | 208 s in the game | DATA, disposable game copy. rewards saved and loaded with the original pair. Launches: 01-setup PASS, 02-check PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T085509Z-umm-0.32.4-localized-compat-rewards-refused | no | pass | 104 s in the game | DATA, disposable game copy. the same save with a refused Favored Class. Launches: 01-refused PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |
| loader-compat session 20261229T085713Z-umm-0.32.4-localized-compat-rewards-restored | no | pass | 102 s in the game | DATA, disposable game copy. the same save with the rebuilt pair. Launches: 01-restored PASS. Product DLL 95bde41d3892, harness d909a6bfaf0f. |

**Evidence delta (new since the previous review):**
- `source` scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:318-420 (R1-F1) — Required cases for the controlled folder.
- `source` src/KingmakerGunslinger/Compatibility/LiveProvider.cs:1-90 (R1-F2) — One answer about the running mod for every route.
- `source` docs/evidence/localized-compat/cases.json:824-1223 (R1-F2) — Mods switched off or installed twice in the running game.
- `source` src/KingmakerGunslinger/Compatibility/EffectiveHook.cs:1-64 (R1-F3) — The registered method, owner, role, count and order.
- `source` docs/evidence/localized-compat/cases.json:824-1223 (R1-F3) — The start hook missing, re-owned, doubled and reordered.
- `source` docs/evidence/localized-compat/offline.json:143-323 (R1-F4) — Corrected prefix with an altered helper, and the pure controls.
- `source` docs/evidence/localized-compat/cases.json:824-1223 (R1-F5) — Substituted classes, menus, rows, levels and shared bonuses.
- `source` docs/evidence/localized-compat/cases.json:824-1223 (R1-F6) — Stale library and an attachment that fails.
- `source` docs/evidence/localized-compat/cases.json:824-1223 (R1-F7) — Conflicting, repeated and altered Rage steps, and a harmless one.
- `source` docs/evidence/localized-compat/cases.json:2019-2388 (R1-F8) — The registration cases in English and in Chinese.
- `source` docs/evidence/localized-compat/offline.json:143-323 (R1-F9) — One row per installer case.
- `source` docs/evidence/localized-compat/cases.json:2019-2388 (R1-F10) — Registrations before and after, restored, clean real attempt.
- `source` docs/evidence/localized-compat/cases.json:264-689 (R1-F11) — Each pair under its own declaration.
- `source` docs/evidence/localized-compat/cases.json:690-756 (R1-F11) — A wrong declaration fails.
- `source` docs/evidence/localized-compat/cases.json:757-823 (R1-F11) — The reward observer passes with a changed combination rule.
- `source` docs/evidence/localized-compat/cases.json:1224-1701 (R1-F12) — Elemental steps with both pairs.
- `source` docs/evidence/localized-compat/cases.json:1717-2018 (R1-F12) — Level 6 and 8, both pools and separate debits.
- `source` docs/evidence/localized-compat/cases.json:2-35 (R1-F13) — Game build and settings of both mods.
- `source` docs/evidence/localized-compat/sessions.json:1083-1669 (R1-F13) — Identities, module ids, times and restoration of every new session.

**Evidence references:**
- prepared under owner amendments revision 1 sha256 d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f
- docs/evidence/localized-compat/offline.json:143-323
- src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs
- tests/CotwSpontaneousSlotProbe.cs
- docs/LOCALIZED-COMPATIBILITY.md
- docs/missions/LOCALIZED-COMPATIBILITY-MISSION.md
- docs/evidence/localized-compat/sessions.json
- docs/evidence/localized-compat/cases.json
- docs/evidence/localized-compat/offline.json
- docs/evidence/localized-compat/extract.py
- CHANGELOG.md
- src/KingmakerGunslinger/Compatibility/LiveProvider.cs
- src/KingmakerGunslinger/Compatibility/EffectiveHook.cs
- src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs
- src/KingmakerGunslinger/FavoredClass/FavoredClassHostContract.cs
- src/KingmakerGunslinger/UrbanBarbarian/UrbanCotwCompatibilityRuntime.cs
- tests/KingmakerGunslinger.DomainTests/LocalizedCompatibilityTests.cs
- tools/LoaderCompatHarness/LocalizedDefectsProbe.cs

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F11`, `R1-F12`, `R1-F13`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

**Owner amendments to the mission — revision 1, captured-source sha256 `d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-29T03:39:30Z; message sha256 58483bf0a2a70be004bdd1bcc768f254c6a56d413c979df8bd6fc9dbcb7202a2) -----
Pro independently reviewed both PRs while your DATA sessions were
running. Continue the existing work and do not interrupt those sessions.

#328 — Fighter Weapon Training

Pro accepts the gameplay implementation and independently validated
all 21 recorded attack comparisons.

Please close one additional save/progression coverage gap before
release:

1. Create a Fighter whose only Weapon Training group is Firearms,
   selected at Fighter 5.
2. Save at Fighter 8.
3. Disable the Gunslinger module and restart the game.
4. Cold-load the save and complete the ordinary Fighter 9 level-up.
5. Verify that the existing training advancement is accounted for,
   the character can finish leveling, no free or duplicate rank is
   granted, and untrained characters cannot newly acquire Firearms.
6. Save, re-enable the module, restart and verify the resulting ranks.

Exercise the actual native selection flow. If a new group selection
could mask the problem, distinguish that from the existing-group
advancement.

If this passes, record the evidence. If it fails, implement the
smallest save-compatible correction consistent with existing module
policy and add regression coverage.

Also correct the documentation claiming identical dice across all
shot comparisons. The dual-pistol records have different natural rolls
and critical outcomes, although their modifier comparisons are valid.

Do not reopen unrelated completed work.

#327 — Localized compatibility

Continue resolving the existing round-one findings, collecting game
evidence and preparing the second independent review.

Check one additional issue against your CURRENT working tree.
Pro reviewed the published 521979d candidate.

CotwSpontaneousSlotCompatibility retains _patched when a subsequent
foreign transpiler changes the instructions and our correction steps
aside. LocalizedCompatibilityProbe treats _patched != null as proof
of repair. A later successful rebuild also appears to retain stale
_drift information.

Distinguish patch registration from effective repair. Verify the
following sequence through the existing Harmony conflict fixture:

- Repair installed and effective.
- Foreign instruction change causes our repair to step aside.
- Diagnostics and test observations accurately reflect inactivity.
- Foreign change removed and effective repair restored.
- Stale failure state cleared.
- Exactly one owned patch remains.
- A known eligible conversion succeeds with the correct caster,
  spellbook and source, without spending a slot.

Check whether your current corrections already address this before
making additional changes.

Distinguish the in-game zero-conversion refresh test from positive
conversion evidence. Preserve both kinds of coverage.

Continue reporting exact Chinese DLL coverage separately from
controlled rebuilt providers and Chinese game-locale testing.
Missing reporter binaries alone do not block completion.

Integration

Pro simulated merging the two published branches. CHANGELOG.md was
the only textual conflict. Preserve both entries under one Unreleased
heading when integrating and run a combined build and focused checks.

Complete the existing independent-review workflow. Report actual
results, remaining limitations and final reviewed commits separately
for each PR.

Do not merge, release, version-bump or contact the reporter.
----- END OWNER AMENDMENT 1 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
