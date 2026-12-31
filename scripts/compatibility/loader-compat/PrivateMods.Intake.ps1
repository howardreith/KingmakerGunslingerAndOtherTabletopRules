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
function Read-LcLoadedPrivateMods($Identity, $PrivateMods, [string]$ModsRoot, [string[]]$Off = @()) {
    foreach ($provider in $PrivateMods.providers) {
        Read-LcLoadedProvider $Identity ([pscustomobject]@{ id = $provider.id; folder = $provider.destinationName; version = $provider.version
            assemblyFile = $provider.assemblyFile; entryMethod = $provider.entryMethod; sha256 = $provider.expectedSha256
            mvid = $provider.expectedMvid; contentSha256 = $provider.expectedContentSha256 }) $ModsRoot -Off:($Off -ccontains $provider.id)
    }
}

# The installed mods whose verdicts a session reports, read from their staged folders. "Name@Folder" is staged as Folder.
# A mod with recorded distributions must be one of them as a whole; its own settings and the mod manager's cache are local.
function Get-LcStagedProviders([string]$ModsRoot, [string[]]$OwnerMods, $Records) {
    # The helper hands a list over as one object, so it is assigned before it is filtered.
    $installed = Get-LcReportValue $Records 'installed'
    foreach ($entry in $OwnerMods | Where-Object { $_ }) {
        $name, $folder = $entry -split '@', 2
        if ($name -notin @('CallOfTheWild', 'ZFavoredClass', 'CraftMagicItems')) { continue }
        if (-not $folder) { $folder = $name }
        $root = Join-Path $ModsRoot $folder
        $info = (Read-LcJSONDocument (Join-Path $root 'Info.json')).value
        if ((Get-LcReportValue $info 'Id') -cne $name) { throw "The staged folder $folder is not the mod $name." }
        $file = Get-LcReportValue $info 'AssemblyName'
        if (-not $file) { $file = "$name.dll" }
        $rows = Get-LcTreeManifest $root
        $rows = [string[]]@($rows | Where-Object { $_ -notmatch '^(Settings\.xml|[^/|]+\.cache)\|' })
        $provider = [pscustomobject]@{ id = $name; folder = $folder; version = $info.Version; assemblyFile = $file
            entryMethod = $info.EntryMethod; sha256 = (Get-LcSha256 (Join-Path $root $file)); mvid = $null
            contentSha256 = (Get-LcSuggestionContentDigest $rows) }
        $known = @($installed | Where-Object { $_ -and $_.id -ceq $name })
        if ($known.Count) {
            $known = @($known | Where-Object { $_.version -ceq $provider.version -and $_.assemblySha256 -ceq $provider.sha256 -and
                $_.contentSha256 -ceq $provider.contentSha256 -and $_.entryMethod -ceq $provider.entryMethod })
            if ($known.Count -ne 1) { throw "The staged $name is not a recorded distribution (DLL $($provider.sha256), content $($provider.contentSha256))." }
            $provider.mvid = $known[0].assemblyMvid
        }
        $provider
    }
}

# One provider as the process reported it. Two mods can share an assembly name, so everything is read from the mod
# manager's own entry, and a second assembly of that name is refused.
# With -Off the entry must be there, switched off, and without any code of its own in the process.
function Read-LcLoadedProvider($Identity, $Expected, [string]$ModsRoot, [switch]$Off) {
    $entries = Get-LcReportValue $Identity 'modEntries'
    $entries = @($entries | Where-Object { $_.id -eq $Expected.id })
    if ($entries.Count -ne 1 -or $entries[0].id -cne $Expected.id) { throw "Not exactly one mod entry is loaded for $($Expected.id)." }
    $entry = $entries[0]
    $assembly = Get-LcReportValue $entry 'assembly'
    $folder = [IO.Path]::GetFullPath((Join-Path $ModsRoot $Expected.folder)).TrimEnd('\')
    $location = [string](Get-LcReportValue $assembly 'location')
    $file = $(if ($location) { [IO.Path]::GetFileName($location) })
    $path = [string](Get-LcReportValue $entry 'path')
    if ($Off) {
        if ($entry.enabled -or $entry.active -or $entry.loaded -or $entry.errorOnLoading -or $assembly -or
            $entry.version -cne $Expected.version -or -not $path -or [IO.Path]::GetFullPath($path).TrimEnd('\') -ine $folder) {
            throw "$($Expected.id) was not simply switched off when the game started."
        }
        return [ordered]@{ id = $entry.id; version = $entry.version; folder = $Expected.folder; active = $false; switchedOff = $true }
    }
    $checks = [ordered]@{
        'state' = $entry.enabled -and $entry.active -and $entry.loaded -and -not $entry.errorOnLoading
        'version' = $entry.version -ceq $Expected.version
        'folder' = $path -and [IO.Path]::GetFullPath($path).TrimEnd('\') -ieq $folder
        # The mod manager can load its cached copy, "<file>.<number>.cache", from the same folder. The bytes must match.
        'file' = $location -and [IO.Path]::GetDirectoryName($location) -ieq $folder -and
            $file -cmatch ('^' + [regex]::Escape($Expected.assemblyFile) + '(\.[0-9]{1,5}\.cache)?$')
        'bytes' = (Get-LcReportValue $assembly 'sha256') -ceq $Expected.sha256
        'module identity' = -not $Expected.mvid -or (Get-LcReportValue $assembly 'mvid') -ceq $Expected.mvid
        'entry method' = (Get-LcReportValue $entry 'entryMethod') -ceq $Expected.entryMethod -and [bool](Get-LcReportValue $entry 'entryMethodFound')
        'single assembly' = (Get-LcReportValue $entry 'assembliesOfThisName') -eq 1
    }
    $wrong = @($checks.Keys | Where-Object { -not $checks[$_] })
    if ($wrong.Count) { throw "In-process $($Expected.id) differs: $($wrong -join ', ')." }
    [ordered]@{ id = $entry.id; version = $entry.version; folder = $Expected.folder; loadedFile = $file; sha256 = $assembly.sha256
        mvid = $assembly.mvid; entryMethod = $entry.entryMethod; contentSha256 = $Expected.contentSha256; active = $entry.active }
}
