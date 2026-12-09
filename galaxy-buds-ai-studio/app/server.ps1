$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.Encoding]::UTF8
$port = 8765
$base = [System.IO.Path]::GetFullPath($PSScriptRoot)
$scriptsDir = Join-Path $base 'scripts'
$listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,$port)
$crlf = [string][char]13 + [string][char]10
$headerEnd = $crlf + $crlf
function Write-HttpResponse($Stream,[int]$Status,[string]$ContentType,[string]$Body,[switch]$Head) {
    $reason = switch ($Status) { 200 {'OK'} 202 {'Accepted'} 400 {'Bad Request'} 404 {'Not Found'} 405 {'Method Not Allowed'} 413 {'Payload Too Large'} default {'Internal Server Error'} }
    $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes($Body)
    $header = "HTTP/1.1 $Status $reason" + $crlf + "Content-Type: $ContentType" + $crlf + "Content-Length: $($bodyBytes.Length)" + $crlf + "Cache-Control: no-store" + $crlf + "Connection: close" + $crlf + "X-Content-Type-Options: nosniff" + $headerEnd
    $headerBytes = [System.Text.Encoding]::ASCII.GetBytes($header)
    $Stream.Write($headerBytes,0,$headerBytes.Length)
    if (-not $Head -and $bodyBytes.Length -gt 0) { $Stream.Write($bodyBytes,0,$bodyBytes.Length) }
    $Stream.Flush()
}
function Write-Json($Stream,[int]$Status,$Object) {
    $json = $Object | ConvertTo-Json -Depth 8 -Compress
    Write-HttpResponse $Stream $Status 'application/json; charset=utf-8' $json
}
function Get-Diagnostics {
    $script = Join-Path $scriptsDir 'Check-Buds-Connection.ps1'
    if (-not (Test-Path -LiteralPath $script)) { throw 'קובץ האבחון חסר.' }
    $raw = & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $script -JsonOnly 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $raw) { throw 'בדיקת Windows נכשלה.' }
    return (($raw -join [Environment]::NewLine) | ConvertFrom-Json)
}
function Invoke-OfflineAI([string]$Prompt,$Diag) {
    $q=$Prompt.Trim()
    if (-not $q) { return @{engine='Buds Neural-Lite (Offline)';reply='כתוב שאלה כדי להתחיל.'} }
    try {
        $tags=Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/tags' -TimeoutSec 1 -ErrorAction Stop
        if ($tags.models.Count -gt 0) {
            $model=$tags.models[0].name
            $context="אתה Buds Copilot מקומי בעברית. ענה בקצרה ועל בסיס הנתונים בלבד. אל תטען שביצעת פעולות. אבחון: שירות Bluetooth=$($Diag.BluetoothService); Client מותקן=$($Diag.ClientInstalled); התראות=$($Diag.Issues -join '; ')."
            $body=@{model=$model;prompt=($context+[Environment]::NewLine+"שאלת המשתמש: "+$q);stream=$false}|ConvertTo-Json -Depth 4
            $answer=Invoke-RestMethod -Uri 'http://127.0.0.1:11434/api/generate' -Method Post -Body ([Text.Encoding]::UTF8.GetBytes($body)) -ContentType 'application/json; charset=utf-8' -TimeoutSec 20
            if ($answer.response) { return @{engine="Ollama Local ($model)";reply=$answer.response.Trim()} }
        }
    } catch {}
    if ($q -match 'סטטוס|מצב|בדיקה|סרוק') {
        $names=@($Diag.PairedDevices|ForEach-Object{$_.Name})
        $devices=if($names.Count){$names -join ', '}else{'לא זוהה התקן Buds ברשימת PnP'}
        $reply="שירות Bluetooth: $($Diag.BluetoothService). GalaxyBudsClient: $(if($Diag.ClientInstalled){'מותקן'}else{'לא זוהה'}). התקנים: $devices. התראות: $($Diag.Issues.Count)."
    } elseif($q -match 'תקן|בעיה|לא עובד|לא מתחבר|תקלה') {
        $reply='אפשר להתחיל בבדיקת Bluetooth ובווידוא שהאוזניות משויכות ב-Windows. אם נדרש שיקום שירות, עבור ללשונית כלים ופעולות והפעל אותו באישור מפורש. לא בוצע שינוי במחשב.'
    } elseif($q -match 'התקן|עדכן|הורד') {
        $reply='אפשר להפעיל התקנה בלשונית כלים ופעולות. ההורדה מתבצעת דרך winget ודורשת אינטרנט ואישור מפורש.'
    } elseif($q -match 'פתח|שליטה|הגדרות') {
        $reply='כדי לפתוח את תוכנת בקרת האוזניות, עבור ללשונית כלים ופעולות ולחץ על פתיחת GalaxyBudsClient.'
    } elseif($q -match 'סוללה|ANC|מגע|אקולייזר|EQ') {
        $reply='האבחון הנוכחי אינו קורא נתוני סוללה ואינו מאמת פקודות ANC, מגע או EQ עבור Buds3 FE. אפשר לבדוק תכונות אלה דרך לקוח האוזניות אם הדגם נתמך.'
    } else {
        $reply='אני פועל במצב אופליין בסיסי. אפשר לשאול על מצב החיבור, התראות Windows או שלבי אבחון. מנוע Ollama מקומי ייתן שיחה חופשית יותר אם מותקן ופועל.'
    }
    return @{engine='Buds Neural-Lite (Offline)';reply=$reply}
}
try {
    $listener.Start()
    Write-Host "Galaxy Buds AI Studio פועל בכתובת http://127.0.0.1:$port/" -ForegroundColor Cyan
    try { Start-Process "http://127.0.0.1:$port/" } catch {}
    while ($true) {
        $client=$listener.AcceptTcpClient()
        try {
            $stream=$client.GetStream()
            $headerBytes=New-Object 'System.Collections.Generic.List[byte]'
            $tail=''
            while ($headerBytes.Count -lt 16384) {
                $b=$stream.ReadByte()
                if ($b -lt 0) { break }
                $headerBytes.Add([byte]$b)
                $tail=($tail+[char]$b)
                if ($tail.Length -gt 4) { $tail=$tail.Substring($tail.Length-4) }
                if ($tail -eq $headerEnd) { break }
            }
            if ($tail -ne $headerEnd) { Write-Json $stream 400 @{error='Bad request'}; continue }
            $headerText=[Text.Encoding]::ASCII.GetString($headerBytes.ToArray())
            $lines=$headerText -split $crlf
            $requestParts=$lines[0] -split ' '
            if ($requestParts.Count -lt 2) { Write-Json $stream 400 @{error='Bad request'}; continue }
            $method=$requestParts[0].ToUpperInvariant()
            $path=($requestParts[1] -split '\?')[0]
            $contentLength=0
            foreach($line in $lines){if($line -match '^Content-Length:\s*(\d+)\s*$'){$contentLength=[int]$Matches[1]}}
            if($contentLength -gt 16384){Write-Json $stream 413 @{error='Request too large'};continue}
            $bodyBytes=New-Object byte[] $contentLength
            $offset=0
            while($offset -lt $contentLength){$read=$stream.Read($bodyBytes,$offset,$contentLength-$offset);if($read -le 0){break};$offset+=$read}
            if($offset -ne $contentLength){Write-Json $stream 400 @{error='Incomplete body'};continue}
            if($path -eq '/' -or $path -eq '/index.html') {
                if($method -notin @('GET','HEAD')){Write-Json $stream 405 @{error='Method not allowed'}}
                else {
                    $file=Join-Path $base 'index.html'
                    if(-not(Test-Path -LiteralPath $file)){Write-Json $stream 404 @{error='index.html חסר'}}
                    else { $html=[IO.File]::ReadAllText($file,[Text.Encoding]::UTF8);Write-HttpResponse $stream 200 'text/html; charset=utf-8' $html -Head:($method -eq 'HEAD') }
                }
            } elseif($path -in @('/api/status','/api/diagnostics')) {
                if($method -ne 'GET'){Write-Json $stream 405 @{error='GET required'}}else{Write-Json $stream 200 (Get-Diagnostics)}
            } elseif($path -eq '/api/ai/chat') {
                if($method -ne 'POST'){Write-Json $stream 405 @{error='POST required'}}
                else {
                    try{$payload=[Text.Encoding]::UTF8.GetString($bodyBytes)|ConvertFrom-Json}catch{$payload=$null}
                    if(-not $payload -or -not ($payload.prompt -is [string]) -or $payload.prompt.Length -gt 1200){Write-Json $stream 400 @{error='Invalid prompt'}}
                    else{$diag=Get-Diagnostics;Write-Json $stream 200 (Invoke-OfflineAI -Prompt $payload.prompt -Diag $diag)}
                }
            } elseif($path -in @('/api/action/open','/api/action/install','/api/action/heal')) {
                if($method -ne 'POST'){Write-Json $stream 405 @{error='POST required'}}
                else {
                    $script=switch($path){'/api/action/open'{'Open-Buds-Control.bat'}'/api/action/install'{'Install-Windows.bat'}'/api/action/heal'{'Self-Heal-Bluetooth.ps1'}}
                    $full=Join-Path $scriptsDir $script
                    if(-not(Test-Path -LiteralPath $full)){Write-Json $stream 404 @{error="Missing $script"}}
                    elseif($path -eq '/api/action/heal'){
                        $argumentLine='-NoProfile -ExecutionPolicy Bypass -File "'+$full+'"'
                        $proc=Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList $argumentLine -PassThru
                        Write-Json $stream 202 @{ok=$true;message='נפתח חלון PowerShell לשיקום Bluetooth. אשר את הפעולה בחלון.';processId=$proc.Id}
                    } else {
                        Start-Process -FilePath $full
                        $message=if($path -eq '/api/action/install'){'אשף ההתקנה נפתח.'}else{'נפתחה בקרת האוזניות.'}
                        Write-Json $stream 202 @{ok=$true;message=$message}
                    }
                }
            } else {Write-Json $stream 404 @{error='Not found'}}
        } catch {
            try { Write-Json $stream 500 @{error='Internal server error';message=$_.Exception.Message} } catch {}
        } finally { $client.Close() }
    }
} catch {
    Write-Host "שגיאת שרת: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    if($listener){$listener.Stop()}
}
