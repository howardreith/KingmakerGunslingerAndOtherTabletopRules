# Complete distributions of mods that are not in the owner's Mods folder, for the disposable copy only.
# private-mods.json holds the recorded identity of each; the files themselves stay in a private folder.

# The session's "privateMods" and their folders below $Root (<root>/<folder>). Every file must be the recorded one.
# Returns $null for a session without private mods.
function Resolve-LcPrivateMods($Paths, $Session, [string]$Root, $Records) {
    # The helper hands a list over as one object, so it is assigned before it is filtered.
    $declared = Get-LcReportValue $Session 'privateMods'
    [string[]]$names = @($declared | Where-Object { $_ })
    if (-not $names.Count) {
        if ($Root) { throw '-PrivateModRoot was given, but the session names no private mod.' }
        return $null
    }
    if (-not $Root) { throw "The session needs -PrivateModRoot for: $($names -join ', ')." }
    $full = (Resolve-Path -LiteralPath $Root).Path.TrimEnd('\')
    foreach ($outside in @($Paths.InstallDir, (Split-Path -Parent $Paths.ModsDir))) {
        if ("$full\".StartsWith([IO.Path]::GetFullPath($outside).TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Private mods must be outside the game folders.'
        }
    }
    $owners = @($Session.ownerMods | Where-Object { $_ } | ForEach-Object { ($_ -split '@', 2)[0] })
    $sources = @{}
    $providers = @(foreach ($name in $names) {
        $record = @($Records.mods | Where-Object { $_.id -ceq $name })
        if ($record.Count -ne 1) { throw "No recorded identity for the private mod: $name" }
        $record = $record[0]
        if ($sources.ContainsKey($name)) { throw "The session names a private mod twice: $name" }
        foreach ($other in @($record.replaces) + $name) {
            if ($owners -contains $other) { throw "$name must not be staged together with the installed mod $other." }
        }
        $provider = [ordered]@{ id = $record.id; version = $record.version; destinationName = $record.id
            assemblyFile = $record.assemblyFile; entryMethod = $record.entryMethod; expectedSha256 = $record.assemblySha256
            expectedMvid = $record.assemblyMvid; referenceManifestSha256 = $record.manifestSha256
            expectedContentSha256 = $record.contentSha256; archiveSha256 = $record.archiveSha256 }
        [void](Assert-LcSuggestionProviderArtifact $full $provider)
        $sources[$name] = Join-Path $full $name
        $provider
    })
    return [pscustomobject]@{ mode = 'present'; providers = $providers; sources = $sources }
}

# The same check on the prepared tree, so nothing can change between the check and the copy.
function Assert-LcPrivateMods([string]$ModsRoot, $PrivateMods) {
    foreach ($provider in $PrivateMods.providers) { [void](Assert-LcSuggestionProviderArtifact $ModsRoot $provider) }
}

# What the running game loaded: one active entry, from the staged folder, with the recorded file and module identity.
function Read-LcLoadedPrivateMods($Identity, $PrivateMods, [string]$ModsRoot) {
    foreach ($loaded in @(Read-LcSuggestionLoadedProviders $Identity $PrivateMods $ModsRoot)) {
        $expected = @($PrivateMods.providers | Where-Object { $_.id -ceq $loaded.id })[0]
        if ($loaded.mvid -cne $expected.expectedMvid) { throw "In-process module identity differs: $($loaded.id)." }
        $loaded.entryMethod = $expected.entryMethod
        $loaded
    }
}
