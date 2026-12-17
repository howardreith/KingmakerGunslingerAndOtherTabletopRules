# PR #293 · Verification follow-up

17 December 2026 UTC · Development only. [Original C1 report and failures](PLAYTEST-3.md)

C1 remains the playable build. Production, art, balance, crafting and save data are unchanged. The two special cartridges remain player-manufactured only. This review changes the observations and fixtures.

## Turn-based comparison

The strict reader accepted all three original pt3d rows from 04:40:10. The kill row had A/B/B and 20, 22, 12 direct ordnance damage. All three commands had finished within 15 seconds and recorded `Ended` and `sameTurn=false` before the conditional cleanup. Those records alone could not date the interrupt or establish the next turn after the kill. Input SHA-256 `9955ff74588df402dc13a901893522c2de4d6be3944dce5c96049bde703f51f1`.

The comparison below uses real turn budgets with Haste, a software-driven native target prediction, a native attack command and controlled attack rolls. No full attack was forced, no shooter cooldown was cleared and the harness never ended the shooter's tested turns. The fixture skipped unrelated units' turns. The crossbow started equipped in a separate process. This is an engine comparison, not physical player input.

| C1 observation | Rolls | Direct ordnance damage | Paper | Uses | Interrupt frame | Next turn |
|---|---|---|---|---|---|---|
| pt3f opening | 3 | 16 / 0 / 0 | 3 | 11 → 10 | 4346 | 3 |
| pt3f Full, one enemy | 3 | 16 / 13 / 13 | 3 | 10 → 7 | 4876 | 4 |
| pt3f Full, A/B/B | 3 | 20 / 10 / 16 | 3 | 7 → 4 | 5570 | 5 |
| pt3f ordinary pistol | 3 | 0 / 0 / 0 | 3 | 4 → 4 | 6101 | 6 |
| pt3g heavy crossbow | 3 | 0 / 0 / 0 | 0 | unchanged | 4241 | 3 |

All five reported **Interrupt** from `UnitAttack.OnTick` while acting, after the third roll and all expected deliveries. Each recorded FullAttack on both budgets, ended automatically and returned a standard action on a subsequent turn. In the first comparison the crossbow was equipped during turn 6. The move budget recorded ChangeWeapon and the command had one planned attack and one roll. That comparison **failed** and remains failed. The pre-equipped retest passed. There is no evidence here of a lost action, delivered effect or turn control. No terminal result was rewritten.

The compiled checks now reject matching one- and two-shot truncations, a stale target, wrong actor, weapon, hand or command, reused roll or receipt, missing delivery or damage, timeout, early termination and a stalled turn. A separate no-replacement control tests retention of the offhand load.

## Reader and matrix checks

- The old reflected invocation failed on the pinned DLL with a parameter count error. `scripts/Test-GunChemistPlaytestMatrix.ps1 -ProductDll <C1-DLL>` passed **576 preference decisions and 48 supply cases**. Shot and preparation spending are independent inputs. Manual, automatic and opening purchases need both unused. Inline also requires Fast, Full and an active sequence, with valid repeat permission or a fresh window.
- The original Python reader accepted a shortened successor, a duplicate roll and a changed action order. `Check-GunChemistReplacements.py` on the original 04:48:55 pt3e series now requires at least two successor shots for each of seven cases. It accepted 21 initial and 15 successor shots and rejected all altered controls, including mismatched current owner. Input SHA-256 `93b675256410c7337f4a7c7be380d1f8c223d96e8daaa3e2c98b259d03c49b54`. Only `--historical` accepts the known partial ordinary preload in the earlier pt3b/c comparison. Both original sessions still failed.
- `Test-GunChemistReaders.ps1` with pinned managed references, observer DLL, original evidence directory and `-TurnResult` pointing at the pt3d result exercised 862 cases for pt3f and 868 for pt3g and pt3h. With `-CombinedResult` pointing at pt3h, pt3i, pt3j and pt3k each passed 889. Synthetic mutations test the readers. The original 229 focused product cases from 3,446 and loader check remain attributed to C1.
- The pt3g wallet session captured both native Craft Ammunition tooltips. The active TooltipConstructor contained Duration → Instantaneous, Saving Throw → None, then Spell resistance. The observer rejects raw placeholders before removing markup, swapped values, unrelated panels and the wrong parent. All four subsequent discovery preparations used fresh game-time windows. The tested windows lasted 6.25–6.28 game seconds.

## Preparing two live rounds

The corrected fixtures use the game clock and verify both the discharge marker and the purchase deadline before another paid preparation. The paused setup can advance native game time by 6.25 seconds. The profile tips use normal ticks. An active discharge buff is allowed to expire through the normal game loop. Neither marker is edited. The counter sequence also buys an ordinary round in the spent window to distinguish a correct refusal from a missing load.

