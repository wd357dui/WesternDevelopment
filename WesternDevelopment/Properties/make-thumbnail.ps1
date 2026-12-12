Add-Type -AssemblyName System.Drawing

# PDX mod thumbnails are 1:1 and must be at least 600x600.
$W = 1024
$H = 1024
$bannerTop = 660

$bmp = New-Object System.Drawing.Bitmap($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit

$typo = [System.Drawing.StringFormat]::GenericTypographic

function Measure-Tracked($graphics, $text, $font, $tracking, $format) {
    $w = 0.0
    foreach ($ch in $text.ToCharArray()) {
        $w += $graphics.MeasureString([string]$ch, $font, (New-Object System.Drawing.PointF(0, 0)), $format).Width
    }
    return $w + $tracking * ($text.Length - 1)
}

function Draw-Tracked($graphics, $text, $font, $brush, $x, $top, $tracking, $format) {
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
$gridPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(32, 74, 138, 194), 1)
for ($x = 0; $x -le $W; $x += 32) { $g.DrawLine($gridPen, $x, 0, $x, $H) }
for ($y = 0; $y -le $H; $y += 32) { $g.DrawLine($gridPen, 0, $y, $W, $y) }
$gridPen.Dispose()

# --- sheet frame ---
$framePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 47, 99, 144), 2)
$g.DrawRectangle($framePen, 26, 26, $W - 53, $H - 53)
$framePen.Dispose()

# --- terrain profile behind the tower ---
$datumY = 620
$nearPoints = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(60, 600)),
    (New-Object System.Drawing.PointF(140, 552)),
    (New-Object System.Drawing.PointF(220, 586)),
    (New-Object System.Drawing.PointF(300, 528)),
    (New-Object System.Drawing.PointF(380, 572)),
    (New-Object System.Drawing.PointF(450, 598)),
    (New-Object System.Drawing.PointF(512, 584)),
    (New-Object System.Drawing.PointF(576, 598)),
    (New-Object System.Drawing.PointF(650, 566)),
    (New-Object System.Drawing.PointF(720, 528)),
    (New-Object System.Drawing.PointF(800, 584)),
    (New-Object System.Drawing.PointF(872, 548)),
    (New-Object System.Drawing.PointF(940, 594)),
    (New-Object System.Drawing.PointF(964, 600))
)

$sectionPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$sectionPath.AddCurve($nearPoints, 0.5)
$sectionPath.AddLine(964, 600, 964, $datumY)
$sectionPath.AddLine(964, $datumY, 60, $datumY)
$sectionPath.CloseFigure()
$sectionFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(34, 79, 199, 184))
$g.FillPath($sectionFill, $sectionPath)
$sectionFill.Dispose()
$sectionPath.Dispose()

$ridgeNear = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 127, 196, 242), 3)
$ridgeNear.DashPattern = @(6, 3)
$ridgeNear.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawCurve($ridgeNear, $nearPoints, 0.5)
$ridgeNear.Dispose()

$ridgeFar = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(62, 127, 196, 242), 2)
$ridgeFar.DashPattern = @(3, 4)
$ridgeFar.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$farPoints = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(90, 570)),
    (New-Object System.Drawing.PointF(170, 530)),
    (New-Object System.Drawing.PointF(250, 560)),
    (New-Object System.Drawing.PointF(330, 508)),
    (New-Object System.Drawing.PointF(410, 548)),
    (New-Object System.Drawing.PointF(470, 570)),
    (New-Object System.Drawing.PointF(560, 566)),
    (New-Object System.Drawing.PointF(640, 540)),
    (New-Object System.Drawing.PointF(700, 506)),
    (New-Object System.Drawing.PointF(780, 556)),
    (New-Object System.Drawing.PointF(850, 524)),
    (New-Object System.Drawing.PointF(920, 566)),
    (New-Object System.Drawing.PointF(964, 574))
)
$g.DrawCurve($ridgeFar, $farPoints, 0.5)
$ridgeFar.Dispose()

$datumPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(75, 94, 155, 199), 1.5)
$g.DrawLine($datumPen, 60, $datumY, 964, $datumY)
$datumPen.Dispose()

# elevation marker on the left peak
$elevPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 143, 216, 255), 2)
$elevPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$elevPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($elevPen, 300, 528, 300, 504)
$g.DrawLine($elevPen, 290, 504, 310, 504)
$g.DrawLine($elevPen, 292, 504, 300, 494)
$g.DrawLine($elevPen, 308, 504, 300, 494)
$elevPen.Dispose()

$elevLabelFmt = New-Object System.Drawing.StringFormat
$elevLabelFmt.Alignment = [System.Drawing.StringAlignment]::Center
$elevLabelFont = New-Object System.Drawing.Font("Segoe UI", 13)
$elevLabelBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 122, 156, 184))
$g.DrawString("2,160 m", $elevLabelFont, $elevLabelBrush, [single]300, [single]464, $elevLabelFmt)
$elevLabelBrush.Dispose()
$elevLabelFont.Dispose()
$elevLabelFmt.Dispose()

# --- title banner ---
$bannerBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(238, 7, 21, 35))
$g.FillRectangle($bannerBrush, 0, $bannerTop, $W, $H - $bannerTop)
$bannerBrush.Dispose()

