[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Switch Barrel (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# the two muzzles of a double-barreled firearm seen from the front, the loaded one filled, and the change between them.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$brush=[Drawing.SolidBrush]::new($ink); $ring=[Drawing.Pen]::new($ink,3.0); $wall=[Drawing.Pen]::new($ink,3.4); $turn=[Drawing.Pen]::new($ink,2.8)
$turn.StartCap='Round'
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $g.DrawEllipse($wall,13.7,29.2,16.6,16.6)                 # the barrel that has fired
  $g.DrawEllipse($wall,33.7,29.2,16.6,16.6)                 # the barrel that fires next
  $g.FillEllipse($brush,37.6,33.1,8.8,8.8)
  $g.DrawArc($turn,22.0,15.0,19.0,20.0,188,140)             # from one to the other
  $g.FillPolygon($brush,[Drawing.PointF[]]@([Drawing.PointF]::new(35.6,20.6),[Drawing.PointF]::new(45.2,18.0),[Drawing.PointF]::new(42.6,27.4)))
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $brush.Dispose(); $ring.Dispose(); $wall.Dispose(); $turn.Dispose(); $bitmap.Dispose() }
