using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class ARCarDragController : MonoBehaviour
{
    [Header("References")]
    public TapToPlace tapToPlace;
    public ARRaycastManager arRaycastManager;
    public ARCarPinchScale pinchScale;

    [Header("Drag Settings")]
    [Tooltip("Smoothing speed when moving car across AR floor")]
    public float smoothSpeed = 22f;

    private GameObject targetCar;
    private GameObject rotationPivot;
    private bool isDragging = false;
    private Vector3 dragOffset = Vector3.zero;
    private float currentGroundY = 0f;
    private float h0 = 0f;
    private float baseScale = 0.03f;

    private static List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    private void Awake()
    {
        // Enforce single active instance
        ARCarDragController[] existing = FindObjectsByType<ARCarDragController>();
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
        isDragging = false;
    }

    private void Start()
    {
        if (tapToPlace == null) tapToPlace = FindAnyObjectByType<TapToPlace>();
        if (arRaycastManager == null) arRaycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (pinchScale == null) pinchScale = GetComponent<ARCarPinchScale>();
        if (pinchScale == null) pinchScale = FindAnyObjectByType<ARCarPinchScale>();
    }

    private void Update()
    {
        if (tapToPlace == null) tapToPlace = FindAnyObjectByType<TapToPlace>();
        if (arRaycastManager == null) arRaycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (pinchScale == null) pinchScale = GetComponent<ARCarPinchScale>();

        if (tapToPlace == null || !tapToPlace.IsCarPlaced())
        {
            isDragging = false;
            return;
        }

        targetCar = tapToPlace.GetPlacedCar();
        rotationPivot = tapToPlace.GetRotationPivot();

        if (targetCar == null || rotationPivot == null)
        {
            isDragging = false;
            return;
        }

        baseScale = tapToPlace.GetCarScale();
        if (baseScale <= 0f) baseScale = 0.03f;

        HandleDragInput();
    }

    private void HandleDragInput()
    {
        // Check if touch is over UI buttons or panels
        if (IsAnyTouchOverUI())
        {
            isDragging = false;
            return;
        }

        Vector2 touchPos = Vector2.zero;
        int touchPhase = -1; // 0 = Began, 1 = Moved/Stationary, 2 = Ended/Canceled
        int activeTouchCount = 0;

        // 1. Primary: EnhancedTouch API
        if (EnhancedTouchSupport.enabled)
        {
            var activeTouches = Touch.activeTouches;
            activeTouchCount = activeTouches.Count;

            if (activeTouchCount == 1)
            {
                var t = activeTouches[0];
                touchPos = t.screenPosition;
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began) touchPhase = 0;
                else if (t.phase == UnityEngine.InputSystem.TouchPhase.Moved || t.phase == UnityEngine.InputSystem.TouchPhase.Stationary) touchPhase = 1;
                else if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) touchPhase = 2;
            }
        }

        // 2. Fallback: Touchscreen.current
        if (activeTouchCount == 0 && Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            int pressedCount = 0;
            UnityEngine.InputSystem.Controls.TouchControl singleTouch = null;

            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                {
                    pressedCount++;
                    singleTouch = touches[i];
                }
            }

            activeTouchCount = pressedCount;

            if (pressedCount == 1 && singleTouch != null)
            {
                touchPos = singleTouch.position.ReadValue();
                var phase = singleTouch.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.Began) touchPhase = 0;
                else if (phase == UnityEngine.InputSystem.TouchPhase.Moved || phase == UnityEngine.InputSystem.TouchPhase.Stationary) touchPhase = 1;
                else if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled) touchPhase = 2;
            }
        }

        // Rule 8: If 2 or more touches are active, or pinch is in progress, pinch takes absolute priority
        if (activeTouchCount > 1 || (pinchScale != null && pinchScale.IsPinching))
        {
            isDragging = false;
            return;
        }

        // If no touches or finger released, stop dragging
        if (activeTouchCount == 0 || touchPhase == 2)
        {
            isDragging = false;
            return;
        }

        // Handle touch down on car to initiate drag
        if (touchPhase == 0)
        {
            TryStartDrag(touchPos);
            return;
        }

        // Handle active drag movement
        if (isDragging && touchPhase == 1)
        {
            ExecuteDrag(touchPos);
        }
    }

    private void TryStartDrag(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);

        // Verify touch started on the car (Rule 11 & 12)
        if (!IsTouchOnCar(ray))
        {
            isDragging = false;
            return;
        }

        // Calculate initial contact point on ground plane
        Vector3 planePoint;
        if (RaycastGroundPlane(screenPos, ray, out planePoint))
        {
            currentGroundY = planePoint.y;
            Vector3 pivotPos = rotationPivot.transform.position;

            // Preserve natural touch offset from car center (Rule 13)
            dragOffset = new Vector3(pivotPos.x - planePoint.x, 0f, pivotPos.z - planePoint.z);

            // Compute ground height offset parameters
            float initialPivotY = tapToPlace.GetOriginalPlacementPosition().y;
            float initialGroundY = tapToPlace.GetGroundAnchorY();
            h0 = initialPivotY - initialGroundY;

            isDragging = true;
            Debug.Log("ARCarDragController: Drag started from current car position");
        }
    }

    private void ExecuteDrag(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null || rotationPivot == null || targetCar == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);

        Vector3 planePoint;
        if (RaycastGroundPlane(screenPos, ray, out planePoint))
        {
            currentGroundY = planePoint.y;

            // Target ground position with preserved drag offset
            float targetX = planePoint.x + dragOffset.x;
            float targetZ = planePoint.z + dragOffset.z;

            // Ground-aware height compensation at current scale (Rule 3 & 5)
            float currentScale = targetCar.transform.localScale.x;
            float scaleRatio = baseScale > 0f ? (currentScale / baseScale) : 1f;
            float targetY = currentGroundY + (h0 * scaleRatio);

            Vector3 currentPos = rotationPivot.transform.position;
            Vector3 desiredPos = new Vector3(targetX, targetY, targetZ);

            // Smoothly move car to new ground position (Rule 14)
            Vector3 newPos = Vector3.Lerp(currentPos, desiredPos, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
            rotationPivot.transform.position = newPos;

            // Sync updated horizontal position to pinch controller (Rule 18)
            if (pinchScale != null)
            {
                pinchScale.UpdateHorizontalAnchor(newPos.x, newPos.z, currentGroundY);
            }
        }
    }

    private bool RaycastGroundPlane(Vector2 screenPos, Ray ray, out Vector3 groundPoint)
    {
        // 1. ARRaycastManager against detected planes (Rule 4)
        if (arRaycastManager != null && arRaycastManager.Raycast(screenPos, s_Hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds))
        {
            groundPoint = s_Hits[0].pose.position;
            return true;
        }

        // 2. Fallback: mathematical horizontal plane at current floor height
        float groundLevel = tapToPlace != null ? tapToPlace.GetGroundAnchorY() : rotationPivot.transform.position.y;
        Plane horizontalPlane = new Plane(Vector3.up, new Vector3(0f, groundLevel, 0f));
        if (horizontalPlane.Raycast(ray, out float enter))
        {
            groundPoint = ray.GetPoint(enter);
            return true;
        }

        groundPoint = Vector3.zero;
        return false;
    }

    private bool IsTouchOnCar(Ray ray)
    {
        if (rotationPivot == null && targetCar == null) return false;

        // 1. Physics raycast against colliders on car or pivot
        RaycastHit[] hits = Physics.RaycastAll(ray, 100f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; i++)
        {
            Transform t = hits[i].transform;
            if (rotationPivot != null && (t == rotationPivot.transform || t.IsChildOf(rotationPivot.transform)))
                return true;
            if (targetCar != null && (t == targetCar.transform || t.IsChildOf(targetCar.transform)))
                return true;
        }

        // 2. Raycast against combined visual bounds of car renderers
        if (targetCar != null)
        {
            Renderer[] renderers = targetCar.GetComponentsInChildren<Renderer>(false);
            if (renderers != null && renderers.Length > 0)
            {
                Bounds carBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i].enabled && renderers[i].gameObject.activeInHierarchy)
                    {
                        carBounds.Encapsulate(renderers[i].bounds);
                    }
                }

                // Generous tolerance margin for touch interaction
                carBounds.Expand(0.2f);
                if (carBounds.IntersectRay(ray))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsAnyTouchOverUI()
    {
        if (EventSystem.current == null) return false;
        if (EventSystem.current.IsPointerOverGameObject()) return true;

        if (EnhancedTouchSupport.enabled)
        {
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (EventSystem.current.IsPointerOverGameObject(touches[i].touchId))
                    return true;
            }
        }

        if (Touchscreen.current != null)
        {
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.isPressed)
                {
                    if (EventSystem.current.IsPointerOverGameObject(touches[i].touchId.ReadValue()))
                        return true;
                }
            }
        }

        return false;
    }

    public void StopDrag()
    {
        isDragging = false;
    }
}
