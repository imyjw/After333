# Draws the deck-building reroll button icon (CC-20261212-01) as pixel art:
# a dark rounded tile with a fine dot texture, a lime rim with a stepped (opaque) glow ring,
# and a lime clockwise circular arrow. 32x32 art pixels, nearest-neighbour scaled (default x4 = 128x128).
# Inspired by the user's reference image (dark tile, lime neon rim, lime refresh arrow); drawn from scratch
# with ENDESGA 64 colours and opaque pixels only, to match the project's pixel UI.
# Refuses to overwrite an existing PNG unless -Force, so a later hand-edited icon is never replaced by accident.
param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\..\Assets\Project333\Resources\Project333\UI\DeckBuildingRerollIcon.png'),
    [int]$Scale = 4,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outputFullPath = [IO.Path]::GetFullPath($OutputPath)
if ((Test-Path -LiteralPath $outputFullPath) -and -not $Force) {
    throw "Refusing to overwrite $outputFullPath. Pass -Force to replace it."
}

$size = 32
$center = 16.0
function Get-Color([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }

$palette = @{
    Glow        = Get-Color '#1e6f50'
    Rim         = Get-Color '#5ac54f'
    RimLight    = Get-Color '#99e65f'
    Tile        = Get-Color '#1b1b1b'
    DotTop      = Get-Color '#3d3d3d'
    DotBottom   = Get-Color '#272727'
    ArrowLine   = Get-Color '#0b0b0b'
    Arrow       = Get-Color '#99e65f'
    ArrowLight  = Get-Color '#d3fc7e'
    ArrowShade  = Get-Color '#5ac54f'
}

function Test-RoundRect([double]$px, [double]$py, [double]$inset, [double]$radius) {
    $lo = $inset
    $hi = $size - $inset
    if ($px -lt $lo -or $px -gt $hi -or $py -lt $lo -or $py -gt $hi) { return $false }
    $cx = [Math]::Min([Math]::Max($px, $lo + $radius), $hi - $radius)
    $cy = [Math]::Min([Math]::Max($py, $lo + $radius), $hi - $radius)
    return (($px - $cx) * ($px - $cx) + ($py - $cy) * ($py - $cy)) -le ($radius * $radius)
}

# Arrow geometry in y-up coordinates around the tile centre.
$innerRadius = 5.2
$outerRadius = 9.0
$gapStart = -25.0   # degrees; the open gap of the arrow is between these angles (upper right)
$gapEnd = 55.0
$headAngle = $gapEnd * [Math]::PI / 180.0
$radial = @([Math]::Cos($headAngle), [Math]::Sin($headAngle))
$tangent = @([Math]::Sin($headAngle), -[Math]::Cos($headAngle))   # clockwise direction
$midRadius = ($innerRadius + $outerRadius) / 2.0
$baseCenter = @(($radial[0] * $midRadius), ($radial[1] * $midRadius))
$halfBase = 4.6
$tipLength = 6.0
$headA = @(($baseCenter[0] + $radial[0] * $halfBase), ($baseCenter[1] + $radial[1] * $halfBase))
$headB = @(($baseCenter[0] - $radial[0] * $halfBase), ($baseCenter[1] - $radial[1] * $halfBase))
$headTip = @(($baseCenter[0] + $tangent[0] * $tipLength), ($baseCenter[1] + $tangent[1] * $tipLength))

function Get-Side($ax, $ay, $bx, $by, $px, $py) { ($bx - $ax) * ($py - $ay) - ($by - $ay) * ($px - $ax) }

function Test-Head([double]$u, [double]$v) {
    $d1 = Get-Side $headA[0] $headA[1] $headB[0] $headB[1] $u $v
    $d2 = Get-Side $headB[0] $headB[1] $headTip[0] $headTip[1] $u $v
    $d3 = Get-Side $headTip[0] $headTip[1] $headA[0] $headA[1] $u $v
    $hasNegative = ($d1 -lt 0) -or ($d2 -lt 0) -or ($d3 -lt 0)
    $hasPositive = ($d1 -gt 0) -or ($d2 -gt 0) -or ($d3 -gt 0)
    return -not ($hasNegative -and $hasPositive)
}

function Get-ArrowPart([int]$x, [int]$y) {
    $u = ($x + 0.5) - $center
    $v = $center - ($y + 0.5)
    $r = [Math]::Sqrt($u * $u + $v * $v)
    $angle = [Math]::Atan2($v, $u) * 180.0 / [Math]::PI
    if (Test-Head $u $v) { return 'Head' }
    if ($r -ge $innerRadius -and $r -le $outerRadius -and -not ($angle -gt $gapStart -and $angle -lt $gapEnd)) {
        if ($r -ge $outerRadius - 1.2 -and $angle -ge 60 -and $angle -le 215) { return 'Light' }
        if ($r -le $innerRadius + 1.1 -or ($angle -le -40 -and $angle -ge -150 -and $r -ge $outerRadius - 1.2)) { return 'Shade' }
        return 'Body'
    }
    return $null
}

$art = New-Object 'System.Drawing.Color[,]' $size, $size
$arrowMask = New-Object 'bool[,]' $size, $size
for ($y = 0; $y -lt $size; $y++) {
    for ($x = 0; $x -lt $size; $x++) {
        $arrowMask[$x, $y] = $null -ne (Get-ArrowPart $x $y)
    }
}

for ($y = 0; $y -lt $size; $y++) {
    for ($x = 0; $x -lt $size; $x++) {
        $px = $x + 0.5
        $py = $y + 0.5
        $color = [System.Drawing.Color]::Transparent
        if (Test-RoundRect $px $py 0 7) { $color = $palette.Glow }
        if (Test-RoundRect $px $py 1 6) {
            $color = if (($x + $y) -lt 26) { $palette.RimLight } else { $palette.Rim }
        }
        if (Test-RoundRect $px $py 2 5) {
            $color = $palette.Tile
            if (($x % 3) -eq 1 -and ($y % 3) -eq 1) {
                $color = if ($y -lt 14) { $palette.DotTop } else { $palette.DotBottom }
            }

            $part = Get-ArrowPart $x $y
            switch ($part) {
                'Head'  { $color = $palette.Arrow }
                'Light' { $color = $palette.ArrowLight }
                'Shade' { $color = $palette.ArrowShade }
                'Body'  { $color = $palette.Arrow }
                default {
                    $touchesArrow = $false
                    for ($dy = -1; $dy -le 1 -and -not $touchesArrow; $dy++) {
                        for ($dx = -1; $dx -le 1 -and -not $touchesArrow; $dx++) {
                            $nx = $x + $dx
                            $ny = $y + $dy
                            if ($nx -ge 0 -and $ny -ge 0 -and $nx -lt $size -and $ny -lt $size -and $arrowMask[$nx, $ny]) {
                                $touchesArrow = $true
                            }
                        }
                    }

                    if ($touchesArrow) { $color = $palette.ArrowLine }
                }
            }
        }

        $art[$x, $y] = $color
    }
}

$bitmap = New-Object System.Drawing.Bitmap ($size * $Scale), ($size * $Scale), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
try {
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            $color = $art[$x, $y]
            for ($sy = 0; $sy -lt $Scale; $sy++) {
                for ($sx = 0; $sx -lt $Scale; $sx++) {
                    $bitmap.SetPixel($x * $Scale + $sx, $y * $Scale + $sy, $color)
                }
            }
        }
    }

    $directory = Split-Path -Parent $outputFullPath
    if (-not (Test-Path -LiteralPath $directory)) { throw "Output folder does not exist: $directory" }
    $bitmap.Save($outputFullPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output "Wrote $outputFullPath ($($size * $Scale)x$($size * $Scale))."
} finally {
    $bitmap.Dispose()
}
