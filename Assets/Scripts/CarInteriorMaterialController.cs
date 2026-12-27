using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum InteriorMaterialCategory
{
    None,
    Seats,
    Dashboard,
    DoorPanels,
    Steering,
    Accents
}

public class CarInteriorMaterialController : MonoBehaviour
{
    [Header("Car Reference")]
    public TapToPlace tapToPlace;
    private GameObject trackedCar;

    [Header("Category Selection State")]
    [SerializeField]
    private InteriorMaterialCategory currentCategory = InteriorMaterialCategory.Seats;
    public InteriorMaterialCategory CurrentCategory => currentCategory;

    // Events
    public event Action<InteriorMaterialCategory> OnCategorySelected;

    [Header("UI Category Buttons (Auto-Bound)")]
    public Button seatsButton;
    public Button dashboardButton;
    public Button doorPanelsButton;
    public Button steeringButton;
    public Button accentsButton;

    private readonly Dictionary<InteriorMaterialCategory, Button> categoryButtons =
        new Dictionary<InteriorMaterialCategory, Button>();
    private readonly Dictionary<InteriorMaterialCategory, Image> categoryButtonImages =
        new Dictionary<InteriorMaterialCategory, Image>();
    private readonly Dictionary<InteriorMaterialCategory, TMP_Text> categoryButtonTexts =
        new Dictionary<InteriorMaterialCategory, TMP_Text>();

    // Cached Category Mapping
    private readonly Dictionary<InteriorMaterialCategory, List<Renderer>> categoryRenderers =
        new Dictionary<InteriorMaterialCategory, List<Renderer>>();

    // Verified Mesh Association Definitions
    // Seats: Mesh39 (Driver & Passenger bucket seats, material: interior_2)
    private static readonly string[] SeatsMeshNames = { "Mesh39" };

    // Dashboard: Mesh36 (Dashboard fascia, cowl & cabin base shell, material: interior_1)
    private static readonly string[] DashboardMeshNames = { "Mesh36" };

    // Door Panels: Mesh40 (Driver & Passenger inner door trims and sills, material: interior_2)
    private static readonly string[] DoorPanelsMeshNames = { "Mesh40" };

    // Steering Wheel: Mesh35 (Steering wheel rim, spokes & center hub, material: interior_1)
    private static readonly string[] SteeringMeshNames = { "Mesh35" };

    // Accents: Mesh38 (Center console tunnel/armrest, interior_2), Mesh34 (Instrument cowl, interior_1), Mesh37 (Mirror housing, interior_1)
    private static readonly string[] AccentsMeshNames = { "Mesh38", "Mesh34", "Mesh37" };

    // Protected Meshes (Never touch: Mesh78 is the chrome rearview mirror glass)
    private static readonly string[] ProtectedMeshNames = { "Mesh78" };

