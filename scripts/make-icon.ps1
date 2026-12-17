param(
    [string]$Output = (Join-Path $PSScriptRoot "..\assets\TaskbarLed.ico")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-RoundedPath {
    param([float]$X, [float]$Y, [float]$Width, [float]$Height, [float]$Radius)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $Radius * 2
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $Width - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $Width - $d, $Y + $Height - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $Height - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-RadialBrush {
    param([System.Drawing.Drawing2D.GraphicsPath]$Path, [float]$CenterX, [float]$CenterY, [System.Drawing.Color]$CenterColor, [System.Drawing.Color]$EdgeColor)
    $brush = New-Object System.Drawing.Drawing2D.PathGradientBrush($Path)
    $brush.CenterPoint = New-Object System.Drawing.PointF($CenterX, $CenterY)
    $brush.CenterColor = $CenterColor
    $surround = New-Object System.Drawing.Color[] $Path.PointCount
    for ($i = 0; $i -lt $Path.PointCount; $i++) { $surround[$i] = $EdgeColor }
    $brush.SurroundColors = $surround
    return $brush
}

# Builds a classic 32-bit BGRA icon image (BITMAPINFOHEADER + XOR pixels + AND mask).
# DIB entries are used for every size so every Windows API, including GDI+'s Icon class,
# renders the icon reliably. (PNG-compressed small entries are not handled by GDI+.)
function ConvertTo-IconDib {
    param([System.Drawing.Bitmap]$Bitmap, [int]$Size)
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    $bw.Write([uint32]40)
    $bw.Write([int32]$Size)
    $bw.Write([int32]($Size * 2))
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]0)
    $bw.Write([uint32]($Size * $Size * 4))
    $bw.Write([int32]0)
    $bw.Write([int32]0)
    $bw.Write([uint32]0)
    $bw.Write([uint32]0)

    $alpha = New-Object 'byte[,]' $Size, $Size
    for ($y = $Size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $Size; $x++) {
            $c = $Bitmap.GetPixel($x, $y)
            $bw.Write([byte]$c.B)
            $bw.Write([byte]$c.G)
            $bw.Write([byte]$c.R)
            $bw.Write([byte]$c.A)
            $alpha[$x, $y] = $c.A
        }
    }

    $rowBytes = [int]([Math]::Ceiling($Size / 32.0) * 4)
    for ($y = $Size - 1; $y -ge 0; $y--) {
        $row = New-Object byte[] $rowBytes
        for ($x = 0; $x -lt $Size; $x++) {
            if ($alpha[$x, $y] -eq 0) {
                $byteIndex = [int][Math]::Floor($x / 8)
                $bit = [byte](0x80 -shr ($x % 8))
                $row[$byteIndex] = [byte]($row[$byteIndex] -bor $bit)
            }
        }
        $bw.Write($row)
    }

    $bw.Flush()
    $bytes = $ms.ToArray()
    $bw.Dispose()
    $ms.Dispose()
    return ,$bytes
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = New-Object System.Collections.ArrayList

foreach ($size in $sizes) {
    $s = [float]$size
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # Rounded dark tile
    $pad = $s * 0.035
    $bgRect = New-Object System.Drawing.RectangleF($pad, $pad, ($s - 2 * $pad), ($s - 2 * $pad))
    $bgPath = New-RoundedPath $bgRect.X $bgRect.Y $bgRect.Width $bgRect.Height ($s * 0.22)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($bgRect, [System.Drawing.Color]::FromArgb(255, 36, 45, 61), [System.Drawing.Color]::FromArgb(255, 10, 14, 21), 90)
    $g.FillPath($bgBrush, $bgPath)
    $bgPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 66, 79, 101), [Math]::Max(1.0, $s * 0.018))
    $g.DrawPath($bgPen, $bgPath)
    # Keep the LED glow inside the rounded tile.
    $g.SetClip($bgPath)

    $cx = $s * 0.5
    $cy = $s * 0.5
    $rad = $s * 0.265

    # Glow
    $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $gr = $rad * 1.85
    $glowPath.AddEllipse($cx - $gr, $cy - $gr, 2 * $gr, 2 * $gr)
    $glowBrush = New-RadialBrush $glowPath $cx $cy ([System.Drawing.Color]::FromArgb(125, 53, 242, 107)) ([System.Drawing.Color]::FromArgb(0, 53, 242, 107))
    $g.FillPath($glowBrush, $glowPath)

    # Bezel
    $bezel = $rad * 1.17
    $bezelPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $bezelPath.AddEllipse($cx - $bezel, $cy - $bezel, 2 * $bezel, 2 * $bezel)
    $bezelRect = New-Object System.Drawing.RectangleF(($cx - $bezel), ($cy - $bezel), (2 * $bezel), (2 * $bezel))
    $bezelBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($bezelRect, [System.Drawing.Color]::FromArgb(255, 76, 88, 107), [System.Drawing.Color]::FromArgb(255, 6, 9, 13), 90)
    $g.FillPath($bezelBrush, $bezelPath)
    $bezelPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(210, 4, 6, 9), [Math]::Max(1.0, $rad * 0.08))
    $g.DrawPath($bezelPen, $bezelPath)

    # LED lens
    $lensPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $lensPath.AddEllipse($cx - $rad, $cy - $rad, 2 * $rad, 2 * $rad)
    $lensBrush = New-RadialBrush $lensPath ($cx - $rad * 0.28) ($cy - $rad * 0.32) ([System.Drawing.Color]::FromArgb(255, 226, 255, 236)) ([System.Drawing.Color]::FromArgb(255, 22, 196, 79))
    $g.FillPath($lensBrush, $lensPath)
    $lensPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(190, 5, 12, 9), [Math]::Max(1.0, $rad * 0.09))
    $g.DrawPath($lensPen, $lensPath)

    # Specular highlight
    $hiPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $hiPath.AddEllipse(($cx - $rad * 0.50), ($cy - $rad * 0.62), ($rad * 0.66), ($rad * 0.32))
    $hiBrush = New-RadialBrush $hiPath ($cx - $rad * 0.17) ($cy - $rad * 0.46) ([System.Drawing.Color]::FromArgb(220, 255, 255, 255)) ([System.Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillPath($hiBrush, $hiPath)

    [void]$images.Add((ConvertTo-IconDib -Bitmap $bmp -Size $size))

    $hiBrush.Dispose(); $hiPath.Dispose()
    $lensPen.Dispose(); $lensBrush.Dispose(); $lensPath.Dispose()
    $bezelPen.Dispose(); $bezelBrush.Dispose(); $bezelPath.Dispose()
    $glowBrush.Dispose(); $glowPath.Dispose()
    $bgPen.Dispose(); $bgBrush.Dispose(); $bgPath.Dispose()
    $g.Dispose(); $bmp.Dispose()
}

$dir = Split-Path -Parent $Output
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }

$fs = [System.IO.File]::Create($Output)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $bw.Write([byte]$dim)
    $bw.Write([byte]$dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$images[$i].Length)
    $bw.Write([uint32]$offset)
    $offset += $images[$i].Length
}
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $bw.Write($images[$i])
}
$bw.Dispose()
$fs.Dispose()
Write-Host "Wrote $Output ($($sizes.Count) sizes, DIB/32-bit)"
