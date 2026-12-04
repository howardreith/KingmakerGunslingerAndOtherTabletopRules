# Tabletop Added Rules v0.0.201

## Visible buff icons and summoned-creature model refinements

- **Buff icons:** six buffs that showed a blank portrait icon now have one.
  - Deadeye Armed uses the art of the Deadeye ability that arms it.
  - Falling Petal's AC bonus uses the Wakizashi sprite.
  - The four Bleeding Wound effects (HP, Strength, Dexterity and Constitution) each get their own emblem: a heart and pulse, a flexed arm, a boot and a rib cage.
- **Kyton (Chain Devil):** the summoned Kyton's face is now seated properly in its head. Its chain attacks, contacts and creature rules are unchanged.
- **Lillend:** the summoned Lillend's wing feathers now overlap into fuller vanes, replacing the comb-like edge that showed during movement.
- **Bearded Devil:** the summoned Bearded Devil now raises its glaive while walking, so the blade no longer passes into the ground. Its reach and attacks are unchanged.
- **Giant ants:** the Worker, Soldier and Drone keep their existing stance and rig. Each was checked against the game's animation constraints.

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 released blueprint identities. This release adds no new identities, so existing saves and hotbars are unaffected.
- The icons and model changes were tested in an isolated copy of Kingmaker before release. That covered the native portrait slots and tooltips, a cold load with the modules off and on, and matched daylight, interior and walking views. Testing also covered cleanup of the summoned creatures. The owner approved the technical result and this release; the visual choices stay open for later refinement. The [Sprint 4 owner packet](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TABLETOP-S4-FINAL-OWNER-PACKET.md) lists the retained evidence. [Pull request #253](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/253) links the review history for each change.
- Turn Undead from v0.0.200 is included unchanged.
