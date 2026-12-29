using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
public sealed class ChangeCarNavigationController : MonoBehaviour
{
    private const string SelectionScene = "CarSelectionScene";
    [SerializeField] private TapToPlace placement;
    [SerializeField] private Sprite roundedSprite;

    private RectTransform canvasRect, overlay, dialog, detection;
    private Button change, stay, leave;
    private bool navigating;
    private ARCarCapture capture;
    private readonly CarCustomizationStateTracker customization = new CarCustomizationStateTracker();
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        if (!placement)
        {
            Debug.LogError("Change Car requires the MainScene placement controller.", this);
            enabled = false;
            return;
        }

        canvasRect = (RectTransform)transform;
        capture = FindAnyObjectByType<ARCarCapture>(FindObjectsInactive.Include);
        if (placement.detectionPanel)
            detection = placement.detectionPanel.transform as RectTransform;

        change = MakeButton(canvasRect, "ChangeCarButton", "Change Car", 0, 0,
            new Color32(17, 24, 34, 235));
        var rt = (RectTransform)change.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;

        overlay = Panel(canvasRect, "ChangeCarOverlay", new Color(0, 0, 0, .62f), false);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        dialog = Panel(overlay, "Confirmation", new Color32(21, 28, 39, 255));
        dialog.sizeDelta = new Vector2(820, 420);
        Label(dialog, "Change Car?", 52, 112);
        Label(dialog, "Your current changes will be discarded.", 34, 16);
        stay = MakeButton(dialog, "StayButton", "Stay", -183, -106, new Color32(54, 65, 81, 255));
        leave = MakeButton(dialog, "LeaveButton", "Change Car", 183, -106, new Color32(24, 92, 190, 255));
        overlay.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        change.onClick.AddListener(RequestChange);
        stay.onClick.AddListener(Cancel);
        leave.onClick.AddListener(ReturnToSelection);
    }

    private void OnDisable()
    {
        if (change) change.onClick.RemoveListener(RequestChange);
        if (stay) stay.onClick.RemoveListener(Cancel);
        if (leave) leave.onClick.RemoveListener(ReturnToSelection);
    }

    private void RequestChange()
    {
        if (navigating || overlay.gameObject.activeSelf || (capture && capture.IsCapturing)) return;
        if (!customization.HasChanges(placement.GetPlacedCar(), canvasRect))
        {
            ReturnToSelection();
            return;
        }

        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        change.interactable = false;
        stay.Select();
    }

    private void Cancel()
    {
        if (navigating) return;
        overlay.gameObject.SetActive(false);
        change.interactable = true;
        change.Select();
    }

    private void ReturnToSelection()
    {
        if (navigating || (capture && capture.IsCapturing)) return;
        if (!Application.CanStreamedLevelBeLoaded(SelectionScene))
        {
            Debug.LogError($"Cannot load {SelectionScene}. Check Build Profiles.", this);
            return;
        }

        navigating = true;
        change.interactable = stay.interactable = leave.interactable = false;
        foreach (var camera in FindObjectsByType<CarInteriorCameraController>())
        {
            if (camera.gameObject.scene == gameObject.scene && camera.IsInOrTransitioningInterior)
                camera.ExitInteriorViewImmediate();
        }
        // Keep the current session valid through scene teardown. Selection clears it on entry.
        SceneManager.LoadScene(SelectionScene, LoadSceneMode.Single);
    }

    private void LateUpdate()
    {
        customization.ObservePlacement(placement.GetPlacedCar());
        if (!navigating && !overlay.gameObject.activeSelf)
            change.interactable = !capture || !capture.IsCapturing;
        // The detection card is positioned at runtime and can reappear during tracking.
        Rect safe = Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, safe.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, safe.max, null, out var max);
        float top = max.y;
        if (detection && detection.gameObject.activeInHierarchy)
        {
            detection.GetWorldCorners(corners);
            top = Mathf.Min(top, canvasRect.InverseTransformPoint(corners[0]).y);
        }
        var button = (RectTransform)change.transform;
        button.anchoredPosition = new Vector2(min.x - canvasRect.rect.xMin + 32,
            top - canvasRect.rect.yMax - 24);
        if (!overlay.gameObject.activeSelf) return;
        dialog.anchoredPosition = (min + max) * .5f - canvasRect.rect.center;
        dialog.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(
            (max.x - min.x) / 880f, (max.y - min.y) / 480f));
    }

    private RectTransform Panel(RectTransform parent, string id, Color color, bool rounded = true)
    {
        var image = new GameObject(id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = parent.gameObject.layer;
        image.transform.SetParent(parent, false);
        image.color = color;
        if (rounded)
        {
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = .25f;
        }
        return image.rectTransform;
    }

    private Button MakeButton(RectTransform parent, string id, string caption, float x, float y, Color color)
    {
        var rt = Panel(parent, id, color);
        rt.sizeDelta = new Vector2(338, 136);
        rt.anchoredPosition = new Vector2(x, y);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = rt.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        Label(rt, caption, 38, 0);
        ButtonPressFeedback.GetOrCreate(rt.gameObject);
        return button;
    }

    private static void Label(RectTransform parent, string caption, float size, float y)
    {
        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.gameObject.layer = parent.gameObject.layer;
        label.transform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(parent.sizeDelta.x - 32, 96);
        label.rectTransform.anchoredPosition = new Vector2(0, y);
        label.text = caption;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }
}
