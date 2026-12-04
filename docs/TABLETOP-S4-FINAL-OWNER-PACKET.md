# Tabletop follow-up Sprint 4: final owner packet

Sprint 4 has reached its technical finish line. The owner accepted Kyton PR #250 through the in-thread Pro review of `81d6291a05f1dd89496728faa82e327b9e5b05c4` on 2026-12-04. That PR's published controller history is preserved unchanged: 54 records under `docs/agent-reviews/pr-250/`. Its last controller enrollment, `…160234-5d93`, ended without a controller handoff after the owner retired that workflow for this task. On the same day the owner approved master integration and release. Release and deployment are still separate steps and use the standard publisher.

## Five accepted sources

| PR | Outcome | Reviewed source | Archive head | Acceptance |
| --- | --- | --- | --- | --- |
| #251 | Six visible buff icons | `8d58d3ce34d869aebdbf386f9a0bb462662079e0` | `6586261ea33f903d2dbf9c6c841362e0012d04b8` | Frozen controller handoff, 7 records |
| #247 | Bearded Devil glaive carry | `2cd9d699fd4c86e5aff971d2cd2ea884381f4efb` | `738414315926be2f20cc75e62e449da2a9b14a78` | Frozen controller handoff, 12 records |
| #246 | Lillend wing fit | `3b2349240820205f17cdcfe40f48a12f1fd1c68b` | `7a6456e53ecd4a292024c199fb6f5ebb16d05c01` | Frozen controller handoff, 11 records |
| #249 | Ant stance, existing rig retained | `9a6d592f80956b0552066c720bc6e916d7f8aa43` | `d7a3aef362d614cc2a3850f4eede5bf453636938` | Frozen controller handoff, 15 records |
| #250 | Kyton face and teardown completion | `81d6291a05f1dd89496728faa82e327b9e5b05c4` | same commit | Owner Pro review, 54 published records |

At capture (12:26Z), each remote branch head matched its recorded archive, and every PR was an open draft against `master`. Each reviewed source descends from base `832fdac4a3128a7b926ed1222acade78030f5a97` and is contained in its archive. Each frozen archive adds files only under its own `docs/agent-reviews/pr-N/`.

## Combined verification (mission §7)

| Item | Identity or result |
| --- | --- |
| Combined source on `832fdac4a` | commit `cc21edfc4008ae607cb6e4c1e23d9d1a3d1e62ab`, tree `546ca166c621fa4b36f8ffb9074aee0c925ab345` |
| Composition conflicts | One: the #250 VIS-09 row in `planning/GUNSLINGER-REMEDIATION-STATUS.md`, settled to the reviewed successor row by the existing resolver |
| Archive overlay | commit `3dd54e00717abc9d86c69842d57384d912c089a6`, tree `0c60bf6a6b31e9c9d5f97276de97c472b9936ae9` |
| Records, each counted once by path | 454 = 355 earlier + 54 Kyton (already in source) + 45 added by the overlay (38 frozen #246/#247/#249 + 7 icon). Every overlay record matches its archive by path and blob ID, and no earlier record changed. |
| Version, art and Turn Undead vs the historical composition `a32cbd132` | Unchanged |
| Combined focused gate on `cc21edfc4` | Production compilation passed; 125/125 selected of 3,279 registered, 0 failures (67 s). Log SHA-256 `ad1a5f51b317d533e0b7b8a78c02e0cda5bb74cc64fb2615bcefe4a5c5746d9d` |
| Complete harness, pinned UMM 0.31.1 and Harmony12, game `Assembly-CSharp` `3b6450ff…afb` | Compiled (warnings only). Harness DLL `1b636d39df85db6f0d937cbbc26598c81e7d4f18edcefcac31a3a6ca36af39da`, receipt source `cc21edfc4` |
| Package-body pins (`Test-Cleanup2PackageBodyPins.ps1`) | 129 checks, 0 failures; no native runtime |
| Loader-compat safety checks (`-SafetyTests`) | PASS 137, FAIL 0; 79 of 79 required scenarios; offline fixtures only |

The focused filter selects the Sprint 4 surfaces and their shared dependencies. It covers deadeye, bleeding-wound, eastern-weapons, firearm-feat-icons and feature-settings, plus the summoning sprint 14/32/34/40, refinement, visual-refinement and overhaul tests. It also covers the native-profile, cleanup2, player-path and sprint7 probe contracts.

Native receipts are reused at their recorded producer identities and were not rerun on the composition. For Kyton, 13 controls use `e421f07ea` and 3 use `82d835193`. See the [R1 dispositions](evidence/tabletop-followup-s4/kyton/ordinary-kyton-r02-dispositions.md) and [criterion evidence](evidence/tabletop-followup-s4/kyton/ordinary-kyton-criterion-evidence.md).

## Visual decisions for the owner

These are aesthetic choices. None of them blocks the technical result.

### Six buff icons (#251)

The native slot is 19 × 19 px. [All six portrait slots](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/portrait-slots.png) · [Assignments and evidence](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/TABLETOP-S4-VISIBLE-BUFF-ICONS.md)

| Effect | Provisional assignment | Native panel |
| --- | --- | --- |
| Deadeye Armed | Same art as the ability that arms it | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/deadeye-armed.png) |
| Bleeding Wound HP | Heart and pulse | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/bleeding-hp.png) |
| Bleeding Wound Strength | Flexed arm | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/bleeding-strength.png) |
| Bleeding Wound Dexterity | Boot | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/bleeding-dexterity.png) |
| Bleeding Wound Constitution | Rib cage | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/bleeding-constitution.png) |
| Falling Petal AC | Same sprite as the named Wakizashi | [Before/after](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8d58d3ce34d869aebdbf386f9a0bb462662079e0/docs/evidence/tabletop-followup-s4/new04-native-panels/falling-petal.png) |

