# Explain a specific native full-attack failure without changing the session verdict.
# Inputs are the matching compiled harness, original result and pinned references.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ManagedDir,
    [Parameter(Mandatory)][string]$Harness,
    [Parameter(Mandatory)][string]$ResultPath,
    [Parameter(Mandatory)][string]$ExpectedResultHash,
    [Parameter(Mandatory)][string]$ExpectedHarnessHash
)
$ErrorActionPreference = 'Stop'
if ((Get-FileHash -LiteralPath $ResultPath).Hash -ne $ExpectedResultHash -or
    (Get-FileHash -LiteralPath $Harness).Hash -ne $ExpectedHarnessHash) { throw 'Unmatched result or reader.' }
foreach ($file in 'Newtonsoft.Json.dll', 'Assembly-CSharp.dll', 'UnityModManager/0Harmony12.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $file))
}
$type = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Harness).Path).GetType('KmgLoaderCompatHarness.DeedLifecycleProbe',$true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$receipt = $type.GetMethod('LiveSequenceReceipts',$flags)
$actions = $type.GetMethod('FullActionResults',$flags)
$complete = $type.GetMethod('CompleteLiveSequence',$flags)
function Test-ExhaustedPlanAfterSuccess($Row,[string]$Name) {
    $args2 = [object[]]::new(2)
    $args2[0] = $Row
    $args2[1] = $Name
    $args1 = [object[]]::new(1)
    $args1[0] = $Row
    if (!$receipt.Invoke($null,$args2) -or !$actions.Invoke($null,$args1) -or
        $complete.Invoke($null,$args2)) { return $false }

    $sample = $Row.ToString() | ConvertFrom-Json
    $events = @($sample.lifecycle)
    if ($sample.valid -ne $false -or $sample.commandResult -cne 'Interrupt' -or
        $events.Count -ne (2*$sample.plannedAttacks+2)) { return $false }
    for ($i=0; $i -lt $sample.plannedAttacks; $i++) {
        $step = $events[2*$i]
        if ($step.event -cne 'advance' -or $step.started -ne $true -or
            $step.planRemaining -ne $true -or $events[2*$i+1].event -cne 'action') { return $false }
    }
    $last,$next,$stop = $events[-3,-2,-1]
    return ($last.result -ceq 'Success' -and $next.event -ceq 'advance' -and
        $next.priorResult -ceq 'Success' -and $next.planRemaining -eq $false -and
        $next.started -eq $false -and $next.frame -gt $last.frame -and
        $stop.event -ceq 'interrupt' -and $stop.frame -eq $next.frame -and
        $stop.priorResult -ceq 'Success' -and $stop.finished -eq $false -and
        $stop.callers -and $stop.callers[0] -ceq 'UnitAttack.OnTick')
}

$raw = [Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Resolve-Path -LiteralPath $ResultPath).Path))
$probe = $raw['kmgDeedLifecycle_sequence-reloads']
if ($raw['status'].ToString() -cne 'failed' -or $probe['script'].ToString() -cne 'gunChemistSequenceReloads') {
    throw 'Expected the original failed sequence probe.'
}
$count = 0
foreach ($name in 'normal','full','armDuring','offDuring') {
    $row = $probe['sequenceReloads'][$name]
    if (!(Test-ExhaustedPlanAfterSuccess $row $name)) { throw "Unexplained command ending in $name" }
    $events = $row['lifecycle']
    $last = $events.Count-3
    $next = $last+1
    $stop = $last+2
    $mutations = @{
        "lifecycle[$last].result" = 'Interrupt'
        "lifecycle[$next].planRemaining" = $true
        "lifecycle[$next].started" = $true
        "lifecycle[$stop].callers[0]" = 'UnitCommands.InterruptAll'
        "lifecycle[$stop].priorResult" = 'None'
        "lifecycle[$stop].frame" = 0
        "lifecycle[$stop].command" = 0
        'lifecycle[1].event' = 'interrupt'
        'attackRolls' = 2
        'plannedAttacks' = 4
        'boundRolls[2].targetId' = 'other'
        'reloads[0].succeeded' = $false
    }
    foreach ($change in $mutations.GetEnumerator()) {
        $copy = $row.DeepClone()
        $copy.SelectToken($change.Key).Replace([Newtonsoft.Json.Linq.JToken]::FromObject($change.Value))
        if (Test-ExhaustedPlanAfterSuccess $copy $name) { throw "Accepted $name $($change.Key)" }
        $count++
    }
    $a = $events[$last]['frame'].ToString()
    $b = $events[$stop]['frame'].ToString()
    "$name final action Success at $a, exhausted plan and UnitAttack.OnTick Interrupt at $b. Terminal check remains FAIL."
}
"Rejected $count mutated traces. Original session remains FAIL."
