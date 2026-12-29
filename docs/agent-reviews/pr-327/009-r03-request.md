<!-- agent-review:v1 enrollment=kmg-codex-kmg-localized-compatibility-20261228121313-f22e key=r03-request part=1/1 sha256=17655d9c6ab217cc3a2bcd292f33fcbae5e423ec2c0f7b43f0d08d916b744182 -->
### Claude — review request — round 3 — candidate `3d1b5f2b8d`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-localized-compatibility-20261228121313-f22e-r03-045bca` |
| Checkpoint | `final` (final) |
| Candidate H | `3d1b5f2b8dbeb366942f9b09a8ceea0826d9f7ae` |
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

Third round. The six open findings are corrected in commits cd2402b25 and b05e60f8b; the candidate was built from f836cfb68. 15 game sessions ran again on DATA with the candidate built from it: every pair, the changed files, the new late-start session, registration and the elemental reward. 10 sessions of the candidate before it (539a3763d) are kept and marked, because the mechanics they test did not change (the decisions and the registration that run before them did, and those ran again): creator, levels, pools and saves of the combined archetype, rage powers, saved rewards, the wrongly declared pair. The late start was made by the test harness, which made the mod manager report the provider as not started; discovery, callbacks and registrations were the product's own. An unreadable reward member was made by a harness fault in the reader. The first two runs of the late-start session failed through faults of our test code and one launch that stayed in the game's configuration window; both are listed. Unchanged limits: the reported Chinese files are not here and were not run (A14 NOT RUN); rebuilt files and the Chinese game language are separate evidence; no controller, mouse or keyboard (A13 PARTIAL). Integration with #328 stays outside this checkpoint.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-localized-compatibility-20261228121313-f22e --gate focused -- -Filter . | yes | pass | 156 s | 3547 PASS, 0 FAIL on the pushed head. |
| scripts/Test-ProviderContracts.ps1 and scripts/Test-CotwSpontaneousSlotCompatibility.ps1 | no | pass | see offline.json | 24 of 24 rows in offline.json, outside the game against the packaged DLL, each with its command. |
| loader-compat session 20261229T104853Z-umm-0.32.4-localized-compat-start | no | pass | 1002 s in the game | DATA, disposable game copy. original / original, a provider that starts late, never, or has two owners. Launches: 01-host-starts-at-the-last-look PASS, 02-dependency-starts-late PASS, 03-host-first-dependency-later PASS, 04-host-never-starts PASS, 05-host-has-two-owners PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T110652Z-umm-0.32.4-localized-compat-gameplay | no | pass | 357 s in the game | DATA, disposable game copy. original / original, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T111355Z-umm-0.32.4-localized-compat-gameplay | no | pass | 274 s in the game | DATA, disposable game copy. rebuilt / rebuilt, an elemental reward and Urban Barbarian in play. Launches: 01-disposable-favored-class-elemental-core PASS, 02-disposable-urban-barbarian-focused PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T111928Z-umm-0.32.4-localized-compat-original | no | pass | 799 s in the game | DATA, disposable game copy. original / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T121309Z-umm-0.32.4-localized-compat-equivalent | no | pass | 853 s in the game | DATA, disposable game copy. rebuilt / rebuilt. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T122817Z-umm-0.32.4-localized-compat-equivalent | no | pass | 754 s in the game | DATA, disposable game copy. original / rebuilt. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T124145Z-umm-0.32.4-localized-compat-equivalent | no | pass | 898 s in the game | DATA, disposable game copy. rebuilt / original. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS, 03-observe-favored-class-host-defects PASS, 04-disposable-favored-class-grit PASS, 05-disposable-favored-class-mostly-human PASS, 06-observe-urban-barbarian-rage-inventory PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T125739Z-umm-0.32.4-localized-compat-race | no | pass | 117 s in the game | DATA, disposable game copy. Favored Class race check reversed. Launches: 01-decisions PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T130035Z-umm-0.32.4-localized-compat-predicate | no | pass | 202 s in the game | DATA, disposable game copy. Favored Class combination rule changed. Launches: 01-decisions PASS, 02-observe-favored-class-contract PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T130445Z-umm-0.32.4-localized-compat-helpers | no | pass | 107 s in the game | DATA, disposable game copy. Call of the Wild rank check, slot helper and Rage check changed. Launches: 01-decisions PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T130716Z-umm-0.32.4-localized-compat-seed | no | pass | 132 s in the game | DATA, disposable game copy. Favored Class menu identity changed. Launches: 01-decisions PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T131014Z-umm-0.32.4-localized-compat-slot-fixed | no | pass | 181 s in the game | DATA, disposable game copy. action bar fault already corrected. Launches: 01-decisions PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T131412Z-umm-0.32.4-localized-compat-slot-helper | no | pass | 164 s in the game | DATA, disposable game copy. action bar fault already corrected, but the slot helper changed. Launches: 01-decisions PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T131904Z-umm-0.32.4-localized-compat-publication | no | pass | 371 s in the game | DATA, disposable game copy. original / original, registration cases in English and in Chinese. Launches: 01-publication-enGB PASS, 02-publication-zhCN PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |
| loader-compat session 20261229T132626Z-umm-0.32.4-localized-compat-publication | no | pass | 350 s in the game | DATA, disposable game copy. rebuilt / rebuilt, registration cases in English and in Chinese. Launches: 01-publication-enGB PASS, 02-publication-zhCN PASS. Product DLL 48ec6dac49c1, harness fe70d0f334ec. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerGunslinger/Compatibility/LiveProvider.cs:86-87 (R1-F2) — Every installed mod counts as an owner, whatever its ID.
- `source` src/KingmakerGunslinger/FavoredClass/FavoredClassHostContract.cs:132-148 (R1-F2) — The bounded wait of one consumer; a final answer is not looked at again.
- `source` src/KingmakerGunslinger/FavoredClass/FavoredClassIntegrationCoordinator.cs:164-171 (R1-F2) — The coordinator waits for a start and for the library, each with its own limit.
- `source` src/KingmakerGunslinger/GunChemist/ToxicantStackRules.cs:182-195 (R1-F2) — The combined archetype draws on the looks the coordinator left: neither an earlier deadline nor a second one.
- `source` src/KingmakerGunslinger/GunChemist/ToxicantGunChemistStack.cs:75-76 (R1-F2) — The game runs that step.
- `source` tests/KingmakerGunslinger.DomainTests/LocalizedCompatibilityTests.cs:305-400 (R1-F2) — Both consumers on the same updates, in both orders: last look, different looks, never, too late, and every state that is not waited for.
- `source` docs/evidence/localized-compat/cases.json:264-360 (R1-F2) — Five starts of the game: host at the last look, dependency late, both at different looks, host never, two owners; every look at the host, publications, registrations, rows, host tables, callbacks left, and 200 further frames.
- `source` docs/evidence/localized-compat/cases.json:921-1446 (R1-F2) — Both mods: not started yet, installed twice, owned by a second mod, switched off; the answer of all four routes and the answer after putting it back.
- `source` src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs:218-227 (R1-F6) — The completion object is checked for every route.
- `source` src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs:251-282 (R1-F6) — What only the rewards read is contained in their own decision.
- `source` src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs:334-337 (R1-F6) — A malformed key is named and never parsed.
- `source` docs/evidence/localized-compat/cases.json:921-1446 (R1-F6) — Another registered choice and an equal object outside the library refuse all four routes; an ambiguous bonus map, at the check and at the second read, and a malformed key leave the race check and the combination as they were.
- `source` docs/evidence/localized-compat/offline.json:154-288 (R1-F9) — Command, loaded files, runtime, shape of the file, registrations before and after, the installer's own report with both module ids.
- `source` docs/evidence/localized-compat/offline.json:606-691 (R1-F9) — The turned branch: same length, one operation differs.
- `source` docs/evidence/localized-compat/offline.json:862-947 (R1-F9) — The first read gets null as its receiver.
- `source` docs/evidence/localized-compat/offline.json:692-777 (R1-F9) — Two faulty reads and one right one.
- `source` docs/evidence/localized-compat/offline.json:778-861 (R1-F9) — Four faulty reads.
- `source` tests/CotwSpontaneousSlotProbe.cs:167-203 (R1-F9) — The measurement: the method's bytes, read without the product.
- `source` src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:442-447 (R1-F12) — Observed after every investment, with the committed ranks.
- `source` src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs:423-427 (R1-F12) — Both choices are asked of the native menu.
- `source` docs/evidence/localized-compat/cases.json:1447-1936 (R1-F12) — fcb-elemental-fractional-threshold for the original and the rebuilt pair, investments one to six.
- `source` src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:81-92 (R2-F1) — One pending installation, checked again when it is due.
- `source` tests/CotwSpontaneousSlotProbe.cs:309-372 (R2-F1) — Two requests before the start, then a good start, a refused start and no start.
- `source` docs/evidence/localized-compat/offline.json:289-423 (R2-F1) — The same on the rebuilt file: the list "two requests before Call of the Wild has started".
- `source` src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:53-79 (R2-F2) — Registration and effect as two answers, both from the live registrations.
- `source` src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs:231-234 (R2-F2) — A state is reported when it changes.
- `source` tests/CotwSpontaneousSlotProbe.cs:441-494 (R2-F2) — Events counted over the whole conflict, viewer included; adapter removed; prefix taken off the game method.

