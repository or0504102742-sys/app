@echo off
chcp 65001 >nul
title Galaxy Buds Studio - אבחון Buds3 FE
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-Buds-Connection.ps1"
