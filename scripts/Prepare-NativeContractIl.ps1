[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$AssemblyPath,

    [string]$IldasmPath = "${env:ProgramFiles(x86)}\Microsoft SDKs\Windows\v10.0A\bin\NETFX 4.7.2 Tools\ildasm.exe"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$destination = Join-Path $repository 'artifacts\native-contract-il'
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$staging = $null
$lock = $null

function Assert-Sha256 {
    param([string]$Path, [string]$Expected, [string]$Description)

    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    if ($actual -ine $Expected) {
        throw "$Description SHA-256 mismatch at '$Path'. Expected $Expected, found $actual."
    }
}

function Publish-File {
    param([string]$From, [string]$To)

    if ([IO.File]::Exists($To)) {
        [IO.File]::Replace($From, $To, [NullString]::Value)
    } else {
        [IO.File]::Move($From, $To)
    }
}

try {
    $pinPath = Join-Path $PSScriptRoot 'native-contract-il.pins'
    $pinLines = [IO.File]::ReadAllLines($pinPath, $utf8)
    $pins = ConvertFrom-StringData -StringData ($pinLines -join [Environment]::NewLine)
    if ($pins.format -cne '1' -or
        $pins.outputSha256 -cnotmatch '\A[0-9a-f]{64}\z' -or
        $pins.ildasmOptions -cne '/text /utf8 /nobar /out=Assembly-CSharp.il') {
        throw "Unsupported recipe in '$pinPath'."
    }

    $assembly = (Resolve-Path -LiteralPath $AssemblyPath).ProviderPath
    $ildasm = (Resolve-Path -LiteralPath $IldasmPath).ProviderPath
    Assert-Sha256 $assembly $pins.assemblySha256 "Kingmaker $($pins.gameVersion) Assembly-CSharp.dll"
    Assert-Sha256 $ildasm $pins.ildasmSha256 "Windows SDK Ildasm $($pins.ildasmVersion)"

    [void][IO.Directory]::CreateDirectory($destination)
    $lock = [IO.File]::Open((Join-Path $destination 'prepare.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
    $staging = Join-Path $destination ('stage-' + [Guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($staging)
    $options = $pins.ildasmOptions -split ' '
    Push-Location -LiteralPath $staging
    try {
        & $ildasm $assembly @options *> (Join-Path $staging 'ildasm.log')
        if ($LASTEXITCODE -ne 0) {
            throw "Ildasm exited with code $LASTEXITCODE for '$assembly'."
        }
    } finally {
        Pop-Location
    }
    Assert-Sha256 $assembly $pins.assemblySha256 'Source assembly after generation'
    Assert-Sha256 $ildasm $pins.ildasmSha256 'Ildasm after generation'

    $raw = [IO.File]::ReadAllText((Join-Path $staging 'Assembly-CSharp.il'), $utf8)
    if (!$raw.Contains(".assembly 'Assembly-CSharp'") -or
        !$raw.Contains("// MVID: {$($pins.assemblyMvid)}") -or
        !$raw.Contains('// *********** DISASSEMBLY COMPLETE ***********************')) {
        throw 'Ildasm output lacks the supported assembly name, MVID or completion marker.'
    }
    # Ildasm prints the address of its process mapping, which varies across runs.
    $normalized = [regex]::Replace($raw, '(?m)^// Image base: 0x[0-9a-fA-F]+(?=\r?$)', '// Image base: (process-dependent)')
    $stagedIl = Join-Path $staging 'normalized.il'
    [IO.File]::WriteAllText($stagedIl, $normalized, $utf8)
    Assert-Sha256 $stagedIl $pins.outputSha256 'Generated native-contract IL'

    $output = Join-Path $destination "Assembly-CSharp.$($pins.outputSha256).il"
    $stagedReceipt = Join-Path $staging 'prepared.txt'
    [IO.File]::WriteAllLines($stagedReceipt, ($pinLines + @("assemblyPath=$assembly", "ildasmPath=$ildasm")), $utf8)
    if (![IO.File]::Exists($output) -or (Get-FileHash -LiteralPath $output).Hash -ine $pins.outputSha256) {
        Publish-File -From $stagedIl -To $output
    }
    # The receipt is the admission marker. Publish it only after the verified output.
    Publish-File -From $stagedReceipt -To (Join-Path $destination 'prepared.txt')
    Write-Host "Prepared native-contract IL '$output' (SHA-256 $($pins.outputSha256))."
} catch {
    [Console]::Error.WriteLine("Native contract IL preparation failed at '$destination': $($_.Exception.Message) See docs/NATIVE-CONTRACT-IL.md for the supported inputs and command.")
    exit 1
} finally {
    if ($staging -and [IO.Directory]::Exists($staging)) {
        foreach ($name in @('Assembly-CSharp.il', 'Assembly-CSharp.res', 'ildasm.log', 'normalized.il', 'prepared.txt')) {
            [IO.File]::Delete((Join-Path $staging $name))
        }
        [IO.Directory]::Delete($staging)
    }
    if ($lock) {
        $lock.Dispose()
    }
}
