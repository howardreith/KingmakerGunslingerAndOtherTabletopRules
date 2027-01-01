[CmdletBinding()]
# -ListChecks prints every executed check with its result (a receipt of what ran), after the summary.
param([switch]$ListChecks)
# Offline checks of the loader-compatibility session guards and of the supported
# session contract: one new, exclusively owned session followed by its normal
# verified completion, and retention of the session on every failure. Temporary
# fixture directories, lock and journal files, a .reg text standing for the
# game-settings key, substituted owner-file manifests and a substituted process
# query only; no game, loader, registry or owner file is touched.
. (Join-Path $PSScriptRoot 'LoaderCompat.Common.ps1')
. (Join-Path $PSScriptRoot 'SuggestionProfile.Intake.ps1')
. (Join-Path $PSScriptRoot 'BlackTentaclesProfile.Intake.ps1')
. (Join-Path $PSScriptRoot 'StolenLandsFixes.Intake.ps1')

$failures = [Collections.Generic.List[string]]::new()
$ran = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$checks = 0
$results = [ordered]@{}
function Assert-That([bool]$Condition, [string]$Name) { $script:checks++; [void]$script:ran.Add($Name); $script:results[$Name] = $(if ($script:results.Contains($Name)) { $script:results[$Name] -and $Condition } else { $Condition }); if (-not $Condition) { $failures.Add($Name) } }
function Get-Refusal([scriptblock]$Action) { try { & $Action; return $null } catch { return $_.Exception.Message } }

