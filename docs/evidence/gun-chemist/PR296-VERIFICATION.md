# Gun Chemist reload follow-up · 17 December 2026

Draft #296, development 0.0.212. The [C1 record](RELOADS.md) retains the earlier failures, manual preparations and combat observations under their original identities. The preparation prices, firing allowance, automatic selection, suppressed round-limit warning and player-only manufacture of Flare and Dragon’s Breath are unchanged.

## Focused reproduction and correction

* On the reviewed product at `1d083dfd82f1a50c3e5ac84aeb2c19546b806b91`, the single-hand regression selected the empty primary over the loaded ordinary secondary. The second failing control showed why the immediate resume test alone was unsafe for a delayed attack. An unbound submission could still pass after Stop had no owner to cancel. These were two failing source controls. No claim of a stale in-game shot on C1.
* Single selection and immediate construction (also used by the AI) now simulate a purchase and discharge on a fresh copy of the budget per hand. A viable hand or extra limb remains eligible. Live handling and committed loads are rechecked. Manual preparation remains independent. Tests cover reversed hands, a spent Basic purchase, recovery, both blocked and Lightning.
* Only a current accepted real-time order with the exact owner and command container may retain its target across a firing marker. An autonomous actor keeps the paid round for a fresh decision. Turn-based marker removal and the deferred callback both check combat mode. Replacing the owner or stopping the order revokes permission.
* The old compiled observer rejected the new Basic text. The revised reader requires the current Basic and Full wording and rejects swapped, obsolete, shortened or clipped descriptions. Product strings are unchanged.

## Candidate and scope

| Input | Identity |
| --- | --- |
| C2 product source | `a0746900a8c7eb283dc21a4b3a4f14ce3fff8c5c` |
| Development purpose | `gun-chemist-reloads-c2` |
| ZIP SHA-256 | `9096b6def59da86884036177c9f4f0b0308f626fa18d0e10a449fe651cd42428` |
| DLL SHA-256 | `066569b6cb60a10a7692372350e71c2dccd0196788f231eec56b2998f17ff45b` |
| r5a observer | `8b85865e99e60f2f0cd407dcd832c401943ebf31` · `cd699a9d48f36e7cd1a6c14fcd67c6f6bf164800b275e600885e68178a895899` |
| r5b observer | `8ff455fc7e5261206d0e1ec804252c4ef70d5239` · `aaeabdc6dfa6e0d0cb5ccbce0bdc2c44b980212b16f41c6fd2a273bd47bd3e51` |
| r5c observer | `c15ce0b193440ebe17c57f510809efee25f8e185` · `fb9b76ec33f71a2f6ace6e3ef813d382dfe8f74fd3bdd52942e07709a44a8ccf` |

The focused production compile and clean `Build-Local.ps1` development package used pinned Kingmaker 2.1.7b references. 231 selected cases passed out of 3,448 registered. `Test-GunChemistPlaytestMatrix.ps1` passed 48 supply and 576 preference cases against that DLL. Separately, r5a, r5b and r5c each passed the same 896 compiled observer checks. r5b adds the three-load control to the replacement pilot. The delayed-opening fixture was unchanged. r5c corrects the bar setup only. No full-suite or release qualification.

## Game results

**Single attack.** Full with a spent purchase and Basic after firing a carryover round each found both hands blocked until the ordinary offhand became available. With a free primary reload and the firing limit active, each native single command succeeded with exactly one ordinary secondary hit. Both ended with 10 uses, three spare Paper and one grit. No primary load or Lightning use.

**Autonomous openings.** A paid donor shot consumed the firing allowance. With Reload still selected, the empty-weapon attack factory constructed an automatic opening with no accepted player order. It paid once (10 → 9 and four → three spare Paper). After commit the observer disabled the brain, kept the enemy alive and applied the named change. The real-time observer watched through marker removal and 24 frames including the clearing frame. In the turn transition it waited for the actor's own turn, advancing unrelated units. All three kept the same loaded item, infusion record and absolute deadline.

| Change after commit | Commit observed | Marker clear | Last frame | Shots | Outstanding attack |
| --- | ---: | ---: | ---: | ---: | --- |
| Stop via command interruption | 4802 | 5273 | 5296 | 0 | None |
| New movement command | 5912 | 6478 | 6501 | 0 | None |
| Turn-based combat | 7077 | 8197 | 8220 | 0 | None |

The first delayed-opening process exited before an observer result. The private player log recorded Direct3D error `0x887a0005` during texture and buffer creation followed by a crash. That session stays FAIL. Both adapters subsequently reported OK and the desktop and device event history were checked before the isolated retry. No cause is assigned to a gameplay path.

**Manual input during entry.** The first C2 fixture failed at `UnitUISettings.SetSlot` before issuing any command. r5c selected the companion, allowed the bar to bind and reused the native palette slot, as in C1’s isolated pairs. The player handler was `MechanicActionBarSlotAbility.OnClick`, invoked once in combat with automatic use off. No further click, equipment change or cooldown reset followed.

At frame 3990 the game was paused, initiative was 0.527 s and Standard, Move and Swift cooldowns were zero. The shooter could act and owned the unstarted command in its live slot. It remained unstarted with 0.227 s of initiative. At frame 4005 the same command ended and its exact manual reload committed. The frame 4006 snapshot shows Success, acted, initiative zero, one paid Paper in the original primary, 12 → 11 Paper and 11 → 10 uses. Standard and Swift remained zero. The command type was Free and the final Move cooldown was 2.969 s. The pinned 2.1.7b real-time `UnitActionController.UpdateCooldowns` sends command types Free (0) and Move (3) to the same three-seconds-minus-elapsed Move write when cooldowns apply. Equipment change in combat can also set Move to three. The sample alone cannot distinguish the writer. It does not establish a pricing defect. The earlier C1 attempts were cut short by another input. No C2 stall required the infusion-off or baseline branch. The private desktop changed from RDP to console during the wrapper. Protected state verified, and the next launch waited for fresh stability checks.

