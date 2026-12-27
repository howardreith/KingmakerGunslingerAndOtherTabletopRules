<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r03-request part=1/1 sha256=b22104e409ff6170912a416b69816041bb50ec6f0976de64b6ca05de7d272353 -->
### Claude — review request — round 3 — candidate `16d159e65a`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-v217-firearm-followup-20261226012448-27bf-r03-80bff6` |
| Checkpoint | `final` (final) |
| Candidate H | `16d159e65a029de2eafc4e44749a276daf6146e3` |
| Target B (`master`) | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Merge base M | `57ab042b63819c31710f8c183d2f06658909d005` |
| Mission | `v217-firearm-followup-mission` sha256 `3463cabba7` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `232371f1648ed2e9f0f4140c4232d3ee41a1923c1cca84f413a52690e40ec6c9` |
| Developer observed | foreground session `f5b64ada-516a-4b06-97b7-7fcfdd6a04b1`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 3, prepared under owner amendments revision 1 sha256 232371f1648ed2e9f0f4140c4232d3ee41a1923c1cca84f413a52690e40ec6c9. Product changes since round 2 are two small ones in ba85644d2: a foe that only drops out of sight no longer counts as leaving for a firearm's Snap Shot, and Extra Discovery is extended only from a switched-on Tweak or Treat with its own identity. followup-7 (ba3e3a259) packages them. The evidence gaps were closed by measuring, on the old build as well where the finding asked for it. SELF-REVIEW: read both product changes against real time, turns, simulation, forced requests and save state (none is stored) and against a provider that is absent, off, renamed or changed. Corrected on the way: the card claims, the statement about a second character's line and the accounting of interrupted reactions; two mistakes of the new tests and one unexplained test failure, which the old build shows too, are recorded with their runs. The complete gate caught one outdated source test that my narrower filter had missed. REMAINING LIMITS: the branch is based on v0.0.218; only the ring cases ran on a local trial merge with v0.0.219. The reporter's own trigger for the line and the translated provider builds are not available. Snap Shot covers the main hand only; the sight cases replace the engine's line-of-sight answer. A renamed Weapon Focus Plus group was not checked in the feat list. Poison and other riders read the same stored ring DC but were not each measured. Owner decisions are listed, not taken. Merge and release are out of scope.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-v217-firearm-followup-20261226012448-27bf --gate focused -- -Filter . | yes | pass | 73.0 s | Complete focused selection on 16d159e65a029de2eafc4e44749a276daf6146e3: registered 3531, selected 3527, passed 3526, not applicable 1, failures 0. 4 tests run only by name. |
| the same gate on 483b8743c | no | fail | 72.5 s | 3527 completed, 1 failure: firearm-followup.snap-shot-gates still required the Snap Shot code in its form before ba85644d2. Test updated in 16d159e65, no mod code changed. |
| scripts/Build-Local.ps1 -DevelopmentPurpose followup-7 (ba3e3a259) | no | pass | about 5 min | Development package a62f4a3657b1..., DLL 37c455e2e8d0..., strict package validation, 84 related tests. No product file changed after it. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-layouts-baseline (run 20261227T010137Z) | yes | pass | 104+266 s | v0.0.218 package. It passes by showing both faults: the line and the stored pistol. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-providers-candidate (run 20261227T012406Z) | yes | pass | 244+142+249 s | followup-7: Ranged Study, Extra Discovery with a fresh load, labels and drawn cards in two languages, Snap Shot. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261227T014257Z) | yes | pass | 251+159 s | followup-7: 38 bound cases, provider contracts, infusions. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-lines-candidate (run 20261227T013511Z) | yes | pass | 87+146+210 s | followup-7: line states, Point-Blank Master, Chinese formula lines. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-layouts-candidate (run 20261227T022014Z) | yes | pass | 108+268+110 s | followup-7: the reported line, the line states, all layouts, and the layouts again after a save and a cold load. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-layouts-candidate (run 20261227T010805Z, 20261227T015012Z and 20261227T020438Z) | no | fail | 499, 497 and 496 s | followup-7, three sessions. Everything passes but one walk: with the line states in the same launch as the reported line, the second scene's character does not walk after the test has ended that fight by force. Not explained; two guesses (paused game, occupied place) were tested and are wrong. The build before the repairs does the same: next entry. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-line-walk-baseline and -candidate (run 20261227T021510Z and 20261227T021735Z) | no | fail | 123 and 118 s | The same launch on both builds with the conditions of the walk once a second. Neither walks; v0.0.218 records it without judging, followup-7 is judged and fails. So the repairs are not the cause. The line states now have their own launch, where the walk passes (20261227T013511Z). |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261227T011658Z) | no | fail | 253+158 s | followup-7. Two test mistakes: the zero-grit case left the pool empty for a later Gun Twirling case, and one contract answer was compared under its old name. Repeated and passed in 20261227T014257Z. |
| Earlier native sessions of followup-5 and followup-6 (ring, reactions, turn-based, regression, Deadeye) | yes | pass | see records | Listed with packages in the handoff. followup-7 differs from followup-6 in CotwFirearmSnapShot.cs and the Extra Discovery admission only. |

