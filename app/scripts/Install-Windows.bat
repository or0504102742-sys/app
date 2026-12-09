@echo off
setlocal
chcp 65001 >nul
title Galaxy Buds Studio - התקנת רכיב שליטה
echo.
echo Galaxy Buds Studio - Samsung Galaxy Buds3 FE
echo.
echo מתקין את GalaxyBudsClient, מנוע שליטה חיצוני.
echo תמיכת Buds3 FE בפרויקט זה סומנה כלא נבדקה.
echo.
where winget >nul 2>nul
if errorlevel 1 (
  echo winget לא נמצא. פותח את דף ההורדה הרשמי.
  start "" "https://github.com/timschneeb/GalaxyBudsClient/releases/latest"
  echo הורד את גרסת Windows והתקן אותה ידנית.
  pause
  exit /b 1
)
winget install --id timschneeb.GalaxyBudsClient --exact --source winget --accept-source-agreements --accept-package-agreements
if errorlevel 1 (
  echo.
  echo התקנה דרך winget נכשלה. פותח את ההורדה הרשמית.
  start "" "https://github.com/timschneeb/GalaxyBudsClient/releases/latest"
  pause
  exit /b 1
)
echo.
echo ההתקנה הסתיימה.
echo פתח את GalaxyBudsClient מתפריט Start.
echo בחר Galaxy Buds3 FE ונסה להתחבר.
echo אם החיבור נכשל, הפעל את Run-Diagnostics.bat.
pause
