<!-- agent-review:v1 enrollment=kmg-codex-ki-s06a-console-original-elemental-20270101171927-073a key=r01-request part=1/1 sha256=04cd8c3164e4d7e5ae797f2a9bcc995e2887451b770a29820a15e800ebcf1379 -->
### Claude — review request — round 1 — candidate `57eb1e8ff8`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s06a-console-original-elemental-20270101171927-073a-r01-d419a5` |
| Checkpoint | `final` (final) |
| Candidate H | `57eb1e8ff80e043ab7df1a943278a566fe4e74d1` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s06-a-mission` sha256 `40c1264211` |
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

Known issue S06-A. The spell page of the gamepad level-up keeps the spellbook that it was opened with, while each later choice gives the level-up a new one. The filter that hides the original Summon Elemental wanted both to be the same object, so the spell came back after the first choice. It now compares the kind of spellbook. The review opens the real page with the option off and on, for gamepad and for mouse and keyboard, and with the module off; the released filter fails it on the gamepad page. Disclosure: the pages are driven by the test through the game's own view models, and there is no domain test because the fault exists only on the game's page. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s06a-console-original-elemental-20270101171927-073a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session def06-console, old laptop, 4418396a1, released filter with the new review | no | fail | 125 s, 107 s, 80 s, 113 s, 97 s | Expected: fails in the first launch, the gamepad page with the option off. |
| loader-compat session def06-console, old laptop, 502d8f655, with the repair | no | pass | 128 s, 104 s, 83 s, 111 s, 97 s | All five launches. |
| loader-compat session def06-console, old laptop, 1dcabad0b, with the repair | no | pass | 130 s, 104 s, 79 s, 112 s, 99 s | Before the page with the option off was added for mouse and keyboard. |

**Evidence references:**
- docs/KNOWN-ISSUE-S06-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S06-A-MISSION.md
- evidence/known-issues/s06-a-console-original-elemental.json
- scripts/compatibility/loader-compat/sessions/def06-console.json
- src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ConsoleConsolidation.cs
- src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2ConsoleLearning.cs
- src/KingmakerGunslinger/RuntimeTesting/RuntimeTestRunner.SummonCleanup2DesktopLearning.cs
- src/KingmakerGunslinger/Summoning/StandaloneElementalDiscoveryPatch.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
