# Gun Chemist playtest checkpoint · 15 December 2026

The [current development report](PR288-FINAL.md) and [41-row worksheet](PR288-WORKSHEET.md) track the 16 December follow-up to the original log. In the handler reproduction the loaded Basic shot missed in both cases. With loose supply selected, another reload would cost a Move. With Paper selected and the required free action and extra attack available, the same command fired an ordinary second shot for one Paper and no additional daily use. A rendered, physical hover remains a separate check.

> The [c18 report](PR288-C18.md) follows the [c16 checkpoint](PR288.md). The results below belong to the earlier playtest candidates.

The owner log records version 0.0.209. It does not identify an exact archive. Both stopped sequences
(10207 and 10225) report a Move reload. The second follows a live paid opener, a miss and no misfire.
The selected supply was loose, with no Paper and 19 unselected Flare. An automatic inline reload needed
a free action or a legal Lightning exception. No premium supply should have been silently consumed.

## What changed

The native attack estimate now uses the ordered hands, selected supply, exact auto-use ability, available
stock and paid loads. The two modes share the existing daily pool and retain their GUIDs and saved slots.
Manual preparation remains distinct from an opening automatic reload, an inline reload and a background fill.
The [guide](../../GUN-CHEMIST-PLAYER-GUIDE.md) covers the player-facing rules.

The archetype is inserted at the first verified Favored Class wrapper. Unknown entries keep their positions
relative to each other. The native discovery catalog stays shared. Only the Gun Chemist selection view filters
permanently replaced identities. The nine conversions, Precise Bomb, fourteen non-bomb native choices and
three class discoveries retain their rules. The provider’s Bonus Bombs and partial leaf are separate from the
Ifrit damage bonus. ZFavoredClass 1.3.1 builds the bonus from the native bomb resource, so neither belongs
to this archetype. No provider is required.

The four supplied recipe paintings affect crafting actions alone. The inventory, selectors, cone and prices
stay unchanged. The [review sheet](../../../reports/icon-overhaul/production-gun-chemist-playtest.png) is
for inspection. Visual approval is open.

A committed Dragon’s Breath success draws one silent fan. Its 15-foot reach and 45-degree half-angle follow
the native cone predicate. Direct impacts use the consumed record and actual applied damage. A successful
dispel gets its own accent. Choking uses a contact tint, without claiming a failed save. The renderer owns
and disposes of its mesh and material. It makes no additional game rolls or spell calls.

## Owner route

1. Check creation and respec with stacking enabled. Inspect the feature and discovery descriptions at 1, 2 and 8.
2. Compare each wallet with its product. Check the spent overlay before resting.
3. At level 1 with +3 Intelligence, watch four paid reloads reach zero. Fire the last paid round and rest.
4. On a character with two attacks, compare Basic with Paper, matching Rapid Reload and Reload Firearm on auto-use.
   Repeat with each mode and with automatic reload off.
5. Compare Scatter and Dragon’s Breath, then fire, acid and force impacts. Check an adjacent ally with Precise Bomb.

Owner installation, integration, publication, release, visual judgment and adaptation decisions remain with Howie.

## Focused evidence and limits

The frozen development package is built from `d03cb2cab4559d5877aef850f02c5e1e367d7680` on
`codex/gun-chemist-playtest`. Its version remains 0.0.209. The review branch adds observer,
result-reader and documentation changes only. The separate [discovery audit](DISCOVERY-AUDIT.md)
accounts for all 26 native choices. The current guide is [here](../../GUN-CHEMIST-PLAYER-GUIDE.md).

| Identity | SHA256 |
|---|---|
| c15 ZIP | `d425c183386957a2b1e5d2b8e71fb030353d26eb4639410b6b631d98926d69e9` |
| c15 DLL | `510d0eb5f6495647c45ae164d2fc957c15cae320d7bb978ac6c089811d92e905` |
| c15 receipt | `f256b10e97991430906645504422082bc70845955453b86a746ca36af97f2e31` |
| Initial observer pt5 | `0f052692e6ede54c5724a2d4c835080ff49437bdd2ffbe396fac350940bd28b1` |
| Narrowed observer pt6 | `f706c11ccbf1cb11d94269fcd2db84e1ae97a57346b3a6ac3a0a78cd7bebe4cd` |
| Reader build pt7 | `3a90854b35217f266faccdaa5946adc68ab008424f64596fbf9d706187becd33` |

