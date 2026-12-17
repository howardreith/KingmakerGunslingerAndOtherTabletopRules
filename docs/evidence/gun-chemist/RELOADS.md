# Gun Chemist reload accounting · December 17, 2026

This development change supersedes the 0.0.212 rule for preparing ammunition. The limit on **firing**
an infused shot is unchanged. See the [player guide](../../GUN-CHEMIST-PLAYER-GUIDE.md).

## Reproduction and correction

The supplied diagnostic on the private release excerpt exited 1. From an inferred 11 uses, two
paid inline loads left 10 and 9. Two completed Paper reloads consumed stock from 32 to 31 to 30
without charging. Both were classified Background. At the last one neither marker was active.
The excerpt contains no command identity or gesture, so it cannot distinguish a missing cast
from a valid cast without a recognized player or automatic origin.

In the pinned 2.1.7b assembly the self-target branch of `MechanicActionBarSlotAbility.OnClick`
calls `UnitUseAbility.CreateCastCommand` at IL_0055 and runs it at IL_005a without setting
`CreatedByPlayer`. The slot now identifies its own private reload command. A shared ability,
unrelated AI, a missing cast and a preview confer no such authority. The existing claim still
checks context, actor, exact item and command lifecycle. Selected automatic reloads keep
their own binding, selection and cancellation checks.

The transaction charges on successful attachment. The first purchase opens a shared window
for Basic even if a previous round already fired. Fast plus Full can buy again without extending
that window. Discharge remains subject to the original limit and the live attack sequence.
The forecast tries purchase and discharge on a copy before consuming simulated resources.
A paid opening that has to wait in real time can retry once when the exact firing marker is
removed. Order, owner, weapon, slot, target, layer, supply and firing eligibility are rechecked.

## Frozen identities and offline checks

- Baseline `87790292d9937a584dbab31a0fc6936e13aa8972` (v0.0.212).
- Development purpose `gun-chemist-reloads-c1`, version 0.0.212, source `f4b8b78bd35b2c7e20649d155abac134c1f3954b`.
  ZIP SHA-256 `9ba2946d852ca735b31b76b2275c4226fd666915d72e4bdf4a71ad3adbb814a3`.
  DLL SHA-256 `4c012cd8c6b199fe37650e85dab3d4004f7693ce4e22e639c8043f47b820d34e`.
- Observer r4d at `ee254c2fdf5e45461b25142ff9289538ec75fad6`.
  SHA-256 `b6906a7790a881fba9af84824b2fc116c0878bc41153b0d9678baeac8264b50b`.
- Six failures among 77 Gun Chemist tests on unchanged production. The failures covered first
  purchase after a discharge, continued and retired delivery, the held-round forecast, hand
  selection and the first Basic inline load. `Invoke-KmgGate.ps1` with the focused reload and
  firearm filter compiled the corrected product and passed 230 of 3,447 registered cases in 21 s.
  `Build-Local.ps1` repeated that selection against frozen source and validated the private
  development ZIP in 321 s. This was a focused development build with pinned references.
- `Test-GunChemistPlaytestMatrix.ps1` passed 48 supply and 576 preference cases on the
  DLL extracted from that ZIP. The observer passed 889 separate compiled offline controls.
  The seven earlier replacement rows pass only as historical evidence. Strict mode rejects
  the old input for missing transaction identities.

## Guarded comparisons

The original v0.0.212 baseline fixture failed at setup before it could establish a click (127 s).
The corrected selector attempt timed out with no usable load trace (880 s). Both failures remain
on record. The subsequent observer puts away the other pistol for the loading hand and limits
each bar wait using real time.

C1 with r4d at 07:43:40 UTC (122 s) is an overall **FAIL**. The game clock stalled in the first
manual setup. Only 0.067 game seconds elapsed before the next input interrupted the unacted
command. The reversed Full pair and both Basic pairs passed. Its independent owner sequence
passed. The supplied script on log lines 4751–4790 found zero mismatches.

| C1 r4d event | Uses on both buttons | Paper left | Ordnance damage |
| --- | --- | --- | --- |
| Ordinary preload, then hit A | 11 | 23 | 0 |
| Inline, hit B | 10 | 22 | 14 Acid |
| Inline, hit C | 9 | 21 | 12 Acid |
| Automatic opening, hit C on the next command | 8 | 20 | 14 Acid |
| Bar click after combat | 7 | 19 | Live Acid layer retained |

The automatic load at frame 4603 was a selected `BlueprintAiAttack` opening. Both markers
were active. The next shot at frame 4719 followed the original order without a second click.
The manual bar load at 4819 had no AI origin or order binding and `CreatedByPlayer=false`.
The private command receipt distinguished this genuine manual preparation from Background
even while the same ability remained selected for auto-use. Combat exit did not itself issue a
reload in this observation. These are software-driven handlers. The original owner's gestures
remain unknown.

