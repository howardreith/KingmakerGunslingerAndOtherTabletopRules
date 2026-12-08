# Dual pistols — Sprint 1 inventory, engine map and baseline

Mission: [docs/missions/DUAL-PISTOLS-MISSION.md](missions/DUAL-PISTOLS-MISSION.md).
Base: `origin/master` `92f3e0180050f8d7b08a844adff6865056444ff1` (v0.0.204), branch `codex/dual-pistols`.
Engine references: decompiled Kingmaker 2.1.7b `Assembly-CSharp` (lab-private copy), installed Proper Flanking 2
1.2.3-2.1 (`ProperFlanking20.dll` SHA-256 `b12baf53…8a2666`) and Call of the Wild 1.14.4c-2.1 (`balance_fixes: true`).
Native observations: [docs/evidence/dual-pistols/s1-native-baseline.json](evidence/dual-pistols/s1-native-baseline.json).
This document is the Sprint 1 exit record. Later sprints update the acceptance ledger, not this baseline.

## 1. Native baseline (first native test)

Harness: `dualPistolProjectileBaseline` (session `dual-pistols-projectile-baseline`), on the verified historical
v0.0.203 release package. Its product source is identical to v0.0.204. A level-1 Gunslinger (Dex 18, BAB 1) holds the mundane early pistol in the
primary hand and Duelist's Rebuttal (+2) in the off hand, both loaded through the product state service. It makes one
native full attack and one native single attack through `UnitAttack` at the fixture's ordinary gameplay camera
(rotation 43°/225°, FOV 22). The session verdict is FAIL only because 2 of 37 requested screenshots were not written; the
structured observations are complete.

| Observation | Result |
|---|---|
| Native full attack with two loaded pistols | Primary shot (attack 0) then off-hand shot (attack 1). Each pistol spent exactly its own round (1→0, 1→0). |
| Penalties | Single attack +5 (no TWF penalty). Full attack: primary −1 (+5−6), off hand −3 (+5−10+2 enhancement). Pistols report `IsLight=false`, so native rules give −6/−10 and with TWF −4/−4. |
| Projectile origin | **Both hands launch from `Locator_PalmFX_Left`.** It is 1.83 m from the primary pistol's muzzle and 0.28 m from the off-hand pistol's. A right-hand shot visibly leaves from the left hand. |
| Projectile visibility | The inherited crossbow bolt (`Arrow`, `Trail`) is enabled and active for frames 0–6 of both flights. |
| Native light-crossbow control | Same `Locator_PalmFX_Left` origin; visible bolt. |
| Animation | `PiercingOneHanded`: the primary arm rises overhead and thrusts. Close up (style survey, front view) the clip ends in a forward lunge with the arm toward the target. The primary and off-hand swings look alike at this scale; which arm moves for the off-hand shot is not yet resolved. |
| Product behavior | The harness constructs `UnitAttack` directly. The product's attack factory prefix (`EmptyFirearmAttackCommandPatch`) refuses two marked firearms, so a player's ordinary attack order with two pistols is refused today (code reading; native reproduction of that refusal is pending). |

Stills: [launch frames](../evidence/dual-pistols/s1-baseline-launch-frames.png),
[swing sequence](../evidence/dual-pistols/s1-baseline-full-attack-swing.png),
[native crossbow control](../evidence/dual-pistols/s1-native-crossbow-control.png).
Reproduction label: a synthetic disposable fixture, not the original reporter's build.

### Why suppression never worked

`FirearmProjectileVisualPatch` is a postfix on `Projectile.BeforeLaunch` that returns when `View == null`.
`ProjectileController.CreateView` calls `BeforeLaunch()` and only then assigns `View = GameObjectsPool.Claim(...)`, so
the postfix always sees a null view (`ProjectileController.cs` CreateView, decompiled 2.1.7b). The view is a pooled
instance of the native light-crossbow bolt prefab. Any renderer change must be undone when the pool reclaims it
(`ProjectileController.Tick` → `GameObjectsPool.Release`), or it would leak into native crossbow shots.

### Visual style survey (development-only)

Harness `dualPistolStyleSurvey` replays the same full attack with a harness-local `GetAnimationStyle` override on the
two pistol instances. It is not product code. Every candidate (`PiercingOneHanded`, `Fencing`, `Dagger`,
`ThrownStraight`, `ThrownArc`, `Sling`, `Crossbow`) has both main-hand and off-hand clips: the player log holds no
"No animation for weapon style" error. `Fencing` and `ThrownStraight` end with the arm extended toward the target;
`ThrownStraight` and `ThrownArc` wind up overhead first. Survey limits: the fixture's party AI walked into several
captures, the profile lane was occluded by a pillar, and the lane moved between runs. The survey identifies candidates;
it does not choose one. Stills: [PiercingOneHanded](../evidence/dual-pistols/s1-survey-front-piercing-one-handed.png),
[Fencing](../evidence/dual-pistols/s1-survey-front-fencing.png).

