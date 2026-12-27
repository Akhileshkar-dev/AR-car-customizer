using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum InteriorStyle
{
    None,
    Leather,
    Alcantara,
    CarbonFiber,
    BrushedMetal,
    GlossBlack
}

public class CarInteriorMaterialStyleController : MonoBehaviour
{
    [Header("Car Reference")]
    public TapToPlace tapToPlace;
    public CarInteriorMaterialController materialController;
    public CarInteriorColorChanger colorChanger;
    private GameObject trackedCar;

    [Header("Textures")]
    public Texture2D leatherNormalMap;
    public Texture2D alcantaraTexture;
    public Texture2D alcantaraNormalMap;
    public Texture2D carbonTexture;
    public Texture2D carbonNormalMap;
    public Texture2D brushedMetalTexture;
    public Texture2D brushedMetalNormalMap;

    // Track active style per category
    private readonly Dictionary<InteriorMaterialCategory, InteriorStyle> categoryStyles =
        new Dictionary<InteriorMaterialCategory, InteriorStyle>();

    // Captured factory default interior states for complete master reset
    private class InteriorDefaultState
    {
        public Texture baseMap;
        public Texture bumpMap;
        public float bumpScale = 1f;
        public Color baseColor = Color.white;
        public float metallic = 0f;
        public float smoothness = 0.5f;
        public Vector2 tiling = Vector2.one;
        public Vector2 offset = Vector2.zero;
        public bool hasNormalKeyword = false;
        public float specularHighlights = 1f;
        public float environmentReflections = 1f;
    }

    private readonly Dictionary<string, InteriorDefaultState> factoryInteriorStates =
        new Dictionary<string, InteriorDefaultState>();
    private bool hasCapturedFactoryDefaults = false;

    // UI Buttons and visuals
    private readonly Dictionary<InteriorStyle, Button> styleButtons =
        new Dictionary<InteriorStyle, Button>();
    private readonly Dictionary<InteriorStyle, Image> styleButtonImages =
        new Dictionary<InteriorStyle, Image>();
    private readonly Dictionary<InteriorStyle, TMP_Text> styleButtonTexts =
        new Dictionary<InteriorStyle, TMP_Text>();

