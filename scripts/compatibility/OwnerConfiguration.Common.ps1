Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot '..\UmmParams.Common.ps1')

# A game start in the owner's installation changes two things the Mods
# transaction does not cover: Unity Mod Manager rewrites its Params.xml (and
# drops the entries of mods that are not staged), and the game writes its own
# settings, the display resolution among them, to the registry. The profile
# selections below are admitted only with both held.
#
# Ownership. The intake is taken under the profile's own lease, right before
# its first game start, and put back under that same lease after the game has
# closed. Before that intake nothing of the owner's is held, so a refused or
# failed entry has nothing to put back and a change made meanwhile stays. After
# the lease has ended nothing is written any more.
#
# Obligation. A durable receipt for the game settings is pending from before
# the game start until the intake is verified as restored, as the Params.xml
# receipt is. While either is pending, the next protected run is refused under
# its own lock before the Mods tree is moved. Restore-OwnerGameSettings.ps1
# recovers the settings.
#
# Exactness. The intake, its file and every later reading are compared by the
# digest of one text form. Values that this form cannot hold are refused before
# anything is staged. A value is what Windows' registry functions return for it;
# stray bytes behind a damaged text value are not seen.
$script:KmgOwnerConfigurationScenarios = @(
    'disposable-bodyguard-feats',
    'disposable-bodyguard-feats-disabled',
    'disposable-brown-fur-player-intent',
    'disposable-brown-fur-share-targeting',
    'disposable-elemental-nereid')

function Test-KmgOwnerConfigurationProtected([string[]]$Scenario) {
    return @($Scenario | Where-Object { $_ -in $script:KmgOwnerConfigurationScenarios }).Count -gt 0
}

function Use-KmgOwnerGameSettingsKey([string]$KeyPath, [bool]$Writable, [scriptblock]$Action) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($KeyPath, $Writable)
    if ($null -eq $key) { throw 'The native game-settings key is missing.' }
    try { & $Action $key } finally { $key.Dispose() }
}

# Names are read, sorted and compared by their characters: two spellings that a
# language takes for one are two names. The summoning wrappers keep their own
# reader, whose order is part of the copies they have on disk.
function Get-KmgOwnerGameSettings([string]$KeyPath) {
    Use-KmgOwnerGameSettingsKey $KeyPath $false { param($key)
        if ($key.SubKeyCount -ne 0) { throw 'Unexpected subkeys in the native game settings.' }
        [string[]]$names = $key.GetValueNames()
        [Array]::Sort($names, [StringComparer]::Ordinal)
        foreach ($name in $names) {
            [pscustomobject]@{ name = $name; kind = $key.GetValueKind($name).ToString()
                value = $key.GetValue($name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames) }
        }
    }
}

# Writes only; the caller verifies by reading again.
function Set-KmgOwnerGameSettings([string]$KeyPath, [AllowEmptyCollection()][object[]]$Snapshot) {
    $kept = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($row in $Snapshot) { [void]$kept.Add($row.name) }
    Use-KmgOwnerGameSettingsKey $KeyPath $true { param($key)
        if ($key.SubKeyCount -ne 0) { throw 'Unexpected subkeys in the native game settings; nothing was written.' }
        foreach ($name in $key.GetValueNames()) { if (-not $kept.Contains($name)) { $key.DeleteValue($name, $true) } }
        foreach ($row in $Snapshot) { $key.SetValue($row.name, $row.value, [Microsoft.Win32.RegistryValueKind]$row.kind) }
    }
}

$script:KmgOwnerSettingsTypes = @{ Binary = [byte[]]; None = [byte[]]; MultiString = [string[]]
    DWord = [int]; QWord = [long]; String = [string]; ExpandString = [string] }

# A key without values arrives as an empty list or as nothing: both are [].
function ConvertTo-KmgOwnerSettingsText([AllowNull()][AllowEmptyCollection()][object[]]$Snapshot) {
    $rows = @(if ($null -ne $Snapshot) { $Snapshot })
    foreach ($row in $rows) {
        if ($null -eq $row -or $row.name -isnot [string] -or -not $script:KmgOwnerSettingsTypes.ContainsKey([string]$row.kind) -or
            $row.value -isnot $script:KmgOwnerSettingsTypes[[string]$row.kind]) {
            throw "The native game settings hold a value that cannot be recorded exactly: $(if ($null -ne $row) { "$($row.name) ($($row.kind))" })"
        }
    }
    return (ConvertTo-Json -InputObject $rows -Depth 12 -Compress)
}

