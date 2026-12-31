# Offline admission and behavior checks against the compiled loader harness.
# All names below are synthetic. No profile, save, registry or game is opened.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$HarnessDir,
    [string]$ManagedDir = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\Kingmaker_Data\Managed'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
foreach ($reference in 'Newtonsoft.Json.dll','Assembly-CSharp.dll') {
    $null = [Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir $reference))
}
$dll = (Resolve-Path -LiteralPath (Join-Path $HarnessDir 'KmgLoaderCompatHarness.dll')).Path
$harness = [Reflection.Assembly]::LoadFrom($dll)
$type = $harness.GetType('KmgLoaderCompatHarness.SpellstrikeFixture', $true)
$requestType = $harness.GetType('KmgLoaderCompatHarness.HarnessRequest', $true)
$accept = $type.GetMethod('Accepts', [Reflection.BindingFlags]'NonPublic,Static')
$hashCheck = $type.GetMethod('AcceptsHash', [Reflection.BindingFlags]'NonPublic,Static')
$session = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'sessions/firearm-spellstrike.json') | ConvertFrom-Json
$launch = $session.launches[0]
$case = $launch.harness
$sessionId = '20000101T000000Z-owner-0.33.0-' + $session.name
$folder = 'C:\Dev\KingmakerGunslingerLab\runtime-evidence\loader-compat\' + $sessionId
$label = '01-' + $launch.label
$profile = $folder + '\profile'
$saves = $profile + '\Saved Games'
$inputJson = [ordered]@{
    runId = "$sessionId-$label"
    evidenceDir = "$folder\$label\harness"
    profileDir = $profile
    save = $case.save
    steps = $case.steps
    exitAfterCompletion = $true
} | ConvertTo-Json -Depth 12 -Compress
$script:passed = 0
function Confirm-Result([bool]$actual, [bool]$expected, [string]$label) {
    if ($actual -ne $expected) { throw "Unexpected result for $label" }
    $script:passed++
    Write-Output "PASS $label"
}
function Test-Request([string]$label, [bool]$expected, [scriptblock]$change, [string]$path=$saves) {
    $r = [Newtonsoft.Json.JsonConvert]::DeserializeObject($inputJson, $requestType)
    & $change $r
    Confirm-Result ($accept.Invoke($null, @($r, $path))) $expected $label
}
Write-Output "Harness SHA256 $((Get-FileHash -LiteralPath $dll).Hash)"
Confirm-Result ($session.launches.Count -eq 1 -and $session.fixtureSaves.Count -eq 1 -and
    $session.fixtureSaves[0] -ceq $case.save -and $session.ownerMods.Count -eq 1 -and
    $session.ownerMods[0] -ceq 'CallOfTheWild' -and
    $case.steps[1].invariants.comparison -ceq 'controls') $true 'One mod-only copy, CotW and only the initial comparison by default'
