using namespace Kingmaker.RuleSystem
using namespace Kingmaker.RuleSystem.Rules
using namespace Kingmaker.RuleSystem.Rules.Damage
using namespace Kingmaker.Controllers.Projectiles

# Offline managed checks in a fresh Windows PowerShell process. No game entry
# point, Harmony installation, scene, save or live Rulebook dispatch.
[CmdletBinding()]
param(
    [string]$KingmakerInstallDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker',
    [switch]$ShowSynthetic
)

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
# Exercise the compiled formatter with real rule objects and supplied callback
# outcomes. No engine deflection check is called. These are synthetic traces.
$reader = Join-Path $PSScriptRoot 'Read-SpellstrikeDelivery.ps1'
$mvid = $kmg.ManifestModule.ModuleVersionId
$format = $trace.GetMethod('DescribeEvent', $static)
$blueprintType = [Kingmaker.Blueprints.BlueprintScriptableObject]
$asset = $blueprintType.GetField('m_AssetGuid', $binding)
$asset.SetValue($item, 'a303d71d244640959827e9464df5a867')
$snowball = New-FixtureObject ([Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility])
$asset.SetValue($snowball, '9f10909f0be1f5141bf1c102041f93d9')
$ability = New-FixtureObject ([Kingmaker.UnitLogic.Abilities.AbilityData])
Set-FixtureField $ability Blueprint $snowball
$actor = New-FixtureObject ([Kingmaker.EntitySystem.Entities.UnitEntityData])
$target = New-FixtureObject ([Kingmaker.EntitySystem.Entities.UnitEntityData])
$combatState = New-FixtureObject ([Kingmaker.Controllers.Combat.UnitCombatState])
Set-FixtureField $target '<CombatState>k__BackingField' $combatState
$magus = [Kingmaker.UnitLogic.Parts.UnitPartMagus]::new()
$magus.EldritchArcher.Retain()
$label = [Func[Kingmaker.Blueprints.BlueprintScriptableObject,string]]{
    param($bp)
    if ([object]::ReferenceEquals($bp, $null)) { return '-' }
    if ([object]::ReferenceEquals($bp, $snowball)) { return 'Snowball' }
    return 'Pistol'
}
function Format-Callback($phase, $rule, [int]$hp, [int]$temp, $impact=$null, [bool]$deflected=$false) {
    $argsForTrace = [object[]]@($phase, $rule, $magus, $hp, $temp, $feature, $impact, $deflected, $now, $label)
    return '[combat][spellstrike.delivery] ' + $format.Invoke($null, $argsForTrace)
}
function Set-CalculatedResult($rule, $part, [int]$raw, [int]$total) {
    $calculation = [RuleCalculateDamage]::new($rule)
    $calculation.CalculatedDamage.Add([DamageValue]::new($part, $raw, $raw))
    Set-FixtureField $rule '<Calculate>k__BackingField' $calculation
    Set-FixtureField $rule '<ResultDamage>k__BackingField' $calculation.CalculatedDamage
    Set-FixtureField $rule '<DamageWithoutReduction>k__BackingField' $raw
    Set-FixtureField $rule '<DamageBeforeDifficulty>k__BackingField' $total
    Set-FixtureField $rule '<Damage>k__BackingField' $total
}
$redirectedResults = 'Miss','DodgeAC','Concealment'
function New-DeliverySample([string]$scenario, [string]$variant='') {
    $redirect = $scenario -in $redirectedResults
    $combat = $scenario -eq 'both' -or $redirect
    $deflected = $scenario -eq 'deflected'
    $feature = $scenario -in 'cooldown','deflected','expired'
    $hasSpell = $scenario -ne 'ordinary'
    $now = [timespan]::FromSeconds(100)
    $last = if ($scenario -eq 'expired') { 94 } elseif ($deflected) { 100 } else { 98 }
    Set-FixtureField $combatState 'm_LastDeflectArrowTime' ([timespan]::FromSeconds($last))
    Set-FixtureField $magus.Spellstrike m_Active $hasSpell
    Set-FixtureField $magus.SpellCombat m_Active $combat
    if ($hasSpell) { Set-FixtureField $magus '<EldritchArcherSpell>k__BackingField' $ability }
    $attack = [RuleAttackWithWeapon]::new($actor, $target, $weapon, 0)
    $attack.IsFirstAttack = $true
    $attack.IsFullAttack = $combat
    $attack.WeaponStats.DamageDescription[0].Dice = $dice
    $roll = [RuleAttackRoll]::new($actor, $target, $attack.WeaponStats, 0)
    $roll.RuleAttackWithWeapon = $attack
    $result = if ($redirect -or $scenario -eq 'ArmorAC') { [AttackResult]$scenario } else { [AttackResult]::Hit }
    $roll.SetFake($result)
    $miss = !$roll.IsHit
    $temp = if ($scenario -eq 'temporary') { 3 } else { 0 }
    $hp = 100
    $rows = @(
        Format-Callback 'weapon.before' $attack $hp $temp
        $null = (Get-ModType 'Firing.FirearmAttackPreview').GetMethod('Record', $static).Invoke($null, @($roll, $false, 1, 0))
        Format-Callback 'roll.after' $roll $hp $temp
        Set-FixtureField $attack '<AttackRoll>k__BackingField' $roll
        $weaponEvent = $null
        if (!$miss) { $weaponEvent = $attack.GetType().GetMethod('CreateRuleDealDamage', $binding).Invoke($attack, @($true)) }
        $resolve = [RuleAttackWithWeaponResolve]::new($attack, $weaponEvent)
        $bullet = [Projectile]::new()
        $bullet.AttackRoll = $roll
        $bullet.IsFromWeapon = $true
        $bullet.Target = [Kingmaker.Utility.TargetWrapper]::new($target)
        $bullet.OnHitTrigger = $resolve
        Set-FixtureField $attack '<Projectile>k__BackingField' $bullet
        if ($miss -or $variant -eq 'forcePoint') {
            # LaunchProjectile calculates a point while Target still holds the unit.
            $point = [UnityEngine.Vector3]::new(1, 2, 3)
            $bullet.MissTarget = [Kingmaker.Utility.TargetWrapper]::new($point, 0)
        }
        if (!$miss) { $weaponEvent.Projectile = $bullet }
        Set-FixtureField $magus '<EldritchArcherSpell>k__BackingField' $null
        Format-Callback 'weapon.after' $attack $hp $temp
        # First-tick redirect in 2.1.7b. The resolve retains the original unit.
        if ($redirect) { $bullet.Target = $bullet.MissTarget }
        switch ($variant) {
            'forcePoint' { $bullet.Target = $bullet.MissTarget }
            'otherUnit' { $bullet.Target = [Kingmaker.Utility.TargetWrapper]::new($actor) }
            'otherPoint' { $bullet.Target = [Kingmaker.Utility.TargetWrapper]::new($point, 0) }
            'unitAsPoint' {
                $bullet.MissTarget = [Kingmaker.Utility.TargetWrapper]::new($actor)
                $bullet.Target = $bullet.MissTarget
            }
            'nullPoint' { $bullet.MissTarget = $null; $bullet.Target = $null }
            'wrongResult' { $bullet.AttackResult = [AttackResult]::DodgeAC }
        }
        if ($hasSpell -and !$miss) {
            $spellEvent = [RuleDealDamage]::new($actor, $target, $bundle)
            $spellEvent.SourceAbility = $snowball
            $spellEvent.AttackRoll = $roll
            $spellEvent.Projectile = [Projectile]::new()
            $spellEvent.Projectile.AttackRoll = $roll
            Format-Callback 'damage.before' $spellEvent $hp $temp
            Set-CalculatedResult $spellEvent $cold 12 12
            $hp -= 12 - $temp
            $temp = 0
            Format-Callback 'damage.after' $spellEvent $hp $temp
        }
        Format-Callback 'weapon.impact' $resolve $hp $temp $bullet $deflected
        if (!$deflected) {
            Format-Callback 'resolve.before' $resolve $hp $temp
            if (!$miss) {
                Format-Callback 'damage.before' $weaponEvent $hp $temp
                $part = $weaponEvent.DamageBundle.WeaponDamage
                if ($scenario -eq 'reduced') { $part.SetReduction(10) }
                if ($scenario -eq 'immune') { $part.Immune = $true }
                $final = if ($part.Immune) { 0 } else { [DamageValue]::new($part, 6, 6).FinalValue }
                Set-CalculatedResult $weaponEvent $part 6 $final
                $hp -= $final
                Format-Callback 'damage.after' $weaponEvent $hp $temp
            }
            Format-Callback 'resolve.after' $resolve $hp $temp
        }
    )
    return @{Lines=$rows; AttackId=(Get-TraceId $attack); ExpectedMvid=$mvid}
}

