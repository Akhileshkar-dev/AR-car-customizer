Add-Type -AssemblyName System.Drawing

function New-AlcantaraTextures {
    param(
        [string]$diffusePath,
        [string]$normalPath,
        [int]$size = 1024
    )
    
    Write-Output "Generating Alcantara textures ($size x $size)..."
    $bmpDiff = New-Object System.Drawing.Bitmap($size, $size)
    $bmpNorm = New-Object System.Drawing.Bitmap($size, $size)
    
    $heights = New-Object "float[,]" $size, $size
    
    # Generate multi-octave organic velvety nap heightmap
    $rand = New-Object System.Random(1337)
    
    # Pre-generate noise seeds
    $grid1 = 16
    $grid2 = 64
    $grid3 = 256
    
    # Simple seamless value noise helper
    $noise1 = New-Object "float[,]" $grid1, $grid1
    $noise2 = New-Object "float[,]" $grid2, $grid2
    $noise3 = New-Object "float[,]" $grid3, $grid3
    
    for ($y = 0; $y -lt $grid1; $y++) { for ($x = 0; $x -lt $grid1; $x++) { $noise1[$x, $y] = [float]$rand.NextDouble() } }
    for ($y = 0; $y -lt $grid2; $y++) { for ($x = 0; $x -lt $grid2; $x++) { $noise2[$x, $y] = [float]$rand.NextDouble() } }
    for ($y = 0; $y -lt $grid3; $y++) { for ($x = 0; $x -lt $grid3; $x++) { $noise3[$x, $y] = [float]$rand.NextDouble() } }
    
    function Get-Noise($noise, $gridSize, $x, $y, $size) {
        $u = ($x / $size) * $gridSize
        $v = ($y / $size) * $gridSize
        $x0 = [int][Math]::Floor($u) % $gridSize
        $y0 = [int][Math]::Floor($v) % $gridSize
        $x1 = ($x0 + 1) % $gridSize
        $y1 = ($y0 + 1) % $gridSize
        $fx = $u - [Math]::Floor($u)
        $fy = $v - [Math]::Floor($v)
        # Smoothstep
        $sx = $fx * $fx * (3.0 - 2.0 * $fx)
        $sy = $fy * $fy * (3.0 - 2.0 * $fy)
        
        $top = (1.0 - $sx) * $noise[$x0, $y0] + $sx * $noise[$x1, $y0]
        $bot = (1.0 - $sx) * $noise[$x0, $y1] + $sx * $noise[$x1, $y1]
        return (1.0 - $sy) * $top + $sy * $bot
    }
    
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            $oct1 = Get-Noise $noise1 $grid1 $x $y $size
            $oct2 = Get-Noise $noise2 $grid2 $x $y $size
            $oct3 = Get-Noise $noise3 $grid3 $x $y $size
            
            # High frequency microfiber felt
            $micro = ([float]$rand.NextDouble() - 0.5) * 0.15
            
            # Combined organic suede nap
            $h = ($oct1 * 0.50 + $oct2 * 0.32 + $oct3 * 0.18) + $micro
            $heights[$x, $y] = $h
            
            # Alcantara diffuse tone: calibrated around 0.82 (210) for rich color multiplier
            $val = 0.80 + ($h - 0.5) * 0.28
            $val = [Math]::Max(0.0, [Math]::Min(1.0, $val))
            $cByte = [int]($val * 255.0)
            
            # Very subtle warm undertone characteristic of automotive alcantara
            $rByte = [int][Math]::Min(255, $cByte + 2)
            $gByte = [int]$cByte
            $bByte = [int][Math]::Max(0, $cByte - 2)
            
            $col = [System.Drawing.Color]::FromArgb(255, $rByte, $gByte, $bByte)
            $bmpDiff.SetPixel($x, $y, $col)
        }
    }
    
    # Calculate Tangent Normal Map from heightmap gradient
    $bumpStrength = 2.2
    for ($y = 0; $y -lt $size; $y++) {
        $yp1 = ($y + 1) % $size
        $ym1 = ($y - 1 + $size) % $size
        for ($x = 0; $x -lt $size; $x++) {
            $xp1 = ($x + 1) % $size
            $xm1 = ($x - 1 + $size) % $size
            
            $dx = ($heights[$xp1, $y] - $heights[$xm1, $y]) * $bumpStrength
            $dy = ($heights[$x, $yp1] - $heights[$x, $ym1]) * $bumpStrength
            $dz = 1.0
            
            $len = [Math]::Sqrt($dx * $dx + $dy * $dy + $dz * $dz)
            $nx = (-$dx / $len) * 0.5 + 0.5
            $ny = (-$dy / $len) * 0.5 + 0.5
            $nz = ($dz / $len) * 0.5 + 0.5
            
            $nr = [int]([Math]::Max(0.0, [Math]::Min(1.0, $nx)) * 255.0)
            $ng = [int]([Math]::Max(0.0, [Math]::Min(1.0, $ny)) * 255.0)
            $nb = [int]([Math]::Max(0.0, [Math]::Min(1.0, $nz)) * 255.0)
            
            $colN = [System.Drawing.Color]::FromArgb(255, $nr, $ng, $nb)
            $bmpNorm.SetPixel($x, $y, $colN)
        }
    }
    
    $bmpDiff.Save($diffusePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmpNorm.Save($normalPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmpDiff.Dispose()
    $bmpNorm.Dispose()
    Write-Output "Saved: $diffusePath and $normalPath"
}

function New-BrushedMetalTextures {
    param(
        [string]$diffusePath,
        [string]$normalPath,
        [int]$size = 1024
    )
    
    Write-Output "Generating Brushed Metal textures ($size x $size)..."
    $bmpDiff = New-Object System.Drawing.Bitmap($size, $size)
    $bmpNorm = New-Object System.Drawing.Bitmap($size, $size)
    
    $rand = New-Object System.Random(4242)
    
    # 1. Continuous linear horizontal brushing striations across columns
    $lineStrengths = New-Object "float[]" $size
    for ($y = 0; $y -lt $size; $y++) {
        $lineStrengths[$y] = ([float]$rand.NextDouble() - 0.5)
    }
    
    # Multi-frequency horizontal streaks
    $stripes = New-Object "float[]" $size
    for ($y = 0; $y -lt $size; $y++) {
        $s = 0.0
        # fine scratches
        $s += $lineStrengths[$y] * 0.55
        # slightly wider tool marks
        $ym1 = ($y - 1 + $size) % $size
        $yp1 = ($y + 1) % $size
        $s += ($lineStrengths[$ym1] + $lineStrengths[$yp1]) * 0.20
        $stripes[$y] = $s
    }
    
    $heights = New-Object "float[,]" $size, $size
    
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            # Subtle along-groove modulation to avoid completely flat streaks
            $freqX = [Math]::Sin($x * 2.0 * [Math]::PI / $size * 3.0) * 0.05 +
            [Math]::Cos($x * 2.0 * [Math]::PI / $size * 7.0) * 0.03
            
            $microNoise = ([float]$rand.NextDouble() - 0.5) * 0.08
            
            $h = 0.5 + ($stripes[$y] * 0.40) + $freqX + $microNoise
            $heights[$x, $y] = $h
            
            # Machined aluminum diffuse luminance: crisp high-end satin silver (~230 base)
            $val = 0.88 + ($h - 0.5) * 0.22
            $val = [Math]::Max(0.0, [Math]::Min(1.0, $val))
            $cByte = [int]($val * 255.0)
            
            # Crisp neutral silver with faint cool highlight
            $rByte = [int][Math]::Max(0, $cByte - 1)
            $gByte = [int]$cByte
            $bByte = [int][Math]::Min(255, $cByte + 2)
            
            $col = [System.Drawing.Color]::FromArgb(255, $rByte, $gByte, $bByte)
            $bmpDiff.SetPixel($x, $y, $col)
        }
    }
    
    # Calculate Directional Tangent Normal Map (pronounced dy for horizontal brush streaks)
    $bumpStrengthY = 4.5
    $bumpStrengthX = 0.6
    
    for ($y = 0; $y -lt $size; $y++) {
        $yp1 = ($y + 1) % $size
        $ym1 = ($y - 1 + $size) % $size
        for ($x = 0; $x -lt $size; $x++) {
            $xp1 = ($x + 1) % $size
            $xm1 = ($x - 1 + $size) % $size
            
            $dx = ($heights[$xp1, $y] - $heights[$xm1, $y]) * $bumpStrengthX
            $dy = ($heights[$x, $yp1] - $heights[$x, $ym1]) * $bumpStrengthY
            $dz = 1.0
            
            $len = [Math]::Sqrt($dx * $dx + $dy * $dy + $dz * $dz)
            $nx = (-$dx / $len) * 0.5 + 0.5
            $ny = (-$dy / $len) * 0.5 + 0.5
            $nz = ($dz / $len) * 0.5 + 0.5
            
            $nr = [int]([Math]::Max(0.0, [Math]::Min(1.0, $nx)) * 255.0)
            $ng = [int]([Math]::Max(0.0, [Math]::Min(1.0, $ny)) * 255.0)
            $nb = [int]([Math]::Max(0.0, [Math]::Min(1.0, $nz)) * 255.0)
            
            $colN = [System.Drawing.Color]::FromArgb(255, $nr, $ng, $nb)
            $bmpNorm.SetPixel($x, $y, $colN)
        }
    }
    
    $bmpDiff.Save($diffusePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmpNorm.Save($normalPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmpDiff.Dispose()
    $bmpNorm.Dispose()
    Write-Output "Saved: $diffusePath and $normalPath"
}

New-AlcantaraTextures -diffusePath "Assets/Resources/CarTextures/alcantara_diffuse.png" -normalPath "Assets/Resources/CarTextures/alcantara_normal.png" -size 1024
New-BrushedMetalTextures -diffusePath "Assets/Resources/CarTextures/brushed_metal_diffuse.png" -normalPath "Assets/Resources/CarTextures/brushed_metal_normal.png" -size 1024
