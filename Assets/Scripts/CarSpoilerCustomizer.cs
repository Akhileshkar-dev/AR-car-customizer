using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarSpoilerCustomizer : MonoBehaviour
{
    [Header("Dependencies")]
    public TapToPlace tapToPlace;

    [Header("UI Buttons")]
    public Button style1Button;
    public Button style2Button;
    public Button style3Button;

    [Header("Current Selection")]
    public int currentStyleIndex = 0; // 0 = Style 1 (Original), 1 = Style 2 (Sport), 2 = Style 3 (GT Wing)

    private GameObject trackedPlacedCar;

    // Hierarchy objects under <CarRoot>/BodyParts/Spoilers/
    private GameObject spoilersContainer;
    private GameObject spoilerOriginalObj;
    private GameObject spoilerSportObj;
    private GameObject spoilerGTWingObj;

    private Material sharedAeroMaterial;
    private Coroutine transitionCoroutine;

    void Start()
    {
        InitializeSpoilerSystem();
    }

    void OnEnable()
    {
        LocateAndSetupSpoilersInPlacedCar();
    }

    void Update()
    {
        if (tapToPlace != null)
        {
            GameObject currentCar = tapToPlace.GetPlacedCar();
            if (currentCar != null && currentCar != trackedPlacedCar)
            {
                LocateAndSetupSpoilersInPlacedCar();
            }
        }
    }

    public void InitializeSpoilerSystem()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        BindUIButtons();
        LocateAndSetupSpoilersInPlacedCar();
    }

    private void BindUIButtons()
    {
        if (style1Button == null) style1Button = FindButtonInScene("SpoilerStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("SpoilerStyle2Button");
        if (style3Button == null) style3Button = FindButtonInScene("SpoilerStyle3Button");

        if (style1Button != null)
        {
            style1Button.onClick.RemoveListener(SelectStyle1);
            style1Button.onClick.AddListener(SelectStyle1);
        }
        if (style2Button != null)
        {
            style2Button.onClick.RemoveListener(SelectStyle2);
            style2Button.onClick.AddListener(SelectStyle2);
        }
        if (style3Button != null)
        {
            style3Button.onClick.RemoveListener(SelectStyle3);
            style3Button.onClick.AddListener(SelectStyle3);
        }
    }

    private Button FindButtonInScene(string buttonName)
    {
        GameObject btnObj = GameObject.Find(buttonName);
        if (btnObj != null) return btnObj.GetComponent<Button>();

        Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button b in allButtons)
        {
            if (b != null && b.gameObject != null && b.gameObject.name == buttonName)
            {
                return b;
            }
        }
        return null;
    }

    public bool LocateSpoilersInPlacedCar()
    {
        return LocateAndSetupSpoilersInPlacedCar();
    }

    public bool LocateAndSetupSpoilersInPlacedCar()
    {
        if (tapToPlace == null) tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        GameObject currentCar = tapToPlace != null ? tapToPlace.GetPlacedCar() : null;

        if (currentCar == null)
        {
            CarColorChanger colorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
            if (colorChanger != null) currentCar = colorChanger.gameObject;
        }

        if (currentCar == null) return false;

        if (trackedPlacedCar != currentCar || spoilersContainer == null || spoilerOriginalObj == null)
        {
            trackedPlacedCar = currentCar;
            SetupSpoilerHierarchy(currentCar);
        }

        return spoilersContainer != null;
    }

    private void SetupSpoilerHierarchy(GameObject carRoot)
    {
        // Find or create <CarRoot>/BodyParts/Spoilers/ hierarchy
        Transform bodyPartsTr = carRoot.transform.Find("BodyParts");
        if (bodyPartsTr == null)
        {
            GameObject bpObj = new GameObject("BodyParts");
            bpObj.transform.SetParent(carRoot.transform, false);
            bodyPartsTr = bpObj.transform;
        }

        Transform spoilersTr = bodyPartsTr.Find("Spoilers");
        if (spoilersTr == null)
        {
            GameObject spObj = new GameObject("Spoilers");
            spObj.transform.SetParent(bodyPartsTr, false);
            spoilersTr = spObj.transform;
        }
        spoilersContainer = spoilersTr.gameObject;

        // 1. Locate Mesh42 (Factory OEM Audi R8 Spoiler)
        GameObject mesh42Obj = null;
        Transform[] allChildren = carRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allChildren)
        {
            if (t != null && t.name.Equals("Mesh42", StringComparison.OrdinalIgnoreCase))
            {
                mesh42Obj = t.gameObject;
                break;
            }
        }

        MeshFilter origMf = mesh42Obj != null ? mesh42Obj.GetComponent<MeshFilter>() : null;
        MeshRenderer origMr = mesh42Obj != null ? mesh42Obj.GetComponent<MeshRenderer>() : null;
        Bounds meshBounds = (origMf != null && origMf.sharedMesh != null) ? origMf.sharedMesh.bounds : new Bounds(Vector3.zero, new Vector3(1.2f, 0.1f, 0.2f));
        Material oemMat = origMr != null ? origMr.sharedMaterial : null;

        // 1. Spoiler_Original (Style 1)
        Transform origTr = spoilersTr.Find("Spoiler_Original");
        if (origTr == null)
        {
            GameObject origParent = new GameObject("Spoiler_Original");
            origParent.transform.SetParent(spoilersTr, false);
            origTr = origParent.transform;
        }
        spoilerOriginalObj = origTr.gameObject;

        // Group Mesh42 under Spoiler_Original without altering its relative transform
        if (mesh42Obj != null && mesh42Obj.transform.parent != origTr)
        {
            mesh42Obj.transform.SetParent(origTr, true);
        }

        // 2. Spoiler_Sport (Style 2 — Sleek low-profile performance spoiler lip with 2 solid 3D mounting feet)
        Transform sportTr = spoilersTr.Find("Spoiler_Sport");
        if (sportTr == null)
        {
            GameObject sportObj = BuildSportSpoilerMeshObject(meshBounds, oemMat);
            sportObj.name = "Spoiler_Sport";
            sportObj.transform.SetParent(spoilersTr, false);
            if (mesh42Obj != null)
            {
                sportObj.transform.localPosition = mesh42Obj.transform.localPosition;
                sportObj.transform.localRotation = mesh42Obj.transform.localRotation;
                sportObj.transform.localScale = mesh42Obj.transform.localScale;
            }
            sportTr = sportObj.transform;
        }
        spoilerSportObj = sportTr.gameObject;

        // 3. Spoiler_GT_Wing (Style 3 — Motorsport GT wing with 2 prominent 3D stanchions & endplates)
        Transform gtTr = spoilersTr.Find("Spoiler_GT_Wing");
        if (gtTr == null)
        {
            GameObject gtObj = BuildGTWingMeshObject(meshBounds, oemMat);
            gtObj.name = "Spoiler_GT_Wing";
            gtObj.transform.SetParent(spoilersTr, false);
            if (mesh42Obj != null)
            {
                gtObj.transform.localPosition = mesh42Obj.transform.localPosition;
                gtObj.transform.localRotation = mesh42Obj.transform.localRotation;
                gtObj.transform.localScale = mesh42Obj.transform.localScale;
            }
            gtTr = gtObj.transform;
        }
        spoilerGTWingObj = gtTr.gameObject;

        // Console Logging
        Debug.Log("CarSpoilerCustomizer: Found 3 spoiler styles");
        Debug.Log($"Spoiler_Original (Style 1) -> {(currentStyleIndex == 0 ? "Active" : "Inactive")}");
        Debug.Log($"Spoiler_Sport (Style 2) -> {(currentStyleIndex == 1 ? "Active" : "Inactive")}");
        Debug.Log($"Spoiler_GT_Wing (Style 3) -> {(currentStyleIndex == 2 ? "Active" : "Inactive")}");

        // Apply initial style selection
        ApplySpoilerSelectionInstant(currentStyleIndex);
    }

    public void SelectStyle1()
    {
        ApplySpoilerStyle(0);
        HighlightSelectedButton(style1Button);
        Debug.Log("Selected Spoiler Style 1 (Original)");
        Debug.Log("Spoiler switched successfully");
    }

    public void SelectStyle2()
    {
        ApplySpoilerStyle(1);
        HighlightSelectedButton(style2Button);
        Debug.Log("Selected Spoiler Style 2 (Sport)");
        Debug.Log("Spoiler switched successfully");
    }

    public void SelectStyle3()
    {
        ApplySpoilerStyle(2);
        HighlightSelectedButton(style3Button);
        Debug.Log("Selected Spoiler Style 3 (GT Wing)");
        Debug.Log("Spoiler switched successfully");
    }

    public void ApplySpoilerStyle(int styleIndex)
    {
        LocateAndSetupSpoilersInPlacedCar();
        currentStyleIndex = styleIndex;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(AnimateSpoilerTransition(styleIndex));
    }

    private void ApplySpoilerSelectionInstant(int styleIndex)
    {
        currentStyleIndex = styleIndex;

        if (spoilerOriginalObj != null) spoilerOriginalObj.SetActive(styleIndex == 0);
        if (spoilerSportObj != null) spoilerSportObj.SetActive(styleIndex == 1);
        if (spoilerGTWingObj != null) spoilerGTWingObj.SetActive(styleIndex == 2);
    }

    private IEnumerator AnimateSpoilerTransition(int targetStyle)
    {
        GameObject targetObj = targetStyle == 0 ? spoilerOriginalObj : (targetStyle == 1 ? spoilerSportObj : spoilerGTWingObj);
        List<GameObject> inactiveObjs = new List<GameObject>();
        if (targetStyle != 0 && spoilerOriginalObj != null) inactiveObjs.Add(spoilerOriginalObj);
        if (targetStyle != 1 && spoilerSportObj != null) inactiveObjs.Add(spoilerSportObj);
        if (targetStyle != 2 && spoilerGTWingObj != null) inactiveObjs.Add(spoilerGTWingObj);

        if (targetObj != null)
        {
            targetObj.SetActive(true);
            targetObj.transform.localScale = Vector3.one * 0.96f;
        }

        foreach (GameObject inact in inactiveObjs)
        {
            if (inact != null) inact.SetActive(false);
        }

        float elapsed = 0f;
        float duration = 0.18f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            if (targetObj != null)
            {
                targetObj.transform.localScale = Vector3.Lerp(Vector3.one * 0.96f, Vector3.one, t);
            }

            yield return null;
        }

        if (targetObj != null) targetObj.transform.localScale = Vector3.one;
    }

    public void ResetSpoilerToDefault()
    {
        SelectStyle1();
    }

    private void HighlightSelectedButton(Button selectedButton)
    {
        if (style1Button == null) style1Button = FindButtonInScene("SpoilerStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("SpoilerStyle2Button");
        if (style3Button == null) style3Button = FindButtonInScene("SpoilerStyle3Button");

        Button[] allButtons = new Button[] { style1Button, style2Button, style3Button };
        foreach (Button b in allButtons)
        {
            if (b == null) continue;
            Image img = b.GetComponent<Image>();
            if (b == selectedButton)
            {
                b.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);
                if (img != null) img.color = Color.white;
            }
            else
            {
                b.transform.localScale = Vector3.one;
                if (img != null) img.color = new Color(0.82f, 0.82f, 0.82f, 1.0f);
            }
        }
    }

    // =========================================================
    // HIGH QUALITY 3D SPOILER MESH GENERATION WITH SOLID 3D ATTACHMENTS
    // =========================================================

    private Material GetOrCreateAeroMaterial(Material oemMaterial)
    {
        if (sharedAeroMaterial != null) return sharedAeroMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null && oemMaterial != null) shader = oemMaterial.shader;
        if (shader == null) shader = Shader.Find("Standard");

        sharedAeroMaterial = new Material(shader);
        sharedAeroMaterial.name = "URP_AeroCarbonSpoiler_Mat";
        sharedAeroMaterial.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f, 1.0f));
        if (sharedAeroMaterial.HasProperty("_Color")) sharedAeroMaterial.SetColor("_Color", new Color(0.12f, 0.12f, 0.14f, 1.0f));
        if (sharedAeroMaterial.HasProperty("_Metallic")) sharedAeroMaterial.SetFloat("_Metallic", 0.88f);
        if (sharedAeroMaterial.HasProperty("_Smoothness")) sharedAeroMaterial.SetFloat("_Smoothness", 0.92f);

        return sharedAeroMaterial;
    }

    private GameObject BuildSportSpoilerMeshObject(Bounds b, Material oemMaterial)
    {
        // Style 2: Low-profile performance spoiler lip with 2 solid 3D mounting feet
        GameObject sportObj = new GameObject("Spoiler_Sport");
        MeshFilter mf = sportObj.AddComponent<MeshFilter>();
        MeshRenderer mr = sportObj.AddComponent<MeshRenderer>();

        Vector3 center = b.center;
        Vector3 size = b.size;

        float width = size.x > 0.5f ? size.x * 1.08f : 1.22f;
        float chord = size.z > 0.1f ? size.z * 1.12f : 0.18f;
        float thickness = 0.038f;
        float yPos = center.y + 0.04f;
        float zPos = center.z;

        Mesh mesh = CreateDetailedSpoilerMesh(
            center: center,
            width: width,
            chord: chord,
            thickness: thickness,
            yPos: yPos,
            zPos: zPos,
            deckY: center.y - 0.03f,
            isGTWing: false,
            endplateHeight: 0.06f
        );

        mf.mesh = mesh;
        mr.material = GetOrCreateAeroMaterial(oemMaterial);
        mr.enabled = true;
        return sportObj;
    }

    private GameObject BuildGTWingMeshObject(Bounds b, Material oemMaterial)
    {
        // Style 3: Motorsport GT wing with 2 prominent 3D stanchions & endplates
        GameObject gtObj = new GameObject("Spoiler_GT_Wing");
        MeshFilter mf = gtObj.AddComponent<MeshFilter>();
        MeshRenderer mr = gtObj.AddComponent<MeshRenderer>();

        Vector3 center = b.center;
        Vector3 size = b.size;

        float width = size.x > 0.5f ? size.x * 1.20f : 1.36f;
        float chord = size.z > 0.1f ? size.z * 1.28f : 0.22f;
        float thickness = 0.048f;
        float yPos = center.y + 0.22f; // Elevated GT wing blade
        float zPos = center.z - 0.02f;

        Mesh mesh = CreateDetailedSpoilerMesh(
            center: center,
            width: width,
            chord: chord,
            thickness: thickness,
            yPos: yPos,
            zPos: zPos,
            deckY: center.y - 0.03f,
            isGTWing: true,
            endplateHeight: 0.20f
        );

        mf.mesh = mesh;
        mr.material = GetOrCreateAeroMaterial(oemMaterial);
        mr.enabled = true;
        return gtObj;
    }

    private Mesh CreateDetailedSpoilerMesh(Vector3 center, float width, float chord, float thickness, float yPos, float zPos, float deckY, bool isGTWing, float endplateHeight)
    {
        Mesh mesh = new Mesh();
        mesh.name = isGTWing ? "Spoiler_GT_Wing_Mesh" : "Spoiler_Sport_Mesh";

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        int segmentsX = 24;
        int profilePoints = 16;

        // 1. Smooth Aerofoil Main Wing Blade
        for (int i = 0; i <= segmentsX; i++)
        {
            float u = (float)i / segmentsX;
            float x = center.x + (u - 0.5f) * width;
            float archY = Mathf.Sin(u * Mathf.PI) * (isGTWing ? 0.018f : 0.024f);

            for (int j = 0; j < profilePoints; j++)
            {
                float angle = ((float)j / profilePoints) * Mathf.PI * 2f;
                float z = Mathf.Cos(angle) * (chord * 0.5f) + zPos;
                float y = Mathf.Sin(angle) * (thickness * 0.5f) + yPos + archY;

                Vector3 p = new Vector3(x, y, z);
                Vector3 norm = new Vector3(0, Mathf.Sin(angle), Mathf.Cos(angle)).normalized;

                verts.Add(p);
                normals.Add(norm);
                uvs.Add(new Vector2(u, (float)j / profilePoints));
            }
        }

        // Triangles for Main Wing Body
        for (int i = 0; i < segmentsX; i++)
        {
            for (int j = 0; j < profilePoints; j++)
            {
                int current = i * profilePoints + j;
                int next = i * profilePoints + (j + 1) % profilePoints;
                int nextRowCurrent = (i + 1) * profilePoints + j;
                int nextRowNext = (i + 1) * profilePoints + (j + 1) % profilePoints;

                tris.Add(current);
                tris.Add(nextRowCurrent);
                tris.Add(next);

                tris.Add(next);
                tris.Add(nextRowCurrent);
                tris.Add(nextRowNext);
            }
        }

        // 2. Vertical End Plates (Solid 3D Plates)
        float[] endX = new float[] { center.x - width * 0.5f, center.x + width * 0.5f };
        foreach (float ex in endX)
        {
            float epHalfH = endplateHeight * 0.5f;
            float epThick = isGTWing ? 0.018f : 0.014f;
            float minX = ex < center.x ? ex - epThick : ex;
            float maxX = ex < center.x ? ex : ex + epThick;

            AddSolid3DBox(
                verts, normals, uvs, tris,
                minX: minX, maxX: maxX,
                minY: yPos - epHalfH, maxY: yPos + epHalfH,
                minZ: zPos - chord * 0.52f, maxZ: zPos + chord * 0.52f
            );
        }

        // 3. BIG SOLID 3D MOUNTING FEET & STANCHIONS WITH WIDE SPACING
        // Positioned widely apart near outer decklid edges (X = +-0.45m for Sport, X = +-0.48m for GT Wing)
        float[] stanchionX = isGTWing ? new float[] { center.x - 0.48f, center.x + 0.48f } : new float[] { center.x - 0.45f, center.x + 0.45f };

        foreach (float sx in stanchionX)
        {
            float sWidth = isGTWing ? 0.060f : 0.120f; // Big 3D width: 12cm for Sport, 6cm for GT Wing
            float sDepth = isGTWing ? 0.180f : 0.140f; // Big 3D depth: 14cm for Sport, 18cm for GT Wing

            AddSolid3DBox(
                verts, normals, uvs, tris,
                minX: sx - sWidth * 0.5f, maxX: sx + sWidth * 0.5f,
                minY: deckY - 0.01f, maxY: yPos,
                minZ: zPos - sDepth * 0.5f, maxZ: zPos + sDepth * 0.5f
            );
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        return mesh;
    }

    private void AddSolid3DBox(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris, float minX, float maxX, float minY, float maxY, float minZ, float maxZ)
    {
        Vector3 v0 = new Vector3(minX, minY, minZ);
        Vector3 v1 = new Vector3(maxX, minY, minZ);
        Vector3 v2 = new Vector3(maxX, maxY, minZ);
        Vector3 v3 = new Vector3(minX, maxY, minZ);
        Vector3 v4 = new Vector3(minX, minY, maxZ);
        Vector3 v5 = new Vector3(maxX, minY, maxZ);
        Vector3 v6 = new Vector3(maxX, maxY, maxZ);
        Vector3 v7 = new Vector3(minX, maxY, maxZ);

        // Front face (-Z)
        AddQuad(verts, normals, uvs, tris, v0, v3, v2, v1, Vector3.back);
        // Back face (+Z)
        AddQuad(verts, normals, uvs, tris, v5, v6, v7, v4, Vector3.forward);
        // Left face (-X)
        AddQuad(verts, normals, uvs, tris, v4, v7, v3, v0, Vector3.left);
        // Right face (+X)
        AddQuad(verts, normals, uvs, tris, v1, v2, v6, v5, Vector3.right);
        // Bottom face (-Y)
        AddQuad(verts, normals, uvs, tris, v4, v0, v1, v5, Vector3.down);
        // Top face (+Y)
        AddQuad(verts, normals, uvs, tris, v3, v7, v6, v2, Vector3.up);
    }

    private void AddQuad(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 norm)
    {
        int baseIdx = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
        normals.Add(norm); normals.Add(norm); normals.Add(norm); normals.Add(norm);
        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));

        tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
        tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
    }
}





