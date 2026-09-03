#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class IntroSceneBuilder
{
    private const string INTRO_SCENE_PATH = "Assets/Scenes/IntroScene.unity";
    private const string TARGET_MAIN_SCENE_DEFAULT = "MainScene";

    static IntroSceneBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(INTRO_SCENE_PATH))
            {
                BuildIntroScene();
            }
        };
    }

    [MenuItem("AR Customizer/Build Intro Scene")]
    public static void BuildIntroScene()
    {
        Debug.Log("IntroSceneBuilder: Building Premium Intro Scene with TextMeshPro Typography...");

        // 1. Identify Target Main Menu Scene Safely
        string targetMainSceneName = DetectTargetMainMenuScene();
        Debug.Log($"IntroSceneBuilder: Target Main Menu Scene determined as '{targetMainSceneName}'");

        // 2. Identify App Logo Sprite
        Sprite appLogoSprite = DetectAppLogoSprite();
        if (appLogoSprite != null)
        {
            Debug.Log($"IntroSceneBuilder: Found App Logo Sprite '{AssetDatabase.GetAssetPath(appLogoSprite)}'");
        }

        // 3. Resolve Premium TMP Font Asset
        TMP_FontAsset premiumFont = DetectTMPFontAsset();
        if (premiumFont != null)
        {
            Debug.Log($"IntroSceneBuilder: Using Premium TMP Font Asset '{premiumFont.name}'");
        }
        else
        {
            Debug.LogWarning("IntroSceneBuilder: No custom TMP font asset found; using TMPro default font.");
        }

        // 4. Create New Empty Scene
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 5. Create Dedicated Clean Intro Camera (No 3D lighting, no 3D car)
        GameObject cameraObj = new GameObject("IntroCamera");
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.039f, 0.039f, 0.047f, 1f); // #0A0A0C luxury dark automotive black
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cameraObj.tag = "MainCamera";
        cameraObj.transform.position = new Vector3(0f, 0f, -10f);
        cameraObj.transform.rotation = Quaternion.identity;

        cameraObj.AddComponent<AudioListener>();

        // 6. Create Canvas UI
        GameObject canvasObj = new GameObject("IntroCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 6a. Dark Background
        GameObject bgObj = CreateUIElement("DarkBackground", canvasObj.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.039f, 0.039f, 0.047f, 1f); // #0A0A0C

        // 6b. Center Container (Visually Centered Layout)
        GameObject centerObj = CreateUIElement("CenterContainer", canvasObj.transform);
        RectTransform centerRect = centerObj.GetComponent<RectTransform>();
        centerRect.anchorMin = new Vector2(0.5f, 0.5f);
        centerRect.anchorMax = new Vector2(0.5f, 0.5f);
        centerRect.pivot = new Vector2(0.5f, 0.5f);
        centerRect.anchoredPosition = Vector2.zero;
        centerRect.sizeDelta = new Vector2(900f, 750f);

        // Controller Root Object
        GameObject controllerObj = new GameObject("IntroSceneController");
        IntroSceneController controller = controllerObj.AddComponent<IntroSceneController>();
        controller.targetMainMenuScene = targetMainSceneName;

        // 6c. Title Group ("AR CAR CUSTOMIZER" - TextMeshProUGUI)
        GameObject titleObj = CreateUIElement("Title", centerObj.transform);
        CanvasGroup titleGroup = titleObj.AddComponent<CanvasGroup>();
        controller.titleGroup = titleGroup;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 180f);
        titleRect.sizeDelta = new Vector2(950f, 70f);

        TextMeshProUGUI titleTMP = titleObj.AddComponent<TextMeshProUGUI>();
        if (premiumFont != null) titleTMP.font = premiumFont;
        titleTMP.text = "AR CAR CUSTOMIZER";
        titleTMP.fontSize = 42;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.characterSpacing = 4f; // Premium letter spacing
        titleTMP.color = new Color(0.96f, 0.96f, 0.98f, 1f);
        controller.titleTMP = titleTMP;

        // 6d. Subtitle Group ("EXPERIENCE YOUR CAR. YOUR WAY." - TextMeshProUGUI)
        GameObject subtitleObj = CreateUIElement("Subtitle", centerObj.transform);
        CanvasGroup subtitleGroup = subtitleObj.AddComponent<CanvasGroup>();
        controller.subtitleGroup = subtitleGroup;
        RectTransform subRect = subtitleObj.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.5f);
        subRect.anchorMax = new Vector2(0.5f, 0.5f);
        subRect.pivot = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = new Vector2(0f, 125f);
        subRect.sizeDelta = new Vector2(950f, 40f);

        TextMeshProUGUI subTMP = subtitleObj.AddComponent<TextMeshProUGUI>();
        if (premiumFont != null) subTMP.font = premiumFont;
        subTMP.text = "EXPERIENCE YOUR CAR. YOUR WAY.";
        subTMP.fontSize = 17;
        subTMP.fontStyle = FontStyles.Normal;
        subTMP.alignment = TextAlignmentOptions.Center;
        subTMP.characterSpacing = 8f; // Elegant wide character spacing
        subTMP.color = new Color(0.62f, 0.62f, 0.67f, 1f); // Refined metallic silver
        controller.subtitleTMP = subTMP;

        // 6e. App Logo (Style 3 Champagne-Gold Shield & Sports-Car Emblem)
        GameObject logoObj = CreateUIElement("AppLogo", centerObj.transform);
        CanvasGroup logoGroup = logoObj.AddComponent<CanvasGroup>();
        controller.appLogoGroup = logoGroup;
        RectTransform logoRect = logoObj.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.5f, 0.5f);
        logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = new Vector2(0f, -10f);
        logoRect.sizeDelta = new Vector2(170f, 135f);
        controller.appLogoTransform = logoRect;

        Image logoImg = logoObj.AddComponent<Image>();
        logoImg.preserveAspect = true;
        if (appLogoSprite != null)
        {
            logoImg.sprite = appLogoSprite;
            logoImg.color = Color.white;
        }
        else
        {
            logoImg.color = new Color(0.839f, 0.710f, 0.416f, 0.95f); // Champagne gold fallback
        }

        // 6f. Status Text Group ("PREPARING EXPERIENCE..." - TextMeshProUGUI)
        GameObject statusObj = CreateUIElement("StatusText", centerObj.transform);
        CanvasGroup statusGroup = statusObj.AddComponent<CanvasGroup>();
        controller.statusGroup = statusGroup;
        RectTransform statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0.5f);
        statusRect.anchorMax = new Vector2(0.5f, 0.5f);
        statusRect.pivot = new Vector2(0.5f, 0.5f);
        statusRect.anchoredPosition = new Vector2(0f, -135f);
        statusRect.sizeDelta = new Vector2(650f, 35f);

        TextMeshProUGUI statusTMP = statusObj.AddComponent<TextMeshProUGUI>();
        if (premiumFont != null) statusTMP.font = premiumFont;
        statusTMP.text = "PREPARING EXPERIENCE...";
        statusTMP.fontSize = 15;
        statusTMP.alignment = TextAlignmentOptions.Center;
        statusTMP.characterSpacing = 6f;
        statusTMP.color = new Color(0.42f, 0.42f, 0.48f, 1f); // Subtle grey
        controller.statusTMP = statusTMP;

        // 6g. Progress Line Track & Fill (Champagne Gold Accent)
        GameObject progressTrack = CreateUIElement("ProgressLineTrack", centerObj.transform);
        CanvasGroup progressGroup = progressTrack.AddComponent<CanvasGroup>();
        controller.progressGroup = progressGroup;
        RectTransform progRect = progressTrack.GetComponent<RectTransform>();
        progRect.anchorMin = new Vector2(0.5f, 0.5f);
        progRect.anchorMax = new Vector2(0.5f, 0.5f);
        progRect.pivot = new Vector2(0.5f, 0.5f);
        progRect.anchoredPosition = new Vector2(0f, -170f);
        progRect.sizeDelta = new Vector2(300f, 2.5f);

        Image trackImg = progressTrack.AddComponent<Image>();
        trackImg.color = new Color(0.12f, 0.12f, 0.15f, 0.8f);

        // Fill (Champagne gold #D6B56A)
        GameObject progFillObj = CreateUIElement("ProgressLineFill", progressTrack.transform);
        RectTransform fillRect = progFillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.5f);
        fillRect.anchorMax = new Vector2(0f, 0.5f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.sizeDelta = new Vector2(0f, 2.5f);
        fillRect.anchoredPosition = Vector2.zero;

        Image fillImg = progFillObj.AddComponent<Image>();
        fillImg.color = new Color(0.839f, 0.710f, 0.416f, 0.95f); // #D6B56A Champagne Gold
        controller.progressBarFill = fillRect;
        controller.targetProgressBarWidth = 300f;

        // 6h. Skip Button (Subtle in upper-right corner - TextMeshProUGUI)
        GameObject skipBtnObj = CreateUIElement("SkipButton", canvasObj.transform);
        CanvasGroup skipGroup = skipBtnObj.AddComponent<CanvasGroup>();
        controller.skipButtonGroup = skipGroup;
        RectTransform skipRect = skipBtnObj.GetComponent<RectTransform>();
        skipRect.anchorMin = new Vector2(1f, 1f);
        skipRect.anchorMax = new Vector2(1f, 1f);
        skipRect.pivot = new Vector2(1f, 1f);
        skipRect.anchoredPosition = new Vector2(-40f, -50f);
        skipRect.sizeDelta = new Vector2(120f, 45f);

        Button skipBtn = skipBtnObj.AddComponent<Button>();
        controller.skipButton = skipBtn;

        GameObject skipTextObj = CreateUIElement("SkipText", skipBtnObj.transform);
        RectTransform skipTextRect = skipTextObj.GetComponent<RectTransform>();
        skipTextRect.anchorMin = Vector2.zero;
        skipTextRect.anchorMax = Vector2.one;
        skipTextRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI skipTMP = skipTextObj.AddComponent<TextMeshProUGUI>();
        if (premiumFont != null) skipTMP.font = premiumFont;
        skipTMP.text = "SKIP";
        skipTMP.fontSize = 17;
        skipTMP.alignment = TextAlignmentOptions.Center;
        skipTMP.characterSpacing = 4f;
        skipTMP.color = new Color(0.55f, 0.55f, 0.60f, 0.75f);

        // 6i. Fullscreen Fade Overlay
        GameObject overlayObj = CreateUIElement("FadeOverlay", canvasObj.transform);
        CanvasGroup overlayGroup = overlayObj.AddComponent<CanvasGroup>();
        overlayGroup.alpha = 1f;
        overlayGroup.blocksRaycasts = true;
        controller.screenFadeOverlay = overlayGroup;

        RectTransform overlayRect = overlayObj.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.sizeDelta = Vector2.zero;

        Image overlayImg = overlayObj.AddComponent<Image>();
        overlayImg.color = Color.black;

        // 7. Ensure Directory Exists and Save Scene
        string sceneDir = Path.GetDirectoryName(INTRO_SCENE_PATH);
        if (!Directory.Exists(sceneDir))
        {
            Directory.CreateDirectory(sceneDir);
        }

        EditorSceneManager.SaveScene(newScene, INTRO_SCENE_PATH);
        Debug.Log($"IntroSceneBuilder: Clean IntroScene with TMP saved at '{INTRO_SCENE_PATH}'");

        // 8. Update Build Settings
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("=================================================");
        Debug.Log("IntroSceneBuilder: INTRO SCENE GENERATION COMPLETE");
        Debug.Log("=================================================");
    }

    [MenuItem("AR Customizer/Update Intro Typography")]
    public static void UpdateCurrentSceneTypography()
    {
        Debug.Log("IntroSceneBuilder: Updating open IntroScene typography directly...");

        TMP_FontAsset premiumFont = DetectTMPFontAsset();
        if (premiumFont == null)
        {
            Debug.LogError("IntroSceneBuilder: Could not find or create a suitable TMP font asset.");
            return;
        }

        // Look for Title, Subtitle, StatusText, and SkipText in currently active scene
        UpdateTextToTMP("Title", "AR CAR CUSTOMIZER", 42, FontStyles.Bold, 4f, new Color(0.96f, 0.96f, 0.98f, 1f), premiumFont);
        UpdateTextToTMP("Subtitle", "EXPERIENCE YOUR CAR. YOUR WAY.", 17, FontStyles.Normal, 8f, new Color(0.62f, 0.62f, 0.67f, 1f), premiumFont);
        UpdateTextToTMP("StatusText", "PREPARING EXPERIENCE...", 15, FontStyles.Normal, 6f, new Color(0.42f, 0.42f, 0.48f, 1f), premiumFont);
        UpdateTextToTMP("SkipText", "SKIP", 17, FontStyles.Normal, 4f, new Color(0.55f, 0.55f, 0.60f, 0.75f), premiumFont);

        // Update IntroSceneController references
        IntroSceneController controller = Object.FindAnyObjectByType<IntroSceneController>();
        if (controller != null)
        {
            GameObject titleObj = GameObject.Find("Title");
            if (titleObj != null) controller.titleTMP = titleObj.GetComponent<TextMeshProUGUI>();

            GameObject subObj = GameObject.Find("Subtitle");
            if (subObj != null) controller.subtitleTMP = subObj.GetComponent<TextMeshProUGUI>();

            GameObject statusObj = GameObject.Find("StatusText");
            if (statusObj != null) controller.statusTMP = statusObj.GetComponent<TextMeshProUGUI>();

            EditorUtility.SetDirty(controller);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"IntroSceneBuilder: Typography updated to '{premiumFont.name}' and scene saved successfully!");
    }

    private static void UpdateTextToTMP(string objectName, string textContent, float fontSize, FontStyles style, float letterSpacing, Color color, TMP_FontAsset font)
    {
        GameObject obj = GameObject.Find(objectName);
        if (obj == null) return;

        // If it had a legacy Text component, remove it
        Text legacyText = obj.GetComponent<Text>();
        if (legacyText != null)
        {
            Object.DestroyImmediate(legacyText);
        }

        // Add or get TextMeshProUGUI
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
        {
            tmp = obj.AddComponent<TextMeshProUGUI>();
        }

        tmp.font = font;
        tmp.text = textContent;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = letterSpacing;
        tmp.color = color;

        EditorUtility.SetDirty(obj);
    }

    private static TMP_FontAsset DetectTMPFontAsset()
    {
        // 1. If Orbitron SDF asset exists, use it
        string orbitronSdfPath = "Assets/UI/Intro/Orbitron SDF.asset";
        if (File.Exists(orbitronSdfPath))
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(orbitronSdfPath);
            if (asset != null) return asset;
        }

        // 2. Try loading and creating TMP_FontAsset from Orbitron.ttf
        Font orbitronFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/Intro/Orbitron.ttf");
        if (orbitronFont != null)
        {
            try
            {
                var newSdf = TMP_FontAsset.CreateFontAsset(orbitronFont);
                if (newSdf != null)
                {
                    AssetDatabase.CreateAsset(newSdf, orbitronSdfPath);
                    AssetDatabase.SaveAssets();
                    return newSdf;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"IntroSceneBuilder: Dynamic font asset creation note: {ex.Message}");
            }
        }

        // 3. Fallback to existing high-quality modern fonts already present in project
        string[] candidates = new string[]
        {
            "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset",
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset",
            "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Electronic Highway Sign SDF.asset",
            "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Oswald Bold SDF.asset"
        };

        foreach (string path in candidates)
        {
            if (File.Exists(path))
            {
                var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (asset != null) return asset;
            }
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static string DetectTargetMainMenuScene()
    {
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene scene in buildScenes)
        {
            if (scene == null || !scene.enabled) continue;
            string sceneName = Path.GetFileNameWithoutExtension(scene.path);
            if (!sceneName.Equals("IntroScene", System.StringComparison.OrdinalIgnoreCase))
            {
                return sceneName;
            }
        }

        if (File.Exists("Assets/Scenes/MainScene.unity"))
        {
            return "MainScene";
        }

        return TARGET_MAIN_SCENE_DEFAULT;
    }

    private static Sprite DetectAppLogoSprite()
    {
        string[] candidates = new string[]
        {
            "Assets/UI/Intro/ARCarCustomizer_Logo.png",
            "Assets/Resources/Intro/ARCarCustomizer_Logo.png"
        };

        foreach (string path in candidates)
        {
            if (File.Exists(path))
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) return s;
            }
        }

        return null;
    }

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();

        // Index 0: IntroScene
        scenes.Add(new EditorBuildSettingsScene(INTRO_SCENE_PATH, true));

        // Subsequent: Existing scenes
        foreach (EditorBuildSettingsScene existingScene in EditorBuildSettings.scenes)
        {
            if (existingScene == null) continue;
            if (existingScene.path.Equals(INTRO_SCENE_PATH, System.StringComparison.OrdinalIgnoreCase))
                continue;

            scenes.Add(existingScene);
        }

        bool hasMainScene = false;
        foreach (EditorBuildSettingsScene s in scenes)
        {
            if (s.path.Contains("MainScene.unity"))
            {
                hasMainScene = true;
                break;
            }
        }

        if (!hasMainScene && File.Exists("Assets/Scenes/MainScene.unity"))
        {
            scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/MainScene.unity", true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"IntroSceneBuilder: Build Settings updated with {scenes.Count} scenes. Index 0 = '{INTRO_SCENE_PATH}'");
    }

    private static GameObject CreateUIElement(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<RectTransform>();
        return obj;
    }
}
#endif
