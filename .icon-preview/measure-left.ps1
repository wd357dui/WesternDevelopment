Add-Type -AssemblyName System.Drawing

$path = Join-Path $PSScriptRoot "..\WesternDevelopment\Properties\Thumbnail.png"
$bmp = [System.Drawing.Bitmap]::FromFile((Resolve-Path $path))

function Leftmost-Bright($bmp, $y0, $y1, $x0, $x1, $threshold) {
    for ($x = $x0; $x -lt $x1; $x++) {
        for ($y = $y0; $y -lt $y1; $y++) {
            $c = $bmp.GetPixel($x, $y)
            if (($c.R + $c.G + $c.B) / 3 -gt $threshold) { return $x }
        }
    }
    return -1
}

# Chinese title band / English WESTERN band
$cn = Leftmost-Bright $bmp 140 230 380 700 120
$en = Leftmost-Bright $bmp 280 340 380 700 120
$dev = Leftmost-Bright $bmp 350 410 380 700 120
$sub = Leftmost-Bright $bmp 450 480 380 700 60

"cn  leftmost x = $cn"
"WESTERN    x = $en"
"DEVELOPMENT x = $dev"
"subtitle   x = $sub"
"delta cn-vs-en = $($cn - $en)"

$bmp.Dispose()
