<# Offline check that Test-OwnerConfigurationProtection.ps1 leaves its caller's
   process check alone, after an ordinary end and after a failure in the middle,
   whether the caller uses the original command, a function of the whole session
   or one of its own scope, and also when the test runs in the caller's own scope
   (Invoke-Command -NoNewScope). Everything runs from this one host. The running
   game is a controlled observation; no game is started. Takes one to four minutes.
   Run it alone: it also looks for temporary folders and keys left behind. #>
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
    $message = try { if ($Fail) { & $fixture -InjectFailure *> $null } else { & $fixture *> $null }; $null } catch { $_.Exception.Message }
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
# Dot-sourcing and stray arguments: refused, in the host's scope and in a local one.
$unusual = [ordered]@{
    'dot-sourced' = { . $fixture -InjectFailure }
    'dot-sourced without a failure' = { . $fixture }
    'a separate Boolean after the switch' = { & $fixture -InjectFailure $true }
    'a Boolean in the scope of its caller' = { Invoke-Command -NoNewScope -ScriptBlock (Get-Command $fixture).ScriptBlock -ArgumentList $true }
    'a separate Boolean alone' = { & $fixture $true }
    'a number' = { & $fixture 1 }
}
function Test-Refused([scriptblock]$Call) {
    try { . $Call *> $null; return $false } catch { return $_.Exception.Message -like '*do not dot-source it*' -or $_.Exception.Message -like '*-InjectFailure and nothing else*' -or $_.FullyQualifiedErrorId -like 'PositionalParameterNotFound*' }
}
function Test-RefusedFromLocalScope([scriptblock]$Call) {
    function Get-Process { [CmdletBinding()]param([string]$Name, [int]$Id) }
    return Test-Refused $Call
}
function Test-AllRefused([scriptblock]$Afterwards, [string]$Label) {
    foreach ($name in $unusual.Keys) {
        Assert-True ((Test-Refused $unusual[$name]) -and (& $Afterwards)) "$name is refused, $Label"
        Assert-True ((Test-RefusedFromLocalScope $unusual[$name]) -and (& $Afterwards)) "$name is refused for a caller with its own substitute, $Label"
    }
}
# What the fixture leaves on this machine while it runs, and must not leave afterwards.
function Get-Leftovers {
    $software = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software')
    try { $keys = @($software.GetSubKeyNames() | Where-Object { $_ -like 'KmgOwnerFixture-*' }) } finally { $software.Dispose() }
    return (@(Get-ChildItem -LiteralPath ([IO.Path]::GetTempPath()) -Directory -Filter 'kmg-own-*' | ForEach-Object Name) + $keys | Sort-Object) -join ','
}
# Everything of a caller that the fixture could change: variables with their values, functions, place, leftovers.
function Get-CallerState {
    $automatic = '_', '?', '^', '$', 'PSItem', 'Error', 'StackTrace', 'LASTEXITCODE', 'MyInvocation', 'args', 'input', 'PSBoundParameters',
        'foreach', 'switch', 'Matches', 'PSCmdlet', 'before', 'after', 'message', 'strict'
    $rows = foreach ($scope in @('1', 'Script', 'Global')) {
        Get-Variable -Scope $scope | Where-Object { $_.Name -cnotin $automatic } | Sort-Object Name | ForEach-Object { "$scope|$($_.Name)|$($_.Value)" }
    }
    # Functions of a module are PowerShell's own: it loads those when they are first used, for any caller.
    $rows += Get-ChildItem -LiteralPath function:\ | Where-Object { -not $_.ModuleName } | Sort-Object Name | ForEach-Object { "function|$($_.Name)|$($_.Definition)" }
    return ($rows + (Get-Location).Path + (Get-Leftovers)) -join "`n"
}
# A caller that keeps its scope: the fixture's own script block runs in it twice. All is looked at before that scope ends.
function Test-RetainedCaller([scriptblock]$StillSees, [switch]$OwnSubstitute, [string]$Label) {
    Set-StrictMode -Off
    $ErrorActionPreference = 'Continue'
    $install = 'mine'; $state = 'mine'; $count = 'mine'
    if ($OwnSubstitute) { function Get-Process { [CmdletBinding()]param([string]$Name, [int]$Id) } }
    $block = (Get-Command $fixture).ScriptBlock
    foreach ($inject in @($false, $true)) {
        $end = if ($inject) { "after a failure, $Label" } else { "after an ordinary end, $Label" }
        $before = Get-CallerState
        $message = try {
            if ($inject) { Invoke-Command -NoNewScope -ScriptBlock $block -ArgumentList '-InjectFailure' *> $null }
            else { Invoke-Command -NoNewScope -ScriptBlock $block *> $null }
            $null
        } catch { $_.Exception.Message }
        $after = Get-CallerState
        $strict = try { $null = $neverDefinedAnywhere; 'off' } catch { 'on' }
        Assert-True ($message -ceq $(if ($inject) { 'Injected fixture failure.' } else { $null })) "the fixture in its caller's scope ends as intended $end ($message)"
        Assert-True (& $StillSees) "the caller still resolves its own process check $end"
        $changed = @(Compare-Object ($before -split "`n") ($after -split "`n") | ForEach-Object { $_.SideIndicator + $_.InputObject } | Select-Object -First 5) -join '; '
        Assert-True ($after -ceq $before -and $strict -ceq 'off') "the caller's variables, preferences and functions are as before $end ($changed)"
    }
}
$leftovers = Get-Leftovers
Test-RetainedCaller -Label 'with the original command' -StillSees {
    if (-not (Test-Original)) { return $false }
    Set-ControlledGame
    try { return @(Get-Process -Name Kingmaker).Id -eq 900001 -and (Test-GameSeen) } finally { Remove-Item -LiteralPath function:\Get-Process }
}
Assert-True (Test-Original) 'the original command is there after that caller'
try {
    Set-ControlledGame
    Test-RetainedCaller -Label 'with its own substitute over a global one' -OwnSubstitute -StillSees { @(Get-Process -Name Kingmaker).Count -eq 0 -and -not (Test-GameSeen) }
    Assert-True (Test-GameSeen) 'the next guard still sees the game after that caller'
} finally { Remove-Item -LiteralPath function:\Get-Process }
Test-AllRefused { Test-Original } 'the original command stays'
try {
    foreach ($fail in @($true, $false)) {
        $end = if ($fail) { 'after a failure' } else { 'after an ordinary end' }
        Assert-True ((Test-Fixture $fail) -and (Test-Original)) "the original command is there $end"
        Assert-True ((Test-FixtureFromLocalScope $fail) -and (Test-Original)) "a caller's own substitute ends with its scope $end"
        Set-ControlledGame
        Assert-True (Test-GameSeen) 'the guard sees the controlled game'
        if ($fail) { Test-AllRefused { Test-GameSeen } 'the next guard still sees the game' }
        Assert-True ((Test-Fixture $fail) -and (Test-GameSeen)) "the next guard still sees it $end"
        Assert-True ((Test-FixtureFromLocalScope $fail) -and (Test-GameSeen)) "also when the caller had a substitute of its own $end"
        Remove-Item -LiteralPath function:\Get-Process
    }
} finally { if (Test-Path -LiteralPath function:\Get-Process) { Remove-Item -LiteralPath function:\Get-Process } }
Assert-True ((Test-Original) -and (Get-Leftovers) -ceq $leftovers) 'nothing is left behind'
Write-Host "Owner configuration fixture cleanup tests PASS=$script:passes; no game started."
