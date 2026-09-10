$text = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
$pattern = '--- !u!1 &(\d+)\r?\nGameObject:\r?\n[\s\S]*?m_Name: InteriorPanel\r?\n'
$mPanel = [System.Text.RegularExpressions.Regex]::Match($text, $pattern)
if ($mPanel.Success) {
    $panelGoId = $mPanel.Groups[1].Value
    Write-Host "InteriorPanel GO ID: $panelGoId"
    $rectPattern = '--- !u!224 &(\d+)\r?\nRectTransform:\r?\n[\s\S]*?m_GameObject: \{fileID: ' + $panelGoId + '\}'
    $mRect = [System.Text.RegularExpressions.Regex]::Match($text, $rectPattern)
    if ($mRect.Success) {
        $panelRectId = $mRect.Groups[1].Value
        Write-Host "InteriorPanel RectTransform ID: $panelRectId"
        $childPattern = '--- !u!224 &(\d+)\r?\nRectTransform:\r?\n[\s\S]*?m_GameObject: \{fileID: (\d+)\}[\s\S]*?m_Father: \{fileID: ' + $panelRectId + '\}'
        $children = [System.Text.RegularExpressions.Regex]::Matches($text, $childPattern)
        foreach ($child in $children) {
            $childRectId = $child.Groups[1].Value
            $childGoId = $child.Groups[2].Value
            $goPattern = '--- !u!1 &' + $childGoId + '\r?\nGameObject:\r?\n[\s\S]*?m_Name: ([^\r\n]+)'
            $goMatch = [System.Text.RegularExpressions.Regex]::Match($text, $goPattern)
            $goName = if ($goMatch.Success) { $goMatch.Groups[1].Value } else { "Unknown" }
            Write-Host "Child: $goName (GO: $childGoId, Rect: $childRectId)"
            $btnPattern = '--- !u!114 &(\d+)\r?\nMonoBehaviour:\r?\n[\s\S]*?m_GameObject: \{fileID: ' + $childGoId + '\}[\s\S]*?m_OnClick:\r?\n([\s\S]*?)(?=\r?\n  m_\w+:|\r?\n---)'
            $btnMatch = [System.Text.RegularExpressions.Regex]::Match($text, $btnPattern)
            if ($btnMatch.Success) {
                Write-Host "  OnClick:"
                Write-Host $btnMatch.Groups[2].Value
            }
        }
    }
} else {
    Write-Host "InteriorPanel not found"
}
