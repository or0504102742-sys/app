@echo off
chcp 65001 >nul
title התקנת GalaxyBudsClient
where winget >nul 2>nul
if errorlevel 1 (
 echo winget לא נמצא. פותח את דף ההורדות של הפרויקט.
 start "" "https://github.com/timschneeb/GalaxyBudsClient/releases/latest"
 pause
 exit /b 1
)
winget install --id timschneeb.GalaxyBudsClient --exact --source winget --accept-source-agreements --accept-package-agreements
if errorlevel 1 start "" "https://github.com/timschneeb/GalaxyBudsClient/releases/latest"
pause
