<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r01-request part=1/1 sha256=8bc4dcb1d02c71cfcb32dc734ae3a2c3195666a3622e5eda8329e7a613546d2a -->
### Claude — review request — round 1 — candidate `0fc893e415`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r01-697554` |
| Checkpoint | `final` (final) |
| Candidate H | `0fc893e415da320c74f4628aa6f1da3e38f0f433` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Mission | `known-issue-s02-a-mission` sha256 `b28e0b5644` |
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

Known issue S02-A: who loses the weapon when a saved form ends. Disposition EXTERNAL: the base game. The same steps were run in a game copy without this mod and in one with it. In both, a character saved in another form comes back with inactive weapon slots, and after the form ends the next attack is an empty hand; without a save, or after saving and playing on, the longsword stays in hand. All 56 recorded states and attacks agree, by expiry, dispel and direct removal. No gameplay changes: the branch adds a probe that uses the game's own types, a session option that leaves the mod out, two sessions, evidence and a handoff. Disclosure: characters, enemy and caster are the test's; one form and a one-handed longsword only; the session with the mod ran on another machine, with 0.0.222 and the first version of the test; two laptop sessions without the mod were incomplete, one of them because the second game froze at its start for an unknown reason. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session saved-form-longsword-game-only, DATA, 20270101T134055Z, without this mod | no | pass | 130 s and 115 s | Both launches; the game reports only the test mod as active. |
| loader-compat session saved-form-longsword-alone, old laptop, run 53066174826, mod 0.0.222 | no | pass | 161 s and 143 s | The comparison with the mod. |
| loader-compat session saved-form-longsword-game-only, old laptop, run 53064368295 | no | fail | 154 s and 117 s | In the first launch one attacker never reached the enemy; the second launch passed. |
| loader-compat session saved-form-longsword-game-only, old laptop, run 53086969362 | no | fail | 129 s and 901 s | The first launch passed; the second game froze at its start and gave no verdict. |

**Evidence references:**
- docs/KNOWN-ISSUE-S02-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S02-A-MISSION.md
- evidence/known-issues/s02-a-saved-form-weapon.json
- tools/LoaderCompatHarness/SavedFormProbe.cs
- tools/LoaderCompatHarness/HarnessRunner.cs
- scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1
- scripts/compatibility/loader-compat/sessions/saved-form-longsword-game-only.json
- scripts/compatibility/loader-compat/sessions/saved-form-longsword-alone.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
