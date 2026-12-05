# Tabletop follow-up Sprint 5, PR2 (VIS-08): Vrock wings, Kyton chains and selected flyers

Base: v0.0.201, master `6b0613e52`. Branch `codex/tabletop-followup-s5-vis08-flyers`.

## Selection

Eight subjects, one per wing or chain construction in the summon roster:

| Construction | Subjects run | Rig facts | Not run |
|---|---|---|---|
| Chest wings on the theropod donor | **Vrock** (named), **Nalfeshnee**: observed natively | The policy-recorded rigs carry no wing bones; the wings are owned geometry weighted to `Torso_Upper` (`VrockVisualPolicy37`, `NalfeshneeVisualPolicy39`). | Bone Devil and Shadow Demon: not observed; inferred from the shared construction. |
| Palm-owned chains | **Kyton** (named) | Four palm-owned chain tables; the chains are owned per-frame geometry (Sprint 4 evidence). | — |
| Native eagle rig | **Pteranodon**, **Dire Bat**, **Stirge** | Six feather bones and a palm per wing (the Stirge: palms only), native clips. | Eagle, Giant Wasp |
| Griffon rig | **Griffon** | `wing01`–`wing03` and `wingD2` per side (`GriffonVisualPolicy`). | — |
| Insect wing drivers | **Fire Beetle** | `L/R_Leg3_Upper/Lower` wing drivers (`Sprint14BonePolicy`). | The Giant Ant Drone uses the same drivers. |

The tips are the farthest vertex with at least 0.99 of its skin weight on each named bone,
per side (its remaining influences, at most 1%, are ignored). Every Unity frame records
each tip in three frames. Each frame removes rotation and translation only, so values are
world metres and include the view's scale: a view drawn twice as large gives spans twice
as large (`rootScale` per subject is in the metrics), and an animated bone scale would
show as motion:

- **root:** body travel and turning removed;
- **anchor:** relative to a body anchor bone (`Torso_Lower` for the chest-wing family,
  `Torso_Upper` for the Kyton and Griffon, `UpperTorso` for the eagle and insect rigs).
  This is the appendage's motion against that bone: its own articulation plus that of
  every joint between it and the anchor (for the chest wings, the chest moving against
  the pelvis);
- **own bone:** zero unless the mesh itself deforms per frame.

## Native run

