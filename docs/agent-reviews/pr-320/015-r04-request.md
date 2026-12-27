<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r04-request part=1/1 sha256=d62d1b01ea71afb1dd4a5d8f98ed0bd3f895cc83b9096b8df77c89da389b553c -->
### Claude — review request — round 4 — candidate `e62c9c7f21`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-v217-firearm-followup-20261226012448-27bf-r04-22ff7a` |
| Checkpoint | `final` (final) |
| Candidate H | `e62c9c7f216eed4537a50f0153dd358311d9366b` |
| Target B (`master`) | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Merge base M | `8b2d8e8bcb3e38464b0f453113057171f49ef1bc` |
| Mission | `v217-firearm-followup-mission` sha256 `3463cabba7` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 2, sha256 `18333d2c15d01da6cee87066c0465c27f4676074fdc6587f15942847fc065c44` |
| Developer observed | foreground session `f5b64ada-516a-4b06-97b7-7fcfdd6a04b1`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 4, prepared under owner amendments revision 2 sha256 18333d2c15d01da6cee87066c0465c27f4676074fdc6587f15942847fc065c44. The owner reviewed the round 3 candidate and asked for two corrections and one integrated build. v0.0.219 is merged; only CHANGELOG.md conflicted (0.0.219 entry unchanged, one Unreleased heading). FINDING 1, product: Snap Shot compared the cartridge choice only at loading, so a foe could answer handling for a reload that was then given up. Reproduced on the unfixed build, each choice first shown to be a free reload by itself. The one product change (a532bade1): ReactionReloadPolicy stops an empty firearm before holster, provocation or loading when the choice differs from the one at the trigger; the check at the commit stays. Enemy attacks before and now: one pistol 1 to 0, two pistols 2 to 0, two pistols during the first answer 2 to 1, Lightning Reload 1 to 0, unchanged control 2 and 2. FINDING 2, test only: Toxicant / Gun Chemist must exist once with both members and is a positive case; Toxicant alone, an ordinary Alchemist and the other archetypes stay negative controls. SELF-REVIEW: read the change for loaded firearms, Lightning Reload, a pending answer, infusions, turns and two opponents; nothing is stored in saves. My recipe mistake and two test mistakes are recorded with their runs. REMAINING LIMITS: Ranged Study, combat-log formula, labels, inventory pistol and dashed line were last run on v0.0.218 and their own code did not change. One walk after a fight ended by force stays unexplained, on the old build too. The reporter's trigger for the dashed line is unknown. All native runs on DATA. Owner decisions are listed, not taken. Merge and release are out of scope.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-v217-firearm-followup-20261226012448-27bf --gate focused -- -Filter . | yes | pass | 71.1 s | Production compilation and the complete selection on the exact candidate: registered 3538, completed 3534, 0 failures, 1 not applicable to this machine. |
| scripts/Build-Local.ps1 -DevelopmentPurpose followup-8 (a532bade1) | yes | pass | 333 s | v0.0.219 base. Package 0233648bc015..., DLL 865d772a2840..., strict package validation, 12 related tests of 3538. No product file changed after it. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-cartridge-switch-candidate (run 20261227T040710Z) | no | fail | 149 s | followup-7, the unfixed build, with the new cases. Expected failure: four cartridge switches draw one or two needless enemy attacks. A fifth message was a test mistake: it asked a loaded pistol for a free reload. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-cartridge-switch-candidate (run 20261227T041758Z) | yes | pass | 145 s | followup-8: the same nine cases with their unchanged controls. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-toxicant-candidate (run 20261227T042045Z) | no | fail | 107+109 s | followup-8. Nothing was tested: the recipe left out Races Unleashed, which Tweak or Treat requires. Corrected in abaad9942. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-toxicant-candidate (run 20261227T042458Z) | yes | pass | 119+125+231 s | followup-8 with Call of the Wild, Favored Class, Tweak or Treat and the required Races Unleashed: Toxicant / Gun Chemist and Gun Chemist discoveries, save, fresh process, Force once, ring, toxin; ring table on the combined archetype. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261227T043314Z) | yes | pass | 252+166 s | followup-8: 38 bound Snap Shot cases, among them the unchanged test of an interruption after the provocation; provider contracts; the infused cases with one new switch. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-turn-based-candidate (run 20261227T044043Z) | yes | pass | 154 s | followup-8, turn-based: free reload, loaded control, empty pistol that must not react, sword control. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-reactions-candidate (run 20261227T044338Z) | yes | pass | 326 s | followup-8: all ordinary cases, turn-based cases, two opponents with the feat, Point-Blank Master. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261227T045155Z) | no | fail | 203+90+95 s | followup-8. Ring table passes. After the fresh load all three rounds are rolled at 29, but a companion of the room asked the last target for a DC 13 save inside the judged window. Test corrected, no mod code changed. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261227T045937Z) | yes | pass | 201+88+114 s | followup-8 without other mods: ring table, save, fresh load, the frozen save lists. |

