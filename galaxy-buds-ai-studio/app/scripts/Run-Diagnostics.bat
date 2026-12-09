@echo off
chcp 65001 >nul
title Galaxy Buds AI Studio - Diagnostics
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-Buds-Connection.ps1"
pause
