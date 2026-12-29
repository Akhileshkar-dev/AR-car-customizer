using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Premium Automotive Showroom Capture System.
/// Provides a polished photo-mode experience:
///   1. Saves the visibility state of all UI elements (BottomMenu, panels, DetectionPanel)
///   2. Hides UI for a clean AR screenshot
///   3. Captures and saves to Gallery (Android) or persistent storage (Editor)
///   4. Restores exact pre-capture UI state
///   5. Shows a premium animated "PHOTO CAPTURED" notification with shutter flash
/// </summary>
public class ARCarCapture : MonoBehaviour
{
    [Header("UI References (Optional - Auto-Discovered)")]
    public Button captureButton;
    public Canvas mainCanvas;
    public GameObject toastContainer;
    public Text toastText;

    private bool isCapturing = false;
    public bool IsCapturing => isCapturing;

    // Premium notification UI (created at runtime)
    private GameObject notificationRoot;
    private CanvasGroup notificationCanvasGroup;
    private RectTransform notificationRect;

    // Shutter flash overlay
    private GameObject flashOverlay;
    private Image flashImage;

    // UI state tracking for precise save/restore
    private struct UIElementState
    {
        public GameObject gameObject;
        public bool wasActive;
    }

    void Start()
    {
        InitializeCaptureButton();
        CreatePremiumNotificationUI();
        CreateShutterFlashOverlay();
    }

    private void InitializeCaptureButton()
    {
        if (captureButton == null)
        {
            GameObject btnObj = GameObject.Find("CaptureButton");
            if (btnObj != null)
            {
                captureButton = btnObj.GetComponent<Button>();
            }
            else
            {
                Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
                foreach (Button b in allButtons)
                {
                    if (b != null && b.gameObject != null && b.gameObject.name == "CaptureButton")
                    {
                        captureButton = b;
                        break;
                    }
                }
            }
        }

        if (captureButton != null)
        {
            captureButton.onClick.RemoveListener(OnCaptureButtonClicked);
            captureButton.onClick.AddListener(OnCaptureButtonClicked);
            Debug.Log("ARCarCapture: CaptureButton successfully bound.");
        }
        else
        {
            Debug.LogWarning("ARCarCapture: CaptureButton not found in scene.");
        }

        if (mainCanvas == null)
        {
            mainCanvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        }
    }

    public void OnCaptureButtonClicked()
    {
        if (isCapturing)
        {
            Debug.Log("ARCarCapture: Capture already in progress, ignoring duplicate tap.");
            return;
        }

        StartCoroutine(PremiumCaptureRoutine());
    }

    // ================================================================
    // Premium Capture Flow
    // ================================================================

