$lines = [System.IO.File]::ReadAllLines("Assets/Prefabs/AR_R8_Customizer.prefab")
$currentMesh = ""
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match 'm_Name:\s+(Mesh\d+)') {
        $currentMesh = $matches[1]
    }
    if ($lines[$i] -match '-7277522648403455330|-5496438669930915317') {
        Write-Host "$currentMesh uses interior material at line $($i)"
    }
}
