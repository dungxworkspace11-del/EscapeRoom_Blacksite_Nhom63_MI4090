param(
    [switch]$VerifyOnly
)

$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$buildOut = Join-Path $repoRoot "src\EscapeRoom.Data\bin\Release\netstandard2.1"
$pluginsDir = Join-Path $repoRoot "src\EscapeRoom.App\Assets\_Project\Plugins"
$srcConfigDir = Join-Path $repoRoot "src\EscapeRoom.Data\Config"
$srcLevelsDir = Join-Path $repoRoot "src\EscapeRoom.Data\Levels"
$streamingConfigDir = Join-Path $repoRoot "src\EscapeRoom.App\Assets\StreamingAssets\Config"
$streamingLevelsDir = Join-Path $repoRoot "src\EscapeRoom.App\Assets\StreamingAssets\Levels"

function Test-HashMatch([string]$srcFile, [string]$dstFile) {
    if (-not (Test-Path -LiteralPath $srcFile)) {
        Write-Host "  [MISSING SRC] $srcFile" -ForegroundColor Red
        return $false
    }
    if (-not (Test-Path -LiteralPath $dstFile)) {
        Write-Host "  [MISSING DST] $dstFile" -ForegroundColor Red
        return $false
    }
    $h1 = (Get-FileHash -LiteralPath $srcFile -Algorithm SHA256).Hash
    $h2 = (Get-FileHash -LiteralPath $dstFile -Algorithm SHA256).Hash
    if ($h1 -ne $h2) {
        Write-Host "  [DRIFT] $(Split-Path -Leaf $srcFile) (SRC=$($h1.Substring(0,8)) != DST=$($h2.Substring(0,8)))" -ForegroundColor Red
        return $false
    }
    return $true
}

if (-not $VerifyOnly) {
    Write-Host "1. Dang build EscapeRoom.Core va EscapeRoom.Data (Release)..." -ForegroundColor Cyan
    & dotnet build (Join-Path $repoRoot "src\EscapeRoom.Data\EscapeRoom.Data.csproj") -c Release -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
    New-Item -ItemType Directory -Path $streamingConfigDir -Force | Out-Null
    New-Item -ItemType Directory -Path $streamingLevelsDir -Force | Out-Null

    Write-Host "2. Dang copy DLL sang Unity Plugins..." -ForegroundColor Cyan
    Copy-Item (Join-Path $buildOut "EscapeRoom.Core.dll") (Join-Path $pluginsDir "EscapeRoom.Core.dll") -Force
    Copy-Item (Join-Path $buildOut "EscapeRoom.Data.dll") (Join-Path $pluginsDir "EscapeRoom.Data.dll") -Force

    Write-Host "3. Dang copy config.json va 10 file level_*.json sang StreamingAssets..." -ForegroundColor Cyan
    Copy-Item (Join-Path $srcConfigDir "*.json") $streamingConfigDir -Force
    Copy-Item (Join-Path $srcLevelsDir "*.json") $streamingLevelsDir -Force
}

Write-Host "4. Dang kiem tra SHA-256 dong bo DLL va JSON giua Data <-> Unity..." -ForegroundColor Cyan
$ok = $true
$checked = 0

foreach ($dll in @("EscapeRoom.Core.dll", "EscapeRoom.Data.dll")) {
    $checked++
    if (-not (Test-HashMatch (Join-Path $buildOut $dll) (Join-Path $pluginsDir $dll))) { $ok = $false }
}

foreach ($f in (Get-ChildItem -LiteralPath $srcConfigDir -Filter "*.json")) {
    $checked++
    if (-not (Test-HashMatch $f.FullName (Join-Path $streamingConfigDir $f.Name))) { $ok = $false }
}

foreach ($f in (Get-ChildItem -LiteralPath $srcLevelsDir -Filter "*.json")) {
    $checked++
    if (-not (Test-HashMatch $f.FullName (Join-Path $streamingLevelsDir $f.Name))) { $ok = $false }
}

if (-not $ok) {
    Write-Host "Phat hien lech dong bo! Chay ./sync-to-unity.ps1 de cap nhat." -ForegroundColor Red
    exit 1
}

Write-Host "Hoan tat! Da xac thuc khop SHA-256 toan bo $checked tep (2 DLL + JSON Config/Levels)." -ForegroundColor Green