    // Protected mesh (chrome mirror glass)
    public const string ProtectedMeshName = "Mesh78";
    public static readonly HashSet<string> VerifiedInteriorMeshes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Mesh34", "Mesh35", "Mesh36", "Mesh37", "Mesh38", "Mesh39", "Mesh40"
    };

    public static bool IsCategoryTarget(InteriorMaterialCategory category, string meshName)
    {
        if (string.IsNullOrEmpty(meshName)) return false;
        if (meshName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase)) return false;

        switch (category)
        {
            case InteriorMaterialCategory.Seats:
                return meshName.Equals("Mesh39", StringComparison.OrdinalIgnoreCase);
            case InteriorMaterialCategory.Dashboard:
                return meshName.Equals("Mesh36", StringComparison.OrdinalIgnoreCase);
            case InteriorMaterialCategory.DoorPanels:
                return meshName.Equals("Mesh40", StringComparison.OrdinalIgnoreCase);
            case InteriorMaterialCategory.Steering:
                return meshName.Equals("Mesh35", StringComparison.OrdinalIgnoreCase);
            case InteriorMaterialCategory.Accents:
                return meshName.Equals("Mesh38", StringComparison.OrdinalIgnoreCase) ||
                       meshName.Equals("Mesh34", StringComparison.OrdinalIgnoreCase) ||
                       meshName.Equals("Mesh37", StringComparison.OrdinalIgnoreCase);
            default:
                return false;
        }
    }

    // UI Palette matching InteriorPanel design system
    private static readonly Color ActiveButtonBg = new Color(0.12f, 0.47f, 0.95f, 0.95f);      // Electric Blue accent
    private static readonly Color InactiveButtonBg = new Color(0.14f, 0.15f, 0.20f, 0.88f);    // Sleek Dark Graphite
    private static readonly Color ActiveButtonText = Color.white;
    private static readonly Color InactiveButtonText = new Color(0.80f, 0.82f, 0.88f, 1f);

    public static CarInteriorMaterialStyleController GetOrCreateActiveInstance()
    {
        // 1. Look for existing active instance
        CarInteriorMaterialStyleController[] all = UnityEngine.Object.FindObjectsByType<CarInteriorMaterialStyleController>(FindObjectsInactive.Include);
        foreach (var c in all)
        {
            if (c != null && c.gameObject.activeInHierarchy)
            {
                return c;
            }
        }

        // 2. Attach to the Main Camera
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = GameObject.FindWithTag("MainCamera");
            if (camObj != null) cam = camObj.GetComponent<Camera>();
        }
        if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

        if (cam != null && cam.gameObject.activeInHierarchy)
        {
            CarInteriorMaterialStyleController ctrl = cam.GetComponent<CarInteriorMaterialStyleController>();
            if (ctrl == null)
            {
                ctrl = cam.gameObject.AddComponent<CarInteriorMaterialStyleController>();
            }
            return ctrl;
        }

        // 3. Fallback: dedicated runner object
        GameObject runner = new GameObject("CarInteriorMaterialStyleRunner");
        runner.SetActive(true);
        return runner.AddComponent<CarInteriorMaterialStyleController>();
    }

    void Awake()
    {
        InitializeSystem();
    }

    void Start()
    {
        InitializeSystem();
    }

    void OnEnable()
    {
        InitializeSystem();
    }

    void Update()
    {
        // Check if car was re-placed in AR
        if (tapToPlace != null)
        {
            GameObject currentCar = tapToPlace.GetPlacedCar();
            if (currentCar != null && currentCar != trackedCar)
            {
                trackedCar = currentCar;
                if (currentCar.TryGetComponent<ElantraInterior>(out _)) return;
                CaptureDefaultInteriorStates(currentCar);
                if (categoryStyles.Count > 0)
                {
                    ReapplyAllCategoryStyles();
                }
            }
        }
    }

    public void InitializeSystem()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        if (materialController == null)
        {
            materialController = CarInteriorMaterialController.GetOrCreateActiveInstance();
        }

        if (colorChanger == null)
        {
            colorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
        }

        // Listen for category changes to update Style UI button highlights
        if (materialController != null)
        {
            materialController.OnCategorySelected -= HandleCategorySelected;
            materialController.OnCategorySelected += HandleCategorySelected;
        }

        LoadResourcesIfMissing();
        CaptureDefaultInteriorStates(GetTargetCar());
        AutoFindAndSetupStyleUI();
    }

    private void HandleCategorySelected(InteriorMaterialCategory newCategory)
    {
        UpdateStyleButtonsUI();
    }

    public void LoadResourcesIfMissing()
    {
        // 1. Carbon Fiber (Authentic 2K textures) - KEEP UNCHANGED
        if (carbonTexture == null)
            carbonTexture = Resources.Load<Texture2D>("CarTextures/Fabric004_2K-PNG_Color");
        if (carbonNormalMap == null)
            carbonNormalMap = Resources.Load<Texture2D>("CarTextures/Fabric004_2K_Normal");

        // 2. Brushed Metal (Machined satin aluminium textures)
        if (brushedMetalTexture == null)
            brushedMetalTexture = Resources.Load<Texture2D>("CarTextures/brushed_metal_diffuse");
        if (brushedMetalTexture == null)
            brushedMetalTexture = Resources.Load<Texture2D>("CarTextures/Metal051A_2K-PNG_Color");

        if (brushedMetalNormalMap == null)
            brushedMetalNormalMap = Resources.Load<Texture2D>("CarTextures/brushed_metal_normal");
        if (brushedMetalNormalMap == null)
            brushedMetalNormalMap = Resources.Load<Texture2D>("CarTextures/Metal051A_2K_Normal");

        // 3. Leather Normal Map (Fine Nappa Pebble Grain) - KEEP UNCHANGED
        if (leatherNormalMap == null)
            leatherNormalMap = Resources.Load<Texture2D>("CarTextures/leather_normal");
        if (leatherNormalMap == null)
            leatherNormalMap = GenerateProceduralLeatherNormal(256, 256);

        // 4. Alcantara (Microfiber suede textures)
        if (alcantaraTexture == null)
            alcantaraTexture = Resources.Load<Texture2D>("CarTextures/alcantara_diffuse");

        if (alcantaraNormalMap == null)
            alcantaraNormalMap = Resources.Load<Texture2D>("CarTextures/alcantara_normal");
        if (alcantaraNormalMap == null)
            alcantaraNormalMap = GenerateProceduralAlcantaraNormal(256, 256);

        Debug.Log($"[Style Textures Status] Leather: {(leatherNormalMap != null ? "Loaded" : "Missing")}, " +
                  $"Alcantara: [Diffuse: {(alcantaraTexture != null ? "Loaded" : "Missing")}, Normal: {(alcantaraNormalMap != null ? "Loaded" : "Missing")}], " +
                  $"CarbonFiber: [Color: {(carbonTexture != null ? "Loaded" : "Missing")}, Normal: {(carbonNormalMap != null ? "Loaded" : "Missing")}], " +
                  $"BrushedMetal: [Color: {(brushedMetalTexture != null ? "Loaded" : "Missing")}, Normal: {(brushedMetalNormalMap != null ? "Loaded" : "Missing")}]");
    }

    #region Procedural Fallbacks for Guaranteed Runtime Stability

    private Texture2D GenerateProceduralLeatherNormal(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        tex.name = "Procedural_Leather_Normal";
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        int numCells = 24;
        float cellSize = (float)w / numCells;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int cx = Mathf.FloorToInt(x / cellSize);
                int cy = Mathf.FloorToInt(y / cellSize);
                float minDist = 999f;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int ncx = (cx + dx + numCells) % numCells;
                        int ncy = (cy + dy + numCells) % numCells;
                        float rx = (ncx + 0.5f) * cellSize;
                        float ry = (ncy + 0.5f) * cellSize;

                        float ddx = Mathf.Abs(x - rx);
                        if (ddx > w * 0.5f) ddx = w - ddx;
                        float ddy = Mathf.Abs(y - ry);
                        if (ddy > h * 0.5f) ddy = h - ddy;
                        float dist = Mathf.Sqrt(ddx * ddx + ddy * ddy);

                        if (dist < minDist) minDist = dist;
                    }
                }

                float dome = Mathf.Clamp01(1f - (minDist / (cellSize * 0.5f)));
                float nx = -Mathf.Sin(dome * Mathf.PI) * 0.35f;
                float ny = -Mathf.Cos(dome * Mathf.PI) * 0.35f;
                float nz = Mathf.Sqrt(Mathf.Max(0.01f, 1f - nx * nx - ny * ny));

                tex.SetPixel(x, y, new Color(nx * 0.5f + 0.5f, ny * 0.5f + 0.5f, nz * 0.5f + 0.5f, 1f));
            }
        }
        tex.Apply();
        return tex;
    }

    private Texture2D GenerateProceduralAlcantaraNormal(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        tex.name = "Procedural_Alcantara_Normal";
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.15f, y * 0.15f) * 0.6f +
                          Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.4f;

                float nx = (n - 0.5f) * 0.25f;
                float ny = (Mathf.PerlinNoise(x * 0.2f + 43f, y * 0.2f + 71f) - 0.5f) * 0.25f;
                float nz = Mathf.Sqrt(Mathf.Max(0.01f, 1f - nx * nx - ny * ny));

                tex.SetPixel(x, y, new Color(nx * 0.5f + 0.5f, ny * 0.5f + 0.5f, nz * 0.5f + 0.5f, 1f));
            }
        }
        tex.Apply();
        return tex;
    }

    #endregion

    private GameObject GetTargetCar()
    {
        if (tapToPlace == null) tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != null) return placedCar;
        }

        // Never bind the selected Elantra to the scene Audi before placement.
        if (ElantraInterior.IsSelected) return null;
        GameObject sceneCar = GameObject.Find("AR_R8_Customizer");
        if (sceneCar != null) return sceneCar;

        CarColorChanger cc = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        if (cc != null) return cc.gameObject;

        return null;
    }

    public List<Renderer> GetRenderersForCategory(InteriorMaterialCategory category)
    {
        var placed = GetTargetCar();
        if (placed && placed.TryGetComponent<ElantraInterior>(out var cabin))
            return cabin.Targets(category);
        if (!placed && ElantraInterior.IsSelected) return new List<Renderer>();

        if (category == InteriorMaterialCategory.None) return new List<Renderer>();

        if (materialController == null)
            materialController = CarInteriorMaterialController.GetOrCreateActiveInstance();

        List<Renderer> list = null;
        if (materialController != null)
        {
            list = materialController.GetRenderersForCategory(category);
        }

        if (list == null || list.Count == 0)
        {
            if (colorChanger == null) colorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
            if (colorChanger != null) list = colorChanger.GetRenderersForCategory(category);
        }

        if (list == null || list.Count == 0)
        {
            list = DiscoverRenderersDirect(category);
        }

        List<Renderer> result = new List<Renderer>();
        if (list != null)
        {
            foreach (var r in list)
            {
                if (r != null)
                {
                    string rName = r.gameObject.name;
                    if (!rName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase) &&
                        VerifiedInteriorMeshes.Contains(rName) &&
                        IsCategoryTarget(category, rName))
                    {
                        if (!result.Contains(r))
                        {
                            result.Add(r);
                        }
                    }
                }
            }
        }
        return result;
    }

    private List<Renderer> DiscoverRenderersDirect(InteriorMaterialCategory category)
    {
        List<Renderer> list = new List<Renderer>();
        GameObject car = GetTargetCar();
        if (car == null) return list;

        string[] candidateNames;
        switch (category)
        {
            case InteriorMaterialCategory.Seats:
                candidateNames = new string[] { "Mesh39" };
                break;
            case InteriorMaterialCategory.Dashboard:
                candidateNames = new string[] { "Mesh36" };
                break;
            case InteriorMaterialCategory.DoorPanels:
                candidateNames = new string[] { "Mesh40" };
                break;
            case InteriorMaterialCategory.Steering:
                candidateNames = new string[] { "Mesh35" };
                break;
            case InteriorMaterialCategory.Accents:
                candidateNames = new string[] { "Mesh38", "Mesh34", "Mesh37" };
                break;
            default:
                candidateNames = new string[] { "Mesh39" };
                break;
        }

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string rName = r.gameObject.name;
            if (rName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase)) continue;

            for (int i = 0; i < candidateNames.Length; i++)
            {
                if (string.Equals(rName, candidateNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(r);
                    break;
                }
            }
        }
        return list;
    }

    public InteriorMaterialCategory GetCurrentCategory()
    {
        if (materialController == null)
            materialController = CarInteriorMaterialController.GetOrCreateActiveInstance();

        if (materialController != null && materialController.CurrentCategory != InteriorMaterialCategory.None)
        {
            return materialController.CurrentCategory;
        }

        return InteriorMaterialCategory.Seats;
    }

    public InteriorStyle GetActiveStyleForCategory(InteriorMaterialCategory category)
    {
        var car = GetTargetCar();
        if (car && car.TryGetComponent<ElantraInterior>(out var cabin))
            return cabin.Style(category);
        if (categoryStyles.TryGetValue(category, out InteriorStyle style))
        {
            return style;
        }
        return InteriorStyle.None;
    }

    #region Style Selection Methods

    public void SelectLeather()
    {
        Debug.Log("[Style Clicked] -> LEATHER button clicked.");
        ApplyStyleToCategory(GetCurrentCategory(), InteriorStyle.Leather);
    }

    public void SelectAlcantara()
    {
        Debug.Log("[Style Clicked] -> ALCANTARA button clicked.");
        ApplyStyleToCategory(GetCurrentCategory(), InteriorStyle.Alcantara);
    }

    public void SelectCarbonFiber()
    {
        Debug.Log("[Style Clicked] -> CARBON FIBER button clicked.");
        ApplyStyleToCategory(GetCurrentCategory(), InteriorStyle.CarbonFiber);
    }

    public void SelectBrushedMetal()
    {
        Debug.Log("[Style Clicked] -> BRUSHED METAL button clicked.");
        ApplyStyleToCategory(GetCurrentCategory(), InteriorStyle.BrushedMetal);
    }

    public void SelectGlossBlack()
    {
        Debug.Log("[Style Clicked] -> GLOSS BLACK button clicked.");
        ApplyStyleToCategory(GetCurrentCategory(), InteriorStyle.GlossBlack);
    }

    /// <summary>
    /// Applies the specified material style to the given category's renderer(s).
    /// Preserves the currently selected color tint for that category.
    /// Uses runtime material instances (r.materials). Strictly protects Mesh78.
    /// </summary>
    public void ApplyStyleToCategory(InteriorMaterialCategory category, InteriorStyle style)
    {
        if (category == InteriorMaterialCategory.None || style == InteriorStyle.None) return;

        var placed = GetTargetCar();
        if (placed && placed.TryGetComponent<ElantraInterior>(out var cabin))
        {
            cabin.Apply(category, style);
            UpdateStyleButtonsUI();
            return;
        }

        Debug.Log($"[Style Chain] Style button clicked: [{style}] | Selected Category: [{category}]");

        LoadResourcesIfMissing();

        List<Renderer> targets = GetRenderersForCategory(category);
        if (targets == null || targets.Count == 0)
        {
            Debug.LogWarning($"[Style Chain] Category [{category}] has no target renderers available.");
            return;
        }

        List<string> targetNames = new List<string>();
        foreach (var t in targets) if (t != null) targetNames.Add(t.gameObject.name);
        Debug.Log($"[Style Chain] Target renderers for [{category}]: {targets.Count} found ({string.Join(", ", targetNames)})");

        // Determine current category color: check applied custom color first, then material instance
        Color currentColor = Color.white;
        bool hasSpecificColor = false;
        if (colorChanger == null) colorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
        if (colorChanger != null && colorChanger.TryGetAppliedColor(category, out Color customCol))
        {
            currentColor = customCol;
            hasSpecificColor = true;
        }
        else if (targets.Count > 0 && targets[0] != null)
        {
            Material[] sampleMats = targets[0].materials;
            if (sampleMats != null && sampleMats.Length > 0 && sampleMats[0] != null)
            {
                if (sampleMats[0].HasProperty("_BaseColor"))
                {
                    currentColor = sampleMats[0].GetColor("_BaseColor");
                }
                else if (sampleMats[0].HasProperty("_Color"))
                {
                    currentColor = sampleMats[0].GetColor("_Color");
                }
            }
        }

        // Texture/material loaded log
        string albedoInfo = "none";
        string normalInfo = "none";
        switch (style)
        {
            case InteriorStyle.Leather:
                normalInfo = leatherNormalMap != null ? leatherNormalMap.name : "null";
                break;
            case InteriorStyle.Alcantara:
                albedoInfo = alcantaraTexture != null ? alcantaraTexture.name : "none";
                normalInfo = alcantaraNormalMap != null ? alcantaraNormalMap.name : "null";
                break;
            case InteriorStyle.CarbonFiber:
                albedoInfo = carbonTexture != null ? carbonTexture.name : "null";
                normalInfo = carbonNormalMap != null ? carbonNormalMap.name : "null";
                break;
            case InteriorStyle.BrushedMetal:
                albedoInfo = brushedMetalTexture != null ? brushedMetalTexture.name : "null";
                normalInfo = brushedMetalNormalMap != null ? brushedMetalNormalMap.name : "null";
                break;
            case InteriorStyle.GlossBlack:
                albedoInfo = "none (piano black)";
                normalInfo = "none (mirror smooth)";
                break;
        }
        Debug.Log($"[Style Chain] Textures/materials loaded for [{style}] -> Albedo: {albedoInfo}, Normal: {normalInfo}");

        int modifiedSlots = 0;
        foreach (Renderer r in targets)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Strictly protect Mesh78 and ensure verified category target
            if (objName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase)) continue;
            if (!VerifiedInteriorMeshes.Contains(objName) || !IsCategoryTarget(category, objName)) continue;

            Material[] mats = r.materials;
            bool modified = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;

                string mName = mat.name.ToLowerInvariant();
                // Never modify exterior body materials, glass, or chrome
                if (mName.Contains("body_color") || mName.Contains("glass") || mName.Contains("chrome"))
                    continue;

                ApplyStyleToMaterial(mat, style, currentColor, hasSpecificColor, objName);
                modified = true;
                modifiedSlots++;
            }

            if (modified)
            {
                r.materials = mats;
            }
        }

        // Record active style for category
        categoryStyles[category] = style;
        UpdateStyleButtonsUI();

        Debug.Log($"[Style Chain] Style [{style}] successfully applied to category [{category}] " +
                  $"({modifiedSlots} material slot(s) on {targets.Count} renderer(s)). Color preserved: {currentColor} (UserCustomColor: {hasSpecificColor})");
    }

    private void ApplyStyleToMaterial(Material mat, InteriorStyle style, Color currentColor, bool hasSpecificColor, string meshName)
    {
        switch (style)
        {
            case InteriorStyle.Leather:
                // Fine Nappa Leather: satin sheen, pebble-grain normal map with explicit UV tiling
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);

                Vector2 leatherTiling = new Vector2(20f, 20f);
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTextureScale("_BaseMap", leatherTiling);
                    mat.SetTextureOffset("_BaseMap", Vector2.zero);
                }
                mat.SetVector("_BaseMap_ST", new Vector4(leatherTiling.x, leatherTiling.y, 0f, 0f));

                if (leatherNormalMap != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", leatherNormalMap);
                    mat.SetTextureScale("_BumpMap", leatherTiling);
                    mat.SetTextureOffset("_BumpMap", Vector2.zero);
                    mat.SetVector("_BumpMap_ST", new Vector4(leatherTiling.x, leatherTiling.y, 0f, 0f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.25f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.38f); // Satin leather sheen
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.38f);

                Color leatherColor;
                if (hasSpecificColor)
                {
                    leatherColor = currentColor;
                }
                else
                {
                    // Default luxury leather color: if seats (Mesh39) or interior_2 keep original cream, else charcoal
                    if (meshName == "Mesh39" || meshName == "Mesh40" || meshName == "Mesh38")
                        leatherColor = new Color(0.949f, 0.949f, 0.918f, 1f);
                    else
                        leatherColor = new Color(0.18f, 0.18f, 0.19f, 1f);
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", leatherColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", leatherColor);
                break;

            case InteriorStyle.Alcantara:
                // Alcantara: automotive microfiber suede fabric with velvety nap
                Vector2 alcantaraTiling = new Vector2(20f, 20f);

                if (alcantaraTexture != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", alcantaraTexture);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", alcantaraTexture);
                }
                else
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
                }

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTextureScale("_BaseMap", alcantaraTiling);
                    mat.SetTextureOffset("_BaseMap", Vector2.zero);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTextureScale("_MainTex", alcantaraTiling);
                    mat.SetTextureOffset("_MainTex", Vector2.zero);
                }
                mat.SetVector("_BaseMap_ST", new Vector4(alcantaraTiling.x, alcantaraTiling.y, 0f, 0f));

                if (alcantaraNormalMap != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", alcantaraNormalMap);
                    mat.SetTextureScale("_BumpMap", alcantaraTiling);
                    mat.SetTextureOffset("_BumpMap", Vector2.zero);
                    mat.SetVector("_BumpMap_ST", new Vector4(alcantaraTiling.x, alcantaraTiling.y, 0f, 0f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                else if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f); // Non-metallic fabric
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.26f); // Matte suede with soft micro-sheen
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.26f);

                // Category color tinting: seamlessly blends with microfiber diffuse texture
                Color alcantaraColor = hasSpecificColor ? currentColor : new Color(0.20f, 0.20f, 0.21f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", alcantaraColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", alcantaraColor);
                break;

            case InteriorStyle.CarbonFiber:
                // Carbon Fiber: high-tech twill weave albedo + normal map with high-gloss clearcoat
                Vector2 carbonTiling = new Vector2(16f, 16f);

                if (carbonTexture != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", carbonTexture);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", carbonTexture);
                }

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTextureScale("_BaseMap", carbonTiling);
                    mat.SetTextureOffset("_BaseMap", Vector2.zero);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTextureScale("_MainTex", carbonTiling);
                    mat.SetTextureOffset("_MainTex", Vector2.zero);
                }
                mat.SetVector("_BaseMap_ST", new Vector4(carbonTiling.x, carbonTiling.y, 0f, 0f));

                if (carbonNormalMap != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", carbonNormalMap);
                    mat.SetTextureScale("_BumpMap", carbonTiling);
                    mat.SetTextureOffset("_BumpMap", Vector2.zero);
                    mat.SetVector("_BumpMap_ST", new Vector4(carbonTiling.x, carbonTiling.y, 0f, 0f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.18f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f); // High-gloss lacquer
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.92f);

                // Tint carbon fiber with category color (ensuring contrast, not crushing weave into pitch black)
                Color carbonTint = hasSpecificColor ? (currentColor * 0.75f + Color.white * 0.25f) : Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", carbonTint);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", carbonTint);
                break;

            case InteriorStyle.BrushedMetal:
                // Brushed Metal: machined satin aluminium with visible directional grain
                Vector2 metalTiling = new Vector2(6f, 6f);

                if (brushedMetalTexture != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", brushedMetalTexture);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", brushedMetalTexture);
                }

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTextureScale("_BaseMap", metalTiling);
                    mat.SetTextureOffset("_BaseMap", Vector2.zero);
                }
                if (mat.HasProperty("_MainTex"))
                {
                    mat.SetTextureScale("_MainTex", metalTiling);
                    mat.SetTextureOffset("_MainTex", Vector2.zero);
                }
                mat.SetVector("_BaseMap_ST", new Vector4(metalTiling.x, metalTiling.y, 0f, 0f));

                if (brushedMetalNormalMap != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", brushedMetalNormalMap);
                    mat.SetTextureScale("_BumpMap", metalTiling);
                    mat.SetTextureOffset("_BumpMap", Vector2.zero);
                    mat.SetVector("_BumpMap_ST", new Vector4(metalTiling.x, metalTiling.y, 0f, 0f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.55f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.96f); // True automotive metal
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.74f); // Crisp satin sheen
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.74f);

                Color metalTint = hasSpecificColor ? currentColor : Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", metalTint);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", metalTint);
                break;

            case InteriorStyle.GlossBlack:
                // Piano Gloss Black: flawless mirror reflection, no textures
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);

                if (mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", null);
                    mat.DisableKeyword("_NORMALMAP");
                }

                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.97f); // Mirror reflection
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.97f);

                Color glossCol = hasSpecificColor ? currentColor : new Color(0.015f, 0.015f, 0.015f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glossCol);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", glossCol);
                break;
        }

        if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
        if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
        mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
    }

    public void ReapplyAllCategoryStyles()
    {
        foreach (var kvp in categoryStyles)
        {
            ApplyStyleToCategory(kvp.Key, kvp.Value);
        }
    }

    /// <summary>
    /// Captures the untouched default material properties directly from shared materials
    /// on initial car discovery. Used during Master Reset to restore authentic factory state.
    /// </summary>
    public void CaptureDefaultInteriorStates(GameObject car)
    {
        if (hasCapturedFactoryDefaults && factoryInteriorStates.Count > 0) return;
        if (car == null) car = GetTargetCar();
        if (car == null || car.TryGetComponent<ElantraInterior>(out _)) return;

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;
            if (objName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase)) continue;
            if (!VerifiedInteriorMeshes.Contains(objName)) continue;

            Material[] sharedMats = r.sharedMaterials;
            if (sharedMats == null) continue;

            for (int i = 0; i < sharedMats.Length; i++)
            {
                Material m = sharedMats[i];
                if (m == null) continue;
                string mName = m.name.ToLowerInvariant();

                if (mName.Contains("body_color") || mName.Contains("glass") || mName.Contains("chrome"))
                    continue;

                string key = objName + "_" + i;
                if (!factoryInteriorStates.ContainsKey(key))
                {
                        InteriorDefaultState state = new InteriorDefaultState();

                        if (m.HasProperty("_BaseMap"))
                            state.baseMap = m.GetTexture("_BaseMap");
                        else if (m.HasProperty("_MainTex"))
                            state.baseMap = m.GetTexture("_MainTex");

                        if (m.HasProperty("_BumpMap"))
                            state.bumpMap = m.GetTexture("_BumpMap");

                        if (m.HasProperty("_BumpScale"))
                            state.bumpScale = m.GetFloat("_BumpScale");

                        state.hasNormalKeyword = m.IsKeywordEnabled("_NORMALMAP");

                        // Base Color
                        if (m.HasProperty("_BaseColor"))
                            state.baseColor = m.GetColor("_BaseColor");
                        else if (m.HasProperty("_Color"))
                            state.baseColor = m.GetColor("_Color");
                        else
                        {
                            if (objName == "Mesh39" || objName == "Mesh40" || objName == "Mesh38" || mName.Contains("interior_2"))
                                state.baseColor = new Color(0.9490196f, 0.9490196f, 0.9176471f, 1f);
                            else
                                state.baseColor = new Color(0.18f, 0.18f, 0.19f, 1f);
                        }

                        if (m.HasProperty("_Metallic"))
                            state.metallic = m.GetFloat("_Metallic");
                        else
                            state.metallic = 0.0f;

                        if (m.HasProperty("_Smoothness"))
                            state.smoothness = m.GetFloat("_Smoothness");
                        else if (m.HasProperty("_Glossiness"))
                            state.smoothness = m.GetFloat("_Glossiness");
                        else
                            state.smoothness = 0.5f;

                        if (m.HasProperty("_BaseMap"))
                        {
                            state.tiling = m.GetTextureScale("_BaseMap");
                            state.offset = m.GetTextureOffset("_BaseMap");
                        }
                        else if (m.HasProperty("_MainTex"))
                        {
                            state.tiling = m.GetTextureScale("_MainTex");
                            state.offset = m.GetTextureOffset("_MainTex");
                        }
                        else
                        {
                            state.tiling = Vector2.one;
                            state.offset = Vector2.zero;
                        }

                        if (m.HasProperty("_SpecularHighlights"))
                            state.specularHighlights = m.GetFloat("_SpecularHighlights");
                        if (m.HasProperty("_EnvironmentReflections"))
                            state.environmentReflections = m.GetFloat("_EnvironmentReflections");

                        factoryInteriorStates[key] = state;
                    }
                }
            }

        if (factoryInteriorStates.Count > 0)
        {
            hasCapturedFactoryDefaults = true;
        }
    }

    /// <summary>
    /// Restores all interior materials to their pristine factory/default appearance.
    /// Restores textures, normal maps, metallic, smoothness, tiling, and base colors.
    /// Clears active category styles and updates UI highlights.
    /// Strictly protects Mesh78 (chrome rearview mirror glass).
    /// </summary>
    public void RestoreAllToDefault()
    {
        GameObject car = GetTargetCar();
        if (car == null) return;

        if (car.TryGetComponent<ElantraInterior>(out var cabin))
        {
            cabin.RestoreFactory();
            ClearAllStyles();
            return;
        }
        CaptureDefaultInteriorStates(car);

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;
            if (objName.Equals(ProtectedMeshName, StringComparison.OrdinalIgnoreCase)) continue;
            if (!VerifiedInteriorMeshes.Contains(objName)) continue;

            Material[] mats = r.materials;
            bool modified = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;
                string mName = mat.name.ToLowerInvariant();

                if (mName.Contains("body_color") || mName.Contains("glass") || mName.Contains("chrome"))
                    continue;

                string key = objName + "_" + i;
                InteriorDefaultState def;
                if (!factoryInteriorStates.TryGetValue(key, out def))
                {
                        def = new InteriorDefaultState();
                        if (objName == "Mesh39" || objName == "Mesh40" || objName == "Mesh38" || mName.Contains("interior_2"))
                            def.baseColor = new Color(0.9490196f, 0.9490196f, 0.9176471f, 1f);
                        else
                            def.baseColor = new Color(0.18f, 0.18f, 0.19f, 1f);
                        def.metallic = 0.0f;
                        def.smoothness = 0.5f;
                        def.tiling = Vector2.one;
                        def.offset = Vector2.zero;
                    }

                    // Restore BaseMap / MainTex
                    if (mat.HasProperty("_BaseMap"))
                    {
                        mat.SetTexture("_BaseMap", def.baseMap);
                        mat.SetTextureScale("_BaseMap", def.tiling);
                        mat.SetTextureOffset("_BaseMap", def.offset);
                    }
                    if (mat.HasProperty("_MainTex"))
                    {
                        mat.SetTexture("_MainTex", def.baseMap);
                        mat.SetTextureScale("_MainTex", def.tiling);
                        mat.SetTextureOffset("_MainTex", def.offset);
                    }
                    mat.SetVector("_BaseMap_ST", new Vector4(def.tiling.x, def.tiling.y, def.offset.x, def.offset.y));

                    // Restore BumpMap / Normal
                    if (mat.HasProperty("_BumpMap"))
                    {
                        mat.SetTexture("_BumpMap", def.bumpMap);
                        mat.SetTextureScale("_BumpMap", def.tiling);
                        mat.SetTextureOffset("_BumpMap", def.offset);
                        mat.SetVector("_BumpMap_ST", new Vector4(def.tiling.x, def.tiling.y, def.offset.x, def.offset.y));
                    }
                    if (mat.HasProperty("_BumpScale"))
                    {
                        mat.SetFloat("_BumpScale", def.bumpScale);
                    }
                    if (def.bumpMap != null && def.hasNormalKeyword)
                    {
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    else
                    {
                        mat.DisableKeyword("_NORMALMAP");
                    }

                    // Restore Color
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", def.baseColor);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", def.baseColor);

                    // Restore Metallic & Smoothness
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", def.metallic);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", def.smoothness);
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", def.smoothness);

                    // Restore Specular & Reflection defaults
                    if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", def.specularHighlights);
                    if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", def.environmentReflections);
                    mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

                    modified = true;
            }

            if (modified)
            {
                r.materials = mats;
            }
        }

        // Clear active styles & update UI
        categoryStyles.Clear();
        UpdateStyleButtonsUI();

        Debug.Log("CarInteriorMaterialStyleController: All interior categories restored to factory default material appearance.");
    }

    public void ClearAllStyles()
    {
        categoryStyles.Clear();
        UpdateStyleButtonsUI();
    }

    #endregion

    #region UI Integration in InteriorPanel (Row 2 at Y = +15)

    public void AutoFindAndSetupStyleUI()
    {
        GameObject panel = GameObject.Find("InteriorPanel");
        if (panel == null)
        {
            Transform[] transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (Transform t in transforms)
            {
                if (t != null && t.gameObject.name == "InteriorPanel")
                {
                    panel = t.gameObject;
                    break;
                }
            }
        }

        if (panel != null)
        {
            SetupStyleUI(panel);
        }
    }

    /// <summary>
    /// Constructs or binds the 5 Material Style buttons into the middle row (Y = +15)
    /// of InteriorPanel, coexisting cleanly with Category Row (Y = +68) and Color Row (Y = -62).
    /// </summary>
    public void SetupStyleUI(GameObject panel)
    {
        if (panel == null) return;

        // Ensure title is cleanly adjusted to top header at Y = +115
        AdjustTitleHeader(panel);

        string[] btnNames = { "LeatherButton", "AlcantaraButton", "CarbonFiberButton", "BrushedMetalButton", "GlossBlackButton" };
        string[] btnLabels = { "LEATHER", "ALCANTARA", "CARBON FIBER", "BRUSHED METAL", "GLOSS BLACK" };
        InteriorStyle[] styles = {
            InteriorStyle.Leather,
            InteriorStyle.Alcantara,
            InteriorStyle.CarbonFiber,
            InteriorStyle.BrushedMetal,
            InteriorStyle.GlossBlack
        };
        float[] btnXs = { -315f, -158f, 0f, 158f, 315f };

        TMP_FontAsset fontAsset = null;
        TMP_Text titleTmp = panel.GetComponentInChildren<TMP_Text>(true);
        if (titleTmp != null) fontAsset = titleTmp.font;

        for (int i = 0; i < 5; i++)
        {
            InteriorStyle st = styles[i];
            string bName = btnNames[i];
            string label = btnLabels[i];
            float xPos = btnXs[i];

            Transform existing = panel.transform.Find(bName);
            GameObject btnObj;
            RectTransform rt;
            Button btn;
            Image img;
            TMP_Text txt;

            if (existing != null)
            {
                btnObj = existing.gameObject;
                rt = btnObj.GetComponent<RectTransform>();
                btn = btnObj.GetComponent<Button>();
                img = btnObj.GetComponent<Image>();
                txt = btnObj.GetComponentInChildren<TMP_Text>(true);
            }
            else
            {
                btnObj = new GameObject(bName);
                btnObj.transform.SetParent(panel.transform, false);

                rt = btnObj.AddComponent<RectTransform>();
                img = btnObj.AddComponent<Image>();
                btn = btnObj.AddComponent<Button>();

                // Child text object
                GameObject textObj = new GameObject("Text (TMP)");
                textObj.transform.SetParent(btnObj.transform, false);

                RectTransform textRt = textObj.AddComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = Vector2.zero;
                textRt.offsetMax = Vector2.zero;

                txt = textObj.AddComponent<TextMeshProUGUI>();
                if (fontAsset != null) txt.font = fontAsset;
                txt.fontSize = 13.5f;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;
            }

            // Configure RectTransform layout (Middle row at Y = +15)
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 15f);
            rt.sizeDelta = new Vector2(145f, 36f);

            // Configure Image
            img.raycastTarget = true;

            // Configure Text
            if (txt != null) txt.text = label;

            // Bind click listener
            btn.onClick = new Button.ButtonClickedEvent();
            switch (st)
            {
                case InteriorStyle.Leather:
                    btn.onClick.AddListener(SelectLeather);
                    break;
                case InteriorStyle.Alcantara:
                    btn.onClick.AddListener(SelectAlcantara);
                    break;
                case InteriorStyle.CarbonFiber:
                    btn.onClick.AddListener(SelectCarbonFiber);
                    break;
                case InteriorStyle.BrushedMetal:
                    btn.onClick.AddListener(SelectBrushedMetal);
                    break;
                case InteriorStyle.GlossBlack:
                    btn.onClick.AddListener(SelectGlossBlack);
                    break;
            }

            styleButtons[st] = btn;
            styleButtonImages[st] = img;
            if (txt != null) styleButtonTexts[st] = txt;
        }

        UpdateStyleButtonsUI();
    }

    private void AdjustTitleHeader(GameObject panel)
    {
        Transform titleTr = panel.transform.Find("Title");
        if (titleTr != null)
        {
            RectTransform titleRt = titleTr.GetComponent<RectTransform>();
            if (titleRt != null)
            {
                titleRt.anchorMin = new Vector2(0.5f, 0.5f);
                titleRt.anchorMax = new Vector2(0.5f, 0.5f);
                titleRt.pivot = new Vector2(0.5f, 0.5f);
                titleRt.anchoredPosition = new Vector2(0f, 115f);
                titleRt.sizeDelta = new Vector2(600f, 32f);
            }

            TMP_Text titleTxt = titleTr.GetComponent<TMP_Text>();
            if (titleTxt != null)
            {
                titleTxt.text = "INTERIOR CUSTOMIZER";
                titleTxt.fontSize = 20;
                titleTxt.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    public void UpdateStyleButtonsUI()
    {
        InteriorMaterialCategory currentCat = GetCurrentCategory();
        InteriorStyle activeStyle = GetActiveStyleForCategory(currentCat);

        foreach (var kvp in styleButtons)
        {
            InteriorStyle st = kvp.Key;
            bool isCurrent = (st == activeStyle && activeStyle != InteriorStyle.None);

            if (styleButtonImages.TryGetValue(st, out Image img) && img != null)
            {
                img.color = isCurrent ? ActiveButtonBg : InactiveButtonBg;
            }

            if (styleButtonTexts.TryGetValue(st, out TMP_Text txt) && txt != null)
            {
                txt.color = isCurrent ? ActiveButtonText : InactiveButtonText;
            }
        }
    }

    #endregion
}
