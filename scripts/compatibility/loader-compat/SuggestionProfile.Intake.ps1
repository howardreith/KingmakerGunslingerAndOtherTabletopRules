function Get-LcDocumentDigest([byte[]]$Bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-', '').ToLowerInvariant() }
    finally { $sha.Dispose() }
}

function Read-LcJSONDocument([string]$Path) {
    $bytes = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Path).Path)
    $reader = [IO.StreamReader]::new([IO.MemoryStream]::new($bytes), [Text.UTF8Encoding]::new($false, $true), $true)
    try { $text = $reader.ReadToEnd() }
    finally { $reader.Dispose() }
    return [ordered]@{ value = ($text | ConvertFrom-Json); sha256 = (Get-LcDocumentDigest $bytes)
        recipeSha256 = (Get-LcDocumentDigest ([Text.Encoding]::UTF8.GetBytes($text.Replace("`r`n", "`n")))) }
}

function Assert-LcSuggestionRecipe($Document) {
    $mode = [string](Get-LcReportValue $Document.value 'suggestionMode')
    $expected = switch -CaseSensitive ($mode) {
        'absent' { '548861952c0b0694294b2cc517f301d8c93153c1d273fc7f22f2c44fba2d5d7a' }
        'present' { '24ac8097e9abc8e06a251fadf44c2fafb0f652fa1d9716d39e117f15c02330d2' }
    }
    if (-not $expected -or $Document.recipeSha256 -cne $expected) {
        throw 'Suggestion admission requires one of the two repository-owned save-free session recipes.'
    }
    return $mode
}

function Select-LcSuggestionRoute($Document, [string]$ReferenceRoot, [string]$ProducerRoot) {
    $session = $Document.value
    $profile = [string](Get-LcReportValue $session 'compatibilityProfile')
    $launches = Get-LcReportValue $session 'launches'
    $dedicatedProbe = @(
        foreach ($launch in $launches) {
            foreach ($step in (Get-LcReportValue (Get-LcReportValue $launch 'harness') 'steps')) {
                if ((Get-LcReportValue $step 'op') -ceq 'kmgSuggestionEffects') { $step }
            }
        }
    )
    if (-not $profile -and -not $ReferenceRoot -and -not $ProducerRoot -and
        (Get-LcReportValue $session 'name') -cnotlike 'tabletop-s3-suggestion-*' -and -not $dedicatedProbe.Count) {
        return $false
    }
    if ($profile -cne 'gunslinger-cowwithhat-suggestion' -or -not $ReferenceRoot) {
        throw 'The RISK-07 Suggestion operation requires its declared profile and isolated reference root before admission.'
    }
    [void](Assert-LcSuggestionRecipe $Document)
    return $true
}

function Assert-LcSuggestionHarnessFiles([string]$Directory, $Receipt) {
    $info = Read-LcJSONDocument (Join-Path $Directory 'Info.json')
    if ($info.sha256 -cne $Receipt.manifestSha256 -or
        (Get-LcReportValue $info.value 'Id') -cne 'KmgLoaderCompatHarness' -or
        (Get-LcReportValue $info.value 'AssemblyName') -cne 'KmgLoaderCompatHarness.dll' -or
        (Get-LcReportValue $info.value 'EntryMethod') -cne 'KmgLoaderCompatHarness.HarnessMain.Load') {
        throw 'Suggestion harness manifest differs from its admitted isolation assembly or entry point.'
    }
    if ((Get-LcSha256 (Join-Path $Directory 'KmgLoaderCompatHarness.dll')) -cne $Receipt.dllSha256) {
        throw 'Suggestion harness DLL differs from the selected build receipt.'
    }
    return [ordered]@{ dllSha256 = $Receipt.dllSha256; manifestSha256 = $info.sha256 }
}

