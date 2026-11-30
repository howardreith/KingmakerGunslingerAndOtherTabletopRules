# Prepare IL for native contract tests

Run these commands from the root of the worktree you intend to test, in Windows PowerShell.
Use an authorized Kingmaker **2.1.7b** installation or a legitimate local copy of its reference
assembly. Set `GamePath.props` for the usual compilation references as described in the
[build instructions](BUILDING.md#windows-installed-game-path).

```powershell
$assembly = '<local Kingmaker folder>/Kingmaker_Data/Managed/Assembly-CSharp.dll'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Prepare-NativeContractIl.ps1 -AssemblyPath $assembly
```

The preparer uses Microsoft's x86 .NET Framework SDK Ildasm **4.7.3062.0**. Its default is
`%ProgramFiles(x86)%\Microsoft SDKs\Windows\v10.0A\bin\NETFX 4.7.2 Tools\ildasm.exe`.
Pass `-IldasmPath` with the full path if that executable is installed elsewhere.
The [recipe](../scripts/native-contract-il.pins) pins the Kingmaker assembly SHA-256 and MVID,
the Ildasm version and executable SHA-256, the disassembly options, and the SHA-256 of the
normalized UTF-8 output. The preparer checks the expected assembly name, MVID and completion
marker. It normalizes the image-base comment, whose address varies across Ildasm processes.
It gives the SDK a relative output filename so the resource comment stays reproducible.
The temporary `.res` has no test consumer and is removed.

In `artifacts/native-contract-il/`, `prepared.txt` records the recipe and the two local input
paths. It is published after the verified output. The previous valid files remain usable if
generation fails. Git ignores this directory.

The harness checks the receipt, recipe, and current source, generator and output bytes before
executing a selection that includes any IL-dependent case. If setup fails, the runner emits one
diagnostic and exits with status 3 before executing cases. Fix the reported input and rerun
preparation in the same worktree. An unrelated focused selection needs no IL file. A selection
matching zero cases fails.

The consumers are two Bodyguard cases, four Fiery Glare cases, three Aerial Observer cases,
thirteen Whiteout contract cases and one Whiteout foundation case.
To run those groups, including their assembly-independent controls, and then the complete suite:

```powershell
$previousFilter = $env:KMG_TEST_FILTER
try {
    $env:KMG_TEST_FILTER = 'bodyguard-runtime,fiery-foundation,aerial-foundation,whiteout-native'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/test-domain.ps1 -SkipRepositoryValidation
    if ($LASTEXITCODE -ne 0) { throw "Affected domain tests exited $LASTEXITCODE." }
    Remove-Item Env:KMG_TEST_FILTER -ErrorAction SilentlyContinue
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/test-domain.ps1 -SkipRepositoryValidation
    if ($LASTEXITCODE -ne 0) { throw "Complete domain tests exited $LASTEXITCODE." }
} finally {
    $env:KMG_TEST_FILTER = $previousFilter
}
```

The suite wrapper compiles production when the pinned-loader case is selected and no compiled
DLL is supplied. It binds that case to the compiler output and measured SHA-256. The IL checks
establish the inspected assembly contracts. Native gameplay qualification requires a game session.
These commands run the domain selections directly. Use the [validation policy](VALIDATION-POLICY.md)
for any separate repository, packaging or release checks.

After building the domain executable, run `./scripts/Test-NativeContractIl.ps1` in Windows
PowerShell to exercise generation, admission, selection, and staging failure with temporary
files and a controlled generator. The fixture deliberately fails a game-contract assertion
after successful admission. The affected groups above exercise the real contract assertions.
