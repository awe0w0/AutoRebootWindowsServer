param(
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

Add-Type -AssemblyName System.Drawing

function New-IconDibBytes {
    param([int]$Size)

    $bitmap = New-Object System.Drawing.Bitmap $Size, $Size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $rect = New-Object System.Drawing.Rectangle 0, 0, $Size, $Size
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        $rect,
        [System.Drawing.Color]::FromArgb(20, 184, 166),
        [System.Drawing.Color]::FromArgb(37, 99, 235),
        45.0)

    $padding = [Math]::Max(2, [int]($Size * 0.08))
    $graphics.FillEllipse($brush, $padding, $padding, $Size - ($padding * 2), $Size - ($padding * 2))

    $penWidth = [Math]::Max(2, [int]($Size * 0.09))
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $penWidth
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $arcPad = [int]($Size * 0.28)
    $arcSize = $Size - ($arcPad * 2)
    $graphics.DrawArc($pen, $arcPad, [int]($Size * 0.24), $arcSize, $arcSize, 35, 285)

    $arrow = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $points = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new([float]($Size * 0.73), [float]($Size * 0.20)),
        [System.Drawing.PointF]::new([float]($Size * 0.87), [float]($Size * 0.28)),
        [System.Drawing.PointF]::new([float]($Size * 0.76), [float]($Size * 0.41))
    )
    $graphics.FillPolygon($arrow, $points)

    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $stream
    $maskStride = [int]([Math]::Ceiling($Size / 32.0) * 4)
    $pixelBytes = $Size * $Size * 4
    $maskBytes = $maskStride * $Size

    $writer.Write([UInt32]40)
    $writer.Write([Int32]$Size)
    $writer.Write([Int32]($Size * 2))
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]0)
    $writer.Write([UInt32]$pixelBytes)
    $writer.Write([Int32]0)
    $writer.Write([Int32]0)
    $writer.Write([UInt32]0)
    $writer.Write([UInt32]0)

    for ($y = $Size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $Size; $x++) {
            $color = $bitmap.GetPixel($x, $y)
            $writer.Write([Byte]$color.B)
            $writer.Write([Byte]$color.G)
            $writer.Write([Byte]$color.R)
            $writer.Write([Byte]$color.A)
        }
    }

    for ($i = 0; $i -lt $maskBytes; $i++) {
        $writer.Write([Byte]0)
    }

    $writer.Flush()
    $bytes = $stream.ToArray()

    $writer.Dispose()
    $stream.Dispose()
    $arrow.Dispose()
    $pen.Dispose()
    $brush.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()

    return ,$bytes
}

$sizes = @(64, 48, 32, 16)
$images = foreach ($size in $sizes) {
    [PSCustomObject]@{
        Size = $size
        Bytes = [byte[]](New-IconDibBytes -Size $size)
    }
}

$directory = Split-Path -Parent $OutputPath
if ($directory) {
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
}

$stream = [System.IO.File]::Open($OutputPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
$writer = New-Object System.IO.BinaryWriter $stream

$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$images.Count)

$imageOffset = 6 + (16 * $images.Count)
foreach ($image in $images) {
    $sizeByte = if ($image.Size -eq 256) { 0 } else { $image.Size }
    $writer.Write([Byte]$sizeByte)
    $writer.Write([Byte]$sizeByte)
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$image.Bytes.Length)
    $writer.Write([UInt32]$imageOffset)
    $imageOffset += $image.Bytes.Length
}

foreach ($image in $images) {
    $writer.Write($image.Bytes)
}

$writer.Dispose()
$stream.Dispose()
