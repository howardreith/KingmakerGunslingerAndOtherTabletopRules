# Stolen Lands Fixes (Nexus mod 512, UMM id StolenLandsFixes) for the disposable copy only. It is not in the owner's Mods
# folder, and this repository ships none of its files: stolen-lands-fixes.json records the identity of each distribution
# used, and the files stay in a private folder given with -StolenLandsRoot.
#
# A session asks for it with
#   "stolenLands": { "distribution": "<recorded name>", "folder": "<staged folder>", "settings": { "<option>": true|false } }
# The folder name only decides the load order. Settings become the mod's own Settings.xml; without them it starts at its defaults.

function Resolve-LcStolenLands($Paths, $Session, [string]$Root, $Records) {
    $wanted = Get-LcReportValue $Session 'stolenLands'
    if (-not $wanted) {
        if ($Root) { throw '-StolenLandsRoot was given, but the session does not use Stolen Lands Fixes.' }
        return $null
    }
    if (-not $Root) { throw 'The session needs -StolenLandsRoot.' }
    $full = (Resolve-Path -LiteralPath $Root).Path.TrimEnd('\')
    foreach ($outside in @($Paths.InstallDir, (Split-Path -Parent $Paths.ModsDir))) {
        if ("$full\".StartsWith([IO.Path]::GetFullPath($outside).TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'The Stolen Lands Fixes files must be outside the game folders.'
        }
    }
    $record = @($Records.distributions | Where-Object { $_.name -ceq $wanted.distribution })
    if ($record.Count -ne 1) { throw "No recorded Stolen Lands Fixes distribution: $($wanted.distribution)" }
    $folder = [string](Get-LcReportValue $wanted 'folder')
    if (-not $folder) { $folder = 'StolenLandsFixes' }
    if ($folder -cnotmatch '^[A-Za-z][A-Za-z0-9_-]*$' -or $folder -in @('KingmakerGunslinger', 'KmgLoaderCompatHarness', (Get-LcReportValue $Session 'productFolder')) -or
        @($Session.ownerMods | Where-Object { $_ } | ForEach-Object { ($_ -split '@', 2)[-1] }) -contains $folder) {
        throw "Invalid staging folder for Stolen Lands Fixes: $folder"
    }
    $settings = [ordered]@{}
    $asked = Get-LcReportValue $wanted 'settings'
    if ($asked) {
        foreach ($p in $asked.PSObject.Properties) {
            if ($p.Value -isnot [bool] -or @($record[0].options) -cnotcontains $p.Name) { throw "Not a Stolen Lands Fixes option: $($p.Name)" }
            $settings[$p.Name] = $p.Value
        }
    }
    $intake = [pscustomobject]@{ record = $record[0]; folder = $folder; settings = $settings; source = (Join-Path $full 'StolenLandsFixes') }
    Assert-LcStolenLandsFiles $intake.source $intake.record $null
    return $intake
}

function Get-LcStolenLandsSettingsText($Settings) {
    "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<Settings>`n" +
        (@($Settings.Keys | ForEach-Object { "  <$_>$(([string]$Settings[$_]).ToLowerInvariant())</$_>`n" }) -join '') + "</Settings>`n"
}

# The folder holds exactly the recorded files, and the asked-for Settings.xml if there is one.
function Assert-LcStolenLandsFiles([string]$Folder, $Record, $Settings) {
    $expected = @($Record.files.PSObject.Properties | ForEach-Object { "$($_.Name)|$($_.Value)" })
    if ($Settings -and $Settings.Count) {
        $bytes = (New-Object Text.UTF8Encoding($false)).GetBytes((Get-LcStolenLandsSettingsText $Settings))
        $expected += "Settings.xml|$(Get-LcDocumentDigest $bytes)"
    }
    [string[]]$actual = Get-LcTreeManifest $Folder
    $different = @(Compare-Object $expected $actual -CaseSensitive | ForEach-Object { ($_.InputObject -split '\|')[0] } | Select-Object -Unique)
    if ($different.Count) { throw "The Stolen Lands Fixes files are not the recorded distribution: $($different -join ', ')" }
}

# Puts the recorded files and the settings into the prepared Mods folder.
function Add-LcStolenLands([string]$ModsRoot, $Intake) {
    $target = Join-Path $ModsRoot $Intake.folder
    if (Test-Path -LiteralPath $target) { throw "The staging folder for Stolen Lands Fixes is taken: $($Intake.folder)" }
    Copy-Item -LiteralPath $Intake.source -Destination $target -Recurse
    if ($Intake.settings.Count) {
        [IO.File]::WriteAllText((Join-Path $target 'Settings.xml'), (Get-LcStolenLandsSettingsText $Intake.settings), (New-Object Text.UTF8Encoding($false)))
    }
}

# What the running game loaded: one entry, from the staged folder, with the recorded file. Switched off, it must have
# brought no code. The mod manager can load its own cached copy of the same bytes.
function Read-LcLoadedStolenLands($Identity, $Intake, [string]$ModsRoot, [bool]$Off) {
    $entries = @($Identity.modEntries | Where-Object { $_.id -ceq 'StolenLandsFixes' })
    if ($entries.Count -ne 1) { throw 'Not exactly one Stolen Lands Fixes entry is loaded.' }
    $entry = $entries[0]
    $assembly = Get-LcReportValue $entry 'assembly'
    $folder = [IO.Path]::GetFullPath((Join-Path $ModsRoot $Intake.folder)).TrimEnd('\')
    if ([IO.Path]::GetFullPath([string]$entry.path).TrimEnd('\') -ine $folder -or $entry.version -cne $Intake.record.version) { throw 'Stolen Lands Fixes was not loaded from its staged folder.' }
    if ($Off) {
        if ($entry.enabled -or $entry.active -or $entry.loaded -or $assembly) { throw 'Stolen Lands Fixes was not simply switched off when the game started.' }
    }
    elseif (-not $entry.active -or -not $entry.loaded -or $entry.errorOnLoading -or -not $assembly -or
        [IO.Path]::GetDirectoryName([string]$assembly.location) -ine $folder -or $assembly.sha256 -cne $Intake.record.files.'StolenLandsFixes.dll') {
        throw 'In-process Stolen Lands Fixes is not the recorded file, active.'
    }
    [ordered]@{ distribution = $Intake.record.name; origin = $Intake.record.origin; version = $entry.version; folder = $Intake.folder; switchedOff = $Off
        sha256 = $(if ($assembly) { $assembly.sha256 }); mvid = $(if ($assembly) { $assembly.mvid }); settings = $Intake.settings }
}

# Which mods a session may switch off. Without this mod only the plain Stolen Lands Fixes control is allowed: nothing else
# staged, no guarded request of this mod, and only saves that Assert-LcSaveWithoutProduct accepts.
function Assert-LcModsOff($Session, [string[]]$Ids, $StolenLands) {
    if (-not $Ids.Count) { return }
    foreach ($id in $Ids) { if ($id -cnotin @('StolenLandsFixes', 'KingmakerGunslinger')) { throw "Only these can be switched off: StolenLandsFixes, KingmakerGunslinger. Not $id." } }
    if (@($Ids | Select-Object -Unique).Count -ne $Ids.Count) { throw 'A mod is switched off twice.' }
    if (-not $StolenLands) { throw 'Mods can be switched off only in a session with Stolen Lands Fixes.' }
    if ($Ids -cnotcontains 'KingmakerGunslinger') { return }
    if ($Ids.Count -ne 1 -or @($Session.ownerMods | Where-Object { $_ }).Count -or (Get-LcReportValue $Session 'productFolder')) {
        throw 'This mod can be switched off only when Stolen Lands Fixes is the only other mod, and active.'
    }
    if (@($Session.launches | Where-Object { Get-LcReportValue $_ 'product' }).Count) { throw 'A session without this mod cannot run its scenarios.' }
}

# A save may be loaded without this mod only if nothing in it came from this mod: no identifier of its manifest and none of
# its names. Anything that cannot be read is refused.
function Assert-LcSaveWithoutProduct([string]$Path, [string]$Manifest) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $own = New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($match in [regex]::Matches([IO.File]::ReadAllText($Manifest), '(?<![0-9a-fA-F])[0-9a-fA-F]{32}(?![0-9a-fA-F])')) { [void]$own.Add($match.Value) }
    if (-not $own.Count) { throw 'The blueprint manifest of this mod names nothing.' }
    $name = Split-Path -Leaf $Path
    try { $archive = [IO.Compression.ZipFile]::OpenRead($Path) } catch { throw "The save cannot be read: $name" }
    try {
        $state = @($archive.Entries | Where-Object { $_.Name -like '*.json' })
        if (@($state | Where-Object { $_.Name -ceq 'player.json' }).Count -ne 1 -or @($state | Where-Object { $_.Name -ceq 'party.json' }).Count -ne 1) { throw "The save is incomplete: $name" }
        foreach ($entry in $state) {
            $reader = New-Object IO.StreamReader($entry.Open(), [Text.Encoding]::UTF8)
            try { $text = $reader.ReadToEnd() } finally { $reader.Dispose() }
            foreach ($match in [regex]::Matches($text, '(?<![0-9a-fA-F])[0-9a-fA-F]{32}(?![0-9a-fA-F])')) {
                if ($own.Contains($match.Value)) { throw "The save needs this mod and cannot be loaded without it: $name, $($entry.Name), $($match.Value)" }
            }
            if ($entry.Name -cne 'header.json' -and $text -cmatch 'KingmakerGunslinger\.|KMG_|KMG\.') { throw "The save names this mod and cannot be loaded without it: $name, $($entry.Name)" }
        }
    }
    finally { $archive.Dispose() }
}

# The save that an earlier launch of this session wrote. Only a launch that passed can hand one on.
function Resolve-LcWrittenSave([string]$SaveDir, [string]$Tag, $Writers) {
    $written = Get-ChildItem -LiteralPath $SaveDir -Filter "*_$Tag.zks" | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if (-not $written) { throw "no written save $Tag" }
    if (-not $Writers.Contains($written.Name)) { throw "the save $($written.Name) was not written by a launch of this session" }
    $writer = $Writers[$written.Name]
    if ($writer.verdict -cne 'PASS') { throw "the launch that wrote $($written.Name) did not pass: $($writer.label) $($writer.verdict)" }
    return $written.Name
}

# What the running game must have loaded before it may touch a save; the harness compares it at the main menu.
function Get-LcExpectedIdentity([string]$Umm, [string]$Harmony2, [string]$Harmony12, [string]$Product, $StolenLands, [string[]]$Off) {
    $mods = [ordered]@{ KingmakerGunslinger = $(if ($Off -ccontains 'KingmakerGunslinger') { 'off' } else { $Product }) }
    $mods.StolenLandsFixes = $(if (-not $StolenLands) { 'absent' } elseif ($Off -ccontains 'StolenLandsFixes') { 'off' } else { $StolenLands.record.files.'StolenLandsFixes.dll' })
    [ordered]@{ unityModManager = $Umm; harmony2 = $Harmony2; harmony12 = $Harmony12; mods = $mods }
}

# The mod manager's own list of switched-off mods, in the copy's fresh loader folder. Everything else starts switched on.
function Set-LcModsOff($Paths, [string[]]$Ids) {
    $params = Join-Path $Paths.UmmDir 'Params.xml'
    $text = "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<Param>`n  <ModParams>`n" + (@($Ids | ForEach-Object { "    <Mod Id=`"$_`" Enabled=`"false`" />`n" }) -join '') + "  </ModParams>`n</Param>`n"
    [IO.File]::WriteAllText($params, $text, (New-Object Text.UTF8Encoding($false)))
}
