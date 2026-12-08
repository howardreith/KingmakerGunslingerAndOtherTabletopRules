<!-- agent-review:v1 enrollment=kmg-codex-dual-pistols-20261206123209-ddec key=r07-dispositions-a4745eaf7c part=1/1 sha256=a4745eaf7cfda3f52a20aaba117ef69f24a4eec6c25afd5941cb565e1d63ff4b -->
### Claude — finding dispositions — round 7

Candidate after corrections: `0c2a80689d1b9969559e94fc7d33081a4c4c5612`

- **R7-F1** — `fixed` — commits: `0238c91af`, `b0285d021`
  An order of a bound action (deeds, Quick Clear, Lightning Reload, Repair) given while the caster holds a lone firearm that is not an early pistol now records that exact firearm (it is not bound, so single-firearm delivery is unchanged), and the pre-action check cancels the order before it acts, before the native action charge, if that firearm is no longer held; a lone early pistol is bound as in round 6, and Reload Firearm keeps its plan binding. Native s5u r8, real-time combat with the hands view in combat (the unit's own combat join), ordinary cooldowns: an explicit Swift Lightning Reload ordered for an empty lone musket, then a switch to the weapon set of two early pistols (A empty, B loaded; A's price would also be Swift with loose ammunition) -> started, not acted, Interrupt (dual.order-cancelled), no swift charged, round allowance unused, musket, A and B unchanged, ammunition unchanged; the set change's own 3.0 s move charge appears as the order starts and is recorded separately. Kept-musket control -> acted, swift charged (6.0 s), musket loaded (loose 4 -> 3), allowance used. The same rule for Quick Clear (Move): ordered for a Broken musket, then the switch (pistol A Broken) -> the set change charges 3.0 s move, the order waits for it and is then cancelled before acting with no new charge, grit 5, musket and A still Broken; control -> acted, move charged, musket cleared, grit 5 -> 4. An earlier run (s5t) had the hands view out of combat, so its set change was uncharged; the order results were the same. docs/DUAL-PISTOLS-ACCEPTANCE-LEDGER.md (Round 8 observations); docs/DUAL-PISTOLS.md.
- **R7-F2** — `fixed` — commits: `0238c91af`
  The turn-based Dead Shot fixture text now says the order is given and the pistol replaced before the actor's measured turn, with its combat state recorded as observed (inCombatWhenReplaced), instead of claiming the replacement was out of combat. The ledger already described it as before the measured turn.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-dual-pistols-20261206123209-ddec --gate focused -- -Filter dual-pistols | yes | pass | 2.7s | Controller-run focused gate on 0c2a80689: production compilation plus the dual-pistols.* domain cases. Complete suite and packaging deferred by policy. |
| scripts/Build-Local.ps1 -DevelopmentPurpose dual-pistols-s5t, dual-pistols-s5u | no | pass | about 12 min each | Development candidates, not release candidates. |
| scripts/compatibility/loader-compat/Invoke-LoaderCompatSession.ps1 -LoaderProfile owner-0.33.0 -Session dual-pistols-r8 (s5t, s5u) | no | pass | about 4 min each | Authorized disposable game copy, Kingmaker 2.1.7b; synthetic fixtures; the copy restored and owner saves and installation verified unchanged. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
