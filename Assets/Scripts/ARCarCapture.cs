using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class ARCarCapture : MonoBehaviour
{
    [Header("UI References (Optional - Auto-Discovered)")]
    public Button captureButton;
    public Canvas mainCanvas;
    public GameObject toastContainer;
    public Text toastText;

    private bool isCapturing = false;
    private GameObject createdToastUI;
    private Text createdToastText;

    void Start()
    {
        InitializeCaptureButton();
        CreateToastUIIfNeeded();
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

        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            pm.CloseAllPanels();
        }

        StartCoroutine(CaptureRoutine());
    }

    private IEnumerator CaptureRoutine()
    {
        isCapturing = true;

        // Temporarily hide UI canvas for clean AR screenshot
        if (mainCanvas != null)
        {
            mainCanvas.enabled = false;
        }

        yield return new WaitForEndOfFrame();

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

            // Immediately restore UI Canvas
            if (mainCanvas != null)
            {
                mainCanvas.enabled = true;
            }
        }

        if (success)
        {
            ShowToast("Photo Saved ✓");
        }
        else
        {
            ShowToast("Unable to save photo");
        }

        isCapturing = false;
    }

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

    private void CreateToastUIIfNeeded()
    {
        if (toastText != null) return;

        Canvas targetCanvas = mainCanvas != null ? mainCanvas : UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (targetCanvas == null) return;

        createdToastUI = new GameObject("CaptureToastUI");
        createdToastUI.transform.SetParent(targetCanvas.transform, false);

        RectTransform rect = createdToastUI.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.85f);
        rect.anchorMax = new Vector2(0.5f, 0.85f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(280, 50);

        Image bg = createdToastUI.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.10f, 0.88f);

        GameObject textObj = new GameObject("ToastText");
        textObj.transform.SetParent(createdToastUI.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        createdToastText = textObj.AddComponent<Text>();
        createdToastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (createdToastText.font == null) createdToastText.font = Font.CreateDynamicFontFromOSFont("Arial", 22);
        createdToastText.fontSize = 22;
        createdToastText.alignment = TextAnchor.MiddleCenter;
        createdToastText.color = new Color(0.95f, 0.95f, 0.95f, 1.0f);
        createdToastText.text = "";

        createdToastUI.SetActive(false);
    }

    private void ShowToast(string message)
    {
        StartCoroutine(ToastRoutine(message));
    }

    private IEnumerator ToastRoutine(string message)
    {
        if (createdToastUI != null && createdToastText != null)
        {
            createdToastText.text = message;
            createdToastUI.SetActive(true);
            yield return new WaitForSeconds(2.2f);
            createdToastUI.SetActive(false);
        }
        else if (toastText != null)
        {
            toastText.text = message;
            if (toastContainer != null) toastContainer.SetActive(true);
            yield return new WaitForSeconds(2.2f);
            if (toastContainer != null) toastContainer.SetActive(false);
        }
        else
        {
            Debug.Log("ARCarCapture Toast: " + message);
        }
    }
}
