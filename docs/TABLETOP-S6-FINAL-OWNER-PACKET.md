# Tabletop follow-up Sprint 6: final owner packet

## Recommendation

**Close the project on the published Sprint 5 release, v0.0.203.** Neither a corrective release nor a
named blocker is needed.

- The release players received was qualified on its own public bytes. All eight matrix checks passed,
  and the cost comparison against two runs of the prior stable build was conclusive.
- No check exposed a regression, so nothing needs correcting or republishing.
- Every one of the 84 register records now has a disposition. The 12 that stay open are owner choices
  about current behaviour, historical incidents that need exact inputs, or narrow evidence questions.
  None is a known current defect with a reproduction.

Closing needs only the two record PRs below. That is an evidence-only closeout on the existing release:
no publication, no new package, no live deployment.

## PRs and exact commits

| Item | Identity |
|---|---|
| Released bytes qualified | `v0.0.203` → `a2f332b9e11af7ae9b951cf4cf11ac13a15be31d`; `KingmakerGunslinger-0.0.203-tabletop-followup-s5.zip` SHA-256 `159de9a0152828db0dfbf0b8adbba410116afa927e982b4df674c6d1ba4372bd`; DLL `5a393c764300a6100f36ef09b4224817435355c2dd24dc87f78449616176d32d`, MVID `36e3b5f3-3125-478b-8169-4ddba686b227` |
| Later master commits | None (`origin/master` = tag commit throughout) |
| PR 1, qualification | [#264](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/264), branch `codex/tabletop-followup-s6-qualification`, head PR1_HEAD |
| PR 2, closeout (stacked on PR 1) | PR2_LINK, branch `codex/tabletop-followup-s6-closeout`, head PR2_HEAD |
| Final composition verified | PR2_HEAD (PR 2 contains PR 1 by merge) |

Neither PR changes product source. PR 1 adds:

- the harness probes and their pure measures with domain tests;
- three guarded session files;
- the v0.0.202 and v0.0.203 historical-release records;
- the qualification record and committed evidence extracts.

PR 2 adds the closeout audit, register dispositions, a known-issues entry and this packet.

## Results

| Check | Result |
|---|---|
| Q1 release identity | Pass. ZIP = `SHA256SUMS.txt` = manifest, DLL and MVID measured, source stamp = tag commit, accepted head `7dcdf720e` an ancestor of the tag |
| Q2 release smoke on public v0.0.203 (UMM 0.31.1) | Pass, 11 / 11 launches. Covers startup, settings across a restart, firearm save and fresh-process reload, creation, level-up, paper cartridges, and native casts of six summons |
| Q3 summon lifecycle: cast, save, fresh-process load, native expiry | Pass on v0.0.203 and on v0.0.202. Summoner and lifetime kept; Salamander presentation re-attached after the load; both expiries on time; independent unit and buff untouched |
| Q4 Q3 beside providers (UMM 0.33.0, Harmony 2.3.6 + CotW, CraftMagicItems, Bugfixes, RacesUnleashed) | Pass |
| Q5 moving eight-Salamander group | Pass, conclusive. Moving-frame median 13.84 ms against 13.70 and 13.49 on v0.0.202 (limit 14.23); first motion 132.5 ms against 134.4 and 134.8 (limit 162.8) |
| Q6 ten summon/despawn cycles | Pass. Product-owned Salamander objects at zero after every despawn; no surviving units; growth inside every limit |
| Q7 complete suite and complete harness | SUITE_FINAL |
| Q8 restoration | Pass for all nine guarded sessions, including a failed first attempt; three isolated copies removed by receipt; no lock, journal or game process left |
| Independent review | REVIEW_SUMMARY |

Native observations name the public bytes that produced them (section 6.1 of the
[qualification record](TABLETOP-S6-QUALIFICATION.md#6-results)). Sprint 4 and 5 observations keep their
original development-build attribution.

## Consequential residuals

1. **Managed-heap tendency (new in Sprint 6).** Across nine summon/despawn intervals, v0.0.203's managed
   heap grew 5.3–6.3 MiB, against 4.4–5.4 MiB on v0.0.202. That is inside the pre-registered limit but
   higher than every baseline launch: about 33 KB per Salamander summon. No cause was found in the
   Sprint 5 source. A player is unlikely to notice it; a long soak is what would show whether it keeps
   growing.
2. **Native coverage is the named scope.** Natively exercised: Salamander and Babau (lifecycle and cost),
   the six summons of the smoke, one fixture, UMM 0.31.1 and 0.33.0, and the four-provider stack. The
   rest of the roster is source evidence. UMM 0.32.4, the owner's twelve-mod stack, turn-based mode and
   gamepad were omitted with reasons.
3. **Historical incidents keep their exact-input requirements.**
   - REP-05: Quick_6.zks and Quick_5.zks with their hashes, the 20260820 run directories, the stack, DLC
     and loader.
   - REP-06: the original 2,680,892-byte `output_log.txt` with its companions.
   - LIM-02: an admitted Earth, Griffon or Bebelith save from the named version ranges.
   - A new reproduction can establish a current defect but not a historical cause.
4. **Evidence questions still open:** VER-02 G5 party exit and the missing Impatience buff; NEW-11's
   controller learning seam. No player-visible effect is established for any of them.
5. **Delivery checks.** The historical v0.0.198 published-byte smoke remains unexecuted and distinct; the
   new v0.0.203 release smoke passed. The live installation was never checked: it is outside the
   authorization.
6. **Repository seal after merge.** Merging PR 1 adds files under `scripts/`, so master's v0.0.203
   repository wrapper refuses until the next version-bump PR updates the seal. The same happened after
   #262 merged and before #263 updated the seal. Nothing has to be published to close the project.

## Decisions

**Needed to finish: none beyond accepting and merging #264 and PR 2.** Those records close VER-03 for its
selected matrix.

**Optional backlog (not blocking closeout).** These are owner choices about released behaviour that
works as built:

- From Sprint 2: NEW-05 Deadeye rearming, NEW-07 distance convention, NEW-08 Steady Aim with Deadeye,
  NEW-09 projectile origin, and the DEF-01 grit-indicator consistency.
- From Sprint 3: NEW-10, replacement-book Powerful Change eligibility.
- From Sprint 4: aesthetic approval of the six NEW-04 icons and the VIS-09 Lillend, Bearded Devil and
  Kyton versions.

Each has options and a recommendation in its sprint packet; [closeout section 2.1](TABLETOP-S6-CLOSEOUT.md#21-owner-decisions-on-current-behaviour-sprints-24)
lists them. Choosing to change any of them is new work, and it would need its own release authorization.