**Evidence delta (new since the previous review):**
- `source` tools/LoaderCompatHarness/ReporterRepairsProbe.cs:1334-1336 (R3-F1) — The copy and the judged identity.
- `source` evidence/v217-firearm-followup/runs/20261227T045937Z-ring-candidate.json:3882-4184 (R3-F1) — The three shots after a fresh load, each with its own frozen list.

**Evidence references:**
- prepared under owner amendments revision 2 sha256 18333d2c15d01da6cee87066c0465c27f4676074fdc6587f15942847fc065c44
- docs/V217-FIREARM-FOLLOWUP-HANDOFF.md
- CHANGELOG.md (Unreleased)
- evidence/v217-firearm-followup/runs/
- src/KingmakerGunslinger/Firing/ReactionReloadPolicy.cs:25-33 - An empty firearm stops before holster, provocation or loading when the choice changed; a loaded one fires.
- src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs:447-489 - Asked again before every step, also after a pending answer, and once more at the commit.
- evidence/v217-firearm-followup/runs/20261227T040710Z-cartridge-switch-candidate.json:220-320 - Before: both choices are free reloads by themselves; two needless attacks, no payment, no shot.
- evidence/v217-firearm-followup/runs/20261227T041758Z-cartridge-switch-candidate.json:208-289 - After: none.
- evidence/v217-firearm-followup/runs/20261227T041758Z-cartridge-switch-candidate.json:290-381 - After, during the first answer: that one attack, no second.
- evidence/v217-firearm-followup/runs/20261227T041758Z-cartridge-switch-candidate.json:382-524 - Control: two answers, one paid reload, one shot.
- evidence/v217-firearm-followup/runs/20261227T042458Z-toxicant-candidate.json:623-843 - Combined archetype: ordinary and Extra Discovery lists at matched levels.
- evidence/v217-firearm-followup/runs/20261227T042458Z-toxicant-candidate.json:849-1224 - Negative controls: Toxicant alone and every other archetype.
- evidence/v217-firearm-followup/runs/20261227T042458Z-toxicant-candidate.json:1325-1354 - Fresh process: Force once, save 20 without and 21 with the ring, toxin pool untouched.
- docs/V217-FIREARM-FOLLOWUP-HANDOFF.md:27-33 - What the follow-up changed and what was run on the new base.

**Prior findings to assess:** `R3-F1`

**Owner amendments to the mission — revision 2, captured-source sha256 `18333d2c15d01da6cee87066c0465c27f4676074fdc6587f15942847fc065c44`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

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

----- BEGIN OWNER AMENDMENT 2 (captured 2026-12-27T04:00:57Z; message sha256 a5303864d9fca183eda38e026764e7a9b169b3b29a6fd747c0085b5d9d1414b9) -----
<pasted_content id="762b">
# Tabletop Expansion · Review of #320 and #321

December 26, 2026 · Review for Howie and follow-up for Claude Code

