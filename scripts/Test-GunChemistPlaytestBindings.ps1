param([Parameter(Mandatory)][string]$ManagedDir,[Parameter(Mandatory)][string]$ProductDll)
$ErrorActionPreference='Stop'
$flags=[Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly'
[void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir 'UnityModManager/0Harmony12.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir 'UnityModManager/UnityModManager.dll'))
$engine=[Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir 'Assembly-CSharp.dll'))
$product=[Reflection.Assembly]::LoadFrom((Resolve-Path $ProductDll).Path)
$preview='Firing.FirearmAttackPreview+'
foreach ($name in @(($preview+'ObserveOrder'),($preview+'Tooltip'),($preview+'EstimateCount'),($preview+'Cursor'),($preview+'StandardWhenLimited'),'GunChemist.GunChemistDiscoveryView','GunChemist.OrdnancePreferenceLoad','GunChemist.ClearMisfireCount')) {
    $patch=$product.GetType(('KingmakerGunslinger.'+$name),$true)
    $attr=@($patch.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'Harmony12.HarmonyPatch'})
    if ($attr.Count -ne 1) { throw "Missing patch on $name" }
    $arguments=$attr[0].ConstructorArguments
    $type=$arguments[0].Value
    $method=$arguments[1].Value
    if ($arguments.Count -eq 2) {
        $original=$type.GetMethod($method,$flags)
    } else {
        [type[]]$signature=@($arguments[2].Value | ForEach-Object {$_.Value})
        $original=$type.GetMethod($method,$flags,$null,$signature,$null)
    }
    if (!$original -or $original.DeclaringType.Assembly -ne $engine) { throw "Missing engine method for $name" }
    if ($name -eq ($preview+'ObserveOrder') -and (!$original.IsPrivate -or !$original.IsStatic -or $original.GetParameters().Count -ne 1 -or
        $original.GetParameters()[0].ParameterType.FullName -ne 'Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount' -or
        $original.ReturnType.GetGenericArguments()[0].GetField('Hand',$flags).FieldType.Name -ne 'WeaponSlot')) { throw 'Wrong native attack iterator' }
    "PASS $name $original"
}
