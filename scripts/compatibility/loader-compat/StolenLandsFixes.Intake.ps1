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

# The mod manager's own list of switched-off mods, in the copy's fresh loader folder. Everything else starts switched on.
function Set-LcModsOff($Paths, [string[]]$Ids) {
    foreach ($id in $Ids) { if ($id -cnotin @('StolenLandsFixes', 'KingmakerGunslinger')) { throw "Only these can be switched off: StolenLandsFixes, KingmakerGunslinger. Not $id." } }
    $params = Join-Path $Paths.UmmDir 'Params.xml'
    $text = "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<Param>`n  <ModParams>`n" + (@($Ids | ForEach-Object { "    <Mod Id=`"$_`" Enabled=`"false`" />`n" }) -join '') + "  </ModParams>`n</Param>`n"
    [IO.File]::WriteAllText($params, $text, (New-Object Text.UTF8Encoding($false)))
}
