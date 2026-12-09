param([switch]$JsonOnly)
$ErrorActionPreference='SilentlyContinue'
$issues=New-Object System.Collections.Generic.List[string]
$paired=@();$audio=@();$btStatus='Unknown';$clientInstalled=$false
try{$service=Get-Service -Name bthserv -ErrorAction Stop;$btStatus=[string]$service.Status;if($btStatus -ne 'Running'){$issues.Add('שירות Bluetooth של Windows אינו פועל.')}}catch{$btStatus='NotFound';$issues.Add('לא ניתן לקרוא את שירות Bluetooth.')}
try{
 if(Get-Command Get-PnpDevice -ErrorAction SilentlyContinue){
  $btDevices=@(Get-PnpDevice -Class Bluetooth -ErrorAction Stop)
  if($btDevices.Count -eq 0){$issues.Add('לא נמצאו התקני Bluetooth במנהל ההתקנים.')}
  $paired=@(Get-PnpDevice -ErrorAction Stop|Where-Object{$_.FriendlyName -match 'Galaxy Buds|Buds3|Samsung.*Buds'}|ForEach-Object{[pscustomobject]@{Name=[string]$_.FriendlyName;Status=[string]$_.Status}})
 }else{
  $pnp=@(Get-CimInstance Win32_PnPEntity -ErrorAction Stop)
  $btDevices=@($pnp|Where-Object{$_.PNPClass -eq 'Bluetooth'})
  $paired=@($pnp|Where-Object{$_.Name -match 'Galaxy Buds|Buds3|Samsung.*Buds'}|ForEach-Object{[pscustomobject]@{Name=[string]$_.Name;Status=[string]$_.Status}})
 }
}catch{$issues.Add('קריאת רשימת התקני Bluetooth נכשלה.')}
try{$audio=@(Get-CimInstance Win32_SoundDevice -ErrorAction Stop|ForEach-Object{[pscustomobject]@{Name=[string]$_.Name;Status=[string]$_.Status}})}catch{$issues.Add('לא ניתן לקרוא התקני שמע.')}
try{$apps=@(Get-StartApps|Where-Object{$_.Name -match 'GalaxyBudsClient|Galaxy Buds Client'});$paths=@((Join-Path $env:LOCALAPPDATA 'Programs\GalaxyBudsClient\GalaxyBudsClient.exe'),(Join-Path $env:ProgramFiles 'GalaxyBudsClient\GalaxyBudsClient.exe'));$clientInstalled=($apps.Count -gt 0)-or(@($paths|Where-Object{Test-Path $_}).Count -gt 0)}catch{}
if(-not $clientInstalled){$issues.Add('GalaxyBudsClient לא זוהה כהתקנה מקומית.')}
if($paired.Count -eq 0){$issues.Add('לא זוהה התקן Galaxy Buds ברשימת Windows; אין בכך הוכחה שהאוזניות אינן מחוברות.')}
$result=[pscustomobject]@{CheckedAt=(Get-Date).ToString('o');BluetoothService=$btStatus;ClientInstalled=[bool]$clientInstalled;PairedDevices=@($paired);AudioEndpoints=@($audio);Issues=@($issues.ToArray());HealthScore=[int][Math]::Max(0,100-($issues.Count*15));ReadOnly=$true;Note='אבחון Windows לקריאה בלבד; אינו קורא סוללה ואינו מאמת שליטה באוזניות.'}
if($JsonOnly){$result|ConvertTo-Json -Depth 6 -Compress}else{$result|Format-List}
