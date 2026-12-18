# Builds the Stardust (별의 조각) currency icon (CC-20261212-07) from the user's original pixel drawing
# (Tools/Art/Source/StardustIcon_UserOriginal.png, 301x383, soft anti-aliased edges).
# The original is an upscaled pixel drawing with ~8.3 px cells. This script rebuilds the cell grid
# (average colour of each cell, opaque when at least half of the cell is covered), then draws it back
# nearest-neighbour into a 128x128 transparent canvas, filling about the same height as ServerGoldIcon128.
# The original file is kept untouched. Refuses to overwrite the output unless -Force.
param(
    [string]$SourcePath = (Join-Path $PSScriptRoot 'Source\StardustIcon_UserOriginal.png'),
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\..\Assets\Project333\Resources\Project333\UI\StardustIcon128.png'),
    [double]$CellSize = 8.33,
    [int]$CanvasSize = 128,
    [int]$TargetHeight = 116,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outputFullPath = [IO.Path]::GetFullPath($OutputPath)
if ((Test-Path -LiteralPath $outputFullPath) -and -not $Force) {
    throw "Refusing to overwrite $outputFullPath. Pass -Force to replace it."
}

$source = [System.Drawing.Bitmap]::FromFile([IO.Path]::GetFullPath($SourcePath))
try {
    # Opaque bounding box of the drawing.
    $minX = $source.Width; $minY = $source.Height; $maxX = -1; $maxY = -1
    for ($x = 0; $x -lt $source.Width; $x++) {
        for ($y = 0; $y -lt $source.Height; $y++) {
            if ($source.GetPixel($x, $y).A -ge 128) {
                if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
                if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
            }
        }
    }
    $boxW = $maxX - $minX + 1; $boxH = $maxY - $minY + 1
    $cols = [Math]::Max(1, [int][Math]::Round($boxW / $CellSize))
    $rows = [Math]::Max(1, [int][Math]::Round($boxH / $CellSize))
    $cellW = $boxW / $cols; $cellH = $boxH / $rows

    $grid = New-Object 'System.Drawing.Color[,]' $cols, $rows
    for ($cx = 0; $cx -lt $cols; $cx++) {
        for ($cy = 0; $cy -lt $rows; $cy++) {
            $x0 = [int][Math]::Floor($minX + $cx * $cellW); $x1 = [int][Math]::Floor($minX + ($cx + 1) * $cellW)
            $y0 = [int][Math]::Floor($minY + $cy * $cellH); $y1 = [int][Math]::Floor($minY + ($cy + 1) * $cellH)
            # Sample the inner part of the cell so blurred borders between cells do not mix colours.
            $ix0 = $x0 + [int](($x1 - $x0) * 0.25); $ix1 = [Math]::Max($ix0 + 1, $x1 - [int](($x1 - $x0) * 0.25))
            $iy0 = $y0 + [int](($y1 - $y0) * 0.25); $iy1 = [Math]::Max($iy0 + 1, $y1 - [int](($y1 - $y0) * 0.25))
            $covered = 0; $total = 0; $r = 0; $g = 0; $b = 0
            for ($x = $ix0; $x -lt $ix1; $x++) {
                for ($y = $iy0; $y -lt $iy1; $y++) {
                    $total++
                    $c = $source.GetPixel([Math]::Min($x, $source.Width - 1), [Math]::Min($y, $source.Height - 1))
                    if ($c.A -ge 128) { $covered++; $r += $c.R; $g += $c.G; $b += $c.B }
                }
            }
            if ($total -gt 0 -and $covered * 2 -ge $total) {
                $grid.SetValue([System.Drawing.Color]::FromArgb(255, [int]($r / $covered), [int]($g / $covered), [int]($b / $covered)), $cx, $cy)
            } else {
                $grid.SetValue([System.Drawing.Color]::Transparent, $cx, $cy)
            }
        }
    }

    $scale = $TargetHeight / $rows
    $drawW = $cols * $scale
    $offsetX = ($CanvasSize - $drawW) / 2.0
    $offsetY = ($CanvasSize - $TargetHeight) / 2.0
    $output = New-Object System.Drawing.Bitmap $CanvasSize, $CanvasSize, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        for ($px = 0; $px -lt $CanvasSize; $px++) {
            for ($py = 0; $py -lt $CanvasSize; $py++) {
                $gx = [int][Math]::Floor(($px + 0.5 - $offsetX) / $scale)
                $gy = [int][Math]::Floor(($py + 0.5 - $offsetY) / $scale)
                if ($gx -ge 0 -and $gx -lt $cols -and $gy -ge 0 -and $gy -lt $rows) {
                    $output.SetPixel($px, $py, $grid.GetValue($gx, $gy))
                } else {
                    $output.SetPixel($px, $py, [System.Drawing.Color]::Transparent)
                }
            }
        }
        $directory = Split-Path -Parent $outputFullPath
        if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
        $output.Save($outputFullPath, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Host "Wrote $outputFullPath (grid ${cols}x${rows}, cell $([Math]::Round($cellW,2))x$([Math]::Round($cellH,2)) px)"
    }
    finally { $output.Dispose() }
}
finally { $source.Dispose() }