Test-Request 'Controls' $true {}
Test-Request 'Crossbow follow-up' $true {param($r) $r.Steps[1].Invariants['comparison']='crossbowCombat'}
Test-Request 'Ray follow-up' $true {param($r) $r.Steps[1].Invariants['comparison']='scorchingRay'}
Test-Request 'Standalone pistol Snowball' $true {param($r) $r.Steps[1].Invariants['comparison']='snowball'}
Test-Request 'Wrong fixture' $false {param($r) $r.Save='other.zks'}
Test-Request 'Baseline' $false {param($r) $r.Save='Manual_298_KMG_AUTOMATION_BASELINE.zks'}
Test-Request 'Working' $false {param($r) $r.Save='Manual_299_KMG_AUTOMATION_WORKING.zks'}
Test-Request 'Missing fixture' $false {param($r) $r.Save=''}
Test-Request 'Unrelated save path' $false {} "$profile\Other"
Test-Request 'Wrong profile' $false {param($r) $r.ProfileDir='C:\Other\profile'} 'C:\Other\profile\Saved Games'
Test-Request 'Wrong run' $false {param($r) $r.RunId='unrelated'}
Test-Request 'Unrelated evidence' $false {param($r) $r.EvidenceDir='C:\Other'}
Test-Request 'Missing provider check' $false {param($r) $r.Steps[0].Match='KingmakerGunslinger'}
Test-Request 'Unknown selection' $false {param($r) $r.Steps[1].Invariants['comparison']='all'}
Test-Request 'Additional parameter' $false {param($r) $r.Steps[1].Invariants.Add('seed','1')}
Test-Request 'Additional step' $false {param($r) $r.Steps.Add($r.Steps[1])}
Test-Request 'Additional condition' $false {param($r) $r.Conditions.Add('test','true')}
Test-Request 'Save request' $false {param($r) $r.Steps[1].Save=$true}
Test-Request 'Continue on failure' $false {param($r) $r.Steps[1].ContinueOnFailure=$true}
Test-Request 'Failure designated success' $false {param($r) $r.Steps[1].ExpectFailure='failure'}
Test-Request 'Exit disabled' $false {param($r) $r.ExitAfterCompletion=$false}
$expected = '0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249'
Confirm-Result ($hashCheck.Invoke($null,@($expected))) $true 'Recorded fixture hash'
Confirm-Result ($hashCheck.Invoke($null,@('0' * 64))) $false 'Wrong fixture hash'
# Use inert instances of the installed managed types. No Unity constructors,
# level-ups, event dispatch, game loop or native damage calculations run here.
function New-TrialObject([type]$class) {
    [Runtime.Serialization.FormatterServices]::GetUninitializedObject($class)
}
function Set-TrialField($instance, [string]$field, $value) {
    $class = $instance.GetType()
    while ($null -ne $class) {
        $info = $class.GetField($field, [Reflection.BindingFlags]'Instance,Public,NonPublic,DeclaredOnly')
        if ($info) {
            $info.SetValue($instance, $value)
            return
        }
        $class = $class.BaseType
    }
    throw "Missing field $field"
}

# F4. Also inspect the compiled path that supplies the book to these checks.
$null = [Reflection.Assembly]::LoadFrom((Join-Path $ManagedDir 'UnityModManager/dnlib.dll'))
$module = [dnlib.DotNet.ModuleDefMD]::Load($dll)
try {
    $probe = $module.Find('KmgLoaderCompatHarness.DeedLifecycleProbe', $false)
    $ops = @($probe.FindMethod('LevelArcher').Body.Instructions | ForEach-Object {
        if ($_.Operand -is [dnlib.DotNet.IMethod]) { $_.Operand.Name.String }
    })
    $actions = $ops | Where-Object { $_ -in 'SelectClass','ApplyClassMechanics','ApplySpellbook','Invoke','Cancel' }
    Confirm-Result (($actions -join ' ') -ceq 'SelectClass ApplyClassMechanics ApplySpellbook Invoke Cancel') $true 'Compiled Magus level applies spellbook between class mechanics and commit'
} finally { $module.Dispose() }

$bookCheck = $harness.GetType('KmgLoaderCompatHarness.SpellstrikeSlots', $true)
$one = [Kingmaker.UnitLogic.SpellSlot]::new(1,0,0)
$two = [Kingmaker.UnitLogic.SpellSlot]::new(2,0,0)
$one.Spell = New-TrialObject ([Kingmaker.UnitLogic.Abilities.AbilityData])
$two.Spell = New-TrialObject ([Kingmaker.UnitLogic.Abilities.AbilityData])
$one.Available = $two.Available = $true
$slots = [Kingmaker.UnitLogic.SpellSlot[]]@($one,$two)
Confirm-Result ($bookCheck::Ready(19,$false,$true,$one,$two)) $true 'CL 19 with first and second levels prepared'
Confirm-Result ($bookCheck::Ready(18,$false,$true,$one,$two)) $false 'Underleveled book'
Confirm-Result ($bookCheck::Ready(19,$true,$true,$one,$two)) $false 'Spontaneous book'
Confirm-Result ($bookCheck::Ready(19,$false,$false,$one,$two)) $false 'Different book'
Confirm-Result ($bookCheck::Ready(19,$false,$true,$null,$two)) $false 'No first-level slot'
Confirm-Result ($bookCheck::Ready(19,$false,$true,$one,$one)) $false 'No second-level slot'
Confirm-Result ($bookCheck::SpentOnly($null,$slots,$slots)) $true 'Ordinary attack spends nothing'
Confirm-Result ($bookCheck::SpentOnly($one,$slots,$slots)) $false 'Unspent selected slot'
$two.Spend()
Confirm-Result ($bookCheck::Ready(19,$false,$true,$one,$two)) $false 'Spent second-level slot'
Confirm-Result ($bookCheck::SpentOnly($two,$slots,$slots)) $true 'Ray spends its selected slot'
Confirm-Result ($bookCheck::SpentOnly($one,$slots,$slots)) $false 'Wrong spell spent'
Confirm-Result ($bookCheck::SpentOnly($null,$slots,$slots)) $false 'Unexpected spend on ordinary shot'
$one.Spend()
Confirm-Result ($bookCheck::SpentOnly($one,$slots,$slots)) $false 'Double spend'
$two.Available = $true
Confirm-Result ($bookCheck::SpentOnly($one,$slots,$slots)) $true 'Snowball spends its selected slot'
Confirm-Result ($bookCheck::SpentOnly($one,$slots,@($two))) $false 'Selected slot disappeared'
$one.Available = $true

