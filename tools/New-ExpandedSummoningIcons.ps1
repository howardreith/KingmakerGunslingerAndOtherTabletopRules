[CmdletBinding()]
param(
    [switch]$VerifyOnly,
    [string[]]$OnlyKeys = @()
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $root 'assets-source\original-icons\expanded-summoning'
$promptPath = Join-Path $sourceRoot 'prompts\icon-prompts.json'
$outputRoot = Join-Path $root 'assets\game\icons\expanded-summoning'
$provenancePath = Join-Path $sourceRoot 'icon-manifest.json'
$runtimePath = Join-Path $outputRoot 'icon-manifest.json'
$blueprintPath = Join-Path $root 'blueprints\blueprints.json'

Add-Type -AssemblyName System.Drawing

function Write-LfText([string]$Path, [string]$Text) {
    $body = $Text.Replace("`r`n", "`n")
    if (-not $body.EndsWith("`n")) { $body += "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding $false))
}

function Write-LfJsonIndent2([string]$Path, [object]$Value, [int]$Depth) {
    # The checked-in authoring manifest uses the same stable two-space JSON
    # format as the Python identity ledger. Windows PowerShell's formatter
    # otherwise rewrites every protected row with alignment whitespace when a
    # sparse worktree appends one icon. Python is already a repository build
    # prerequisite; use it only as the deterministic JSON formatter here.
    $temporary = Join-Path ([IO.Path]::GetTempPath()) `
        ('kmg-icon-json-' + [Guid]::NewGuid().ToString('N') + '.json')
    try {
        Write-LfText $temporary ($Value | ConvertTo-Json -Depth $Depth -Compress)
        $program = @'
import json, sys
with open(sys.argv[1], 'r', encoding='utf-8') as source:
    value = json.load(source)
with open(sys.argv[2], 'w', encoding='utf-8', newline='\n') as target:
    target.write(json.dumps(value, indent=2, ensure_ascii=False) + '\n')
'@
        & python -B -c $program $temporary $Path
        if ($LASTEXITCODE -ne 0) {
            throw "Stable icon JSON formatting failed: $Path."
        }
    }
    finally {
        if (Test-Path -LiteralPath $temporary) {
            Remove-Item -LiteralPath $temporary -Force
        }
    }
}

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Convert-KeyToToken([string]$Key) {
    $result = ''
    foreach ($part in $Key.Split('-')) {
        if ($part.Length -gt 0) {
            $result += $part.Substring(0, 1).ToUpperInvariant() + $part.Substring(1)
        }
    }
    return $result
}

function Get-Consumers([string]$Key, [object[]]$Entries) {
    if ($Key -ceq 'lullaby') {
        return @('KMG.Summoning.FeyCelestial.LillendAzata.Lullaby', 'KMG.Summoning.FeyCelestial.LillendAzata.LullabyBuff')
    }
    if ($Key -ceq 'trumpet-blast') {
        return @('KMG.Summoning.OutsiderCelestial.TrumpetArchon.TrumpetBlast', 'KMG.Summoning.OutsiderCelestial.TrumpetArchon.TrumpetParalyzed')
    }
    if ($Key -ceq 'remove-stirge') {
        return @('KMG.Summoning.Special.Stirge.Remove')
    }
    $token = Convert-KeyToToken $Key
    $matches = @($Entries | Where-Object {
        $_.status -eq 'active' -and ($_.symbol -like "KMG.Summoning.Unit.$token" -or
            $_.symbol -like "KMG.Summoning.Natural.$token.UnitType" -or
            $_.symbol -like "KMG.Summoning.Ability.*.$token.*" -or
            $_.symbol -like "KMG.Summoning.NativeOption.*.$token.*")
    } | ForEach-Object { $_.symbol })
    if ($Key -ceq 'constrictor-snake') {
        $matches += 'KMG.Summoning.Special.ConstrictorSnake.CombatTraits'
    }
    if ($Key -ceq 'salamander') {
        $matches += 'KMG.Summoning.Special.Salamander.CombatTraits'
        $matches += 'KMG.Summoning.Special.Salamander.UnitType'
    }
    if ($Key -cin @('hill-giant','stone-giant','fire-giant')) {
        $giantTypes = @{ 'hill-giant' = 'HillUnitType'; 'stone-giant' = 'StoneUnitType'; 'fire-giant' = 'FireUnitType' }
        $matches += 'KMG.Summoning.Giant.' + $giantTypes[$Key]
    }
    return @($matches | Sort-Object -Unique)
}

function Assert-MeaningfulImage([string]$Path, [int]$ExpectedWidth, [int]$ExpectedHeight) {
    $image = [System.Drawing.Bitmap]::FromFile($Path)
    try {
        if ($image.Width -ne $ExpectedWidth -or $image.Height -ne $ExpectedHeight) {
            throw "Unexpected dimensions for ${Path}: $($image.Width)x$($image.Height)."
        }
        $colors = New-Object 'System.Collections.Generic.HashSet[int]'
        $visible = 0
        $white = 0
        $lumaSum = 0.0
        $lumaSquareSum = 0.0
        for ($y = 0; $y -lt $image.Height; $y += 2) {
            for ($x = 0; $x -lt $image.Width; $x += 2) {
                $pixel = $image.GetPixel($x, $y)
                [void]$colors.Add($pixel.ToArgb())
                if ($pixel.A -gt 8) { $visible++ }
                if ($pixel.A -gt 248 -and $pixel.R -gt 248 -and $pixel.G -gt 248 -and $pixel.B -gt 248) { $white++ }
                $luma = (0.2126 * $pixel.R) + (0.7152 * $pixel.G) + (0.0722 * $pixel.B)
                $lumaSum += $luma
                $lumaSquareSum += $luma * $luma
            }
        }
        $samples = [Math]::Ceiling($image.Width / 2.0) * [Math]::Ceiling($image.Height / 2.0)
        $variance = ($lumaSquareSum / $samples) - [Math]::Pow($lumaSum / $samples, 2)
        if ($visible -lt ($samples * 0.25) -or $white -gt ($samples * 0.95) -or
            $colors.Count -lt 128 -or $variance -lt 80.0) {
            throw "Blank, uniform, transparent, or all-white icon rejected: $Path."
        }
    }
    finally { $image.Dispose() }
}

$prompts = Get-Content -LiteralPath $promptPath -Raw | ConvertFrom-Json
$icons = @($prompts.icons)
if ($prompts.schemaVersion -ne 1 -or $icons.Count -lt 92 -or
    @($icons.key | Sort-Object -Unique).Count -ne $icons.Count) {
    throw 'Expanded Summoning prompt catalog lacks its protected unique baseline.'
}
if (@($OnlyKeys | Sort-Object -Unique).Count -ne $OnlyKeys.Count -or
    @($OnlyKeys | Where-Object { @($icons.key) -cnotcontains $_ }).Count -ne 0) {
    throw 'OnlyKeys must name distinct manifest concepts.'
}
$blueprints = (Get-Content -LiteralPath $blueprintPath -Raw | ConvertFrom-Json).entries
$existingProvenanceRows = @{}
$existingRuntimeRows = @{}
if ($OnlyKeys.Count -gt 0 -and
    (Test-Path -LiteralPath $provenancePath) -and
    (Test-Path -LiteralPath $runtimePath)) {
    $existingProvenance = Get-Content -LiteralPath $provenancePath -Raw |
        ConvertFrom-Json
    $existingRuntime = Get-Content -LiteralPath $runtimePath -Raw |
        ConvertFrom-Json
    foreach ($row in @($existingProvenance.icons)) {
        $existingProvenanceRows[[string]$row.key] = $row
    }
    foreach ($row in @($existingRuntime.icons)) {
        $existingRuntimeRows[[string]$row.key] = $row
    }
}
$catalogKeys = @('redcap','axiomite','soul-eater','bogeyman','movanic-deva','frost-giant','thanadaemon')
$preservedKeys = @('mite','manticore','nereid','hamadryad')
# Selected revisions. Originals stay in sources/ byte for byte; EDIT.md owns
# each revision's prompt, provenance and approval status. Horse is admitted
# only to the owner-requested development review, with acceptance pending.
$editedSources = @{
    'dire-rat' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/dire-rat/dire-rat.png'; size = 920 }
    # Cleanup iteration 2: owner-requested painted replacement, admitted only
    # to the development candidate; aesthetic approval remains pending.
    'horse' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/horse/horse.png'; size = 1254 }
    # Cleanup follow-up: owner-requested painted replacements for the two
    # remaining procedural busts the owner named; approval remains pending.
    'pony' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/pony/pony.png'; size = 1254 }
    'cyclops' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/cyclops/cyclops.png'; size = 1254 }
    # Summon portrait repair: supplied painted replacements for the 27 remaining
    # procedural renders. Development review only; owner acceptance is pending.
    'ape' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/ape/ape.png'; size = 1254 }
    'dire-ape' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/dire-ape/dire-ape.png'; size = 1254 }
    'dire-crocodile' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/dire-crocodile/dire-crocodile.png'; size = 1254 }
    'dust-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/dust-mephit/dust-mephit.png'; size = 1254 }
    'fire-beetle' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/fire-beetle/fire-beetle.png'; size = 1254 }
    'giant-ant-drone' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-ant-drone/giant-ant-drone.png'; size = 1254 }
    'giant-ant-soldier' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-ant-soldier/giant-ant-soldier.png'; size = 1254 }
    'giant-ant-worker' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-ant-worker/giant-ant-worker.png'; size = 1254 }
    'giant-crab' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-crab/giant-crab.png'; size = 1254 }
    'giant-flytrap' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-flytrap/giant-flytrap.png'; size = 1254 }
    'giant-scorpion' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-scorpion/giant-scorpion.png'; size = 1254 }
    'giant-stag-beetle' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/giant-stag-beetle/giant-stag-beetle.png'; size = 1254 }
    'girallon' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/girallon/girallon.png'; size = 1254 }
    'glabrezu' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/glabrezu/glabrezu.png'; size = 1254 }
    'ice-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/ice-mephit/ice-mephit.png'; size = 1254 }
    'magma-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/magma-mephit/magma-mephit.png'; size = 1254 }
    'nalfeshnee' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/nalfeshnee/nalfeshnee.png'; size = 1254 }
    'ooze-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/ooze-mephit/ooze-mephit.png'; size = 1254 }
    'owlbear' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/owlbear/owlbear.png'; size = 1254 }
    'purple-worm' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/purple-worm/purple-worm.png'; size = 1254 }
    'salt-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/salt-mephit/salt-mephit.png'; size = 1254 }
    'shadow-mastiff' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/shadow-mastiff/shadow-mastiff.png'; size = 1254 }
    'shambling-mound' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/shambling-mound/shambling-mound.png'; size = 1254 }
    'steam-mephit' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/steam-mephit/steam-mephit.png'; size = 1254 }
    'tiger' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/tiger/tiger.png'; size = 1254 }
    'vrock' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/vrock/vrock.png'; size = 1254 }
    'xill' = @{ path = 'assets-source/original-icons/expanded-summoning/edits/xill/xill.png'; size = 1254 }
}

if (-not $VerifyOnly -and -not (Test-Path -LiteralPath $outputRoot)) {
    New-Item -ItemType Directory -Path $outputRoot | Out-Null
}

$provenanceRows = @()
$runtimeRows = @()
foreach ($icon in $icons) {
    $key = [string]$icon.key
    $sourceRelative = "assets-source/original-icons/expanded-summoning/sources/$key.png"
    $outputRelative = "assets/game/icons/expanded-summoning/$key.png"
    $source = Join-Path $root ($sourceRelative.Replace('/', '\'))
    $output = Join-Path $root ($outputRelative.Replace('/', '\'))
    # A sparse release worktree intentionally omits the 300+ MiB protected
    # source archive. A selected append may reuse an unchanged manifest row
    # only when its existing runtime export still matches that row exactly.
    # Full exports and VerifyOnly retain the strict all-source requirement.
    if ($OnlyKeys.Count -gt 0 -and $OnlyKeys -cnotcontains $key) {
        $oldProvenance = $existingProvenanceRows[$key]
        $oldRuntime = $existingRuntimeRows[$key]
        if ($null -eq $oldProvenance -or $null -eq $oldRuntime -or
            -not (Test-Path -LiteralPath $output) -or
            (Get-Sha256 $output) -cne [string]$oldRuntime.sha256) {
            throw "Sparse selected export cannot verify unchanged icon: $key."
        }
        # An available protected source is verified at its recorded path
        # (which may be an approved edit), but its consumer/provenance row
        # belongs to that export. A selected append must not regenerate it
        # from a newer blueprint ledger merely because the source is present.
        $protectedSource = Join-Path $root ([string]$oldProvenance.sourceFile).Replace('/', '\')
        if ((Test-Path -LiteralPath $protectedSource) -and
            (Get-Sha256 $protectedSource) -cne [string]$oldProvenance.sourceSha256) {
            throw "Selected export found changed protected source: $key."
        }
        Assert-MeaningfulImage $output 128 128
        $provenanceRows += $oldProvenance
        $runtimeRows += $oldRuntime
        continue
    }
    if (-not (Test-Path -LiteralPath $source)) { throw "Missing source icon: $key." }
    Assert-MeaningfulImage $source 1254 1254
    $originalRelative = $null
    $originalHash = $null
    if ($editedSources.ContainsKey($key)) {
        $originalRelative = $sourceRelative
        $originalHash = Get-Sha256 $source
        $sourceRelative = [string]$editedSources[$key].path
        $source = Join-Path $root ($sourceRelative.Replace('/', '\'))
        if (-not (Test-Path -LiteralPath $source)) { throw "Missing edited source icon: $key." }
        Assert-MeaningfulImage $source $editedSources[$key].size $editedSources[$key].size
    }
    if (-not $VerifyOnly -and ($OnlyKeys.Count -eq 0 -or $OnlyKeys -ccontains $key)) {
        $inputImage = [System.Drawing.Image]::FromFile($source)
        try {
            $bitmap = New-Object System.Drawing.Bitmap 128, 128, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
                try {
                    $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
                    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                    $graphics.DrawImage($inputImage, 0, 0, 128, 128)
                }
                finally { $graphics.Dispose() }
                $bitmap.Save($output, [System.Drawing.Imaging.ImageFormat]::Png)
            }
            finally { $bitmap.Dispose() }
        }
        finally { $inputImage.Dispose() }
    }
    if (-not (Test-Path -LiteralPath $output)) { throw "Missing production icon: $key." }
    Assert-MeaningfulImage $output 128 128
    $scope = if ($catalogKeys -contains $key) { 'split-native' } elseif ($preservedKeys -contains $key) { 'preserved-native' } else { 'kmg-catalog' }
    $consumers = @(Get-Consumers $key $blueprints)
    $sourceHash = Get-Sha256 $source
    $outputHash = Get-Sha256 $output
    $provenanceRow = [ordered]@{
        key = $key; displayName = [string]$icon.displayName; sourceFile = $sourceRelative
        productionFile = $outputRelative; sourceSha256 = $sourceHash
        outputSha256 = $outputHash; width = 128; height = 128; format = 'RGBA PNG'
        scope = $scope; blueprintSymbols = $consumers
    }
    if ($originalRelative) {
        $provenanceRow.originalSourceFile = $originalRelative
        $provenanceRow.originalSourceSha256 = $originalHash
    }
    $provenanceRows += $provenanceRow
    $runtimeRows += [ordered]@{
        key = $key; file = "$key.png"; sha256 = $outputHash
        width = 128; height = 128; format = 'RGBA PNG'; scope = $scope
    }
}

$duplicateHashes = @($runtimeRows | Group-Object { $_.sha256 } | Where-Object Count -gt 1)
if ($duplicateHashes.Count -ne 0) { throw 'Unrelated icon concepts have duplicate production hashes.' }
$actualOutputs = @(Get-ChildItem -LiteralPath $outputRoot -File -Filter '*.png' | ForEach-Object BaseName | Sort-Object)
$expectedOutputs = @($icons.key | Sort-Object)
if (@(Compare-Object $expectedOutputs $actualOutputs).Count -ne 0) {
    throw 'Production icon directory contains a missing or unmanifested PNG.'
}

$provenance = [ordered]@{
    schemaVersion = 1; provenance = 'Project-owned original artwork: 77 AI-assisted roster-mission concepts, Phase 1 procedural Blender additions (all since replaced in production by original paintings recorded per row, their renders preserved under sources/), Phase 2 original creature/action paintings, and Sprint 24 original theropod paintings; no copied game or third-party pixels.'
    generator = 'tools/New-ExpandedSummoningIcons.ps1'; count = $icons.Count; icons = $provenanceRows
}
$runtime = [ordered]@{
    schemaVersion = 1; count = $icons.Count; icons = $runtimeRows
}
if (-not $VerifyOnly) {
    # LF, because .gitattributes declares both manifests LF and the icon
    # catalog pins the authoring one. Set-Content would write CRLF and the
    # pin would then only ever match this machine.
    Write-LfJsonIndent2 $provenancePath $provenance 12
    Write-LfText $runtimePath ($runtime | ConvertTo-Json -Depth 8)
} else {
    if (-not (Test-Path $provenancePath) -or -not (Test-Path $runtimePath)) { throw 'Icon manifests are missing.' }
    $checkedRuntime = Get-Content -LiteralPath $runtimePath -Raw | ConvertFrom-Json
    if ($checkedRuntime.count -ne $icons.Count -or
        @($checkedRuntime.icons).Count -ne $icons.Count) {
        throw 'Runtime manifest concept count is stale.'
    }
    if (@($checkedRuntime.icons.key | Sort-Object -Unique).Count -ne $icons.Count) {
        throw 'Runtime manifest repeats a concept and so lacks another.'
    }
    foreach ($row in $checkedRuntime.icons) {
        $match = @($runtimeRows | Where-Object key -eq $row.key)
        if ($match.Count -ne 1 -or $match[0].sha256 -ne $row.sha256) { throw "Runtime manifest is stale for $($row.key)." }
    }
    # A selected export keeps the other rows as they were recorded, so a row
    # exported before its blueprints were registered stays without consumers.
    # Nalfeshnee shipped that way. Compare every recorded authoring row with
    # the row the current sources and the active ledger require.
    $checkedProvenance = Get-Content -LiteralPath $provenancePath -Raw | ConvertFrom-Json
    if ($checkedProvenance.count -ne $icons.Count -or
        @($checkedProvenance.icons).Count -ne $icons.Count) {
        throw 'Authoring manifest concept count is stale.'
    }
    foreach ($row in $provenanceRows) {
        $match = @($checkedProvenance.icons | Where-Object key -eq $row.key)
        if ($match.Count -ne 1) { throw "Authoring manifest lacks one row for $($row.key)." }
        foreach ($field in @('sourceFile', 'sourceSha256', 'originalSourceFile', 'originalSourceSha256',
            'productionFile', 'outputSha256', 'scope')) {
            if ([string]$match[0].$field -cne [string]$row.$field) {
                throw "Authoring manifest is stale for $($row.key): $field."
            }
        }
        $required = @(Get-Consumers ([string]$row.key) $blueprints)
        $recorded = @($match[0].blueprintSymbols)
        if (($recorded -join "`n") -cne ($required -join "`n")) {
            throw "Authoring manifest consumers are stale for $($row.key): $($recorded.Count) recorded, $($required.Count) required."
        }
    }
}

Write-Host "Expanded Summoning icons PASS: $($icons.Count) distinct sources and $($icons.Count) distinct 128x128 RGBA outputs."
