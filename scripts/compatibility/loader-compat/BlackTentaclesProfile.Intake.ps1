# Separate intake for the two Black Tentacles compatibility stacks. No overlay on the
# pristine copy, historical controls or the pinned save-free Suggestion profile.
function Select-LcTentacleRoute($Document, [string]$Loader, [string]$Purpose, [bool]$Suggestion, [string]$MountedVersion) {
    $session = $Document.value
    $mode = [string](Get-LcReportValue $session 'tentacleProfile')
    $name = [string](Get-LcReportValue $session 'name')
    if ($MountedVersion -and ($mode -cne 'paired' -or $MountedVersion -cnotin @('0.2.22','0.2.23','0.2.30','0.3.0','0.3.1','0.3.2','0.3.6'))) {
        throw 'A validated Mounted Combat version requires a pinned paired session.'
    }
    $special = @(Get-LcReportValue $session 'ownerMods') -match '^(KingmakerMountedCombat|CowWithHatsCustomSpellsMod)(@|$)'
    if (-not $mode -and ($Suggestion -or (-not $special -and $name -notmatch '^black-tentacles-(mounted|custom-spells)'))) { return }
    $recipes = @{
        'black-tentacles-custom-spells' = 'ed1e96f85859d1d494c8b01e646e34b7d8da464598baf4af98155cfc241a926f'
        'black-tentacles-mounted' = 'fa2916abf00dfd4c48b7efb9a5b42134c11297e67af5d706cb36f143061370a0'
        'black-tentacles-mounted-real' = 'b82643e71a05032eb2fb967f9bf48533f412b04470427ca937714c69d909eef3'
        'black-tentacles-mounted-controls' = '3ce3bbad678f0ab73f27180bdc3c7bbd9289166ab9b9b1e0d30baf078ec6412d'
        'black-tentacles-mounted-edges' = '77254eecee840747e458024e0dcbbdf3fa750f2319509b7e8b56f11721b37c18'
        'black-tentacles-mounted-delay' = '21bc8fd3b2d04e3ac64046fefdf455de5762dfe73ab7d482c2fed72953ce7b83'
        'black-tentacles-mounted-ordinary' = 'd6f8675aa492237232a08d262669c6223b79438e410116fff618b1c3f2f293ce'
        'black-tentacles-mounted-held' = 'bbd3da3897b3dbd7cee1e95f9120e69aed46ccb1155aba173a3f20e835b91ad6'
        'black-tentacles-mounted-guard' = '1d71a776c6b37012411988d8e66b6d82702df4f3ab772647a1fc2c5d03fd188d'
        'black-tentacles-mounted-persistence' = '3528f0154332c2b5e26bf28765747c8dd3b5c494c05278c187dd6df147f5ccf6'
    }
    if ($Suggestion -or $Loader -cne 'umm-0.31.1' -or $Purpose -cnotmatch '^bt-fix-[0-9]+$' -or
        $mode -cnotin @('paired','expanded') -or -not $recipes.ContainsKey($name) -or
        $Document.recipeSha256 -cne $recipes[$name]) {
        throw 'Black Tentacles requires a pinned recipe, UMM 0.31.1 and an isolated development candidate.'
    }
    # Unversioned historical commands retain their original provider.
    if ($MountedVersion -ceq '0.2.23') { return 'paired-023' }
    if ($MountedVersion -ceq '0.2.30') { return 'paired-030' }
    if ($MountedVersion -ceq '0.3.0') { return 'paired-0300' }
    if ($MountedVersion -ceq '0.3.1') { return 'paired-0301' }
    if ($MountedVersion -ceq '0.3.2') { return 'paired-0302' }
    if ($MountedVersion -ceq '0.3.6') { return 'paired-0306' }
    return $mode
}

# The separate worktree is only for focused mounted follow-ups. The ordinary
# admission process still verifies the common repository, exact package path,
# receipt, clean producer, stamped DLL and current material inputs there.
function Assert-LcTentacleProducer([string]$Root, [string]$Mode, [string]$Name) {
    if ($Root -and ($Mode -cnotin @('paired','paired-023','paired-030','paired-0300','paired-0301','paired-0302','paired-0306') -or $Name -cnotin @(
        'black-tentacles-mounted-delay', 'black-tentacles-mounted-ordinary', 'black-tentacles-mounted-persistence', 'black-tentacles-mounted-held', 'black-tentacles-mounted-guard'))) {
        throw 'A separate tentacle producer requires a pinned mounted follow-up.'
    }
}

