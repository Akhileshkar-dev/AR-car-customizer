using System;
using UnityEngine;
using UnityEngine.UI;

public class PanelManager : MonoBehaviour
{
    /// <summary>
    /// Event fired whenever any customization panel opens, closes, or transitions.
    /// Used by MainSceneUIStyleManager to reactively highlight the active bottom navigation button.
    /// </summary>
    public static event Action OnPanelStateChanged;

    public static void NotifyPanelStateChanged()
    {
        OnPanelStateChanged?.Invoke();
    }

    [Header("Panels")]
    public GameObject colorPanel;
    public GameObject rimPanel;
    public GameObject bodyPanel;
    public GameObject texturePanel;
    public GameObject spoilerPanel;
    public GameObject frontBumperPanel;
    public GameObject rearBumperPanel;
    public GameObject carInfoPanel;
    public GameObject interiorPanel;
    public CarInteriorColorChanger interiorColorChanger;
    public CarInteriorCameraController interiorCameraController;

    void Start()
    {
        BindAllButtonListeners();
        AutoLocatePanels();
        SetupBottomButtonFeedback();
        ApplyCarCapabilities();
    }

    void OnEnable()
    {
        BindAllButtonListeners();
        AutoLocatePanels();
        SetupBottomButtonFeedback();
        ApplyCarCapabilities();
    }

    private void ApplyCarCapabilities()
    {
        CarData car = SelectedCarSession.SelectedCar;
        bool allowColor = car == null || car.SupportsBodyColor;
        bool allowTextures = car == null || car.SupportsTextures;
        bool allowWheels = car == null || car.SupportsWheels;
        bool allowInterior = car == null || car.SupportsInterior;
        bool allowSpoiler = car == null || car.SupportsSpoiler;
        bool allowBumpers = car == null || car.SupportsBumpers;

        SetButtonActive("ColorButton", allowColor);
        SetButtonActive("TextureButton", allowTextures);
        SetButtonActive("RimButton", allowWheels);
        SetButtonActive("WheelButton", allowWheels);
        SetButtonActive("InteriorButton", allowInterior);
        SetButtonActive("SpoilerButton", allowSpoiler);
        SetButtonActive("FrontBumperButton", allowBumpers);
        SetButtonActive("RearDiffuserButton", allowBumpers);

        if (!allowColor && colorPanel != null) colorPanel.SetActive(false);
        if (!allowTextures && texturePanel != null) texturePanel.SetActive(false);
        if (!allowWheels && rimPanel != null) rimPanel.SetActive(false);
        if (!allowInterior && interiorPanel != null) interiorPanel.SetActive(false);
        if (!allowSpoiler && spoilerPanel != null) spoilerPanel.SetActive(false);
        if (!allowBumpers)
        {
            if (frontBumperPanel != null) frontBumperPanel.SetActive(false);
            if (rearBumperPanel != null) rearBumperPanel.SetActive(false);
        }
    }

    private void SetButtonActive(string buttonName, bool isActive)
    {
        Button btn = FindButtonInScene(buttonName);
        if (btn != null && btn.gameObject != null)
        {
            btn.gameObject.SetActive(isActive);
        }
    }

    private void BindAllButtonListeners()
    {
        BindPanelButton(FindButtonInScene("ColorButton"), OpenColorPanel);
        BindPanelButton(FindButtonInScene("RimButton") ?? FindButtonInScene("WheelButton"), OpenRimPanel);
        BindPanelButton(FindButtonInScene("TextureButton"), OpenTexturePanel);
        BindPanelButton(FindButtonInScene("InteriorButton"), OpenInteriorPanel);

        Button infoBtn = FindButtonInScene("InfoButton") ?? FindButtonInScene("BodyButton");
        BindPanelButton(infoBtn, OpenInfoPanel);
        if (infoBtn != null)
        {
            Text txt = infoBtn.GetComponentInChildren<Text>();
            if (txt != null && string.Equals(txt.text, "Body", StringComparison.OrdinalIgnoreCase))
                txt.text = "INFO";
        }

        CarData car = SelectedCarSession.SelectedCar;
        if (car == null || car.SupportsInterior)
            BindInteriorPanelColorButtons();
    }

