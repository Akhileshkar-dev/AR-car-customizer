$ids = @("684556365", "133553587", "1742997588", "418616856", "1142480628", "1492485365")
$content = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
foreach ($id in $ids) {
    # Match the block for this ID
    $pattern = "(--- !u!114 &$id[\s\S]*?m_OnClick:\r?\n\s+m_PersistentCalls:\r?\n\s+m_Calls:)[\s\S]*?(?=\r?\n---|\r?\n  m_\w+:)"
    # We want to replace m_Calls: \r?\n      - ... with m_Calls: []
    $regex = [System.Text.RegularExpressions.Regex]$pattern
    if ($regex.IsMatch($content)) {
        Write-Host "Matched button $id"
        $content = $regex.Replace($content, "`$1 []", 1)
    } else {
        Write-Host "Could not match button $id"
    }
}
[System.IO.File]::WriteAllText("Assets/Scenes/MainScene.unity", $content)
Write-Host "Finished updating MainScene.unity"
