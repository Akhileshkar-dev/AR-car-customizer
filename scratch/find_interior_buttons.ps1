$content = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
$regex = [System.Text.RegularExpressions.Regex]"--- !u!1 &(\d+)[\s\S]*?m_Name:\s+(.*Button.*)[\s\S]*?m_Father: \{fileID: 1211101536\}[\s\S]*?m_OnClick:\s*([\s\S]*?)(?=\n\s*m_\w+:|\n---)"
$matches = $regex.Matches($content)
foreach ($m in $matches) {
    Write-Host "GameObject: $($m.Groups[2].Value) (ID: $($m.Groups[1].Value))"
    Write-Host "OnClick:`n$($m.Groups[3].Value)"
}
