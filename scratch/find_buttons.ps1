$content = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
$regex = [System.Text.RegularExpressions.Regex]"--- !u!1 &(\d+)[\s\S]*?m_Name:\s+(.*Button.*)[\s\S]*?m_Father: \{fileID: (\d+)\}[\s\S]*?m_OnClick:\s*([\s\S]*?)(?=\n\s*m_\w+:|\n---)"
$matches = $regex.Matches($content)
foreach ($m in $matches) {
    $id = $m.Groups[1].Value
    $btnName = $m.Groups[2].Value
    $fatherId = $m.Groups[3].Value
    $onClick = $m.Groups[4].Value.Trim()
    Write-Host "BUTTON ID: $id Name: $btnName Father: $fatherId"
    Write-Host "   $onClick"
}
