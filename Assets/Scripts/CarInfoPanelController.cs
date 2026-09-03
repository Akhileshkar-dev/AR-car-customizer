using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarInfoPanelController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject carInfoPanel;
    public Button infoButton;

    [Header("Panel Manager Reference")]
    public PanelManager panelManager;

    void Awake()
    {
        InitializeController();
    }

    void Start()
    {
        InitializeController();
    }

    void OnEnable()
    {
        BindInfoButton();
    }

    public void InitializeController()
    {
        if (panelManager == null)
        {
            panelManager = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        }

        AutoFindCarInfoPanel();
        BindInfoButton();
    }

    private void AutoFindCarInfoPanel()
    {
        if (panelManager != null && panelManager.carInfoPanel != null)
        {
            carInfoPanel = panelManager.carInfoPanel;
            return;
        }

        if (carInfoPanel == null)
        {
            carInfoPanel = GameObject.Find("CarInfoPanel");
        }

        if (carInfoPanel != null)
        {
            Transform textTr = carInfoPanel.transform.Find("ScrollView/Viewport/Content/InfoContentText");
            if (textTr != null)
            {
                UnityEngine.Object.Destroy(carInfoPanel);
                carInfoPanel = null;
            }
        }

        if (carInfoPanel == null && panelManager != null)
        {
            carInfoPanel = panelManager.CreateCarInfoPanelRuntime();
        }

        if (carInfoPanel == null)
        {
            carInfoPanel = CreateInfoPanelRuntime();
        }

        if (panelManager != null && panelManager.carInfoPanel == null)
        {
            panelManager.carInfoPanel = carInfoPanel;
        }
    }

    private void BindInfoButton()
    {
        if (infoButton == null) infoButton = FindButtonInScene("InfoButton");
        if (infoButton == null) infoButton = FindButtonInScene("BodyButton");

        if (infoButton != null)
        {
            if (panelManager == null) panelManager = UnityEngine.Object.FindAnyObjectByType<PanelManager>();

            infoButton.onClick.RemoveListener(OpenInfoPanel);
            infoButton.onClick.RemoveListener(ToggleInfoPanel);

            if (panelManager != null)
            {
                infoButton.onClick.RemoveListener(panelManager.OpenInfoPanel);
                infoButton.onClick.AddListener(panelManager.OpenInfoPanel);
            }
            else
            {
                infoButton.onClick.AddListener(ToggleInfoPanel);
            }

            Text btnText = infoButton.GetComponentInChildren<Text>();
            if (btnText != null && (btnText.text.Equals("Body", StringComparison.OrdinalIgnoreCase) || btnText.text.Equals("BODY", StringComparison.OrdinalIgnoreCase)))
            {
                btnText.text = "INFO";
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

    public void OpenInfoPanel()
    {
        if (panelManager != null)
        {
            panelManager.OpenInfoPanel();
            return;
        }

        ToggleInfoPanelInternal();
    }

    public void CloseInfoPanel()
    {
        if (carInfoPanel == null && panelManager != null)
        {
            carInfoPanel = panelManager.carInfoPanel;
        }

        if (carInfoPanel != null)
        {
            carInfoPanel.SetActive(false);
        }
    }

    public void ToggleInfoPanel()
    {
        if (panelManager != null)
        {
            panelManager.OpenInfoPanel();
            return;
        }

        ToggleInfoPanelInternal();
    }

    private void ToggleInfoPanelInternal()
    {
        AutoFindCarInfoPanel();
        if (carInfoPanel == null) return;

        bool currentlyOpen = carInfoPanel.activeSelf;

        if (currentlyOpen)
        {
            carInfoPanel.SetActive(false);
            Debug.Log("InfoPanel: Closed");
            return;
        }

        CloseOtherPanelsInScene();
        carInfoPanel.SetActive(true);
        carInfoPanel.transform.SetAsLastSibling();

        GameObject bottomMenu = GameObject.Find("BottomMenu");
        if (bottomMenu != null)
        {
            bottomMenu.transform.SetAsLastSibling();
        }

        Debug.Log("InfoPanel: Opened");
    }

    private void CloseOtherPanelsInScene()
    {
        string[] otherPanelNames = new string[] { "ColorPanel", "RimPanel", "TexturePanel", "SpoilerPanel", "FrontBumperPanel", "RearBumperPanel", "BodyPanel", "RearDiffuserPanel", "SideSkirtsPanel", "HoodPanel", "ExhaustPanel" };
        foreach (string pName in otherPanelNames)
        {
            GameObject pObj = GameObject.Find(pName);
            if (pObj != null) pObj.SetActive(false);
        }
    }

    public GameObject CreateInfoPanelRuntime()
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
        titleTxt.text = "AUDI R8";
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
        subTxt.text = "THE V10 SUPERCAR SPECIFICATIONS";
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
        scrollRect.scrollSensitivity = 25f;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.13f;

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

        // 6 DISTINCT HIGH-DEFINITION AUDI R8 CAR FEATURE CARDS
        CreateFeatureCard(contentObj, fontBold, "1. MID-ENGINE V10 PERFORMANCE", 
            "• Engine: 5.2-Liter Naturally Aspirated V10\n" +
            "• Maximum Power: 540–620 HP @ 8,700 RPM\n" +
            "• Max Torque: 580 Nm @ 6,500 RPM\n" +
            "• High-Revving Racing V10 Exhaust Signature", 
            new Color(0.12f, 0.16f, 0.24f, 0.92f));

        CreateFeatureCard(contentObj, fontBold, "2. QUATTRO ALL-WHEEL DRIVE & SPEED", 
            "• Transmission: 7-Speed S tronic Dual-Clutch\n" +
            "• Drivetrain: Advanced quattro All-Wheel Drive\n" +
            "• Acceleration: 0–60 MPH in 3.1 Seconds\n" +
            "• Top Speed: 206 MPH (331 km/h)", 
            new Color(0.12f, 0.20f, 0.18f, 0.92f));

        CreateFeatureCard(contentObj, fontBold, "3. CARBON MULTI-MATERIAL SPACE FRAME", 
            "• Construction: Audi Space Frame (ASF)\n" +
            "• Materials: Ultra-Lightweight Carbon Fiber & Aluminum\n" +
            "• Chassis Stiffness: 40% Increased Torsional Rigidity\n" +
            "• Motorsport Weight Distribution: Mid-Engine 44:56 Bias", 
            new Color(0.20f, 0.14f, 0.16f, 0.92f));

        CreateFeatureCard(contentObj, fontBold, "4. AUDI VIRTUAL COCKPIT & INFOTAINMENT", 
            "• Instrument Display: 12.3-inch Digital Virtual Cockpit\n" +
            "• Audio: Bang & Olufsen 13-Speaker 550W System\n" +
            "• Connectivity: Apple CarPlay, Android Auto, MMI Navigation\n" +
            "• Cabin: Driver-Focused Performance Seats in Fine Nappa Leather", 
            new Color(0.18f, 0.14f, 0.22f, 0.92f));

        CreateFeatureCard(contentObj, fontBold, "5. EVERYDAY SUPERCAR DRIVING MODES", 
            "• COMFORT Mode: Smooth suspension & everyday road absorption\n" +
            "• AUTO Mode: Intelligent adaptive throttle & gear response\n" +
            "• DYNAMIC Mode: Unrestricted track response & open V10 valves\n" +
            "• INDIVIDUAL Mode: Fully customized steering, engine & damper setup", 
            new Color(0.14f, 0.18f, 0.22f, 0.92f));

        CreateFeatureCard(contentObj, fontBold, "6. ICONIC AERODYNAMIC SUPERCAR DESIGN", 
            "• Exterior: Low-slung aggressive supercar proportions\n" +
            "• Aerodynamics: Integrated rear diffuser & functional side blades\n" +
            "• Lighting: Full LED headlights with available Audi Laser Light\n" +
            "• Note: Specifications vary by vehicle variant and model year.", 
            new Color(0.16f, 0.16f, 0.18f, 0.92f));

        panelObj.SetActive(false);
        return panelObj;
    }

    private void CreateFeatureCard(GameObject parentContent, Font font, string cardTitle, string cardBody, Color cardBgColor)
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
