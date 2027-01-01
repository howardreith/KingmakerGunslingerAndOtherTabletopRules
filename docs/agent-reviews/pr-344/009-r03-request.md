<!-- agent-review:v1 enrollment=kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde key=r03-request part=1/1 sha256=dda1fa6343e5dce5a021b6f70d558bd09b2df455dccc0c67504a07c5d4036f0f -->
### Claude — review request — round 3 — candidate `a017427e3e`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde-r03-a1a8c6` |
| Checkpoint | `final` (final) |
| Candidate H | `a017427e3e37472c383f3b5660f5f586c18f28fa` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s04-a-mission` sha256 `00a87c12b3` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `ec693ee5-de92-41fa-972f-ce1b51fd95d3`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 3 for known issue S04-A. The open blocking finding is accepted and corrected: putting the ordered firearm away now ends a player's waiting order also when the click came in the frame of the weapon change, before the game charged for the draw. The requested combined case was run in the game on the reviewed version, where it fails, and on this candidate, where it passes together with all earlier cases. Disposition FIXED. Disclosure: characters, feats, dice and the moment of each change are the test's; the click goes through the game's own click handler; only an early pistol was tried; an order waiting in the game's queue behind another action follows from the code and was not tried. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session order-after-drawing-same-frame, reviewed version fa1ddca94, DATA, 20270101T171304Z | no | fail | 130 s | Expected: fails, in the new case only. |
| loader-compat session order-after-drawing, 10e9a1bff, DATA, 20270101T172526Z | no | pass | 424 s | All cases with the new one. Later commits change documents and the record only. |
| loader-compat session order-after-drawing-cleanup, 10e9a1bff, DATA, 20270101T173329Z | no | pass | 172 s, 112 s | Two launches: ended by the runner, and with a release that fails. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs:121-137 (R1-F1) — The withdrawal no longer asks whether the character already had to wait at the click. It covers every unstarted reload of a player order, queued ones included; turn-based combat is left alone.
- `source` src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs:295 (R1-F1) — The mark is set from the player order itself.
- `source` scripts/compatibility/loader-compat/sessions/order-after-drawing-same-frame.json:33-38 (R1-F1) — The requested case by itself: a click in the frame of the weapon change, then the pistol put away and drawn again while the reload waits.
- `source` tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs:456 (R1-F1) — The case only counts when the game offered the reload at the click, before it charged for the draw.
- `source` docs/REPORTER-REPAIRS-HANDOFF.md:157 (R2-F1) — The requested check against the head: #303 is the diagnostic pull request for the Ranged Spellstrike report. At its head 664ef57df, planning/firearm-spellstrike/STATUS.md is titled "Firearms and Eldritch Archer Ranged Spellstrike", and the pull request has the same subject in its title.

**Evidence delta (cited before (not new)):**
- `source` docs/missions/KNOWN-ISSUE-S04-A-MISSION.md:26 (R2-F1) — The excluded scope that the handoff now repeats: Eldritch Archer Ranged Spellstrike.

**Evidence references:**
- docs/KNOWN-ISSUE-S04-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S04-A-MISSION.md
- evidence/known-issues/s04-a-order-after-drawing.json
- scripts/compatibility/loader-compat/sessions/order-after-drawing-same-frame.json
- scripts/compatibility/loader-compat/sessions/order-after-drawing.json
- scripts/compatibility/loader-compat/sessions/order-after-drawing-cleanup.json
- src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs
- src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs
- tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs
- tools/LoaderCompatHarness/ProbeLifecycle.cs
- tools/LoaderCompatHarness/HarnessRunner.cs
- docs/REPORTER-REPAIRS-HANDOFF.md

**Prior findings to assess:** `R1-F1`, `R2-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
