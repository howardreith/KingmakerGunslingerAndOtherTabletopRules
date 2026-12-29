Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot '..\UmmParams.Common.ps1')
. (Join-Path $PSScriptRoot '..\ExpandedSummoningOrchestration.Common.ps1')

# A game start in the owner's installation changes two things the Mods
# transaction does not cover: Unity Mod Manager rewrites its Params.xml (and
# drops the entries of mods that are not staged), and the game writes its own
# settings, the display resolution among them, to the registry. The profile
# selections below are admitted only with both held: the exact intake is taken
# before anything is staged, put back after the game has closed, and read back.
# A part that cannot be verified fails the profile; its intake stays on disk.
#
# Restoring happens under the profile transaction's own lease while that is
# held, otherwise under a new one from the same coordination root.
$script:KmgOwnerConfigurationScenarios = @(
    'disposable-bodyguard-feats',
    'disposable-bodyguard-feats-disabled',
    'disposable-brown-fur-player-intent',
    'disposable-brown-fur-share-targeting',
    'disposable-elemental-nereid')

function Test-KmgOwnerConfigurationProtected([string[]]$Scenario) {
    return @($Scenario | Where-Object { $_ -cin $script:KmgOwnerConfigurationScenarios }).Count -gt 0
}

function Use-KmgOwnerGameSettingsKey([string]$KeyPath, [bool]$Writable, [scriptblock]$Action) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($KeyPath, $Writable)
    if ($null -eq $key) { throw 'The native game-settings key is missing.' }
    try { & $Action $key } finally { $key.Dispose() }
}

function Get-KmgOwnerGameSettings([string]$KeyPath) {
    return @(Use-KmgOwnerGameSettingsKey $KeyPath $false { param($key) Get-KmgFlatGameSettingsValues -Key $key })
}

function ConvertTo-KmgOwnerSettingsText($Snapshot) { return (ConvertTo-Json -InputObject @($Snapshot) -Depth 12 -Compress) }

# Before staging. Throws, and nothing has been entered, when either intake
# cannot be read and recorded or an earlier Params.xml receipt is pending.
function Enter-KmgOwnerConfigurationProtection {
    param([Parameter(Mandatory = $true)][string]$LiveModDirectory,
        [Parameter(Mandatory = $true)][string]$StateRoot,
        [Parameter(Mandatory = $true)][string]$BackupRoot,
        [Parameter(Mandatory = $true)][string]$SettingsKeyPath,
        [string]$Owner)
    if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) {
        throw 'Owner configuration protection refused: Kingmaker is running.'
    }
    $scope = Enter-KmgRuntimeLease -Purpose 'owner configuration protection' -StateRoot $StateRoot
    try {
        $snapshot = @(Get-KmgOwnerGameSettings $SettingsKeyPath)
        $receipt = Backup-KmgUmmParams -ParamsPath (Get-KmgUmmParamsPath -LiveModDirectory $LiveModDirectory) `
            -BackupRoot $BackupRoot -OwnerLease $scope.Lease -Owner $Owner
    } finally { Exit-KmgRuntimeLease $scope }
    $protection = [pscustomobject]@{ settingsKeyPath = $SettingsKeyPath; settingsSnapshot = $snapshot
        settingsIntakePath = (Join-Path (Split-Path -Parent $receipt.receiptPath) 'game-settings-intake.json')
        stateRoot = $StateRoot; ummReceipt = $receipt }
    try {
        Write-KmgRuntimeAtomicBytes -Path $protection.settingsIntakePath `
            -Bytes ([Text.UTF8Encoding]::new($false).GetBytes((ConvertTo-KmgOwnerSettingsText $snapshot)))
    } catch {
        $recordError = $_.Exception.Message
        # No game has started: Params.xml is verified against its own intake.
        [void](Complete-KmgUmmParamsProtection -Receipt $receipt)
        throw "The native game settings intake could not be recorded: $recordError"
    }
    return $protection
}

function Restore-KmgOwnerGameSettings($Protection, $ParentLease) {
    if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) { throw 'Kingmaker is still running.' }
    $scope = Enter-KmgRuntimeLease -ParentLease $ParentLease -Purpose 'owner game settings completion' -StateRoot $Protection.stateRoot
    try {
        if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) { throw 'Kingmaker is running again.' }
        $expected = ConvertTo-KmgOwnerSettingsText $Protection.settingsSnapshot
        $rewritten = (ConvertTo-KmgOwnerSettingsText (Get-KmgOwnerGameSettings $Protection.settingsKeyPath)) -cne $expected
        if ($rewritten) {
            Use-KmgOwnerGameSettingsKey $Protection.settingsKeyPath $true { param($key)
                Restore-KmgFlatGameSettingsValues -Key $key -Snapshot $Protection.settingsSnapshot }
            if ((ConvertTo-KmgOwnerSettingsText (Get-KmgOwnerGameSettings $Protection.settingsKeyPath)) -cne $expected) {
                throw 'The restored game settings differ from their intake.'
            }
        }
        return $(if ($rewritten) { 'restored' } else { 'unchanged' })
    } finally { Exit-KmgRuntimeLease $scope }
}

# Never throws: the two parts and the caller's Mods restoration must not stop
# each other. Give an earlier outcome to retry only what it left unverified.
function Complete-KmgOwnerConfigurationProtection {
    param([Parameter(Mandatory = $true)]$Protection, $ParentLease, $Earlier)
    $settings = if ($null -ne $Earlier -and $Earlier.settings.verified) { $Earlier.settings } else {
        try {
            $disposition = Restore-KmgOwnerGameSettings $Protection $ParentLease
            [ordered]@{ verified = $true; disposition = $disposition; intakePath = $Protection.settingsIntakePath; error = $null }
        } catch {
            [ordered]@{ verified = $false; disposition = 'FAILED'; intakePath = $Protection.settingsIntakePath
                error = $_.Exception.Message }
        }
    }
    $umm = if ($null -ne $Earlier -and $Earlier.umm.verified) { $Earlier.umm } else {
        Complete-KmgUmmParamsProtection -Receipt $Protection.ummReceipt -ParentLease $ParentLease
    }
    return [pscustomobject]@{ verified = ($settings.verified -and $umm.verified); settings = $settings; umm = $umm }
}

function Get-KmgOwnerConfigurationFailure($Outcome) {
    if ($Outcome.verified) { return $null }
    $parts = @(
        if (-not $Outcome.settings.verified) { "native game settings: $($Outcome.settings.error) (intake kept at $($Outcome.settings.intakePath))" }
        if (-not $Outcome.umm.verified) { "UMM Params.xml: $($Outcome.umm.error) (recover with scripts\Restore-UmmParams.ps1)" })
    return 'The owner''s configuration was not verified as restored. ' + ($parts -join '; ')
}
