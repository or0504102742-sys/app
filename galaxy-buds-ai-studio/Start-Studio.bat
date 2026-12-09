@echo off
setlocal
chcp 65001 >nul
title Galaxy Buds AI Studio
cd /d "%~dp0"
if not exist "%~dp0app\server.ps1" (
  echo Missing app\server.ps1
  pause
  exit /b 1
)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0app\server.ps1"
if errorlevel 1 pause
