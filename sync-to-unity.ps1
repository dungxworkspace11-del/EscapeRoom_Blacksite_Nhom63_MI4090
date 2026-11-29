$ErrorActionPreference = "Stop"

Write-Host "1. Dang build EscapeRoom.Core va EscapeRoom.Data..." -ForegroundColor Cyan
dotnet build src\EscapeRoom.Data\EscapeRoom.Data.csproj -c Release

$buildOut = "src\EscapeRoom.Data\bin\Release\netstandard2.1"
$pluginsDir = "src\EscapeRoom.App\Assets\_Project\Plugins"
$streamingConfigDir = "src\EscapeRoom.App\Assets\StreamingAssets\Config"
$streamingLevelsDir = "src\EscapeRoom.App\Assets\StreamingAssets\Levels"

New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
New-Item -ItemType Directory -Path $streamingConfigDir -Force | Out-Null
New-Item -ItemType Directory -Path $streamingLevelsDir -Force | Out-Null

Write-Host "2. Dang copy DLL sang Unity Plugins..." -ForegroundColor Cyan
Copy-Item "$buildOut\EscapeRoom.Core.dll" "$pluginsDir\EscapeRoom.Core.dll" -Force
Copy-Item "$buildOut\EscapeRoom.Data.dll" "$pluginsDir\EscapeRoom.Data.dll" -Force

Write-Host "3. Dang copy config.json va 10 file level_*.json sang StreamingAssets..." -ForegroundColor Cyan
Copy-Item "src\EscapeRoom.Data\Config\*.json" $streamingConfigDir -Force
Copy-Item "src\EscapeRoom.Data\Levels\*.json" $streamingLevelsDir -Force

Write-Host "Hoan tat dong bo Core/Data sang Unity!" -ForegroundColor Green