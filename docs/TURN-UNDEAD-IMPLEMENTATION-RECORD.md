# Turn Undead implementation record

The owner expanded eligibility after PR #230. See the [active provider and payment record](TURN-UNDEAD-POSITIVE-PROVIDERS.md) for the current scope. The original campaign evidence below describes its own candidate and four-source contract.

The record of what was actually observed. `PENDING` means not yet observed and
is not a result. Native evidence entries name their exact candidate.

## Candidate and environment

| Field | Observed value |
| --- | --- |
| Repository / target | `howardreith/KingmakerGunslingerAndOtherTabletopRules`, `master` |
| Branch / worktree / base | `codex/turn-undead`, `C:/Dev/KingmakerGunslingerLab/worktrees/turn-undead`, base `52755b617c79328a972ae5b74bc05784422e332d` |
| Historical controller | `C:/Dev/agent-review` package `85dece1c...` (fingerprint `6d613def...`), plan `turn-undead` (packet `turn-undead.plan.json`, sha256 `7880dd60...`), enrollment `kmg-codex-turn-undead-20261127192607-f909`, draft PR #230, foreground |
| Historical developer session | foreground Claude Code session `1fd92a7c-752f-420d-afe7-c3c3cb3641b6`; controller `foreground_session.problems: []` (claude-opus-5-5, effort high, permission mode auto) |
| Game | Pathfinder: Kingmaker installed build `2021-May-25 14:14 a7e887a5...` (2.1.7b); `Assembly-CSharp.dll` sha256 `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb` |
| Owner CotW profile | Call of the Wild `1.14.4c-2.1`, `CallOfTheWild.dll` sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` (owner install and loader-compat pristine snapshot identical). The packet's reference source is 1.14.5 (`1332fb0d`); contracts below were re-read from the installed 1.14.4c DLL. |
| Native blueprint leads | Community 2.1.4 archive, sha256 `6ddf3397...df60` (historical discovery data only). Installed 2.1.7b values for every blueprint Turn uses are the in-game contracts extract below; the installed 2.1.7b census recorded 139 vanilla entries and 140 with CotW; six martial template decisions are documented below |

## Engine contracts read from the installed 2.1.7b assembly

Two kinds of evidence, kept apart. Reference inspection: the installed
`Assembly-CSharp.dll` (sha256 `3b6450ff...5afb`) decompiled with ilspycmd 9.1
(`ilspycmd -p -o <dir> Assembly-CSharp.dll`; CotW types with
`ilspycmd -t <type> CallOfTheWild.dll`), which gives the behavior column.
In-game extract: the harness `contracts` mode, run inside the game on the
candidate, hashes each named method's IL from the loaded assembly and reads
every blueprint value Turn depends on:
[`docs/evidence/turn-undead/contracts-vanilla.json`](evidence/turn-undead/contracts-vanilla.json)
(run `20261129T031853Z`) and
[`contracts-cotw.json`](evidence/turn-undead/contracts-cotw.json) (run
`20261130T025441Z`; identical method IL with CotW loaded). Each extract names
the SHA-256 of the lab records it came from.

| Seam | Installed behavior (reference inspection) | Consequence | In-game extract (method IL sha256) |
| --- | --- | --- | --- |
| `RuleCalculateAbilityParams` | Without a calculator: caster level = character level, spell level = CL/2, statistic Charisma | Vanilla native channels use character level; Turn uses `ContextCalculateAbilityParamsBasedOnClass` (source class level, its statistic). With Call of the Wild the native donors carry CotW's `ContextCalculateAbilityParamsBasedOnClasses` (sums the listed class levels, `ReplaceStat`); Turn copies that calculator with the source's statistic (see Channel progression) | `OnTrigger` `da1f5455...`; `ContextCalculateAbilityParamsBasedOnClass.Calculate` `08b22ff3...`; `AbilityData.CalculateParams` (preview, no calculators) `4c712e79...` |
| `ContextActionSavingThrow` | DC = context DC plus each `m_ConditionalDCIncrease` entry (condition, value) whose condition holds | Every native harm save carries zero entries (installed asset read and in-game `nativeContract.harmDonors[].saves[].conditionalDcIncreaseCount`), so no adjustment exists to carry over; Turn's saves carry none (asserted) | `RunAction` (contracts extract) |
| `BuffStatusCondition` | `AddCondition`/`RemoveCondition` count; `OnNewRound` saves unconditionally with `Reason = Fact` | Owned `TurnUndeadFleeingState` mirrors it with an intelligent-only save | `OnNewRound` `7749d2cd...` |
| `UnitState` conditions | Reference counted | Ending Turn's effect never clears another fear source | reference inspection only |
| `UnitFearController` | A Frightened unit with conscious, visible enemies in its memory panics and runs ~20 m away; works in real time and turn-based | Native flight is away from visible enemies, not specifically the channeler; an allied undead with no visible enemies does not move | `TickOnUnit` `ba172395...` |
| `SavingThrowBonusAgainstSpecificSpells` | Matches `evt.Reason.Context.SourceAbility` against its list | Initial (Reason = context) and repeat (Reason = buff fact, context SourceAbility = the Turn ability) saves both match once Turn identities are listed | `OnEventAboutToTrigger` `2d3d7eff...` |
| `BuffDescriptorImmunity` / `SpellImmunityToSpellDescriptor` | Descriptor-based | The owned buff and abilities carry no descriptor, the native `FrightenedUndead` exception; undead keep every other immunity | reference inspection only |
| `AbilityTargetsAround` | All units within radius with LOS, then conditions; includes the caster | Turn condition: `UndeadType` only, so an undead channeler is itself a target | `Select` `1de1511c...` |
| `AddFeatureIfHasFact` | Applies on activation and every level-up; never removes | Grants a source's action when that source is present, including a later source | `OnFactActivate` and `HandleUnitGainLevel` `7ebb2355...` |
| `AbilityCasterHasFacts` | `NeedsAll` only tests the last fact | Two single-fact checkers (feat, source) | `CorrectCaster` `daed9202...` |
| `AbilityShowIfCasterHasFact` | Variant-menu visibility | Menu children shown only with feat and source | reference inspection only |
| `Fact.PreSave/PostLoad` | `[JsonProperty]` fields by component name | Flight state fields are primitives on `$KMG_TurnUndead_FleeingState` | reference inspection only |

## Source contract table

Values are the in-game contracts extract on the installed 2.1.7b blueprints
(`contracts-vanilla.json`, `sources[]`): each native harm donor is a 30-foot
`Any` burst spending the listed resource and cost; each source feature's
`AddFacts` grants that harm (vanilla) or CotW's wrapper (CotW profile). The
same mode asserts every constructed Turn action (direct and menu child)
against literal expectations written in the probe, independently of the
product catalog: DC calculator class and statistic, resource and cost, the
30-foot burst with the native target type and exactly the `UndeadType`
filter, the two caster-fact checks (feat; source feature), the alignment
check, and Will negates -> flight for 1 minute. Registration also refuses to
run on donor drift (`TurnUndeadBlueprints.ValidateNativeSource`).

| Source | Qualifying feature | DC level | DC statistic | Resource / cost | Restrictions | Direct / menu child | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Positive cleric | `ChannelEnergyFeature` `a79013ff` | cleric level (CotW: plus the channel progression classes) | Charisma (printed "1/2 the cleric's level + Charisma") | `ChannelEnergyResource` `5e2bba3e`, 1 | none beyond the positive channel choice | `KMG.Feats.TurnUndead.Cleric.Ability` / `.MenuChild` | native harm `279447a6`; contracts extract; native first turn (cleric) |
| Ordinary paladin | `ChannelEnergyPaladinFeature` `cb6d55dd` (gained at 4th) | paladin level (CotW: plus the channel progression classes) | Charisma (printed) | `LayOnHandsResource` `9dedf41d`, 2 | Lawful Good caster (`AbilityCasterAlignment` copied from native harm) | `...Paladin.Ability` / `.MenuChild` | native harm `4937473d`; contracts extract; `041617Z` single-source, multiclass, resisted and empty attempts; two uses per cast |
| Hospitaler | `ChannelEnergyHospitalerFeature` `a9ab1bbc` (gained at 4th) | paladin (hospitaler) level (CotW: plus the channel progression classes) | Charisma (printed "1/2 the hospitaler's level") | `ChannelEnergyHospitalerResource` `b0e0c771`, 1 | Lawful Good caster | `...Hospitaler.Ability` / `.MenuChild` | native harm `cc17243b`; contracts extract; `041617Z` qualifying archetype and live debit |
| Empyreal sorcerer | `ChannelEnergyEmpyrealFeature` `7d49d7f5` (gained at 9th) | sorcerer level (CotW: plus the channel progression classes) | Wisdom (printed; native `ReplaceAbilityDC` targets only the native heal/harm actions, so Turn sets Wisdom itself) | `ChannelEnergyEmpyrealResource` `f9af9354`, 1 | none | `...Empyreal.Ability` / `.MenuChild` | native harm `e1536ee2`; contracts extract; `041617Z` Wisdom-based cast, DC 20 and one use |
| Ordinary paladin, CotW extra-channel route (owner amendment 1) | `ChannelEnergyPaladinFeature` `cb6d55dd` | as the paladin | Charisma | CotW `PaladinExtraChannelResource` `e5995b06`, 1 (the pool CotW's Extra Channel (Paladin) feat raises; 0 without it) | Lawful Good caster (copied from CotW's `PaladinChannelEnergyHarmUndeadExtra` `c2d7e09f`) | `KMG.Feats.TurnUndead.PaladinExtra.MenuChild` only (exists only when CotW defines the route) | CotW extra harm; contracts and gameplay extract (CotW run) |

Damage dice progressions (Hospitaler starting at 4th, Empyreal at 9th) are not
used for the DC.

Channel progression (Call of the Wild). CotW gives every channel a
`ContextCalculateAbilityParamsBasedOnClasses` calculator listing the channel's
class plus the classes whose levels advance channel energy (installed 1.14.4c:
Holy Vindicator `88463e2b` and Dawnflower Anchorite `3bdfed13`, added through
`ChannelEnergyEngine.addClassToChannelEnergyProgression`); it sums those class
levels and sets the statistic through `ReplaceStat`. Turn takes a fresh copy of
the installed donor's calculator at registration (after CotW's `LoadDictionary`
postfix), sets the source's own statistic (Wisdom for an empyreal sorcerer:
CotW's Empyreal donor lists Charisma and relies on the native `ReplaceAbilityDC`,
which names only the native heal and harm), and registration validates that the
copy lists the same classes as the donor. Unrelated class levels stay excluded.
Vanilla donors carry no calculator, so Turn keeps the native single-class one.
This is the "specific supported feature grants that progression" case of the
technical contract.

Selected CotW profile boundary (`contracts-cotw.json`, `callOfTheWild`).
Qualifying features are exactly the four above. Call of the Wild 1.14.4c
registers 533 channel entries of every form (`channelEntriesByType`: plain,
quick, smite, swift, cone, line, Holy Vindicator shield, Back to the Grave);
none is a Turn identity (`channelEntriesThatAreTurn` 0). Of its 20 plain
positive-harm entries (`positiveHarmEntries`), 5 belong to the four
qualifying features. The paladin has two: the native `ChannelEnergyPaladinHarm`
(`LayOnHandsResource` x2, the contract Turn binds to) and CotW's
`PaladinChannelEnergyHarmUndeadExtra` (`PaladinExtraChannelResource` x1, the
pool CotW's Extra Channel gives paladins). Owner amendment 1 (2026-11-28):
that pool funds a paladin Turn through its own explicit payment choice, the
paladin extra-channel child beside CotW's extra harm under the paladin wrapper,
spending one extra-channel use; the lay on hands child still spends two lay on
hands uses; neither borrows from the other. The other 15 entries, from 13 CotW
features, are unsupported for this delivery by owner decision (amendment 1: the
four native sources are the release scope) and are not Turn actions or
prerequisites; the feat description says other channel sources do not qualify: Antipaladin (positive, 2 entries),
Evangelist, Oracle Channel revelation, Oracle Spirit Guide life spirit,
Priest of the Fallen, Shaman life spirit, Shaman Spirit Warden, Shaman Witch
Doctor, Spirit Summoner life spirit, Spirit Whisperer life spirit, Sunsinger,
Warpriest (2 entries) and Witch. Negative channels, the positive-permission fact
`ChannelPositiveAllowed`, the wizard necromancer turning power and items do not
qualify. No source pool is created, refilled or shared.

## Installed contract fields (in-game extract)

From `contracts-vanilla.json` and `contracts-cotw.json` (`nativeContract`: a compact
projection of each blueprint's own scalar and reference fields, every native
save with its branch path and conditional DC adjustments, long lists as a count
plus a SHA-256 of their GUIDs; `callOfTheWild`). The recursive component dumps
of earlier rounds stay in the lab (see "Historical copies" below):

| Blueprint | Observed fields | Consequence for Turn |
| --- | --- | --- |
| Native harm donors (4), vanilla | `AbilityTargetsAround` 30 ft, `Any`, no target condition; effect-level save `Unknown`; both saves `conditionalDcIncreaseCount` 0; effect: `Conditional(CasterHasFact SelectiveChannel fd30c694)` -> `Conditional(IsEnemy, HasFact UndeadType)` -> ... `ContextActionSavingThrow(Will)`, else `Conditional(HasFact UndeadType)` -> ... `ContextActionSavingThrow(Will)`; no `SpellDescriptorComponent` | Turn copies the burst and this selective structure (save inside each branch, enemy-only with Selective Channel) and filters targets to `UndeadType` |
| Native harm donors (4), CotW 1.14.4c | the same burst and Selective Channel / `IsEnemy` branches, but CotW's negative-energy-affinity rewrite replaces the branch predicate `HasFact(UndeadType)` with `ContextConditionHasNegativeEnergyAffinity`; the DC calculator becomes CotW's `ContextCalculateAbilityParamsBasedOnClasses` (source class + Holy Vindicator + Dawnflower Anchorite, statistic Charisma); both saves `conditionalDcIncreaseCount` 0 | Turn keeps its own `UndeadType` target filter, so the affinity rewrite (which also reaches living negative-energy creatures) does not leak into Turn targeting; Turn copies only the calculator (see Channel progression) |
| Wizard Turn Undead `71b8898b` (native turning donor) | 30 ft `Any` burst with target condition `HasFact(UndeadType)`; effect-level save Will -> `ContextActionConditionalSaved`: on a failed save `ContextActionApplyBuff` `FrightenedUndead` with a `ContextDurationValue` in minutes (`nativeContract.wizardTurnUndead.buffApplications`, values in the extract); `NecromancySchoolTurnUndeadResource` x1; no descriptor; identical in both profiles | Turn's target filter matches the native turning power; the wizard power is untouched |
| `FrightenedUndead` `1265c0b2` | `BuffStatusCondition` Frightened, SaveType Will, SaveEachRound; no descriptor | the flight clone keeps Replace stacking and replaces the logic with the owned intelligent-only state |
| `UndeadType` -> `UndeadImmunities` `8a75eb16`, vanilla | condition immunities Nauseated, Fatigued, Sickened (not Frightened); `BuffDescriptorImmunity` masks 6597704040704 and 4366631152 (the latter bypassed by `BloodlineUndeadArcana` `1a5e7191`); `SpellImmunityToSpellDescriptor` masks 2199657529600 and 4366631152 (the latter bypassed by the caster's `BloodlineUndeadArcana`); drain and negative-energy immunity |
| `UndeadImmunities`, CotW 1.14.4c | CotW rewrites the descriptor immunities: `BuffDescriptorImmunity` and `SpellImmunityToSpellDescriptor` masks 1152928102272876800 and 16, the mask-16 entries bypassed by CotW's `BypassUndeadImmunity` `51a1981a`; the same condition, drain and negative-energy immunities (`nativeContract.undeadImmunities`, masks as numbers and flag names) | in both profiles the Turn actions and flight effect carry no descriptor and Frightened is not condition-immune, so undead remain turnable while every descriptor immunity, and its bypass facts, stands unchanged |
| `ChannelEnergyEmpyrealFeature` | `ReplaceAbilityDC` Wisdom on `ChannelEnergyEmpyrealHarm` and `ChannelEnergyEmpyrealHeal` only | the override does not reach Turn, so the Empyreal Turn's own calculator uses Wisdom |
| `ChannelResistance4` `a9ac84c6` | one `SavingThrowBonusAgainstSpecificSpells`: the 4 native harms plus every Turn identity exactly once (8 vanilla, 9 with the CotW extra child; `membershipProblems` empty) | `045808Z`, `045952Z` and `061302Z` measure +4 on initial and owned recovery saves; `061302Z` measures the Sun Domain bypass |
| CotW DC holders | `IncreaseSpecifiedSpellsDC.BonusDC` (`ContextValue` `Simple`, values in the extract): Improved Channel +2, Sacred Conduit +1, Consecrate +3; each lists every Turn identity exactly once (per-GUID check; a duplicate substituted for a missing identity fails, `membershipMutationControl`) | `045952Z` and `061302Z` measure the installed bonuses together at +6 in the actual roll |
| CotW channel resistances | 13 facts (ChannelResistance4, Undead Bolster, Oracle/Shaman/Spirit deathly-being and revelation facts), each listing every Turn identity exactly once; the registry read is checked (an engine without `channel_entires` is reported unreadable, never empty) | `061302Z` measures contextual Resist Life at +2 on both saves and the installed Sun Domain bypass |

## Classification inventory

Policy: `src/KingmakerGunslinger/TurnUndead/TurnUndeadClassificationPolicy.cs`.
Identity references: [`docs/evidence/turn-undead/undead-identity-references.json`](evidence/turn-undead/undead-identity-references.json)
(offline read of the installed `sharedassets1.assets` with
`docs/evidence/turn-undead/read_installed_blueprints.py`: which installed
blueprints spawn or contain each ambiguous unit, and the native harm saves'
conditional DC adjustment counts).
Reviewed fixture: `tests/fixtures/turn-undead/native-undead-classification.json`
(139 identities with current policy expectations of 29 mindless and 110
intelligent). The fixture’s identity data comes from the historical community
2.1.4 blueprint archive. The earlier 35-mindless count preceded the six
martial exceptions. The installed 2.1.7b census enumerated
139 vanilla and 140 CotW identities. The final census reconciliation
identifies all 47 reviewed fallback and cyclops entries. The ordinary
skeleton and level-1 zombie lord also have native first-turn and recovery
counterexamples. The six martial cyclopes are documented below.

| Rule | Mind | Identities / evidence |
| --- | --- | --- |
| Unit type Skeleton `b5c30928`, Zombie `0bd298db`, PhantomArmor `fc9f65bc` | Mindless | Bestiary family rule. The native stored Intelligence value is not a classifier input. |
| Unit type CyclopZombie `e2fc4028` | Mindless family default | Owner-retained Kingmaker adaptation policy, including the seven regular cyclops identities. Exact approved exceptions take precedence. |
| Unit type Ghost `4d34f9d7`, Spectre `446e7ea9`, Devourer `285140dc` | Intelligent | intelligent families |
| Zombie-lord feature lists (44) and the Big Narlmarches ghoul list | Intelligent | zombie lords (Int 13 tabletop), Dunsward tomb spellcasting zombies, Davik Nettle, ghoul |
| 24 skeletal-champion units and the graveknight inside the Skeleton type | Intelligent | skeletal champion stat block (Int 9) |
| Six approved martial dread zombie cyclopes, including the two outside the CyclopZombie type | Intelligent | Exact owner-approved IDs in the installed census reconciliation. The other seven cyclopes follow the native-family policy. |
| `SkeletonSummoned` `4050be45` | Mindless (resolved by identity) | installed 2.1.7b references: spawned only by the native `AnimateDead` spell `4b76d32f`, its undead-summon variant `UndeadSummonAnimate` `4c155698` and `FionnAnimateDeadAbility` `b27a8af7`; Animate Dead creates mindless skeletons, and its class levels scale Hit Dice (it is not a skeletal champion; the summoned champions `209f78dd` and `53e228ba` stay intelligent) |
| Bloody Bones Beast `CR13_BloodyBonesBarbarian` `f6839152` | Intelligent (owner decision 2026-11-28, amendment 2) | identified with the bloody bones (Bestiary 6, an intelligent undead: 14 racial HD, bite and claws, DR 10/bludgeoning, unholy grace), which this unit matches with 14 undead levels plus barbarian levels; a separate creature from the mindless bloody-skeleton variant |
| Dread zombie cyclops priests `CR12_DreadZombieCyclopCleric` `fe662d20`, `DLC2Village_DreadZombieCyclopCleric` `113ee468`, `UndeadCyclopsPriest` `2e286f14` and `f0a4efca` | Intelligent (owner decision 2026-11-28) | the base unit casts cleric spells (`CyclopClericBrain`) and the three variants reference it (installed references); the dread zombie template (Green Ronin's Advanced Bestiary, not a Paizo ruling) keeps a reduced Intelligence. The later martial decision covers six additional exact identities. The other seven keep the native-family policy for this release |
| Skeleton Mage `CR0.5_SkeletonMage` `976d4937` | Intelligent (owner decision 2026-11-28) | an adaptation of the skeletal mage (Pathfinder #44, a skeletal champion variant that keeps its Intelligence and spellcasting); the Kingmaker stat block is not numerically the published one |
| Lonely Warrior `LoneWarrior` `39ace3bd` | Intelligent (owner decision 2026-11-28) | a cairn wight fighter in the tabletop adventure, reworked by Owlcat as a skeleton with 13 barbarian and 2 undead levels, the skeletal champion construction (champions keep their Intelligence); not treated as a wight |
| Anything else (named undead, liches, vampires, third-party) | Intelligent | `unclassified-default-intelligent`, logged with the unit type |

The original seven approved identities and six additional martial cyclopes
are explicit intelligent `unit-exception` rows. They govern Turn’s repeat
saves. The seven regular cyclopes remain under the owner-retained native-family
policy. These rules apply the published precedents to Kingmaker adaptations.

Intelligence scores, names and AI brains are never consulted. Ordinary
skeleton/zombie (Int 10, Dumb Monster Brain) and the zombie lord (Int 12, same
type and brain) are the asserted counterexamples.

## New stable identities and art consumers

| Manifest symbol | Type | Role | Icon / reason |
| --- | --- | --- | --- |
| `KMG.Feats.TurnUndead.Feat` | BlueprintFeature | general feat (Feat group only), published to `BasicFeatSelection` when the setting is ON | `turn-undead-feat` |
| `KMG.Feats.TurnUndead.Fleeing` | BlueprintBuff | owned flight effect | native Fear icon kept (condition icon); no third original requested |
| `KMG.Feats.TurnUndead.{Cleric,Paladin,Hospitaler,Empyreal}.Ability` | BlueprintAbility | granted, pinnable source action | `turn-undead-action` |
| `KMG.Feats.TurnUndead.{Cleric,Paladin,Hospitaler,Empyreal}.MenuChild` | BlueprintAbility | never granted; placed under a loaded provider's positive-harm wrapper | `turn-undead-action` |
| `KMG.Feats.TurnUndead.PaladinExtra.MenuChild` | BlueprintAbility | never granted; registered only when CotW defines its paladin extra-channel route; placed under the paladin positive-harm wrapper | `turn-undead-action` |

GUIDs: `blueprints/blueprints.json` tail (eleven entries, milestone "Turn Undead feat"); icon-catalog registry pin refreshed for the appended entry.

Art: masters byte-preserved (`9805f019...` feat, `6f5d9353...` action) under
`assets-source/original-icons/icon-overhaul-v2/production/sources/`. Canonical
scoped GDI+ exports: feat `b210edd2022830277de7d3777e45d4403aee17ace1bc7a5656869a48a5a9610d`
(64x64 RGBA, 2747 of 4096 pixels fully transparent), action
`c65c5052a355649be1d13ca27e3637d11002cfd452680892a19b38a1b4a26e07`
(128x128 RGBA, opaque). These differ from the packet's Pillow exports
(`3b69de40...`, `868d1044...`), which were not used. Catalog: two concepts,
ten custom-icon consumers including the optional paladin child, and one
owned status with the native Fear icon. `validate_icon_catalog.py` passed.
Native renders in `062054Z` and `061302Z` show eligibility states, the learned
feat, palette, submenu, hotbar, tooltip and Turned status. Owner visual
approval remains part of draft PR review.

Packaging: the two icon exports are new packaged files, so `scripts/package.ps1`'s
fixed base count moves from 278 to 280 (the strict package validator already
derives the icon set from the catalog's runtime exports).

## Rules and adaptations

| Question | Decision | Evidence | Limitation |
| --- | --- | --- | --- |
| Panic | Native Frightened condition through `UnitFearController` | engine read | flees from visible enemies; held items not dropped |
| Repeat saves | Owned round save, intelligent only, at the native buff tick; DC fixed at application | engine read; tests | native timing |
| Immunity | No descriptors on the owned buff/ability (native turning exception) | engine read | separate Frightened condition immunity still blocks |
| Resistance / bonuses | Native ChannelResistance4 list extended; CotW resistances, Improved Channel (+2), Sacred Conduit (+1), Consecrate (+3) extended when CotW is present | engine/CotW read | Glory domain (+2 only "to halve the damage") and damage-only items do not apply. Xavorn's Cross: the native `XavornsCrossFeature` (`35f473c4`) is `IncreaseSpellDC` +2 on `ChannelNegativeEnergy` only, and the installed CotW 1.14.4c does not modify it (no `Xavorn` symbol in the DLL), so it never applies to a positive-only Turn. Consecrate's separate -1 save penalty to undead in its area is a target-side modifier; a CotW-present observation must report the caster DC and the target save total separately |
| Selective Channeling | The native harm rule: with the caster's Selective Channel feat only enemy undead are affected and excluded allies roll nothing; without it every undead in range, allies included. (An earlier version of this record said no native rule existed; the in-game dump showed otherwise and Turn now mirrors it, reading the fact from the installed donor.) | native `selective` step (runs `20261128T115645Z`, `20261128T140857Z`): without the feat an enemy and an allied skeleton both rolled and failed and were turned; with it the enemy was turned and the ally rolled nothing | |
| Caster | An undead channeler is a target of its own Turn, like any undead in the native burst (no caster exception) | native `undead-caster`: an undead cleric made one Will save at DC 15 against its own Turn; a living cleric is never a target | a failed undead channeler flees from visible enemies like any other target |
| Overlap | Native `FrightenedUndead` stacking kept by the clone | engine | a new failed save replaces the effect |
| Menu | CotW: source child under that source's harm wrapper, direct action hidden; the paladin also has the extra-channel child; vanilla: direct action. A CotW contract drift (ambiguous wrapper, missing field) rolls back only the CotW changes and is reported through `TurnUndeadModule.PublishCotw` (`[turn-undead][cotw.unavailable]`, `cotw=failed`, direct actions visible) | CotW read; CotW run placement and isolated drift case | menus and native activation verified in `062054Z` and `061302Z` |
| Paladin payment (owner amendment 1) | Two children under the paladin wrapper: lay on hands x2, or CotW extra channel x1; each spends only its own pool; the extra child is unavailable without extra-channel uses. Changing the pool never changes the DC: the extra child must count exactly the classes and statistic of the lay on hands child, compared by identity (class asset GUIDs as an order-independent multiset, CotW's per-class archetype restrictions by GUID, and the statistic; a class or restriction without a usable asset GUID, or another unreadable calculator shape, is refused. The comparison is deliberately conservative: the two routes' sorted restriction GUID lists, multiplicities included, must be identical, so a route whose restriction GUIDs or multiplicities differ from the lay on hands route's is refused even where CotW would compute the same effective levels; identical lists, including the same duplicate or irrelevant restriction on both routes, compare equal) (checked on the planned calculator before construction, on the built child, and again in the final validation); otherwise the extra route is refused and reported (`cotw.extra-route-unavailable`), never offered with a different DC. The extra child is validated against the complete per-ability contract inside its own boundary before the registry accepts it, so a malformed optional child is destroyed and reported and the core identities are never rolled back | CotW read (`createExtraChannelPaladin`); CotW gameplay step; `cotw-registration-boundary` complete-registration runs | vanilla has no extra-channel pool |
| DC progression | CotW profile: the donor's channel progression (Holy Vindicator, Dawnflower Anchorite levels count; other classes do not): DC = 10 + half the total of those class levels, rounded down, + the source statistic, as the action text states; vanilla: source class only. A core donor whose progression cannot be copied falls back to the source class with a `cotw.dc-progression-unavailable` report; registration never fails on it | CotW read; CotW gameplay step (cleric 5 / Holy Vindicator 2 against cleric 5 / fighter 2) | other progression classes a later mod adds after registration are not followed |
| Module | Optional default-ON `turn-undead` key outside the 13-module matrix. A file without the key (earlier releases) keeps it ON. Generated profiles carry an independent `turnUndead` value (module matrix `-TurnUndead`, compatibility runner parameter, shared `New-KmgFeatureModuleSettingsDocument`; stripped before the product observation); without it they write OFF only in the all-off profile | `Test-FeatureModuleCompatibilityParameters.ps1` (8260 checks: generator side of `tests/fixtures/turn-undead/generated-profiles/*`, the matrix launcher's original positional binding with `-TurnUndead` declared last, and every accepted spelling of on/off/default in any letter case); `turn-undead.settings-key` (legacy default, OFF round trip, the same generated files loaded) | owner may prefer a full matrix module |

## Call of the Wild seams (review targets)

| Seam | Installed behavior | How Turn meets it | Evidence |
| --- | --- | --- | --- |
| DC bonus matching | `IncreaseSpecifiedSpellsDC` matches the executed ability or its parent | the Turn identities themselves are appended (the menu child's parent is a CotW wrapper not in the list) | `045952Z` and `061302Z` native DC 22 versus 16 |
| Resistance matching | `ContextSavingThrowBonusAgainstSpecificSpells` matches `Reason.Context.SourceAbility` exactly and reads the caster from that context for bypass features | initial save `Reason` = the Turn ability context; repeat save `Reason` = the flight buff, whose context `SourceAbility` is the Turn ability and whose caster is the channeler | `061302Z` native initial and repeat, ordinary +4 and contextual +2; both bypassed by Sun Domain |
| Timing | CotW builds its channel engine and later its new spells (Consecrate) inside its `LoadDictionary` postfix | the adapter runs in publication, on the first UMM update after core bootstrap reports ready (no update cap), i.e. after the whole synchronous `LoadDictionary` postfix chain has returned, so every CotW field is final | CotW run `20261130T025441Z`: completion line `dc=cleric:progression,paladin:progression,hospitaler:progression,empyreal:progression;extraRoute=present;cotw=present 1.14.4c-2.1`, five menu children placed (four sources and the paladin extra-channel child), no startup drift |
| Registration lifecycle | | registration of the saved identities (ten, plus the CotW extra child when the route exists) waits for the core ready or terminal-failure state and is a separate phase: a publication failure (resistance, CotW, feat offer) rolls back only its own foreign changes, keeps the identities resolvable and logs `[turn-undead][publication.failed]` (`TurnUndeadLifecyclePolicy`) | `turn-undead.lifecycle` |
| Seam shape | each reflected member is required contract, its value optional | a missing or mistyped member, a missing `ChannelEnergyEngine`, a present holder without `IncreaseSpecifiedSpellsDC`, or a resistance fact without an ability-specific list is drift; a member whose value CotW never created is `=absent` (`TurnUndeadCotwSeamPolicy`) | `turn-undead.cotw-seams` |
| Failure boundary and reporting | drift throws inside the adapter | the adapter restores every recorded change (variants, parent links, direct visibility, every list); `TurnUndeadModule.PublishCotw`, the one boundary Install uses, turns the exception into `[turn-undead][cotw.unavailable]` naming the missing behavior, `cotw=failed;directVisible=N` and every direct action visible: baseline Turn Undead with reduced CotW compatibility, never reported as full compatibility | `cotw-rollback` on an isolated copy of the publication surface (fresh features, wrappers, harm stand-ins, actions; substitute holders built from CotW's own component types) driven through `PublishCotwWithEngine`; the live publication and the module's rollback handle are only observed (see Native evidence) |

## Historical copies of native dumps (owner-authorized cleanup, published)

The round-1 to round-3 extracts carried recursive native component dumps, which
the mission keeps out of Git. The current files (commit `80983dc91` onward) are
compact projections generated by the rewritten extractor. The owner authorized
the historical cleanup on 2026-11-28 (owner amendment 2). Successor round four
accepted the intermediate checkpoint before the cleanup began. The owner then
approved a one-time push using an explicit lease on the old tip of
`codex/turn-undead`.

The published rewrite moved the branch from `762173907d842947f17fcb4a727148a82b6ab12f`
to `3ad7c69af040ce2a8343bc4337a2b60b92d03c81`. Both tips have the identical Git tree
`7cba5ba52af49d2818da45fa6b0608b20f68e435`. Verification covered 41 mapped commits.
Only the three evidence paths changed in the four scoped historical trees.
The rewritten branch no longer reaches the nine dump-bearing blobs through
those paths. The old-to-new map was retained separately with SHA-256
`cc4ec215089c50cfcef4845206260ef9ad8aa7f7ba4d9bd92b6ceed30ee30bfa`. The archived
review files, original producer hashes and historical receipts are intact.
Draft PR #230 follows the rewritten branch.

| Item | Value |
| --- | --- |
| Commits introducing dump-bearing blobs | `39012ab43`: `native-runs.json` `b7129c4504fa`, `contracts-vanilla.json` `c815b06e5d9f`, `contracts-cotw.json` `7de4903e6420`; `e06386e19` (round-3 candidate producer): `5afdd126bb3e`, `cb2961caab14`, `e6c740b5648c`; `4683099d7` (round-3 review head): `2ee7753dbdea`, `e29e2edf9787`, `fd2adcb15932` |
| Commits inheriting them unchanged | `29d08f7d1` (the three `39012ab43` blobs, including `b7129c4504fa`) |
| Commits holding none | `e054c90f4` and every other commit before `39012ab43`; `80983dc91` onward. Method: a read-only tree/blob listing of the three files for every commit in `52755b617..HEAD`, a blob counted as dump-bearing when it contains recursive component dumps (`"$name"` component keys, which the compact projection never writes) |
| Refs reaching them before publication | `codex/turn-undead` (local and `origin`), GitHub `refs/pull/230/head`; the controller's local round archive (`agent-review-state/.../rounds/r02`, `r03`: `feature.diff` copies, outside Git) |
| Files | `docs/evidence/turn-undead/native-runs.json`, `contracts-vanilla.json`, `contracts-cotw.json` |
| Authorized procedure (owner amendment 2) | when the intermediate checkpoint is accepted and the enrollment is idle, before any final gate or review: rewrite only the three evidence files' history on `codex/turn-undead` (each affected commit keeps its other changes; the four commits are not dropped), so the rewritten tip's product tree is identical to the pre-rewrite tip; update that branch only, through the approved push procedure with protection against concurrent changes; then run fresh required gates and submit a fresh report and review for the rewritten candidate. No other branch, tag or controller-archived record is touched |
| Effect on the controller's records | each round envelope names its head (`H`) and candidate commits by hash; after a rewrite those hashes no longer exist on the branch. An old-to-new commit map is recorded separately (as the 2026-11-13 attribution rewrite did) so every round, receipt and evidence citation stays traceable. The native runs' `admission.producerCommit` values and the historical review receipts stay as recorded, because they identify what was actually tested; an old receipt does not become valid for a rewritten commit, which is why fresh gates and review follow |
| Limits | a rewrite cannot remove copies already fetched into other clones, GitHub's cached commit views, or the PR's earlier diff pages and `refs/pull` references. GitHub's sensitive-data removal process does not cover non-sensitive data such as these blueprint records, so the published cleanup is limited to the branch history |

## Validation time

Development candidate builds on DATA, measured: `Build-Local -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead` at `6da197e9` ran 20:27-00:31 (4 h 04 min) and stopped at packaging (fixed in `d37f4af63`); the rebuild at `d37f4af63` ran 00:46-04:14 (3 h 28 min) and produced package `4fd152379c5ad7993dfd4522047d2122d956174a7bbe5a1db19290eadc2a2b48`, DLL `c53594af8d385fb355a8f7574e25243788599027ef01acd920cbc1cfbf3b95bc`. Almost all of the time is the repository-validation wrapper's per-file git object reads: the shared object store held 4,517 packs (~18k files in `objects/pack`; listing it took ~45 s, so each object-reading git command took ~58 s with no CPU and no lazy fetch). This is far outside the 15/30-minute validation budget; the owner authorized a repack after the rebuild. After `git repack -a -d --cruft` (04:28-04:34, 3 packs, 1.02 GiB) the same lookup takes 0.02 s. The first native session attempt at `d37f4af63` was refused at admission before anything was acquired, because the probe negative control and this record (then under planning/) had been committed after the candidate; every file outside docs/ is a candidate material input. The record moved under docs/ and the candidate was rebuilt with the probe change. Native observation launches only after a candidate exists and its runtime transaction is admitted; the budget applies to each validation phase, and the build duration is reported here rather than repeated unchanged.

Round 4 (owner amendment 1), measured: focused gate (production compile and the
12 turn-undead tests) 18 s; full domain suite 67 s (3205 tests); parameter checks
6 s (8260); icon catalog validator 1 s and its 37 tests 10 s; harness compile
under 1 min. `Build-Local` development candidates: `80983dc91` 13:51:27-13:56:23
(4 min 56 s), `fb504c2af` 14:03:31-14:08:39 (5 min 08 s). Native sessions:
vanilla 142-147 s and CotW 112-122 s each. Every phase was inside the 15-minute
target. The rebuild at `fb504c2af` was needed because the CotW session at
`80983dc91` (`20261128T135954Z`) failed one log expectation of my own session
definition (it expected the substitute engine's label, which the warning does
not contain); its four harness steps all passed with no problems. The session
definition is a candidate material input, so the candidate was rebuilt and both
sessions rerun unchanged otherwise.

Round 5 (round-4 corrections), measured: focused gate under 20 s; harness compile
under 1 min; parameter checks unchanged. `Build-Local`: `67032b492` 14:49:15-14:54:06
(4 min 51 s), `51aa86771` 14:59:47-15:04:26 (4 min 39 s). Native sessions: vanilla
142-143 s, CotW 112-114 s. The vanilla session at `67032b492` (`20261128T145423Z`)
failed one assertion of the new driver-recording check: the earlier abandon step had
already destroyed the units, so the driver's post-outcome window lasted zero frames
and could not be interrupted; every other assertion of that check and every other step
passed. The driver now always holds that window for at least one frame; the candidate
was rebuilt and both sessions rerun. The CotW session at `67032b492` (`145702Z`)
passed and is retained. The game copy was shared with the S7 integration session by
agreed, non-overlapping windows.

Round 6 (round-5 corrections, owner amendment 2), measured: focused gate 22 s (first,
with compilation) and under 5 s after; full domain suite 81 s (3205 tests, 0 failures);
harness compile under 1 min. `Build-Local`: `32b81d412` 17:03:27-17:08:50 (5 min 23 s),
`8a81f42e6` 17:24:49-17:29:29 (4 min 40 s). Native sessions: vanilla 143 s, CotW 116-132 s.
The CotW session at `32b81d412` (`20261128T172130Z`) failed five assertions of the new
complete-registration check, all an observer defect: each run's product outcome was the
intended refusal (the reported drift reasons are in the retained record), but the check
stored "no extra child" as a null string in its JSON row, which Newtonsoft keeps as a
String token, and then tested for a Null token. The check now reads a C# flag; the
candidate was rebuilt (the harness is a candidate input) and both sessions rerun. The
vanilla session at `32b81d412` (`171850Z`) passed and is retained. The game copy was used
in windows agreed with the S7 session after its v0.0.198 release work finished.

Round 7 (round-6 corrections), measured: focused gate under 5 s (13 tests); full domain
suite 67 s (3206 tests, 0 failures); harness compile under 1 min. `Build-Local`:
`5f8b3c530` 17:58:46-18:03:32 (4 min 46 s). Native sessions: vanilla 142 s, CotW 120 s,
both PASS on the first attempt.

Round 8 (round-7 corrections), measured: focused gate under 5 s (14 tests); full domain
suite 63-65 s (3207 tests, 0 failures); harness compile under 1 min. An independent
read-only review of the round-7 harness diff (before any build) found four defects (a
wrapped child's outcome recorded only after code that could throw, an unrecovered target
left without an owner, a residual brain reaching only the verdict, a circular domain
test); they were corrected and re-reviewed, and the remaining marker-substring drops of
the older drivers were then made exact and single-use. `Build-Local`: `a153e20d2`
18:42:51-18:47:47 (4 min 56 s) and `f6f3cf4ef` 18:53:49-18:58:29 (4 min 40 s). Native
sessions: `a153e20d2` vanilla `184748Z` PASS 143 s and CotW `185027Z` PASS 120 s
(retained, superseded by the exact driver consumption); `f6f3cf4ef` CotW `190101Z` PASS
121 s, vanilla `185831Z` FAIL 134 s (coverage incomplete: the zombie lord whose Will
total was lowered rolled a natural 20, an automatic success, so the first-turn step could
not observe a failed-save recovery and the launch stopped before its later steps;
isolation restored, owner files verified; retained with its verdict) and vanilla
`190344Z` PASS 142 s on the unchanged candidate.

Round 9 (owner amendment 3: bounded cleanup and failure-forwarding repair), measured:
focused gate under 1 min with compilation (17 turn-undead tests); harness compile under
1 min. The full domain suite, first-turn gameplay campaign, census and UI checks were not
repeated (amendment 3, section 5: validation proportional to the repair; product source is
unchanged since `f6f3cf4ef`, verified with `git diff f6f3cf4ef -- src/`). An independent
read-only review of the complete affected cleanup paths and their callers (not only the
diff) ran before any native run. It found one blocking gap (a unit's destruction completes a
frame later, so a release could report success with a spawned unit never removed and no
later check for top-level steps) and several minor ones (live-state checks only at the end;
extra-route objects compared by change only; fault injection after known contamination;
survivors not adopted by two wrappers; a destroyed silenced unit dropped silently; a spawned
unit without a view never owned; holder clearing sharing a release step). All were corrected
and re-reviewed; the re-review found nothing blocking, and its two worthwhile minor points
(units kept owned until seen destroyed; awake registration ended before the destruction
request) were corrected before the runs. The first session attempt at `60106ff8e`, on the
earlier `f6f3cf4ef` candidate, was refused at admission before anything was acquired (the
harness is a candidate input), so the candidate was rebuilt. `Build-Local`: `60106ff8e`
01:19:03-01:23:53 (4 min 50 s), `7429e9ceb` 01:24:44-01:29:29 (4 min 45 s), `ed4a7c442`
01:33:30-01:38:09 (4 min 39 s). Native sessions: `7429e9ceb` vanilla `20261129T012938Z` FAIL
139 s, retained with its verdict: every assertion of first-turn held (pool 6 -> 5, skeleton
and zombie lord failed, strong zombie lord passed), but a rule added in this round treated
10 of the 25 silenced area units, which the game destroyed during the step, as unrestored
brains. A destroyed unit holds no brain state to restore, so the rule was wrong. Those
units are now listed by identity and blueprint name in the probe result
(`silencedUnitsDestroyedMeanwhile`) instead of being dropped silently. Transaction
`ca9fef1e...` completed, registry restored, owner files verified. `ed4a7c442` vanilla
`20261129T013818Z` PASS 143 s and CotW `20261129T014057Z` PASS 125 s.

Round 10 (round-9 corrections, still under owner amendment 3), measured: focused gate under 1 min
with compilation (18 turn-undead tests); harness compile under 1 min. An independent read-only
review of the corrected unit handover chain, driver order and new controls found nothing
blocking before the build. `Build-Local`: `6fdeddc0a` 02:07:44-02:12:50 (5 min 06 s); product
source still identical to `f6f3cf4ef`. Native sessions on `6fdeddc0a`: vanilla
`20261129T021301Z` FAIL 94 s, retained with its verdict (coverage incomplete: the skeleton
whose Will total was lowered rolled a natural 20, an automatic success, and the strong zombie
lord rolled a natural 1, an automatic failure; every judged result was correct; transaction
`42faffa3...` completed, registry restored, owner files verified); CotW `20261129T021453Z`
PASS 128 s; vanilla `20261129T021737Z` PASS 144 s, rerun on the unchanged candidate.

Round 11 (round-10 corrections), measured: focused gate under 1 min with compilation (20
turn-undead tests); harness compile under 1 min; an independent read-only review of the
changes found nothing blocking before the runs. `Build-Local`: `bb6ce8a45` 02:35:31-02:40:19
(4 min 48 s); product source still identical to `f6f3cf4ef`. Native sessions on `bb6ce8a45`:
CotW `20261129T024031Z` PASS 126 s and vanilla `20261129T024254Z` PASS 143 s, both on the
first attempt.

Round 12 (round-11 corrections), measured: focused gate under 1 min with compilation (22
turn-undead tests); harness compile under 1 min. An independent read-only review of `593da8205`
found that a registration that throws stopped before that run's live checks (the same
"stop before an independent check" pattern) and that the drivers recorded the released probes
for the subscription check too late; both were corrected in `03b3c5159` before the native runs.
`Build-Local`: `593da8205` 03:05:57-03:10:41 (not run natively, superseded) and `03b3c5159`
03:11:26-03:16:07 (4 min 41 s); product source still identical to `f6f3cf4ef`. Native sessions on
`03b3c5159`: CotW `20261129T031618Z` PASS 139 s and vanilla `20261129T031853Z` PASS 143 s, both on
the first attempt.

## Native evidence (intermediate checkpoint)

Machine-generated projection of every admitted Turn Undead run, with source-record
hashes, restoration receipts and probe results:
[`docs/evidence/turn-undead/native-runs.json`](evidence/turn-undead/native-runs.json),
produced by `docs/evidence/turn-undead/extract_native_evidence.py` from the
lab's retained session and harness records. Raw logs, saves and profiles stay
in the lab.

### Checking registration inputs after frame yields

Successor review round 3 verified both preceding findings. The ordinary
registration loop now rereads the applicable packs and required keys against
its entry baseline immediately before each factory call. The same check
runs before the deliberate collision controls substitute their private
packs. Both existing late-baseline boundaries use the shared assertion
filter, with the predetermined diagnostics for their respective boundary.
Independent assertions affect the test verdict and preserve the cleanup
report and refusal.

The focused gate compiled production and passed 25/25 tests. The retained
`20261129T185835Z` late-unreadable row passes through both shared verdict
calls. Adding a cleric calculator assertion at either boundary makes that
assertion reach the enclosing verdict. Cleanup and the slot's refusal
preserve their recorded values. The exact-reference development package
passed strict validation in 356.7 s and the harness compiled in
1.5 s.

Guarded run `20261130T025441Z-umm-0.31.1-turn-undead-cotw-registration` passed in 194.6 s using the
same three-step recipe and 360 s launch deadline. Ten normal registrations
passed in the unmodified input case. In the late-missing-key case the
observer completed the healthy registration, yielded, removed
`KMG.TurnUndead.Duration` from a private CurrentPack input and refused to
start the second factory call. The private key remained absent. The cleanup
report named the missing input and the slot refused reuse. Both late-baseline
controls and both intentional factory collision controls also passed.

Producer `94400f1b6a2abceade5192b62680b280664cb121`.
ZIP SHA-256 `db6901880a1a66c36f8e38225addbe911bfde1b24c58ea3282c9dd0631c95c77`.
Product DLL SHA-256 `9cc03c691e39c46f9ee7880a5ae6f51fb623186a25e1f19e0cd933e3e1adbd90`.
Harness DLL SHA-256 `241becd58c4c6f9f124b01180086305e061cb1f0922e13bc67ab811d569c831b`.
Transaction `73d8e094bf244d93977feccb207fde9f` completed with verified restoration
and protected owner files. Earlier results retain their original producers.

### Verifying the original localization baseline and core assertions

Successor review round 2 verified the five preceding findings. Its two
new findings concern the test wrapper. The observer checks the selected name
against the value used by the product factory immediately before installing
private copies. A rejected or unreadable baseline reaches the cleanup ledger
and stops before registration. The wrapper applies the same full core
registration check as the child and retains independent child assertions
separately from cleanup.

The focused gate passed production compilation and 24/24 tests. The replay
uses the retained `20261129T183325Z` paladin row with its actual cleanup
entries. It accepts the recorded result, reports a cleric fallback as an
independent test failure with identical cleanup, and preserves a separate
child assertion. The exact-reference development candidate passed strict
validation in 295.1 s. The committed harness compiled in
1.5 s.

Guarded run `20261129T185835Z-umm-0.31.1-turn-undead-cotw-registration` passed in 176.3 s, using the
same three-step session recipe and a 360 s launch deadline. Both late
baseline controls go through the tested wrapper and real probe slots.
Two equal rejected values produced two named pack observations. An
unreadable CurrentPack supplied after entry produced one named observation.
Neither case applied the planned injection or started a full registration.
The tested wrapper consumed no baseline failure and the enclosing slot
reported unrestored isolation and refused reuse. The earlier healthy
injection and registration controls passed.

Producer `9fe9709e454e1172a388cb55e13c1d4c62b45bf8`.
ZIP SHA-256 `d9d356be9da891a99346786eb21c1d8413519c851db94bbb5cc54b705ba1245f`.
Product DLL SHA-256 `9f74c6ee95d8a279ed50bf3a5bf157ce17220d7647b97b2051db6674d0cdd7cc`.
Harness DLL SHA-256 `de074f404b1766e2132741e9b74fd5f572e644aaecaf692fd6dc0aa5637e3b07`.
Transaction `29fc4931f965483cb648aedd2818c759` completed with verified restoration
and protected owner files. Earlier results retain their original producers.

### Successor enrollment and negative registration controls

The successor foreground Codex enrollment is
`kmg-codex-turn-undead-20261129123832-cc13`, with a 25-round limit.
The 12 predecessor rounds are archived at `ddc821b0a`. The successor
mission contains the original mission, the three owner amendments and the four
inherited findings. See the successor's first review on draft PR #230.

The registration observer sends both the core localization exception and the
optional paladin diagnostic to the restoration ledger. Its four negative
controls exercise the real observer and wrapper on the guarded copy: an
unreadable private baseline before a separate control is requested, the loss
of just the extra object, and equal rejected values for the cleric and
paladin extra keys in both private packs. The collision fixture uses temporary
private pack references only during the synchronous registration call. It
restores the actual references before observing the result. Each control
requires exact cleanup failures and refusal from its enclosing slot.

The local focused gate passed production compilation and 23/23 tests in
8.7 s across its two measured steps. The exact-reference development build
(`turn-undead-first`, focused filter `turn-undead`) passed in
482.6 s. The committed loader harness compiled in
2.3 s.

The full CotW launch `20261129T181212Z-umm-0.31.1-turn-undead-cotw-contracts` timed out after 931.5 s overall.
The player log reached loader startup and XInput discovery before any
in-process identity or harness result. The first focused attempt
`20261129T182904Z-umm-0.31.1-turn-undead-cotw-registration` timed out after 211.9 s, at LoadingSave step 0. Its
210 s launch deadline produced a 150 s harness budget. The main-menu event
was recorded at 151.2 s. Both failures are retained, with restoration and
the owner files verified.

The focused CotW run `20261129T183325Z-umm-0.31.1-turn-undead-cotw-registration` passed all three steps in 198.4 s.
The 360 s launch deadline left a 300 s harness budget. The run reused the
profile and fixture with the same package and harness, and ran
only the contracts and two registration steps. The local session recipe was
derived from the committed CotW session by keeping those steps and the first
three startup log checks. Its SHA-256 was
`c88256744852cb80fa2f04052f13f16765bf061d93a1526ae242b595695209e0`.
Its ten ordinary private registrations left no strays or unreleased private
objects. The healthy paladin extra route and contained private GUID collision
both behaved as expected. All eight original stop controls also passed.

- An unreadable CurrentPack dictionary supplied in the private baseline
  stopped the observer before registration. The requested control was never
  applied. The enclosing slot received the one named failure and refused reuse.
- With only the supplied extra object lost during child release, the
  calculator was still alive. The wrapper cleaned up the remaining calculator
  and forwarded both named failures. The enclosing slot refused reuse.
- The same rejected value in both private packs caused the real registry
  factory to reject `KMG.TurnUndead.Cleric.Name` with an exception or report
  `KMG.TurnUndead.PaladinExtra.Name` through the optional-route fallback.
  Each observer started one registration, started zero after detection,
  found no stray objects, restored the originals and recorded the exact
  named failure. Both enclosing slots refused reuse.

Producer `47068d6caac5687dbed9d04e6de3f01a64a260d8`.
ZIP SHA-256 `8425670876d109753ec02db8da5f4f7c110467f92e343bec004e9cdccb847291`.
Product DLL SHA-256 `cc58da8be507b567e6c9505c82ec11a1bfaa789305cd2970b1c7baebc203b27a`.
Harness DLL SHA-256 `637854d79249446d8b38b8c5428e1b410ed5a9ae27f2a42706cecfbc353131cf`.
Transaction `82b93ec8e8e3458287cc40171bb83fbf` completed with registry restoration
and protected owner files verified. The vanilla first-turn evidence still
identifies its original producer. Independent review is pending.

### Current observer corrections (round-12 findings)

- R11-F1 replays `20261129T031618Z` with only the calculator expected. The
  plural verdict consumes neither failure. The failure ledger and
  outer probe slot report the foreign object and refuse reuse.
- R11-F2 checks the actual localization baseline before changing a private view.
  The unreadable-pack control substitutes its input before the reader checks
  the dictionary. The wrapper requires verified application and recovery
  before it consumes a text fault.
- R12-F1 checks both wrapper-owned objects for native liveness after the child's
  release and before the wrapper destroys them. A destroyed Unity object
  differs from an omitted reference.
- R12-F2 forwards the optional paladin route's localization collision to the
  cleanup ledger. The observer stops after completing the current run's
  cleanup and live-state checks. A focused test replays the diagnostic from
  the product code through an enclosing slot and distinguishes the private
  blueprint registry collision.

The local focused gate (`Invoke-KmgGate.ps1 -Filter turn-undead`) passed
production compilation and 23 tests from the assigned worktree in 3.6 s.
The first invocation used the other worktree as its current directory and
failed 12 fixture-dependent tests. The corrected invocation loaded this
branch's fixtures. The standalone loader harness compiled in 2.4 s against
the installed 2.1.7b references and pinned UMM/Harmony12.
The exact-reference development build
(`Build-Local.ps1 -DevelopmentPurpose turn-undead-first -DevelopmentTestFilter turn-undead`)
passed in 5 min 10 s, including 23/23 focused tests and strict package
validation. The harness compiled from the committed candidate in 1.6 s.

The guarded Call of the Wild session
`20261129T165727Z-umm-0.31.1-turn-undead-cotw-contracts` passed in 2 min 58 s (151 s inside the launch).
All seven top-level steps completed with restored isolation. The ten private
registrations left zero stray objects and zero live private objects after
release. The healthy extra route was present, and a private blueprint GUID
collision stayed contained. Each of the four text controls started with a
healthy actual baseline, applied its private fault, stopped before any
registration, verified recovery and refused reuse of its child slot. In the
mixed-object case both objects survived the child release and its report
contained both observations. The focused retained-row replay checks outer-slot
refusal when the calculator alone is expected.

The producer was `dad02402d44e3f824be80b24d67a64ce47899340`.
Package SHA-256 `df73e204752b9287ef16930ef2241cf1cf770dfda37a414dfd8817705cbb3309`.
Product DLL SHA-256 `77a40e4b854bb8e4d5597951439699705bf0fb486fadf9ef58a219fddbbc32a5`.
Harness DLL SHA-256 `cf84bd946269b58490a753310464613654f584a08c6d42832220724882b960f1`.
Transaction `ac85b4f3dc9a4e7a8c64ef7ea3a58b2b` completed. The runner verified
registry restoration and the protected save and installation hashes.

The localization-collision stop uses focused replay evidence. The native
session exercised the healthy route, the private registry collision and the
private text controls. This observer correction changed only the CotW
registration modes, so the prior vanilla run retains its original producer.
Formal review and the final acceptance checkpoint are pending.

### Round 12 (round-11 corrections), candidate `03b3c5159`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261129T031853Z-umm-0.31.1-turn-undead-first` (PASS 143 s) and Call of the Wild alone `20261129T031618Z-umm-0.31.1-turn-undead-cotw-contracts` (registration stop check now with eight controlled cases; PASS 139 s) |
| Candidate | producer commit `03b3c5159`, package `5646f2d880034f67c3678d826c638ce4451e4308569db77c0a7ca5892b36b9f5`, DLL `8479713b2fc33ba609ce8950af2aca393b7de266b6fa28a4a5272aa7947ddd1f`; product source identical to `f6f3cf4ef` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `80e14987bee51185840f345f461b032bd62bd0c11954238697baea821ff979e0` |
| Restoration | each run's `transactionId`, `runtimeLease`, `registryRestored` and `ownerIntegrity` in `native-runs.json`: both transactions succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |

What changed (round-11 findings):

- R11-F1: every independent read-only entry check of the registration probe now runs before its one entry stop. These are the calculator census, unreadable packs, empty, missing or conflicting Turn text, the live identity, DC summary, extra route and text checks, and extra-route ownership. A controlled fault can therefore never hide another. The actual Turn text snapshot is kept for the later comparisons; a control changes only the view the text checks read. Within each complete registration, a run whose registration throws stops only after that run's live checks.
- R11-F2: a localization pack that is present but has no readable string dictionary, which registration refuses, is now distinguished from an absent one and stops the probe at entry. So does a required key whose value differs between the packs, since registration would be refused by the collision only after allocating its fleeing-buff clone and state. After each complete registration, a census of Turn-named objects that are new and outside the registration result observes and adopts any stray (for example partial objects of a refused factory), and a registration that throws stops the loop. Not observed natively: a collision present identically in every pack, which the census is there to catch.
- R11-F3: the drivers and the standalone abandon check judge recovery with the trace handles of every probe they released (`AnySubscriptionOpen`). A disposal that throws keeps its handle (`TurnUndeadObserverRules.ReleaseHandle`), so it blocks consumption.

Observed:

- CotW `031618Z` healthy registration: entry with two readable packs, 32 Turn keys, all 16 required keys present with equal values, no foreign calculator or extra-route object; ten complete registrations, no Turn object outside any result (`turnObjectsOutsideResult` empty in every run), no problems.
- Registration stop check, eight controlled cases, each consumed exactly after verified recovery, each slot refusing reuse: withheld object, leak 1 -> 2, pre-existing calculator, empty text baseline and missing key (as before). Three are new. `unreadablePack`: CurrentPack read as unreadable gives one entry observation, with no plan call. `conflictingTextValue`: a different `KMG.TurnUndead.Fleeing.Name` value in one pack's view gives one entry observation naming both packs, with no plan call. `preexistingWithForeignExtra`: the pre-existing calculator plus an independently unowned object named `$KMG_TurnUndead_PaladinExtra_ForeignControl`; the child reported both in its cleanup report and ran zero plan calls, and the wrapper consumed both predetermined observations only after destroying both objects it owned.
- Vanilla `031853Z`: every driver case verified recovery (units, brains, pause, every released probe's subscription) before consuming; all other steps unchanged.
- Domain `turn-undead.observer-open-subscription-blocks-consumption` replays the retained 190344Z recording row with a throwing trace disposal and the retained handle. Recovery is not verified, nothing is consumed, both failures reach the outer slot and reuse is refused. `turn-undead.observer-multiple-controlled-faults` shows that two predetermined faults are consumed together. Judged by the first fault alone, the second is forwarded and stops reuse.

### Round 11 (round-10 corrections), candidate `bb6ce8a45`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261129T024254Z-umm-0.31.1-turn-undead-first` (PASS 143 s) and Call of the Wild alone `20261129T024031Z-umm-0.31.1-turn-undead-cotw-contracts` (registration stop check now with five controlled cases; PASS 126 s) |
| Candidate | producer commit `bb6ce8a45`, package `6e2745ddd8636c296559ed01ce5850bfde6230aafc76c9eb696b83ab112b109e`, DLL `7334a024fd9f265aaac78b497611a2de2ca7d5734f35dbaec8ef14afdf8c506b`; product source identical to `f6f3cf4ef` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `0d7ac0b16e8cf0819c6ad6a7d40d4902a72c0f26733bc25f508a015d99cabd29` |
| Restoration | see each run's `transactionId`, `runtimeLease`, `registryRestored` and `ownerIntegrity` in `native-runs.json`: both transactions succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |

What changed (round-10 findings):

- Recovery is decided from the actual state of what was waited for (R9-F2). `TurnUndeadObserverRules.RecoveryVerified` needs the pause flag restored, no silenced brain still off, the subscription closed, none of the units the caller waited for still present, and no new observation. All three callers use it: both drivers and the standalone abandon check. An already-reported survivor therefore blocks consumption and any deliberate injection.
- Unit removal is guarded per unit (R10-F1). `TurnUndeadObserverRules.RequestRemovals` gives each unit's deregistration and destruction request its own boundary, keeps one identified entry per unit, and always reaches later units. A requested unit stays owned as pending.
- Every required Turn text key must be present in each distinct live localization pack before registration (R10-F2). There are 16 keys from the live set (flight, feat, duration, saving throw, and a name and description per route), read from `CurrentPack` and from `CurrentPackFast` when it is a separate pack. Each missing key is an observation at entry and stops before the first plan call.

Observed:

- CotW `024031Z` registration entry: two distinct packs (`CurrentPack`, `CurrentPackFast`), 32 Turn keys read, all 16 required keys present in each; ten complete registrations with no problems.
- `cotw-registration-boundary-stop.missingTextKey`: the baseline was read without `KMG.TurnUndead.Duration` in `CurrentPack`. The child recorded "entry: required Turn text key KMG.TurnUndead.Duration missing from localization pack CurrentPack, so registration would write it into the live pack" in its cleanup report and ran no plan call or registration. The live text was unchanged, and the slot refused reuse. The other four stop cases passed as in round 10.
- Vanilla `024254Z`: every driver case recorded `recoveryVerified` from zero units remaining and zero brains still off before consuming; unit-release-check, abandon-observed-check and the stop checks passed unchanged.
- Domain `turn-undead.observer-reported-survivor-blocks-consumption` covers the controller's case. It replays the retained 190344Z completed-injected row with one already-reported survivor (spawnedRemaining 1, no new observation). Recovery is not verified, nothing is consumed, both entries reach the outer slot, and reuse is refused. With no survivor, the injected entry is consumed once. `turn-undead.observer-unit-removal-per-unit` covers two targets: when the first one's deregistration or destruction request throws, its identified failure is kept, the second is still attempted, and the slot refuses reuse.

### Round 10 (round-9 corrections), candidate `6fdeddc0a`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261129T021737Z-umm-0.31.1-turn-undead-first` (round-9 steps plus unit-release-check; PASS 144 s) and Call of the Wild alone `20261129T021453Z-umm-0.31.1-turn-undead-cotw-contracts` (round-9 steps plus cotw-rollback-stop and a fourth registration-stop case; PASS 128 s) |
| Candidate | producer commit `6fdeddc0a`, package `78e863ea01d515fa4da22167b686c6ca38d479e58fa9e372a048527630c73810`, DLL `a72d640301216172a5466e4763e316227450e977f75b6a02f5d520f171a008c2`; product source identical to `f6f3cf4ef` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `c06d46402219b02aed386b37c7fcb4a6e3e1861181b955ff1c4e448df380e71c` |
| Restoration | vanilla: lease `runtime-20261129T021745Z-4e0c...`, transaction `f9bc06f3...`; CotW: lease `runtime-20261129T021501Z-2de2...`, transaction `52fa85c4...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |
| Other round-10 run | `20261129T021301Z` (vanilla, FAIL: coverage incomplete on a natural 20 and a natural 1; see Validation time), retained with its verdict |

What changed (round-9 findings):

- Units stay owned through confirmed removal (R9-F1). A requested unit moves from the spawned list to a pending list and leaves ownership only when it is seen destroyed after a frame wait. At Release, a unit still pending passes explicitly to the owner that waits for it: the abandon check for its nested probe, a driver for its abandon probe, the recording check for its driver. With no such owner, the unit is reported by identity ("removal not confirmed at release"), so no slot certifies isolation while the unit may still exist.
- The drivers hold each child outcome across their recovery wait (R9-F2). They check pause, brains, subscription and units, and only then consume the predetermined failure. A driver ended during the wait forwards the outcome whole ("(unjudged)"). A deliberate residual brain is injected only after recovery was verified, then checked again.
- The CotW rollback probe stops at any stage whose private rollback differs from the original snapshot (R9-F3). The differences are recorded, and there is no rollback-complete signal and no further publication on that fixture.
- An empty or unreadable live Turn-text baseline is a restoration observation at entry and stops registration before the first plan call (R9-F4).

Observed:

- `unit-release-check` (vanilla `021737Z`): a first-turn probe was terminated directly through its slot at its first yield, with one live spawned unit and no owner waiting. Its cleanup report held exactly "disposable units: unit 6a8cc535...: removal not confirmed at release (destruction requested; no owner waits for it)". Isolation was unrestored and the slot refused reuse. The wrapper then took the unit over, saw it removed one frame later, and only then consumed that entry. Normal one-frame removal is still shown by every probe's `ownUnitsRemoved`.
- Drivers (`021737Z`): each case verified recovery before consuming. In the recording check the driver, ended during its wait with one unit pending, forwarded the distinct failure unjudged; the recording probe confirmed the unit removed and consumed exactly that text. The stop and observed-stop checks passed with their exact expectations, and abandon-observed-check injected its residual only after verified recovery.
- `cotw-rollback-stop` (CotW `021453Z`): the controlled leftover parent produced exactly the problem "isolated publication: private rollback left changes: Cleric.parent". The probe stopped there: no drift stage and no rollback-complete signal. The fixture was released whole (isolation restored, no objects or holders left) and the live publication was unchanged.
- `cotw-registration-boundary-stop.emptyTextBaseline`: the baseline read as empty produced the entry observation in the child's cleanup report. No plan call or registration ran, the live Turn text was unchanged, and the slot refused reuse. The healthy probe read 16 keys at entry.

### Round 9 (owner amendment 3), candidate `ed4a7c442`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261129T013818Z-umm-0.31.1-turn-undead-first` (PASS 143 s) and Call of the Wild alone `20261129T014057Z-umm-0.31.1-turn-undead-cotw-contracts` (PASS 125 s) |
| Candidate | producer commit `ed4a7c442`, package `226ab256e5302b63dc02bb31ce849af5dbd933eb4ee49cd5af9426e7d316ac97`, DLL `44612040ee1b885d18b5191378bb779c9b579923a7ebb1165627a8c5493c26d4`; product source identical to `f6f3cf4ef` (only the observer changed) |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `65d66b0c6cd5e2b723323fc1bf6fda9d438caad74aa16044a02ea10be99c80a9` |
| Restoration | vanilla: lease `runtime-20261129T013826Z-7d88...`, transaction `9ceba92f...`; CotW: lease `runtime-20261129T014105Z-b2e4...`, transaction `d084a781...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |
| Other round-9 run | `20261129T012938Z` (vanilla, FAIL on an over-strict observer rule; see Validation time) on `7429e9ceb`, retained with its verdict |

Three rules (owner amendment 3) now hold on every Turn Undead cleanup path, through shared engine-free operations in `TurnUndeadObserverRules.cs` that the probes and the domain suite both use:

- Rule A (known contamination stops further mutation): every restoration observation, whether the problem existed before, during or after an operation or arose in cleanup, is recorded with `ObserveRestorationFailure` in the cleanup report the probe's Release returns, and stops further cases. The registration probe checks at entry for calculator instances it does not own (an absolute check, so 2 -> 2 is caught) and for extra-route objects that do not belong to the live registration's extra child. It also checks the live identities, DC summary, extra route and Turn text at entry, after every complete registration and at the end. The CotW rollback probe checks the live publication after every stage and refuses substitute holders another probe left set. Fault injection is skipped once contamination is known. A pre-existing object stays distinct: the probe reports it and leaves it to its owner.
- Rule B (only the predetermined failure is consumed): the abandon drivers, the recording probe and the recording stop check build the complete expected failure (child identity, origin, exception type, marker) before reading a report, and consume it only by exact equality, when it occurs exactly once (`ExactOnce`). Forwarding is one shared operation (`ProbeFailureLedger`), and the domain suite drives it through real `ProbeSlot`s.
- Rule C (cleanup succeeds only when its result holds): every release step attempts each owned item in its own boundary and checks its result afterwards, whether or not the attempt threw (`ReleaseOwned`). This covers fixture objects, registration-run objects, area brains, awake registrations and unit blueprint clones. Each survivor stays owned and is one entry carrying the exception if any; different items stay distinct entries. A probe that reaches its end removes its own units and waits to see them gone, reporting any that remain; an abandoned probe's frame-waiting owner checks removal. Wrappers adopt every survivor of a child's release.

Owner acceptance set, observed:

| Case | Evidence |
| --- | --- |
| Clean calculator count 1 -> 1 | CotW `014057Z` registration boundary: entry 0 foreign instances, copy check 1 -> 1, ten complete registrations, no problems |
| Extra calculator introduced, 1 -> 2 | `cotw-registration-boundary-stop.calculatorLeak`: zero complete registrations (`stoppedAfter` copy configuration), "calculator instances 1 -> 2" in the child's cleanup report, the injected instance destroyed by its Release, slot refused reuse |
| Extra calculator already present, 2 -> 2 | `cotw-registration-boundary-stop.preexistingCalculator`: the child found 1 instance it did not own at entry, recorded it in its cleanup report, ran no copy check and no registration (`stoppedAfter` entry), left the instance alive (`keptByChild`), slot refused reuse; the wrapper (its owner) destroyed it and consumed exactly that observation |
| One expected injected failure, recovery verified | vanilla `013818Z` abandon-interrupt injected cases and recording cases: each predetermined failure consumed once; stop wrappers consume only after verifying recovery |
| Controlled failure plus donor loss; plus a second brain or unit residual | domain `turn-undead.observer-mixed-failures-outer-slot`: retained 190344Z and 190101Z inputs through `ControlledFaultVerdict`, the forwarding ledger and real slots; the independent failure is in the returned outer cleanup report, isolation is unrestored and the outer slot refuses the next probe |
| Expected marker under "release threw", with extra text, or duplicated | domain `turn-undead.observer-driver-exact-consumption` (retained 190344Z injected and distinct rows, each original consumed once; each altered entry reaches the outer report and stops reuse) and `turn-undead.observer-stop-check` |
| Two targets, first throws | vanilla `fixture-release-fault.throwing`: second destroyed; first still owned; one entry "... not released (its release threw InvalidOperationException: controlled destroy failure ...)"; slot refused; wrapper recovered and consumed it. Domain `turn-undead.observer-final-release-postcondition` |
| Two targets, first stays live without throwing | vanilla `fixture-release-fault.returning`: second destroyed; first still owned; one entry "... not released (its release returned)"; slot refused; wrapper recovered and consumed it. Domain test as above, including two survivors as two distinct entries |

Also observed: every probe that spawned units saw them removed one frame after the request (`ownUnitsRemoved`). The game destroyed some silenced area units during the steps (first-turn 10, selective 1, CotW gameplay 2), now listed in each probe's result (`silencedUnitsDestroyedMeanwhile` in `native-runs.json`; for example the prologue throne-room NPCs `Linzi_Neutral` and `RestovThroneGuard_Prologue`, which the fixture area removes itself). The extra-route identity baseline matched: all 11 objects at entry belong to the live extra child.

### Round 8 (round-7 corrections), candidate `f6f3cf4ef`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T190344Z-umm-0.31.1-turn-undead-first` (round-7 steps plus abandon-observed-check and fixture-release-fault; PASS 142 s) and Call of the Wild alone `20261128T190101Z-umm-0.31.1-turn-undead-cotw-contracts` (round-7 steps; the registration stop check now has two controlled cases; PASS 121 s) |
| Candidate | producer commit `f6f3cf4ef`, package `a4a2590d6c88065081057b1a1df8b58ab6340e27e566128f650d88230eb0f265`, DLL `555f0bf43c75c33a11822dc482aa0d232cfb2bef6fb9f3e502aa50f30dc4fe01` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `d34840208ad3bdaddba6d3db2d36ef5af80121c55ead45feb47a622ed891f4d7` |
| Restoration | vanilla: lease `runtime-20261128T190352Z-48f9...`, transaction `a9f69aba...`; CotW: lease `runtime-20261128T190109Z-5d42...`, transaction `34297a41...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |
| Other round-8 runs | `185831Z` (vanilla, FAIL: coverage incomplete, natural 20; see Validation time) on `f6f3cf4ef`; `184748Z` (vanilla, PASS) and `185027Z` (CotW, PASS) on `a153e20d2`; retained with their verdicts |

How a wrapper treats its child's cleanup report (round 8): every restoration a probe checks after a release it owns is its own observation (one per object, unit or term) recorded in the cleanup report its Release returns. A wrapper holds its child's final outcome from the moment it exists (forwarded whole by its Release if never judged) and consumes at most one failure: the exact observation of its own controlled fault, built in advance from the identified object or unit, and only after verifying the child's Release recovered it (`TurnUndeadObserverRules.ControlledFaultVerdict`). An unrecovered target or brain is adopted and reported by the wrapper. The older drivers likewise consume only the one failure a case injected on purpose, exactly once.

Observed in the round-8 vanilla run (`190344Z`):

- Every round-7 step as before; abandon-interrupt cases each consumed only their one injected failure.
- `abandon-observed-check`: after the standalone abandon check's release one restored brain (unit `535ba77c...`) was switched off again. The abandon probe recorded "abandon: silenced brain of 535ba77c... not restored" in its cleanup report; its slot reported unrestored isolation and refused reuse; its Release restored the brain; the wrapper consumed exactly that observation.
- `fixture-release-fault`: a child owned two fixture objects and the first one's final destroy threw. The second was destroyed (attempted), the first stayed owned and alive, the failure reached the child's cleanup report, the slot refused reuse; the wrapper then destroyed the first object and consumed exactly that failure.
- `abandon-interrupt-recording-observed-stop` and `abandon-interrupt-recording-stop` as in round 7, now consuming only their exact, built-in-advance faults.

Observed in the round-8 CotW run (`190101Z`):

- Every round-7 case as before. A new complete-registration donor whose archetype restriction has an empty asset GUID was refused (DC progression unreadable), with the core resolvable.
- `cotw-registration-boundary-stop`, two controlled cases: (1) a withheld private object (`TurnUndeadFleeingState ... #-622278`): one registration ran, the probe recorded that object's observation, its Release destroyed it, the slot refused reuse; (2) one extra calculator instance during the copy check: zero complete registrations started (`stoppedAfter` copy configuration), the probe recorded "calculator instances 1 -> 2", its Release destroyed the injected instance, the slot refused reuse. Each wrapper consumed exactly its one observation.
- `turn-undead.observer-controlled-fault` (domain): the verdict built from the identified unit or object refuses to consume anything from the retained old-format `180334Z` and `180612Z` rows, consumes exactly an identified, recovered fault, and fails (forwarding everything) with a second residual, a donor loss, a repeated fault, an unrecovered target or a missing fault.

### Round 7 (round-6 corrections), candidate `5f8b3c530`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T180334Z-umm-0.31.1-turn-undead-first` (round-6 steps plus abandon-interrupt-recording-observed-stop; PASS 142 s) and Call of the Wild alone `20261128T180612Z-umm-0.31.1-turn-undead-cotw-contracts` (round-6 steps plus cotw-registration-boundary-stop; PASS 120 s) |
| Candidate | producer commit `5f8b3c530`, package `615197f950b4559c888d8ae571765139c33b63b28ff0cdf003ce20424e898964`, DLL `0b98411a803bd227e78f401621d72b485d2f3f2c32b5b2e13b8533614f91ac05` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `0b57b1789bb4dbc1393e02cd3f80d8e8d2f910789c29fe27ba56ff35d9eac4a6` |
| Restoration | vanilla: lease `runtime-20261128T180342Z-eb79...`, transaction `f129d65c...`; CotW: lease `runtime-20261128T180620Z-4fab...`, transaction `7680889d...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every top-level harness step `isolationRestored` |

Observed in the round-7 vanilla run (`180334Z`):

- Every round-6 step as before (pending-destruction interruption with 1 unit pending, removed 1 frame later; recording stop after one outer case).
- `abandon-interrupt-recording-stop` now judged by the shared, domain-tested verdict (`TurnUndeadObserverRules.StopCheckProblems`): the first case returned exactly the separate and the distinct failures, and the recording probe reported exactly one assertion, the intended stop. `turn-undead.observer-stop-check` applies that verdict to the retained `172931Z` row (passes) and to the same row with the distinct failure deleted or an unrelated child assertion added (both fail).
- `abandon-interrupt-recording-observed-stop`: after the recording probe's first outer case one restored brain was switched off again (a controlled residual the probe owns). The probe recorded "silenced brains were not observed restored" as an observed restoration failure in its own cleanup report and started no second case (`outerCasesStarted` 1). This slot's outcome carried exactly that failure (`isolationRestored` false), reuse was refused, and the probe's Release restored the brain (`residualBrainActiveAfterRelease` true) after attempting every cleanup step.

Observed in the round-7 CotW run (`180612Z`):

- Every round-6 case as before. Three new complete-registration donors: a same-named substitute class (an isolated class named `HolyVindicatorClass` with a different asset GUID) was refused ("DC progression ... differs ... in class identities, archetype restrictions or statistic"); the same three genuine classes in reverse order kept an equivalent progression (extra route `present`, child classes in the donor's order, the same set as the lay on hands route); an archetype restriction was refused. In every run the core resolved, 0 private objects stayed live and extra-route objects stayed 11 -> 11.
- `cotw-registration-boundary-stop`: the first complete registration left one private object (a `TurnUndeadFleeingState` component) undestroyed, still owned by the fixture. The probe recorded "private objects 1 live after release" as an observed restoration failure in its own cleanup report and ran no further registration (`stoppedAfter` healthy, one run). This slot's outcome carried exactly that failure (`isolationRestored` false), reuse was refused, and the probe's Release destroyed the withheld object.

### Round 6 (round-5 corrections, owner amendment 2), candidate `8a81f42e6`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T172931Z-umm-0.31.1-turn-undead-first` (contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt, abandon-interrupt-recording, abandon-interrupt-recording-stop; PASS 143 s) and Call of the Wild alone `20261128T173211Z-umm-0.31.1-turn-undead-cotw-contracts` (contracts, cotw-rollback, cotw-rollback-interrupt, cotw-gameplay, cotw-registration-boundary; PASS 132 s) |
| Candidate | producer commit `8a81f42e6`, package `5645e1bed01df328d027a1f2084eb07b7e015545bc99aecd97486d7c860cd4f9`, DLL `0580407a8a75f29b1f90f35a6fd3deb70a2fcced1ae10cb4445bce9b20d7ad7f`; product sources identical to `32b81d412` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `6e336a814df349b84b069889edff7a933b452b43d6fe84cdb6273cccb48e8f76` |
| Restoration | vanilla: lease `runtime-20261128T172939Z-a1d0...`, transaction `3ca445a7...`; CotW: lease `runtime-20261128T173220Z-2bda...`, transaction `ca8c7793...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every harness step `isolationRestored` |
| Earlier round-6 runs | `20261128T171850Z` (vanilla, PASS) and `20261128T172130Z` (CotW, FAIL: observer defect in the new check, see Validation time) on `32b81d412`; retained with their verdicts |

Observed in the round-6 vanilla run (`172931Z`):

- Every earlier step as in round 5 (rolled DC 15; pool 6 -> 5; 14/14 brains; selective ally excluded with the feat). The driver's deferred-destruction window now opens only while units are pending: the two interrupted abandon cases had 1 unit pending at the window and it lasted 1 frame; the completed case (whose child already waited for destruction) had none and opened no window.
- `abandon-interrupt-recording`: the driver interrupted its abandon child after the nested probe's first yield, so the child's release requested destruction of its spawned unit while it still existed. The outer check, reading in the same frame the driver yielded, interrupted the driver with `pendingDestructionAtInterruption` 1. The outer outcome carried the distinct child failure, isolation was not restored, the next probe was refused, and the unit was removed 1 frame later (`spawnedRemaining` 0); pause flag and 14/14 brains restored. Continued instead, the driver stopped after its first case (`driverCasesStarted` 1).
- `abandon-interrupt-recording-stop`: the recording probe's first outer case returned the expected distinct marker plus a separate cleanup failure from its driver. Exactly one outer case started (`outerCasesStarted` 1), the separate failure survived the recording probe's release into this slot's outcome (`isolationRestored` false), and the slot refused reuse; that one case still interrupted with 1 unit pending and saw it removed.

Observed in the round-6 CotW run (`173211Z`):

- Contracts, `cotw-rollback`, `cotw-rollback-interrupt` and `cotw-gameplay` as in round 5 (cleric 5 / Holy Vindicator 2 rolled DC 16, cleric 5 / fighter 2 DC 15; extra-channel cast: extra 2 -> 1, lay on hands unchanged; lay on hands cast: 5 -> 3, extra unchanged).
- `cotw-registration-boundary`, core calculator plan: healthy -> `progression`; two calculators -> `fallback` (cleric only) with a report; strict mode refused. A calculator named like CotW's but without its `StatType` field made the product's copy throw while being configured: the plan fell back with `MissingFieldException` reported, and instances of that calculator type stayed 1 -> 1 (the failed copy was destroyed; the donor's calculator stayed live).
- Complete registration (`TurnUndeadBlueprints.Register` with its final whole-set validation) against a private copy of the blueprint library (every live blueprint except the eleven Turn identities, the CotW extra harm replaced by an isolated donor), one run per donor:

| Donor | Extra route | Core result in the same registration |
| --- | --- | --- |
| healthy copy | `present`; child resolvable at `6e07413d...`, classes paladin + Holy Vindicator + Dawnflower Anchorite, identical to the lay on hands route | feat, flight buff and all eight direct/menu actions resolvable at their stable GUIDs; `dc=` all `progression` |
| second `AbilitySpawnFx` | refused: "ability contract is incomplete: distinct component names" (the child's own contract check, inside the boundary) | same |
| single-class (paladin) calculator | refused before construction: "DC progression (PaladinClass; Charisma) differs from the Paladin route's (PaladinClass + HolyVindicatorClass + DawnflowerAnchoriteClass; Charisma)" | same |
| no calculator | refused the same way | same |
| two calculators | refused: "DC calculator drifted: 2 DC calculators" | same |
| registry GUID collision at the extra child's GUID | refused: "Blueprint GUID collision" | same |

  In every run nothing threw; after release 0 of the run's private objects (95 with the extra child, 84 without) were still live, 0 of 34-35 donor components were destroyed, the private library held no leftover entry, and live objects named for the extra route stayed 11 -> 11 (no constructed child or component escaped). The live registration stayed intact: module `published`, all eleven identities resolvable, live `dc=` all `progression`, extra route `present`, and the 16 live Turn text keys unchanged.

### Round 5 (round-4 corrections), candidate `51aa86771`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T150437Z-umm-0.31.1-turn-undead-first` (contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt, abandon-interrupt-recording; PASS 142 s) and Call of the Wild alone `20261128T150715Z-umm-0.31.1-turn-undead-cotw-contracts` (contracts, cotw-rollback, cotw-rollback-interrupt, cotw-gameplay, cotw-registration-boundary; PASS 112 s) |
| Candidate | producer commit `51aa86771`, package `b2044d41e141680d73b5d50f5b43063b7ff92a10ba020ba0b5f4658c0abe76dd`, DLL `6218cc57be97be3e1f168bf7e1166c295c7d1d971cb6f394638e824db3c46e4c`; product sources identical to `67032b492` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `d875c1b05b7ddb408f1e434a57226547b41b4b157e5c736a17cf1012b410997b` |
| Restoration | vanilla: lease `runtime-20261128T150445Z-807f...`, transaction `4bc922b9...`; CotW: lease `runtime-20261128T150723Z-a383...`, transaction `271e43c4...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every harness step `isolationRestored` |
| Earlier round-5 runs | `20261128T145423Z` (vanilla, FAIL: the driver-recording check's interruption window was empty, see Validation time) and `20261128T145702Z` (CotW, PASS) on `67032b492`; retained with their verdicts |

Observed in the round-5 vanilla run (`150437Z`):

- Completion line `...;dc=cleric:native,paladin:native,hospitaler:native,empyreal:native;extraRoute=absent;cotw=absent;menuChildren=0`; contracts without problems. The compact projection now carries the vanilla `UndeadImmunities` descriptor masks with flag names (`BuffDescriptorImmunity` 6597704040704: Poison, Disease, Sickened, Shaken, Fatigue, Frightened, Exhausted, Stun, Confusion, Death, Bleed, VilderavnBleed; 4366631152: MindAffecting, Fear, Compulsion, Emotion, Charm, Daze, Shaken, Frightened, Confusion, Sleep, bypassed by `BloodlineUndeadArcana`; the matching `SpellImmunityToSpellDescriptor` masks) and the wizard donor's failed-save application: `FrightenedUndead`, `ContextDurationValue` Minutes, dice Zero, bonus 1 (`Simple`), as child.
- First turn, undead caster, selective, abandon and abandon-interrupt as in round 4 (rolled DC 15; pool 6 -> 5; 14/14 brains; injected cases unrestored with the next probe refused; selective ally excluded with the feat).
- Abandon-interrupt-recording, through a further probe slot, with a cleanup failure the driver does not expect: interrupted while the driver held its post-outcome window -> the outer outcome carried that failure, isolation not restored, next probe refused; continued -> the driver stopped after its first case (`driverCasesStarted` 1) with the same verdict and reported "genuine cleanup failure; no further case runs". In both, the pause flag, 14/14 brains and every spawned unit were restored.

Observed in the round-5 CotW run (`150715Z`):

- Completion line `...;dc=cleric:progression,paladin:progression,hospitaler:progression,empyreal:progression;extraRoute=present;cotw=present 1.14.4c-2.1;menuChildren=5`. Contracts: CotW `UndeadImmunities` masks 1152928102272876800 (a CotW-defined descriptor value outside the native flag names) and 16 (MindAffecting, bypassed by CotW's `BypassUndeadImmunity`); native harm saves under CotW reached through `ContextConditionHasNegativeEnergyAffinity`, conditional DC adjustment count 0; `IncreaseSpecifiedSpellsDC.BonusDC` `ContextValue` `Simple` 2 (Improved Channel), 1 (Sacred Conduit), 3 (Consecrate); every Turn identity exactly once on every list.
- `cotw-registration-boundary` (product `PlanDcCalculator` and `BuildPaladinExtra`, isolated donors): healthy cleric donor -> `progression` (cleric, Holy Vindicator, Dawnflower Anchorite; Charisma); the same donor with a second DC calculator -> `fallback: 2 DC calculators` with the cleric-only native calculator and a `cotw.dc-progression-unavailable` report; strict mode refused it. Healthy extra donor -> `present`, child built with the progression calculator and `PaladinExtraChannelResource` x1; extra donor with two calculators -> `drift: ... 2 DC calculators`, nothing built or attached, no exception, `cotw.extra-route-unavailable` reported; a failing registration delegate -> `drift: ... isolated registration failure`, contained. The live registration stayed intact: module `published`, feat `fd2d5083...` and flight buff resolvable, all eight source actions resolvable, live `dc=` all `progression`, extra route `present`.
- `cotw-rollback`, `cotw-rollback-interrupt` as in round 4 (drift reported `cotw=failed;directVisible=4`, zero differences; live handle 20 undo actions unchanged; interruption restored, no fixture left).
- `cotw-gameplay`: cleric 5 / Holy Vindicator 2 rolled DC 16; cleric 5 / fighter 2 rolled DC 15 (10 + half of 7 or 5, rounded down, + 3, as the action text states). Paladin: extra-channel cast -> 1 tracked undead rolled (DC 15), extra 2 -> 1, lay on hands unchanged; lay on hands cast -> 2 tracked undead rolled (the earlier skeleton still in range and the new one), lay on hands 5 -> 3, extra unchanged; without the feat, extra 0 and the extra child unavailable.

### Round 4 (owner amendment 1), candidate `fb504c2af`

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T140857Z-umm-0.31.1-turn-undead-first` (contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt; PASS 142 s) and Call of the Wild alone `20261128T141137Z-umm-0.31.1-turn-undead-cotw-contracts` (contracts, cotw-rollback, cotw-rollback-interrupt, cotw-gameplay; PASS 112 s) |
| Candidate | producer commit `fb504c2af`, package `a1292998095a2cf23d5b5cb84b00ab069402d492e19ce67a92c09082e444fb5b`, DLL `7bb6ba510b94fd3a3b3f5b48df261f9a46a027e68a1691a7bd7d4a0b9b10944d` (loaded, `identity.productSha256`); product sources identical to `80983dc91` |
| Observer | `tools/LoaderCompatHarness` at the producer commit; harness DLL `eb7080c5af6ad5bfd9edc8c233b35c8e17ac3cd872cdbc4f799b7c6934ddc800` |
| Restoration | vanilla: lease `runtime-20261128T140905Z-2e11...`, transaction `d1bcd4c8...`; CotW: lease `runtime-20261128T141145Z-8eb3...`, transaction `56416f96...`. Both: transaction succeeded, registry restored and verified, owner integrity verified; every harness step `isolationRestored` |
| Earlier round-4 runs | `20261128T135648Z` (vanilla, PASS) and `20261128T135954Z` (CotW, FAIL on the session's own log expectation, all harness steps passed) on `80983dc91`; retained with their verdicts |

Observed in the round-4 vanilla run (`140857Z`):

- Completion line `...;extraRoute=absent;cotw=absent;menuChildren=0`; contracts without problems: per-identity membership of the 8 Turn identities on `ChannelResistance4`; both saves of every native harm donor carry 0 conditional DC adjustments; every constructed Turn save carries none.
- First turn (cleric 5 / fighter 2, Cha +3): pool 6 -> 5; rolled DC 15 on every Turn save; the calculator-less preview reads 16 (recorded only). Judged from the rolls: skeleton failed (effect), zombie lord failed (effect), Will-raised zombie lord passed (no effect); the living channeler, the skeleton 16.0 m away and the living hostile rolled nothing.
- Movement sample (13 s): skeleton 2.34 -> 15.50 m, zombie lord 4.63 -> 18.45 m. Zombie lord: two failed round saves (effect kept); after its Will was raised, a passed save ended the effect 4.67 s later. Mindless skeleton: no repeat save; its effect lifetime, measured separately, ended 61.88 s after the cast.
- Undead caster: the undead channeler rolled one Will save at DC 15 and passed (no effect); the skeleton beside it failed (effect); the living control rolled nothing.
- Selective: without Selective Channel the enemy and the allied skeleton both failed and were turned; with it the enemy failed and was turned and the ally rolled nothing.
- Abandon: the suspended child probe's release restored the pause flag, 14/14 brains and its spawned unit; its report was merged into the abandon probe's own.
- Abandon-interrupt through the harness's own probe slot: interrupted cleanly -> restored, next probe allowed; interrupted with an injected nested cleanup failure -> state restored (14/14 brains, units removed, subscription closed) but isolation reported not restored and the next probe refused; run to normal completion with the injected failure -> the same, and the completed abandon check also reported the failure. Only the harness's own injected marker appeared among the failures.

Observed in the round-4 CotW run (`141137Z`):

- Contracts: registry read (533 entries), none a Turn identity; the five supported plain positive-harm entries present once each; an engine without `channel_entires` reported unreadable; every Turn identity (9, including the paladin extra child) exactly once on Improved Channel, Sacred Conduit, Consecrate and all 13 CotW resistance lists; the duplicate-substitution control failed as required. Every Turn action's calculator lists its source class plus Holy Vindicator and Dawnflower Anchorite with the source statistic (Wisdom for Empyreal), matching the donors.
- `cotw-rollback` (isolated surface): publication and exact rollback; drift through `PublishCotwWithEngine` reported `cotw=failed;directVisible=4` and the warning "...reduced compatibility... Call of the Wild DC seam sacred_conduit drifted (field missing)...", with zero differences from the pre-publication snapshot; optional-null `consecrate_buff=absent`; an already-populated publication changed nothing; re-publication equalled the first; swapped parents failed the checker. Live publication: same handle, 20 undo actions before and after, no graph difference.
- `cotw-rollback-interrupt`: interrupted right after the isolated rollback; restored verdict, 0 of 47 fixture objects left, substitute holders cleared, live publication unchanged.
- `cotw-gameplay` through the Turn menu children: cleric 5 / Holy Vindicator 2 rolled DC 16; cleric 5 / fighter 2 rolled DC 15 (Charisma +3). Paladin 4 (Cha +3, lawful good) with Extra Channel (Paladin): lay on hands 5, extra-channel 2; the extra-channel child spent extra 2 -> 1 with lay on hands unchanged; the lay on hands child spent 5 -> 3 with extra unchanged; both DC 15. A paladin without the feat: extra 0, extra child unavailable, lay on hands child available.

### Round 3 runs (candidate `e06386e19`)

| Field | Value |
| --- | --- |
| Runs | vanilla `20261128T115645Z-umm-0.31.1-turn-undead-first` (steps contracts, first-turn, undead-caster, selective, abandon, abandon-interrupt; PASS 142 s) and Call of the Wild alone `20261128T115425Z-umm-0.31.1-turn-undead-cotw-contracts` (contracts, cotw-rollback; PASS 100 s) |
| Candidate | producer commit `e06386e19d7d1b42b61d341a9ff9f5db96c7f4d2`, package `6e692d4e119658866b5e4aaf0d74c19deb9533ebb01dd9a1072b5f19b1b25f4f`, DLL `a2c0f2191815cad61964ca4500a95ccd545c32338c42dd9d136ca5bec10636ab` (the loaded DLL, `identity.productSha256`); product sources identical to `29d08f7d1` |
| Runtime | disposable copy `game-copies/loader-compat`, profile `umm-0.31.1` (UMM `2e038ff2...`, Harmony12 `aa1cd483...`), `locale=enGB`; fixture `KMCS_AFTER_NORMAL_012_MODONLY.zks` (`referenceFixture.sha256AtExtraction` `0be64b3f...a249`; each session staged its own copy) |
| Observer | `tools/LoaderCompatHarness` at the producer commit (`TurnUndeadProbes.cs`, `TurnUndeadContractProbes.cs`, `TurnUndeadCotwProbes.cs`); harness DLL `224116ace1b325a105c4cf3b404b5b56a16bfc2385695e73a43301f4d1900841` |
| Restoration | vanilla: lease `runtime-20261128T115652Z-4304...`, transaction `403080b8...`; CotW: lease `runtime-20261128T115433Z-0285...`, transaction `4231171c...`. Both: transaction succeeded, ownership completed, registry restored and verified, owner integrity verified (owner saves and install unchanged); every probe step `isolationRestored`, cleanup without failures |
| Fixture disclosure | pre-existing units (25 at the first turn) silenced and restored on release; units that had a command (2 at the first turn) were interrupted, which is not restorable and is contained to the disposable launch (`cleanupScope`); spawned units brain-off; Will totals set on spawned undead; positive channel, feat and Selective Channel added as facts |

Observed in the vanilla run (unit identities and values in `native-runs.json`):

- Completion line `registered=10;featPublished=True;resistance=a9ac84c6...:4+8;cotw=absent;menuChildren=0`; no failure, publication-failure or drift lines. Contracts: no problems (that extract held native dumps; the current projection replaces it).
- First turn, cleric 5 / fighter 2, Charisma +3: the feat granted exactly the cleric action without changing the pool (6). Negative control: same build, pool 6, no feat: no Turn action and the blueprint fails its caster checks; the feat holder passes them.
- One `UnitUseAbility` command (Success): pool 6 -> 5. Three values are kept apart: the blueprint's localized texts "Will negates" and "1 minute" (strings read from the blueprint; what a rendered tooltip shows was not observed), the `AbilityData.CalculateParams()` preview 16 (that path runs no ability calculator), and the rolled DC 15 on every Turn save (10 + 5/2 + 3). Skeleton fail, zombie lord fail, Will-raised zombie lord pass (no effect); the living channeler made no save; an undead 16.0 m away (beyond 30 feet, not at the boundary) and a living hostile 3.0 m away were unaffected; no Turn damage or healing and no other damage to tracked units.
- Persisted flight state: skeleton `mindless-family`, zombie lord `intelligent-identity-fact`, DC 15, source = the cleric action.
- Movement sample over 13 s real time: skeleton 2.40 -> 18.57 m, zombie lord 4.51 -> 20.84 m; skeleton no repeat save; zombie lord two failed round saves 6 s apart, then a success after its Will was raised ended the effect. The skeleton's effect lifetime, measured separately, ended 61.88 s after the cast, unrefreshed.
- Undead caster: an undead cleric made exactly one Will save (DC 15, passed) against its own Turn; a living control in range was untouched.
- Selective: without Selective Channel an enemy and an allied (player-faction) skeleton were both turned; with it only the enemy, and the ally rolled no save.
- Abandon: a suspended first-turn probe's release restored the prior pause flag, 14/14 brains and its spawned unit. Abandon-interrupt: interrupting the abandon check itself after its nested probe's first yield restored pause, brains, the nested rule subscription and the spawned unit; with an injected nested cleanup failure the same state was restored but the verdict was correctly not restored.

Other admitted attempts, all restored (details in `native-runs.json`): `094042Z`, `095145Z`, `095946Z` (probe/fixture faults), `100756Z` (PASS before round 1), `104421Z` (abandon judged in the same frame), `105226Z`/`105459Z` (PASS at round 1; `105226Z`'s abandon restored 15/15 brains), `112755Z`/`113029Z` and `113902Z`/`114135Z` (PASS during round 2, before the dump and selective corrections), `115155Z` (retained verdict FAIL: the zombie lord's second repeat save rolled a natural 20 and correctly ended its effect, which the old reader graded as a defect; the current reader judges that trace as valid early recovery, `turn-undead.observer-retained-recovery`; it was rerun as `115645Z`). One attempt at `d37f4af63` was refused at admission before anything was acquired.

## Final checkpoint validation

Successor review 4 accepted the intermediate checkpoint with no required gaps.
R4-F1 is **deferred optional**. The ordinary registration guard is in use, and
the accepted evidence shows it prevents a second invocation after the key goes
missing. The current control also calls the validator directly, so it could
stay green if an edit removed the ordinary guard. Route the control through
the shared invocation point when that fixture is next edited.

**Repaired later (known issue S12-C).** The control now only removes the key from a private copy. The one ordinary
check before each registration has to find it, so losing that check would start a second registration and fail the
control. Session: `turn-undead-registration-control`.

The first-turn and registration evidence retains the original producers shown
in the intermediate record and history map. Final game-copy observations are
recorded separately with each admitted package, fixture, observer and restore
receipt. A failed probe keeps its own verdict even when sibling probes in the
same safely restored transaction pass.

The post-rewrite focused gate at `7f060774e1b4` ran the selected `turn-undead`
filter with production compilation and passed 25/25. Its controller receipt
is `gate-focused-7f060774e1b4-d88e49a1250-a9321f014ea-20261130T031626652553Z.json`.

The [final native observations](evidence/turn-undead/final-native-observations.json)
record the development package produced by `e0de0504fae4`, with SHA-256
`d18b124213e705b44e0f7d2d1058b52da514463a8b811f1b171883f345d2d377` and DLL
SHA-256 `211306a93935431df925cfa0f0cbdd04294e3d2f582d3575452bbb479f9fa5c5`.
The build ran all 25 selected domain checks and production compilation.
Subsequent fixture runs reused the admitted package and recorded their own
harness source, executable and recipe hashes. The guarded sessions completed
with registry restoration and verified owner files.

| Observation | Result and evidence |
| --- | --- |
| General feat selection | `035605Z` selected the feat through the native general-feat controller on a true-neutral positive cleric. Negative-only cleric, fighter and permission/marker-only controls were rejected. Post-grant paladin, Hospitaler and Empyreal were eligible. The cleric pool stayed at 6 across the feat acquisition. The fixture uses native class and selection controllers with unrelated selections omitted. |
| Positive-channel sources | `035605Z` observed successful source-specific casts and the DCs 14 (cleric 3, Cha +3), 15 (paladin 5), 15 (Hospitaler 5), 20 (Empyreal 11, Wis +5), and 15 (cleric 3 / paladin 4, paladin action). Each one-use route spent one use. Both ordinary paladin casts spent two Lay on Hands uses. Exhausting cleric channel left the paladin action available with two uses. |
| Native range, protection and action cost | `035605Z` observed effective target distances of 8.86 m and 9.46 m, after native target-radius padding, around the 9.144 m threshold. Only the inner skeleton saved. The separate Frightened condition immunity prevented fright even though the target failed and the owned buff remained attached. The altered-HP controls kept their HP and factions over the Turn cast. The real-time standard cooldown went from 0 to 3.98 s. |
| Independent fear | `040331Z` observed an active separate native wizard fear before Turn. The target saved against the new cast and the original native fact and Frightened condition remained. A later private fear fixture failed to establish its initial condition, and its verdict is retained. |
| CotW modifiers and affinity | `041255Z` observed DC 22 with Improved Channel (+2), Sacred Conduit (+1) and Consecrate (+3) versus DC 16 without those bonuses. Channel Resistance added +4 on both initial and owned recovery saves. One living unit carried the provider's real negative-energy-affinity feature without `UndeadType`. Turn excluded it and the existing positive harm variant included it. Positive harm and heal each consumed one existing use, with the latter clearing 3 HP of damage from the caster. The targeted encounter retained its failed unrelated fear-fixture verdict. |
| Necromancer | `040331Z` used the native wizard action at DC 14, spending one use (7 to 6). Learning the independent cleric feat preserved the same wizard ability object. The cleric cast left the wizard pool at 6. |
| Rendered execution | Vanilla `035605Z` and CotW `040331Z` showed the distinct 128 px action icon on the native hotbar, with the actual Turn Undead tooltip and a disabled zero-use slot. The CotW submenu showed the existing harm variant and exactly one Turn Undead child. The game tooltip shows the saving throw and the source's DC formula. Screenshots are retained with the lab receipts for owner visual review. |
| Installed blueprint census | `035605Z` enumerated 139 blueprint identities with the native `UndeadType` fact, including class progression and template grants. CotW `040331Z` added one mindless `AnimatedSkeletonUnit`, for a total of 140. The inventory retains the policy rule for each identity, including 30 default-intelligent entries. The four settled intelligent dread zombie cyclops priests retain their explicit decisions. Other dread zombie cyclopes took their installed family or explicit exception rule. |
| Valid attempts and restrictions | `041617Z` observed a two-target cast where both Will saves succeeded. A verified empty burst still consumed two Lay on Hands uses. A controllable paladin with two uses became ineligible after losing Lawful Good alignment. |
| Rendered feat | `041617Z` showed one selectable Turn Undead row in the native level-3 general feat screen, with the intended 64 px feat sprite. The separate execution art appears in the vanilla hotbar and CotW submenu. |
| Mid-effect save and reload | `041617Z` wrote a new named save inside the isolated profile. The fresh load retained both target and caster identities, DC and source context, 57.11 s of remaining duration on both effects, the after-cast channel pool and the same bound hotbar index. Only the intelligent target rolled an owned recovery save in the next sampled window. |
| Module transitions and source loss | `041617Z` disabled the offer through the loader panel and restarted from the isolated save. The feat stayed absent from acquisition and the saved owner retained a usable action. Reenabling restored exactly one entry on another fresh launch. Removing that owner's channel fact made both the pinned and current action unavailable. The source-removal check operated on the disposable loaded character. |
| Turn-based command and recovery | `042647Z` waited for the native turn controller's UI transition to finish and issued the command on the exact current cleric. The standard-action cooldown went from 0 to 6 s, the pool from 3 to 2, and the target made one initial save. The later owned save used the same DC and source six game seconds later with the pool still at 2. The trace saw zero opportunity attacks at the tested position. |
| Character respec | `043038Z` completed a native respec on the same saved fixture character, with one commit callback. The fighter rebuild dropped the old channel and refused the old action. The probe failed its pause cleanup because committing the backend left the build screen active. The enclosing guarded transaction restored the game and verified the owner files. The revised probe closes its own screen after a successful commit and waits for the pause transition. |

### Frozen qualification candidate

The development ZIP for `aa427c6a7e69a27868bd5103760ee80e1abb97a6` has SHA-256
`4bcd9f4a3a7b12d2cef452270b528d998749728197d88a540565aac291d350ba` and the DLL has SHA-256
`6c9fea4f25ac93801995c7fea7240f9477cc62772bcc01d6b0e8a84b07a6e7a7`. The committed observer has SHA-256
`49bbbd0628b4a331f831ce7bbe1062c12e9e396cabc393c013ef5834e0c24a1e`. The production source and art trees match the accepted
post-rewrite candidate. The history map still hashes to
`cc4ec215089c50cfcef4845206260ef9ad8aa7f7ba4d9bd92b6ceed30ee30bfa`.

The two focused encounters on this package passed `20261130T045808Z-umm-0.31.1-turn-undead-final-vanilla-recovery` and `20261130T045952Z-umm-0.31.1-turn-undead-final-cotw-recovery`.
The broader vanilla and CotW launches at `20261130T043955Z-umm-0.31.1-turn-undead-final-vanilla` and `20261130T045002Z-umm-0.31.1-turn-undead-final-cotw` used the
unchanged shipped sources and art. The isolated save/load, both module
restarts, the native respec and its screen cleanup, and turn-based
gameplay passed in the full vanilla run. The full CotW run passed,
including the modifiers, existing channel actions and rendered submenu.

The full vanilla encounter retained one observer failure after the target
rolled a natural 20 and recovered. The recorded recovery total was -76,
with a pre-recovery Will value of -100. That yields a +4 modifier
(`-76 - 20 - (-100)`). The original assertion read the stat after the
successful save removed Frightened and its Will penalty. The corrected
observer samples Will before recovery, and the affected encounter was
rerun in both profiles. Every transaction restored game settings and
verified the owner installation and saves. Earlier native receipts retain
their original producer identities.

### Focused final review follow-up

The earlier wizard fear removal in `040627Z` is accounted for by the native
wizard effect’s own successful repeat save. The same target
`bed59101-181d-4f99-9ab1-cd992eac2ee9` rolled sequence 1 at game time
43267.89 with DC 11, natural 14 and total 112. The reason was the native
`FrightenedUndead` fact `1265c0b27ef559c4e980a900dfc68d1e`. The later Turn
Undead save at sequence 5 and game time 43269.63 had a distinct context,
DC 16, natural 2 and total 102. `BuffStatusCondition.OnNewRound` removes its
own fact on a successful save. The earlier fixture’s assertion and failed
receipt remain in the historical record.

The [installed census reconciliation](evidence/turn-undead/census-reconciliation.json)
links all 30 stock fallback records and 17 installed undead cyclopes to
their native templates, class grants, spell lists or named story identities.
Owner amendment 1 in the current enrollment applies the intelligent dread
zombie cyclops from Greg A. Vaughan, *Pathfinder Adventure Path #33, The
Varnhold Vanishing*, pp. 18–19, to six exact Kingmaker variants. The owner
reviewed the statblock by transcription. It records Intelligence 6,
languages, skills and flash of insight. It requires no Fighter, Barbarian
or Cleric levels. The publisher listing identifies the book. [Paizo publication](https://store.paizo.com/pathfinder-adventure-path-33-the-varnhold-vanishing-kingmaker-3-of-6-pdf/)

The Turn Undead feat gives an intelligent target a new save each round.
The six named adaptations take that existing branch at the original DC
after a failed initial save. A successful repeat save removes the owned
effect. The initial activation is the only resource expenditure.
The native martial progression supports the six identity decisions. The
third-party *Advanced Bestiary* template from Green Ronin adds context by
allowing reduced Intelligence and mindlessness if the reduction eliminates
the score. [Turn Undead rules](https://legacy.aonprd.com/coreRulebook/feats.html#turn-undead) [Green Ronin template reproduction](https://www.d20pfsrd.com/bestiary/monster-listings/templates/dread-zombie/)

The four priests and three other previously approved intelligent identities
retain their own explicit rules. Seven other cyclopes keep the native-family
policy for this release. Absence of those class levels does not establish
mindlessness. The installed 2.1.7b asset graph is independent of the
classifier. Historical runtime census observations preserve their producing
rules, while the 139-row regression fixture now expects 29 mindless and
110 intelligent identities. Fresh applications capture the classification
at cast time. Active older effects retain the serialized choice until they
end.

The [final review controls](evidence/turn-undead/final-review-controls.json)
were produced by `9348636832360513b55dcebc7321ce2164aa48b3` in vanilla `062054Z` and CotW
`061302Z`. They bind each launch, recipe, observer, native result and screenshot
to the exact package and restore receipt. Both transactions restored the
game settings and verified the installation and protected saves. The older
gameplay and registration observations retain their original producers.

The abilities palette setup finishes its own disposable launch. It writes
the named CotW pin fixture within the native pause and save boundary. A new process loads that
exact fixture, recovers the same child and 3 of 6 uses, and casts from the
native pinned slot. The other launch recipes start from the original
read-only input fixture. The native hotbar observer binds the visible
UICornerCut foreground. The earlier ordinary Image probe and generic save
step retain their original failed receipts.

The installed CotW menu emitted a native `ActionBarSlot.Hover` null-reference
diagnostic while recycling submenu controls, as in earlier run `045002Z`.
The guarded final session completed both menu displays, activation, drag/drop,
save and reload. The unfiltered engine log stays in the lab receipt.

CotW’s bloodline-mutation publication exposes the usual Empyreal positive
channel as a selectable progression choice. The final CotW fixture chooses
the installed native option at ninth level, then learns Turn through the
general selector. The vanilla progression grants the same identity
automatically. The earlier draft’s unselected CotW case was ineligible.

### Displayed saving throw and DC

I inspected the complete active hotbar tooltip in both retained PNG captures.
The displayed header is **Turn Undead (Cleric)** and the **Saving Throw** row
reads **Will negates** in both. The description is the only rendered DC field.
It displays a formula without a resolved DC number. The other displayed rows
are Target, Duration, Spell Resistance and Casting Time.

| Profile and run | Bound action | Rendered formula | Resolved DC on screen | Internal preview | Native roll DC |
| --- | --- | --- | --- | --- | --- |
| Vanilla `062054Z` | direct `8ec33a2aab964efc8b02448c2a3257c0` | 10 + half cleric level rounded down + Charisma modifier | none | 16 | 15 |
| CotW `061302Z` | submenu child `f912eecd256d4fec847a3176e46fb1ca` | 10 + half the total of cleric and the advancing channel classes rounded down + Charisma modifier | none | 16 | 15 |

Both casts were cleric 5 / fighter 2 with Charisma +3. Fighter contributes
zero levels to these formulas. The result is 15 in both profiles. Exact
`turn-undead-hotbar-tooltip.png` hashes are `d4e47af0dc8b04289b5ce638074955085f4982a4043ebf641ea6a505edad0d09`
(vanilla) and `3f921e722a289312e2182bf111c9c7d853b8ad7149385bf595ccfbefa49b3b24`
(CotW). Both are bound to the action and roll in the final review controls.

The two `061302Z` `02-native-palette-and-pin` player-log entries at lines
10052 and 10073 begin in `ActionBarSlot.Hover(false)` through
`ActionBarHoverController.OnDisable`, `Transform.SetParent` and native
`ActionBarSpellsGroup.FillSlots` under `OnToggleGroupClick`. The retained
stack locates the diagnostic during submenu population. It contains no row
identity or timestamp to distinguish the before-feat and after-feat opens.

The controller focused receipt for published `f2156fffcdf102e3ed6ca9e74de77eeba7a16d3b`
is `gate-focused-f2156fffcdf1-d88e49a1250-a9321f014ea-20261130T063121275779Z.json`.
It passed in 4.2 seconds. The next developer report binds the latest exact
candidate receipt. Owner review remains separate from the acceptance rows.


### Load-start Rulebook coverage

Guarded vanilla run `071252Z` used exact producer `231fef081adf4d802a8505a8163e5ede191d016f` and the
native seed and cold-load recipe. The Rulebook subscription was armed before
`LoadZipSave` and `MainMenu.LoadGame`, stayed active across deserialization,
and was released after measuring the first scheduled recovery. The seed
and loaded unit and owner identities, source, saved DC, remaining duration,
hotbar slot and resource pool match.

The two targets rolled zero saves during load and exactly one save through
the first scheduled recovery. The one save was the
intelligent unit's owned DC 12 recovery, expected at game time
43241.28 and observed at 43241.31.
The mindless unit rolled zero repeat saves and neither rerolled the initial
save. The transaction restored the registry and verified the protected
installation and saves. [Exact cold-load evidence](evidence/turn-undead/cold-load-coverage.json)

### Native recovery after the martial cyclops amendment

Vanilla run `124325Z` used the exact material producer `2b27d694dc98c09bc591b37ff6366214eac7fd65`. A
native cleric burst applied fresh effects at DC 15. The grouped
guarded fixture sampled two native units per identity, set Will low for
the initial save, and raised Will for intelligent recovery after a failed
initial save. The natural rolls determine the result. A successful initial
roll leaves no active effect and is recorded separately. The affected
targets had the following observations.

| Target | Initial natural roll | Recovery natural rolls | Effect after recovery window |
| --- | --- | --- | --- |
| CR10 Fighter | 11 | 20 | removed on success |
| CR10 Fighter | 1 | 17 | removed on success |
| CR14 greater Barbarian | 6 | 2 | removed on success |
| CR14 greater Barbarian | 18 | 13 | removed on success |
| Ordinary skeleton | 5 | none | active |
| Ordinary skeleton | 16 | none | active |

Each intelligent recovery used the owned buff as its reason, the original
DC 15, and its scheduled native round. The pool went
7 → 6 → 6.
The transaction restored the game settings and verified the installation
and protected saves. [Exact native receipt](evidence/turn-undead/martial-cyclops-recovery.json)

The evidence index preserves the original producers for the unaffected
source, presentation and persistence observations. The focused gate on the
submitted head is bound in the independent review request. Owner review of
the icon appearance and final PR acceptance are separate from technical
rendering. The [rendered observations](evidence/turn-undead/final-review-controls.json)
list the screenshot names, native profile sessions, and exact hashes.

### Cold reload step cleanup and continuation

Guarded vanilla run `150823Z` used material producer `cf23c04009ae9dbb0b977972e6d67670846fccb5` and one
named disposable seed save with three fresh loads. The Rulebook observer
is armed before deserialization. The runner now joins its release report to
the probe outcome before recording the definitive reload result or deciding
whether the next step may start. The runner still owns launch-level cleanup
for failure before the reload step. A later successful retry records physical
release separately and retains the failed step’s isolation verdict.

| Actual runner control | Step verdict and ownership | Continuation |
| --- | --- | --- |
| Normal reload | Done, isolation restored, observer released | The next step began and completed. |
| Native reload step timeout | Failed with the original 0.25-second timeout, isolation restored, observer released | The next step began and completed under `continueOnFailure=true`. |
| Probe failure plus controlled disposal failure | Failed with both errors, isolation failed, and observer still owned at the step boundary | `continueOnFailure=true` still refused the next step. Launch-end retry released the subscription. The step and launch retained failed isolation. |

The normal trace observed zero initial Turn saves, one owned intelligent
DC 12 recovery at game time 43241.23 against its
scheduled 43241.21, and zero mindless recoveries.
Both unit identities, the owner, source, DC, duration, hotbar and channel pool
matched the seed. The guard verified settings restoration and unchanged
owner installation and saves for all four launches. The controlled failures
retain their original harness verdicts. [Exact cleanup and load evidence](evidence/turn-undead/cold-reload-cleanup.json)

The settings panel displays `_state.ActiveTurnUndead` as the startup
setting. The separate `TurnUndeadModule.Status` caption still reports
publication. An enabled setting with publication pending or failed has
both values independently labeled.

### Launch abort and guarded control verdicts

Guarded vanilla session `153919Z` used producer `bf50dc5789ae9294c81fe11b0049a662a314ef10` and the same
named disposable seed across four fresh loads. The run deadline path aborted
an active reload with the fail-once disposal control. The final reload
termination recorded the run timeout and disposal error together. The
observer remained owned at the failed step boundary and the sentinel did
not begin. Launch-end retry released the subscription while the recorded
step and launch still showed failed isolation.

The normal reload again recorded no new initial saves, one scheduled
intelligent recovery at DC 12, and no mindless recoveries. The timeout and
disposal-failure controls again proved continuation only after isolation
was restored. The guard verified settings and owner-file restoration for
all five launches.

The guard now compares the exact negative-control launch failure, step
and termination results, observer ownership, release/retry and ordered
step events. It accepted the two unchanged `150823Z` records. Read-only
copies with a missing timeout sentinel, an independent cleanup or launch
error, a failed retry, or a forbidden sentinel start each failed. The
original native receipts retain their producing commits.
[Launch abort and replay evidence](evidence/turn-undead/cold-reload-abort.json)

### Initial reload validation before the recovery wait

The initial snapshot now reports invalid binding or target classification
before yielding for a recovery save. On producer `fb58a841cc2ab7a526498ed5af62cbd886acdd2a` the guarded
`161137Z` run passed all four affected reloads using the hash-verified
intake save from `153919Z`. The unchanged seed attempt stopped before
reload because the intelligent target passed its initial save on a
natural 20. That failed attempt and its restoration receipt are retained.
The game incremented `LoadedTimes` four times in the disposable copy.
The source save hash matched the earlier receipt, and the other ZIP members
matched the source byte for byte. The observer started before
deserialization and recorded zero new initial saves, one owned intelligent
recovery at DC 12, and zero mindless recoveries.

In the separate guarded negative run `160554Z`, the game wrote and
loaded a disposable save with the feat and the same native Turn action
present and the reserved hotbar slot empty. The first reload poll reported
the missing binding without entering the recovery wait. The step also
recorded the controlled cold-observer disposal failure. The abort control
was rejected by the guard, and no later step began. The retry released the
observer while the failed isolation verdict remained recorded. Both
transactions restored the game settings and verified the owner installation
and saves. [Initial reload checks and restoration](evidence/turn-undead/cold-reload-initial-check.json)

### Final acceptance index

Each row gives the current disposition and supporting evidence. The run
identifiers refer to [final native observations](evidence/turn-undead/final-native-observations.json),
[retained first-turn and registration observations](evidence/turn-undead/native-runs.json),
or [final review controls](evidence/turn-undead/final-review-controls.json).

| ID | Status | Evidence and remaining observation |
| --- | --- | --- |
| TU-01 | PASS | Intake `5236e51a`, dedicated worktree, draft PR #230, and final enrollment. |
| TU-02 | PASS | Installed 2.1.7b method identities and blueprints in the two profile contract extracts. |
| TU-03 | PASS | Source table, `041617Z` four-source gameplay, and retained `025441Z` CotW extra-channel route. |
| TU-04 | PASS | The 139-row historical-identity fixture expects 29 mindless and 110 intelligent. Installed census and owner amendment 1 identify the original seven intelligent exceptions, six additional martial exceptions, and seven regular cyclopes under the retained Kingmaker adaptation policy. `124325Z` verifies native recovery representatives. |
| TU-05 | PASS | `041617Z` observes native acquisition. `062054Z` renders the selectable row and `061302Z` renders the learned feat on the character sheet. `043955Z` confirms the persisted fact. |
| TU-06 | PASS | `041617Z` rejects negative cleric, non-channel fighter, and permission/marker-only controls. `062054Z` renders the unavailable row after using Show All. |
| TU-07 | PASS | `041617Z` establishes initial pre/post-grant qualification and native paladin, Hospitaler and Empyreal casts. `061302Z` adds the standard CotW bloodline choice and its Wisdom-based cast. |
| TU-08 | PASS | `041617Z` records grouped saves and one payment per cast for all four source costs. |
| TU-09 | PASS | `041617Z` observes exhausted cleric refusal, funded paladin availability, and the native paladin alignment restriction. |
| TU-10 | PASS | `041617Z` observes a valid two-target resisted cast and a paid empty-area attempt. |
| TU-11 | PASS | `062054Z` compares partly spent acquisition with the matched native Toughness level-up. Native reopen in `062054Z` and `061302Z` keeps one action and the partly spent pool. `043955Z` and `061302Z` preserve the pool through cold load. |
| TU-12 | PASS | `041617Z` records separately selected cleric and paladin casts, DCs, and pools, plus exhaustion. |
| TU-13 | PASS | `062054Z` observes the native standard cooldown from 0 to 6, nearby conscious enemy line of sight, and the engine’s non-provoking action decision. The real-time native activation is retained in `031853Z`. |
| TU-14 | PASS | `045808Z` and `045952Z` exercise both sides of the native 30-foot boundary with target footprint included. |
| TU-15 | PASS | `045952Z` excludes a living CotW affinity target that native positive harm includes. |
| TU-16 | PASS | Retained `031853Z` selective step exercises allied and hostile undead with and without Selective Channel. |
| TU-17 | PASS | Retained `031853Z` establishes native initial success and failed real-time flight. `062054Z` follows the failed target’s own turn and observes native movement away. |
| TU-18 | PASS | Retained `031853Z` shows mental classification and no further saves during the mindless skeleton's active effect. |
| TU-19 | PASS | `124325Z` records owned recovery at the initial DC and removal after success for both amended representatives. The ordinary skeleton has no repeats and only the initial burst spends a charge. `062054Z` retains native turn-based recovery. |
| TU-20 | PASS | Retained `031853Z` measures the full native effect expiry. `043955Z` confirms remaining duration survives a fresh process. |
| TU-21 | PASS | `041617Z` records source-stat DCs. The inspected `062054Z` vanilla and `061302Z` CotW tooltips identify the actual action, show Will negates and display the formula without a resolved DC number. Actual DC 15, internal preview 16. |
| TU-22 | PASS | `045808Z` and `045952Z` establish ordinary resistance and the CotW +6 combined DC. `061302Z` observes ordinary +4, contextual Resist Life +2, and Sun Domain bypass on initial and repeat saves. |
| TU-23 | PASS | `045808Z` verifies separate Frightened immunity. `061302Z` records the same supported channel context with installed Sun Domain bypass. |
| TU-24 | PASS | `045808Z` verifies unchanged HP and allegiance. `061302Z` observes a one-HP mortal skeleton fail, flee and survive at one HP. |
| TU-25 | PASS | `161137Z` traces before deserialization and preserves the identities, source, original DC, duration, hotbar and pool. Zero new initial saves, one scheduled owned intelligent recovery and zero mindless recoveries. Historical records retain their producers. |
| TU-26 | PASS | `061302Z` follows two failed owned casts, a single replacement with the later caster and DC, and native owned recovery while the active wizard fact and Frightened condition stay present. `040627Z` is explained above. |
| TU-27 | PASS | `061302Z` shows the intact CotW native menu before and after learning Turn, actual child activation and debit, native drag/drop and the cold pinned identity. |
| TU-28 | PASS | `062054Z` discovers the direct vanilla action through the actual abilities palette, casts from it and inspects the rendered tooltip. |
| TU-29 | PASS | `062054Z` and `061302Z` demonstrate native drag/drop and an unavailable empty slot. `043955Z` covers vanilla hotbar retention and `061302Z` cold-reloads and executes the actual pinned CotW child. |
| TU-30 | PASS | `043955Z` verifies native respec, source-loss refusal, module-off saved-owner behavior, and singular offer after reenabling. |
| TU-31 | PASS | `045002Z` observes native wizard turning and an independent cleric channel action using distinct pools. |
| TU-32 | PASS | `061302Z` covers the installed CotW feature and source controls, the contextual modifier, the native variant and cold pin. `062054Z` and `043955Z` cover vanilla. |
| TU-33 | PASS | `045952Z` verifies both existing channel actions and the living affinity control. Earlier contracts verify the Turn identity is absent from CotW damage-channel extensions. |
| TU-34 | PASS | Retained registration and rollback observations plus the `043955Z` fresh-process publication and module offer counts. |
| TU-35 | PASS | `062054Z` and `061302Z` show the feat selection and learned fact, representative cleric palette, submenu and hotbar states, and native Turned status. The catalog records the shared sprite bindings for all ten original-icon consumers. Owner aesthetic approval is pending. |
| TU-36 | PASS | `161137Z` qualifies the native run controls and `160554Z` rejects the independently failed initial snapshot. Both restore isolation at the transaction boundary. `150823Z` read-only guard replays still cover missing continuation, unexpected cleanup and retry failures. The controller binds the focused gate and tracks independent review separately. |

## Intermediate acceptance evidence index

Statuses at this intermediate checkpoint cover only what was measured; anything
not measured stays PENDING. Evidence: `native-runs.json` (run named) and the
contracts extracts.

| IDs | Result | Evidence and candidate | Limits |
| --- | --- | --- | --- |
| TU-01 | PASS | intake commit `5236e51a`; INTAKE.md; enrollment above | |
| TU-02 | PARTIAL | reference inspection + in-game contracts extract (method IL; compact donor, immunity, override, resistance and save projection incl. conditional DC adjustments) | full 2.1.7b undead census PENDING |
| TU-03 | PARTIAL | source table incl. the CotW paladin extra-channel route and the CotW channel progression; contracts extract asserts all constructed sources in both profiles; `173211Z` complete registration: a malformed or progression-incompatible extra route is refused while every core source registers | Hospitaler/Empyreal gameplay PENDING |
| TU-04 | PARTIAL | policy and reviewed historical (2.1.4) inventory; native 2.1.7b skeleton and level-1 zombie lord classification; `SkeletonSummoned` resolved by its installed Animate Dead references; the seven formerly provisional identities intelligent by owner decision (2026-11-28) as explicit exceptions (`turn-undead.classification-*`) | installed-2.1.7b census PENDING, including an individual look at other dread zombie cyclopes |
| TU-06 | PARTIAL | `115645Z` negative control: positive channel without the feat has no Turn action and fails caster checks | negative-only cleric, non-channel class and permission-only fixtures through normal acquisition PENDING |
| TU-08 | PARTIAL | cleric: one activation affecting several undead spent one use (6 -> 5; `140857Z`, `150437Z`). Paladin, one debit per cast regardless of recipients: `141137Z` extra-channel cast -> 2 tracked undead rolled initial saves, extra 2 -> 1; lay on hands cast -> 3 rolled, lay on hands 5 -> 3; `150715Z` -> 1 and 2 rolled with the same debits (`cotw-gameplay.turnSaves`, `paladinPayment.*.recipients`) | the effect was checked individually only on the one newly spawned skeleton per paladin cast; Hospitaler and Empyreal PENDING |
| TU-13 | PARTIAL | `115645Z`: one real-time `UnitUseAbility` command succeeded once | standard-action spending, attack-of-opportunity behavior and turn-based PENDING |
| TU-14 | PARTIAL | `115645Z`: in-range undead affected; an undead 16.0 m away and an in-range living hostile unaffected; `undead-caster`: an undead channeler targeted, a living one never | the 30-foot boundary itself not probed |
| TU-16 | PASS (cleric, real time) | `115645Z`, `140857Z` selective (judged from the rolls): without Selective Channel allied and enemy undead are turned; with it only enemy undead, allies roll nothing (the native harm rule) | turn-based PENDING |
| TU-17 | PASS | `115645Z`, `140857Z`: success prevents, failure applies (judged per rolled save); mindless and intelligent both saved initially | |
| TU-18 | PASS | `115645Z`: the mindless skeleton moved away (2.40 -> 18.57 m over the 13 s movement sample) and made no repeat save over the whole effect, whose lifetime was measured separately (ended 61.88 s after the cast, TU-20) | movement sampled over 13 s only, not the whole minute |
| TU-19 | PARTIAL | `115645Z`, `140857Z`: round saves 6 s apart, failure retains, success ends; the reader accepts an early success as recovery | resource after recovery not measured; turn-based PENDING |
| TU-20 | PASS | `115645Z`: unrefreshed end 61.88 s after the cast; `140857Z`: 61.88 s | |
| TU-21 | PARTIAL | `115645Z`: cleric 5 + fighter 2, Cha +3 -> rolled DC 15 (unrelated levels excluded); constructed calculator classes/statistic asserted for all sources in both profiles; `141137Z`, `150715Z`, `173211Z`, `180612Z`, `190101Z`, `014057Z`, `021453Z`, `024031Z`, `031618Z`: CotW progression cleric 5 / Holy Vindicator 2 rolled DC 16, cleric 5 / fighter 2 rolled DC 15 (half the summed qualifying levels, rounded down, as the action text states) | odd/even levels and other statistics PENDING; what a rendered tooltip shows is not observed (PENDING); the probe read only the localized save text and the calculator-less preview value |
| TU-24 | PARTIAL | `115645Z`: no Turn damage or healing | allegiance and altered-HP group PENDING |
| TU-28 | PARTIAL | vanilla direct action, source and icon identity; blueprint save/duration strings recorded separately from the preview DC 16 and the rolled DC 15 | rendered tooltip, UI and hotbar presentation PENDING |
| TU-22 | PARTIAL | contracts (`150437Z`, `150715Z`; unchanged in `172931Z`, `173211Z`): exact per-identity membership on ChannelResistance4 and every CotW DC and resistance list; CotW `BonusDC` values +2/+1/+3; native harm saves carry no conditional DC adjustment to inherit | native resistance and DC-bonus save observations PENDING |
| TU-27 | PARTIAL | `141137Z`: each source's child under its own wrapper, direct hidden, paladin extra child beside CotW's extra harm; cleric and paladin children cast through the variant conversion | rendered submenu, icon presentation and preexisting-variant use PENDING |
| TU-32 | PARTIAL | vanilla run (no dependency) and CotW run: menu placement checked against the grant graph, exact DC/resistance membership, the reported failure boundary on an isolated surface, CotW progression DC and paladin payment routes observed | CotW DC-bonus and resistance save observations PENDING |
| TU-33 | PARTIAL | CotW run `141137Z`: of the 533 registry entries of every form read, no entry's ability or that ability's parent is a Turn identity (the identities and parents inspected) | existing heal/harm action behavior and the CotW negative-affinity rewrite PENDING |
| TU-34 | PARTIAL | `141137Z`, `150715Z`, `173211Z` cotw-rollback: an already-populated publication appends nothing; re-publication equals the first; the live publication's handle and graph unchanged | load-order and repeated-startup observations PENDING |
| others | NOT RUN | | |
