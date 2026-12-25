Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [Math]::Max(1, [int]($size * 0.04))
    $radius = [Math]::Max(1, [int]($size * 0.16))
    $rect = New-Object System.Drawing.Rectangle($pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad))
    $d = 2 * $radius
    if ($d -gt $rect.Width) { $d = $rect.Width }
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc(($rect.Right - $d), $rect.Y, $d, $d, 270, 90)
    $path.AddArc(($rect.Right - $d), ($rect.Bottom - $d), $d, $d, 0, 90)
    $path.AddArc($rect.X, ($rect.Bottom - $d), $d, $d, 90, 90)
    $path.CloseFigure()

    $dark = [System.Drawing.Color]::FromArgb(255, 24, 24, 24)
    $gold = [System.Drawing.Color]::FromArgb(255, 201, 169, 106)

    $fillBrush = New-Object System.Drawing.SolidBrush($dark)
    $g.FillPath($fillBrush, $path)

    $borderWidth = [Math]::Max(1.0, [float]($size * 0.022))
    $borderPen = New-Object System.Drawing.Pen($gold, $borderWidth)
    $g.DrawPath($borderPen, $path)

    # Три ползунка — символ настройки системы
    $lineWidth = [Math]::Max(1.0, [float]($size * 0.05))
    $linePen = New-Object System.Drawing.Pen($gold, $lineWidth)
    $linePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $linePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $goldBrush = New-Object System.Drawing.SolidBrush($gold)
    $knobD = [Math]::Max(4.0, [float]($size * 0.17))
    $ys = @(0.32, 0.50, 0.68)
    $kx = @(0.40, 0.62, 0.46)
    for ($i = 0; $i -lt 3; $i++) {
        $yy = [float]($size * $ys[$i])
        $g.DrawLine($linePen, [float]($size * 0.24), $yy, [float]($size * 0.76), $yy)
        $cx = [float]($size * $kx[$i])
        $r = $knobD / 2.0
        $g.FillEllipse($goldBrush, [float]($cx - $r), [float]($yy - $r), [float]$knobD, [float]$knobD)
    }

    $g.Dispose()
    $fillBrush.Dispose()
    $borderPen.Dispose()
    $linePen.Dispose()
    $goldBrush.Dispose()
    $path.Dispose()
    return $bmp
}

function Get-DibBytes($bmp) {
    $w = $bmp.Width
    $h = $bmp.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    $bw.Write([int]40)
    $bw.Write([int]$w)
    $bw.Write([int]($h * 2))
    $bw.Write([int16]1)
    $bw.Write([int16]32)
    $bw.Write([int]0)
    $bw.Write([int]($w * $h * 4))
    $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $h - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $bw.Write([byte]$c.B)
            $bw.Write([byte]$c.G)
            $bw.Write([byte]$c.R)
            $bw.Write([byte]$c.A)
        }
    }
    $maskRow = [int][Math]::Ceiling($w / 8.0)
    $maskStride = (($maskRow + 3) -band (-bnot 3))
    $mask = New-Object byte[] ($maskStride * $h)
    $bw.Write($mask)
    $bw.Flush()
    [byte[]]$data = $ms.ToArray()
    $bw.Dispose()
    $ms.Dispose()
    return ,$data
}

function Get-PngBytes($bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    [byte[]]$data = $ms.ToArray()
    $ms.Dispose()
    return ,$data
}

$root = Split-Path -Parent $PSScriptRoot
$outFile = Join-Path $root "Naladchik.ico"

$frames = New-Object System.Collections.ArrayList
foreach ($size in @(16, 24, 32, 48, 64)) {
    $bmp = New-IconBitmap $size
    [byte[]]$data = Get-DibBytes $bmp
    $bmp.Dispose()
    [void]$frames.Add(@{ Size = $size; Data = $data })
}
$bmp = New-IconBitmap 256
[byte[]]$data = Get-PngBytes $bmp
$bmp.Dispose()
[void]$frames.Add(@{ Size = 256; Data = $data })

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([int16]0)
$bw.Write([int16]1)
$bw.Write([int16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($f in $frames) {
    $s = [int]$f.Size
    $wbyte = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$wbyte)
    $bw.Write([byte]$wbyte)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([int16]1)
    $bw.Write([int16]32)
    $bw.Write([int]$f.Data.Length)
    $bw.Write([int]$offset)
    $offset += $f.Data.Length
}
foreach ($f in $frames) {
    $bw.Write([byte[]]$f.Data)
}
$bw.Flush()
[System.IO.File]::WriteAllBytes($outFile, $ms.ToArray())
$bw.Dispose()
$ms.Dispose()
Write-Host "Icon written: $outFile ($([Math]::Round((Get-Item $outFile).Length / 1024, 1)) KB)"
