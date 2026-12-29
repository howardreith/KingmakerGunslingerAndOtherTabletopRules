<# Offline test of the owner-configuration protection. Runs the actual profile
   runner, its actual Mods transaction, runtime leases and Params.xml receipts
   in a temporary game folder and a temporary registry key of its own. Only the
   build checks, the deployment and the game itself are fixtures. Never touches
   the installed game, its settings key or its backups, and starts nothing. #>
[CmdletBinding()]
# InjectFailure fails on purpose once everything is set up; for Test-OwnerConfigurationFixtureCleanup.ps1.
# FixtureOf is set by this script itself: the process that started the fixture.
param([switch]$InjectFailure, [int]$FixtureOf)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($FixtureOf -eq 0) {
    # The fixture hides any running game from its own checks. It does that in a
    # process of its own, so the caller's commands are never replaced at all.
    $arguments = @('-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath, '-FixtureOf', $PID)
    if ($InjectFailure) { $arguments += '-InjectFailure' }
    $lines = @(& "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" @arguments)
    if ($LASTEXITCODE -ne 0) { throw $(if ($lines.Count -gt 0) { [string]$lines[-1] } else { 'The fixture process ended without a result.' }) }
    Write-Host $lines[-1]
    return
}
if ($FixtureOf -eq $PID) { throw 'The fixture must run in a process of its own.' }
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
$script:passes = 0
$failure = $null
$global:KmgOwnHeld = $null
function Assert-True([bool]$Condition, [string]$Label) {
    if (-not $Condition) { throw "Owner configuration predicate failed: $Label" }
    $script:passes++
}
# The repository's process-observation seam: a game another session has open on
# this machine must neither be seen nor touched here.
function global:Get-Process {
    [CmdletBinding()]param([string]$Name, [int]$Id)
    if ($Name -ceq 'Kingmaker') { return }
    Microsoft.PowerShell.Management\Get-Process @PSBoundParameters
}
function Write-Fixture([string]$Name, [string]$Text) { [IO.File]::WriteAllText((Join-Path $scripts $Name), $Text) }
function Use-Key([scriptblock]$Action) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($keyPath)
    try { & $Action $key } finally { $key.Dispose() }
}
function Get-SettingsText {
    $rows = Use-Key { param($key) foreach ($name in ($key.GetValueNames() | Sort-Object)) {
        $value = $key.GetValue($name); "$name|$($key.GetValueKind($name))|$(if ($value -is [byte[]]) { [Convert]::ToBase64String($value) } else { $value })" } }
    return $rows -join "`n"
}
function Get-ModsText {
    $mods = Join-Path $install 'Mods'
    return @(Get-ChildItem -LiteralPath $mods -Recurse -File | Sort-Object FullName |
        ForEach-Object { $_.FullName + ':' + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n"
}
$intakeParams = [Text.UTF8Encoding]::new($true).GetBytes("<Param>`r`n  <LastUpdateCheck>2026-12-29T09:00:00</LastUpdateCheck>`r`n  <ModParams>`r`n" +
    "    <Mod Id=`"KingmakerGunslinger`" Enabled=`"true`" />`r`n    <Mod Id=`"SomeOtherMod`" Enabled=`"false`" />`r`n  </ModParams>`r`n</Param>`r`n")
function Reset-Case {
    foreach ($path in @($install, $state, $evidence, $backups)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force } }
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath, $false)
    New-Item -ItemType Directory -Force -Path $state, $evidence, (Split-Path $paramsPath), (Join-Path $install 'Mods\KingmakerGunslinger'), (Join-Path $install 'Mods\SomeOtherMod') | Out-Null
    'game' | Set-Content (Join-Path $install 'Kingmaker.exe')
    'assembly' | Set-Content (Join-Path $install 'Kingmaker_Data\Managed\Assembly-CSharp.dll')
    '{"Id":"KingmakerGunslinger","Version":"0.0.1"}' | Set-Content (Join-Path $install 'Mods\KingmakerGunslinger\Info.json')
    'owner file' | Set-Content (Join-Path $install 'Mods\SomeOtherMod\kept.txt')
    [IO.File]::WriteAllBytes($paramsPath, $intakeParams)
    Use-Key { param($key)
        $key.SetValue('ScreenResolution', 8, 'DWord'); $key.SetValue('Height', 1080, 'DWord')
        $key.SetValue('session_count', [byte[]]@(49, 50, 0), 'Binary') }
    $global:KmgOwnTrace = 0; $global:KmgOwnMode = $null; $global:KmgOwnStaged = $null
}
# One call of the actual runner. The output is what a caller would take as the verdict.
function Invoke-Case([string[]]$Scenario, [string]$Mode, [string]$StateRoot = $state) {
    $global:KmgOwnMode = $Mode
    $result = $null; $message = $null
    try {
        $result = @(& (Join-Path $scripts 'compatibility\Invoke-KingmakerCompatibilityProfile.ps1') -ProfileId gunslinger-only `
            -Scenario $Scenario -ReuseInstalledArtifact -PackagePath $package -StateRoot $StateRoot -Confirm:$false 6>$null) |
            Where-Object { $_ -is [psobject] -and $_.PSObject.Properties['restorationVerified'] -and $_.PSObject.Properties['runtimeResults'] }
    } catch { $message = $_.Exception.Message }
    finally { if ($global:KmgOwnHeld) { $global:KmgOwnHeld.Dispose(); $global:KmgOwnHeld = $null } }
    return [pscustomobject]@{ receipt = $result; error = $message }
}
function Test-ParamsBack { return [Convert]::ToBase64String([IO.File]::ReadAllBytes($paramsPath)) -ceq [Convert]::ToBase64String($intakeParams) }
function Test-LockFree { return -not (Test-Path -LiteralPath (Join-Path $state 'compatibility.lock')) }

