using namespace Kingmaker.RuleSystem
using namespace Kingmaker.RuleSystem.Rules
using namespace Kingmaker.RuleSystem.Rules.Damage
using namespace Kingmaker.Controllers.Projectiles

# Offline managed checks in a fresh Windows PowerShell process. No game entry
# point, Harmony installation, scene, save or live Rulebook dispatch.
[CmdletBinding()]
param([string]$KingmakerInstallDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$managed = Join-Path $KingmakerInstallDir 'Kingmaker_Data\Managed'
$product = Join-Path $PSScriptRoot '..\artifacts\bin\Release\KingmakerGunslinger\KingmakerGunslinger.dll'
$binding = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$static = [Reflection.BindingFlags]'Static,NonPublic,Public'
$script:checks = 0

function Assert-Observation([bool]$condition, [string]$description) {
    if (-not $condition) { throw "FAILED $description" }
    $script:checks++
    Write-Output "PASS $description"
}

function Import-Reference([string]$file, [string]$expected) {
    if ((Get-FileHash -LiteralPath $file).Hash -ne $expected) { throw "Unexpected reference $file" }
    return [Reflection.Assembly]::LoadFrom($file)
}

$engine = Import-Reference "$managed\Assembly-CSharp.dll" '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb'
$harmony = Import-Reference "$managed\UnityModManager\0Harmony12.dll" 'aa1cd48317254985d8b700cc74953477d1b40c3022ce9aa4c95ed2b8327e1292'
$cotw = Import-Reference "$KingmakerInstallDir\Mods\CallOfTheWild\CallOfTheWild.dll" '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915'
$kmg = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $product).Path)
Write-Output "Managed checks only. Game $($engine.ManifestModule.ModuleVersionId), CotW $($cotw.ManifestModule.ModuleVersionId), KMG $((Get-FileHash $product).Hash)"

function Get-ModType([string]$name) { $kmg.GetType("KingmakerGunslinger.$name", $true) }
function Get-MemberValue($owner, [string]$name) { $owner.GetType().GetProperty($name, $binding).GetValue($owner) }
function New-FixtureObject([type]$type) { [Runtime.Serialization.FormatterServices]::GetUninitializedObject($type) }
function Set-FixtureField($owner, [string]$name, $value) { $owner.GetType().GetField($name, $binding).SetValue($owner, $value) }

$trace = Get-ModType 'Diagnostics.SpellstrikeDeliveryTrace'
function Get-TraceId($value) { $trace.GetMethod('Id', $static).Invoke($null, @($value)) }
function Get-PacketFields($packet) {
    $detail = $trace.GetMethod('DescribeDamage', $static).Invoke($null, @($packet))
    $fields = @{}
    foreach ($pair in $detail.TrimStart(';').Split(';')) {
        $name, $value = $pair.Split('=', 2)
        $fields.Add($name, $value)
    }
    return $fields
}

# Verify the single additional Harmony target without installing any patch.
$patch = Get-ModType 'Diagnostics.SpellstrikeDeflectionTracePatch'
$info = [Harmony12.HarmonyMethod]::Merge([Harmony12.HarmonyMethodExtensions]::GetHarmonyMethods($patch))
$original = $info.declaringType.GetMethod($info.methodName, $binding)
$postfix = $patch.GetMethod('Postfix', $static)
Assert-Observation ($info.declaringType -eq [Projectile] -and $info.methodName -ceq 'TryDeflectArrow' -and
    $original.ReturnType -eq [bool] -and $original.GetParameters().Length -eq 0 -and
    $postfix.ReturnType -eq [void] -and $postfix.GetParameters()[0].ParameterType -eq [Projectile] -and
    $postfix.GetParameters()[1].ParameterType -eq [bool]) 'Deflection postfix observes the Boolean by value'
Assert-Observation (-not (Get-ModType 'Diagnostics.CombatTraceSettings').GetProperty('Enabled', $static).GetValue($null)) 'Tracing starts off'

# A successful native eligibility result short-circuits the reach extension.
$reach = $cotw.GetType('CallOfTheWild.MagusArcana+Patch_UnitPartMagus_IsSuitableForEldritchArcherSpellStrike_Patch', $true)
$inputs = [object[]]@($null, $null, $true)
$reach.GetMethod('Postfix', $static).Invoke($null, $inputs)
Assert-Observation ($inputs[2] -eq $true) 'CotW preserves an already eligible spell'