**Evidence delta (new since the previous review):**
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:591-645 (R1-F1) — Engaged before, only the view lost, foe moved 0, no order and no debit.
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:646-732 (R1-F1) — The bow control in the same transition: one shot. walks-away and walks-away-bow follow.
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:733-829 (R1-F1) — An enemy that really leaves: moved 3.6 m, one completed shot, one debit.
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:249-280 (R1-F5) — Lists, filter and offer for the active, switched-off and other-identity provider after the real registration, twice.
- `source` evidence/v217-firearm-followup/runs/20261227T012406Z-providers-candidate.json:4289-4302 (R1-F5) — The real, active provider on the same build: what Extra Discovery offers at each level.
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:970-1025 (R1-F7) — Firing authority lost after the order: no shot, one opportunity spent, round kept, Swift 0. authority-lost-before and no-grit-left are beside it.
- `source` evidence/v217-firearm-followup/runs/20261227T014257Z-snap-bounds-candidate.json:1869-1924 (R1-F7) — Target lost while the reload is being answered: no reload, no shot, no cartridge. loaded-foe-gone follows.
- `source` evidence/v217-firearm-followup/runs/20261227T012406Z-providers-candidate.json:4156-4259 (R1-F12) — Weapon Focus Plus loaded but switched off, and switched on again.
- `source` evidence/v217-firearm-followup/runs/20261227T012406Z-providers-candidate.json:2684-4155 (R1-F12) — Every drawn text with its place for five weapons in three states. The Chinese set is in launch 02.
- `source` evidence/v217-firearm-followup/runs/20261227T010137Z-layouts-baseline.json:1461-1561 (R1-F13) — Old build: blades selected, the pistol of set I has 5 enabled renderers in the inventory.
- `source` evidence/v217-firearm-followup/runs/20261227T022014Z-layouts-candidate.json:1434-1527 (R1-F13) — New build, the same step: 0 for the pistol, the blades visible.
- `source` evidence/v217-firearm-followup/runs/20261227T022014Z-layouts-candidate.json:1291-1339 (R1-F13) — Watched from the first frame in which the opening inventory has its character.
- `source` evidence/v217-firearm-followup/runs/20261227T010137Z-layouts-baseline.json:1086-1211 (R1-F14) — Old build: the self-line from hover to after the order, with orders, queue, target, combat and displacement.
- `source` evidence/v217-firearm-followup/runs/20261227T022014Z-layouts-candidate.json:1093-1194 (R1-F14) — New build: the same moments without a line.
- `source` docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:27-108 (R1-F16) — Counts, packages, runs and failures as measured.
- `source` docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:186-232 (R1-F16) — Refusal, interruption, the line of a second character and the one cause found.

**Evidence delta (cited before (not new)):**
- `source` docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:233-263 (R2-F1) — Mechanism, before and after DCs, builds and unverified cases as the amendment asks. Prepared under owner amendments revision 1.

**Evidence references:**
- prepared under owner amendments revision 1 sha256 232371f1648ed2e9f0f4140c4232d3ee41a1923c1cca84f413a52690e40ec6c9
- docs/V217-FIREARM-FOLLOWUP-HANDOFF.md
- CHANGELOG.md (Unreleased)
- evidence/v217-firearm-followup/runs/
- evidence/v217-firearm-followup/stored-pistol-reported-layout.png
- docs/GUN-CHEMIST-BOMB-GEAR.md

**Prior findings to assess:** `R1-F1`, `R1-F12`, `R1-F13`, `R1-F14`, `R1-F16`, `R1-F5`, `R1-F7`, `R2-F1`

**Owner amendments to the mission — revision 1, captured-source sha256 `232371f1648ed2e9f0f4140c4232d3ee41a1923c1cca84f413a52690e40ec6c9`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-27T00:22:52Z; message sha256 0e3ea3e440f91499669350217575325e219aa701f1d99d74e183fdfb8f27917e) -----
Hey Claude, another bug report to add into your fixes here. THe Ring of Circumstances is not successfully improving the DC with the Gun Chemist. Here is a prompt. <prompt>

<pasted_content id="762b">
# Claude follow-up · Ring of Circumstances and Alchemical Ordnance

