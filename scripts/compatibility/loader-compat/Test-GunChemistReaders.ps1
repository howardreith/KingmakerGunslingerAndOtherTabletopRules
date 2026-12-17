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
if ($count -lt 70) { throw 'Incomplete mutation set' }
"Completed $count offline reader checks. Synthetic controls do not establish native behavior."