function Get-LcTentaclePins([string]$Mode) {
    # KMC release diagnostics. CowWithHat is an unmodified source build of
    # d26793c14957db6fe947986730f4143b5a84a818, including the original settings.
    $pins = @(
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.2.22'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = 'acbd9213fafbfba014a19d7ba6963859c1d7fe0ec3dd34b67247d3a05f97169d'
            expectedSha256 = 'ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074'
            expectedContentSha256 = '04e6e8d877e148599ad94add43148ed2b9fe4f20fd17d54ebcf8b3868b96a4f1'
            mvid = '9b0077eb-746e-4079-a63f-c25a2e83e425'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.2.23'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = 'ede24f8442d26dc7d45fb5713927b3efaeab9494834adf9e6b844cdcfb8b1927'
            expectedSha256 = 'acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4'
            expectedContentSha256 = '56118ea7b2aced7709cb1f09640cb30e329073fd35d8e2d2ef2708e3490b62c0'
            mvid = '7448bb59-0547-44f0-97bd-6337f4724192'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.2.30'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = 'daead91dd68c6c3d801f3928fe1d719828c0468fcf553259108cd8d643ee9f8e'
            expectedSha256 = '0476006a9c70ab555278b880af0057006f323c151d94b13a71d53fe16d966483'
            expectedContentSha256 = '8f5a86844d0fd49f6421efd75d2fdb1d02eb03c5cf5ed91a49eab642cc846a02'
            mvid = 'c1f75a6e-4e34-4aa9-a70d-d6dd57594118'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.3.0'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = '0b00ec1acef8b445174251ed8e5f1d45784f080670911d7f8dae3858fe30677a'
            expectedSha256 = '8b6c505bce3328aa8aef927f3d3330b34a5a0f528727d2447811784c19d401eb'
            expectedContentSha256 = 'a86140a865b0e2fe4c2af92c5dc13375af30c601d4c0703bb73f42537fc96fb6'
            mvid = 'ae5b981a-883e-459e-ab72-0dedb5e0dc8f'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.3.1'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = '0ef888104c471b506b85429dcfaeaa505b0b91300f5272e57ed87f7052279c01'
            expectedSha256 = 'a5d97f37ae1a6a54e6be0ddfc9d65a162e6ab7ea9ff28bd1ee8fc90f45e1bc62'
            expectedContentSha256 = '278fa74c91c82985e088db1ca9bd5c0f2e0854e8bda75d080abb49d81d5da0dd'
            mvid = '7b8bf518-9cc0-43b3-b0a3-401e90d6895d'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.3.2'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = '42303a1e68e5ad0bc50d003996d1d91ffa74fb68c7c29d65e62743211432de86'
            expectedSha256 = '0df73da11f0d3701ff603f766b53e831a3a92c8c102020a95e324250a5e3038c'
            expectedContentSha256 = 'b0d19ad02ad9947ddbc70e74b2820d7c9ac62a5eb5af7664a12e68073058105c'
            mvid = '8ebb961f-1167-4680-8a49-3b3726f0ebd2'
        }
        [ordered]@{
            id = 'KingmakerMountedCombat'
            version = '0.3.6'
            destinationName = 'KingmakerMountedCombat'
            assemblyFile = 'KingmakerMountedCombat.dll'
            entryMethod = 'KingmakerMountedCombat.Main.Load'
            referenceManifestSha256 = '60e79ab41af229cd0b26759cc7338bbe0357f22929a1a434d8cb0cc53f5c5a08'
            expectedSha256 = 'bbf72e7097b6da15efea35a93fadd01b9cc74eba443a4d94f297d8c9dc403148'
            expectedContentSha256 = '0c18b9f1d0bc77a4c4e3a20206f794ef72138060a67ec9e61ec7adb354ff89ae'
            mvid = '43003765-1454-41ad-b25b-5bcdef6d2ec3'
        }
        [ordered]@{
            id = 'CallOfTheWild'
            version = '1.14.4c-2.1'
            destinationName = 'CallOfTheWild'
            assemblyFile = 'CallOfTheWild.dll'
            entryMethod = 'CallOfTheWild.Main.Load'
            referenceManifestSha256 = '32c0bc48c26eb22787e99fb1eb86d074df2cd7dcfe4804ce8eb381a3a589d44d'
            expectedSha256 = '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915'
            expectedContentSha256 = '30080426dbe1499964f0f37eba33248fcf9e4b3dd30fe391086213988a53e050'
            mvid = '8caab254-aacf-4811-8093-44b9184e6e53'
        }
        [ordered]@{
            id = 'CowWithHatsCustomSpellsMod'
            version = '1.4.8b'
            destinationName = 'CowWithHatsCustomSpellsMod'
            assemblyFile = 'CowWithHatsCustomSpellsMod.dll'
            entryMethod = 'CowWithHatsCustomSpellsMod.Main.Load'
            referenceManifestSha256 = '2b1e441a9476bc2d7a957b52922af2be97d055b281cb9865567d11411032286c'
            expectedSha256 = '371dac8f68b1d02e2a6976510d607c785896a8a707f4ecae7c90e0768268a70e'
            expectedContentSha256 = '397aa93dc2bdd950819b53af2323efa755f57acb8c25d7d840e3fefe59e84efc'
            mvid = '82928974-c9b4-4188-b8d7-d7d61d760345'
        }
    )
    if ($Mode -ceq 'paired') { return $pins[0] }
    if ($Mode -ceq 'paired-023') { return $pins[1] }
    if ($Mode -ceq 'paired-030') { return $pins[2] }
    if ($Mode -ceq 'paired-0300') { return $pins[3] }
    if ($Mode -ceq 'paired-0301') { return $pins[4] }
    if ($Mode -ceq 'paired-0302') { return $pins[5] }
    if ($Mode -ceq 'paired-0306') { return $pins[6] }
    if ($Mode -ceq 'expanded') { return $pins[7..8] }
    throw 'Unknown tentacle profile.'
}

