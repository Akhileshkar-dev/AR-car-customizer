using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarInteriorColorChanger : MonoBehaviour
{
    [Header("Dependencies")]
    public TapToPlace tapToPlace;
    public GameObject interiorPanel;
    public CarInteriorMaterialController materialController;

    [Header("Color Palette (Matches Project Color Scheme)")]
    public static readonly Color RedColor = new Color(0.8f, 0.02f, 0.02f);
    public static readonly Color BlueColor = new Color(0.02f, 0.2f, 0.9f);
    public static readonly Color GreenColor = new Color(0.02f, 0.65f, 0.08f);
    public static readonly Color YellowColor = new Color(1f, 0.65f, 0.02f);
    public static readonly Color BlackColor = new Color(0.02f, 0.02f, 0.02f);
    public static readonly Color WhiteColor = new Color(0.95f, 0.95f, 0.95f);

    private GameObject trackedCar;

    // Track applied custom color per category for seamless AR car re-placement
    private readonly Dictionary<InteriorMaterialCategory, Color> appliedCategoryColors =
        new Dictionary<InteriorMaterialCategory, Color>();

    // Cached default colors for clean restoration on Reset
    private readonly Dictionary<string, Color> defaultColors = new Dictionary<string, Color>();
    private bool hasCachedDefaults = false;

    // Verified interior mesh mapping definitions (Mesh34-Mesh40 only, Mesh78 strictly protected)
    public static readonly HashSet<string> VerifiedInteriorMeshes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Mesh34", "Mesh35", "Mesh36", "Mesh37", "Mesh38", "Mesh39", "Mesh40"
    };

    private static readonly string[] SeatsMeshNames = { "Mesh39" };
    private static readonly string[] DashboardMeshNames = { "Mesh36" };
    private static readonly string[] DoorPanelsMeshNames = { "Mesh40" };
    private static readonly string[] SteeringMeshNames = { "Mesh35" };
    private static readonly string[] AccentsMeshNames = { "Mesh38", "Mesh34", "Mesh37" };
    public const string ProtectedMirrorGlassMesh = "Mesh78";

    public static bool IsCategoryTarget(InteriorMaterialCategory category, string meshName)
    {
        if (string.IsNullOrEmpty(meshName)) return false;
        if (meshName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) return false;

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
        // If the car is re-placed or spawned via TapToPlace, reapply customized category colors
        if (tapToPlace != null && appliedCategoryColors.Count > 0)
        {
            GameObject currentCar = tapToPlace.GetPlacedCar();
            if (currentCar != null && currentCar != trackedCar)
            {
                trackedCar = currentCar;
                if (!currentCar.TryGetComponent<ElantraInterior>(out _)) ReapplyAllCategoryColors();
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

        EnsureDefaultColorsCached();
        AutoFindAndBindButtons();
    }

    public CarInteriorMaterialController GetMaterialController()
    {
        if (materialController != null && materialController.gameObject.activeInHierarchy)
        {
            return materialController;
        }
        materialController = CarInteriorMaterialController.GetOrCreateActiveInstance();
        return materialController;
    }

    public InteriorMaterialCategory GetActiveCategory()
    {
        CarInteriorMaterialController matCtrl = GetMaterialController();
        if (matCtrl != null && matCtrl.CurrentCategory != InteriorMaterialCategory.None)
        {
            return matCtrl.CurrentCategory;
        }
        return InteriorMaterialCategory.Seats;
    }

    public void AutoFindAndBindButtons()
    {
        if (interiorPanel == null)
        {
            interiorPanel = GameObject.Find("InteriorPanel");
            if (interiorPanel == null)
            {
                Transform[] transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
                foreach (Transform t in transforms)
                {
                    if (t != null && t.gameObject.name == "InteriorPanel")
                    {
                        interiorPanel = t.gameObject;
                        break;
                    }
                }
            }
        }

        if (interiorPanel != null)
        {
            BindButtonsInPanel(interiorPanel);
        }
    }

    public void BindButtonsInPanel(GameObject panel)
    {
        if (panel == null) return;

        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        foreach (Button b in buttons)
        {
            if (b == null) continue;
            string bName = b.gameObject.name;

            if (bName.Equals("RedButton", StringComparison.OrdinalIgnoreCase))
            {
                // Purge any persistent inspector listeners to prevent cross-triggering exterior CarColorUI
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetRed);
                Debug.Log("CarInteriorColorChanger: Bound RedButton -> SetRed");
            }
            else if (bName.Equals("BlueButton", StringComparison.OrdinalIgnoreCase))
            {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetBlue);
                Debug.Log("CarInteriorColorChanger: Bound BlueButton -> SetBlue");
            }
            else if (bName.Equals("GreenButton", StringComparison.OrdinalIgnoreCase))
            {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetGreen);
                Debug.Log("CarInteriorColorChanger: Bound GreenButton -> SetGreen");
            }
            else if (bName.Equals("YellowButton", StringComparison.OrdinalIgnoreCase))
            {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetYellow);
                Debug.Log("CarInteriorColorChanger: Bound YellowButton -> SetYellow");
            }
            else if (bName.Equals("BlackButton", StringComparison.OrdinalIgnoreCase))
            {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetBlack);
                Debug.Log("CarInteriorColorChanger: Bound BlackButton -> SetBlack");
            }
            else if (bName.Equals("WhiteButton", StringComparison.OrdinalIgnoreCase))
            {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(SetWhite);
                Debug.Log("CarInteriorColorChanger: Bound WhiteButton -> SetWhite");
            }
            else if (bName.IndexOf("Reset", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                b.onClick.RemoveListener(ResetToDefault);
                b.onClick.AddListener(ResetToDefault);
            }
        }
    }

    private GameObject GetTargetCar()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != null) return placedCar;
        }

        // Never bind the selected Elantra to the scene Audi before placement.
        if (ElantraInterior.IsSelected) return null;
        GameObject sceneCar = GameObject.Find("AR_R8_Customizer");
        if (sceneCar != null) return sceneCar;

        CarColorChanger colorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        if (colorChanger != null) return colorChanger.gameObject;

        return null;
    }

    /// <summary>
    /// Preserved for CarInteriorCameraController framing/bounding calculation.
    /// Returns verified interior renderers (Mesh34-Mesh40) while keeping Mesh78 strictly protected.
    /// Never includes exterior renderers even if materials contain interior names.
    /// </summary>
    public List<Renderer> GetInteriorRenderers()
    {
        GameObject car = GetTargetCar();
        if (car == null) return new List<Renderer>();

        List<Renderer> list = new List<Renderer>();
        if (car.TryGetComponent<ElantraInterior>(out var cabin))
        {
            foreach (InteriorMaterialCategory category in Enum.GetValues(typeof(InteriorMaterialCategory)))
                list.AddRange(cabin.Targets(category));
            return list;
        }
        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Strictly protect Mesh78
            if (objName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) continue;

            // Strict mesh identity: only Mesh34-Mesh40 are interior renderers
            if (VerifiedInteriorMeshes.Contains(objName))
            {
                list.Add(r);
            }
        }
        return list;
    }

    /// <summary>
    /// Resolves target renderers for the specified category via CarInteriorMaterialController
    /// with direct scene discovery fallback. Strictly enforces target isolation to Mesh34-Mesh40.
    /// </summary>
    public List<Renderer> GetRenderersForCategory(InteriorMaterialCategory category)
    {
        var placed = GetTargetCar();
        if (placed && placed.TryGetComponent<ElantraInterior>(out var cabin))
            return cabin.Targets(category);
        if (!placed && ElantraInterior.IsSelected) return new List<Renderer>();

        List<Renderer> targets = new List<Renderer>();

        // 1. Query CarInteriorMaterialController
        CarInteriorMaterialController matCtrl = GetMaterialController();
        if (matCtrl != null)
        {
            targets = matCtrl.GetRenderersForCategory(category);
        }

        // 2. Direct fallback discovery if controller list is empty
        if (targets == null || targets.Count == 0)
        {
            targets = DiscoverRenderersDirect(category);
        }

        // 3. Strict target isolation enforcement:
        // Filter out nulls, strictly protect Mesh78, and ensure EVERY target renderer
        // belongs to the verified meshes for this specific category within Mesh34-Mesh40.
        List<Renderer> isolatedTargets = new List<Renderer>();
        if (targets != null)
        {
            foreach (Renderer r in targets)
            {
                if (r == null) continue;
                string rName = r.gameObject.name;

                // Mesh78 must remain completely untouched
                if (rName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Must be within Mesh34-Mesh40 and match the category mapping
                if (VerifiedInteriorMeshes.Contains(rName) && IsCategoryTarget(category, rName))
                {
                    if (!isolatedTargets.Contains(r))
                    {
                        isolatedTargets.Add(r);
                    }
                }
                else
                {
                    Debug.LogWarning($"[Interior Color] Target isolation excluded unverified or non-category renderer [{rName}] from category [{category}].");
                }
            }
        }

        return isolatedTargets;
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
                candidateNames = SeatsMeshNames;
                break;
            case InteriorMaterialCategory.Dashboard:
                candidateNames = DashboardMeshNames;
                break;
            case InteriorMaterialCategory.DoorPanels:
                candidateNames = DoorPanelsMeshNames;
                break;
            case InteriorMaterialCategory.Steering:
                candidateNames = SteeringMeshNames;
                break;
            case InteriorMaterialCategory.Accents:
                candidateNames = AccentsMeshNames;
                break;
            default:
                candidateNames = SeatsMeshNames;
                break;
        }

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string rName = r.gameObject.name;

            // Strictly protect Mesh78
            if (rName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) continue;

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

    public void EnsureDefaultColorsCached()
    {
        if (hasCachedDefaults) return;

        GameObject car = GetTargetCar();
        if (car == null || car.TryGetComponent<ElantraInterior>(out _)) return;

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Never touch Mesh78
            if (objName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) continue;

            // Strictly isolate to verified interior meshes (Mesh34-Mesh40)
            if (!VerifiedInteriorMeshes.Contains(objName)) continue;

            Material[] sharedMats = r.sharedMaterials;
            if (sharedMats == null) continue;

            for (int i = 0; i < sharedMats.Length; i++)
            {
                Material m = sharedMats[i];
                if (m == null) continue;

                string mName = m.name.ToLowerInvariant();
                // Never cache exterior body_color, glass, or chrome materials
                if (mName.Contains("body_color") || mName.Contains("glass") || mName.Contains("chrome"))
                    continue;

                string key = objName + "_" + i;
                if (!defaultColors.ContainsKey(key))
                {
                    Color c = Color.white;
                    if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                    else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
                    defaultColors[key] = c;
                }
            }
        }

        if (defaultColors.Count > 0)
        {
            hasCachedDefaults = true;
        }
    }

    /// <summary>
    /// Applies color strictly to the currently selected interior material category.
    /// Defaults to Seats if no category was explicitly clicked.
    /// </summary>
    public void ApplyInteriorColor(Color newColor)
    {
        InteriorMaterialCategory targetCategory = GetActiveCategory();
        ApplyColorToCategory(targetCategory, newColor);
    }

    /// <summary>
    /// Applies the specified color only to the renderers assigned to the given category.
    /// Uses runtime material instances (r.materials) to avoid modifying project asset files.
    /// Preserves any active material style (textures, normal maps, roughness, metallic).
    /// </summary>
    public bool TryGetAppliedColor(InteriorMaterialCategory category, out Color col)
    {
        var car = GetTargetCar();
        if (car && car.TryGetComponent<ElantraInterior>(out var cabin))
            return cabin.TryColour(category, out col);
        return appliedCategoryColors.TryGetValue(category, out col);
    }

    /// <summary>
    /// Applies the specified color strictly and exclusively to the renderers assigned to the given category.
    /// Never modifies exterior renderers/materials. Mesh78 is strictly protected.
    /// </summary>
    public void ApplyColorToCategory(InteriorMaterialCategory category, Color newColor)
    {
        ApplyCategoryColor(category, newColor, recordSelection: true);
    }

    private void ApplyCategoryColor(InteriorMaterialCategory category, Color newColor, bool recordSelection)
    {
        var placed = GetTargetCar();
        if (placed && placed.TryGetComponent<ElantraInterior>(out var cabin))
        {
            cabin.Apply(category, tint: newColor);
            CarInteriorMaterialStyleController.GetOrCreateActiveInstance()?.UpdateStyleButtonsUI();
            return;
        }
        EnsureDefaultColorsCached();

        List<Renderer> targetRenderers = GetRenderersForCategory(category);
        if (targetRenderers == null || targetRenderers.Count == 0)
        {
            Debug.LogWarning($"CarInteriorColorChanger: No target renderers found for category [{category}].");
            return;
        }

        // Strict target isolation verification:
        // Verify and enforce that NO renderer outside Mesh34-Mesh40 is included in the interior color target list.
        for (int i = targetRenderers.Count - 1; i >= 0; i--)
        {
            Renderer r = targetRenderers[i];
            if (r == null || !VerifiedInteriorMeshes.Contains(r.gameObject.name) || !IsCategoryTarget(category, r.gameObject.name) || r.gameObject.name.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError($"[Interior Color] VIOLATION PREVENTED: Renderer [{(r != null ? r.gameObject.name : "null")}] rejected from [{category}] target list.");
                targetRenderers.RemoveAt(i);
            }
        }

        // Collect exact target mesh names
        List<string> targetMeshNames = new List<string>();
        foreach (Renderer r in targetRenderers)
        {
            if (r != null && !targetMeshNames.Contains(r.gameObject.name))
            {
                targetMeshNames.Add(r.gameObject.name);
            }
        }

        // Concise debug logging required by specification:
        // [Interior Color] Category: Seats
        // [Interior Color] Target renderers: Mesh39
        // For other categories, print the exact target mesh names.
        Debug.Log($"[Interior Color] Category: {category}");
        Debug.Log($"[Interior Color] Target renderers: {string.Join(", ", targetMeshNames)}");

        // Query active material style for this category to preserve style parameters
        CarInteriorMaterialStyleController styleCtrl = CarInteriorMaterialStyleController.GetOrCreateActiveInstance();
        InteriorStyle activeStyle = styleCtrl != null ? styleCtrl.GetActiveStyleForCategory(category) : InteriorStyle.None;

        int modifiedMaterialsCount = 0;
        foreach (Renderer r in targetRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Strictly protect Mesh78 and ensure verified category target
            if (objName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) continue;
            if (!VerifiedInteriorMeshes.Contains(objName) || !IsCategoryTarget(category, objName)) continue;

            // Accessing r.materials creates runtime material instances, avoiding modification of shared project assets
            Material[] mats = r.materials;
            bool modified = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;

                string mName = mat.name.ToLowerInvariant();
                // Never modify any exterior body material, glass, or chrome
                if (mName.Contains("body_color") || mName.Contains("glass") || mName.Contains("chrome"))
                    continue;

                Color colorToApply = newColor;
                if (activeStyle == InteriorStyle.CarbonFiber)
                {
                    // Tint carbon weave with natural blend, keeping weave pattern visible
                    colorToApply = newColor * 0.75f + Color.white * 0.25f;
                }

                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", colorToApply);
                    modified = true;
                }
                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", colorToApply);
                    modified = true;
                }
                modifiedMaterialsCount++;
            }

            if (modified)
            {
                r.materials = mats;
            }
        }

        // Reapplication enumerates this dictionary and must not write back into it.
        if (recordSelection)
            appliedCategoryColors[category] = newColor;
    }

    public void ReapplyAllCategoryColors()
    {
        CarInteriorMaterialController matCtrl = GetMaterialController();
        if (matCtrl != null)
        {
            GameObject car = GetTargetCar();
            if (car != null) matCtrl.DiscoverCategoryRenderers(car);
        }

        foreach (var kvp in appliedCategoryColors)
        {
            ApplyCategoryColor(kvp.Key, kvp.Value, recordSelection: false);
        }
    }

    public void ResetToDefault()
    {
        appliedCategoryColors.Clear();

        GameObject car = GetTargetCar();
        if (car && car.TryGetComponent<ElantraInterior>(out var cabin))
        {
            cabin.RestoreFactory();
            return;
        }
        if (car == null) return;

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Strictly protect Mesh78 and only reset verified interior meshes (Mesh34-Mesh40)
            if (objName.Equals(ProtectedMirrorGlassMesh, StringComparison.OrdinalIgnoreCase)) continue;
            if (!VerifiedInteriorMeshes.Contains(objName)) continue;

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

                string key = objName + "_" + i;
                if (defaultColors.TryGetValue(key, out Color defaultCol))
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", defaultCol);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", defaultCol);
                    modified = true;
                }
            }

            if (modified)
            {
                r.materials = mats;
            }
        }

        Debug.Log("CarInteriorColorChanger: Restored all interior categories to default colors.");
    }

    public void SetRed() => ApplyInteriorColor(RedColor);
    public void SetBlue() => ApplyInteriorColor(BlueColor);
    public void SetGreen() => ApplyInteriorColor(GreenColor);
    public void SetYellow() => ApplyInteriorColor(YellowColor);
    public void SetBlack() => ApplyInteriorColor(BlackColor);
    public void SetWhite() => ApplyInteriorColor(WhiteColor);
}
