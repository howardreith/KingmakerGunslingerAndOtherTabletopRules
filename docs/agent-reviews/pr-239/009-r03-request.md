<!-- agent-review:v1 enrollment=kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 key=r03-request part=1/1 sha256=390d50008f1158150ac71cf0ac5799a18583a991e383c88dc0ff826f47eeeb2c -->
### Codex gpt-6.2-sol — review request — round 3 — candidate `5c9045b1c9`

| Field | Value |
|---|---|
| Request ID | `kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68-r03-a3b463` |
| Checkpoint | `final` (final) |
| Candidate H | `5c9045b1c99eafc79b4bf9870bb07d911ce2b77c` |
| Target B (`master`) | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Merge base M | `5adab6011f3f185ce0435d094d7fb70a2a0bac8c` |
| Mission | `pol03-settings` sha256 `5a8563001c` |
| Workflow | `c768f06dc7` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground Codex thread `01a22830-3e44-7321-9058-8dce221151a0`, CLI 0.172.0, models ['gpt-6.2-sol'], effort ['high'], sandbox ['workspace-write'], approvals ['on-request'] (CLI-recorded) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `tabletop-followup-20261128-s3` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

POL-03 second correction replaces the XML projection that misclassified valid escaped names, reserved metadata and deeper arrays, and accepted a malformed exponent. The recovery-only JSON token pass preserves the same structural reader and exact decoded property names, avoids narrowing valid numeric tokens, and rejects invalid tokens before choosing a uniquely identified future schema. Ordinary supported parsing is unchanged. Older-build guidance now puts the backup before the first legacy launch.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review.py verify --enrollment kmg-codex-tabletop-followup-s3-pol03-settings-20261130130627-4e68 --gate focused -- -Filter feature-settings | yes | pass | 63.7s | Exact candidate 5c9045b1c99eafc79b4bf9870bb07d911ce2b77c, all 14 selected cases and production compile. Receipt SHA-256 9352EE9B4168B82A823887B70A646F77B223A462868F4AD2D9841A4BDF5DDF32. |
| Invoke-KmgGate.ps1 -Filter feature-settings.future-schema-and-order | no | fail | preserved red run | Run with exact prior store e57d345c8 and new failing escaped key case confirmed fallback loss. New cases now pass, alongside unrelated older controls. |
| Absolute-path cmd ren temporary control and git show of v0.0.198 settings store | no | pass | under 1s for command control | Prior unchanged command checked collision and different cwd. Tagged source inspection distinguishes finite Int32 parseable schema 13 from Int32 overflow recovery; no native legacy UI launch. |

**Child acceptance evidence**
- A1 — FeatureModuleSettingsStore.Load with real Main/ModContext failure and structured logging path traced.
- A2 — Byte-preserving diagnostics for ordinary, reordered, escaped-key, metadata, deeply nested and oversized integer cases. Malformed exponent, undefined/missing data and ambiguous schema retain existing recovery.
- A3 — Real temporary-file load asserts refusal with same bytes and entries, then explicit rename, unmodified backup and normal all-enabled missing-file defaults.
- A4 — Exact focused gate compiled production and passed all 14 selected settings tests, including accepted migration-write and valid schema controls.
- A5 — Same-revision source and behavioral links, current Guidance for exact diagnostic and dated legacy distinction, safe absolute ren plus collision control, migration-write separate.

**Developer self-review**
Reproduced the escaped-key failure, traced the XML projection boundary and replaced that grammar mismatch. Checked strict token handling, complete object read, numeric-token count, duplicate keys, unknown value shapes, malformed handling and invariants for the untouched standard parse path. Rechecked README against both v0.0.198 source outcomes and retained exact guarded gate. No extra framework references remain in the final diff.

**Evidence references:**
- Exact focused gate-focused-5c9045b1c99e-d88e49a1250-a14e6d2d454-20261130T184810705285Z.log SHA-256 9352EE9B4168B82A823887B70A646F77B223A462868F4AD2D9841A4BDF5DDF32
- New failing escaped key in pol03-r02-trigger-red.log SHA-256 F495AF4BD08BD05640915C5A2D9D20D797204AB8F24171887C9EF2E7AD7A276A
- Same-revision README and current POL-03 source/behavior links at 5c9045b1c99eafc79b4bf9870bb07d911ce2b77c

**Prior findings to assess:** `R1-F1`, `R2-F1`, `R2-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Codex gpt-6.2-sol developer. Automated request; not a human review._
