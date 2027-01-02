[CmdletBinding()]
param([Parameter(Mandatory=$true)][ValidateSet('ghostbane-bullet','prepare-ghostbane','supernatural-awareness','ectoplasmic-anchor','undead-hunter','staggering-shot')][string]$Key,
      [Parameter(Mandatory=$true)][string]$OutputPath)
# Original vector emblems for the Graveslinger (combat-emblem family: 512x512 transparent, single ink, the Rapid Reload ring).
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$bitmap=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$ring=[Drawing.Pen]::new($ink,3.0); $line=[Drawing.Pen]::new($ink,3.2); $thin=[Drawing.Pen]::new($ink,2.4); $brush=[Drawing.SolidBrush]::new($ink)
foreach ($pen in $line,$thin) { $pen.StartCap='Round'; $pen.EndCap='Round'; $pen.LineJoin='Round' }
$clear=[Drawing.SolidBrush]::new([Drawing.Color]::Transparent)
function Points([double[]]$xy) {
  $points=[Drawing.PointF[]]::new($xy.Length/2)
  for ($i=0; $i -lt $points.Length; $i++) { $points[$i]=[Drawing.PointF]::new([single]$xy[2*$i],[single]$xy[2*$i+1]) }
  ,$points
}
# Cuts an opening into what is already drawn.
function Cut([scriptblock]$draw) { $g.CompositingMode='SourceCopy'; & $draw; $g.CompositingMode='SourceOver' }
# A ghost: round head, straight sides, three waves at the hem, two eyes. Head centre at (x,y), half width r.
function Ghost([double]$x,[double]$y,[double]$r,[double]$length) {
  $path=[Drawing.Drawing2D.GraphicsPath]::new()
  $path.AddArc([single]($x-$r),[single]($y-$r),[single](2*$r),[single](2*$r),180,180)
  $b=$y+$length; $w=$r/3.0
  $path.AddLine([single]($x+$r),[single]$y,[single]($x+$r),[single]$b)
  for ($i=0; $i -lt 3; $i++) {
    $right=$x+$r-2*$w*$i
    $path.AddBezier([single]$right,[single]$b,[single]($right-$w*0.5),[single]($b-$r*0.55),[single]($right-$w*1.5),[single]($b-$r*0.55),[single]($right-2*$w),[single]$b)
  }
  $path.CloseFigure(); $g.FillPath($brush,$path); $path.Dispose()
  Cut { $e=$r*0.42; $g.FillEllipse($clear,[single]($x-$r*0.62),[single]($y-$r*0.2),[single]$e,[single]($e*1.35)); $g.FillEllipse($clear,[single]($x+$r*0.2),[single]($y-$r*0.2),[single]$e,[single]($e*1.35)) }
}
# A skull, head centre at (x,y), half width r.
function Skull([double]$x,[double]$y,[double]$r) {
  $g.FillEllipse($brush,[single]($x-$r),[single]($y-$r),[single](2*$r),[single](1.8*$r))
  $g.FillRectangle($brush,[single]($x-$r*0.52),[single]($y+$r*0.5),[single]($r*1.04),[single]($r*0.85))
  Cut {
    $g.FillEllipse($clear,[single]($x-$r*0.64),[single]($y-$r*0.28),[single]($r*0.5),[single]($r*0.55)); $g.FillEllipse($clear,[single]($x+$r*0.14),[single]($y-$r*0.28),[single]($r*0.5),[single]($r*0.55))
    $g.FillPolygon($clear,(Points @($x,($y+$r*0.28),($x+$r*0.15),($y+$r*0.6),($x-$r*0.15),($y+$r*0.6))))
    foreach ($t in -0.2,0.2) { $g.FillRectangle($clear,[single]($x+$r*$t-$r*0.05),[single]($y+$r*0.92),[single]($r*0.1),[single]($r*0.45)) }
  }
}
function Star([double]$x,[double]$y,[double]$r) {
  $xy=[double[]]::new(20)
  for ($i=0; $i -lt 10; $i++) { $d=$r; if ($i % 2) { $d=$r*0.42 }; $a=-[Math]::PI/2+$i*[Math]::PI/5; $xy[2*$i]=$x+$d*[Math]::Cos($a); $xy[2*$i+1]=$y+$d*[Math]::Sin($a) }
  $g.FillPolygon($brush,(Points $xy))
}
try {
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8)
  switch ($Key) {
    'ghostbane-bullet' {                                      # a ball with a ghost in it
      $g.FillEllipse($brush,15.0,15.0,34.0,34.0)
      $keep=$brush; $brush=$clear
      $path=[Drawing.Drawing2D.GraphicsPath]::new(); $path.AddArc(23.5,20.0,17.0,17.0,180,180); $path.AddLine(40.5,28.5,40.5,43.0)
      foreach ($right in 40.5,34.8333,29.1667) { $path.AddBezier([single]$right,43.0,[single]($right-1.4),38.5,[single]($right-4.25),38.5,[single]($right-5.6667),43.0) }
      $path.CloseFigure(); Cut { $g.FillPath($clear,$path) }; $path.Dispose(); $brush=$keep
      $g.FillEllipse($brush,27.0,26.4,3.6,5.0); $g.FillEllipse($brush,33.4,26.4,3.6,5.0)
    }
    'prepare-ghostbane' {                                     # a ghost rising from a mortar
      Ghost 32.0 21.5 8.0 11.5
      $path=[Drawing.Drawing2D.GraphicsPath]::new(); $path.AddArc(18.0,24.5,28.0,25.0,0,180); $path.CloseFigure(); $g.FillPath($brush,$path); $path.Dispose()
      $g.DrawLine($line,16.5,37.0,47.5,37.0); $g.DrawLine($line,25.0,51.0,39.0,51.0)
      $g.DrawLine($line,43.0,34.5,49.0,22.0)
    }
    'supernatural-awareness' {                                # an open eye with a ghost for a pupil
      $path=[Drawing.Drawing2D.GraphicsPath]::new(); $path.AddBezier(11.5,33.0,21.0,17.0,43.0,17.0,52.5,33.0); $path.AddBezier(52.5,33.0,43.0,49.0,21.0,49.0,11.5,33.0)
      $g.DrawPath($line,$path); $path.Dispose()
      Ghost 32.0 31.0 6.6 9.0
      foreach ($l in @(20.5,18.5,17.5,13.8),@(32.0,15.0,32.0,10.8),@(43.5,18.5,46.5,13.8)) { $g.DrawLine($thin,[single]$l[0],[single]$l[1],[single]$l[2],[single]$l[3]) }
    }
    'ectoplasmic-anchor' {                                    # a ghost held by an anchor
      Ghost 32.0 20.0 8.0 9.5
      $g.DrawLine($line,32.0,29.5,32.0,51.0); $g.DrawLine($line,24.5,35.0,39.5,35.0)
      $g.DrawArc($line,17.5,24.5,29.0,26.5,10.0,160.0)
      $g.FillPolygon($brush,(Points @(13.6,44.0,16.8,35.6,22.6,42.6))); $g.FillPolygon($brush,(Points @(50.4,44.0,47.2,35.6,41.4,42.6)))
    }
    'undead-hunter' {                                         # a skull in the sights
      Skull 32.0 30.5 11.0
      $g.DrawEllipse($thin,14.5,14.5,35.0,35.0)
      foreach ($l in @(32.0,10.5,32.0,16.5),@(32.0,47.5,32.0,53.5),@(10.5,32.0,16.5,32.0),@(47.5,32.0,53.5,32.0)) { $g.DrawLine($line,[single]$l[0],[single]$l[1],[single]$l[2],[single]$l[3]) }
    }
    'staggering-shot' {                                       # a reeling skull under three stars
      $whole=$g.Save(); $g.TranslateTransform(32.0,37.5); $g.RotateTransform(18.0); Skull 0.0 0.0 11.5; $g.Restore($whole)
      Star 18.5 22.5 5.2; Star 31.0 15.5 5.2; Star 44.5 19.0 5.2
    }
  }
  $g.DrawEllipse($ring,6.0,6.0,52.0,52.0)
  $bitmap.Save([IO.Path]::GetFullPath($OutputPath),[Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $ring.Dispose(); $line.Dispose(); $thin.Dispose(); $brush.Dispose(); $clear.Dispose(); $bitmap.Dispose() }
