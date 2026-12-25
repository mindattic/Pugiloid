# Boxer sheets (RSB-T13): one picture per boxer of how it looks and every move it makes, plus a line-up of all ten.
#
#   .\tools\boxer-sheets.ps1              runs the built game with -gallery, then lays the pictures out
#   .\tools\boxer-sheets.ps1 -Raw DIR     lays out pictures a -gallery run already saved to DIR
#
# The game saves each robot's poses as DIR\n-name\nn-pose.png (320 px, the robot alone on black) and an info.txt
# (name, tagline, special, moves, tip). Each sheet shows them doubled with nearest-neighbour scaling, so every pixel
# is the game's own, captioned in the game's four shades. Written to Assets\Boxers by default.
param(
    [string]$Raw,
    [string]$Out = (Join-Path $PSScriptRoot '..\Assets\Boxers'),
    [string]$Exe = (Join-Path $PSScriptRoot '..\Build\Windows\ScrapJockey.Game.exe'),
    [int]$Columns = 5,
    [int]$Scale = 2
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not $Raw) {
    $Raw = Join-Path ([IO.Path]::GetTempPath()) ('scrapjockey-gallery-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
    if (-not (Test-Path $Exe)) { throw "No build at ${Exe}: run .\build.ps1 first." }
    Write-Host "Running the gallery into $Raw ..."
    $p = Start-Process $Exe -ArgumentList @('-gallery', "`"$Raw`"", '-logFile', "`"$Raw\player.log`"") -PassThru
    if (-not $p.WaitForExit(600000)) { $p.Kill(); throw 'The gallery run timed out.' }
    if (-not (Select-String -Path "$Raw\player.log" -Pattern 'gallery done' -Quiet)) { throw "The gallery run did not finish: see $Raw\player.log" }
}
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path

$black = [Drawing.Color]::FromArgb(0, 0, 0)
$dark = [Drawing.Color]::FromArgb(0x55, 0, 0)
$mid = [Drawing.Color]::FromArgb(0xAA, 0, 0)
$bright = [Drawing.Color]::FromArgb(0xFF, 0, 0)
$fontBig = New-Object Drawing.Font('Consolas', 44, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$fontMid = New-Object Drawing.Font('Consolas', 22, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$fontSmall = New-Object Drawing.Font('Consolas', 18, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)

function New-Canvas([int]$w, [int]$h) {
    $bmp = New-Object Drawing.Bitmap($w, $h, [Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.Clear($black)
    $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
    $g.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    return @($bmp, $g)
}

function Get-Caption([string]$file) {
    $s = [IO.Path]::GetFileNameWithoutExtension($file) -replace '^\d+-', ''
    $s = $s -replace 'three-quarter', '3/4 view' -replace '-side$', ' (side)' -replace '-tell$', ': tell' -replace '-strike', ': strike'
    return ($s -replace '-', ' ').ToUpperInvariant()
}

function Draw-Text($g, [string]$text, $font, $color, [float]$x, [float]$y, [float]$w, [float]$h, [string]$align = 'Near') {
    $fmt = New-Object Drawing.StringFormat
    $fmt.Alignment = [Drawing.StringAlignment]::$align
    $fmt.LineAlignment = [Drawing.StringAlignment]::Center
    $fmt.Trimming = [Drawing.StringTrimming]::EllipsisCharacter
    $brush = New-Object Drawing.SolidBrush($color)
    $g.DrawString($text, $font, $brush, (New-Object Drawing.RectangleF($x, $y, $w, $h)), $fmt)
    $brush.Dispose(); $fmt.Dispose()
}

$lineup = @()
foreach ($robot in Get-ChildItem $Raw -Directory | Sort-Object { [int]($_.Name -replace '-.*', '') }) {
    $shots = @(Get-ChildItem $robot.FullName -Filter *.png | Sort-Object Name)
    if ($shots.Count -eq 0) { continue }
    $info = @(Get-Content (Join-Path $robot.FullName 'info.txt'))
    $first = [Drawing.Image]::FromFile($shots[0].FullName)
    $cell = $first.Width * $Scale
    $first.Dispose()
    $gap = 12; $label = 40; $header = 176
    $rows = [Math]::Ceiling($shots.Count / $Columns)
    $w = $Columns * $cell + ($Columns + 1) * $gap
    $h = $header + $rows * ($cell + $label + $gap) + $gap
    $bmp, $g = New-Canvas $w $h

    Draw-Text $g $info[0] $fontBig $bright $gap 14 ($w - 2 * $gap) 52
    Draw-Text $g $info[1] $fontMid $mid $gap 68 ($w - 2 * $gap) 30
    $moves = 'MOVES: ' + $info[3] + $(if ($info[2]) { '      SPECIAL: ' + $info[2] } else { '' })
    Draw-Text $g $moves $fontMid $bright $gap 100 ($w - 2 * $gap) 30
    Draw-Text $g $info[4] $fontSmall $mid $gap 132 ($w - 2 * $gap) 30
    $pen = New-Object Drawing.Pen($dark, 2)
    $g.DrawLine($pen, $gap, $header - 8, $w - $gap, $header - 8)

    for ($i = 0; $i -lt $shots.Count; $i++) {
        $x = $gap + ($i % $Columns) * ($cell + $gap)
        $y = $header + [Math]::Floor($i / $Columns) * ($cell + $label + $gap)
        $img = [Drawing.Image]::FromFile($shots[$i].FullName)
        $g.DrawImage($img, $x, $y, $cell, $cell)
        $img.Dispose()
        $g.DrawRectangle($pen, $x, $y, $cell, $cell)
        Draw-Text $g (Get-Caption $shots[$i].Name) $fontMid $mid $x ($y + $cell) $cell $label 'Center'
    }
    $pen.Dispose(); $g.Dispose()
    $path = Join-Path $Out ($robot.Name + '.png')
    $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  $path  ($($shots.Count) poses)"
    # The line-up shows each face: the low guard leaves it open.
    $face = $shots | Where-Object { $_.Name -match '-guard-low\.png$' } | Select-Object -First 1
    if (-not $face) { $face = $shots[0] }
    $lineup += [pscustomobject]@{ Name = $info[0]; Shot = $face.FullName }
}

if ($lineup.Count -gt 0) {
    $img = [Drawing.Image]::FromFile($lineup[0].Shot)
    $cell = $img.Width * $Scale
    $img.Dispose()
    $gap = 12; $label = 44
    $w = $lineup.Count * $cell + ($lineup.Count + 1) * $gap
    $bmp, $g = New-Canvas $w ($cell + $label + 2 * $gap + 60)
    Draw-Text $g 'SCRAP JOCKEY  -  THE CIRCUIT' $fontBig $bright $gap 8 ($w - 2 * $gap) 52 'Center'
    for ($i = 0; $i -lt $lineup.Count; $i++) {
        $x = $gap + $i * ($cell + $gap)
        $img = [Drawing.Image]::FromFile($lineup[$i].Shot)
        $g.DrawImage($img, $x, 68, $cell, $cell)
        $img.Dispose()
        Draw-Text $g ("$($i + 1). " + $lineup[$i].Name) $fontMid $bright $x (68 + $cell) $cell $label 'Center'
    }
    $g.Dispose()
    $path = Join-Path $Out '0-lineup.png'
    $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  $path"
}
