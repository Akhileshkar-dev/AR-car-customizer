using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Master Automotive Configurator Showroom UI Manager:
/// - Fixed 900 x 150 bottom navigation dock anchored to bottom-center of the Canvas
/// - Standardized 60 x 60 icons with Preserve Aspect for Colors, Wheels, Texture, Capture, Reset
/// - Custom 125 x 100 icon container for Interior button while maintaining horizontal alignment
/// - Clean horizontal spacing on one row without overlap, clipping, or cutoffs
/// - Preserves actual Rim thumbnail images (STYLE 1..6) and Texture thumbnail images (Original..Brushed Alum)
/// - Restores the original 2-row layout for the Texture panel with premium dark graphite surfaces
/// - Preserves 3-row Interior Customizer and verified interior mesh isolation
/// - Zero modification to AR Foundation, car placement, movement, rotation, scaling, or button onClick callbacks
/// </summary>
public class MainSceneUIStyleManager : MonoBehaviour
{
    // ========================================================
    // Premium Automotive Color Palette
    // ========================================================
    public static readonly Color PaletteBgNearBlack       = new Color(0.043f, 0.047f, 0.063f, 0.92f); // #0B0C10 Dark Graphite Dock
    public static readonly Color PalettePanelGraphite     = new Color(0.063f, 0.071f, 0.094f, 0.96f); // #101218 Glass Panel Surface
    public static readonly Color PalettePanelBorder       = new Color(0.180f, 0.200f, 0.255f, 0.95f); // #2E3341 Subtle Bezel
    public static readonly Color PaletteCardMuted         = new Color(0.090f, 0.102f, 0.133f, 0.96f); // #171A22 Inactive Button Card
    public static readonly Color PaletteCardBorder        = new Color(0.160f, 0.180f, 0.230f, 1.00f); // #292E3B Card Border
    public static readonly Color PaletteAccentBlue        = new Color(0.184f, 0.502f, 0.929f, 1.00f); // #2F80ED Electric Blue
    public static readonly Color PaletteCardActiveBlue    = new Color(0.082f, 0.153f, 0.267f, 0.98f); // #152744 Sapphire Active Glow
    public static readonly Color PaletteCaptureCard       = new Color(0.086f, 0.125f, 0.176f, 0.96f); // #16202D Slate Cyan Card
    public static readonly Color PaletteCaptureBorder     = new Color(0.200f, 0.320f, 0.440f, 1.00f); // #335270
    public static readonly Color PaletteResetCard         = new Color(0.137f, 0.094f, 0.110f, 0.96f); // #23181C Dark Ruby Card
    public static readonly Color PaletteResetBorder       = new Color(0.320f, 0.180f, 0.210f, 1.00f); // #522E36
    public static readonly Color PaletteTextPrimary       = new Color(0.949f, 0.961f, 0.980f, 1.00f); // #F2F5FA Platinum White
    public static readonly Color PaletteTextSecondary     = new Color(0.580f, 0.639f, 0.722f, 1.00f); // #94A3B8 Muted Slate

    private static Sprite panelSprite;
    private static Sprite bottomMenuSprite;
    private static Sprite buttonMutedSprite;
    private static Sprite buttonActiveSprite;
    private static Sprite buttonCaptureSprite;
    private static Sprite buttonResetSprite;
    private static Sprite circleSwatchSprite;
    private static Sprite pillTabSprite;
    private static Sprite detectionCardSprite;

    private static readonly List<Texture2D> generatedTextures = new List<Texture2D>();

    [Header("Editor Customization Settings")]
    [Tooltip("If TRUE, runtime styling code will not overwrite manual Inspector/Editor RectTransform layout changes.")]
    public bool preserveManualLayout = false;

    // Cached UI references
    private GameObject bottomMenuObj;
    private readonly Dictionary<string, Button> bottomButtons = new Dictionary<string, Button>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Image> bottomButtonImages = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TMP_Text> bottomButtonTexts = new Dictionary<string, TMP_Text>(StringComparer.OrdinalIgnoreCase);