| Draft | Head reviewed | Recommendation |
| --- | --- | --- |
| [#321 · Black Tentacles and Mounted Combat](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/321) | `b2c9e2b7` | Ready for Howie's merge decision. No further changes requested. |
| [#320 · Firearms and Gun Chemist](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/320) | `01ab56b2` | Hold for the two findings below and one integrated build. |

## Claude's follow-up

Continue on #320. Keep the PR in draft for review. Leave #321 alone. Follow the repository's validation and runtime safety procedures. No merge to master, release, version bump, permanent install or message to the reporter.

Bring current master into #320 through the existing branch workflow. At review time master was [0.0.219](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/8b2d8e8bcb3e38464b0f453113057171f49ef1bc). Seven of eight overlapping files merged cleanly in a local three-way check. Resolve the [changelog](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/CHANGELOG.md) by keeping the 0.0.219 release entry intact and all pending changes under one Unreleased heading. Retain both mounted changes if #321 has landed.

### 1. Snap Shot can provoke after its cartridge choice has changed

**Medium severity · gameplay · inferred from source, pending reproduction.** A shooter can take an avoidable enemy attack even though the reload will be cancelled.

[The opportunity captures the ammunition selection](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs#L380-L392). On a later tick [the code finds a new plan and may holster or provoke before it checks that selection](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/src/KingmakerGunslinger/Compatibility/CotwFirearmSnapShot.cs#L435-L475). A player can [switch from paper to flare](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/src/KingmakerGunslinger/GunChemist/AlchemicalCartridgeRuntime.cs#L429-L459). With both supplies stocked, both plans can remain free. The mismatch is first rejected at Load. The [existing case](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/tools/LoaderCompatHarness/FirearmSnapShotCasesProbe.cs#L55-L69) turns paper off after the reload has already provoked.

Reproduce with matching Focus, an empty main-hand pistol, Rapid Reload, automatic reload enabled, and a foe able to answer each handling action. Establish first that each cartridge choice independently permits a free reload. Use the [ordered and waiting stages](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/tools/LoaderCompatHarness/FirearmSnapShotProbe.cs#L402-L412).

| Switch paper to flare | Expected enemy attacks | Expected result |
| --- | ---: | --- |
| After the opportunity is ordered, before its first tick | 0 | Stop before any provocative handling. |
| Dual pistols with a free holster, while the first response is pending | 1 | Finish the existing response. No second attack for reloading. |
| Control with the same dual pistols and unchanged paper selection | 2 | One paid reload and one shot. |

While the firearm is empty, check the captured choice before **each** new handling action, including after a pending response resolves. Keep the final check at commit. Preserve already loaded shots, the normal cost of an interrupted opportunity and any response already underway. Assert no payment from either ammunition stock, infusion pool or limited reload on cancellation, no shot and no stranded command. Keep the existing post-provocation interruption test.

### 2. The Extra Discovery test rejects the new combined archetype

**Medium severity · test defect in the combined tree.** [The loop](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/tools/LoaderCompatHarness/FirearmFollowUpProbe.cs#L763-L775) expects every row except standalone Gun Chemist to have zero selectable ordnance discoveries. [0.0.219 adds the Toxicant / Gun Chemist row](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8b2d8e8bcb3e38464b0f453113057171f49ef1bc/docs/evidence/gun-chemist/TOXICANT-STACKING.md#L23-L33). Correct access for that character would fail the test. A missing choice could pass it.

Use [the existing identity and membership checks](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8b2d8e8bcb3e38464b0f453113057171f49ef1bc/tools/LoaderCompatHarness/GunChemistDiscoveryGraphProbe.cs#L436-L465). Assert that the configured pair exists and has both members. Treat it as a positive case. Keep ordinary Alchemist, Toxicant alone and unrelated archetypes as negative controls. Do not simply skip the pair.

The [0.0.219 ring trial](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/evidence/v217-firearm-followup/runs/20261226T214607Z-ring-toxicant-candidate.json) omitted Tweak or Treat. The [provider run](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/evidence/v217-firearm-followup/runs/20261227T012406Z-providers-candidate.json) included it on 0.0.218. On one integrated build with Call of the Wild, Favored Class and Tweak or Treat active, compare the pair's ordinary and Extra Discovery options at matched levels. Check prerequisites, duplicate prevention and excluded native bombs. Take Force through Extra Discovery in a legal feat slot, save, reload in a fresh process and deliver it once. Confirm the ring adds exactly one to the target's save DC at infusion and that the toxin resource stays separate.

### Finish the review

- Compile production and harness. Run affected offline tests, both new Snap Shot timings and their controls, the existing opposed-shooter cases and the combined archetype check on the same candidate. Include a turn-based free reload and a loaded control. Preserve the existing DATA restoration safeguards.
- Optional while rerunning the ring test. [Freeze the recorded save array](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/tools/LoaderCompatHarness/ReporterRepairsProbe.cs#L1327-L1334) at assertion time and keep the target ID. The [archived Force row](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/evidence/v217-firearm-followup/runs/20261226T213630Z-ring-candidate.json#L3925-L3933) also contains a later DC 13 entry. The DC 29 assertion and independent ring comparisons still stand.
- Update the handoff and unsent reply. Identify Tweak or Treat as the Extra Discovery provider, describe the inactive pistol fix on the inventory character, and say one cause of the dashed line was reproduced while aiming an empty gun with automatic reload enabled. The reporter's exact trigger remains unknown.
- Return the head, tested package and DLL identities, focused results, failures and restoration receipts. Stop at a reviewable draft. No request to replay every historical run.

## Evidence behind the recommendation

I compared the production changes and archived runs without launching Kingmaker. All 94 archived DATA sessions reported successful restoration and 95 unchanged saves each. The [opposed-shooter checker](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/evidence/v217-firearm-followup/check_opposed_shots.py) reproduced the archived result locally, accepting four original cases and rejecting 29 altered records.

**#321.** The [paired movement runs](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/b2c9e2b7f1fda018e9665c99f04f5af8094ab07f/planning/BLACK-TENTACLES-ACCEPTANCE.md#L159-L225) show 1.2–4.533 m of unintended travel falling to zero. The same-turn 4 m ride after paid escape passed on both builds. The held-rider repair ran with Mounted Combat 0.3.1. Escape on 0.2.30 used an earlier build. 0.3.0 has offline coverage only.

**#320.** The ring now matches ordinary bombs at DC 19 and DC 23 with gear. Both builds recorded zero movement in the [forced-end test](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/01ab56b2b46c35b1f7d3595f3e128b5088a8898a/docs/V217-FIREARM-FOLLOWUP-HANDOFF.md#L78-L95). Keep that unexplained result documented separately.

**Scope recommendations for Howie.** Merge #321 first and publish one patch once #320 is ready. Keep the belt limited to ordinary bombs. Plan Fighter Weapon Training (Firearms) separately and retain per-weapon Focus. Shorten duplicate names in display text only. Defer the other two DC effects until their activation and expenditure rules have been checked against ordinary bombs.
</pasted_content id="762b">
----- END OWNER AMENDMENT 2 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
