$ErrorActionPreference = "Stop"
$exeName = "GalaxyBudsClient_Windows_64bit_Portable.exe"
$exePath = Join-Path $PSScriptRoot $exeName

Write-Host ""
Write-Host "Galaxy Buds Studio 3.0 - Offline" -ForegroundColor Cyan
Write-Host "Samsung Galaxy Buds3 FE | Windows 11 x64"
Write-Host ""

if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
    Write-Host "קובץ התוכנה חסר בתיקייה." -ForegroundColor Red
    Write-Host "יש להוריד את קובץ ה-Offline ZIP המלא מעמוד Releases ב-GitHub."
    Write-Host "אין להפעיל את קובץ המקור מתוך תיקיית Installer בלבד."
    exit 2
}

Write-Host "מפעיל את מנוע ה-Bluetooth המקומי..." -ForegroundColor Green
Start-Process -FilePath $exePath
Write-Host "ההפעלה אינה מורידה קבצים מהאינטרנט."
Write-Host "בתוכנה בחר Samsung Galaxy Buds3 FE."
Write-Host "הערה: תמיכת Buds3 FE מסומנת כלא נבדקה בפרויקט המקור."
