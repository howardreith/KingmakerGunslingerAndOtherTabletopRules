# Gun Chemist playtest alpha 1

This preview uses the stable 0.0.209 base with a distinct GitHub prerelease tag, `v0.0.209-gun-chemist-alpha.1`. The numeric UMM version stays 0.0.209. See the [player guide](../../GUN-CHEMIST-PLAYER-GUIDE.md), [earlier acceptance ledger](ACCEPTANCE.md) and [c8 review corrections](CORRECTIONS.md). Flare and Dragon’s Breath remain player-manufactured only.

## Dead Shot and the paid layer (F22)

The c11 delivery flag was set before the carrier verified removal. A refusal therefore skipped the outer rollback and spent the chamber and grit without a call to delivery. Simply moving the flag left a second window after removal or while writing the allowance.

E4 `4a5582a256ca5fb5af5e0325e1137890316b9c4a` now checks the original paid record and completes both reversible writes before setting the flag. A refusal leaves the layer alone. If it was removed, recovery uses the original context and deadline, verifies the record, and removes a new allowance marker. It preserves the original reload expense. A failure after delivery begins still spends the shot.

The focused `gun-chemist.dead-shot-commit` test injects a refused removal, a throw after removal and a throw after writing the marker. It checks marker state, record identity by value, whether a reattachment was necessary, one successful retry and exactly one prior debit across both attempts. The earlier native probe failure, expiry in flight, miss, misfire and post-delivery controls remain attributed to c11 062213. The new native observer adds failures during the carrier and marker operations.

## One equipped item (F28)

The c9 two-item loop and c10 fix are separate from this hypothesis. The single-item availability path checks permission to fire. The factory also checks chamber state and whether a legal automatic reload can replace the order. The disagreement in code does not establish repeated scheduling in game. Production behavior is unchanged pending reproduction.

The new `gun-chemist-single-brain` scenario spends the last available supply and samples actual availability queries, offers, factory calls, null results, rejections, cooldowns and attack rolls for 3.5 seconds in each setting. It keeps the same item for ordinary and legal automatic recovery. The observer separates actual null results from queued replacements and counts resumed attacks. Compare rejected-order log lines with each interval and the valid replacement count.

## Existing characters and module settings (F29)

Class progression already grants one obligatory Repeat Fire choice at Alchemist level 6 alongside the ordinary discovery. The selector references registered blueprints directly. Its combat-feat alternative requires a Rapid Reload choice. Turning off new Gunslinger content hides the public catalog. Following the [module boundary](../../../planning/FEATURE-MODULE-BOUNDARY-INVENTORY.md), an existing Gun Chemist keeps mandatory progression, including this single class award while the module is off. This is the proposed exception to the general new-choice rule. Howie retains the policy decision.

The retained c11 062019 row shows a completed level 6 with Enhance Potion and Rapid Reload (pistol). It does not cover an existing Rapid Reload holder. The additional fixture saves two level-5 heroes, one with a legal level-5 Rapid Reload choice. It asks the native controller to commit level 6 with the module on, off and back on. It checks the parameter of the alternate Weapon Focus pick, the discovery, the two fact counts, and the independent catalog for ordinary Alchemists.

## Immutable observations

The reader checked the SHA-256 of the original c11 review archive, the raw evidence against the archived bytes and recorded hash, and the corresponding session summaries. Both original outcomes and both reassessments pass.

| Session on 15 Dec 2026 UTC | Discriminating observation | Original harness result SHA-256 |
|---|---|---|
| GC01 061848 | On re-entry the same owner retained the receipt. There were no new grants, bound starter or stock deltas. Return counts were one Flare recipe and one Dragon’s Breath recipe. | `e3483056f33c425dc02cde68bc96e2b689babdcbaf1ded54950781cc5e36a44c` |
| GC08 065332 | With Weakness selected after loading, the target failed Will against DC 20 on an observed natural 10. The four flags were exactly `[false, true, false, false]`. Only Feeble Body applied. The fixture modified the bonus and left the die roll to the game. | `a73d46799c9c58750d580198f445a838d4a5bd74ab15176645b2e9695a8c56a1` |

## Scope and limits

The [original c11 review](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/tree/4f09f4a3d5ba595bdd8c0d922b2f89ffb6e092b6/docs/evidence/gun-chemist) preserves the original 27 sessions, including failures, and earlier products and observers. No claim is made for staffed merchant dialogue, calendar restock, a standalone Extra Discovery provider, physical controller input or Quick Draw alone. Visual approval and the proposed adaptations remain with Howie.

## Frozen alpha package

| Input | Identity |
|---|---|
| Base | `b3fb6745c986272083f8a6410c15573d49150eb8` |
| Producer and observer source | `ec06aa5e6137294f11e30524eb7f74275e52d1a8` |
| Package SHA-256 | `498d8279f13f38111559689b6697d4161b3277c7b6d76fceb221f25119264dbc` |
| Product DLL SHA-256 | `6d825d6fd7e30e98a42901ae5f1735ce8ad2b73276598d42c50be128ac24c57f` |
| Product MVID | `744ab632-2a36-4c75-afe3-9ba87cfe81e8` |
| Development receipt SHA-256 | `0453d33631895d3ed0a5f4aca55c5ca46b7e6cd93bdf0c4f9a989466badb30a5` |
| Separate observer DLL SHA-256 | `f034bd1e0e49f33c24353ee1be8adf28e817c4f5e01fd4e55739581b25fd433c` |

The 309-second `Build-Local.ps1` run used purpose `gun-chemist-e7-c12`, the pinned private reference bundle, the repository loader pins and filter `gun-chemist.;dead-shot;empty-command.;firearm-use;firearm-shot-restricted;automatic-attack;rapid-reload;dual-reload;auto-reload;model-d;tenebrous-depths`. All 125 selected tests of 3,419 passed. The compiled loader check, strict package validation and ten packaged icon hashes passed. All 7,957 baseline blueprint entries matched, with 55 additions and 8,012 total. The ZIP contains one DLL, the mod itself.

**Native checks outstanding at alpha cut.** The shared runtime is on hold for verified recovery of an unrelated transaction. No new game process was launched. The new F22 injected controls, F28 reproduction and recovery, and F29 level-6 matrix are unverified in game. Do not count the observer build, package checks or the earlier c11 sessions as those passes.
