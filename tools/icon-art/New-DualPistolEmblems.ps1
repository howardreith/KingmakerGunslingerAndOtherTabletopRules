[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory)
# Original vector emblems (combat-emblem family: 512x512 transparent sources on the native-10 / Rapid Reload ring
# scaffold, 64x64 exports) for the dual-pistol mission's new concepts. Candidates for owner visual review only; they
# replace no installed sprite until approved. No image model, no repainting, no source pixels from other art.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# SUPERSEDED: owner pack r1 (assets-source/original-icons/dual-pistols/owner-pack-r1) is the integrated revision of these
# five concepts. This generator only reproduces the earlier unapproved comparison sheet and never writes into the
# production authority, the owner pack, assets/game/icons or a non-empty directory.
$dir=[IO.Path]::GetFullPath($OutputDirectory)
$normalized=$dir.Replace([string][char]92,'/').ToLowerInvariant()
foreach($protected in 'original-icons/icon-overhaul-v2/production','original-icons/dual-pistols/owner-pack-r1','assets/game/icons'){
  if($normalized.Contains($protected)){ throw "Refusing to write superseded candidates into $protected." } }
if((Test-Path -LiteralPath $dir) -and @(Get-ChildItem -LiteralPath $dir -Force).Count){ throw "Refusing to overwrite the non-empty directory $dir." }
New-Item -ItemType Directory -Force -Path (Join-Path $dir 'sources'),(Join-Path $dir 'exports') | Out-Null

function New-Canvas { $b=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format32bppArgb); $g=[Drawing.Graphics]::FromImage($b)
  $g.Clear([Drawing.Color]::Transparent); $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.CompositingQuality='HighQuality'
  $g.ScaleTransform(8,8); return @($b,$g) }
function Fill-Shape([Drawing.Graphics]$G,[Drawing.Brush]$B,[single[]]$XY){
  $points=for($i=0;$i -lt $XY.Length;$i+=2){[Drawing.PointF]::new($XY[$i],$XY[$i+1])}; $G.FillPolygon($B,[Drawing.PointF[]]$points) }
# An early flintlock pistol facing right, in a 64-unit space: barrel, lock, curved grip, trigger guard.
function Draw-Pistol([Drawing.Graphics]$G,[Drawing.Brush]$B,[Drawing.Pen]$P,[single]$X,[single]$Y,[single]$Angle,[single]$Scale,[switch]$Mirror){
  $state=$G.Save(); $G.TranslateTransform($X,$Y); $G.RotateTransform($Angle); $G.ScaleTransform($(if($Mirror){-$Scale}else{$Scale}),$Scale)
  Fill-Shape $G $B @(-12,-3, 14,-3, 15,-1.5, 14,0, -4,0, -5,1)                 # barrel and stock line
  Fill-Shape $G $B @(-12,-3, -6,-3, -6,1, -9,11, -14,12, -15,9, -12,1)        # curved grip
  Fill-Shape $G $B @(-9,-5.5, -6,-5.5, -5.5,-3, -9,-3)                         # flint hammer
  $G.DrawArc($P,-7.5,-0.5,5.0,5.0,0,180)                                      # trigger guard
  $G.Restore($state) }

