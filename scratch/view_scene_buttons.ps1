$ids = @("684556365", "133553587", "1742997588", "418616856", "1142480628", "1492485365")
$lines = [System.IO.File]::ReadAllLines("Assets/Scenes/MainScene.unity")
for ($i = 0; $i -lt $lines.Length; $i++) {
    foreach ($id in $ids) {
        if ($lines[$i].StartsWith("--- !u!114 &$id")) {
            Write-Host "Found Button component $id at line $($i):"
            for ($j = $i; $j -lt [Math]::Min($lines.Length, $i + 40); $j++) {
                Write-Host "  $($lines[$j])"
                if ($lines[$j].StartsWith("--- !u!")) { break }
            }
        }
    }
}
