param([switch]$ConfirmRepair)
$ErrorActionPreference='Stop'
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$isAdmin=$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if(-not $isAdmin){
 if($ConfirmRepair){$argumentLine='-NoProfile -ExecutionPolicy Bypass -File "'+$PSCommandPath+'" -ConfirmRepair';Start-Process powershell.exe -Verb RunAs -ArgumentList $argumentLine;Write-Output 'נשלחה בקשת הרשאת מנהל דרך UAC.';exit 0}
 throw 'יש להפעיל כמנהל מערכת.'
}
if(-not $ConfirmRepair){$answer=Read-Host 'הפעולה תפעיל מחדש את שירות Bluetooth ועלולה לנתק התקנים אחרים. להמשיך? (כן/לא)';if($answer -notin @('כן','כן!','y','Y')){Write-Output 'הפעולה בוטלה.';exit 0}}
$service=Get-Service bthserv -ErrorAction Stop
if($service.Status -eq 'Running'){Restart-Service bthserv -Force -ErrorAction Stop}else{Start-Service bthserv -ErrorAction Stop}
Start-Sleep -Seconds 2
$after=Get-Service bthserv -ErrorAction Stop
Write-Output ('מצב שירות Bluetooth לאחר הפעולה: '+$after.Status)
