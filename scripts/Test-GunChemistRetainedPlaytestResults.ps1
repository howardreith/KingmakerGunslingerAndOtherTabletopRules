param([Parameter(Mandatory)][string]$ManagedDir,[Parameter(Mandatory)][string]$Harness,[Parameter(Mandatory)][string]$Preview,[Parameter(Mandatory)][string]$Cone)
$ErrorActionPreference='Stop'
if ((Get-FileHash $Preview).Hash -ne '85044c8113e8b7e97c916e5055c8eff0057735315b7a5fd810d162eca5fc0b1e' -or
    (Get-FileHash $Cone).Hash -ne 'a195c6f3a86d95904f326480dbd0402f04001ffdbb7e5e8a998cb88af6369487') {throw 'Changed raw evidence'}
foreach ($name in 'Newtonsoft.Json.dll','Assembly-CSharp.dll','UnityModManager/0Harmony12.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $name))
}
$t=[Reflection.Assembly]::LoadFrom($Harness).GetType('KmgLoaderCompatHarness.DeedLifecycleProbe',$true)
$compare=$t.GetMethod('SamePreviewItem',[Reflection.BindingFlags]'Static,NonPublic')
$fan=$t.GetMethod('ValidFanReadback',[Reflection.BindingFlags]'Static,NonPublic')
function Read-PlaytestObservation([string]$Path) {
    $json=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($Path))
    $label=$json.Properties() | Where-Object {$_.Name -like 'kmgDeedLifecycle*'}
    if (@($label).Count -ne 1) {throw 'Expected one observation'}
    return ,$label.Value
}
$bar=(Read-PlaytestObservation $Preview)['presentation']['actionBar']
$a=$bar['beforePreview']
$b=$bar['afterCancel']
if (!$compare.Invoke($null,@($a,$b))) {throw 'Preview rejected'}
$n=0
foreach ($field in $b.Properties()) {
    if ($field.Name -eq 'observedTicks') {continue}
    $altered=$b.DeepClone()
    $altered.Remove($field.Name) | Out-Null
    if ($compare.Invoke($null,@($a,$altered))) {throw "Accepted missing $($field.Name)"}
    $n++
}
"PASS original preview, $n missing properties rejected"
$rows=(Read-PlaytestObservation $Cone)['turns']
if ($rows.Count -ne 4) {throw 'Missing turns'}
foreach ($turn in $rows.Properties()) {
    $row=$turn.Value
    if (!$fan.Invoke($null,(,$row))) {throw "Incorrect classification $($turn.Name)"}
    foreach ($field in 'fanCount','conesDelta','misfiresDelta','fxFailure') {
        $bad=$row.DeepClone()
        $bad[$field]=[Newtonsoft.Json.Linq.JToken]::FromObject([int]$row[$field].ToString()+1)
        if ($fan.Invoke($null,(,$bad))) {throw "Accepted changed $field"}
    }
    "PASS $($turn.Name) $($row['classification'].ToString()) fan=$($row['fanCount'].ToString()) and four negative controls"
}
