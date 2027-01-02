[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblem for Cancel Deadeye (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring):
# Deadeye's sight on a target, crossed out.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$ring=[Drawing.Pen]::new($ink,3.0); $sight=[Drawing.Pen]::new($ink,3.4); $bar=[Drawing.Pen]::new($ink,5.2)
$gap=[Drawing.Pen]::new([Drawing.Color]::Transparent,9.6)
$sight.StartCap='Flat'; $sight.EndCap='Flat'; $bar.StartCap='Round'; $bar.EndCap='Round'
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  $g.DrawEllipse($sight,20.5,20.5,23.0,23.0)                 # the sight
  foreach ($line in @(32.0,11.5,32.0,21.5),@(32.0,42.5,32.0,52.5),@(11.5,32.0,21.5,32.0),@(42.5,32.0,52.5,32.0)) {
    $g.DrawLine($sight,[single]$line[0],[single]$line[1],[single]$line[2],[single]$line[3])
  }
  $g.CompositingMode='SourceCopy'
  $g.DrawLine($gap,15.5,48.5,48.5,15.5)                      # a clear edge along the bar
  $g.CompositingMode='SourceOver'
  $g.DrawLine($bar,15.5,48.5,48.5,15.5)                      # crossed out
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $ring.Dispose(); $sight.Dispose(); $bar.Dispose(); $gap.Dispose(); $bitmap.Dispose() }
