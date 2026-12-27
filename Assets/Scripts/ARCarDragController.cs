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
    [Tooltip("Smoothing speed when moving car across AR floor during drag preview")]
    public float smoothSpeed = 22f;

    [Tooltip("Minimum drag distance in screen pixels to initiate drag preview")]
    public float dragThresholdPixels = 20f;

    [Header("Placement Lock")]
    [Tooltip("When true, positional dragging is disabled.")]
    public bool isPositionLocked = false;

    private GameObject targetCar;
    private GameObject rotationPivot;

    private ARCarRotationButton rotationButton;
    private CarInteriorCameraController interiorCameraController;

    // Stage A: Drag preview state
    private bool isDragging = false;
    public bool IsDragging => isDragging;

    private bool isPotentialDrag = false;
    private Vector2 dragStartScreenPos = Vector2.zero;
    private Vector3 preDragPivotPos = Vector3.zero;
    private Quaternion preDragPivotRot = Quaternion.identity;

    private Vector3 dragOffset = Vector3.zero;
    private float currentGroundY = 0f;
    private float groundedHeightOffset = 0f;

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
        CancelDrag();
        EnhancedTouchSupport.Disable();
    }

    private void Start()
    {
        InitializeReferences();
    }

    public void InitializeReferences()
    {
        if (tapToPlace == null) tapToPlace = FindAnyObjectByType<TapToPlace>();
        if (arRaycastManager == null) arRaycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (pinchScale == null) pinchScale = GetComponent<ARCarPinchScale>();
        if (pinchScale == null) pinchScale = FindAnyObjectByType<ARCarPinchScale>();
        if (rotationButton == null) rotationButton = FindAnyObjectByType<ARCarRotationButton>();
        EnsureInteriorCameraIfSupported();
        if (tapToPlace != null)
        {
            targetCar = tapToPlace.GetPlacedCar();
            rotationPivot = tapToPlace.GetRotationPivot();
            if (tapToPlace.GetGroundAnchorY() != 0f) currentGroundY = tapToPlace.GetGroundAnchorY();
        }
    }

    private void EnsureInteriorCameraIfSupported()
    {
        if (interiorCameraController != null) return;

        CarData car = SelectedCarSession.SelectedCar;
        if (car == null || car.SupportsInterior)
            interiorCameraController = CarInteriorCameraController.GetOrCreateActiveInstance();
    }

    private void Update()
    {
        // Re-check references dynamically if not yet assigned
        if (tapToPlace == null) tapToPlace = FindAnyObjectByType<TapToPlace>();
        if (tapToPlace == null || !tapToPlace.IsCarPlaced())
        {
            isDragging = false;
            isPotentialDrag = false;
            return;
        }

        if (targetCar == null) targetCar = tapToPlace.GetPlacedCar();
        if (rotationPivot == null) rotationPivot = tapToPlace.GetRotationPivot();

        HandleDragInput();
    }

    private void HandleDragInput()
    {
        if (isPositionLocked)
        {
            CancelDrag();
            return;
        }

        // Camera Interior mode takes absolute priority over dragging
        EnsureInteriorCameraIfSupported();
        if (interiorCameraController != null && interiorCameraController.IsInInteriorView)
        {
            CancelDrag();
            return;
        }

        // Car rotation button takes priority
        if (rotationButton == null)
        {
            rotationButton = FindAnyObjectByType<ARCarRotationButton>();
        }
        if (rotationButton != null && rotationButton.IsRotating)
        {
            CancelDrag();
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

        // MULTI-TOUCH RULE: If 2 or more touches are active, or pinch is in progress, cancel drag immediately
        if (activeTouchCount > 1 || (pinchScale != null && pinchScale.IsPinching))
        {
            CancelDrag();
            return;
        }

        // Handle finger lifted or no touches
        if (activeTouchCount == 0 || touchPhase == 2)
        {
            if (isDragging)
            {
                // STAGE B — COMMIT ON RELEASE
                CommitDrag();
            }
            else
            {
                // Was just a tap or released without dragging past threshold
                isPotentialDrag = false;
                isDragging = false;
            }
            return;
        }

        // UI TOUCH PROTECTION: Do not begin drag if touching UI
        if (touchPhase == 0)
        {
            if (IsAnyTouchOverUI())
            {
                isPotentialDrag = false;
                isDragging = false;
                return;
            }

            TryStartTouchOnCar(touchPos);
            return;
        }

        // Handle active movement or stationary held touch
        if (touchPhase == 1)
        {
            if (isPotentialDrag && !isDragging)
            {
                // Check if finger moved beyond drag threshold to initiate intentional drag
                float threshold = Screen.dpi > 0 ? Mathf.Max(dragThresholdPixels, 0.15f * Screen.dpi) : dragThresholdPixels;
                if (Vector2.Distance(touchPos, dragStartScreenPos) >= threshold)
                {
                    // Threshold exceeded: Enter STAGE A — DRAG PREVIEW
                    StartDragPreview(touchPos);
                }
            }
            else if (isDragging)
            {
                // Continuously update preview position in world space
                ExecuteDragPreview(touchPos);
            }
        }
    }

    private void TryStartTouchOnCar(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);

        // Verify touch started directly on the car (bounds or colliders)
        if (!IsTouchOnCar(ray))
        {
            isPotentialDrag = false;
            isDragging = false;
            return;
        }

        isPotentialDrag = true;
        isDragging = false;
        dragStartScreenPos = screenPos;
    }

    private void StartDragPreview(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null || rotationPivot == null || targetCar == null)
        {
            isPotentialDrag = false;
            isDragging = false;
            return;
        }

        Ray ray = cam.ScreenPointToRay(screenPos);
        Vector3 planePoint;
        if (RaycastGroundPlane(screenPos, ray, out planePoint))
        {
            currentGroundY = planePoint.y;

            // Capture exact world transform before drag
            preDragPivotPos = rotationPivot.transform.position;
            preDragPivotRot = rotationPivot.transform.rotation;

            // Preserve natural touch offset from car center
            dragOffset = new Vector3(preDragPivotPos.x - planePoint.x, 0f, preDragPivotPos.z - planePoint.z);

            // Ground-aware height offset
            groundedHeightOffset = preDragPivotPos.y - currentGroundY;

            // STAGE A: Temporarily unparent ShowroomRotationPivot from standalone anchor
            // THE STANDALONE AR_CarAnchor REMAINS COMPLETELY STATIONARY AT ITS WORLD LOCATION!
            rotationPivot.transform.SetParent(null, true);

            isDragging = true;
            isPotentialDrag = false;

            Debug.Log("[Drag] Intentional drag started");
        }
        else
        {
            isPotentialDrag = false;
            isDragging = false;
        }
    }

    private void ExecuteDragPreview(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null || rotationPivot == null || targetCar == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);
        Vector3 planePoint;
        if (RaycastGroundPlane(screenPos, ray, out planePoint))
        {
            currentGroundY = planePoint.y;

            // Calculate target position on floor with preserved drag offset
            float targetX = planePoint.x + dragOffset.x;
            float targetZ = planePoint.z + dragOffset.z;
            float targetY = currentGroundY + groundedHeightOffset;

            Vector3 desiredPos = new Vector3(targetX, targetY, targetZ);

            // Smoothly move car to new ground position
            Vector3 currentPos = rotationPivot.transform.position;
            Vector3 newPos = Vector3.Lerp(currentPos, desiredPos, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
            rotationPivot.transform.position = newPos;

            // Maintain exact car rotation during positional drag
            rotationPivot.transform.rotation = preDragPivotRot;

            // Sync updated horizontal position to pinch controller
            if (pinchScale != null)
            {
                pinchScale.UpdateHorizontalAnchor(newPos.x, newPos.z, currentGroundY);
            }
        }
    }

    private void CommitDrag()
    {
        if (!isDragging)
        {
            isPotentialDrag = false;
            return;
        }

        isDragging = false;
        isPotentialDrag = false;

        if (rotationPivot == null || tapToPlace == null) return;

        // 1. Exact wheel grounding at release location
        tapToPlace.PerformFinalGrounding(currentGroundY);

        // 2. Final grounded world pose
        Vector3 finalGroundedPos = rotationPivot.transform.position;
        Quaternion finalGroundedRot = rotationPivot.transform.rotation;

        // 3. STAGE B — COMMIT ON RELEASE:
        // - Creates NEW standalone AR_CarAnchor at final world pose
        // - Parents ShowroomRotationPivot to the NEW anchor (worldPositionStays = true)
        // - Updates placedAnchor
        // - Only then destroys / retires the OLD anchor
        tapToPlace.CommitNewAnchor(finalGroundedPos, finalGroundedRot);

        // 4. Update pinch controller horizontal anchor
        if (pinchScale != null)
        {
            pinchScale.UpdateHorizontalAnchor(finalGroundedPos.x, finalGroundedPos.z, currentGroundY);
        }

        Debug.Log("[Drag] New anchor committed");
    }

    public void CancelDrag()
    {
        if (isDragging)
        {
            isDragging = false;
            isPotentialDrag = false;

            // Restore previous anchored relationship and position
            if (tapToPlace != null)
            {
                tapToPlace.RestorePreviousAnchor(preDragPivotPos, preDragPivotRot);
            }
            else if (rotationPivot != null)
            {
                rotationPivot.transform.position = preDragPivotPos;
                rotationPivot.transform.rotation = preDragPivotRot;
            }

            if (pinchScale != null)
            {
                pinchScale.UpdateHorizontalAnchor(preDragPivotPos.x, preDragPivotPos.z, currentGroundY);
            }

            Debug.Log("[ARCarDragController] Drag cancelled: restored previous anchored position.");
        }
        else
        {
            isPotentialDrag = false;
        }
    }

    private bool RaycastGroundPlane(Vector2 screenPos, Ray ray, out Vector3 groundPoint)
    {
        // 1. ARRaycastManager against detected horizontal planes
        if (arRaycastManager != null && arRaycastManager.Raycast(screenPos, s_Hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds))
        {
            for (int i = 0; i < s_Hits.Count; i++)
            {
                ARPlane plane = s_Hits[i].trackable as ARPlane;
                if (plane == null || plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.HorizontalDown)
                {
                    groundPoint = s_Hits[i].pose.position;
                    return true;
                }
            }
        }

        // 2. Fallback: mathematical horizontal plane at current floor height
        float groundLevel = currentGroundY != 0f ? currentGroundY : (tapToPlace != null ? tapToPlace.GetGroundAnchorY() : (rotationPivot != null ? rotationPivot.transform.position.y : 0f));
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
        if (isDragging)
        {
            CommitDrag();
        }
        else
        {
            isPotentialDrag = false;
            isDragging = false;
        }
    }

    public void ResetDragState()
    {
        isDragging = false;
        isPotentialDrag = false;
        dragStartScreenPos = Vector2.zero;
        dragOffset = Vector3.zero;
        preDragPivotPos = Vector3.zero;
        preDragPivotRot = Quaternion.identity;
        groundedHeightOffset = 0f;
        isPositionLocked = false;
        s_Hits.Clear();

        InitializeReferences();
    }

    public void SetPositionLock(bool locked)
    {
        isPositionLocked = locked;
        if (locked) CancelDrag();
    }
}
