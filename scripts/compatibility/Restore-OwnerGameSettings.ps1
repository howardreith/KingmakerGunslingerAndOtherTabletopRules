<#
.SYNOPSIS
Recovers the game's registry settings from the pending receipt of a protected
compatibility run that could not put them back. Refuses while another
transaction holds the shared lock or Kingmaker is running, and when the
settings may have been changed since that run. The receipt is cleared only
after the values have been read back as the recorded intake.
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string]$ReceiptPath,
    [switch]$OverwriteNewerValues,
    [string]$BackupRoot = 'C:\Dev\KingmakerGunslingerLab\runtime-backups\umm-params',
    [string]$StateRoot = 'C:\Dev\KingmakerGunslingerLab\compatibility-state'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'OwnerConfiguration.Common.ps1')
$receipts = @(if ($ReceiptPath) { $ReceiptPath } else { Get-KmgPendingOwnerSettingsReceipts $BackupRoot | ForEach-Object { $_.receiptPath } })
if ($receipts.Count -eq 0) { Write-Host 'No pending game settings receipt.'; return }
foreach ($receipt in $receipts) {
    if ($PSCmdlet.ShouldProcess($receipt, 'put back the recorded game settings under the coordination lock')) {
        $disposition = Invoke-KmgOwnerSettingsRecovery -ReceiptPath $receipt -StateRoot $StateRoot `
            -SettingsKeyPath 'Software\Owlcat Games\Pathfinder Kingmaker' -OverwriteNewerValues:$OverwriteNewerValues
        Write-Host "Game settings ${disposition}: $receipt"
    }
}
