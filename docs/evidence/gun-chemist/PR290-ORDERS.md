# Gun Chemist · C3 final hit and next order

17 December 2026 UTC · [Draft #290](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/290) · [Original C3 results](PR290.md)

**The third hit delivered its effect. Each player order continued without another click.** The eight earlier three-attack terminal failures stand. A matched timing comparison reproduced the late interrupt on the native heavy crossbow and on the pistol only under the diagnostic cooldown override. No product or command-result changes were made.

## Matched comparison

One level 15 Gun Chemist, BAB 11, no Haste, one durable enemy, real time, 10.5 game seconds per case. Each of the first three rows used one software call to `ClickUnitHandler.OnClick`, with the normal brain active and no forced attack, reissue, interruption or cooldown reset during observation. Natural 19 was controlled for reproducibility. Each pistol order had an exact accepted actor, target, item, owner and command container.

| gp3b case | First command | First three hits and additional purchases | Continuation on the same target |
| --- | --- | --- | --- |
| Native heavy crossbow | 3/3 · Success | Native ranged damage, zero Paper and uses | Next command hit at 7.781 s after input |
| Ordinary pistol, both modes off | 3/3 · Success | Three ordinary, two Paper, 19 → 19 uses | Automatic reload at 6.120 s, next hit at 7.452 s |
| Infused pistol, Full on | 3/3 · Success | Prepaid Exploding Bullet then Acid twice. Applied 36, 35 and 32 ordnance damage. Two Paper, 18 → 16 uses | Automatic reload at 6.091 s, next hit at 7.386 s |
| Forced full attack with normal cooldown, both weapons | 3/3 · Success each | No extra shot. Pistol paid twice and applied 28 Acid on hit three | Direct timing controls with brain off |
| Forced full attack with ignored cooldown, both weapons | 3/3 · Interrupt each | No extra shot. Pistol paid twice and applied 40 Acid on hit three | Direct timing controls with brain off |

In each handler case the next two observed shots belonged to a different command. The first attack had no fourth roll. The ordinary order `1449686144` passed from attack `-1001662720` to reload `1145351680` to attack `-927548160` (submissions 1–3). The infused order `-71507328` passed from `-1274431488` to `-2136075264` to `143759616` (4–6). No cancellation or suppression was observed. These were Normal pistols without a prior explicit-order requirement. This does not test recovery after a misfire.

The first sequence spent two Paper from 23. The following reload spent one Paper, leaving 20. The infused character still had a spent allowance at that reload, so the new opener was ordinary at 16 uses. The next eligible inline reload spent one Paper and one use and delivered 27 Acid. Final stock was 19 in both pistol cases, with 19 uses on ordinary and 15 on infused. All five pistol receipts per case matched their command, actor, target and item.

The first shot of each new attack occurred at zero Standard cooldown. The same acted command showed 5.233, 5.399 and 5.412 seconds respectively on the next frame. Both pistol reloads showed a 2.967-second Move timer after their action. In the pinned real-time `UnitActionController.UpdateCooldowns`, Free and Move share the same timer branch. The timer alone cannot identify the quoted cost. The next Standard attack still proceeded normally.

## Finding 4a · retained hits

[Read-GunChemistSequenceDelivery.py](../../../scripts/compatibility/loader-compat/Read-GunChemistSequenceDelivery.py) checked the immutable result and observer pairs below. The matching staged DLLs, original runtime results, protected-state summaries, receipts and C3 ZIP were verified before requesting runtime. Across 12 rows, 32 hits included 12 prepaid Fire contacts (modifier 1), 10 Acid contacts (modifier 2) and 10 ordinary hits with zero ordnance delivery, contact or damage. Every paid hit had a positive applied amount and the expected contact bound to its actor and victim. The final Acid hits in Full and enable-Full order were 13 and 20 hasted, 33 and 28 at level 15, 19 and 18 at level 8. Further uses matched 0/2/2/0 for three attacks and 0/1/1/0 for two. All eight interrupted and four successful command endings remain attributed to their original sessions.

The reader rejected 90 mutations, including missing delivery, stale or swapped contacts, wrong targets and ordinary shots credited with ordnance. A paid miss consumed its receipt without delivery in the synthetic controls. No live miss, immunity, missing-art or physical input claim follows from these susceptible witnesses.

## Finding 4b · what caused the interrupt

The 2.1.7b `UnitAttack.ConfigureAnimations` path starts with six seconds. For a Standard attack with `IgnoreCooldown` it selects the greater of three seconds and the current Standard cooldown. The diagnostic pair held forced full attack constant and varied only the cooldown override for each weapon. Both ordinary schedules used six seconds. Both overrides used three. On the accelerated crossbow, the third action returned Success at frame 6331 and the next advance failed at 6339. On the accelerated pistol these frames were 7501 and 7516.

At that late advance the index was already 3 of 3 with no plan and a prior Success. Entry, the marker inside the original method, and exit agreed. The game ran `TryStartNextAttack(false)`, returned false and started nothing. The complete 11-frame stacks include the observer, the MonoMod `UnitCommand.Interrupt_Patch1` wrapper, `UnitAttack.OnTick` and the patched command tick. The first observation of an empty plan predates the advance. The shortened schedule, including the crossbow result outside the reload path, accounts for the reproduced difference. Neither a global result rewrite nor an exception for early interruption is warranted.

**Proposed acceptance boundary for owner review.** Keep normal command Success and unassisted continuation as the player-path requirements. Use accelerated direct commands only to diagnose timing. Do not promote their terminal Interrupt to Success. The same symptom on the previous forced runs is consistent with this comparison. Their shorter traces cannot independently prove entry state.

## Evidence identities and settlement

- Unchanged private `gun-chemist-playtest2-c3`, version 0.0.210, producer `9e3e2a5cd01e6cfdc4be5be6fbd4c3cf60d4fbee`.
- ZIP SHA-256 `8f8a1da32b1b36dce62fc0aa91a60d6204162ad76be18c92009143f2522ca7d8`. DLL SHA-256 `b4c48821471fc2eb890981a552820caf302ae88d5620a9aae8b5357190dc8c36`.
- gp3a source `ea74411f917b28fb3e6275710c5f681be17af258`. The first comparison **failed** because its reader expected the Standard timer inside the action callback. Every row already contained the next-frame debit on the same actor and command. The revised reader accepted the preserved observations and rejected 40 mutations. The original FAIL is retained.
- gp3b source `dfaac6551a69604a9b40ab7ac0cfb97d261139dd`. The expanded comparison **passed**. [Read-GunChemistNextOrder.ps1](../../../scripts/compatibility/loader-compat/Read-GunChemistNextOrder.ps1) rejected 68 mutations, including early termination, wrong owner, missing cooldown, skipped original, changed plan, missing effect and extra debit. The two accelerated Interrupt results are the expected diagnostic contrast.

| UTC session | Observer DLL SHA-256 | Raw result SHA-256 |
| --- | --- | --- |
| gp2k · 20261216T224601Z | `c7122fb575d37ecbda1258076ed582becdf64e1aa55bb49ed44b2441397c065a` | `d66705761cf8fe8d6a5bc3f200717aef9cdaea5e9273959e46516ad9d3f23b7c` |
| gp2l · 20261216T232029Z | `78f8356ce568d6254fe80e3b7ef26ee3b43c7b1280ce0915661e464c5985c523` | `279389a13118b259938395e39a7e886db336b388c9f06228c41acfee8e414606` |
| gp3a · 20261217T003640Z | `9dffa33653fb1609d3ac31e7f994040e7f0f98b52bd9387d2a99d70e2cabe0e8` | `17f4ac486be13f6e12a682fc03c8ebf955e5874440a1879889001c84e7262c12` |
| gp3b · 20261217T004339Z | `d4d697e004ea54d0f0bd955b5de7677a04788ae579d5a95d1d52cce841a03632` | `0c8b30b496d2430b951219c12e08c5046d0a99ee280aec4acfae84e146dea877` |

The [initial](../../../scripts/compatibility/loader-compat/sessions/gun-chemist-next-order.json) and [timing](../../../scripts/compatibility/loader-compat/sessions/gun-chemist-order-pacing.json) sessions ran via `Invoke-LoaderCompatSession.ps1` on the frozen development candidate, Steam 640820, owner-0.33.0 intake and an isolated disposable fixture. Wrappers took 155.25 and 210.08 seconds. The two cached-reference `Build-LoaderCompatHarness.ps1` builds took 6.14 and 5.33 seconds. `Test-GunChemistReaders.ps1` passed 839 existing controls on each build, separate from the new evidence mutations. Focused active validation took about 6 minutes 20 seconds. Both new sessions verified installation, protected saves, registry and completed leases. No game process, lock or staging journal remained at either handback. Both windows were returned. No product rebuild, encounter or crafting replay.

Physical pointer exit, ordinary desktop click, continued attacking after the third shot, and the expanded or scrolled Reload Firearm tooltip and available cost remain for Howie. The old-slot result covers intact saves only. It does not recreate shortcuts already lost and saved by an experimental C2 build.