## 2. Engine map (2.1.7b)

| Area | Native behavior | Consequence |
|---|---|---|
| Attack count | `RuleCalculateAttacksCount`: primary gets 1 + iteratives (BAB/5); secondary gets 1 when both hands hold weapons. Improved/Greater TWF (`TwoWeaponFightingAttacks`, rank > 2/3) add secondary attacks at −5/−10. No melee/ranged test. | Genuine native off-hand pistol attacks exist; do not manufacture extra shots. |
| Extra attacks | Haste (`BuffExtraAttack`) is max'd, once, primary. Rapid Shot (`BuffExtraAttackWeaponSpecific`) requires a ranged primary and adds to the primary. Manyshot is bow-only (`RuleAttackWithWeapon`). | Already matches the contract (one extra attack overall). |
| Schedule | `UnitAttack` alternates primary/secondary; each hand's sequence is main attacks at 0 then −5/−10/−15. | Each scheduled attack keeps its hand and item (`PlannedAttack`). |
| TWF penalty | `TwoWeaponFightingAttackPenalty`: −4/−8, TWF rank −2/−2, an extra −2 when the off-hand weapon is not light; skipped when the reason is a non-full `RuleAttackWithWeapon` (single attack, AoO). | A full attack always applies TWF penalties when both hands hold weapons, even if no off-hand attack will be made. |
| Set switch / in-combat hand equip | `UnitViewHandsEquipment.HandleEquipmentSetChanged`/`HandleEquipmentSlotUpdated` → `AnimateEquipmentChangeInCombat`: a move action if unused, otherwise the standard action, in both modes (`TurnController.ApplyUnitChangeActiveEquipmentSet`). Out of combat or into inactive sets: free. Nothing provokes. | Native "swap" = one move action covering stow and draw. |
| Projectile | `RuleAttackWithWeapon.LaunchProjectiles` → `ProjectileController.Launch`; `CreateView` origin is the blueprint `SourceBone` searched over the whole unit view. No hand or weapon model is consulted. | Hand-specific origin needs a launch-position or view-level adapter. |
| AoO | Ranged attacks provoke after the roll (`UnitCombatEngagementController`, unless Point-Blank Master); provokers are collected once per tick. `GetThreatHand` returns melee weapons only. | Dual pistols threaten nothing. Reload/holster provocation needs explicit integration. |
| Animation | `AttackHandInfo.GetAnimationType` picks MainHand/OffHandAttack by slot; the clip comes from the weapon's `GetAnimationStyle()`. | Style can be chosen per item instance. |
| Feint | None in native code. | Gun Twirling's feint needs its own implementation; CotW's is optional. |

## 3. Feature inventory

| Feature | Owner / identity | Status in this mod | Treatment |
|---|---|---|---|
| Firearm proficiency | KMG | Existing | Reuse. |
| Weapon Focus | Native `1e1f627d…` (parametrized by `WeaponCategory`); KMG adds firearm parameters (Pistol `8b39bd79…`) through `NativeFirearmFeatIntegration`. | Existing | Reuse KMG Pistol focus. Pistols' native `Category` is `LightCrossbow` (observed), so native Light Crossbow focus may also apply. This is pre-existing; record it and check it. |
| Dazzling Display | Native `bcbd674e…`, ability `5f3126d4…`: full-round, 30 ft, Demoralize each enemy, `NeedEquipWeapons`; no melee test natively. CotW adds a category-based focus check. | Existing (native) | Verify with a pistol; adapt the CotW check to firearm focus if it refuses. |
| Rapid Reload | KMG selection `85103137…` (Pistol `070f4f07…`) | Existing | Reuse; match the reloaded item's kind. |
| TWF / Improved / Greater | Native `ac8aaf29…` / `9af88f3e…` / `c126adbd…`; Ranger style grants; CotW balance changes. | Existing (native) | Reuse unchanged. |
| Point-Blank, Precise, Rapid Shot, Deadly Aim, Manyshot | Native | Existing | Integration checks only. |
| Quick Draw | Proper Flanking 2 `ca0ac042…` (BAB 1; basic, combat and Fighter selections; set switching free in both modes, no weapon restriction). Absent elsewhere. | Missing | Provider adapter plus our own stable fallback (Sprint 2). |
| Gun Twirling | — | Missing | New grit feat (Sprint 3). |
| Amateur Gunslinger, Extra Grit | — | Missing | New (Sprint 3). |
| Grit | KMG resource `9876b3e7…` (base 1 + Wisdom), refill on rest. | Existing | Reuse; no parallel pool. |
| Quick Clear, Lightning Reload, Twin Shot Knockdown | KMG deeds `5c3ca8be…`, `7e6a1185…`, `cd4b145b…` | Existing (single-firearm resolver) | Make item-targeted (Sprint 4). |
| Early pistol family | `KMG.Firearms.EarlyPistolWeaponType` `1b1eede8…` with one `FirearmDefinitionComponent` (Early, Pistol). Members: mundane pistol, Pistol +1…+5, Reliable Pistol +1…+5, Duelist's Rebuttal, The Last Word, Dead Reckoning. | Existing | Membership is "weapon type carries the Early/Pistol definition". Revolver and long guns are excluded. |

