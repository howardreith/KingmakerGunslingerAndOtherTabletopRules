[CmdletBinding()]
param(
    [string]$MSBuildPath,
    # Optional caller pin; source validation still admits only a registered
    # release version or development derived from that exact released tag.
    [string]$ExpectedVersion,
    [string]$ReferenceBundleDir,
    # Pinned loader references (scripts/loader-reference-pins.json). Absent
    # files are fetched from their pinned upstream source; differing files are
    # refused. Never the installed or bundled loader.
    [string]$LoaderReferenceDir,
    [string]$KingmakerInstallDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker',
    # Prints a descriptive plan only; it does not prove actual child counts
    # or qualify an artifact. Tests must observe the executed nested calls.
    [switch]$PlanOnly,
    # Used only by a second reproducibility compilation of unchanged inputs,
    # after the release publisher has already run the unchanged domain suite.
    [switch]$SkipDomainTests,
    [switch]$ReproducibilityBuild,
    # Builds a development candidate for this one named purpose instead of a
    # release candidate. See DevelopmentCandidate.Common.ps1: it replaces only
    # the active version's release validator with the development validator
    # and normally the complete suite with a named -DevelopmentTestFilter,
    # or retains the full suite with explicit -DevelopmentCompleteSuite,
    # writes to its own development-only location under its own name, and
    # records a development receipt that no release path accepts.
    [string]$DevelopmentPurpose,
    [string]$DevelopmentTestFilter,
    # Explicit frozen development-candidate qualification; never inferred from
    # a broad filter and never grants release status to its receipt.
    [switch]$DevelopmentCompleteSuite
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'ReferenceProvenance.Common.ps1')
. (Join-Path $PSScriptRoot 'KmgGate.Common.ps1')

$development = -not [string]::IsNullOrEmpty($DevelopmentPurpose) -or
    -not [string]::IsNullOrEmpty($DevelopmentTestFilter) -or $DevelopmentCompleteSuite
if ([bool]$SkipDomainTests -ne [bool]$ReproducibilityBuild -or ($ReproducibilityBuild -and $development)) {
    throw 'Skipping domain tests requires an explicit non-development reproducibility build.'
}
if ($development) {
    if ([string]::IsNullOrEmpty($DevelopmentPurpose) -or
        (-not $DevelopmentCompleteSuite -and [string]::IsNullOrWhiteSpace($DevelopmentTestFilter))) {
        throw 'A development candidate requires -DevelopmentPurpose and either a named -DevelopmentTestFilter or explicit -DevelopmentCompleteSuite.'
    }
    if ($DevelopmentCompleteSuite -and $PSBoundParameters.ContainsKey('DevelopmentTestFilter')) {
        throw '-DevelopmentCompleteSuite and -DevelopmentTestFilter are mutually exclusive.'
    }
    if ($SkipDomainTests) {
        throw 'A development candidate records its own selected tests; -SkipDomainTests belongs to release reproducibility.'
    }
    [void](Assert-KmgDevelopmentPurpose $DevelopmentPurpose)
    if (-not $DevelopmentCompleteSuite) {
        $DevelopmentTestFilter = Resolve-KmgGateFilter -Level Focused -Filter $DevelopmentTestFilter
    }
}

# The plan is descriptive only. Do not require any machine-local reference,
# installed game or compiler just to enumerate it. The real path below still
# verifies every reference before validation/build/package work can start.
$script:KmgBuildLocalPlan = @(
    'repository-wrapper'
    $(if ($ReproducibilityBuild) { 'reuse-primary-domain-suite' } else { 'complete-domain-suite' })
    'exact-reference-release-build'
    'package-assembly'
    'strict-package-validation'
)
if ($development) {
    $script:KmgBuildLocalPlan = @(
        'development-repository-wrapper'
        $(if ($DevelopmentCompleteSuite) { 'complete-domain-suite' } else { 'selected-domain-tests' })
        'exact-reference-release-build'
        'package-assembly'
        'strict-package-validation'
        'development-receipt'
    )
}
if ($PlanOnly) {
    $script:KmgBuildLocalPlan
    return
}

