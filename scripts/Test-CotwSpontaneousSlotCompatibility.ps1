<# Executes the installed game/CotW methods and the compiled production
transpiler headlessly. Does NOT prove a saved campaign or native UI load. #>
[CmdletBinding()]
param(
    [string]$KingmakerInstallDir='C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker',
    [string]$ModAssemblyPath,
    # A controlled rebuild to load in place of the installed Call of the Wild.
    [string]$CallOfTheWildPath,
    # For a build the repair must leave alone: the answer the caller expects,
    # for example already-correct or unverified-prefix. Empty runs the full
    # behavior check of a repaired build.
    [string]$ExpectUntouched,
    # A provider that cannot share a process with the other checks.
    [ValidateSet('','twice','unreadable')]
    [string]$ProviderState = ''
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if(-not $ModAssemblyPath){$ModAssemblyPath=Join-Path $root 'artifacts/bin/Release/KingmakerGunslinger/KingmakerGunslinger.dll'}
$managed=Join-Path $KingmakerInstallDir 'Kingmaker_Data/Managed'
$cotwPath=if($CallOfTheWildPath){(Resolve-Path -LiteralPath $CallOfTheWildPath).Path}else{Join-Path $KingmakerInstallDir 'Mods/CallOfTheWild/CallOfTheWild.dll'}
$resolver=[ResolveEventHandler]{param($sender,$eventArgs)
    $file=([Reflection.AssemblyName]$eventArgs.Name).Name+'.dll'
    if($script:cotwInMemory -and $file -eq 'CallOfTheWild.dll'){return $script:cotwInMemory}
    foreach($directory in @($managed,(Join-Path $managed 'UnityModManager'),(Split-Path -Parent $cotwPath))) {
        $path=Join-Path $directory $file
        if(Test-Path -LiteralPath $path){return [Reflection.Assembly]::LoadFrom($path)}
    }
    return $null
}
$script:cotwInMemory=$null
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolver)
try {
    $refs=@((Join-Path $managed 'Assembly-CSharp.dll'),(Join-Path $managed 'UnityEngine.CoreModule.dll'),(Join-Path $managed 'UnityEngine.UI.dll'),
        (Join-Path $managed 'UnityModManager/0Harmony12.dll'),(Join-Path $managed 'UnityModManager/UnityModManager.dll'),$cotwPath)
    # Loaded from memory, the provider has no file whose bytes could be named.
    if($ProviderState -eq 'unreadable'){$script:cotwInMemory=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($cotwPath))}
    foreach($path in $refs){if(-not ($script:cotwInMemory -and $path -eq $cotwPath)){[void][Reflection.Assembly]::LoadFrom($path)}}
    $umm=[Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager/UnityModManager.dll'))
    # CotW's static settings constructor only reads settings.json. Supply the
    # normal installed path in this isolated process; never write that file.
    $umm.GetType('UnityModManagerNet.UnityModManager').GetField('<modsPath>k__BackingField',
        [Reflection.BindingFlags]'Static,NonPublic').SetValue($null,(Join-Path $KingmakerInstallDir 'Mods'))
    $mod=[Reflection.Assembly]::LoadFrom($ModAssemblyPath)
    Add-Type -Path (Join-Path $root 'tests/CotwSpontaneousSlotProbe.cs') -ReferencedAssemblies ($refs+@('System.Core'))
    try {if($ProviderState){[CotwSpontaneousSlotProbe]::RunProvider($mod,$ProviderState)}elseif($ExpectUntouched){[CotwSpontaneousSlotProbe]::RunUntouched($mod,$ExpectUntouched)}else{[CotwSpontaneousSlotProbe]::Run($mod)}} catch {Write-Output $_.Exception.ToString(); throw}
} finally {[AppDomain]::CurrentDomain.remove_AssemblyResolve($resolver)}
