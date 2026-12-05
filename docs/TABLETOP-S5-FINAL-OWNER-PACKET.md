# Tabletop follow-up Sprint 5: final owner packet (Better Movement and Readability)

Scope: register rows VIS-07, VIS-08 and VIS-10, from v0.0.201 (`6b0613e52`). Four draft PRs
are review checkpoints. Merge, publication, live deployment and Sprint 6 broad
qualification remain owner actions; none was performed.

## Four reviewed sources

Every PR had an independent, read-only Codex review. Each substantive finding was resolved
by a correction and a fresh guarded native run. Each PR then had a second independent
review, whose findings were resolved the same way. The evidence README in each PR lists
every round and what it changed.

| PR | Row | Outcome | Native producer (final run) | Branch head | Focused gate on the producer |
|---|---|---|---|---|---|
| [#258](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/258) | VIS-07 | Salamander trailing coil (product); Viper and Constrictor evidence | `43db9b3bc` | `4fa96aed7` | 51/51 |
| [#259](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/259) | VIS-08 | Wing and chain articulation evidence; no product change | `67f4a8376` | `6b981418a` | 3/3 (head, code identical) |
| [#261](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/261) | VIS-10 | Babau readability: palette-preserving albedo gain (product) | `aa7163702` | `e55dc664e` | 14/14 |
| [#260](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/260) | VIS-10 | Crowd hover and targeting survey; no hover change | `8052812b5` | `7a4003c67` | 16/16 |

- **Run identity:** every final native run was a strict development package plus the
  complete loader-compat harness, in a fresh isolated game copy under UMM 0.31.1.
- **Restoration:** the transaction, registry, owner saves and owner install were each
  verified unchanged, and the copy was removed afterwards.
- **Evidence manifests:** each PR's `evidence-manifest.json` holds the SHA-256 of every
  committed evidence file, the hash of the lab raw-sample file and the focused-gate
  summary.

## Combined verification

| Item | Identity or result |
|---|---|
| Composition on master `865000868` (v0.0.202) | commit `6a0a5252129538a937bf5249e6c338ee814a4662`, tree `27b96f025bdb8fd469b7c13493d7f8d2415582f0`, branch `codex/tabletop-followup-s5-integration` |
| Composition conflicts | The expected union of four independent phase additions: product `.csproj` compile entries, phase constants, the outdoor-phase list, grouped-setup terms, dispatch blocks, test `.csproj` and `Program.cs` cases. They were settled by `resolve_union.py`, which accepts only those shapes. |
| Production compilation and combined focused gate | Passed: 80 of 80 selected from 3,293 registered, 0 failures. Log SHA-256 `99f61fab…510da0f6` |
| Complete harness (UMM 0.31.1, Harmony12, game `Assembly-CSharp`) | Compiled (warnings only). DLL `25ff5bb0cb1882312e7809f16d6d80a32e08b35343c0f6136396302a50776205`, receipt source `6a0a52521` |
| **Full domain suite** | **3,293 / 3,293 passed, 0 failures** (86 s). Log SHA-256 `bd6dd535…41666a29` |
| Package-body pins (`Test-Cleanup2PackageBodyPins.ps1`) | 129 checks, 0 failures; no native runtime |
| Loader-compat safety (`-SafetyTests`) | PASS 137, FAIL 0; 79 of 79 required scenarios; offline fixtures only |
| Repository validator | Refuses as expected. The version-keyed v0.0.202 release-sealing check allows only version files on top of its release base. The next version-bump PR updates it, as #253/#254 did for v0.0.201. |

## Recommendations per creature and family

| Creature / family | Recommendation | Basis |
|---|---|---|
| Salamander | **improved** | See below the table. |
| Viper | **owner decision required** | The coil is one rigid piece on `Hips_Joints` and sits up to 2.9 cm into the ground. The smallest decision: approve a re-rig onto owned trailing bones (as the Salamander has), or retain the rigid coil. |
| Constrictor | **owner decision required** | The same constraint and decision; up to 4.0 cm into the ground in the attack and death. |
| Vrock, and the chest-wing family (Nalfeshnee, Bone Devil, Shadow Demon) | **owner decision required** | The wings are rigid on the chest (own-bone span 0) and the rigs carry no wing bones. Their motion against the pelvis is torso sway and lunge. The decision: approve a wing driver or re-rig, or retain rigid wings. |
| Kyton chains | **retained with evidence** | One sampled chain tip per palm extends in the attack (4.12 / 3.85 m), consistent with Sprint 4. In travel the chains swing rigidly with the arms. Idle sway would need a new secondary-motion driver. |
| Pteranodon, Dire Bat, Stirge (eagle rig) | **retained with evidence** | Native wing articulation: folded at idle, about 0.2 m in travel, a 2.3–2.9 m sweep in the attack. The Stirge's attack is a body motion with no wing beat (recorded, not changed). |
| Griffon | **retained with evidence** | The native wing bones articulate in every window (2.5 m in the attack). |
| Fire Beetle (Giant Ant Drone shares its drivers) | **retained with evidence** | The wing drivers move at idle and in travel. |
| Babau | **improved** | See below the table. |
| Nalfeshnee or Glabrezu beside a smaller creature | **defect not reproduced in the specified fixture** | See below the table. |

**Salamander (improved).** Against the released wave:

- **Path:** the coil follows its own path, with 3–7 mm median deviation and lag about one
  bone spacing, against 0.36–0.45 m.
- **Ground:** it rests 2.5–4.8 cm above the ground, against up to 16 cm sunk.
- **Slap:** it blends into and out of the slap with no slap-end snap (the released wave
  snapped 3.98 m).
- **Also:** it turns without swinging and scales with size. Mechanics are unchanged
  (endpoint snapshots).

**Babau (improved).** In the reproduced dim interior:

- near-black body pixels fall from 23 to 1;
- interior luma spread rises from 8.0 to 12.4;
- the silhouette stays separated from the floor (35 against 57).

The bright control keeps contrast 83. The live texels equal 1.6 × the source PNG exactly,
global lighting is unchanged, and the palette is preserved.

**Crowd hover (defect not reproduced).** The camera, fixture and input grid were held. All
26 visible-hostile points resolve the hostile, legally targetable, in both hover and Magic
Missile mode, so the demon intercepts none. All 22 points where the hostile is proven
hidden behind the demon still reach it. The demon stays selectable (93 of 178 points).
Occlusion is recorded and the hover is unchanged.

## Visual decisions for the owner

Aesthetic approval is the owner's. Stills are committed in each PR. Clips stay in the lab:
WebM at 15 fps, which is normal game speed, hashed in each PR's `lab-clips.json`.

| Target | Decision | Views |
|---|---|---|
| Salamander trail (#258) | Is the trailing serpentine the right look? Matched before/after windows, same camera. | [After move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-move-0021.jpg) · [Before move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-before-move-0021.jpg) · [After return](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-return-0024.jpg) · [After death](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-salamander-after-death-0040.jpg) · Lab clips: `artifacts/tabletop-followup-s5/clips/locomotion-r9/` |
| Salamander retrace residual (#258) | A straight 9 m retrace compresses a segment to 0.28 and moves points up to 0.33 m per 10 cm step. The alternatives were a 0.08 pinch or a 0.65 m snap. It is bounded by test but has no native clip; check it in play if it matters. | `SalamanderTailTrailTests` (retrace case) |
| Viper / Constrictor re-rig (#258) | Re-rig onto trailing bones, or keep the rigid coil? | [Viper](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-viper-current-move-0021.jpg) · [Constrictor](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/4fa96aed7ac4e120dc1f165ffed431681543c538/docs/evidence/tabletop-followup-s5/locomotion/s5-constrictor-snake-current-attack-0029.jpg) |
| Chest-wing driver (#259) | A wing driver or re-rig for the Vrock family, or keep rigid wings? | [Vrock move](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/6b981418a597c2aeb17a79a936068f7879f9f13e/docs/evidence/tabletop-followup-s5/flyers/s5f-vrock-move-0015.jpg) · Lab clips: `artifacts/tabletop-followup-s5/clips/flyers-r6/` |
| Babau gain strength (#261) | Is 1.6 right? The 1.3 and 2.0 alternates are measured beside it. | [Dim 1.0 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/e55dc664ec20c399a9d8ef999811503867a612e6/docs/evidence/tabletop-followup-s5/babau/s5-babau-dim-gain-1.0-zoom.png) · [Dim 1.6 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/e55dc664ec20c399a9d8ef999811503867a612e6/docs/evidence/tabletop-followup-s5/babau/s5-babau-dim-gain-1.6-zoom.png) · [Bright 1.6 zoom](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/e55dc664ec20c399a9d8ef999811503867a612e6/docs/evidence/tabletop-followup-s5/babau/s5-babau-bright-gain-1.6-zoom.png) |
| Crowd pass-through (#260) | Awareness only. Clicking a demon's upper body over a hidden enemy targets the enemy (native cursor resolution). Changing that would be a gameplay-surface decision. | [Nalfeshnee front](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/7a4003c678eff2ad577d6e1f5cf853b4c11ad231/docs/evidence/tabletop-followup-s5/crowd-hover/s5-crowd-nalfeshnee-front.png) |

## Evidence limits

- **Native observations:** every native claim rests on structured observations at the
  recorded producer, computed offline by the scripts committed with the evidence.
  Screenshots support presentation only.
- **Commanded motion:** motion is commanded with brains inactive, in two fixtures (Oleg's
  outdoors and Jamandi's mansion interior). The hover survey uses the engine's own cursor
  resolution at fixed points, not replayed mouse input.
- **Shared capture helper:** `R6Clip` renders from `Update`, before `LateUpdate`, and
  writes `frames.json` before releasing its textures. It predates Sprint 5, and the
  numbers do not depend on it.
- **Focused checks:** the combined checks are focused development gates, the full domain
  suite and offline guards. Release qualification (two identical builds, UMM package
  validation, the publisher's complete suite) belongs to the publisher at release.

## Release

Not performed. When the owner approves, the Sprint 5 sources integrate as composed above
(`6a0a52521`), followed by the standard release:

1. version bump and release source validator, which replaces the v0.0.202 seal;
2. changelog;
3. the publisher (complete suite, UMM package validation and two identical builds).

Sprint 5 adds no blueprint identities and changes no released key.
