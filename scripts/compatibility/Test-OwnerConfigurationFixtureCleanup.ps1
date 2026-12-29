<# Offline check that Test-OwnerConfigurationProtection.ps1 gives its caller's
   process check back, after an ordinary end and after a failure in the middle.
   Runs it in this same host. The running game is a controlled observation;
   nothing is started. #>
[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'CompatibilityProfile.Common.ps1')
$fixture = Join-Path $PSScriptRoot 'Test-OwnerConfigurationProtection.ps1'
$script:passes = 0
function Assert-True([bool]$Condition, [string]$Label) {
    if (-not $Condition) { throw "Fixture cleanup predicate failed: $Label" }
    $script:passes++
}
function Invoke-Fixture([switch]$InjectFailure) {
    try { & $fixture -InjectFailure:$InjectFailure *> $null; return $null } catch { return $_.Exception.Message }
}
function Test-GameSeen {
    try { Assert-KmgCompatibilityNoKingmakerProcess; return $false } catch { return $_.Exception.Message -like '*is running (PID(s): 900001)*' }
}
if (Test-Path -LiteralPath function:\Get-Process) { throw 'Run this in a host without its own Get-Process function.' }
Assert-True ((Invoke-Fixture -InjectFailure) -ceq 'Injected fixture failure.') 'the injected failure is what ends the fixture'
Assert-True ((Get-Command Get-Process).CommandType -eq 'Cmdlet') 'the original command is back after a failure'
Assert-True ($null -eq (Invoke-Fixture)) 'the fixture passes'
Assert-True ((Get-Command Get-Process).CommandType -eq 'Cmdlet') 'the original command is back after an ordinary end'
try {
    function global:Get-Process {
        [CmdletBinding()]param([string]$Name, [int]$Id)
        if ($Name -ceq 'Kingmaker') { return [pscustomobject]@{ Id = 900001; ProcessName = 'Kingmaker' } }
        Microsoft.PowerShell.Management\Get-Process @PSBoundParameters
    }
    Assert-True (Test-GameSeen) 'the guard sees the controlled game'
    Assert-True ((Invoke-Fixture -InjectFailure) -ceq 'Injected fixture failure.' -and (Test-GameSeen)) 'the next guard still sees it after a failure'
    Assert-True ($null -eq (Invoke-Fixture) -and (Test-GameSeen)) 'the next guard still sees it after an ordinary end'
} finally { Remove-Item -LiteralPath function:\Get-Process }
Write-Host "Owner configuration fixture cleanup tests PASS=$script:passes; nothing started."
