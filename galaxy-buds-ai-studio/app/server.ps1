$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.Encoding]::UTF8
$port = 8765
$base = [System.IO.Path]::GetFullPath($PSScriptRoot)
$scriptsDir = Join-Path $base 'scripts'
$prefix = "http://127.0.0.1:$port/"
$listener = [System.Net.HttpListener]::new()
$listener.Prefixes.Add($prefix)
try { $listener.Start() } catch { Write-Host "לא ניתן להפעיל שרת בכתובת $prefix : $($_.Exception.Message)" -ForegroundColor Red; exit 1 }
Write-Host "Galaxy Buds AI Studio: $prefix" -ForegroundColor Cyan
try { Start-Process $prefix } catch {}

function Send-Json($Response, [int]$Status, $Object) {
    $Response.StatusCode = $Status
    $Response.ContentType = 'application/json; charset=utf-8'
    $Response.Headers['Cache-Control'] = 'no-store'
    $bytes = [System.Text.Encoding]::UTF8.GetBytes(($Object | ConvertTo-Json -Depth 8))
    $Response.ContentLength64 = $bytes.Length
    $Response.OutputStream.Write($bytes,0,$bytes.Length)
}
function Get-Diagnostics {
    $script = Join-Path $scriptsDir 'Check-Buds-Connection.ps1'
    if (-not (Test-Path -LiteralPath $script)) { throw 'קובץ האבחון חסר.' }
    $raw = & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $script -JsonOnly 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $raw) { throw 'בדיקת Windows נכשלה.' }
    return (($raw -join [Environment]::NewLine) | ConvertFrom-Json)
}
function Invoke-OfflineAI([string]$Prompt, $Diag) {
    $q = $Prompt.Trim()
    if (-not $q) { return @{engine='Buds Neural-Lite (Offline)';reply='כתוב שאלה כדי להתחיל.'} }
    try {
        $tags = Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/tags' -TimeoutSec 1 -ErrorAction Stop
        if ($tags.models.Count -gt 0) {
            $model = $tags.models[0].name
            $context = "אתה Buds Copilot מקומי בעברית. ענה בקצרה ועל בסיס הנתונים בלבד. אל תטען שביצעת פעולות. אבחון: שירות Bluetooth=$($Diag.BluetoothService); Client מותקן=$($Diag.ClientInstalled); התראות=$($Diag.Issues -join '; ')."
            $body = @{model=$model;prompt=($context + [Environment]::NewLine + "שאלת המשתמש: " + $q);stream=$false} | ConvertTo-Json -Depth 4
            $answer = Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/generate' -Method Post -Body ([Text.Encoding]::UTF8.GetBytes($body)) -ContentType 'application/json; charset=utf-8' -TimeoutSec 20
            if ($answer.response) { return @{engine="Ollama Local ($model)";reply=$answer.response.Trim()} }
        }
    } catch {}
    if ($q -match 'סטטוס|מצב|בדיקה|סרוק') {
        $names = @($Diag.PairedDevices | ForEach-Object { $_.Name })
        $devices = if ($names.Count) { $names -join ', ' } else { 'לא זוהה התקן Buds ברשימת PnP' }
        $reply = "שירות Bluetooth: $($Diag.BluetoothService). GalaxyBudsClient: $(if($Diag.ClientInstalled){'מותקן'}else{'לא זוהה'}). התקנים: $devices. התראות: $($Diag.Issues.Count)."
    } elseif ($q -match 'תקן|בעיה|לא עובד|לא מתחבר|תקלה') {
        $reply = 'אפשר להתחיל בבדיקת Bluetooth ובווידוא שהאוזניות משויכות ב-Windows. אם נדרש שיקום שירות, עבור ללשונית כלים ופעולות והפעל אותו באישור מפורש. לא בוצע שינוי במחשב.'
    } elseif ($q -match 'התקן|עדכן|הורד') {
        $reply = 'אפשר להפעיל התקנה בלשונית כלים ופעולות. ההורדה מתבצעת דרך winget ודורשת אינטרנט ואישור מפורש.'
    } elseif ($q -match 'פתח|שליטה|הגדרות') {
        $reply = 'כדי לפתוח את תוכנת בקרת האוזניות, עבור ללשונית כלים ופעולות ולחץ על פתיחת GalaxyBudsClient.'
    } elseif ($q -match 'סוללה|ANC|מגע|אקולייזר|EQ') {
        $reply = 'האבחון הנוכחי אינו קורא נתוני סוללה ואינו מאמת פקודות ANC, מגע או EQ עבור Buds3 FE. אפשר לבדוק תכונות אלה דרך לקוח האוזניות אם הדגם נתמך.'
    } else {
        $reply = 'אני פועל במצב אופליין בסיסי. אפשר לשאול על מצב החיבור, התראות Windows או שלבי אבחון. מנוע Ollama מקומי ייתן שיחה חופשית יותר אם מותקן ופועל.'
    }
    return @{engine='Buds Neural-Lite (Offline)';reply=$reply}
}

