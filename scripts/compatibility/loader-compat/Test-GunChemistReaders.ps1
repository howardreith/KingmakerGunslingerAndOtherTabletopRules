[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ManagedDir,
    [Parameter(Mandatory)][string]$Harness,
    [Parameter(Mandatory)][string]$EvidenceDir,
    [string]$TurnResult,
    [string]$CombinedResult,
    [string]$Python = 'python'
)
$ErrorActionPreference = 'Stop'
foreach ($file in 'Newtonsoft.Json.dll', 'Assembly-CSharp.dll', 'UnityModManager/0Harmony12.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $file))
}
$type = [Reflection.Assembly]::LoadFrom($Harness).GetType('KmgLoaderCompatHarness.DeedLifecycleProbe',$true)
$extra = @()
if ($TurnResult) { $extra += $TurnResult }
if ($CombinedResult) {
    if (!$TurnResult) { throw 'Supply the historical turn controls too' }
    $extra += $CombinedResult
}
$json = & $Python (Join-Path $PSScriptRoot 'New-GunChemistReaderCases.py') $EvidenceDir @extra
if ($LASTEXITCODE) { throw 'Reader controls could not be generated' }
$cases = [Newtonsoft.Json.Linq.JArray]::Parse($json)
$count = 0
foreach ($case in $cases) {
    $name = $case['reader'].ToString()
    $method = $type.GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
    $parameters = $method.GetParameters()
    $values = [object[]]::new($parameters.Length)
    $values[0] = $case['row']
    for ($i = 1; $i -lt $values.Length; $i++) {
        $values[$i] = $case['args'][($i - 1)].ToObject($parameters[$i].ParameterType)
    }
    $actual = $method.Invoke($null, $values)
    if ($actual -ne $case['expected'].ToObject([bool])) {
        throw "Reader mismatch $name $($case['name'].ToString()) accepted=$actual"
    }
    $count++
    "PASS $name $($case['name'].ToString()) accepted=$actual"
}
$ruleReader = $type.GetMethod('MatchesRulesText', [Reflection.BindingFlags]'Static,NonPublic')
$single = 'Misfire on a natural 1'
$range = $single + [char]0x2013 + '5'
foreach ($sample in @(
    @{ text=$single; wanted=$single; accept=$true },
    @{ text=$range; wanted=$single; accept=$false },
    @{ text=$range; wanted=$range; accept=$true },
    @{ text=($range+'0'); wanted=$range; accept=$false },
    @{ text='Misfire value 0'; wanted=$single; accept=$false }
)) {
    $accepted = $ruleReader.Invoke($null, [object[]]@($sample.text, $sample.wanted))
    if ($accepted -ne $sample.accept) { throw "Incorrect misfire range match for $($sample.text)" }
    $count++
    "PASS MatchesRulesText $($sample.text) for $($sample.wanted) accepted=$accepted"
}
if ($count -lt 70) { throw 'Incomplete mutation set' }
"Completed $count offline reader checks. Synthetic controls do not establish native behavior."