$spec = (Get-ModType 'Firearms.ProductionFirearmCatalog').GetMethod('CreatePistol', $static).Invoke($null, $null)
$definition = Get-MemberValue $spec Definition
$rules = (Get-ModType 'Firearms.FirearmStateRules').GetMethod('CreateForDefinition', $static).Invoke($null, @($definition))
$stateType = Get-ModType 'Firearms.FirearmState'
$empty = $stateType.GetMethod('CreateEmpty', $static).Invoke($null, $null)
$load = (Get-ModType 'Firearms.FirearmStateMachine').GetMethod('Load', $static)
$service = [Activator]::CreateInstance((Get-ModType 'Firing.FirearmDischargeService'), $true)
$evaluate = $service.GetType().GetMethod('Evaluate', $binding, $null, [type[]]@($stateType), $null)
$catalog = Get-ModType 'Ammunition.ReloadAmmunitionProfileCatalog'
$cartridges = Get-ModType 'GunChemist.CartridgeResolutionRuntime'
$dice = [DiceFormula]::new((Get-MemberValue $spec DamageDiceCount), "D$(Get-MemberValue $spec DamageDieSides)")
Assert-Observation ($dice.Rolls -eq 1 -and $dice.Dice -eq [DiceType]::D8) 'Basic pistol catalog supplies 1d8'

# Supply just the donor's ranged attack type and the catalog dice. No
# blueprint registration or donor lookup is possible outside Unity.
$weaponType = [Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType]
$itemType = [Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon]
$kind = New-FixtureObject $weaponType
$item = New-FixtureObject $itemType
$weapon = New-FixtureObject ([Kingmaker.Items.ItemEntityWeapon])
$itemType.GetField('m_Type', $binding).SetValue($item, $kind)
[Kingmaker.Items.ItemEntity].GetField('m_Blueprint', $binding).SetValue($weapon, $item)
$isRanged = [Kingmaker.UnitLogic.Parts.UnitPartMagus].GetMethod('IsRangedWeapon', $static)
$noDamage = $itemType.GetProperty('HasNoDamage', $binding)
Assert-Observation (-not $isRanged.Invoke($null, @($weapon)) -and $noDamage.GetValue($item)) 'Melee and zero dice fail the two weapon gates'
$weaponType.GetField('m_AttackType', $binding).SetValue($kind, [AttackType]::Ranged)
$weaponType.GetField('m_BaseDamage', $binding).SetValue($kind, $dice)
Assert-Observation ($isRanged.Invoke($null, @($weapon)) -and -not $noDamage.GetValue($item)) 'Ranged donor with pistol dice passes both weapon gates'

foreach ($name in 'PaperCartridge', 'LooseBasic', 'FlareCartridge') {
    $ammo = Get-MemberValue ($catalog.GetField($name, $static).GetValue($null)) LoadedAmmunition
    $loaded = $load.Invoke($null, @($empty, $rules, $ammo, 1))
    $discharge = $evaluate.Invoke($service, @($loaded))
    Assert-Observation ((Get-MemberValue $discharge RoundsConsumed) -eq 1 -and
        (Get-MemberValue (Get-MemberValue $discharge After) IsEmpty) -and
        -not (Get-MemberValue $discharge ShouldForceMiss)) "$name consumes one round without forcing a miss"

    # Supply stat calculation output and a noncritical roll. Use the real
    # constructors and damage factory without a game, actors or rulebook.
    $attack = [RuleAttackWithWeapon]::new($null, $null, $weapon, 0)
    $desc = $attack.WeaponStats.DamageDescription[0]
    $desc.Dice = $itemType.GetProperty('BaseDamage', $binding).GetValue($item)
    $desc.TypeDescription.Type = [DamageType]::Physical
    $roll = [RuleAttackRoll]::new($null, $null, $attack.WeaponStats, 0)
    Set-FixtureField $attack '<AttackRoll>k__BackingField' $roll
    $roll.RuleAttackWithWeapon = $attack
    $roll.SetFake([AttackResult]::Hit)
    $packet = $attack.GetType().GetMethod('CreateRuleDealDamage', $binding).Invoke($attack, @($true))
    $resolve = [RuleAttackWithWeaponResolve]::new($attack, $packet)
    $physical = $packet.DamageBundle.WeaponDamage
    # A null display item avoids Unity localization. Only Flare registers.
    $cartridges.GetMethod('RegisterDischarge', $static).Invoke($null, @($roll, $null, $ammo))
    $cartridges.GetMethod('BeforeResolve', $static).Invoke($null, @($resolve))
    Assert-Observation ($physical -is [PhysicalDamage] -and $physical.Dice.Equals($dice) -and
        $physical.Half -eq ($name -eq 'FlareCartridge') -and [object]::ReferenceEquals($resolve.Damage, $packet)) "$name retains the packet, Half=$($physical.Half)"
    if ($name -eq 'PaperCartridge') { $paperResolve = $resolve }
}

