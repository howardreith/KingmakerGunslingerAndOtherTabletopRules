[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Snap Shot (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# a close target with an arrow already in it.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$ring=[Drawing.Pen]::new($ink,3.0); $line=[Drawing.Pen]::new($ink,3.2); $brush=[Drawing.SolidBrush]::new($ink)
$line.StartCap='Round'; $line.EndCap='Round'; $line.LineJoin='Round'
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $g.TranslateTransform(32.0,32.0); $g.ScaleTransform(0.9,0.9); $g.TranslateTransform(-31.5,-31.5)
  $g.DrawArc($line,12.5,21.5,29.0,29.0,-20.0,290.0)          # the target, open where the arrow comes in
  $g.DrawLine($line,27.0,36.0,45.0,18.0)                     # the shaft
  $g.FillPolygon($brush,[Drawing.PointF[]]@([Drawing.PointF]::new(21.0,42.0),[Drawing.PointF]::new(24.5,30.0),[Drawing.PointF]::new(33.0,38.5)))
  $g.DrawLine($line,39.5,23.5,39.5,15.0); $g.DrawLine($line,39.5,23.5,48.0,23.5)   # the fletching
  $g.DrawLine($line,44.0,19.0,44.0,12.5); $g.DrawLine($line,44.0,19.0,50.5,19.0)
  $g.ResetTransform(); $g.ScaleTransform(8,8)
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $ring.Dispose(); $line.Dispose(); $brush.Dispose(); $bitmap.Dispose() }
