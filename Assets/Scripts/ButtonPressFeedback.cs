using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Provides clearly noticeable, showroom-grade button press feedback:
/// - Immediate scale to ~0.92x of original scale on press
/// - Holds while pressed
/// - Smooth spring-back to original scale on release
/// - Subtle visual highlight while pressed
/// - Works on Android touch and Unity Editor mouse
/// - Preserves Button.onClick and all existing callbacks
/// </summary>
public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Scale Configuration")]
    [Tooltip("Target scale multiplier when pressed (e.g. 0.92 = 92% of original scale)")]
    [Range(0.85f, 0.96f)]
    public float pressedScaleMultiplier = 0.92f;

    [Tooltip("Time in seconds to snap down to pressed scale")]
    public float pressDuration = 0.05f;

    [Tooltip("Time in seconds to smoothly return to original scale")]
    public float releaseDuration = 0.12f;

    [Header("Visual Highlight Configuration")]
    [Tooltip("Whether to add a subtle visual highlight tint while pressed")]
    public bool enableVisualHighlight = true;

    private Vector3 baseScale = Vector3.one;
    private bool hasCapturedBaseScale = false;
    private bool isPressed = false;
    private Coroutine activeCoroutine;

    private Selectable selectable;
    private Graphic targetGraphic;
    private Color originalGraphicColor = Color.white;
    private Color highlightGraphicColor = Color.white;
    private bool hasCapturedColor = false;

    private void Awake()
    {
        InitializeComponents();
    }

    private void Start()
    {
        InitializeComponents();
        Debug.Log($"[ButtonFeedback] Initialized on: {gameObject.name} (baseScale={baseScale})");
    }

    private void OnEnable()
    {
        InitializeComponents();
        RestoreRestingStateImmediate();
    }

    private void OnDisable()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        RestoreRestingStateImmediate();
        isPressed = false;
    }

    private void OnDestroy()
    {
        RestoreRestingStateImmediate();
    }

    private void InitializeComponents()
    {
        if (!hasCapturedBaseScale)
        {
            baseScale = transform.localScale;
            if (baseScale == Vector3.zero)
            {
                baseScale = Vector3.one;
            }
            hasCapturedBaseScale = true;
        }

        if (selectable == null)
        {
            selectable = GetComponent<Selectable>();
        }

        if (targetGraphic == null)
        {
            if (selectable != null && selectable.targetGraphic != null)
            {
                targetGraphic = selectable.targetGraphic;
            }
            else
            {
                targetGraphic = GetComponent<Graphic>() ?? GetComponentInChildren<Graphic>();
            }
        }

        if (targetGraphic != null && !hasCapturedColor)
        {
            originalGraphicColor = targetGraphic.color;
            // Subtle showroom metallic highlight (+0.18 brightness)
            highlightGraphicColor = new Color(
                Mathf.Min(1f, originalGraphicColor.r + 0.18f),
                Mathf.Min(1f, originalGraphicColor.g + 0.18f),
                Mathf.Min(1f, originalGraphicColor.b + 0.18f),
                originalGraphicColor.a
            );
            hasCapturedColor = true;
        }
    }

    private void RestoreRestingStateImmediate()
    {
        if (hasCapturedBaseScale)
        {
            transform.localScale = baseScale;
        }

        if (hasCapturedColor && targetGraphic != null)
        {
            targetGraphic.color = originalGraphicColor;
        }
    }

    /// <summary>
    /// Updates the resting appearance (sprite and color) for this button.
    /// When release animation completes or resting state is restored, it returns to this sprite and color.
    /// </summary>
    public void SetRestingAppearance(Sprite restingSprite, Color restingColor)
    {
        InitializeComponents();

        Image img = targetGraphic as Image ?? GetComponent<Image>();
        if (img != null && restingSprite != null)
        {
            img.sprite = restingSprite;
        }

        originalGraphicColor = restingColor;
        highlightGraphicColor = new Color(
            Mathf.Min(1f, restingColor.r + 0.18f),
            Mathf.Min(1f, restingColor.g + 0.18f),
            Mathf.Min(1f, restingColor.b + 0.18f),
            restingColor.a
        );
        hasCapturedColor = true;

        if (!isPressed && targetGraphic != null)
        {
            targetGraphic.color = restingColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable != null && !selectable.interactable) return;

        InitializeComponents();
        isPressed = true;

        Debug.Log($"[ButtonFeedback] Pressed: {gameObject.name}");

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(DoPressAnimation());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;

        Debug.Log($"[ButtonFeedback] Released: {gameObject.name}");

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(DoReleaseAnimation());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;

        Debug.Log($"[ButtonFeedback] Released: {gameObject.name}");

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(DoReleaseAnimation());
    }

    private IEnumerator DoPressAnimation()
    {
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = baseScale * pressedScaleMultiplier;
        Color startColor = (enableVisualHighlight && targetGraphic != null) ? targetGraphic.color : Color.white;
        Color targetColor = highlightGraphicColor;

        float elapsed = 0f;
        float duration = pressDuration;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = EaseOutQuad(t);

            transform.localScale = Vector3.Lerp(startScale, targetScale, factor);
            if (enableVisualHighlight && targetGraphic != null)
            {
                targetGraphic.color = Color.Lerp(startColor, targetColor, factor);
            }
            yield return null;
        }

        transform.localScale = targetScale;
        if (enableVisualHighlight && targetGraphic != null)
        {
            targetGraphic.color = targetColor;
        }

        activeCoroutine = null;
    }

    private IEnumerator DoReleaseAnimation()
    {
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = baseScale;
        Color startColor = (enableVisualHighlight && targetGraphic != null) ? targetGraphic.color : Color.white;
        Color targetColor = originalGraphicColor;

        float elapsed = 0f;
        float duration = releaseDuration;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float factor = EaseOutCubic(t);

            transform.localScale = Vector3.Lerp(startScale, targetScale, factor);
            if (enableVisualHighlight && targetGraphic != null)
            {
                targetGraphic.color = Color.Lerp(startColor, targetColor, factor);
            }
            yield return null;
        }

        transform.localScale = targetScale;
        if (enableVisualHighlight && targetGraphic != null)
        {
            targetGraphic.color = targetColor;
        }

        activeCoroutine = null;
    }

    private static float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    /// <summary>
    /// Safely gets or adds the ButtonPressFeedback component to the target GameObject.
    /// </summary>
    public static ButtonPressFeedback GetOrCreate(GameObject target)
    {
        if (target == null) return null;
        ButtonPressFeedback feedback = target.GetComponent<ButtonPressFeedback>();
        if (feedback == null)
        {
            feedback = target.AddComponent<ButtonPressFeedback>();
            feedback.InitializeComponents();
        }
        return feedback;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoRegisterSceneListener()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureAttachedToAllTargetButtons();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureAttachedToAllTargetButtons();
    }

    /// <summary>
    /// Searches active and inactive buttons across all loaded scenes and attaches ButtonPressFeedback.
    /// </summary>
    public static void EnsureAttachedToAllTargetButtons()
    {
        string[] targetButtonNames = new string[]
        {
            "ColorButton",
            "RimButton",
            "InteriorButton",
            "TextureButton",
            "CaptureButton",
            "ResetButton"
        };

        Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (string btnName in targetButtonNames)
        {
            bool found = false;
            foreach (Button b in allButtons)
            {
                if (b != null && b.gameObject != null && b.gameObject.name == btnName)
                {
                    GetOrCreate(b.gameObject);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                GameObject obj = GameObject.Find(btnName);
                if (obj != null)
                {
                    GetOrCreate(obj);
                }
            }
        }
    }
}
