$ErrorActionPreference = 'Stop'
$AppRoot = [IO.Path]::GetFullPath($PSScriptRoot)
$Port = 47831
$BaseUrl = "http://127.0.0.1:$Port/"
$Listener = [System.Net.HttpListener]::new()
$Listener.Prefixes.Add($BaseUrl)

function Send-Response {
    param(
        [Parameter(Mandatory)] [System.Net.HttpListenerResponse] $Response,
        [Parameter(Mandatory)] [int] $StatusCode,
        [Parameter(Mandatory)] [string] $ContentType,
        [Parameter(Mandatory)] [byte[]] $Body
    )
    $Response.StatusCode = $StatusCode
    $Response.ContentType = $ContentType
    $Response.Headers['Cache-Control'] = 'no-store'
    $Response.Headers['X-Content-Type-Options'] = 'nosniff'
    $Response.ContentLength64 = $Body.Length
    if ($Body.Length -gt 0) {
        $Response.OutputStream.Write($Body, 0, $Body.Length)
    }
    $Response.Close()
}

function Send-Json {
    param([System.Net.HttpListenerResponse] $Response, [object] $Data)
    $json = ConvertTo-Json -InputObject $Data -Depth 8
    $bytes = [Text.Encoding]::UTF8.GetBytes($json)
    Send-Response -Response $Response -StatusCode 200 -ContentType 'application/json; charset=utf-8' -Body $bytes
}

function Get-BudsDiagnostics {
    $osInfo = $null
    try {
        $os = Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop
        $osInfo = [pscustomobject]@{
            name = $os.Caption
            version = $os.Version
            architecture = $os.OSArchitecture
        }
    } catch {
        $osInfo = [pscustomobject]@{ name = 'לא זמין'; version = $null; architecture = $null }
    }

    $bluetooth = @()
    $buds = @()
    if (Get-Command -Name Get-PnpDevice -ErrorAction SilentlyContinue) {
        try {
            $bluetooth = @(Get-PnpDevice -Class Bluetooth -ErrorAction Stop | ForEach-Object {
                [pscustomobject]@{ name = $_.FriendlyName; status = $_.Status }
            })
        } catch { $bluetooth = @() }
        try {
            $buds = @(Get-PnpDevice -ErrorAction Stop |
                Where-Object { $_.FriendlyName -match 'Galaxy Buds|Buds3|Samsung.*Buds' } |
                ForEach-Object {
                    [pscustomobject]@{ class = $_.Class; name = $_.FriendlyName; status = $_.Status }
                })
        } catch { $buds = @() }
    } else {
        try {
            $pnp = @(Get-CimInstance -ClassName Win32_PnPEntity -ErrorAction Stop)
            $bluetooth = @($pnp | Where-Object { $_.PNPClass -eq 'Bluetooth' } | ForEach-Object {
                [pscustomobject]@{ name = $_.Name; status = $_.Status }
            })
            $buds = @($pnp | Where-Object { $_.Name -match 'Galaxy Buds|Buds3|Samsung.*Buds' } | ForEach-Object {
                [pscustomobject]@{ class = $_.PNPClass; name = $_.Name; status = $_.Status }
            })
        } catch { $bluetooth = @(); $buds = @() }
    }

    [pscustomobject]@{
        collectedAt = (Get-Date).ToString('o')
        readOnly = $true
        windows = $osInfo
        bluetoothAdapters = @($bluetooth)
        galaxyBudsDevices = @($buds)
        note = 'אבחון לקריאה בלבד. לא בוצע צימוד, חיבור או שינוי בהגדרות.'
    }
}

function Get-LocalFile {
    param([string] $RequestPath)
    if ([string]::IsNullOrWhiteSpace($RequestPath) -or $RequestPath -eq '/') {
        $RequestPath = '/index.html'
    }
    $relative = [Uri]::UnescapeDataString($RequestPath).TrimStart('/')
    if ($relative -match '(^|[\\/])\.\.([\\/]|$)' -or $relative -match '^[A-Za-z]:' -or $relative.Contains([char]0)) {
        return $null
    }
    $relative = $relative.Replace('/', [IO.Path]::DirectorySeparatorChar)
    $candidate = [IO.Path]::GetFullPath((Join-Path $AppRoot $relative))
    $rootPrefix = $AppRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $candidate.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        return $null
    }
    if (-not (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        return $null
    }
    return $candidate
}

try {
    $Listener.Start()
    Write-Host "Galaxy Buds Studio פועל בכתובת $BaseUrl" -ForegroundColor Cyan
    Write-Host 'השאר את החלון פתוח בזמן השימוש. Ctrl+C לעצירה.' -ForegroundColor Gray
    Start-Process $BaseUrl

    while ($Listener.IsListening) {
        $Context = $Listener.GetContext()
        try {
            $Request = $Context.Request
            $Response = $Context.Response
            if ($Request.HttpMethod -notin @('GET', 'HEAD')) {
                $body = [Text.Encoding]::UTF8.GetBytes('Method not allowed')
                Send-Response -Response $Response -StatusCode 405 -ContentType 'text/plain; charset=utf-8' -Body $body
                continue
            }

            $path = $Request.Url.AbsolutePath
            if ($path -eq '/api/status') {
                Send-Json -Response $Response -Data ([pscustomobject]@{
                    service = 'GalaxyBudsStudio'
                    status = 'running'
                    port = $Port
                })
                continue
            }
            if ($path -eq '/api/diagnostics') {
                Send-Json -Response $Response -Data (Get-BudsDiagnostics)
                continue
            }

            $file = Get-LocalFile -RequestPath $path
            if ($null -eq $file) {
                Send-Response -Response $Response -StatusCode 404 -ContentType 'text/plain; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes('Not found'))
                continue
            }

            $mime = switch ([IO.Path]::GetExtension($file).ToLowerInvariant()) {
                '.html' { 'text/html; charset=utf-8' }
                '.css'  { 'text/css; charset=utf-8' }
                '.js'   { 'application/javascript; charset=utf-8' }
                '.json' { 'application/json; charset=utf-8' }
                '.svg'  { 'image/svg+xml' }
                '.ps1'  { 'text/plain; charset=utf-8' }
                '.bat'  { 'application/octet-stream' }
                default { 'application/octet-stream' }
            }
            $bytes = [IO.File]::ReadAllBytes($file)
            if ($Request.HttpMethod -eq 'HEAD') { $bytes = [byte[]]@() }
            Send-Response -Response $Response -StatusCode 200 -ContentType $mime -Body $bytes
        } catch {
            try {
                if (-not $Context.Response.OutputStream.CanWrite) { continue }
                $message = [Text.Encoding]::UTF8.GetBytes('Internal server error')
                Send-Response -Response $Context.Response -StatusCode 500 -ContentType 'text/plain; charset=utf-8' -Body $message
            } catch { }
        }
    }
} catch {
    Write-Host ''
    Write-Host "לא ניתן להפעיל את השרת: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'בדוק אם היציאה 47831 תפוסה או אם Windows חסם את HttpListener.' -ForegroundColor Yellow
    Read-Host 'לחץ Enter לסיום'
} finally {
    if ($Listener.IsListening) { $Listener.Stop() }
    $Listener.Close()
}
