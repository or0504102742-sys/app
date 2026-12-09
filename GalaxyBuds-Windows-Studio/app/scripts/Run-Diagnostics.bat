@echo off
chcp 65001 >nul
title אבחון Galaxy Buds Studio
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-Buds-Connection.ps1"
