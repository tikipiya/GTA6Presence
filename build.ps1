$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$outputDirectory = Join-Path $projectRoot 'dist'

dotnet publish (Join-Path $projectRoot 'GTA6Presence.csproj') `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $outputDirectory

Write-Host "Built: $(Join-Path $outputDirectory 'GTA6.exe')"
