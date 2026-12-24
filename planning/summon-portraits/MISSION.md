# Restore recognizable summon portraits in turn-based combat

**Goal** · A player can tell which creature is waiting or acting, including when several summons share a turn order. The displayed portrait belongs to the exact spawned unit, preserves intentional overrides, and stays correct when a slot is reused or a save is loaded.

**Scope** · Tabletop Expansion, Expanded Summoning. Start from the assigned current branch. This brief is based on [v0.0.215](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/commit/54e396dacf00e4b44f5467d3422986e95f9eebab). Read [ART.md](ART.md) and [ACCEPTANCE.md](ACCEPTANCE.md) as part of this mission. Read current AGENTS.md, docs/VALIDATION-POLICY.md, docs/AGENT-REVIEW-WORKFLOW.md, docs/ICON-ART-GUIDE.md, docs/art/ICON-REFERENCE-INDEX.md and assets-source/original-icons/icon-catalog.json. Use current game, Harmony12 and UMM contracts. Preserve other work.

## Work in this order

1. Record the baseline, reconcile drift, and add an independent way to observe the actual initiative picture. Prioritize Movanic Deva. Isolate any wrong sprite, late override or stale binding before choosing a fix.
2. Repair confirmed tracker defects with the narrowest verified behavior. Keep functioning native and optional-provider portraits. The fallback art already exists for all 11 base native species.
3. Integrate the 27 supplied paintings, adjust framing and correct authoring metadata as described in ART.md. This work can proceed while waiting for a safe runtime slot. Keep each type of change easy to review.
4. Verify the shipped asset path, the published routes and the visible UI separately. Deliver a reviewable development checkpoint and an explicit record of what remains to be observed.

## Distinguish the three image paths

| Path | What exists at baseline | Intended result |
|---|---|---|
| Mod-owned units | 134 registered units. The builder assigns each a private portrait from its own creature icon. 133 are offered in 1,179 spell choices. | Retain 100 published paintings as framed. Reframe six and replace 27 procedural images used in 229 choices. Preserve hidden Stirge for old saves. |
| Game units | 29 choices offer 11 native units. The choice shows mod art. The spawned unit resolves its own small portrait. | Verify all 11. For confirmed missing or wrong pictures, use the corresponding existing painting only on the affected route. |
| Races Unleashed | Four optional spider species add 46 choices under the right conditions. | Preserve the provider's working images. Keep this route distinct from the mod's own Giant Spider. |

The base menus total 144 species and 1,208 choices. The eligible spider configuration totals 148 species and 1,254 choices. Repetitions, alignment templates and multiple creatures from one cast do not increase the species count. Preserve quantity, mechanics, assignments, spell icons for parents, class behavior, selection order, GUIDs, serialization and module-off behavior. No redesign of controls, summoned unit AI, balance, models, factions or visibility. Wall of Ice sections are outside the creature list.

## Reproduce the reported class of problem

In the UI look for **Deva, Movanic**. Its exact game unit `afe56099ff6046b40a359b7562c0424e` was recorded with `Empty_Portrait` in `planning/summon-playtest-repair/R3-STATUS.md`. A donor record alone cannot establish a present-day failure.

| Cast | Expansion source | Expected |
|---|---|---|
| Summon Monster VIII | `d24abd20c59240288f2acd7f7a77e080` | One |
| Summon Monster IX | `a2c344e3d8e2406ba61888c08f71a22f` | 1d3. Record the actual result. |

Compare with Astral Deva and Trumpet Archon, which clone that donor. Check a non-expansion cast of the same native unit as a negative control. Inspect Soul Eater and Frost Giant as controls for recorded native art. Inspect the other eight native species too. Use the actual unit GUIDs in the table data. Check whether a source ability is the displayed variant, a downstream cast, or an adapter. Eight registered Movanic routes come from Monster Tactician, Summoner, Master Summoner and Occultist, subject to availability.

Trace the live chain from the selected choice through any variant or execution ability to the actual spawn action, instance, custom portrait, UnitUISettings override, Blueprint.PortraitSafe, resolved `unit.Portrait.SmallPortrait` and the active `InitiativeTrackerPortraitZone.m_Picture`. Confirm the engine contract on the installed version. A pooled order view's `m_Portrait` can be stale and invisible. A menu picture, a sprite name or a matching blueprint alone cannot establish the displayed pixels. A valid resolved image and a stale displayed image indicate a binding problem. Repair the binding at its lifecycle boundary in that case.