**Evidence delta (cited before (not new)):**
- `source` docs/evidence/localized-compat/cases.json:36-263 (R2-F2) — slotRegistered now comes from the live registration.

**Evidence references:**
- prepared under owner amendments revision 1 sha256 d7d86b6d49d03d0b3cfca3d5d064f52cc098190ec42ccd87179a1b485111d69f
- docs/evidence/localized-compat/offline.json
- docs/evidence/localized-compat/cases.json
- docs/evidence/localized-compat/sessions.json
- docs/evidence/localized-compat/extract.py
- docs/LOCALIZED-COMPATIBILITY.md
- docs/missions/LOCALIZED-COMPATIBILITY-MISSION.md
- CHANGELOG.md
- src/KingmakerGunslinger/Compatibility/CotwSpontaneousSlotCompatibility.cs
- src/KingmakerGunslinger/FavoredClass/FavoredClassIntegrationCoordinator.cs
- src/KingmakerGunslinger/FavoredClass/FavoredClassHostAdapter.cs
- src/KingmakerGunslinger/FavoredClass/FavoredClassHostContract.cs
- src/KingmakerGunslinger/GunChemist/ToxicantGunChemistStack.cs
- src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.FavoredClassElemental.cs
- tests/CotwSpontaneousSlotProbe.cs
- tests/KingmakerGunslinger.DomainTests/LocalizedCompatibilityTests.cs
- tools/LoaderCompatHarness/LocalizedDefectsProbe.cs
- tools/LoaderCompatHarness/LocalizedStartProbe.cs
- scripts/compatibility/loader-compat/sessions/localized-compat-start.json

**Prior findings to assess:** `R1-F12`, `R1-F2`, `R1-F6`, `R1-F9`, `R2-F1`, `R2-F2`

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
