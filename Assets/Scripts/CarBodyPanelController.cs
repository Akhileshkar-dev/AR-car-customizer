using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarBodyPanelController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject bodyPanel;
    public GameObject spoilerPanel;
    public GameObject frontBumperPanel;
    public GameObject rearBumperPanel;

    [Header("UI Thumbnail References (Optional - Auto-Discovered)")]
    public Image spoilerButtonImage;
    public Image frontBumperButtonImage;
    public Image rearDiffuserButtonImage;
    public Image sideSkirtsButtonImage;
    public Image hoodButtonImage;
    public Image exhaustButtonImage;

    [Header("Selected Option Info")]
    public string selectedBodyPart = "None";

    void Start()
    {
        SetupUIThumbnails();
        BindButtonListeners();
        AutoRepairPanelReferences();
    }

    void OnEnable()
    {
        BindButtonListeners();
        AutoRepairPanelReferences();
    }

    private void BindButtonListeners()
    {
        Button frontBtn = FindButton("FrontBumperButton");
        if (frontBtn != null)
        {
            frontBtn.onClick.RemoveListener(SelectFrontBumper);
            frontBtn.onClick.AddListener(SelectFrontBumper);
        }

        Button spoilerBtn = FindButton("SpoilerButton");
        if (spoilerBtn != null)
        {
            spoilerBtn.onClick.RemoveListener(SelectSpoiler);
            spoilerBtn.onClick.AddListener(SelectSpoiler);
        }

        Button rearBtn = FindButton("RearDiffuserButton");
        if (rearBtn != null)
        {
            rearBtn.onClick.RemoveListener(SelectRearDiffuser);
            rearBtn.onClick.AddListener(SelectRearDiffuser);
        }
    }

    private Button FindButton(string buttonName)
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

    public void AutoRepairPanelReferences()
    {
        if (bodyPanel == null)
        {
            bodyPanel = gameObject;
        }

        if (spoilerPanel == null || spoilerPanel == bodyPanel)
        {
            spoilerPanel = GameObject.Find("SpoilerPanel");
            if (spoilerPanel == null)
            {
                Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
                if (canvas != null)
                {
                    Transform t = canvas.transform.Find("SpoilerPanel");
                    if (t != null) spoilerPanel = t.gameObject;
                }
            }
        }

        if (frontBumperPanel == null || frontBumperPanel == bodyPanel)
        {
            frontBumperPanel = GameObject.Find("FrontBumperPanel");
            if (frontBumperPanel == null)
            {
                Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
                if (canvas != null)
                {
                    Transform t = canvas.transform.Find("FrontBumperPanel");
                    if (t != null) frontBumperPanel = t.gameObject;
                }
            }

            if (frontBumperPanel == null)
            {
                frontBumperPanel = CreateFrontBumperPanelRuntime();
                Debug.Log("FrontBumperPanel reference repaired automatically");
            }
        }
    }

    private void SetupUIThumbnails()
    {
        try
        {
            if (spoilerButtonImage == null) spoilerButtonImage = FindButtonImage("SpoilerButton");
            if (frontBumperButtonImage == null) frontBumperButtonImage = FindButtonImage("FrontBumperButton");
            if (rearDiffuserButtonImage == null) rearDiffuserButtonImage = FindButtonImage("RearDiffuserButton");
            if (sideSkirtsButtonImage == null) sideSkirtsButtonImage = FindButtonImage("SideSkirtsButton");
            if (hoodButtonImage == null) hoodButtonImage = FindButtonImage("HoodButton");
            if (exhaustButtonImage == null) exhaustButtonImage = FindButtonImage("ExhaustButton");

            Sprite iconSpoiler = Resources.Load<Sprite>("CarBody/Icons/icon_spoiler");
            Sprite iconFrontBumper = Resources.Load<Sprite>("CarBody/Icons/icon_front_bumper");
            Sprite iconRearDiffuser = Resources.Load<Sprite>("CarBody/Icons/icon_rear_diffuser");
            Sprite iconSideSkirts = Resources.Load<Sprite>("CarBody/Icons/icon_side_skirts");
            Sprite iconHood = Resources.Load<Sprite>("CarBody/Icons/icon_hood");
            Sprite iconExhaust = Resources.Load<Sprite>("CarBody/Icons/icon_exhaust");

            if (spoilerButtonImage != null)
            {
                if (iconSpoiler != null) spoilerButtonImage.sprite = iconSpoiler;
                spoilerButtonImage.color = Color.white;
                spoilerButtonImage.preserveAspect = true;
            }
            if (frontBumperButtonImage != null)
            {
                if (iconFrontBumper != null) frontBumperButtonImage.sprite = iconFrontBumper;
                frontBumperButtonImage.color = Color.white;
                frontBumperButtonImage.preserveAspect = true;
            }
            if (rearDiffuserButtonImage != null)
            {
                if (iconRearDiffuser != null) rearDiffuserButtonImage.sprite = iconRearDiffuser;
                rearDiffuserButtonImage.color = Color.white;
                rearDiffuserButtonImage.preserveAspect = true;
            }
            if (sideSkirtsButtonImage != null)
            {
                if (iconSideSkirts != null) sideSkirtsButtonImage.sprite = iconSideSkirts;
                sideSkirtsButtonImage.color = Color.white;
                sideSkirtsButtonImage.preserveAspect = true;
            }
            if (hoodButtonImage != null)
            {
                if (iconHood != null) hoodButtonImage.sprite = iconHood;
                hoodButtonImage.color = Color.white;
                hoodButtonImage.preserveAspect = true;
            }
            if (exhaustButtonImage != null)
            {
                if (iconExhaust != null) exhaustButtonImage.sprite = iconExhaust;
                exhaustButtonImage.color = Color.white;
                exhaustButtonImage.preserveAspect = true;
            }

            Debug.Log($"CarBodyPanelController UI Thumbnails Bound:\nSpoiler -> {(spoilerButtonImage?.sprite != null ? spoilerButtonImage.sprite.name : "null")}\nFront Bumper -> {(frontBumperButtonImage?.sprite != null ? frontBumperButtonImage.sprite.name : "null")}\nRear Diffuser -> {(rearDiffuserButtonImage?.sprite != null ? rearDiffuserButtonImage.sprite.name : "null")}\nSide Skirts -> {(sideSkirtsButtonImage?.sprite != null ? sideSkirtsButtonImage.sprite.name : "null")}\nHood -> {(hoodButtonImage?.sprite != null ? hoodButtonImage.sprite.name : "null")}\nExhaust -> {(exhaustButtonImage?.sprite != null ? exhaustButtonImage.sprite.name : "null")}");
        }
        catch (Exception e)
        {
            Debug.LogWarning("CarBodyPanelController: Thumbnail setup notice: " + e.Message);
        }
    }

    private void HighlightSelectedButton(Image selectedBtnImage)
    {
        Image[] allButtonImages = new Image[] {
            spoilerButtonImage, frontBumperButtonImage, rearDiffuserButtonImage,
            sideSkirtsButtonImage, hoodButtonImage, exhaustButtonImage
        };

        foreach (Image img in allButtonImages)
        {
            if (img == null) continue;
            if (img == selectedBtnImage)
            {
                img.color = Color.white;
                img.transform.localScale = new Vector3(1.06f, 1.06f, 1.06f);
            }
            else
            {
                img.color = new Color(0.85f, 0.85f, 0.85f, 1.0f);
                img.transform.localScale = Vector3.one;
            }
        }
    }

    private Image FindButtonImage(string buttonName)
    {
        GameObject btnObj = GameObject.Find(buttonName);
        if (btnObj != null)
        {
            return btnObj.GetComponent<Image>();
        }

        Image[] images = Resources.FindObjectsOfTypeAll<Image>();
        foreach (Image img in images)
        {
            if (img != null && img.gameObject != null && img.gameObject.name == buttonName)
            {
                return img;
            }
        }

        return null;
    }

    public void SelectSpoiler()
    {
        selectedBodyPart = "Spoiler";
        HighlightSelectedButton(spoilerButtonImage);

        AutoRepairPanelReferences();

        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            if (pm.bodyPanel == null) pm.bodyPanel = bodyPanel;
            if (pm.spoilerPanel == null) pm.spoilerPanel = spoilerPanel;
            pm.CloseAllPanelsExcept(spoilerPanel);
        }

        if (spoilerPanel != null)
        {
            spoilerPanel.SetActive(true);
            spoilerPanel.transform.SetAsLastSibling();

            CarSpoilerCustomizer spoilerCustomizer = spoilerPanel.GetComponent<CarSpoilerCustomizer>();
            if (spoilerCustomizer != null)
            {
                spoilerCustomizer.LocateAndSetupSpoilersInPlacedCar();
            }
        }

        Debug.Log("CarBodyPanelController: Opened Spoiler Style Selection Panel");
    }

    public void SelectFrontBumper()
    {
        selectedBodyPart = "Front Bumper";
        HighlightSelectedButton(frontBumperButtonImage);

        AutoRepairPanelReferences();

        if (frontBumperPanel == null)
        {
            frontBumperPanel = GameObject.Find("FrontBumperPanel");
        }

        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            if (pm.bodyPanel == null) pm.bodyPanel = bodyPanel;
            if (pm.frontBumperPanel == null) pm.frontBumperPanel = frontBumperPanel;
            pm.CloseAllPanelsExcept(frontBumperPanel);
        }

        if (frontBumperPanel != null)
        {
            frontBumperPanel.SetActive(true);
            frontBumperPanel.transform.SetAsLastSibling();

            CarFrontBumperCustomizer frontCustomizer = frontBumperPanel.GetComponent<CarFrontBumperCustomizer>();
            if (frontCustomizer != null)
            {
                frontCustomizer.LocateAndSetupBumperInPlacedCar();
            }
        }

        Debug.Log("CarBodyPanelController: Front Bumper panel opened successfully");
    }

    public void SelectRearDiffuser()
    {
        selectedBodyPart = "RearDiffuser";
        HighlightSelectedButton(rearDiffuserButtonImage);

        AutoRepairPanelReferences();

        if (rearBumperPanel == null)
        {
            rearBumperPanel = GameObject.Find("RearBumperPanel");
        }

        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            if (pm.bodyPanel == null) pm.bodyPanel = bodyPanel;
            if (pm.rearBumperPanel == null) pm.rearBumperPanel = rearBumperPanel;
            pm.CloseAllPanelsExcept(rearBumperPanel);
        }

        if (rearBumperPanel != null)
        {
            rearBumperPanel.SetActive(true);
            rearBumperPanel.transform.SetAsLastSibling();

            CarRearBumperCustomizer rearCustomizer = rearBumperPanel.GetComponent<CarRearBumperCustomizer>();
            if (rearCustomizer != null)
            {
                rearCustomizer.LocateAndSetupBumperInPlacedCar();
            }
        }

        Debug.Log("CarBodyPanelController: Opened Rear Bumper Selection Panel");
    }

    public void SelectSideSkirts()
    {
        selectedBodyPart = "SideSkirts";
        HighlightSelectedButton(sideSkirtsButtonImage);
        Debug.Log("CarBodyPanelController: Selected Side Skirts (Phase 1 UI-only state)");
    }

    public void SelectHood()
    {
        selectedBodyPart = "Hood";
        HighlightSelectedButton(hoodButtonImage);
        Debug.Log("CarBodyPanelController: Selected Hood (Phase 1 UI-only state)");
    }

    public void SelectExhaust()
    {
        selectedBodyPart = "Exhaust";
        HighlightSelectedButton(exhaustButtonImage);
        Debug.Log("CarBodyPanelController: Selected Exhaust (Phase 1 UI-only state)");
    }

    private GameObject CreateFrontBumperPanelRuntime()
    {
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject panelObj = new GameObject("FrontBumperPanel");
        panelObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = panelObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 230f);
        rt.sizeDelta = new Vector2(800f, 300f);

        Image bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.12f, 0.85f);

        // Title: "Choose Front Bumper"
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(panelObj.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.72f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "Choose Front Bumper";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (titleText.font == null) titleText.font = Font.CreateDynamicFontFromOSFont("Arial", 26);
        titleText.fontSize = 26;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;

        // 3 SIMPLE TEXT-ONLY BUTTONS (STYLE 1, STYLE 2, STYLE 3) - NO IMAGE ICONS
        float[] btnX = new float[] { -220f, 0f, 220f };
        string[] btnNames = new string[] { "FrontBumperStyle1Button", "FrontBumperStyle2Button", "FrontBumperStyle3Button" };
        string[] btnLabels = new string[] { "STYLE 1", "STYLE 2", "STYLE 3" };

        Button[] styleBtns = new Button[3];
        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 22);

        for (int i = 0; i < 3; i++)
        {
            GameObject bObj = new GameObject(btnNames[i]);
            bObj.transform.SetParent(panelObj.transform, false);

            RectTransform bRt = bObj.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.38f);
            bRt.anchorMax = new Vector2(0.5f, 0.38f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(btnX[i], 0f);
            bRt.sizeDelta = new Vector2(180f, 65f);

            Image bImg = bObj.AddComponent<Image>();
            bImg.color = new Color(0.18f, 0.18f, 0.24f, 0.92f);

            Button btn = bObj.AddComponent<Button>();

            // Text Label
            GameObject labelObj = new GameObject("Text");
            labelObj.transform.SetParent(bObj.transform, false);
            RectTransform lRt = labelObj.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            Text labelText = labelObj.AddComponent<Text>();
            labelText.text = btnLabels[i];
            labelText.font = defaultFont;
            labelText.fontSize = 20;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = Color.white;

            styleBtns[i] = btn;
        }

        // Attach CarFrontBumperCustomizer
        CarFrontBumperCustomizer frontCustomizer = panelObj.AddComponent<CarFrontBumperCustomizer>();
        frontCustomizer.style1Button = styleBtns[0];
        frontCustomizer.style2Button = styleBtns[1];
        frontCustomizer.style3Button = styleBtns[2];

        panelObj.SetActive(false);
        return panelObj;
    }
}
