@echo off
chcp 65001 >nul
title Galaxy Buds Studio - Buds3 FE
cd /d "%~dp0"
if not exist "%~dp0index.html" (
  echo index.html לא נמצא. חלץ את כל קובצי החבילה לאותה תיקייה.
  pause
  exit /b 1
)
start "" "%~dp0index.html"
