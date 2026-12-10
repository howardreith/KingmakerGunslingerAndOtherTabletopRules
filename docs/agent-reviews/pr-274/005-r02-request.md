<!-- agent-review:v1 enrollment=kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f key=r02-request part=1/1 sha256=792daac0208f09f7db29ecd07c5b0bdb1d002bf8ce743d315acafa9a78fbedad -->
### Claude — review request — round 2 — candidate `d573d0a07e`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f-r02-1708b1` |
| Checkpoint | `final` (final) |
| Candidate H | `d573d0a07e6dd3296fafbcd5d64aae905a85c265` |
| Target B (`master`) | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Merge base M | `90947fde6e7b4bf5099bf5c18df22d0bab38f40e` |
| Mission | `magic-circle-scroll-activation-mission` sha256 `9a5a3c857b` |
| Workflow | `8239db9610` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `9d0aec3e-95cf-4c60-8399-90f8ee28d31d`: models ['claude-fable-5-2'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 5 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 1 corrections. Guard (R1-F1, R1-F2): a named foreign ability is now a duplicate only when a spell list that players use offers it, as an entry or as a variant an entry exposes. The ability's own parent link is no longer read (the real Waking Rune spell is a copy of Protection from Good that keeps a listed parent, so the first form of the fix would not have repaired the player's installation). Co-listing with our spells is no longer consulted: player lists are the spellbook lists of the selectable classes and their archetypes plus every list or book a feature blueprint or its components name; a list nothing of that kind names does not count, and a player spell on a list without ours withdraws publication as in the released guard. Probe (R1-F3..F6): the stash slot receives its own right-click and only buttons the opened menu shows enabled are pointer-clicked (Use, Copy, native control); readers are selected with the selection event and the quick-items group's own active slot is pointer-clicked, with no refill and no model click; each verdict is a set of named checks binding inventory character or selected reader, tooltip, offered action, nominated reader, item-sourced cast rule and Use Magic Device check, bearer, charge and slots; the rogue reads the Evil scroll from inventory and belt; the Oracle is required in the sessions that stage Call of the Wild; scroll cleanup moved into the probe's Release with resources recorded at acquisition and faults reported to the release report. R1-F7: the rules page describes grouped learning, scroll reading and scribing. Evidence on candidate mc-fix2 (product and harness sources identical to the candidate commit): ten sessions pass, including the story-ability and private-list conditions alone and with the owner's twelve shared mods, four competitor controls (Wizard list, Bard list, a domain list only a feature teaches from, exposed variants), and the interruption check; the same story-ability session fails on unchanged v0.0.206 source with 13 findings and the player's log line. Self-review of the corrections: re-read the revised guard and list gathering for failure paths (null root, null component arrays, malformed foreign entries), ran the revised probe on the previous candidate before building and fixed one probe defect it showed (the copy button's text includes the character's name), and added the feature-list control and the owner-stack run because the new list scan would otherwise have had no native evidence over other mods' features. Limits: Waking Rune itself is not installed (stand-ins shaped from the log and its developer's description); the player's save was not loaded; clicks go through Unity's event system to the menu component, buttons, group header and slot without mouse movement or screen hit-testing, and the bearer click goes to the selected-ability handler; the tooltip sentence is read from the function the tooltip uses; a feature held only by an encounter character still makes its list count (conservative, the released outcome); an induced cleanup fault was not run natively (the harness's release contract is covered by the loader-compat-probe domain tests); console UI, module-OFF and the product's working-save Magic Circle scenarios were not rerun. Details: docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter magic-circle | yes | pass | 2.9 s (cached build) | Production compilation and 13 magic-circle domain tests on d573d0a07, including magic-circle.foreign-named-story-ability, foreign-copied-parent-link, foreign-player-list-spell, foreign-missing-inputs and foreign-name-rule. Engine-free: the gathering of player lists from the library is engine code and has native evidence only. |
| python agent_review.py verify --enrollment kmg-codex-magic-circle-scroll-activation-20261209181423-bd1f --gate focused -- -Filter loader-compat-probe | no | pass | 2.7 s (cached build) | 6 probe-lifecycle tests of the harness release contract (a timed-out or throwing probe is ended and released; a cleanup failure cannot pass and stops the launch). They do not exercise the scroll probe's own release code. |
| scripts/Build-Local.ps1 -DevelopmentPurpose mc-fix2 -DevelopmentTestFilter 'magic-circle;ledger;manifest' at 3dc645d58 | no | pass | about 9 min | Development candidate package 677b378754a9012170148c87089d9a7da0a12283883929dca89404b977d9f03b, DLL 3ff7342cab34efedbee8f3ab8a9df2a2cc7924ecc122dba6b8bcf2bba704f0d5; 51 selected tests; src, tests and tools are identical between 3dc645d58 and the candidate commit (later commits add one session file and the record). Not a release qualification. |
| Invoke-LoaderCompatSession.ps1 magic-circle-scroll-named-story-abilities on unchanged v0.0.206 source (candidate mc-base at 90947fde6), session 20261210T020753Z, probe 3dc645d58 | no | fail | about 2 min | Fails by design: the report reproduced on the unrepaired build (13 findings; duplicate.final-live with the two logged identities). The wizard's menu shows Use because the game nominates the trained rogue; no cast rule follows. |
| Invoke-LoaderCompatSession.ps1 on candidate mc-fix2, probe 3dc645d58: named-story-abilities (20261210T014514Z), named-story-abilities-owner-stack (20261210T021854Z), magic-circle-scroll (20261210T014830Z), -cotw (20261210T015126Z), -owner-stack (20261210T020514Z), -competing-class-spell (20261210T015551Z), -competing-other-class-list (20261210T015743Z), -competing-feature-list (20261210T015924Z), -competing-exposed-variant (20261210T020106Z), -interrupted (20261210T020242Z) | no | pass | about 1.5 to 4 min each | Kingmaker 2.1.7b in the disposable game copy on the owner's UMM 0.33.0 profile; prologue throne-room fixture, out of combat. Every session completed its transaction with the owner's files verified. |

**Evidence references:**
- docs/MAGIC-CIRCLE-SCROLL-ACTIVATION-REPAIR.md
- docs/MAGIC-CIRCLE-SPELLS.md
- src/KingmakerGunslinger/Spells/MagicCircle/MagicCircleForeignContent.cs
- src/KingmakerGunslinger/Spells/MagicCircle/MagicCircleFinalLiveReconciler.cs
- tools/LoaderCompatHarness/MagicCircleScrollProbe.cs
- tools/LoaderCompatHarness/MagicCircleConditions.cs
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T020753Z-owner-0.33.0-magic-circle-scroll-named-story-abilities (before, FAIL by design)
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T014514Z-owner-0.33.0-magic-circle-scroll-named-story-abilities
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T021854Z-owner-0.33.0-magic-circle-scroll-named-story-abilities-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T014830Z-owner-0.33.0-magic-circle-scroll
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T015126Z-owner-0.33.0-magic-circle-scroll-cotw
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T020514Z-owner-0.33.0-magic-circle-scroll-owner-stack
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T015551Z-owner-0.33.0-magic-circle-scroll-competing-class-spell
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T015743Z-owner-0.33.0-magic-circle-scroll-competing-other-class-list
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T015924Z-owner-0.33.0-magic-circle-scroll-competing-feature-list
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T020106Z-owner-0.33.0-magic-circle-scroll-competing-exposed-variant
- C:/Dev/KingmakerGunslingerLab/runtime-evidence/loader-compat/20261210T020242Z-owner-0.33.0-magic-circle-scroll-interrupted
- Player session log (lab only): Pistolero-Playtest-Repairs-for-Claude.zip, evidence/output_log(20261209-011243).txt line 10586, SHA-256 25a1de7d54a4939c0d50007b225792c6f0d83f4324f56999e70601de35135a15

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
