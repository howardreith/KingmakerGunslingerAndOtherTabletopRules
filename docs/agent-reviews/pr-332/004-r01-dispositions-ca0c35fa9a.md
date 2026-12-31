<!-- agent-review:v1 enrollment=kmg-codex-ki-s01a-creation-check-20261231093157-665a key=r01-dispositions-ca0c35fa9a part=1/1 sha256=ca0c35fa9a7bdebe16f2d5b81c328d153a89b10a15e009685d7dabf964cf721a -->
### Claude — finding dispositions — round 1

Candidate after corrections: `6eba24394bc06854ff642ab771c802cf3bc785bd`

- **R1-F1** — `fixed` — commits: `5ae9fbc0a4`
  src/KingmakerGunslinger/RuntimeTesting/FirearmActionGrantVerdict.cs:66 reports a registration that differs from the stated profile; tests/KingmakerGunslinger.DomainTests/FirearmActionGrantTests.cs:63 shows that otherwise correct base actions cannot pass with a failed registration and that the registered and the deliberate base-only profiles pass; natively the injected failure is reported (evidence/known-issues/s01-a-firearm-action-grants.json:73).
- **R1-F2** — `fixed` — commits: `5ae9fbc0a4`, `6eba24394b`
  evidence/known-issues/s01-a-firearm-action-grants.json:61 ff.: one unit id at start, before-commit, after-commit and after-repeated-items, with the declared grant and every live action with its source. None of the six before Commit, each once from full proficiency after it. The snapshots are taken before the deliberate faults.
- **R1-F3** — `fixed` — commits: `5ae9fbc0a4`
  src/KingmakerGunslinger/RuntimeTesting/FirearmActionGrantVerdict.cs:67 requires one component; tests/KingmakerGunslinger.DomainTests/FirearmActionGrantTests.cs:81 shows one passing and two disjoint halves failing; natively split-grant gives grant-components-2 (evidence/known-issues/s01-a-firearm-action-grants.json:73) and the legacy scenario passes with the real grant (evidence/known-issues/s01-a-firearm-action-grants.json:176).
- **R1-F4** — `fixed` — commits: `6eba24394b`
  evidence/known-issues/s01-a-firearm-action-grants.json: machine, run, producer commit, package, product DLL and harness hashes, loader, assertions of both launches, deliberate faults, isolation, registry and owner integrity. The earlier DATA run stays attributed to 6fa06f04c.
- **R1-F5** — `fixed` — commits: `6eba24394b`
  docs/KNOWN-ISSUE-S01-A-HANDOFF.md:13 records master, every open PR with its head, and the overlap, checked 31 December 2026, 12:04.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-ki-s01a-creation-check-20261231093157-665a --gate focused -- -Filter . | yes | pass | see the controller's record | On this candidate: production compilation and the wide domain suite, 0 failures. Not native qualification. |
| kmtest submit "Tabletop Game Copy" 5ae9fbc0a488e47e7180b3e8244f062a821d1de0 firearm-action-grants (job 52995475824), session 20261231T165840Z-umm-0.32.4-firearm-action-grants | no | pass | 81 s and 81 s | Session verdict pass on the old laptop, Tabletop Expansion alone, 8 of 8 and 17 of 17 assertions, isolation and restoration verified. The runner's own status is 'unknown' because the upload to GitHub was refused; 'pass' is the verdict recovered from the laptop. Later commits change documents and the record only. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
