[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Fire Both Barrels (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# the two barrels of a double-barreled firearm seen from the side, and the two balls that leave them together.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$brush=[Drawing.SolidBrush]::new($ink); $ring=[Drawing.Pen]::new($ink,3.0); $turn=[Drawing.Pen]::new($ink,2.2)
$turn.StartCap='Round'; $turn.EndCap='Round'
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $g.FillRectangle($brush,13.0,20.4,3.6,23.2)               # the breech
  foreach ($side in -1.0,1.0) {
    $y=32.0+$side*5.4
    $g.FillRectangle($brush,[single]13.0,[single]($y-4.0),[single]20.5,[single]8.0)                            # a barrel
    $g.DrawLine($turn,[single]36.6,[single]($y+$side*4.6),[single]41.4,[single]($y+$side*8.0))                 # its blast
    $g.FillEllipse($brush,[single]39.6,[single]($y+$side*0.4-3.9),[single]7.8,[single]7.8)                     # its ball
  }
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $brush.Dispose(); $ring.Dispose(); $turn.Dispose(); $bitmap.Dispose() }
