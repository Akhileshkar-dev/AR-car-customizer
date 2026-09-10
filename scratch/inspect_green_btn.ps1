$content = [System.IO.File]::ReadAllText("Assets/Scenes/MainScene.unity")
$regex = [System.Text.RegularExpressions.Regex]"--- !u!1 &1142480626[\s\S]*?(?=--- !u!1 &\d+|$)"
$match = $regex.Match($content)
Write-Host $match.Value
