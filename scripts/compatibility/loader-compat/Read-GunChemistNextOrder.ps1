# Evaluate immutable handler results and corrupt only in-memory copies.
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
    (Get-FileHash -LiteralPath $Harness).Hash -ne $ExpectedHarnessHash) { throw 'Unexpected identity.' }
foreach ($file in 'Newtonsoft.Json.dll', 'Assembly-CSharp.dll', 'UnityModManager/0Harmony12.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $file))
}
$type = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Harness).Path).GetType('KmgLoaderCompatHarness.DeedLifecycleProbe',$true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$raw = [Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Resolve-Path -LiteralPath $ResultPath).Path))
$probe = @($raw.Properties() | Where-Object { $_.Name -in 'kmgDeedLifecycle_next-order','kmgDeedLifecycle_order-pacing' })
if ($probe.Count -ne 1) { throw 'Ambiguous comparison.' }
$rows = $probe[0].Value['nextOrder']
$checks = 0
function Test-Reading($Sample,[string]$Name) {
    $parameters = [object[]]::new(3)
    $parameters[0] = $Sample
    $parameters[1] = $Name -notin 'crossbow','pacedBow','fastBow'
    $parameters[2] = $Name -in 'infused','pacedGun','fastGun'
    if (!$type.GetMethod('FollowFirst',$flags).Invoke($null,$parameters)) { return $false }
    if ($Name -like 'fast*' -or $Name -like 'paced*') {
        $pair = [object[]]::new(2)
        $pair[0] = $Sample
        $pair[1] = $Name -like 'fast*'
        return $type.GetMethod('PacingTrace',$flags).Invoke($null,$pair)
    }
    $single = [object[]]::new(1)
    $single[0] = $Sample
    return ($type.GetMethod('FollowOpener',$flags).Invoke($null,$parameters) -and
        $type.GetMethod('FollowNext',$flags).Invoke($null,$single))
}
$names = @('crossbow','ordinary','infused')
if ($probe[0].Name -eq 'kmgDeedLifecycle_order-pacing') { $names += 'pacedBow','fastBow','pacedGun','fastGun' }
foreach ($name in $names) {
    $row = $rows[$name]
    if (!(Test-Reading $row $name)) { throw "Rejected $name" }
    $e = $row['lifecycle']
    $actions = @(for ($i=0; $i -lt $e.Count; $i++) { if ($e[$i]['event'].ToString() -eq 'action') { $i } })
    $last = $actions[2]
    $changes = @{
        "lifecycle[$last].result" = 'Interrupt'
        "lifecycle[$last].rolls[0].target" = 'other'
        'lifecycle[0].originalRan' = $false
        'lifecycle[0].entry.remaining' = $false
        'lifecycle[1].event' = 'interrupt'
    }
    if ($name -like 'fast*') {
        $advance = $last+1
        $stop = $last+2
        $changes["lifecycle[$advance].entry.remaining"] = $true
        $changes["lifecycle[$advance].originalRan"] = $false
        $changes["lifecycle[$stop].priorResult"] = 'None'
        $changes["lifecycle[$stop].frame"] = 0
    } elseif ($name -notlike 'paced*') {
        $next = $actions[3]
        $changes["lifecycle[$next].suppressed"] = $true
        $changes["lifecycle[$next].command"] = $row['commandId'].ToObject([int])
        $changes["lifecycle[$next].event"] = 'interrupt'
        $changes["lifecycle[$next].rolls[0].weapon"] = 0
        $debit = @(for ($i=0;$i -lt $row['changes'].Count;$i++) {
            if ($row['changes'][$i]['frame'].ToObject([int]) -eq $e[$next]['frame'].ToObject([int])+1) { $i }
        })
        if ($debit.Count -ne 1) { throw 'Missing unique next-frame debit' }
        $changes["changes[$($debit[0])].standard"] = 0
        if ($name -ne 'crossbow') {
            $changes["lifecycle[$next].owner"] = 0
            $changes['click.accepted'] = $false
            $changes['final.uses'] = -1
            $changes['final.stock.paperCartridges'] = -1
            $changes['boundRolls[2].delivered'] = $name -ne 'infused'
        }
    }
    foreach ($change in $changes.GetEnumerator()) {
        $copy = $row.DeepClone()
        $copy.SelectToken($change.Key).Replace([Newtonsoft.Json.Linq.JToken]::FromObject($change.Value))
        if (Test-Reading $copy $name) { throw "Accepted $name $($change.Key)" }
        $checks++
    }
    "$name $($row['commandResult'].ToString()) comparison verified"
}
"Rejected $checks mutations. Original session remains $($raw['status'].ToString())."
