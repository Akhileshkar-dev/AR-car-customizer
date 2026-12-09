using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroSceneController : MonoBehaviour
{
    [Header("Scene Transition Target")]
    [Tooltip("The exact name of the next scene to transition into after Intro")]
    public string targetMainMenuScene = "CarSelectionScene";

    [Header("Timing Configuration")]
    [Tooltip("Duration of the final fade out before scene change")]
    public float fadeOutDuration = 0.45f;

    [Header("Typography (TMP References)")]
    public TextMeshProUGUI titleTMP;
    public TextMeshProUGUI subtitleTMP;
    public TextMeshProUGUI statusTMP;

    [Header("UI Canvas Groups (Fades)")]
    public CanvasGroup screenFadeOverlay; // Starts at 1 (black), fades to 0, fades back to 1 at end
    public CanvasGroup titleGroup;         // "AR CAR CUSTOMIZER"
    public CanvasGroup subtitleGroup;      // "EXPERIENCE YOUR CAR. YOUR WAY."
    public CanvasGroup appLogoGroup;       // App Logo
    public CanvasGroup statusGroup;        // "PREPARING EXPERIENCE..."
    public CanvasGroup progressGroup;      // Progress line container
    public CanvasGroup skipButtonGroup;    // Subtle Skip button

    [Header("App Logo Transform")]
    public RectTransform appLogoTransform;

    [Header("Progress Line Animation")]
    public RectTransform progressBarFill;
    public float targetProgressBarWidth = 300f;

    [Header("Interactive Elements")]
    public Button skipButton;

    private bool hasTransitioned = false;
    private Coroutine introCoroutine;

    // Captured layout anchors for pixel-perfect final positions
    private Vector2 titleTargetPos;
    private Vector2 subtitleTargetPos;
    private Vector3 logoTargetScale = Vector3.one;
    private Texture2D generatedVignetteTex;

    private void Awake()
    {
        // Enforce clean starting state
        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.alpha = 1f;
            screenFadeOverlay.blocksRaycasts = true;
        }

        SetCanvasGroupAlpha(titleGroup, 0f);
        SetCanvasGroupAlpha(subtitleGroup, 0f);
        SetCanvasGroupAlpha(appLogoGroup, 0f);
        SetCanvasGroupAlpha(statusGroup, 0f);
        SetCanvasGroupAlpha(progressGroup, 0f);
        SetCanvasGroupAlpha(skipButtonGroup, 0f);

        // Capture and prepare subtle title & subtitle upward rise
        if (titleTMP != null)
        {
            titleTargetPos = titleTMP.rectTransform.anchoredPosition;
            titleTMP.rectTransform.anchoredPosition = titleTargetPos - new Vector2(0f, 16f);
        }

        if (subtitleTMP != null)
        {
            subtitleTargetPos = subtitleTMP.rectTransform.anchoredPosition;
            subtitleTMP.rectTransform.anchoredPosition = subtitleTargetPos - new Vector2(0f, 10f);
        }

        if (appLogoTransform != null)
        {
            logoTargetScale = appLogoTransform.localScale;
            appLogoTransform.localScale = logoTargetScale * 0.92f;
        }

        if (progressBarFill != null)
        {
            progressBarFill.sizeDelta = new Vector2(0f, progressBarFill.sizeDelta.y);
        }

        // Apply subtle showroom radial vignette to existing DarkBackground
        SetupSubtleVignetteBackground();
    }

    private void Start()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(OnSkipPressed);
            skipButton.onClick.AddListener(OnSkipPressed);

            SetupSkipButtonInteractivity();
        }

        introCoroutine = StartCoroutine(PlayIntroSequence());
        StartCoroutine(FailsafeTimer());
    }

    private void OnDestroy()
    {
        if (generatedVignetteTex != null)
        {
            Destroy(generatedVignetteTex);
            generatedVignetteTex = null;
        }
    }

    /// <summary>
    /// Premium automotive showroom startup sequence (~2.9 seconds total):
    /// 1. Dark showroom background reveal & subtle Skip button entry
    /// 2. AppLogo smoothly fades and scales in (0.92 -> 1.0)
    /// 3. Title smoothly fades in and rises subtly to its final position
    /// 4. Subtitle fades in and rises subtly after the title
    /// 5. StatusText & progress line container appear subtly
    /// 6. ProgressLineFill sweeps smoothly (0 -> 100%)
    /// 7. Brief settle hold & clean fade-out overlay before loading MainScene
    /// </summary>
    private IEnumerator PlayIntroSequence()
    {
        // ========================================================
        // 1. Background reveal & subtle Skip button entry
        // ========================================================
        StartCoroutine(FadeCanvasGroup(screenFadeOverlay, 1f, 0f, 0.40f));
        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = false;
        }

        // Reveal Skip button subtly early on so it is immediately accessible
        StartCoroutine(FadeCanvasGroup(skipButtonGroup, 0f, 0.65f, 0.50f));

        yield return new WaitForSeconds(0.08f);

        // ========================================================
        // 2. AppLogo smoothly fades and scales in (0.92 -> 1.0)
        // ========================================================
        StartCoroutine(AnimateLogoScale(logoTargetScale * 0.92f, logoTargetScale, 0.60f));
        yield return StartCoroutine(FadeCanvasGroup(appLogoGroup, 0f, 1f, 0.55f));

        // ========================================================
        // 3. Title smoothly fades in shortly after logo & rises subtly
        // ========================================================
        RectTransform titleRect = titleTMP != null ? titleTMP.rectTransform : null;
        Vector2 titleStartPos = titleTargetPos - new Vector2(0f, 16f);
        yield return StartCoroutine(FadeCanvasGroupAndRise(titleGroup, titleRect, titleStartPos, titleTargetPos, 0f, 1f, 0.45f));

        // ========================================================
        // 4. Subtitle fades in after title & rises subtly
        // ========================================================
        RectTransform subRect = subtitleTMP != null ? subtitleTMP.rectTransform : null;
        Vector2 subStartPos = subtitleTargetPos - new Vector2(0f, 10f);
        yield return StartCoroutine(FadeCanvasGroupAndRise(subtitleGroup, subRect, subStartPos, subtitleTargetPos, 0f, 1f, 0.40f));

        yield return new WaitForSeconds(0.05f);

        // ========================================================
        // 5. StatusText appears subtly & Progress line container appears
        // ========================================================
        StartCoroutine(FadeCanvasGroup(statusGroup, 0f, 0.85f, 0.35f));
        yield return StartCoroutine(FadeCanvasGroup(progressGroup, 0f, 1f, 0.35f));

        // ========================================================
        // 6. ProgressLineFill animates smoothly (0 -> 100%)
        // ========================================================
        yield return StartCoroutine(AnimateProgressBar(0f, targetProgressBarWidth, 0.90f));

        // Brief hold to let completed bar settle cleanly
        yield return new WaitForSeconds(0.12f);

        // ========================================================
        // 7-8. Smooth fade-out transition before loading MainScene
        // ========================================================
        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = true;
        }
        yield return StartCoroutine(FadeCanvasGroup(screenFadeOverlay, 0f, 1f, fadeOutDuration));

        // Execute scene transition
        ExecuteSceneTransition();
    }

    public void OnSkipPressed()
    {
        if (hasTransitioned) return;

        Debug.Log("IntroSceneController: Skip requested by user");

        StopAllCoroutines();

        // Snap layout to final positions before fade
        if (titleTMP != null) titleTMP.rectTransform.anchoredPosition = titleTargetPos;
        if (subtitleTMP != null) subtitleTMP.rectTransform.anchoredPosition = subtitleTargetPos;
        if (appLogoTransform != null) appLogoTransform.localScale = logoTargetScale;

        StartCoroutine(QuickSkipTransition());
    }

    private IEnumerator QuickSkipTransition()
    {
        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = true;
            yield return StartCoroutine(FadeCanvasGroup(screenFadeOverlay, screenFadeOverlay.alpha, 1f, 0.20f, false));
        }

        ExecuteSceneTransition();
    }

    private void ExecuteSceneTransition()
    {
        if (hasTransitioned) return;
        hasTransitioned = true;

        string sceneToLoad = ResolveTargetSceneName();
        Debug.Log($"IntroSceneController: Loading target scene '{sceneToLoad}'...");

        try
        {
            SceneManager.LoadScene(sceneToLoad);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"IntroSceneController: Failed to load target scene '{sceneToLoad}': {ex.Message}");
            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1);
            }
        }
    }

    private string ResolveTargetSceneName()
    {
        if (!string.IsNullOrEmpty(targetMainMenuScene))
        {
            return targetMainMenuScene;
        }

        return "CarSelectionScene";
    }

    private IEnumerator FailsafeTimer()
    {
        yield return new WaitForSeconds(5.0f);

        if (!hasTransitioned)
        {
            Debug.LogWarning("IntroSceneController: Failsafe triggered. Forcing transition to main menu.");
            ExecuteSceneTransition();
        }
    }

    // ========================================================
    // Subtle Vignette Background Setup (Using existing UI setup)
    // ========================================================

    private void SetupSubtleVignetteBackground()
    {
        GameObject bgObj = GameObject.Find("DarkBackground");
        if (bgObj == null) return;

        Image bgImage = bgObj.GetComponent<Image>();
        if (bgImage == null) return;

        int res = 256;
        generatedVignetteTex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        generatedVignetteTex.wrapMode = TextureWrapMode.Clamp;
        generatedVignetteTex.filterMode = FilterMode.Bilinear;

        // Premium automotive showroom vignette:
        // Subtle charcoal in center (#121319), fading to deep obsidian black (#060608) at edges
        Color centerColor = new Color(0.070f, 0.075f, 0.095f, 1f);
        Color edgeColor = new Color(0.024f, 0.024f, 0.030f, 1f);

        Vector2 center = new Vector2(0.5f, 0.5f);
        float maxDist = Mathf.Sqrt(0.5f * 0.5f + 0.5f * 0.5f);

        Color[] pixels = new Color[res * res];
        for (int y = 0; y < res; y++)
        {
            float v = (float)y / (res - 1);
            for (int x = 0; x < res; x++)
            {
                float u = (float)x / (res - 1);
                float dist = Vector2.Distance(new Vector2(u, v), center) / maxDist;
                float t = Mathf.SmoothStep(0f, 1f, dist);
                pixels[y * res + x] = Color.Lerp(centerColor, edgeColor, t);
            }
        }

        generatedVignetteTex.SetPixels(pixels);
        generatedVignetteTex.Apply();

        bgImage.sprite = Sprite.Create(generatedVignetteTex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
        bgImage.color = Color.white;
    }

    // ========================================================
    // Skip Button Interactive Handling
    // ========================================================

    private void SetupSkipButtonInteractivity()
    {
        if (skipButton == null) return;

        // Attach lightweight hover/press handler for subtle tactile feedback
        if (skipButton.gameObject.GetComponent<ButtonPressScaleEffect>() == null)
        {
            skipButton.gameObject.AddComponent<ButtonPressScaleEffect>();
        }
    }

    // ========================================================
    // Premium Smooth Easing Utilities
    // ========================================================

    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration, bool useEaseOut = true)
    {
        if (group == null || duration <= 0f) yield break;

        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = useEaseOut ? EaseOutCubic(t) : t;
            group.alpha = Mathf.Lerp(from, to, factor);
            yield return null;
        }

        group.alpha = to;
    }

    private IEnumerator FadeCanvasGroupAndRise(CanvasGroup group, RectTransform rect, Vector2 startPos, Vector2 targetPos, float fromAlpha, float toAlpha, float duration)
    {
        if (group == null || duration <= 0f)
        {
            if (rect != null) rect.anchoredPosition = targetPos;
            yield break;
        }

        float elapsed = 0f;
        group.alpha = fromAlpha;
        if (rect != null) rect.anchoredPosition = startPos;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = EaseOutCubic(t);

            group.alpha = Mathf.Lerp(fromAlpha, toAlpha, factor);
            if (rect != null)
            {
                rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, factor);
            }
            yield return null;
        }

        group.alpha = toAlpha;
        if (rect != null)
        {
            rect.anchoredPosition = targetPos;
        }
    }

    private IEnumerator AnimateLogoScale(Vector3 fromScale, Vector3 toScale, float duration)
    {
        if (appLogoTransform == null || duration <= 0f) yield break;

        float elapsed = 0f;
        appLogoTransform.localScale = fromScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = EaseOutCubic(t);
            appLogoTransform.localScale = Vector3.Lerp(fromScale, toScale, factor);
            yield return null;
        }

        appLogoTransform.localScale = toScale;
    }

    private IEnumerator AnimateProgressBar(float fromWidth, float toWidth, float duration)
    {
        if (progressBarFill == null || duration <= 0f) yield break;

        float elapsed = 0f;
        float height = progressBarFill.sizeDelta.y;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = EaseInOutCubic(t);
            float currentWidth = Mathf.Lerp(fromWidth, toWidth, factor);
            progressBarFill.sizeDelta = new Vector2(currentWidth, height);
            yield return null;
        }

        progressBarFill.sizeDelta = new Vector2(toWidth, height);
    }

    private void SetCanvasGroupAlpha(CanvasGroup group, float alpha)
    {
        if (group != null)
        {
            group.alpha = alpha;
        }
    }
}

/// <summary>
/// Lightweight tactile feedback component for the Skip button: subtle hover & press response
/// </summary>
internal class ButtonPressScaleEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        transform.localScale = baseScale * 0.94f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.localScale = baseScale * 1.05f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = baseScale;
    }
}
