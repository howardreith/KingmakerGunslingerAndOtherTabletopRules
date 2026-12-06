# Dual pistols — acceptance ledger

Mission: [missions/DUAL-PISTOLS-MISSION.md](missions/DUAL-PISTOLS-MISSION.md). Baseline and engine map:
[DUAL-PISTOLS-SPRINT1-INVENTORY.md](DUAL-PISTOLS-SPRINT1-INVENTORY.md). Native receipts: `docs/evidence/dual-pistols/`.

Status vocabulary: **Native** (observed in the authorized disposable game copy on the named development candidate),
**Offline** (domain tests or code inspection only), **Unverified** (implemented, no native observation yet),
**Open** (not implemented or not yet passing), **Limitation** (representational limit, documented).
An offline pass never stands in for a native requirement.

Development candidates: `dual-pistols-s4a` (df43b16bb), `dual-pistols-s4b` (e4bf0bafb), `dual-pistols-s4c` (9e5c19c12),
`dual-pistols-s4d` (79b4f670b), `dual-pistols-s4e` (3328f262f), `dual-pistols-s4f` (ff86f9ce1),
`dual-pistols-s4g` (ef84f2469), `dual-pistols-s4h` (272f24e2d).
Fixture: `KMCS_AFTER_NORMAL_012_MODONLY.zks`, UMM 0.31.1 loader profile, Kingmaker 2.1.7b. Units are synthetic
disposable fixtures unless a case says otherwise; they prove behavior, not that a build route is obtainable.

## Feature and provider behavior

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 1 | Proper Flanking 2 Quick Draw canonical; no duplicate | Native (s4b, CotW + PF2) | Mode ProviderCanonical; fallback unpublished; one "Quick Draw" in basic and combat selections; exactly PF2's 3 equipment prefixes removed. |
| 2 | Fallback loads and is selectable without providers | Native (s4b) | Mode FallbackPublished; fallback in basic and combat selections; no optional assembly needed. |
| 3 | Initialization order cannot collide | Native + Offline | Resolution runs on the first UMM update after every `LoadDictionary` postfix (PF2 loads after KMG); unverified identity is neither replaced nor credited (domain). |
| 4 | Non-firearm draw benefits; sheathing, other retrieval and shields keep costs | Native (s4d) | With Quick Draw, drawing the native heavy crossbow (two-handed, non-firearm) by set switch is free and stowing it is charged; without Quick Draw both are charged. Shields and other retrieval: Offline (`quick-draw-draw-free-stow-not`). |
| 5 | Set/inventory cycling cannot regain dual pistols for free with Quick Draw alone | Native (s4c, both profiles) | Native charged path observed directly: without Quick Draw every set/slot change charges the move action; with the fallback or Proper Flanking 2's Quick Draw, stowing still charges (3.0) and drawing is free. |
| 6 | Save/load, respec, fallback-to-provider transition | Partial native (s4b, persistence) | Fallback holder gains Proper Flanking 2's fact and passes its Aldori prerequisite; removal clears it. Fallback Quick Draw survives save/load in a fresh process and stays effective. A save carried from a no-provider profile into a provider profile, and respec: Open (the loader session pins one mod set; the native AddFacts.PostLoad re-grant is the mechanism). |
| 7 | Gun Twirling feint without Quick Draw; passive needs Quick Draw and grit | Native (s4d) | Feint granted by Gun Twirling and usable without Quick Draw. Free holster: Gun Twirling without Quick Draw charged; with Quick Draw and grit free; at 0 grit charged. |
| 8 | Amateur route: selected deed, starting grit, regain/cap, intentional exchange | Native (route, pools) | Legitimate level-up: Fighter 1 took Amateur Gunslinger and its Quick Clear deed (grit 1, cap = Wisdom modifier); at Gunslinger level 1 the trade selection appeared and granted Extra Grit (cap +2). Pools: start 1 after rest; Extra Grit start 3 / cap +2; a second Extra Grit refused without Gunslinger levels. For a Gunslinger without Amateur the trade selection has no choice and does not block level-up. |

