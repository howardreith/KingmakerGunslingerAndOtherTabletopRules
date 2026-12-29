<!-- agent-review:v1 enrollment=kmg-codex-kmg-fighter-firearms-20261228121500-3658 key=r03-request part=1/1 sha256=05a52be7e2e7b152ae22d680a42ff82c346901d9c30d5d38cf088e98c270147c -->
### Claude — review request — round 3 — candidate `aab3318a8a`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-kmg-fighter-firearms-20261228121500-3658-r03-dc1aac` |
| Checkpoint | `final` (final) |
| Candidate H | `aab3318a8a285f7513346b97b65970acbf746987` |
| Target B (`master`) | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Merge base M | `e722fdd9e8c43a8d6fe560df9c7c4dd579fe9fe4` |
| Mission | `fighter-firearms-training-mission` sha256 `9b3f85f17f` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `dbf3a3d17716d4bc309d243b4386e463da92ea215f99c38d63a09fc7e41c004a` |
| Developer observed | foreground session `78abd8fa-1dbb-43d8-9294-f6738f867334`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round after the owner amendment. The owner asked for one more save case: a Fighter whose only group is Firearms, saved at 8, taking level 9 with the Gunslinger module off. It failed in the game on the reviewed build: nothing could be raised before a new group was chosen, and the advance then went to the new group. Commit 06eb58681a keeps Firearms in the native advancement selection, which the game limits to groups the character has, and leaves only the new choice to the module. The same steps then pass, without other mods and with Call of the Wild, with a Crossbow Fighter beside it. A domain test covers which list depends on the module. Later commits change only the check, sessions and records. All game runs were on DATA. Weapon Focus, reaction shots, belt, Spellstrike and the 0.0.221 save were not run again on this candidate. The level-up was driven by the test through the native controller; nobody judged the screen by eye. Self-review: I read the product change with its publication path, the module-off start, a failing publication, the save that holds the feature and the untrained characters; the only problem found was in my own check, which had left out the +1 attack of level 9.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-kmg-fighter-firearms-20261228121500-3658 --gate focused -- -Filter . | yes | pass | 145.1 s | Focused gate with the filter '.', on aab3318a8 (focused#24b3817b65): production compiled; the log has 3538 PASS lines and 0 FAIL lines. It is not the complete suite of a release. |
| loader-compat session 20261229T030623Z-umm-0.32.4-fighter-firearms-module-level | no | fail | 432 s in the game | DATA, disposable game copy. level 9 with the Gunslinger module off, build before the correction. A real fault: a Fighter with only Firearms cannot raise it. Launches: 01-setup PASS, 02-disable-gunslinger PASS, 03-module-off FAIL, 04-enable-gunslinger PASS, 05-module-on-again FAIL. Product 7d45a50846, DLL 00ae8457764c, harness a1d98caad56c. |
| loader-compat session 20261229T031402Z-umm-0.32.4-fighter-firearms-module-level | no | fail | 403 s in the game | DATA, disposable game copy. the same steps on the corrected build; the test forgot the +1 attack that level 9 itself gives, for both characters. Launches: 01-setup PASS, 02-disable-gunslinger PASS, 03-module-off FAIL, 04-enable-gunslinger PASS, 05-module-on-again PASS. Product 06eb58681e, DLL a621a597004d, harness a1d98caad56c. |
| loader-compat session 20261229T032109Z-umm-0.32.4-fighter-firearms-persistence | no | pass | 440 s in the game | DATA, disposable game copy. saves, retraining, module off and on, corrected build. Launches: 01-setup PASS, 02-check PASS, 03-disable-gunslinger PASS, 04-module-off PASS, 05-enable-gunslinger PASS, 06-module-on-again PASS. Product 06eb58681e, DLL a621a597004d, harness a1d98caad56c. |
| loader-compat session 20261229T032848Z-umm-0.32.4-fighter-firearms-core | no | pass | 229 s in the game | DATA, disposable game copy. choice, bonuses, gloves and attacks, corrected build. Launches: 01-core PASS. Product 06eb58681e, DLL a621a597004d, harness a1d98caad56c. |
| loader-compat session 20261229T033319Z-umm-0.32.4-fighter-firearms-cotw | no | pass | 311 s in the game | DATA, disposable game copy. the same with Call of the Wild, corrected build. Launches: 01-cotw PASS. Product 06eb58681e, DLL a621a597004d, harness a1d98caad56c. |
| loader-compat session 20261229T033940Z-umm-0.32.4-fighter-firearms-module-level | no | pass | 445 s in the game | DATA, disposable game copy. level 9 with the module off, corrected build, with the corrected check. Launches: 01-setup PASS, 02-disable-gunslinger PASS, 03-module-off PASS, 04-enable-gunslinger PASS, 05-module-on-again PASS. Product 06eb58681e, DLL a621a597004d, harness e26f8029e6b2. |
| loader-compat session 20261229T034731Z-umm-0.32.4-fighter-firearms-module-level-cotw | no | pass | 683 s in the game | DATA, disposable game copy. the same with Call of the Wild. Launches: 01-setup PASS, 02-disable-gunslinger PASS, 03-module-off PASS, 04-enable-gunslinger PASS, 05-module-on-again PASS. Product 06eb58681e, DLL a621a597004d, harness e26f8029e6b2. |

**Evidence delta (new since the previous review):**
- `source` docs/FIGHTER-FIREARMS-TRAINING.md:82-89 (R2-F1) — The corrected statement about the dice.

**Evidence references:**
- prepared under owner amendments revision 1 sha256 dbf3a3d17716d4bc309d243b4386e463da92ea215f99c38d63a09fc7e41c004a
- docs/FIGHTER-FIREARMS-TRAINING.md
- docs/evidence/fighter-firearms/cases.json:1568-2056
- docs/evidence/fighter-firearms/cases.json:2057-2110
- docs/evidence/fighter-firearms/cases.json:2111-2288
- docs/evidence/fighter-firearms/sessions.json:699-839
- docs/evidence/fighter-firearms/extract.py
- src/KingmakerGunslinger/Feats/FighterFirearmTraining.cs
- src/KingmakerGunslinger/Feats/FirearmWeaponGroupPolicy.cs
- tests/KingmakerGunslinger.DomainTests/FighterFirearmTrainingTests.cs
- tools/LoaderCompatHarness/FighterFirearmTrainingProbe.cs
- scripts/compatibility/loader-compat/sessions/fighter-firearms-module-level.json
- scripts/compatibility/loader-compat/sessions/fighter-firearms-module-level-cotw.json

**Prior findings to assess:** `R2-F1`

**Owner amendments to the mission — revision 1, captured-source sha256 `dbf3a3d17716d4bc309d243b4386e463da92ea215f99c38d63a09fc7e41c004a`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-29T03:39:16Z; message sha256 58483bf0a2a70be004bdd1bcc768f254c6a56d413c979df8bd6fc9dbcb7202a2) -----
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
