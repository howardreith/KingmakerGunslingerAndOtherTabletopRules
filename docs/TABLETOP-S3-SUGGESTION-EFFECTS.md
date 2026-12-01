# RISK-07 · Provider-present Suggestion effects

## Pinned profile

The selected scope is the existing save-free `gunslinger-cowwithhat-suggestion`
profile on the Sprint 3 launch product, `5adab6011f3f185ce0435d094d7fb70a2a0bac8c`.
The separate absent control uses the same product, game copy, loader and CotW
dependency. Both use a fresh process. [Profile declaration](../compatibility/profiles.json)

| Provider | Version | Staged assembly SHA-256 |
| --- | --- | --- |
| Call of the Wild | 1.14.4c-2.1 | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |
| CowWithHat's Custom Spells | 1.4.5 | `38e19b52d2adb38bdf86044640a9ea92f736e0d0d221ed86c46df21540d82bd9` |

CowWithHat's original release ZIP also matched the author's SHA-256
`cbfcd6ae378bf7d6a3ad5af8d85801504f63e5e092c67a3588d4ce1e088c99fa`.
Its tagged builder clones the native Rainbow Pattern buff and leaves the
inherited effect links. The exact loaded donor is the native comparison.
[Author release](https://github.com/MangledMouse/KingmakerCustomSpellsMod/releases/tag/1.4.5)
· [Tagged provider source](https://github.com/MangledMouse/KingmakerCustomSpellsMod/blob/2dd34758a333888a5e7048c2613db3bdf5260afe/CustomSpellsMod/CowWithHatsCustomSpellsMod/NewSpells.cs)

## Observations

| Case | Final start link | Final remove link | Native observation |
| --- | --- | --- | --- |
| Provider absent | Empty | Empty | Binding reported `provider-absent`. The private buff remained registered. |
| Provider present, loaded donor | `396af91a93f6e2b468f5fa1a944fae8a` | Empty | The registered provider supplies a start link only. |
| Provider present, private buff | Same asset ID | Empty | The real cast spawned `Daze00_Cycle(Clone)`. The same owned buff instance passed through removal and produced no removal prefab. |

The observer waits for binding to settle and compares both final link values.
It joins native FX calls to the caster, recipient, exact buff instance, actual
recipient view object and prefab passed to the FX helper. Wrong-view and
wrong-prefab controls are exercised by the focused domain check. The empty
removal link matches the loaded donor. A distinct effect or broader provider
roster stays outside this result.

The save-free terminal phase uses the Lillend's native book and two completed
Standard commands. A real positive-damage weapon hit disposes of the affected
target's original buff while the second instance stays active. The second buff
expires at its own 420-second deadline with zero damage events to that
recipient. The 600-second source lifetime is fixture-controlled. The paired
sessions verify registry, owner installation, all 95 owner saves and harness
restoration. The first run records the links and FX calls. The attributed
run additionally binds the actual view and prefab. The final pair also
matches the loader-selected manifest and assembly through pre-lease intake,
staging and in-process load. The final first weapon hit dealt 15 damage.
Its initiator and recipient match the recorded cast source and the exact
start/removal recipient and original buff instance. The older attributed
run's separate 16-damage event has its own actor readback in the final
record. [First native record](evidence/tabletop-followup-s3/suggestion-effects.json)
· [Attributed native pair](evidence/tabletop-followup-s3/suggestion-effects-attributed.json)
· [Final pinned intake and native evidence](evidence/tabletop-followup-s3/suggestion-effects-pinned-intake.json)

## Reproduction

Resolve the existing profile with its two exact mods in a reference root under
the worktree's `artifacts`. Run the native admission check with the exact
candidate. Put the resolved mod folders in the pristine intake of a **separate
disposable copy** under the authorized game-copies root. Measure their DLL
digests there. Build the complete LoaderCompatHarness with the pinned
0.31.1 references. Add `-SuggestionReceipt` to
`Build-LoaderCompatHarness.ps1` so that its output directory contains the
repository manifest, DLL, and build receipt together. The runner admits
the exact manifest and selected assembly/entry point with the recorded
harness tree and the independently pinned native isolation DLL digest.
The transactional swap checks both the prepared and placed mod sets before
discarding the previous directory. Any placed-file mismatch restores that
directory before reporting failure.
Invoke the established loader runner with that `-GameCopy`, package, purpose
`tabletop-s3-selected-native`, loader profile `umm-0.31.1` and the selected
session file. Pass the resolved input root as `-SuggestionReferenceRoot`.
When reusing the unchanged strict product package from a sibling worktree
of this repository, supply that exact original worktree as
`-SuggestionCandidateProducerRoot` with its original package and build
receipt. The recipes require the Sprint 3 launch product and resolve the
profile against its admitted private ZIP. Admission parses and hashes the
same session bytes and accepts the two repository save-free recipes.
Before lease and again before launch, the guard checks the manifests and
the assemblies they select. It also verifies the matching in-process
provider bytes. UMM's cache names are evidence of the native loader path
when they retain the selected filename, directory and exact hash.
The provider manifest digests are pinned to the observed release metadata.
The two recipes require UMM 0.31.1.
The resolver's provider file paths and content hashes also bind the complete
provider directory before lease and inside both staging checks. The two
canonical recipes share one CotW digest. Their settings-only negative leaves
the original assembly and manifest intact, refuses before lease, and has a
matching rollback control for a placed mismatch.

A same-version changed-provider control refused before session creation.
The offline pre-lease checks also refuse either a changed manifest version
or a changed assembly selection while the original DLL stays in place.
The complete named result and verified isolation are required. The present
verdict also refuses the earlier observer result that lacked view and
prefab attribution. Screenshot visibility and historical provider stacks
remain outside scope.

The earlier Suggestion recipes now refuse before generic admission. The
final offline verification used the real canonical recipes, original
native package and byte-identical harness. A matching local receipt for
non-assembly bytes failed the independent harness pin. Identical incorrect
entry points in the provider reference and pristine manifests refused despite
preserving the DLL. The staging fixture verifies that a placed mismatch
restores the complete previous directory, including a sentinel file, and
cleans the failed tree. This offline run followed the native pair, whose
original runner identity is recorded separately. [Artifact and swap verification](evidence/tabletop-followup-s3/suggestion-transaction-verification.json)
· [Provider content and settings controls](evidence/tabletop-followup-s3/suggestion-content-verification.json)
· [Earlier guard verification](evidence/tabletop-followup-s3/suggestion-guard-verification.json)
[Absent session](../scripts/compatibility/loader-compat/sessions/tabletop-s3-suggestion-absent.json)
· [Present session](../scripts/compatibility/loader-compat/sessions/tabletop-s3-suggestion-present.json)
