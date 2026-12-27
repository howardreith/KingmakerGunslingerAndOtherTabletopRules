# Offline: resolves the product's complete Mounted Combat binding against the exact bytes of each recognized release.
# Nothing is patched and no game code runs. Each release loads in a process of its own, since all five share one assembly name.
param([Parameter(Mandatory)][string]$ProductDll, [string]$Mode,
    [string]$ManagedDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\Kingmaker_Data\Managed')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'LoaderCompat.Common.ps1')
. (Join-Path $PSScriptRoot 'BlackTentaclesProfile.Intake.ps1')
$ProductDll = (Resolve-Path -LiteralPath $ProductDll).Path

if (-not $Mode) {
    "product sha256=$(Get-LcSha256 $ProductDll) mvid=$([Reflection.Assembly]::ReflectionOnlyLoadFrom($ProductDll).ManifestModule.ModuleVersionId)"
    $failed = 0
    foreach ($one in @('paired','paired-023','paired-030','paired-0300','paired-0301')) {
        $out = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -ProductDll $ProductDll -Mode $one -ManagedDir $ManagedDir 2>&1
        if ($LASTEXITCODE -ne 0) { $failed++; "FAIL $one" }
        $out | ForEach-Object { [string]$_ }
    }
    "Mounted Combat contract: releases=5 failed=$failed. Offline member checks only."
    exit $failed
}

$pin = Get-LcTentaclePins $Mode
$place = if ($Mode -cmatch '^paired-(023|030|0300|0301)$') { "mounted-$($Matches[1])\reference\paired" } else { 'playtest-r2\reference\paired' }
$dll = Join-Path $script:LcLabRoot "private\black-tentacles\$place\Mods\KingmakerMountedCombat\KingmakerMountedCombat.dll"
if ((Get-LcSha256 $dll) -cne $pin.expectedSha256) { throw "The provider bytes differ for $($pin.version)." }
$folders = @($ManagedDir, (Join-Path $ManagedDir 'UnityModManager'))
$resolve = [ResolveEventHandler] {
    param($sender, $request)
    foreach ($folder in $folders) {
        $file = Join-Path $folder (([Reflection.AssemblyName]$request.Name).Name + '.dll')
        if (Test-Path -LiteralPath $file) { return [Reflection.Assembly]::LoadFrom($file) }
    }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolve)
$product = [Reflection.Assembly]::LoadFrom($ProductDll)
$provider = [Reflection.Assembly]::LoadFrom($dll)
$hidden = [Reflection.BindingFlags]'NonPublic, Static'
$build = $product.GetType('KingmakerGunslinger.Spells.BlackTentacles.TentacleMountedBuild', $true)
$escape = $product.GetType('KingmakerGunslinger.Spells.BlackTentacles.MountedEscape', $true)
$module = $provider.ManifestModule.ModuleVersionId
if ([string]$module -cne $pin.mvid) { throw "The module differs for $($pin.version)." }
$release = $build.GetMethod('Identify', [Reflection.BindingFlags]'NonPublic, Public, Static').Invoke($null, @($module, (Get-LcSha256 $dll)))
if ($release -cne $pin.version) { throw "The product names $($pin.version) '$release'." }
$bound = $escape.GetMethod('Bind', $hidden).Invoke($null, @($provider))
if (@($bound).Count -ne 7 -or @($bound) -contains $null) { throw 'Incomplete binding.' }

# The one text the product compares: it must be in the report of a ground click, and nowhere else in the release's service.
$text = [string]$escape.GetField('MoveRequest', $hidden).GetRawConstantValue()
$flags = [Reflection.BindingFlags]'NonPublic, Public, Static, Instance, DeclaredOnly'
$service = $provider.GetType('KingmakerMountedCombat.Integration.NativeMountedControlService', $true)
$places = @()
foreach ($type in @($service) + @($service.GetNestedTypes($flags))) {
    foreach ($method in $type.GetMethods($flags)) {
        $body = $method.GetMethodBody(); if (-not $body) { continue }
        $il = $body.GetILAsByteArray()
        for ($i = 0; $i -lt $il.Length - 4; $i++) {
            if ($il[$i] -ne 0x72 -or $il[$i + 4] -ne 0x70) { continue }
            try { $value = $provider.ManifestModule.ResolveString([BitConverter]::ToInt32($il, $i + 1)) } catch { continue }
            if ($value -ceq $text) { $places += $method.Name }
        }
    }
}
if ($places.Count -ne 1 -or $places[0] -cnotmatch 'OnMoveRequested') { throw "The report of a ground click differs: $($places -join ', ')" }
$generation = $escape.GetField('s_current', $hidden).GetValue($null)
"PASS $($pin.version) mvid=$module dll=$($pin.expectedSha256.Substring(0,16)) binds: $((@($bound) | ForEach-Object { $_.DeclaringType.Name + '.' + $_.Name }) -join ', '); generation: $($generation.Name)($($generation.GetParameters()[0].ParameterType.Name -replace '``.*','')); report: $($places[0])"
exit 0
