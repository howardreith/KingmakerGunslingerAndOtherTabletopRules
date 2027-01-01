<!-- agent-review:v1 enrollment=kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde key=r02-request part=1/1 sha256=27e8ea6da43f6790e5f52341c2bfb2a80952e1329bb4495ec200a571b2a8a035 -->
### Claude — review request — round 2 — candidate `9b469f109b`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r02-512d5e` |
| Checkpoint | `final` (final) |
| Candidate H | `9b469f109badb7aba6a3c986f9d063d92b19b45f` |
| Target B (`master`) | `2b7528ee5fc65dfc7e5236d84435a93b3222e2a3` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `known-issue-s12-c-mission` sha256 `13114f1814` |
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

Round 2 for known issue S12-C. All three findings are accepted. R1-F1: a text pack that is absent or unreadable at the second reading is left as read, and the ordinary check reports it; a new control proves the unreadable case. R1-F2: each harness DLL was rebuilt from its named commit and is identical to the one that ran, including the deliberately broken one. R1-F3: the handoff now says nine names, nine reasons and one sharing description. Both native routes were repeated on released 0.0.223: the corrected test passes and the test without the check fails. Disposition stays TEST_FIXED; no product code, picture, GUID or game text changes. Disclosure: the branch still starts at v0.0.222 and merges with v0.0.223 without a conflict; in the broken run the unreadable case is not reached because the test ends at the first failure. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| loader-compat session turn-undead-registration-control, DATA (20270101T022347Z) | no | pass | 154 s | Corrected test on released 0.0.223 with Call of the Wild. |
| loader-compat session turn-undead-registration-control without the ordinary check, DATA (20270101T022647Z) | no | fail | 227 s | Deliberately broken test: the missing-key control fails as it must. |
| python tools/validate_icon_catalog.py | no | pass | seconds | Catalog structure and hashes. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:1813-1826 (R1-F1) — The key is removed only when CurrentPack was read; an absent or unreadable pack is left as read for the one ordinary check.
- `source` tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs:2469-2471 (R1-F1) — The new control demands one registration, the stop at the check, the real pack failure, and no key removal.
- `source` evidence/known-issues/s12-c-registration-control.json:775 (R1-F1) — The native observation of the new control on released 0.0.223.
- `source` evidence/known-issues/s12-c-registration-control.json:3356 (R1-F2) — Source commit and tree, recorded and rebuilt DLL hash of each of the four runs, and the exact removed line of the broken ones.
- `source` docs/KNOWN-ISSUE-S12-C-HANDOFF.md:42-43 (R1-F2) — How the harness DLLs, the removed line and the unchanged product belong together.
- `source` docs/KNOWN-ISSUE-S12-C-HANDOFF.md:15-16 (R1-F3) — Nine names, nine reasons, one description of a shared picture.

**Evidence references:**
- docs/KNOWN-ISSUE-S12-C-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S12-C-MISSION.md
- evidence/known-issues/s12-c-registration-control.json
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- assets-source/original-icons/icon-catalog.json

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
