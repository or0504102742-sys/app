@echo off
setlocal
chcp 65001 >nul
title Galaxy Buds Studio - פתיחת מנוע השליטה
echo מחפש את GalaxyBudsClient...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
 "$ErrorActionPreference='SilentlyContinue';" ^
 "$app=Get-StartApps | Where-Object { $_.Name -match 'GalaxyBudsClient|Galaxy Buds Client' } | Select-Object -First 1;" ^
 "if($app){ Start-Process explorer.exe -ArgumentList ('shell:AppsFolder\\'+$app.AppID); exit 0 }" ^
 "$paths=@($env:LOCALAPPDATA+'\\Programs\\GalaxyBudsClient\\GalaxyBudsClient.exe',$env:ProgramFiles+'\\GalaxyBudsClient\\GalaxyBudsClient.exe',${env:ProgramFiles(x86)}+'\\GalaxyBudsClient\\GalaxyBudsClient.exe');" ^
 "$exe=$paths | Where-Object { Test-Path $_ } | Select-Object -First 1;" ^
 "if(-not $exe){ $u=Get-ItemProperty 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*','HKLM:\\Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*'; $i=$u | Where-Object {$_.DisplayName -like '*GalaxyBudsClient*'} | Select-Object -First 1; if($i.InstallLocation){$p=Join-Path $i.InstallLocation 'GalaxyBudsClient.exe';if(Test-Path $p){$exe=$p}} }" ^
 "if($exe){Start-Process -FilePath $exe; exit 0} else {Write-Host 'GalaxyBudsClient לא נמצא. פותח את דף ההורדה הרשמי.';Start-Process 'https://github.com/timschneeb/GalaxyBudsClient/releases/latest';exit 1}"
echo אם התוכנה לא הותקנה, התקן אותה מהדף שנפתח.
pause
