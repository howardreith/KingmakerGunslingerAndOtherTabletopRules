# Gun Chemist · Playtest 3

17 December 2026 UTC · Private development candidate for owner review. The revised Fast Ordnance rule supersedes F18. [Player guide](../../GUN-CHEMIST-PLAYER-GUIDE.md) · [Mission](../../GUN-CHEMIST.md)

[PR #293 verification follow-up](PR293-VERIFICATION.md) covers the stricter turn and successor checks, separate paid preparations, matrix and tooltip evidence. The original results below remain historical.

## Final comparison

**Seven of seven real-time cases passed together on C1 with pt3e.** One automatic selection covered the run. The checker verified 21 initial shots and 15 subsequent shots with separate command identities. The amounts below are direct **ordnance** damage only. A zero can be an ordinary hit.

| Case | Uses at each commitment | Initial three hits | Observed hits on the next command |
|---|---|---|---|
| Reloads, durable | 10, 10, 10 | 20, 0, 0 | 0, 0 |
| Full, durable | 10, 9, 8 | 18, 19, 11 | 0, 18 |
| Full, A → B → C | 10, 9, 8 | 14, 23, 15 | 0, 14 |
| Reloads, A → B → C | 10, 10, 10 | 19, 0, 0 | 0, 0 |
| Ordinary preload, Full, A → B → C | 11, 10, 9 | 0, 18, 17 | 0, 14, 20 |
| Full switched off after opener | 10, 10, 10 | 16, 0, 0 | 0, 0 |
| Last use | 0, 0, 0 | 19, 0, 0 | 0, 0 |

Full command −1433800704 killed two enemies with the same display name and delivered the third infusion to a third entity. The recipients began eaa77, e09ef and 8db5e. The first attack in all seven cases ended in Success. Successor counts show the observation window, not a cap on further attacks. The turn-based, paid miss, hand, cancellation, warning and crafting controls below have their own sessions.

## What changed

- Repeat permission belongs to the executing full attack. A gap in target selection allows no purchase. A new valid step must match the current command, actor, target, weapon and hand. Stale reload tickets for the prior enemy stay invalid. The resolver rechecks the target before a purchase or a discharge.
- A successful infusion marks the existing preference part with a purchase deadline, separately from the discharge marker. This prevents a second preparation before firing or by changing hands or modes. The deadline uses the six-second game clock. In turn-based combat the owner's turn start clears both limits. Older saves omit the new optional timestamp. Loaded effects retain their own deadlines.
- A typed round-limit refusal preserves eligibility checks and diagnostic logging while skipping the short and long banners. Other warning reasons retain their normal throttle.
- Craft Ammunition now specifies duration and saving throw. The four converted recipe slots get a brown non-interactive backing behind their existing art. Rebinding a pooled slot outside that set disables the backing. The parent, pinned variants, wallet grant, identifiers, recipes, stock rules and costs are unchanged. Flare and Dragon's Breath remain player-manufactured only.

## Reproduction and earlier comparisons

The supplied log puts both ordinary follow-ups immediately after target replacement. It does not identify the three-shot balance or the cost of every load. The reported remaining count at line 15536 concerns Clear Misfire. In the lab the released product reproduced the transition even with Full still armed. C1 paid on both legal replacements.

The next table preserves the first observations from pt3a, pt3b and pt3c. Real time, level 8, Haste, Rapid Reload, empty early pistol and 24 Paper unless marked. The harness selected automatic reload once through the bar and issued one software click per comparison through the native unit handler. Live brain, normal command timing and three earned attacks. The deterministic damage witnesses used natural 19 and a high attack bonus. No forced full attack, free cooldown override or additional attack was used. Tests reset fixture resources between cases, after observing the next action window. The first eligible load used Exploding Bullet. The fixture selected Acid after shot 1 for future paid loads.

| Product and case | Uses after each load | Direct ordnance damage by recipient | Result |
|---|---|---|---|
| Released 0.0.211, Full, replacements | 10 / 10 / 10 | A 14 fire, B 0, C 0 | Reproduced failure |
| C1, Reloads, durable | 10 / 10 / 10 | A 21 fire, 0, 0 | Pass |
| C1, Full, durable | 10 / 9 / 8 | A 17 fire, 15 acid, 17 acid | Pass |
| C1, Full, replacements | 10 / 9 / 8 | A 20 fire, B 23 acid, C 14 acid | Both A and B died |
| C1, Reloads, replacements | 10 / 10 / 10 | A 17 fire, B 0, C 0 | A died, B unconscious |
| C1, ordinary preload, Full enabled | 11 / 10 / 9 | A 0, B 18 acid, C 18 acid | A dropped from 1 to −1 HP, B died. Strict A death check failed |
| C1, turn Full off after opener | 10 / 10 / 10 | A 24 fire, 0, 0 | Pass |
| C1, final use | 0 / 0 / 0 | A 18 fire, 0, 0 | Both modes off, ordinary attacks continued |

Balances start at 11 except the final-use case which starts at one. Each row consumed three Paper (24 → 23 → 22 → 21). The pool and both bar slots agreed at commitment. The durable Full captures show 11, 10, 9 and 8 in slots 1 and 2. The combat log in a paused frame can still show the preceding hit. The receipts establish delivery, not the image.

On the earlier pt3b Full replacement row one order (711371648) led to command −1568643584, primary item −325657600. The three enemies shared the same display name. Entity IDs began 73440, 1c927 and ae789. The fixture spaced A/B and B/C about 5.10 and 3.27 metres apart. One paid shot hit each with the correct creator, effect and contact. The compiled checker rejected a final ordinary substitution with matching balance and stock, a missing delivery and a stale target.

[Check-GunChemistReplacements.py](../../../scripts/compatibility/loader-compat/Check-GunChemistReplacements.py) independently checks the unmodified series and edges results. It compares the debit, paid item and effect with a case-specific expectation. The six empty-opening cases each produced two observed shots on a distinct successor command. On Full, the new opening reload arrived while the discharge marker was still active. It stayed ordinary. The next eligible in-sequence reload paid for Acid and dealt 15 on C in the replacement case, 16 on the durable control. The reader rejects six corruptions of that successor. The original preloaded case had no successor in the 11-second sample. Its three-shot evidence remains distinct from the kill criterion.

## Boundaries and interface

- A real main-hand infusion left 11 of 12 uses. Cycling to Full and preparing the off hand before firing left 11, two loaded Paper rounds, and the original paid item and deadline intact. The hand fixture puts the other pistol away and restores it for each preparation. An accepted opening cancelled before acting spent nothing. With no replacement the one paid hit dealt 14 and the attack ended interrupted. No inline purchase followed. A separate ordinary auto-reload used a second Paper.
- Quiet control used a real paid load and placed the existing discharge marker to model a second held gun. Three repeated checks produced two diagnostic records and zero banners. The same load and deadline survived with no additional debit. After the marker expired the shot delivered 13. Independent cone and class denials each sent one correctly addressed warning.
- Craft Ammunition rendered **Instantaneous** and **None** in both palette and bar with no null placeholders. The four ordered backings were active, below the icons and excluded from raycasts. The popup closed without active tiles. The second capture starts with 200 gold and no spent marker. Both menus opened free. One successful Paper command spent 24 gold and raised stock from 10 to 30. All four choices then became unavailable. The private gallery includes enabled, disabled, pinned, tooltip and counter views. Physical pointer operation and final visual approval remain owner checks.

The preloaded comparison was repeated with a weapon damage bonus on that fixture to make a genuine first kill deterministic. Ordnance damage is accounted separately. Both A and B died, A took zero ordnance, and B and C each took 17 Acid. Balances were 11 → 11 → 10 → 9. In the longer 17-second observation the next command fired an ordinary round, then two paid Acid rounds for 14 and 22. The initial offline replay counted actions from a third command against the first two commands' receipts. The corrected reader permits a third command only after two complete three-shot commands ended, with no extra rolls on either one. The native result did not change.

A separate miss control used a low attack bonus and a seeded natural 12. The paid load missed with no delivery, ordnance damage or contact. Both later shots were ordinary hits. All three shots cost one use and three Paper in total. The owner's natural 2 and 1 misfires remain historical log evidence. The post-combat loads at lines 15502 and 15521 and the loads after misfires do not identify enough decision state to infer additional lost purchases. Clear Misfire retains its separate cost.

## Turn-based comparison

The turn controller reads its current attack mode for a controllable unit. A direct command without target prediction started in single-attack mode. The corrected observation supplied the target to the existing native pointer simulation and restored those fields. Kingmaker selected ClickUnitHandler and enabled a full attack. The product's reload transaction prepared the opener. The harness used the game command factory and real turns, with no forced full attack or cooldown override. Each turn began with a fresh discharge allowance. The three turns used three Paper each.

| Round | Mode | Uses | Direct ordnance damage |
|---|---|---|---|
| 2 | Reloads | 11 → 10 | 11, 0, 0 |
| 3 | Full | 10 → 7 | 20, 11, 13 |
| 4 | Full, A lost then B | 7 → 4 | A 20, B 22, B 12 |

The first roll in each turn charged six seconds to Standard and three to Move. Both budgets ended marked FullAttack. All three commands recorded Interrupt at termination after the three bound rolls. The passing scope is the earned count, turn reset, per-item deliveries and payments. It does not certify terminal Success or explain that status. Turn mode was restored.

## Build and limits

- Base `5f4024be8b69d4dad5097c3560758a25286e9f1c`. Released archive SHA-256 `9e4430530dce35192b76075096c84c358272d038ba142aa7593dc5c11ef072bf`, DLL `71ddc15dfdcd79a63f70c47ecb5e71b195716f0ffc54a2fcf7f9bfaa2f27501d`.
- C1 producer `42d2255cc5a0cbfcbc6a267c73510b52a7cd93e9`. Version 0.0.211 development, release qualification false. ZIP `bbda1620525d62931382d1467e958c8c551052a139386dd54e38c71d4b6c1a56`, DLL `65394050412b4b836b529f3bc3aff50bbc28b00940822da91bd188c1e744e7f9`, development receipt `cb00075b8067fa5477978c34759e0efd197a5c362a1a515ba82a3fcb68cd2b88`. All 482 other archive files, including 380 PNGs, match the released bytes.
- The baseline policy test failed on spent manual preparation after supplying the pinned native IL. The first focused gate found obsolete signature checks. The corrected `Invoke-KmgGate.ps1 -Filter` passed in 30 s. One frozen `Build-Local.ps1 -DevelopmentPurpose gun-chemist-playtest3-c1 -DevelopmentTestFilter` with the pinned bundle and loader references passed in 479 s. The receipt records the exact filter. 229 selected of 3,446 registered, compiled loader reference check, 37 companion assertions, manifest and sound bank checks. A local post-build helper initially matched more than one JSON file. The verified identity comes from the exact ZIP sidecar.
- `Build-LoaderCompatHarness.ps1` and `Test-GunChemistReaders.ps1` used cached pinned references. The old tooltip literals initially failed the offline reader. Corrected pt3b checks passed 839, then pt3c, pt3d and pt3e passed 840 including the new capture manifest. Runtime used `Invoke-LoaderCompatSession.ps1` with the matching ZIP and harness. Synthetic tests and image checks are separate from native mechanics.

## Native sessions

All times below are UTC on 17 December 2026. Steam 640820, Kingmaker 2.1.7b, owner loader profile 0.33.0, guarded disposable KMCS_AFTER_NORMAL_012_MODONLY fixture with product and observer. Each row used a separate process. Every transaction verified original installation, protected saves and registry, completed its lease and closed its journal. Sessions.csv in the private packet binds the result and summary hashes to the candidate, observer and lease. Original failures remain failures.

| Start | Scenario | Observer | Seconds | Original verdict and scope |
|---|---|---|---:|---|
| 04:03:21 | replacement-pilot | pt3a | 112 | FAIL on released bytes. Both replacement loads ordinary |
| 04:21:02 | replacement-series | pt3b | 183 | FAIL after four complete passing rows. The observer dereferenced a vacant command slot looking for a direct attack. The corrected search skips vacant slots and requires a binding |
| 04:25:45 | craft-display | pt3b | 129 | FAIL on stowed pistol sample and obsolete screenshot list. Parent, tiles, pin and payment observed |
| 04:27:59 | quiet-limit | pt3b | 114 | PASS on hold, release, diagnostic and unrelated warnings |
| 04:30:41 | replacement-edges | pt3c | 171 | FAIL on strict death of A with the ordinary opener. Switch, last use, hands, cancellation and loss controls completed |
| 04:33:36 | purchase-turns | pt3c | 133 | FAIL on expected full attacks. The native turn had single attack selected. Three one-shot controls each paid and delivered once |
| 04:36:57 | craft-display | pt3c | 148 | FAIL on a separate ordinary pistol tooltip capture. It was visible on pt3b. The stowed pistol and expanded image set now passed |
| 04:40:10 | purchase-turns | pt3d | 147 | PASS after native prediction. Three shots per turn with actual prices and effects |
| 04:43:19 | replacement-preload | pt3d | 138 | PASS on ordinary preload, both kills, next command and paid miss |
| 04:46:28 | craft-display | pt3e | 125 | PASS on all 18 captures with bounded sampling and the native equipment trigger. Every tooltip was present at its first sample |
| 04:48:55 | replacement-series | pt3e | 226 | PASS on all seven cases, including the distinct successor checks |

The last comparison used pt3e's strengthened load, target, effect and successor checks. The native reader rejected the unpaid, missing and stale substitutions. The independent reader also passed on this single result (SHA-256 `93b675256410c7337f4a7c7be380d1f8c223d96e8daaa3e2c98b259d03c49b54`). The release reproduction and five failed fixture sessions are retained alongside five passing sessions. Both DATA windows were explicitly returned.

Active validation took 37m 00s including failed checks and restoration, before final archive verification. The owner extended this focused pass by up to ten minutes. Repository defaults are unchanged. No repeated build of C1.

### Observer identities

Final observer, reader and fixture source `29042c1151bd871876d4c1865f1474766b36dd71`. Observer DLL SHA-256 values in execution order follow. Earlier versions remain private with the raw evidence.

| Build | SHA-256 |
|---|---|
| pt3a | `06f4433795e73d72cd177594f269856f44802b8f9e13abf9e74a173e98c9000d` |
| pt3b | `dcff96ad36de7bcde8cf638ba424b2165a2c8b602c0e449e00bfc7d84c9c4765` |
| pt3c | `7c48874e6d08c00a2046386cedd2170b4f42bfbac76ec967d23e7c85366cb314` |
| pt3d | `de1e6cffaf4330cbe5ee4f9498cca6fdced8382bdde2c0884a9ab9b099d06dd1` |
| pt3e | `4fb90191abe3dca1374d748c91f296f893c23975c01dac3f9788be436a578886` |

### Five-minute owner route

Start from a fresh round with three earned attacks and 11 uses. Set Paper, free reloads and automatic Reload Firearm once. With Full enabled, attack a weak enemy within reach of two others outside splash range. Check both counters and the hit recipients before the next command. Compare with Reloads from the same starting state. Then open the wallet in Abilities and on the bar, compare a pinned recipe, pay for a batch and inspect all four disabled tiles. The private packet includes the original game frames and per-shot receipts.

This was a focused development pass. No full suite, historical save campaign, mod matrix, release qualification, owner installation or visual sign-off. Physical clicks and personal saves were not used. Existing IDs and content remain in place. Save migration and older loaded shortcuts retain their prior [0.0.211 evidence](PR290.md) only.