# F5. The same turn object can appear in many polls, including across a status change.
$turns = [Activator]::CreateInstance($harness.GetType('KmgLoaderCompatHarness.SpellstrikeTurns',$true), $true)
$turnType = $turns.GetType()
$ignored = [Kingmaker.Utility.CountableFlag]::new()
$release = $turnType::ExcludeBystander($ignored)
Confirm-Result ($ignored.Count -eq 1) $true 'Bystander excluded from native combat joins'
Confirm-Result ($null -eq $turnType::ExcludeBystander($ignored) -and $ignored.Count -eq 1) $true 'Leave existing combat hold untouched'
$release.Invoke()
Confirm-Result ($ignored.Count -eq 0) $true 'Bystander flag restored'
$release = $turnType::ExcludeBystander($ignored)
$ignored.Retain()
$reported = $false
try { $release.Invoke() } catch { $reported = $_.Exception.GetBaseException().Message -ceq 'Bystander combat flag changed.' }
Confirm-Result ($reported -and $ignored.Count -eq 1) $true 'Report changed hold and preserve foreign retain'
$ignored.Release()
$release = $turnType::ExcludeBystander($ignored)
$ignored.Release()
$reported = $false
try { $release.Invoke() } catch { $reported = $_.Exception.GetBaseException().Message -ceq 'Bystander combat hold lost.' }
Confirm-Result ($reported -and $ignored.Count -eq 0) $true 'Do not release a lost hold'
$party = New-TrialObject ([TurnBased.Controllers.TurnController])
$archer = New-TrialObject ([TurnBased.Controllers.TurnController])
$other = New-TrialObject ([TurnBased.Controllers.TurnController])
foreach ($turn in $party,$archer,$other) {
    Set-TrialField $turn '<Status>k__BackingField' ([TurnBased.Controllers.TurnController+TurnStatus]::Preparing)
}
Confirm-Result ($turns.Claim($other,$false,$false,$false,$false,0) -ceq 'unexpected') $true 'Unknown unit cannot pass'
Confirm-Result ($turns.Claim($party,$false,$true,$true,$false,0) -ceq 'wait') $true 'UI blocks pass'
Confirm-Result ($turns.Claim($party,$false,$true,$false,$true,0) -ceq 'wait') $true 'Active command blocks pass'
Confirm-Result ($turns.Claim($party,$false,$true,$false,$false,1) -ceq 'wait') $true 'Queue blocks pass'
Confirm-Result ($turns.Claim($party,$false,$true,$false,$false,0) -ceq 'pass') $true 'Pass idle Preparing party member'
Confirm-Result ($turns.Claim($party,$false,$true,$false,$false,0) -ceq 'wait') $true 'Never pass twice'
Confirm-Result ($turns.Claim($archer,$true,$true,$true,$false,0) -ceq 'wait') $true 'UI blocks archer'
Confirm-Result ($turns.Claim($archer,$true,$true,$false,$false,1) -ceq 'wait') $true 'Queue blocks archer'
Confirm-Result ($turns.Claim($archer,$true,$true,$false,$true,0) -ceq 'wait') $true 'Active command blocks archer'
Confirm-Result ($turns.Claim($archer,$true,$true,$false,$false,0) -ceq 'archer') $true 'Drive idle Preparing archer'
Set-TrialField $archer '<Status>k__BackingField' ([TurnBased.Controllers.TurnController+TurnStatus]::Acting)
Confirm-Result ($turns.Claim($archer,$true,$true,$false,$false,0) -ceq 'wait') $true 'Acting transition cannot reissue'
$fresh = New-TrialObject ([TurnBased.Controllers.TurnController])
Confirm-Result ($turns.Claim($fresh,$true,$true,$false,$false,0) -ceq 'wait') $true 'Ignore noninteractive state'
Set-TrialField $fresh '<Status>k__BackingField' ([TurnBased.Controllers.TurnController+TurnStatus]::Acting)
Confirm-Result ($turns.Claim($fresh,$true,$true,$false,$false,0) -ceq 'archer') $true 'Drive fresh Acting archer'

