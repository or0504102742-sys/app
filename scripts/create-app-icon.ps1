$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)
$rect = New-Object System.Drawing.Rectangle(8,8,240,240)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$radius = 54
$path.AddArc(8,8,$radius,$radius,180,90)
$path.AddArc(248-$radius,8,$radius,$radius,270,90)
$path.AddArc(248-$radius,248-$radius,$radius,$radius,0,90)
$path.AddArc(8,248-$radius,$radius,$radius,90,90)
$path.CloseFigure()
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect,[System.Drawing.Color]::FromArgb(82,101,190),[System.Drawing.Color]::FromArgb(35,43,88),35)
$g.FillPath($brush,$path)
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$shade = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220,232,245))
# Two stylized, tactile earbud silhouettes
$g.FillEllipse($white,57,48,62,82)
$g.FillRoundedRectangle
$g.FillEllipse($white,137,48,62,82)
$g.FillRectangle($white,72,100,31,95)
$g.FillRectangle($white,152,100,31,95)
$g.FillEllipse($shade,73,54,30,42)
$g.FillEllipse($shade,153,54,30,42)
$accent = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(115,139,232))
$g.FillEllipse($accent,77,147,21,21)
$g.FillEllipse($accent,157,147,21,21)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(190,255,255,255),5)
$g.DrawArc($pen,43,35,80,110,200,140)
$g.DrawArc($pen,133,35,80,110,200,140)
$hicon = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($hicon)
$out = Join-Path $PWD 'src/app.ico'
$stream = [System.IO.File]::Create($out)
$icon.Save($stream)
$stream.Dispose()
$icon.Dispose()
[void][System.Runtime.InteropServices.Marshal]::Release($hicon)
$pen.Dispose(); $accent.Dispose(); $shade.Dispose(); $white.Dispose(); $brush.Dispose(); $path.Dispose(); $g.Dispose(); $bmp.Dispose()
Write-Host "Created $out"