function Read-LcSuggestionHarnessBuild([string]$HarnessDirectory, [string]$RepositoryRoot) {
    $document = Read-LcJSONDocument (Join-Path $HarnessDirectory 'suggestion-harness-receipt.json')
    $receipt = $document.value
    if ($receipt.schemaVersion -ne 1 -or $receipt.source -cnotmatch '^[0-9a-f]{40}$' -or
        $receipt.sourceTree -cnotmatch '^[0-9a-f]{40}$' -or
        $receipt.dllSha256 -cnotmatch '^[0-9a-f]{64}$' -or $receipt.manifestSha256 -cnotmatch '^[0-9a-f]{64}$') {
        throw 'Malformed Suggestion harness build receipt.'
    }
    # The selected save-isolation build is pinned independently of the local build receipt.
    # This hash is from the native UMM 0.31.1 pair and was reproduced from pinned references.
    if ($receipt.dllSha256 -cne 'f1e6bad3115f22ea25ae56226d2eff00d7deaa9cbd75f213d75ba0765ffadcaf') {
        throw 'The Suggestion harness receipt does not identify the qualified native isolation DLL.'
    }
    $sourceTree = git -C $RepositoryRoot rev-parse "$($receipt.source):tools/LoaderCompatHarness"
    if ($LASTEXITCODE -ne 0 -or $sourceTree -cne $receipt.sourceTree -or
        (git -C $RepositoryRoot rev-parse 'HEAD:tools/LoaderCompatHarness') -cne $sourceTree) {
        throw 'The selected Suggestion harness was built from a different source tree.'
    }
    $repositoryManifest = Join-Path $RepositoryRoot 'tools\LoaderCompatHarness\Info.json'
    $dirty = @(git -C $RepositoryRoot status --porcelain --untracked-files=all -- tools/LoaderCompatHarness)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count -or (Get-LcSha256 $repositoryManifest) -cne $receipt.manifestSha256) {
        throw 'The Suggestion harness build must match the repository-owned source and manifest.'
    }
    [void](Assert-LcSuggestionHarnessFiles $HarnessDirectory $receipt)
    return [ordered]@{source=$receipt.source; sourceTree=$sourceTree; receiptSha256=$document.sha256;
        dllSha256=$receipt.dllSha256; manifestSha256=$receipt.manifestSha256}
}

function Assert-LcSuggestionPackage($Admitted) {
    if ($Admitted.admissionMode -cne 'development' -or
        $Admitted.producerCommit -cne '5adab6011f3f185ce0435d094d7fb70a2a0bac8c') {
        throw 'The selected Suggestion recipes require the strictly admitted Sprint 3 launch product source.'
    }
    if ((Get-LcSha256 $Admitted.privateCopy) -cne $Admitted.packageSha256) {
        throw 'The private Suggestion package differs from the admitted digest.'
    }
    return [string]$Admitted.privateCopy
}

function Assert-LcSuggestionProviderArtifact([string]$ModsRoot, $Provider) {
    $root = Join-Path $ModsRoot $Provider.destinationName
    $manifest = Read-LcJSONDocument (Join-Path $root 'Info.json')
    $info = $manifest.value
    if ($manifest.sha256 -cne $Provider.referenceManifestSha256 -or
        (Get-LcReportValue $info 'Id') -cne $Provider.id -or
        (Get-LcReportValue $info 'Version') -cne $Provider.version -or
        (Get-LcReportValue $info 'AssemblyName') -cne $Provider.assemblyFile -or
        (Get-LcReportValue $info 'EntryMethod') -cne $Provider.entryMethod) {
        throw "Suggestion provider manifest (version or assembly selection) differs: $($Provider.id)."
    }
    $actual = Get-LcSha256 (Join-Path $root $Provider.assemblyFile)
    if ($actual -cne $Provider.expectedSha256) {
        throw "Suggestion provider DLL selected by its manifest differs: $($Provider.id)."
    }
    $content = Get-LcSuggestionContentDigest (Get-LcTreeManifest $root)
    if ($content -cne $Provider.expectedContentSha256) {
        throw "Suggestion provider directory content differs from the resolved profile: $($Provider.id)."
    }
    return [ordered]@{ manifestSha256 = $manifest.sha256; version = $info.Version;
        assemblyFile = $info.AssemblyName; entryMethod = $info.EntryMethod; sha256 = $actual;
        contentSha256 = $content }
}

function Get-LcSuggestionContentDigest([string[]]$FileRows) {
    [Array]::Sort($FileRows, [StringComparer]::Ordinal)
    return Get-LcDocumentDigest ([Text.Encoding]::UTF8.GetBytes($FileRows -join "`n"))
}