$root = Get-KmgRepositoryRoot -ScriptDirectory $PSScriptRoot
$info = Get-KmgModInfo -RepositoryRoot $root
if ([string]$info.Version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+$' -or
    ($ExpectedVersion -and $ExpectedVersion -cne $info.Version)) {
    throw "Candidate version differs: expected '$ExpectedVersion', source '$($info.Version)'."
}
# validate-repository below retains the version-specific release dispatcher or
# the development validator's exact released-tag/version/ancestry contract.
# Runtime reuse additionally binds ExpectedVersion to the selected receipt.
$msbuild = Resolve-KmgMsBuild -ExplicitPath $MSBuildPath
Write-Host "MSBuild: $msbuild"
$git = Get-KmgGitState -RepositoryRoot $root
$sourceStateSha256 = Get-KmgSourceStateFingerprint -RepositoryRoot $root
if (-not $ReferenceBundleDir) {
    $cursor = [IO.DirectoryInfo]$root
    for ($depth = 0; $depth -lt 6 -and $cursor; $depth++) {
        $candidate = Join-Path $cursor.FullName 'private\extracted-references\KingmakerGunslinger-private-build-references'
        if (Test-Path -LiteralPath $candidate -PathType Container) {
            $ReferenceBundleDir = $candidate
            break
        }
        $cursor = $cursor.Parent
    }
}
if (-not (Test-Path -LiteralPath $ReferenceBundleDir -PathType Container)) {
    throw "Qualified private reference bundle is missing: $ReferenceBundleDir"
}
if (-not $LoaderReferenceDir) {
    $LoaderReferenceDir = Join-Path $root 'artifacts\references\loader'
}
[void](Initialize-KmgPinnedLoaderReferences -LoaderReferenceDir $LoaderReferenceDir)
$loaderPins = Get-KmgLoaderReferencePins
$referenceIdentity = @(Assert-KmgReferenceBundleMatchesInstall `
    -ReferenceBundleDir $ReferenceBundleDir `
    -KingmakerInstallDir $KingmakerInstallDir `
    -LoaderReferenceDir $LoaderReferenceDir)

if (-not $development) {
    $releaseLayout = Get-KmgLocalCandidateLayout -RepositoryRoot $root -Commit $git.Commit `
        -Id $info.Id -Version $info.Version -Reproducibility:$ReproducibilityBuild
    $primaryArchive = $null
    if ($ReproducibilityBuild) {
        $primaryLayout = Get-KmgLocalCandidateLayout -RepositoryRoot $root -Commit $git.Commit -Id $info.Id -Version $info.Version
        $primaryManifest = Read-KmgBuildLocalManifest -PackagePath $primaryLayout.PackagePath -RepositoryRoot $root
        Assert-KmgReleaseReproducibilityIdentity -Manifest $primaryManifest -Git $git `
            -SourceStateSha256 $sourceStateSha256 -ExpectedVersion $info.Version -References $referenceIdentity
        $primaryArchive = $primaryLayout.ArchivedExactRoot
    }
    Assert-KmgReleaseScratch -RepositoryRoot $root -Layout $releaseLayout `
        -PrimaryArchive $primaryArchive -Reproducibility:$ReproducibilityBuild
}

$python = (Get-Command python -ErrorAction Stop).Source
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$dotnetRoot = Split-Path $dotnet
$csc = Get-ChildItem -LiteralPath (Join-Path $dotnetRoot 'sdk') -Filter csc.dll -Recurse -File |
    Where-Object { $_.FullName -like '*\Roslyn\bincore\csc.dll' } |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $csc) { throw 'Roslyn csc.dll was not found beneath the installed dotnet SDK.' }
$net47 = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7'
if (-not (Test-Path -LiteralPath (Join-Path $net47 'mscorlib.dll') -PathType Leaf)) {
    throw ".NET Framework 4.7 reference assemblies are missing: $net47"
}

