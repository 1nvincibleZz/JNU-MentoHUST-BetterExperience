param(
    [Parameter(Mandatory=$true)][string]$Executable,
    [string]$CaptureDirectory
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, WindowsBase, PresentationCore
# Read the built EXE without starting a client or touching the user's network.
$app = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Executable).Path))
function Get-PremultipliedPixels($source) {
    $format = [Windows.Media.PixelFormats]::Pbgra32
    $frame = [Windows.Media.Imaging.FormatConvertedBitmap]::new($source,$format,$null,0)
    $pixels = [byte[]]::new(4 * $frame.PixelWidth * $frame.PixelHeight)
    $frame.CopyPixels($pixels, 4 * $frame.PixelWidth, 0)
    return ,$pixels
}

foreach ($state in 'Online','Offline') {
    $capture = $null
    if ($CaptureDirectory) {
        # The UI checks take this snapshot from the icon actually assigned to NotifyIcon.
        $path = Join-Path $CaptureDirectory ("tray-" + $state.ToLowerInvariant() + ".png")
        $capture = [Windows.Media.Imaging.BitmapImage]::new([uri](Resolve-Path -LiteralPath $path).Path)
    }
    $resource = "MentoHUST.Desktop.Tray$state.ico"
    $stream = $app.GetManifestResourceStream($resource)
    if (!$stream) { throw "Missing $resource" }
    try {
        $frames = [Windows.Media.Imaging.BitmapDecoder]::Create($stream,
            [Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,
            [Windows.Media.Imaging.BitmapCacheOption]::OnLoad).Frames
        $matched = $false
        foreach ($size in 16,20,24,28,32,36,40,44,48,52,56,60,64) {
            $source = @($frames | Where-Object { $_.PixelWidth -eq $size -and $_.PixelHeight -eq $size })
            if ($source.Count -ne 1) { throw "$resource needs exactly one $size px frame" }
            $stream.Position = 0
            $icon = [Drawing.Icon]::new($stream,$size,$size)
            try {
                $native = [Windows.Interop.Imaging]::CreateBitmapSourceFromHIcon($icon.Handle,
                    [Windows.Int32Rect]::Empty, [Windows.Media.Imaging.BitmapSizeOptions]::FromEmptyOptions())
                $expected = Get-PremultipliedPixels $source[0]
                $actual = Get-PremultipliedPixels $native
                if ($icon.Width -ne $size -or $icon.Height -ne $size -or
                    ![Linq.Enumerable]::SequenceEqual[byte]($actual,$expected)) {
                    throw "Native HICON differs from embedded $resource at $size px"
                }
                if ($capture -and $capture.PixelWidth -eq $size) {
                    $matched = [Linq.Enumerable]::SequenceEqual[byte]($actual,(Get-PremultipliedPixels $capture))
                }
                # At 16 px the round white badge rim lightly covers the bottom-right corner.
                $cornerLimit = if ($size -eq 16) { 12 } else { 0 }
                if ($actual[3] -ne 0 -or $actual[4*$size-1] -ne 0 -or $actual[-4*$size+3] -ne 0 -or
                    $actual[-1] -gt $cornerLimit) {
                    throw "Opaque corners in $resource at $size px"
                }
                # Guard against swapped badges, missing seals and empty frames.
                $seal = $false
                $badge = $false
                for ($y=0; $y -lt $size; $y++) {
                    for ($x=0; $x -lt $size; $x++) {
                        $p = 4*($y*$size+$x)
                        if ($actual[$p+3] -lt 225) { continue }
                        $b=[int]$actual[$p]; $g=[int]$actual[$p+1]; $r=[int]$actual[$p+2]
                        if ($x -lt $size/2 -and $y -lt $size/2 -and $b -gt $r+50 -and $g -gt $r+40) { $seal = $true }
                        if ($x -le $size/2 -or $y -le $size/2) { continue }
                        if ($state -eq 'Online' -and $g -gt $r+75 -and $g -gt $b+30) { $badge = $true }
                        if ($state -eq 'Offline' -and $r -gt $g+75 -and $r -gt $b+75) { $badge = $true }
                    }
                }
                if (!$seal -or !$badge) { throw "Incorrect seal or status badge in $resource at $size px" }
            } finally { $icon.Dispose() }
        }
        if ($capture -and !$matched) { throw "Unexpected pixels in actual tray capture: $path" }
    } finally { $stream.Dispose() }
}
Write-Output 'TRAY_ICON_CHECKS_PASS: 26 embedded frames, native HICON pixels, transparent corners, seal and status colors.'