while ($listener.IsListening) {
    $ctx = $null
    try {
        $ctx = $listener.GetContext()
        $req = $ctx.Request; $res = $ctx.Response
        $path = $req.Url.AbsolutePath
        if ($req.HttpMethod -eq 'OPTIONS') {
            $res.StatusCode = 204
        } elseif ($path -eq '/' -or $path -eq '/index.html') {
            if ($req.HttpMethod -notin @('GET','HEAD')) { Send-Json $res 405 @{error='Method not allowed'} }
            else {
                $file = Join-Path $base 'index.html'
                if (-not (Test-Path -LiteralPath $file)) { Send-Json $res 404 @{error='index.html חסר'} }
                else {
                    $bytes = [IO.File]::ReadAllBytes($file); $res.StatusCode=200; $res.ContentType='text/html; charset=utf-8'; $res.Headers['Cache-Control']='no-store'; $res.ContentLength64=$bytes.Length
                    if ($req.HttpMethod -ne 'HEAD') { $res.OutputStream.Write($bytes,0,$bytes.Length) }
                }
            }
        } elseif ($path -eq '/api/status' -or $path -eq '/api/diagnostics') {
            if ($req.HttpMethod -ne 'GET') { Send-Json $res 405 @{error='GET required'} }
            else { Send-Json $res 200 (Get-Diagnostics) }
        } elseif ($path -eq '/api/ai/chat') {
            if ($req.HttpMethod -ne 'POST') { Send-Json $res 405 @{error='POST required'} }
            else {
                if ($req.ContentLength64 -gt 16384) { Send-Json $res 413 @{error='Request too large'} }
                else {
                    $reader = [IO.StreamReader]::new($req.InputStream,[Text.Encoding]::UTF8)
                    try { $payload = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
                    if (-not ($payload.prompt -is [string]) -or $payload.prompt.Length -gt 1200) { Send-Json $res 400 @{error='Invalid prompt'} }
                    else { $diag=Get-Diagnostics; Send-Json $res 200 (Invoke-OfflineAI -Prompt $payload.prompt -Diag $diag) }
                }
            }
        } elseif ($path -in @('/api/action/open','/api/action/install','/api/action/heal')) {
            if ($req.HttpMethod -ne 'POST') { Send-Json $res 405 @{error='POST required'} }
            else {
                $script = switch ($path) {
                    '/api/action/open' { 'Open-Buds-Control.bat' }
                    '/api/action/install' { 'Install-Windows.bat' }
                    '/api/action/heal' { 'Self-Heal-Bluetooth.ps1' }
                }
                $full = Join-Path $scriptsDir $script
                if (-not (Test-Path -LiteralPath $full)) { Send-Json $res 404 @{error="Missing $script"} }
                elseif ($path -eq '/api/action/heal') {
                    $args = '-NoProfile -ExecutionPolicy Bypass -File "' + $full + '"'
                    $p = Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList $args -PassThru
                    Send-Json $res 202 @{ok=$true;message='נפתח חלון PowerShell לשיקום Bluetooth. אשר את הפעולה בחלון.';processId=$p.Id}
                } else {
                    Start-Process -FilePath $full
                    $message = if ($path -eq '/api/action/install') { 'אשף ההתקנה נפתח.' } else { 'נפתחה בקרת האוזניות.' }
                    Send-Json $res 202 @{ok=$true;message=$message}
                }
            }
        } else { Send-Json $res 404 @{error='Not found'} }
    } catch {
        if ($ctx -and $ctx.Response -and $ctx.Response.OutputStream.CanWrite) {
            try { Send-Json $ctx.Response 500 @{error='Internal server error';message=$_.Exception.Message} } catch {}
        }
    } finally {
        if ($ctx) { try { $ctx.Response.Close() } catch {} }
    }
}
try { $listener.Stop() } catch {}
