using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class ARCarPinchScale : MonoBehaviour
{
    [Header("Target & References")]
    public TapToPlace tapToPlace;
    public GameObject targetCar;

    [Header("Scale Boundaries")]
    [Tooltip("Initial scale when car is placed - matches previous working scale")]
    public float startingScale = 0.03f;

    [Tooltip("Minimum allowable scale limit")]
    public float minScale = 0.01f;

    [Tooltip("Maximum allowable scale limit")]
    public float maxScale = 0.15f;

    [Header("Pinch Settings")]
    [Tooltip("Sensitivity of pinch gesture")]
    public float pinchSensitivity = 0.00015f;

    [Tooltip("Smoothing speed for scale interpolation")]
    public float smoothSpeed = 14f;

    private float currentScale = 0.03f;
    private float targetScale = 0.03f;
    private float baseScale = 0.03f;

    private bool isPinching = false;
    private float initialPinchDistance = 0f;
    private float baseScaleAtPinchStart = 0.03f;

    private Vector3 initialCarLocalPos = Vector3.zero;
    private Vector3 initialPivotWorldPos = Vector3.zero;
    private float groundAnchorY = 0f;
    private float h0 = 0f;
    private bool isInitialized = false;

    private void Awake()
    {
        // Enforce single active instance
        ARCarPinchScale[] existing = FindObjectsByType<ARCarPinchScale>();
        if (existing.Length > 1 && existing[0] != this)
        {
            Destroy(this);
            return;
        }
    }

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    private void Start()
    {
        if (tapToPlace == null)
        {
            tapToPlace = FindAnyObjectByType<TapToPlace>();
        }

        if (tapToPlace != null && tapToPlace.GetCarScale() > 0f)
        {
            startingScale = tapToPlace.GetCarScale();
        }

        currentScale = startingScale;
        targetScale = startingScale;
        baseScale = startingScale;
    }

    private void Update()
    {
        // 1. Dynamic Car Reference Binding
        if (tapToPlace == null)
        {
            tapToPlace = FindAnyObjectByType<TapToPlace>();
        }

        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != targetCar)
            {
                targetCar = placedCar;
                if (targetCar != null)
                {
                    baseScale = tapToPlace.GetCarScale();
                    if (baseScale <= 0f)
                    {
                        baseScale = startingScale;
                    }

                    currentScale = baseScale;
                    targetScale = baseScale;

                    initialCarLocalPos = tapToPlace.GetOriginalCarLocalPosition();
                    initialPivotWorldPos = tapToPlace.GetOriginalPlacementPosition();
                    groundAnchorY = tapToPlace.GetGroundAnchorY();
                    h0 = initialPivotWorldPos.y - groundAnchorY;

                    isInitialized = true;
                }
                else
                {
                    isPinching = false;
                    isInitialized = false;
                    currentScale = startingScale;
                    targetScale = startingScale;
                }
            }
        }

        if (targetCar == null)
        {
            isPinching = false;
            return;
        }

        // 2. Handle Two-Finger Pinch Gesture via New Input System
        HandlePinchGesture();

        // 3. Smooth Scale Interpolation, Centered Scaling & Ground Anchoring
        if (Mathf.Abs(currentScale - targetScale) > 0.00001f || isPinching)
        {
            currentScale = Mathf.Lerp(currentScale, targetScale, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));

            // 1. Apply uniform scale to car visual
            targetCar.transform.localScale = Vector3.one * currentScale;

            if (isInitialized && baseScale > 0f)
            {
                float scaleRatio = currentScale / baseScale;

                // 2. Center-scaling compensation:
                // Counteracts model origin offset so the car expands/shrinks outward from its visual center
                targetCar.transform.localPosition = initialCarLocalPos * scaleRatio;

                // 3. Ground contact compensation:
                // Maintains lowest wheel point on the groundAnchorY plane without affecting X/Z
                GameObject pivot = tapToPlace != null ? tapToPlace.GetRotationPivot() : null;
                if (pivot != null)
                {
                    float targetY = groundAnchorY + (h0 * scaleRatio);
                    pivot.transform.position = new Vector3(initialPivotWorldPos.x, targetY, initialPivotWorldPos.z);
                }
            }
        }
    }

    public bool IsPinching => isPinching;

    public void UpdateHorizontalAnchor(float x, float z, float groundY)
    {
        initialPivotWorldPos = new Vector3(x, initialPivotWorldPos.y, z);
        groundAnchorY = groundY;
        h0 = initialPivotWorldPos.y - groundAnchorY;
    }

    public void ResetScale()
    {
        isPinching = false;
        if (tapToPlace != null && tapToPlace.GetOriginalPlacementScale() > 0f)
        {
            startingScale = tapToPlace.GetOriginalPlacementScale();
        }
        currentScale = startingScale;
        targetScale = startingScale;

        if (tapToPlace != null)
        {
            initialPivotWorldPos = tapToPlace.GetOriginalPlacementPosition();
            groundAnchorY = tapToPlace.GetGroundAnchorY();
            h0 = initialPivotWorldPos.y - groundAnchorY;
        }

        if (targetCar != null && isInitialized)
        {
            targetCar.transform.localScale = Vector3.one * startingScale;
            targetCar.transform.localPosition = initialCarLocalPos;

            GameObject pivot = tapToPlace != null ? tapToPlace.GetRotationPivot() : null;
            if (pivot != null)
            {
                pivot.transform.position = initialPivotWorldPos;
            }
        }
    }

    private void HandlePinchGesture()
    {
        Vector2 pos0 = Vector2.zero;
        Vector2 pos1 = Vector2.zero;
        bool hasTwoTouches = false;

        // Check if any touch is over UI buttons or panels
        if (IsAnyTouchOverUI())
        {
            isPinching = false;
            return;
        }

        // Primary: EnhancedTouch API
        if (EnhancedTouchSupport.enabled && Touch.activeTouches.Count == 2)
        {
            var activeTouches = Touch.activeTouches;
            pos0 = activeTouches[0].screenPosition;
            pos1 = activeTouches[1].screenPosition;
            hasTwoTouches = true;
        }
        // Fallback: Touchscreen.current API
        else if (Touchscreen.current != null)
        {
            int count = 0;
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t.press.isPressed)
                {
                    if (count == 0) pos0 = t.position.ReadValue();
                    else if (count == 1) pos1 = t.position.ReadValue();
                    count++;
                }
            }

            if (count == 2)
            {
                hasTwoTouches = true;
            }
        }

        if (!hasTwoTouches)
        {
            isPinching = false;
            return;
        }

        float currentDistance = Vector2.Distance(pos0, pos1);

        if (!isPinching)
        {
            // Establish Pinch Baseline
            isPinching = true;
            initialPinchDistance = currentDistance;
            baseScaleAtPinchStart = targetScale;
        }
        else
        {
            // Non-compounding linear scaling based on baseline distance delta
            float distanceDelta = currentDistance - initialPinchDistance;
            targetScale = Mathf.Clamp(
                baseScaleAtPinchStart + (distanceDelta * pinchSensitivity),
                minScale,
                maxScale
            );
        }
    }

    private bool IsAnyTouchOverUI()
    {
        if (EventSystem.current == null) return false;

        if (EventSystem.current.IsPointerOverGameObject()) return true;

        if (EnhancedTouchSupport.enabled)
        {
            var activeTouches = Touch.activeTouches;
            for (int i = 0; i < activeTouches.Count; i++)
            {
                if (EventSystem.current.IsPointerOverGameObject(activeTouches[i].touchId))
                    return true;
            }
        }

        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t.press.isPressed)
                {
                    if (EventSystem.current.IsPointerOverGameObject(t.touchId.ReadValue()))
                        return true;
                }
            }
        }

        return false;
    }
}