# UTF-8 that refuses half characters instead of replacing them.
function Get-KmgOwnerSettingsBytes([AllowNull()][AllowEmptyCollection()][object[]]$Snapshot) {
    return , ([Text.UTF8Encoding]::new($false, $true).GetBytes((ConvertTo-KmgOwnerSettingsText $Snapshot)))
}

$script:KmgOwnerSettingsReceiptName = 'game-settings-receipt.json'

function Get-KmgOwnerSettingsSha256([AllowNull()][AllowEmptyCollection()][object[]]$Snapshot) {
    return Get-KmgUmmBytesSha256 (Get-KmgOwnerSettingsBytes $Snapshot)
}

# What the key holds now, or nothing when that has no exact form.
function Get-KmgOwnerObservedSha256([string]$KeyPath) {
    try { return Get-KmgOwnerSettingsSha256 (Get-KmgOwnerGameSettings $KeyPath) } catch { return $null }
}

function Write-KmgOwnerSettingsReceipt($Receipt) {
    Write-KmgRuntimeAtomicBytes -Path $Receipt.receiptPath `
        -Bytes ([Text.UTF8Encoding]::new($false).GetBytes(([pscustomobject]$Receipt | ConvertTo-Json -Depth 6)))
}

function Read-KmgOwnerSettingsReceipt([string]$ReceiptPath) {
    try { $read = Get-Content -LiteralPath $ReceiptPath -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop }
    catch { throw "The game settings receipt is missing or not valid JSON: $ReceiptPath" }
    if ($null -eq $read -or $read.kind -cne 'KmgOwnerGameSettingsReceipt' -or $read.schemaVersion -ne 1 -or
        $read.state -cnotin @('pending', 'restored', 'released')) { throw "Not a game settings receipt: $ReceiptPath" }
    $receipt = [ordered]@{}
    foreach ($property in $read.PSObject.Properties) { $receipt[$property.Name] = $property.Value }
    return $receipt
}

function Get-KmgPendingOwnerSettingsReceipts([string]$BackupRoot) {
    if (-not (Test-Path -LiteralPath $BackupRoot -PathType Container)) { return }
    Get-ChildItem -LiteralPath $BackupRoot -Recurse -File -Filter $script:KmgOwnerSettingsReceiptName |
        ForEach-Object { [pscustomobject](Read-KmgOwnerSettingsReceipt $_.FullName) } | Where-Object { $_.state -ceq 'pending' }
}

# Writes nothing. Called under the profile's lock before staging, and again
# under its lease right before the intake.
function Assert-KmgOwnerConfigurationAdmission {
    param([Parameter(Mandatory = $true)][string]$BackupRoot, [Parameter(Mandatory = $true)][string]$SettingsKeyPath)
    if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) {
        throw 'Owner configuration protection refused: Kingmaker is running.'
    }
    $pending = @(Get-KmgPendingOwnerSettingsReceipts $BackupRoot)
    if ($pending.Count -gt 0) {
        throw ('The native game settings of an earlier run are still pending restoration: ' + $pending[0].receiptPath +
            '. Recover them with scripts\compatibility\Restore-OwnerGameSettings.ps1 before another run.')
    }
    $pending = @(Get-KmgPendingUmmParamsReceipts $BackupRoot)
    if ($pending.Count -gt 0) {
        throw ('A previous UMM Params.xml backup is still pending restoration: ' + $pending[0].receiptPath +
            '. Recover it with scripts\Restore-UmmParams.ps1 before another run.')
    }
    [void](Get-KmgOwnerSettingsSha256 (Get-KmgOwnerGameSettings $SettingsKeyPath))
}

# Right before the first game start, under the profile's own lease. Throws when
# either intake cannot be read and recorded; no value of the owner's is written.
function Enter-KmgOwnerConfigurationProtection {
    param([Parameter(Mandatory = $true)][string]$LiveModDirectory,
        [Parameter(Mandatory = $true)]$ProfileLease,
        [Parameter(Mandatory = $true)][string]$BackupRoot,
        [Parameter(Mandatory = $true)][string]$SettingsKeyPath,
        [string]$Owner)
    Assert-KmgRuntimeLease $ProfileLease
    Assert-KmgOwnerConfigurationAdmission -BackupRoot $BackupRoot -SettingsKeyPath $SettingsKeyPath
    $directory = Join-Path $BackupRoot ([DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffffffZ') + '-settings-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $snapshot = @(Get-KmgOwnerGameSettings $SettingsKeyPath)
    $receipt = [ordered]@{ kind = 'KmgOwnerGameSettingsReceipt'; schemaVersion = 1; owner = $Owner; state = 'pending'
        settingsKeyPath = $SettingsKeyPath; stateRoot = [IO.Path]::GetFullPath((Split-Path -Parent $ProfileLease.LockPath))
        leaseRunId = $ProfileLease.RunId; receiptPath = (Join-Path $directory $script:KmgOwnerSettingsReceiptName)
        intakePath = (Join-Path $directory 'game-settings-intake.json'); intakeSha256 = Get-KmgOwnerSettingsSha256 $snapshot
        createdUtc = [DateTime]::UtcNow.ToString('o'); restoredUtc = $null; restoredBy = $null; attempts = 0
        lastError = $null; lastObservedSha256 = $null }
    Write-KmgRuntimeAtomicBytes -Path $receipt.intakePath -Bytes (Get-KmgOwnerSettingsBytes $snapshot)
    # Read back the way recovery would: only an intake that survives that is one.
    if ((Get-KmgUmmFileSha256 $receipt.intakePath) -cne $receipt.intakeSha256 -or
        (Get-KmgOwnerSettingsSha256 (Read-KmgOwnerSettingsIntake $receipt.intakePath)) -cne $receipt.intakeSha256) {
        throw 'The native game settings intake could not be recorded exactly; launch refused.'
    }
    Write-KmgOwnerSettingsReceipt $receipt
    try {
        $ummReceipt = Backup-KmgUmmParams -ParamsPath (Get-KmgUmmParamsPath -LiveModDirectory $LiveModDirectory) `
            -BackupRoot $BackupRoot -OwnerLease $ProfileLease -Owner $Owner
    } catch {
        # No game has started: the obligation ends, and the settings stay as they are.
        $intakeError = $_
        $receipt.state = 'released'; $receipt.lastError = $intakeError.Exception.Message
        Write-KmgOwnerSettingsReceipt $receipt
        throw $intakeError
    }
    return [pscustomobject]@{ settingsReceiptPath = $receipt.receiptPath; settingsIntakePath = $receipt.intakePath
        settingsSnapshot = $snapshot; ummReceipt = $ummReceipt }
}

