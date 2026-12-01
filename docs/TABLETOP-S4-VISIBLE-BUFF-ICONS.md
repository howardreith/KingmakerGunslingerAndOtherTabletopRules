# NEW-04 visible buff icons

The six assignments are provisional. The owner can accept or revise each assignment after reviewing the paired native screens. The four authored emblems share the drop and ring of one Bleeding Wound family while giving every effect its own silhouette.

| Native effect | Exact blueprint symbol | GUID | Installed sprite |
| --- | --- | --- | --- |
| Deadeye Armed | KMG.Deeds.DeadeyeArmedBuff | `88ca4220e3944b65b2b9fb3afea35b08` | `deadeye`, shared with the exact arming action |
| Bleeding Wound (HP) | KMG.Deeds.BleedingWoundHitPointsBuff | `7fcfa24d2dcb4044bc2fbe23a1937626` | `bleeding-wound-hp`, heart and pulse |
| Bleeding Wound (Strength) | KMG.Deeds.BleedingWoundStrengthBuff | `fe07b11676904019b1471905708764eb` | `bleeding-wound-strength`, flexed arm |
| Bleeding Wound (Dexterity) | KMG.Deeds.BleedingWoundDexterityBuff | `9252d6155b3e4c258cbc7a1e794b8a5a` | `bleeding-wound-dexterity`, boot |
| Bleeding Wound (Constitution) | KMG.Deeds.BleedingWoundConstitutionBuff | `de789d99a1a742b5a7ac3da9c666a804` | `bleeding-wound-constitution`, rib cage |
| Falling Petal (AC) | KMG.EasternWeapons.Wakizashi.FallingPetal.ArmorClassBuff | `921d9f64271d507c9ae00c74a405b937` | `wakizashi`, shared with the same named weapon |

`ProjectAssetIcons.Apply` assigns the sprites to the exact registered blueprint recipients through the existing cache and fact facade. The four Bleeding Wound recipients are the effects on the struck target. The different arming markers live on the gunslinger and carry the prepared choice forward. The intake contract called those markers hidden. The construction source declares a gunslinger-visible marker, and the checkpoint leaves it alone. Deadeye’s earlier legacy marker also stays separate.

The [icon catalog](../assets-source/original-icons/icon-catalog.json), [production manifest](../assets-source/original-icons/icon-overhaul-v2/production/production-manifest.json) and [emblem authoring script](../tools/icon-art/New-BleedingWoundEmblems.ps1) retain the export, installed path, source and prompt lineage. The package writer and validator use the same declared top-level icon keys. The earlier writer refused the four otherwise valid additional files at its 460-file boundary. The corrected strict staging check expects 464 through the catalog and still verifies every existing path and required digest.

## Native baseline

Launch master `832fdac4a3128a7b926ed1222acade78030f5a97` was built as a strict development candidate. The guarded UMM 0.31.1 session `20261201T061336Z-umm-0.31.1-tabletop-s4-buff-icons-baseline` loaded the product-only throneroom fixture and observed all six visible facts without sprite images. Each native tooltip showed the exact buff identity and rendered text. At 1920 × 1080 the portrait widget measured 19 × 19 pixels. AddBuff is the direct observation setup for presentation and expiry. Existing combat-route evidence retains its original inputs and attribution.

## Native candidate presentation

At product source `48e8428fd2c4b0b4e74ae9b5dc6874fe446f1b43`, the strict build passed production compilation and 56 selected tests using `deadeye,bleeding-wound,eastern-weapons,feature-settings`. The baseline ZIP contained 460 paths and the candidate contained 464. Exactly the four new declared emblems were added, and every pre-existing installed icon stayed byte-identical.

Candidate session `20261201T065533Z-umm-0.31.1-tabletop-s4-buff-icons-candidate` drew all six expected cache sprites on their exact native 19 × 19 portrait widgets in the same scene. The four Bleeding Wound silhouettes read as heart, arm, boot and ribs. The native buff tooltips displayed the exact names and descriptions. The tooltip template drew no matching sprite image in any candidate tooltip. Each direct test effect expired at 3.0 game seconds. The paired screenshots support aesthetic review at the actual game scale.

The source-safe receipts link the original screen and result digests by filename. The local native portrait comparison shows the same screenshot region at 1:1 and 4:1, preserving full original captures separately.

## Cold reload and restoration

The candidate wrote one disposable save after it seeded exactly one active instance of each fact. A second fresh process toggled and saved Gunslinger and Eastern Weapons OFF through the native UMM panel. A third process correlated the load to that exact written save, saw both modules actively disabled, and recovered one active fact of each original GUID with its assigned icon. The three native launches passed in 130, 65 and 70 seconds. Registry, owner-save and owner-installation verification passed, and the transaction released its lab ownership.

- Strict candidate ZIP SHA-256 `73e2f34c9989a3234542ccc43c6131e28c0cf5c335bd2285905d988624be8f9f`.
- Loaded product DLL SHA-256 `c44f01604ad2edd429297a91d46aae0d7277b2f341e3bdb38a003817f48230fd`.
- Candidate observer DLL SHA-256 `86a84d8043d3a1d197882b8ca78bf418bb4bec9028968971b7e8b8e518a2671c`, built against the pinned UMM/Harmony and Kingmaker 2.1.7b references. The baseline observer had only the presentation operation.
- Read-only product-only fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`.
- [Baseline native receipt](evidence/tabletop-followup-s4/new04-baseline.json) and [candidate native receipt](evidence/tabletop-followup-s4/new04-candidate.json).

The checkpoint preserves the previous authoring record order and fails the catalog gate if the actual compiled bindings lose their declaration. The 38 catalog tests passed on those metadata and validation refinements. These refinements leave the runtime source, installed sprites, package scripts and harness bytes identical to the native candidate.