$fixture = Join-Path ([IO.Path]::GetTempPath()) ('KmgLcSafety-' + [Guid]::NewGuid().ToString('N'))
$savedRoot = $script:LcCopiesRoot
try {
    $owner = Join-Path $fixture 'owner'
    $copies = Join-Path $fixture 'game-copies'
    foreach ($dir in @($owner, (Join-Path $copies 'good'), (Join-Path $copies 'noexe'), (Join-Path $fixture 'elsewhere'))) {
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
    }
    foreach ($exe in @((Join-Path $owner 'Kingmaker.exe'), (Join-Path $copies 'good\Kingmaker.exe'), (Join-Path $fixture 'elsewhere\Kingmaker.exe'))) { 'x' | Set-Content $exe }
    $script:LcCopiesRoot = $copies

    foreach ($leaf in @('mounted','mounted-real','mounted-controls','mounted-edges','custom-spells',
            'mounted-delay','mounted-ordinary','mounted-persistence','mounted-held','mounted-guard')) {
        $bt = Read-LcJSONDocument (Join-Path $PSScriptRoot "sessions\black-tentacles-$leaf.json")
        $mode = Select-LcTentacleRoute $bt 'umm-0.31.1' 'bt-fix-14' $false
        $refusal = Get-Refusal { Assert-LcTentacleProducer 'producer' $mode $bt.value.name }
        $focused = $leaf -cin @('mounted-delay','mounted-ordinary','mounted-persistence','mounted-held','mounted-guard')
        Assert-That (($focused -and -not $refusal) -or (-not $focused -and $refusal -like '*pinned mounted*')) "tentacle-$leaf-producer"
        Assert-That ((Get-Refusal { Assert-LcTentacleProducer 'producer' '' $bt.value.name }) -like '*pinned mounted*') "tentacle-$leaf-profile-required"
        $pins = @(Get-LcTentaclePins $mode)
        Assert-That (($pins.id -join '|') -ceq ($bt.value.ownerMods -join '|')) "tentacle-$leaf-exact-route"
        Assert-That ((Get-Refusal { Select-LcTentacleRoute $bt 'owner-0.33.0' 'bt-fix-14' $false }) -like '*pinned recipe*') "tentacle-$leaf-loader-refused"
        Assert-That ((Get-Refusal { Select-LcTentacleRoute $bt 'umm-0.31.1' '' $false }) -like '*pinned recipe*') "tentacle-$leaf-purpose-required"
        Assert-That ((Get-Refusal { Select-LcTentacleRoute $bt 'umm-0.31.1' 'bt-fix-14' $true }) -like '*pinned recipe*') "tentacle-$leaf-mixed-refused"
        $bt.recipeSha256 = 'changed'
        Assert-That ((Get-Refusal { Select-LcTentacleRoute $bt 'umm-0.31.1' 'bt-fix-14' $false }) -like '*pinned recipe*') "tentacle-$leaf-edit-refused"
        $bt.value.PSObject.Properties.Remove('tentacleProfile')
        Assert-That ((Get-Refusal { Select-LcTentacleRoute $bt 'umm-0.31.1' 'bt-fix-14' $false }) -like '*pinned recipe*') "tentacle-$leaf-missing-refused"
    }
    $paired = Read-LcJSONDocument (Join-Path $PSScriptRoot 'sessions\black-tentacles-mounted.json')
    $expanded = Read-LcJSONDocument (Join-Path $PSScriptRoot 'sessions\black-tentacles-custom-spells.json')
    Assert-That ((Get-Refusal { Select-LcTentacleRoute $paired 'umm-0.31.1' 'bt-fix-17' $false '0.2.24' }) -like '*validated Mounted*') 'tentacle-unknown-release'
    Assert-That ((Get-Refusal { Select-LcTentacleRoute $paired 'umm-0.31.1' 'bt-fix-17' $false '0.3.5' }) -like '*validated Mounted*') 'tentacle-unpinned-0.3.5'
    Assert-That ((Get-Refusal { Select-LcTentacleRoute $expanded 'umm-0.31.1' 'bt-fix-17' $false '0.2.23' }) -like '*validated Mounted*') 'tentacle-wrong-stack'
    foreach ($version in @('0.2.22','0.2.23','0.2.30','0.3.0','0.3.1','0.3.2','0.3.6')) {
        $route = Select-LcTentacleRoute $paired 'umm-0.31.1' 'bt-fix-17' $false $version
        $pin = Get-LcTentaclePins $route
        Assert-That ($pin.version -ceq $version) "tentacle-selected-$version"
        $btIntake = @{mode=$route;providers=@($pin);harness=@{dllSha256='harness'}}
        $horse = @{id=$pin.id;version=$pin.version;active=$true;loaded=$true;errorOnLoading=$false
            assembly=@{location=(Join-Path $fixture "$($pin.id)\$($pin.assemblyFile).42.cache");sha256=$pin.expectedSha256;mvid=$pin.mvid}}
        $btIdentity = [pscustomobject]@{modEntries=@(
            @{id='KingmakerGunslinger';active=$true;loaded=$true;errorOnLoading=$false},
            @{id='KmgLoaderCompatHarness';active=$true;loaded=$true;errorOnLoading=$false;assembly=@{sha256='harness'}},
            ([pscustomobject]$horse))}
        $btIdentity.modEntries[2].assembly = [pscustomobject]$horse.assembly
        Assert-That ((Read-LcTentacleLoadedProviders $btIdentity $btIntake $fixture).id -ceq $pin.id) "tentacle-exact-loaded-$version"
        $other = if ($version -ceq '0.2.22') { Get-LcTentaclePins 'paired-023' } else { Get-LcTentaclePins 'paired' }
        $btIdentity.modEntries[2].version = $other.version
        Assert-That ((Get-Refusal { Read-LcTentacleLoadedProviders $btIdentity $btIntake $fixture }) -like '*location or bytes*') "tentacle-wrong-version-$version"
        $btIdentity.modEntries[2].version = $pin.version
        $btIdentity.modEntries[2].assembly.mvid = $other.mvid
        Assert-That ((Get-Refusal { Read-LcTentacleLoadedProviders $btIdentity $btIntake $fixture }) -like '*module identity*') "tentacle-mvid-refused-$version"
        $btIdentity.modEntries[2].assembly.mvid = $pin.mvid
        $btIdentity.modEntries[2].assembly.sha256 = $other.expectedSha256
        Assert-That ((Get-Refusal { Read-LcTentacleLoadedProviders $btIdentity $btIntake $fixture }) -like '*location or bytes*') "tentacle-dll-refused-$version"
        $btIdentity.modEntries += $btIdentity.modEntries[2]
        Assert-That ((Get-Refusal { Read-LcTentacleLoadedProviders $btIdentity $btIntake $fixture }) -like '*mod count*') "tentacle-extra-refused-$version"
    }

    Assert-That ((Assert-LcGameCopy (Join-Path $copies 'good') $owner) -eq (Join-Path $copies 'good')) 'copy-under-root-accepted'
    Assert-That ((Get-Refusal { Assert-LcGameCopy $owner $owner }) -like "*owner's installation*") 'owner-install-refused'
    Assert-That ((Get-Refusal { Assert-LcGameCopy (Join-Path $owner 'Mods') $owner }) -like "*owner's installation*") 'path-inside-owner-install-refused'
    Assert-That ((Get-Refusal { Assert-LcGameCopy (Join-Path $fixture 'elsewhere') $owner }) -like '*must live under*') 'copy-outside-root-refused'
    Assert-That ((Get-Refusal { Assert-LcGameCopy (Join-Path $copies 'good\..\..\elsewhere') $owner }) -like '*must live under*') 'traversal-outside-root-refused'
    Assert-That ((Get-Refusal { Assert-LcGameCopy (Join-Path $copies 'noexe') $owner }) -like '*lacks Kingmaker.exe*') 'copy-without-game-refused'

    # --- Steam Cloud evidence: one account, its stored setting and the latest launch/exit log entry must agree
    $exitDisabled = '[2026-12-09 02:18:04] [AppID 640820] Starting sync (AC Exit,Sync Disabled,)'
    $exitFailed = "[2026-12-09 02:18:04] [AppID 640820] Failed sync for 'AC Exit,Sync Disabled,' [login=false][offlineMode=true]"
    $restart = @('[2026-12-09 07:46:07] [AppID 640820] Starting sync (init,)', '[2026-12-09 07:46:07] [AppID 640820] AutoCloud checking local state for user 158288963',
        '[2026-12-09 07:46:07] [U:1:158288963] [AppID 640820] Init cache request complete', '[2026-12-09 07:46:07] [AppID 640820] Starting sync (init,eval,)',
        '[2026-12-09 07:46:07] [AppID 640820] AutoCloud checking local state for user 158288963', '[2026-12-09 07:46:07] [U:1:158288963] [AppID 640820] Init cache request complete',
        "[2026-12-09 07:46:07] [AppID 640820] Failed sync for 'init,eval,' [login=false][offlineMode=true]", '[2026-12-09 07:46:07] [AppID 640820] YldWriteCacheDirectoryToFile - saved to remotecache.vdf')
    $afterRestart = Resolve-LcSteamCloudState @('158288963') '0' (@($exitDisabled, $exitFailed) + $restart)
    Assert-That ($afterRestart.proven -and $afterRestart.laterEntries -eq 9 -and $afterRestart.lastLaunchOrExitEntry -ceq $exitDisabled) 'steam-cloud-disabled-entry-outside-last-six-still-proven'
    $enabledLater = Resolve-LcSteamCloudState @('158288963') '0' @($exitDisabled, '[2026-12-10 09:00:00] [AppID 640820] Starting sync (AC Launch,)', '[2026-12-10 09:00:01] [AppID 640820] AutoCloud done. Watching 3 files')
    Assert-That (-not $enabledLater.proven -and $enabledLater.reason -like '*most recent launch or exit sync entry does not say Sync Disabled*') 'steam-cloud-older-disabled-entry-does-not-outvote-later-one'
    $transfer = Resolve-LcSteamCloudState @('158288963') '0' @($exitDisabled, '[2026-12-10 09:00:00] [AppID 640820] Sync conflict detected for save.zks')
    Assert-That (-not $transfer.proven -and $transfer.reason -like '*transfer or a conflict*' -and $transfer.contraryEntry -like '*Sync conflict*') 'steam-cloud-later-conflict-refused'
    Assert-That (-not (Resolve-LcSteamCloudState @('158288963') '1' @($exitDisabled)).proven -and (Resolve-LcSteamCloudState @('158288963') '1' @($exitDisabled)).reason -like '*not "0"*') 'steam-cloud-stored-setting-enabled-refused'
    Assert-That ((Resolve-LcSteamCloudState @('158288963') $null @($exitDisabled)).reason -like '*not recorded*') 'steam-cloud-stored-setting-missing-refused'
    Assert-That ((Resolve-LcSteamCloudState @() '0' @($exitDisabled)).reason -like '*account is not identified (0 candidates)*' -and
        (Resolve-LcSteamCloudState @('1', '2') '0' @($exitDisabled)).reason -like '*account is not identified (2 candidates)*') 'steam-cloud-unknown-or-ambiguous-account-refused'
    Assert-That ((Resolve-LcSteamCloudState @('158288963') '0' $restart).reason -like '*no launch or exit sync entry*' -and
        (Resolve-LcSteamCloudState @('158288963') '0' @()).reason -like '*no launch or exit sync entry*') 'steam-cloud-no-log-evidence-refused'
    $vdf = ConvertFrom-LcVdf "`"Root`"`n{`n`t`"Apps`"`n`t{`n`t`t`"640820`"`n`t`t{`n`t`t`t`"CloudEnabled`"`t`t`"0`"`n`t`t`t`"Note`"`t`"a \`"quoted\`" } brace`"`n`t`t}`n`t}`n}`n"
    Assert-That ((Get-LcVdfValue $vdf @('root', 'apps', '640820', 'cloudenabled')) -ceq '0' -and $null -eq (Get-LcVdfValue $vdf @('root', 'apps', '7', 'cloudenabled')) -and
        (Get-Refusal { ConvertFrom-LcVdf "`"Root`"`n{`n`"a`" `"b`"`n" }) -like 'Malformed Steam configuration text*') 'steam-config-text-parsed-and-malformed-refused'
    $steamFixture = Join-Path $fixture 'steam'
    $shared = Join-Path $steamFixture 'userdata\158288963\7\remote'
    New-Item -ItemType Directory -Force -Path (Join-Path $steamFixture 'config'), (Join-Path $steamFixture 'logs'), $shared | Out-Null
    $writeShared = { param($value) [IO.File]::WriteAllText((Join-Path $shared 'sharedconfig.vdf'), "`"UserRoamingConfigStore`"`n{`n`"Software`"`n{`n`"Valve`"`n{`n`"Steam`"`n{`n`"apps`"`n{`n`"640820`"`n{`n`"cloudenabled`"`t`"$value`"`n}`n`"7`"`n{`n`"cloudenabled`"`t`"1`"`n}`n}`n}`n}`n}`n}`n") }
    & $writeShared '0'
    [IO.File]::WriteAllText((Join-Path $steamFixture 'config\loginusers.vdf'), "`"users`"`n{`n`"76561198118554691`"`n{`n`"AccountName`"`t`"fixture`"`n`"WantsOfflineMode`"`t`"1`"`n}`n}`n")
    [IO.File]::WriteAllLines((Join-Path $steamFixture 'logs\cloud_log.previous.txt'), @($exitDisabled, $exitFailed, '[2026-12-08 01:00:00] [AppID 7] Starting sync (AC Launch,)'))
    [IO.File]::WriteAllLines((Join-Path $steamFixture 'logs\cloud_log.txt'), $restart)
    $offline = Get-LcSteamCloudEvidence $steamFixture 0
    Assert-That ($offline.proven -and $offline.account -ceq '158288963' -and $offline.accountSource -ceq 'config\loginusers.vdf' -and $offline.storedSetting -ceq '0' -and
        $offline.lastLaunchOrExitEntry -ceq $exitDisabled -and @($offline.logsRead).Count -eq 2 -and $offline.appLogEntries -eq 10) 'steam-cloud-evidence-read-offline-account-previous-log'
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 158288963).proven -and (Get-LcSteamCloudEvidence $steamFixture 158288963).accountSource -like 'registry*') 'steam-cloud-evidence-read-active-account'
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 42).reason -like '*not recorded*') 'steam-cloud-evidence-other-active-account-refused'
    & $writeShared '1'
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 0).reason -like '*not "0"*') 'steam-cloud-evidence-setting-enabled-refused'
    # The account-wide switch counts only when it reads "0" and the app has no setting of its own.
    $writeAccount = { param($account, $apps) [IO.File]::WriteAllText((Join-Path $shared 'sharedconfig.vdf'), "`"UserRoamingConfigStore`"`n{`n`"Software`"`n{`n`"Valve`"`n{`n`"Steam`"`n{`n`"CloudEnabled`"`t`"$account`"`n$apps}`n}`n}`n}`n") }
    & $writeAccount '0' ''
    $accountWide = Get-LcSteamCloudEvidence $steamFixture 0
    Assert-That ($accountWide.proven -and $accountWide.storedSetting -ceq '0' -and $accountWide.storedSettingScope -ceq 'account') 'steam-cloud-account-wide-off-accepted'
    & $writeAccount '1' ''
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 0).reason -like '*not recorded*') 'steam-cloud-account-wide-on-refused'
    & $writeAccount '0' "`"apps`"`n{`n`"640820`"`n{`n`"cloudenabled`"`t`"1`"`n}`n}`n"
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 0).reason -like '*not "0"*') 'steam-cloud-account-wide-off-but-app-on-refused'
    & $writeShared '0'
    [IO.File]::WriteAllText((Join-Path $steamFixture 'config\loginusers.vdf'), "`"users`"`n{`n`"76561198118554691`"`n{`n}`n`"76561198118554692`"`n{`n}`n}`n")
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 0).reason -like '*account is not identified (2 candidates)*') 'steam-cloud-evidence-two-accounts-refused'
    [IO.File]::WriteAllText((Join-Path $steamFixture 'config\loginusers.vdf'), "`"users`"`n{`n`"76561198118554691`"`n{`n`"MostRecent`"`t`"1`"`n}`n`"76561198118554692`"`n{`n`"MostRecent`"`t`"0`"`n}`n}`n")
    Assert-That ((Get-LcSteamCloudEvidence $steamFixture 0).proven) 'steam-cloud-evidence-most-recent-account-identified'

    $paths = Get-LcCopyPaths (Join-Path $copies 'good')
    New-Item -ItemType Directory -Force -Path (Join-Path $paths.Pristine 'Mods\KingmakerGunslinger') | Out-Null
    Assert-That ((Get-Refusal { Set-LcGameCopyMods $paths @('KingmakerGunslinger') 'none.zip' $fixture }) -like '*candidate ZIP*') 'owner-copy-of-product-refused'
    Assert-That ((Get-Refusal { Set-LcGameCopyMods $paths @('NotInstalled') 'none.zip' $fixture }) -like '*not found in the pristine set*') 'unknown-owner-mod-refused'

    $before = @('a|1|x', 'b|2|y')
    Assert-That ((Compare-LcManifest $before $before).Count -eq 0) 'unchanged-manifest-equal'
    Assert-That ((Compare-LcManifest $before @('a|1|x', 'b|2|z')).Count -eq 2) 'changed-file-detected'
    Assert-That ((Compare-LcManifest $before @('a|1|x')).Count -eq 1) 'removed-file-detected'
    Assert-That ((Compare-LcManifest $before @('a|1|x', 'b|2|y', 'c|3|w')).Count -eq 1) 'new-file-detected'

    # Bind the loader's parsed recipe and chosen product/manifest/observer to exact admitted inputs.
    $recipes = Join-Path $PSScriptRoot 'sessions'
    $absent = Read-LcJSONDocument (Join-Path $recipes 'tabletop-s3-suggestion-absent.json')
    $presentPath = Join-Path $fixture 'suggestion-recipe.json'
    Copy-Item -LiteralPath (Join-Path $recipes 'tabletop-s3-suggestion-present.json') -Destination $presentPath
    $present = Read-LcJSONDocument $presentPath
    Assert-That ((Assert-LcSuggestionRecipe $absent) -ceq 'absent') 'suggestion-absent-recipe'
    Assert-That ((Assert-LcSuggestionRecipe $present) -ceq 'present') 'suggestion-present-recipe'
    Assert-That (Select-LcSuggestionRoute $absent $fixture '') 'suggestion-absent-admission-selected'
    Assert-That (Select-LcSuggestionRoute $present $fixture '') 'suggestion-present-admission-selected'
    foreach ($oldMode in 'absent','present') {
        $oldRequest = (Read-LcJSONDocument (Join-Path $recipes "tabletop-s3-suggestion-$oldMode.json")).value
        $oldRequest.PSObject.Properties.Remove('compatibilityProfile')
        $oldRequest.PSObject.Properties.Remove('suggestionMode')
        $oldRequest.name = 'older-compat-check'
        $legacyPath = Join-Path $fixture "legacy-$oldMode.json"
        [IO.File]::WriteAllText($legacyPath, ($oldRequest | ConvertTo-Json -Depth 14))
        $legacy = Read-LcJSONDocument $legacyPath
        Assert-That ((Get-Refusal { Select-LcSuggestionRoute $legacy '' '' }) -like '*operation requires its declared profile*') "suggestion-legacy-$oldMode-refused"
    }
    $generic = [ordered]@{ value=('{"name":"ordinary-smoke","launches":[{"harness":{"steps":[{"op":"expectMods"}]}}]}' | ConvertFrom-Json) }
    Assert-That (-not (Select-LcSuggestionRoute $generic '' '')) 'suggestion-unrelated-session-remains-generic'

    $originalDocumentSha256 = Get-LcSha256 $presentPath
    $changed = Get-Content -LiteralPath $presentPath -Raw | ConvertFrom-Json
    $changed.launches[0].harness.steps += @{ op = 'writeSave' }
    [IO.File]::WriteAllText($presentPath, ($changed | ConvertTo-Json -Depth 14))
    Assert-That ((Get-Refusal { Assert-LcSuggestionRecipe (Read-LcJSONDocument $presentPath) }) -like '*save-free session recipes*') 'suggestion-injected-save-refused'
    Assert-That ((Assert-LcSuggestionRecipe $present) -ceq 'present' -and $present.sha256 -ceq $originalDocumentSha256 -and
        $present.sha256 -cne (Get-LcSha256 $presentPath)) 'suggestion-parsed-bytes-keep-original-digest'

    $admittedZip = Join-Path $fixture 'admitted-package.zip'
    $suppliedZip = Join-Path $fixture 'supplied-package.zip'
    [IO.File]::WriteAllText($admittedZip, 'admitted product bytes')
    [IO.File]::WriteAllText($suppliedZip, 'replacement bytes after admission')
    $subject = [ordered]@{admissionMode='development'; privateCopy=$admittedZip; packagePath=$suppliedZip;
        producerCommit='5adab6011f3f185ce0435d094d7fb70a2a0bac8c'; packageSha256=(Get-LcSha256 $admittedZip)}
    Assert-That ((Assert-LcSuggestionPackage $subject) -ceq $admittedZip) 'suggestion-ignores-replaced-supplied-package'
    $subject.producerCommit = '3123456789012345678901234567890123456789'
    Assert-That ((Get-Refusal { Assert-LcSuggestionPackage $subject }) -like '*launch product source*') 'suggestion-sibling-product-drift-refused'

    $fixtureMods = Join-Path $fixture 'provider-mods'
    $cotw = New-Item -ItemType Directory -Force (Join-Path $fixtureMods 'CallOfTheWild')
    $dll = Join-Path $cotw.FullName 'CallOfTheWild.dll'
    $info = Join-Path $cotw.FullName 'Info.json'
    $validManifest = '{"Id":"CallOfTheWild","Version":"1.14.4c-2.1","AssemblyName":"CallOfTheWild.dll","EntryMethod":"CallOfTheWild.Main.Load"}'
    [IO.File]::WriteAllText($dll, 'fixture stand-in for pinned provider DLL')
    [IO.File]::WriteAllText($info, $validManifest)
    $settings = Join-Path $cotw.FullName 'settings.json'
    $baselineSettings = '{"balance_fixes":true}'
    [IO.File]::WriteAllText($settings, $baselineSettings)
    $admittedProvider = [ordered]@{id='CallOfTheWild'; destinationName='CallOfTheWild'; version='1.14.4c-2.1';
        assemblyFile='CallOfTheWild.dll'; entryMethod='CallOfTheWild.Main.Load'; expectedSha256=(Get-LcSha256 $dll);
        referenceManifestSha256=(Get-LcSha256 $info); expectedContentSha256=(Get-LcSuggestionContentDigest (Get-LcTreeManifest $cotw.FullName))}
    Assert-That ((Assert-LcSuggestionProviderArtifact $fixtureMods $admittedProvider).sha256 -ceq $admittedProvider.expectedSha256) 'suggestion-declared-provider-accepted'
    [IO.File]::WriteAllText($settings, '{"balance_fixes":false}')
    Assert-That ((Get-Refusal { Assert-LcSuggestionProviderArtifact $fixtureMods $admittedProvider }) -like '*directory content differs*' -and
        (Get-LcSha256 $dll) -ceq $admittedProvider.expectedSha256 -and
        (Get-LcSha256 $info) -ceq $admittedProvider.referenceManifestSha256) 'suggestion-pristine-only-settings-refused'
    [IO.File]::WriteAllText($settings, $baselineSettings)
    [IO.File]::WriteAllText($info, $validManifest.Replace('1.14.4c-2.1', '1.14.4c-2.0'))
    Assert-That ((Get-Refusal { Assert-LcSuggestionProviderArtifact $fixtureMods $admittedProvider }) -like '*provider manifest*' -and
        (Get-LcSha256 $dll) -ceq $admittedProvider.expectedSha256) 'suggestion-provider-version-refused-with-pinned-dll'
    [IO.File]::WriteAllText($info, $validManifest.Replace('CallOfTheWild.dll', 'Other.dll'))
    Assert-That ((Get-Refusal { Assert-LcSuggestionProviderArtifact $fixtureMods $admittedProvider }) -like '*provider manifest*' -and
        (Get-LcSha256 $dll) -ceq $admittedProvider.expectedSha256) 'suggestion-selected-assembly-refused-with-pinned-dll'
    $subjectIntake = [ordered]@{ mode='absent'; providers=@($admittedProvider) }
    $loadedFixture = [pscustomobject]@{ modEntries=@([pscustomobject]@{id='CallOfTheWild'; version=$admittedProvider.version;
        active=$true; loaded=$true; errorOnLoading=$false; assembly=[pscustomobject]@{sha256=$admittedProvider.expectedSha256;
            location="$dll.6609.cache"; mvid='8caab254-aacf-4811-8093-44b9184e6e53'}}) }
    Assert-That ((Read-LcSuggestionLoadedProviders $loadedFixture $subjectIntake $fixtureMods).loadedFile -ceq
        'CallOfTheWild.dll.6609.cache') 'suggestion-exact-native-loader-cache-accepted'
    $loadedFixture.modEntries[0].assembly.location = Join-Path $cotw.FullName 'Other.dll.6609.cache'
    Assert-That ((Get-Refusal { Read-LcSuggestionLoadedProviders $loadedFixture $subjectIntake $fixtureMods }) -like
        '*metadata, location or bytes differ*') 'suggestion-wrong-native-loader-cache-refused'

    $repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
    $harnessFixture = (New-Item -ItemType Directory (Join-Path $fixture 'harness-build')).FullName
    $harnessManifest = Join-Path $harnessFixture 'Info.json'
    $harnessDll = Join-Path $harnessFixture 'KmgLoaderCompatHarness.dll'
    Copy-Item -LiteralPath (Join-Path $repository 'tools\LoaderCompatHarness\Info.json') -Destination $harnessManifest
    [IO.File]::WriteAllText($harnessDll, 'offline isolation assembly byte fixture')
    $harnessReceipt = [ordered]@{schemaVersion=1; source=(git -C $repository rev-parse HEAD);
        sourceTree=(git -C $repository rev-parse 'HEAD:tools/LoaderCompatHarness');
        dllSha256=(Get-LcSha256 $harnessDll); manifestSha256=(Get-LcSha256 $harnessManifest)}
    [IO.File]::WriteAllText((Join-Path $harnessFixture 'suggestion-harness-receipt.json'), ($harnessReceipt | ConvertTo-Json))
    Assert-That ((Get-Refusal { Read-LcSuggestionHarnessBuild $harnessFixture $repository }) -like '*qualified native isolation DLL*') 'suggestion-self-signed-non-assembly-refused'
    $admittedHarness = Assert-LcSuggestionHarnessFiles $harnessFixture $harnessReceipt
    Assert-That ($admittedHarness.dllSha256 -ceq $harnessReceipt.dllSha256) 'suggestion-harness-artifacts-match-stage-admission'
    $preparedHarness = (New-Item -ItemType Directory (Join-Path $fixture 'staged-harness')).FullName
    Copy-Item -LiteralPath $harnessManifest,$harnessDll -Destination $preparedHarness
    Assert-That ((Assert-LcSuggestionHarnessFiles $preparedHarness $admittedHarness).manifestSha256 -ceq
        $harnessReceipt.manifestSha256) 'suggestion-harness-staged-matching-pair'
    $originalManifest = [IO.File]::ReadAllText($harnessManifest)
    [IO.File]::WriteAllText($harnessManifest, $originalManifest.Replace('KmgLoaderCompatHarness.HarnessMain.Load','Other.Main.Load'))
    Assert-That ((Get-Refusal { Assert-LcSuggestionHarnessFiles $harnessFixture $admittedHarness }) -like '*harness manifest differs*' -and
        (Get-LcSha256 $harnessDll) -ceq $harnessReceipt.dllSha256) 'suggestion-harness-manifest-refused-with-correct-dll'
    [IO.File]::WriteAllText((Join-Path $preparedHarness 'Info.json'), $originalManifest.Replace('KmgLoaderCompatHarness.dll','Other.dll'))
    Assert-That ((Get-Refusal { Assert-LcSuggestionHarnessFiles $preparedHarness $admittedHarness }) -like '*harness manifest differs*') 'suggestion-harness-staged-manifest-refused'
    [IO.File]::WriteAllText((Join-Path $preparedHarness 'Info.json'), $originalManifest)
    [IO.File]::AppendAllText((Join-Path $preparedHarness 'KmgLoaderCompatHarness.dll'), 'changed')
    Assert-That ((Get-Refusal { Assert-LcSuggestionHarnessFiles $preparedHarness $admittedHarness }) -like '*harness DLL differs*') 'suggestion-harness-staged-dll-refused'

    # Exercise the production transactional swap with the same scoped checker on an offline package fixture.
    # Introduce the mismatch only once the prepared tree is placed and the previous tree is still recoverable.
    $stageCopy = (New-Item -ItemType Directory (Join-Path $fixture 'staging-copy')).FullName
    $stagePaths = Get-LcCopyPaths $stageCopy
    [void](New-Item -ItemType Directory -Force (Join-Path $stagePaths.Pristine 'Mods'))
    [IO.File]::WriteAllText($info, $validManifest)
    Copy-Item -LiteralPath $cotw.FullName -Destination (Join-Path $stagePaths.Pristine 'Mods') -Recurse
    $previous = New-Item -ItemType Directory $stagePaths.ModsDir
    [IO.File]::WriteAllText((Join-Path $previous.FullName 'retained.txt'), 'prior Mods sentinel')
    [IO.File]::WriteAllText((Join-Path $previous.FullName 'another.txt'), 'other prior content')
    $priorManifest = (Get-LcTreeManifest $stagePaths.ModsDir) -join '|'
    [IO.File]::WriteAllText($harnessManifest, $originalManifest)
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archiveRoot = (New-Item -ItemType Directory (Join-Path $fixture 'archive-source')).FullName
    $product = (New-Item -ItemType Directory (Join-Path $archiveRoot 'KingmakerGunslinger')).FullName
    [IO.File]::WriteAllText((Join-Path $product 'Info.json'), '{"ManagerVersion":"0.31.1"}')
    [IO.File]::WriteAllText((Join-Path $product 'KingmakerGunslinger.dll'), 'offline fixture product')
    function New-SuggestionSwapFixture {
        $scratch = (New-Item -ItemType Directory (Join-Path $fixture ('kmg-lc-admitted-' + [Guid]::NewGuid().ToString('N')))).FullName
        $zip = Join-Path $scratch 'admitted.zip'
        [IO.Compression.ZipFile]::CreateFromDirectory($archiveRoot, $zip)
        return [pscustomobject]@{privateCopy=$zip; extractedModDirectory=$product;
            packageSha256=(Get-LcSha256 $zip); dllSha256=(Get-LcSha256 (Join-Path $product 'KingmakerGunslinger.dll'))}
    }
    $scope = [ordered]@{harness=$admittedHarness; providers=@($admittedProvider)}
    $bad = New-SuggestionSwapFixture
    $stageFailure = Get-Refusal {
        Set-LcGameCopyMods $stagePaths @('CallOfTheWild') $bad $harnessFixture -VerifyMods {
            param($mods)
            if ($mods -eq $stagePaths.ModsDir) {
                [IO.File]::WriteAllText((Join-Path $mods 'KmgLoaderCompatHarness/Info.json'),
                    $originalManifest.Replace('KmgLoaderCompatHarness.HarnessMain.Load','Other.Main.Load'))
            }
            Verify-LcSuggestionModSet $mods $scope
        }
    }
    Assert-That ($stageFailure -like '*harness manifest differs*') 'suggestion-placed-mismatch-refuses-before-launch'
    Assert-That (((Get-LcTreeManifest $stagePaths.ModsDir) -join '|') -ceq $priorManifest -and
        (Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'retained.txt'))) 'suggestion-placed-mismatch-restores-complete-previous-mods'
    Assert-That (@(Get-ChildItem -LiteralPath $stageCopy -Directory -Filter 'Mods.kmg-*').Count -eq 0 -and
        -not (Test-Path -LiteralPath (Split-Path -Parent $bad.privateCopy))) 'suggestion-placed-mismatch-cleans-failed-staging'
    $alteredSettings = New-SuggestionSwapFixture
    $settingsFailure = Get-Refusal {
        Set-LcGameCopyMods $stagePaths @('CallOfTheWild') $alteredSettings $harnessFixture -VerifyMods {
            param($mods)
            if ($mods -eq $stagePaths.ModsDir) {
                [IO.File]::WriteAllText((Join-Path $mods 'CallOfTheWild/settings.json'),'{"balance_fixes":false}')
            }
            Verify-LcSuggestionModSet $mods $scope
        }
    }
    Assert-That ($settingsFailure -like '*directory content differs*') 'suggestion-placed-settings-mismatch-refuses'
    Assert-That (((Get-LcTreeManifest $stagePaths.ModsDir) -join '|') -ceq $priorManifest -and
        @(Get-ChildItem -LiteralPath $stageCopy -Directory -Filter 'Mods.kmg-*').Count -eq 0 -and
        -not (Test-Path -LiteralPath (Split-Path -Parent $alteredSettings.privateCopy))) 'suggestion-placed-settings-mismatch-restores-and-cleans'
    $good = New-SuggestionSwapFixture
    $staging = Set-LcGameCopyMods $stagePaths @('CallOfTheWild') $good $harnessFixture -VerifyMods {
        param($mods)
        Verify-LcSuggestionModSet $mods $scope
    }
    Assert-That ($staging.KmgLoaderCompatHarness.dllSha256 -ceq $admittedHarness.dllSha256 -and
        $scope.stagedHarness.manifestSha256 -ceq $admittedHarness.manifestSha256 -and
        $scope.providers[0].staged.contentSha256 -ceq $admittedProvider.expectedContentSha256 -and
        -not (Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'retained.txt'))) 'suggestion-placed-matching-set-commits'

    # Controlled provider rebuilds: only the listed DLL may differ from the pristine copy, and only for this copy.
    $controlledRoot = Join-Path $fixture 'controlled'
    $pristineOwner = Join-Path $stagePaths.Pristine 'Mods\CallOfTheWild'
    $rebuiltOwner = Join-Path $controlledRoot 'Mods\CallOfTheWild'
    $rebuiltDll = Join-Path $rebuiltOwner 'CallOfTheWild.dll'
    $controlledManifest = Join-Path $controlledRoot 'controlled-providers.json'
    $resetControlled = {
        if (Test-Path -LiteralPath $controlledRoot) { Remove-Item -LiteralPath $controlledRoot -Recurse -Force }
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $rebuiltOwner) | Out-Null
        Copy-Item -LiteralPath $pristineOwner -Destination $rebuiltOwner -Recurse
        [IO.File]::WriteAllText($rebuiltDll, 'offline fixture rebuild')
        [ordered]@{ rebuilt = @([ordered]@{ file = 'CallOfTheWild/CallOfTheWild.dll'; sha256 = (Get-LcSha256 $rebuiltDll)
            originalSha256 = (Get-LcSha256 (Join-Path $pristineOwner 'CallOfTheWild.dll')) }) } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $controlledManifest
    }
    & $resetControlled
    $controlled = Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild')
    Assert-That ($controlled.rebuilt.Count -eq 1 -and $null -eq (Get-Refusal { Assert-LcControlledProviders (Join-Path $controlledRoot 'Mods') $controlled })) 'controlled-provider-listed-rebuild-accepted'
    [IO.File]::WriteAllText($rebuiltDll, 'changed after the check')
    Assert-That ((Get-Refusal { Assert-LcControlledProviders (Join-Path $controlledRoot 'Mods') $controlled }) -like '*staged controlled provider changed*') 'controlled-provider-later-change-refused'
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*not the listed one*') 'controlled-provider-unlisted-bytes-refused'
    & $resetControlled
    [IO.File]::WriteAllText((Join-Path $rebuiltOwner 'settings.json'), '{"changed":true}')
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*other than its rebuilt DLL*') 'controlled-provider-other-file-refused'
    # Repeating the listed DLL must not make room for a change nobody listed.
    $repeat = { param([string]$file)
        $entry = (Get-Content -LiteralPath $controlledManifest -Raw | ConvertFrom-Json).rebuilt[0]
        $second = $entry | Select-Object *; $second.file = $file
        @{ rebuilt = @($entry, $second) } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $controlledManifest
    }
    & $resetControlled
    & $repeat 'CallOfTheWild/CallOfTheWild.dll'
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*lists a DLL twice*') 'controlled-provider-repeated-entry-refused'
    [IO.File]::WriteAllText((Join-Path $rebuiltOwner 'settings.json'), '{"changed":true}')
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*lists a DLL twice*') 'controlled-provider-repeated-entry-hides-no-change'
    foreach ($variant in 'callofthewild/CALLOFTHEWILD.dll', 'CallOfTheWild\CallOfTheWild.dll') {
        & $resetControlled
        & $repeat $variant
        Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*lists a DLL twice*') "controlled-provider-same-path-refused-$($variant.Length)"
    }
    & $resetControlled
    [IO.File]::WriteAllText((Join-Path $rebuiltOwner 'Added.dll'), 'nobody listed this')
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*other than its rebuilt DLL*') 'controlled-provider-added-file-refused'
    & $resetControlled
    $gone = Get-ChildItem -LiteralPath $rebuiltOwner -Recurse -File | Where-Object Name -ne 'CallOfTheWild.dll' | Select-Object -First 1
    if ($gone) { Remove-Item -LiteralPath $gone.FullName } else { [IO.File]::WriteAllText((Join-Path $rebuiltOwner 'Added.txt'), 'x') }
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*other than its rebuilt DLL*') 'controlled-provider-removed-file-refused'
    & $resetControlled
    (Get-Content -LiteralPath $controlledManifest -Raw) -replace 'CallOfTheWild/CallOfTheWild', 'CallOfTheWild/Harmony' | Set-Content -LiteralPath $controlledManifest
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like "*Only a mod's own DLL*") 'controlled-provider-other-dll-refused'
    & $resetControlled
    (Get-Content -LiteralPath $controlledManifest -Raw) -replace '("originalSha256":\s*")[0-9a-f]{4}', '${1}0000' | Set-Content -LiteralPath $controlledManifest
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $controlledRoot @('CallOfTheWild') }) -like '*Not a rebuild of the pristine DLL*') 'controlled-provider-foreign-origin-refused'
    Assert-That ((Get-Refusal { Resolve-LcControlledProviders $stagePaths $stagePaths.Pristine @('CallOfTheWild') }) -like '*outside the game folders*') 'controlled-provider-inside-the-copy-refused'

    # Staging names: every refusal comes before anything is copied or created, leaving the existing Mods, the preparation
    # parent and the protected files unchanged; a valid alternate product folder and owner folder stage the admitted trees.
    $namesModsBefore = (Get-LcTreeManifest $stagePaths.ModsDir) -join '|'
    $namesParentBefore = @(Get-ChildItem -LiteralPath $stageCopy -Force | ForEach-Object Name | Sort-Object) -join '|'
    $namesPristineBefore = (Get-LcTreeManifest (Join-Path $stagePaths.Pristine 'Mods')) -join '|'
    foreach ($case in @(
        @{ Name = 'staging-name-parent-product-refused'; Owners = @('CallOfTheWild'); Product = '..' },
        @{ Name = 'staging-name-reserved-product-refused'; Owners = @('CallOfTheWild'); Product = 'CON' },
        @{ Name = 'staging-name-trailing-dot-product-refused'; Owners = @('CallOfTheWild'); Product = 'Product.' },
        @{ Name = 'staging-name-parent-owner-folder-refused'; Owners = @('CallOfTheWild@..'); Product = 'KingmakerGunslinger' },
        @{ Name = 'staging-name-reserved-owner-folder-refused'; Owners = @('CallOfTheWild@nul.txt'); Product = 'KingmakerGunslinger' },
        @{ Name = 'staging-name-source-escape-refused'; Owners = @('..@zz-Escape'); Product = 'KingmakerGunslinger' },
        @{ Name = 'staging-name-collision-with-product-refused'; Owners = @('CallOfTheWild@aakingmakergunslinger'); Product = 'AAKingmakerGunslinger' },
        @{ Name = 'staging-name-collision-with-harness-refused'; Owners = @('CallOfTheWild@kmgloadercompatharness'); Product = 'KingmakerGunslinger' },
        @{ Name = 'staging-name-collision-between-owners-refused'; Owners = @('CallOfTheWild', 'CallOfTheWild@callofthewild'); Product = 'KingmakerGunslinger' })) {
        $namesFixture = New-SuggestionSwapFixture
        $namesRefusal = Get-Refusal { Set-LcGameCopyMods $stagePaths $case.Owners $namesFixture $harnessFixture -ProductFolder $case.Product }
        Assert-That ($namesRefusal -like '*staging*' -and ((Get-LcTreeManifest $stagePaths.ModsDir) -join '|') -ceq $namesModsBefore -and
            (@(Get-ChildItem -LiteralPath $stageCopy -Force | ForEach-Object Name | Sort-Object) -join '|') -ceq $namesParentBefore -and
            ((Get-LcTreeManifest (Join-Path $stagePaths.Pristine 'Mods')) -join '|') -ceq $namesPristineBefore) $case.Name
    }
    $alternate = New-SuggestionSwapFixture
    $alternateStaging = Set-LcGameCopyMods $stagePaths @('CallOfTheWild@zz-CallOfTheWild') $alternate $harnessFixture -ProductFolder 'AAKingmakerGunslinger'
    Assert-That ((Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'AAKingmakerGunslinger\KingmakerGunslinger.dll')) -and
        (Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'zz-CallOfTheWild')) -and
        -not (Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'KingmakerGunslinger')) -and
        -not (Test-Path -LiteralPath (Join-Path $stagePaths.ModsDir 'CallOfTheWild')) -and
        $alternateStaging.KingmakerGunslinger.dllSha256 -ceq $alternate.dllSha256 -and
        ((Get-LcTreeManifest (Join-Path $stagePaths.Pristine 'Mods')) -join '|') -ceq $namesPristineBefore) 'staging-name-alternate-product-and-owner-folders-staged'

    # Stolen Lands Fixes: only the recorded files, the settings the session asks for, and its own folder.
    $slfRoot = Join-Path $fixture 'stolen-lands'
    $slfMod = Join-Path $slfRoot 'StolenLandsFixes'
    $resetSlf = {
        if (Test-Path -LiteralPath $slfRoot) { Remove-Item -LiteralPath $slfRoot -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $slfMod | Out-Null
        [IO.File]::WriteAllText((Join-Path $slfMod 'Info.json'), '{"Id":"StolenLandsFixes"}')
        [IO.File]::WriteAllText((Join-Path $slfMod 'StolenLandsFixes.dll'), 'offline fixture provider')
    }
    & $resetSlf
    $slfRecords = [pscustomobject]@{ distributions = @([pscustomobject]@{ name = 'fixture'; origin = 'offline'; version = '1.0.0'; options = @('FixDazeImmunity')
        files = [pscustomobject]@{ 'Info.json' = (Get-LcSha256 (Join-Path $slfMod 'Info.json')); 'StolenLandsFixes.dll' = (Get-LcSha256 (Join-Path $slfMod 'StolenLandsFixes.dll')) } }) }
    $slfSession = { param($folder, $settings, $distribution = 'fixture') ConvertFrom-Json (ConvertTo-Json -Depth 5 @{ ownerMods = @('CallOfTheWild'); stolenLands = @{ distribution = $distribution; folder = $folder; settings = $settings } }) }
    $slfIntake = Resolve-LcStolenLands $stagePaths (& $slfSession 'AStolenLandsFixes' @{ FixDazeImmunity = $false }) $slfRoot $slfRecords
    Assert-That ($slfIntake.folder -ceq 'AStolenLandsFixes' -and $slfIntake.settings['FixDazeImmunity'] -eq $false) 'stolen-lands-recorded-files-accepted'
    Assert-That ($null -eq (Resolve-LcStolenLands $stagePaths ([pscustomobject]@{ ownerMods = @() }) '' $slfRecords)) 'stolen-lands-not-used'
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths ([pscustomobject]@{ ownerMods = @() }) $slfRoot $slfRecords }) -like '*does not use*') 'stolen-lands-unasked-refused'
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null) '' $slfRecords }) -like '*needs -StolenLandsRoot*') 'stolen-lands-missing-root-refused'
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null 'nexus') $slfRoot $slfRecords }) -like '*No recorded*') 'stolen-lands-unrecorded-distribution-refused'
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' @{ FixDaze = $false }) $slfRoot $slfRecords }) -like '*Not a Stolen Lands Fixes option*') 'stolen-lands-unknown-option-refused'
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' @{ FixDazeImmunity = 'no' }) $slfRoot $slfRecords }) -like '*Not a Stolen Lands Fixes option*') 'stolen-lands-untyped-option-refused'
    foreach ($taken in '..', 'KingmakerGunslinger', 'KmgLoaderCompatHarness', 'CallOfTheWild') {
        Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession $taken $null) $slfRoot $slfRecords }) -like '*Invalid staging folder*') "stolen-lands-folder-refused-$taken"
    }
    $slfInside = Join-Path $stagePaths.Pristine 'slf'
    New-Item -ItemType Directory -Force -Path $slfInside | Out-Null
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null) $slfInside $slfRecords }) -like '*outside the game folders*') 'stolen-lands-inside-the-copy-refused'
    Remove-Item -LiteralPath $slfInside
    [IO.File]::WriteAllText((Join-Path $slfMod 'StolenLandsFixes.dll'), 'another provider')
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null) $slfRoot $slfRecords }) -like '*not the recorded distribution: StolenLandsFixes.dll*') 'stolen-lands-wrong-provider-refused'
    & $resetSlf
    Remove-Item -LiteralPath (Join-Path $slfMod 'Info.json')
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null) $slfRoot $slfRecords }) -like '*not the recorded distribution: Info.json*') 'stolen-lands-missing-file-refused'
    & $resetSlf
    [IO.File]::WriteAllText((Join-Path $slfMod 'Settings.xml'), '<Settings />')
    Assert-That ((Get-Refusal { Resolve-LcStolenLands $stagePaths (& $slfSession 'StolenLandsFixes' $null) $slfRoot $slfRecords }) -like '*not the recorded distribution: Settings.xml*') 'stolen-lands-foreign-settings-refused'
    & $resetSlf
    $slfAdd = { param($mods) Add-LcStolenLands $mods $slfIntake }
    $slfVerify = { param($mods) Assert-LcStolenLandsFiles (Join-Path $mods $slfIntake.folder) $slfIntake.record $slfIntake.settings }
    $slfBefore = (Get-LcTreeManifest $stagePaths.ModsDir) -join '|'
    $slfBad = New-SuggestionSwapFixture
    $slfRefusal = Get-Refusal { Set-LcGameCopyMods $stagePaths @('CallOfTheWild') $slfBad $harnessFixture -AddMods $slfAdd -VerifyMods {
        param($mods)
        if ($mods -eq $stagePaths.ModsDir) { [IO.File]::WriteAllText((Join-Path $mods 'AStolenLandsFixes\Settings.xml'), '<Settings><FixDazeImmunity>true</FixDazeImmunity></Settings>') }
        & $slfVerify $mods
    } }
    Assert-That ($slfRefusal -like '*not the recorded distribution: Settings.xml*' -and ((Get-LcTreeManifest $stagePaths.ModsDir) -join '|') -ceq $slfBefore -and
        @(Get-ChildItem -LiteralPath $stageCopy -Directory -Filter 'Mods.kmg-*').Count -eq 0 -and -not (Test-Path -LiteralPath (Split-Path -Parent $slfBad.privateCopy))) 'stolen-lands-changed-settings-refused-restored-and-cleaned'
    $slfGood = New-SuggestionSwapFixture
    [void](Set-LcGameCopyMods $stagePaths @('CallOfTheWild') $slfGood $harnessFixture -AddMods $slfAdd -VerifyMods $slfVerify)
    Assert-That ((Get-Content -LiteralPath (Join-Path $stagePaths.ModsDir 'AStolenLandsFixes\Settings.xml') -Raw) -like '*<FixDazeImmunity>false</FixDazeImmunity>*' -and
        -not (Test-Path -LiteralPath (Join-Path $slfMod 'Settings.xml'))) 'stolen-lands-staged-with-its-settings'
    $slfEntry = [pscustomobject]@{ id = 'StolenLandsFixes'; version = '1.0.0'; enabled = $true; active = $true; loaded = $true; errorOnLoading = $false; path = (Join-Path $stagePaths.ModsDir 'AStolenLandsFixes')
        assembly = [pscustomobject]@{ location = (Join-Path $stagePaths.ModsDir 'AStolenLandsFixes\StolenLandsFixes.dll.12.cache'); sha256 = $slfIntake.record.files.'StolenLandsFixes.dll'; mvid = 'fixture' } }
    $slfIdentity = [pscustomobject]@{ modEntries = @($slfEntry) }
    Assert-That ((Read-LcLoadedStolenLands $slfIdentity $slfIntake $stagePaths.ModsDir $false).sha256 -ceq $slfEntry.assembly.sha256) 'stolen-lands-loaded-file-accepted'
    Assert-That ((Get-Refusal { Read-LcLoadedStolenLands $slfIdentity $slfIntake $stagePaths.ModsDir $true }) -like '*not simply switched off*') 'stolen-lands-active-when-off-refused'
    $slfEntry.assembly.sha256 = 'other'
    Assert-That ((Get-Refusal { Read-LcLoadedStolenLands $slfIdentity $slfIntake $stagePaths.ModsDir $false }) -like '*not the recorded file*') 'stolen-lands-loaded-other-file-refused'
    $slfEntry.active = $false
    Assert-That ((Get-Refusal { Read-LcLoadedStolenLands $slfIdentity $slfIntake $stagePaths.ModsDir $false }) -like '*not the recorded file, active*') 'stolen-lands-inactive-refused'
    # Switching mods off: only the plain controls, only saves that do not need this mod, and nothing after a failed writer.
    $offSession = { param($mods = @(), $launch = @{ label = 'one' }) ConvertFrom-Json (ConvertTo-Json -Depth 6 @{ ownerMods = @($mods); launches = @($launch) }) }
    Assert-That ((Get-Refusal { Assert-LcModsOff (& $offSession) @('CallOfTheWild') $slfIntake }) -like '*Only these can be switched off*') 'mods-off-other-mod-refused'
    Assert-That (-not (Get-Refusal { Assert-LcModsOff (& $offSession) @('KingmakerGunslinger') $slfIntake })) 'mods-off-plain-control-accepted'
    Assert-That (-not (Get-Refusal { Assert-LcModsOff (& $offSession @('CallOfTheWild')) @('StolenLandsFixes') $slfIntake })) 'mods-off-inactive-provider-accepted'
    Assert-That ((Get-Refusal { Assert-LcModsOff (& $offSession) @('KingmakerGunslinger') $null }) -like '*only in a session with Stolen Lands Fixes*') 'mods-off-without-provider-refused'
    Assert-That ((Get-Refusal { Assert-LcModsOff (& $offSession @('CallOfTheWild')) @('KingmakerGunslinger') $slfIntake }) -like '*only other mod*') 'mods-off-with-other-mods-refused'
    Assert-That ((Get-Refusal { Assert-LcModsOff (& $offSession) @('KingmakerGunslinger', 'StolenLandsFixes') $slfIntake }) -like '*only other mod*') 'mods-off-both-refused'
    Assert-That ((Get-Refusal { Assert-LcModsOff (& $offSession @() @{ label = 'one'; product = @{ scenario = 'x' } }) @('KingmakerGunslinger') $slfIntake }) -like '*cannot run its scenarios*') 'mods-off-product-scenario-refused'
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $saveRoot = Join-Path $fixture 'slf-saves'
    New-Item -ItemType Directory -Force -Path $saveRoot | Out-Null
    $saveManifest = Join-Path $saveRoot 'blueprints.json'
    [IO.File]::WriteAllText($saveManifest, '[{"guid":"0123456789abcdef0123456789abcdef"}]')
    $newSave = { param($name, $entries)
        $path = Join-Path $saveRoot $name
        $zip = [IO.Compression.ZipFile]::Open($path, 'Create')
        try { foreach ($key in $entries.Keys) { $writer = New-Object IO.StreamWriter($zip.CreateEntry($key).Open()); $writer.Write($entries[$key]); $writer.Dispose() } } finally { $zip.Dispose() }
        $path }
    $plain = @{ 'header.json' = '{"Name":"KMG_TEST"}'; 'player.json' = '{"a":"ffffffffffffffffffffffffffffffff"}'; 'party.json' = '{}' }
    Assert-That (-not (Get-Refusal { Assert-LcSaveWithoutProduct (& $newSave 'plain.zks' $plain) $saveManifest })) 'save-without-product-accepted'
    $dependent = $plain.Clone(); $dependent['area.json'] = '{"Blueprint":"0123456789abcdef0123456789abcdef"}'
    Assert-That ((Get-Refusal { Assert-LcSaveWithoutProduct (& $newSave 'dependent.zks' $dependent) $saveManifest }) -like '*needs this mod*') 'save-with-product-blueprint-refused'
    $named = $plain.Clone(); $named['party.json'] = '{"$type":"KingmakerGunslinger.Spells.Teleportation.UnitPart"}'
    Assert-That ((Get-Refusal { Assert-LcSaveWithoutProduct (& $newSave 'named.zks' $named) $saveManifest }) -like '*names this mod*') 'save-with-product-type-refused'
    Assert-That ((Get-Refusal { Assert-LcSaveWithoutProduct (& $newSave 'partial.zks' @{ 'header.json' = '{}'; 'player.json' = '{}' }) $saveManifest }) -like '*incomplete*') 'save-ambiguous-refused'
    [IO.File]::WriteAllText((Join-Path $saveRoot 'broken.zks'), 'no archive')
    Assert-That ((Get-Refusal { Assert-LcSaveWithoutProduct (Join-Path $saveRoot 'broken.zks') $saveManifest }) -like '*cannot be read*') 'save-unreadable-refused'
    [IO.File]::WriteAllText((Join-Path $saveRoot 'Manual_1_TAG.zks'), 'written')
    Assert-That ((Resolve-LcWrittenSave $saveRoot 'TAG' @{ 'Manual_1_TAG.zks' = [pscustomobject]@{ label = '01'; verdict = 'PASS' } }) -ceq 'Manual_1_TAG.zks') 'written-save-of-passed-launch-accepted'
    Assert-That ((Get-Refusal { Resolve-LcWrittenSave $saveRoot 'TAG' @{ 'Manual_1_TAG.zks' = [pscustomobject]@{ label = '01'; verdict = 'FAIL' } } }) -like '*did not pass*') 'written-save-of-failed-launch-refused'
    Assert-That ((Get-Refusal { Resolve-LcWrittenSave $saveRoot 'TAG' @{} }) -like '*not written by a launch of this session*') 'written-save-of-unknown-origin-refused'
    $expectedOff = Get-LcExpectedIdentity 'u' 'h2' 'h12' 'product' $slfIntake @('KingmakerGunslinger')
    $expectedPair = Get-LcExpectedIdentity 'u' 'h2' 'h12' 'product' $slfIntake @()
    Assert-That ($expectedOff.mods.KingmakerGunslinger -ceq 'off' -and $expectedPair.mods.KingmakerGunslinger -ceq 'product' -and
        $expectedPair.mods.StolenLandsFixes -ceq $slfIntake.record.files.'StolenLandsFixes.dll' -and
        (Get-LcExpectedIdentity 'u' 'h2' 'h12' 'product' $null @()).mods.StolenLandsFixes -ceq 'absent') 'expected-identity-names-each-mod'

    $proof = Join-Path $PSScriptRoot '../../../docs/evidence/tabletop-followup-s3'
    $namedStep = 'kmgSuggestionEffects_bound-links-and-damage-removal'
    $old = (Read-LcJSONDocument (Join-Path $proof 'suggestion-effects.json')).value.present
    $new = (Read-LcJSONDocument (Join-Path $proof 'suggestion-effects-attributed.json')).value.present
    $oldEnvelope = [pscustomobject]@{ status=$old.harnessResultStatus;
        isolationRestored=$old.restored.harnessIsolationRestored; $namedStep=$old.observation }
    $newEnvelope = [pscustomobject]@{ status=$new.harnessResultStatus;
        isolationRestored=$new.restored.harnessIsolationRestored; $namedStep=$new.observation }
    Assert-That ((Test-LcRequiredHarnessObservation $oldEnvelope $namedStep) -and
        -not (Test-LcSuggestionEffectAttribution $oldEnvelope $namedStep)) 'suggestion-old-native-observer-refused'
    Assert-That (Test-LcSuggestionEffectAttribution $newEnvelope $namedStep) 'suggestion-attributed-native-observer-accepted'

    $notCopy = Get-Process -Id $PID
    Assert-That ((Get-Refusal { Stop-LcOwnedProcess $notCopy $paths }) -like '*not the game copy*') 'foreign-process-never-stopped'

    # The session transaction, with a disposable state root, lock files, journal, owner-file manifests and game
    # settings (a .reg text standing for the key), and a substituted process query standing in for a peer game.
    $saved = @{ State = $script:LcStateRoot; Foreign = $script:LcForeignLocks; Journal = $script:LcJournal; Lock = $script:LcLock
        Query = $script:LcGameProcessQuery; Saves = $script:LcSavesManifest; Install = $script:LcInstallManifest
        Export = $script:LcRegistryExport; Writer = $script:LcLeaseStateWriter }
    try {
        $state = Join-Path $fixture 'compatibility-state'
        $compatLock = Join-Path $state 'compatibility.lock'
        $peerLock = Join-Path $fixture 'sibling-lab\runtime.lock'
        New-Item -ItemType Directory -Force -Path (Split-Path $peerLock), $state | Out-Null
        $script:LcStateRoot = $state
        $script:LcForeignLocks = @($compatLock, $peerLock)
        $script:LcJournal = Join-Path $copies 'loader-compat.journal.json'
        $script:LcLock = Join-Path $copies 'loader-compat.lock'
        $global:LcTestGames = @()
        # A transient peer: present for the next N process queries, then gone.
        $global:LcTestTransientPeer = 0
        $script:LcGameProcessQuery = {
            if ($global:LcTestTransientPeer -gt 0) { $global:LcTestTransientPeer--; return @([pscustomobject]@{ Id = 9090 }) }
            @($global:LcTestGames)
        }
        $defaultSaves = { @('saves\a.zks|10|aa', 'saves\b.zks|20|bb') }
        $global:LcTestSaves = $defaultSaves
        $global:LcTestInstall = { @('install\winhttp.dll|5|cc') }
        $script:LcSavesManifest = { & $global:LcTestSaves }
        $script:LcInstallManifest = { & $global:LcTestInstall }
        $regHead = "Windows Registry Editor Version 5.00`r`n`r`n"
        function New-RegText([string]$Screen, [string]$A, [string]$B, [string]$Hex) {
            return $regHead + "[HKEY_CURRENT_USER\Software\Owlcat Games\Pathfinder Kingmaker]`r`n`"screen`"=`"$Screen`"`r`n`r`n" +
                "[HKEY_CURRENT_USER\Software\Owlcat Games\Pathfinder Kingmaker\Audio]`r`n`"volume`"=`"$A`"`r`n`r`n" +
                "[HKEY_CURRENT_USER\Software\Owlcat Games\Pathfinder Kingmaker\Video]`r`n`"volume`"=`"$B`"`r`n`"layout`"=hex:$Hex`r`n"
        }
        $hex = "01,02,03,\`r`n  04,05,06"
        $backupText = New-RegText 'owner' '1' '2' $hex
        $sessionText = New-RegText 'session' '1' '2' $hex
        $global:LcTestRegistry = $sessionText
        $global:LcTestExports = 0
        $global:LcTestExportFailures = 0
        $script:LcRegistryExport = {
            param($Path)
            $global:LcTestExports++
            if ($global:LcTestExportFailures -gt 0) { $global:LcTestExportFailures--; throw 'registry key is unreadable (fixture access denied)' }
            if ($null -eq $global:LcTestRegistry) { return 'absent' }
            [IO.File]::WriteAllText($Path, $global:LcTestRegistry); return 'exported'
        }
        $global:LcTestRestores = 0
        $restore = { param($Path) $global:LcTestRestores++; $global:LcTestRegistry = [IO.File]::ReadAllText($Path) }
        $global:LcTestBaseRestore = $restore
        $backup = Join-Path $fixture 'settings.reg'
        [IO.File]::WriteAllText($backup, $backupText)
        $clean = { -not (Test-Path -LiteralPath $compatLock) -and -not (Test-Path -LiteralPath $script:LcLock) -and -not (Test-Path -LiteralPath $script:LcJournal) }
        function Get-FixtureJson([string]$Path) { return Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json }
        function New-FixtureTransaction([string]$Id, [switch]$NoBackup) {
            # State left by an earlier case that should have released is itself a failure; clear it so later cases still run.
            if (-not (& $clean)) {
                Assert-That $false ('state-leaked-before-' + $Id)
                foreach ($path in @($script:LcJournal, $compatLock, $script:LcLock)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
            }
            $global:LcTestRegistry = $sessionText
            $tx = Enter-LcSessionTransaction $Id
            [void](Save-LcIntake $tx.Journal)
            if (-not $NoBackup) { Set-LcRegistryBackup $tx.Journal $backup }
            return $tx
        }
        # Every file under the fixture's state root, game-copies root and sibling lab, with its bytes' digest,
        # plus the game settings and the import count: anything a refused start could have changed.
        function Get-FixtureSnapshot {
            $lines = @(foreach ($root in @($state, $copies, (Split-Path $peerLock))) {
                Get-ChildItem -LiteralPath $root -Recurse -Force | Sort-Object FullName | ForEach-Object {
                    if ($_.PSIsContainer) { 'dir|' + $_.FullName } else { 'file|' + $_.FullName + '|' + (Get-LcSha256 $_.FullName) }
                }
            })
            $lines += 'registry|' + $(if ($null -eq $global:LcTestRegistry) { '<absent>' } else { Get-LcBytesSha256 ([Text.Encoding]::UTF8.GetBytes($global:LcTestRegistry)) })
            $lines += 'restores|' + $global:LcTestRestores
            return ($lines -join "`n")
        }
        # A retained session: its journal (phase retained, with the backup, its intake digest and the reason), both
        # locks naming it, its backup unchanged on disk and its lease RecoveryRequired naming the transaction.
        function Test-Retained($Tx) {
            if (-not (Test-Path -LiteralPath $script:LcJournal)) { return $false }
            $j = Get-FixtureJson $script:LcJournal
            $lease = Get-FixtureJson $Tx.Scope.Lease.StatePath
            return $j.transactionId -ceq $Tx.Journal.transactionId -and $j.phase -ceq 'retained' -and $j.reason -and
                $j.registryBackup -ceq $Tx.Journal.registryBackup -and $j.registryBackupSha256 -ceq $Tx.Journal.registryBackupSha256 -and
                (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $Tx.Scope.Lease.RunId -and (Test-LcPrivateLockOwned $Tx.Journal.sessionId) -and
                $lease.status -ceq 'RecoveryRequired' -and $lease.recoveryRequired -and ([string]$lease.reason).Contains($Tx.Journal.transactionId) -and
                (-not $Tx.Journal.registryBackup -or (Get-LcSha256 $Tx.Journal.registryBackup) -ceq $Tx.Journal.registryBackupSha256)
        }
        # A start that must be refused: its refusal text, or - if it unexpectedly started - $null after its claims
        # were dropped, so one regression is reported as a failed check rather than aborting every later case.
        function Get-StartRefusal([string]$Id) {
            try { $unexpected = Enter-LcSessionTransaction $Id }
            catch { return $_.Exception.Message }
            if ($null -ne $unexpected.Scope.Lease.Stream) { $unexpected.Scope.Lease.Stream.Dispose() }
            foreach ($path in @($script:LcJournal, $compatLock, $script:LcLock)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
            return $null
        }
        # A later session refuses the retained state and changes nothing.
        function Test-LaterSessionRefused {
            $beforeRefusal = Get-FixtureSnapshot
            $refusal = Get-StartRefusal 'fixture-later-session'
            return $refusal -like 'Refusing to start a session; nothing was changed*pending session journal exists*' -and (Get-FixtureSnapshot) -ceq $beforeRefusal
        }
        # Fixture stand-in for the documented manual procedure, so the next case starts from a free host.
        function Clear-FixtureRetained {
            foreach ($path in @($script:LcJournal, $compatLock, $script:LcLock)) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
            [IO.File]::WriteAllText($backup, $backupText)
            $global:LcTestGames = @(); $global:LcTestSaves = $defaultSaves; $global:LcTestExportFailures = 0
        }

        # --- inputs: refused before anything is acquired
        Assert-That ((Get-Refusal { Assert-LcSessionInputs (Join-Path $fixture 'missing.zip') $fixture }) -like 'Candidate ZIP not found*Nothing was acquired.') 'missing-candidate-refused'
        $zip = Join-Path $fixture 'candidate.zip'; [IO.File]::WriteAllText($zip, 'zip')
        Assert-That ((Get-Refusal { Assert-LcSessionInputs $zip (Join-Path $fixture 'no-harness') }) -like 'Harness file missing*') 'missing-harness-refused'
        Assert-That (& $clean) 'refused-inputs-acquired-nothing'

        # --- pre-existing state: refused by the preflight and by the transaction itself, never taken over or cleaned
        $preexisting = @(
            @{ Name = 'game-process'; Expect = '*Kingmaker is running (pid 4242)*'; Setup = { $global:LcTestGames = @([pscustomobject]@{ Id = 4242 }) } }
            @{ Name = 'shared-lock'; Expect = '*a runtime lock exists:*compatibility.lock*'; Setup = { [IO.File]::WriteAllText($compatLock, "runtime-foreign`r`n") } }
            @{ Name = 'sibling-lock'; Expect = '*a runtime lock exists:*runtime.lock*'; Setup = { [IO.File]::WriteAllText($peerLock, 'sibling') } }
            @{ Name = 'game-copy-lock'; Expect = '*the game-copy lock exists:*(session older-session)*'; Setup = { [IO.File]::WriteAllText($script:LcLock, "session=older-session`npid=1`nstartedUtc=2000-01-01T00:00:00Z`n") } }
            @{ Name = 'pending-journal'; Expect = '*a pending session journal exists:*(transaction pending-tx)*'; Setup = { Write-LcJson $script:LcJournal ([ordered]@{ schemaVersion = 5; transactionId = 'pending-tx'; phase = 'retained' }) } }
            @{ Name = 'older-journal'; Expect = '*a pending session journal exists:*(transaction old-schema4)*'; Setup = { Write-LcJson $script:LcJournal ([ordered]@{ schemaVersion = 4; transactionId = 'old-schema4'; phase = 'recovery-required'; registryRestore = 'restoring' }) } }
            @{ Name = 'legacy-journal'; Expect = '*a pending session journal exists:*(transaction <none>)*'; Setup = { Write-LcJson $script:LcJournal ([ordered]@{ sessionId = 'pre-round-7'; registryBackup = $backup }) } }
            @{ Name = 'unreadable-journal'; Expect = '*a pending session journal exists:*(transaction <unreadable>)*'; Setup = { [IO.File]::WriteAllText($script:LcJournal, '{ not json') } }
        )
        foreach ($case in $preexisting) {
            & $case.Setup
            $beforeStart = Get-FixtureSnapshot
            $leasesBefore = @(Get-ChildItem -LiteralPath $state -Directory).Count
            $refusal = Get-StartRefusal ('fixture-refused-' + $case.Name)
            $preflight = Get-Refusal { Assert-LcPreflight }
            Assert-That ($refusal -like 'Refusing to start a session; nothing was changed*' -and $refusal -like $case.Expect -and $refusal -like '*Manual recovery*' -and
                (Get-FixtureSnapshot) -ceq $beforeStart -and @(Get-ChildItem -LiteralPath $state -Directory).Count -eq $leasesBefore) ('preexisting-' + $case.Name + '-refused-without-mutation')
            Assert-That ($preflight -like $case.Expect -and (Get-FixtureSnapshot) -ceq $beforeStart) ('preflight-' + $case.Name + '-refused')
            Clear-FixtureRetained
            if (Test-Path -LiteralPath $peerLock) { Remove-Item -LiteralPath $peerLock -Force }
        }
        Assert-That (& $clean) 'preexisting-cases-left-free-host'

        # --- atomic claims and rollback of only this call's own claims
        $claimPath = Join-Path $fixture 'claim.txt'; [IO.File]::WriteAllText($claimPath, 'first')
        $claimRefusal = Get-Refusal { Publish-LcClaim $claimPath 'second' 'claim exists' }
        Assert-That ($claimRefusal -ceq 'claim exists' -and [IO.File]::ReadAllText($claimPath) -ceq 'first' -and
            @(Get-ChildItem -LiteralPath $fixture -Force -Filter '.claim.txt.*.claim').Count -eq 0) 'claim-refuses-existing-and-leaves-it-intact'
        $script:LcLeaseStateWriter = { param($Lease) throw 'lease state disk full' }
        Assert-That ((Get-Refusal { Enter-LcSessionTransaction 'fixture-lease-write' }) -like '*lease state disk full*' -and (& $clean)) 'lease-write-failure-releases-own-claims'
        $global:LcTestRaceLease = $null
        $script:LcLeaseStateWriter = {
            param($Lease)
            Write-KmgRuntimeLeaseState $Lease; $global:LcTestRaceLease = $Lease.StatePath
            [IO.File]::WriteAllText($script:LcLock, "session=racing-session`npid=1`nstartedUtc=2000-01-01T00:00:00Z`n")
        }
        $raceRefusal = Get-Refusal { Enter-LcSessionTransaction 'fixture-private-race' }
        $script:LcLeaseStateWriter = $saved.Writer
        Assert-That ($raceRefusal -like '*loader-compat lock already exists*' -and -not (Test-Path -LiteralPath $compatLock) -and -not (Test-Path -LiteralPath $script:LcJournal) -and
            (Get-Content -LiteralPath $script:LcLock -Raw) -like 'session=racing-session*' -and (Get-FixtureJson $global:LcTestRaceLease).status -ceq 'Completed') 'game-copy-lock-race-releases-only-own-claims'
        Remove-Item -LiteralPath $script:LcLock -Force
        $txWin = New-FixtureTransaction 'fixture-winner'
        $winnerJournal = Get-Content -LiteralPath $script:LcJournal -Raw
        Assert-That ((Get-StartRefusal 'fixture-loser') -like '*pending session journal exists*' -and (Get-Content -LiteralPath $script:LcJournal -Raw) -ceq $winnerJournal -and
            (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $txWin.Scope.Lease.RunId -and (Test-LcPrivateLockOwned 'fixture-winner')) 'second-session-refused-while-first-owns'

        # --- normal completion: verified restoration, verified owner files, then release
        Assert-That ($null -eq (Get-Refusal { Assert-LcLaunchAvailable $txWin.Scope.Lease $txWin.Journal })) 'launch-admitted-for-owned-session'
        $restoresBefore = $global:LcTestRestores; $exportsBefore = $global:LcTestExports
        $result = Complete-LcSessionOwnership $txWin.Journal $txWin.Scope $restore
        $leaseState = Get-FixtureJson $txWin.Scope.Lease.StatePath
        Assert-That ((Test-LcTransactionSucceeded $result) -and $result.Registry -ceq 'applied' -and $result.RegistryVerification.status -ceq 'verified' -and
            $global:LcTestRestores -eq $restoresBefore + 1 -and $global:LcTestExports -eq $exportsBefore + 1 -and $global:LcTestRegistry -ceq $backupText -and (& $clean)) 'normal-completion-verified-and-released'
        Assert-That ($leaseState.status -ceq 'Completed' -and -not $leaseState.recoveryRequired -and $leaseState.registryRestore -ceq 'applied' -and
            $leaseState.registryVerification.status -ceq 'verified' -and $leaseState.integrity.status -ceq 'verified') 'normal-completion-lease-records-verdict'
        $leaseDir = Split-Path -Parent $txWin.Scope.Lease.StatePath
        Assert-That ((Test-Path -LiteralPath $backup) -and @(Get-ChildItem -LiteralPath $leaseDir -Filter 'registry-backup-verified-*').Count -eq 0 -and
            -not $txWin.Scope.Lease.Stream.CanRead) 'normal-completion-keeps-backup-and-drops-verified-copy'
        $txNext = New-FixtureTransaction 'fixture-next'
        Assert-That ((Test-LcTransactionSucceeded (Complete-LcSessionOwnership $txNext.Journal $txNext.Scope $restore)) -and (& $clean)) 'next-session-after-normal-completion'

        # --- conflicts before a later launch and immediately before restoration
        $txSb = New-FixtureTransaction 'fixture-sibling'
        Assert-That ($null -eq (Get-Refusal { Assert-LcLaunchAvailable $txSb.Scope.Lease $txSb.Journal })) 'launch-one-admitted'
        $global:LcTestGames = @([pscustomobject]@{ Id = 7070 })
        Assert-That ((Get-Refusal { Assert-LcLaunchAvailable $txSb.Scope.Lease $txSb.Journal }) -like 'Launch withheld: Kingmaker is running (pid 7070)*') 'later-launch-withheld-for-game-process'
        $global:LcTestGames = @()
        [IO.File]::WriteAllText($peerLock, 'sibling')
        Assert-That ((Get-Refusal { Assert-LcLaunchAvailable $txSb.Scope.Lease $txSb.Journal }) -like 'Launch withheld: another lab holds a runtime lock*runtime.lock*') 'later-launch-withheld-for-sibling-lock'
        # The completion below must show retention for a conflict still present at completion, so this case clears the
        # launch-time records it just made (the persisted launch-conflict path has its own cases).
        $txSb.Journal.hostConflict = $null; Save-LcJournal $txSb.Journal
        $restoresBefore = $global:LcTestRestores
        $result = Complete-LcSessionOwnership $txSb.Journal $txSb.Scope $restore
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Reason -like '*Not at a safe boundary*runtime.lock*' -and $global:LcTestRestores -eq $restoresBefore -and
            $global:LcTestRegistry -ceq $sessionText -and (Test-Retained $txSb) -and (Get-Content -LiteralPath $peerLock -Raw) -ceq 'sibling' -and
            -not (Test-LcTransactionSucceeded $result)) 'sibling-lock-at-completion-retains-without-restore'
        Assert-That (Test-LaterSessionRefused) 'retained-boundary-refused-by-later-session'
        Remove-Item -LiteralPath $peerLock -Force; Clear-FixtureRetained
        # A later launch observes a peer; the peer changes the settings and has exited before completion. The observed
        # conflict persists: no import, the peer's value is preserved, the session is retained and the verdict fails.
        $txGone = New-FixtureTransaction 'fixture-peer-gone-before-completion'
        $launchesGone = @([pscustomobject]@{ verdict = 'PASS' })
        $global:LcTestGames = @([pscustomobject]@{ Id = 8080 })
        $withheldGone = Get-Refusal { Assert-LcLaunchAvailable $txGone.Scope.Lease $txGone.Journal }
        $launchesGone += [pscustomobject]@{ verdict = 'withheld' }
        $peerChanged = New-RegText 'peer-changed-then-exited' '7' '8' $hex
        $global:LcTestRegistry = $peerChanged; $global:LcTestGames = @()
        $restoresBefore = $global:LcTestRestores
        $result = Complete-LcSessionOwnership $txGone.Journal $txGone.Scope $restore
        Assert-That ($withheldGone -like 'Launch withheld: Kingmaker is running (pid 8080)*' -and $result.Outcome -ceq 'retained' -and
            $result.Reason -like '*host conflict was observed during this session at launch*pid 8080*' -and $global:LcTestRestores -eq $restoresBefore -and
            $global:LcTestRegistry -ceq $peerChanged -and (Test-Retained $txGone) -and (Get-FixtureJson $script:LcJournal).hostConflict.at -ceq 'launch' -and
            (Get-LcSessionVerdict $launchesGone $false $result).ExitCode -eq 1 -and
            (Get-LcSessionVerdict @([pscustomobject]@{ verdict = 'PASS' }) $false $result).ExitCode -eq 1) 'peer-seen-at-launch-gone-by-completion-retained-no-import'
        Assert-That (Test-LaterSessionRefused) 'peer-seen-at-launch-refused-by-later-session'
        Clear-FixtureRetained
        # Completion is the first to observe a peer, which disappears straight afterwards: retained at once, never
        # waited out and imported; all launches passed, yet the verdict fails.
        $txFirst = New-FixtureTransaction 'fixture-peer-first-seen-at-completion'
        $peerChanged = New-RegText 'peer-at-completion' '6' '6' $hex
        $global:LcTestRegistry = $peerChanged
        $global:LcTestTransientPeer = 1
        $restoresBefore = $global:LcTestRestores
        $result = Complete-LcSessionOwnership $txFirst.Journal $txFirst.Scope $restore
        $peerGoneAfter = $global:LcTestTransientPeer -eq 0 -and (Get-LcHostConflicts $txFirst.Journal.leaseRunId).Count -eq 0
        Assert-That ($peerGoneAfter -and $result.Outcome -ceq 'retained' -and $result.Reason -like '*Not at a safe boundary*pid 9090*' -and
            $global:LcTestRestores -eq $restoresBefore -and $global:LcTestRegistry -ceq $peerChanged -and (Test-Retained $txFirst) -and
            (Get-FixtureJson $script:LcJournal).hostConflict.at -ceq 'completion' -and
            (Get-LcSessionVerdict @([pscustomobject]@{ verdict = 'PASS' }, [pscustomobject]@{ verdict = 'PASS' }) $false $result).ExitCode -eq 1) 'peer-first-seen-at-completion-then-gone-retained-no-import'
        # The retained session stays retained after the peer has gone: a second completion attempt still imports nothing.
        $again = Complete-LcSessionOwnership $txFirst.Journal $txFirst.Scope $restore
        Assert-That ($again.Outcome -ceq 'retained' -and $global:LcTestRestores -eq $restoresBefore -and $global:LcTestRegistry -ceq $peerChanged) 'conflict-decision-persists-after-peer-left'
        Clear-FixtureRetained
        $txPv = New-FixtureTransaction 'fixture-peer-before-restore'
        $restoresBefore = $global:LcTestRestores
        $script:LcBackupVerifyHook = { $global:LcTestGames = @([pscustomobject]@{ Id = 6565 }) }
        $result = Complete-LcSessionOwnership $txPv.Journal $txPv.Scope $restore
        $script:LcBackupVerifyHook = $null
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Reason -like '*withheld*pid 6565*' -and $result.Registry -ceq 'withheld' -and $global:LcTestRestores -eq $restoresBefore -and
            $global:LcTestRegistry -ceq $sessionText -and (Test-Retained $txPv)) 'peer-immediately-before-restore-withholds-and-retains'
        Clear-FixtureRetained
        $txFc = New-FixtureTransaction 'fixture-foreign-claim-before-restore'
        $restoresBefore = $global:LcTestRestores
        $script:LcBackupVerifyHook = { [IO.File]::WriteAllText($script:LcLock, "session=another-session`npid=1`nstartedUtc=2000-01-01T00:00:00Z`n") }
        $result = Complete-LcSessionOwnership $txFc.Journal $txFc.Scope $restore
        $script:LcBackupVerifyHook = $null
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Reason -like '*withheld*game-copy lock no longer names this session*' -and $global:LcTestRestores -eq $restoresBefore -and
            (Get-Content -LiteralPath $script:LcLock -Raw) -like 'session=another-session*' -and (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $txFc.Scope.Lease.RunId) 'foreign-claim-before-restore-withholds-and-keeps-it'
        Clear-FixtureRetained
        $txLl = New-FixtureTransaction 'fixture-lease-lost'
        $txLl.Scope.Lease.Stream.Dispose()
        Assert-That ((Get-Refusal { Assert-LcLaunchAvailable $txLl.Scope.Lease $txLl.Journal }) -like '*lease is missing, foreign, closed*') 'launch-withheld-after-lease-handle-lost'
        Assert-That ((Test-LcTransactionSucceeded (Complete-LcSessionOwnership $txLl.Journal $txLl.Scope $restore)) -and (& $clean)) 'lease-handle-loss-still-completes-with-verified-restore'
        $txNb = New-FixtureTransaction 'fixture-no-backup' -NoBackup
        Assert-That ((Get-Refusal { Assert-LcLaunchAvailable $txNb.Scope.Lease $txNb.Journal }) -like '*no registry backup bound to an intake digest*') 'launch-withheld-without-digest-bound-backup'
        $restoresBefore = $global:LcTestRestores
        $result = Complete-LcSessionOwnership $txNb.Journal $txNb.Scope $restore
        Assert-That ((Test-LcTransactionSucceeded $result) -and $result.Registry -ceq 'not-needed' -and $global:LcTestRestores -eq $restoresBefore -and (& $clean)) 'unlaunched-session-without-backup-completes-not-needed'

        # --- missing, changed, unreadable or digestless backup: retained, nothing imported
        $backupCases = @(
            @{ Name = 'missing'; Expect = '*cannot be read*'; Setup = { param($Tx) Remove-Item -LiteralPath $backup -Force } }
            @{ Name = 'changed'; Expect = '*no longer matches the digest recorded at intake*'; Setup = { param($Tx) [IO.File]::WriteAllText($backup, (New-RegText 'tampered' '9' '9' $hex)) } }
            @{ Name = 'unreadable'; Expect = '*cannot be read*'; Setup = { param($Tx) $global:LcTestHold = [IO.File]::Open($backup, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None) } }
            @{ Name = 'digestless'; Expect = '*no digest recorded at intake*'; Setup = { param($Tx) $Tx.Journal.registryBackupSha256 = $null; Save-LcJournal $Tx.Journal } }
        )
        foreach ($case in $backupCases) {
            $tx = New-FixtureTransaction ('fixture-backup-' + $case.Name)
            & $case.Setup $tx
            $restoresBefore = $global:LcTestRestores
            try { $result = Complete-LcSessionOwnership $tx.Journal $tx.Scope $restore }
            finally { if ($null -ne (Get-Variable -Name LcTestHold -Scope Global -ErrorAction SilentlyContinue) -and $null -ne $global:LcTestHold) { $global:LcTestHold.Dispose(); $global:LcTestHold = $null } }
            $journalNow = Get-FixtureJson $script:LcJournal
            Assert-That ($result.Outcome -ceq 'retained' -and $result.Registry -ceq 'refused' -and $result.Reason -like $case.Expect -and $global:LcTestRestores -eq $restoresBefore -and
                $global:LcTestRegistry -ceq $sessionText -and $journalNow.phase -ceq 'retained' -and (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $tx.Scope.Lease.RunId -and
                (Test-LcPrivateLockOwned $tx.Journal.sessionId) -and (Get-FixtureJson $tx.Scope.Lease.StatePath).status -ceq 'RecoveryRequired') ('backup-' + $case.Name + '-retained-no-import')
            Assert-That (Test-LaterSessionRefused) ('backup-' + $case.Name + '-refused-by-later-session')
            Clear-FixtureRetained
        }
        # The backup replaced after its single verified read: the verified bytes are imported and compared.
        $txRv = New-FixtureTransaction 'fixture-backup-replaced-during-verification'
        $script:LcBackupVerifyHook = { [IO.File]::WriteAllText($backup, (New-RegText 'swapped-in' '5' '5' $hex)) }
        $result = Complete-LcSessionOwnership $txRv.Journal $txRv.Scope $restore
        $script:LcBackupVerifyHook = $null
        [IO.File]::WriteAllText($backup, $backupText)
        Assert-That ((Test-LcTransactionSucceeded $result) -and $global:LcTestRegistry -ceq $backupText -and (& $clean)) 'backup-replaced-during-verification-verified-bytes-used'
        # The original backup replaced during the import: the import reads the held verified copy, which denies writes.
        $txRi = New-FixtureTransaction 'fixture-backup-replaced-during-import'
        $global:LcTestCopyWrite = $null
        $replacingRestore = {
            param($Path)
            [IO.File]::WriteAllText($backup, (New-RegText 'replaced-during-import' '5' '5' $hex))
            try { [IO.File]::WriteAllText($Path, 'overwritten'); $global:LcTestCopyWrite = 'written' } catch { $global:LcTestCopyWrite = 'denied' }
            & $global:LcTestBaseRestore $Path
        }
        $result = Complete-LcSessionOwnership $txRi.Journal $txRi.Scope $replacingRestore
        [IO.File]::WriteAllText($backup, $backupText)
        Assert-That ($global:LcTestCopyWrite -ceq 'denied' -and (Test-LcTransactionSucceeded $result) -and $global:LcTestRegistry -ceq $backupText -and (& $clean)) 'verified-copy-held-against-writes-during-import'

        # --- failed import, and a successful import whose readback does not match exactly
        $swapped = New-RegText 'owner' '2' '1' $hex
        $composed = 'caf' + [char]0x00E9; $decomposed = 'cafe' + [char]0x0301
        $importCases = @(
            @{ Name = 'import-throws'; Registry = 'failed'; Expect = '*restoration failed: reg import failed (fixture)*'
                Restore = { param($Path) $global:LcTestRestores++; throw 'reg import failed (fixture)' } }
            @{ Name = 'import-fails-after-delete'; Registry = 'failed'; Expect = '*may be partly restored*'
                Restore = { param($Path) $global:LcTestRestores++; $global:LcTestRegistry = $null; throw 'import failed after the delete (fixture)' } }
            @{ Name = 'readback-mismatch'; Registry = 'unverified'; Expect = '*not verified (mismatch)*'; Verification = 'mismatch'
                Restore = { param($Path) $global:LcTestRestores++; $global:LcTestRegistry = $swapped } }
            @{ Name = 'readback-unicode-spelling'; Registry = 'unverified'; Expect = '*not verified (mismatch)*'; Verification = 'mismatch'; Backup = (New-RegText $composed '1' '2' $hex)
                Restore = { param($Path) $global:LcTestRestores++; $global:LcTestRegistry = New-RegText $decomposed '1' '2' $hex } }
            @{ Name = 'readback-unreadable'; Registry = 'unverified'; Expect = '*not verified (unreadable)*'; Verification = 'unreadable'
                Restore = { param($Path) & $global:LcTestBaseRestore $Path; $global:LcTestExportFailures = 1 } }
            @{ Name = 'readback-absent'; Registry = 'unverified'; Expect = '*not verified (absent)*'; Verification = 'absent'
                Restore = { param($Path) $global:LcTestRestores++; $global:LcTestRegistry = $null } }
        )
        foreach ($case in $importCases) {
            if ($case.ContainsKey('Backup')) { [IO.File]::WriteAllText($backup, $case.Backup) }
            $tx = New-FixtureTransaction ('fixture-' + $case.Name)
            $restoresBefore = $global:LcTestRestores
            $result = Complete-LcSessionOwnership $tx.Journal $tx.Scope $case.Restore
            $verificationOk = -not $case.ContainsKey('Verification') -or ($result.RegistryVerification.status -ceq $case.Verification -and
                ($case.Verification -cne 'mismatch' -or (Test-Path -LiteralPath $result.RegistryVerification.path)))
            Assert-That ($result.Outcome -ceq 'retained' -and $result.Registry -ceq $case.Registry -and $result.Reason -like $case.Expect -and $verificationOk -and
                $global:LcTestRestores -eq $restoresBefore + 1 -and (Test-Retained $tx) -and -not (Test-LcTransactionSucceeded $result)) ($case.Name + '-retained')
            Assert-That (Test-LaterSessionRefused) ($case.Name + '-refused-by-later-session')
            Clear-FixtureRetained
        }

        # --- owner-file verification before release
        $txOc = New-FixtureTransaction 'fixture-owner-changed'
        $global:LcTestSaves = { @('saves\a.zks|10|aa', 'saves\b.zks|21|changed-during-session') }
        $result = Complete-LcSessionOwnership $txOc.Journal $txOc.Scope $restore
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Registry -ceq 'applied' -and $result.Integrity.status -ceq 'changed' -and $result.Reason -like '*not verified unchanged (changed*' -and
            (Test-Retained $txOc)) 'changed-owner-files-retained-after-verified-restore'
        Clear-FixtureRetained
        $txIt = New-FixtureTransaction 'fixture-intake-tampered'
        [IO.File]::AppendAllText($txIt.Journal.intake.savesPath, "saves\injected.zks|1|zz`r`n")
        $result = Complete-LcSessionOwnership $txIt.Journal $txIt.Scope $restore
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Integrity.status -ceq 'unresolved' -and $result.Reason -like '*intake manifest changed*' -and (Test-Retained $txIt)) 'changed-intake-unresolved-retained'
        Clear-FixtureRetained
        $txCa = New-FixtureTransaction 'fixture-competitor-during-verification'
        $global:LcTestCompetitor = $null
        $global:LcTestSaves = { try { [void](Enter-LcRuntimeOwnership 'fixture-competitor'); $global:LcTestCompetitor = 'acquired' } catch { $global:LcTestCompetitor = $_.Exception.Message }; & $defaultSaves }
        $result = Complete-LcSessionOwnership $txCa.Journal $txCa.Scope $restore
        $global:LcTestSaves = $defaultSaves
        Assert-That ($global:LcTestCompetitor -like '*lock already exists*' -and (Test-LcTransactionSucceeded $result) -and (& $clean)) 'competing-acquisition-refused-during-verification'
        $txHb = New-FixtureTransaction 'fixture-host-busy-after-verification'
        $global:LcTestSaves = { $global:LcTestGames = @([pscustomobject]@{ Id = 5151 }); & $defaultSaves }
        $result = Complete-LcSessionOwnership $txHb.Journal $txHb.Scope $restore
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Registry -ceq 'applied' -and $result.Reason -like '*changed after verification*pid 5151*' -and (Test-Retained $txHb)) 'host-busy-after-verification-retained'
        Clear-FixtureRetained
        $txFr = New-FixtureTransaction 'fixture-foreign-claim-before-release'
        $global:LcTestSaves = { [IO.File]::WriteAllText($script:LcLock, "session=another-session`npid=1`nstartedUtc=2000-01-01T00:00:00Z`n"); & $defaultSaves }
        $result = Complete-LcSessionOwnership $txFr.Journal $txFr.Scope $restore
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Reason -like '*game-copy lock no longer names this session*' -and
            (Get-Content -LiteralPath $script:LcLock -Raw) -like 'session=another-session*' -and (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $txFr.Scope.Lease.RunId -and
            (Test-Path -LiteralPath $script:LcJournal)) 'foreign-claim-before-release-retained-and-kept'
        Clear-FixtureRetained
        $txUe = New-FixtureTransaction 'fixture-unexpected-completion-error'
        $script:LcLeaseStateWriter = { param($Lease) throw 'lease record write failed (fixture)' }
        $result = Complete-LcSessionOwnership $txUe.Journal $txUe.Scope $restore
        $script:LcLeaseStateWriter = $saved.Writer
        Assert-That ($result.Outcome -ceq 'retained' -and $result.Reason -like '*Completion stopped unexpectedly: lease record write failed*' -and
            (Get-FixtureJson $script:LcJournal).phase -ceq 'retained' -and (Get-Content -LiteralPath $compatLock -Raw).Trim() -ceq $txUe.Scope.Lease.RunId -and
            (Test-LcPrivateLockOwned $txUe.Journal.sessionId)) 'unexpected-completion-error-retained'
        Assert-That (Test-LaterSessionRefused) 'unexpected-completion-error-refused-by-later-session'
        Clear-FixtureRetained

        # --- exact registry comparison: keys, value names, types and ordered data together, compared ordinally
        $regA = Join-Path $fixture 'reg-a.reg'; $regB = Join-Path $fixture 'reg-b.reg'
        [IO.File]::WriteAllText($regA, (New-RegText 'owner' '1' '2' $hex))
        [IO.File]::WriteAllText($regB, (New-RegText 'owner' '2' '1' $hex))
        Assert-That (-not (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB))) 'swapped-subkey-values-unequal'
        [IO.File]::WriteAllText($regB, (New-RegText 'owner' '1' '2' "04,05,06,\`r`n  01,02,03"))
        Assert-That (-not (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB))) 'reordered-multiline-data-unequal'
        [IO.File]::WriteAllText($regB, (New-RegText 'owner' '1' '2' $hex).Replace("`r`n`r`n", "`r`n"))
        Assert-That (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB)) 'same-settings-equal'
        [IO.File]::WriteAllText($regB, (New-RegText 'owner' '1' '2' "01,02,03,\`r`n  04,05,06").Replace('"layout"=hex:', '"layout"=hex(3):'))
        Assert-That (-not (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB))) 'value-type-difference-unequal'
        [IO.File]::WriteAllText($regA, (New-RegText $composed '1' '2' $hex))
        [IO.File]::WriteAllText($regB, (New-RegText $decomposed '1' '2' $hex))
        Assert-That (-not (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB))) 'unicode-spellings-unequal-ordinally'
        [IO.File]::WriteAllText($regB, (New-RegText $composed '1' '2' $hex), [Text.Encoding]::Unicode)
        Assert-That (Test-LcRegistryEqual (Get-LcRegistryCanonical $regA) (Get-LcRegistryCanonical $regB)) 'utf16-export-equals-same-data'
        # A UTF-16 backup (as reg.exe writes it) read back as the same data verifies end to end.
        [IO.File]::WriteAllText($backup, $backupText, [Text.Encoding]::Unicode)
        $txU16 = New-FixtureTransaction 'fixture-utf16-backup'
        $result = Complete-LcSessionOwnership $txU16.Journal $txU16.Scope $restore
        [IO.File]::WriteAllText($backup, $backupText)
        Assert-That ((Test-LcTransactionSucceeded $result) -and $result.RegistryVerification.status -ceq 'verified' -and (& $clean)) 'utf16-backup-restores-and-verifies'

        # --- session verdict: scenario and restoration reported separately, either failure exits 1
        $okTx = [pscustomobject]@{ Outcome = 'completed'; Registry = 'applied'; Integrity = [ordered]@{ status = 'verified' } }
        $retainedTx = [pscustomobject]@{ Outcome = 'retained'; Registry = 'unverified'; Integrity = $null }
        $passing = @([pscustomobject]@{ verdict = 'PASS' }, [pscustomobject]@{ verdict = 'PASS' })
        $failing = @([pscustomobject]@{ verdict = 'PASS' }, [pscustomobject]@{ verdict = 'FAIL' })
        $withheld = @([pscustomobject]@{ verdict = 'PASS' }, [pscustomobject]@{ verdict = 'withheld' })
        $v = Get-LcSessionVerdict $passing $false $okTx
        Assert-That ($v.Status -ceq 'PASS' -and $v.ExitCode -eq 0 -and $v.ScenarioPassed -and $v.TransactionSucceeded) 'verdict-pass-exits-0'
        $v = Get-LcSessionVerdict $failing $false $okTx
        Assert-That ($v.Status -ceq 'FAIL' -and $v.ExitCode -eq 1 -and -not $v.ScenarioPassed -and $v.TransactionSucceeded) 'verdict-scenario-failure-with-clean-restoration-exits-1'
        $v = Get-LcSessionVerdict $passing $false $retainedTx
        Assert-That ($v.Status -ceq 'integrity-failed' -and $v.ExitCode -eq 1 -and $v.ScenarioPassed -and -not $v.TransactionSucceeded) 'verdict-passing-scenario-cannot-hide-restoration-failure'
        $v = Get-LcSessionVerdict $failing $false $retainedTx
        Assert-That ($v.ExitCode -eq 1 -and -not $v.ScenarioPassed -and -not $v.TransactionSucceeded) 'verdict-both-failures-exit-1'
        Assert-That ((Get-LcSessionVerdict $withheld $false $okTx).ExitCode -eq 1) 'verdict-withheld-launch-exits-1'
        Assert-That ((Get-LcSessionVerdict $passing $true $okTx).Status -ceq 'host-error' -and (Get-LcSessionVerdict $passing $true $okTx).ExitCode -eq 1) 'verdict-host-error-exits-1'
        Assert-That ((Get-LcSessionVerdict @() $false $okTx).ExitCode -eq 1) 'verdict-zero-launches-exits-1'
        Assert-That ((Get-LcSessionVerdict $passing $false $null).ExitCode -eq 1) 'verdict-missing-transaction-result-exits-1'
        $requiredResult = '{"status":"passed","isolationRestored":true,"kmgSuggestionEffects_bound":{"termination":{"step":"2|kmgSuggestionEffects_bound","passed":true,"isolationRestored":true}}}' | ConvertFrom-Json
        $incomplete = '{"status":"passed","isolationRestored":true}' | ConvertFrom-Json
        Assert-That (Test-LcRequiredHarnessObservation $requiredResult 'kmgSuggestionEffects_bound') 'required-observation-exact'
        Assert-That (-not (Test-LcRequiredHarnessObservation $null 'kmgSuggestionEffects_bound')) 'required-observation-missing-result'
        Assert-That (-not (Test-LcRequiredHarnessObservation $incomplete 'kmgSuggestionEffects_bound')) 'required-observation-missing-step'
        $requiredResult.kmgSuggestionEffects_bound.termination.isolationRestored = $false
        Assert-That (-not (Test-LcRequiredHarnessObservation $requiredResult 'kmgSuggestionEffects_bound')) 'required-observation-failed-cleanup'
        Assert-That (& $clean) 'all-fixture-transactions-released'
    }
    finally {
        $script:LcBackupVerifyHook = $null
        $script:LcStateRoot = $saved.State; $script:LcForeignLocks = $saved.Foreign; $script:LcJournal = $saved.Journal
        $script:LcLock = $saved.Lock; $script:LcGameProcessQuery = $saved.Query
        $script:LcSavesManifest = $saved.Saves; $script:LcInstallManifest = $saved.Install
        $script:LcRegistryExport = $saved.Export; $script:LcLeaseStateWriter = $saved.Writer
        Remove-Variable -Name LcTestGames, LcTestTransientPeer, LcTestRestores, LcTestExports, LcTestExportFailures, LcTestSaves, LcTestInstall, LcTestCompetitor, LcTestRegistry,
            LcTestBaseRestore, LcTestRaceLease, LcTestCopyWrite, LcTestHold -Scope Global -ErrorAction SilentlyContinue
    }
}
finally {
    $script:LcCopiesRoot = $savedRoot
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture -Recurse -Force }
}
# The retained coverage of the supported contract: each named scenario must have executed (a skipped loop or an
# aborted section fails here), and a zero-check run is never a pass.
$requiredCoverage = @(
    'normal-completion-verified-and-released', 'normal-completion-lease-records-verdict', 'next-session-after-normal-completion',
    'preexisting-game-process-refused-without-mutation', 'preexisting-shared-lock-refused-without-mutation', 'preexisting-sibling-lock-refused-without-mutation',
    'preexisting-game-copy-lock-refused-without-mutation', 'preexisting-pending-journal-refused-without-mutation', 'preexisting-older-journal-refused-without-mutation',
    'preexisting-legacy-journal-refused-without-mutation', 'preexisting-unreadable-journal-refused-without-mutation', 'preflight-pending-journal-refused',
    'later-launch-withheld-for-game-process', 'later-launch-withheld-for-sibling-lock', 'sibling-lock-at-completion-retains-without-restore',
    'peer-immediately-before-restore-withholds-and-retains', 'peer-seen-at-launch-gone-by-completion-retained-no-import',
    'peer-first-seen-at-completion-then-gone-retained-no-import', 'conflict-decision-persists-after-peer-left',
    'backup-missing-retained-no-import', 'backup-changed-retained-no-import', 'backup-unreadable-retained-no-import', 'backup-digestless-retained-no-import',
    'backup-replaced-during-verification-verified-bytes-used', 'verified-copy-held-against-writes-during-import',
    'import-throws-retained', 'import-fails-after-delete-retained', 'readback-mismatch-retained', 'readback-unicode-spelling-retained',
    'readback-unreadable-retained', 'readback-absent-retained', 'readback-mismatch-refused-by-later-session',
    'swapped-subkey-values-unequal', 'reordered-multiline-data-unequal', 'value-type-difference-unequal', 'unicode-spellings-unequal-ordinally', 'utf16-export-equals-same-data',
    'changed-owner-files-retained-after-verified-restore', 'host-busy-after-verification-retained', 'unexpected-completion-error-retained',
    'verdict-scenario-failure-with-clean-restoration-exits-1', 'verdict-passing-scenario-cannot-hide-restoration-failure', 'verdict-pass-exits-0',
    'required-observation-exact', 'required-observation-missing-result',
    'required-observation-missing-step', 'required-observation-failed-cleanup',
    'suggestion-absent-recipe', 'suggestion-present-recipe', 'suggestion-injected-save-refused',
    'suggestion-parsed-bytes-keep-original-digest', 'suggestion-ignores-replaced-supplied-package',
    'suggestion-sibling-product-drift-refused', 'suggestion-declared-provider-accepted',
    'suggestion-provider-version-refused-with-pinned-dll', 'suggestion-selected-assembly-refused-with-pinned-dll',
    'suggestion-exact-native-loader-cache-accepted', 'suggestion-wrong-native-loader-cache-refused',
    'suggestion-absent-admission-selected', 'suggestion-present-admission-selected', 'suggestion-legacy-absent-refused',
    'suggestion-legacy-present-refused', 'suggestion-unrelated-session-remains-generic',
    'suggestion-self-signed-non-assembly-refused', 'suggestion-harness-artifacts-match-stage-admission', 'suggestion-harness-staged-matching-pair',
    'suggestion-harness-manifest-refused-with-correct-dll', 'suggestion-harness-staged-manifest-refused',
    'suggestion-harness-staged-dll-refused',
    'suggestion-placed-mismatch-refuses-before-launch', 'suggestion-placed-mismatch-restores-complete-previous-mods',
    'suggestion-placed-mismatch-cleans-failed-staging', 'suggestion-placed-matching-set-commits',
    'controlled-provider-listed-rebuild-accepted', 'controlled-provider-repeated-entry-refused', 'controlled-provider-repeated-entry-hides-no-change', 'controlled-provider-added-file-refused', 'controlled-provider-removed-file-refused', 'controlled-provider-other-dll-refused', 'controlled-provider-later-change-refused', 'controlled-provider-unlisted-bytes-refused',
    'controlled-provider-other-file-refused', 'controlled-provider-foreign-origin-refused', 'controlled-provider-inside-the-copy-refused',
    'staging-name-parent-product-refused', 'staging-name-reserved-product-refused', 'staging-name-trailing-dot-product-refused',
    'staging-name-parent-owner-folder-refused', 'staging-name-reserved-owner-folder-refused', 'staging-name-source-escape-refused',
    'staging-name-collision-with-product-refused', 'staging-name-collision-with-harness-refused',
    'staging-name-collision-between-owners-refused', 'staging-name-alternate-product-and-owner-folders-staged',
    'suggestion-pristine-only-settings-refused', 'suggestion-placed-settings-mismatch-refuses',
    'tentacle-mounted-exact-route', 'tentacle-mounted-held-exact-route', 'tentacle-mounted-held-edit-refused', 'tentacle-custom-spells-exact-route', 'tentacle-mounted-edit-refused',
    'tentacle-unknown-release', 'tentacle-wrong-stack',
    'tentacle-selected-0.2.22', 'tentacle-wrong-version-0.2.22', 'tentacle-exact-loaded-0.2.22',
    'tentacle-mvid-refused-0.2.22', 'tentacle-dll-refused-0.2.22', 'tentacle-extra-refused-0.2.22',
    'tentacle-selected-0.2.23', 'tentacle-wrong-version-0.2.23', 'tentacle-exact-loaded-0.2.23',
    'tentacle-mvid-refused-0.2.23', 'tentacle-dll-refused-0.2.23', 'tentacle-extra-refused-0.2.23',
    'tentacle-selected-0.2.30', 'tentacle-wrong-version-0.2.30', 'tentacle-exact-loaded-0.2.30',
    'tentacle-mvid-refused-0.2.30', 'tentacle-dll-refused-0.2.30', 'tentacle-extra-refused-0.2.30',
    'tentacle-selected-0.3.0', 'tentacle-wrong-version-0.3.0', 'tentacle-exact-loaded-0.3.0',
    'tentacle-mvid-refused-0.3.0', 'tentacle-dll-refused-0.3.0', 'tentacle-extra-refused-0.3.0',
    'tentacle-selected-0.3.1', 'tentacle-wrong-version-0.3.1', 'tentacle-exact-loaded-0.3.1',
    'tentacle-mvid-refused-0.3.1', 'tentacle-dll-refused-0.3.1', 'tentacle-extra-refused-0.3.1',
    'tentacle-selected-0.3.2', 'tentacle-wrong-version-0.3.2', 'tentacle-exact-loaded-0.3.2',
    'tentacle-mvid-refused-0.3.2', 'tentacle-dll-refused-0.3.2', 'tentacle-extra-refused-0.3.2',
    'tentacle-selected-0.3.6', 'tentacle-wrong-version-0.3.6', 'tentacle-exact-loaded-0.3.6',
    'tentacle-mvid-refused-0.3.6', 'tentacle-dll-refused-0.3.6', 'tentacle-extra-refused-0.3.6',
    'suggestion-placed-settings-mismatch-restores-and-cleans',
    'suggestion-old-native-observer-refused', 'suggestion-attributed-native-observer-accepted',
    'mods-off-other-mod-refused', 'mods-off-plain-control-accepted', 'mods-off-inactive-provider-accepted', 'mods-off-without-provider-refused',
    'mods-off-with-other-mods-refused', 'mods-off-both-refused', 'mods-off-product-scenario-refused',
    'save-without-product-accepted', 'save-with-product-blueprint-refused', 'save-with-product-type-refused', 'save-ambiguous-refused', 'save-unreadable-refused',
    'written-save-of-passed-launch-accepted', 'written-save-of-failed-launch-refused', 'written-save-of-unknown-origin-refused', 'expected-identity-names-each-mod',
    'all-fixture-transactions-released')
$missing = @($requiredCoverage | Where-Object { -not $ran.Contains($_) })
if ($checks -eq 0 -or $missing.Count) { throw "Loader-compatibility safety checks did not run the required coverage ($checks checks; missing: $($missing -join ', '))." }
if ($failures.Count) { throw "Loader-compatibility safety checks failed ($($failures.Count) of $checks): $($failures -join ', ')" }
Write-Host "Loader-compatibility safety checks: PASS=$checks FAIL=0 (required scenarios $($requiredCoverage.Count) of $($requiredCoverage.Count) executed). Offline fixtures only."
if ($ListChecks) { foreach ($name in $results.Keys) { Write-Host ("{0} {1}" -f $(if ($results[$name]) { 'PASS' } else { 'FAIL' }), $name) } }
