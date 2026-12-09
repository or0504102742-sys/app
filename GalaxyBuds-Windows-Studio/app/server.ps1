$ErrorActionPreference='Stop'
$Root=Split-Path -Parent $MyInvocation.MyCommand.Path
$Port=47831
$Prefix="http://127.0.0.1:$Port/"
$listener=[System.Net.HttpListener]::new()
$listener.Prefixes.Add($Prefix)
function Reply($c,[int]$status,[string]$type,[byte[]]$bytes){$c.Response.StatusCode=$status;$c.Response.ContentType=$type;$c.Response.Headers['Cache-Control']='no-store';$c.Response.ContentLength64=$bytes.Length;$c.Response.OutputStream.Write($bytes,0,$bytes.Length);$c.Response.OutputStream.Close()}
function Json($c,$data){$b=[Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $data -Depth 6));Reply $c 200 'application/json; charset=utf-8' $b}
function Diagnostics {
 $os=Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
 $bt=@(Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue|%{[pscustomobject]@{name=$_.FriendlyName;status=$_.Status}})
 $buds=@(Get-PnpDevice -ErrorAction SilentlyContinue|?{$_.FriendlyName -match 'Galaxy Buds|Buds3|Samsung.*Buds'}|%{[pscustomobject]@{class=$_.Class;name=$_.FriendlyName;status=$_.Status}})
 [pscustomobject]@{collectedAt=(Get-Date).ToString('o');readOnly=$true;windows=$os|Select-Object Caption,Version,OSArchitecture;bluetoothAdapters=$bt;galaxyBudsDevices=$buds;note='אבחון לקריאה בלבד; לא בוצע צימוד או שינוי.'}
}
try {
 $listener.Start();Start-Process $Prefix
 Write-Host "Galaxy Buds Studio פעיל ב-$Prefix. סגור חלון זה כדי לעצור." -ForegroundColor Cyan
 while($listener.IsListening){
  $c=$listener.GetContext()
  try{
   $path=[Uri]::UnescapeDataString($c.Request.Url.AbsolutePath)
   if($path -eq '/api/status'){Json $c ([pscustomobject]@{service='GalaxyBudsStudio';status='running';port=$Port});continue}
   if($path -eq '/api/diagnostics'){Json $c (Diagnostics);continue}
   if($path -eq '/'){$path='/index.html'}
   $relative=$path.TrimStart('/').Replace('/',[IO.Path]::DirectorySeparatorChar)
   $file=[IO.Path]::GetFullPath((Join-Path $Root $relative))
   $rootPrefix=[IO.Path]::GetFullPath($Root+[IO.Path]::DirectorySeparatorChar)
   if(!$file.StartsWith($rootPrefix,[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $file -PathType Leaf)){Reply $c 404 'text/plain; charset=utf-8' ([Text.Encoding]::UTF8.GetBytes('Not found'));continue}
   $mime=switch([IO.Path]::GetExtension($file).ToLowerInvariant()){'.html'{'text/html; charset=utf-8'}'.css'{'text/css; charset=utf-8'}'.js'{'application/javascript; charset=utf-8'}'.json'{'application/json; charset=utf-8'}'.svg'{'image/svg+xml'}default{'application/octet-stream'}}
   Reply $c 200 $mime ([IO.File]::ReadAllBytes($file))
  }catch{try{Reply $c 500 'text/plain; charset=utf-8' ([Text.Encoding]::UTF8.GetBytes('Internal server error'))}catch{}}
 }
}catch{Write-Host "שגיאה בהפעלת השרת: $($_.Exception.Message)" -ForegroundColor Red;Read-Host 'לחץ Enter לסיום'}
finally{$listener.Stop();$listener.Close()}