$ink=[Drawing.ColorTranslator]::FromHtml('#A6533F')
$specs=@(
  @{ Key='gun-twirling'; Draw={ param($g,$b,$p,$thin)
      Draw-Pistol $g $b $p 32 33 -18 1.0
      $g.DrawArc($thin,13,13,38,38,200,110); $g.DrawArc($thin,13,13,38,38,20,110)
      Fill-Shape $g $b @(47.5,21, 51,27, 45,25.5); Fill-Shape $g $b @(16.5,43, 13,37, 19,38.5) } },
  @{ Key='quick-draw'; Draw={ param($g,$b,$p,$thin)
      # A sword drawn hilt-first out of its scabbard, with draw strokes: drawing any weapon.
      $g.FillEllipse($b,29.5,11,5,5)
      Fill-Shape $g $b @(30.5,15, 33.5,15, 33.5,23, 30.5,23)
      Fill-Shape $g $b @(24,23, 40,23, 40,26, 24,26)
      Fill-Shape $g $b @(30,26, 34,26, 33.5,36, 30.5,36)
      Fill-Shape $g $b @(27.5,36, 36.5,36, 35,52, 32,55, 29,52)
      $g.DrawLine($thin,22,20,22,32); $g.DrawLine($thin,42,20,42,32); $g.DrawLine($thin,18,24,18,30); $g.DrawLine($thin,46,24,46,30) } },
  @{ Key='amateur-gunslinger'; Draw={ param($g,$b,$p,$thin)
      Draw-Pistol $g $b $p 30 37 0 0.95
      # A single small grit spark above the muzzle: a first measure of grit.
      Fill-Shape $g $b @(46,16, 47.5,20.5, 52,22, 47.5,23.5, 46,28, 44.5,23.5, 40,22, 44.5,20.5) } },
  @{ Key='extra-grit'; Draw={ param($g,$b,$p,$thin)
      # Two grit sparks, the larger in front, with a plus: more grit.
      Fill-Shape $g $b @(28,12, 31,22, 41,25, 31,28, 28,38, 25,28, 15,25, 25,22)
      Fill-Shape $g $b @(42,30, 43.5,34.5, 48,36, 43.5,37.5, 42,42, 40.5,37.5, 36,36, 40.5,34.5)
      $g.DrawLine($p,22,39,22,47); $g.DrawLine($p,18,43,26,43) } },
  @{ Key='use-off-hand-pistol'; Draw={ param($g,$b,$p,$thin)
      # Two pistols, the off-hand one emphasized and marked by a pointer: choose which pistol acts.
      Draw-Pistol $g $b $p 35 24 0 0.7
      Draw-Pistol $g $b $p 35 40 0 0.95 -Mirror
      Fill-Shape $g $b @(18.5,39, 12.5,35.5, 12.5,42.5) } }
)
$report=@()
foreach($spec in $specs){
  $canvas=New-Canvas; $bitmap=$canvas[0]; $g=$canvas[1]
  $brush=[Drawing.SolidBrush]::new($ink); $pen=[Drawing.Pen]::new($ink,3.0); $thin=[Drawing.Pen]::new($ink,2.2)
  $pen.StartCap=$pen.EndCap='Round'; $thin.StartCap=$thin.EndCap='Round'
  try {
    $g.DrawEllipse($pen,6.0,6.0,52.0,52.0)
    & $spec.Draw $g $brush $pen $thin
    $source=Join-Path $dir ("sources\" + $spec.Key + '-512.png'); $bitmap.Save($source,[Drawing.Imaging.ImageFormat]::Png)
  } finally { $g.Dispose(); $brush.Dispose(); $pen.Dispose(); $thin.Dispose() }
  $small=[Drawing.Bitmap]::new(64,64,[Drawing.Imaging.PixelFormat]::Format32bppArgb); $s=[Drawing.Graphics]::FromImage($small)
  try {
    $s.InterpolationMode='HighQualityBicubic'; $s.PixelOffsetMode='HighQuality'; $s.CompositingQuality='HighQuality'; $s.CompositingMode='SourceCopy'
    $attr=[Drawing.Imaging.ImageAttributes]::new(); $attr.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $s.DrawImage($bitmap,[Drawing.Rectangle]::new(0,0,64,64),0,0,512,512,[Drawing.GraphicsUnit]::Pixel,$attr)
    $export=Join-Path $dir ("exports\" + $spec.Key + '-64.png'); $small.Save($export,[Drawing.Imaging.ImageFormat]::Png)
  } finally { $s.Dispose(); $small.Dispose(); $bitmap.Dispose() }
  $report+=[ordered]@{ key=$spec.Key; source=(Get-FileHash -Algorithm SHA256 $source).Hash.ToLowerInvariant(); export=(Get-FileHash -Algorithm SHA256 $export).Hash.ToLowerInvariant() }
}
$report | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $dir 'candidates.json')
$report | ForEach-Object { '{0} source={1} export={2}' -f $_.key,$_.source,$_.export }
