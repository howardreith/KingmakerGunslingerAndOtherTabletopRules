[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Signature Deed (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# a gunslinger's star over a signed flourish.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$ring=[Drawing.Pen]::new($ink,3.0); $sign=[Drawing.Pen]::new($ink,3.4); $brush=[Drawing.SolidBrush]::new($ink)
$sign.StartCap='Round'; $sign.EndCap='Round'; $sign.LineJoin='Round'
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $star=[Drawing.PointF[]]::new(10)
  for ($i=0; $i -lt 10; $i++) {                               # the star
    $radius=if ($i % 2) { 5.0 } else { 12.0 }; $angle=-[Math]::PI/2+$i*[Math]::PI/5
    $star[$i]=[Drawing.PointF]::new([single](32+$radius*[Math]::Cos($angle)),[single](23.5+$radius*[Math]::Sin($angle)))
  }
  $g.FillPolygon($brush,$star)
  $line=@(15.5,43.0, 20.0,33.5, 26.5,35.0, 23.5,42.0, 21.0,48.5, 28.5,47.0, 32.0,42.0, 34.5,38.0, 38.0,39.5, 36.0,43.5, 34.5,47.5, 41.0,46.5, 48.5,38.5)
  $points=[Drawing.PointF[]]::new($line.Count/2)
  for ($i=0; $i -lt $points.Length; $i++) { $points[$i]=[Drawing.PointF]::new([single]$line[2*$i],[single]$line[2*$i+1]) }
  $g.DrawBeziers($sign,$points)                               # the signature
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $ring.Dispose(); $sign.Dispose(); $brush.Dispose(); $bitmap.Dispose() }
