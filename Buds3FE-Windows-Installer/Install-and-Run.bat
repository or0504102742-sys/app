@echo off
title Galaxy Buds Studio 3.0 - Offline
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-and-Run.ps1"
if errorlevel 1 (
  echo.
  echo The offline application executable was not found or could not be started.
  pause
)
