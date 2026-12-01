[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PackagePath,
    [string]$DevelopmentPurpose,
    [string]$HistoricalReleaseVersion,
    [string]$ProducerRoot,
    [Parameter(Mandatory = $true)][string]$AdmittedCopyDirectory
)
# Candidate admission for the loader harness, in its own process with every value passed as a bound parameter: the same
# admission Deploy-Local applies (or the recorded historical release), then a private copy with the admitted digest.
# Writes the admitted identity as one JSON line.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$readerRepository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$repository = $readerRepository
if ($ProducerRoot) {
    if (-not $DevelopmentPurpose -or $HistoricalReleaseVersion) {
        throw 'A separate producer worktree is only valid for a development candidate.'
    }
    $repository = (Resolve-Path -LiteralPath $ProducerRoot).Path
    $root = & git -C $repository rev-parse --show-toplevel
    if ($LASTEXITCODE -ne 0 -or [IO.Path]::GetFullPath($root) -ine $repository) {
        throw 'The candidate producer must name the root of a worktree.'
    }
    $readerGit = & git -C $readerRepository rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE -ne 0) { throw 'The reader repository could not be identified.' }
    $producerGit = & git -C $repository rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE -ne 0 -or $readerGit -ine $producerGit) {
        throw 'The candidate producer must be a worktree of this repository.'
    }
}
. (Join-Path $readerRepository 'scripts\RuntimeHarness.Common.ps1')
$admission = if ($HistoricalReleaseVersion) {
    Read-KmgHistoricalReleasePackage -PackagePath $PackagePath -RepositoryRoot $repository -Version $HistoricalReleaseVersion
} else {
    Read-KmgBuildLocalManifest -PackagePath $PackagePath -RepositoryRoot $repository -DevelopmentPurpose $DevelopmentPurpose -RequireCurrentMaterialInputs
}
$copy = New-KmgAdmittedPackageCopy -Admission $admission -Destination $AdmittedCopyDirectory
# The private staging tree is extracted here with the checked extractor and its DLL verified against the admission,
# before the session replaces anything.
# A refused extraction removes the private copy this process created (the session never receives it).
try {
    $extractionRoot = Join-Path $AdmittedCopyDirectory 'extracted'
    [void][IO.Directory]::CreateDirectory($extractionRoot)
    $extracted = Expand-KmgAdmittedPackage -Admission $admission -AdmittedCopy $copy -Destination $extractionRoot
}
catch { Remove-Item -LiteralPath $AdmittedCopyDirectory -Recurse -Force -ErrorAction SilentlyContinue; throw }
[ordered]@{ admissionMode = (Get-KmgAdmissionMode -HistoricalReleaseVersion $HistoricalReleaseVersion -DevelopmentPurpose $DevelopmentPurpose)
    packagePath = [string]$admission.packagePath; packageSha256 = [string]$admission.packageSha256
    dllSha256 = [string]$admission.dllSha256; dllMvid = [string]$admission.dllMvid; producerCommit = [string]$admission.commit
    releaseTag = $(if ($HistoricalReleaseVersion) { [string]$admission.releaseTag } else { $null })
    version = [string]$admission.version; privateCopy = $copy; extractedModDirectory = $extracted
    historicalRelease = [bool]$HistoricalReleaseVersion } | ConvertTo-Json -Compress
