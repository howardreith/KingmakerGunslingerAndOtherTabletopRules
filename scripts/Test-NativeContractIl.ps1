[CmdletBinding()]
param(
    [string]$RunnerPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
if (!$RunnerPath) {
    $RunnerPath = Join-Path $repository 'artifacts\tests\Release\KingmakerGunslinger.DomainTests\KingmakerGunslinger.DomainTests.exe'
}
$runner = (Resolve-Path -LiteralPath $RunnerPath).ProviderPath
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$fixture = Join-Path $tempRoot ('kmg-native-il-test-' + [Guid]::NewGuid().ToString('N'))
$powershell = Join-Path $PSHOME 'powershell.exe'
$utf8 = [Text.UTF8Encoding]::new($false)

function Assert-Result([bool]$Condition, [string]$Name, $Result) {
    if (!$Condition) {
        throw "$Name failed: exit $($Result.Code)$([Environment]::NewLine)$($Result.Out)$($Result.Err)"
    }
    Write-Host "PASS $Name"
}

function Invoke-Fixture([string]$Executable, [string]$Arguments, [string]$Filter) {
    $start = [Diagnostics.ProcessStartInfo]::new($Executable, $Arguments)
    $start.WorkingDirectory = $fixture
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.CreateNoWindow = $true
    $start.EnvironmentVariables['KMG_TEST_FILTER'] = $Filter
    $process = [Diagnostics.Process]::Start($start)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        return [pscustomobject]@{ Code = $process.ExitCode; Out = $stdout.Result; Err = $stderr.Result }
    } finally {
        $process.Dispose()
    }
}

function Assert-SetupFailure([string]$Name, [string]$Reason, [string]$Filter = $mixedSelection) {
    $r = Invoke-Fixture $runner '' $Filter
    $singleDiagnostic = @($r.Err.TrimEnd() -split '\r?\n').Count -eq 1
    Assert-Result ($r.Code -eq 3 -and $r.Out.Length -eq 0 -and $singleDiagnostic -and
        $r.Err.StartsWith('Native contract IL setup failed') -and $r.Err.Contains($receipt) -and
        $r.Err.Contains('Prepare-NativeContractIl.ps1') -and $r.Err.Contains($Reason)) $Name $r
}