    private GameObject colorPanelObj;
    private GameObject rimPanelObj;
    private GameObject texturePanelObj;
    private GameObject interiorPanelObj;
    private GameObject detectionPanelObj;

    private void Awake()
    {
        // Never touch or run styling when not playing (preserves full Editor freedom)
        if (!Application.isPlaying) return;

        Scene currentScene = gameObject.scene;
        if (!currentScene.IsValid() || !currentScene.name.Equals("MainScene", StringComparison.OrdinalIgnoreCase))
        {
            Destroy(this);
            return;
        }

        InitializeProceduralSprites();
        LocateUIElements();
        if (!preserveManualLayout)
        {
            ApplyAllStyling();
        }
    }

    private void Start()
    {
        if (!Application.isPlaying) return;

        LocateUIElements();
        if (!preserveManualLayout)
        {
            ApplyAllStyling();
        }
        UpdateActiveButtonStates();
    }

    private void OnEnable()
    {
        if (!Application.isPlaying) return;

        PanelManager.OnPanelStateChanged += HandlePanelStateChanged;
        LocateUIElements();
        if (!preserveManualLayout)
        {
            ApplyAllStyling();
        }
        UpdateActiveButtonStates();
    }

    private void OnDisable()
    {
        PanelManager.OnPanelStateChanged -= HandlePanelStateChanged;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;

        // Keep active button highlights synchronized with panel toggle states
        UpdateActiveButtonStates();
    }

    private void OnDestroy()
    {
        PanelManager.OnPanelStateChanged -= HandlePanelStateChanged;
        CleanupTextures();
    }

    private void HandlePanelStateChanged()
    {
        UpdateActiveButtonStates();
    }

    // ========================================================
    // UI Discovery (Finds Active and Inactive GameObjects)
    // ========================================================

