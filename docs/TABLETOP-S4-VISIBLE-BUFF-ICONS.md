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

## Registration, normal producers and publication

Deadeye's visible buff is the `ContextActionApplyBuff` destination of `KMG.Deeds.DeadeyeAbility` (`984386dce5bf4788b508e9f61c7568e5`). The distinct migration identity `KMG.Deeds.DeadeyeArmed` (`3a822564e76844ea9003277086b05e9a`) is a hidden feature. Gunslinger registration retains both identities. `FeatureModulePublicationPlan.GunslingerClass` controls class publication and therefore ordinary access through this class. [Blueprint graph](../src/KingmakerGunslinger/Blueprints/DeadeyeBlueprints.cs), [publication plan](../src/KingmakerGunslinger/FeatureModules/FeatureModulePublicationPlan.cs), [bootstrap](../src/KingmakerGunslinger/Bootstrap/BlueprintBootstrap.cs).

The four gunslinger-visible arming facts below remain outside the assigned target effects. Each arming action stores its choice on the gunslinger. `BleedingWoundRuntime` resolves the delivery target and exact marker, evaluates the eligible firearm hit, consumes the marker and attaches the corresponding effect to the target. The target effect is created with `BleedingWoundTick` for that same kind. [Registration and tick construction](../src/KingmakerGunslinger/Blueprints/BleedingWoundBlueprints.cs), [delivery](../src/KingmakerGunslinger/Deeds/BleedingWoundRuntime.cs), [tick](../src/KingmakerGunslinger/Deeds/BleedingWoundTick.cs).

| Target effect | Gunslinger arming symbol | Arming GUID |
| --- | --- | --- |
| Hit Points | KMG.Deeds.BleedingWoundHitPointsArmed | `e563e8cdec324c59959c4dc8b9449702` |
| Strength | KMG.Deeds.BleedingWoundStrengthArmed | `74749a03f92e4fabaec2830bd66f7731` |
| Dexterity | KMG.Deeds.BleedingWoundDexterityArmed | `cd51a3e250094365b54929490a1d64b6` |
| Constitution | KMG.Deeds.BleedingWoundConstitutionArmed | `479e8f2c4dc7480cac9664ac10232e21` |

Falling Petal's exact Wakizashi is `KMG.EasternWeapons.Wakizashi.FallingPetal` (`c56dd11c12355a83b1cd9d833b2e5321`). Its `EffectEnchantment` (`1008f83705ce543f99b361a288797769`) applies the registered AC buff on an exact-weapon hit with a confirmed critical. Eastern Weapons gates selectors, commerce and authored presentation separately from retained registration. The first candidate used the project Wakizashi sprite for the buff in both modes. The correction copies the exact named item's final sprite after the module's presentation decision, including the native fallback when OFF. [Named item and effects](../src/KingmakerGunslinger/Blueprints/EasternWeaponNamedBlueprints.cs), [critical trigger](../src/KingmakerGunslinger/EasternWeapons/EasternWeaponNamedEffects.cs), [icon assignment](../src/KingmakerGunslinger/Blueprints/ProjectAssetIcons.cs).