    public static readonly HashSet<string> VerifiedInteriorMeshes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Mesh34", "Mesh35", "Mesh36", "Mesh37", "Mesh38", "Mesh39", "Mesh40"
    };

    // UI Colors
    private static readonly Color ActiveButtonBg = new Color(0.12f, 0.47f, 0.95f, 0.95f);      // Electric Blue accent
    private static readonly Color InactiveButtonBg = new Color(0.14f, 0.15f, 0.20f, 0.88f);    // Sleek Dark Graphite
    private static readonly Color ActiveButtonText = Color.white;
    private static readonly Color InactiveButtonText = new Color(0.80f, 0.82f, 0.88f, 1f);

    public static CarInteriorMaterialController GetOrCreateActiveInstance()
    {
        // 1. Look for existing active instance
        CarInteriorMaterialController[] all = UnityEngine.Object.FindObjectsByType<CarInteriorMaterialController>(FindObjectsInactive.Include);
        foreach (var c in all)
        {
            if (c != null && c.gameObject.activeInHierarchy)
            {
                return c;
            }
        }

        // 2. Attach to the Main Camera (always active)
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = GameObject.FindWithTag("MainCamera");
            if (camObj != null) cam = camObj.GetComponent<Camera>();
        }
        if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

        if (cam != null && cam.gameObject.activeInHierarchy)
        {
            CarInteriorMaterialController ctrl = cam.GetComponent<CarInteriorMaterialController>();
            if (ctrl == null)
            {
                ctrl = cam.gameObject.AddComponent<CarInteriorMaterialController>();
            }
            return ctrl;
        }

        // 3. Fallback: dedicated runner object
        GameObject runner = new GameObject("CarInteriorMaterialRunner");
        runner.SetActive(true);
        return runner.AddComponent<CarInteriorMaterialController>();
    }

    void Awake()
    {
        InitializeSystem();
    }

    void Start()
    {
        InitializeSystem();
    }

    void Update()
    {
        // Check if placed car has changed or been newly instantiated
        if (tapToPlace != null)
        {
            GameObject currentCar = tapToPlace.GetPlacedCar();
            if (currentCar != null && currentCar != trackedCar)
            {
                DiscoverCategoryRenderers(currentCar);
            }
        }
    }

    public void InitializeSystem()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        GameObject car = GetTargetCar();
        if (car != null)
        {
            DiscoverCategoryRenderers(car);
        }

        AutoFindAndSetupCategoryUI();
    }

    public void AutoFindAndSetupCategoryUI()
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
            SetupCategoryUI(panel);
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

    public void DiscoverCategoryRenderers(GameObject car)
    {
        if (car == null) return;

        trackedCar = car;
        categoryRenderers.Clear();
        if (car.TryGetComponent<ElantraInterior>(out var cabin))
        {
            foreach (InteriorMaterialCategory cat in Enum.GetValues(typeof(InteriorMaterialCategory)))
                if (cat != InteriorMaterialCategory.None) categoryRenderers[cat] = cabin.Targets(cat);
            return;
        }

        // Initialize lists for all categories
        foreach (InteriorMaterialCategory cat in Enum.GetValues(typeof(InteriorMaterialCategory)))
        {
            if (cat != InteriorMaterialCategory.None)
            {
                categoryRenderers[cat] = new List<Renderer>();
            }
        }

        Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            string objName = r.gameObject.name;

            // Skip protected meshes
            if (IsProtectedMesh(objName)) continue;

            // 1. Seats
            if (MatchesNames(objName, SeatsMeshNames))
            {
                categoryRenderers[InteriorMaterialCategory.Seats].Add(r);
            }
            // 2. Dashboard
            else if (MatchesNames(objName, DashboardMeshNames))
            {
                categoryRenderers[InteriorMaterialCategory.Dashboard].Add(r);
            }
            // 3. Door Panels
            else if (MatchesNames(objName, DoorPanelsMeshNames))
            {
                categoryRenderers[InteriorMaterialCategory.DoorPanels].Add(r);
            }
            // 4. Steering Wheel
            else if (MatchesNames(objName, SteeringMeshNames))
            {
                categoryRenderers[InteriorMaterialCategory.Steering].Add(r);
            }
            // 5. Interior Accents
            else if (MatchesNames(objName, AccentsMeshNames))
            {
                categoryRenderers[InteriorMaterialCategory.Accents].Add(r);
            }
        }

        Debug.Log($"CarInteriorMaterialController: Discovered category renderers for {car.name} -> " +
                  $"Seats: {categoryRenderers[InteriorMaterialCategory.Seats].Count}, " +
                  $"Dashboard: {categoryRenderers[InteriorMaterialCategory.Dashboard].Count}, " +
                  $"DoorPanels: {categoryRenderers[InteriorMaterialCategory.DoorPanels].Count}, " +
                  $"Steering: {categoryRenderers[InteriorMaterialCategory.Steering].Count}, " +
                  $"Accents: {categoryRenderers[InteriorMaterialCategory.Accents].Count}");
    }

    private bool MatchesNames(string objName, string[] candidateNames)
    {
        for (int i = 0; i < candidateNames.Length; i++)
        {
            if (string.Equals(objName, candidateNames[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private bool IsProtectedMesh(string objName)
    {
        for (int i = 0; i < ProtectedMeshNames.Length; i++)
        {
            if (string.Equals(objName, ProtectedMeshNames[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    // Category Selection Methods (Step 3 Foundation: Prepares target category, does not alter materials)
    public void SelectSeats() => SelectCategory(InteriorMaterialCategory.Seats);
    public void SelectDashboard() => SelectCategory(InteriorMaterialCategory.Dashboard);
    public void SelectDoorPanels() => SelectCategory(InteriorMaterialCategory.DoorPanels);
    public void SelectSteering() => SelectCategory(InteriorMaterialCategory.Steering);
    public void SelectAccents() => SelectCategory(InteriorMaterialCategory.Accents);

    public void SelectCategory(InteriorMaterialCategory category)
    {
        // Ensure renderers are discovered
        if (trackedCar == null || categoryRenderers.Count == 0)
        {
            GameObject car = GetTargetCar();
            if (car != null) DiscoverCategoryRenderers(car);
        }

        currentCategory = category;
        UpdateCategoryButtonsUI();

        List<Renderer> targets = GetCurrentTargetRenderers();
        Debug.Log($"CarInteriorMaterialController: Category selected: [{GetCategoryDisplayName(category)}] " +
                  $"with {targets.Count} target renderer(s) prepared. (Materials remain unchanged until style is applied).");

        OnCategorySelected?.Invoke(category);
    }

    public List<Renderer> GetRenderersForCategory(InteriorMaterialCategory category)
    {
        var placed = GetTargetCar();
        if (placed && placed.TryGetComponent<ElantraInterior>(out var cabin))
            return cabin.Targets(category);
        if (!placed && ElantraInterior.IsSelected) return new List<Renderer>();

        if (category == InteriorMaterialCategory.None) return new List<Renderer>();

        if (trackedCar == null || categoryRenderers.Count == 0 || !categoryRenderers.ContainsKey(category) || categoryRenderers[category].Count == 0)
        {
            GameObject car = GetTargetCar();
            if (car != null) DiscoverCategoryRenderers(car);
        }

        if (categoryRenderers.TryGetValue(category, out List<Renderer> list))
        {
            list.RemoveAll(r => r == null || IsProtectedMesh(r.gameObject.name) || !VerifiedInteriorMeshes.Contains(r.gameObject.name));
            return list;
        }

        return new List<Renderer>();
    }

    public List<Renderer> GetCurrentTargetRenderers()
    {
        return GetRenderersForCategory(currentCategory);
    }

    public bool HasTargetForCategory(InteriorMaterialCategory category)
    {
        return GetRenderersForCategory(category).Count > 0;
    }

    public string GetCategoryDisplayName(InteriorMaterialCategory category)
    {
        switch (category)
        {
            case InteriorMaterialCategory.Seats: return "Seats";
            case InteriorMaterialCategory.Dashboard: return "Dashboard";
            case InteriorMaterialCategory.DoorPanels: return "Door Panels";
            case InteriorMaterialCategory.Steering: return "Steering Wheel";
            case InteriorMaterialCategory.Accents: return "Interior Accents";
            default: return "None";
        }
    }

    #region UI Integration inside InteriorPanel

    /// <summary>
    /// Creates or binds the five category buttons inside InteriorPanel cleanly above the color swatches.
    /// Adjusts color button positions to Y = -52 so that category and color rows coexist without overlapping.
    /// </summary>
    public void SetupCategoryUI(GameObject panel)
    {
        if (panel == null) return;

        // 1. Reposition existing color buttons to lower row (Row 3 at Y = -62)
        AdjustColorButtonsLayout(panel);

        // 2. Adjust title header to top of panel (Y = +115)
        AdjustTitleHeader(panel);

        // 3. Setup Category Buttons (Row 1 at Y = +68)
        string[] catBtnNames = { "SeatsButton", "DashboardButton", "DoorPanelsButton", "SteeringButton", "AccentsButton" };
        string[] catLabels = { "SEATS", "DASHBOARD", "DOOR PANELS", "STEERING", "ACCENTS" };
        InteriorMaterialCategory[] categories = {
            InteriorMaterialCategory.Seats,
            InteriorMaterialCategory.Dashboard,
            InteriorMaterialCategory.DoorPanels,
            InteriorMaterialCategory.Steering,
            InteriorMaterialCategory.Accents
        };
        float[] catXs = { -315f, -158f, 0f, 158f, 315f };

        // Attempt to borrow font from Title if available
        TMP_FontAsset fontAsset = null;
        TMP_Text titleTmp = panel.GetComponentInChildren<TMP_Text>(true);
        if (titleTmp != null) fontAsset = titleTmp.font;

        for (int i = 0; i < 5; i++)
        {
            InteriorMaterialCategory cat = categories[i];
            string btnName = catBtnNames[i];
            string label = catLabels[i];
            float xPos = catXs[i];

            Transform existing = panel.transform.Find(btnName);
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
                btnObj = new GameObject(btnName);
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

            // Configure RectTransform layout (Row 1 at Y = +68)
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 68f);
            rt.sizeDelta = new Vector2(145f, 36f);

            // Configure Image
            img.raycastTarget = true;

            // Configure Text
            if (txt != null)
            {
                txt.text = label;
                txt.fontSize = 13.5f;
            }

            // Bind click listener cleanly
            btn.onClick = new Button.ButtonClickedEvent();
            switch (cat)
            {
                case InteriorMaterialCategory.Seats:
                    btn.onClick.AddListener(SelectSeats);
                    seatsButton = btn;
                    break;
                case InteriorMaterialCategory.Dashboard:
                    btn.onClick.AddListener(SelectDashboard);
                    dashboardButton = btn;
                    break;
                case InteriorMaterialCategory.DoorPanels:
                    btn.onClick.AddListener(SelectDoorPanels);
                    doorPanelsButton = btn;
                    break;
                case InteriorMaterialCategory.Steering:
                    btn.onClick.AddListener(SelectSteering);
                    steeringButton = btn;
                    break;
                case InteriorMaterialCategory.Accents:
                    btn.onClick.AddListener(SelectAccents);
                    accentsButton = btn;
                    break;
            }

            categoryButtons[cat] = btn;
            categoryButtonImages[cat] = img;
            if (txt != null) categoryButtonTexts[cat] = txt;
        }

        // 4. Setup Material Style Buttons (Row 2 at Y = +15)
        CarInteriorMaterialStyleController styleCtrl = CarInteriorMaterialStyleController.GetOrCreateActiveInstance();
        if (styleCtrl != null)
        {
            styleCtrl.SetupStyleUI(panel);
        }

        // Default to Seats if none currently selected
        if (currentCategory == InteriorMaterialCategory.None)
        {
            SelectSeats();
        }
        else
        {
            UpdateCategoryButtonsUI();
        }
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

    private void AdjustColorButtonsLayout(GameObject panel)
    {
        // Re-align existing color buttons to Row 3 at Y = -62 with 56x56 size
        string[] colorBtnNames = { "RedButton", "BlueButton", "GreenButton", "YellowButton", "BlackButton", "WhiteButton" };
        float[] colorXs = { -275f, -165f, -55f, 55f, 165f, 275f };

        for (int i = 0; i < colorBtnNames.Length; i++)
        {
            Transform t = panel.transform.Find(colorBtnNames[i]);
            if (t != null)
            {
                RectTransform rt = t.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(colorXs[i], -62f);
                    rt.sizeDelta = new Vector2(56f, 56f);
                }
            }
        }
    }

    private void UpdateCategoryButtonsUI()
    {
        foreach (var kvp in categoryButtons)
        {
            InteriorMaterialCategory cat = kvp.Key;
            bool isCurrent = (cat == currentCategory);

            if (categoryButtonImages.TryGetValue(cat, out Image img) && img != null)
            {
                img.color = isCurrent ? ActiveButtonBg : InactiveButtonBg;
            }

            if (categoryButtonTexts.TryGetValue(cat, out TMP_Text txt) && txt != null)
            {
                txt.color = isCurrent ? ActiveButtonText : InactiveButtonText;
            }
        }
    }

    #endregion
}
