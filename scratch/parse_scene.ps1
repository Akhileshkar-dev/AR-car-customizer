$reader = [System.IO.File]::OpenText("Assets/Scenes/MainScene.unity")
$currentDocType = ""
$currentDocId = ""
$currentGoId = ""
$goNames = @{} # docId -> name
$goComponents = @{} # goDocId -> list of compDocId
$compGo = @{} # compDocId -> goDocId
$rectFathers = @{} # rectDocId -> fatherRectDocId
$buttonCalls = @{} # buttonDocId -> list of method names

$inOnClick = $false
$inCalls = $false
$currentMethod = ""
$currentTarget = ""

while (($line = $reader.ReadLine()) -ne $null) {
    if ($line.StartsWith("--- !u!")) {
        $parts = $line.Split(' ')
        $currentDocType = $parts[1].Substring(4)
        $currentDocId = $parts[2].Substring(1)
        $inOnClick = $false
        $inCalls = $false
        continue
    }

    if ($line.StartsWith("  m_Name: ")) {
        $goNames[$currentDocId] = $line.Substring(10).Trim()
    }
    elseif ($line.StartsWith("  m_GameObject: {fileID: ")) {
        $endIdx = $line.IndexOf('}')
        $goId = $line.Substring(25, $endIdx - 25)
        $compGo[$currentDocId] = $goId
    }
    elseif ($line.StartsWith("  m_Father: {fileID: ")) {
        $endIdx = $line.IndexOf('}')
        $fatherId = $line.Substring(21, $endIdx - 21)
        $rectFathers[$currentDocId] = $fatherId
    }
    elseif ($line.StartsWith("  m_OnClick:")) {
        $inOnClick = $true
    }
    elseif ($inOnClick -and $line.StartsWith("      - m_Target:")) {
        # new call
    }
    elseif ($inOnClick -and $line.StartsWith("        m_MethodName: ")) {
        $method = $line.Substring(22).Trim()
        if (-not $buttonCalls.ContainsKey($currentDocId)) {
            $buttonCalls[$currentDocId] = @()
        }
        $buttonCalls[$currentDocId] += $method
    }
}
$reader.Close()

Write-Host "Total GameObjects: $($goNames.Count)"

# Find InteriorPanel
$interiorGoId = ""
foreach ($id in $goNames.Keys) {
    if ($goNames[$id] -eq "InteriorPanel") {
        $interiorGoId = $id
        break
    }
}
Write-Host "InteriorPanel GO ID: $interiorGoId"

# Find RectTransform of InteriorPanel
$interiorRectId = ""
foreach ($cId in $compGo.Keys) {
    if ($compGo[$cId] -eq $interiorGoId -and $rectFathers.ContainsKey($cId)) {
        $interiorRectId = $cId
        break
    }
}
Write-Host "InteriorPanel RectTransform ID: $interiorRectId"

# Find all children of InteriorPanel RectTransform
foreach ($cId in $rectFathers.Keys) {
    if ($rectFathers[$cId] -eq $interiorRectId) {
        $childGoId = $compGo[$cId]
        $childName = $goNames[$childGoId]
        Write-Host "Child GO: $childName (GO: $childGoId, Rect: $cId)"

        # Check if this child or its sub-children have buttons
        foreach ($btnId in $buttonCalls.Keys) {
            if ($compGo[$btnId] -eq $childGoId) {
                Write-Host "  -> Button ID $btnId calls: $($buttonCalls[$btnId] -join ', ')"
            }
        }
    }
}
