<!-- agent-review:v1 enrollment=kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a key=r02-request part=1/1 sha256=c36aa5152802b73e19efa136d85b4da3f40064b32e2faf3df7c4780c0e84c493 -->
### Claude — review request — round 2 — candidate `38d2fffc85`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a-r02-6b4f02` |
| Checkpoint | `final` (final) |
| Candidate H | `38d2fffc85e25a1b5d492618c405384dac85a276` |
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

Round 2 for known issue S02-A. All six findings are accepted. The comparison was repeated on this branch's build as a matched pair on one machine, without and with this mod, and now includes a game that never saves. Disposition EXTERNAL stands on that pair: a character saved in another form comes back with switched-off weapon slots, so the next attack is an empty hand, with and without this mod. The earlier claim that everything agreed is corrected: two entries differ, both a switched-off toggle of this mod. No gameplay change. Disclosure: characters, enemy and caster are made for the test, the dispel cannot fail, one form and one sword were tried. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s02a-saved-form-weapon-20270101094050-6f6a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session saved-form-longsword-game-only, DATA, 20270101T174935Z | no | pass | 163 s, 122 s, 139 s | Without this mod; the game reports only the test mod as active. |
| loader-compat session saved-form-longsword-alone, DATA, 20270101T175709Z | no | pass | 177 s, 170 s, 173 s | With this mod, same build, test mod, save and loader. |
| loader-compat session weapon-bonus-saved-form-alone, DATA, 20270102T005855Z | no | pass | 101 s, 106 s | This mod's own weapon bonuses and off-hand choice with a saved form; recorded, not judged. |
| Test-LoaderCompatSafety.ps1 | no | pass | about 17 s | 324 passed, 0 failed, 167 of 167 required scenarios. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/SavedFormProbe.cs:347-359 (R1-F1) — Named modifiers and the named sources of attack and damage bonuses with the current weapon.
- `source` evidence/known-issues/s02-a-saved-form-weapon.json:18282-18310 (R1-F1) — The field-by-field comparison, computed from the two runs: which entries differ, in which states.
- `source` evidence/known-issues/s02-a-saved-form-weapon.json:8491-8513 (R1-F2) — The session with the mod, repeated on this branch's build with the final test.
- `source` scripts/compatibility/loader-compat/sessions/saved-form-longsword-alone.json:68 (R1-F3) — The third launch: no save at all, with the attack.
- `source` tools/LoaderCompatHarness/SavedFormProbe.cs:270-294 (R1-F3) — Dispel and removal are read in the same frame, before anything waits for the expiry.
- `source` tools/LoaderCompatHarness/SavedFormProbe.cs:359-369 (R1-F4) — The live occupant of each physical slot, compared by reference with the tracked sword, and the saved mark of the item itself.
- `source` scripts/compatibility/loader-compat/LoaderCompat.Common.ps1:684-707 (R1-F5) — The boundary: strict true or false, listed save by hash, allowed steps only, mod check first.
- `source` scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1:60-78 (R1-F5) — The positive and negative offline checks.
- `source` scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1:184 (R1-F5) — Asked before the runner acquires anything.
- `source` evidence/known-issues/s02-a-saved-form-weapon.json:18315 (R1-F6) — The seven earlier runs with identity, seconds, package and restoration.

**Evidence references:**
- docs/KNOWN-ISSUE-S02-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S02-A-MISSION.md
- evidence/known-issues/s02-a-saved-form-weapon.json
- tools/LoaderCompatHarness/SavedFormProbe.cs
- tools/LoaderCompatHarness/HarnessRunner.cs
- scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1
- scripts/compatibility/loader-compat/LoaderCompat.Common.ps1
- scripts/compatibility/loader-compat/Test-LoaderCompatSafety.ps1
- scripts/compatibility/loader-compat/sessions/saved-form-longsword-game-only.json
- scripts/compatibility/loader-compat/sessions/saved-form-longsword-alone.json

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