# Return to Paper. Model the two launches explicitly. Spell
# ContextActionDealDamage can copy the weapon as well as the attack roll.
$resolve = $paperResolve
$roll = $resolve.AttackRoll
$packet = $resolve.Damage
$physical = $packet.DamageBundle.WeaponDamage
$bullet = New-FixtureObject ([Projectile])
$bullet.AttackRoll = $roll
$bullet.IsFromWeapon = $true
$bullet.OnHitTrigger = $resolve
$packet.Projectile = $bullet
$spell = New-FixtureObject ([Kingmaker.UnitLogic.Abilities.AbilityExecutionContext])
$spell.AttackRoll = $roll
$ray = New-FixtureObject ([Projectile])
$ray.AttackRoll = $spell.AttackRoll
$cold = [EnergyDamage]::new([DiceFormula]::new(5, 'D6'), 'Cold')
$bundle = [DamageBundle]::new([BaseDamage[]]@($cold))
$bundle.Weapon = $spell.AttackRoll.Weapon
$other = [RuleDealDamage]::new($null, $null, $bundle)
$other.AttackRoll = $spell.AttackRoll
$other.Projectile = $ray
$shot = Get-PacketFields $packet
$magic = Get-PacketFields $other
Assert-Observation ([object]::ReferenceEquals($packet.AttackRoll, $other.AttackRoll) -and
    $shot.bundleItem -eq (Get-TraceId $weapon) -and $shot.bundleItem -eq $magic.bundleItem -and
    $shot.packetProjectile -ne $magic.packetProjectile -and $shot.packetResolve -eq (Get-TraceId $resolve) -and
    $shot.matchesTrigger -eq 'True' -and $magic.matchesTrigger -eq '-' -and
    (Get-TraceId $bullet.OnHitTrigger.Damage) -eq (Get-TraceId $packet) -and
    (Get-TraceId $packet) -ne (Get-TraceId $other)) 'Same item and roll, distinct packets and projectiles'
$other.Projectile = $bullet
Assert-Observation ((Get-PacketFields $other).matchesTrigger -eq 'False') 'Wrong packet on the same projectile fails identity check'

# Supply ordinary unmodified die faces, not live rolls or HP changes.
foreach ($dr in 0, 5, 10) {
    $physical.SetReduction($dr)
    $faces = foreach ($face in 1..8) {
        $value = [DamageValue]::new($physical, $face, $face)
        $value.FinalValue
    }
    $values = [Collections.Generic.List[DamageValue]]::new()
    $values.Add($value)
    Set-FixtureField $packet '<ResultDamage>k__BackingField' $values
    $fields = Get-PacketFields $packet
    $expected = (1..8 | ForEach-Object { [Math]::Max(0, $_ - $dr) }) -join ','
    Assert-Observation (($faces -join ',') -eq $expected -and
        $fields.part0 -eq "Physical,raw:8,reduction:$dr,immune:False,half:False,afterReduction:$($faces[-1])" -and
        [DamageValue]::new($cold, 12, 12).FinalValue -eq 12) "DR $dr gives $expected, separate cold value stays 12"
}
$physical.Immune = $true
Assert-Observation ((Get-PacketFields $packet).part0 -match 'immune:True') 'Immunity stays distinguishable from reduction'

# These negative paths must return before dereferencing the absent game
# context. Never dispatch a positive hit into a live rulebook here.
[RuleAttackWithWeaponResolve]::new($attack, $null).OnTrigger($null)
$roll.SetFake([AttackResult]::Miss)
$resolve.OnTrigger($null)
Assert-Observation ($bullet.AttackResult -eq [AttackResult]::Hit -and -not $resolve.AttackRoll.IsHit -and
    -not $spell.AttackRoll.IsHit) 'Missing packet or changed hit stops resolution even with a stored projectile hit'
Write-Output "$script:checks managed checks passed. No native A-D trials or HP application."
