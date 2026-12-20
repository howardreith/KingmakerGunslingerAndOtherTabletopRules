# Offline admission checks. Uses the compiled loader harness and request model.
# All names below are synthetic. No profile, save, registry or game is opened.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$HarnessDir,
    [string]$ManagedDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\Kingmaker_Data\Managed'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
foreach ($reference in 'Newtonsoft.Json.dll','Assembly-CSharp.dll') {
    $null = [Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $reference))
}
$dll = (Resolve-Path -LiteralPath (Join-Path $HarnessDir 'KmgLoaderCompatHarness.dll')).Path
$harness = [Reflection.Assembly]::LoadFrom($dll)
$type = $harness.GetType('KmgLoaderCompatHarness.SpellstrikeFixture', $true)
$requestType = $harness.GetType('KmgLoaderCompatHarness.HarnessRequest', $true)
$accept = $type.GetMethod('Accepts', [Reflection.BindingFlags]'NonPublic,Static')
$hashCheck = $type.GetMethod('AcceptsHash', [Reflection.BindingFlags]'NonPublic,Static')
$session = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'sessions/firearm-spellstrike.json') | ConvertFrom-Json
$launch = $session.launches[0]
$case = $launch.harness
$sessionId = '20000101T000000Z-owner-0.33.0-' + $session.name
$folder = 'C:\Dev\KingmakerGunslingerLab\runtime-evidence\loader-compat\' + $sessionId
$label = '01-' + $launch.label
$profile = $folder + '\profile'
$saves = $profile + '\Saved Games'
$inputJson = [ordered]@{
    runId = "$sessionId-$label"
    evidenceDir = "$folder\$label\harness"
    profileDir = $profile
    save = $case.save
    steps = $case.steps
    exitAfterCompletion = $true
} | ConvertTo-Json -Depth 12 -Compress
$script:passed = 0
function Confirm-Result([bool]$actual, [bool]$expected, [string]$label) {
    if ($actual -ne $expected) { throw "Unexpected result for $label" }
    $script:passed++
    Write-Output "PASS $label"
}
function Test-Request([string]$label, [bool]$expected, [scriptblock]$change, [string]$path=$saves) {
    $r = [Newtonsoft.Json.JsonConvert]::DeserializeObject($inputJson, $requestType)
    & $change $r
    Confirm-Result ($accept.Invoke($null, @($r, $path))) $expected $label
}
Write-Output "Harness SHA256 $((Get-FileHash -LiteralPath $dll).Hash)"
Confirm-Result ($session.launches.Count -eq 1 -and $session.fixtureSaves.Count -eq 1 -and
    $session.fixtureSaves[0] -ceq $case.save -and $session.ownerMods.Count -eq 1 -and
    $session.ownerMods[0] -ceq 'CallOfTheWild' -and
    $case.steps[1].invariants.comparison -ceq 'controls') $true 'One mod-only copy, CotW and only the initial comparison by default'
Test-Request 'Controls' $true {}
Test-Request 'Crossbow follow-up' $true {param($r) $r.Steps[1].Invariants['comparison']='crossbowCombat'}
Test-Request 'Ray follow-up' $true {param($r) $r.Steps[1].Invariants['comparison']='scorchingRay'}
Test-Request 'Wrong fixture' $false {param($r) $r.Save='other.zks'}
Test-Request 'Baseline' $false {param($r) $r.Save='Manual_298_KMG_AUTOMATION_BASELINE.zks'}
Test-Request 'Working' $false {param($r) $r.Save='Manual_299_KMG_AUTOMATION_WORKING.zks'}
Test-Request 'Missing fixture' $false {param($r) $r.Save=''}
Test-Request 'Unrelated save path' $false {} "$profile\Other"
Test-Request 'Wrong profile' $false {param($r) $r.ProfileDir='C:\Other\profile'} 'C:\Other\profile\Saved Games'
Test-Request 'Wrong run' $false {param($r) $r.RunId='unrelated'}
Test-Request 'Unrelated evidence' $false {param($r) $r.EvidenceDir='C:\Other'}
Test-Request 'Missing provider check' $false {param($r) $r.Steps[0].Match='KingmakerGunslinger'}
Test-Request 'Unknown selection' $false {param($r) $r.Steps[1].Invariants['comparison']='all'}
Test-Request 'Additional parameter' $false {param($r) $r.Steps[1].Invariants.Add('seed','1')}
Test-Request 'Additional step' $false {param($r) $r.Steps.Add($r.Steps[1])}
Test-Request 'Additional condition' $false {param($r) $r.Conditions.Add('test','true')}
Test-Request 'Save request' $false {param($r) $r.Steps[1].Save=$true}
Test-Request 'Continue on failure' $false {param($r) $r.Steps[1].ContinueOnFailure=$true}
Test-Request 'Failure designated success' $false {param($r) $r.Steps[1].ExpectFailure='failure'}
Test-Request 'Exit disabled' $false {param($r) $r.ExitAfterCompletion=$false}
$expected = '0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249'
Confirm-Result ($hashCheck.Invoke($null,@($expected))) $true 'Recorded fixture hash'
Confirm-Result ($hashCheck.Invoke($null,@('0' * 64))) $false 'Wrong fixture hash'
Write-Output "$script:passed offline checks passed. No save access or native trials."