    private IEnumerator PremiumCaptureRoutine()
    {
        isCapturing = true;

        // ---- PHASE 1: Save UI visibility state ----
        List<UIElementState> savedStates = SaveUIVisibilityStates();
        Debug.Log($"ARCarCapture: Saved visibility state for {savedStates.Count} UI elements.");

        // ---- PHASE 2: Hide ALL UI for clean screenshot ----
        if (mainCanvas != null)
        {
            mainCanvas.enabled = false;
        }

        // Wait for the frame to render without UI
        yield return new WaitForEndOfFrame();

        // ---- PHASE 3: Capture the screenshot ----
        Texture2D screenshot = null;
        bool success = false;
        string savedPath = "";

        try
        {
            int width = Screen.width;
            int height = Screen.height;
            screenshot = new Texture2D(width, height, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            screenshot.Apply();

            byte[] imageBytes = screenshot.EncodeToJPG(95);

            string timeStamp = DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");
            string fileName = $"AR_Car_{timeStamp}.jpg";

#if UNITY_ANDROID && !UNITY_EDITOR
            savedPath = SaveToAndroidGallery(imageBytes, fileName);
            success = !string.IsNullOrEmpty(savedPath);
#else
            string folder = Path.Combine(Application.persistentDataPath, "Captures");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            savedPath = Path.Combine(folder, fileName);
            File.WriteAllBytes(savedPath, imageBytes);
            success = true;
            Debug.Log("ARCarCapture [Editor Test]: Saved screenshot to " + savedPath);
#endif
        }
        catch (Exception ex)
        {
            Debug.LogError("ARCarCapture Exception: " + ex.Message + "\n" + ex.StackTrace);
            success = false;
        }
        finally
        {
            if (screenshot != null)
            {
                Destroy(screenshot);
            }

            // ---- PHASE 4: Restore UI canvas ----
            if (mainCanvas != null)
            {
                mainCanvas.enabled = true;
            }
        }

        // ---- PHASE 5: Restore exact pre-capture UI state ----
        RestoreUIVisibilityStates(savedStates);
        Debug.Log("ARCarCapture: UI visibility state restored.");

        // ---- PHASE 6: Premium feedback ----
        if (success)
        {
            // Trigger shutter flash then notification
            StartCoroutine(ShutterFlashRoutine());
            StartCoroutine(PremiumNotificationRoutine("PHOTO CAPTURED"));
        }
        else
        {
            StartCoroutine(PremiumNotificationRoutine("UNABLE TO SAVE"));
        }

        isCapturing = false;
    }

    // ================================================================
    // UI State Save / Restore
    // ================================================================

    private List<UIElementState> SaveUIVisibilityStates()
    {
        List<UIElementState> states = new List<UIElementState>();

        // Track BottomMenu
        AddStateIfFound(states, "BottomMenu");

        // Track DetectionPanel (instruction UI)
        AddStateIfFound(states, "DetectionPanel");

        // Track all customization panels
        string[] panelNames = new string[]
        {
            "ColorPanel", "RimPanel", "TexturePanel", "InteriorPanel",
            "CarInfoPanel", "BodyPanel", "SpoilerPanel",
            "FrontBumperPanel", "RearBumperPanel",
            "RearDiffuserPanel", "SideSkirtsPanel", "HoodPanel", "ExhaustPanel"
        };

        foreach (string name in panelNames)
        {
            AddStateIfFound(states, name);
        }

        // Track the capture toast itself (should be hidden during capture)
        if (notificationRoot != null)
        {
            states.Add(new UIElementState
            {
                gameObject = notificationRoot,
                wasActive = notificationRoot.activeSelf
            });
        }

        return states;
    }

    private void AddStateIfFound(List<UIElementState> states, string objectName)
    {
        // Search active objects first
        GameObject obj = GameObject.Find(objectName);

        // Also search inactive objects via canvas hierarchy
        if (obj == null)
        {
            Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
            foreach (Canvas c in canvases)
            {
                if (c == null) continue;
                Transform[] transforms = c.GetComponentsInChildren<Transform>(true);
                foreach (Transform t in transforms)
                {
                    if (t != null && t.gameObject.name.Equals(objectName, StringComparison.OrdinalIgnoreCase))
                    {
                        obj = t.gameObject;
                        break;
                    }
                }
                if (obj != null) break;
            }
        }

        if (obj != null)
        {
            states.Add(new UIElementState
            {
                gameObject = obj,
                wasActive = obj.activeSelf
            });
        }
    }

    private void RestoreUIVisibilityStates(List<UIElementState> states)
    {
        foreach (UIElementState state in states)
        {
            if (state.gameObject != null)
            {
                state.gameObject.SetActive(state.wasActive);
            }
        }
    }

    // ================================================================
    // Android Gallery Save (Preserved Exactly)
    // ================================================================

#if UNITY_ANDROID && !UNITY_EDITOR
    private string SaveToAndroidGallery(byte[] imageBytes, string fileName)
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject contentResolver = currentActivity.Call<AndroidJavaObject>("getContentResolver"))
            using (AndroidJavaClass mediaStoreImagesMedia = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (AndroidJavaObject contentValues = new AndroidJavaObject("android.content.ContentValues"))
            {
                contentValues.Call("put", "_display_name", fileName);
                contentValues.Call("put", "mime_type", "image/jpeg");
                contentValues.Call("put", "relative_path", "Pictures/AR Car Customizer");

                AndroidJavaObject externalUri = mediaStoreImagesMedia.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                AndroidJavaObject imageUri = contentResolver.Call<AndroidJavaObject>("insert", externalUri, contentValues);

                if (imageUri != null)
                {
                    using (AndroidJavaObject outputStream = contentResolver.Call<AndroidJavaObject>("openOutputStream", imageUri))
                    {
                        outputStream.Call("write", imageBytes);
                        outputStream.Call("flush");
                        outputStream.Call("close");
                    }
                    Debug.Log("ARCarCapture [Android MediaStore]: Image successfully saved to Gallery at " + imageUri.Call<string>("toString"));
                    return imageUri.Call<string>("toString");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("ARCarCapture MediaStore failed, trying file system fallback: " + ex.Message);
        }

        // Fallback for legacy Android versions
        try
        {
            string picturesDir = Path.Combine("/sdcard/Pictures", "AR Car Customizer");
            if (!Directory.Exists(picturesDir))
            {
                Directory.CreateDirectory(picturesDir);
            }
            string fullPath = Path.Combine(picturesDir, fileName);
            File.WriteAllBytes(fullPath, imageBytes);

            // Trigger MediaScanner so Gallery discovers the file
            using (AndroidJavaClass mediaScanner = new AndroidJavaClass("android.media.MediaScannerConnection"))
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                mediaScanner.CallStatic("scanFile", currentActivity, new string[] { fullPath }, new string[] { "image/jpeg" }, null);
            }

            Debug.Log("ARCarCapture [Fallback]: Saved to " + fullPath);
            return fullPath;
        }
        catch (Exception ex)
        {
            Debug.LogError("ARCarCapture Fallback Error: " + ex.Message);
            return null;
        }
    }
#endif