## Rules for a targeted substitution

- Demonstrate a blank, placeholder, wrong species or stale binding. A different, correct image is acceptable. Preserve explicit user custom portraits and unit overrides. Avoid a universal replacement based only on a sprite name, unit type, donor, faction, ability prefix or display text.
- For game or provider summons, require the active module, a real summoned unit, an exact eligible origin linked to the cast, a matching spawn target and the expected instance at bind time. Use the installed active graph to resolve aliases and projections. Respect eligibility and source identity after reload. A provider-original ability also usable outside this route may be ambiguous. In that case preserve the original and report the limitation.
- Prefer a display-only, reversible override at the narrowest verified binding point. Handle refresh, rebinding, disposal and reload. Do not mutate shared blueprints, donor sprites, textures, provider definitions, unrelated scrolls, global portrait getters, save data or a permanent UnitUISettings override. Never let an ineligible unit inherit the last occupant's fallback. Fail safely to the engine when proof is incomplete. No per-frame scans or repeated texture creation.
- For optional spiders, test absent and eligible provider configurations where available. The four originals are outside the intake in `optional-spiders/<key>/`. Only promote an evidenced, attributable defect. If needed, document a separately scoped provider-only portrait asset, provenance, packaging and tests. Keep it outside the base 148-image manifest and avoid a hard provider dependency. If the packet is outside the developer's allowed paths, provide a precise operator handoff for the affected key. Do not import all four as a precaution.

## Source map

All C# paths below are relative to `src/KingmakerGunslinger/`.

| Start here | Check |
|---|---|
| `Summoning/ExpandedSummoningCatalog.cs`, `SummonVisibilityCatalog.cs`, `SummonNativeExpansionCatalog.cs`, `SpiderSummonerCatalog.cs` | Published roster, withheld choices, native origins and optional identities |
| `Blueprints/ExpandedSummoningIconBuilder.cs`, `ExpandedSummoningNativeOptionBuilder.cs`, `AlternateSummoningAdapters.cs`, `SpiderSummonerIntegration.cs` | Assignment, actual spawns, adapter aliases and provider ownership |
| `Summoning/SummonPortraitPolicy.cs`, `Blueprints/ExpandedSummoningPortraitBuilder.cs` | Default rectangle, per-creature lookup, private portrait, creation and cache |
| `Summoning/RedcapScytheAnimationR6.cs` | Precedent for the summoned buff, Context.SourceAbility and AlternateSummoningGraph.SpawnUnits. Confirm exact source identity separately. |
| `RuntimeTesting/RuntimeTestRunner.SummonPlaytestR3Ui.cs` | Historical roster check, disabled replay and return before combat. Respect the prior modal refusal. |

## How to use the supplied data

The records under `data/` are a frozen comparison set. Do not package them in the mod or use them as a new runtime authority. For drift, record what changed and compare actual upstream additions or removals independently. Do not force later releases back to these totals.

- `creatures.csv` has 149 rows including four optional spiders and withheld Stirge. Join on key and unit GUID. Historical donor names describe past observations only. `suggested_x` is a crop recommendation, never a reason to override native art.
- `spell-routes.csv` contains 1,254 available placements with the provider plus nine excluded Stirge rows. The 319 pairs of Celestial and Fiendish execution IDs are separate branches. Eight original provider identifiers are full strings. Do not truncate them to GUID length. The other 38 spider routes are generated. The menu census in `tests/fixtures/summoning-publication/races-unleashed-parent-census.json` was used to cross-check all 18 parent lists at preparation time. Its recorded session is historical.
- `class-adapters.csv` lists 4,073 registered identities. It includes 3,919 owned, 100 native, 24 withheld Stirge and 30 preserved aliases. Resolve preserved aliases independently. Registration alone gives no guarantee a caster can select an ability.
- `baseline.json` preserves source and runtime hashes, pins, extra consumers and key file digests. `artwork.json` binds every new painting to its supplied file and hash. See ART.md for verification and changes allowed in this development candidate.
