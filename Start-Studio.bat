@echo off
chcp 65001 >nul
title Galaxy Buds Studio
cd /d "%~dp0"
if not exist "%~dp0app\index.html" (
  echo קובץ הממשק לא נמצא בתיקיית app.
  pause
  exit /b 1
)
start "Galaxy Buds Studio API" /min powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0app\server.ps1"
timeout /t 2 /nobreak >nul
start "" "http://127.0.0.1:8765/"
