Add-Type -AssemblyName System.Drawing
$paths = @(
    'Assets/Resources/CarTextures/Metal051A_2K-PNG_Color.png',
    'Assets/Resources/CarTextures/Metal051A_2K_Normal.png',
    'Assets/Resources/CarTextures/Metal059A_2K-PNG_Color.png',
    'Assets/Resources/CarTextures/alcantara_normal.png',
    'Assets/Resources/CarTextures/Fabric004_2K-PNG_Color.png'
)

foreach ($p in $paths) {
    if (Test-Path $p) {
        $item = Get-Item $p
        $bmp = [System.Drawing.Bitmap]::FromFile($item.FullName)
        
        # Sample a 64x64 grid
        $rSum = 0; $gSum = 0; $bSum = 0; $count = 0
        for ($y = 0; $y -lt $bmp.Height; $y += [Math]::Max(1, [int]($bmp.Height / 32))) {
            for ($x = 0; $x -lt $bmp.Width; $x += [Math]::Max(1, [int]($bmp.Width / 32))) {
                $c = $bmp.GetPixel($x, $y)
                $rSum += $c.R; $gSum += $c.G; $bSum += $c.B; $count++
            }
        }
        $rAvg = [int]($rSum / $count); $gAvg = [int]($gSum / $count); $bAvg = [int]($bSum / $count)
        Write-Output "$p : Mean RGB=($rAvg, $gAvg, $bAvg)"
        $bmp.Dispose()
    }
}
