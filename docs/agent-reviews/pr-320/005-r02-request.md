<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r02-request part=1/1 sha256=a501ce9ea4392541b3f147cc08b5624cda2536569e1342b7955d0ad2b35d6a03 -->
### Claude — review request — round 2 — candidate `6e4f8cd2fd`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-v217-firearm-followup-20261226012448-27bf-r02-0583c6` |
| Checkpoint | `final` (final) |
| Candidate H | `6e4f8cd2fd09084ed8441848266234c5f7ef8074` |
| Target B (`master`) | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Merge base M | `57ab042b63819c31710f8c183d2f06658909d005` |
| Mission | `v217-firearm-followup-mission` sha256 `3463cabba7` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `f5b64ada-516a-4b06-97b7-7fcfdd6a04b1`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 2. All 16 findings of round 1 are answered below, and one repair was added at the owner's request: the Ring of Circumstances with Alchemical Ordnance, commit 30943a008a (OrdnanceBombBonusRuntime.cs, OrdnanceBombBonuses.cs, one domain test). Mechanism: option 0810beaa turns on buff f7de3091, whose single component is IncreaseSpellSchoolDC(None, +1); a bomb gains it as an ability, an infused round read only IncreaseBombDC. The creator's live, unsuppressed buff is now counted once at infusion from the component's own value; identity and structure must match, otherwise nothing is added. docs/V217-FIREARM-FOLLOWUP-HANDOFF.md is the record; evidence/v217-firearm-followup/runs holds one sanitized record per native run. Product code last changed in 30943a008; followup-6 (dd2dd32eb) packages it. followup-5 (3439df831) differs in product code only by the ring repair. SELF-REVIEW: inspected the whole diff against master, every changed Harmony patch and its failure path, the ring change against stacking, suppression, saved records (schema and decoding unchanged; an old round keeps its DC) and the hash-pinned icon sources (unchanged). Corrected in self-review: an earlier pass of the item-card labels had read text outside the card and is withdrawn; laptop run 51955673258 was read and is described as a test failure with two unexplained timeouts, not as evidence. REMAINING LIMITS: the branch is based on v0.0.218; only the ring cases ran on the trial merge with v0.0.219. The reporter's translated provider builds and trigger for the lingering line are unavailable. Snap Shot covers the main hand only; the wall case replaces the engine's line-of-sight answer. Saves for poison and other riders read the same stored DC but were not each measured. Owner decisions listed, not taken: bomb belt, firearms training group, doubled feat names, two further effects that raise every ability DC. Merge and release are out of scope.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-v217-firearm-followup-20261226012448-27bf --gate focused -- -Filter . | yes | pass | 80.0 s | On the candidate: production compilation and every test the filter '.' selects, 3527 of 3531 registered, 0 failures, 1 not applicable to this machine. Not native qualification. |
| scripts/Build-Local.ps1 -DevelopmentPurpose followup-6 (dd2dd32eb) | no | pass | about 7 min | Development package 62603f33bdeb..., DLL 25d32aa3185b..., strict package validation, 174 domain tests. No product file changed after it. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261226T213630Z) | yes | pass | 383 s | followup-6. 17 ring cases by actual target saves (18/19/22/23, Intelligence option, suppression, splash, toggles and lending after infusion), then infusion, save, fresh process, three shots at the stored DC 29. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-baseline (run 20261226T214317Z) | yes | pass | 147 s | v0.0.218 package. The session records and passes; it shows the fault: thrown bomb 19/23/20, ordnance 18/22/19. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-providers-candidate (run 20261226T215021Z) | yes | pass | 432 s | followup-6 with six optional mods: the same 17 cases, and the ordnance formula regression. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-toxicant-candidate (run 20261226T214607Z) | yes | pass | 232 s | Local trial merge 12c6d3daf193 (dd2dd32eb + released v0.0.219), not pushed: the same 17 cases for a character with the combined Toxicant / Gun Chemist archetype. The toxin DC itself was not measured. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-lines-candidate (run 20261226T182655Z) | yes | pass | 442 s | followup-6: line states, Point-Blank Master, Chinese formula lines. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-providers-candidate (run 20261226T183435Z) | yes | pass | 585 s | followup-6: Ranged Study, Extra Discovery, cards and labels, Snap Shot with the providers. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261226T155632Z) | yes | pass | 384 s | followup-5; the Snap Shot source is identical in followup-6. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-reactions, turn-based and alone (run 20261226T140229Z, 140909Z, 141248Z) | yes | pass | 371 + 192 + 978 s | followup-5: real-time and turn-based reactions, the build without optional mods with a save and a fresh load. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-regression and Deadeye (run 20261226T162117Z, 163914Z) | yes | pass | 1054 + 483 s | followup-5: bomb gear, belt, Ranged Spellstrike, groups, grips, Deadeye. |
| Failed native runs of the day, all recorded | no | fail | see records | Test-script failures are kept in evidence/v217-firearm-followup/runs and named in the handoff, among them six ring sessions (missing daily resource, unsettled clock, unsilenced room), the line states of 160315Z, the cards of 161052Z, and laptop run 51955673258. |