$bannerLine = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(150, 79, 214, 192), 2)
$g.DrawLine($bannerLine, 60, $bannerTop, 964, $bannerTop)
$bannerLine.Dispose()

# --- tower ---
$cx = 512
$topY = 100
$baseY = 630
$armUpper = 220
$armLower = 300

$white = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 18)
$white.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$white.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$white.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

$g.DrawLine($white, $cx - 82, $baseY, $cx - 8, $topY)
$g.DrawLine($white, $cx + 82, $baseY, $cx + 8, $topY)
$g.DrawLine($white, $cx - 8, $topY, $cx + 8, $topY)

$g.DrawLine($white, $cx - 158, $armUpper, $cx + 158, $armUpper)
$g.DrawLine($white, $cx - 92, $armLower, $cx + 92, $armLower)
$white.Dispose()

$brace = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 255, 255, 255), 11)
$brace.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$brace.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($brace, $cx - 50, 380, $cx + 50, 380)
$g.DrawLine($brace, $cx - 68, 470, $cx + 68, 470)
$brace.Dispose()

$wire = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 79, 199, 184), 12)
$wire.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$wire.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawBezier($wire, $cx - 158, $armUpper + 22, $cx - 100, 372, $cx + 100, 360, $cx + 158, $armUpper + 22)
$wire.Dispose()

$crossPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(160, 143, 216, 255), 2.5)
$g.DrawLine($crossPen, $cx, 58, $cx, 90)
$g.DrawLine($crossPen, $cx - 16, 74, $cx + 16, 74)
$crossPen.Dispose()

# --- type ---
$cnFont = New-Object System.Drawing.Font("Microsoft YaHei", 80, [System.Drawing.FontStyle]::Bold)
$enFont = New-Object System.Drawing.Font("Bahnschrift", 36)
$subFont = New-Object System.Drawing.Font("Segoe UI", 20)
$verFont = New-Object System.Drawing.Font("Consolas", 15)
$smallFont = New-Object System.Drawing.Font("Segoe UI", 13)

$whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cyanBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 127, 196, 242))
$dimBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 122, 156, 184))

$centerFmt = New-Object System.Drawing.StringFormat
$centerFmt.Alignment = [System.Drawing.StringAlignment]::Center

$g.DrawString("西部大开发", $cnFont, $whiteBrush,
    (New-Object System.Drawing.RectangleF(0, 688, $W, 140)), $centerFmt)

$enText = "WESTERN DEVELOPMENT"
$enWidth = Measure-Tracked $g $enText $enFont 5 $typo
Draw-Tracked $g $enText $enFont $cyanBrush ([single]((1024 - $enWidth) / 2)) 828 5 $typo

$g.DrawString("State-owned economy for Cities: Skylines II", $subFont, $dimBrush,
    (New-Object System.Drawing.RectangleF(0, 896, $W, 40)), $centerFmt)

# --- scale bar (bottom left) ---
$scaleY = 958
$scalePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 94, 155, 199), 2)
$g.DrawLine($scalePen, 60, $scaleY, 200, $scaleY)
$g.DrawLine($scalePen, 60, $scaleY - 8, 60, $scaleY + 8)
$g.DrawLine($scalePen, 130, $scaleY - 5, 130, $scaleY + 5)
$g.DrawLine($scalePen, 200, $scaleY - 8, 200, $scaleY + 8)
$scalePen.Dispose()

$tickY = $scaleY + 12
$g.DrawString("0", $smallFont, $dimBrush, [single]60, [single]$tickY, $centerFmt)
$g.DrawString("60", $smallFont, $dimBrush, [single]130, [single]$tickY, $centerFmt)
$g.DrawString("120 m", $smallFont, $dimBrush, [single]200, [single]$tickY, $centerFmt)

# --- version (bottom right) ---
$verSize = $g.MeasureString("v0.1", $verFont)
$g.DrawString("v0.1", $verFont, $dimBrush, [single](964 - $verSize.Width), [single]952)

$out = Join-Path $PSScriptRoot "Thumbnail.png"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)

# --- 256px preview, close to how the card looks in the mod list ---
$small = New-Object System.Drawing.Bitmap(256, 256)
$sg = [System.Drawing.Graphics]::FromImage($small)
$sg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$sg.DrawImage($bmp, 0, 0, 256, 256)
$sg.Dispose()
$previewDir = Join-Path $env:TEMP "western-development"
if (-not (Test-Path $previewDir)) { New-Item -ItemType Directory -Path $previewDir | Out-Null }
$smallOut = Join-Path $previewDir "thumbnail-256-preview.png"
$small.Save($smallOut, [System.Drawing.Imaging.ImageFormat]::Png)
$small.Dispose()

foreach ($f in @($cnFont, $enFont, $subFont, $verFont, $smallFont)) { $f.Dispose() }
foreach ($b in @($bg, $whiteBrush, $cyanBrush, $dimBrush)) { $b.Dispose() }
$centerFmt.Dispose()
$g.Dispose()
$bmp.Dispose()

"written: $((Resolve-Path $out).Path)"
"preview: $((Resolve-Path $smallOut).Path)"