function Assert-LcTentacleTree([string]$Directory) {
    if ((Get-Item -LiteralPath $Directory -Force -ErrorAction Stop).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw 'Linked tentacle reference directory.'
    }
    foreach ($child in Get-ChildItem -LiteralPath $Directory -Force -ErrorAction Stop) {
        if ($child.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked tentacle reference.' }
        if ($child.PSIsContainer) { Assert-LcTentacleTree $child.FullName }
    }
}

function Resolve-LcTentacleIntake([string]$Mode, $Admitted, [string]$Harness, [string]$RepositoryRoot) {
    $providers = @(Get-LcTentaclePins $Mode)
    if ($Admitted.admissionMode -cne 'development' -or (Get-LcSha256 $Admitted.privateCopy) -cne $Admitted.packageSha256) {
        throw 'Black Tentacles development candidate admission differs.'
    }
    $root = if ($Mode -cmatch '^paired-(023|030|0300|0301|0302|0306)$') {
        Join-Path $script:LcLabRoot "private\black-tentacles\mounted-$($Matches[1])\reference\paired"
    } else { Join-Path $script:LcLabRoot "private\black-tentacles\playtest-r2\reference\$Mode" }
    $mods = Join-Path $root 'Mods'
    Assert-LcTentacleTree $root
    $entries = @(Get-ChildItem -LiteralPath $mods -Force)
    if ($entries.Count -ne $providers.Count) { throw 'Unexpected tentacle provider count.' }
    foreach ($provider in $providers) {
        $provider.reference = Assert-LcSuggestionProviderArtifact $mods $provider
    }
    $receipt = [ordered]@{
        dllSha256 = Get-LcSha256 (Join-Path $Harness 'KmgLoaderCompatHarness.dll')
        manifestSha256 = Get-LcSha256 (Join-Path $RepositoryRoot 'tools\LoaderCompatHarness\Info.json')
    }
    [void](Assert-LcSuggestionHarnessFiles $Harness $receipt)
    return [ordered]@{ mode=$Mode; root=$root; providers=$providers; harness=$receipt }
}

function Read-LcTentacleLoadedProviders($Identity, $Intake, [string]$ModsRoot) {
    $expected = @('KingmakerGunslinger','KmgLoaderCompatHarness') + @($Intake.providers | ForEach-Object { $_.id })
    $entries = $Identity.modEntries
    if (@($entries).Count -ne $expected.Count) { throw 'Unexpected in-process mod count.' }
    foreach ($id in $expected) {
        $matching = @($entries | Where-Object { $_.id -ceq $id -and $_.active -and $_.loaded -and -not $_.errorOnLoading })
        if ($matching.Count -ne 1) { throw "Missing or inactive mod: $id." }
        if ($id -ceq 'KmgLoaderCompatHarness' -and $matching[0].assembly.sha256 -cne $Intake.harness.dllSha256) {
            throw 'Black Tentacles in-process harness differs.'
        }
    }
    foreach ($row in (Read-LcSuggestionLoadedProviders $Identity $Intake $ModsRoot)) {
        $pin = $Intake.providers | Where-Object { $_.id -ceq $row.id }
        if ($row.mvid -cne $pin.mvid) { throw "Unexpected module identity: $($row.id)." }
        $row
    }
}
