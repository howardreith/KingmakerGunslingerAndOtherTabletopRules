<# Offline check that Test-OwnerConfigurationProtection.ps1 leaves its caller's
   process check alone, after an ordinary end and after a failure in the middle,
   whether the caller uses the original command, a function of the whole session
   or one of its own scope. Everything runs from this one host. The running game
   is a controlled observation; no game is started. Takes about a minute. #>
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
function Test-Fixture([bool]$Fail) {
    $message = try { & $fixture -InjectFailure:$Fail *> $null; $null } catch { $_.Exception.Message }
    return $message -ceq $(if ($Fail) { 'Injected fixture failure.' } else { $null })
}
# A caller whose own scope says that no game runs.
function Test-FixtureFromLocalScope([bool]$Fail) {
    function Get-Process { [CmdletBinding()]param([string]$Name, [int]$Id) }
    return (Get-Command Get-Process).CommandType -eq 'Function' -and (Test-Fixture $Fail)
}
function Test-Original { return (Get-Command Get-Process).CommandType -eq 'Cmdlet' }
function Test-GameSeen {
    try { Assert-KmgCompatibilityNoKingmakerProcess; return $false } catch { return $_.Exception.Message -like '*is running (PID(s): 900001)*' }
}
function Set-ControlledGame {
    function global:Get-Process {
        [CmdletBinding()]param([string]$Name, [int]$Id)
        if ($Name -ceq 'Kingmaker') { return [pscustomobject]@{ Id = 900001; ProcessName = 'Kingmaker' } }
        Microsoft.PowerShell.Management\Get-Process @PSBoundParameters
    }
}
if (-not (Test-Original)) { throw 'Run this in a host without its own Get-Process function.' }
$refused = try { & $fixture -FixtureOf $PID; $false } catch { $_.Exception.Message -like '*a process of its own*' }
Assert-True ($refused -and (Test-Original)) 'the fixture refuses to run inside its caller'
try {
    foreach ($fail in @($true, $false)) {
        $end = if ($fail) { 'after a failure' } else { 'after an ordinary end' }
        Assert-True ((Test-Fixture $fail) -and (Test-Original)) "the original command is there $end"
        Assert-True ((Test-FixtureFromLocalScope $fail) -and (Test-Original)) "a caller's own substitute ends with its scope $end"
        Set-ControlledGame
        Assert-True (Test-GameSeen) 'the guard sees the controlled game'
        Assert-True ((Test-Fixture $fail) -and (Test-GameSeen)) "the next guard still sees it $end"
        Assert-True ((Test-FixtureFromLocalScope $fail) -and (Test-GameSeen)) "also when the caller had a substitute of its own $end"
        Remove-Item -LiteralPath function:\Get-Process
    }
} finally { if (Test-Path -LiteralPath function:\Get-Process) { Remove-Item -LiteralPath function:\Get-Process } }
Assert-True (Test-Original) 'nothing is left behind'
Write-Host "Owner configuration fixture cleanup tests PASS=$script:passes; no game started."
