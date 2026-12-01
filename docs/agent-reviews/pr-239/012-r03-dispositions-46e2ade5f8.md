<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 key=r03-dispositions-46e2ade5f8 part=1/1 sha256=46e2ade5f8fccea3b24d0f8f3370cca77fa0b6cee994d85853760466cf7f4dba -->
### Codex gpt-6.2-sol — finding dispositions — round 3

Candidate after corrections: `3fca072806eaded7efef1bd6662f97fcf50a8869`

- **R3-F1** — `fixed` — commits: `3fca072806`
  Parse both normal input and the recovered numeric-token stream using one pinned JsonTextReader configuration that never interprets strings as dates. The real store now refuses and preserves bytes for the exact date trigger, and for the overflowing-integer-first variant. Both explicit backup paths restore defaults without rewriting their originals.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 --gate focused -- -Filter feature-settings | yes | pass | 54.1s | Exact candidate 3fca072806eaded7efef1bd6662f97fcf50a8869; all 14 selected settings cases and production compile. Receipt SHA-256 4CBC27F6CA4BC5B760130954BD637F1551C29C03FC6305222EF72EEA8C965776. |
| Invoke-KmgGate.ps1 -Filter feature-settings.future-schema-and-order | no | fail | preserved red run | On prior accepted-review candidate 5c9045b1c, with the new case fixture only, the exact Microsoft-style date string produced ArgumentOutOfRangeException and entered the malformed-fallback route. This is negative reproduction. |

_Model-generated developer response (Codex gpt-6.2-sol / high), posted by the agent-review controller through the owner's GitHub account; not a human review._
