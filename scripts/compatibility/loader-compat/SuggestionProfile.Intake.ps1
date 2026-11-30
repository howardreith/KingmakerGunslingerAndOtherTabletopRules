function Resolve-LcSuggestionIntake($Session, [string]$SessionFile, $Paths, $Admitted,
    [string]$ReferenceRoot, [string]$RepositoryRoot) {
    $profileId = [string](Get-LcReportValue $Session 'compatibilityProfile')
    if (-not $profileId -and -not $ReferenceRoot) { return $null }
    if ($profileId -cne 'gunslinger-cowwithhat-suggestion') {
        throw 'The loader session accepts a reference root only for the declared Suggestion profile.'
    }

    $mode = [string](Get-LcReportValue $Session 'suggestionMode')
    if ($mode -cnotin @('present','absent') -or @($Session.fixtureSaves | Where-Object { $_ }).Count) {
        throw 'Suggestion admission requires present or absent mode and a save-free session.'
    }
    $scenarios = @(
        foreach ($launch in $Session.launches) {
            $harness = Get-LcReportValue $launch 'harness'
            if (Get-LcReportValue $harness 'save') { throw 'Suggestion admission refuses save loading.' }
            $product = Get-LcReportValue $launch 'product'
            if ($product) { [string]$product.scenario } else { 'mod-load-smoke' }
        }
    )

    . (Join-Path $RepositoryRoot 'scripts/compatibility/CompatibilityProfile.Common.ps1')
    $selection = @{ ProfileId = $profileId; Scenario = $scenarios; PackagePath = $Admitted.packagePath;
        ReferenceRoot = $ReferenceRoot; RepositoryRoot = $RepositoryRoot }
    Assert-KmgSuggestionProfileSelection @selection
    [void]$selection.Remove('Scenario')
    $selection.KingmakerInstallDir = $Paths.InstallDir
    $resolution = Resolve-KmgCompatibilityProfile @selection
    Assert-KmgSprint32SuggestionReferenceIdentity -Resolution $resolution -RepositoryRoot $RepositoryRoot
    if (-not $resolution.runtimeCapable) { throw 'The exact Suggestion profile is not runtime capable.' }

    $required = @($resolution.runtimeMods | Where-Object {
        $mode -ceq 'present' -or $_.ummId -ceq 'CallOfTheWild'
    })
    $names = @($Session.ownerMods | Sort-Object)
    if (($names -join ',') -cne ((@($required | ForEach-Object destinationName | Sort-Object)) -join ',')) {
        throw 'The selected loader mods differ from the resolved Suggestion profile.'
    }

    $providers = @(
        foreach ($mod in $required) {
            $relativeDll = Join-Path $mod.destinationName ($mod.assembly.assemblyName + '.dll')
            $dll = Join-Path (Join-Path $Paths.Pristine 'Mods') $relativeDll
            $actual = Get-LcSha256 $dll
            if ($actual -cne $mod.assembly.sha256) {
                throw "Suggestion profile DLL differs before lease: $($mod.ummId)."
            }
            [ordered]@{ id = $mod.ummId; version = $mod.version; relativeDll = $relativeDll;
                expectedSha256 = $mod.assembly.sha256; pristineSha256 = $actual }
        }
    )
    return [ordered]@{ profile = $profileId; mode = $mode; scenarios = $scenarios;
        sessionSha256 = (Get-LcSha256 $SessionFile); packageSha256 = $Admitted.packageSha256;
        productSource = $Admitted.producerCommit; providers = $providers;
        verifiedUtc = [DateTime]::UtcNow.ToString('o') }
}
