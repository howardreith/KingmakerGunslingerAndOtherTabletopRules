param([Parameter(Mandatory)][string]$ProductDll)
$ErrorActionPreference='Stop'
$f=[Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly'
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path $ProductDll).Path)
$definitions=$a.GetType('KingmakerGunslinger.Firearms.FirearmDefinitions',$true)
$profiles=$a.GetType('KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog',$true)
$evaluate=$a.GetType('KingmakerGunslinger.Reloading.ReloadActionEconomy',$true).GetMethods($f) | Where-Object {$_.Name -eq 'Evaluate' -and $_.GetParameters().Count -eq 4}
$cases=0
foreach ($kind in 'Pistol','Musket','Blunderbuss') {
    $item=$definitions.GetMethod(('CreateEarly'+$kind),$f).Invoke($null,$null)
    foreach ($supply in 'LooseBasic','PaperCartridge','FlareCartridge','DragonsBreathCartridge') {
        $profile=$profiles.GetField($supply,$f).GetValue($null)
        $legal=$profile.GetType().GetMethod('IsCompatible',$f).Invoke($profile,@($item))
        if ($legal -ne ($supply -ne 'DragonsBreathCartridge' -or $kind -eq 'Blunderbuss')) {throw "$kind $supply availability"}
        $step=$profile.GetType().GetProperty('ReloadStepReduction',$f).GetValue($profile)
        foreach ($fast in $false,$true) {
            foreach ($rapid in $false,$true) {
                $cases++
                if (!$legal) { "PASS $kind $supply fast=$fast matching=$rapid incompatible"; continue }
                $actual=$evaluate.Invoke($null,@($item,$fast,$rapid,$step))
                $column=2*[int]($supply -ne 'LooseBasic')+[int]$rapid
                $expected=if ($kind -eq 'Pistol' -or $fast) { @('Standard','Move','Move','Free')[$column] } else { @('FullRound','Standard','Standard','Move')[$column] }
                if ($actual.ToString() -ne $expected) {throw "$kind $supply fast=$fast matching=$rapid $actual != $expected"}
                "PASS $kind $supply fast=$fast matching=$rapid $actual"
            }
        }
    }
}
$test=$a.GetType('KingmakerGunslinger.GunChemist.InfuseFullAttackPolicy',$true).GetMethod('ShouldBuy',$f)
$fire=$a.GetType('KingmakerGunslinger.GunChemist.OrdnanceDischargePolicy',$true).GetMethod('Decide',$f)
$modes=[Enum]::GetValues($test.GetParameters()[0].ParameterType)
$contexts=[Enum]::GetValues($test.GetParameters()[1].ParameterType)
$decisions=0
foreach ($mode in $modes) {
    foreach ($context in $contexts) {
        foreach ($i in 0..31) {
            $decisions++
            $fast=[bool]($i -band 1)
            $sequence=[bool]($i -band 2)
            $spent=[bool]($i -band 4)
            $repeat=[bool]($i -band 8)
            $purchased=[bool]($i -band 16)
            $actual=$test.Invoke($null,@($mode,$context,$fast,$sequence,$purchased))
            $chosen=($mode.ToString() -eq 'NextReload' -and !$purchased) -or
                ($mode.ToString() -eq 'FullAttack' -and $fast)
            $expected=switch ($context.ToString()) {
                'Background' {$false}
                'Cancelled' {$false}
                'Manual' {$chosen}
                'AutoUse' {$chosen}
                'Opening' {$chosen}
                'Inline' {$sequence -and $chosen}
                default {throw "unexpected occasion $context"}
            }
            $chain=$fast -and $sequence -and $repeat
            $shot=$fire.Invoke($null,@([bool]$actual,$false,$spent,$chain))
            $want=if (!$expected) {'Ordinary'} elseif ($spent -and !$chain) {'WithheldRoundAllowance'} else {'LiveDischarge'}
            if ($shot.ToString() -ne $want) {throw "$mode $context inputs=$i shot expected $want, received $shot"}
            if ($actual -ne $expected) {throw "$mode $context inputs=$i expected $expected, received $actual"}
        }
    }
}
if ($decisions -ne 576 -or $cases -ne 48) {throw 'Incomplete matrix'}
"PASS $cases supply combinations and $decisions preference decisions. Product SHA256 $((Get-FileHash $ProductDll).Hash)"
