@echo off
setlocal
chcp 65001 >nul
title Galaxy Buds Studio - Buds3 FE
cd /d "%~dp0"
if not exist "%~dp0app\server.ps1" (echo חסר app\server.ps1 & pause & exit /b 1)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0app\server.ps1"