if ($development) {
    if ($git.Status.Count -ne 0) {
        throw 'A development candidate is built only from an exactly clean commit.'
    }
    $developmentLayout = Get-KmgDevelopmentCandidateLayout -RepositoryRoot $root `
        -Purpose $DevelopmentPurpose -Commit $git.Commit -Id $info.Id -Version $info.Version
    if (Test-Path -LiteralPath $developmentLayout.ReceiptPath) {
        throw "This commit's '$DevelopmentPurpose' development candidate already exists and is immutable: $($developmentLayout.PackagePath)"
    }
}

if ($development) {
    if (Test-Path -LiteralPath $developmentLayout.Root) {
        # Preserve every failed attempt's unique logs and partial outputs. A
        # completed receipt was refused above; it is never moved or rebuilt.
        $candidateRoot = Join-Path $root $script:KmgDevelopmentCandidateRoot
        $partial = Assert-KmgPathWithin -Path (Resolve-Path -LiteralPath $developmentLayout.Root).Path `
            -Root $candidateRoot
        if ((Get-Item -LiteralPath $partial -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'Development attempt directory is a reparse point.'
        }
        $retained = Assert-KmgPathWithin -Path ($partial + '.failed-' +
            [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffffffZ') + '-' +
            [Guid]::NewGuid().ToString('N').Substring(0, 8)) -Root $candidateRoot
        Move-Item -LiteralPath $partial -Destination $retained
        Write-Host "Prior incomplete development attempt retained: $retained"
    }
    New-Item -ItemType Directory -Path $developmentLayout.Root -Force | Out-Null
}

if ($development) {
    # The development wrapper: every fixture and offline contract of the
    # repository wrapper, with the development validator in place of the
    # active version's release validator. Then the selected scope, once.
    & (Join-Path $PSScriptRoot 'validate-repository.ps1') `
        -DevelopmentPurpose $DevelopmentPurpose `
        -DevelopmentSummaryPath $developmentLayout.ValidationSummaryPath
    Invoke-KmgWithTestFilter -Filter $DevelopmentTestFilter -Body {
        & (Join-Path $PSScriptRoot 'test-domain.ps1') -Configuration Release -Clean `
            -MSBuildPath $msbuild -SkipRepositoryValidation -LoaderCaseAfterExactBuild `
            -RunnerLogPath $developmentLayout.TestLogPath
    }
    if ((Get-Item -LiteralPath "$($developmentLayout.TestLogPath).stderr").Length -ne 0) {
        throw 'The selected domain-test runner wrote to standard error.'
    }
    if ($DevelopmentCompleteSuite) {
        $selectedTests = Read-KmgDomainTestEvidence -LogPath $developmentLayout.TestLogPath -CompleteSuite
    } else {
        $selectedTests = Read-KmgDomainTestEvidence -LogPath $developmentLayout.TestLogPath -Filter $DevelopmentTestFilter
    }
} else {
& (Join-Path $PSScriptRoot 'validate-repository.ps1')
# The scenario preflight was reachable only by hand, so the one test that
# proves the C# catalog, the PowerShell metadata table and the documented
# scenario union are the same set ran at no gate level - which is how a
# scenario the guarded harness would refuse as "not allowlisted" passed a
# full Sprint gate. It is source-only: no elevation, no install, no launch,
# WhatIf alone, so it belongs beside the repository wrapper rather than in
# a handoff instruction.
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-RuntimeScenarioPreflight.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Runtime scenario preflight failed.' }
# The repository wrapper has just run. test-domain.ps1 would otherwise run it
# again, which is the duplication the 2026-10-02 amendment called out: a
# tranche gate for one immutable commit must validate the repository once.
if (-not $SkipDomainTests) {
    Invoke-KmgWithTestFilter -Filter '' -Body {
        & (Join-Path $PSScriptRoot 'test-domain.ps1') -Configuration Release -Clean `
            -MSBuildPath $msbuild -SkipRepositoryValidation -LoaderCaseAfterExactBuild
    }
}
}

$localRoot = Join-Path $root "artifacts\local-runtime\$($info.Version)"
# Each exact candidate retains its own output; preserve earlier packages and
# evidence-bound paths regardless of the selected release version.
if (-not $development) {
    $localRoot = $releaseLayout.Root
}
$exactRoot = if ($development) { $developmentLayout.ExactBuildRoot } else { $releaseLayout.ScratchRoot }
if (-not $development) {
    Assert-KmgReleaseScratch -RepositoryRoot $root -Layout $releaseLayout `
        -PrimaryArchive $primaryArchive -Reproducibility:$ReproducibilityBuild
}
& $python (Join-Path $root 'tools\build_mod_from_private_references.py') `
    --reference-bundle-dir $ReferenceBundleDir --dotnet $dotnet `
    --loader-reference-dir $LoaderReferenceDir --loader-pins $loaderPins.Path `
    --csc $csc.FullName --net47-ref-dir $net47 --output-dir $exactRoot `
    --configuration Release --git-commit $git.Commit
if ($LASTEXITCODE -ne 0) { throw "Exact-reference Release build failed with exit code $LASTEXITCODE." }
# The exact compiler output, measured in its private output folder before anything is copied or packaged.
$compilerDllIdentity = Get-KmgPackagedDllIdentity -DllPath (Join-Path $exactRoot 'bin\KingmakerGunslinger.dll')
if ([string]$compilerDllIdentity.gitCommit -cne $git.Commit) { throw "The exact build carries source stamp '$($compilerDllIdentity.gitCommit)', not $($git.Commit)." }
# The loader-reference domain case on this exact compiler output (one production compile per candidate: the domain-test
# run above deferred it instead of compiling production with MSBuild).
if (-not $SkipDomainTests) {
    Invoke-KmgWithTestFilter -Filter 'loader.production-dll-references-pinned-loader' -Body {
        & (Join-Path $PSScriptRoot 'test-domain.ps1') -Configuration Release -MSBuildPath $msbuild -SkipRepositoryValidation `
            -ProductionDll (Join-Path $exactRoot 'bin\KingmakerGunslinger.dll') -ProductionDllSha256 ([string]$compilerDllIdentity.sha256)
    }
}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File `
    (Join-Path $PSScriptRoot 'Test-SupplyItemIcons.ps1') `
    -ReferenceBundleDir $ReferenceBundleDir
if ($LASTEXITCODE -ne 0) { throw 'Focused supply-icon validation failed.' }
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File `
    (Join-Path $PSScriptRoot 'Test-GunslingerAnimalCompanionEligibility.ps1') `
    -ManagedDir (Join-Path $ReferenceBundleDir 'Managed') `
    -ModAssemblyPath (Join-Path $exactRoot 'bin\KingmakerGunslinger.dll')
if ($LASTEXITCODE -ne 0) { throw 'Gunslinger animal-companion eligibility validation failed.' }
if (-not $development) {
    New-Item -ItemType Directory -Path $localRoot | Out-Null
    Copy-Item -LiteralPath $exactRoot -Destination $releaseLayout.ArchivedExactRoot -Recurse
}

$buildOutput = Join-Path $root 'artifacts\bin\Release\KingmakerGunslinger'
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'blueprints') -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\icons') -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\icons\expanded-summoning') -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\bundles') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $exactRoot 'bin\KingmakerGunslinger.dll') -Destination $buildOutput -Force
Copy-Item -LiteralPath (Join-Path $exactRoot 'bin\KingmakerGunslinger.pdb') -Destination $buildOutput -Force
Copy-Item -LiteralPath (Join-Path $root 'Info.json') -Destination $buildOutput -Force
Copy-Item -LiteralPath (Join-Path $root 'blueprints\blueprints.json') -Destination (Join-Path $buildOutput 'blueprints') -Force
Copy-Item -LiteralPath (Join-Path $root 'blueprints\blueprints.schema.json') -Destination (Join-Path $buildOutput 'blueprints') -Force
Copy-Item -Path (Join-Path $root 'assets\game\icons\*.png') -Destination (Join-Path $buildOutput 'assets\icons') -Force
Copy-Item -Path (Join-Path $root 'assets\game\icons\expanded-summoning\*') -Destination (Join-Path $buildOutput 'assets\icons\expanded-summoning') -Force
# The Pteranodon replacement visual: mesh data plus its painted albedo, the
# same two files package.ps1 ships and validate-build-output.ps1 requires.
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\pteranodon') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'assets\pteranodon\pteranodon-mesh.json') -Destination (Join-Path $buildOutput 'assets\pteranodon') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\pteranodon\pteranodon-albedo.png') -Destination (Join-Path $buildOutput 'assets\pteranodon') -Force
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\flying-animals') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\dire-bat-mesh.json') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\dire-bat-albedo.png') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\eagle-mesh.json') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\eagle-albedo.png') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\giant-wasp-mesh.json') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\giant-wasp-albedo.png') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\stirge-mesh.json') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\flying-animals\stirge-albedo.png') -Destination (Join-Path $buildOutput 'assets\flying-animals') -Force
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\ungulates') -Force | Out-Null
foreach ($kind in @('aurochs','bison','rhinoceros','woolly-rhinoceros','gorgon')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\ungulates\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\ungulates') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\ungulates\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\ungulates') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint12-quadrupeds') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'assets\ungulates\gorgon-parameters.png') -Destination (Join-Path $buildOutput 'assets\ungulates') -Force
foreach ($kind in @('dire-rat','hyena','goblin-dog')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint12-quadrupeds\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint12-quadrupeds') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint12-quadrupeds\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint12-quadrupeds') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint13-creatures') -Force | Out-Null
foreach ($kind in @('wolverine','shadow-mastiff','poisonous-frog')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint13-creatures\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint13-creatures') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint13-creatures\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint13-creatures') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint14-insects') -Force | Out-Null
foreach ($kind in @('fire-beetle','giant-ant-worker','giant-ant-soldier',
                          'giant-ant-drone','giant-stag-beetle')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint14-insects\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint14-insects') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint14-insects\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint14-insects') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint16-crocodilians') -Force | Out-Null
