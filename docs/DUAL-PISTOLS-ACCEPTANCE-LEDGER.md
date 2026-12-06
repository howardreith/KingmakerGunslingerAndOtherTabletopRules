# Dual pistols — acceptance ledger

Mission: [missions/DUAL-PISTOLS-MISSION.md](missions/DUAL-PISTOLS-MISSION.md). Baseline and engine map:
[DUAL-PISTOLS-SPRINT1-INVENTORY.md](DUAL-PISTOLS-SPRINT1-INVENTORY.md). Native receipts: `docs/evidence/dual-pistols/`.

Status vocabulary: **Native** (observed in the authorized disposable game copy on the named development candidate),
**Offline** (domain tests or code inspection only), **Unverified** (implemented, no native observation yet),
**Open** (not implemented or not yet passing), **Limitation** (representational limit, documented).
An offline pass never stands in for a native requirement.

Development candidates: `dual-pistols-s4a` (df43b16bb), `dual-pistols-s4b` (e4bf0bafb), `dual-pistols-s4c` (9e5c19c12).
Fixture: `KMCS_AFTER_NORMAL_012_MODONLY.zks`, UMM 0.31.1 loader profile, Kingmaker 2.1.7b. Units are synthetic
disposable fixtures unless a case says otherwise; they prove behavior, not that a build route is obtainable.

## Feature and provider behavior

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 1 | Proper Flanking 2 Quick Draw canonical; no duplicate | Native (s4b, CotW + PF2) | Mode ProviderCanonical; fallback unpublished; one "Quick Draw" in basic and combat selections; exactly PF2's 3 equipment prefixes removed. |
| 2 | Fallback loads and is selectable without providers | Native (s4b) | Mode FallbackPublished; fallback in basic and combat selections; no optional assembly needed. |
| 3 | Initialization order cannot collide | Native + Offline | Resolution runs on the first UMM update after every `LoadDictionary` postfix (PF2 loads after KMG); unverified identity is neither replaced nor credited (domain). |
| 4 | Non-firearm draw benefits; sheathing, other retrieval and shields keep costs | Offline | `quick-draw-draw-free-stow-not`; native non-firearm set switch still to observe. |
| 5 | Set/inventory cycling cannot regain dual pistols for free with Quick Draw alone | Native (s4c, both profiles) | Native charged path observed directly: without Quick Draw every set/slot change charges the move action; with the fallback or Proper Flanking 2's Quick Draw, stowing still charges (3.0) and drawing is free. |
| 6 | Save/load, respec, fallback-to-provider transition | Partial native (s4b) | Fallback holder with PF2: provider fact granted, Aldori prerequisite passes, removal clears it. Save/load across profiles and respec: Open. |
| 7 | Gun Twirling feint without Quick Draw; passive needs Quick Draw and grit | Unverified (s4c) | |
| 8 | Amateur route: selected deed, starting grit, regain/cap, intentional exchange | Unverified (s4c pools) | Level-up selection of the deed and the exchange choice: Open (needs a real level-up). |

## Combat and reload behavior

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 9 | Two preloaded pistols without feats; single shot has no TWF penalty | Native (s4a/s4b) | Full attack primary −6 / off hand −10; single attack +5. |
| 10 | Bonus TWF attacks −6/−10 or −4/−4 with iteratives | Native (−6/−10) | With the TWF feat: Open (native code is the unchanged engine rule). |
| 11 | BAB +11 counts and bonuses with TWF/ITWF/GTWF, Rapid Shot, haste | Offline | Plan filter keeps native planning (`plan-keeps-all-with-free-reloads`); native BAB 11 fixture: Open. |
| 12 | No unauthorized shots or actions | Native (s4a/s4b) | A pistol that cannot fire loses its own attacks; none transferred; nothing animates for a refused command. |
| 13 | Reload matrix costs; free loading with both hands needs legal handling | Native (hand rule s4b); Offline matrix | Both hands occupied → blocked with reason; one free hand → available (Standard). Matrix: existing `paper-reload.action-matrix`. |
| 14 | Feat route sustains the sequence; removing a piece changes behavior | Unverified (s4c automated full attack) | |
| 15 | Ordinary reloads usable; explicit reload/clear/repair selects the intended gun | Native (reload target) | Reload targets an empty pistol, main hand first, and names it; Quick Clear/Lightning Reload item-targeted (Unverified); Repair: Open. |
| 16 | Loaded/empty, broken/healthy, wrecked/healthy independence | Native (loaded/empty) | Broken/wrecked combinations: Open natively (policy covered offline). |
| 17 | Identical-blueprint pistols keep separate state | Native (s4b, two copies of the same blueprint) | Swaps and save/load: Open. |
| 18 | Enchantment/training/touch range apply to the firing gun | Native (enhancement on Duelist's Rebuttal off hand, s4a baseline) | Gun Training/touch on the off hand: Open. |
| 19 | Paper cartridges and misfires use the loaded round once | Offline (existing suites) | Dual-path native: Open. |
| 20 | Opportunities (multiple AoOs, nonprovoking exceptions) | Unverified | Reload and holster provoke for early pistols; Lightning Reload's reload does not. Native AoO fixture: Open. |
| 21 | Quick Clear and Lightning Reload select one gun; shared once-per-round | Unverified | Marker is per unit (shared). |
| 22 | Last grit blocks later handling; regain re-enables | Offline (`grit-gun-twirling-passive`) | Native: s4c holster with 0 grit. |
| 23 | Twin Shot Knockdown counts hits, not guns | Offline (existing policy counts hits per target) | Native: Open. |

## Feint, visuals and lifecycle

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 24 | Feint validates focused one-handed firearm, 30 ft, visibility, target; failed check spends grit | Partial native (s4c) | Unavailable without pistol Weapon Focus, available with it; blind target refused; failed check spent 1 grit and applied nothing. Native targeting does not refuse range (the command approaches); the execution distance check is in the next run. |
| 25 | Feint consumes no bullet, no shot; benefit limited to melee | Partial native (s4c) | Success spent 1 grit, applied the feint, loaded round unchanged, no attack roll. Strict-benefit reading needs a target that is not flat-footed at baseline (rerun with combat controls). |
| 26 | Footage of each pistol's aim, grip, discharge, audio | Open | Bolt hidden and restored natively (s4b); muzzle burst spawned at the firing pistol (5/5); first-frame close-ups pending review; animation clip choice pending. |
| 27 | Death, incapacity, movement, cancellation, equipment change, area transition | Open | |
| 28 | Existing-save load, respec, mode transitions | Open | |
| 29 | Regression: single pistol, revolver, long guns, bows/crossbows, melee/TWF | Partial | Native crossbow control unchanged (bolt visible, pool reuse restores renderers). Others: Open. |