# The caller holds the lease. Clears the obligation only after a verified read.
function Restore-KmgOwnerGameSettings([string]$ReceiptPath, $Snapshot, $Lease, [string]$RestoredBy) {
    Assert-KmgRuntimeLease $Lease
    if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) { throw 'Kingmaker is still running.' }
    $receipt = Read-KmgOwnerSettingsReceipt $ReceiptPath
    if ($receipt.state -cne 'pending') { throw "The game settings receipt is not pending: $($receipt.state)." }
    if (-not [IO.Path]::GetFullPath((Split-Path -Parent $Lease.LockPath)).Equals([IO.Path]::GetFullPath($receipt.stateRoot), [StringComparison]::OrdinalIgnoreCase)) {
        throw 'The game settings receipt belongs to a different coordination root.'
    }
    if ((Get-KmgOwnerSettingsSha256 $Snapshot) -cne $receipt.intakeSha256) { throw 'The game settings intake does not match its receipt; nothing was written.' }
    $receipt.attempts = [int]$receipt.attempts + 1
    try {
        $observed = Get-KmgOwnerObservedSha256 $receipt.settingsKeyPath
        $rewritten = $observed -cne $receipt.intakeSha256
        if ($rewritten) {
            Set-KmgOwnerGameSettings $receipt.settingsKeyPath $Snapshot
            $observed = Get-KmgOwnerSettingsSha256 (Get-KmgOwnerGameSettings $receipt.settingsKeyPath)
            if ($observed -cne $receipt.intakeSha256) { throw 'The restored game settings differ from their intake.' }
        }
        $receipt.state = 'restored'; $receipt.restoredUtc = [DateTime]::UtcNow.ToString('o'); $receipt.restoredBy = $RestoredBy
        $receipt.lastError = $null; $receipt.lastObservedSha256 = $observed
        Write-KmgOwnerSettingsReceipt $receipt
        return $(if ($rewritten) { 'restored' } else { 'unchanged' })
    } catch {
        $failure = $_
        $receipt.state = 'pending'; $receipt.restoredUtc = $null; $receipt.restoredBy = $null; $receipt.lastError = $failure.Exception.Message
        # What this run left behind: recovery uses it to notice later changes.
        $receipt.lastObservedSha256 = Get-KmgOwnerObservedSha256 $receipt.settingsKeyPath
        try { Write-KmgOwnerSettingsReceipt $receipt } catch { }
        throw $failure
    }
}

