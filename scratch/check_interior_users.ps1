$content = [System.IO.File]::ReadAllText("Assets/Prefabs/AR_R8_Customizer.prefab")
$matches = [System.Text.RegularExpressions.Regex]::Matches($content, "m_Name:\s+(Mesh\d+)[\s\S]*?m_Materials:\s*([\s\S]*?)(?=\n\s*m_\w+:|\n---)")
foreach ($m in $matches) {
    $meshName = $m.Groups[1].Value
    $mats = $m.Groups[2].Value.Trim()
    if ($mats -match "-7277522648403455330" -or $mats -match "-5496438669930915317") {
        Write-Host "$meshName uses interior material: $mats"
    }
}
