# Building and validation

Ordinary development follows [VALIDATION-POLICY.md](VALIDATION-POLICY.md):
`scripts/Invoke-KmgGate.ps1 -Filter <affected names>` compiles production and the
selected current domain tests. Documentation uses text/link checks. Sprint and
Tranche are explicit broad boundaries, with package/native/release work selected
separately. Verify the actual installed/private reference provenance; do not
replace the owner's current dependencies with a historical version pin.

The complete domain suite and focused selections that include native IL consumers
require the [prepared Kingmaker disassembly](NATIVE-CONTRACT-IL.md).

## Historical version 0.0.29 build reference

The retained commands/contracts below describe that original artifact. Its
599-test count and three-run reproducibility instructions are historical,
not current ordinary checkpoint gates. The pre-reset document is intact in
[history](history/BUILDING-before-workflow-reset-2026-10-11.md).

## Required target

- Pathfinder: Kingmaker Enhanced Plus Edition 2.1.7b
- Unity Mod Manager 0.32.4
- Harmony 1.2.0.1 (`0Harmony12.dll`)
- .NET Framework 4.7 reference surface
- C# 7.3
- Release / AnyCPU
- deterministic compilation
- warnings treated as errors

The private Kingmaker, Unity, Unity Mod Manager, Harmony, and Newtonsoft assemblies are compiler input only. They must never be committed to source or copied into a released UMM package.

## Windows installed-game path

```powershell
Set-ExecutionPolicy -Scope Process Bypass

.\scripts\new-game-path-props.ps1 `
  -KingmakerInstallDir 'C:\Path\To\Pathfinder Kingmaker'
```

`GamePath.props` is local and ignored.

## Verify the exact runtime contracts

```powershell
.\scripts\fingerprint-environment.ps1 `
  -KingmakerInstallDir 'C:\Path\To\Pathfinder Kingmaker' `
  -Storefront Steam `
  -DisplayedGameVersion 2.1.7b

.\scripts\inspect-runtime-contracts.ps1 `
  -KingmakerInstallDir 'C:\Path\To\Pathfinder Kingmaker'
```

The accepted Sprint 22 repair still requires exactly one declared callback on each intended rule-event type with this shape:

```text
System.Void OnTrigger(Kingmaker.RuleSystem.RulebookEventContext)
```

Sprint 23 additionally requires exactly these natural-roll contracts:

```text
private System.Void RuleAttackRoll.set_Roll(Kingmaker.RuleSystem.RulebookEvent+RollEntry)
public System.Boolean RuleAttackRoll.IsSuccessRoll(System.Int32)
```

`RulebookEvent.RollEntry` must remain a value type with writable `Value : Int32` and `RollHistory : List<Int32>` fields. The existing persistence gate also requires the exact zero-argument `Kingmaker.Items.ItemEntity.ApplyEnchantments()` base method and a concrete `Kingmaker.Items.ItemEntityWeapon` type. The current design additionally retains the exact inventory and ability contracts already used by Reload while registering the unified full-round Repair ability with its reusable Gunsmith’s Kit dependency. The rejected `ItemEntityWeapon.UniqueId` vault is not a build requirement and must not be revived. Do not replace the exact Roll-setter diagnostic with a global dice patch.

## Validate and test

```powershell
.\scripts\validate-repository.ps1
.\scripts\test-domain.ps1 -Configuration Release -Clean
```

Expected final line:

```text
Completed 599 tests; failures=0.
```

For milestone qualification, run the full suite three times and require byte-identical output.

## Build

```powershell
.\scripts\build.ps1 -Configuration Release -Clean
```

Compile-only bootstrap (fetches and verifies the pinned loader files, then compiles; no aggregate tests, package or
release gate):

```powershell
.\scripts\build.ps1 -Configuration Release -CompileOnly
```

Clean development package (exact-reference compile, the named tests, package validation and a development receipt
under `artifacts\development-candidates\<purpose>\<commit12>\`; one immutable candidate per purpose and commit):

```powershell
.\scripts\Build-Local.ps1 -DevelopmentPurpose <purpose> -DevelopmentTestFilter <test names> [-ReferenceBundleDir <private bundle>]
```

Without `-ReferenceBundleDir` it looks for `private\extracted-references\KingmakerGunslinger-private-build-references`
in the checkout or up to five parent folders. The repository validator it runs includes source-only persistence tests
that refuse to start while a Kingmaker process exists.

External references remain `Private=False`. Any copied game, Unity, Harmony, UMM, or Newtonsoft binary fails output validation.

## Build from the supplied private reference bundle

The source also includes a cross-platform Roslyn evidence tool:

```text
python tools/build_mod_from_private_references.py \
  --reference-bundle-dir <extracted-private-bundle> \
  --dotnet <dotnet-host> \
  --csc <Roslyn-csc.dll> \
  --net47-ref-dir <.NETFramework/v4.7> \
  --output-dir <output> \
  --configuration Release \
  --git-commit <40-hex-commit> \
  --loader-reference-dir <pinned-loader-directory>
```

This path compiles against the same exact private game and Unity assemblies without redistributing them.

Loader references are pinned separately. `UnityModManager.dll` and `0Harmony12.dll` come from
`scripts/loader-reference-pins.json` (UMM 0.31.1, the declared minimum), never from the installed loader:
`build.ps1` and `Build-Local.ps1` fetch each **absent** file from its pinned upstream URL into
`artifacts/references/loader` and verify its SHA-256 (and, for an archive source, the archive hash and entry). A file
that is **present with different bytes** is not a cache miss: the build stops with `Pinned loader reference differs from
its pin: <path>; pinnedSha256=…; actualSha256=…` (direct MSBuild adds the same recovery advice to its `KMGPIN` error),
and the file is left untouched. Inspect it, move or delete that one file
yourself, then run `.\scripts\build.ps1 -Configuration Release -CompileOnly` to fetch the pinned copy. A direct MSBuild
reports a missing loader reference first (`error KMGPIN: Pinned loader reference missing: ...`) with that same bootstrap.
When the refused folder is not this repository's pinned cache (for example an installed newer loader passed as
`/p:UnityModManagerDir`), it is left alone: run the `-CompileOnly` bootstrap once, then build against the verified
cache (no `/p:UnityModManagerDir`, or `/p:UnityModManagerDir=<repository>\artifacts\references\loader\UnityModManager`).
Build-Local records role, assembly version, source and the pins hash in
the build receipt. The compiler re-verifies the pins itself. Game and Unity references keep
their exact bundle-equals-installation check. `Info.json` `ManagerVersion` must equal the pinned floor, which
package validation enforces. See [UMM-LOADER-COMPATIBILITY.md](UMM-LOADER-COMPATIBILITY.md).

## Package contract

The standalone smoke-test ZIP contains one root and exactly one binary:

```text
KingmakerGunslinger/
  CHANGELOG.md
  Info.json
  KingmakerGunslinger.dll
  LICENSE
  README.md
  SMOKE-TEST-GUIDE.md
  blueprints/
    blueprints.json
    blueprints.schema.json
```

A source or complete milestone archive is not itself a UMM package. Label a candidate **READY FOR KINGMAKER** only after the standalone ZIP exists and its package validator passes.