    internal void BindPanelButton(Button button, UnityEngine.Events.UnityAction callback)
    {
        if (button == null) return;

        // Remove only our runtime fallback. Inspector listeners survive RemoveListener.
        var click = button.onClick;
        click.RemoveListener(callback);
        for (int i = 0; i < click.GetPersistentEventCount(); i++)
        {
            if (click.GetPersistentTarget(i) == this &&
                click.GetPersistentMethodName(i) == callback.Method.Name &&
                click.GetPersistentListenerState(i) != UnityEngine.Events.UnityEventCallState.Off)
                return;
        }

        click.AddListener(callback);
    }

    private void SetupBottomButtonFeedback()
    {
        string[] bottomButtonNames = new string[]
        {
            "ColorButton",
            "RimButton",
            "InteriorButton",
            "TextureButton",
            "CaptureButton",
            "ResetButton",
            "WheelButton",
            "InfoButton",
            "BodyButton"
        };

        foreach (string btnName in bottomButtonNames)
        {
            Button btn = FindButtonInScene(btnName);
            if (btn != null)
            {
                ButtonPressFeedback.GetOrCreate(btn.gameObject);
            }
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

    private GameObject FindGameObjectInScene(string objectName)
    {
        GameObject activeObj = GameObject.Find(objectName);
        if (activeObj != null) return activeObj;

        // Unity 6 compatible search including inactive scene objects
        Transform[] allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (Transform t in allTransforms)
        {
            if (t != null && t.gameObject != null && t.gameObject.name == objectName)
            {
                return t.gameObject;
            }
        }

        // Fallback: search root objects and their inactive children across loaded scenes
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in transforms)
                {
                    if (t != null && t.gameObject != null && t.gameObject.name == objectName)
                    {
                        return t.gameObject;
                    }
                }
            }
        }

