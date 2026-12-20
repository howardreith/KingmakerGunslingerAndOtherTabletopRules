<!-- agent-review:v1 enrollment=kmg-codex-black-tentacles-20261217221020-1171 key=r07-request part=1/1 sha256=5db6550caca03abd3f52e7c36a2e88632a956f7177cc1fa722e6c63c78ad95c2 -->
### Claude — review request — round 7 — candidate `c8577a9580`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-black-tentacles-20261217221020-1171-r07-4b2c11` |
| Checkpoint | `final` (final) |
| Candidate H | `c8577a9580490aa096ea59bd3b40cdd75642efbc` |
| Target B (`master`) | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Merge base M | `54e396dacf00e4b44f5467d3422986e95f9eebab` |
| Mission | `black-tentacles` sha256 `dff397d3f3` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f33508cb-62b0-45f7-9e07-446b3b1d4c37`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 5 |

**Scope:** The complete mission (Phases 0-4) and the Section 12 handoff on one coherent draft-PR candidate.

**Exit conditions:**
- BT01-BT36 are each marked passed, failed, blocked or not run in planning/BLACK-TENTACLES-ACCEPTANCE.md, with evidence appropriate to each claim; required failures are not hidden among optional deferrals.
- Native evidence supports ordinary spell access, both combat modes with pause, the paid Break Free escape, persistence across save/load, overlap, dismissal, cleanup and restoration claims.
- Candidate-bound in-game motion and image samples are available for the owner's visual review (BT33-BT35); a static screenshot alone is insufficient.
- Focused test/native results record scope, commands, durations and limits; evidence is tied to source and binary identity.
- The handoff states separately whether the feature is mechanically complete and ready for visual review; it never claims release.

**Developer summary:**

Corrections for R6-F1 to R6-F15. Last product change 1eb3f6992, candidate built at 2441bc200; later commits change the test harness and records only. All thirteen sessions passed on that one candidate; the persistence session needed a second run there, after the game's own combat timer had ended the fight in the frame of the escape, and 75c070b15 keeps the test's fight going. The owner added: no loading of any gun while held; the supplied bound-legs painting for the held status only, approved for now; Dismiss Spell aimed at another spell that ends first must never take a tentacle field. Beyond the findings, trials and a progress review found six more defects, each corrected here: the hover tooltip lacked the number (69b97972e); Break Free, its switch and the own dismissal were missing from the action bar from the second hold on (b949980da); outside combat a takeover, a dispel or a new cast gave a further free escape within six seconds, because the moment was kept with the field instead of the creature (68ef21b45, domain test and E13 retry: the next free try came 6.05 s after the last by the switch and 6.03 s by clicking); a gun whose reload profile needs no free hand would have skipped the one-hand rule (68ef21b45); the nameplate of a creature at the centre covered the time on the dismissal mark, and the held status did not mention reloading (1eb3f6992, E12 measures the mark against the nameplates the game draws). Self-review: the full product diff since the last submission, the callers of FirearmReloadHands, the pending-order and dismissal paths, and every new scene against the failure it is meant to catch. Several first versions of scenes could not have shown the claim (a monster that threatened with nothing, a teleport that takes the party along, an order the engine drops at a change of mode, a Grease behind the field in the list); they are listed as failed sessions with causes. 124 sessions in all, 86 passed, all restored. Unexplained: in two earlier sessions with the owner's twelve mods three launches quit while the game was starting, before this spell is set up; the repeats passed, and the cause is unknown. Limits: Kingmaker Flight is a stand-in, Mounted Combat was read in source; ties of precedence between fields by domain test only; the upper floor is put up by the test; a loaded save whose caster no longer exists by source only; nobody has judged look and sound yet, which is the owner's to do.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --gate focused -- -Filter black-tentacles | yes | pass | 11 s | Production compile and 16 of 16 domain tests on this commit. |
| Built domain-test executable over all 3,479 registered tests in eight KMG_TEST_FILTER groups | no | fail | about 2 min | On the final product sources 1eb3f6992: 3,477 passed, 1 not applicable (ledger-symbolic-link, no permission for links on this host), 1 failed: loader.production-dll-references-pinned-loader, which inspects a production DLL that this way of running does not give it. Its build-time result is the next line. |
| scripts/Build-Local.ps1 -DevelopmentPurpose bt-fix-7 -DevelopmentTestFilter "black-tentacles;loader.production-dll" | no | pass | 349 s | Development candidate at 2441bc200, 16 of 17 selected tests passed in the first run; the 17th, loader.production-dll-references-pinned-loader, was deferred there and then run by the same build on its exact DLL: passed. Package 1574369351a38980fee7122afe1ea98efa95e9eb0885c210a413a590a9a181e8, DLL 1af409d8fdbf3b5654112cc23370fcfc43880ee493165ffc5ba2cdf0de76aa2d. Not a release. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-first-proof (20261219T033136Z) | no | pass | 184 s, 1 launch | E01. Disposable game copy. This mod and the harness only. Seeded dice and raised hit points; listed in the record. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-interrupted (20261219T033506Z) | no | pass | 408 s, 4 launches | E02. Disposable game copy. Three fault drills and one early-timeout control. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-mode-end (20261219T034218Z) | no | pass | 145 s, 1 launch | E04. Disposable game copy. One mode change, 10 ms before the deadline; the caster's cooldown is set by the fixture. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-combat (20261219T034510Z) | no | pass | 884 s, 6 launches | E05. Disposable game copy. Hands and concentration, automatic escapes, dismissal, defenses, timing, access. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-persistence (20261219T043732Z) | no | pass | 1307 s, 12 launches | E06. Disposable game copy. Two saves, loads in fresh processes compared with the written file and the saving game before the clock moves, journeys, a dispel before a journey, an empty field, the setting off and on with the saved book, belt and copy routes. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-fields (20261219T040018Z) | no | pass | 551 s, 4 launches | E07. Disposable game copy. Overlap, six metamagics, dismissal highlight, icons without Call of the Wild. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-play (20261219T041729Z) | no | pass | 559 s, 4 launches | E08. Disposable game copy. Level-up, scrolls, supplier; outdoor slope; cost and repetition; remaining single rules. Kingmaker Flight is a stand-in class. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-choices (20261219T040956Z) | no | pass | 424 s, 3 launches | E09. Disposable game copy. Speed, invisibility, an outsider, choices in turns, two levels; indoor steps; ten kinds of other things with the spell's name and a publication that breaks halfway, imitated in memory. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-cotw (20261219T023334Z) | no | pass | 746 s, 5 launches | E10. Disposable game copy. With Call of the Wild: lists, learning, scrolls, its own Dismiss Spell on these fields, also on one spot and over a Grease that ends first, icons. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-owner-stack (20261219T042713Z) | no | pass | 568 s, 4 launches | E11. Disposable game copy. With the owner's twelve enabled mods. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-corrections (20261219T022217Z) | no | pass | 657 s, 5 launches | E12. Disposable game copy. Shots and reloads, coincident fields, crowd, numbers, reach. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-boundaries (20261219T030700Z) | no | pass | 622 s, 4 launches | E13. Disposable game copy. Overtaken orders, other restraints, overlap ends, single protections, the free-retry interval. |
| Invoke-LoaderCompatSession.ps1 session black-tentacles-market (20261219T031748Z) | no | pass | 803 s, 9 launches | E14. Disposable game copy. Nine fresh processes: seven visits with real purchases, two that switch the setting. |

**Evidence references:**
- planning/BLACK-TENTACLES-ACCEPTANCE.md
- planning/BLACK-TENTACLES-DECISIONS.md
- docs/evidence/black-tentacles/ICON-OWNER-DECISION.md
- docs/BLACK-TENTACLES.md
- docs/evidence/black-tentacles/corrections.json
- docs/evidence/black-tentacles/boundaries.json
- docs/evidence/black-tentacles/market.json
- docs/evidence/black-tentacles/persistence.json
- docs/evidence/black-tentacles/cotw.json
- docs/evidence/black-tentacles/choices.json
- docs/evidence/black-tentacles/first-proof.json
- docs/evidence/black-tentacles/interruption.json
- docs/evidence/black-tentacles/mode-end.json
- docs/evidence/black-tentacles/combat.json
- docs/evidence/black-tentacles/fields.json
- docs/evidence/black-tentacles/play.json
- docs/evidence/black-tentacles/owner-stack.json
- docs/evidence/black-tentacles/restoration.json
- docs/evidence/black-tentacles/crowd.webm
- docs/evidence/black-tentacles/dismiss-one-spot.webm
- docs/evidence/black-tentacles/dismiss-spell.webm
- docs/evidence/black-tentacles/stills.jpg
- docs/evidence/black-tentacles/first-proof.webm
- docs/evidence/black-tentacles/first-proof-field-end.webm
- docs/evidence/black-tentacles/outdoor-slope.webm
- docs/evidence/black-tentacles/indoor-steps.webm
- docs/evidence/black-tentacles/dismiss-highlight.webm
- docs/evidence/black-tentacles/action-bar.webm
- focused#ab7802940e

**Prior findings to assess:** `R6-F1`, `R6-F10`, `R6-F11`, `R6-F12`, `R6-F13`, `R6-F14`, `R6-F15`, `R6-F2`, `R6-F3`, `R6-F4`, `R6-F5`, `R6-F6`, `R6-F7`, `R6-F8`, `R6-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
