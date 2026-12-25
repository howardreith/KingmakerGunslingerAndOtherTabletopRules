# Verification and handoff

Use the current validation policy. Keep production compilation, static asset coverage, runtime identity, visible pixels and owner art acceptance as separate results. Give each check a result of PASS, FAIL, BLOCKED or NOT RUN and state the relevant configuration. A missing provider is an absence test only. No silent skips.

## A · Before making changes

Run `python planning/summon-portraits/check_portraits.py --repo . --phase baseline` from the worktree root once intake is present. At the audited revision the two Nalfeshnee omissions are expected. The script checks ledger identities, consumer lists, PNG headers, file hashes, manifests and protected pins. A skipped historical source was unavailable for hash checking. Obtain the required originals before export. The script cannot inspect Unity bindings, compare pixels, or prove an ability actually spawns the stated unit.

Record the actual HEAD, modules, provider versions, fixtures and install state. For a later branch, reconcile relevant changes before using the snapshot as a regression target. For each demonstrated failure, retain a failing case or captured pre-fix observation first.

## B · Automated coverage

Use the existing domain harness, real catalogs and real action graphs or captured observations where possible. Register named tests under `summon-portraits.` in `tests/KingmakerGunslinger.DomainTests/Program.cs`. Prefer behavioral assertions. Do not replace the production selector with a mock that supplies the expected answer.

| ID | Exercise | Failure the check must detect |
|---|---|---|
| P01 | Independently enumerate the 18 actual published parents by family, tier, multiplicity, branch, source and spawned GUID. Compare with the route data. Test provider absent and eligible states, and derive availability for class projections. | A missing native route, wrong target, unexpected additional choice, truncated provider ID, resurfaced Stirge or a projection treated as universally active. A loop over PortraitCreatures() cannot establish completeness. |
| P02 | Compare each of the 134 registered private portraits with its expected texture, key, sprite rectangle, slots and donor before and after configuration. Repeat configuration. | Wrong donor, missed private unit, shared mutation, stale cache, clipped or out-of-bounds crop, extra allocation on refresh or a changed crop on an untouched key. |
| P03 | Compare both manifests, original and edited PNGs, correct key association, consumers and catalog pins. Decode each actual export, check visibility, distinct square and cropped pixels and the package copy. | Swapped Ape and Dire Ape even when manifests are rehashed, wrong key or source, stale pin, blank or duplicate art, loss of either Nalfeshnee consumer, unrelated change to the other 121 PNGs. |
| P04 | Exercise a confirmed native override with every eligible origin for that unit. Include same GUID outside the expansion, mismatched source, missing context, unavailable provider, ambiguous identity, explicit user override and module disabled. | Leakage onto another unit, native NPC, original spell, scroll, alternate host, provider, user portrait or module-off path. If no override is warranted, show preservation evidence. |
| P05 | Exercise waiting, active and recycled slot bindings, including repeated creatures with distinct instance IDs. Supply a stale hidden portrait alongside the correct live picture and reverse the mismatch. | Observer reads a hidden pooled field, accepts the wrong instance, reports success with no visible slot, or retains a dismissed occupant. |
| P06 | Verify effective art after reload, disabled-module behavior, a direct scroll, original Summon Elemental and Triton Portal where available. | Saved UI state, new blueprint IDs, misapplied override, changed spell functionality or changed out-of-scope art. |

Use the project's focused gate. A suitable starting selection after adding the new tests follows. Verify every intended group actually ran. A positive total can mask a misspelled new group. Add or narrow relevant dependencies based on the actual diff. Run changed exporter and Python validation tests explicitly.

```powershell
$filter = 'summon-portraits.;summon-playtest-r3.;expanded-summoning.icon-catalog;expanded-summoning.native-reconciliation;alternate-summoning.menu-composition;summon-spider-summoner.matrix'
# Standalone worktree only
.\scripts\Invoke-KmgGate.ps1 -Filter $filter
```