function Get-LcSuggestionProviderManifestPin([string]$Id) {
    switch -CaseSensitive ($Id) {
        'CallOfTheWild' { return '32c0bc48c26eb22787e99fb1eb86d074df2cd7dcfe4804ce8eb381a3a589d44d' }
        'CowWithHatsCustomSpellsMod' { return '5a272217ff1a89f7c87f46b9a90f7c59c4c90ae37b7819dc456e055e0e838e7c' }
        default { throw "No independent Suggestion manifest identity is recorded for $Id." }
    }
}

function Verify-LcSuggestionModSet([string]$ModsRoot, $Intake) {
    $Intake.stagedHarness = Assert-LcSuggestionHarnessFiles (Join-Path $ModsRoot 'KmgLoaderCompatHarness') $Intake.harness
    foreach ($provider in $Intake.providers) {
        $provider.staged = Assert-LcSuggestionProviderArtifact $ModsRoot $provider
    }
}

function Read-LcSuggestionLoadedProviders($Identity, $Intake, [string]$ModsRoot) {
    $entries = Get-LcReportValue $Identity 'modEntries'
    if ($Intake.mode -ceq 'absent' -and
        @($entries | Where-Object id -eq 'CowWithHatsCustomSpellsMod').Count -ne 0) {
        throw 'The absent Suggestion control loaded the provider.'
    }
    foreach ($provider in $Intake.providers) {
        $matchingEntries = @($entries | Where-Object id -eq $provider.id)
        if ($matchingEntries.Count -ne 1 -or $matchingEntries[0].id -cne $provider.id) {
            throw "In-process Suggestion provider identity differs: $($provider.id)."
        }
        $entry = $matchingEntries[0]
        $folder = [IO.Path]::GetFullPath((Join-Path $ModsRoot $provider.destinationName))
        $location = [string](Get-LcReportValue (Get-LcReportValue $entry 'assembly') 'location')
        $loadedFile = [IO.Path]::GetFileName($location)
        # UMM 0.31.1 appends ".{UInt16}.cache" to the selected manifest assembly
        # when taking the normal first-load cache path. The bytes must still match.
        $expectedCachePattern = '^' + [regex]::Escape($provider.assemblyFile) + '\.([0-9]{1,5})\.cache$'
        $cacheId = [uint16]0
        $namedCache = $loadedFile -cmatch $expectedCachePattern -and [uint16]::TryParse($Matches[1], [ref]$cacheId)
        if ($entry.version -cne $provider.version -or -not $entry.active -or -not $entry.loaded -or
            $entry.errorOnLoading -or $entry.assembly.sha256 -cne $provider.expectedSha256 -or
            [IO.Path]::GetDirectoryName($location) -ine $folder -or
            ($loadedFile -cne $provider.assemblyFile -and -not $namedCache)) {
            throw "In-process Suggestion provider metadata, location or bytes differ: $($provider.id)."
        }
        [ordered]@{id=$provider.id; version=$entry.version; assemblyFile=$provider.assemblyFile;
            loadedFile=$loadedFile; sha256=$entry.assembly.sha256; mvid=$entry.assembly.mvid; active=$entry.active}
    }
}

function Test-LcSuggestionEffectAttribution($Result, [string]$Name) {
    if (-not (Test-LcRequiredHarnessObservation $Result $Name)) { return $false }
    $observation = Get-LcReportValue $Result $Name
    $calls = Get-LcReportValue $observation 'fxCalls'
    if (@($calls).Count -ne 2 -or @($calls | Where-Object {
            (Get-LcReportValue $_ 'viewMatches') -ne $true -or
            (Get-LcReportValue $_ 'prefabMatches') -ne $true -or
            (Get-LcReportValue $_ 'attributionMatches') -ne $true -or
            -not (Get-LcReportValue $_ 'target') -or $_.target -cne (Get-LcReportValue $_ 'nativeRecipient')
        }).Count) { return $false }
    return ($calls[0].phase -ceq 'start' -and $calls[1].phase -ceq 'remove' -and
        $calls[0].caster -and $calls[0].caster -ceq $calls[1].caster -and
        $null -ne $calls[0].instance -and $calls[0].instance -eq $calls[1].instance -and
        $calls[0].target -ceq $calls[1].target)
}