### Models

| Target | Decision | Views |
| --- | --- | --- |
| Kyton face (#250) | Is the seated face readable at gameplay scale? Use the closer-lit pair first. | [Closer-lit daylight](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/0ce0487e169c13f826010f479f1621c3edf76788/docs/evidence/tabletop-followup-s4/kyton/fixed-daylight.png) · [Interior](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/6225b3198e3c31680f0d627b3fd1bb03e47ccea0/docs/evidence/tabletop-followup-s4/kyton/phase-isolation-interior.png) · [Walking](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/6225b3198e3c31680f0d627b3fd1bb03e47ccea0/docs/evidence/tabletop-followup-s4/kyton/phase-isolation-walking.png) · [Later daylight](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/6225b3198e3c31680f0d627b3fd1bb03e47ccea0/docs/evidence/tabletop-followup-s4/kyton/phase-isolation-daylight.png) |
| Lillend wings (#246) | Contour, torso-driven fit and cast silhouette | [Movement](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3b2349240820205f17cdcfe40f48a12f1fd1c68b/docs/evidence/tabletop-followup-s4/lillend/movement.png) · [Casting](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3b2349240820205f17cdcfe40f48a12f1fd1c68b/docs/evidence/tabletop-followup-s4/lillend/casting.png) · [Baseline record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3b2349240820205f17cdcfe40f48a12f1fd1c68b/docs/evidence/tabletop-followup-s4/lillend/baseline.json) |
| Bearded Devil glaive (#247) | Walking lift and the resulting strike presentation | [Walk](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2cd9d699fd4c86e5aff971d2cd2ea884381f4efb/docs/evidence/tabletop-followup-s4/bearded-devil/matched-native-walk.png) · [Strike](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/2cd9d699fd4c86e5aff971d2cd2ea884381f4efb/docs/evidence/tabletop-followup-s4/bearded-devil/matched-native-strike.png) |
| Ant stance (#249) | **Accepted retention outcome.** The Worker, Soldier and Drone keep their authored stance and rig. A Worker-only rig pilot is outside Sprint 4. | [Variant records and captures](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/9a6d592f80956b0552066c720bc6e916d7f8aa43/docs/evidence/tabletop-followup-s4/ants/README.md) |

## Evidence limits

- The icon A4 exception remains exactly scoped. Episodes `20261201T061336Z`, `20261201T061601Z` and `20261201T065533Z` record `exactOriginalSharedCopyRestoration: not-established`. Protected-owner installation, save and registry results, and the later isolated copy, keep their own narrower evidence.
- The Lillend baseline middle episode keeps its failed scenario status, with a verified protected-host restore.
- The combined checks are focused development gates and package/loader guards. Full release qualification (complete suite, two identical builds, UMM package validation) is the publisher's job at release.
- Screenshots support presentation only. Mechanical claims rest on the structured native observations at their recorded producers.
- Draft predecessors #245 (icons) and #248 (Kyton face) stay open as preserved history. Close them only if you choose to.

## Release

The Sprint 4 work is published as [v0.0.201](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/releases/tag/v0.0.201) from release commit `2e97c941d4` (PR #254). The package SHA-256 is `658b75596c5010c4dda27c134763dd02e89a6a96af9afb846aa09e5a8d28aa91` and the DLL SHA-256 is `985870136a36d963abbeb8ceaa74efb3cfaf8ff0ed0f25886120f32e829c093a`. The publisher's complete suite passed 3,279/3,279. See [the publication record](BUILD-AND-RELEASE.md#00201-publication-authorization). No deployment was performed. The visual decisions above remain open for later refinement.

## Master integration

The owner approved master integration and release on 2026-12-04, after accepting #250.

[PR #253](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/253) merges the verified overlay `3dd54e007` onto v0.0.200 master `25e46a6da` with one `--no-ff` merge, `ce3e0bdb9`. That merge carries the five reviewed sources and all of their review records.

- The merge had no textual conflicts. Git auto-merged `src/KingmakerGunslinger/KingmakerGunslinger.csproj`, adding four Sprint 4 `Compile` entries next to the v0.0.200 list.
- Each of the 176 paths v0.0.200 changed since `832fdac4a` keeps its master blob. Each of the 420 paths Sprint 4 changed keeps its overlay blob. No other path differs.
- The integration tree passed the same checks with the Turn Undead tests added: 150/150 focused tests selected from 3,279 registered, the complete harness compiled (DLL `4f6dbf3efa241df40b67ce4e1cceeb8fe4b9136adf789d26b3763f8db513fc3c`), 129/129 package-body pins and 137/137 loader safety checks. Until the release commit bumps the version, the version-aware repository validator still applies the v0.0.200 seal, so it refuses the newer product. That is expected between integration and release, as it was for #244 before #252.
- Merging #253 also marks drafts #251, #247, #246, #249 and #250 as merged, because their heads are ancestors of the merge.
- After merge, the standard release follows as v0.0.201: version bump, changelog and release notes, a release source validator, then the publisher (complete suite, UMM package validation and two identical builds). Sprint 4 adds no blueprint identities, and all 7,946 released identities are unchanged.
