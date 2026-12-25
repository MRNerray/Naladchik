param([string]$Version = "1.0.0")
Add-Type -AssemblyName System.Drawing

function Draw-Sliders {
    param([System.Drawing.Graphics]$G, [float]$Cx, [float]$Cy, [float]$Size, [System.Drawing.Color]$Color)
    $pen = New-Object System.Drawing.Pen($Color, [float][Math]::Max(2.0, $Size * 0.06))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $brush = New-Object System.Drawing.SolidBrush($Color)
    $half = $Size / 2.0
    $ys = @(-0.28, 0.0, 0.28)
    $kx = @(-0.16, 0.14, -0.06)
    for ($i = 0; $i -lt 3; $i++) {
        $yy = [float]($Cy + $ys[$i] * $Size)
        $G.DrawLine($pen, [float]($Cx - $half), $yy, [float]($Cx + $half), $yy)
        $d = [float]($Size * 0.24)
        $px = [float]($Cx + $kx[$i] * $Size - $d / 2.0)
        $G.FillEllipse($brush, $px, [float]($yy - $d / 2.0), $d, $d)
    }
    $pen.Dispose()
    $brush.Dispose()
}

function Draw-Centered {
    param([System.Drawing.Graphics]$G, [string]$Text, [System.Drawing.Font]$Font, [System.Drawing.Color]$Color, [float]$Y, [float]$W)
    $brush = New-Object System.Drawing.SolidBrush($Color)
    $size = $G.MeasureString($Text, $Font)
    $x = [float](($W - $size.Width) / 2.0)
    $G.DrawString($Text, $Font, $brush, $x, [float]$Y)
    $brush.Dispose()
}

function New-WizardImage {
    param([int]$W, [int]$H, [string]$Path, [bool]$Big)
    $bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $g.Clear([System.Drawing.Color]::FromArgb(255, 17, 17, 17))
    $gold = [System.Drawing.Color]::FromArgb(255, 201, 169, 106)
    $text = [System.Drawing.Color]::FromArgb(255, 232, 228, 220)
    $muted = [System.Drawing.Color]::FromArgb(255, 140, 136, 128)
    if ($Big) {
        $penLine = New-Object System.Drawing.Pen($gold, 1)
        $penBox = New-Object System.Drawing.Pen($gold, 2)
        $sq = 64.0
        $sx = [float](($W - $sq) / 2.0)
        $sy = 80.0
        $g.DrawRectangle($penBox, $sx, $sy, [float]$sq, [float]$sq)
        Draw-Sliders -G $g -Cx ([float]($W / 2.0)) -Cy ([float]($sy + $sq / 2.0)) -Size 36.0 -Color $gold
        $fontTitle = New-Object System.Drawing.Font("Cambria", 19.0, [System.Drawing.FontStyle]::Bold)
        $fontSub = New-Object System.Drawing.Font("Cambria", 7.5, [System.Drawing.FontStyle]::Bold)
        $fontVer = New-Object System.Drawing.Font("Cambria", 8.0, [System.Drawing.FontStyle]::Regular)
        Draw-Centered -G $g -Text "Наладчик" -Font $fontTitle -Color $text -Y 164 -W $W
        Draw-Centered -G $g -Text "ПОМОЩНИК ПО ПК" -Font $fontSub -Color $muted -Y 204 -W $W
        $g.DrawLine($penLine, 26, 238, $W - 26, 238)
        Draw-Centered -G $g -Text ("версия " + $Version) -Font $fontVer -Color $muted -Y 280 -W $W
        $penLine.Dispose()
        $penBox.Dispose()
        $fontTitle.Dispose()
        $fontSub.Dispose()
        $fontVer.Dispose()
    } else {
        Draw-Sliders -G $g -Cx ([float]($W / 2.0)) -Cy ([float]($H / 2.0)) -Size 26.0 -Color $gold
    }
    $g.Dispose()
    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Bmp)
    $bmp.Dispose()
}

$dir = $PSScriptRoot
New-WizardImage -W 164 -H 314 -Path (Join-Path $dir "wizard.bmp") -Big $true
New-WizardImage -W 55 -H 55 -Path (Join-Path $dir "wizard-small.bmp") -Big $false
Write-Host "Installer images written to $dir"
