<# Offline test of the owner-configuration protection. Runs the actual profile
   runner, its actual Mods transaction, runtime leases and Params.xml receipts
   in a temporary game folder and a temporary registry key of its own. Only the
   build checks, the deployment and the game itself are fixtures. Never touches
   the installed game, its settings key or its backups, and starts nothing. #>
# The one argument, -InjectFailure, fails on purpose once everything is set up; for
# Test-OwnerConfigurationFixtureCleanup.ps1. It is read from $args and not declared: a declared
# parameter would be written into the caller when the caller's scope is kept (Invoke-Command -NoNewScope).
if ($MyInvocation.InvocationName -ceq '.') { throw 'Run this test, do not dot-source it.' }
if ($args.Count -gt 1 -or ($args.Count -eq 1 -and ($args[0] -isnot [string] -or $args[0] -cne '-InjectFailure'))) {
    throw 'This test accepts -InjectFailure and nothing else.'
}
# Everything below, the process check above all, lives in this scope and ends with it, however the
# test was started. So: no script-wide or global names here, and nothing dot-sourced.
& {
param([bool]$InjectFailure)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$id = [Guid]::NewGuid().ToString('N').Substring(0, 12)
$boundary = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) "kmg-own-$id"))
$keyPath = "Software\KmgOwnerFixture-$id"
$sourceScripts = Split-Path -Parent $PSScriptRoot
$scripts = Join-Path $boundary 'scripts'
$install = Join-Path $boundary 'game'
$state = Join-Path $boundary 'state'
$evidence = Join-Path $boundary 'evidence'
$backups = Join-Path $boundary 'backups'
$paramsPath = Join-Path $install 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
$count = @{ passes = 0 }
# Shared with the stand-in for the game, which is called from here.
$kmgOwn = @{ Trace = 0; Deployed = 0; Competitor = $null; Mode = $null; Staged = $null; Held = $null; Pending = $null; Newer = $null; Params = $paramsPath; Lock = (Join-Path $state 'compatibility.lock') }
$newerParams = [Text.Encoding]::UTF8.GetBytes('<Param><LastUpdateCheck>2026-12-29T09:30:00</LastUpdateCheck><ModParams><Mod Id="OwnersNewMod" Enabled="true" /></ModParams></Param>')
# What someone else does while the profile is being entered, and how that entry then goes on.
$kmgOwn.Edit = {
    [IO.File]::WriteAllBytes($kmgOwn.Params, $newerParams)
    Use-Key { param($key) $key.SetValue('Height', 900, 'DWord'); $key.SetValue('owner_new', 'later', 'String') }
    $kmgOwn.Newer = Get-SettingsText
    if ($kmgOwn.Mode -ceq 'entry-fails') { throw 'Injected entry failure.' }
    if ($kmgOwn.Mode -ceq 'entry-taken') { [IO.File]::WriteAllText($kmgOwn.Lock, 'another-owner') }
    # Another wrapper takes the short lease, backs up, and gives the lease back with its receipt still pending.
    if ($kmgOwn.Mode -clike 'entry-other-*') { & $competitor ($kmgOwn.Mode -replace '^entry-other-'); $kmgOwn.Competitor = Get-ReceiptsText }
    if ($kmgOwn.Mode -ceq 'entry-intake-fails') { $kmgOwn.Held = [IO.File]::Open($kmgOwn.Params, 'Open', 'Read', 'None') }
}
function Assert-True([bool]$Condition, [string]$Label) {
    if (-not $Condition) { throw "Owner configuration predicate failed: $Label" }
    $count.passes++
}
# The repository's process-observation seam: a game another session has open on
# this machine must neither be seen nor touched here. Everything called from here sees it.
function Get-Process {
    [CmdletBinding()]param([string]$Name, [int]$Id)
    if ($Name -ceq 'Kingmaker') { return }
    Microsoft.PowerShell.Management\Get-Process @PSBoundParameters
}
function Write-Fixture([string]$Name, [string]$Text) { [IO.File]::WriteAllText((Join-Path $scripts $Name), $Text) }
function Use-Key([scriptblock]$Action) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($keyPath)
    try { & $Action $key } finally { $key.Dispose() }
}
# Windows itself refuses writes to this test's own key; reading still works.
function Set-KeyDenied([bool]$Denied) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($keyPath, [Microsoft.Win32.RegistryKeyPermissionCheck]::ReadWriteSubTree,
        [Security.AccessControl.RegistryRights]'ReadPermissions, ChangePermissions')
    if ($null -eq $key) { return }
    try {
        $acl = $key.GetAccessControl()
        $rule = [Security.AccessControl.RegistryAccessRule]::new([Security.Principal.WindowsIdentity]::GetCurrent().User,
            [Security.AccessControl.RegistryRights]::SetValue, [Security.AccessControl.AccessControlType]::Deny)
        if ($Denied) { $acl.AddAccessRule($rule) } else { [void]$acl.RemoveAccessRule($rule) }
        $key.SetAccessControl($acl)
    } finally { $key.Dispose() }
}
# Names, kinds and data by their UTF-16 bytes, in one ASCII digest: no comparison here depends on a language.
function Get-TextBytes([string]$Text) { return [BitConverter]::ToString([Text.Encoding]::Unicode.GetBytes($Text)) }
function Get-SettingsText {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($keyPath, $false)
    try {
        [string[]]$rows = @(foreach ($name in $key.GetValueNames()) {
            $value = $key.GetValue($name, $null, 'DoNotExpandEnvironmentNames')
            $data = if ($value -is [byte[]]) { [BitConverter]::ToString($value) } else { @($value | ForEach-Object { Get-TextBytes ([string]$_) }) -join ',' }
            "$(Get-TextBytes $name)|$($key.GetValueKind($name))|$data" })
    } finally { $key.Dispose() }
    [Array]::Sort($rows, [StringComparer]::Ordinal)
    return "$($rows.Count):" + [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::ASCII.GetBytes($rows -join "`n")))
}
function Get-ReceiptsText {
    return @(Get-ChildItem -LiteralPath $backups -Recurse -File | Sort-Object FullName | ForEach-Object { $_.FullName + ':' + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n"
}
function Get-ModsText {
    $mods = Join-Path $install 'Mods'
    return @(Get-ChildItem -LiteralPath $mods -Recurse -File | Sort-Object FullName |
        ForEach-Object { $_.FullName + ':' + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n"
}
$intakeParams = [Text.UTF8Encoding]::new($true).GetBytes("<Param>`r`n  <LastUpdateCheck>2026-12-29T09:00:00</LastUpdateCheck>`r`n  <ModParams>`r`n" +
    "    <Mod Id=`"KingmakerGunslinger`" Enabled=`"true`" />`r`n    <Mod Id=`"SomeOtherMod`" Enabled=`"false`" />`r`n  </ModParams>`r`n</Param>`r`n")
# One word in its two spellings, which Windows PowerShell's own comparison takes for the same.
$composed = "caf$([char]0xE9)"; $decomposed = "cafe$([char]0x301)"
function Reset-Case {
    foreach ($path in @($install, $state, $evidence, $backups)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force } }
    Set-KeyDenied $false
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath, $false)
    New-Item -ItemType Directory -Force -Path $state, $evidence, (Split-Path $paramsPath), (Join-Path $install 'Mods\KingmakerGunslinger'), (Join-Path $install 'Mods\SomeOtherMod') | Out-Null
    'game' | Set-Content (Join-Path $install 'Kingmaker.exe')
    'assembly' | Set-Content (Join-Path $install 'Kingmaker_Data\Managed\Assembly-CSharp.dll')
    '{"Id":"KingmakerGunslinger","Version":"0.0.1"}' | Set-Content (Join-Path $install 'Mods\KingmakerGunslinger\Info.json')
    'owner file' | Set-Content (Join-Path $install 'Mods\SomeOtherMod\kept.txt')
    [IO.File]::WriteAllBytes($paramsPath, $intakeParams)
    Use-Key { param($key)
        $key.SetValue('ScreenResolution', 8, 'DWord'); $key.SetValue('Height', 1080, 'DWord')
        $key.SetValue('session_count', [byte[]]@(49, 50, 0), 'Binary'); $key.SetValue('owner_text', "$composed $([char]0xB7) $([char]0x416)", 'String') }
    $kmgOwn.Trace = 0; $kmgOwn.Deployed = 0; $kmgOwn.Competitor = $null; $kmgOwn.Mode = $null; $kmgOwn.Staged = $null; $kmgOwn.Pending = $null; $kmgOwn.Newer = $null
}
# One call of the actual runner. The output is what a caller would take as the verdict.
function Invoke-Case([string[]]$Scenario, [string]$Mode, [string]$StateRoot = $state) {
    $kmgOwn.Mode = $Mode
    $result = $null; $message = $null
    try {
        $result = @(& (Join-Path $scripts 'compatibility\Invoke-KingmakerCompatibilityProfile.ps1') -ProfileId gunslinger-only `
            -Scenario $Scenario -ReuseInstalledArtifact -PackagePath $package -StateRoot $StateRoot -Confirm:$false 6>$null) |
            Where-Object { $_ -is [psobject] -and $_.PSObject.Properties['restorationVerified'] -and $_.PSObject.Properties['runtimeResults'] }
    } catch { $message = $_.Exception.Message }
    finally { if ($kmgOwn.Held) { $kmgOwn.Held.Dispose(); $kmgOwn.Held = $null } }
    return [pscustomobject]@{ receipt = $result; error = $message }
}
function Test-ParamsBack { return [Convert]::ToBase64String([IO.File]::ReadAllBytes($paramsPath)) -ceq [Convert]::ToBase64String($intakeParams) }
function Test-ParamsNewer { return [Convert]::ToBase64String([IO.File]::ReadAllBytes($paramsPath)) -ceq [Convert]::ToBase64String($newerParams) }
function Get-Pending([string]$Part) { return @(& $query "Get-KmgPending${Part}Receipts" @($backups)) }
function Test-NothingStaged { return $kmgOwn.Trace -eq 0 -and $kmgOwn.Deployed -eq 0 -and @(Get-ChildItem -LiteralPath $state -Directory -Filter 'compat-*').Count -eq 0 }
function Test-LockFree { return -not (Test-Path -LiteralPath (Join-Path $state 'compatibility.lock')) }

try {
    New-Item -ItemType Directory -Force -Path (Join-Path $scripts 'compatibility'), (Join-Path $boundary 'compatibility') | Out-Null
    foreach ($file in @(Get-ChildItem -LiteralPath $sourceScripts -Filter *.ps1 -File) + @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.ps1 -File)) {
        if ($file.Name -notlike '*common.ps1' -and $file.Name -cnotin @('FeatureModuleCatalog.ps1', 'Invoke-KingmakerCompatibilityProfile.ps1',
            'Enter-KingmakerCompatibilityProfile.ps1', 'Restore-KingmakerCompatibilityProfile.ps1', 'Restore-OwnerGameSettings.ps1')) { continue }
        $text = [IO.File]::ReadAllText($file.FullName)
        foreach ($pair in @(@('C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker', $install),
            @('C:\Dev\KingmakerGunslingerLab\runtime-backups\umm-params', $backups), @('C:\Dev\KingmakerGunslingerLab\runtime-evidence', $evidence),
            @('C:\Dev\KingmakerGunslingerLab\compatibility-state', $state), @('C:/Dev/KingmakerGunslingerLab/compatibility-state', $state),
            @('Software\Owlcat Games\Pathfinder Kingmaker', $keyPath),
            @('LocalLow\Owlcat Games', "LocalLow\KmgOwnerFixture-$id"), @('C:\Dev\KingmakerGunslingerLab', (Join-Path $boundary 'lab')),
            @('C:/Dev/KingmakerGunslingerLab', (Join-Path $boundary 'lab')))) {
            $text = [regex]::Replace($text, [regex]::Escape($pair[0]), $pair[1].Replace('$', '$$'), 'IgnoreCase') }
        if ($text -match 'Owlcat Games\\|Program Files \(x86\)\\Steam\\steamapps|Dev[\\/]KingmakerGunslingerLab') { throw "A live path is left in the fixture copy of $($file.Name)." }
        if ($file.Name -ceq 'Enter-KingmakerCompatibilityProfile.ps1') {
            # The moment between the runner's own checks and the profile's lock.
            $start = '$ErrorActionPreference = ''Stop'''
            if (-not $text.Contains($start)) { throw 'The profile entry has no place for the change in between.' }
            $text = $text.Replace($start, $start + "`nif (`$kmgOwn.Mode -clike 'entry-*') { & `$kmgOwn.Edit }")
        }
        $relative = if ($file.DirectoryName -ceq $PSScriptRoot) { 'compatibility\' + $file.Name } else { $file.Name }
        Write-Fixture $relative $text
    }
    Copy-Item (Join-Path $sourceScripts '..\compatibility\*.json') (Join-Path $boundary 'compatibility')
    '{"Id":"KingmakerGunslinger","Version":"0.0.150"}' | Set-Content (Join-Path $boundary 'Info.json')
    $packageSource = Join-Path $boundary 'package\KingmakerGunslinger'
    New-Item -ItemType Directory -Path $packageSource | Out-Null
    Copy-Item (Join-Path $boundary 'Info.json') $packageSource
    'candidate' | Set-Content (Join-Path $packageSource 'KingmakerGunslinger.dll')
    $package = Join-Path $boundary 'candidate.zip'
    Compress-Archive -LiteralPath $packageSource -DestinationPath $package
    [IO.File]::AppendAllText((Join-Path $scripts 'RuntimeHarness.Common.ps1'), @'

function Get-KmgGitState($RepositoryRoot) { [pscustomobject]@{ Commit = 'fixture'; Status = @() } }
function Get-KmgSourceStateFingerprint($RepositoryRoot) { 'fixture-source' }
function Read-KmgBuildLocalManifest($PackagePath, $RepositoryRoot) { [pscustomobject]@{ commit = 'fixture'; sourceStateSha256 = 'fixture-source'; packageSha256 = 'fixture'; dllSha256 = 'fixture'; dllMvid = 'fixture' } }
'@)
    Write-Fixture 'Deploy-Local.ps1' '[CmdletBinding(SupportsShouldProcess=$true)] param($PackagePath,$LiveModDirectory,$RuntimeLease,[switch]$PassThru) $kmgOwn.Deployed++; if ($PassThru) { "deployment" }'
    Write-Fixture 'compatibility\Collect-KmgCompatibilityAttributionLog.ps1' 'param($EvidenceDirectory,$ConfigurationId,$KingmakerInstallDir) [pscustomobject]@{rawLogSha256="x";summaryPath="x";summarySha256="x"}'
    # What a game start does to the owner's configuration, and then one fault.
    Write-Fixture 'Invoke-KingmakerRuntimeTest.ps1' (@'
[CmdletBinding()] param($Scenario,[Parameter(ValueFromRemainingArguments=$true)]$Rest)
$kmgOwn.Trace++
$kmgOwn.Pending = @(Get-ChildItem -LiteralPath '@backups@' -Recurse -File -Filter 'game-settings-receipt.json' -ErrorAction SilentlyContinue |
    Where-Object { (Get-Content -Raw -LiteralPath $_.FullName | ConvertFrom-Json).state -ceq 'pending' }).Count
$key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('@key@', $true)
if ($kmgOwn.Mode -ceq 'settings-spelling') { $key.SetValue('owner_text', $key.GetValue('owner_text').Replace($composed, $decomposed), 'String'); $key.Dispose(); Set-KeyDenied $true; return }
if ($kmgOwn.Mode -ceq 'settings-odd') { $key.SetValue('half', [string][char]0xD800, 'String'); $key.SetValue($decomposed, 'extra', 'String') }
$settingsFile = '@install@\Mods\KingmakerGunslinger\FeatureModules.json'
if (Test-Path -LiteralPath $settingsFile) { $kmgOwn.Staged = [IO.File]::ReadAllText($settingsFile) | ConvertFrom-Json }
[IO.File]::WriteAllText('@params@', '<Param><LastUpdateCheck>2026-12-29T10:00:00</LastUpdateCheck><ModParams><Mod Id="KingmakerGunslinger" Enabled="true" /></ModParams></Param>')
$key.SetValue('ScreenResolution', 0, 'DWord'); $key.SetValue('Height', 1200, 'DWord'); $key.SetValue('session_count', [byte[]]@(49, 51, 0), 'Binary')
$key.SetValue('written_by_game', 'new', 'String')
if ($kmgOwn.Mode -ceq 'settings-fault') { $key.CreateSubKey('unexpected').Dispose() }
$key.Dispose()
if ($kmgOwn.Mode -ceq 'settings-denied') { Set-KeyDenied $true }
if ($kmgOwn.Mode -ceq 'params-fault') { $kmgOwn.Held = [IO.File]::Open('@params@', 'Open', 'Read', 'None') }
if ($kmgOwn.Mode -ceq 'mods-fault') {
    Get-ChildItem -LiteralPath '@install@' -Directory -Filter 'Mods.kmg-compat-*.original' | ForEach-Object { 'damaged' | Set-Content (Join-Path $_.FullName 'SomeOtherMod\kept.txt') }
}
if ($kmgOwn.Mode -ceq 'game-fault') { throw 'Injected game failure.' }
$directory = Join-Path '@evidence@' ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $directory | Out-Null
@{ scenario = $Scenario; status = 'PASS'; runId = 'fixture-run' } | ConvertTo-Json | Set-Content (Join-Path $directory 'runtime-result.json')
'@).Replace('@install@', $install).Replace('@params@', $paramsPath).Replace('@key@', $keyPath).Replace('@evidence@', $evidence).Replace('@backups@', $backups)

    # Asks the shared scripts something in a script scope of its own.
    Write-Fixture 'Query.ps1' "param([string]`$Name, [object[]]`$Values)`n. (Join-Path `$PSScriptRoot 'compatibility\OwnerConfiguration.Common.ps1')`n& `$Name @Values"
    $query = Join-Path $scripts 'Query.ps1'
    # A second wrapper with a real lease and real receipts: the Params.xml one, or that of the settings alone.
    Write-Fixture 'Competitor.ps1' (@'
param([string]$Part)
. (Join-Path $PSScriptRoot 'compatibility\OwnerConfiguration.Common.ps1')
$live = '@install@\Mods\KingmakerGunslinger'
$scope = Enter-KmgRuntimeLease -Purpose 'another wrapper' -StateRoot '@state@'
try {
    if ($Part -ceq 'params') { [void](Backup-KmgUmmParams -ParamsPath (Get-KmgUmmParamsPath $live) -BackupRoot '@backups@' -OwnerLease $scope.Lease -Owner 'another wrapper') }
    else {
        $protection = Enter-KmgOwnerConfigurationProtection -LiveModDirectory $live -ProfileLease $scope.Lease -BackupRoot '@backups@' -SettingsKeyPath '@key@' -Owner 'another wrapper'
        if (-not (Complete-KmgUmmParamsProtection -Receipt $protection.ummReceipt -ParentLease $scope.Lease).verified) { throw 'The competitor could not finish its Params.xml part.' }
    }
} finally { Exit-KmgRuntimeLease $scope }
'@).Replace('@install@', $install).Replace('@state@', $state).Replace('@backups@', $backups).Replace('@key@', $keyPath)
    $competitor = Join-Path $scripts 'Competitor.ps1'
    $recovery = Join-Path $scripts 'compatibility\Restore-OwnerGameSettings.ps1'
    $runnerText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Invoke-KingmakerCompatibilityProfile.ps1'))
    $protectedNames = @('disposable-bodyguard-feats', 'disposable-bodyguard-feats-disabled', 'disposable-brown-fur-player-intent',
        'disposable-brown-fur-share-targeting', 'disposable-elemental-nereid')
    foreach ($name in $protectedNames) {
        Assert-True ((& $query Test-KmgOwnerConfigurationProtected @(, @('mod-load-smoke', $name))) -and $runnerText.Contains("        '$name',")) "$name is selectable and protected, also in a mixed run"
    }

    if ($InjectFailure) { Reset-Case; throw 'Injected fixture failure.' }

    # A pass. Unrelated Params.xml entries, the display setting and the game's own new value are all as before.
    foreach ($name in $protectedNames) {
        Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
        $case = Invoke-Case $name 'pass'
        Assert-True ($null -eq $case.error -and @($case.receipt).Count -eq 1 -and $kmgOwn.Trace -eq 1 -and $kmgOwn.Deployed -eq 2 -and $kmgOwn.Pending -eq 1) "$name passes once, its obligation recorded before the game starts ($($case.error))"
        $owner = $case.receipt.ownerConfiguration
        Assert-True ($owner.verified -and $owner.settings.disposition -ceq 'restored' -and $owner.umm.disposition -ceq 'restored') "$name reports both parts restored"
        Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) "$name leaves the owner's configuration exactly as it was"
        if ($name -ceq 'disposable-bodyguard-feats-disabled') {
            $on = @($kmgOwn.Staged.PSObject.Properties | Where-Object { $_.Value -is [bool] -and $_.Value }).Count
            Assert-True (-not $kmgOwn.Staged.'bodyguard-feats' -and $on -eq 13 -and -not (Test-Path (Join-Path $install 'Mods\KingmakerGunslinger\FeatureModules.json'))) 'the disabled control starts with only that module off'
        }
    }
    $recorded = Get-Content -Raw -LiteralPath $owner.settings.intakePath | ConvertFrom-Json
    Assert-True (@($recorded).Count -eq 4 -and ($recorded | Where-Object name -ceq 'Height').value -eq 1080) 'the settings intake is on disk'

    # The game run fails: its own error is what the caller sees, and everything is back.
    Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'game-fault'
    Assert-True ($case.error -ceq 'Injected game failure.' -and $null -eq $case.receipt) 'a failed run keeps its own error'
    Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'a failed run leaves the owner''s configuration exactly as it was'

    # Params.xml cannot be written back: no verdict, the other parts are back, the copy is kept and the next run is refused.
    Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-brown-fur-player-intent' 'params-fault'
    Assert-True ($null -eq $case.receipt -and $case.error -like '*UMM Params.xml*Restore-UmmParams.ps1*') 'an unrestored Params.xml gives no successful verdict'
    Assert-True ((Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'the settings and the Mods tree still come back'
    $pending = @(& $query Get-KmgPendingUmmParamsReceipts @($backups))
    Assert-True ($pending.Count -eq 1 -and [Convert]::ToBase64String([IO.File]::ReadAllBytes($pending[0].backupPath)) -ceq [Convert]::ToBase64String($intakeParams)) 'the exact copy and its pending receipt are kept'
    $case = Invoke-Case 'disposable-brown-fur-player-intent' 'pass'
    Assert-True ($case.error -like '*still pending restoration*' -and $kmgOwn.Trace -eq 1 -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'the next run is refused before staging'

    # Someone changes both while the profile is being entered: the newer values are what stays, however the entry ends.
    Reset-Case; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'entry-edit'
    Assert-True ($null -eq $case.error -and $case.receipt.ownerConfiguration.verified -and $kmgOwn.Trace -eq 1) "a change during the entry does not stop the run ($($case.error))"
    Assert-True ((Test-ParamsNewer) -and (Get-SettingsText) -ceq $kmgOwn.Newer) 'the run puts back the newer values, not older ones'
    Assert-True ((Get-ModsText) -ceq $mods -and (Test-LockFree) -and @(Get-Pending 'OwnerSettings').Count -eq 0 -and @(Get-Pending 'UmmParams').Count -eq 0) 'and nothing stays pending'
    foreach ($entry in @(@('entry-fails', 'Injected entry failure.'), @('entry-taken', '*lock already exists*'), @('entry-intake-fails', '*Params.xml*'))) {
        Reset-Case; $mods = Get-ModsText
        $case = Invoke-Case 'disposable-bodyguard-feats' $entry[0]
        Assert-True ($null -eq $case.receipt -and $case.error -like $entry[1] -and $kmgOwn.Trace -eq 0) "$($entry[0]): the run ends without a game ($($case.error))"
        Assert-True ((Test-ParamsNewer) -and (Get-SettingsText) -ceq $kmgOwn.Newer) "$($entry[0]): the newer values stay"
        Assert-True ((Get-ModsText) -ceq $mods -and @(Get-Pending 'OwnerSettings').Count -eq 0 -and @(Get-Pending 'UmmParams').Count -eq 0) "$($entry[0]): the Mods are back and nothing is pending"
        Assert-True ($(if ($entry[0] -ceq 'entry-taken') { [IO.File]::ReadAllText($kmgOwn.Lock) -ceq 'another-owner' } else { Test-LockFree })) "$($entry[0]): the lock is as its owner needs it"
    }

    # Another wrapper's backup appears between the runner's first checks and its lock, and its lease is already over: refused
    # under the lock, before the Mods tree is moved or anything is deployed.
    foreach ($other in @(@('params', 'UmmParams', 'OwnerSettings'), @('settings', 'OwnerSettings', 'UmmParams'))) {
        Reset-Case; $mods = Get-ModsText
        $case = Invoke-Case 'disposable-bodyguard-feats' "entry-other-$($other[0])"
        Assert-True ($null -eq $case.receipt -and $case.error -like '*still pending restoration*' -and (Test-NothingStaged)) "another wrapper's pending $($other[0]) receipt is refused before staging ($($case.error))"
        Assert-True (@(Get-Pending $other[1]).Count -eq 1 -and @(Get-Pending $other[2]).Count -eq 0 -and (Get-ReceiptsText) -ceq $kmgOwn.Competitor) "$($other[0]): its receipt and copy are untouched"
        Assert-True ((Test-ParamsNewer) -and (Get-SettingsText) -ceq $kmgOwn.Newer -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) "$($other[0]): the configuration, the Mods and the lock are as they were"
    }

    # The same word in its other spelling is a change: it stays pending until the exact one is back.
    Reset-Case; $settings = Get-SettingsText
    Assert-True ($composed -ceq $decomposed -and -not [string]::Equals($composed, $decomposed, 'Ordinal')) 'the two spellings differ, and only an ordinal comparison sees it'
    $case = Invoke-Case 'disposable-bodyguard-feats' 'settings-spelling'
    $pending = @(Get-Pending 'OwnerSettings')
    Assert-True ($null -eq $case.receipt -and $case.error -like '*native game settings*' -and $pending.Count -eq 1 -and $pending[0].lastObservedSha256 -and
        $pending[0].lastObservedSha256 -cne $pending[0].intakeSha256) "another spelling is not taken for the recorded one ($($case.error))"
    Set-KeyDenied $false
    & $recovery -Confirm:$false 6>$null
    $cleared = Get-Content -Raw -LiteralPath $pending[0].receiptPath | ConvertFrom-Json
    Assert-True ((Get-SettingsText) -ceq $settings -and $cleared.state -ceq 'restored' -and $cleared.lastObservedSha256 -ceq $cleared.intakeSha256) 'recovery puts the recorded spelling back'

    # What the game leaves behind has no exact form, and one new name is another spelling of the owner's: all of it goes.
    Reset-Case; Use-Key { param($key) $key.SetValue($composed, 'owner', 'String') }; $settings = Get-SettingsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'settings-odd'
    Assert-True ($null -eq $case.error -and $case.receipt.ownerConfiguration.settings.disposition -ceq 'restored' -and (Get-SettingsText) -ceq $settings) "values without an exact form are removed ($($case.error))"

    # A key without any value is an intake like every other.
    foreach ($mode in 'pass', 'settings-denied') {
        Reset-Case; Use-Key { param($key) foreach ($name in $key.GetValueNames()) { $key.DeleteValue($name) } }; $settings = Get-SettingsText
        $case = Invoke-Case 'disposable-bodyguard-feats' $mode
        Assert-True (($null -eq $case.error) -eq ($mode -ceq 'pass') -and $kmgOwn.Trace -eq 1 -and @(Get-Pending 'OwnerSettings').Count -eq [int]($mode -cne 'pass')) "an empty key, $mode ($($case.error))"
        if ($mode -cne 'pass') { Set-KeyDenied $false; & $recovery -Confirm:$false 6>$null }
        Assert-True ($settings -clike '0:*' -and (Get-SettingsText) -ceq $settings -and @(Get-Pending 'OwnerSettings').Count -eq 0) "an empty key is empty again, $mode"
    }
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($null -eq $case.error -and (Get-SettingsText) -ceq $settings) "and a run is admitted again ($($case.error))"

    # A value that could not be put back exactly is refused before staging.
    Reset-Case; Use-Key { param($key) $key.SetValue('half', [string][char]0xD800, 'String') }; $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($null -eq $case.receipt -and $case.error -and (Test-NothingStaged) -and -not (Test-Path -LiteralPath $backups) -and (Get-SettingsText) -ceq $settings -and
        (Get-ModsText) -ceq $mods -and (Test-ParamsBack) -and (Test-LockFree)) "a text with half a character is refused ($($case.error))"
    foreach ($row in @([pscustomobject]@{ name = 'wide'; kind = 'DWord'; value = [long]5 }), @([pscustomobject]@{ name = 'odd'; kind = 'Unknown'; value = [byte[]]@(1) }), @($null)) {
        $refused = try { [void](& $query ConvertTo-KmgOwnerSettingsText @(, @($row))); $null } catch { $_.Exception.Message }
        Assert-True ($refused -like '*cannot be recorded exactly*') "a value of a shape the registry would not give back is refused ($refused)"
    }

    # The registry refuses every write while the changed values can still be read. The rest comes back, and the next run
    # is refused, also when writing works again, until the settings are verified as recovered.
    foreach ($changedLater in $false, $true) {
        Reset-Case
        Use-Key { param($key) $key.SetValue('many', [string[]]@('a', $decomposed, $composed), 'MultiString'); $key.SetValue('big', 5000000000, 'QWord')
            $key.SetValue('empty', [byte[]]@(), 'Binary'); $key.SetValue('place', '%TEMP%\x', 'ExpandString'); $key.SetValue('minus', -1, 'DWord')
            $key.SetValue($composed, 1, 'DWord'); $key.SetValue($decomposed, 2, 'DWord'); $key.SetValue('', 'default', 'String')
            $key.SetValue('nothing', [string[]]@(), 'MultiString'); $key.SetValue('gaps', [string[]]@('', 'x', ''), 'MultiString'); $key.SetValue('untyped', [byte[]]@(7, 0), 'None') }
        $settings = Get-SettingsText; $mods = Get-ModsText
        $case = Invoke-Case 'disposable-brown-fur-share-targeting' 'settings-denied'
        Assert-True ($null -eq $case.receipt -and $case.error -like '*native game settings*Restore-OwnerGameSettings.ps1*') "refused writes give no successful verdict ($($case.error))"
        Assert-True ((Test-ParamsBack) -and (Get-ModsText) -ceq $mods -and (Test-LockFree) -and (Get-SettingsText) -cne $settings) 'Params.xml and the Mods tree come back, the settings do not'
        $pending = @(Get-Pending 'OwnerSettings')
        Assert-True ($pending.Count -eq 1 -and $pending[0].attempts -eq 2 -and $pending[0].lastError -and
            (Get-FileHash -LiteralPath $pending[0].intakePath).Hash -ceq $pending[0].intakeSha256) 'the exact intake and its pending receipt are kept after both attempts'
        $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
        Assert-True ($case.error -like '*still pending restoration*' -and $kmgOwn.Trace -eq 1 -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'the next run is refused while writes fail'
        Set-KeyDenied $false; $left = Get-SettingsText
        $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
        Assert-True ($case.error -like '*still pending restoration*' -and $kmgOwn.Trace -eq 1 -and (Get-SettingsText) -ceq $left -and
            @(Get-ChildItem -LiteralPath $state -Directory -Filter 'compat-*').Count -eq 1) 'and also when they work again, before anything is staged'
        [IO.File]::WriteAllText($kmgOwn.Lock, 'another-owner')
        $refused = try { & $recovery -Confirm:$false 6>$null; $null } catch { $_.Exception.Message }
        Assert-True ($refused -like '*lock already exists*' -and (Get-SettingsText) -ceq $left -and [IO.File]::ReadAllText($kmgOwn.Lock) -ceq 'another-owner') 'recovery respects another owner''s lock'
        Remove-Item -LiteralPath $kmgOwn.Lock
        if ($changedLater) {
            Use-Key { param($key) $key.SetValue('Height', 777, 'DWord') }; $left = Get-SettingsText
            $refused = try { & $recovery -Confirm:$false 6>$null; $null } catch { $_.Exception.Message }
            Assert-True ($refused -like '*may be newer*' -and (Get-SettingsText) -ceq $left -and @(Get-Pending 'OwnerSettings').Count -eq 1 -and (Test-LockFree)) 'recovery leaves values alone that changed later'
        }
        & $recovery -Confirm:$false -OverwriteNewerValues:$changedLater 6>$null
        Assert-True ((Get-SettingsText) -ceq $settings -and @(Get-Pending 'OwnerSettings').Count -eq 0 -and (Test-LockFree)) 'recovery puts the recorded intake back, every kind of value included, and clears the receipt'
        $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
        Assert-True ($null -eq $case.error -and $kmgOwn.Trace -eq 2 -and (Get-SettingsText) -ceq $settings) "after a verified recovery a run is admitted again ($($case.error))"
    }

    # A summoning review restores the game settings from a copy of its own: not together with a protected run.
    Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case @('disposable-bodyguard-feats', 'observe-expanded-summoning-sprint26-native-inputs') 'pass'
    Assert-True ($case.error -like '*cannot be combined with a summoning review*' -and $kmgOwn.Trace -eq 0 -and (Get-SettingsText) -ceq $settings -and
        (Get-ModsText) -ceq $mods -and (Test-LockFree) -and -not (Test-Path -LiteralPath $backups)) 'such a mixed run is refused before anything changes'

    # The game settings cannot be put back.
    Reset-Case; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-brown-fur-share-targeting' 'settings-fault'
    Assert-True ($null -eq $case.receipt -and $case.error -like '*native game settings*intake kept at*') 'unrestored game settings give no successful verdict'
    Assert-True ((Test-ParamsBack) -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'Params.xml and the Mods tree still come back'

    # The Mods tree cannot be verified: its lock stays, and the owner's configuration is back all the same.
    Reset-Case; $settings = Get-SettingsText
    $case = Invoke-Case 'disposable-elemental-nereid' 'mods-fault'
    Assert-True ($null -eq $case.receipt -and $case.error -like '*Compatibility restoration failed closed*' -and -not (Test-LockFree)) 'an unverified Mods tree gives no successful verdict'
    Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings) 'the owner''s configuration does not depend on the Mods restoration'

    # Refusals before staging: no intake, or a profile that cannot be entered.
    Reset-Case; $mods = Get-ModsText
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath)
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($case.error -like '*game-settings key is missing*' -and $kmgOwn.Trace -eq 0 -and (Get-ModsText) -ceq $mods -and (Test-ParamsBack) -and (Test-LockFree)) 'a missing settings intake refuses before staging'
    Reset-Case; Remove-Item -LiteralPath (Join-Path $install 'Kingmaker.exe'); $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($case.error -like '*install identity file is missing*' -and $kmgOwn.Trace -eq 0 -and (Get-ModsText) -ceq $mods) 'a profile that cannot be entered starts nothing'
    Assert-True (@(& $query Get-KmgPendingUmmParamsReceipts @($backups)).Count -eq 0 -and (Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Test-LockFree)) 'and leaves no pending receipt'

    # A name in another letter case would miss the exact rules: refused, alone and in a mixed run.
    foreach ($names in @(@('Disposable-Bodyguard-Feats'), @('disposable-bodyguard-feats-Disabled'), @('DISPOSABLE-ELEMENTAL-NEREID'),
        @('mod-load-smoke', 'disposable-elemental-Nereid'), @('Mod-Load-Smoke'))) {
        Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
        $case = Invoke-Case $names 'pass'
        Assert-True ($case.error -like '*exact, also in letter case*' -and $null -eq $case.receipt -and $kmgOwn.Trace -eq 0) "$($names -join '+') is refused"
        Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree) -and
            -not (Test-Path -LiteralPath $backups)) "$($names -join '+') changes nothing"
    }

    # Another coordination root would not see who holds the installation: refused before anything is written.
    Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
    $lock = Join-Path $state 'compatibility.lock'; $foreign = Join-Path $boundary 'foreign-state'
    [IO.File]::WriteAllText($lock, 'another-owner')
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass' $foreign
    Assert-True ($case.error -like '*state root must be exact*' -and $null -eq $case.receipt -and $kmgOwn.Trace -eq 0) 'another coordination root is refused'
    Assert-True ([IO.File]::ReadAllText($lock) -ceq 'another-owner' -and @(Get-ChildItem -LiteralPath $state).Count -eq 1 -and -not (Test-Path -LiteralPath $foreign) -and
        -not (Test-Path -LiteralPath $backups) -and (Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods) 'and nothing is written, the other owner''s lock included'
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($case.error -like '*lock already exists*' -and $kmgOwn.Trace -eq 0 -and [IO.File]::ReadAllText($lock) -ceq 'another-owner' -and
        -not (Test-Path -LiteralPath $backups) -and (Get-ModsText) -ceq $mods) 'the held installation is refused in the right root too'

    # Selections from before this protection keep their own behaviour.
    Reset-Case
    $case = Invoke-Case 'mod-load-smoke' 'pass'
    Assert-True ($null -eq $case.error -and $null -eq $case.receipt.ownerConfiguration -and -not (Test-Path -LiteralPath $backups)) 'an existing selection still runs without it'
    Write-Host "Owner configuration protection tests PASS=$($count.passes); no installed file, live setting or game touched."
} finally {
    if ($kmgOwn.Held) { $kmgOwn.Held.Dispose() }
    Set-KeyDenied $false
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath, $false)
    if (Test-Path -LiteralPath $boundary) { Remove-Item -LiteralPath $boundary -Recurse -Force }
}
} ($args.Count -eq 1)
