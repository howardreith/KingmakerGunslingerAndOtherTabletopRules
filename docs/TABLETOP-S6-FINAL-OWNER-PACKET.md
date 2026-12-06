# Tabletop follow-up Sprint 6: final owner packet

## Recommendation

**Close the project on the published Sprint 5 release, v0.0.203.** Neither a corrective release nor a
named blocker is needed.

- The release players received was qualified on its own public bytes: Q1–Q6 and Q8 passed there. Q7, the
  complete suite and harness compile, is an offline check of the final composition of both PRs (results
  below); closure rests on it as well.
  - The cost comparison that counts is the third. It used matched resolution and camera, thresholds committed
    before the candidate, and a repeat of the prior stable build that drifted within tolerance.
  - The first round's Q3–Q6 verdicts were withdrawn after an independent review.
  - The second round's cost judgement was voided when an unmatched camera surfaced.
- The selected release matrix found no blocking regression, so nothing needs correcting or republishing.
- Every one of the 84 register records now has a disposition: 72 closed for their stated scope and 12
  carried forward. The 12 are owner choices about current behaviour, historical incidents that need exact
  inputs, or narrow evidence questions. One of them, NEW-09, has a recorded reproduction: Sprint 2 captured a
  visible pistol bolt 1.81 m from the muzzle despite the intended renderer suppression. It is a presentation
  mismatch awaiting an owner decision and was not retested on v0.0.203. No other carried-forward item has a
  current reproduction.

Closing needs only the two record PRs below. That is an evidence-only closeout on the existing release:
no publication, no new package, no live deployment.

## PRs and exact commits