The [historical buff coverage ledger](GUNSLINGER-EFFECT-FREE-BUFF-LINKS.md#coverage-ledger) retains the separate real-trigger and lifecycle observations. Sprint 4's direct application is a native UI, expiry and hydration observation on these exact recipients.

The [icon catalog](../assets-source/original-icons/icon-catalog.json), [production manifest](../assets-source/original-icons/icon-overhaul-v2/production/production-manifest.json) and [emblem authoring script](../tools/icon-art/New-BleedingWoundEmblems.ps1) retain the export, installed path, source and prompt lineage. The package writer and validator use the same declared top-level icon keys. The earlier writer refused the four otherwise valid additional files at its 460-file boundary. The corrected strict staging check expects 464 through the catalog and still verifies every existing path and required digest.

## Native baseline

Launch master `832fdac4a3128a7b926ed1222acade78030f5a97` was built as a strict development candidate. The guarded UMM 0.31.1 session `20261201T061336Z-umm-0.31.1-tabletop-s4-buff-icons-baseline` loaded the product-only throneroom fixture and observed all six visible facts without sprite images. Each native tooltip showed the exact buff identity and rendered text. At 1920 × 1080 the portrait widget measured 19 × 19 pixels. AddBuff is the direct observation setup for presentation and expiry. Existing combat-route evidence retains its original inputs and attribution. The baseline and first candidate used the existing disposable loader-compat copy and carry their original guarded transaction and owner-integrity results. The [strict baseline package record](evidence/tabletop-followup-s4/new04-baseline-package.json) ties that before view to its actual admitted mode, purpose, producer, ZIP and loaded DLL and MVID.

## Corrected candidate presentation

The corrected strict development source is `8f50d5f81483d9e59c5c269a471da75e93f9982b`. Production compilation and all 56 cases selected by `deadeye,bleeding-wound,eastern-weapons,feature-settings` passed. The ZIP inventory moved from 460 to 464 entries. The four additions are the declared Bleeding Wound PNGs. The 300 existing icon paths and their bytes were preserved. The [measured package receipt](evidence/tabletop-followup-s4/new04-package-r02.json) includes the six exact members, DLL MVID, individual sizes and SHA-256 digests.

Candidate session `20261201T080430Z-umm-0.31.1-tabletop-s4-buff-icons-candidate` used the same throneroom and native 1920 × 1080 UI. Each exact buff had one active, enabled and non-culled sprite image with nonzero opacity at a projected 19 × 19 slot. All six tooltips drew the exact buff name and its full description at native size. The native tooltip template drew text without a corresponding icon image. Each directly applied test effect expired at 3.0 game seconds.

[Native portrait slots at 1:1 and 4:1](evidence/tabletop-followup-s4/new04-native-panels/portrait-slots.png) isolates the original pixels for each assignment. The six full-size native tooltip crops below preserve the original scale and use the same screen region on both runs. The tooltip panels show the baseline on the left and the corrected candidate on the right. [Input and panel digests](evidence/tabletop-followup-s4/new04-native-panels/panel-digests.json) identify the original screenshot files.

| Provisional assignment | Native before/after |
| --- | --- |
| Deadeye Armed shares its exact action family | [Deadeye Armed](evidence/tabletop-followup-s4/new04-native-panels/deadeye-armed.png) |
| Bleeding Wound HP uses the heart and pulse | [Hit Points](evidence/tabletop-followup-s4/new04-native-panels/bleeding-hp.png) |
| Bleeding Wound Strength uses the flexed arm | [Strength](evidence/tabletop-followup-s4/new04-native-panels/bleeding-strength.png) |
| Bleeding Wound Dexterity uses the boot | [Dexterity](evidence/tabletop-followup-s4/new04-native-panels/bleeding-dexterity.png) |
| Bleeding Wound Constitution uses the rib cage | [Constitution](evidence/tabletop-followup-s4/new04-native-panels/bleeding-constitution.png) |
| Falling Petal uses the final exact named weapon sprite | [Falling Petal](evidence/tabletop-followup-s4/new04-native-panels/falling-petal.png) |

## Cold reload and restoration

The corrected run seeded exactly one active fact per GUID and wrote one disposable save. In a fresh process the UMM panel turned and saved both Gunslinger and Eastern Weapons OFF. A third process loaded that exact written save, verified both active OFF settings and recovered one active instance of each original GUID. The five Gunslinger sprites kept their authored identities. The Falling Petal buff and named weapon resolved to the same sprite object in both modes. The ON sprite was `KMG_Icon_wakizashi`. The OFF sprite was the item's native fallback `Sword_Short_Bandits_LB_3`.

All three launches passed (136, 64 and 71 seconds). The fresh named disposable copy was created without importing its source's active Mods directory. The guard verified lab transaction completion, registry restoration and unchanged owner installation and saves. The temporary copy was removed after verifying the exact guarded receipt. [Isolated-copy and restoration receipt](evidence/tabletop-followup-s4/new04-isolated-runtime.json).

- Corrected ZIP SHA-256 `d3b1c74db87fecc3c92f3468e297fa0112876ae501c5f2eb75851e550ff9cc2d`.
- Loaded product DLL SHA-256 `03481642a61ff1b9426f0697eeb61a9a25cb6875d8ec2789f547c5d8c91feac7`.
- Loaded observer DLL SHA-256 `1b636d39df85db6f0d937cbbc26598c81e7d4f18edcefcac31a3a6ca36af39da`, built against pinned UMM 0.31.1/Harmony and Kingmaker 2.1.7b references.
- Product-only throneroom fixture SHA-256 `0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249`.
- [Baseline native receipt](evidence/tabletop-followup-s4/new04-baseline.json) and [corrected native receipt](evidence/tabletop-followup-s4/new04-candidate-r02.json).

The [first candidate receipt](evidence/tabletop-followup-s4/new04-candidate.json) retains its original 48e8428fd2c4b0b4e74ae9b5dc6874fe446f1b43 package and the three launch results. It verified the selected facts, sprites, tooltip identities, expiry and hydration on its own bytes. The exact Falling Petal item-to-buff sprite comparison was added for the corrected run.

The shared runtime reader retains the legacy census scope (567 consumers and 111 installed exports). The separate NEW-04 reader verifies the exact six original GUIDs, active projected icon rectangles fully inside the recorded screen, exact drawn tooltip names and descriptions, and measured ZIP members. Forty catalog tests cover inventory and path protection, the isolated scope and failure controls. No UI or policy change is made for the tooltip template. Owner visual acceptance remains pending.

## Earlier shared-copy state

The historical icon baseline (`20261201T061336Z`), summon-motion/Lillend baseline (`20261201T061601Z`), and first icon candidate (`20261201T065533Z`) used the same shared loader-compat copy. The guards replaced its earlier staging and did not restore it. The retained records cannot establish the exact pre-session loader, proxies, active Mods tree, or FeatureModules.json. The restoration evidence for this episode is `exactOriginalSharedCopyRestoration: not-established`.

The December 2 owner amendment accepts this historical gap for R1-F6/A4 alone, subject to the separately recorded protected-owner installation, save, registry, and later isolated-copy results. The original [#245 round-3 finding](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/245#issuecomment-7305910189) remains in the stopped predecessor history. The linked completion sprint reviews the complete icon outcome with this bounded A4 exception and uses the normal guard for any current operation. The [historical shared-copy reconciliation](evidence/tabletop-followup-s4/new04-shared-copy-reconciliation.json) retains the original icon-session findings and the later read-only observation. The [Lillend baseline receipt](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/3b2349240820205f17cdcfe40f48a12f1fd1c68b/docs/evidence/tabletop-followup-s4/lillend/baseline.json) records the separate protected-host checks for the middle episode and retains its overall scenario failure. The [corrected isolated-copy receipt](evidence/tabletop-followup-s4/new04-isolated-runtime.json) applies to that copy's guarded lifecycle and removal. The exception grants no authority to change the shared copy and leaves future restoration requirements in force.
