using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarFrontBumperCustomizer : MonoBehaviour
{
    [Header("Dependencies")]
    public TapToPlace tapToPlace;

    [Header("UI Buttons")]
    public Button style1Button; // Style 1 - Original OEM Mesh67 Geometry
    public Button style2Button; // Style 2 - Sport Mesh67 Geometry
    public Button style3Button; // Style 3 - Racing Mesh67 Geometry (Splitter + Canard Spikes)

    [Header("Current Selection")]
    public int currentStyleIndex = 0; // 0 = Style 1 (Original), 1 = Style 2 (Sport), 2 = Style 3 (Racing)

    private GameObject trackedPlacedCar;

    // Direct Target Mesh67 on the dynamically placed AR car
    private GameObject mesh67Object;
    private MeshFilter mesh67Filter;
    private SkinnedMeshRenderer mesh67SkinnedRenderer;
    private MeshRenderer mesh67Renderer;

    // Cached Mesh Data for Style 1, Style 2, Style 3
    private Mesh originalMesh;
    private Mesh sportMesh;
    private Mesh racingMesh;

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
        if (style1Button == null) style1Button = FindButtonInScene("FrontBumperStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("FrontBumperStyle2Button");
        if (style3Button == null) style3Button = FindButtonInScene("FrontBumperStyle3Button");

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

        if (trackedPlacedCar != currentCar || mesh67Object == null)
        {
            trackedPlacedCar = currentCar;
            Debug.Log("FrontBumper:\nRuntime car found = " + currentCar.name);
            CleanupLegacyExtraGameObjects(currentCar);
            SetupMesh67Customization(currentCar);
        }

        return mesh67Object != null;
    }

    private void CleanupLegacyExtraGameObjects(GameObject carRoot)
    {
        string[] legacyNames = new string[] { "FrontBumpers", "FrontBumperVariants", "Sport_Bumper", "GT_Bumper", "Racing_Bumper", "FrontBumper_Original", "FrontBumper_Sport", "FrontBumper_Racing", "Street_Aero_Lip", "Track_Aero_Splitter" };
        Transform[] allTransforms = carRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allTransforms)
        {
            if (t == null) continue;
            foreach (string legName in legacyNames)
            {
                if (t.name.Equals(legName))
                {
                    Transform mesh67Child = t.Find("Mesh67");
                    if (mesh67Child == null) mesh67Child = t.Find("mesh67");
                    if (mesh67Child != null && t.parent != null)
                    {
                        mesh67Child.SetParent(t.parent, true);
                    }

                    UnityEngine.Object.Destroy(t.gameObject);
                    break;
                }
            }
        }
    }

    private string GetGameObjectPath(GameObject obj)
    {
        if (obj == null) return "null";
        string path = obj.name;
        Transform parent = obj.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }

    private void SetupMesh67Customization(GameObject carRoot)
    {
        mesh67Object = null;
        Transform[] allChildren = carRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allChildren)
        {
            if (t == null) continue;
            string lower = t.name.ToLower();
            if (lower.Equals("mesh67") || lower.Equals("mesh_67") || lower.Equals("mesh 67"))
            {
                mesh67Object = t.gameObject;
                break;
            }
        }

        if (mesh67Object == null)
        {
            Debug.LogWarning("FrontBumper: MESH_67 target GameObject not found in car hierarchy.");
            return;
        }

        Debug.Log("FrontBumper:\nMESH_67 found");
        Debug.Log("FrontBumper:\nMESH_67 Path = " + GetGameObjectPath(mesh67Object));

        mesh67Filter = mesh67Object.GetComponent<MeshFilter>();
        mesh67SkinnedRenderer = mesh67Object.GetComponent<SkinnedMeshRenderer>();
        mesh67Renderer = mesh67Object.GetComponent<MeshRenderer>();

        if (mesh67Filter != null && mesh67Filter.sharedMesh != null)
        {
            if (originalMesh == null) originalMesh = mesh67Filter.sharedMesh;
            Debug.Log("FrontBumper:\nMesh67 Component Type = MeshFilter");
        }
        else if (mesh67SkinnedRenderer != null && mesh67SkinnedRenderer.sharedMesh != null)
        {
            if (originalMesh == null) originalMesh = mesh67SkinnedRenderer.sharedMesh;
            Debug.Log("FrontBumper:\nMesh67 Component Type = SkinnedMeshRenderer");
        }

        if (originalMesh != null)
        {
            Debug.Log("FrontBumper:\nOriginal Mesh cached = " + originalMesh.name);
        }

        if (mesh67Renderer != null) mesh67Renderer.enabled = true;
        if (mesh67SkinnedRenderer != null) mesh67SkinnedRenderer.enabled = true;

        Bounds refBounds = (originalMesh != null) ? originalMesh.bounds : new Bounds(new Vector3(0f, 0.25f, 1.72f), new Vector3(1.74f, 0.44f, 0.38f));

        if (sportMesh == null)
        {
            sportMesh = BuildSportFrontBumperMesh(refBounds);
        }

        if (racingMesh == null)
        {
            racingMesh = BuildRacingFrontBumperMesh(refBounds);
        }

        ApplyMeshSwapInstant(currentStyleIndex);
    }

    public void SelectStyle1()
    {
        Debug.Log("FrontBumper:\nStyle 1 requested");
        ApplyMeshSwap(0);
        HighlightSelectedButton(style1Button);
        Debug.Log("Selected Front Bumper Style 1 (Original OEM / Mesh67)");
    }

    public void SelectStyle2()
    {
        Debug.Log("FrontBumper:\nStyle 2 requested");
        ApplyMeshSwap(1);
        HighlightSelectedButton(style2Button);
        Debug.Log("Selected Front Bumper Style 2 (Sport Mesh67)");
    }

    public void SelectStyle3()
    {
        Debug.Log("FrontBumper:\nStyle 3 requested");
        ApplyMeshSwap(2);
        HighlightSelectedButton(style3Button);
        Debug.Log("Selected Front Bumper Style 3 (Racing Mesh67)");
    }

    public void ApplyMeshSwap(int styleIndex)
    {
        LocateAndSetupBumperInPlacedCar();
        currentStyleIndex = styleIndex;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(AnimateMeshTransition(styleIndex));
    }

    private void ApplyMeshSwapInstant(int styleIndex)
    {
        currentStyleIndex = styleIndex;

        Mesh targetMesh = originalMesh;
        if (styleIndex == 1 && sportMesh != null) targetMesh = sportMesh;
        if (styleIndex == 2 && racingMesh != null) targetMesh = racingMesh;

        if (targetMesh == null) return;

        if (mesh67Filter != null)
        {
            mesh67Filter.sharedMesh = targetMesh;
            if (mesh67Renderer != null) mesh67Renderer.enabled = true;
        }
        else if (mesh67SkinnedRenderer != null)
        {
            mesh67SkinnedRenderer.sharedMesh = targetMesh;
            mesh67SkinnedRenderer.enabled = true;
        }

        if (styleIndex == 0)
        {
            Debug.Log("FrontBumper:\nStyle 1 mesh assigned = " + (targetMesh != null ? targetMesh.name : "null"));
        }
        else if (styleIndex == 1)
        {
            Debug.Log($"FrontBumper:\nStyle 2 mesh assigned = {targetMesh.name} (Vertex count: {targetMesh.vertexCount})");
        }
        else if (styleIndex == 2)
        {
            Debug.Log($"FrontBumper:\nStyle 3 mesh assigned = {targetMesh.name} (Vertex count: {targetMesh.vertexCount})");
        }
    }

    private IEnumerator AnimateMeshTransition(int targetStyle)
    {
        ApplyMeshSwapInstant(targetStyle);

        if (mesh67Object != null)
        {
            Vector3 startScale = mesh67Object.transform.localScale;
            float elapsed = 0f;
            float duration = 0.14f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = Mathf.SmoothStep(0f, 1f, t);

                mesh67Object.transform.localScale = Vector3.Lerp(startScale * 0.985f, startScale, t);
                yield return null;
            }

            mesh67Object.transform.localScale = startScale;
        }
    }

    public void ResetBumperToDefault()
    {
        SelectStyle1();
    }

    private void HighlightSelectedButton(Button selectedButton)
    {
        if (style1Button == null) style1Button = FindButtonInScene("FrontBumperStyle1Button");
        if (style2Button == null) style2Button = FindButtonInScene("FrontBumperStyle2Button");
        if (style3Button == null) style3Button = FindButtonInScene("FrontBumperStyle3Button");

        Button[] allButtons = new Button[] { style1Button, style2Button, style3Button };
        foreach (Button b in allButtons)
        {
            if (b == null) continue;
            Image img = b.GetComponent<Image>();
            Text txt = b.GetComponentInChildren<Text>();

            if (b == selectedButton)
            {
                b.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);
                if (img != null) img.color = new Color(0.28f, 0.45f, 0.95f, 0.95f);
                if (txt != null) txt.color = Color.white;
            }
            else
            {
                b.transform.localScale = Vector3.one;
                if (img != null) img.color = new Color(0.18f, 0.18f, 0.24f, 0.92f);
                if (txt != null) txt.color = new Color(0.85f, 0.85f, 0.85f, 1.0f);
            }
        }
    }

    // STYLE 2: 3D Physical Sport Front Bumper Mesh
    private Mesh BuildSportFrontBumperMesh(Bounds refBounds)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Sport_FrontBumper_Mesh";

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        Vector3 center = refBounds.center;
        Vector3 size = refBounds.size;

        float width = size.x > 1.0f ? size.x * 1.05f : 1.82f;
        float height = size.y > 0.2f ? size.y * 1.08f : 0.46f;
        float depth = size.z > 0.2f ? size.z * 1.14f : 0.42f;
        float centerZ = center.z;
        float centerY = center.y;

        int segments = 24;
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = (u - 0.5f) * Mathf.PI * 0.70f;
            float x = center.x + Mathf.Sin(angle) * (width * 0.5f);
            float z = centerZ + Mathf.Cos(angle) * (depth * 0.5f);

            Vector3 pTop = new Vector3(x, centerY + height * 0.5f, z);
            Vector3 pMid = new Vector3(x, centerY, z + 0.04f);
            Vector3 pLip = new Vector3(x, centerY - height * 0.5f, z + 0.08f);

            verts.Add(pTop); verts.Add(pMid); verts.Add(pLip);
            Vector3 norm = new Vector3(x - center.x, 0.1f, z - centerZ).normalized;
            normals.Add(norm); normals.Add(norm); normals.Add(norm);
            uvs.Add(new Vector2(u, 1.0f)); uvs.Add(new Vector2(u, 0.5f)); uvs.Add(new Vector2(u, 0.0f));
        }

        for (int i = 0; i < segments; i++)
        {
            int r0 = i * 3;
            int r1 = (i + 1) * 3;

            tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
            tris.Add(r1); tris.Add(r1 + 1); tris.Add(r0 + 1);

            tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r0 + 2);
            tris.Add(r1 + 1); tris.Add(r1 + 2); tris.Add(r0 + 2);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 1;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        return mesh;
    }

    // STYLE 3: 3D Physical Racing Front Bumper Mesh
    private Mesh BuildRacingFrontBumperMesh(Bounds refBounds)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Racing_FrontBumper_Mesh";

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        Vector3 center = refBounds.center;
        Vector3 size = refBounds.size;

        float width = size.x > 1.0f ? size.x * 1.10f : 1.90f;
        float height = size.y > 0.2f ? size.y * 1.16f : 0.50f;
        float depth = size.z > 0.2f ? size.z * 1.22f : 0.46f;
        float centerZ = center.z;
        float centerY = center.y;

        int segments = 24;
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = (u - 0.5f) * Mathf.PI * 0.72f;
            float x = center.x + Mathf.Sin(angle) * (width * 0.5f);
            float z = centerZ + Mathf.Cos(angle) * (depth * 0.5f);

            Vector3 pTop = new Vector3(x, centerY + height * 0.5f, z);
            Vector3 pUpperIntake = new Vector3(x, centerY + height * 0.25f, z - 0.03f);
            Vector3 pMidBlade = new Vector3(x, centerY, z + 0.06f);
            Vector3 pLowerIntake = new Vector3(x, centerY - height * 0.25f, z - 0.02f);
            Vector3 pDeepGTLip = new Vector3(x, centerY - height * 0.5f, z + 0.14f);

            verts.Add(pTop); verts.Add(pUpperIntake); verts.Add(pMidBlade); verts.Add(pLowerIntake); verts.Add(pDeepGTLip);
            Vector3 norm = new Vector3(x - center.x, 0.08f, z - centerZ).normalized;
            normals.Add(norm); normals.Add(norm); normals.Add(norm); normals.Add(norm); normals.Add(norm);
            uvs.Add(new Vector2(u, 1.0f)); uvs.Add(new Vector2(u, 0.75f)); uvs.Add(new Vector2(u, 0.5f)); uvs.Add(new Vector2(u, 0.25f)); uvs.Add(new Vector2(u, 0.0f));
        }

        for (int i = 0; i < segments; i++)
        {
            int r0 = i * 5;
            int r1 = (i + 1) * 5;

            tris.Add(r0); tris.Add(r1); tris.Add(r0 + 1);
            tris.Add(r1); tris.Add(r1 + 1); tris.Add(r0 + 1);

            tris.Add(r0 + 1); tris.Add(r1 + 1); tris.Add(r0 + 2);
            tris.Add(r1 + 1); tris.Add(r1 + 2); tris.Add(r0 + 2);

            tris.Add(r0 + 2); tris.Add(r1 + 2); tris.Add(r0 + 3);
            tris.Add(r1 + 2); tris.Add(r1 + 3); tris.Add(r0 + 3);

            tris.Add(r0 + 3); tris.Add(r1 + 3); tris.Add(r0 + 4);
            tris.Add(r1 + 3); tris.Add(r1 + 4); tris.Add(r0 + 4);
        }

        float[] canardX = new float[] { center.x - width * 0.44f, center.x + width * 0.44f };
        foreach (float cx in canardX)
        {
            AddSolid3DBox(verts, normals, uvs, tris, cx - 0.06f, cx + 0.06f, centerY - 0.05f, centerY + 0.08f, centerZ + 0.02f, centerZ + 0.16f);
            AddSolid3DBox(verts, normals, uvs, tris, cx - 0.05f, cx + 0.05f, centerY + 0.06f, centerY + 0.18f, centerZ + 0.04f, centerZ + 0.14f);
        }

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 1;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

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