| Item | Identity |
|---|---|
| Released bytes qualified | `v0.0.203` → `a2f332b9e11af7ae9b951cf4cf11ac13a15be31d`; `KingmakerGunslinger-0.0.203-tabletop-followup-s5.zip` SHA-256 `159de9a0152828db0dfbf0b8adbba410116afa927e982b4df674c6d1ba4372bd`; DLL `5a393c764300a6100f36ef09b4224817435355c2dd24dc87f78449616176d32d`, MVID `36e3b5f3-3125-478b-8169-4ddba686b227` |
| Later master commits | None (`origin/master` = tag commit throughout) |
| PR 1, qualification | [#264](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/264), branch `codex/tabletop-followup-s6-qualification`, head `55cdf709ed256643e5a59195d4ac5de3af08f1a8` |
| PR 2, closeout (stacked on PR 1) | [#265](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/265), branch `codex/tabletop-followup-s6-closeout`. Its head is the commit that adds this filled packet: the verified composition below plus record text only |
| Final composition verified | `9985472ec02d7185d790d4e32220745a74c7b600` (PR 2 contained PR 1 `fbe448711` by merge). Every later commit on either PR changes documentation only: this packet, the closeout audit and qualification section 7.12 (owner-acceptance wording) |

Neither PR changes the shipped mod. PR 1 adds executable qualification tooling and its evidence:

- the loader-compat harness probes and their pure measures, with domain tests;
- three guarded session definitions;
- the v0.0.202 and v0.0.203 historical-release admission records;
- the analyzer and its replay, the qualification record and committed evidence extracts.

PR 2 changes documentation only: the closeout audit, register dispositions, a known-issues entry and this
packet.

## Results

| Check | Result |
|---|---|
| Q1 release identity | Pass. ZIP = `SHA256SUMS.txt` = manifest, DLL and MVID measured, source stamp = tag commit, accepted head `7dcdf720e` an ancestor of the tag |
| Q2 release smoke on public v0.0.203 (UMM 0.31.1) | Pass, 11 / 11 launches. Covers startup, settings across a restart, firearm save and fresh-process reload, creation, level-up, paper cartridges, and native casts of six summons |
| Q3 summon lifecycle: cast, save, fresh-process load, native expiry (second round) | Pass on v0.0.203 and on v0.0.202. Saved lifetime end = loaded end; Salamander presentation live before the save and after the load; removals +6.0 s (Salamander) and +1.8 s (Babau) after their ends on both builds; the independent unit and the same buff instance untouched |
| Q4 Q3 beside providers (UMM 0.33.0, Harmony 2.3.6 + CotW, CraftMagicItems, Bugfixes, RacesUnleashed) | Pass; `expectMods` passed for all six, no mod load error |
| Q5 moving eight-Salamander group (third round, 1280×720, fixed camera) | Pass. Moving-frame median 7.525 ms against 7.480 and 7.428 on v0.0.202 (limit 7.580); p95 9.20 against 9.18 and 8.98 (limit 11.10); first motion 402 ms against 409 and 416 (limit 472). Drift within Δ on every metric |
| Q6 ten summon/despawn cycles | Pass. In all 90 cycles no captured owned object or unit outlived its despawn; net object growth within the baselines' range; managed heap 5.68 MiB against 5.79 and 5.86 |
| Q7 complete suite and complete harness (offline, final composition) | Pass. Complete domain suite **3,304 / 3,304**, 0 failures, on `9985472ec` (74.3 s, 2026-12-06 03:51–03:53 UTC). The complete harness compiled under the strict build contract from tree `577cf627c`, which is the final composition's harness tree (DLL `3121644ff578…`, the bytes every third-round session loaded). The repository wrapper refuses, as expected: the v0.0.203 release seal allows only version files after its release base, and PR 1 adds three session files and the historical-release records under `scripts/`. Sprint 5 recorded the same refusal for its v0.0.202 seal; the next version-bump PR updates the seal (residual 7). The published tag and its asset remain verifiable |
| Q8 restoration | Pass for all 22 guarded sessions over three rounds, failed attempts included; every isolated copy removed by receipt; no lock, journal or game process left |
| Independent review | Read-only Codex reviews throughout; every substantive finding resolved. PR 1: the first-round review withdrew Q3–Q6 and shaped the second round; a pre-run harness review; two reviews of the 7.8 camera fixes; the final review at `be31ab445` and a verification pass, resolved in `a7b69a135` and `fbe448711` (wording, analyzer hardening that only adds refusals, re-judged `pass`; qualification section 7.11). PR 2: a review at `0d9683052`, resolved in `17498b48d`; the final review at `4774c47a1` and a verification pass, resolved in `9a6811262`, `67594e7ae` and `52c38e0df` |

Native observations name the public bytes and the harness that produced them (sections 6.1 and 7.10 of the
[qualification record](TABLETOP-S6-QUALIFICATION.md#710-final-results)). Sprint 4 and 5 observations keep their
original development-build attribution.

## Consequential residuals

1. **Trail cost small, not shown to be zero (new in Sprint 6).**
   - For eight moving Salamanders at 1280×720, v0.0.203's moving-frame median was 0.05–0.10 ms above the
     two v0.0.202 runs, about 1 percent of a 7.5 ms frame. That passes the pre-registered limit (baseline + 0.1 ms), which is an
     acceptance tolerance rather than a measured bound.
   - Larger groups, higher resolutions and slower machines were not measured. A frame-drop report with many
     Salamanders on a named machine would justify reopening.
   - The first round's managed-heap tendency was not observed again under the revised workload.
   - The accumulation cycles established cleanup under their out-and-back workload, in which trails rarely
     folded (1 of 90 candidate summons). Cleanup after repeated folds was not separately exercised.
2. **Native coverage is the named scope.** Natively exercised: Salamander and Babau in the lifecycle
   checks, Salamanders alone in the timing and accumulation checks, the six summons of the smoke, one fixture, UMM 0.31.1 and 0.33.0, and the four-provider stack. The
   rest of the roster is source evidence. UMM 0.32.4, the owner's twelve-mod stack, turn-based mode and
   gamepad were omitted with reasons.
3. **Historical incidents keep their exact-input requirements** (the exact hashes, run directories and fixture
   requirements are in [closeout section 2.2](TABLETOP-S6-CLOSEOUT.md#22-blocked-inputs)).
   - REP-05: Quick_6.zks and Quick_5.zks with their hashes, the 20260820 run directories, the stack, DLC
     and loader.
   - REP-06: the original 2,680,892-byte `output_log.txt` with its companions.
   - LIM-02: an admitted save from the named version ranges holding a living legacy Earth Elemental or
     Griffon, or a character carrying the Bebelith marker.
   - A new reproduction can establish a current defect but not a historical cause.
4. **Evidence questions still open:** VER-02 G5 party exit and the missing Impatience buff; NEW-11's
   controller learning seam. No player-visible effect is established for any of them. Separately, NEW-09
   keeps its Sprint 2 reproduction: a visible pistol bolt 1.81 m from the muzzle. If a player reports a
   detached bolt, that is this known mismatch, pending the owner's presentation decision.
5. **Delivery checks.** The historical v0.0.198 published-byte smoke remains unexecuted and distinct; the
   new v0.0.203 release smoke passed. The live installation was never checked: it is outside the
   authorization.
6. **Evidence history (disclosed).**
   - Review withdrew the first round's Q3–Q6 verdicts.
   - The second round's cost pass was withdrawn when one baseline launch turned out to have run zoomed in.
     The host is driven over remote desktop, and the native camera applied live mouse-wheel zoom.
   - Each correction is to the harness, the analyzer or the procedure. Through the third round, each was
     committed before the results it judges. After the results, the final review prompted analyzer hardening
     that can only add refusals. Re-run on the retained inputs, it gave the same `pass` (qualification section 7.11).
   - The voided values were seen before the third-round rules were set. They were not used to choose any
     threshold (section 7.8).
7. **Repository seal after merge.** Merging PR 1 adds files under `scripts/`, so master's v0.0.203
   repository wrapper refuses until the next version-bump PR updates the seal. The published v0.0.203 tag and
   its asset digest remain verifiable. The same happened after
   #262 merged and before #263 updated the seal. Nothing has to be published to close the project.

## Decisions

**Needed to finish: none beyond accepting and merging #264 and #265.** Those records close VER-03 for its
selected matrix.

**Optional backlog (not blocking closeout).** These are owner choices about released behaviour that
works as built:

- From Sprint 2: NEW-05 Deadeye rearming, NEW-07 distance convention, NEW-08 Steady Aim with Deadeye,
  NEW-09 projectile origin, and the DEF-01 grit-indicator consistency.
- From Sprint 3: NEW-10, replacement-book Powerful Change eligibility.
- From Sprint 4: aesthetic approval of the six NEW-04 icons and the VIS-09 Lillend, Bearded Devil and
  Kyton versions.

The linked records hold the evidence and the options. The Sprint 2 and Sprint 4 packets also give a
recommendation. The [Sprint 3 record](TABLETOP-S3-BROWN-FUR-COMBINATIONS.md) leaves NEW-10's eligibility as an
open decision without one. [Closeout section 2.1](TABLETOP-S6-CLOSEOUT.md#21-owner-decisions-on-current-behaviour-sprints-24)
lists them all. Choosing to change any of them is new work, and it would need its own release authorization.
