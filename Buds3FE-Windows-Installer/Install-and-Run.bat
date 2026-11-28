@echo off
title Galaxy Buds Studio - Windows installer
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-and-Run.ps1"
if errorlevel 1 (
  echo.
  echo Installation failed. See the error above.
  pause
)
