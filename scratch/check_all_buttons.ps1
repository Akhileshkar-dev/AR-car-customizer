$reader = [System.IO.File]::OpenText("Assets/Scenes/MainScene.unity")
$currentDocId = ""
$goNames = @{}
$compGo = @{}
$buttonCalls = @{}
$inOnClick = $false

while (($line = $reader.ReadLine()) -ne $null) {
    if ($line.StartsWith("--- !u!")) {
        $parts = $line.Split(' ')
        $currentDocId = $parts[2].Substring(1)
        $inOnClick = $false
        continue
    }
    if ($line.StartsWith("  m_Name: ")) {
        $goNames[$currentDocId] = $line.Substring(10).Trim()
    }
    elseif ($line.StartsWith("  m_GameObject: {fileID: ")) {
        $endIdx = $line.IndexOf('}')
        $compGo[$currentDocId] = $line.Substring(25, $endIdx - 25)
    }
    elseif ($line.StartsWith("  m_OnClick:")) {
        $inOnClick = $true
    }
    elseif ($inOnClick -and $line.StartsWith("        m_MethodName: ")) {
        $method = $line.Substring(22).Trim()
        $buttonCalls[$currentDocId] = $method
    }
}
$reader.Close()

foreach ($btnId in $buttonCalls.Keys) {
    $goId = $compGo[$btnId]
    $goName = $goNames[$goId]
    Write-Host "Button on GO '$goName' ($goId) calls: $($buttonCalls[$btnId])"
}
