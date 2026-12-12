Add-Type -AssemblyName System.Drawing

$W = 1024
$H = 576

$bmp = New-Object System.Drawing.Bitmap($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit

$typo = [System.Drawing.StringFormat]::GenericTypographic

function Draw-TrackedLeft($graphics, $text, $font, $brush, $x, $top, $tracking, $format) {
    foreach ($ch in $text.ToCharArray()) {
        $graphics.DrawString([string]$ch, $font, $brush, [single]$x, [single]$top, $format)
        $size = $graphics.MeasureString([string]$ch, $font, (New-Object System.Drawing.PointF(0, 0)), $format)
        $x += $size.Width + $tracking
    }
}

# --- background ---
$rect = New-Object System.Drawing.Rectangle(0, 0, $W, $H)
$bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $rect,
    [System.Drawing.Color]::FromArgb(255, 17, 52, 84),
    [System.Drawing.Color]::FromArgb(255, 6, 22, 37),
    90)
$g.FillRectangle($bg, $rect)

# --- grid ---
$gridPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(34, 74, 138, 194), 1)
for ($x = 0; $x -le $W; $x += 32) { $g.DrawLine($gridPen, $x, 0, $x, $H) }
for ($y = 0; $y -le $H; $y += 32) { $g.DrawLine($gridPen, 0, $y, $W, $y) }
$gridPen.Dispose()

# --- sheet frame ---
$framePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 47, 99, 144), 2)
$g.DrawRectangle($framePen, 26, 26, $W - 53, $H - 53)
$framePen.Dispose()

# --- tower (left half) ---
$cx = 218
$topY = 112
$baseY = 492
$armUpper = 182
$armLower = 236

$white = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 15)
$white.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$white.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$white.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

$g.DrawLine($white, $cx - 62, $baseY, $cx - 6, $topY)
$g.DrawLine($white, $cx + 62, $baseY, $cx + 6, $topY)
$g.DrawLine($white, $cx - 6, $topY, $cx + 6, $topY)

$g.DrawLine($white, $cx - 112, $armUpper, $cx + 112, $armUpper)
$g.DrawLine($white, $cx - 62, $armLower, $cx + 62, $armLower)
$white.Dispose()

$brace = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 255, 255, 255), 9)
$brace.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$brace.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($brace, $cx - 34, 308, $cx + 34, 306)
$g.DrawLine($brace, $cx - 46, 386, $cx + 46, 384)
$brace.Dispose()

$wire = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 79, 199, 184), 10)
$wire.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$wire.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawBezier($wire, $cx - 112, $armUpper + 18, $cx - 72, 302, $cx + 72, 292, $cx + 112, $armUpper + 18)
$wire.Dispose()

# --- measuring cross above the tower ---
$crossPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 143, 216, 255), 2)
$g.DrawLine($crossPen, $cx, 76, $cx, 104)
$g.DrawLine($crossPen, $cx - 13, 90, $cx + 13, 79)
$crossPen.Dispose()

# --- type ---
$cnFont = New-Object System.Drawing.Font("Microsoft YaHei", 72, [System.Drawing.FontStyle]::Bold)
$enFont = New-Object System.Drawing.Font("Bahnschrift", 50)
$subFont = New-Object System.Drawing.Font("Segoe UI", 18)
$verFont = New-Object System.Drawing.Font("Consolas", 16)
$smallFont = New-Object System.Drawing.Font("Segoe UI", 13)

$whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cyanBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 127, 196, 242))
$dimBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 122, 156, 184))

$textX = 424

$g.DrawString("西部大开发", $cnFont, $whiteBrush, [single]$textX, [single]130, $typo)
Draw-TrackedLeft $g "WESTERN" $enFont $cyanBrush $textX 274 4 $typo
Draw-TrackedLeft $g "DEVELOPMENT" $enFont $cyanBrush $textX 344 4 $typo

$divider = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 79, 214, 192), 4)
$divider.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$divider.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($divider, $textX + 3, 430, $textX + 404, 430)
$divider.Dispose()

$g.DrawString("State-owned economy for", $subFont, $dimBrush, $textX, 444)
$g.DrawString("Cities: Skylines II", $subFont, $dimBrush, $textX, 474)

# --- scale bar (bottom left) ---
$scalePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 94, 155, 199), 2)
$g.DrawLine($scalePen, 74, 500, 214, 500)
$g.DrawLine($scalePen, 74, 492, 74, 508)
$g.DrawLine($scalePen, 144, 495, 144, 505)
$g.DrawLine($scalePen, 214, 492, 214, 508)
$scalePen.Dispose()

$center = New-Object System.Drawing.StringFormat
$center.Alignment = [System.Drawing.StringAlignment]::Center
$g.DrawString("0", $smallFont, $dimBrush, (New-Object System.Drawing.PointF(74, 512)), $center)
$g.DrawString("70", $smallFont, $dimBrush, (New-Object System.Drawing.PointF(144, 512)), $center)
$g.DrawString("140 m", $smallFont, $dimBrush, (New-Object System.Drawing.PointF(214, 512)), $center)
$center.Dispose()

# --- version (bottom right) ---
$verSize = $g.MeasureString("v0.1", $verFont)
$g.DrawString("v0.1", $verFont, $dimBrush, [single](966 - $verSize.Width), [single]510)

$out = Join-Path $PSScriptRoot "..\WesternDevelopment\Properties\Thumbnail.png"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)

foreach ($f in @($cnFont, $enFont, $subFont, $verFont, $smallFont)) { $f.Dispose() }
foreach ($b in @($bg, $whiteBrush, $cyanBrush, $dimBrush)) { $b.Dispose() }
$g.Dispose()
$bmp.Dispose()

"written: $((Resolve-Path $out).Path)"