# F6. Deliver the event first, bind the shared weapon roll after dispatch,
# then simulate a delayed second projectile and an independently ending process.
$attemptType = $harness.GetType('KmgLoaderCompatHarness.SpellstrikeAttempt',$true)
$actor = New-TrialObject ([Kingmaker.EntitySystem.Entities.UnitEntityData])
$target = New-TrialObject ([Kingmaker.EntitySystem.Entities.UnitEntityData])
$destination = New-TrialObject ([Kingmaker.Utility.TargetWrapper])
Set-TrialField $destination 'Unit' $target
$roll = New-TrialObject ([Kingmaker.RuleSystem.Rules.RuleAttackRoll])
$later = New-TrialObject ([Kingmaker.RuleSystem.Rules.RuleAttackRoll])
$cmd = New-TrialObject ([Kingmaker.UnitLogic.Commands.UnitUseAbility])
$cast = New-TrialObject ([Kingmaker.RuleSystem.Rules.Abilities.RuleCastSpell])
$context = New-TrialObject ([Kingmaker.UnitLogic.Abilities.AbilityExecutionContext])
$process = New-TrialObject ([Kingmaker.Controllers.AbilityExecutionProcess])
$attempt = [Activator]::CreateInstance($attemptType,@($actor,$target,$one.Spell,$cmd))
$ordinary = [Activator]::CreateInstance($attemptType,@($actor,$target,$null,$cmd))
function Test-Poll($capture, [string]$status, [bool]$done, [string]$label,
    [bool]$active=$false, [int]$queued=0, [int]$flying=0, $first=$roll) {
    $result = $capture.Poll($active,$queued,$flying,$first)
    $valid = $result -eq $done -and $capture.Status -ceq $status
    if (!$valid) { $label += " expected $status (done=$done), got $($capture.Status) (done=$result)" }
    Confirm-Result $valid $true $label
}
Test-Poll $attempt 'command' $false 'Command still running'
Set-TrialField $cmd '<IsFinished>k__BackingField' $true
Set-TrialField $cmd '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Interrupt)
Test-Poll $attempt 'interrupted-before-action' $true 'Pre-action interruption terminates incomplete'
Confirm-Result ($turns.Claim($fresh,$true,$true,$false,$false,0) -ceq 'wait' -and $one.Available) $true 'No reissue on interrupted turn'
Set-TrialField $cmd '<IsActed>k__BackingField' $true
Test-Poll $attempt 'command-failed' $true 'Post-action interruption terminates incomplete'
Set-TrialField $cmd '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
Test-Poll $ordinary 'complete' $true 'A needs no cast'
Confirm-Result ($ordinary.SingleWeaponProjectile($roll)) $false 'A without a projectile is insufficient'
$weapon = New-TrialObject ([Kingmaker.Controllers.Projectiles.Projectile])
$attack = New-TrialObject ([Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon])
Set-TrialField $weapon 'Launcher' $actor
Set-TrialField $weapon '<IsFromWeapon>k__BackingField' $true
Set-TrialField $weapon 'm_AttackRoll' $roll
Set-TrialField $roll '<RuleAttackWithWeapon>k__BackingField' $attack
Set-TrialField $attack '<Projectile>k__BackingField' $weapon
$ordinary.HandleProjectileHit($weapon)
Confirm-Result ($ordinary.SingleWeaponProjectile($roll)) $true 'A has exactly its own projectile'
Confirm-Result ($ordinary.SingleWeaponProjectile($later)) $false 'A rejects a different roll'
Test-Poll $ordinary 'active-command' $false 'Active command prevents completion' -active $true
Test-Poll $attempt 'queued-command' $false 'Weapon attack still queued' -queued 1
Test-Poll $attempt 'missing-cast' $false 'Idle spell command without cast stays incomplete'
Set-TrialField $cast 'Initiator' $actor
Set-TrialField $cast 'SpellTarget' $destination
Set-TrialField $cast 'Spell' $two.Spell
$attempt.OnEventDidTrigger($cast)
Test-Poll $attempt 'missing-cast' $false 'Other spell is not the selected cast'
Set-TrialField $cast 'Spell' $one.Spell
Set-TrialField $cast 'Initiator' $target
$attempt.OnEventDidTrigger($cast)
Test-Poll $attempt 'missing-cast' $false 'Other caster cannot satisfy capture'
Set-TrialField $cast 'Initiator' $actor
Set-TrialField $cast 'Context' $context
$attempt.OnEventDidTrigger($cast)
Test-Poll $attempt 'failed-cast' $true 'Failed cast is explicit'
Set-TrialField $cast '<Success>k__BackingField' $true
Test-Poll $attempt 'missing-process' $false 'Missing execution process stays incomplete'
Set-TrialField $process '<Context>k__BackingField' $context
Set-TrialField $cast '<ExecutionProcess>k__BackingField' $process
Set-TrialField $context '<AttackRoll>k__BackingField' $roll
$ray1 = New-TrialObject ([Kingmaker.Controllers.Projectiles.Projectile])
$ray2 = New-TrialObject ([Kingmaker.Controllers.Projectiles.Projectile])
foreach ($ray in $ray1,$ray2) {
    Set-TrialField $ray 'Launcher' $actor
    Set-TrialField $ray 'm_AttackRoll' $roll
}
$empty = [Kingmaker.Controllers.Projectiles.Projectile[]]@()
$count = $attempt.Observe([Kingmaker.Controllers.Projectiles.Projectile[]]@($ray1),$empty)
Test-Poll $attempt 'projectiles' $false 'First ray in flight' -flying $count
$attempt.HandleProjectileHit($ray1)
$pending = $true
foreach ($i in 1..20) {
    if ($attempt.Poll($false,0,$attempt.Observe($empty,$empty),$roll) -or
        $attempt.Status -cne 'spell-process') { $pending = $false }
}
Confirm-Result $pending $true 'Twenty empty polls between rays cannot close the attempt'
$count = $attempt.Observe($empty,[Kingmaker.Controllers.Projectiles.Projectile[]]@($ray2))
Set-TrialField $process '<IsEnded>k__BackingField' $true
Test-Poll $attempt 'projectiles' $false 'New projectile outside public list prevents completion' -flying $count
$attempt.HandleProjectileHit($ray2)
$ordinary.HandleProjectileHit($ray1)
Confirm-Result ($ordinary.SingleWeaponProjectile($roll)) $false 'A rejects extra projectiles'
$record = [Newtonsoft.Json.Linq.JObject]::new()
$laterAttack = New-TrialObject ([Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon])
Set-TrialField $later '<RuleAttackWithWeapon>k__BackingField' $laterAttack
$testCommands = [Collections.Generic.List[Kingmaker.UnitLogic.Commands.UnitAttack]]::new()
$testId = [Func[object,long]]{
    param($key)
    if ([object]::ReferenceEquals($key,$ray1)) { return 101L }
    if ([object]::ReferenceEquals($key,$ray2)) { return 102L }
    if ([object]::ReferenceEquals($key,$roll)) { return 103L }
    if ([object]::ReferenceEquals($key,$attack)) { return 104L }
    if ([object]::ReferenceEquals($key,$laterAttack)) { return 105L }
    if ([object]::ReferenceEquals($key,$cmd)) { return 106L }
    if ($key -is [Kingmaker.UnitLogic.Commands.UnitAttack]) {
        if (!$testCommands.Contains($key)) { $testCommands.Add($key) }
        return 107L + $testCommands.IndexOf($key)
    }
    return 0L
}
$attemptType.GetMethod('Report',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($attempt,@($record,$testId))
$rays = ($record.ToString() | ConvertFrom-Json).projectiles
Confirm-Result ($rays.Count -eq 2 -and $rays[0].projectile -eq 101 -and $rays[1].projectile -eq 102 -and
    $rays[0].roll -eq 103 -and $rays[1].roll -eq 103) $true 'Two distinct ray records with one roll and no duplicate impacts'
Test-Poll $attempt 'queued-command' $false 'Queued follow-up after process end' -queued 1
Test-Poll $attempt 'active-command' $false 'Active follow-up after process end' -active $true
Test-Poll $attempt 'unbound-cast' $true 'Later attack cannot replace first' -first $later
Set-TrialField $destination 'Unit' $actor
Test-Poll $attempt 'unbound-cast' $true 'Wrong target rejected'
Set-TrialField $destination 'Unit' $target
Set-TrialField $process '<Context>k__BackingField' (New-TrialObject ([Kingmaker.UnitLogic.Abilities.AbilityExecutionContext]))
Test-Poll $attempt 'unbound-cast' $true 'Different process context rejected'
Set-TrialField $process '<Context>k__BackingField' $context

# F7. A successful ability can finish separately from its weapon command.
function New-TrialAttack($rule, $executor=$actor, [int]$planned=1) {
    $child = New-TrialObject ([Kingmaker.UnitLogic.Commands.UnitAttack])
    $hands = [Collections.Generic.List[Kingmaker.UnitLogic.Commands.AttackHandInfo]]::new()
    foreach ($index in 1..$planned) { $hands.Add((New-TrialObject ([Kingmaker.UnitLogic.Commands.AttackHandInfo]))) }
    Set-TrialField $child 'm_AllAttacks' $hands
    Set-TrialField $child '<Executor>k__BackingField' $executor
    Set-TrialField $child '<LastAttackRule>k__BackingField' $rule
    Set-TrialField $child '<IsActed>k__BackingField' $true
    Set-TrialField $child '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
    Set-TrialField $child 'm_AttackIndex' 1
    return $child
}
function Complete-TrialAttack($capture, $child, [string]$result='Success') {
    Set-TrialField $child '<IsFinished>k__BackingField' $true
    Set-TrialField $child '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]$result)
    $capture.HandleUnitCommandDidEnd($child)
}
$interrupted = [Activator]::CreateInstance($attemptType,@($actor,$target,$one.Spell,$cmd))
$interrupted.OnEventDidTrigger($cast)
Set-TrialField $cmd '<IsFinished>k__BackingField' $false
$interrupted.HandleUnitCommandDidAct($cmd)
Set-TrialField $cmd '<IsFinished>k__BackingField' $true
$interrupted.HandleUnitCommandDidEnd($cmd)
$child = New-TrialAttack $attack
$interrupted.HandleUnitCommandDidAct($child)

# Supply a positive event between act and end. Only the callbacks and HP
# observations are real here. No native damage calculation or HP mutation runs.
$descriptor = New-TrialObject ([Kingmaker.UnitLogic.UnitDescriptor])
$stats = New-TrialObject ([Kingmaker.EntitySystem.Stats.CharacterStats])
$hp = New-TrialObject ([Kingmaker.EntitySystem.Stats.ModifiableValueHitPoints])
Set-TrialField $hp '<ModifiedValue>k__BackingField' 100
Set-TrialField $stats 'HitPoints' $hp
Set-TrialField $descriptor 'Stats' $stats
Set-TrialField $target '<Descriptor>k__BackingField' $descriptor
$packet = New-TrialObject ([Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage])
Set-TrialField $packet 'Initiator' $actor
Set-TrialField $packet 'Target' $target
Set-TrialField $packet '<AttackRoll>k__BackingField' $roll
Set-TrialField $packet '<Projectile>k__BackingField' $weapon
$interrupted.OnEventAboutToTrigger($packet)
Set-TrialField $descriptor 'm_Damage' 7
Set-TrialField $packet '<Damage>k__BackingField' 7
$interrupted.OnEventDidTrigger($packet)
Complete-TrialAttack $interrupted $child 'Interrupt'
Test-Poll $interrupted 'weapon-command-failed' $true 'An interrupted weapon stops a successful bound spell'
$record = [Newtonsoft.Json.Linq.JObject]::new()
$attemptType.GetMethod('Report',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($interrupted,@($record,$testId))
$receipt = $record.ToString() | ConvertFrom-Json
$observed = $receipt.weaponCommands[0]
Confirm-Result ($receipt.issuedCommand -eq 106 -and $receipt.commandEvents[1].result -ceq 'Success' -and
    $receipt.weaponCommands.Count -eq 1 -and $observed.command -eq 107 -and $observed.firstAttack -eq 104 -and
    $observed.events[0].result -ceq 'Success' -and $observed.events[1].result -ceq 'Interrupt') $true 'Retain both command results and first weapon rule'
Confirm-Result ($observed.events[0].damageCallbacksCompleted -eq 0 -and $observed.events[1].damageCallbacksCompleted -eq 1 -and
    $receipt.damageEvents[0].damage -eq 7 -and $receipt.damageEvents[0].hpBefore -eq 100 -and
    $receipt.damageEvents[0].hpAfter -eq 93) $true 'Completed positive damage between act and interrupt cannot rescue the command'
Set-TrialField $child '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
Test-Poll $interrupted 'weapon-command-failed' $true 'A later field change cannot erase the interrupted end'

Test-Poll $attempt 'missing-weapon-command' $false 'A bound cast without a weapon command stays incomplete'
$other = New-TrialAttack $attack $target
$attempt.HandleUnitCommandDidAct($other)
Complete-TrialAttack $attempt $other
Test-Poll $attempt 'missing-weapon-command' $false 'A different executor cannot provide the weapon command'
$unrelated = New-TrialAttack $laterAttack
$attempt.HandleUnitCommandDidAct($unrelated)
Complete-TrialAttack $attempt $unrelated 'Interrupt'
Test-Poll $attempt 'missing-weapon-command' $false 'An unrelated rule from the same archer cannot match'
$unknown = New-TrialAttack $null -planned 2
$attempt.HandleUnitCommandDidAct($unknown)
Set-TrialField $roll '<RuleAttackWithWeapon>k__BackingField' $null
Test-Poll $attempt 'missing-weapon-command' $false 'Two null rules cannot establish identity'
Set-TrialField $roll '<RuleAttackWithWeapon>k__BackingField' $attack
Set-TrialField $unknown '<LastAttackRule>k__BackingField' $attack
Set-TrialField $unknown 'm_AttackIndex' 2
$attempt.HandleUnitCommandDidAct($unknown)
Complete-TrialAttack $attempt $unknown
Test-Poll $attempt 'missing-weapon-command' $false 'A later action cannot fill in a missing first rule'
$endOnly = New-TrialAttack $attack
Complete-TrialAttack $attempt $endOnly
Test-Poll $attempt 'missing-weapon-command' $false 'The end callback alone cannot establish a first action'

# Both weapon callbacks can occur between polls. Retain the association
# even after the full attack advances to another rule before its final end.
$pair = [Activator]::CreateInstance($attemptType,@($actor,$target,$one.Spell,$cmd))
$pair.OnEventDidTrigger($cast)
$single = New-TrialAttack $attack
$pair.HandleUnitCommandDidAct($single)
Complete-TrialAttack $pair $single
Test-Poll $pair 'complete' $true 'Immediate successful weapon and bound ability both count'
Set-TrialField $cmd '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Interrupt)
Test-Poll $pair 'command-failed' $true 'Weapon success cannot excuse an interrupted ability'
Set-TrialField $cmd '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
$full = New-TrialAttack $attack -planned 2
Set-TrialField $full '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::None)
$attempt.HandleUnitCommandDidAct($full)
Test-Poll $attempt 'weapon-command' $false 'The matched weapon still has attacks pending'
Set-TrialField $full '<LastAttackRule>k__BackingField' $laterAttack
Set-TrialField $full 'm_AttackIndex' 2
Set-TrialField $full '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
$attempt.HandleUnitCommandDidAct($full)
Set-TrialField $full '<IsFinished>k__BackingField' $true
Test-Poll $attempt 'missing-weapon-end' $false 'A finished field cannot replace the end observation'
Complete-TrialAttack $attempt $full
Test-Poll $attempt 'complete' $true 'D binds the first action across a later shot and ignores unrelated commands'
Set-TrialField $full '<LastAttackRule>k__BackingField' $null
$record = [Newtonsoft.Json.Linq.JObject]::new()
$attemptType.GetMethod('Report',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($attempt,@($record,$testId))
$matchesByRule = @(($record.ToString() | ConvertFrom-Json).weaponCommands | Where-Object firstAttack -eq 104)
Confirm-Result ($matchesByRule.Count -eq 1 -and $matchesByRule[0].lastAttack -eq 105 -and
    $matchesByRule[0].events.Count -eq 3 -and $matchesByRule[0].events[0].result -ceq 'None' -and
    $matchesByRule[0].events[2].result -ceq 'Success') $true 'D preserves first and last weapon identities separately'
$duplicate = New-TrialAttack $attack
$pair.HandleUnitCommandDidAct($duplicate)
Complete-TrialAttack $pair $duplicate
Test-Poll $pair 'ambiguous-weapon-command' $true 'Two commands claiming the same first rule cannot pass'

$attempt.OnEventDidTrigger($cast)
Test-Poll $attempt 'duplicate-cast' $true 'Multiple matching casts rejected'

# Model a successful action whose result changes before the end callback.
# Invoke handlers directly. The native Interrupt caller must remain unknown here.
$shot = New-TrialObject ([Kingmaker.UnitLogic.Commands.UnitAttack])
$watch = [Activator]::CreateInstance($attemptType,@($actor,$target,$null,$shot))
$hands = [Collections.Generic.List[Kingmaker.UnitLogic.Commands.AttackHandInfo]]::new()
$hands.Add((New-TrialObject ([Kingmaker.UnitLogic.Commands.AttackHandInfo])))
Set-TrialField $shot 'm_AllAttacks' $hands
Set-TrialField $shot 'm_AttackIndex' 1
$animation = New-TrialObject ([Kingmaker.Visual.Animation.Kingmaker.UnitAnimationActionHandle])
Set-TrialField $shot '<Animation>k__BackingField' $animation
Set-TrialField $shot '<IsActed>k__BackingField' $true
Set-TrialField $shot '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Success)
$otherShot = New-TrialObject ([Kingmaker.UnitLogic.Commands.UnitAttack])
$watch.HandleUnitCommandDidAct($otherShot)
$watch.HandleUnitCommandDidAct($shot)
Set-TrialField $animation '<IsFinished>k__BackingField' $true
Set-TrialField $shot '<IsFinished>k__BackingField' $true
Set-TrialField $shot '<Result>k__BackingField' ([Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType]::Interrupt)
$watch.HandleUnitCommandDidEnd($shot)
$watch.HandleUnitCommandDidEnd($otherShot)
Confirm-Result ($watch.Poll($false,0,0,$roll) -and $watch.Status -ceq 'command-failed') $true 'An observed action cannot excuse Interrupt'
$record = [Newtonsoft.Json.Linq.JObject]::new()
$attemptType.GetMethod('Report',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($watch,@($record,$testId))
$samples = ($record.ToString() | ConvertFrom-Json).commandEvents
Confirm-Result ($samples.Count -eq 2 -and $samples[0].phase -ceq 'act' -and $samples[1].phase -ceq 'end') $true 'Only the issued command is traced'
Confirm-Result ($samples[0].result -ceq 'Success' -and $samples[0].acted -and !$samples[0].finished -and
    $samples[0].animationFinished -eq $false) $true 'Action snapshot preserves the unfinished animation and original result'
Confirm-Result ($samples[0].attackIndex -eq 1 -and $samples[0].attacks -eq 1) $true 'Snapshot retains the exhausted attack plan'
Confirm-Result ($samples[1].result -ceq 'Interrupt' -and $samples[1].finished -and $samples[1].animationFinished -and
    $samples[1].damageCallbacksCompleted -eq 0) $true 'End snapshot preserves interruption separately'
Confirm-Result ($samples[1].PSObject.Properties.Name -contains 'interruptCaller' -and $null -eq $samples[1].interruptCaller -and
    $samples[1].PSObject.Properties.Name -notcontains 'observationError') $true 'No invented caller outside native dispatch'
Write-Output "$script:passed offline checks passed. No save access or native trials."