$observations = @{}
foreach ($scenario in @('ordinary','both','cooldown','expired','deflected','reduced','immune','temporary','ArmorAC') + $redirectedResults) {
    $sample = New-DeliverySample $scenario
    $observations[$scenario] = & $reader @sample
    if ($ShowSynthetic) {
        Write-Output "SYNTHETIC scenario=$scenario attack=$($sample.AttackId) mvid=$mvid"
        $sample.Lines
    }
    if ($scenario -eq 'both') { $complete = $sample }
    if ($scenario -eq 'ordinary') { $ordinary = $sample }
    if ($scenario -eq 'Miss') { $missed = $sample }
}
$o = $observations
Assert-Observation ($o.ordinary.WeaponApplications -eq 1 -and $o.ordinary.Spells.Count -eq 0 -and $o.ordinary.Weapon.Final -eq 6) 'One ordinary application'
Assert-Observation ($o.both.Combat -eq 'True' -and $o.both.Strike -eq 'True' -and $o.both.Full -eq 'True' -and
    $o.both.Discharge -eq 'ordinary/1/0' -and $o.both.WeaponApplications -eq 1 -and $o.both.Spells.Count -eq 1 -and
    $o.both.First -ceq 'True' -and $o.both.Weapon.Event -ceq $o.both.QueuedDamage -and
    $o.both.Weapon.Parts[0] -cmatch '^Physical,.*afterReduction:6$' -and $o.both.Weapon.Final -eq 6 -and
    $o.both.Weapon.HPBefore -eq 88 -and $o.both.Weapon.HPAfter -eq 82 -and $o.both.Spells[0].HPBefore -eq 100 -and
    $o.both.Spells[0].Parts[0] -match '^Energy,energy:Cold,' -and $o.both.Spells[0].Final -eq 12) 'Separate physical and cold callbacks with both toggles supplied'
