@echo off
chcp 65001 >nul
title פתיחת GalaxyBudsClient
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$a=Get-StartApps | Where-Object { $_.Name -match 'GalaxyBudsClient|Galaxy Buds Client' } | Select-Object -First 1; if($a){ Start-Process explorer.exe -ArgumentList ('shell:AppsFolder\'+$a.AppID); exit }; $p=@($env:LOCALAPPDATA+'\Programs\GalaxyBudsClient\GalaxyBudsClient.exe',$env:ProgramFiles+'\GalaxyBudsClient\GalaxyBudsClient.exe'); $e=$p | Where-Object { Test-Path $_ } | Select-Object -First 1; if($e){ Start-Process $e } else { Start-Process 'https://github.com/timschneeb/GalaxyBudsClient/releases/latest' }"