foreach ($kind in @('crocodile','dire-crocodile')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint16-crocodilians\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint16-crocodilians') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint16-crocodilians\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint16-crocodilians') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint17-serpents') -Force | Out-Null
foreach ($kind in @('viper','constrictor-snake','salamander')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint17-serpents\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint17-serpents') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint17-serpents\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint17-serpents') -Force
}
Copy-Item -LiteralPath (Join-Path $root 'assets\sprint17-serpents\salamander-human-mesh.json') -Destination (Join-Path $buildOutput 'assets\sprint17-serpents') -Force
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint32-support') -Force | Out-Null
foreach ($file in @('lillend-mesh.json','lillend-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root ('assets\sprint32-support\'+$file)) -Destination (Join-Path $buildOutput 'assets\sprint32-support') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint33-shadow-outsiders') -Force | Out-Null
foreach ($file in @('invisible-stalker-mesh.json','invisible-stalker-albedo.png','shadow-demon-mesh.json','shadow-demon-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root ('assets\sprint33-shadow-outsiders\'+$file)) -Destination (Join-Path $buildOutput 'assets\sprint33-shadow-outsiders') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint34-infernal-outsiders') -Force | Out-Null
foreach ($kind in @('bearded-devil','kyton-chain-devil')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint34-infernal-outsiders\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint34-infernal-outsiders') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint35-infernal-reach') -Force | Out-Null
foreach ($kind in @('barbed-devil','bone-devil')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint35-infernal-reach\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint35-infernal-reach') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint36-demons') -Force | Out-Null
foreach ($kind in @('babau','hezrou')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint36-demons\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint36-demons') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint37-vrock') -Force | Out-Null
foreach ($kind in @('vrock')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint37-vrock\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint37-vrock') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint38-glabrezu') -Force | Out-Null
foreach ($kind in @('glabrezu')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint38-glabrezu\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint38-glabrezu') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint39-nalfeshnee') -Force | Out-Null
foreach ($kind in @('nalfeshnee')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint39-nalfeshnee\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint39-nalfeshnee') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint40-ice-devil') -Force | Out-Null
foreach ($kind in @('ice-devil')) {
    foreach ($suffix in @('mesh.json','albedo.png')) {
        Copy-Item -LiteralPath (Join-Path $root ("assets\sprint40-ice-devil\$kind-$suffix")) -Destination (Join-Path $buildOutput 'assets\sprint40-ice-devil') -Force
    }
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\double-barreled-firearms') -Force | Out-Null
foreach ($file in @('double-barreled-pistol-model.json','double-barreled-pistol-albedo.png','double-barreled-musket-model.json','double-barreled-musket-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\double-barreled-firearms\$file") -Destination (Join-Path $buildOutput 'assets\double-barreled-firearms') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint18-primates') -Force | Out-Null
foreach ($kind in @('ape','dire-ape')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint18-primates\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint18-primates') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint18-primates\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint18-primates') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint19-fourarmed') -Force | Out-Null
foreach ($kind in @('girallon','xill')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint19-fourarmed\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint19-fourarmed') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint19-fourarmed\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint19-fourarmed') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint20-arachnids') -Force | Out-Null
foreach ($kind in @('giant-scorpion')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint20-arachnids\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint20-arachnids') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint20-arachnids\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint20-arachnids') -Force
}
# Sprint 21's two original bodies. The Bebelith's is the first in this
# series authored for a creature that already ships wearing something, so a
# release that omitted it would quietly put the Doomspider back.
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint21-arthropods') -Force | Out-Null
foreach ($kind in @('giant-crab','bebelith')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint21-arthropods\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint21-arthropods') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint21-arthropods\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint21-arthropods') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\ankylosaurus') -Force | Out-Null
# The refined (VIS-028) body replaced the v0.0.151 export, whose CRLF bytes
# this script once reproduced; the new export ships as committed (LF), like
# every other original body, and validate-package.ps1 pins its bytes.
foreach ($part in @('ankylosaurus-mesh.json','ankylosaurus-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\ankylosaurus\$part") -Destination (Join-Path $buildOutput 'assets\ankylosaurus') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint23-armored-dinosaurs') -Force | Out-Null
foreach ($kind in @('triceratops','stegosaurus')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint23-armored-dinosaurs\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint23-armored-dinosaurs') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint23-armored-dinosaurs\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint23-armored-dinosaurs') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\outsider-celestial') -Force | Out-Null
foreach ($part in @('lemure-mesh.json','lemure-albedo.png','dretch-mesh.json','dretch-albedo.png','hound-archon-mesh.json','hound-archon-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\outsider-celestial\$part") -Destination (Join-Path $buildOutput 'assets\outsider-celestial') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint24-theropods') -Force | Out-Null
foreach ($kind in @('deinonychus','tyrannosaurus')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint24-theropods\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint24-theropods') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint24-theropods\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint24-theropods') -Force
}
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint25-giant-bodies') -Force | Out-Null
foreach ($kind in @('brachiosaurus','elephant')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint25-giant-bodies\$kind-mesh.json") -Destination (Join-Path $buildOutput 'assets\sprint25-giant-bodies') -Force
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint25-giant-bodies\$kind-albedo.png") -Destination (Join-Path $buildOutput 'assets\sprint25-giant-bodies') -Force
}
$bundleManifest = Get-Content -LiteralPath (Join-Path $root 'assets\bundles\asset-bundle-manifest.json') -Raw | ConvertFrom-Json
$bundleSource = 'C:\Dev\KingmakerGunslingerLab\unity-asset-build\KingmakerGunslinger-2018.4.10f1\Builds\Windows\kingmakergunslinger.firearms'
if (-not (Test-Path -LiteralPath $bundleSource -PathType Leaf)) {
    # Use the unchanged checked-in artifact only when the same qualified hash
    # below proves it is identical; no Unity asset rebuild or installation.
    $bundleSource = Join-Path $root 'assets\bundles\kingmakergunslinger.firearms'
}
if (-not (Test-Path -LiteralPath $bundleSource -PathType Leaf)) { throw "Qualified firearm AssetBundle is missing: $bundleSource" }
if ((Get-KmgSha256 -Path $bundleSource) -ne $bundleManifest.sha256) { throw 'Firearm AssetBundle hash does not match the qualified manifest.' }
Copy-Item -LiteralPath $bundleSource -Destination (Join-Path $buildOutput 'assets\bundles\kingmakergunslinger.firearms') -Force
$spearBundle = Join-Path $root 'assets\bundles\kingmakergunslinger.elvenbranchedspear'
$easternBundle = Join-Path $root 'assets\bundles\kingmakergunslinger.easternweapons'
$spearManifest = @($bundleManifest.bundles | Where-Object { $_.name -ceq 'kingmakergunslinger.elvenbranchedspear' })
$easternManifest = @($bundleManifest.bundles | Where-Object { $_.name -ceq 'kingmakergunslinger.easternweapons' })
if ($spearManifest.Count -ne 1 -or $easternManifest.Count -ne 1 -or
    (Get-KmgSha256 -Path $spearBundle) -ne $spearManifest[0].sha256 -or
    (Get-KmgSha256 -Path $easternBundle) -ne $easternManifest[0].sha256) {
    throw 'Original custom-weapon bundle hash does not match the qualified manifest.'
}
Copy-Item -LiteralPath $spearBundle -Destination (Join-Path $buildOutput 'assets\bundles') -Force
Copy-Item -LiteralPath $easternBundle -Destination (Join-Path $buildOutput 'assets\bundles') -Force
Copy-Item -LiteralPath (Join-Path $root 'assets\bundles\asset-bundle-manifest.json') -Destination (Join-Path $buildOutput 'assets\bundles') -Force
New-Item -ItemType Directory -Path (Join-Path $buildOutput 'assets\sprint27-griffon') -Force | Out-Null
foreach ($part in @('griffon-mesh.json','griffon-albedo.png')) {
    Copy-Item -LiteralPath (Join-Path $root "assets\sprint27-griffon\$part") -Destination (Join-Path $buildOutput 'assets\sprint27-griffon') -Force
}
# package.ps1 owns output validation, one assembly and strict validation.
$packagePath = if ($development) { $developmentLayout.PackagePath } else {
    Join-Path $localRoot "$($info.Id)-$($info.Version)-local-runtime.zip"
}
$packageOutput = @(& (Join-Path $PSScriptRoot 'package.ps1') -Configuration Release -PackagePath $packagePath -PassThruMeasurement)
if ($packageOutput.Count -ne 1 -or $null -eq $packageOutput[0] -or -not $packageOutput[0].PSObject.Properties['packageSha256'] -or -not $packageOutput[0].PSObject.Properties['dll']) {
    throw "Package assembly must return exactly one measurement object; it returned $($packageOutput.Count) value(s)."
}
$packageMeasurement = $packageOutput[0]
Write-Output $packagePath
if ($LASTEXITCODE -ne 0 -and $null -ne $LASTEXITCODE) {
    throw "Package assembly failed with exit code $LASTEXITCODE."
}
if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf) -or
    -not (Test-Path -LiteralPath ($packagePath + '.sha256') -PathType Leaf)) {
    throw 'Package assembly did not produce the ZIP and checksum.'
}

# The build above was produced for $git.Commit. If the tree moved underneath
# this run - a concurrent commit, a checkout - the package would carry one
# commit's binaries under another commit's name, which is exactly the
# confusion a candidate hash exists to prevent.
$packagingCommit = Get-KmgGitState -RepositoryRoot $root
if ($packagingCommit.Commit -ne $git.Commit) {
    throw ("The repository moved during the build: started at $($git.Commit), " +
        "now at $($packagingCommit.Commit). The candidate would not describe " +
        'one commit.')
}

$stagedMod = Join-Path $root 'artifacts\staging\install\KingmakerGunslinger'

$dllPath = Join-Path $buildOutput 'KingmakerGunslinger.dll'
$firearmManifestPath = Join-Path $stagedMod `
    'assets\soundbanks\firearm-soundbank-manifest.json'
$firearmSoundBankPath = Join-Path $stagedMod `
    'assets\soundbanks\KMG_Firearms.bnk'
# The DLL inside the finished ZIP must be the exact compiler output (and the loose copy in the shared output folder must
# be it too) before either receipt is written; the receipt records all of them.
# The strict validation package.ps1 already ran (one per package) supplies the measured identities.
$measuredPackageSha256 = [string]$packageMeasurement.packageSha256
$packagedDllIdentity = $packageMeasurement.dll
if ((Get-KmgSha256 -Path $packagePath) -cne $measuredPackageSha256) { throw 'The package changed after its validation.' }
# Both receipts are written from these measurements (taken once and compared below), never by rereading shared output.
$measuredFirearmManifestSha256 = Get-KmgSha256 -Path $firearmManifestPath
$measuredFirearmSoundBankSha256 = Get-KmgSha256 -Path $firearmSoundBankPath
if ($null -eq $packagedDllIdentity) { throw 'Package validation returned no measured DLL identity.' }
$looseDllSha256 = Get-KmgSha256 -Path $dllPath
$looseDllMvid = Get-KmgDllMvid -Path $dllPath
if ([string]$packagedDllIdentity.sha256 -cne [string]$compilerDllIdentity.sha256 -or [string]$packagedDllIdentity.mvid -cne [string]$compilerDllIdentity.mvid -or
    $looseDllSha256 -cne [string]$compilerDllIdentity.sha256 -or $looseDllMvid -cne [string]$compilerDllIdentity.mvid -or
    [string]$packagedDllIdentity.gitCommit -cne $git.Commit) {
    throw "The packaged DLL ($($packagedDllIdentity.sha256)) or the loose output ($looseDllSha256) is not the exact compiler output ($($compilerDllIdentity.sha256)) of $($git.Commit)."
}
# Every route (ordinary, reproducibility and development): no receipt unless the consumed source state is the one
# fingerprinted when the build started.
Assert-KmgConsumedSourceState -RepositoryRoot $root -SourceStateSha256 $sourceStateSha256
# A receipt from a clean start claims that its commit's files are what the package ships: every ZIP member is resolved to
# its producer file (the project's copy rules included) and compared with that commit, not with the working tree (which may
# have been restored after packaging), on the same read of the ZIP whose digest the receipt records.
if ($sourceStateSha256 -ceq (Get-KmgCleanSourceStateFingerprint -Commit $git.Commit)) {
    $null = Assert-KmgPackagedRepositoryFilesMatchCommit -PackagePath $packagePath -RepositoryRoot $root -Commit $git.Commit -ExpectedSha256 $measuredPackageSha256
}
if ($development) {
    [xml]$developmentProps = Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw
    $validationSummary = Get-Content -LiteralPath $developmentLayout.ValidationSummaryPath -Raw |
        ConvertFrom-Json
    $receipt = [ordered]@{
        schemaVersion = 1
        candidateKind = 'development'
        releaseQualification = $false
        generator = $script:KmgDevelopmentGenerator
        purpose = $DevelopmentPurpose
        generatedAtUtc = [DateTime]::UtcNow.ToString('o')
        repositoryRoot = $root
        commit = $git.Commit
        branch = $git.Branch
        sourceStateSha256 = $sourceStateSha256
        version = $info.Version
        informationalVersion = [string]$developmentProps.Project.PropertyGroup.KmgInformationalVersion
        packagePath = $packagePath
        packageSha256 = $measuredPackageSha256
        # Equal to the packaged and compiler identities (checked above); written from the captured measurement.
        dllSha256 = [string]$compilerDllIdentity.sha256
        dllMvid = [string]$compilerDllIdentity.mvid
        packagedDllSha256 = [string]$packagedDllIdentity.sha256
        compilerDllSha256 = [string]$compilerDllIdentity.sha256
        compilerDllMvid = [string]$compilerDllIdentity.mvid
        embeddedGitCommit = [string]$packagedDllIdentity.gitCommit
        firearmManifestSha256 = $measuredFirearmManifestSha256
        firearmSoundBankSha256 = $measuredFirearmSoundBankSha256
        references = [ordered]@{
            bundleDirectory = $ReferenceBundleDir
            installDirectory = $KingmakerInstallDir
            loaderDirectory = $LoaderReferenceDir
            loaderPinsSha256 = $loaderPins.Sha256
            minimumManagerVersion = $loaderPins.MinimumManagerVersion
            files = @($referenceIdentity)
        }
        validation = [ordered]@{
            wrapper = 'scripts/validate-repository.ps1 -DevelopmentPurpose'
            validator = $validationSummary.validator
            purpose = $validationSummary.purpose
            releaseQualification = $validationSummary.releaseQualification
            baselineCommit = $validationSummary.baselineCommit
            baselineVersion = $validationSummary.baselineVersion
            releasedIdentities = $validationSummary.releasedIdentities
            identities = $validationSummary.identities
            appendedIdentities = $validationSummary.appendedIdentities
            ledgerSha256 = $validationSummary.ledgerSha256
            summarySha256 = Get-KmgSha256 -Path $developmentLayout.ValidationSummaryPath
        }
        selectedTests = $selectedTests
        toolchain = [ordered]@{ msbuild = $msbuild; python = $python; dotnet = $dotnet; csc = $csc.FullName }
    }
    $receipt | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $developmentLayout.ReceiptPath -Encoding UTF8
    # Read the receipt back through the consumer's own checks.
    $null = Read-KmgDevelopmentCandidate -PackagePath $packagePath -RepositoryRoot $root `
        -Purpose $DevelopmentPurpose
    Write-Host "DEVELOPMENT CANDIDATE (never a release): $packagePath"
    Write-Host "Purpose: $DevelopmentPurpose"
    Write-Host "Receipt: $($developmentLayout.ReceiptPath)"
    Write-Host "Selected tests: $($selectedTests.selected) of $($selectedTests.registered) registered; filter '$DevelopmentTestFilter'"
    Write-Host "Package SHA-256: $($receipt.packageSha256)"
    Write-Host "DLL SHA-256: $($receipt.dllSha256)"
    Write-Host 'No deployment was performed.'
    return
}
$manifest = [ordered]@{
    schemaVersion = 1
    generatedAtUtc = [DateTime]::UtcNow.ToString('o')
    generator = 'scripts/Build-Local.ps1'
    repositoryRoot = $root
    commit = $git.Commit
    branch = $git.Branch
    sourceStateSha256 = $sourceStateSha256
    version = $info.Version
    packagePath = $packagePath
    packageSha256 = $measuredPackageSha256
    # Equal to the packaged and compiler identities (checked above).
    dllSha256 = [string]$compilerDllIdentity.sha256
    dllMvid = [string]$compilerDllIdentity.mvid
    packagedDllSha256 = [string]$packagedDllIdentity.sha256
    compilerDllSha256 = [string]$compilerDllIdentity.sha256
    compilerDllMvid = [string]$compilerDllIdentity.mvid
    embeddedGitCommit = [string]$packagedDllIdentity.gitCommit
    firearmManifestSha256 = $measuredFirearmManifestSha256
    firearmSoundBankSha256 = $measuredFirearmSoundBankSha256
    validated = $true
    completeDomainSuite = -not [bool]$SkipDomainTests
    reproducibilityBuild = [bool]$ReproducibilityBuild
}
# Every selected candidate records the exact verified reference identity.
$manifest.references = [ordered]@{
    bundleDirectory = $ReferenceBundleDir
    installDirectory = $KingmakerInstallDir
    loaderDirectory = $LoaderReferenceDir
    loaderPinsSha256 = $loaderPins.Sha256
    minimumManagerVersion = $loaderPins.MinimumManagerVersion
    files = @($referenceIdentity)
}
$manifestPath = Get-KmgPackageManifestPath -PackagePath $packagePath
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
Write-Host "Package: $packagePath"
Write-Host "Version: $($info.Version)"
Write-Host "Package SHA-256: $($manifest.packageSha256)"
Write-Host "DLL SHA-256: $($manifest.dllSha256)"
Write-Host 'No deployment was performed.'
