$ErrorActionPreference = "Stop"
$repo = "timschneeb/GalaxyBudsClient"
$assetName = "GalaxyBudsClient_Windows_64bit_Portable.exe"
$installDir = Join-Path $env:LOCALAPPDATA "GalaxyBudsStudio\Engine"
$exePath = Join-Path $installDir $assetName

Write-Host ""
Write-Host "Galaxy Buds Studio - Genuine Bluetooth engine setup" -ForegroundColor Cyan
Write-Host "Target: Samsung Galaxy Buds3 FE"
Write-Host "This installs the original open-source GalaxyBudsClient Windows engine."
Write-Host ""

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
if (-not (Test-Path $exePath)) {
    Write-Host "Checking the official GitHub release..."
    $headers = @{ "User-Agent" = "GalaxyBudsStudio-Setup"; "Accept" = "application/vnd.github+json" }
    $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" -Headers $headers
    $asset = $release.assets | Where-Object { $_.name -eq $assetName } | Select-Object -First 1
    if (-not $asset) { throw "The official Windows x64 release asset was not found." }
    $downloadUrl = $asset.browser_download_url
    if (-not $downloadUrl.StartsWith("https://github.com/$repo/releases/download/")) {
        throw "Unexpected download host. Aborting."
    }
    $tempPath = "$exePath.download"
    Write-Host "Downloading $($asset.name) ($([math]::Round($asset.size / 1MB)) MB)..."
    Invoke-WebRequest -Uri $downloadUrl -OutFile $tempPath -Headers @{ "User-Agent" = "GalaxyBudsStudio-Setup" }
    if ($asset.digest -and $asset.digest.StartsWith("sha256:")) {
        $expected = $asset.digest.Substring(7).ToLowerInvariant()
        $actual = (Get-FileHash -Path $tempPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $expected) {
            Remove-Item $tempPath -Force -ErrorAction SilentlyContinue
            throw "SHA-256 verification failed. The downloaded file was deleted."
        }
        Write-Host "SHA-256 verified." -ForegroundColor Green
    } else {
        Write-Warning "This release did not publish a SHA-256 digest; integrity could not be independently verified."
    }
    Move-Item $tempPath $exePath -Force
} else {
    Write-Host "Engine already downloaded; reusing local copy."
}
Write-Host ""
Write-Host "Starting the real Windows application..." -ForegroundColor Green
Start-Process -FilePath $exePath
Write-Host "Choose Samsung Galaxy Buds3 FE in the device selection screen."
Write-Host "Note: Buds3 FE support is marked untested by upstream developers."