    // ================================================================
    // Premium Shutter Flash Effect
    // ================================================================

    private void CreateShutterFlashOverlay()
    {
        Canvas targetCanvas = mainCanvas != null ? mainCanvas : UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (targetCanvas == null) return;

        flashOverlay = new GameObject("CaptureFlashOverlay");
        flashOverlay.transform.SetParent(targetCanvas.transform, false);

        RectTransform rt = flashOverlay.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        flashImage = flashOverlay.AddComponent<Image>();
        flashImage.color = new Color(1f, 1f, 1f, 0f);
        flashImage.raycastTarget = false;

        flashOverlay.SetActive(false);
    }

    private IEnumerator ShutterFlashRoutine()
    {
        if (flashOverlay == null || flashImage == null) yield break;

        flashOverlay.SetActive(true);
        flashOverlay.transform.SetAsLastSibling();

        // Quick flash in (0.06s)
        float flashInDuration = 0.06f;
        float elapsed = 0f;
        while (elapsed < flashInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flashInDuration);
            flashImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0f, 0.65f, t));
            yield return null;
        }

        // Quick flash out (0.25s)
        float flashOutDuration = 0.25f;
        elapsed = 0f;
        while (elapsed < flashOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flashOutDuration);
            flashImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.65f, 0f, t));
            yield return null;
        }

        flashImage.color = new Color(1f, 1f, 1f, 0f);
        flashOverlay.SetActive(false);
    }

    // ================================================================
    // Premium Notification UI
    // ================================================================

    private void CreatePremiumNotificationUI()
    {
        Canvas targetCanvas = mainCanvas != null ? mainCanvas : UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (targetCanvas == null) return;

        // Root container
        notificationRoot = new GameObject("CaptureNotificationUI");
        notificationRoot.transform.SetParent(targetCanvas.transform, false);

        notificationRect = notificationRoot.AddComponent<RectTransform>();
        notificationRect.anchorMin = new Vector2(0.5f, 0.5f);
        notificationRect.anchorMax = new Vector2(0.5f, 0.5f);
        notificationRect.pivot = new Vector2(0.5f, 0.5f);
        notificationRect.anchoredPosition = new Vector2(0f, 80f);
        notificationRect.sizeDelta = new Vector2(420f, 90f);

        notificationCanvasGroup = notificationRoot.AddComponent<CanvasGroup>();
        notificationCanvasGroup.alpha = 0f;
        notificationCanvasGroup.blocksRaycasts = false;
        notificationCanvasGroup.interactable = false;

        // Dark graphite rounded card background
        // Matches PalettePanelGraphite: Color(0.063f, 0.071f, 0.094f, 0.96f)
        Image cardBg = notificationRoot.AddComponent<Image>();
        cardBg.color = new Color(0.055f, 0.063f, 0.086f, 0.96f);
        cardBg.raycastTarget = false;

        // Electric blue accent bar on the left edge
        GameObject accentBar = new GameObject("AccentBar");
        accentBar.transform.SetParent(notificationRoot.transform, false);

        RectTransform accentRt = accentBar.AddComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0.1f);
        accentRt.anchorMax = new Vector2(0f, 0.9f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = new Vector2(16f, 0f);
        accentRt.sizeDelta = new Vector2(4f, 0f);

        Image accentImg = accentBar.AddComponent<Image>();
        // Matches PaletteAccentBlue: Color(0.184f, 0.502f, 0.929f, 1.00f)
        accentImg.color = new Color(0.184f, 0.502f, 0.929f, 1.0f);
        accentImg.raycastTarget = false;

        // Camera icon indicator (text-based ◉)
        GameObject iconObj = new GameObject("CameraIcon");
        iconObj.transform.SetParent(notificationRoot.transform, false);

        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(36f, 0f);
        iconRt.sizeDelta = new Vector2(36f, 36f);

        Text iconText = iconObj.AddComponent<Text>();
        iconText.text = "◉";
        iconText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (iconText.font == null) iconText.font = Font.CreateDynamicFontFromOSFont("Arial", 28);
        iconText.fontSize = 28;
        iconText.alignment = TextAnchor.MiddleCenter;
        iconText.color = new Color(0.184f, 0.502f, 0.929f, 1.0f);
        iconText.raycastTarget = false;

        // "PHOTO CAPTURED" main text
        GameObject textObj = new GameObject("NotificationText");
        textObj.transform.SetParent(notificationRoot.transform, false);

        RectTransform textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0f, 0.5f);
        textRt.anchorMax = new Vector2(1f, 0.5f);
        textRt.pivot = new Vector2(0f, 0.5f);
        textRt.anchoredPosition = new Vector2(80f, 8f);
        textRt.sizeDelta = new Vector2(-100f, 32f);

        Text mainText = textObj.AddComponent<Text>();
        mainText.text = "PHOTO CAPTURED";
        mainText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (mainText.font == null) mainText.font = Font.CreateDynamicFontFromOSFont("Arial", 22);
        mainText.fontSize = 22;
        mainText.fontStyle = FontStyle.Bold;
        mainText.alignment = TextAnchor.MiddleLeft;
        // Matches PaletteTextPrimary: Color(0.949f, 0.961f, 0.980f, 1.00f)
        mainText.color = new Color(0.949f, 0.961f, 0.980f, 1.0f);
        mainText.raycastTarget = false;

        // "Saved to Gallery" subtitle
        GameObject subObj = new GameObject("SubtitleText");
        subObj.transform.SetParent(notificationRoot.transform, false);

        RectTransform subRt = subObj.AddComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0f, 0.5f);
        subRt.anchorMax = new Vector2(1f, 0.5f);
        subRt.pivot = new Vector2(0f, 0.5f);
        subRt.anchoredPosition = new Vector2(80f, -14f);
        subRt.sizeDelta = new Vector2(-100f, 24f);

        Text subText = subObj.AddComponent<Text>();
        subText.text = "Saved to Gallery";
        subText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (subText.font == null) subText.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        subText.fontSize = 14;
        subText.alignment = TextAnchor.MiddleLeft;
        // Matches PaletteTextSecondary: Color(0.580f, 0.639f, 0.722f, 1.00f)
        subText.color = new Color(0.580f, 0.639f, 0.722f, 1.0f);
        subText.raycastTarget = false;

        notificationRoot.SetActive(false);
    }

    private IEnumerator PremiumNotificationRoutine(string message)
    {
        if (notificationRoot == null || notificationCanvasGroup == null) yield break;

        // Update text content
        Text mainText = notificationRoot.transform.Find("NotificationText")?.GetComponent<Text>();
        Text subText = notificationRoot.transform.Find("SubtitleText")?.GetComponent<Text>();

        if (mainText != null) mainText.text = message;

        bool isSuccess = message.Contains("CAPTURED");
        if (subText != null) subText.text = isSuccess ? "Saved to Gallery" : "Please try again";

        // Prepare for animation
        notificationRoot.SetActive(true);
        notificationRoot.transform.SetAsLastSibling();
        notificationCanvasGroup.alpha = 0f;
        notificationRect.localScale = new Vector3(0.85f, 0.85f, 1f);

        // ---- Fade In + Scale Up (0.3s, ease-out) ----
        float fadeInDuration = 0.3f;
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInDuration);
            // Ease-out cubic: 1 - (1-t)^3
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            notificationCanvasGroup.alpha = Mathf.Lerp(0f, 1f, eased);
            float scale = Mathf.Lerp(0.85f, 1f, eased);
            notificationRect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        notificationCanvasGroup.alpha = 1f;
        notificationRect.localScale = Vector3.one;

        // ---- Hold visible (2.0s) ----
        yield return new WaitForSeconds(2.0f);

        // ---- Fade Out + Scale Down (0.4s, ease-in) ----
        float fadeOutDuration = 0.4f;
        elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeOutDuration);
            // Ease-in cubic: t^3
            float eased = t * t * t;

            notificationCanvasGroup.alpha = Mathf.Lerp(1f, 0f, eased);
            float scale = Mathf.Lerp(1f, 0.92f, eased);
            notificationRect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        notificationCanvasGroup.alpha = 0f;
        notificationRoot.SetActive(false);
    }
}