Assert-Observation ($o.deflected.Deflected -and $o.deflected.WeaponApplications -eq 0 -and $null -eq $o.deflected.Weapon -and
    $o.deflected.Spells.Count -eq 1 -and $o.deflected.Cooldown -eq '-') 'True deflection has no weapon resolve or zero-damage application'
Assert-Observation ($o.cooldown.DeflectFeature -eq 'True' -and !$o.cooldown.Deflected -and $o.cooldown.Cooldown -eq 'True' -and
    $o.cooldown.WeaponApplications -eq 1 -and $o.expired.Cooldown -eq 'False') 'Feature on cooldown is distinct from deflection, exact round expires'
Assert-Observation ($o.reduced.Outcome -eq 'AbsorbedByDR' -and $o.reduced.WeaponApplications -eq 1 -and
    $o.reduced.Weapon.Final -eq 0 -and $o.reduced.Weapon.HPBefore -eq $o.reduced.Weapon.HPAfter) 'DR consumes a resolved physical packet'
Assert-Observation ($o.immune.Outcome -eq 'ResolvedZero' -and $o.immune.Weapon.Parts[0] -match 'immune:True') 'Immune zero is not classified as DR'
foreach ($result in $redirectedResults) {
    $shot = $o[$result]
    Assert-Observation ($shot.Outcome -ceq 'Miss' -and $shot.Result -ceq $result -and $shot.OwnMissPoint -and
        $shot.First -ceq 'True' -and $shot.Combat -ceq 'True' -and $shot.Strike -ceq 'True' -and
        !$shot.Deflected -and $shot.QueuedDamage -eq '0' -and $shot.WeaponApplications -eq 0 -and
        $null -eq $shot.Weapon -and $shot.Spells.Count -eq 0) "$result uses its own point and applies no weapon or spell damage"
}
Assert-Observation ($o.ArmorAC.Outcome -ceq 'Miss' -and !$o.ArmorAC.OwnMissPoint -and
    $o.ArmorAC.WeaponApplications -eq 0 -and $o.ArmorAC.Spells.Count -eq 0) 'ArmorAC retains the unit despite a stored miss point'
Assert-Observation ($o.temporary.Spells[0].TempBefore -eq 3 -and $o.temporary.Spells[0].TempAfter -eq 0 -and
    $o.temporary.Spells[0].HPAfter -eq 91) 'HP and temporary HP retained on each event'