| Item | Identity |
|---|---|
| Source / producer commit | `4389d76a1f3a8be5f529427795c78dc848a7a62d` |
| Session | `20261205T103522Z-umm-0.31.1-s5-flyers-1`, verdict **PASS**, 247.7 s |
| Package / DLL | `a070d440…dedda095b6` / `7aee4317…a4b8b577ff` (development 0.0.201, MVID `ad889393-…`) |
| Harness | `4f6dbf3e…13fc3c` |
| Restoration | read back in the world the phase started in: after every subject, the hostile alive with no damage, exactly its intake buffs and its intake ability damage and drain; at the end, also at home with its intake hit points; caster home; zero owned summons left. The summon ledger retired all eight subjects and held (nothing attributable survives, nothing ambiguous, another summoner's units untouched). Transaction, registry, owner saves and owner install verified unchanged; isolated copy removed; the subjects are not registered in the shared fixture's teardown list, and every cleanup (each cast's own included) is skipped in another world. Build 306 s, whole child 10 min 1 s. |
| Raw samples | `tabletop-s5-flyers.json` (lab only; SHA-256 in `evidence-manifest.json`) |
| Clips | 40 WebM at 15 fps = normal speed; hashes in `lab-clips.json` (lab only) |

Each subject is cast through its own registered summon execution ability (caster level 20),
the one its summon spell runs, in the outdoor Default fixture under the grouped quiet anchor
with no pause on engagement. The subject is the one unit of the fixture caster's own cast,
identified by its native summoner record, never by blueprint alone. The Stirge is withheld
from every public summon route, so its cast here shows the creature's presentation, not
player access. The full admitted context (native Default, no narrative overlay, no desktop
modal, no selected ability) is checked before every command, placement and cast and during
every window. Losing it fails the run: the current subject stops at once, and the phase
stops before the next cast if the context is still lost then. Every frame of all five windows carries every tip in
all three frames, from a body renderer that is enabled and active in the hierarchy.

- **Appearance:** every subject was seen in its native appearance, gone within 0.25 s of the
  buff's own end time (timing consistent with expiry; an early removal inside that window
  is not distinguished), and its material dissolve value settled on a drawn body.
- **Windows:** idle (60 frames), a 5 m move, a 100° turn, the return, and an attack on a
  100 000 HP private hostile.
- **Travel and arrival:** every move covered 4.97–4.99 m and every return 5.08–5.15 m, each
  arriving within 0.30 m of its destination. Every window's samples are consecutive Unity
  frames with the game clock advancing at every frame.
- **Attacks:** every attack acted and stayed on the designated hostile, alive, in every frame
  of its window. Results were
  Success, except the Vrock's `Interrupt`.
  All three of its clips (bite and two claws) were observed; whether the last ran to its
  follow-through is not established.

Earlier rounds:

| Round | Source | What happened |
|---|---|---|
| 1 | `f7e9cc1e7` | Did not run: the outdoor phase had to join the grouped setup. |
| 2 | `8d020cb5f` | Ran, but measured tips only relative to the unit root (body bob and lunge included, view scale dropped). The independent review found that could not separate appendage articulation from body motion. |
| 4 | `f4c5a2343` | PASS with the anchor and own-bone frames. The second review then required per-cell retirement of strays (the subject's own blueprint only), stopping on lost admission, per-frame completeness and a restoration readback. |
| 6 | `67f4a8376` | PASS with those. The owner's correction then required summon attribution by summoner (with the ledger). |
| 10 | `a6d02c8ef` | Not run: refused before launch because a shared harness file changed in the worktree during the round (a harness-side error). |
| 11 | `1e91a6518` | PASS. Before it, the third independent review required: the subject claimed only by its summoner record (stopping an unfinished cast); admission before every command; an appearance actually seen; real outbound travel; a renderer active in the hierarchy. |
| 13 | `f83cb6a18` | PASS. Before it, the fourth independent review required: full admission (desktop modal, foreign selection); world identity before cleanup; retirement only through the ledger; a census of every unit without advancing the creation queue; isolated cast cleanup; the hostile restored after every subject and read back both ways; an appearance that expires naturally and a settled dissolve; the attack on the living hostile; frame continuity; analyzer robustness; the Kyton reading and stills corrected. Spans agree with round 11 within 0.04 m everywhere except the Stirge attack's root span (0.90 in round 11, 0.41 here, as in round 6); the largest of the rest are the Fire Beetle turn and return (up to 0.039 m). None changes a disposition. |
| 14 | `c6c474a6c` | PASS. Before it, a confirmation review required: each cast's own cleanup inside the world guard; the subjects kept out of the shared fixture teardown; admission before every placement; an appearance checked against the buff's own end time; the hostile read back after every subject; the attack target checked every frame; the clock advancing every frame; non-numeric coordinates rejected by the analyzer; the Kyton still selection stated. Spans agree with round 13 within 0.04 m (largest difference 0.039 m). |
| 15 | `4389d76a1` | This run. Before it, a last confirmation pass asked for the hostile's liveness checked every attack frame, narrower readback and appearance claims, and the analyzer to reject booleans and non-finite coordinates. Spans agree with round 14 within 0.05 m (largest difference 0.041 m). |

## Results (`analyze_flyers.py` → `articulation-metrics.json`)

Max tip span, in metres, relative to the body **anchor** (own-bone span in brackets where
it is not zero):

| Subject | idle | move | turn | return | attack | attack clips |
|---|---|---|---|---|---|---|
| Vrock | 0.15 | 0.75 | 0.85 | 0.80 | 1.90 | Bite_Attack, Attack_01_1/2 |
| Nalfeshnee | 0.28 | 0.90 | 1.04 | 0.94 | 1.85 | Bite_Attack, Attack_01_1/2 |
| Kyton | 0.26 | 1.01 | 1.19 | 1.05 | 3.32 [own 4.12] | Attack_01_1/2 |
| Pteranodon | 0.02 | 0.21 | 0.20 | 0.20 | 2.26 | BiteAttack |
| Dire Bat | 0.02 | 0.21 | 0.23 | 0.21 | 2.86 | BiteAttack |
| Stirge | 0.01 | 0.15 | 0.14 | 0.15 | 0.05 | none recorded |
| Griffon | 0.37 | 0.57 | 0.65 | 0.58 | 2.54 | attackBite, attackClaw_Right/Left |
| Fire Beetle | 0.13 | 0.39 | 0.42 | 0.38 | 0.69 | Spider_anim_Bite attack |

- **Vrock and Nalfeshnee (observed natively):** the tips never move relative to their own
  bone (0.0) because they are rigid on the chest. Their anchor spans are the chest moving
  against the pelvis (sway, then the attack lunge), not wing articulation. Nothing in
  either rig can fold or beat the wings.
- **Bone Devil and Shadow Demon (not observed):** they were not run. Their wings are the
  same owned-geometry construction on the same donor rig, so the same constraint is
  inferred, not measured.
- **Kyton:** four points are sampled, two per palm. In the attack, one point on each
  palm moves relative to its own palm bone. Its largest distance from its own window mean
  is 4.12 m (left) and 3.85 m (right): a span, not an extension measured from rest. That
  is owned per-frame chain extension, consistent with Sprint 4's chain presentation into
  the follow-through. The stills `…-attack-0009.jpg` and `…-attack-0077.jpg` were chosen
  offline from the raw samples: the shots taken at the samples (18 and 154) where the left
  and the right point is farthest from its window mean. The committed metrics keep the
  spans, not those sample indices. The other sampled point on each palm never moves relative to its palm;
  whether it lies on a second chain or on the hand is not established by this sampling.
  At idle and in travel every sampled point has own-bone span 0: what is sampled swings
  rigidly with the arms (about 1 m) and has no motion of its own.
- **Pteranodon and Dire Bat:** relative to the body the wings are folded and still at
  idle, articulate in travel and turns (about 0.2 m), and sweep 2.3–2.9 m in the native
  attack.
- **Stirge:** the wings articulate in travel (0.15 m at its 0.25 view scale). Its attack
  recorded no clip, and its tips barely move relative to the body (0.05 m) while the body
  moves (root span 0.41 m this run; 0.90 m in round 11). The attack reads as a body motion,
  not a wing beat.
- **Griffon:** the native wing bones articulate at idle, in travel and in the attack
  (2.5 m).
- **Fire Beetle:** the wing drivers move at idle (0.13 m) and more in travel (0.39 m).
- **Capture throughput:** 27.2–32.9 ms per sample inside the capture loop. That covers
  sampling, mesh reads, shots and JPEG writes, so it is not game frame time. This PR
  changes no product behaviour, so there are no lingering objects or frame-time
  regression to test.

## Dispositions

| Subject | Recommendation |
|---|---|
| Vrock | **owner decision required**. Articulated wings need wing bones (a re-rig of the owned mesh onto an extended skeleton) or a new procedural wing driver. The smallest decision: approve a wing driver for the chest-wing family, or retain rigid chest wings. |
| Nalfeshnee | **owner decision required**. Observed natively: the same constraint and decision as the Vrock. |
| Bone Devil, Shadow Demon | **owner decision required (inferred)**. Not observed; they share the chest-wing construction, so the same decision applies. A native run would confirm it. |
| Kyton chains | **retained with evidence**. The owned chain extension in the attack (one sampled chain tip per palm) and the rigid arm-borne swing in travel are consistent with Sprint 4. Idle or travel chain sway would need a new secondary-motion driver (an owner decision if wanted). The Kyton face stays in its Sprint 4 packet. |
| Pteranodon | **retained with evidence**. Native wing articulation in travel and the attack; folded at idle. |
| Dire Bat | **retained with evidence**. As the Pteranodon. |
| Stirge | **retained with evidence**. Wings articulate in travel. The attack is a body motion with no wing beat; recorded, not changed. |
| Griffon | **retained with evidence**. Native wing bones articulate in every window. |
| Fire Beetle (and the Giant Ant Drone's shared drivers) | **retained with evidence**. The wing drivers move at idle and in travel. |

## Stills (lab frames, unchanged JPEG)

`s5f-<subject>-<window>-<frame>.jpg`: the middle frame of a window (the two Kyton attack
stills excepted, chosen as described above), fixed camera, normal
speed. Selected for the claims above: chest-wing travel, Kyton travel and the two attack frames of
greatest chain extension,
Pteranodon idle, travel and attack, Dire Bat attack, Stirge travel, Griffon travel and
attack, Fire Beetle travel.

## Checks

- Focused gate on the producer commit `4389d76a1` itself: 5/5
  (`sprint32-native-admission;sprint37-original-model;sprint34-original-models;tabletop-s5`). Summary
  lines and SHA-256 for every committed file are in `evidence-manifest.json`. These cases cover
  phase admission, the original models and the shared summon-ownership policy, not VIS-08
  itself. VIS-08 is a native observation; this run is its check.
- The strict package's filtered tests passed inside Build-Local.

The full domain suite runs on the four-PR composition.

## Limits

Images are presentation evidence. The metrics are offline computations over raw native
samples, from tips chosen as the farthest vertex with at least 0.99 of its weight on one
bone. They describe those sampled points, not every vertex of a wing or chain. Neither
grants aesthetic approval. The shared capture helper (`R6Clip`) now releases its textures
even when `frames.json` cannot be written.