Gunslinger bonus feats use the native Fighter combat-feat selection `41c84866…` directly; there is no separate
grit-feat selection. Proper Flanking 2 creates Quick Draw inside its `LoadDictionary` postfix, which (by load order)
runs after this mod's, so provider resolution must happen after all `LoadDictionary` postfixes. The existing pattern is
the late-bound coordinators that reconcile on the first UMM `OnUpdate`.

## 4. Product single-firearm assumptions

`ExactEquippedFirearmResolver` rejects two marked firearms. Its callers and their ambiguity behavior:

- the attack factory prefix (refuses the order);
- the full-attack reload patch (fails open);
- the attack-order ledger (one weapon per order; controller fallback bypasses the factory prefix);
- reload, Lightning Reload, Quick Clear and repair (unavailable);
- every shot deed (unavailable).

Paths keyed by the firing item already exist: discharge, misfire, touch AC, Gun Training, grit recovery and Twin Shot.
Per-item state lives in an enchantment token on the item, so two identical pistols need no save schema change.
`ReloadProfile.RequiresFreeHand` is stored but never read, and reload never provokes.

## 5. Rules-to-engine mappings and design decisions

- **Hand of an attack.** Use `UnitAttack.PlannedAttack` / `RuleAttackWithWeapon.Weapon` and its slot. Never re-resolve
  "the equipped firearm" while an attack is in flight.
- **TWF claim.** A full attack claims the off-hand attack only when the off-hand pistol can actually fire it: loaded,
  or with a legal free reload available at that point. Otherwise its scheduled off-hand attacks are dropped. The
  command's TWF penalty is then not applied, because tabletop penalties come from claiming the extra attack, not from
  holding the gun. The same rule applies to a primary pistol that cannot fire while the off hand can.
- **Draw/stow/swap.** Map tabletop draw and sheathe onto native set/slot changes. A change that only puts a weapon into
  an empty hand is a draw. A change that removes a weapon (or shield) from a hand is a stow. Natively one move action
  covers both. With Quick Draw, a draw-only change is free and a stow keeps the native cost. Gun Twirling's passive
  makes stowing a one-handed firearm free while the character has Quick Draw and at least 1 grit. This narrows Proper
  Flanking 2's free set switching (which also waives stowing) as the mission requires.
- **Reload hand.** An ordinary reload needs a hand that is free or freed. Two held pistols block manual loading. The
  automated full-attack route may holster (free only via Gun Twirling), reload, then draw (free only via Quick Draw).
  Reload and holster provoke; drawing does not; Lightning Reload keeps its nonprovoking exception.
- **Projectile presentation (working default, mission §"Working visual default").** No newer owner decision exists
  (NEW-09 remains pending; S6 closeout). Suppress the inherited bolt's renderers and trail after the view is claimed and
  restore them when the pool reclaims it. Bind discharge cues (muzzle effect, sound emitter) to the firing pistol's
  muzzle. Keep the mechanical projectile and its hit/miss and impact events, and record its true engine origin.
- **Feint (Gun Twirling).** Strict interpretation: a successful feint denies the target's Dexterity bonus against the
  performer's next melee attack before the end of the performer's next turn. Firearm use alone does not extend it to
  ranged attacks; separately owned feats such as Ranged Feint or Greater Feint keep their own effects. Bluff maps to
  the native Persuasion skill (the mapping CotW also uses). The defense maps to 10 + BAB + Wisdom modifier, or 10 +
  Perception if higher (Sense Motive's native counterpart). This is subject to the CotW audit in Sprint 3.

## 6. Open questions and blockers (retained)

- Visual: the off-hand animation arm and a forward-aim clip choice need the improved style survey (party AI off,
  camera on the actor, side view). Custom animation clips are not planned unless native clips cannot give a coherent
  aim.
- Native Light Crossbow Weapon Focus leaking onto pistols through `Category=LightCrossbow` is pre-existing. It is
  checked, not silently changed.
- Gun Twirling in the Gunslinger bonus-feat route: the Gunslinger uses the Fighter combat selection, which must not
  admit a grit feat for Fighters. The planned treatment is a selection-scoped prerequisite. It needs native
  verification of the selection context available to prerequisites.