# Never throws: the two parts and the caller's Mods restoration must not stop
# each other. Call it only while the profile still holds its lease. Give an
# earlier outcome to retry only what it left unverified.
function Complete-KmgOwnerConfigurationProtection {
    param([Parameter(Mandatory = $true)]$Protection, [Parameter(Mandatory = $true)]$ProfileLease, $Earlier)
    $settings = if ($null -ne $Earlier -and $Earlier.settings.verified) { $Earlier.settings } else {
        try {
            $disposition = Restore-KmgOwnerGameSettings $Protection.settingsReceiptPath $Protection.settingsSnapshot $ProfileLease 'owner'
            [ordered]@{ verified = $true; disposition = $disposition; intakePath = $Protection.settingsIntakePath
                receiptPath = $Protection.settingsReceiptPath; error = $null }
        } catch {
            [ordered]@{ verified = $false; disposition = 'FAILED'; intakePath = $Protection.settingsIntakePath
                receiptPath = $Protection.settingsReceiptPath; error = $_.Exception.Message }
        }
    }
    $umm = if ($null -ne $Earlier -and $Earlier.umm.verified) { $Earlier.umm } else {
        Complete-KmgUmmParamsProtection -Receipt $Protection.ummReceipt -ParentLease $ProfileLease
    }
    return [pscustomobject]@{ verified = ($settings.verified -and $umm.verified); settings = $settings; umm = $umm }
}

# The recorded intake with its registry types. The hash check of the caller
# refuses anything that did not survive the way through the file.
function Read-KmgOwnerSettingsIntake([string]$IntakePath) {
    $rows = Get-Content -LiteralPath $IntakePath -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    foreach ($row in $rows) {
        $value = switch -CaseSensitive ($row.kind) {
            'Binary' { , [byte[]]@($row.value) }
            'None' { , [byte[]]@($row.value) }
            'MultiString' { , [string[]]@($row.value) }
            'DWord' { [int]$row.value }
            'QWord' { [long]$row.value }
            'String' { [string]$row.value }
            'ExpandString' { [string]$row.value }
            default { throw "Unknown kind of registry value in the intake: $($row.kind)" }
        }
        [pscustomobject]@{ name = $row.name; kind = $row.kind; value = $value }
    }
}

# Recovery after a failed or interrupted run. Under a lease of its own, so never
# beside a run. Values that changed since that run failed, or since a run that
# recorded no failure, are left alone unless the caller says otherwise.
function Invoke-KmgOwnerSettingsRecovery {
    param([Parameter(Mandatory = $true)][string]$ReceiptPath, [Parameter(Mandatory = $true)][string]$StateRoot,
        [Parameter(Mandatory = $true)][string]$SettingsKeyPath, [switch]$OverwriteNewerValues)
    if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -gt 0) { throw 'Game settings recovery refused: Kingmaker is running.' }
    $scope = Enter-KmgRuntimeLease -Purpose 'owner game settings recovery' -StateRoot $StateRoot
    try {
        $receipt = Read-KmgOwnerSettingsReceipt $ReceiptPath
        if ($receipt.settingsKeyPath -cne $SettingsKeyPath) { throw 'The game settings receipt names another registry key; nothing was written.' }
        $snapshot = @(Read-KmgOwnerSettingsIntake $receipt.intakePath)
        $present = Get-KmgOwnerObservedSha256 $SettingsKeyPath
        if (-not $OverwriteNewerValues -and
            ($null -eq $present -or ($present -cne $receipt.intakeSha256 -and $present -cne $receipt.lastObservedSha256))) {
            throw ('The game settings are neither the intake nor what the run is known to have left behind, so they may be newer. ' +
                'Nothing was written. Add -OverwriteNewerValues to put the intake back all the same.')
        }
        return Restore-KmgOwnerGameSettings $ReceiptPath $snapshot $scope.Lease 'recovery'
    } finally { Exit-KmgRuntimeLease $scope }
}

function Get-KmgOwnerConfigurationFailure($Outcome) {
    if ($Outcome.verified) { return $null }
    $parts = @(
        if (-not $Outcome.settings.verified) { "native game settings: $($Outcome.settings.error) (intake kept at $($Outcome.settings.intakePath); the next protected run is refused until scripts\compatibility\Restore-OwnerGameSettings.ps1 has recovered it)" }
        if (-not $Outcome.umm.verified) { "UMM Params.xml: $($Outcome.umm.error) (recover with scripts\Restore-UmmParams.ps1)" })
    return 'The owner''s configuration was not verified as restored. ' + ($parts -join '; ')
}
