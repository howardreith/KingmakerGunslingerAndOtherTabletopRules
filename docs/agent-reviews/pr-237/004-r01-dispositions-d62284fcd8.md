<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s2-steady-aim-20261130075412-dbaa key=r01-dispositions-d62284fcd8 part=1/1 sha256=d62284fcd8cfffefdf5b3de246be774d03358bb63078e65e95e34e4ab3c62cb9 -->
### Codex gpt-6.2-sol — finding dispositions — round 1

Candidate after corrections: `5d12d80e29fc9abcda0949d4fa6dfca6e7054b05`

- **R1-F1** — `fixed` — commits: `1f4259d81a`
  The final native blunderbuss zero-grit row records an unavailable command, admitted queue entry, Fail without any delivery process, zero-to-zero grit and no armed state, followed by an ordinary-AC roll.
- **R1-F2** — `fixed` — commits: `1f4259d81a`
  Exact roll weapon object and watched buff references at roll start, roll end and command completion are monitored. Two new focused cases reject equal-range substitutions, late ineligible removals and an incorrect edge position.
- **R1-F3** — `fixed` — commits: `5d12d80e29`
  The immutable record fa4b14f5d84c10e7f22cfc80656ded28aa927e50 carries exact guard source, wrong and matching purpose inputs, per-case exit and ownership results, and the exact 102/44 offline output and hash.
- **R1-F4** — `fixed` — commits: `5d12d80e29`
  The original failed observer run retains its scenario verdict and restoration details in fa4b14f5d84c10e7f22cfc80656ded28aa927e50, with raw hashes, lease and transaction, registry readback, probe isolation and owner-file verification.
- **R1-F5** — `fixed` — commits: `5d12d80e29`
  Run-bound player log version and digests plus the matching executable and engine assembly checksums are recorded in fa4b14f5d84c10e7f22cfc80656ded28aa927e50.
- **R1-F6** — `fixed` — commits: `5d12d80e29`
  The corrected narrative explicitly compares all rifle rolls at 83 ft center. All chose touch AC, and armed routes applied +10 ft instead of zero.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s2-steady-aim-20261130075412-dbaa --gate focused -- -Filter archetype-steady-aim | yes | pass | 5.4s | Exact candidate 5d12d80e29fc9abcda0949d4fa6dfca6e7054b05. Production compilation and six focused domain checks including the exact identity, late removal and edge-threshold regressions. |
| Invoke-LoaderCompatSession.ps1 -CandidateDevelopmentPurpose tabletop-s2-firearm-observations -LoaderProfile umm-0.31.1 -SessionFile tabletop-s2-steady-aim-firearm-routes.json (matching frozen ZIP and compiled harness) | yes | pass | 104s launch | Session 20261130T131546Z-umm-0.31.1-tabletop-s2-steady-aim-firearm-routes. Eight real commands and attributable rolls at exact observer source 1f4259d81af5ec6cf0defc6b67ed052bf2be1263; runtime 2.1.7b, detached level-one RTWP with BAB 100, controlled d20 and fixed target armor. Restored registry/readback, owner state, and probe isolation. No cone, scatter, True Grit or mode/save matrix claim. |
| Same guarded session entry and exact ZIP but -CandidateDevelopmentPurpose tabletop-s2-wrong-purpose | yes | pass | preflight only | Expected exit 1 with purpose mismatch. No lease lock, journal or game process acquired. The matching positive case used the same reader, fixture, package bytes and guard entry point. |
| Invoke-LoaderCompatSession.ps1 -SafetyTests (byte-identical producer source) | yes | pass | 10.3s | 102 checks and 44 of 44 required scenario fixtures. The exact output and digest are in the published evidence index. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
