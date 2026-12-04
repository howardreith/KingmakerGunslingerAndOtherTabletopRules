[CmdletBinding()]
param([string]$RepositoryRoot)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $RepositoryRoot) { $RepositoryRoot = Split-Path (Split-Path $PSScriptRoot) }
$source = Join-Path $RepositoryRoot 'assets-source/original-icons/icon-overhaul-v2/production/sources'
$catalog = Get-Content -LiteralPath (Join-Path $RepositoryRoot 'assets-source/original-icons/icon-catalog.json') -Raw | ConvertFrom-Json
$subjects = [ordered]@{
    'bleeding-wound-hp' = @(16,26, 20,21, 25,21, 32,26, 39,21, 44,21, 48,26, 48,32, 44,38, 32,47, 20,38, 16,32)
    'bleeding-wound-strength' = @(18,40, 23,28, 23,20, 28,17, 34,18, 36,22, 33,26, 29,25, 28,34, 35,30, 42,30, 47,34, 47,41, 42,45, 21,45)
    'bleeding-wound-dexterity' = @(16,35, 26,35, 29,32, 35,22, 46,26, 43,34, 46,38, 47,44, 19,44, 14,42)
    'bleeding-wound-constitution' = @(27,22, 31,20, 34,20, 38,22, 47,25, 44,35, 40,39, 39,47, 25,47, 24,39, 20,35, 17,25)
}
foreach ($concept in $catalog.concepts | Where-Object { $_.key -cin $subjects.Keys }) {
    if ($concept.visualReview.status -ceq 'approved') { throw "Approved original is immutable: $($concept.key)" }
}

Add-Type -AssemblyName System.Drawing
function Fill-Shape([Drawing.Graphics]$Canvas, [Drawing.Brush]$Brush, [single[]]$Coordinates) {
    $points = for ($index = 0; $index -lt $Coordinates.Length; $index += 2) {
        [Drawing.PointF]::new($Coordinates[$index], $Coordinates[$index + 1])
    }
    $Canvas.FillPolygon($Brush, [Drawing.PointF[]]$points)
}
foreach ($key in $subjects.Keys) {
    $bitmap = [Drawing.Bitmap]::new(512, 512, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $canvas = [Drawing.Graphics]::FromImage($bitmap)
    $ink = [Drawing.ColorTranslator]::FromHtml('#A6533F')
    $brush = [Drawing.SolidBrush]::new($ink)
    $pen = [Drawing.Pen]::new($ink, 3)
    $negative = [Drawing.Pen]::new([Drawing.Color]::Transparent, 2.7)
    try {
        $canvas.Clear([Drawing.Color]::Transparent)
        $canvas.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $canvas.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $canvas.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
        $canvas.ScaleTransform(8, 8)
        $canvas.DrawEllipse($pen, 6, 6, 52, 52)
        Fill-Shape $canvas $brush $subjects[$key]
        # One drop ties the four conditions together. The dominant shape carries the attribute.
        Fill-Shape $canvas $brush @(46,14, 50,20, 51,23, 49,26, 45,26, 43,23, 43,20)
        $canvas.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
        switch -CaseSensitive ($key) {
            'bleeding-wound-hp' { $canvas.DrawLines($negative, [Drawing.PointF[]]@(
                [Drawing.PointF]::new(20,31), [Drawing.PointF]::new(27,31),
                [Drawing.PointF]::new(30,28), [Drawing.PointF]::new(34,36),
                [Drawing.PointF]::new(38,31), [Drawing.PointF]::new(44,31))) }
            'bleeding-wound-strength' { $canvas.DrawLine($negative, 27, 37, 33, 37) }
            'bleeding-wound-dexterity' {
                $canvas.DrawLine($negative, 32, 34, 38, 34)
                $canvas.DrawLine($negative, 35, 29, 41, 29)
            }
            'bleeding-wound-constitution' {
                $canvas.DrawLine($negative, 32, 25, 32, 43)
                $canvas.DrawLine($negative, 23, 29, 41, 29)
                $canvas.DrawLine($negative, 25, 35, 39, 35)
            }
        }
        $bitmap.Save((Join-Path $source "$key.png"), [Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $canvas.Dispose()
        $bitmap.Dispose()
        $brush.Dispose()
        $pen.Dispose()
        $negative.Dispose()
    }
}
