<!-- agent-review:v1 enrollment=kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde key=r01-request part=1/1 sha256=20627995afb5afeee072f021920e7ddfe25307880e78fa06d0f527b8c80dbbe0 -->
### Claude — review request — round 1 — candidate `9ce4415785`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde-r01-6f0c58` |
| Checkpoint | `final` (final) |
| Candidate H | `9ce44157850b0b24c05b059b64d84ed2e06f5971` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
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

Known issue S12-C, disposition TEST_FIXED. The Turn Undead registration control for a text key that goes missing late called the text check itself, so it stayed green even if the ordinary check before each registration was lost. It now only removes the key from a private copy; the one ordinary check has to find it. In the game the first registration completes, the check finds the missing key and the second registration does not start. A deliberately broken copy without the ordinary check was also run: 24 registrations start and the control fails. Also corrected: 19 names in the icon catalog that differed from the titles shown in the game; no picture, identity or in-game text changes. docs/KNOWN-ISSUE-S12-C-HANDOFF.md is the record. Self-review: I read the whole diff and the recorded controls. Limits: the missing key is an altered private input, not a real loss. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s12c-turn-undead-control-20261231174239-9cde --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| Invoke-LoaderCompatSession.ps1, session turn-undead-registration-control on released 0.0.222 (run 20261231T211812Z) | no | pass | about 3 minutes | All registration controls of the session, with Call of the Wild. Restoration verified. |
| The same session with a test copy lacking the ordinary check (run 20261231T222500Z) | no | fail | about 3 minutes | Failure expected and required: lateMissingDuration is not verified, 24 registrations started. Restoration verified. |
| python tools/validate_icon_catalog.py | no | pass | seconds | Names, hashes and identities of the icon catalog. |

**Evidence references:**
- docs/KNOWN-ISSUE-S12-C-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S12-C-MISSION.md
- evidence/known-issues/s12-c-registration-control.json
- tools/LoaderCompatHarness/TurnUndeadCotwProbes.cs
- assets-source/original-icons/icon-catalog.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
