# Tabletop Added Rules v0.0.204

## Tabletop project closeout

- **No gameplay change.** The shipped source, assets and blueprints are identical to v0.0.203. Only the version
  number differs, so the mod plays exactly as v0.0.203 did, including the Salamander tail and Babau changes from
  that release.
- This release closes the Tabletop remediation project on the owner's acceptance of Sprint 6. It carries the
  qualification and closeout records merged after v0.0.203.

## What Sprint 6 established

- **Qualification of v0.0.203** ([pull request #264](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/264)).
  The selected release matrix found no blocking regression on the published v0.0.203 bytes:
  - the release smoke passed 11 of 11 launches under UMM 0.31.1;
  - a summon cast, saved, loaded in a fresh process and left to expire kept its expiry time and left an
    unrelated unit and buff untouched, under UMM 0.31.1 and on the owner's UMM 0.33.0 profile beside Call of the
    Wild, CraftMagicItems, KingmakerBugfixes and RacesUnleashed;
  - for eight moving Salamanders at 1280×720, frame times stayed inside the pre-registered limits. The median
    moving frame was 0.05–0.10 ms above v0.0.202, which does not show the trail cost to be zero;
  - across repeated summon and despawn cycles, no tracked unit or object outlived its despawn.
- **Closeout** ([pull request #265](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/265)).
  All 84 register records have a disposition: 72 are closed for their stated scope and 12 are carried forward as
  owner choices, historical incidents that need exact inputs, or narrow evidence questions. One carried-forward
  item has a recorded reproduction: NEW-09, a visible pistol bolt that can appear detached from the muzzle
  (Sprint 2). It awaits an owner presentation decision and was not retested.

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 released blueprint
  identities, so existing saves and hotbars are unaffected.
- The native observations above were made on the published v0.0.203 package, not on this one. This package
  differs from it only in its version stamps. Installation into a live game was not tested.
- The [Sprint 6 owner packet](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TABLETOP-S6-FINAL-OWNER-PACKET.md)
  and the [closeout audit](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TABLETOP-S6-CLOSEOUT.md)
  list the evidence and its limits.
