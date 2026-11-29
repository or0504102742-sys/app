$ErrorActionPreference = 'Stop'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $ProjectRoot 'src\GalaxyBudsStudio.csproj'
$PublishDir = Join-Path $ProjectRoot 'publish\win-x64'

Write-Host 'Building Galaxy Buds Studio as a self-contained Windows 11 app...'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET 8 SDK is required for building. Install it once, then rerun this script.'
}
New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null
dotnet publish $Project -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
Write-Host ''
Write-Host 'Build complete. Executable:'
Write-Host (Join-Path $PublishDir 'GalaxyBudsStudio.exe')
Write-Host 'After building, copy the publish\win-x64 folder to the target PC. It runs without internet.'
