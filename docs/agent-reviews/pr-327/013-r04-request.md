<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r04-request part=1/1 sha256=01523714616e885f4c7b67ccd91624b2473987742baa23402037e2a1cb3176e0 -->
### Claude — review request — round 4 — candidate `6e46816de1`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r04-b4ee85` |
| Checkpoint | `final` (final) |
| Candidate H | `6e46816de1d52fb010a3ed8db6913cd2b45f1309` |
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

Fourth round, one finding. Commit 2ce3bd85b changes the elemental observer, its test, and the test harness; no product decision, hook or blueprint changed. The affected scenario ran again on DATA with the original and the rebuilt pair, and once interrupted on purpose, which has to fail. Everything else stays as reviewed in round three, on commit f836cfb68 and before, and is marked so. Limits are unchanged: the reported Chinese files were not run (A14), no controller, mouse or keyboard (A13 PARTIAL), A01 PARTIAL. Integration with #328 stays outside this checkpoint.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-localized-compatibility-20261228121313-f22e --gate focused -- -Filter . | yes | pass | 177 s | 3548 PASS, 0 FAIL on the pushed head. |
| loader-compat session 20261229T141359Z-umm-0.32.4-localized-compat-gameplay | no | pass | 219 s in the game | DATA, disposable game copy. original / original, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 2b4633453252, harness 2caa070df21c. |
| loader-compat session 20261229T142042Z-umm-0.32.4-localized-compat-gameplay | no | pass | 273 s in the game | DATA, disposable game copy. rebuilt / rebuilt, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 2b4633453252, harness 2caa070df21c. |
| loader-compat session 20261229T141822Z-umm-0.32.4-localized-compat-interrupted | no | fail | 101 s in the game | DATA, disposable game copy. original / original, no bonus menu for the Monk: this FAIL is the wanted result. Launches: 01-monk-menu-missing FAIL. Product DLL 2b4633453252, harness 2caa070df21c. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerGunslinger/RuntimeTesting/ElementalRewardPolicy.cs:28-50 (R3-F1) — The verdict reads the recorded rows: every investment, the choice, the rank, the numbers.
- `source` src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:196-199 (R3-F1) — Menu, threshold and progression verdicts all need their measurements.
- `source` src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:162-166 (R3-F1) — What stops one part is that part's failure.
- `source` tests/KingmakerGunslinger.DomainTests/LocalizedCompatibilityTests.cs:444-493 (R3-F1) — Never begun, no Monk, stopped halfway, a row, a menu or a number missing.
- `source` tools/LoaderCompatHarness/MissingRewardMenuFixture.cs:12-32 (R3-F1) — The trigger from the finding: no bonus menu for the Monk.
- `source` docs/evidence/localized-compat/cases.json:1937-1974 (R3-F1) — In the game: no PASS for the menu, threshold and progression verdicts, with what was missing.
- `source` docs/evidence/localized-compat/cases.json:1447-1936 (R3-F1) — Complete measurements with the original and the rebuilt pair, from the new observer.

**Evidence references:**
- prepared under owner amendments revision 1 sha256 d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f
- docs/evidence/localized-compat/cases.json
- docs/evidence/localized-compat/sessions.json
- docs/evidence/localized-compat/extract.py
- docs/LOCALIZED-COMPATIBILITY.md
- src/KingmakerGunslinger/RuntimeTesting/ElementalRewardPolicy.cs
- src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs
- tests/KingmakerGunslinger.DomainTests/LocalizedCompatibilityTests.cs
- scripts/compatibility/loader-compat/sessions/localized-compat-interrupted.json

**Prior findings to assess:** `R3-F1`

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
