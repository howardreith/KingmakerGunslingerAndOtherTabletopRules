<!-- agent-review:v1 enrollment=kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee key=r01-request part=1/1 sha256=9b33598b1686e6ecefb31bd6ec7b1a8e6bf630659459ca8869116317c1eb890a -->
### Claude — review request — round 1 — candidate `69a3123868`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee-r01-23f932` |
| Checkpoint | `final` (final) |
| Candidate H | `69a3123868e64bb5b249d782a59e0e7fe5bb5307` |
| Target B (`master`) | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Merge base M | `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` |
| Mission | `known-issue-s03-a-mission` sha256 `e7edd687cd` |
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

Known issue S03-A, disposition FIXED. With Arms and Armor installed, a katana wielder trained through Heirloom Weapon lost 4 to hit in two hands, because that mod's own penalty component spares the two-handed grip only for the Martial Weapon Proficiency feature. The repair is a Harmony prefix that passes over that component for a katana whose wielder is proficient for the current grip. It adds no bonus, feat or proficiency, binds by name and signature, and is installed only after the blueprints are ready. The defect was reproduced on released 0.0.222 and is gone in three repaired game sessions, including after saving and loading; untrained wielders, one-handed use, wakizashi, nodachi, branched spear and greatsword are unchanged. docs/KNOWN-ISSUE-S03-A-HANDOFF.md is the record. Self-review: I read the whole diff and every measured value. Limits: wizard, enemy and weapons are made for the test; the values are the game's own attack rule, one of them from a real attack order. The tested package was built at 26ccf0832; later commits change only the probe, documents and evidence. Nothing was merged, released, versioned or installed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s03a-katana-two-hands-20261231170940-fbee --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| Invoke-LoaderCompatSession.ps1, session katana-grip-arms-armor on released 0.0.222 (run 20261231T212141Z) | no | fail | about 2 minutes | Baseline, failure expected: Heirloom Weapon loses 4 in two hands. The second launch (after loading) was not reached. Restoration verified. |
| Invoke-LoaderCompatSession.ps1, session katana-grip-arms-armor (run 20261231T212340Z) | no | pass | about 3 to 5 minutes | Repaired package with Arms and Armor, both launches. Restoration verified. |
| Invoke-LoaderCompatSession.ps1, session katana-grip-owner-stack (run 20261231T212709Z) | no | pass | about 3 to 5 minutes | Repaired package with Call of the Wild, ZFavoredClass and Arms and Armor, both launches. Restoration verified. |
| Invoke-LoaderCompatSession.ps1, session katana-grip-alone (run 20261231T213223Z) | no | pass | about 3 to 5 minutes | Repaired package without Arms and Armor, both launches. Restoration verified. |

**Evidence references:**
- docs/KNOWN-ISSUE-S03-A-HANDOFF.md
- docs/missions/KNOWN-ISSUE-S03-A-MISSION.md
- evidence/known-issues/s03-a-katana-grip.json
- src/KingmakerGunslinger/Compatibility/EasternWeaponArmsArmorPenalty.cs
- tools/LoaderCompatHarness/KatanaGripProbe.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
