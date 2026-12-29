param(
    [string]$OutputFolder = (Join-Path $PSScriptRoot '..\TestResults'),
    [string]$Filter = '',
    [switch]$SkipBuild,
    [switch]$UpdateQaCsv
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$outputDir = (New-Item -ItemType Directory -Path $OutputFolder -Force).FullName
$consoleLog = Join-Path $outputDir 'core-console.log'
$trxName = 'core-results.trx'
$trxPath = Join-Path $outputDir $trxName
$csvPath = Join-Path $outputDir 'core-results.csv'

$logLines = New-Object System.Collections.Generic.List[string]
function Write-Step([string]$msg, [string]$color = 'Cyan') {
    Write-Host $msg -ForegroundColor $color
    $logLines.Add($msg)
}

Push-Location -LiteralPath $repoRoot
try {
    Write-Step '=== BLACKSITE-09: Automated Verification Pipeline ===' 'Green'

    # 1. Pure Core & Data check (0% UnityEngine)
    Write-Step '[1/4] Checking 0% UnityEngine references in EscapeRoom.Core & EscapeRoom.Data...'
    $pureFiles = @()
    $pureFiles += Get-ChildItem -LiteralPath (Join-Path $repoRoot 'src\EscapeRoom.Core') -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
    $pureFiles += Get-ChildItem -LiteralPath (Join-Path $repoRoot 'src\EscapeRoom.Data') -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
    $unityHits = @(Select-String -Path $pureFiles.FullName -Pattern 'using\s+UnityEngine|using\s+UnityEditor')
    if ($unityHits.Count -gt 0) {
        $unityHits | ForEach-Object { Write-Step "VIOLATION: $($_.Path):$($_.LineNumber): $($_.Line)" 'Red' }
        throw "Found $($unityHits.Count) UnityEngine/UnityEditor reference(s) in Core/Data!"
    }
    Write-Step "PASS: 0 UnityEngine references across $($pureFiles.Count) pure C# files." 'Green'

    # 2. Build Release
    if (-not $SkipBuild) {
        Write-Step '[2/4] Building EscapeRoom.sln (Release)...'
        $buildOut = & dotnet build 'EscapeRoom.sln' -c Release -p:UseSharedCompilation=false 2>&1
        foreach ($l in $buildOut) { Write-Host $l; $logLines.Add([string]$l) }
        if ($LASTEXITCODE -ne 0) { throw "dotnet build failed with exit code $LASTEXITCODE" }
    } else {
        Write-Step '[2/4] Skipping build (-SkipBuild specified).' 'Yellow'
    }

    # 3. Run xUnit tests
    Write-Step '[3/4] Running xUnit test suite (EscapeRoom.Core.Tests)...'
    if (Test-Path -LiteralPath $trxPath) { Remove-Item -LiteralPath $trxPath -Force }
    $testArgs = @('test', 'EscapeRoom.sln', '-c', 'Release', '--no-build', '--results-directory', $outputDir, '--logger', "trx;LogFileName=$trxName", '--verbosity', 'normal')
    if ($Filter) {
        $testArgs += @('--filter', $Filter)
        Write-Step "Filter active: $Filter" 'Yellow'
    }
    $testOut = & dotnet @testArgs 2>&1
    foreach ($l in $testOut) { Write-Host $l; $logLines.Add([string]$l) }
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed with exit code $LASTEXITCODE" }

    if (Test-Path -LiteralPath $trxPath) {
        [xml]$trx = Get-Content -LiteralPath $trxPath
        $ns = New-Object System.Xml.XmlNamespaceManager($trx.NameTable)
        $ns.AddNamespace('t', 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
        $results = $trx.SelectNodes('//t:UnitTestResult', $ns)
        $rows = foreach ($r in $results) {
            [PSCustomObject]@{
                TestName = $r.testName
                Outcome  = $r.outcome
                Duration = $r.duration
            }
        }
        $rows | Sort-Object TestName | Export-Csv -Path $csvPath -NoTypeInformation -Encoding utf8
        $passed = @($rows | Where-Object { $_.Outcome -eq 'Passed' }).Count
        $failed = @($rows | Where-Object { $_.Outcome -ne 'Passed' }).Count
        Write-Step "PASS: Total $($rows.Count), Passed $passed, Failed $failed. CSV -> $csvPath" 'Green'

        if ($UpdateQaCsv -and -not $Filter) {
            $qaCsv = Join-Path $repoRoot 'docs\QA\AutomatedTests\core-results.csv'
            Copy-Item -LiteralPath $csvPath -Destination $qaCsv -Force
            Write-Step "Updated QA evidence CSV -> $qaCsv" 'Green'
        }
    }

    # 4. SHA-256 drift check between EscapeRoom.Data and EscapeRoom.App
    Write-Step '[4/4] Verifying SHA-256 sync between EscapeRoom.Data and Unity (sync-to-unity.ps1 -VerifyOnly)...'
    & (Join-Path $repoRoot 'sync-to-unity.ps1') -VerifyOnly
    if ($LASTEXITCODE -ne 0) { throw 'Sync verification failed! Run ./sync-to-unity.ps1 to synchronize DLLs and JSON files.' }

    Write-Step '=== ALL CHECKS PASSED ===' 'Green'
}
finally {
    $logLines | Out-File -FilePath $consoleLog -Encoding utf8
    Pop-Location
}
