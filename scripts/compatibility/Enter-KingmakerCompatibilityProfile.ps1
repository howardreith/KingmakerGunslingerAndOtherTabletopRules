[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory = $true)][ValidatePattern('^gunslinger(?:-[a-z0-9]+)*$')][string]$ProfileId,
    [Parameter(Mandatory = $true)][ValidatePattern('^[A-Za-z0-9._-]{1,100}$')][string]$RunId,
    [string]$KingmakerInstallDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker',
    [string]$ReferenceRoot = 'C:\Dev\KingmakerGunslingerLab\examples',
    [string]$PackagePath,
    [string]$StateRoot = 'C:\Dev\KingmakerGunslingerLab\compatibility-state',
    # BackupRoot and SettingsKeyPath of a run that protects the owner's configuration.
    [hashtable]$OwnerConfiguration
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'CompatibilityProfile.Common.ps1')
$root = Get-KmgCompatibilityRepositoryRoot
$expectedStateRoot = [IO.Path]::GetFullPath('C:\Dev\KingmakerGunslingerLab\compatibility-state').TrimEnd('\')
if (-not [IO.Path]::GetFullPath($StateRoot).TrimEnd('\').Equals($expectedStateRoot, [StringComparison]::OrdinalIgnoreCase)) { throw "Public transaction state root must be exact: $expectedStateRoot" }
$package = if ($PackagePath) { $PackagePath } else { Get-KmgCompatibilityDefaultPackage $root }
$resolution = Resolve-KmgCompatibilityProfile -ProfileId $ProfileId -ReferenceRoot $ReferenceRoot -PackagePath $package -KingmakerInstallDir $KingmakerInstallDir -RepositoryRoot $root
if (-not $PSCmdlet.ShouldProcess((Join-Path $KingmakerInstallDir 'Mods'), "enter isolated profile $($resolution.profileId), run $RunId")) { return }
$admission = @{}
if ($null -ne $OwnerConfiguration) {
    . (Join-Path $PSScriptRoot 'OwnerConfiguration.Common.ps1')
    $admission.LockedAdmission = { Assert-KmgOwnerConfigurationAdmission @OwnerConfiguration }
}
$state = Enter-KmgCompatibilityTransaction -Resolution $resolution -KingmakerInstallDir $KingmakerInstallDir -StateRoot $StateRoot -RunId $RunId @admission
Write-Host "Compatibility profile active: $($state.profileId), run $RunId"
Write-Output (Join-Path $StateRoot "$RunId\transaction.json")
