$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
dotnet run --project (Join-Path $ProjectRoot 'src\GalaxyBudsStudio.csproj')
if ($LASTEXITCODE -ne 0) { throw 'Application failed to start.' }