When enrolled, use the supplied controller verification command on the committed candidate with `--gate focused -- -Filter $filter`. Keep logs and specific test counts. Plan for 15 minutes with the ordinary 30-minute ceiling, allowing mandatory transaction cleanup to finish. Avoid broad unrelated campaigns. Reuse verified artifacts for unchanged inputs.

## C · Guarded native observation

Read `docs/WIN10-AUTONOMOUS-RUNTIME-TESTING.md` and the applicable save and observation procedures first. Use only repository-authorized guarded requests, Steam 640820, current intake, leases, package validation and transactional restoration. Preserve the human installation, all protected saves and immutable KMG_AUTOMATION_BASELINE. Use only an authorized disposable copy or isolated fixture. Verify exact restoration. Stop on unexpected UI, ambiguity, conflicts, missing prerequisites, authentication or entitlement issues. Never automate a human-only procedure. Preserve first failures and narrow the next observation.

The earlier R3 screenshots sampled seven waiting summons. That session cannot certify this candidate. Inspect both early exits in `RuntimeTestRunner.SummonPlaytestR3Ui.cs` near the baseline's lines 236 and 533. Do not simply re-enable the old combat replay. Its Auto End Turn modal history requires an isolated, explicit observer and a refusal on unrecognized surfaces. Capture only an enabled, visible, populated zone bound to the exact unit after refresh. Verify the actual picture with a screenshot and record structural observations. If another overlay blocks the zone, mark the sample inconclusive.

| Priority | Required observation | How to judge |
|---|---|---|
| First | Deva, Movanic via SM VIII and IX. Record each instance, both waiting and active. Include one eligible class path and a non-expansion same-GUID control. | Diagnose placeholder versus late binding versus a normal native portrait. The 1d3 roll can be one. Use an additional authorized multi-unit case if needed. |
| Next | Astral Deva, Trumpet Archon, Soul Eater and Frost Giant beside Movanic. Cover the remaining native keys in the route census. | Correct species and preserved healthy portraits. Record exactly which keys received direct visual observation. |
| Art | Review all 27 exports and the six framing changes. Prioritize Dire Rat, Crocodile, Tiger, Owlbear, Dire Crocodile, Worker and Soldier, two pale mephits, Ape and Nalfeshnee in the tracker. | Identify each at small size under waiting and active masks. Explicitly list any changed keys lacking live evidence. |
| Lifecycle | Show repeated spawns, dismissal or expiry, a recycled slot containing a different unit, template or quantity variants, turn transitions, a cold reload and module-off control. | No stale binding, transferred portrait, donor mutation or new saved override. Confirm previous units retain their own images. |
| Optional | Test Races Unleashed absent, eligible original and generated routes where installed, and one unaffected non-expansion cast. | Provider art stays intact unless a verified exception is documented. Separate inability to run from a failed image. |

For each observation record commit and package SHA-256, fixture and run ID, game and module versions, caster, family, tier, quantity, selected and effective ability IDs, adapter or projection, unit blueprint and instance IDs, active buff origin, override sources, fallback name, resolved sprite, displayed sprite, texture identity and rect, zone binding, visibility and turn state. Pair with an indexed capture and pre/post verdict. The attached CSV header is a working template, not a runtime dependency. Store raw evidence privately outside Git. Record discrepancies even if the overall build passes.

## D · Return to the owner

- Identify branch, reviewed source, PR when applicable, archive-only delta and current controller status. Preserve the review workflow's ownership of messages and records. Do not merge or release.
- Summarize confirmed causes separately from artwork preferences. Include a native-by-native disposition with source, observed face, action and evidence. List class and provider gaps and any ambiguous routes.
- Report changed PNGs, old and new hashes, the 11 protected decisions, six crop-only changes, final offsets, new tests, exact commands, durations, counts, skipped archives, residual risks, package identity and restoration evidence.
- Supply a private before/after sheet from final exports and actual tracker captures. Mark visual approval pending. Keep evidence tied to its original candidate. A focused build or static check by itself cannot close a live tracker defect.