Both focused Build-Local runs passed 173 of 3,423 registered tests selected (295.8 and 285.1 seconds).
The package preserved 7,957 earlier blueprint entries plus 55 additions. Eight hook signatures passed
against the pinned native references. Test-GunChemistPlaytestMatrix.ps1 exercised 48 supply/action
combinations and 192 preference decisions on the candidate DLL. The canonical icon export was repeated
with identical output, followed by the catalog validator and 40 icon tests.

### Guarded game observations

The six sessions used the protected game copy, Steam 640820 and the isolated KMCS_AFTER_NORMAL_012_MODONLY
fixture under the loader-compat wrapper. Their raw results remain immutable. Session times are UTC.
All six leases closed with installation and save verification and byte-identical registry readback.
The six game processes totaled 737 seconds. There was no personal mod deployment.

| Start and raw result | Outcome |
|---|---|
| 19:00:14 c14 icons FAIL | Harmony found three EnumerateAttacks overloads. Reflection reproduced it. The corrected binding names the one combined-hands iterator that EstimateFullAttacks calls. |
| 19:09:12 c15 icons PASS | 21 exact sprite references across 14 canonical keys. Both ordinary crafting actions were verified on Gunslinger. |
| 19:10:51 presentation FAIL | The original equality check included the observation clock. Only that field moved. A separate readback verified the unchanged loaded item and absolute expiry. Both native counts and palette entries followed 4, 3, 2, 1, 0. Both modes disabled at zero and the paid item stayed live. The actor was level eight with the remaining pool primed to four. |
| 19:13:10 fast ordnance FAIL | Complete paired roll observations and five impact samples preceded an observer error looking for Exploding Bullet among the conversion toggles. It has its own feature and toggle. |
| 19:17:21 turn-based cone FAIL | The original reader counted misfires as successful cones. Refusal and two misfires produced zero fans. One success produced one fan, 12 base and 6 added damage on each measured recipient. |
| 19:20:42 player follow-ups PASS | Corrected observer, unchanged c15. All six desktop-handler rows passed. Exploding Bullet dealt 23 direct and one adjacent splash with 8 on failed saves and 4 on successful saves. One impact and one ring. |

The last two **reader** corrections were checked on the retained raw JSON, without a new game run
or a change to the recorded verdicts. Test-GunChemistRetainedPlaytestResults.ps1 exercised
the compiled readers on one preview, four turns and 31 deliberately altered inputs. The earlier
paired-roll and impact observations are partial evidence. The new player fixture did not replay the
whole Fast Ordnance scenario.

| Level-five real-time desktop order | Estimate | Committed sequence | Additional Paper | Additional uses |
|---|---:|---|---:|---:|
| Gunslinger with basic supply | 1 | Ordinary | 0 | 0 |
| Gunslinger with Paper | 2 | Ordinary, ordinary | 1 | 0 |
| Gun Chemist with basic supply | 1 | Ordinary | 0 | 0 |
| Gun Chemist with a paid basic miss | 1 | Live miss | 0 | 0 |
| Gun Chemist with a paid Paper miss | 2 | Live miss, ordinary hit | 1 | 0 |
| Gun Chemist with automatic reload off | 1 | Live hit | 0 | 0 |

The handler used native Haste, matching Rapid Reload and a controlled attack modifier with natural 19
to separate a miss from a misfire. The basic case had zero Paper and 19 unselected Flare. Every
one-shot order used the single attack path. The lower-level enhanced case paid one Paper and
one use after preloading, with two separate live discharges. An interrupted command spent neither
and a fresh command could use the retained preference.

### Remaining checks

The installed stacked fixture showed Toxicant, Gun Chemist, then Grenadier / Vivisectionist.
Mindchemist was absent. The level-two view included 23 choices. Verify the owner's exact list,
respec, provider and Grand Discovery graph before claiming parity. Check the level-one counter
with +3 Intelligence and both saved bars, legacy mode migration, full-attack exhaustion,
Clear Misfire and rest, changed targets, dual hands, controller and turn-based action economy.
The exact cursor wording needs a native capture. Check remaining charge, conversion, crafting,
save and provider permutations separately within a new authorized scope.

The native fire cone donor uses a palm locator and includes SoundFx, AkGameObj and pooled components.
The owned silent geometry avoids a second sound and preserves the original attack animation.
The recorded cone and contacts are near the upper-right edge, and the turn tutorial dims the cone
view. Clean comparison frames, opposite facings, stress and visual approval remain outstanding.
The guide and dated private 41-row worksheet distinguish these gaps from the observations above.
Both special cartridges remain player-manufactured only.
