[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Sword and Pistol (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# a sword crossing a flintlock pistol.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$ring=[Drawing.Pen]::new($ink,3.0); $line=[Drawing.Pen]::new($ink,3.2); $brush=[Drawing.SolidBrush]::new($ink)
$line.StartCap='Round'; $line.EndCap='Round'; $line.LineJoin='Round'
function Points([double[]]$xy) {
  $points=[Drawing.PointF[]]::new($xy.Length/2)
  for ($i=0; $i -lt $points.Length; $i++) { $points[$i]=[Drawing.PointF]::new([single]$xy[2*$i],[single]$xy[2*$i+1]) }
  ,$points
}
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $whole=$g.Save()                                            # the sword, upright on the left
  $g.TranslateTransform(20.5,32.5); $g.RotateTransform(-14.0); $g.ScaleTransform(0.88,0.88)
  $g.FillPolygon($brush,(Points @(0,-21, 2.6,-16.5, 2.6,9, -2.6,9, -2.6,-16.5)))
  $g.DrawLine($line,-6.5,10.5,6.5,10.5)
  $g.DrawLine($line,0,12,0,17)
  $g.FillEllipse($brush,-2.4,16.6,4.8,4.8)
  $g.Restore($whole)
  $whole=$g.Save()                                            # the pistol, muzzle up on the right
  $g.TranslateTransform(43.0,33.5); $g.RotateTransform(-72.0); $g.ScaleTransform(0.92,0.92)
  $g.FillPolygon($brush,(Points @(-8,-3.2, 18,-3.2, 18,1.0, 4,1.0, 3,3.4, -5.0,3.4, -9.5,11.5, -15.0,9.4, -11.2,1.0)))
  $g.DrawLines($line,(Points @(-4.5,-3.6, -7.5,-7.4, -4.0,-8.2)))
  $guard=[Drawing.Pen]::new($ink,2.2); $g.DrawArc($guard,-4.4,0.0,7.4,7.4,0.0,180.0); $guard.Dispose()
  $g.Restore($whole)
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $ring.Dispose(); $line.Dispose(); $brush.Dispose(); $bitmap.Dispose() }