$combined = @($complete.Lines) + $ordinary.Lines
$single = & $reader -Lines $combined -AttackId $complete.AttackId -ExpectedMvid $mvid
Assert-Observation ($single.WeaponApplications -eq 1 -and $single.Spells.Count -eq 1) 'Neighboring attack cannot add another application'

function Assert-InvalidTrace([string[]]$rows, [string]$description, [long]$id=$complete.AttackId, [string]$reason='') {
    $failure = $null
    try { $null = & $reader -Lines $rows -AttackId $id -ExpectedMvid $mvid }
    catch { $failure = $_.Exception.Message }
    if ($reason -and $failure -cne $reason) { throw "FAILED $description. Expected '$reason', got '$failure'." }
    Assert-Observation ($null -ne $failure) $description
}
function Assert-InvalidImpact($scenario, $variant, $reason) {
    $invalid = New-DeliverySample $scenario $variant
    Assert-InvalidTrace $invalid.Lines "Reject $scenario with $variant" $invalid.AttackId $reason
}
Assert-InvalidImpact 'both' 'forcePoint' 'Impact does not target the original unit.'
Assert-InvalidImpact 'both' 'otherUnit' 'Impact does not target the original unit.'
Assert-InvalidImpact 'ArmorAC' 'forcePoint' 'Impact does not target the original unit.'
foreach ($variant in 'otherUnit','otherPoint','unitAsPoint','nullPoint') {
    Assert-InvalidImpact 'Miss' $variant 'Missing or unrelated miss point.'
}
Assert-InvalidImpact 'Miss' 'wrongResult' 'Projectile result disagrees with roll.'
$missRows = $missed.Lines
$contradiction = 'Contradictory hit or deflection evidence.'
Assert-InvalidTrace ($missRows -replace 'deflected=False','deflected=True') 'Reject deflected miss' $missed.AttackId $contradiction
$queued = $missRows -replace 'queuedDamage=0','queuedDamage=9999' -replace 'resolveDamage=0','resolveDamage=9999'
Assert-InvalidTrace $queued 'Reject queued damage on a miss' $missed.AttackId $contradiction
$callback = $missRows[-1] -replace 'phase=resolve.after','phase=damage.before'
Assert-InvalidTrace ($missRows + $callback) 'Reject damage on a miss' $missed.AttackId 'Miss produced a damage callback.'
$changedUnit = $missRows -replace '(phase=weapon.impact;.*;target=)\d+', '${1}9999'
Assert-InvalidTrace $changedUnit 'Reject changed original unit on a miss' $missed.AttackId 'Unbound target.'
$rows = $complete.Lines
Assert-InvalidTrace ($rows + $rows[-2]) 'Reject duplicated weapon application'
Assert-InvalidTrace ($rows | Where-Object { $_ -notmatch 'phase=weapon.impact' }) 'Reject missing impact'
Assert-InvalidTrace ($rows -replace 'resolveDamage=\d+', 'resolveDamage=0') 'Reject mismatched resolve damage'
Assert-InvalidTrace ($rows -replace 'sourceGuid=9f10909f0be1f5141bf1c102041f93d9', 'sourceGuid=-') 'Reject unrelated spell'
Assert-InvalidTrace ($rows -replace 'hp=82;', 'hp=80;') 'Reject unexplained HP delta'
Assert-InvalidTrace ($rows -replace ';temp=0;', ';') 'Reject missing temporary HP'
Assert-InvalidTrace ($rows -replace 'packetProjectile=\d+', 'packetProjectile=0') 'Reject unbound packet projectile'
Assert-InvalidTrace ($rows + ($rows[3..4] -replace ';event=\d+', ';event=9999')) 'Reject repeated spell projectile with another event ID'
Assert-InvalidTrace ($rows -replace 'phase=weapon.impact;event=\d+', 'phase=weapon.impact;event=9999') 'Reject swapped impact'
Assert-InvalidTrace ($rows -replace 'deflected=False', 'deflected=True') 'Reject deflected weapon that also resolves'
Assert-InvalidTrace ($rows -replace 'mvid=[0-9a-f-]+', 'mvid=00000000-0000-0000-0000-000000000000') 'Reject different DLL'
Assert-InvalidTrace ($rows + '[combat][spellstrike.observer-failed] weapon.impact') 'Reject observer fault'
Write-Output "$script:checks managed checks passed. Synthetic inputs only. No native trials or live HP application."
