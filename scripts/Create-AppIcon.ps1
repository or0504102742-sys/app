$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)
$rect = New-Object System.Drawing.Rectangle(8, 8, 240, 240)
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(40,72,190), [System.Drawing.Color]::FromArgb(115,82,220), 45)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 54
$d = $r * 2
$path.AddArc(8, 8, $d, $d, 180, 90)
$path.AddArc(248 - $d, 8, $d, $d, 270, 90)
$path.AddArc(248 - $d, 248 - $d, $d, $d, 0, 90)
$path.AddArc(8, 248 - $d, $d, $d, 90, 90)
$path.CloseFigure()
$g.FillPath($brush, $path)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 17)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
# Minimal graphic of two wireless earbuds
$g.DrawArc($pen, 57, 48, 62, 126, 185, 170)
$g.DrawLine($pen, 88, 140, 88, 198)
$g.DrawArc($pen, 137, 48, 62, 126, 185, 170)
$g.DrawLine($pen, 168, 140, 168, 198)
$dot = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(210,225,255))
$g.FillEllipse($dot, 77, 86, 22, 22)
$g.FillEllipse($dot, 157, 86, 22, 22)
$out = Join-Path $PSScriptRoot '..\src\app.ico'
$hIcon = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($hIcon)
$stream = [System.IO.File]::Create([System.IO.Path]::GetFullPath($out))
$icon.Save($stream)
$stream.Dispose()
$icon.Dispose()
[void][System.Runtime.InteropServices.Marshal]::Release($hIcon)
$g.Dispose(); $bmp.Dispose(); $brush.Dispose(); $pen.Dispose(); $dot.Dispose(); $path.Dispose()
Write-Host "Created app icon: $out"