try {
    New-Item -ItemType Directory -Force -Path (Join-Path $scripts 'compatibility'), (Join-Path $boundary 'compatibility') | Out-Null
    foreach ($file in @(Get-ChildItem -LiteralPath $sourceScripts -Filter *.ps1 -File) + @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.ps1 -File)) {
        if ($file.Name -notlike '*common.ps1' -and $file.Name -cnotin @('FeatureModuleCatalog.ps1', 'Invoke-KingmakerCompatibilityProfile.ps1',
            'Enter-KingmakerCompatibilityProfile.ps1', 'Restore-KingmakerCompatibilityProfile.ps1')) { continue }
        $text = [IO.File]::ReadAllText($file.FullName)
        foreach ($pair in @(@('C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker', $install),
            @('C:\Dev\KingmakerGunslingerLab\runtime-backups\umm-params', $backups), @('C:\Dev\KingmakerGunslingerLab\runtime-evidence', $evidence),
            @('C:\Dev\KingmakerGunslingerLab\compatibility-state', $state), @('C:/Dev/KingmakerGunslingerLab/compatibility-state', $state),
            @('Software\Owlcat Games\Pathfinder Kingmaker', $keyPath),
            @('LocalLow\Owlcat Games', "LocalLow\KmgOwnerFixture-$id"), @('C:\Dev\KingmakerGunslingerLab', (Join-Path $boundary 'lab')),
            @('C:/Dev/KingmakerGunslingerLab', (Join-Path $boundary 'lab')))) {
            $text = [regex]::Replace($text, [regex]::Escape($pair[0]), $pair[1].Replace('$', '$$'), 'IgnoreCase') }
        if ($text -match 'Owlcat Games\\|Program Files \(x86\)\\Steam\\steamapps|Dev[\\/]KingmakerGunslingerLab') { throw "A live path is left in the fixture copy of $($file.Name)." }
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
    Write-Fixture 'Deploy-Local.ps1' '[CmdletBinding(SupportsShouldProcess=$true)] param($PackagePath,$LiveModDirectory,$RuntimeLease,[switch]$PassThru) if ($PassThru) { "deployment" }'
    Write-Fixture 'compatibility\Collect-KmgCompatibilityAttributionLog.ps1' 'param($EvidenceDirectory,$ConfigurationId,$KingmakerInstallDir) [pscustomobject]@{rawLogSha256="x";summaryPath="x";summarySha256="x"}'
    # What a game start does to the owner's configuration, and then one fault.
    Write-Fixture 'Invoke-KingmakerRuntimeTest.ps1' (@'
[CmdletBinding()] param($Scenario,[Parameter(ValueFromRemainingArguments=$true)]$Rest)
$global:KmgOwnTrace++
$settingsFile = '@install@\Mods\KingmakerGunslinger\FeatureModules.json'
if (Test-Path -LiteralPath $settingsFile) { $global:KmgOwnStaged = [IO.File]::ReadAllText($settingsFile) | ConvertFrom-Json }
[IO.File]::WriteAllText('@params@', '<Param><LastUpdateCheck>2026-12-29T10:00:00</LastUpdateCheck><ModParams><Mod Id="KingmakerGunslinger" Enabled="true" /></ModParams></Param>')
$key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('@key@', $true)
$key.SetValue('ScreenResolution', 0, 'DWord'); $key.SetValue('Height', 1200, 'DWord'); $key.SetValue('session_count', [byte[]]@(49, 51, 0), 'Binary')
$key.SetValue('written_by_game', 'new', 'String')
if ($global:KmgOwnMode -ceq 'settings-fault') { $key.CreateSubKey('unexpected').Dispose() }
$key.Dispose()
if ($global:KmgOwnMode -ceq 'params-fault') { $global:KmgOwnHeld = [IO.File]::Open('@params@', 'Open', 'Read', 'None') }
if ($global:KmgOwnMode -ceq 'mods-fault') {
    Get-ChildItem -LiteralPath '@install@' -Directory -Filter 'Mods.kmg-compat-*.original' | ForEach-Object { 'damaged' | Set-Content (Join-Path $_.FullName 'SomeOtherMod\kept.txt') }
}
if ($global:KmgOwnMode -ceq 'game-fault') { throw 'Injected game failure.' }
$directory = Join-Path '@evidence@' ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $directory | Out-Null
@{ scenario = $Scenario; status = 'PASS'; runId = 'fixture-run' } | ConvertTo-Json | Set-Content (Join-Path $directory 'runtime-result.json')
'@).Replace('@install@', $install).Replace('@params@', $paramsPath).Replace('@key@', $keyPath).Replace('@evidence@', $evidence)

    . (Join-Path $scripts 'compatibility\OwnerConfiguration.Common.ps1')
    $runnerText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Invoke-KingmakerCompatibilityProfile.ps1'))
    $protectedNames = @('disposable-bodyguard-feats', 'disposable-bodyguard-feats-disabled', 'disposable-brown-fur-player-intent',
        'disposable-brown-fur-share-targeting', 'disposable-elemental-nereid')
    foreach ($name in $protectedNames) {
        Assert-True ((Test-KmgOwnerConfigurationProtected @('mod-load-smoke', $name)) -and $runnerText.Contains("        '$name',")) "$name is selectable and protected, also in a mixed run"
    }

    if ($InjectFailure) { Reset-Case; throw 'Injected fixture failure.' }

    # A pass. Unrelated Params.xml entries, the display setting and the game's own new value are all as before.
    foreach ($name in $protectedNames) {
        Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
        $case = Invoke-Case $name 'pass'
        Assert-True ($null -eq $case.error -and @($case.receipt).Count -eq 1 -and $global:KmgOwnTrace -eq 1) "$name passes once ($($case.error))"
        $owner = $case.receipt.ownerConfiguration
        Assert-True ($owner.verified -and $owner.settings.disposition -ceq 'restored' -and $owner.umm.disposition -ceq 'restored') "$name reports both parts restored"
        Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) "$name leaves the owner's configuration exactly as it was"
        if ($name -ceq 'disposable-bodyguard-feats-disabled') {
            $on = @($global:KmgOwnStaged.PSObject.Properties | Where-Object { $_.Value -is [bool] -and $_.Value }).Count
            Assert-True (-not $global:KmgOwnStaged.'bodyguard-feats' -and $on -eq 13 -and -not (Test-Path (Join-Path $install 'Mods\KingmakerGunslinger\FeatureModules.json'))) 'the disabled control starts with only that module off'
        }
    }
    $recorded = Get-Content -Raw -LiteralPath $owner.settings.intakePath | ConvertFrom-Json
    Assert-True (@($recorded).Count -eq 3 -and ($recorded | Where-Object name -ceq 'Height').value -eq 1080) 'the settings intake is on disk before staging'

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
    $pending = @(Get-KmgPendingUmmParamsReceipts $backups)
    Assert-True ($pending.Count -eq 1 -and (Get-KmgUmmFileSha256 $pending[0].backupPath) -ceq (Get-KmgUmmBytesSha256 $intakeParams)) 'the exact copy and its pending receipt are kept'
    $case = Invoke-Case 'disposable-brown-fur-player-intent' 'pass'
    Assert-True ($case.error -like '*still pending restoration*' -and $global:KmgOwnTrace -eq 1 -and (Get-ModsText) -ceq $mods -and (Test-LockFree)) 'the next run is refused before staging'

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
    Assert-True ($case.error -like '*game-settings key is missing*' -and $global:KmgOwnTrace -eq 0 -and (Get-ModsText) -ceq $mods -and (Test-ParamsBack) -and (Test-LockFree)) 'a missing settings intake refuses before staging'
    Reset-Case; Remove-Item -LiteralPath (Join-Path $install 'Kingmaker.exe'); $settings = Get-SettingsText; $mods = Get-ModsText
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($case.error -like '*install identity file is missing*' -and $global:KmgOwnTrace -eq 0 -and (Get-ModsText) -ceq $mods) 'a profile that cannot be entered starts nothing'
    Assert-True (@(Get-KmgPendingUmmParamsReceipts $backups).Count -eq 0 -and (Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Test-LockFree)) 'and leaves no pending receipt'

    # A name in another letter case would miss the exact rules: refused, alone and in a mixed run.
    foreach ($names in @(@('Disposable-Bodyguard-Feats'), @('disposable-bodyguard-feats-Disabled'), @('DISPOSABLE-ELEMENTAL-NEREID'),
        @('mod-load-smoke', 'disposable-elemental-Nereid'), @('Mod-Load-Smoke'))) {
        Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
        $case = Invoke-Case $names 'pass'
        Assert-True ($case.error -like '*exact, also in letter case*' -and $null -eq $case.receipt -and $global:KmgOwnTrace -eq 0) "$($names -join '+') is refused"
        Assert-True ((Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods -and (Test-LockFree) -and
            -not (Test-Path -LiteralPath $backups)) "$($names -join '+') changes nothing"
    }

    # Another coordination root would not see who holds the installation: refused before anything is written.
    Reset-Case; $settings = Get-SettingsText; $mods = Get-ModsText
    $lock = Join-Path $state 'compatibility.lock'; $foreign = Join-Path $boundary 'foreign-state'
    [IO.File]::WriteAllText($lock, 'another-owner')
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass' $foreign
    Assert-True ($case.error -like '*state root must be exact*' -and $null -eq $case.receipt -and $global:KmgOwnTrace -eq 0) 'another coordination root is refused'
    Assert-True ([IO.File]::ReadAllText($lock) -ceq 'another-owner' -and @(Get-ChildItem -LiteralPath $state).Count -eq 1 -and -not (Test-Path -LiteralPath $foreign) -and
        -not (Test-Path -LiteralPath $backups) -and (Test-ParamsBack) -and (Get-SettingsText) -ceq $settings -and (Get-ModsText) -ceq $mods) 'and nothing is written, the other owner''s lock included'
    $case = Invoke-Case 'disposable-bodyguard-feats' 'pass'
    Assert-True ($case.error -like '*lock already exists*' -and $global:KmgOwnTrace -eq 0 -and [IO.File]::ReadAllText($lock) -ceq 'another-owner' -and
        -not (Test-Path -LiteralPath $backups) -and (Get-ModsText) -ceq $mods) 'the held installation is refused in the right root too'

    # Selections from before this protection keep their own behaviour.
    Reset-Case
    $case = Invoke-Case 'mod-load-smoke' 'pass'
    Assert-True ($null -eq $case.error -and $null -eq $case.receipt.ownerConfiguration -and -not (Test-Path -LiteralPath $backups)) 'an existing selection still runs without it'
    Write-Host "Owner configuration protection tests PASS=$script:passes; no installed file, live setting or game touched."
} catch {
    $failure = $_.Exception.Message
} finally {
    if ($global:KmgOwnHeld) { $global:KmgOwnHeld.Dispose() }
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($keyPath, $false)
    Remove-Variable -Scope Global -Name KmgOwnTrace, KmgOwnMode, KmgOwnHeld, KmgOwnStaged -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $boundary) { Remove-Item -LiteralPath $boundary -Recurse -Force }
}
# The last line is what the calling process reports.
if ($null -ne $failure) { [Console]::Out.WriteLine($failure.Replace("`r", '').Replace("`n", ' ')); exit 1 }
