$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$icoPath = Join-Path $root 'app.ico'

$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# rounded-square background
$bgBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(43, 47, 55))
$bgRect = New-Object System.Drawing.Rectangle(12, 12, 232, 232)
$bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$radius = 56
$bgPath.AddArc($bgRect.X, $bgRect.Y, $radius, $radius, 180, 90)
$bgPath.AddArc($bgRect.Right - $radius, $bgRect.Y, $radius, $radius, 270, 90)
$bgPath.AddArc($bgRect.Right - $radius, $bgRect.Bottom - $radius, $radius, $radius, 0, 90)
$bgPath.AddArc($bgRect.X, $bgRect.Bottom - $radius, $radius, $radius, 90, 90)
$bgPath.CloseFigure()
$g.FillPath($bgBrush, $bgPath)

# droplet
$dropBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(96, 165, 250))
$dropPoints = @(
    (New-Object System.Drawing.PointF(128, 42)),
    (New-Object System.Drawing.PointF(62, 148)),
    (New-Object System.Drawing.PointF(194, 148))
)
$g.FillPolygon($dropBrush, $dropPoints)
$circleRect = New-Object System.Drawing.RectangleF(74, 108, 108, 108)
$g.FillEllipse($dropBrush, $circleRect)

# highlight
$hlBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(120, 255, 255, 255))
$hlRect = New-Object System.Drawing.RectangleF(104, 92, 30, 46)
$g.FillEllipse($hlBrush, $hlRect)

# save as PNG then wrap into ICO
$png = New-Object System.IO.MemoryStream
$bmp.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $png.ToArray()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)          # reserved
$bw.Write([UInt16]1)          # type: icon
$bw.Write([UInt16]1)          # count
$bw.Write([Byte]0)            # width 256
$bw.Write([Byte]0)            # height 256
$bw.Write([Byte]0)            # colors
$bw.Write([Byte]0)            # reserved
$bw.Write([UInt16]1)          # planes
$bw.Write([UInt16]32)         # bpp
$bw.Write([UInt32]$pngBytes.Length)
$bw.Write([UInt32]22)         # offset of PNG data
$bw.Write($pngBytes)
$bw.Close()
$fs.Close()

$g.Dispose()
$bmp.Dispose()

Write-Host "Icon generated: $icoPath"