Add this repair to the ongoing [Tabletop Expansion PR #320](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/320) in a separate commit. Continue the existing review workflow and preserve the other repairs. I inspected `codex/v217-firearm-followup` at `aad450a3`. Recheck the current head first. Master has since gained Toxicant / Gun Chemist in 0.0.219. Keep that combination compatible. No merge, release or reporter contact.

The reporter sees the [Ring of Circumstances’ Spell DC option](https://pathfinderkingmaker.wiki/db/features/ring-of-circumstances-spell-dc) raise ordinary Alchemist bomb saves by +1 but leave Alchemical Ordnance unchanged. Make the active option raise the DC of every applicable ordnance saving throw by exactly one. Verify the actual target saves.

## Trace and repair

[Capture](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/src/KingmakerGunslinger/GunChemist/OrdnanceBombBonusRuntime.cs#L99-L122) sums active `IncreaseSpellDescriptorDC` components with the Bomb flag. The ring grants a broader ability bonus. [PrepareReload](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/src/KingmakerGunslinger/GunChemist/GunChemistRuntime.cs#L221-L228) captures the creator’s bonuses, and [the infusion record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/src/KingmakerGunslinger/GunChemist/OrdnanceInfusionRecord.cs#L95-L105) already includes them in `SaveDc`. [Converted riders](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/src/KingmakerGunslinger/GunChemist/OrdnanceConversionRuntime.cs#L265-L277) and [Exploding Bullet splash](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/src/KingmakerGunslinger/GunChemist/GunChemistRuntime.cs#L714-L733) consume that stored DC directly.

Confirm these public identifiers against the installed Kingmaker 2.1.7b blueprints and inspect the buff’s actual component, value, activation and suppression behavior.

| Object | Candidate GUID |
|---|---|
| [Ring item](https://github.com/ericfitzgerald/KingmakerCharacterEditor/blob/00491f769deec5f4ffef077ac17c7661dc3e48e0/src/app/blueprint_items.ts#L3220) | `dde6fa4881bed584aa5647cb0d16dd45` |
| [Spell DC toggle](https://github.com/gbeine/PF-ClassesWizard/blob/28032c0ff4b298333ef011a6e2a5c9c354071b94/docs/IdentifierLists/activatableAbilities.txt#L297) | `0810beaa61d766148bad72f83af0cec3` |
| [Spell DC buff](https://github.com/gbeine/PF-ClassesWizard/blob/28032c0ff4b298333ef011a6e2a5c9c354071b94/docs/IdentifierLists/buffs.txt#L900-L904) | `f7de309109e6ef24bbab17dce8fd547d` |

- Reproduce with the actual equipped ring and its toggle. Compare a standard bomb save and a newly infused Force Bomb round with the option off and on. Hold effective Intelligence constant. If the bonus reaches the record already, trace the discrepancy before adding anything.
- Prefer a narrow change to `OrdnanceBombBonusRuntime.Capture`. Count the creator’s effective DC buff once at infusion. Mere possession, an available toggle, inactive or suppressed buffs, and the separate Intelligence option do not grant this bonus. Avoid duplicate contributions if a provider already exposes the same bonus through the bomb descriptor. Preserve unrelated stacking. Match by verified identity and structure, never localized text. If unavailable, skip only this integration safely.
- Use the existing `OrdnanceBombBonuses.Dc` and serialization. Keep old rounds unchanged. No global DC patches, simulated bomb casts in production, additional modifier at firing, or edits to damage, daily uses, cartridge DCs or Toxicant’s toxin.

## Acceptance

Extend [ReporterOrdnance](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/tools/LoaderCompatHarness/ReporterRepairsProbe.cs#L988-L1096). Its ordinary bomber currently checks feat eligibility only. Set up a real bomb control. Equip gloves and ring simultaneously for the stacking case. [The observer](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/tools/LoaderCompatHarness/ReporterRepairsProbe.cs#L119-L123) records every save, so match the intended target, type, source or isolated attack window, and count. A matching number elsewhere in the log is insufficient.

| Level 8, effective INT 18, newly infused Force Bomb | Target Reflex DC |
|---|---:|
| No ring, ring worn with DC off, or unrelated option only | 18 |
| Spell DC active | 19 |
| Ability Focus (Bombs) and Bombthrower’s Gloves | 22 |
| Both plus Spell DC active | 23 |

Verify Exploding Bullet splash also gains one. Separately enable the Intelligence option and calculate the baseline from actual INT. Adding Spell DC should still increase it by exactly one. Test both toggle directions **after** infusion. The loaded round keeps its original DC and the next infusion reflects the change. Reuse [save and transfer checks](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/tools/LoaderCompatHarness/ReporterRepairsProbe.cs#L1279-L1318) to confirm the creator’s bonus survives a fresh process and the recipient’s ring cannot add another point.

Run focused production compilation and `gun-chemist.bomb-bonuses` tests plus new behavioral coverage and the guarded native comparison. Include the relevant modded profile when available. Follow repo validation and restoration rules. Update [the bomb gear list](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/aad450a3d73182481362215617081895b4f6c74b/docs/GUN-CHEMIST-BOMB-GEAR.md) and Unreleased notes. Report the verified buff mechanism, baseline and corrected DCs, tested build and any unverified cases alongside the existing mission.
</pasted_content id="762b">

</prompt> Continue your work and incorporate a fix for this as well as you can. Thank you Claude.
----- END OWNER AMENDMENT 1 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
