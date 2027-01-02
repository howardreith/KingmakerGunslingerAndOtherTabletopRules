Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Loader-compatibility sessions in a disposable full game copy. Adapted from the
# Kingmaker Cutscene Skip lab runtime harness (scripts/runtime, PR #2). The
# owner's installation, saves and game settings are only hashed and restored;
# every loader and mod change happens inside the copy.

$script:LcLabRoot = 'C:\Dev\KingmakerGunslingerLab'
$script:LcCopiesRoot = Join-Path $script:LcLabRoot 'game-copies'
$script:LcEvidenceRoot = Join-Path $script:LcLabRoot 'runtime-evidence\loader-compat'
$script:LcLock = Join-Path $script:LcCopiesRoot 'loader-compat.lock'
$script:LcJournal = Join-Path $script:LcCopiesRoot 'loader-compat.journal.json'
$script:LcComponentCache = Join-Path $script:LcLabRoot 'private\umm-distributions\cache'
$script:LcOwnerInstall = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker'
$script:LcOwnerData = Join-Path $env:USERPROFILE 'AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker'
$script:LcRegistryKey = 'HKCU\Software\Owlcat Games\Pathfinder Kingmaker'
# Locks of sibling labs on this machine; a session never starts while one exists.
$script:LcForeignLocks = @(
    'C:\Dev\KingmakerGunslingerLab\compatibility-state\compatibility.lock',
    'C:\Dev\KingmakerSkipCinematicLab\runtime-state\runtime.lock',
    'C:\Dev\KingmakerBuffPlannerLab\runtime-state\deployment.lock',
    'C:\Dev\KingmakerBuffPlannerLab\runtime-fixture-state\fixture.lock',
    'C:\Dev\KingmakerMemoryLeakResearchLab\runtime-state\kmld-runtime.lock',
    'C:\Dev\KingmakerMountedCombatLab\runtime-state\active-transaction.lock')

# The lab's shared runtime ownership: the same compatibility.lock and runtime-lease
# journal format that profile staging, deployment, the generic runtime launcher and
# the settings transactions use (scripts/RuntimeCoordination.Common.ps1).
. (Join-Path $PSScriptRoot '..\..\RuntimeCoordination.Common.ps1')
$script:LcStateRoot = 'C:\Dev\KingmakerGunslingerLab\compatibility-state'
# Every Kingmaker process on the host. A script variable so the offline safety
# checks can substitute a disposable peer without starting a game.
$script:LcGameProcessQuery = { @(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue) }
function Get-LcGameProcesses { return , @(& $script:LcGameProcessQuery) }

