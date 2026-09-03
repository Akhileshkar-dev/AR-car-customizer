using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroSceneController : MonoBehaviour
{
    [Header("Scene Transition Target")]
    [Tooltip("The exact name of the Main Menu / AR experience scene to transition into")]
    public string targetMainMenuScene = "MainScene";

    [Header("Timing Configuration")]
    [Tooltip("Duration of the final fade out before scene change")]
    public float fadeOutDuration = 0.5f;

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

        if (appLogoTransform != null)
        {
            appLogoTransform.localScale = Vector3.one * 0.92f;
        }

        if (progressBarFill != null)
        {
            progressBarFill.sizeDelta = new Vector2(0f, progressBarFill.sizeDelta.y);
        }
    }

    private void Start()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(OnSkipPressed);
            skipButton.onClick.AddListener(OnSkipPressed);
        }

        introCoroutine = StartCoroutine(PlayIntroSequence());
        StartCoroutine(FailsafeTimer());
    }

    private IEnumerator PlayIntroSequence()
    {
        // ========================================================
        // 0.0 - 0.7s: Screen unblack & Title fade-in
        // ========================================================
        StartCoroutine(FadeCanvasGroup(screenFadeOverlay, 1f, 0f, 0.6f));
        yield return StartCoroutine(FadeCanvasGroup(titleGroup, 0f, 1f, 0.7f));

        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = false;
        }

        // ========================================================
        // 0.7 - 1.3s: Subtitle fade-in & Skip button reveal
        // ========================================================
        StartCoroutine(FadeCanvasGroup(skipButtonGroup, 0f, 0.7f, 0.6f));
        yield return StartCoroutine(FadeCanvasGroup(subtitleGroup, 0f, 1f, 0.6f));

        // ========================================================
        // 1.3 - 2.0s: App Logo fade-in & smooth scale-up (0.92 -> 1.0)
        // ========================================================
        StartCoroutine(AnimateLogoScale(0.92f, 1.0f, 0.7f));
        yield return StartCoroutine(FadeCanvasGroup(appLogoGroup, 0f, 1f, 0.7f));

        // ========================================================
        // 2.0 - 2.5s: Status text & Progress line animation
        // ========================================================
        StartCoroutine(FadeCanvasGroup(statusGroup, 0f, 1f, 0.5f));
        StartCoroutine(FadeCanvasGroup(progressGroup, 0f, 1f, 0.4f));
        yield return StartCoroutine(AnimateProgressBar(0f, targetProgressBarWidth * 0.8f, 0.5f));

        // ========================================================
        // 2.5 - 3.2s: Progress completion & smooth fade out to black
        // ========================================================
        yield return StartCoroutine(AnimateProgressBar(targetProgressBarWidth * 0.8f, targetProgressBarWidth, 0.3f));

        yield return new WaitForSeconds(0.1f);

        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = true;
        }
        yield return StartCoroutine(FadeCanvasGroup(screenFadeOverlay, 0f, 1f, fadeOutDuration));

        // Transition to Main Menu scene
        ExecuteSceneTransition();
    }

    public void OnSkipPressed()
    {
        if (hasTransitioned) return;

        Debug.Log("IntroSceneController: Skip requested by user");

        if (introCoroutine != null)
        {
            StopCoroutine(introCoroutine);
        }

        StartCoroutine(QuickSkipTransition());
    }

    private IEnumerator QuickSkipTransition()
    {
        if (screenFadeOverlay != null)
        {
            screenFadeOverlay.blocksRaycasts = true;
            yield return StartCoroutine(FadeCanvasGroup(screenFadeOverlay, screenFadeOverlay.alpha, 1f, 0.25f));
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

        return "MainScene";
    }

    private IEnumerator FailsafeTimer()
    {
        yield return new WaitForSeconds(4.5f);

        if (!hasTransitioned)
        {
            Debug.LogWarning("IntroSceneController: Failsafe triggered. Forcing transition to main menu.");
            ExecuteSceneTransition();
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null || duration <= 0f) yield break;

        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        group.alpha = to;
    }

    private IEnumerator AnimateLogoScale(float fromScale, float toScale, float duration)
    {
        if (appLogoTransform == null || duration <= 0f) yield break;

        float elapsed = 0f;
        appLogoTransform.localScale = Vector3.one * fromScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float s = Mathf.SmoothStep(fromScale, toScale, elapsed / duration);
            appLogoTransform.localScale = Vector3.one * s;
            yield return null;
        }

        appLogoTransform.localScale = Vector3.one * toScale;
    }

    private IEnumerator AnimateProgressBar(float fromWidth, float toWidth, float duration)
    {
        if (progressBarFill == null || duration <= 0f) yield break;

        float elapsed = 0f;
        float height = progressBarFill.sizeDelta.y;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float currentWidth = Mathf.Lerp(fromWidth, toWidth, elapsed / duration);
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
