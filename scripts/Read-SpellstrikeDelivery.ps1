# Read the selected shot from one complete, isolated encounter capture.
# This returns attributed observations. It never grants trial acceptance.
[CmdletBinding(DefaultParameterSetName='File')]
param(
    [Parameter(Mandatory,ParameterSetName='File')][string]$Path,
    [Parameter(Mandatory,ParameterSetName='Memory')][string[]]$Lines,
    [Parameter(Mandatory)][long]$AttackId,
    [Parameter(Mandatory)][guid]$ExpectedMvid
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($PSCmdlet.ParameterSetName -eq 'File') { $Lines = Get-Content -LiteralPath $Path -Encoding UTF8 }
if ($AttackId -le 0) { throw 'An actual weapon attack ID is required.' }

$events = @(
    $number = 0
    $capture = $null
    foreach ($line in $Lines) {
        $number++
        if ($line.Contains('[spellstrike.observer-failed')) { throw 'Observer failure in this capture.' }
        if ($line -cnotmatch '\[combat\]\[spellstrike\.delivery\] (.+)$') { continue }
        $row = @{line=$number}
        foreach ($pair in $Matches[1].Split(';')) {
            $key, $value = $pair.Split('=', 2)
            if (!$key -or !$value) { throw "Malformed field on line $number." }
            $row.Add($key, $value)
        }
        if (!$capture) { $capture = $row.capture }
        if ($capture -cnotmatch '^[0-9a-f]{32}$' -or $capture -cne $row.capture -or
            $ExpectedMvid -ne [guid]$row.mvid) { throw 'Capture or DLL identity mismatch.' }
        if ($row.attack -ceq "$AttackId") {
            foreach ($key in 'phase','event','actor','target','item','weaponGuid','roll','result','hp','temp') {
                if (!$row.ContainsKey($key)) { throw "Missing $key on line $number." }
            }
            if ($row.event -cnotmatch '^[1-9]\d*$' -or $row.hp -cnotmatch '^-?\d+$' -or
                $row.temp -cnotmatch '^\d+$') { throw "Invalid event or vital signs on line $number." }
            $row
        }
    }
)

function Get-Phase([string]$phase) {
    $found = @($events | Where-Object { $_.phase -ceq $phase })
    if ($found.Count -ne 1) { throw "Expected one $phase for attack $AttackId, found $($found.Count)." }
    return $found[0]
}

function Read-DeliveryPair($before, $after) {
    foreach ($key in 'final','withoutReduction','beforeDifficulty','ignoreReduction') {
        if (!$after.ContainsKey($key)) { throw "Missing $key on damage event." }
    }
    foreach ($key in 'event','packetProjectile','packetResolve','bundleItem','matchesTrigger','sourceGuid') {
        if ($before.$key -cne $after.$key) { throw "Damage $key changed between callbacks." }
    }
    if ($before.line -ge $after.line -or $after.packetProjectile -cnotmatch '^[1-9]\d*$' -or
        $after.fake -cne 'False' -or $after.calculated -cne 'True') { throw 'Incomplete or simulated damage.' }
    $loss = [int]$before.hp - [int]$after.hp + [int]$before.temp - [int]$after.temp
    if ($loss -ne [int]$after.final) { throw 'Damage and observed HP changes disagree.' }
    $parts = @($after.Keys | Where-Object { $_ -cmatch '^part[0-9]+$' } | Sort-Object | ForEach-Object { $after[$_] })
    if (!$parts.Count) { throw 'Calculated components missing.' }
    [pscustomobject]@{
        Event=$after.event; Projectile=$after.packetProjectile; Ability=$after.sourceGuid
        Parts=$parts; IgnoreReduction=$after.ignoreReduction; Raw=[int]$after.withoutReduction
        BeforeDifficulty=[int]$after.beforeDifficulty; Final=[int]$after.final
        HPBefore=[int]$before.hp; HPAfter=[int]$after.hp
        TempBefore=[int]$before.temp; TempAfter=[int]$after.temp
    }
}

$start = Get-Phase 'weapon.before'
$roll = Get-Phase 'roll.after'
$launch = Get-Phase 'weapon.after'
$impact = Get-Phase 'weapon.impact'
if (!($start.line -lt $roll.line -and $roll.line -lt $launch.line -and $launch.line -lt $impact.line) -or
    $start.event -cne $launch.attack -or $launch.event -cne $launch.attack -or $roll.event -cne $launch.roll -or
    $launch.queuedResolve -cnotmatch '^[1-9]\d*$' -or $launch.weaponProjectile -cnotmatch '^[1-9]\d*$' -or
    $launch.queuedDamage -cnotmatch '^\d+$' -or $start.pendingGuid -cnotmatch '^(-|[0-9a-f]{32})$' -or
    $impact.event -cne $launch.queuedResolve -or $impact.impactRoll -cne $launch.roll -or
    $impact.fromWeapon -cne 'True') { throw 'Unbound launch or impact.' }
foreach ($row in $events) {
    foreach ($key in 'actor','target','item','weaponGuid') {
        if ($row.$key -eq '0' -or $row.$key -cne $launch.$key) { throw "Unbound $key." }
    }
    if ($row.phase -ceq 'weapon.before') { continue }
    if ($row.roll -cne $launch.roll -or $row.result -cne $launch.result -or
        $row.hit -cne $launch.hit) { throw 'Roll identity or result changed.' }
    if ($row.phase -ceq 'roll.after') { continue }
    if ($row.projectileResult -cne $launch.result) { throw 'Projectile result disagrees with roll.' }
    if ($row.weaponProjectile -cne $launch.weaponProjectile -or $row.queuedResolve -cne $launch.queuedResolve -or
        $row.queuedDamage -cne $launch.queuedDamage) { throw 'Weapon projectile or queued event changed.' }
}

$miss = $launch.hit -ceq 'False'
$deflected = $impact.deflected -ceq 'True'
# Only these three results redirect to the projectile's own point on the
# first tick. All rule events above must still identify the original unit.
$redirect = $launch.result -cin 'Miss','DodgeAC','Concealment'
if ($redirect) {
    if (!$miss -or $impact.sameTarget -cne 'False' -or $impact.ownMissPoint -cne 'True') {
        throw 'Missing or unrelated miss point.'
    }
} elseif ($impact.sameTarget -cne 'True' -or $impact.ownMissPoint -cne 'False') {
    throw 'Impact does not target the original unit.'
}
if ($impact.deflected -cnotin 'True','False' -or $impact.resolveDamage -cne $launch.queuedDamage -or
    $launch.hit -cnotin 'True','False' -or $miss -ne ($launch.queuedDamage -eq '0') -or
    $miss -eq ($launch.result -cin 'Hit','CriticalHit') -or
    ($deflected -and ($miss -or $impact.cooldown -ceq 'True'))) { throw 'Contradictory hit or deflection evidence.' }

$damage = @($events | Where-Object { $_.phase -clike 'damage.*' })
if ($miss -and $damage.Count) { throw 'Miss produced a damage callback.' }
$resolves = @($events | Where-Object { $_.phase -clike 'resolve.*' })
if ($deflected) {
    if ($resolves.Count) { throw 'Deflected weapon also resolved.' }
} else {
    $open = Get-Phase 'resolve.before'
    $close = Get-Phase 'resolve.after'
    if ($open.event -cne $launch.queuedResolve -or $close.event -cne $open.event -or
        $open.resolveDamage -cne $launch.queuedDamage -or $close.resolveDamage -cne $open.resolveDamage -or
        $open.line -le $impact.line -or $open.line -ge $close.line) { throw 'Resolve mismatch.' }
}
$weapon = $null
$spells = @()
foreach ($group in @($damage | Group-Object { $_.event })) {
    if ($group.Count -ne 2 -or $group.Group[0].phase -cne 'damage.before' -or
        $group.Group[1].phase -cne 'damage.after') { throw 'Missing or duplicated damage callback.' }
    $before, $after = $group.Group
    $pair = Read-DeliveryPair $before $after
    if ($pair.Event -ceq $launch.queuedDamage) {
        if ($deflected -or $pair.Projectile -cne $launch.weaponProjectile -or
            $after.packetResolve -cne $launch.queuedResolve -or $after.matchesTrigger -cne 'True' -or
            $after.bundleItem -cne $launch.item -or $before.line -le $open.line -or $after.line -ge $close.line) {
            throw 'Weapon damage does not belong to this impact and resolve.'
        }
        $weapon = $pair
    } else {
        if ($before.line -le $launch.line -or $start.pendingGuid -eq '-' -or
            $pair.Ability -cne $start.pendingGuid -or $pair.Projectile -in @($spells | ForEach-Object { $_.Projectile }) -or
            $pair.Projectile -ceq $launch.weaponProjectile -or $after.packetResolve -cne '0' -or
            $after.matchesTrigger -cne '-') { throw 'Unexpected damage event on shared roll.' }
        $spells += $pair
    }
}
if (!$miss -and $start.pendingGuid -ne '-' -and !$spells.Count) { throw 'Pending spell lacks separate damage evidence.' }
if ($miss) { $outcome = 'Miss' }
elseif ($deflected) { $outcome = 'Deflected' }
elseif (!$weapon) { throw 'Queued weapon damage did not reach both callbacks.' }
elseif ($weapon.Final -gt 0) { $outcome = 'Applied' }
elseif ($weapon.IgnoreReduction -ceq 'False' -and $weapon.Raw -gt 0 -and $weapon.BeforeDifficulty -eq 0 -and
    $weapon.Parts.Count -eq 1 -and $weapon.Parts[0] -cmatch '^Physical,raw:([1-9]\d*),reduction:(\d+),immune:False,half:False,afterReduction:0$' -and
    [int]$Matches[1] -eq $weapon.Raw -and [int]$Matches[2] -ge $weapon.Raw) { $outcome = 'AbsorbedByDR' }
else { $outcome = 'ResolvedZero' }

[pscustomobject]@{
    Capture=$capture; Mvid=$ExpectedMvid; Attack=$AttackId; WeaponGuid=$launch.weaponGuid
    Strike=$start.strike; Combat=$start.combat; First=$launch.first; Full=$launch.full
    Index=$launch.index; Planned=$launch.planned; PendingGuid=$start.pendingGuid
    Roll=$launch.roll; WeaponProjectile=$launch.weaponProjectile; QueuedDamage=$launch.queuedDamage
    OwnMissPoint=($impact.ownMissPoint -ceq 'True')
    Discharge=$launch.discharge; Result=$launch.result; DeflectFeature=$impact.deflectFeature
    Deflected=$deflected; Cooldown=$impact.cooldown; Outcome=$outcome
    WeaponApplications=[int]($null -ne $weapon); Weapon=$weapon; Spells=$spells
}