## Combat and reload behavior

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 9 | Two preloaded pistols without feats; single shot has no TWF penalty | Native (s4a/s4b; turn-based s4e) | Full attack primary −6 / off hand −10; single attack no TWF penalty. Turn-based (s4e): a dual full attack spends the full round (move and standard gone); with the off hand empty only one shot is planned and only the standard action is spent (move kept). |
| 10 | Bonus TWF attacks −6/−10 or −4/−4 with iteratives | Native (route) | Built Gunslinger 8 with Two-Weapon Fighting: −4/−4 (shots +9/+9 = BAB 8 + Dex 4 + Weapon Focus 1 − 4). |
| 11 | BAB +11 counts and bonuses with TWF/ITWF/GTWF, Rapid Shot, haste | Offline | Plan filter keeps native planning (`plan-keeps-all-with-free-reloads`); native BAB 11 fixture: Open. |
| 12 | No unauthorized shots or actions | Native (s4a/s4b) | A pistol that cannot fire loses its own attacks; none transferred; nothing animates for a refused command. |
| 13 | Reload matrix costs; free loading with both hands needs legal handling | Native (hand rule s4b, s4g); Offline matrix | Both hands holding pistols: Reload Firearm unavailable with the reason. Single empty pistol (s4g): other hand empty — ready; native buckler (BucklerItemPlus1) — ready; native heavy shield (WildGuardianShieldItem) — blocked with the reason; native shortsword — blocked. Cost matrix: Offline. |
| 14 | Feat route sustains the sequence; removing a piece changes behavior | Native (s4e, s4f) | The legitimate level-8 route (Weapon Focus Pistol, Dazzling Display, Gun Twirling as Gunslinger bonus feat, Quick Draw, Two-Weapon Fighting, Rapid Reload Pistol) with paper cartridges: one native full attack planned and fired primary +9, off hand +9, primary +4 (the iterative sustained by Gun Twirling + Quick Draw + free paper reload), spending one cartridge; repeated on s4f. Before the 3328f262f fix the iterative was dropped (s4d). Removing a piece: the s4d holster/grit cases cover Quick Draw and grit; a no-Rapid-Reload variant is not separately run. |
| 15 | Ordinary reloads usable; explicit reload/clear/repair selects the intended gun | Native (reload target) | Reload targets an empty pistol, main hand first, and names it; Quick Clear/Lightning Reload item-targeted (Unverified); Repair: Open. |
| 16 | Loaded/empty, broken/healthy, wrecked/healthy independence | Native (s4f) | Broken primary + sound off hand: both fire, each spends only its own round, conditions unchanged; the Broken pistol now shoots at −2 (−3 vs −1 sound; off hand −5), from 6d6a1cf52. The −2 on damage is offline only (natively unmeasured). Wrecked primary + sound off hand: only the off hand is planned and fires, as a single attack without two-weapon penalty (+5); the Wrecked pistol is untouched. Misfire (natural 1) on the primary: it misses and becomes Broken; the off hand still fires (−5) and keeps its own round accounting. |
| 17 | Identical-blueprint pistols keep separate state | Native (persistence) | Two copies of the same blueprint keep paper-loaded vs Broken-empty states through save and a fresh-process load. |
| 18 | Enchantment/training/touch range apply to the firing gun | Native (enhancement on Duelist's Rebuttal off hand, s4a baseline) | Gun Training/touch on the off hand: Open. |
| 19 | Paper cartridges and misfires use the loaded round once | Offline (existing suites) | Dual-path native: Open. |
| 20 | Opportunities (multiple AoOs, nonprovoking exceptions) | Native (s4f, s4g, s4h) | Against an adjacent native-shortsword foe: an ordinary reload provokes one attack of opportunity; a Quick Draw draw provokes none (with or without Combat Reflexes). Gun Twirling holster + reload: a one-opportunity foe takes one, a Combat Reflexes foe takes two. Weapon-set switch stowing two pistols (s4h, after a233ed0f6): one from a one-opportunity foe, two from a Combat Reflexes foe (the hands view had not yet entered combat, which no longer matters). |
| 21 | Quick Clear and Lightning Reload select one gun; shared once-per-round | Unverified | Marker is per unit (shared). |
| 22 | Last grit blocks later handling; regain re-enables | Native (s4d) | At 0 grit Gun Twirling's free holster is gone (stow charged); loaded pistols still fire. |
| 23 | Twin Shot Knockdown counts hits, not guns | Offline (existing policy counts hits per target) | Native: Open. |

## Feint, visuals and lifecycle

| # | Case | Status | Evidence / remaining |
|---|---|---|---|
| 24 | Feint validates focused one-handed firearm, 30 ft, visibility, target; failed check spends grit | Native (s4d) | Unavailable without pistol Weapon Focus, available with it; blind target refused; a target at 36 ft is not feinted; a failed check spends 1 grit and applies nothing. |
| 25 | Feint consumes no bullet, no shot; benefit limited to melee | Native (s4d) | Success spends 1 grit, applies the feint, fires nothing, keeps the loaded round. Target in combat and aware (control ally melee not flat-footed): the performer's pistol shot is not flat-footed and keeps the feint; another attacker gets nothing; the performer's melee is flat-footed and consumes it; the next melee is not. |
| 26 | Footage of each pistol's aim, grip, discharge, audio | Partial native (s4d footage) | Four clips (30 fps game time): dual full attack close-up and at the gameplay camera, single pistol, native light crossbow. Two held pistols use the Fencing clips (each hand extends toward the target and its own muzzle bursts); the bolt is hidden; one firing sound posted per shot. Owner visual and audio review pending; small/large rigs not yet covered; the fire burst leaves floor embers ~3 s. |
| 27 | Death, incapacity, movement, cancellation, equipment change, area transition | Partial native (s4f, s4g) | Target killed (lethal damage) after the first shot (s4g): the off-hand shot is not made, its pistol keeps its round, the command ends Interrupt. Off-hand pistol removed after the first shot: no off-hand attack, no transfer, the removed pistol keeps its round and stays owned. Stunned actor: no shot starts, no round spent. A native InterruptAll during the first shot's animation is ignored by the engine (an attack command is not interruptible mid-animation and no later interrupt is queued), so both shots still fire once each with no extra shot; cancellation was not exercised beyond that native rule. Movement and area transition: Open. |
| 28 | Existing-save load, respec, mode transitions | Partial native (persistence) | Per-item state and live feat ownership survive save/load. Respec and turn-based/real-time transitions: Open. |
| 29 | Regression: single pistol, revolver, long guns, bows/crossbows, melee/TWF | Native (s4f) | Single pistol (empty off hand): one attack at +5 with no two-weapon penalty, one-handed piercing style (not Fencing), firearm projectile hidden and recorded. Musket: one attack +5, Crossbow style. Native light crossbow: one attack +5, native bolt projectile. Melee two native shortswords: native −4/−8 (−3/−7 at +1 base), untouched by the pistol filter. Revolver: not run natively. |

## Owner decisions and behavior changes for review

These are implementation calls the mission did not settle, or changes that reach players who do not use two pistols.
None is a balance number; each is reversible without a save migration.

- **Free hand for every one-handed firearm reload (mission "Reload speed and hand availability").** The stored
  `RequiresFreeHand` flag is now enforced for all firearms that set it, not only with two pistols. A single-pistol
  character holding a heavy or light shield, or a melee weapon, in the other hand can no longer reload until that hand
  is freed. Existing saves load unchanged; the reload simply reports the blocked hand.
- **A buckler hand counts as free for loading.** Chosen from the buckler's tabletop allowance to use that hand for a
  ranged weapon; the mission names no buckler rule. Owner to confirm or remove.
- **Broken early pistols take −2 on attack and damage** (core broken condition). Applied to the early-pistol family
  only; the musket and other families keep their previous Broken behavior (misfire +4 only) pending an owner call on
  extending it.
- **Holster provocation scope.** Stowing an early pistol in combat provokes (free or charged); stowing other weapons
  keeps the native rule (no provocation). The mission states sheathing provokes; extending that to every weapon would
  change all melee play and is left to the owner.
- **Projectile presentation (NEW-09).** The firearm bolt is hidden in flight and a small muzzle burst plays at the
  firing pistol. This is the mission's working default; the presentation decision remains the owner's.
- **Icons.** Amateur Gunslinger, Extra Grit, Gun Twirling and the fallback Quick Draw use interim donor icons; owner art
  pending.

