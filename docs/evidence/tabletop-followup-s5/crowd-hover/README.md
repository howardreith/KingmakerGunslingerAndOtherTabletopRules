# Tabletop follow-up Sprint 5, PR4 (VIS-10): crowd hover and targeting beside Huge demons

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis10-crowd-hover`.

## Question

Does a Huge Nalfeshnee or Glabrezu standing beside or in front of a smaller creature
take the hover or a legal targeting action that belongs to the smaller creature? If it
does, that is a targeting defect, and the hover would be changed. If the smaller
creature is only hidden from view, the occlusion is recorded and the hover is left alone.

## Fixture (held constant)

- Outdoor Default fixture with a grouped quiet anchor and no pause on engagement.
- The smaller creature is a Medium private hostile, fixed 6 m in front of the caster.
- The native party camera is settled on the hostile and held for every placement:
  position (44.69, 20.50, 47.90), rotation (43.0°, 225°), FOV 22, 1920×1080. It was
  snapshotted at intake and restored afterwards.
- Each demon is cast through its published spell (caster level 20) and placed relative to
  the camera, facing it:
  - **beside:** 2.6 m to the side;
  - **front-near:** 0.9 m to the side, 1.8 m toward the camera;
  - **front:** 2.4 m toward the camera;
  - **behind:** 0.4 m to the side, 2.2 m away from the camera.
- **Input positions:** a 7 × 7 grid over each unit's screen box, 98 points per placement,
  plus a 49-point hostile-alone baseline. Points outside the viewport are skipped and
  counted (7 above the frame in the Glabrezu-behind placement, at screen y ≈ 1098 of 1080
  in Unity's bottom-origin coordinates); 826 points were read.
- **At each point:**
  - **Bodies on the ray:** every probe body the ray passes through, nearest first, using
    baked copies of the two units' skinned bodies on an isolated layer. This orders the
    two bodies only: scenery, transparency and particles are not on that layer, so the
    first body is the nearer of the two, not proof of what the frame draws. A hostile
    later on the same ray is the hostile proven behind the demon's body. The stills also
    show the game's outline of the hostile through the demon, a visible cue these rays
    do not model.
  - **Hover:** the engine's own `PointerController.SelectClickObject` in the native
    Default pointer mode.
  - **Targeting:** the same call with Magic Missile selected (Ability mode), plus
    `AbilityData.CanTarget` on the unit it resolves (spell legality).
  - **Selections:** the phase records every selection object it installs and releases
    only those, by identity. A selection it did not install, even of the same spell from
    the same caster, is never dropped: a survey start refuses instead.
  - **Cursor colliders:** every native collider the cursor ray hits, by unit, marked core
    or soft (`SecondarySelection`).

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `0e3f43c01b42b5255a1444dce6618dd6847eba13` |
| Session | `20261205T102726Z-umm-0.31.1-s5-hover-1`, verdict **PASS**, 123.3 s |
| Package / DLL | `3b90425d…73dc86a3ca` / `7386276b…b0409207ac` (development 0.0.201, MVID `a7c3f05f-…`) |
| Summons | each demon is the one unit of the fixture caster's own cast, by its native summoner record; its appearance was gone within 0.25 s of the buff's own end time (timing consistent with expiry), its material dissolve value settled on a drawn body, and it was drawn again at every placement after the wait (both demons fully drawn) |
| Admission | native Default, no narrative overlay, no desktop modal and no selection except the phase's own, checked before the hostile-alone baseline, before each cast, before each placement and again after its wait, before the survey |
| Restoration | read back: no ability selected (only a selection object the phase installed is ever released); pointer mode and party camera (target, position, rotation, local map area, camera local pose) at their intake values; Magic Missile grant removed; hostile and caster home; **zero owned summons surviving**; the summon ledger retired both demons (by their summoner records) and holds (nothing attributable to the caster survives, nothing ambiguous, another summoner's units untouched); every probe collider and mesh destroyed; all in the world the phase started in (cleanup, each cast's own included, touches nothing otherwise); the demons are not registered in the shared fixture's teardown list. Transaction, registry, owner saves and owner install verified unchanged. Build 296 s, whole child 7 min 46 s. |
| Survey | `crowd-hover-survey.json` (full per-point record) |

**Selection refusal control (`s5-crowd-hover-foreign-selection-survives`, PASS):** a
different `AbilityData` of the same caster's Magic Missile, not installed by the phase,
is selected. The phase's release routine leaves it (not released), a survey start
refuses, and it is still the selection afterwards. The control then removes its own
selection.

Earlier rounds, each corrected before this one:

| Round | Source | What happened |
|---|---|---|
| 1 | `b01d74106` | Did not run: the outdoor phase had to join the grouped setup. |
| 2 | `13575e671` | `DropAbility` left the pointer in Ability mode, so plain-hover queries resolved nothing. |
| 3 | `bab27bc84` | Counted a hostile as hidden wherever the demon covered its screen box. The independent review showed that was bounding-box overlap, not occlusion, and that the cause of the pass-through was unrecorded. |
| 5 | `fe5dc9847` | PASS with proven occlusion and collider hits. The second review then required: own-cast strays only; per-survey selection refusal; a loss counted unless both modes resolve the hostile legally; viewport-only points; the camera map area; probe mesh ownership; a grant readback. |
| 8 | `8052812b5` | PASS with those. The owner's correction then required exact-selection release with a refusal control, summon attribution by summoner and zero surviving owned summons. |
| 10 | `1aeb39985` | Not run: refused before launch because a shared harness file changed in the worktree during the round (a harness-side error). |
| 11 | `87786a460` | PASS. Before it, the third independent review required: the summon claimed only by its summoner record; every placement to see its demon; losses attributed to the demon only when a mode resolved it; the camera's local pose. |
| 13 | `b3c3fba04` | PASS. Before it, the fourth independent review required: full admission (desktop modal, foreign selection) rechecked after each placement wait; world identity before cleanup; retirement only through the ledger; a census without advancing the creation queue; isolated cast cleanup; demons fully drawn before surveys; the demon-only denominator and the cursor wording corrected. |
| 14 | `1f604a3b9` | PASS. Before it, a confirmation review required: each cast's own cleanup inside the world guard; the demons kept out of the shared fixture teardown; admission before the baseline; the demon drawn at every placement; the appearance checked against the buff's own end time. |
| 15 | `0e3f43c01` | This run, for the final shared harness (the control's brain restore inside the world guard). |

## Results: cursor resolution and spell legality (all eight placements)

| Placement | visible hostile points | lost to the demon | lost elsewhere / spell refused | hostile's body behind the demon's | resolved to the hostile through the demon |
|---|---|---|---|---|---|
| Nalfeshnee beside / front-near / front / behind | 6 / 1 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 0 | 0 / 5 / 6 / 0 | 0 / 5 / 6 / 0 |
| Glabrezu beside / front-near / front / behind | 6 / 1 / 0 / 6 | 0 / 0 / 0 / 0 | 0 / 0 | 0 / 5 / 6 / 0 | 0 / 5 / 6 / 0 |

- **Baseline:** with the hostile alone, the cursor at all 6 points on its visible body
  resolves it in both modes, and Magic Missile is legal on it.
- **Cursor resolution beside a demon:** at all 26 points where the hostile's body is
  visible beside a demon, the plain hover and Magic Missile both resolve the hostile, and
  the spell is legal. A point would count as lost if either mode resolved the demon (lost
  to the demon), resolved something else or nothing (lost elsewhere), or the spell refused
  the resolved hostile. None was lost. Every placement also saw its demon.
- **The demon stays selectable:** of the 177 rays whose first body is the demon, 22 also
  pass the hostile behind it (counted under pass-through below). Of the 155 that hit only
  the demon's body, 92 resolve to the demon in both modes. Magic Missile correctly refuses
  it as an allied target.
- **Pass-through:** at all 22 points where the hostile's body is behind the demon's,
  both the plain hover and Magic Missile resolve the hostile, with the spell legal. The
  colliders the ray hit at those points:
  - 19: only soft selection colliders (the demon's and the hostile's);
  - 2: the hostile's core collider and the demon's soft one;
  - 1: both units' core colliders.

  These record what the ray intersected, not why the hostile won. The engine combines
  collider priority with each click handler's own priority, and the Magic Missile handler
  can favour a legal target. The observed result is the cursor resolution itself:
  `SelectClickObject` returns the occluded hostile there in both modes, and Magic Missile
  is legal on it. No click was dispatched; whether a real click there is consumed by UI
  first is outside this survey.

## Disposition

| Case | Recommendation |
|---|---|
| Nalfeshnee beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. Cursor resolution and spell legality are unaffected; the hostile's body behind the demon's is recorded. |
| Glabrezu beside or in front of a smaller creature | **defect not reproduced in the specified fixture**. Same as the Nalfeshnee. |

The hover is not changed. The pass-through is the engine's native cursor resolution. It
is listed for owner awareness only; any change to it would alter native selection
behaviour, a gameplay-surface decision for the owner.

**A refusal path, by design:** a selection the phase did not install, appearing during a
real run, makes the survey refuse and the restoration readback fail. The shared native
Default scope then also refuses to roll back the pointer mode stack while that selection
exists, so turn-based mode and pause stay as the run left them in the disposable isolated
copy. That path can never pass; it preserves foreign input instead of overwriting it.

## Stills (lossless recompression of the native PNG captures)

`s5-crowd-<demon>-<placement>.png`, from the held party camera: Nalfeshnee front and
front-near, Glabrezu front and beside. All eight are in the lab product directory.

## Checks

- Focused gate on the producer commit `0e3f43c01` itself: 18/18. These cases cover phase
  admission, the related summon rows and the shared summon-ownership policy, not the
  survey; this native run is its check.
  Summary lines and SHA-256 for every committed file are in `evidence-manifest.json`.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

The survey uses the engine's own cursor resolution and ability legality at fixed input
positions. It does not replay mouse events through the UI. Visibility rays order the two
units' baked bodies only (no scenery, transparency or particles). Images are presentation
evidence.
