<# Asks the compiled production contract about one pair of provider files.
Reads the assemblies; it neither starts the game nor runs provider code. Give
the reference pair with -Reference, or a controlled rebuild with the
requirements it must fail. Expected failures are the caller's statement. #>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$KingmakerInstallDir,
    [Parameter(Mandatory=$true)][string]$ModAssemblyPath,
    [string]$FavoredClassPath,
    [string]$CallOfTheWildPath,
    # Comma-separated requirement names. Empty means that every one is met.
    [string]$ExpectFailures='',
    [switch]$Reference
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$managed=Join-Path $KingmakerInstallDir 'Kingmaker_Data/Managed'
if(-not $FavoredClassPath){$FavoredClassPath=Join-Path $KingmakerInstallDir 'Mods/ZFavoredClass/ZFavoredClass.dll'}
if(-not $CallOfTheWildPath){$CallOfTheWildPath=Join-Path $KingmakerInstallDir 'Mods/CallOfTheWild/CallOfTheWild.dll'}
$cotw=[Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $CallOfTheWildPath).Path)
$resolver=[ResolveEventHandler]{param($sender,$eventArgs)
    $name=([Reflection.AssemblyName]$eventArgs.Name).Name
    if($name -eq 'CallOfTheWild'){return $cotw}
    foreach($directory in @($managed,(Join-Path $managed 'UnityModManager'))) {
        $path=Join-Path $directory ($name+'.dll')
        if(Test-Path -LiteralPath $path){return [Reflection.Assembly]::LoadFrom($path)}
    }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolver)
try {
    $host_=[Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $FavoredClassPath).Path)
    $mod=[Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $ModAssemblyPath).Path)
    Add-Type -Path (Join-Path $root 'tests/ProviderContractProbe.cs') -ReferencedAssemblies 'System.Core'
    $expected=[string[]]@($ExpectFailures.Split(',')|Where-Object{$_})
    [ProviderContractProbe]::Run($mod,$host_,$cotw,$expected,[bool]$Reference)
} finally {[AppDomain]::CurrentDomain.remove_AssemblyResolve($resolver)}