    private GameObject FindSceneObject(string name)
    {
        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        foreach (Canvas c in canvases)
        {
            if (c == null) continue;
            Transform[] transforms = c.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in transforms)
            {
                if (t != null && t.gameObject.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    return t.gameObject;
                }
            }
        }
        return GameObject.Find(name);
    }

    private static Sprite FindSpriteByName(string name)
    {
        Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (Sprite s in sprites)
        {
            if (s != null && s.name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return s;
            }
        }
        return null;
    }

    public static TMP_FontAsset FindFontAsset(string name)
    {
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (TMP_FontAsset f in fonts)
        {
            if (f != null && f.name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return f;
            }
        }
        return null;
    }

    private void LocateUIElements()
    {
        if (bottomMenuObj == null) bottomMenuObj = FindSceneObject("BottomMenu");
        if (colorPanelObj == null) colorPanelObj = FindSceneObject("ColorPanel");
        if (rimPanelObj == null) rimPanelObj = FindSceneObject("RimPanel");
        if (texturePanelObj == null) texturePanelObj = FindSceneObject("TexturePanel");
        if (interiorPanelObj == null) interiorPanelObj = FindSceneObject("InteriorPanel");
        if (detectionPanelObj == null) detectionPanelObj = FindSceneObject("DetectionPanel");

        string[] btnNames = { "ColorButton", "RimButton", "InteriorButton", "TextureButton", "CaptureButton", "ResetButton" };
        foreach (string bName in btnNames)
        {
            if (!bottomButtons.ContainsKey(bName) || bottomButtons[bName] == null)
            {
                GameObject obj = FindSceneObject(bName);
                if (obj != null)
                {
                    Button btn = obj.GetComponent<Button>();
                    Image img = obj.GetComponent<Image>();
                    TMP_Text txt = obj.GetComponentInChildren<TMP_Text>(true);

                    if (btn != null) bottomButtons[bName] = btn;
                    if (img != null) bottomButtonImages[bName] = img;
                    if (txt != null) bottomButtonTexts[bName] = txt;
                }
            }
        }
    }

    // ========================================================
    // Master Styling Application
    // ========================================================

    public void ApplyAllStyling()
    {
        StyleBottomMenu();
        StyleCustomizationPanels();
        StyleInteriorPanel();
        StyleDetectionPanel();
    }

    // ========================================================
    // Bottom Navigation Redesign
    // ========================================================

    private void StyleBottomMenu()
    {
        if (bottomMenuObj == null) bottomMenuObj = FindSceneObject("BottomMenu");
        if (bottomMenuObj == null) return;

        // 1. PART 2 — BottomMenu: WIDTH: 900, HEIGHT: 150, Bottom-center anchored
        RectTransform menuRt = bottomMenuObj.GetComponent<RectTransform>();
        if (menuRt != null)
        {
            menuRt.anchorMin = new Vector2(0.5f, 0f);
            menuRt.anchorMax = new Vector2(0.5f, 0f);
            menuRt.pivot = new Vector2(0.5f, 0f);
            menuRt.anchoredPosition = new Vector2(0f, 20f);
            menuRt.sizeDelta = new Vector2(900f, 150f);
        }

        Image menuImg = bottomMenuObj.GetComponent<Image>();
        if (menuImg != null)
        {
            menuImg.sprite = bottomMenuSprite;
            menuImg.type = Image.Type.Sliced;
            menuImg.color = Color.white;
        }

        // 2. PART 4 — Consistent horizontal spacing on one clean row across 900px
        // Centers at 140px intervals: -350, -210, -70, +70, +210, +350
        // Leaves 42px left/right margins and 24px clean gaps between 116x116 buttons
        var btnConfig = new (string Name, float X, string Label)[]
        {
            ("ColorButton",    -350f, "COLORS"),
            ("RimButton",      -210f, "WHEELS"),
            ("InteriorButton",  -70f, "INTERIOR"),
            ("TextureButton",    70f, "TEXTURE"),
            ("CaptureButton",   210f, "CAPTURE"),
            ("ResetButton",     350f, "RESET")
        };

        foreach (var cfg in btnConfig)
        {
            GameObject btnObj = FindSceneObject(cfg.Name);
            if (btnObj == null) continue;

            bool isInterior = cfg.Name.Equals("InteriorButton", StringComparison.OrdinalIgnoreCase);

            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            if (btnRt != null)
            {
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = new Vector2(cfg.X, 0f);
                btnRt.sizeDelta = new Vector2(116f, 116f);
            }

            Image btnImg = btnObj.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
            }

            // 3. PART 3 — Icon sizes: Standard = 60x60, Interior exception = 125x100
            Transform iconTr = btnObj.transform.Find("Icon");
            if (iconTr != null)
            {
                RectTransform iconRt = iconTr.GetComponent<RectTransform>();
                if (iconRt != null)
                {
                    iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                    iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                    iconRt.pivot = new Vector2(0.5f, 0.5f);
                    iconRt.anchoredPosition = isInterior ? new Vector2(0f, 16f) : new Vector2(0f, 16f);
                    iconRt.sizeDelta = isInterior ? new Vector2(125f, 100f) : new Vector2(60f, 60f);
                }

                Image iconImg = iconTr.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.preserveAspect = true;
                    if (cfg.Name.Equals("CaptureButton", StringComparison.OrdinalIgnoreCase))
                    {
                        iconImg.color = new Color(0.68f, 0.88f, 1.0f, 1f); // Cyan accent
                    }
                    else if (cfg.Name.Equals("ResetButton", StringComparison.OrdinalIgnoreCase))
                    {
                        iconImg.color = new Color(1.0f, 0.65f, 0.68f, 1f); // Coral accent
                    }
                    else
                    {
                        iconImg.color = Color.white;
                    }
                }
            }

            // Clean readable label typography
            Transform labelTr = btnObj.transform.Find("Label");
            if (labelTr != null)
            {
                RectTransform labelRt = labelTr.GetComponent<RectTransform>();
                if (labelRt != null)
                {
                    labelRt.anchorMin = new Vector2(0.5f, 0.5f);
                    labelRt.anchorMax = new Vector2(0.5f, 0.5f);
                    labelRt.pivot = new Vector2(0.5f, 0.5f);
                    labelRt.anchoredPosition = isInterior ? new Vector2(0f, -34f) : new Vector2(0f, -32f);
                    labelRt.sizeDelta = isInterior ? new Vector2(116f, 22f) : new Vector2(110f, 24f);
                }

                TMP_Text labelTxt = labelTr.GetComponent<TMP_Text>();
                if (labelTxt != null)
                {
                    labelTxt.text = cfg.Label;
                    labelTxt.fontSize = isInterior ? 12f : 12.5f;
                    labelTxt.fontStyle = FontStyles.Bold;
                    labelTxt.alignment = TextAlignmentOptions.Center;
                    labelTxt.characterSpacing = 2.0f;
                    labelTxt.color = PaletteTextPrimary;
                }
            }
        }
    }

    // ========================================================
    // Active / Selected Button State Management
    // ========================================================

    public void UpdateActiveButtonStates()
    {
        bool colorOpen = colorPanelObj != null && colorPanelObj.activeSelf;
        bool rimOpen = rimPanelObj != null && rimPanelObj.activeSelf;
        bool interiorOpen = interiorPanelObj != null && interiorPanelObj.activeSelf;
        bool textureOpen = texturePanelObj != null && texturePanelObj.activeSelf;

        ApplyButtonVisualState("ColorButton", colorOpen, buttonActiveSprite, buttonMutedSprite);
        ApplyButtonVisualState("RimButton", rimOpen, buttonActiveSprite, buttonMutedSprite);
        ApplyButtonVisualState("InteriorButton", interiorOpen, buttonActiveSprite, buttonMutedSprite);
        ApplyButtonVisualState("TextureButton", textureOpen, buttonActiveSprite, buttonMutedSprite);

        // Capture and Reset maintain distinct persistent showroom styling
        ApplyStaticButtonState("CaptureButton", buttonCaptureSprite);
        ApplyStaticButtonState("ResetButton", buttonResetSprite);
    }

    private void ApplyButtonVisualState(string buttonName, bool isSelected, Sprite activeSprite, Sprite mutedSprite)
    {
        if (bottomButtonImages.TryGetValue(buttonName, out Image img) && img != null)
        {
            Sprite targetSprite = isSelected ? activeSprite : mutedSprite;
            if (img.sprite != targetSprite)
            {
                img.sprite = targetSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            // Sync with ButtonPressFeedback resting state
            ButtonPressFeedback feedback = img.GetComponent<ButtonPressFeedback>();
            if (feedback != null)
            {
                feedback.SetRestingAppearance(targetSprite, Color.white);
            }
        }

        if (bottomButtonTexts.TryGetValue(buttonName, out TMP_Text txt) && txt != null)
        {
            txt.color = isSelected ? PaletteAccentBlue : PaletteTextPrimary;
        }
    }

    private void ApplyStaticButtonState(string buttonName, Sprite specificSprite)
    {
        if (bottomButtonImages.TryGetValue(buttonName, out Image img) && img != null)
        {
            if (img.sprite != specificSprite)
            {
                img.sprite = specificSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            ButtonPressFeedback feedback = img.GetComponent<ButtonPressFeedback>();
            if (feedback != null)
            {
                feedback.SetRestingAppearance(specificSprite, Color.white);
            }
        }
    }

    // ========================================================
    // Customization Panels Redesign
    // ========================================================

    private void StyleCustomizationPanels()
    {
        // 1. ColorPanel
        StyleSinglePanel(colorPanelObj, "EXTERIOR COLOR", new Vector2(840f, 300f), new Vector2(0f, 230f));
        StyleColorPanelSwatches();

        // 2. RimPanel
        StyleSinglePanel(rimPanelObj, "ALLOY WHEELS", new Vector2(840f, 300f), new Vector2(0f, 230f));
        StyleRimPanelButtons();

        // 3. TexturePanel (Restoring original 2-row layout with dark graphite glass panel)
        StyleSinglePanel(texturePanelObj, "SURFACE FINISH", new Vector2(820f, 310f), new Vector2(0f, 230f));
        StyleTexturePanelButtons();
    }

    private void StyleSinglePanel(GameObject panel, string titleText, Vector2 size, Vector2 pos)
    {
        if (panel == null) return;

        RectTransform rt = panel.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        Image img = panel.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        // Title typography
        Transform titleTr = panel.transform.Find("Title");
        if (titleTr != null)
        {
            RectTransform titleRt = titleTr.GetComponent<RectTransform>();
            if (titleRt != null)
            {
                titleRt.anchorMin = new Vector2(0.5f, 1f);
                titleRt.anchorMax = new Vector2(0.5f, 1f);
                titleRt.pivot = new Vector2(0.5f, 1f);
                titleRt.anchoredPosition = new Vector2(0f, -22f);
                titleRt.sizeDelta = new Vector2(size.x - 80f, 40f);
            }

            TMP_Text titleTxt = titleTr.GetComponent<TMP_Text>();
            if (titleTxt != null)
            {
                titleTxt.text = titleText;
                titleTxt.fontSize = 21f;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.characterSpacing = 4f;
                titleTxt.alignment = TextAlignmentOptions.Center;
                titleTxt.color = PaletteTextPrimary;
            }
        }
    }

    private void StyleColorPanelSwatches()
    {
        if (colorPanelObj == null) return;

        // 6 circular swatches with metallic bezel ring
        string[] swatches = { "RedButton", "BlueButton", "GreenButton", "YellowButton", "BlackButton", "WhiteButton" };
        float[] xs = { -300f, -180f, -60f, 60f, 180f, 300f };

        for (int i = 0; i < swatches.Length; i++)
        {
            Transform tr = colorPanelObj.transform.Find(swatches[i]);
            if (tr == null) continue;

            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(xs[i], -15f);
                rt.sizeDelta = new Vector2(68f, 68f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = circleSwatchSprite;
            }

            // Remove any overlapping text inside swatch
            TMP_Text txt = tr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.text = "";
            }
        }
    }

    // ========================================================
    // PART 5 & 6 — Rim / Wheels Panel Thumbnails
    // ========================================================

    private void StyleRimPanelButtons()
    {
        if (rimPanelObj == null) return;

        string[] rimBtns = { "Rim1Button", "Rim2Button", "Rim3Button", "Rim4Button", "Rim5Button", "Rim6Button" };
        float[] xs = { -300f, -180f, -60f, 60f, 180f, 300f };

        for (int i = 0; i < rimBtns.Length; i++)
        {
            Transform tr = rimPanelObj.transform.Find(rimBtns[i]);
            if (tr == null) continue;

            // Thumbnail size: 74 x 74 centered at Y = 10
            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(xs[i], 10f);
                rt.sizeDelta = new Vector2(74f, 74f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                // CRITICAL FIX: Preserve actual rim thumbnail sprite!
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;

                // Safety fallback if sprite was unassigned
                if (img.sprite == null)
                {
                    img.sprite = FindSpriteByName($"STYLE {i + 1}");
                }
            }

            // Label "STYLE 1" .. "STYLE 6" positioned clearly below the thumbnail
            Transform labelTr = tr.Find("Text (TMP)");
            if (labelTr == null)
            {
                TMP_Text childTxt = tr.GetComponentInChildren<TMP_Text>(true);
                if (childTxt != null) labelTr = childTxt.transform;
            }

            if (labelTr != null)
            {
                RectTransform labelRt = labelTr.GetComponent<RectTransform>();
                if (labelRt != null)
                {
                    labelRt.anchorMin = new Vector2(0.5f, 0.5f);
                    labelRt.anchorMax = new Vector2(0.5f, 0.5f);
                    labelRt.pivot = new Vector2(0.5f, 0.5f);
                    labelRt.anchoredPosition = new Vector2(0f, -50f);
                    labelRt.sizeDelta = new Vector2(100f, 24f);
                }

                TMP_Text txt = labelTr.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.text = $"STYLE {i + 1}";
                    txt.fontSize = 12f;
                    txt.fontStyle = FontStyles.Bold;
                    txt.alignment = TextAlignmentOptions.Center;
                    txt.color = PaletteTextPrimary;
                }
            }
        }
    }

    // ========================================================
    // PART 7 — Texture Panel: Restoring Original 2-Row Layout
    // ========================================================

    private void StyleTexturePanelButtons()
    {
        if (texturePanelObj == null) return;

        // Original 2-row layout from previous working version
        var textures = new (string Name, float X, float Y, string Label, string ResourceName)[]
        {
            ("OriginalButton",        -220f,  40f, "ORIGINAL",       "icon_original"),
            ("CarbonButton",             0f,  40f, "CARBON",         "icon_carbon"),
            ("TitaniumButton",         220f,  40f, "TITANIUM",       "icon_titanium"),
            ("ForgedCarbonButton",    -220f, -70f, "FORGED CARBON",  "icon_forged_carbon"),
            ("MatteBlackButton",         0f, -70f, "MATTE BLACK",    "icon_matte_black"),
            ("BrushedAluminumButton",  220f, -70f, "BRUSHED ALUM",   "icon_brushed_aluminium")
        };

        foreach (var t in textures)
        {
            Transform tr = texturePanelObj.transform.Find(t.Name);
            if (tr == null) continue;

            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(t.X, t.Y);
                rt.sizeDelta = new Vector2(76f, 76f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                // CRITICAL FIX: Preserve actual texture thumbnail sprite!
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;

                // Safety fallback if sprite was unassigned
                if (img.sprite == null)
                {
                    img.sprite = Resources.Load<Sprite>($"CarTextures/Icons/{t.ResourceName}");
                }
            }

            // Label positioned below thumbnail
            Transform labelTr = tr.Find("Text (TMP)");
            if (labelTr == null)
            {
                TMP_Text childTxt = tr.GetComponentInChildren<TMP_Text>(true);
                if (childTxt != null) labelTr = childTxt.transform;
            }

            if (labelTr != null)
            {
                RectTransform labelRt = labelTr.GetComponent<RectTransform>();
                if (labelRt != null)
                {
                    labelRt.anchorMin = new Vector2(0.5f, 0.5f);
                    labelRt.anchorMax = new Vector2(0.5f, 0.5f);
                    labelRt.pivot = new Vector2(0.5f, 0.5f);
                    labelRt.anchoredPosition = new Vector2(0f, -48f);
                    labelRt.sizeDelta = new Vector2(110f, 22f);
                }

                TMP_Text txt = labelTr.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.text = t.Label;
                    txt.fontSize = 11f;
                    txt.fontStyle = FontStyles.Bold;
                    txt.alignment = TextAlignmentOptions.Center;
                    txt.color = PaletteTextPrimary;
                }
            }
        }
    }

    // ========================================================
    // PART 9 — Interior Panel (Preserving 3-Row Structure & Mesh Isolation)
    // ========================================================

    private void StyleInteriorPanel()
    {
        if (interiorPanelObj == null) interiorPanelObj = FindSceneObject("InteriorPanel");
        if (interiorPanelObj == null) return;

        // Panel Surface
        StyleSinglePanel(interiorPanelObj, "INTERIOR CUSTOMIZER", new Vector2(950f, 340f), new Vector2(0f, 230f));

        // Row 1: Category Pill Tabs (Y = +68)
        string[] cats = { "SeatsButton", "DashboardButton", "DoorPanelsButton", "SteeringButton", "AccentsButton" };
        float[] catXs = { -316f, -158f, 0f, 158f, 316f };
        for (int i = 0; i < cats.Length; i++)
        {
            Transform tr = interiorPanelObj.transform.Find(cats[i]);
            if (tr == null) continue;

            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(catXs[i], 68f);
                rt.sizeDelta = new Vector2(148f, 36f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = pillTabSprite;
                img.type = Image.Type.Sliced;
            }
        }

        // Row 2: Material Styles Pill Buttons (Y = +14)
        string[] styles = { "LeatherButton", "AlcantaraButton", "CarbonFiberButton", "BrushedMetalButton", "GlossBlackButton" };
        float[] styleXs = { -316f, -158f, 0f, 158f, 316f };
        for (int i = 0; i < styles.Length; i++)
        {
            Transform tr = interiorPanelObj.transform.Find(styles[i]);
            if (tr == null) continue;

            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(styleXs[i], 14f);
                rt.sizeDelta = new Vector2(148f, 36f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = pillTabSprite;
                img.type = Image.Type.Sliced;
            }
        }

        // Row 3: Color Swatches with Metallic Bezel (Y = -62)
        string[] swatches = { "RedButton", "BlueButton", "GreenButton", "YellowButton", "BlackButton", "WhiteButton" };
        float[] swatchXs = { -275f, -165f, -55f, 55f, 165f, 275f };
        for (int i = 0; i < swatches.Length; i++)
        {
            Transform tr = interiorPanelObj.transform.Find(swatches[i]);
            if (tr == null) continue;

            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(swatchXs[i], -62f);
                rt.sizeDelta = new Vector2(54f, 54f);
            }

            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = circleSwatchSprite;
            }

            TMP_Text txt = tr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.text = "";
            }
        }
    }

    // ========================================================
    // AR Plane Detection & Tap-To-Place Instruction UI Styling
    // ========================================================

    private void StyleDetectionPanel()
    {
        if (detectionPanelObj == null) detectionPanelObj = FindSceneObject("DetectionPanel");
        if (detectionPanelObj == null) return;

        // 1. Detection Panel Card: Anchored top-center, compact floating card
        RectTransform panelRt = detectionPanelObj.GetComponent<RectTransform>();
        if (panelRt != null)
        {
            panelRt.anchorMin = new Vector2(0.5f, 1f);
            panelRt.anchorMax = new Vector2(0.5f, 1f);
            panelRt.pivot = new Vector2(0.5f, 1f);
            panelRt.anchoredPosition = new Vector2(0f, -80f);
            panelRt.sizeDelta = new Vector2(720f, 165f);
        }

        Image panelImg = detectionPanelObj.GetComponent<Image>();
        if (panelImg != null)
        {
            panelImg.sprite = detectionCardSprite;
            panelImg.type = Image.Type.Sliced;
            panelImg.color = Color.white;
        }

        // 2. Instruction Text: TextMeshPro styling matching automotive design language
        Transform textTr = detectionPanelObj.transform.Find("InstructionText");
        if (textTr == null)
        {
            TMP_Text childTxt = detectionPanelObj.GetComponentInChildren<TMP_Text>(true);
            if (childTxt != null) textTr = childTxt.transform;
        }

        if (textTr != null)
        {
            RectTransform textRt = textTr.GetComponent<RectTransform>();
            if (textRt != null)
            {
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.pivot = new Vector2(0.5f, 0.5f);
                textRt.anchoredPosition = Vector2.zero;
                textRt.offsetMin = new Vector2(28f, 14f);
                textRt.offsetMax = new Vector2(-28f, -14f);
            }

            TMP_Text tmp = textTr.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                // Assign Roboto-Bold SDF font asset from project
                TMP_FontAsset robotoFont = FindFontAsset("Roboto-Bold SDF");
                if (robotoFont != null)
                {
                    tmp.font = robotoFont;
                }

                tmp.fontSize = 40f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = PaletteTextPrimary;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.lineSpacing = 8f;
                tmp.characterSpacing = 1.0f;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
        }
    }

    // ========================================================
    // Procedural Rounded 9-Slice Sprite Generator
    // ========================================================

    private static void InitializeProceduralSprites()
    {
        if (panelSprite != null && panelSprite.texture != null) return;

        panelSprite = CreateRoundedRectSprite(96, 96, 24, PalettePanelGraphite, PalettePanelBorder, 1.5f);
        bottomMenuSprite = CreateRoundedRectSprite(96, 96, 28, PaletteBgNearBlack, PalettePanelBorder, 1.5f);
        buttonMutedSprite = CreateRoundedRectSprite(64, 64, 18, PaletteCardMuted, PaletteCardBorder, 1.5f);
        buttonActiveSprite = CreateRoundedRectSprite(64, 64, 18, PaletteCardActiveBlue, PaletteAccentBlue, 2.5f);
        buttonCaptureSprite = CreateRoundedRectSprite(64, 64, 18, PaletteCaptureCard, PaletteCaptureBorder, 1.5f);
        buttonResetSprite = CreateRoundedRectSprite(64, 64, 18, PaletteResetCard, PaletteResetBorder, 1.5f);
        circleSwatchSprite = CreateCircleSwatchSprite(64, 2f);
        pillTabSprite = CreateRoundedRectSprite(64, 64, 14, PaletteCardMuted, PaletteCardBorder, 1.5f);
        detectionCardSprite = CreateRoundedRectSprite(96, 96, 26, PalettePanelGraphite, PalettePanelBorder, 1.5f);
    }

    private static Sprite CreateRoundedRectSprite(int w, int h, int radius, Color fill, Color border, float borderWidth)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[w * h];
        float r = radius;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = 0f;
                float dy = 0f;

                if (x < r) dx = r - x;
                else if (x >= w - r) dx = x - (w - r - 1);

                if (y < r) dy = r - y;
                else if (y >= h - r) dy = y - (h - r - 1);

                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > r + 1f)
                {
                    pixels[y * w + x] = Color.clear;
                }
                else if (dist > r)
                {
                    float alpha = 1f - (dist - r);
                    Color c = border;
                    c.a *= alpha;
                    pixels[y * w + x] = c;
                }
                else if (dist >= r - borderWidth)
                {
                    pixels[y * w + x] = border;
                }
                else
                {
                    pixels[y * w + x] = fill;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        generatedTextures.Add(tex);

        Vector4 borders = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borders);
    }

    private static Sprite CreateCircleSwatchSprite(int size, float borderWidth)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center - 1f;
        Color borderColor = new Color(0.38f, 0.44f, 0.54f, 0.95f); // Subtle metallic bezel

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist > radius + 1f)
                {
                    pixels[y * size + x] = Color.clear;
                }
                else if (dist > radius)
                {
                    float a = 1f - (dist - radius);
                    Color c = borderColor;
                    c.a *= a;
                    pixels[y * size + x] = c;
                }
                else if (dist >= radius - borderWidth)
                {
                    pixels[y * size + x] = borderColor;
                }
                else
                {
                    pixels[y * size + x] = Color.white; // Multiplies with Image.color cleanly
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        generatedTextures.Add(tex);

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static void CleanupTextures()
    {
        foreach (Texture2D tex in generatedTextures)
        {
            if (tex != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(tex);
                }
                else
                {
                    DestroyImmediate(tex);
                }
            }
        }
        generatedTextures.Clear();

        panelSprite = null;
        bottomMenuSprite = null;
        buttonMutedSprite = null;
        buttonActiveSprite = null;
        buttonCaptureSprite = null;
        buttonResetSprite = null;
        circleSwatchSprite = null;
        pillTabSprite = null;
        detectionCardSprite = null;
    }

    // ========================================================
    // Automatic Scene Attachment (MainScene Only - IntroScene Strictly Untouched)
    // ========================================================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoRegisterStyleManager()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        Scene currentScene = SceneManager.GetActiveScene();
        if (!currentScene.IsValid() || !currentScene.name.Equals("MainScene", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        EnsureStyleManagerActive();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!scene.IsValid() || !scene.name.Equals("MainScene", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        EnsureStyleManagerActive();
    }

    public static MainSceneUIStyleManager EnsureStyleManagerActive()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        if (!currentScene.IsValid() || !currentScene.name.Equals("MainScene", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return null;

        if (!canvas.gameObject.scene.name.Equals("MainScene", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        MainSceneUIStyleManager manager = canvas.GetComponent<MainSceneUIStyleManager>();
        if (manager == null)
        {
            manager = canvas.gameObject.AddComponent<MainSceneUIStyleManager>();
        }
        return manager;
    }
}
