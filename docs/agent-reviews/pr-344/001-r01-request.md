<!-- agent-review:v1 enrollment=kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde key=r01-request part=1/1 sha256=4199f52e8b02fbbcd1825bbfdbe88db9b63d0ac059cb0c8917b2b7c1dba1609a -->
### Claude — review request — round 1 — candidate `1049cbe95f`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde-r01-f7e47b` |
| Checkpoint | `final` (final) |
| Candidate H | `1049cbe95f37d871b2fe0aa3d66a6ed1b58ecf8d` |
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

Known issue S04-A. Disposition FIXED. In real time, a player's attack order on an empty firearm was refused as unloaded while the draw's move action was still running down, because the game offers no move-action reload at that moment. The reload is now queued for that one fresh player order; the game's own commands hold it until the move action is free, and ammunition, weapon, target and automatic reload are judged again when it starts. Nothing gets faster or cheaper; no time is written into the code; turn-based orders, automatic attacks and orders during a running attack are decided as before. On released 0.0.223 the order is lost just after drawing, partway, with two clicks and with a second target; on this branch each gives one reload and one shot. Stop, target death, lost ammunition, another weapon and automatic reload off end the waiting order. Self-review: I read the whole diff, both callers of the changed method, the game's command and cooldown code and every native observation. Disclosure: the clicks call the game's click handler from the test; the baseline's last turn-based case is not a valid comparison; tried with an early pistol only. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s04a-order-after-drawing-20261231220720-5dde --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session order-after-drawing (scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1), DATA, 20270101T025927Z, mod package from commit 6a8dd675b, test mod from 7fd3fa798 | no | pass | 340 s | 17 cases. Later commits change documents and the record only. |
| loader-compat session order-after-drawing (scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1), DATA, 20270101T015418Z, released 0.0.223 | no | fail | 356 s | The reported failure: four real-time cases lose the order. A fifth failure is a fault of the test in its last turn-based case. |
| loader-compat session order-after-drawing (scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1), DATA, 20270101T020039Z, mod package from commit 6a8dd675b | no | fail | 333 s | Only the same fault of the test in the last case; repaired in 7fd3fa798 and run again. |

**Evidence references:**
- docs/KNOWN-ISSUE-S04-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S04-A-MISSION.md
- evidence/known-issues/s04-a-order-after-drawing.json
- src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs
- tools/LoaderCompatHarness/OrderAfterDrawingProbe.cs
- scripts/compatibility/loader-compat/sessions/order-after-drawing.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
