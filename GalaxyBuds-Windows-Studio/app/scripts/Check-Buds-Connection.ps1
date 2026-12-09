$ErrorActionPreference='Continue'
Write-Host 'Galaxy Buds Studio - אבחון Windows עבור Galaxy Buds3 FE' -ForegroundColor Cyan
Write-Host 'אבחון לקריאה בלבד; לא מבוצע צימוד, חיבור או שינוי הגדרות.' -ForegroundColor Gray
Write-Host '[Windows]' -ForegroundColor Yellow
Get-CimInstance Win32_OperatingSystem|Select-Object Caption,Version,OSArchitecture|Format-List
Write-Host '[Bluetooth]' -ForegroundColor Yellow
Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue|Select-Object FriendlyName,Status|Format-Table -AutoSize
Write-Host '[Galaxy Buds]' -ForegroundColor Yellow
$b=Get-PnpDevice -ErrorAction SilentlyContinue|Where-Object{$_.FriendlyName -match 'Galaxy Buds|Buds3|Samsung.*Buds'}
if($b){$b|Select-Object Class,FriendlyName,Status|Format-Table -AutoSize}else{Write-Host 'לא נמצאה רשומת Buds מזוהה.' -ForegroundColor DarkYellow}
Write-Host 'לא נאספו סיסמאות או מפתחות.'
Read-Host 'לחץ Enter לסיום'
