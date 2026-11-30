$ErrorActionPreference = 'Stop'
# Build a 64x64, 32-bit ICO directly. This avoids GDI/System.Drawing dependencies on hosted runners.
$size = 64
$rgba = New-Object byte[] ($size * $size * 4)
function Get-SegmentDistance([double]$px,[double]$py,[double]$x1,[double]$y1,[double]$x2,[double]$y2) {
    $dx = $x2 - $x1; $dy = $y2 - $y1
    $length2 = $dx*$dx + $dy*$dy
    $t = 0.0
    if ($length2 -gt 0) { $t = [Math]::Max(0.0,[Math]::Min(1.0,(($px-$x1)*$dx+($py-$y1)*$dy)/$length2)) }
    $qx = $x1 + $t*$dx; $qy = $y1 + $t*$dy
    return [Math]::Sqrt(($px-$qx)*($px-$qx)+($py-$qy)*($py-$qy))
}
for ($y=0; $y -lt $size; $y++) {
  for ($x=0; $x -lt $size; $x++) {
    $cx = [Math]::Max(8.0,[Math]::Min(56.0,$x))
    $cy = [Math]::Max(8.0,[Math]::Min(56.0,$y))
    $inside = (($x-$cx)*($x-$cx)+($y-$cy)*($y-$cy)) -le 8.0*8.0
    $i = (($y*$size)+$x)*4
    if (-not $inside) { continue }
    $t = ($x+$y)/(2.0*($size-1))
    $red = [int](40 + (115-40)*$t)
    $green = [int](72 + (82-72)*$t)
    $blue = [int](190 + (220-190)*$t)
    # Two stylized earbuds: bright curved upper stems and rounded lower stems.
    $d = 100.0
    $v = Get-SegmentDistance $x $y 22 16 18 20; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 18 20 17 26; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 17 26 22 32; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 22 32 22 49; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 42 16 46 20; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 46 20 47 26; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 47 26 42 32; if ($v -lt $d) { $d=$v }
    $v = Get-SegmentDistance $x $y 42 32 42 49; if ($v -lt $d) { $d=$v }
    $white = $d -le 3.0
    if ($white) { $red=255; $green=255; $blue=255 }
    $dot = ((($x-22)*($x-22)+($y-25)*($y-25)) -le 3) -or ((($x-42)*($x-42)+($y-25)*($y-25)) -le 3)
    if ($dot) { $red=210; $green=225; $blue=255 }
    $rgba[$i] = [byte]$blue
    $rgba[$i+1] = [byte]$green
    $rgba[$i+2] = [byte]$red
    $rgba[$i+3] = 255
  }
}
$andMask = New-Object byte[] ($size * 8)
$pixelBytes = $rgba.Length
$maskBytes = $andMask.Length
$resourceBytes = 40 + $pixelBytes + $maskBytes
$out = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\src\app.ico'))
$stream = [System.IO.File]::Create($out)
$writer = New-Object System.IO.BinaryWriter($stream)
try {
  $writer.Write([UInt16]0); $writer.Write([UInt16]1); $writer.Write([UInt16]1)
  $writer.Write([byte]$size); $writer.Write([byte]$size); $writer.Write([byte]0); $writer.Write([byte]0)
  $writer.Write([UInt16]1); $writer.Write([UInt16]32); $writer.Write([UInt32]$resourceBytes); $writer.Write([UInt32]22)
  $writer.Write([UInt32]40); $writer.Write([Int32]$size); $writer.Write([Int32]($size*2))
  $writer.Write([UInt16]1); $writer.Write([UInt16]32); $writer.Write([UInt32]0)
  $writer.Write([UInt32]$pixelBytes); $writer.Write([Int32]0); $writer.Write([Int32]0)
  $writer.Write([UInt32]0); $writer.Write([UInt32]0)
  # DIB pixel rows are stored bottom-up.
  for ($row=($size-1); $row -ge 0; $row--) {
    $start=$row*$size*4
    $writer.Write($rgba,$start,$size*4)
  }
  $writer.Write($andMask)
}
finally { $writer.Dispose(); $stream.Dispose() }
Write-Host "Created custom application icon: $out"
