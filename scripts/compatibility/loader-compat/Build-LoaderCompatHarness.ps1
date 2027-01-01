param(
    [Parameter(Mandatory = $true)][string]$SourceDir,
    [Parameter(Mandatory = $true)][string]$OutputDir,
    [Parameter(Mandatory = $true)][string]$LoaderReferenceDir,
    [string]$ManagedDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\Kingmaker_Data\Managed',
    [switch]$SuggestionReceipt
)
$ErrorActionPreference = 'Stop'
$commit = $null
if ($SuggestionReceipt) {
    $repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
    if ((Resolve-Path -LiteralPath $SourceDir).Path -ine (Join-Path $repository 'tools\LoaderCompatHarness')) {
        throw 'Suggestion receipt requires the committed LoaderCompatHarness source from this worktree.'
    }
    $dirty = @(git -C $repository status --porcelain --untracked-files=all -- tools/LoaderCompatHarness)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count) { throw 'The Suggestion harness source must match its committed tree.' }
    $commit = git -C $repository rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Could not identify the Suggestion harness source commit.' }
    $sourceTree = git -C $repository rev-parse "${commit}:tools/LoaderCompatHarness"
    if ($LASTEXITCODE -ne 0) { throw 'Could not identify the Suggestion harness tree.' }
}
$dotnet = (Get-Command dotnet).Source
$csc = Get-ChildItem (Join-Path (Split-Path $dotnet) 'sdk') -Filter csc.dll -Recurse -File |
    Where-Object { $_.FullName -like '*\Roslyn\bincore\csc.dll' } | Sort-Object FullName -Descending | Select-Object -First 1
$net47 = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7'
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$refs = @("$net47\mscorlib.dll", "$net47\System.dll", "$net47\System.Core.dll") +
    @('Assembly-CSharp', 'Assembly-CSharp-firstpass', 'Newtonsoft.Json', 'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule', 'UnityEngine.UI', 'UnityEngine.UIModule',
    'UnityEngine.ScreenCaptureModule', 'UnityEngine.PhysicsModule', 'UniRx') |
    ForEach-Object { if ($_ -like '*\*') { $_ } else { Join-Path $ManagedDir "$_.dll" } }
$refs += @((Join-Path $LoaderReferenceDir 'UnityModManager\UnityModManager.dll'), (Join-Path $LoaderReferenceDir 'UnityModManager\0Harmony12.dll'))
$args = @('/noconfig', '/nostdlib+', '/langversion:7.3', '/target:library', '/deterministic+', '/optimize+', '/nowarn:CS1701,CS1702',
    "/out:$(Join-Path $OutputDir 'KmgLoaderCompatHarness.dll')") + ($refs | ForEach-Object { "/reference:$_" }) +
    @(Get-ChildItem $SourceDir -Filter *.cs | ForEach-Object FullName)
$env:DOTNET_ROLL_FORWARD = 'Major'
& $dotnet $csc.FullName @args
if ($LASTEXITCODE -ne 0) { throw "harness compile failed: $LASTEXITCODE" }
if ($SuggestionReceipt) {
    $after = @(git -C $repository status --porcelain --untracked-files=all -- tools/LoaderCompatHarness)
    if ($LASTEXITCODE -ne 0 -or $after.Count -or (git -C $repository rev-parse 'HEAD:tools/LoaderCompatHarness') -ne $sourceTree) {
        throw 'The Suggestion harness source changed during compilation.'
    }
    $manifest = Join-Path $OutputDir 'Info.json'
    Copy-Item -LiteralPath (Join-Path $SourceDir 'Info.json') -Destination $manifest
    $receipt = [ordered]@{
        schemaVersion = 1; source = $commit; sourceTree = $sourceTree
        dllSha256 = (Get-FileHash -LiteralPath (Join-Path $OutputDir 'KmgLoaderCompatHarness.dll')).Hash.ToLowerInvariant()
        manifestSha256 = (Get-FileHash -LiteralPath $manifest).Hash.ToLowerInvariant()
        references = @($refs | ForEach-Object {
            [ordered]@{ file = Split-Path -Leaf $_; sha256 = (Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant() }
        })
    }
    [IO.File]::WriteAllText((Join-Path $OutputDir 'suggestion-harness-receipt.json'), ($receipt | ConvertTo-Json -Depth 6))
}
