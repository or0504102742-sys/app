# Galaxy Buds Studio - Windows diagnostics for Galaxy Buds3 FE
# Read-only: this script does not pair, connect to, or change the earbuds.
$ErrorActionPreference = "Continue"
Write-Host ""
Write-Host "Galaxy Buds Studio - אבחון Windows עבור Galaxy Buds3 FE" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "הסקריפט לקריאה בלבד: אינו מצמיד, אינו מתחבר ואינו משנה הגדרות." -ForegroundColor Gray

Write-Host "`n[גרסת Windows]" -ForegroundColor Yellow
Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, OSArchitecture | Format-List

Write-Host "`n[מתאמי Bluetooth]" -ForegroundColor Yellow
try {
  $bt = Get-PnpDevice -Class Bluetooth -ErrorAction Stop
  if ($bt) { $bt | Select-Object FriendlyName, Status | Format-Table -AutoSize }
  else { Write-Host "לא נמצאו התקני Bluetooth ב-Windows." -ForegroundColor Red }
} catch { Write-Host "לא ניתן לקרוא את רשימת Bluetooth: $($_.Exception.Message)" -ForegroundColor Red }

Write-Host "`n[התקני Samsung / Galaxy Buds]" -ForegroundColor Yellow
try {
  $buds = Get-PnpDevice -ErrorAction Stop | Where-Object { $_.FriendlyName -match "Galaxy Buds|Buds3|Samsung.*Buds" }
  if ($buds) { $buds | Select-Object Class, FriendlyName, Status | Format-Table -AutoSize }
  else { Write-Host "לא נמצאה רשומת Buds מזוהה. ייתכן שהאוזניות אינן מצומדות או אינן מחוברות." -ForegroundColor DarkYellow }
} catch { Write-Host "לא ניתן לקרוא את רשימת ההתקנים: $($_.Exception.Message)" -ForegroundColor Red }

Write-Host "`n[Windows Package Manager]" -ForegroundColor Yellow
if (Get-Command winget.exe -ErrorAction SilentlyContinue) { winget --version }
else { Write-Host "winget לא נמצא." -ForegroundColor DarkYellow }

Write-Host "`n[GalaxyBudsClient]" -ForegroundColor Yellow
$uninstallPaths = @(
  "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*",
  "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*",
  "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*"
)
$app = Get-ItemProperty $uninstallPaths -ErrorAction SilentlyContinue |
  Where-Object { $_.DisplayName -like "*GalaxyBudsClient*" } |
  Select-Object -First 1
if ($app) {
  Write-Host "נמצאה התקנה: $($app.DisplayName)" -ForegroundColor Green
  if ($app.DisplayVersion) { Write-Host "גרסה: $($app.DisplayVersion)" }
  if ($app.InstallLocation) { Write-Host "תיקייה: $($app.InstallLocation)" }
} else {
  Write-Host "לא נמצאה רשומת התקנה. ייתכן שהיישום לא מותקן או הותקן בגרסה ניידת." -ForegroundColor DarkYellow
}

Write-Host "`n[המשך]" -ForegroundColor Cyan
Write-Host "1. ודא ש-Bluetooth מופעל ב-Windows."
Write-Host "2. פתח את GalaxyBudsClient ובחר את Galaxy Buds3 FE."
Write-Host "3. אם החיבור נכשל, שלח את הפלט הזה לתמיכה."
Write-Host "לא נאספו סיסמאות, מפתחות או מזהים סידוריים."
Read-Host "`nלחץ Enter לסיום"