| Case | Result |
|---|---|
| Two paid hands | The pt3i handler session passed 26 setups including 18 Gun Chemist and eight Gunslinger rows. Two preloads without Fast allowed one shot. With Fast both fired. The manual checks used both hand orientations and both modes. Each cancellation and same-round ordinary retry stayed at ten uses. A new eligible manual load took ten to nine. |
| Third donor | The pt3h item-restriction session passed. Preparing both hands and the donor cost three uses, 12 → 9. The protected pistols had 12 and 18 seconds left when ordered. Neither fired. With only one protected hand, the other fired once in either orientation. Both ordinary and expired-layer controls fired. Class denial prevented both. |
| Legal B | In the pt3h combined session, two Paper preparations cost two uses, 12 → 10. The same command hit A with the main hand for 18 extra and B with the offhand for 21 extra, both live. It spent zero further uses. The ordinary replacement and reaction controls also met their checks. |
| No B | One paid hit on A dealt 21 extra with Full off and 15 with Full on. Both offhands kept their Paper round, item, layer record and absolute expiry. In the Full case a fresh order fired that exact offhand after B returned, with 15 seconds remaining and no new purchase. |

**Original combined FAIL, corrected reader PASS.** The first revised test incorrectly expected one target change even when A fell without a successor. The command still pointed to unconscious A and refused a repeat on A. [ActiveSequence](../../../src/KingmakerGunslinger/GunChemist/GunChemistRuntime.cs) increments the counter only after accepting a different valid target. The compiled pt3i reader checked the unchanged pt3h result. It requires one actual replacement on B, or zero replacements with no B and the prepaid item preserved. A denial on a valid B fails. The negative cases include a missing roll, changed recipient, extra debit, disappeared load and renewed deadline. This was a reader correction only.

## Counters and UI

The main counter scenario recorded a party member outside combat before rest. Both modes on the palette and both pinned slots displayed 4, 3, 2, 1, 0 and 12 after party rest. A same-round manual retry consumed Paper without ordnance. At zero both modes were off and disabled, the last infusion discharged once and the ordinary shot produced no live discharge. Rest replenished the actual maximum and left both off. A separate Clear Misfire command spent the last use and preserved the loaded round and deadline. The no-provider presentation also passed its independent 4 → 0 countdown with the last layer present.

The wallet session exercised the same parent and tooltip routines as the standalone craft-display and profile-tips scenarios. The counter entry point isolates the party checks from the handler and impact scenarios. No controller hardware, physical desktop click or owner visual approval is implied by these observations.

The same dual-item fixture ran through the native controller handler and the party brain in separate processes. Each order fired the unrestricted pistol once, with no live discharge or extra use. The hardware was not exercised. These are the two routes in input-hands. Blocked AI uses a separate two-live setup. The existing replacement edges test intentionally reloads both hands in one window to require an ordinary second load. Its original result is unchanged.

The registered class-feature check also prepared two live weapons. Clear Misfire spent one use and preserved the first pistol's layer. By the second paid preparation the first had 18 seconds left and the new one had 24. Exploding Bullet damaged the target and both nearby witnesses with zero damage to the distant control. The immediate second discharge was denied and the original layer stayed present.

**Blocked brain, pt3j FAIL and pt3k PASS.** With paused time advancement in the setup, the ordinary primary shot arrived at 6.658 seconds after the marker expired. This failed the timing check. On the focused retest both paid preparations used normal game ticks. There were zero offers, attempts and rejected constructions across 544 and 340 blocked queries. With only a live primary, the first offer and construction came at 6.017 seconds after the marker cleared. It fired at 6.651 seconds. With a protected secondary, a new ordinary primary was available after three seconds. The first offer and construction came at 3.030 seconds and the shot at 3.684 seconds with the marker still active. The secondary retained its infusion. These observations establish both recovery paths. They do not identify the precise cause of the earlier delay.

## Identities and dispositions

- Frozen C1 development 0.0.211 · `gun-chemist-playtest3-c1` · producer `42d2255cc5a0cbfcbc6a267c73510b52a7cd93e9`
- Playable ZIP SHA-256 `bbda1620525d62931382d1467e958c8c551052a139386dd54e38c71d4b6c1a56`
- Product DLL SHA-256 `65394050412b4b836b529f3bc3aff50bbc28b00940822da91bd188c1e744e7f9`
- Reviewed draft `ce9f9e7fba6cf468934a754ba54c9541b3032033`. The staged observer digests below distinguish the two preliminary observers from subsequent commits. Sources for pt3h, pt3i, pt3j and pt3k are `f658fa46`, `686979b1`, `72ae965a` and `f83fd73e` respectively. The final reader and fixture source is `f83fd73ea15f9bec97825b3fcb2fae4d6bb4ffa6`. No product rebuild.
- Earlier C1 gameplay observations retain their original identities. The ordinary crossbow control now has its own ranged-turn route. The accepted pistol observations used the original pt3f comparison before the control split. The pt3g discovery profile ran with normal preparation ticks. The dedicated counter and action-bar tests used the game's paused clock advance between purchases. The final blocked-AI observer added timing measurements to that route only.
- All four verification requests are addressed. There is no observed loss of paid damage or next-turn control. Continuous fire can begin the following command with an ordinary round when automatic reload happened before the allowance refreshed. Desktop feel, physical controller operation and final visual judgment remain with Howie. No release qualification or deployment to the owner installation.