function Resolve-LcSuggestionIntake($Document, $Paths, $Admitted,
    [string]$ReferenceRoot, [string]$RepositoryRoot) {
    $Session = $Document.value
    $profileId = [string](Get-LcReportValue $Session 'compatibilityProfile')
    if (-not $profileId -and -not $ReferenceRoot) { return $null }
    if ($profileId -cne 'gunslinger-cowwithhat-suggestion') {
        throw 'The loader session accepts a reference root only for the declared Suggestion profile.'
    }

    $mode = Assert-LcSuggestionRecipe $Document
    $package = Assert-LcSuggestionPackage $Admitted
    $scenarios = @(
        foreach ($launch in $Session.launches) {
            $harness = Get-LcReportValue $launch 'harness'
            if (Get-LcReportValue $harness 'save') { throw 'Suggestion admission refuses save loading.' }
            $product = Get-LcReportValue $launch 'product'
            if ($product) { [string]$product.scenario } else { 'mod-load-smoke' }
        }
    )

    . (Join-Path $RepositoryRoot 'scripts/compatibility/CompatibilityProfile.Common.ps1')
    $selection = @{ ProfileId = $profileId; Scenario = $scenarios; PackagePath = $package;
        ReferenceRoot = $ReferenceRoot; RepositoryRoot = $RepositoryRoot }
    Assert-KmgSuggestionProfileSelection @selection
    [void]$selection.Remove('Scenario')
    $selection.KingmakerInstallDir = $Paths.InstallDir
    $resolution = Resolve-KmgCompatibilityProfile @selection
    Assert-KmgSprint32SuggestionReferenceIdentity -Resolution $resolution -RepositoryRoot $RepositoryRoot
    if (-not $resolution.runtimeCapable) { throw 'The exact Suggestion profile is not runtime capable.' }
    if ($resolution.gunslinger.packageSha256 -cne $Admitted.packageSha256) {
        throw 'The resolved profile does not match the strictly admitted private package.'
    }
    foreach ($mod in $resolution.runtimeMods) {
        if ((Get-LcSha256 (Join-Path $mod.sourceDirectory 'Info.json')) -cne
            (Get-LcSuggestionProviderManifestPin $mod.ummId)) {
            throw "Suggestion reference manifest differs from independently pinned release metadata: $($mod.ummId)."
        }
    }

    $required = @($resolution.runtimeMods | Where-Object {
        $mode -ceq 'present' -or $_.ummId -ceq 'CallOfTheWild'
    })
    $names = @($Session.ownerMods | Sort-Object)
    if (($names -join ',') -cne ((@($required | ForEach-Object destinationName | Sort-Object)) -join ',')) {
        throw 'The selected loader mods differ from the resolved Suggestion profile.'
    }

    $providers = @(
        foreach ($mod in $required) {
            # Model the resolver's captured files exactly: ordinal relative path and SHA-256.
            # The prepared/placed checker uses the same format from disk.
            $content = Get-LcSuggestionContentDigest @($mod.sourceManifest | Where-Object kind -ceq 'file' |
                ForEach-Object { $_.path.Replace('\', '/') + '|' + $_.sha256 })
            $record = [ordered]@{ id = $mod.ummId; version = $mod.version; destinationName = $mod.destinationName;
                assemblyFile = $mod.assembly.fileName; entryMethod = $mod.entryMethod; expectedSha256 = $mod.assembly.sha256;
                referenceManifestSha256 = (Get-LcSuggestionProviderManifestPin $mod.ummId);
                expectedContentSha256 = $content }
            $record.pristine = Assert-LcSuggestionProviderArtifact (Join-Path $Paths.Pristine 'Mods') $record
            $record
        }
    )
    return [ordered]@{ profile = $profileId; mode = $mode; scenarios = $scenarios;
        sessionSha256 = $Document.sha256; recipeSha256 = $Document.recipeSha256;
        packageSha256 = $Admitted.packageSha256; resolvedPackageSha256 = $resolution.gunslinger.packageSha256;
        productSource = $Admitted.producerCommit; providers = $providers;
        verifiedUtc = [DateTime]::UtcNow.ToString('o') }
}