**Evidence delta (new since the previous review):**
- `source` evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:293-2173 (R1-F1) — Requests out of reach and behind a wall refused without debit, one shot at a foe that leaves, and swaps, lost targets and changed supplies before the first tick, in handling and after the reload: no redirected shot, no second reload.
- `source` evidence/v217-firearm-followup/runs/20261226T140229Z-reactions-candidate.json:1370-1468 (R1-F2) — A free paper reload in a reaction with its cartridge, chamber, action and opportunity counts. The Lightning Reload, Gun Twirling, Quick Draw and blocked-hand cases are pair-* and lightning-* in the block cited for R1-F1.
- `source` evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:2854-4128 (R1-F3) — Both infusion modes, not selected, already bought, live allowance used, no uses left, infused round loaded and withheld, interrupted reload: attachment, uses, markers and completed shot of each.
- `source` evidence/v217-firearm-followup/runs/20261226T140229Z-reactions-candidate.json:3366-3500 (R1-F4, R1-F7) — Two opposing users: the emptied hostile pistol does not react with party cartridges present or absent, party stock unchanged; exact shots, opportunities and chambers for each user.
- `source` evidence/v217-firearm-followup/runs/20261226T155632Z-snap-bounds-candidate.json:91-248 (R1-F5) — Renamed provider accepted; disabled, altered group, missing gate, missing or optional parent refused with unchanged arrays; repeated application and an existing equivalent leave one alternative.
- `source` evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:175-269 (R1-F6) — A second character's legitimate line stays while the reloading character's own line is not drawn.
- `source` evidence/v217-firearm-followup/check-opposed-shots.txt (R1-F7) — The two-user rule accepts the four recorded cases and rejects 29 spoilt copies, among them a duplicate and a missing shot.
- `source` evidence/v217-firearm-followup/runs/20261226T141248Z-alone-candidate.json:9253-9273 (R1-F8) — After a fresh start: the native parameter chosen in the level-up controller, the provocation with and without the feat. The choice itself is followUpMasterSaved of the same record.
- `source` evidence/v217-firearm-followup/runs/20261226T183435Z-providers-candidate.json:728-829 (R1-F9) — Measured attack and damage differences, strike packet, mark transition and follow-up shot for pistol, musket and longbow, near and far; the shared behavior beyond 30 feet is named separately.
- `source` evidence/v217-firearm-followup/runs/20261226T183435Z-providers-candidate.json:2935-3677 (R1-F10) — All twelve discoveries in both lists, levels 2 to 13, first and later pick in one level, refused duplicates and other archetypes. The converted shot after a fresh load is followUpExtraDiscoveryLoaded.
- `source` evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:1238-2885 (R1-F11) — Dice fixed in advance: 19 and +10 with and without the ring, positive, zero and negative modifiers, resistance, immunity, half damage, critical, splash, lent pistol and explosion, each compared with the hit points lost (Chinese; English in 141248Z).
- `source` evidence/v217-firearm-followup/runs/20261226T183435Z-providers-candidate.json:3906-6005 (R1-F12) — Nine format combinations and a renamed group: writer output, feat list, character sheet and the drawn card, attack and damage deltas for the three firearms and the crossbows. The Eastern pairing and Training are in 162117Z, launch 03.
- `source` evidence/v217-firearm-followup/runs/20261226T141248Z-alone-candidate.json:5110-8407 (R1-F13) — Every frame through the first refresh, for each set, two and three filled sets, long guns and blades, after switching and reopening, with the expected world and inventory models. Loaded layout: 03-doll-loaded.
- `source` evidence/v217-firearm-followup/runs/20261226T182655Z-lines-candidate.json:514-532 (R1-F14) — Turn, click, order, target and end of the fight required before the line is judged, standing and walking. manual-reload, clicked-then-stopped and completed-shot are its siblings; the Deadeye ledger is 163914Z.
- `source` evidence/v217-firearm-followup/runs/20261226T162117Z-regression-candidate.json:47-54 (R1-F15) — Restoration fields of a session record; every one of the 47 records has them with package, mod and harness hashes, verdicts and failures. This run holds the gear, Spellstrike, grip and group controls.
- `source` docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:26-78 (R1-F16) — Reconciled counts, packages, runs, withdrawn card pass and the laptop run. The unsent reporter reply is the last section.

**Evidence references:**
- docs/V217-FIREARM-FOLLOWUP-HANDOFF.md
- evidence/v217-firearm-followup/runs/
- evidence/v217-firearm-followup/inventory-stored-pistol.png
- docs/GUN-CHEMIST-BOMB-GEAR.md
- docs/FIREARMS-TRAINING-GROUP-PROPOSAL.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F11`, `R1-F12`, `R1-F13`, `R1-F14`, `R1-F15`, `R1-F16`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