Observer r4e at `8d09f7c97b42c9cde3b85ddbf2c6974f33df4053`
(SHA-256 `1f3d227da66f82fd88b7bdcdd14ac4dd666a04c5a92e39175386f532999b6614`) allowed 15 setup frames after entering combat
before the first bar input and added a second encounter. Its 07:48:06 UTC transaction (138 s)
also retains **FAIL** for the initial Full primary-first setup. The first command did not act
before the next click even after 4.03 seconds of game time. Combat entry was a confound.
The cause of that unacted command is unresolved. The second input interrupted it without a debit.

The four-load sequence independently passed again. This time the last load had both
markers clear, matching the owner's last observation. The diagnostic on lines 4731–4771
found four successful loads and zero mismatches. The reload selection was set once by
`ActionBarSlot.OnRightClick`. The first weapon was preloaded with ordinary ammunition by
the fixture before Full was enabled.

| C1 r4e | Load frame | Uses | Paper left | Extra damage on hit |
| --- | --- | --- | --- | --- |
| Ordinary preload | 4425 | 11 | 23 | 0 |
| Inline on B | 4526 | 10 | 22 | 22 Acid |
| Inline on C | 4587 | 9 | 21 | 16 Acid |
| Automatic opening, both markers active | 4613 | 8 | 20 | 20 Acid at frame 4746 |
| Manual after combat | 4929 | 7 | 19 | 13 Acid at frame 5186 in encounter two |
| First new Basic reload, prior discharge active | 5245 | 6 | 18 | 13 Fire |
| Same-window Basic retry | 5307 | 6 | 17 | 0 |

The post-combat round retained the same item, record and absolute expiry (433033440000 ticks)
across the discovery and mode change. The two resource readouts matched. Encounter two
used the same automatic selection and a fresh enemy. No extra charge occurred on firing.

The shortened manual-only fixture uses observer r4f at `241e3b851bde9418c5f66ac36e8b9125716aae2f`
(SHA-256 `d11727606c98d8e6c73f3b27d912bc903c6817ab888f4240722f153d84500195`). It has no enemy during the pairs and
stops if either command fails to load. The four tests have separate preparation windows.
Within each pair the other gun is put away to free the loading hand and re-equipped.
No clock advance is requested between the two clicks.

**PASS** at 07:54:11 UTC (94 s). All eight commands had exact private receipts. None
had the native player flag, AI origin, pending enemy or automatic selection. The two
item instances were different in every pair. Both counters agreed at every load, each
load consumed one Paper and no first layer had its deadline renewed.

| Manual order | Full | Basic | Seconds between loads, Full / Basic |
| --- | --- | --- | --- |
| Primary then secondary | 11 → 10 → 9 | 11 → 10 → 10 | 0.067 / 0.068 |
| Secondary then primary | 11 → 10 → 9 | 11 → 10 → 10 | 0.068 / 0.066 |

The observer and wrapper results above are separate. The raw session tally is four
failures and one pass. The out-of-combat test verifies successful preparation with
both hand orders. It does not prove the cause of the earlier unacted first command
during combat entry. A targeted follow-up can observe initiative and the first command
through its own end before changing weapons. Neither failure shows a successful reload
without payment. No physical click or unattended post-combat AI cast is inferred.

Active check durations totaled about 29 min 28 s, including both setup failures and
guarded cleanup. No extension or release qualification was used.

## Scope and next playtest

All guarded sessions used Steam 640820, the owner-0.33.0 profile, the isolated disposable
fixture and the repository loader-compat wrapper. Each session retained its own raw verdict,
package and observer hashes. Installation, protected saves and registry verified after each.
All leases completed without recovery. Both DATA windows were returned. The private review
archive holds the detailed transactions. The original owner's log is excluded.

The final observer passed 889 offline reader checks. The Python reader accepted seven
synthetic projections and rejected 55 mutations, separately from native evidence. The
replacement-pilot fixture SHA-256 is `e8de1953cf96504d8cf742703840ee3e52964055305fdb46a6c81ffabf021627`.
The isolated manual fixture SHA-256 is `56b274dbcd7ea90bf1beaa001bfcb555fa6687229fcdc1ac18827638d5afdd77`.
The replacement reader SHA-256 is `7970593bb86f34bce1e549bbc836df9581e204ed195012ffb40a3617531d4c39`.

For a player check, use a Gun Chemist with Fast Ordnance, three earned attacks, a free Paper
reload and 11 uses. Start with an ordinary round, select Full and right-click Reload Firearm
once. Verify the first shot costs nothing. Watch the next two reloads take the counter to 10
and 9. Let the next automatic reload reach 8 before its shot. After combat, if the gun is
empty, press Reload Firearm once. Check for 7 and a live round. Switch to Infuse Reloads and a
different discovery. The old round should retain its original effect and the first eligible
new load should use the new choice. Do not infer a purchase from a shot alone.

The corrected two-encounter and manual observations are scoped to real time. No claim is
made for a new turn-based test, the entire seven-row series, the full paid-hand and
counter/rest campaigns, a new Lightning, stock-loss, AI recovery, expiry, rollback, zero-use
or interrupted-order campaign, or physical UI input on these bytes. Those checks retain
their original build identities. The next guarded checks are purchase-turns, replacement-series,
hand-mechanics, counter-windows and selected-automatic. No release qualification, installation,
visual approval or change to cartridge sales or manufacturing is included.
