# Gun Chemist · PR #288 worksheet

The [c16 review](PR288.md) identifies the product and final observer. The full CSV in the local review packet preserves the original setup, expected result and historical status for each row. Native checks remain open on c16. No screenshot confers visual approval.

| Reference | Direct source in the private packet |
| --- | --- |
| T | `pre_roll.log` and the package test run, registered `gun-chemist.` test names |
| B | `baseline.log` against the c15 DLL |
| R | `reader-final.txt` and the [compiled reader controls](../../../scripts/compatibility/loader-compat/Test-GunChemistReaders.ps1) |
| L | `labels.txt` on the exact c16 DLL |
| Q | `c16-package-review.json` |
| I | `historical-c15/evidence/190912-01-icons.json` |
| U | `historical-c15/evidence/191051-01-presentation.json#/presentation` |
| F | `historical-c15/evidence/191310-01-fast-ordnance.json#/fullAttacks` |
| D | `historical-c15/evidence/191721-01-dragons-breath-turn-based.json` |
| P | `historical-c15/evidence/192042-01-player-follow-ups.json` |
| C | P under `/fullAttacks/playerOrders` |

Other named files are in the historical evidence, guide and capture folders. [GC08](FOLLOW-UP.md) documents the prior curse-choice control.

| ID | c16 status | Evidence | Observation and remaining check |
| --- | --- | --- | --- |
| UI01 | Native open | U/archetype/archetypeRows + R ValidClassOrder | Toxicant, GC, then the first combination in the retained level-up screen. Mindchemist absent. Need exact provider settings, creation and respec. |
| UI02 | Native open | T archetype-order, publication-rollback + R ValidClassOrder | Order and rollback controls passed offline. Check the late list in module-off, re-enabled and no-provider sessions. |
| UI03 | Native open | U/actionBar/infuseTooltipTexts + L + T conversion-identities | Label and text controls only. Need actual loaded and future supply pairs on each action, both hands, level 1 and Fast text fit. |
| AT01 | Native open | C/chemist-basic + C/chemist-paidMiss + R ValidClick | c15 L5 Int +3, no Paper and 19 Flare. Each Basic order recorded one single shot. Recheck actual cursor, binding and cooldown. |
| AT02 | Native open | C/chemist-paperMiss + C/chemist-paidMiss + R ValidClick | c15 Paper recorded live miss then ordinary hit, one Paper and no use. Basic recorded only the miss. Missing command linkage and new UI readback. |
| AT03 | Native open | C/gunslinger-basic + C/gunslinger-paper + T pr288-orders | Both classes recorded one Basic and two Paper shots. Recheck with legal alternative, no alternative and restored stock per actor. |
| AT04 | Native open | T pr288-orders, cartridge-no-fallback + grid-c15.txt | Prior 48-case matrix retained. Recheck real Move opener with Standard available or spent and supply changes. |
| AT05 | Native open | F/withoutFastOrdnance + C/chemist-paperMiss + T pr288-hands | Two distinct recorded c15 live then ordinary receipts. No extra use. Verify kept hands, penalties and actual roll linkage on c16. |
| AT06 | Native open | F/chain + F/afterInterruptedNoRearm + T fast-ordnance-chain-continues | Two live receipts and one additional use in each old case. Verify same-target order, Flare, prepaid pair and last use. |
| AT07 | Native open | C/chemist-autoOff + T pr288-orders | One c15 standard shot, two Paper and five uses remained. Recheck alternate auto-use, mixed slot and cursor. |
| AT08 | Native open | T pr288-hands, cartridge-dragons-breath-reload + L | Check consumed Lightning, two hands, loaded cone versus selected Paper and the reverse in both modes. |
| AT09 | Native open | T pr288-opening, pr288-hands, pr288-orders | Both hand orders, one spare and interrupted ledger covered offline. Need actual penalty, cancellation, ordinary opener and mixed AI executions. |
| AT10 | Native open | C/chemist-paperMiss + T pr288-orders | Desktop handled input only. Need current AI, controller and turn-based orders plus post-break authorization. |
| AT11 | Native open | T sequence-boundary, pr288-opening, pr288-orders | Replacement, loss, suppression and cached-order invalidation controls. Verify Haste, Rapid Shot, limbs and mid-order changes natively. |
| OR01 | Native open | U/actionBar/poolCountdown + preview-readback.json | Both c15 counters showed 4 to 0 on L8 primed to four. Need genuine L1 Int +3, bottom and side bars, existing saves. |
| OR02 | Native open | U/actionBar/nextAvailableWithNoUses + T pr288-opening | Modes disabled at zero on c15, paid round present. Recheck last use, final paid discharge and ordinary continuation. |
| OR03 | Native open | T clear-misfire-decisions, uses-floor | Verify last-use Clear Misfire, load preservation, actual counter and rest. |
| OR04 | Native open | T attachment-failure-rollback, attachment-refused-spends-nothing, cartridge-rollback | Transaction failures covered offline. Observe actual modes through failure, retry and cancellation. |
| OR05 | Native open | U/actionBar/exclusiveOnScreen + T infusion-modes-exclusive | c15 mutual exclusion seen. Verify reverse switch and sustained mode across turns on c16. |
| OR06 | Native open | F/ordinaryFirst + T infuse-full-attack, pr288-hands | Ordinary then live recorded on enhanced c15 case. Check both preferences with fresh ordinary and prepaid openers. |
| OR07 | Native open | T pr288-opening, reload-intent + B F30 | Automatic versus deliberate purchase covered offline. Verify background, cancelled queue and no trailing refill. |
| OR08 | Native open | F/afterPriorShot + T pr288-opening, withheld-keeps-layer | Prior c15 paid refusal spent nothing. Recheck spent-allowance empty opener in new command, both preferences and hands. |
| OR09 | Native open | F/interruptedBeforeReload + F/afterInterruptedNoRearm + T sequence-boundary | c15 interruption spent no extra stock or use. Verify target loss, deferred reaction and recovery with new order. |
| OR10 | Native open | T creator-respec-invalidates, starter-first-qualifying-transition + U/actionBar/paletteSlots | Verify fresh-process legacy and new bar hydration, level and stat changes, retrain, party switch and migration. |
| OR11 | Native open | T fractional-deadline, expiry-drops-layer, reverse-order-transfer + L | Verify deadline, persistence, transfer and expired layered tooltip in native UI. |
| DI01 | Native open | U/discoveries/rows + R ValidDiscoveryOffers, ValidBonusPair | 23 historical L2 rows including disabled entries. Need complete selection IDs, eligibility, ordinary control, favored leaves and Grand. |
| DI02 | Native open | 191310-01-fast-ordnance.json#/endedBecause + P/fullAttacks/cue-1 | Old lookup failed. Narrower c15 observation has one ring, 23 direct and adjacent 8 or 4. Need bound event and burning comparison. |
| DI03 | Native open | T precise-bomb-and-swarms, conversion-records | Test allies, non-enemies, enemies, both cones and transfer natively. |
| DI04 | Native open | T conversion-catalog, conversion-branches, conversion-holy, conversion-records + FOLLOW-UP.md GC08 065332 | Earlier Feeble Body persisted correctly after switching to Weakness. Check all four choices, delayed effects, attribution and immunities. |
| DI05 | Native open | T single-roll-targeted-dispel, conversion-identities + L | Need actual direct dispel and both cone warnings with and without mixed riders. |
| DI06 | Native open | U/discoveries/rows + R ValidDiscoveryOffers | Visible selection does not establish effects. Verify fourteen unrelated options and provider additions. |
| FX01 | Native open | D/turns/fire3 + captures/191721-dragons-breath-turn-based/gun-chemist-ui-dragon-3-fan.png | One historical fan. Need centered, undimmed opposing Scatter and Dragon views, normal zoom and empty cast. |
| FX02 | Native open | D/turns/refused, fire1, fire2, fire3 + readers.txt | Reader correction preserved. Refusal and misfires had no fan. Successful cone gave 18 per witness. Need current mixed and all-save outcomes. |
| FX03 | Native open | F/cue-ordinary, cue-0, cue-2, cue-3, cue-4 + P/fullAttacks/cue-1 + R ValidContact | Old counters and last strings support sampled kinds. No per-roll binding. Recheck all positive effects and actual visuals. |
| FX04 | Native open | C/chemist-paperMiss + D/turns/fire1 + T outcome-cues + R ValidContact | No impacts on old missed shots. New miss and immunity controls need native data, plus expiry, swarm, Dead Shot and rendering faults. |
| FX05 | Native open | F/cue-2/activeAfter + P/fullAttacks/cue-1/activeAfter + R ValidContact | Old sampled Active ended at zero. Verify pause, area transition, time changes, repeated effects and failure cleanup. |
| AR01 | Offline | I/installed + Q iconHashes | Prior supplied artwork kept. Package audit checks the bytes of all 14 exports. Technical only. |
| AR02 | Native open | I/consumers + I/gunslingerRecipes | c14 failure retained. c15 had 21 sprites and regular craft actions. Need old saved bar and new character. |
| AR03 | Owner review | U/actionBar/recipeOnBar + guide/production-gun-chemist-playtest.png + Captures.html | Owner review of item versus recipe on dark and bright terrain, selected and old saved bars. |
| AR04 | Native open | T cartridge-craft-costs-refusals, cartridge-no-fallback + I/gunslingerRecipes | Both special supplies remain player-manufactured only. Recheck rest, shared allowance and sale exclusion. |
| VR01 | Offline | Q packageSha256, dllMvid + R + B + T | Focused development only. Five historical sessions preserved. No new guarded game run or release qualification. |
