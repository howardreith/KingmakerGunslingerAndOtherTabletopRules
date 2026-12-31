<!-- agent-review:v1 enrollment=kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a key=r01-request part=1/1 sha256=bd2da9ae9a2990a1d45006daf657db56a9f2012f87079ab7cd6f73b936839d43 -->
### Claude — review request — round 1 — candidate `9a3671e5d5`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a-r01-d5cc00` |
| Checkpoint | `final` (final) |
| Candidate H | `9a3671e5d5362a06f7f049c09975a34d94666b66` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `known-issue-s06-c-mission` sha256 `4b24627e8c` |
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

Known issue S06-C, disposition TEST_FIXED. The projected-menu scenario filled its list from every row of the largest summon menu, including four spider rows per family that Races Unleashed shows only to a Spider Summoner, so 116 of 120 and 106 of 110 entries were drawn. It now uses the rows its character is offered, names the others, and fails if a hidden row is not a spider row; the expected sizes are unchanged. A control in the same run shows that an ordinary row would be reported. The corrected test passes with 120 and 110 entries in a game-copy session with the installed mods. Overlap: #329 owns general menu testing, saw the same failure on released 0.0.222 and leaves this test for a separate change; it does not touch this file. docs/KNOWN-ISSUE-S06-C-HANDOFF.md is the record. Self-review: I read the whole diff and the result. Limit: the menu is not opened as a Spider Summoner. No gameplay change. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s06c-projected-menu-rows-20261231172103-751a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| kmtest run 51640276261, disposable-expanded-summoning-projected-menu on released 0.0.217 | no | fail | see the record | Baseline from an earlier assignment, unchanged test: 116 of 120 and 106 of 110 entries. Its restoration is only partly recorded. |
| Invoke-LoaderCompatSession.ps1, session projected-summon-menus (run 20261231T220511Z) | no | pass | about 2 minutes | 3 of 3 assertions on the package built from c4d54582a. Registry, saves and installation compared before and after: unchanged. Later commits change documents and the record only. |

**Evidence references:**
- docs/KNOWN-ISSUE-S06-C-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S06-C-MISSION.md
- evidence/known-issues/s06-c-projected-menus.json
- src/KingmakerGunslinger/RuntimeTesting/ExpandedSummoningProjectedMenuFixture.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
