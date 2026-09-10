$lines = [System.IO.File]::ReadAllLines("Assets/Scenes/MainScene.unity")
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match 'm_Name:\s*(RedButton|GreenButton|BlueButton|YellowButton|BlackButton|WhiteButton|ResetButton)') {
        $name = $lines[$i].Trim()
        for ($j = [Math]::Max(0, $i - 30); $j -lt [Math]::Min($lines.Length, $i + 60); $j++) {
            if ($lines[$j] -match 'm_MethodName:\s*(.*)') {
                Write-Host "Line $i ($name) -> Line $($j): $($lines[$j].Trim())"
            }
        }
    }
}