### Observer DLL SHA-256

| Observer | SHA-256 |
|---|---|
| pt3f | `e2d88a52c57385844b2d5905d0d83ad9a8e608c8d9b0d454701537df08ffe403` |
| pt3g | `61ebe5024b9f2a290fd283bb7884e6f1d843a62ff5cda16fffabb7b1573a49ee` |
| pt3h | `9677eb8055eae5344f3dacc816ac2cf9376c93d6a39a6b37e90bcafaa2da94d4` |
| pt3i | `51050449bc7060441b03a353cb8e0b17b1b28ff0d79df18aea257de78bebad76` |
| pt3j | `1a452086ad08211c2944d75832c4b383aa7ad4f69d30ca8c9eae463bc41634ac` |
| pt3k | `e345f5894baa48692c4c4887cec20f21d7ff641f88dc6816f06c17cf0b9ddd0e` |

### Original session ledger

The table preserves **10 PASS and 3 FAIL**. Two targeted retests and one corrected reader result are described above. There were 13 isolated launches and 70 private images. The wrapper used Steam 640820, pinned Kingmaker 2.1.7b references, the owner-0.33.0 profile and the named disposable fixture. Each completed lease verified unchanged owner installation and protected saves, restored registry and no recovery obligation. Both DATA windows were returned after settlement. Total active validation through the receipt audit was about 37 minutes, within the owner-approved extension. The private packet includes per-run hashes, recorded timings, requests, results and images.

| UTC start | Session | Observer | Original | Seconds | Result SHA-256 |
|---|---|---|---|---|---|
| 05:13:58 | purchase-turns | pt3f | FAIL | 218.2 | `d9d7d821412667395cdb69b07982ffd5c1b5ab80b71e5eef3c8af324e8614356` |
| 05:19:01 | ranged-turn | pt3g | PASS | 116.6 | `24a3997db5d26648ac4e2b1df5577aa706699dbf16c0a3e2a5b77b5ad2543f22` |
| 05:21:01 | wallet-ui | pt3g | PASS | 193.9 | `f64f4324abb4726b38c6659dac0039deeb8e448e22b5296f3effd00a4dceeff1` |
| 05:24:49 | combined-attacks | pt3h | FAIL | 230.5 | `0ce47dff74c92b3be0c893ef4b9dbb9feaf5108d70aaa6d05373089ffcfae46d` |
| 05:28:43 | item-restriction | pt3h | PASS | 144.0 | `42f3463fc830efdef5fcb0427aabd0dca03305a4dd2f5a7a6722bf775e3604a4` |
| 05:31:39 | paid-hands | pt3i | PASS | 385.6 | `17ec102ccf882689f630b6a1b97e8dfeaea13b0ed9381a215306b3f084390d6f` |
| 05:38:44 | counter-windows | pt3j | PASS | 134.7 | `4bb8d7e55bd4307261ed29e8f9e613bdc6f4080c27a1d7f3a3381ed59ce154b9` |
| 05:41:05 | presentation | pt3j | PASS | 130.1 | `974b996add9094ea2b8eee89ad07181a1f2113145269c4cd3a396d7dc3609f61` |
| 05:43:34 | input-controller | pt3j | PASS | 107.1 | `572abfcb2f5d548834feac8509d5a2b80919a87d36cda20cad1b56f819ca263b` |
| 05:45:25 | available-brain | pt3j | PASS | 107.2 | `db29c8bf1207b37e1d2395173042a46b5e0520b588ee09c564200faa36675763` |
| 05:47:28 | blocked-brain | pt3j | FAIL | 125.2 | `5ae8e6f546407c1b61b9e9fbc48f5aaae7e66b187a4bbac5f4fb140a4e0d1267` |
| 05:49:39 | class-features | pt3j | PASS | 115.7 | `836b725a733d15f4d1cdd57e34ad593f4ecabf36ec2230b737044d9c398702b5` |
| 05:52:20 | blocked-brain | pt3k | PASS | 153.2 | `36d007285896f2deedfb975bdc67ad47caa5a4e3d33c0e02fb6beb1dfc2af992` |