        return null;
    }

    private void AutoLocatePanels()
    {
        if (colorPanel == null) colorPanel = GameObject.Find("ColorPanel");
        if (rimPanel == null) rimPanel = GameObject.Find("RimPanel");
        if (texturePanel == null) texturePanel = GameObject.Find("TexturePanel");
        if (carInfoPanel == null) carInfoPanel = GameObject.Find("CarInfoPanel");
        if (spoilerPanel == null) spoilerPanel = GameObject.Find("SpoilerPanel");
        if (frontBumperPanel == null) frontBumperPanel = GameObject.Find("FrontBumperPanel");
        if (rearBumperPanel == null) rearBumperPanel = GameObject.Find("RearBumperPanel");
        if (interiorPanel == null) interiorPanel = FindGameObjectInScene("InteriorPanel");
    }

    public void CloseAllPanelsExcept(GameObject panelToKeepOpen)
    {
        AutoLocatePanels();

        GameObject[] fieldPanels = new GameObject[]
        {
            colorPanel,
            rimPanel,
            bodyPanel,
            texturePanel,
            spoilerPanel,
            carInfoPanel,
            frontBumperPanel,
            rearBumperPanel,
            interiorPanel
        };

        foreach (GameObject p in fieldPanels)
        {
            if (p != null && p != panelToKeepOpen)
            {
                p.SetActive(false);
            }
        }

        string[] allPanelNames = new string[]
        {
            "ColorPanel", "RimPanel", "CarInfoPanel", "TexturePanel",
            "BodyPanel", "SpoilerPanel", "FrontBumperPanel", "RearBumperPanel",
            "InteriorPanel", "RearDiffuserPanel", "SideSkirtsPanel", "HoodPanel", "ExhaustPanel"
        };

        foreach (string pName in allPanelNames)
        {
            GameObject pObj = GameObject.Find(pName);
            if (pObj != null && pObj != panelToKeepOpen)
            {
                pObj.SetActive(false);
            }
        }

        if (panelToKeepOpen != interiorPanel)
        {
            if (interiorCameraController != null && interiorCameraController.IsInInteriorView)
            {
                interiorCameraController.ExitInteriorView();
            }
        }

        Debug.Log("PanelManager: Closed all panels");
        NotifyPanelStateChanged();
    }

    public void CloseAllPanels()
    {
        CloseAllPanelsExcept(null);
    }

    public void OpenColorPanel()
    {
        if (colorPanel == null) colorPanel = GameObject.Find("ColorPanel");
        if (colorPanel == null) return;

        bool currentlyOpen = colorPanel.activeSelf;
        if (currentlyOpen)
        {
            colorPanel.SetActive(false);
            Debug.Log("PanelManager: ColorPanel closed");
            NotifyPanelStateChanged();
            return;
        }

        CloseAllPanelsExcept(colorPanel);
        colorPanel.SetActive(true);
        colorPanel.transform.SetAsLastSibling();
        Debug.Log("PanelManager: ColorPanel opened");
        NotifyPanelStateChanged();
    }

    public void OpenRimPanel()
    {
        CarData car = SelectedCarSession.SelectedCar;
        if (car != null && !car.SupportsWheels) return;

        if (rimPanel == null) rimPanel = GameObject.Find("RimPanel");
        if (rimPanel == null) return;

        bool currentlyOpen = rimPanel.activeSelf;
        if (currentlyOpen)
        {
            rimPanel.SetActive(false);
            Debug.Log("PanelManager: RimPanel closed");
            NotifyPanelStateChanged();
            return;
        }

        CloseAllPanelsExcept(rimPanel);
        rimPanel.SetActive(true);
        rimPanel.transform.SetAsLastSibling();

        RimPanelController rimCtrl = UnityEngine.Object.FindAnyObjectByType<RimPanelController>();
        if (rimCtrl != null && rimCtrl.wheelStyleUI != null)
        {
            rimCtrl.wheelStyleUI.ConnectToCurrentWheelAnimator();
        }

        Debug.Log("PanelManager: RimPanel opened");
        NotifyPanelStateChanged();
    }

    public void OpenBodyPanel()
    {
        if (bodyPanel == null) bodyPanel = GameObject.Find("BodyPanel");
        if (bodyPanel == null)
        {
            OpenInfoPanel();
            return;
        }

        bool currentlyOpen = bodyPanel.activeSelf;
        if (currentlyOpen)
        {
            bodyPanel.SetActive(false);
            Debug.Log("PanelManager: BodyPanel closed");
            NotifyPanelStateChanged();
            return;
        }

        CloseAllPanelsExcept(bodyPanel);
        bodyPanel.SetActive(true);
        bodyPanel.transform.SetAsLastSibling();
        Debug.Log("PanelManager: BodyPanel opened");
        NotifyPanelStateChanged();
    }

    public void OpenInfoPanel()
    {
        // MainScene's legacy Info controller host is not the actual UI panel.
        if (carInfoPanel != null && carInfoPanel.GetComponent<CarInfoPanelController>() != null &&
            !(carInfoPanel.transform is RectTransform))
            carInfoPanel = null;

        if (carInfoPanel == null)
        {
            carInfoPanel = GameObject.Find("CarInfoPanel");
        }

        if (carInfoPanel == null)
        {
            carInfoPanel = CreateCarInfoPanelRuntime();
        }

        if (carInfoPanel == null) return;

        bool currentlyOpen = carInfoPanel.activeSelf;

        if (currentlyOpen)
        {
            // INFO IS ALREADY OPEN -> ONLY CLOSE IT.
            carInfoPanel.SetActive(false);
            Debug.Log("PanelManager: InfoPanel closed");
            NotifyPanelStateChanged();
            return;
        }

        // INFO IS CLOSED -> CLOSE OTHER PANELS FIRST, THEN OPEN INFO.
        CloseAllPanelsExcept(carInfoPanel);
        carInfoPanel.SetActive(true);
        carInfoPanel.transform.SetAsLastSibling();

        GameObject bottomMenu = GameObject.Find("BottomMenu");
        if (bottomMenu != null)
        {
            bottomMenu.transform.SetAsLastSibling();
        }

        Debug.Log("PanelManager: InfoPanel opened");
        NotifyPanelStateChanged();
    }

    public void OpenTexturePanel()
    {
        if (texturePanel == null) texturePanel = GameObject.Find("TexturePanel");
        if (texturePanel == null) return;

        bool currentlyOpen = texturePanel.activeSelf;
        if (currentlyOpen)
        {
            texturePanel.SetActive(false);
            Debug.Log("PanelManager: TexturePanel closed");
            NotifyPanelStateChanged();
            return;
        }

        CloseAllPanelsExcept(texturePanel);
        texturePanel.SetActive(true);
        texturePanel.transform.SetAsLastSibling();
        Debug.Log("PanelManager: TexturePanel opened");
        NotifyPanelStateChanged();
    }

    public void OpenSpoilerPanel()
    {
        CarData car = SelectedCarSession.SelectedCar;
        if (car != null && !car.SupportsSpoiler) return;

        if (spoilerPanel == null)
        {
            spoilerPanel = GameObject.Find("SpoilerPanel");
        }
        if (spoilerPanel == null) return;

        bool currentlyOpen = spoilerPanel.activeSelf;
        if (currentlyOpen)
        {
            spoilerPanel.SetActive(false);
            Debug.Log("PanelManager: SpoilerPanel closed");
            return;
        }

        CloseAllPanelsExcept(spoilerPanel);
        spoilerPanel.SetActive(true);
        spoilerPanel.transform.SetAsLastSibling();
        Debug.Log("PanelManager: SpoilerPanel opened");
    }

    public void OpenFrontBumperPanel()
    {
        CarData car = SelectedCarSession.SelectedCar;
        if (car != null && !car.SupportsBumpers) return;

        if (frontBumperPanel == null)
        {
            frontBumperPanel = GameObject.Find("FrontBumperPanel");
        }
        if (frontBumperPanel == null) return;

        bool currentlyOpen = frontBumperPanel.activeSelf;
        if (currentlyOpen)
        {
            frontBumperPanel.SetActive(false);
            Debug.Log("PanelManager: FrontBumperPanel closed");
            return;
        }

        CloseAllPanelsExcept(frontBumperPanel);
        frontBumperPanel.SetActive(true);
        frontBumperPanel.transform.SetAsLastSibling();
        Debug.Log("PanelManager: FrontBumperPanel opened");
    }

    public void BindInteriorPanelColorButtons()
    {
        if (interiorPanel == null) interiorPanel = FindGameObjectInScene("InteriorPanel");
        if (interiorPanel == null) return;

        if (interiorColorChanger == null)
        {
            interiorColorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
        }
        if (interiorColorChanger == null)
        {
            interiorColorChanger = interiorPanel.GetComponent<CarInteriorColorChanger>();
            if (interiorColorChanger == null)
            {
                interiorColorChanger = interiorPanel.AddComponent<CarInteriorColorChanger>();
            }
        }
        interiorColorChanger.interiorPanel = interiorPanel;
        interiorColorChanger.BindButtonsInPanel(interiorPanel);

        // Setup Interior Category buttons (Seats, Dashboard, Door Panels, Steering, Accents)
        CarInteriorMaterialController matCtrl = CarInteriorMaterialController.GetOrCreateActiveInstance();
        if (matCtrl != null)
        {
            matCtrl.SetupCategoryUI(interiorPanel);
            if (interiorColorChanger != null)
            {
                interiorColorChanger.materialController = matCtrl;
            }
        }

        // Setup Interior Material Style buttons (Leather, Alcantara, Carbon Fiber, Brushed Metal, Gloss Black)
        CarInteriorMaterialStyleController styleCtrl = CarInteriorMaterialStyleController.GetOrCreateActiveInstance();
        if (styleCtrl != null)
        {
            styleCtrl.SetupStyleUI(interiorPanel);
            styleCtrl.materialController = matCtrl;
            styleCtrl.colorChanger = interiorColorChanger;
        }
    }

    public CarInteriorCameraController GetOrAddInteriorCameraController()
    {
        if (interiorCameraController != null && interiorCameraController.gameObject.activeInHierarchy)
        {
            return interiorCameraController;
        }

        interiorCameraController = CarInteriorCameraController.GetOrCreateActiveInstance();
        return interiorCameraController;
    }

    public void OpenInteriorPanel()
    {
        CarData car = SelectedCarSession.SelectedCar;
        if (car != null && !car.SupportsInterior) return;

        if (interiorPanel == null) interiorPanel = FindGameObjectInScene("InteriorPanel");
        if (interiorPanel == null) return;

        bool currentlyOpen = interiorPanel.activeSelf;
        if (currentlyOpen)
        {
            interiorPanel.SetActive(false);
            CarInteriorCameraController camCtrl = GetOrAddInteriorCameraController();
            if (camCtrl != null) camCtrl.ExitInteriorView();
            Debug.Log("PanelManager: InteriorPanel closed");
            NotifyPanelStateChanged();
            return;
        }

        BindInteriorPanelColorButtons();

        // Default category remains Seats when Interior panel opens (Requirement 13)
        CarInteriorMaterialController activeMatCtrl = CarInteriorMaterialController.GetOrCreateActiveInstance();
        if (activeMatCtrl != null)
        {
            activeMatCtrl.SelectSeats();
        }

        CarInteriorMaterialStyleController activeStyleCtrl = CarInteriorMaterialStyleController.GetOrCreateActiveInstance();
        if (activeStyleCtrl != null)
        {
            activeStyleCtrl.UpdateStyleButtonsUI();
        }

        CloseAllPanelsExcept(interiorPanel);
        interiorPanel.SetActive(true);
        interiorPanel.transform.SetAsLastSibling();

        CarInteriorCameraController interiorCam = GetOrAddInteriorCameraController();
        if (interiorCam != null) interiorCam.EnterInteriorView();

        Debug.Log("PanelManager: InteriorPanel opened");
        NotifyPanelStateChanged();
    }

    private static (string title, string body)[] VehicleFacts(string name)
    {
        // Reference specifications describe a production variant, not inferred equipment on the 3D model.
        switch (name)
        {
            case "Hyundai Elantra N":
                return new[] {
                    ("PERFORMANCE SEDAN", "The Elantra N pairs a four-door sedan body with Hyundai's N performance hardware. Look for the low front lip and raised rear wing."),
                    ("TURBO POWER", "The 2.0-litre turbocharged engine produces 280 PS in Hyundai's global specification. A broad torque band helps it accelerate out of corners."),
                    ("CHASSIS", "The integrated drive axle combines the wheel hub, bearing and drive shaft. Hyundai drew on its rally experience for this design."),
                    ("TRY IN AR", "Pair the dark carbon weave with silver rims. Walk around the rear to see how the wing changes the silhouette.") };
            case "Honda City 2017":
                return new[] {
                    ("EVERYDAY SEDAN", "The 2017 City is a four-door sedan. Its low bonnet, rising shoulder line and separate boot give it a long, tapered profile."),
                    ("PETROL OPTION", "In India the 1.5-litre i-VTEC petrol engine produced 119 PS and 145 Nm. Buyers could choose a five-speed manual or a CVT."),
                    ("DIESEL OPTION", "Honda also offered a 1.5-litre i-DTEC diesel with 100 PS. Engine and equipment choices varied by market."),
                    ("TRY IN AR", "Compare the woven carbon and grey forged finishes across the bonnet. Keep the same rims to see how the surface changes.") };
            case "Hyundai Creta":
                return new[] {
                    ("COMPACT SUV", "The Creta combines a tall cabin with a compact footprint. The upright front end and pronounced wheel arches give it a distinctive stance."),
                    ("ENGINE RANGE", "In India, Creta options include 1.5-litre petrol, diesel and turbo-petrol engines. The turbo-petrol version delivers 160 PS."),
                    ("TRANSMISSIONS", "Depending on the engine, choices include a manual, an iVT, a six-speed automatic or a seven-speed dual-clutch transmission."),
                    ("TRY IN AR", "View the car from the side and compare light and dark wheels against the arch trim. Then enter the cabin to match the seat and door colours.") };
            case "Mahindra Scorpio N":
                return new[] {
                    ("LADDER-FRAME SUV", "The Scorpio N uses a body-on-frame layout. Its high bonnet and tall, upright cabin give it a commanding profile."),
                    ("POWERTRAINS", "Mahindra offers mStallion turbo-petrol and mHawk diesel engines. The petrol engine was rated at 200 PS at the Indian launch."),
                    ("FOUR-WHEEL DRIVE", "Selected diesel variants offer the 4XPLOR system. Terrain modes help adapt how power reaches the wheels on different surfaces."),
                    ("TRY IN AR", "Try grey forged carbon on the broad bonnet. Select a darker rim style and inspect all four wheels from ground level.") };
            default:
                return new[] {
                    ("MID-ENGINE SUPERCAR", "The R8 places its engine behind the two seats and ahead of the rear axle. The side intakes are a visual clue to that layout."),
                    ("V10 ENGINE", "The R8 V10 uses a naturally aspirated 5.2-litre engine. It builds power as revs rise without a turbocharger."),
                    ("QUATTRO", "The V10 performance quattro version pairs all-wheel drive with a seven-speed S tronic dual-clutch transmission. Other R8 variants differ."),
                    ("TRY IN AR", "Look at the low roof and wide rear haunches from the side. Compare titanium and matte black to see how reflections reveal the body contours.") };
        }
    }

    public GameObject CreateCarInfoPanelRuntime() => BuildInfoPanel();

    internal static GameObject BuildInfoPanel()
    {
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject panelObj = new GameObject("CarInfoPanel");
        panelObj.transform.SetParent(canvas.transform, false);

        RectTransform panelRt = panelObj.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0f);
        panelRt.anchorMax = new Vector2(0.5f, 0f);
        panelRt.pivot = new Vector2(0.5f, 0f);
        panelRt.anchoredPosition = new Vector2(0f, 220f);
        panelRt.sizeDelta = new Vector2(800f, 540f);

        Image bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.06f, 0.09f, 0.96f);

        Font fontBold = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fontBold == null) fontBold = Font.CreateDynamicFontFromOSFont("Arial", 22);

        // --- FIXED HEADER (Title & Subtitle) ---
        GameObject headerObj = new GameObject("HeaderGroup");
        headerObj.transform.SetParent(panelObj.transform, false);
        RectTransform headerRt = headerObj.AddComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 0.86f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.offsetMin = new Vector2(20f, 0f);
        headerRt.offsetMax = new Vector2(-20f, -6f);

        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(headerObj.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.45f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        Text titleTxt = titleObj.AddComponent<Text>();
        var vehicle = SelectedCarSession.SelectedCar;
        string name = vehicle ? vehicle.CarName : "Audi R8";
        titleTxt.text = name.ToUpperInvariant();
        titleTxt.font = fontBold;
        titleTxt.fontSize = 28;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = Color.white;

        GameObject subObj = new GameObject("SubtitleText");
        subObj.transform.SetParent(headerObj.transform, false);
        RectTransform subRt = subObj.AddComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0f, 0f);
        subRt.anchorMax = new Vector2(1f, 0.45f);
        subRt.offsetMin = Vector2.zero;
        subRt.offsetMax = Vector2.zero;

        Text subTxt = subObj.AddComponent<Text>();
        subTxt.text = "MODEL GUIDE  /  SPECIFICATIONS VARY BY VARIANT";
        subTxt.font = fontBold;
        subTxt.fontSize = 14;
        subTxt.fontStyle = FontStyle.Bold;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.color = new Color(0.29f, 0.60f, 0.98f, 1.0f);

        // --- SCROLLVIEW CONTAINER ---
        GameObject scrollObj = new GameObject("ScrollView");
        scrollObj.transform.SetParent(panelObj.transform, false);
        RectTransform scrollRt = scrollObj.AddComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 0.85f);
        scrollRt.offsetMin = new Vector2(20f, 15f);
        scrollRt.offsetMax = new Vector2(-20f, 0f);

        ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;

        GameObject viewportObj = new GameObject("Viewport");
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform vpRt = viewportObj.AddComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;

        Image vpImg = viewportObj.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        Mask mask = viewportObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(viewportObj.transform, false);
        RectTransform contentRt = contentObj.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup layout = contentObj.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 20);
        layout.spacing = 14f;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        scrollRect.content = contentRt;
        scrollRect.viewport = vpRt;

        foreach (var fact in VehicleFacts(name))
            CreateFeatureCard(contentObj, fontBold, fact.title, fact.body, new Color(.12f, .16f, .24f, .92f));

        panelObj.SetActive(false);
        return panelObj;
    }

    private static void CreateFeatureCard(GameObject parentContent, Font font, string cardTitle, string cardBody, Color cardBgColor)
    {
        GameObject cardObj = new GameObject(cardTitle.Replace(" ", "_"));
        cardObj.transform.SetParent(parentContent.transform, false);

        RectTransform cardRt = cardObj.AddComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(720f, 150f);

        Image bg = cardObj.AddComponent<Image>();
        bg.color = cardBgColor;

        LayoutElement le = cardObj.AddComponent<LayoutElement>();
        le.minHeight = 145f;
        le.preferredHeight = 155f;
        le.flexibleHeight = 0f;

        // Card Title Text
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(cardObj.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.72f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(16f, 0f);
        titleRt.offsetMax = new Vector2(-16f, -4f);

        Text titleTxt = titleObj.AddComponent<Text>();
        titleTxt.text = cardTitle;
        titleTxt.font = font;
        titleTxt.fontSize = 17;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleLeft;
        titleTxt.color = new Color(1.0f, 0.92f, 0.40f, 1.0f); // Premium Gold accent

        // Card Body Text
        GameObject bodyObj = new GameObject("BodyText");
        bodyObj.transform.SetParent(cardObj.transform, false);
        RectTransform bodyRt = bodyObj.AddComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0f, 0f);
        bodyRt.anchorMax = new Vector2(1f, 0.72f);
        bodyRt.offsetMin = new Vector2(16f, 6f);
        bodyRt.offsetMax = new Vector2(-16f, 0f);

        Text bodyTxt = bodyObj.AddComponent<Text>();
        bodyTxt.text = cardBody;
        bodyTxt.font = font;
        bodyTxt.fontSize = 15;
        bodyTxt.lineSpacing = 1.25f;
        bodyTxt.alignment = TextAnchor.UpperLeft;
        bodyTxt.color = Color.white;
    }
}