**Turn-based combat.** One shooter started each of rounds 2–5 with the firing marker clear. The observer enabled full attacks, then observed each real command with no forced full-attack flag. All four ended in time with terminal `Interrupt`, including the ordinary control. Each delivered the expected three shots and progressed to a usable turn. Round 6 returned control to the same shooter with Standard available.

| Mode | Uses before → after opener → final | Paper spent | Ordnance damage by roll |
| --- | --- | ---: | --- |
| Infuse Reloads | 11 → 10 → 10 | 3 | 11, 0, 0 |
| Infuse Full Attack | 10 → 9 → 7 | 3 | 16, 11, 12 |
| Full after a kill, A/B/B | 7 → 6 → 4 | 3 | 14, 12, 16 |
| Both off | 4 → 4 → 4 | 3 | 0, 0, 0 |

**Accepted player order and carried load.** The real-time pilot used one software right-click selection for automatic Reload and the native click handler on enemies. Both manual hand orders with no enemy also passed on C2. Full spent twice and Basic once per pair.

| Load or shot | Uses | Spare Paper | Ordnance on hit |
| --- | ---: | ---: | --- |
| Ordinary preload | 11 | 23 | 0 |
| Inline, Full | 10 | 22 | 21 Acid |
| Inline, Full | 9 | 21 | 18 Acid |
| Selected automatic opening, Full | 8 | 20 | 15 Acid |
| Manual after combat, fired in next encounter | 7 | 19 | 22 Acid |
| First new reload with Basic and Fire | 6 | 18 | 22 Fire |
| Next reload in that window | 6 | 17 | 0 |

The automatic load committed at frame 4443 under a spent firing marker. At frame 4578, **before** the only successor action, the marker was clear. The current owner was that successor on the original accepted order. The item, Acid record and absolute deadline (432869300000 game ticks) matched the paid load. The new action re-established the marker. This distinguishes a legal delayed shot from a marker observed only after firing. The post-combat purchase was a bar input. Its separate Acid record retained deadline 432975020000 through the next encounter's change to Basic and Fire.

A fresh control had three spare Paper and a surviving target. The selected opening and two inline loads left 10, 9, 8 uses. The three paid hits delivered 14, 17 and 18 Fire. The ten-second observation ended with zero Paper and eight uses. The supplied `check_full_reloads.py` found zero mismatches in each interval of the private UMM log (4733–4773 for the four loads and 4802–4827 for the three-load control).

**Rendered descriptions.** The profile run produced 15 game captures. The level 1 and 2 Infuse Reloads checks showed four and five uses. Level 8 Infuse Full Attack showed eleven. Each selected actor retained the same uses and held item state, with matching text and zero truncated labels. Inspection of the level 1 and level 8 images confirmed the first reload across both hands and the per-reload manual or automatic rule fit in their respective tooltips. The temporary lab companions have blank portraits. The captures establish tooltip layout at this resolution only.

## Reproduction and custody

* For the two failing C1 controls, use `scripts/test-domain.ps1` filtered to `gun-chemist.held-reload-forecast` and `firearm-orders.delayed-automatic-opening` with the original four-argument selector and immediate resume rule. On C2 the selection test passes the budget and delayed authority has its own predicate. Keep the resource checks separate from the registered test count.
* Use the current pinned reference arguments, the focused development filter from the private receipt and `scripts/Build-Local.ps1 -DevelopmentPurpose gun-chemist-reloads-c2` only to identify the original producer. Reuse that immutable candidate and its receipt. The Windows matrix consumes its exact product DLL.
* Each row below uses `scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1` with its `gun-chemist-<scenario>.json` definition, Steam 640820, owner-0.33.0, the named observer and the isolated disposable KMCS_AFTER_NORMAL_012_MODONLY fixture. The actual player installation and all protected saves were inventoried for each transaction. Input in these comparisons comes from game commands and software-driven game handlers. Physical play and owner visual approval are separate.

| Start UTC | Scenario | Observer | Wrapper seconds | Original verdict |
| --- | --- | --- | ---: | --- |
| 13:17:21 | review-single | r5a | 125.4 | PASS |
| 13:19:39 | review-delay | r5a | 91.6 | FAIL |
| 13:34:13 | review-delay | r5b | 151.2 | PASS |
| 13:37:34 | review-entry | r5b | 93.1 | FAIL |
| 13:51:32 | review-entry | r5c | 104.4 | PASS |
| 13:54:50 | purchase-turns | r5c | 175.4 | PASS |
| 13:58:46 | replacement-pilot | r5c | 148.7 | PASS |
| 14:01:56 | profile-tips | r5c | 161.8 | PASS |

All eight wrappers verified exact installation, registry and protected saves. All leases completed without recovery. Both DATA windows were returned after each group. Six sessions passed and two original failures remain recorded. The measured build, tests, game transactions and receipt collection took **23 min 57 s** before final documentation and archive checks, including the 324.3 s package build. Shared-lab waiting is excluded. No budget extension, version change, release or personal installation.

For a short owner check, use an ordinary offhand and an empty primary with free Paper after firing a paid shot. Make a single attack and confirm only the ordinary hand fires. Next, start a fresh Full attack with an ordinary preload and automatic Reload selected. Compare the two mid-attack debits and the next automatic debit with the table above. A paid round waiting on a firing limit should stay on the pistol after Stop. Check both preference descriptions in the ability palette.