function Get-LcSha256([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }

# Takes the shared compatibility lock under a fresh lease of the shared runtime
# coordination (used by the offline checks as a competing acquirer).
function Enter-LcRuntimeOwnership([string]$SessionId) {
    return Enter-KmgRuntimeLease -ParentLease $null -Purpose ('loader-compat ' + $SessionId) -StateRoot $script:LcStateRoot
}

function Write-LcJson([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, ($Value | ConvertTo-Json -Depth 12), (New-Object Text.UTF8Encoding($false)))
}

# Refuses anything but a copy under the lab's game-copies root, so a mistyped
# path can never touch the loader of a real installation.
function Assert-LcGameCopy([string]$CopyRoot, [string]$OwnerInstall = $script:LcOwnerInstall) {
    $full = [IO.Path]::GetFullPath($CopyRoot).TrimEnd('\')
    $owner = [IO.Path]::GetFullPath($OwnerInstall).TrimEnd('\')
    $allowed = $script:LcCopiesRoot.TrimEnd('\') + '\'
    if ($full -ieq $owner -or $full.StartsWith($owner + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to use the owner's installation as a game copy: $full"
    }
    if (-not $full.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw "A game copy must live under $allowed (got $full)." }
    if (-not (Test-Path -LiteralPath (Join-Path $full 'Kingmaker.exe') -PathType Leaf)) { throw "Game copy lacks Kingmaker.exe: $full" }
    return $full
}

function Get-LcCopyPaths([string]$CopyRoot) {
    $managed = Join-Path $CopyRoot 'Kingmaker_Data\Managed'
    return [pscustomobject]@{
        InstallDir = $CopyRoot; ManagedDir = $managed; UmmDir = Join-Path $managed 'UnityModManager'
        ModsDir = Join-Path $CopyRoot 'Mods'; Pristine = Join-Path $CopyRoot '.lab-pristine'
    }
}

# ---- Steam Cloud evidence -------------------------------------------------
# A session launches the game copy under Kingmaker's Steam App ID, so Steam Cloud must be off for that app. The proof
# has three parts, and all three must agree; anything missing, ambiguous or contradictory refuses:
#   1. exactly one Steam account is identified (the logged-in one, or the only one this Steam installation knows);
#   2. that account's stored setting for the app reads cloudenabled "0" (sharedconfig.vdf), or, only where the app has
#      no setting of its own, the account-wide Steam Cloud switch reads "0", which turns it off for every app;
#   3. Steam's own cloud log: the most recent launch or exit sync entry for the app (in the current log, else the
#      previous one) says "Sync Disabled", and no later entry for the app reports a transfer or a conflict.
# The former check looked for "Sync Disabled" among the app's last six log entries: unrelated entries (a Steam
# restart writes eight) pushed a valid entry out of that window, and an older entry inside it could outvote a later
# contrary one. The evidence used is kept ($script:LcSteamCloudEvidence) and written beside the session summary.
$script:LcSteamAppId = '640820'
$script:LcSteamCloudEvidence = $null

# Valve KeyValues text into nested hashtables (keys lower-cased). Throws on unbalanced input.
function ConvertFrom-LcVdf([string]$Text) {
    $root = @{}; $stack = New-Object Collections.Stack; $current = $root; $key = $null
    foreach ($token in [regex]::Matches($Text, '"((?:\\.|[^"\\])*)"|[{}]')) {
        $value = $token.Value
        if ($value -ceq '{') {
            if ($null -eq $key) { throw 'Malformed Steam configuration text: a block without a name.' }
            $child = @{}; $current[$key.ToLowerInvariant()] = $child; $stack.Push($current); $current = $child; $key = $null
        }
        elseif ($value -ceq '}') {
            if ($stack.Count -eq 0 -or $null -ne $key) { throw 'Malformed Steam configuration text: an unbalanced block.' }
            $current = $stack.Pop()
        }
        elseif ($null -eq $key) { $key = $token.Groups[1].Value }
        else { $current[$key.ToLowerInvariant()] = $token.Groups[1].Value; $key = $null }
    }
    if ($stack.Count -ne 0 -or $null -ne $key) { throw 'Malformed Steam configuration text: it ends inside a block.' }
    return $root
}

function Get-LcVdfValue($Node, [string[]]$Path) {
    foreach ($name in $Path) {
        if ($Node -isnot [hashtable] -or -not $Node.ContainsKey($name.ToLowerInvariant())) { return $null }
        $Node = $Node[$name.ToLowerInvariant()]
    }
    return $Node
}

# The decision, from already-read evidence (no file or registry access): Accounts are the candidate Steam account
# ids; StoredSetting is the account's cloudenabled value for the app ($null when not recorded); AppLogLines are the
# cloud-log lines for the app, oldest first.
function Resolve-LcSteamCloudState([string[]]$Accounts, [string]$StoredSetting, [string[]]$AppLogLines) {
    $result = [ordered]@{ proven = $false; reason = $null; account = $null; storedSetting = $StoredSetting; lastLaunchOrExitEntry = $null; laterEntries = 0; contraryEntry = $null }
    $accounts = @($Accounts | Where-Object { $_ } | Select-Object -Unique)
    if ($accounts.Count -ne 1) { $result.reason = "the Steam account is not identified ($($accounts.Count) candidates)"; return [pscustomobject]$result }
    $result.account = $accounts[0]
    if ($null -eq $StoredSetting -or $StoredSetting -eq '') { $result.reason = "the account's stored Cloud setting for the app is not recorded"; return [pscustomobject]$result }
    if ($StoredSetting -cne '0') { $result.reason = "the account's stored Cloud setting for the app is `"$StoredSetting`", not `"0`""; return [pscustomobject]$result }
    $lines = @($AppLogLines)
    $last = -1
    for ($index = $lines.Count - 1; $index -ge 0; $index--) {
        if ($lines[$index] -match 'Starting sync \([^)]*AC (Launch|Exit)') { $last = $index; break }
    }
    if ($last -lt 0) { $result.reason = "Steam's cloud log has no launch or exit sync entry for the app"; return [pscustomobject]$result }
    $result.lastLaunchOrExitEntry = $lines[$last]
    $result.laterEntries = $lines.Count - 1 - $last
    if ($lines[$last] -notmatch 'Sync Disabled') { $result.reason = "the most recent launch or exit sync entry does not say Sync Disabled"; return [pscustomobject]$result }
    for ($index = $last + 1; $index -lt $lines.Count; $index++) {
        if ($lines[$index] -match '(?i)upload|download|conflict|sync enabled') {
            $result.contraryEntry = $lines[$index]
            $result.reason = 'a later cloud-log entry for the app reports a transfer or a conflict'
            return [pscustomobject]$result
        }
    }
    $result.proven = $true
    return [pscustomobject]$result
}

# Reads the evidence (read-only) and decides. ActiveUser is the registry's logged-in account id (0 when Steam is
# offline or signed out); then the accounts Steam knows (config\loginusers.vdf) are the candidates.
function Get-LcSteamCloudEvidence([string]$SteamPath, [long]$ActiveUser) {
    $accounts = New-Object Collections.Generic.List[string]
    $source = 'registry ActiveProcess\ActiveUser'
    if ($ActiveUser -gt 0) { $accounts.Add([string]$ActiveUser) }
    else {
        $source = 'config\loginusers.vdf'
        $loginUsers = Join-Path $SteamPath 'config\loginusers.vdf'
        if (Test-Path -LiteralPath $loginUsers -PathType Leaf) {
            $users = Get-LcVdfValue (ConvertFrom-LcVdf ([IO.File]::ReadAllText($loginUsers))) @('users')
            if ($users -is [hashtable]) {
                $recent = @($users.Keys | Where-Object { $users[$_] -is [hashtable] -and $users[$_]['mostrecent'] -ceq '1' })
                foreach ($id in $(if ($recent.Count) { $recent } else { @($users.Keys) })) {
                    $number = 0L
                    if ([long]::TryParse($id, [ref]$number) -and $number -gt 76561197960265728) { $accounts.Add([string]($number - 76561197960265728)) }
                }
            }
        }
    }
    $stored = $null; $settingFile = $null; $settingWritten = $null; $settingScope = $null
    if ($accounts.Count -eq 1) {
        $settingFile = Join-Path $SteamPath ("userdata\{0}\7\remote\sharedconfig.vdf" -f $accounts[0])
        if (Test-Path -LiteralPath $settingFile -PathType Leaf) {
            $settingWritten = (Get-Item -LiteralPath $settingFile).LastWriteTimeUtc.ToString('o')
            $steam = Get-LcVdfValue (ConvertFrom-LcVdf ([IO.File]::ReadAllText($settingFile))) @('UserRoamingConfigStore', 'Software', 'Valve', 'Steam')
            $value = Get-LcVdfValue $steam @('apps', $script:LcSteamAppId, 'cloudenabled')
            if ($value -is [string]) { $stored = $value; $settingScope = 'app' }
            elseif ((Get-LcVdfValue $steam @('cloudenabled')) -ceq '0') { $stored = '0'; $settingScope = 'account' }
        }
    }
    $pattern = '\[AppID ' + [regex]::Escape($script:LcSteamAppId) + '\]'
    $logs = New-Object Collections.Generic.List[string]
    $lines = New-Object Collections.Generic.List[string]
    foreach ($name in @('cloud_log.previous.txt', 'cloud_log.txt')) {
        $path = Join-Path $SteamPath "logs\$name"
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { continue }
        $logs.Add($name)
        foreach ($match in @(Select-String -LiteralPath $path -Pattern $pattern)) { $lines.Add($match.Line) }
    }
    $state = Resolve-LcSteamCloudState @($accounts) $stored @($lines)
    $tail = @($lines | Select-Object -Last 12)
    return [pscustomobject][ordered]@{
        checkedUtc = [DateTime]::UtcNow.ToString('o'); appId = $script:LcSteamAppId; proven = $state.proven; reason = $state.reason
        account = $state.account; accountSource = $source; accountCandidates = @($accounts)
        storedSetting = $stored; storedSettingScope = $settingScope; storedSettingFile = $settingFile; storedSettingWrittenUtc = $settingWritten
        logsRead = @($logs); appLogEntries = $lines.Count; lastLaunchOrExitEntry = $state.lastLaunchOrExitEntry
        entriesAfterIt = $state.laterEntries; contraryEntry = $state.contraryEntry; lastAppLogEntries = $tail
    }
}

# Refuses before anything changes: any Kingmaker process, any configured runtime or
# game-copy lock, a pending journal (Assert-LcHostFree), then the Steam conditions.
function Assert-LcPreflight {
    Assert-LcHostFree
    $steam = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam').SteamPath
    $active = 0L
    $process = Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam\ActiveProcess' -ErrorAction SilentlyContinue
    if ($process -and $process.PSObject.Properties['ActiveUser']) { $active = [long]$process.ActiveUser }
    $script:LcSteamCloudEvidence = Get-LcSteamCloudEvidence $steam $active
    if (-not $script:LcSteamCloudEvidence.proven) { throw "Steam Cloud sync for Kingmaker is not proven disabled: $($script:LcSteamCloudEvidence.reason); refusing to launch." }
    if (-not (Get-Process -Name steam -ErrorAction SilentlyContinue)) { throw 'Steam is not running; a direct game-copy launch needs it.' }
}

# The private loader-compat lock, published complete with an atomic no-overwrite rename.
function Enter-LcLock([string]$SessionId) {
    Publish-LcClaim $script:LcLock "session=$SessionId`npid=$PID`nstartedUtc=$([DateTime]::UtcNow.ToString('o'))`n" "The loader-compat lock already exists: $script:LcLock"
}

# Removes the loader-compat lock only when it names this session.
function Exit-LcLock([string]$SessionId) {
    if (-not (Test-Path -LiteralPath $script:LcLock)) { return }
    $info = Get-LcPrivateLockInfo
    if ($null -eq $info -or $info['session'] -cne $SessionId) { throw "The loader-compat lock belongs to another session and was not removed: $script:LcLock" }
    Remove-Item -LiteralPath $script:LcLock -Force
}

function Get-LcPrivateLockInfo {
    if (-not (Test-Path -LiteralPath $script:LcLock)) { return $null }
    $info = @{}
    foreach ($line in [IO.File]::ReadAllLines($script:LcLock)) { if ($line -match '^([a-zA-Z]+)=(.*)$') { $info[$Matches[1]] = $Matches[2] } }
    return $info
}

function Get-LcFileManifest([string[]]$Paths) {
    return @(& { foreach ($path in $Paths) {
        if (Test-Path -LiteralPath $path -PathType Container) {
            Get-ChildItem -LiteralPath $path -File -Recurse -Force
        } elseif (Test-Path -LiteralPath $path -PathType Leaf) { Get-Item -LiteralPath $path -Force }
    } } | Sort-Object FullName | ForEach-Object { '{0}|{1}|{2}' -f $_.FullName, $_.Length, (Get-LcSha256 $_.FullName) })
}

function Get-LcOwnerSavesManifest { Get-LcFileManifest @((Join-Path $script:LcOwnerData 'Saved Games')) }

# Every file a loader or mod change could affect in the owner's installation.
function Get-LcOwnerInstallManifest {
    $o = $script:LcOwnerInstall
    Get-LcFileManifest @((Join-Path $o 'winhttp.dll'), (Join-Path $o 'doorstop_config.ini'), (Join-Path $o 'Kingmaker.exe'),
        (Join-Path $o 'Kingmaker_Data\Managed\Assembly-CSharp.dll'), (Join-Path $o 'Kingmaker_Data\Managed\UnityModManager'),
        (Join-Path $o 'Mods'))
}

function Compare-LcManifest([string[]]$Before, [string[]]$After) {
    $changes = @()
    $changes += @($Before | Where-Object { $After -notcontains $_ } | ForEach-Object { 'changed/removed: ' + $_.Split('|')[0] })
    $changes += @($After | Where-Object { $Before -notcontains $_ } | ForEach-Object { 'new/changed: ' + $_.Split('|')[0] })
    return ,$changes
}

function Invoke-LcReg([string[]]$Arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $output = & reg.exe @Arguments 2>&1 | ForEach-Object { "$_" } } finally { $ErrorActionPreference = $previous }
    return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output -join "`n") }
}

function Backup-LcRegistry([string]$Path) {
    $r = Invoke-LcReg @('export', $script:LcRegistryKey, $Path, '/y')
    if ($r.ExitCode -ne 0) { throw "Registry export failed: $($r.Output)" }
}

# Exact restoration: remove the key the runs may have changed, then import the
# backup taken before the session.
function Restore-LcRegistry([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Registry backup is missing: $Path" }
    $d = Invoke-LcReg @('delete', $script:LcRegistryKey, '/f')
    if ($d.ExitCode -ne 0 -and $d.Output -notmatch 'unable to find') { throw "Registry delete failed: $($d.Output)" }
    $i = Invoke-LcReg @('import', $Path)
    if ($i.ExitCode -ne 0) { throw "Registry import failed: $($i.Output)" }
}

# One-time capture of the copy's as-copied loader and mod state (a byte copy of
# the owner's installation), so the owner's 0.33.0 set and mods are re-applied exactly.
function Initialize-LcGameCopy($Paths) {
    if (-not (Test-Path -LiteralPath $Paths.Pristine)) {
        $building = "$($Paths.Pristine).building"
        if (Test-Path -LiteralPath $building) { Remove-Item -LiteralPath $building -Recurse -Force }
        New-Item -ItemType Directory -Path $building | Out-Null
        Copy-Item -LiteralPath $Paths.UmmDir -Destination (Join-Path $building 'UnityModManager') -Recurse
        Copy-Item -LiteralPath $Paths.ModsDir -Destination (Join-Path $building 'Mods') -Recurse
        foreach ($name in @('winhttp.dll', 'doorstop_config.ini')) { Copy-Item -LiteralPath (Join-Path $Paths.InstallDir $name) -Destination $building }
        Move-Item -LiteralPath $building -Destination $Paths.Pristine
    }
    Set-Content -LiteralPath (Join-Path $Paths.InstallDir 'steam_appid.txt') -Value '640820' -Encoding ASCII -NoNewline
}

function Resolve-LcComponent($File) {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    New-Item -ItemType Directory -Force -Path $script:LcComponentCache | Out-Null
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $urlKey = -join ($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($File.url)) | ForEach-Object { $_.ToString('x2') }) } finally { $sha.Dispose() }
    $download = Join-Path $script:LcComponentCache $urlKey
    if (-not (Test-Path -LiteralPath $download)) { Invoke-WebRequest -Uri $File.url -OutFile $download -UseBasicParsing }
    $entry = $File.PSObject.Properties['archiveEntry']
    if ($null -eq $entry -or -not $entry.Value) { return $download }
    if ((Get-LcSha256 $download) -ne $File.archiveSha256) { throw "Archive hash mismatch: $($File.url)" }
    $extracted = Join-Path $script:LcComponentCache ($File.sha256 + '.bin')
    if (-not (Test-Path -LiteralPath $extracted)) {
        $archive = [IO.Compression.ZipFile]::OpenRead($download)
        try { [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry($entry.Value), $extracted, $true) } finally { $archive.Dispose() }
    }
    return $extracted
}

# Clean install: the loader directory, proxy and proxy configuration are removed
# and rebuilt from one declared file set, never a mixture of old and new files.
function Install-LcLoaderProfile($Paths, [string]$ProfileName) {
    $document = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'loader-profiles.json') -Raw | ConvertFrom-Json
    $installed = [ordered]@{ profile = $ProfileName; files = [ordered]@{} }
    Remove-Item -LiteralPath $Paths.UmmDir -Recurse -Force
    foreach ($name in @('winhttp.dll', 'doorstop_config.ini')) { Remove-Item -LiteralPath (Join-Path $Paths.InstallDir $name) -Force }
    if ($ProfileName -eq 'owner-0.33.0') {
        $installed.method = 'byte copy of the owner installation (UMM 0.33.0 Nexus distribution, Harmony 2.3.6)'
        Copy-Item -LiteralPath (Join-Path $Paths.Pristine 'UnityModManager') -Destination $Paths.UmmDir -Recurse
        foreach ($name in @('winhttp.dll', 'doorstop_config.ini')) { Copy-Item -LiteralPath (Join-Path $Paths.Pristine $name) -Destination $Paths.InstallDir }
        foreach ($name in @('Log.txt', 'Params.xml')) { Remove-Item -LiteralPath (Join-Path $Paths.UmmDir $name) -Force -ErrorAction SilentlyContinue }
        foreach ($p in $document.owner033.expected.PSObject.Properties) {
            if ((Get-LcSha256 (Join-Path $Paths.UmmDir $p.Name)) -ne $p.Value) { throw "owner-0.33.0 file differs from its recorded identity: $($p.Name)" }
        }
    } else {
        $property = $document.profiles.PSObject.Properties[$ProfileName]
        if (-not $property) { throw "Unknown loader profile: $ProfileName" }
        $definition = $property.Value
        $installed.method = 'component-assembled from upstream NuGet packages and the UMM repository; not the Nexus installer ZIP'
        $installed.ummVersion = $definition.ummVersion
        $installed.harmonyVersion = $definition.harmonyVersion
        New-Item -ItemType Directory -Path $Paths.UmmDir | Out-Null
        Copy-Item -LiteralPath (Join-Path $Paths.Pristine 'UnityModManager\Config.xml') -Destination $Paths.UmmDir
        foreach ($entry in $definition.files.PSObject.Properties) {
            $source = Resolve-LcComponent $entry.Value
            if ((Get-LcSha256 $source) -ne $entry.Value.sha256) { throw "Component hash mismatch for $($entry.Name)" }
            Copy-Item -LiteralPath $source -Destination (Join-Path $Paths.InstallDir ($entry.Name -replace '/', '\')) -Force
        }
        [IO.File]::WriteAllText((Join-Path $Paths.InstallDir 'doorstop_config.ini'), $document.doorstopConfig, [Text.Encoding]::ASCII)
    }
    foreach ($file in @(Get-ChildItem -LiteralPath $Paths.UmmDir -File)) { $installed.files[$file.Name] = Get-LcSha256 $file.FullName }
    foreach ($name in @('winhttp.dll', 'doorstop_config.ini')) { $installed.files[$name] = Get-LcSha256 (Join-Path $Paths.InstallDir $name) }
    return $installed
}

# Rebuilds the copy's Mods folder: the named owner mods from the pristine set,
# the candidate exactly as a user installs it (the ZIP's single mod folder),
# and the test-only harness.
# $Admitted: the admitted identity from Assert-LcSessionInputs (private copy, package and DLL digests).
# The mod tree inside an archive: '<relative path>|<SHA-256>' for every file entry under the mod root, in ordinal order.
function Get-LcArchiveTreeManifest([string]$Zip, [string]$ModId) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Zip)
    $lines = [Collections.Generic.List[string]]::new()
    try {
        foreach ($entry in $archive.Entries) {
            $name = $entry.FullName.Replace('\', '/')
            if ($name.EndsWith('/')) { continue }
            if (-not $name.StartsWith($ModId + '/', [StringComparison]::Ordinal)) { throw "The admitted archive has an entry outside the mod root: $name" }
            $stream = $entry.Open(); $sha = [Security.Cryptography.SHA256]::Create()
            try { $hash = ([BitConverter]::ToString($sha.ComputeHash($stream)) -replace '-', '').ToLowerInvariant() } finally { $sha.Dispose(); $stream.Dispose() }
            $lines.Add($name.Substring($ModId.Length + 1) + '|' + $hash)
        }
    }
    finally { $archive.Dispose() }
    $result = $lines.ToArray(); [Array]::Sort($result, [StringComparer]::Ordinal)
    return , $result
}

# The same manifest for a directory tree on disk.
function Get-LcTreeManifest([string]$Directory) {
    $rootPath = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    $result = [string[]]@(Get-ChildItem -LiteralPath $rootPath -Recurse -File -Force | ForEach-Object {
        $_.FullName.Substring($rootPath.Length).Replace('\', '/') + '|' + (Get-LcSha256 $_.FullName) })
    [Array]::Sort($result, [StringComparer]::Ordinal)
    return , $result
}

# Validates a session's staging names before anything is copied or created. Each owner mod (an entry "Name" or
# "Name@Folder") must be a named immediate child of the pristine Mods directory, and every destination (each owner folder,
# the product folder and the harness folder) a distinct immediate child of the preparation directory: plain names only
# (letters, digits, '_', '-', '.'), never '.'/'..', a trailing dot, a reserved device name, or a name that collides with
# another destination after normalization (case-insensitive). Returns the owner entries as Name/Folder pairs.
function Resolve-LcStagingNames($Paths, [string[]]$OwnerMods, [string]$ProductFolder) {
    $reserved = '^(?i)(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\..*)?$'
    $plain = { param([string]$Value) $Value -cmatch '^[A-Za-z0-9_.-]+$' -and $Value -notmatch '^\.+$' -and $Value -notmatch '\.$' -and $Value -notmatch $reserved }
    if (-not (& $plain $ProductFolder)) { throw "Invalid staging name for the product folder: $ProductFolder" }
    $pristineMods = [IO.Path]::GetFullPath((Join-Path $Paths.Pristine 'Mods')).TrimEnd('\')
    $probe = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) 'kmg-lc-staging-names')).TrimEnd('\')
    $destinations = @{}
    foreach ($fixed in @('KmgLoaderCompatHarness', $ProductFolder)) {
        if ($destinations.ContainsKey($fixed)) { throw "Invalid staging names: the destination $fixed is used twice." }
        $destinations[$fixed] = $true
    }
    $entries = @()
    foreach ($entry in @($OwnerMods | Where-Object { $_ })) {
        $parts = $entry -split '@', 2
        $name = $parts[0]
        $folder = if ($parts.Count -gt 1) { $parts[1] } else { $name }
        if ($name -eq 'KingmakerGunslinger') { throw 'The product comes from the candidate ZIP, never the owner set.' }
        if (-not (& $plain $name)) { throw "Invalid staging name for an owner mod: $name" }
        if (-not (& $plain $folder) -or $folder -eq 'KingmakerGunslinger') { throw "Invalid staging folder for owner mod $name`: $folder" }
        $source = [IO.Path]::GetFullPath((Join-Path $pristineMods $name))
        if ((Split-Path -Parent $source) -ne $pristineMods) { throw "Invalid staging name for an owner mod (not an immediate child of the pristine Mods): $name" }
        $destination = [IO.Path]::GetFullPath((Join-Path $probe $folder))
        if ((Split-Path -Parent $destination) -ne $probe) { throw "Invalid staging folder for owner mod $name (not an immediate child): $folder" }
        if ($destinations.ContainsKey($folder)) { throw "Invalid staging names: the destination $folder is used twice." }
        $destinations[$folder] = $true
        if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "Mod not found in the pristine set: $name" }
        $entries += [pscustomobject]@{ Name = $name; Folder = $folder }
    }
    return , $entries
}

# Controlled rebuilds for a compatibility test. The root holds a complete Mods/<name> for each owner mod of the session. Its
# controlled-providers.json lists every rebuilt DLL as { file, sha256, originalSha256 }. Every other file must be the
# pristine copy's, and each original must be the DLL in the pristine copy, so nothing from elsewhere enters by this route.
function Resolve-LcControlledProviders($Paths, [string]$Root, [string[]]$OwnerMods) {
    $full = (Resolve-Path -LiteralPath $Root).Path.TrimEnd('\')
    foreach ($outside in @($Paths.InstallDir, (Split-Path -Parent $Paths.ModsDir))) {
        if ("$full\".StartsWith([IO.Path]::GetFullPath($outside).TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Controlled providers must be outside the game folders.'
        }
    }
    $manifest = @((Read-LcJSONDocument (Join-Path $full 'controlled-providers.json')).value.rebuilt)
    if ($manifest.Count -eq 0) { throw 'controlled-providers.json lists no rebuilt DLL.' }
    # One entry per file, whatever its letter case or separators: a repeated entry would pay for another file's change.
    $listed = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $manifest) {
        if (-not $listed.Add(([string]$entry.file).Replace('\', '/'))) { throw "controlled-providers.json lists a DLL twice: $($entry.file)" }
    }
    $trees = [ordered]@{}
    $seen = @()
    foreach ($name in $OwnerMods) {
        if ($name -notmatch '^[A-Za-z0-9_-]+$') { throw "Controlled providers need plain owner names: $name" }
        [string[]]$original = Get-LcTreeManifest (Join-Path $Paths.Pristine "Mods\$name")
        [string[]]$rebuilt = Get-LcTreeManifest (Join-Path $full "Mods\$name")
        $changed = @($manifest | Where-Object { ([string]$_.file).Replace('\', '/') -like "$name/*" })
        foreach ($entry in $changed) {
            if ($entry.file -cne "$name/$name.dll") { throw "Only a mod's own DLL may be rebuilt: $($entry.file)" }
            if ((Get-LcSha256 (Join-Path $Paths.Pristine "Mods\$($entry.file)")) -cne $entry.originalSha256) { throw "Not a rebuild of the pristine DLL: $($entry.file)" }
            if ((Get-LcSha256 (Join-Path $full "Mods\$($entry.file)")) -cne $entry.sha256 -or $entry.sha256 -ceq $entry.originalSha256) { throw "The rebuilt DLL is not the listed one: $($entry.file)" }
            $seen += $entry.file
        }
        # Exactly the listed files, each from its listed original to its listed rebuild; nothing added, removed or renamed.
        [string[]]$expected = @($original | ForEach-Object {
            $line = $_
            foreach ($entry in $changed) { if ($line -ceq "$name.dll|$($entry.originalSha256)") { $line = "$name.dll|$($entry.sha256)" } }
            $line
        })
        [Array]::Sort($expected, [StringComparer]::Ordinal)
        if (($expected -join "`n") -cne ($rebuilt -join "`n")) { throw "A file of $name other than its rebuilt DLL differs from the pristine copy." }
        $trees[$name] = $rebuilt -join "`n"
    }
    if ($seen.Count -ne $manifest.Count) { throw 'controlled-providers.json names a DLL outside the session''s mods.' }
    return [pscustomobject]@{ root = $full; rebuilt = $manifest; trees = $trees }
}

function Assert-LcControlledProviders([string]$ModsRoot, $Controlled) {
    foreach ($name in $Controlled.trees.Keys) {
        if ((Get-LcTreeManifest (Join-Path $ModsRoot $name)) -join "`n" -cne $Controlled.trees[$name]) { throw "The staged controlled provider changed: $name" }
    }
}

# Stages the copy's Mods: the owner set from the pristine copy, the admitted product tree and the harness. The complete
# replacement is prepared and verified beside Mods (every product file, Info.json and the non-DLL files included, must be
# the admitted archive's), then swapped in; any failure before the swap leaves the previous Mods untouched, and a failed
# swap restores it. The admitted private copy is removed in every outcome; after a swap its removal is part of the rollback
# scope, so a cleanup failure restores the previous Mods.
function Set-LcGameCopyMods($Paths, [string[]]$OwnerMods, $Admitted, [string]$HarnessDir,
    [scriptblock]$VerifyMods, [string]$ProductFolder = 'KingmakerGunslinger') {
    # The product folder name only changes where the admitted tree is placed, and an owner entry "Name@Folder" stages that
    # owner mod under Folder (its files unchanged): the mod manager loads mods in folder order unless a mod declares an
    # order, so these control the load order a session observes. Every name is validated before anything is copied.
    $ownerEntries = Resolve-LcStagingNames $Paths $OwnerMods $ProductFolder
    $staged = [ordered]@{}
    $copyCleanupAttempted = $false
    try {
        if ((Get-LcSha256 ([string]$Admitted.privateCopy)) -cne [string]$Admitted.packageSha256) { throw 'The admitted candidate copy changed; nothing was staged.' }
        $expectedTree = (Get-LcArchiveTreeManifest ([string]$Admitted.privateCopy) 'KingmakerGunslinger') -join "`n"
        $extractedMod = [string]$Admitted.extractedModDirectory
        if (-not (Test-Path -LiteralPath $extractedMod -PathType Container) -or (Get-LcTreeManifest $extractedMod) -join "`n" -cne $expectedTree) {
            throw 'The extracted candidate tree is not the admitted archive (a file differs, is missing or was added); nothing was staged.'
        }
        $extractedDll = Join-Path $extractedMod 'KingmakerGunslinger.dll'
        if ((Get-LcSha256 $extractedDll) -cne [string]$Admitted.dllSha256) { throw 'The extracted candidate DLL is not the admitted DLL; nothing was staged.' }
        $modsParent = Split-Path -Parent ([IO.Path]::GetFullPath($Paths.ModsDir))
        $preparing = Join-Path $modsParent ('Mods.kmg-staging-' + [Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $preparing | Out-Null
        try {
            foreach ($ownerEntry in $ownerEntries) {
                $name = $ownerEntry.Name
                $folder = $ownerEntry.Folder
                $source = Join-Path $Paths.Pristine "Mods\$name"
                Copy-Item -LiteralPath $source -Destination (Join-Path $preparing $folder) -Recurse
                $info = Get-Content -LiteralPath (Join-Path $source 'Info.json') -Raw | ConvertFrom-Json
                $dll = Get-ChildItem -LiteralPath $source -Filter '*.dll' -File | Where-Object { $_.Name -eq $(if ($info.PSObject.Properties['AssemblyName'] -and $info.AssemblyName) { $info.AssemblyName } else { "$name.dll" }) }
                # ManagerVersion is optional in a mod's Info.json.
                $staged[$name] = [ordered]@{ version = $info.Version
                    managerVersion = $(if ($info.PSObject.Properties['ManagerVersion']) { $info.ManagerVersion })
                    dllSha256 = $(if ($dll) { Get-LcSha256 $dll.FullName }) }
            }
            $product = Join-Path $preparing $ProductFolder
            Copy-Item -LiteralPath $extractedMod -Destination $product -Recurse
            if ((Get-LcTreeManifest $product) -join "`n" -cne $expectedTree) { throw 'The prepared product tree is not the admitted archive; nothing was staged.' }
            $harnessTarget = Join-Path $preparing 'KmgLoaderCompatHarness'
            New-Item -ItemType Directory -Path $harnessTarget | Out-Null
            Copy-Item -LiteralPath (Join-Path $HarnessDir 'KmgLoaderCompatHarness.dll') -Destination $harnessTarget
            Copy-Item -LiteralPath (Join-Path $HarnessDir 'Info.json') -Destination $harnessTarget
            # Fallible measurements are taken on the prepared tree, before the owner's Mods tree is moved.
            $preparedDllSha256 = Get-LcSha256 (Join-Path $product 'KingmakerGunslinger.dll')
            if ($preparedDllSha256 -cne [string]$Admitted.dllSha256) { throw 'The prepared candidate DLL is not the admitted DLL; nothing was staged.' }
            $preparedManagerVersion = (Get-Content -LiteralPath (Join-Path $product 'Info.json') -Raw | ConvertFrom-Json).ManagerVersion
            $preparedHarnessSha256 = Get-LcSha256 (Join-Path $harnessTarget 'KmgLoaderCompatHarness.dll')
            if ($VerifyMods) { [void](& $VerifyMods $preparing) }
            # The previous tree is kept until the destination check after the swap and the removal of the admitted private
            # copy (its last read was before the swap) have both succeeded; any failure from the swap through that cleanup
            # moves the new tree back and restores the previous one, and the restoration is verified before it is reported.
            $previous = $null
            if (Test-Path -LiteralPath $Paths.ModsDir) {
                $previous = Join-Path $modsParent ('Mods.kmg-previous-' + [Guid]::NewGuid().ToString('N'))
                Move-Item -LiteralPath $Paths.ModsDir -Destination $previous
            }
            $placed = $false
            try {
                Move-Item -LiteralPath $preparing -Destination $Paths.ModsDir
                $placed = $true
                if ((Get-LcSha256 (Join-Path (Join-Path $Paths.ModsDir $ProductFolder) 'KingmakerGunslinger.dll')) -cne $preparedDllSha256) { throw 'The staged candidate DLL is not the admitted DLL.' }
                if ($VerifyMods) { [void](& $VerifyMods $Paths.ModsDir) }
                $copyCleanupAttempted = $true
                Remove-LcAdmittedCopy $Admitted
            }
            catch {
                $stagingError = $_
                try {
                    if ($placed -and (Test-Path -LiteralPath $Paths.ModsDir)) { Move-Item -LiteralPath $Paths.ModsDir -Destination $preparing }
                    if ($previous -and -not (Test-Path -LiteralPath $Paths.ModsDir)) { Move-Item -LiteralPath $previous -Destination $Paths.ModsDir }
                }
                catch { throw "Staging failed ($($stagingError.Exception.Message)) and restoring the previous Mods failed ($($_.Exception.Message)); the previous tree is kept at $previous." }
                if ($previous -and ((Test-Path -LiteralPath $previous) -or -not (Test-Path -LiteralPath $Paths.ModsDir -PathType Container))) {
                    throw "Staging failed ($($stagingError.Exception.Message)) and the previous Mods was not restored; it is kept at $previous."
                }
                throw $stagingError
            }
            if ($previous) { Remove-Item -LiteralPath $previous -Recurse -Force }
        }
        catch { if (Test-Path -LiteralPath $preparing) { Remove-Item -LiteralPath $preparing -Recurse -Force }; throw }
    }
    # The private copy is removed in every outcome; a cleanup already attempted inside the rollback scope is not repeated.
    finally { if (-not $copyCleanupAttempted) { Remove-LcAdmittedCopy $Admitted } }
    # Recorded from the measurements of the prepared tree (verified at the destination before the previous tree was
    # removed); nothing fallible runs after the owner's previous Mods tree is gone.
    $staged['KingmakerGunslinger'] = [ordered]@{ zipSha256 = [string]$Admitted.packageSha256
        dllSha256 = [string]$Admitted.dllSha256
        managerVersion = $preparedManagerVersion }
    $staged['KmgLoaderCompatHarness'] = [ordered]@{ dllSha256 = $preparedHarnessSha256 }
    return $staged
}

# The report's head fields from a session summary. A summary written before admission records existed has no admission
# block; its admission is reported as not recorded.
function Get-LcReportValue($Object, [string]$Name) {
    if ($null -eq $Object) { return $null }
    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property) { return $null }
    # The unary comma keeps an array (empty and single-element included) as one value through the function
    # pipeline, so the report preserves each field's JSON type and cardinality.
    return , $property.Value
}

function Test-LcRequiredHarnessObservation($Result, [string]$Name) {
    if ((Get-LcReportValue $Result 'status') -cne 'passed' -or
        (Get-LcReportValue $Result 'isolationRestored') -ne $true) { return $false }
    $observation = Get-LcReportValue $Result $Name
    $terminal = Get-LcReportValue $observation 'termination'
    return ((Get-LcReportValue $terminal 'passed') -eq $true -and
        (Get-LcReportValue $terminal 'isolationRestored') -eq $true -and
        ([string](Get-LcReportValue $terminal 'step')).EndsWith("|$Name", [StringComparison]::Ordinal))
}
function Get-LcReportHead($SummaryData) {
    $head = [ordered]@{}
    foreach ($name in @('sessionId', 'session', 'loaderProfile', 'candidateZip', 'candidateZipSha256', 'candidateDllSha256', 'git', 'candidateVersion', 'status',
            'ownerSaveFiles', 'registryRestored', 'registryRestore', 'registryVerification', 'transactionSucceeded', 'scenarioPassed', 'ownerSavesUnchanged',
            'ownerInstallUnchanged', 'ownerIntegrity', 'ownership', 'transactionId', 'runtimeLease', 'hostConflict', 'retained', 'failure', 'integrityFailures', 'stagedMods')) {
        $head[$name] = Get-LcReportValue $SummaryData $name
    }
    $admission = Get-LcReportValue $SummaryData 'admission'
    $head['admission'] = if ($null -ne $admission) { $admission } else { [ordered]@{ mode = 'not recorded (the summary predates admission records)' } }
    return $head
}

function Start-LcKingmakerCopy($Paths, [string[]]$Arguments) {
    $exe = Join-Path $Paths.InstallDir 'Kingmaker.exe'
    $quoted = @('-popupwindow', '-screen-width', '1280', '-screen-height', '720') + ($Arguments | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } })
    return Start-Process -FilePath $exe -WorkingDirectory $Paths.InstallDir -ArgumentList ($quoted -join ' ') -PassThru
}

# Stops only the process this session started, and only if it runs from the copy.
function Stop-LcOwnedProcess($Process, $Paths) {
    if ($Process.HasExited) { return 'already-exited' }
    $path = $null
    try { $path = $Process.MainModule.FileName } catch { }
    if (-not $path -or -not $path.StartsWith($Paths.InstallDir, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to stop process $($Process.Id): not the game copy ($path)." }
    $Process.CloseMainWindow() | Out-Null
    if (-not $Process.WaitForExit(20000)) { $Process.Refresh(); if (-not $Process.HasExited) { $Process.Kill(); $Process.WaitForExit(20000) | Out-Null } }
    return 'stopped-after-timeout'
}

# The session transaction: new-session admission, verified completion, retention on failure.
. (Join-Path $PSScriptRoot 'LoaderCompat.Transaction.ps1')

# The negative Turn reload controls deliberately leave the harness failed. Qualify only their exact structured
# outcome and step sequence so any independent probe, cleanup, retry or continuation failure still fails the session.
function Get-LcTurnColdReloadProblems([string]$Control, $Result, [object[]]$Events) {
    switch -CaseSensitive ($Control) {
        'timeout' { $testFailure = 'step timeout after 0.25s' }
        'disposal-failure' { $testFailure = 'controlled reload probe failure' }
        'abort' { $testFailure = 'the run ended: controlled run timeout at stage Steps step 1' }
        default { return "Unknown Turn Undead cold reload control '$Control'" }
    }
    $releasedAtStep = $Control -ceq 'timeout'
    $observer = 'Turn Undead cold observer'
    $preparation = 'expectLoadedFrom(kmgturnundeadmid)'
    $reload = "kmgTurnUndead[$Control](final-reload)"
    $sentinel = "wait[after-$Control]"
    $coldDisposalError = "${observer}: InvalidOperationException: controlled cold observer disposal failure"
    $stepError = if ($releasedAtStep) { $testFailure } else { "$testFailure; cleanup failed: $coldDisposalError" }
    $launchError = "${reload}: $stepError"
    if ($Control -ceq 'disposal-failure') {
        $launchError += " || ${reload}: the launch stops here; what the step's probe owned could not all be released"
    }

    $retry = Get-LcReportValue $Result 'turnColdLoadReleasedAtLaunchEnd'
    $expectedRetry = if (!$releasedAtStep) { $true }
    if ($Result.status -cne 'failed' -or $Result.failure -cne $launchError -or
        (Get-LcReportValue $Result 'isolationRestored') -cne $releasedAtStep -or
        (Get-LcReportValue $Result 'turnColdLoadReleased') -cne $true -or $retry -cne $expectedRetry) {
        "Turn cold reload [$Control] has an unexpected launch failure, isolation or release/retry outcome: $($Result.failure)"
    }

    $expectedSteps = @($preparation, $reload)
    if ($releasedAtStep) { $expectedSteps += $sentinel }
    $steps = Get-LcReportValue $Result 'steps'
    if ($steps -isnot [array] -or ($steps.step -join '|') -cne ($expectedSteps -join '|')) {
        "Turn cold reload [$Control] lacks the required preparation, reload or continuation results"
    } else {
        if ($steps[1].status -cne 'Failed' -or $steps[1].failure -cne $stepError -or
            $null -ne $steps[1].expectedFailure -or $steps[1].isolationRestored -cne $releasedAtStep -or
            (Get-LcReportValue $steps[1] 'coldObserverOwnedAfterCleanup') -cne (!$releasedAtStep) -or
            @($steps | Where-Object { $_.step -cne $reload -and
                ($_.status -cne 'Done' -or $_.isolationRestored -cne $true -or $null -ne $_.failure -or $null -ne $_.expectedFailure) }).Count) {
            "Turn cold reload [$Control] has an unexpected step verdict or retained observer ownership"
        }
    }

    $probeKey = "kmgTurnUndead_$Control"
    $termination = Get-LcReportValue (Get-LcReportValue $Result $probeKey) 'termination'
    $cleanupFailures = Get-LcReportValue $termination 'cleanupFailures'
    $expectedCleanup = @()
    if (!$releasedAtStep) { $expectedCleanup += $coldDisposalError }
    if (!$termination -or $termination.step -cne "1|$probeKey" -or $termination.testFailure -cne $testFailure -or
        $termination.passed -cne $false -or $termination.isolationRestored -cne $releasedAtStep -or
        @($termination.cleanupAttempted | Where-Object { $_ -ceq $observer }).Count -ne 1 -or
        $cleanupFailures -isnot [array] -or $cleanupFailures.Count -ne $expectedCleanup.Count -or
        ($cleanupFailures -join '|') -cne ($expectedCleanup -join '|')) {
        "Turn cold reload [$Control] has an unexpected termination failure or cleanup report: $($cleanupFailures -join ' | ')"
    }

    $stepEvents = @($Events | Where-Object { $_.event -cin @('stepBegin', 'stepDone', 'stepFailed', 'isolationNotRestored') } |
        ForEach-Object { "$($_.event) $($_.detail)" })
    $expectedEvents = @("stepBegin $preparation", "stepDone $preparation", "stepBegin $reload", "stepFailed ${reload}: $stepError")
    if ($releasedAtStep) { $expectedEvents += @("stepBegin $sentinel", "stepDone $sentinel") }
    else { $expectedEvents += "isolationNotRestored $reload" }
    if (($stepEvents -join "`n") -cne ($expectedEvents -join "`n")) {
        "Turn cold reload [$Control] has an unexpected continuation event sequence"
    }
}

# Starting saves that were made without the product and contain nothing of it. A save is only loaded without the product
# when it is one of these, byte for byte, or was written by the same session.
$script:LcProductFreeSaves = @{ 'KMCS_AFTER_NORMAL_012_MODONLY.zks' = '0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249' }
# Steps that use the game's own types only.
$script:LcProductFreeSteps = @('expectMods', 'expectLoadedFrom', 'saveGame', 'kmgSavedForm')

# Whether this session compares with the game alone ("withoutProduct": true). Everything unclear is refused, before anything is acquired.
function Test-LcProductOmission($Session, [string]$FixtureDir) {
    $flag = $Session.PSObject.Properties['withoutProduct']
    if (-not $flag) { return $false }
    if ($flag.Value -isnot [bool]) { throw 'withoutProduct must be true or false.' }
    if (-not $flag.Value) { return $false }
    if (@($Session.ownerMods | Where-Object { $_ }).Count) { throw 'A session without the product runs the game alone: it names other mods.' }
    $starting = @($Session.fixtureSaves | Where-Object { $_ })
    foreach ($name in $starting) {
        if (-not $script:LcProductFreeSaves.ContainsKey($name)) { throw "A session without the product cannot load $name`: it is not known to be free of it." }
        if ((Get-LcSha256 (Join-Path $FixtureDir $name)) -ne $script:LcProductFreeSaves[$name]) { throw "A session without the product cannot load $name`: it has changed." }
    }
    $written = @()
    foreach ($launch in @($Session.launches)) {
        # The game takes the last request it is given, so nothing may be passed on that could be another one.
        $given = $launch.PSObject.Properties['gameArguments']
        foreach ($argument in @(if ($given) { $given.Value })) {
            if ($argument -isnot [string] -or $argument -cnotmatch '\Alocale=[a-z]{2}[A-Z]{2}\z') { throw "A session without the product cannot pass '$argument' to the game." }
        }
        if ($launch.PSObject.Properties['product'] -or -not $launch.PSObject.Properties['harness']) { throw 'A session without the product cannot run a product scenario.' }
        $steps = @($launch.harness.steps)
        foreach ($step in $steps) {
            if ($script:LcProductFreeSteps -cnotcontains $step.op) { throw "A session without the product cannot run the step $($step.op)." }
            # The test mod reports a step that failed as expected as done, so a save could look finished without being so.
            if ($step.PSObject.Properties['expectFailure']) { throw "A session without the product cannot expect the step $($step.op) to fail." }
        }
        $first = @($steps)[0]
        if ($first.op -cne 'expectMods' -or $first.match -cne 'KmgLoaderCompatHarness') { throw 'Each launch without the product has to check first that only the test mod is loaded.' }
        $save = if ($launch.harness.PSObject.Properties['save']) { [string]$launch.harness.save } else { '' }
        $own = $save.StartsWith('$written:') -and $written -ccontains $save.Substring(9)
        if (-not $own -and $starting -cnotcontains $save) { throw "A session without the product cannot load '$save'." }
        foreach ($step in @($steps | Where-Object { $_.op -ceq 'saveGame' })) {
            $label = [string]$step.label
            # File names do not tell upper case from lower case, so two labels may not differ by that alone.
            if ($label -cnotmatch '\A[A-Za-z0-9]+\z' -or $written -icontains $label) { throw "A session without the product cannot write a save named '$label'." }
            $written += $label
        }
    }
    return $true
}

# An empty list of confirmed saves. Its labels are exact: PowerShell's own tables would take KMGFORM1 for kmgform1.
function New-LcCleanWrites { return [hashtable]::new([StringComparer]::Ordinal) }

# The saves of a launch without the product that a later launch may load: label to file name and SHA-256. Only a launch without any
# problem, in whose process no mod but the test mod was active, and whose own report says that the save was completed, counts.
# A save step that was expected to fail is reported as done too; it confirms nothing.
function Get-LcCleanWrites($Record, $ActiveIds, $HarnessResult, $Launch, [string]$SavesDir, [datetime]$StartedUtc) {
    $clean = New-LcCleanWrites
    if (@($Record.problems).Count -or $null -eq $ActiveIds -or (@($ActiveIds) -join '|') -cne 'KmgLoaderCompatHarness') { return $clean }
    if ($null -eq $HarnessResult -or $HarnessResult.status -cne 'passed') { return $clean }
    foreach ($step in @($Launch.harness.steps | Where-Object { $_.op -ceq 'saveGame' })) {
        $label = [string]$step.label
        if ($step.PSObject.Properties['expectFailure']) { continue }
        $reported = @($HarnessResult.steps | Where-Object { $_.step -ieq "saveGame[$label]" })
        if ($reported.Count -ne 1 -or $reported[0].step -cne "saveGame[$label]" -or $reported[0].status -cne 'Done') { continue }
        # Both fields have to be there and empty: a report without them does not say how the step ended.
        if (@('failure', 'expectedFailure' | Where-Object { -not $reported[0].PSObject.Properties[$_] -or $null -ne $reported[0].$_ }).Count) { continue }
        $files = @(Get-ChildItem -LiteralPath $SavesDir -Filter "*_$label.zks" -File)
        if ($files.Count -ne 1 -or -not $files[0].Name.EndsWith("_$label.zks", [StringComparison]::Ordinal) -or $files[0].LastWriteTimeUtc -lt $StartedUtc) { continue }
        $clean[$label] = [pscustomobject]@{ name = $files[0].Name; sha256 = (Get-LcSha256 $files[0].FullName) }
    }
    return $clean
}

# Takes over what one launch is confirmed to have written. Whatever it was to write replaces an earlier save of that name, in upper or
# lower case, also when it is not confirmed: the earlier confirmation then no longer says what lies there.
function Add-LcCleanWrites([hashtable]$Known, [hashtable]$Confirmed, $Launch) {
    foreach ($step in @($Launch.harness.steps | Where-Object { $_.op -ceq 'saveGame' })) {
        foreach ($earlier in @($Known.Keys | Where-Object { $_ -ieq [string]$step.label })) { $Known.Remove($earlier) }
    }
    foreach ($label in @($Confirmed.Keys)) { $Known[$label] = $Confirmed[$label] }
}

# The file behind '$written:<label>', or why there is none to load. Without the product it has to be a clean launch's own save, unchanged.
function Resolve-LcWrittenSave([string]$SavesDir, [string]$Label, [bool]$WithoutProduct, $CleanWrites) {
    if (-not $WithoutProduct) {
        $file = Get-ChildItem -LiteralPath $SavesDir -Filter ('*_' + $Label + '.zks') | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        return [pscustomobject]@{ name = $(if ($file) { $file.Name }); problem = $(if (-not $file) { "no written save `$written:$Label" }) }
    }
    $known = if ($CleanWrites) { foreach ($one in @($CleanWrites.Keys)) { if ($one -ceq $Label) { $CleanWrites[$one] } } }
    if (-not $known) { return [pscustomobject]@{ name = $null; problem = "save '$Label' was not loaded: no launch is confirmed to have written it without other mods" } }
    $path = Join-Path $SavesDir $known.name
    if (-not (Test-Path -LiteralPath $path) -or (Get-LcSha256 $path) -cne $known.sha256) { return [pscustomobject]@{ name = $null; problem = "save '$Label' was not loaded: it is missing or has changed since it was written" } }
    return [pscustomobject]@{ name = $known.name; problem = $null }
}

# What a launch's own report says about the product DLL, compared with what the session wants there.
function Get-LcProductIdentityProblem([bool]$WithoutProduct, [int]$ProductEntries, [string]$Loaded, [string]$Expected, [string[]]$ActiveIds) {
    if ($WithoutProduct) {
        if ($ProductEntries -or $Loaded) { return 'the product was loaded in a session without it' }
        if ((@($ActiveIds) -join '|') -cne 'KmgLoaderCompatHarness') { return "a session without the product ran with these mods: $(@($ActiveIds) -join ', ')" }
    }
    elseif (-not $Loaded -or $Loaded -ne $Expected) { return 'in-process product DLL is not the candidate' }
}
