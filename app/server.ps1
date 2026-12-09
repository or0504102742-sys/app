# Galaxy Buds Studio local API — localhost only
$ErrorActionPreference = 'Continue'
$port = 8765
$listener = [System.Net.HttpListener]::new()
$listener.Prefixes.Add("http://127.0.0.1:$port/")
try { $listener.Start() } catch { Write-Host "לא ניתן להפעיל שירות מקומי בפורט $port : $($_.Exception.Message)"; exit 1 }
Write-Host "Galaxy Buds Studio API listening on http://127.0.0.1:$port/"
function Send-Json($ctx, $data, $status=200) {
  $bytes = [Text.Encoding]::UTF8.GetBytes(($data | ConvertTo-Json -Depth 8))
  $ctx.Response.StatusCode = $status
  $ctx.Response.ContentType = 'application/json; charset=utf-8'
  $ctx.Response.Headers['Access-Control-Allow-Origin'] = 'null'
  $ctx.Response.Headers['Access-Control-Allow-Methods'] = 'GET, POST, OPTIONS'
  $ctx.Response.Headers['Access-Control-Allow-Headers'] = 'Content-Type'
  $ctx.Response.OutputStream.Write($bytes,0,$bytes.Length); $ctx.Response.Close()
}
function Get-Diagnostics {
  $os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
  $bt = @(Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue | Select-Object FriendlyName,Status)
  $buds = @(Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object {$_.FriendlyName -match 'Galaxy Buds|Buds3|Samsung.*Buds'} | Select-Object Class,FriendlyName,Status)
  [pscustomobject]@{ collectedAt=(Get-Date).ToString('o'); computer=$env:COMPUTERNAME; windows=$os.Caption; version=$os.Version; architecture=$os.OSArchitecture; bluetooth=$bt; buds=$buds; note='קריאה בלבד. לא נוצר חיבור ולא נשלחו פקודות לאוזניות.' }
}
while ($listener.IsListening) {
  try {
    $ctx = $listener.GetContext()
    if ($ctx.Request.HttpMethod -eq 'OPTIONS') { $ctx.Response.StatusCode=204; $ctx.Response.Close(); continue }
    $path=$ctx.Request.Url.AbsolutePath.ToLowerInvariant()
    if ($ctx.Request.HttpMethod -eq 'GET' -and $path -eq '/') {\n      $page=Join-Path $PSScriptRoot 'index.html'; $bytes=[IO.File]::ReadAllBytes($page); $ctx.Response.ContentType='text/html; charset=utf-8'; $ctx.Response.OutputStream.Write($bytes,0,$bytes.Length); $ctx.Response.Close()\n    } elseif ($ctx.Request.HttpMethod -eq 'GET' -and $path -eq '/health') {
      Send-Json $ctx @{ok=$true;app='Galaxy Buds Studio';port=$port}
    } elseif ($ctx.Request.HttpMethod -eq 'GET' -and $path -eq '/diagnostics') {
      Send-Json $ctx (Get-Diagnostics)
    } elseif ($ctx.Request.HttpMethod -eq 'POST' -and $path -eq '/report') {
      $report=Get-Diagnostics
      $dir=Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'GalaxyBudsStudio\Reports'
      New-Item -ItemType Directory -Force -Path $dir | Out-Null
      $file=Join-Path $dir ("Buds-Diagnostics-{0}.json" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
      $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $file -Encoding UTF8
      Send-Json $ctx @{ok=$true;path=$file}
    } elseif ($ctx.Request.HttpMethod -eq 'POST' -and $path -eq '/launch-control') {
      $exe=Get-Command GalaxyBudsClient.exe -ErrorAction SilentlyContinue
      if ($exe) { Start-Process $exe.Source; Send-Json $ctx @{ok=$true;message='GalaxyBudsClient הופעל'} }
      else { Send-Json $ctx @{ok=$false;message='GalaxyBudsClient לא נמצא. התקן אותו דרך כלי ההתקנה.'} 404 }
    } else { Send-Json $ctx @{ok=$false;message='Endpoint not found'} 404 }
  } catch { try { Send-Json $ctx @{ok=$false;message=$_.Exception.Message} 500 } catch {} }
}
