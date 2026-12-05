# Tabletop Added Rules v0.0.203

## Salamander tail movement and Babau readability

- **Salamander:** the summoned Salamander's tail now trails behind it along the path it has walked, as a serpentine coil, instead of waving in place. When the Salamander reverses or turns sharply, the old stretch of tail folds aside into a U, so the tail does not pinch or snap across itself. The tail blends into and out of its slap without the earlier snap at the end, and it scales with the creature's size. Speed, reach, collision, targeting and attacks are unchanged.
- **Known clipping on the Salamander's attack:** the tail-slap's authored whip briefly drives the coil below the ground (eight frames in the tested captures). When the game plays its longer attack variant, two coil points dip below the ground again for 21 frames in the tested captures. The owner accepted both.
- **Babau:** the summoned Babau's skin is brightened by a factor of 1.6 with its colours kept, so it no longer reads as near black in dim interiors. Scene lighting is unchanged.
- **Unchanged after review:** the Viper and Constrictor keep their current rigs. The Vrock, Nalfeshnee, Bone Devil and Shadow Demon keep their current wing presentation. Kyton chains and the other flyers are unchanged. Hovering and targeting near large summoned demons are unchanged.

## Owner decisions

- The owner accepted Sprint 5 at the integration head `7dcdf720e` ([pull request #262](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/262)).
- **Salamander:** the trail and fold are accepted, including the documented whip and long-strike clipping.
- **Viper and Constrictor:** the existing rigs are retained.
- **Chest-wing creatures:** the existing presentation is retained. The Vrock and Nalfeshnee were observed in the game; the Bone Devil and Shadow Demon share their construction and were not run.
- **Babau:** the 1.6 gain is accepted.
- **Crowd hover:** the current behaviour is retained.

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 released blueprint identities. This release adds no identities, so existing saves and hotbars are unaffected.
- **Tested turning cases:** in the repository's C# test fixture, a 9 m walk out and straight back was replayed at 10, 5 and 2.5 cm of travel per update. No tail segment shrank below 0.43 of its length, and no tail point moved more than 0.24 m in one update. A sweep of reversals placed at eight points along the tail's wave, back-to-back 4 m reversals, and corners from 90° to 165° kept every segment at or above 0.35 of its length at the same three cadences. One straight reversal in the game at normal speed measured 0.397 and 0.219 m. Other paths, cadences and frame rates were not tested.
- **Where the game evidence comes from:** the Salamander, flyer, Babau and crowd observations come from guarded runs of the four Sprint 5 development builds in isolated copies of Kingmaker under UMM 0.31.1. Their last runs used producer commits `4f6f1d134`, `4389d76a1`, `dcd955278` and `0e3f43c01`. They were not repeated on this release package, and installation into a live game was not tested. The combined Sprint 5 source passed the complete domain suite (3,299 of 3,299) before integration. The [Sprint 5 owner packet](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TABLETOP-S5-FINAL-OWNER-PACKET.md) lists the measurements, the retained evidence and its limits, and the playable reversal clip.
- The Turn Undead changes from v0.0.202 are included unchanged.