$scripts = Join-Path $fixture 'scripts'
[void][IO.Directory]::CreateDirectory($scripts)
try {
    $preparer = Join-Path $scripts 'Prepare-NativeContractIl.ps1'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Prepare-NativeContractIl.ps1') -Destination $preparer
    $assembly = Join-Path $fixture 'fixture Assembly-CSharp.dll'
    $generator = Join-Path $fixture 'fixture ildasm.exe'
    $rawIl = Join-Path $fixture 'fixture IL.txt'
    $receipt = Join-Path $fixture 'artifacts\native-contract-il\prepared.txt'
    $native = 'fiery-foundation.NativeStatContract'
    # This case is registered before the native one, so an admission check
    # placed inside the test loop would let it run before the setup failure.
    $unrelated = 'trait-save.JsonLeaseTimestamp'
    $mixedSelection = "$unrelated,$native"
    $prepareArguments = '-NoProfile -ExecutionPolicy Bypass -File "{0}" -AssemblyPath "{1}" -IldasmPath "{2}"' -f $preparer, $assembly, $generator

    $r = Invoke-Fixture $runner '' $unrelated
    Assert-Result ($r.Code -eq 0 -and $r.Out.Contains("PASS $unrelated") -and $r.Err.Length -eq 0) 'unrelated selection without any IL files' $r
    $r = Invoke-Fixture $runner '' 'no-such-native-contract-test'
    Assert-Result ($r.Code -ne 0 -and $r.Err.Contains('matched no test') -and !$r.Out.Contains('PASS ')) 'zero matches still fail' $r
    $r = Invoke-Fixture $runner '--test-prefix fiery-foundation.NativeStatContract' ''
    Assert-Result ($r.Code -eq 3 -and $r.Out.Length -eq 0 -and $r.Err.Contains('Prepare-NativeContractIl.ps1')) 'prefix selection requires IL' $r
    Assert-SetupFailure 'missing recipe stops all selected tests' 'native-contract-il.pins'
    $r = Invoke-Fixture $runner '' 'aerial-foundation.SuppressedFlight,whiteout-native-foundation.NativeFalseNoRoll'
    Assert-Result ($r.Code -eq 0 -and $r.Out.Contains('Completed 2 tests; failures=0.') -and
        $r.Err.Length -eq 0) 'Aerial and Whiteout source-independent controls pass without IL' $r

    $mvid = '8B530881-38FC-4147-BB2F-DF29496FE3DC'
    [IO.File]::WriteAllText($assembly, 'Controlled test source bytes', $utf8)
    $fixtureText = @(
        ".assembly 'Assembly-CSharp'"
        "// MVID: {$mvid}"
        '// Image base: (process-dependent)'
        '// *********** DISASSEMBLY COMPLETE ***********************'
    ) -join "`r`n"
    [IO.File]::WriteAllText($rawIl, $fixtureText.Replace('(process-dependent)', '0x00400000'), $utf8)
    $canonical = Join-Path $fixture 'canonical.txt'
    [IO.File]::WriteAllText($canonical, $fixtureText, $utf8)
    Add-Type -OutputAssembly $generator -OutputType ConsoleApplication -TypeDefinition @'
using System;
using System.IO;
internal static class FixtureIldasm
{
    private static int Main(string[] args)
    {
        if (args.Length != 5 || args[1] != "/text" || args[2] != "/utf8" ||
            args[3] != "/nobar" || args[4] != "/out=Assembly-CSharp.il")
            return 26;
        if (File.Exists(args[0] + ".fail"))
        {
            File.WriteAllText("Assembly-CSharp.il", "partial generator output");
            return 27;
        }
        File.Copy(Path.Combine(Path.GetDirectoryName(args[0]), "fixture IL.txt"), "Assembly-CSharp.il");
        return 0;
    }
}
'@
    $assemblyHash = (Get-FileHash -LiteralPath $assembly).Hash.ToLowerInvariant()
    $toolHash = (Get-FileHash -LiteralPath $generator).Hash.ToLowerInvariant()
    $outputHash = (Get-FileHash -LiteralPath $canonical).Hash.ToLowerInvariant()
    [IO.File]::WriteAllLines((Join-Path $scripts 'native-contract-il.pins'), @(
        'format=1'
        'gameVersion=fixture'
        "assemblySha256=$assemblyHash"
        "assemblyMvid=$mvid"
        'ildasmVersion=fixture'
        "ildasmSha256=$toolHash"
        'ildasmOptions=/text /utf8 /nobar /out=Assembly-CSharp.il'
        "outputSha256=$outputHash"
    ), $utf8)

    $missingAssembly = "$assembly.missing"
    $r = Invoke-Fixture $powershell ($prepareArguments.Replace($assembly, $missingAssembly)) ''
    Assert-Result ($r.Code -ne 0 -and $r.Err.Contains('preparation failed') -and
        $r.Err.Contains($missingAssembly) -and !(Test-Path -LiteralPath $receipt)) 'missing preparation input publishes no receipt' $r

    $output = Join-Path (Split-Path -Parent $receipt) "Assembly-CSharp.$outputHash.il"
    $r = Invoke-Fixture $powershell $prepareArguments ''
    Assert-Result ($r.Code -eq 0 -and $r.Out.Contains($output) -and $r.Err.Length -eq 0 -and
        (Get-FileHash -LiteralPath $output).Hash -ieq $outputHash -and (Test-Path -LiteralPath $receipt)) 'preparer publishes exact normalized fixture and receipt' $r
    $heldReceipt = "$receipt.held"
    [IO.File]::Move($receipt, $heldReceipt)
    try {
        Assert-SetupFailure 'receipt alone is missing and all selected tests stop' 'prepared.txt'
        foreach ($caseName in @(
            'aerial-foundation.ActiveAndPassivePaths'
            'aerial-foundation.PassiveRawConsumers'
            'aerial-foundation.NativeSuppressionLifecycle'
            'whiteout-native-foundation.NarrowNativePatchAndCoverage'
        )) {
            Assert-SetupFailure "$caseName in isolation requires IL" 'prepared.txt' $caseName
        }
    } finally {
        [IO.File]::Move($heldReceipt, $receipt)
    }
    $r = Invoke-Fixture $runner '' $mixedSelection
    # Valid fixture provenance reaches the real case. Its synthetic IL deliberately
    # lacks the native method, so this can never count as a product PASS.
    Assert-Result ($r.Code -eq 1 -and $r.Out.Contains("PASS $unrelated") -and
        $r.Out.Contains('Completed 2 tests; failures=1.') -and $r.Err.Contains("FAIL ${native}:") -and
        $r.Err.Contains('Exact native method exists') -and !$r.Err.Contains('setup failed')) 'restored receipt admits the real selected assertions' $r

    $goodReceipt = [IO.File]::ReadAllText($receipt)
    [IO.File]::WriteAllText($receipt, $goodReceipt.Replace('/nobar', '/bytes'), $utf8)
    Assert-SetupFailure 'changed generator options are refused' 'ildasmOptions'
    [IO.File]::WriteAllText($receipt, "truncated", $utf8)
    Assert-SetupFailure 'malformed receipt is refused' 'Malformed native IL record'
    [IO.File]::WriteAllText($receipt, $goodReceipt, $utf8)

    $generatorBytes = [IO.File]::ReadAllBytes($generator)
    [IO.File]::AppendAllText($generator, ' changed')
    Assert-SetupFailure 'wrong generator bytes are refused' $generator
    [IO.File]::WriteAllBytes($generator, $generatorBytes)
    [IO.File]::AppendAllText($assembly, ' changed')
    Assert-SetupFailure 'stale assembly bytes are refused' $assembly
    [IO.File]::WriteAllText($assembly, 'Controlled test source bytes', $utf8)
    [IO.File]::Move($output, "$output.held")
    try { Assert-SetupFailure 'missing disassembly is refused' $output }
    finally { [IO.File]::Move("$output.held", $output) }
    $held = [IO.File]::Open($output, 'Open', 'Read', 'None')
    try { Assert-SetupFailure 'unreadable output is refused' $output }
    finally { $held.Dispose() }
    [IO.File]::AppendAllText($output, ' corrupt')
    Assert-SetupFailure 'corrupt output is refused' 'SHA-256 mismatch'
    $r = Invoke-Fixture $powershell $prepareArguments ''
    Assert-Result ($r.Code -eq 0 -and (Get-FileHash -LiteralPath $output).Hash -ieq $outputHash) 'preparation repairs corrupted output' $r

    [IO.File]::WriteAllText("$assembly.fail", '', $utf8)
    $r = Invoke-Fixture $powershell $prepareArguments ''
    Assert-Result ($r.Code -ne 0 -and $r.Err.Contains('Ildasm exited with code 27') -and
        [IO.File]::ReadAllText($receipt) -ceq $goodReceipt -and (Get-FileHash -LiteralPath $output).Hash -ieq $outputHash -and
        @(Get-ChildItem -LiteralPath (Split-Path -Parent $receipt) -Directory -Filter 'stage-*').Count -eq 0) 'partial generator failure preserves published files and cleans staging' $r
    Write-Host 'Native contract IL preparation and admission checks passed.'
} finally {
    $resolved = (Resolve-Path -LiteralPath $fixture).ProviderPath
    if ($resolved.StartsWith($tempRoot + '\kmg-native-il-test-', [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
