using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarRearBumperCustomizer : MonoBehaviour
{
    [Header("Dependencies")]
    public TapToPlace tapToPlace;

    [Header("UI Buttons")]
    public Button style1Button; // Style 1 - Original
    public Button style2Button; // Style 2 - Performance

    [Header("Current Selection")]
    public int currentStyleIndex = 0; // 0 = Style 1 (Original), 1 = Style 2 (Performance)

    private GameObject trackedPlacedCar;

    // Hierarchy objects under <CarRoot>/BodyParts/RearBumper/
    private GameObject rearBumperContainer;
    private GameObject rearBumperOriginalObj;
    private GameObject rearBumperPerformanceObj;

    private Material sharedAeroMaterial;
    private Coroutine transitionCoroutine;

    void Start()
    {
        InitializeBumperSystem();
    }

    void OnEnable()
    {
        LocateAndSetupBumperInPlacedCar();
    }

    void Update()
    {
        if (tapToPlace != null)
        {
            GameObject currentCar = tapToPlace.GetPlacedCar();
            if (currentCar != null && currentCar != trackedPlacedCar)
            {
                LocateAndSetupBumperInPlacedCar();
            }
        }
    }

    public void InitializeBumperSystem()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        BindUIButtons();
        LocateAndSetupBumperInPlacedCar();
    }

    private void BindUIButtons()
    {
        if (style1Button == null) style1Button = FindButtonInScene("RearBumperStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("RearBumperStyle2Button");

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

    public bool LocateAndSetupBumperInPlacedCar()
    {
        if (tapToPlace == null) tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        GameObject currentCar = tapToPlace != null ? tapToPlace.GetPlacedCar() : null;

        if (currentCar == null)
        {
            CarColorChanger colorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
            if (colorChanger != null) currentCar = colorChanger.gameObject;
        }

        if (currentCar == null) return false;

        if (trackedPlacedCar != currentCar || rearBumperContainer == null || rearBumperOriginalObj == null)
        {
            trackedPlacedCar = currentCar;
            SetupRearBumperHierarchy(currentCar);
        }

        return rearBumperContainer != null;
    }

    private void SetupRearBumperHierarchy(GameObject carRoot)
    {
        // Find or create <CarRoot>/BodyParts/RearBumper/ hierarchy
        Transform bodyPartsTr = carRoot.transform.Find("BodyParts");
        if (bodyPartsTr == null)
        {
            GameObject bpObj = new GameObject("BodyParts");
            bpObj.transform.SetParent(carRoot.transform, false);
            bodyPartsTr = bpObj.transform;
        }

        Transform rbTr = bodyPartsTr.Find("RearBumper");
        if (rbTr == null)
        {
            GameObject rbObj = new GameObject("RearBumper");
            rbObj.transform.SetParent(bodyPartsTr, false);
            rbTr = rbObj.transform;
        }
        rearBumperContainer = rbTr.gameObject;

        // 1. Locate OEM Rear Bumper / Diffuser submeshes (Group141 submeshes)
        List<GameObject> oemRearMeshes = new List<GameObject>();
        Transform[] allChildren = carRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allChildren)
        {
            if (t == null || t.IsChildOf(rbTr)) continue;
            string lower = t.name.ToLower();
            if (lower.Equals("mesh126") || lower.Equals("mesh127") || lower.Equals("mesh130") ||
                lower.Equals("mesh134") || lower.Equals("mesh136") || lower.Equals("mesh139") ||
                lower.Equals("mesh141") || lower.Equals("mesh143") || lower.Equals("mesh145") ||
                lower.Equals("mesh146") || lower.Equals("mesh148") || lower.Equals("mesh150") || lower.Equals("mesh152"))
            {
                oemRearMeshes.Add(t.gameObject);
            }
        }

        // 1. RearBumper_Original (Style 1)
        Transform origTr = rbTr.Find("RearBumper_Original");
        if (origTr == null)
        {
            GameObject origParent = new GameObject("RearBumper_Original");
            origParent.transform.SetParent(rbTr, false);
            origTr = origParent.transform;
        }
        rearBumperOriginalObj = origTr.gameObject;

        foreach (GameObject oemMesh in oemRearMeshes)
        {
            if (oemMesh != null && oemMesh.transform.parent != origTr)
            {
                oemMesh.transform.SetParent(origTr, true);
            }
        }

        // Calculate reference bounds for OEM rear bumper
        Bounds bounds = new Bounds(Vector3.forward * -1.6f, new Vector3(1.7f, 0.5f, 0.6f));
        Material oemMat = null;
        if (oemRearMeshes.Count > 0 && oemRearMeshes[0] != null)
        {
            MeshRenderer mr = oemRearMeshes[0].GetComponent<MeshRenderer>();
            if (mr != null) oemMat = mr.sharedMaterial;
        }

        // 2. RearBumper_Performance (Style 2 — Premium Performance Rear Bumper & Diffuser)
        Transform perfTr = rbTr.Find("RearBumper_Performance");
        if (perfTr == null)
        {
            GameObject perfObj = BuildPerformanceRearBumperMeshObject(bounds, oemMat);
            perfObj.name = "RearBumper_Performance";
            perfObj.transform.SetParent(rbTr, false);
            perfTr = perfObj.transform;
        }
        rearBumperPerformanceObj = perfTr.gameObject;

        // Logging
        Debug.Log("CarRearBumperCustomizer: Found 2 rear bumper styles");
        Debug.Log($"RearBumper_Original (Style 1) -> {(currentStyleIndex == 0 ? "Active" : "Inactive")}");
        Debug.Log($"RearBumper_Performance (Style 2) -> {(currentStyleIndex == 1 ? "Active" : "Inactive")}");

        // Apply initial selection
        ApplyBumperSelectionInstant(currentStyleIndex);
    }

    public void SelectStyle1()
    {
        ApplyBumperStyle(0);
        HighlightSelectedButton(style1Button);
        Debug.Log("Selected Rear Bumper Style 1 (Original)");
        Debug.Log("Rear bumper switched successfully");
    }

    public void SelectStyle2()
    {
        ApplyBumperStyle(1);
        HighlightSelectedButton(style2Button);
        Debug.Log("Selected Rear Bumper Style 2 (Performance)");
        Debug.Log("Rear bumper switched successfully");
    }

    public void ApplyBumperStyle(int styleIndex)
    {
        LocateAndSetupBumperInPlacedCar();
        currentStyleIndex = styleIndex;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(AnimateBumperTransition(styleIndex));
    }

    private void ApplyBumperSelectionInstant(int styleIndex)
    {
        currentStyleIndex = styleIndex;

        if (rearBumperOriginalObj != null) rearBumperOriginalObj.SetActive(styleIndex == 0);
        if (rearBumperPerformanceObj != null) rearBumperPerformanceObj.SetActive(styleIndex == 1);
    }

    private IEnumerator AnimateBumperTransition(int targetStyle)
    {
        GameObject targetObj = targetStyle == 0 ? rearBumperOriginalObj : rearBumperPerformanceObj;
        GameObject inactObj = targetStyle == 0 ? rearBumperPerformanceObj : rearBumperOriginalObj;

        if (targetObj != null)
        {
            targetObj.SetActive(true);
            targetObj.transform.localScale = Vector3.one * 0.98f;
        }
        if (inactObj != null) inactObj.SetActive(false);

        float elapsed = 0f;
        float duration = 0.16f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            if (targetObj != null)
            {
                targetObj.transform.localScale = Vector3.Lerp(Vector3.one * 0.98f, Vector3.one, t);
            }

            yield return null;
        }

        if (targetObj != null) targetObj.transform.localScale = Vector3.one;
    }

    public void ResetBumperToDefault()
    {
        SelectStyle1();
    }

    private void HighlightSelectedButton(Button selectedButton)
    {
        if (style1Button == null) style1Button = FindButtonInScene("RearBumperStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("RearBumperStyle2Button");

        Button[] allButtons = new Button[] { style1Button, style2Button };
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

    private Material GetOrCreateAeroMaterial(Material oemMaterial)
    {
        if (sharedAeroMaterial != null) return sharedAeroMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null && oemMaterial != null) shader = oemMaterial.shader;
        if (shader == null) shader = Shader.Find("Standard");

        sharedAeroMaterial = new Material(shader);
        sharedAeroMaterial.name = "URP_PerformanceRearBumper_Mat";
        sharedAeroMaterial.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f, 1.0f));
        if (sharedAeroMaterial.HasProperty("_Color")) sharedAeroMaterial.SetColor("_Color", new Color(0.12f, 0.12f, 0.14f, 1.0f));
        if (sharedAeroMaterial.HasProperty("_Metallic")) sharedAeroMaterial.SetFloat("_Metallic", 0.88f);
        if (sharedAeroMaterial.HasProperty("_Smoothness")) sharedAeroMaterial.SetFloat("_Smoothness", 0.92f);

        return sharedAeroMaterial;
    }

    private GameObject BuildPerformanceRearBumperMeshObject(Bounds b, Material oemMaterial)
    {
        GameObject perfObj = new GameObject("RearBumper_Performance");
        MeshFilter mf = perfObj.AddComponent<MeshFilter>();
        MeshRenderer mr = perfObj.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = "Performance_RearBumper_Mesh";

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        // Build curved rear lower fascia & diffuser fins at rear of car (Z ≈ -1.74m)
        float width = 1.76f;
        float height = 0.42f;
        float depth = 0.28f;
        float centerZ = -1.74f;
        float centerY = 0.22f;

        int segments = 24;
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = (u - 0.5f) * Mathf.PI * 0.70f;
            float x = Mathf.Sin(angle) * (width * 0.5f);
            float z = centerZ - Mathf.Cos(angle) * depth;

            Vector3 pTop = new Vector3(x, centerY + height * 0.5f, z);
            Vector3 pMid = new Vector3(x, centerY, z - 0.04f);
            Vector3 pDiff = new Vector3(x, centerY - height * 0.5f, z - 0.08f);

            verts.Add(pTop); verts.Add(pMid); verts.Add(pDiff);
            Vector3 norm = new Vector3(x, 0.1f, z - centerZ).normalized;
            normals.Add(norm); normals.Add(norm); normals.Add(norm);
            uvs.Add(new Vector2(u, 1.0f)); uvs.Add(new Vector2(u, 0.5f)); uvs.Add(new Vector2(u, 0.0f));
        }

        for (int i = 0; i < segments; i++)
        {
            int r0 = i * 3;
            int r1 = (i + 1) * 3;

            // Top quad
            tris.Add(r0); tris.Add(r0 + 1); tris.Add(r1);
            tris.Add(r1); tris.Add(r0 + 1); tris.Add(r1 + 1);

            // Lower diffuser quad
            tris.Add(r0 + 1); tris.Add(r0 + 2); tris.Add(r1 + 1);
            tris.Add(r1 + 1); tris.Add(r0 + 2); tris.Add(r1 + 2);
        }

        // Add 4 vertical 3D diffuser fins
        float[] finX = new float[] { -0.45f, -0.15f, 0.15f, 0.45f };
        foreach (float fx in finX)
        {
            float fZ = centerZ - 0.28f;
            AddSolid3DBox(verts, normals, uvs, tris, fx - 0.015f, fx + 0.015f, centerY - 0.20f, centerY, fZ - 0.08f, fZ + 0.08f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        mf.mesh = mesh;
        mr.material = GetOrCreateAeroMaterial(oemMaterial);
        mr.enabled = true;
        return perfObj;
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

        AddQuad(verts, normals, uvs, tris, v0, v3, v2, v1, Vector3.back);
        AddQuad(verts, normals, uvs, tris, v5, v6, v7, v4, Vector3.forward);
        AddQuad(verts, normals, uvs, tris, v4, v7, v3, v0, Vector3.left);
        AddQuad(verts, normals, uvs, tris, v1, v2, v6, v5, Vector3.right);
        AddQuad(verts, normals, uvs, tris, v4, v0, v1, v5, Vector3.down);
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
