$content = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
$ids = @("1489097617", "1721415916", "1142480626", "684556363", "410087039", "109759241")
foreach ($id in $ids) {
    $regex = [System.Text.RegularExpressions.Regex]"--- !u!1 &$id[\s\S]*?(?=--- !u!1 &\d+|$)"
    $match = $regex.Match($content)
    if ($match.Success) {
        $nameMatch = [System.Text.RegularExpressions.Regex]::Match($match.Value, "m_Name:\s+(.*)")
        $callMatch = [System.Text.RegularExpressions.Regex]::Match($match.Value, "m_MethodName:\s+(.*)")
        Write-Host "ID $id : $($nameMatch.Groups[1].Value) -> Method: $($callMatch.Groups[1].Value)"
    }
}
