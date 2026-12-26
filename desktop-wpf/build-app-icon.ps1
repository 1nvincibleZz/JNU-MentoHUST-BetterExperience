param([string]$OutputDirectory = '')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase
$output = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $PSScriptRoot 'Assets' }
New-Item -ItemType Directory -Path $output -Force | Out-Null
[xml]$svg = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'Assets\AppEmblem.svg')
# The official SVG's first root group is the seal; the second is the wordmark.
$seal = $svg.DocumentElement.SelectSingleNode('*[local-name()="g"][1]')
$drawing = New-Object Windows.Media.DrawingGroup
foreach ($path in $seal.SelectNodes('.//*[local-name()="path"]')) {
    if ($path.HasAttribute('transform') -or $path.HasAttribute('style')) { throw 'Unsupported SVG path attributes.' }
    $geometry = [Windows.Media.Geometry]::Parse('F1 ' + $path.GetAttribute('d'))
    $brush = [Windows.Media.BrushConverter]::new().ConvertFromInvariantString($path.GetAttribute('fill'))
    $drawing.Children.Add([Windows.Media.GeometryDrawing]::new($brush, $null, $geometry))
}
if ($drawing.Children.Count -eq 0) { throw 'The official SVG contains no seal paths.' }
$drawing.Freeze()
$bounds = $drawing.Bounds
$extent = [Math]::Max($bounds.Width, $bounds.Height)
function ConvertTo-IconFrame($bitmap) {
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = New-Object IO.MemoryStream
    try {
        $encoder.Save($stream)
        [pscustomobject]@{ Size = $bitmap.PixelWidth; Bytes = $stream.ToArray() }
    } finally { $stream.Dispose() }
}

function Write-IconFile([string]$name, $frames) {
    $file = [IO.File]::Create((Join-Path $output $name))
    $writer = [IO.BinaryWriter]::new($file)
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
        $offset = 6 + 16 * $frames.Count
        foreach ($frame in $frames) {
            $dimension = if ($frame.Size -eq 256) { 0 } else { $frame.Size }
            $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
            $writer.Write([byte]0); $writer.Write([byte]0)
            $writer.Write([uint16]1); $writer.Write([uint16]32)
            $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Bytes) }
    } finally { $writer.Dispose() }
    Write-Output "APP_ICON_BUILD_PASS: $output/$name ($($frames.Count) transparent sizes)"
}

$frames = @()
foreach ($size in @(16, 20, 24, 32, 40, 48, 64, 128, 256)) {
    $visual = New-Object Windows.Media.DrawingVisual
    $context = $visual.RenderOpen()
    # Half a pixel protects the outer rim; the rest of the square stays transparent.
    $scale = ($size - 1.0) / $extent
    $context.PushTransform([Windows.Media.MatrixTransform]::new($scale, 0, 0, $scale,
        ($size - $bounds.Width * $scale) / 2 - $bounds.X * $scale,
        ($size - $bounds.Height * $scale) / 2 - $bounds.Y * $scale))
    # Retain the official white interior without a square background.
    $context.DrawEllipse([Windows.Media.Brushes]::White, $null,
        [Windows.Point]::new($bounds.X + $bounds.Width / 2, $bounds.Y + $bounds.Height / 2),
        $bounds.Width / 2, $bounds.Height / 2)
    $context.DrawDrawing($drawing)
    $context.Pop()
    $context.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size, $size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $frames += ConvertTo-IconFrame $bitmap
}
Write-IconFile 'AppIcon.ico' $frames
[IO.File]::WriteAllBytes((Join-Path $output 'AppIcon-preview.png'), $frames[-1].Bytes)

# Compose the seal and its badge before packaging. Drawing a PNG-backed ICO
# through GDI+ DrawIcon can turn the seal into noise on .NET Framework.
$emblem = $bitmap
$white = [Windows.Media.Brushes]::White
$center = [Windows.Point]::new(18.07,18.07)
foreach ($state in 'Online','Offline') {
    $online = $state -eq 'Online'
    $color = if ($online) { '#0DB878' } else { '#F4585F' }
    $badge = [Windows.Media.BrushConverter]::new().ConvertFromInvariantString($color)
    $shape = if ($online) { 'M15.34,18.06 L17.26,20.03 20.86,16.15' } else { 'M16.09,16.09 L20.06,20.06 M20.06,16.09 L16.09,20.06' }
    $geometry = [Windows.Media.Geometry]::Parse($shape)
    $trayFrames = foreach ($size in 16,20,24,28,32,36,40,44,48,52,56,60,64) {
        $width = if ($size -le 20) { if ($online) { 2.10 } else { 2.06 } }
                 elseif ($online) { 1.75 } else { 1.82 }
        $pen = [Windows.Media.Pen]::new($white, $width)
        $pen.StartLineCap = $pen.EndLineCap = [Windows.Media.PenLineCap]::Round
        $pen.LineJoin = [Windows.Media.PenLineJoin]::Round
        $visual = [Windows.Media.DrawingVisual]::new()
        [Windows.Media.RenderOptions]::SetBitmapScalingMode($visual, [Windows.Media.BitmapScalingMode]::HighQuality)
        $context = $visual.RenderOpen()
        $pixels = $size * 6
        $context.PushTransform([Windows.Media.ScaleTransform]::new($pixels/24.0,$pixels/24.0))
        $context.DrawImage($emblem, [Windows.Rect]::new(0,0,21.75,21.75))
        $context.DrawEllipse($white,$null,$center,6.52,6.52)
        $context.DrawEllipse($badge,$null,$center,5.56,5.56)
        $context.DrawGeometry($null,$pen,$geometry)
        $context.Pop()
        $context.Close()
        $sample = [Windows.Media.Imaging.RenderTargetBitmap]::new($pixels,$pixels,96,96,[Windows.Media.PixelFormats]::Pbgra32)
        $sample.Render($visual)
        $frame = [Windows.Media.Imaging.TransformedBitmap]::new($sample,[Windows.Media.ScaleTransform]::new(1/6.0,1/6.0))
        ConvertTo-IconFrame $frame
    }
    Write-IconFile "Tray$state.ico" $trayFrames
}
