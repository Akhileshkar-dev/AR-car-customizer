using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.XR;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class CarInteriorCameraController : MonoBehaviour
{
    [Header("Camera References")]
    public Camera targetCamera;
    public TrackedPoseDriver poseDriver;

    [Header("Car Reference")]
    public TapToPlace tapToPlace;
    private GameObject targetCar;

    [Header("Transition Settings")]
    [Tooltip("Duration in seconds for the smooth camera glide transition")]
    public float transitionDuration = 1.0f;

    [Header("Interior Camera Framing Tuning")]
    [Tooltip("Forward/backward offset relative to interior cabin length (negative = behind seats)")]
    public float zOffsetFactor = -0.32f;
    [Tooltip("Vertical offset relative to interior cabin height (positive = eye level)")]
    public float yOffsetFactor = 0.30f;
    [Tooltip("Left/right offset relative to interior cabin width (negative = driver side bias)")]
    public float xOffsetFactor = -0.12f;
    [Tooltip("Look target forward factor")]
    public float lookZFactor = 0.35f;
    [Tooltip("Look target vertical factor")]
    public float lookYFactor = -0.05f;

    [Header("360 Look Settings")]
    [Tooltip("Sensitivity of finger swipe rotation")]
    public float swipeSensitivity = 0.15f;
    [Tooltip("Sensitivity of mouse drag rotation in the Unity Editor")]
    public float mouseSensitivity = 0.15f;
    [Tooltip("Smoothing speed for 360 look interpolation")]
    public float rotationSmoothing = 18f;
    [Tooltip("Minimum vertical pitch angle in degrees (looking down)")]
    public float minPitch = -45f;
    [Tooltip("Maximum vertical pitch angle in degrees (looking up)")]
    public float maxPitch = 55f;

    public bool IsInInteriorView { get; private set; } = false;

    private bool isTransitioning = false;
    public bool IsInOrTransitioningInterior => IsInInteriorView || isTransitioning;
    private Coroutine transitionCoroutine;

    private bool hasCabinSnapshot;
    private Vector3 savedExteriorPos;
    private Quaternion savedExteriorRot;
    private float savedNearClip = 0.3f;
    private bool savedPoseDriverEnabled = false;

    // 360 Interactive Look State
    private Vector3 savedInteriorPos;
    private Quaternion baseCabinRot;
    private float currentYaw = 0f;
    private float targetYaw = 0f;
    private float currentPitch = 0f;
    private float targetPitch = 0f;

    // Touch look state (Mobile)
    private bool isTouchLooking = false;
    private Vector2 lastTouchPos;
    private bool touchStartedOnUI = false;

    // Mouse look state (Unity Editor / Desktop)
    private bool isMouseLooking = false;
    private Vector2 lastMousePos;
    private bool mouseStartedOnUI = false;

    public static CarInteriorCameraController GetOrCreateActiveInstance()
    {
        // 1. Look for existing active instance
        CarInteriorCameraController[] all = UnityEngine.Object.FindObjectsByType<CarInteriorCameraController>(FindObjectsInactive.Include);
        foreach (var c in all)
        {
            if (c != null && c.gameObject.activeInHierarchy)
            {
                return c;
            }
        }

        // 2. Attach directly to the active Main Camera
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = GameObject.FindWithTag("MainCamera");
            if (camObj != null) cam = camObj.GetComponent<Camera>();
        }
        if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

        if (cam != null && cam.gameObject.activeInHierarchy)
        {
            CarInteriorCameraController camCtrl = cam.GetComponent<CarInteriorCameraController>();
            if (camCtrl == null)
            {
                camCtrl = cam.gameObject.AddComponent<CarInteriorCameraController>();
            }
            return camCtrl;
        }

        // 3. Fallback: create a dedicated active GameObject that won't be disabled by panel changes
        GameObject runner = new GameObject("CarInteriorCameraRunner");
        runner.SetActive(true);
        return runner.AddComponent<CarInteriorCameraController>();
    }

    void Awake()
    {
        InitializeReferences();
    }

    void Start()
    {
        InitializeReferences();
    }

    void OnEnable()
    {
        if (!Application.isEditor)
        {
            EnhancedTouchSupport.Enable();
        }
    }

    void OnDisable()
    {
        isTouchLooking = false;
        touchStartedOnUI = false;
        isMouseLooking = false;
        mouseStartedOnUI = false;
    }

    private void InitializeReferences()
    {
        if (targetCamera == null)
        {
            targetCamera = LocateMainCamera();
        }

        if (targetCamera != null && poseDriver == null)
        {
            poseDriver = targetCamera.GetComponent<TrackedPoseDriver>();
        }

        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }
    }

    void Update()
    {
        if (IsInInteriorView && !isTransitioning)
        {
            // If car gets destroyed or disabled while in interior view, return safely
            if (targetCar == null || !targetCar.activeInHierarchy)
            {
                ExitInteriorView();
                return;
            }

            if (targetCamera == null)
            {
                targetCamera = LocateMainCamera();
            }

            if (targetCamera != null)
            {
                // Lock position at interior eye-level position
                targetCamera.transform.position = savedInteriorPos;

                // Process 360-degree look input (Touch on Android, Mouse in Editor)
                HandleLookInput();

                // Smoothly update camera rotation
                ApplyLookRotation();
            }
        }
    }

    private void HandleLookInput()
    {
        // 1. Android Touchscreen Input
        HandleTouchInput();

        // 2. Unity Editor / Desktop Mouse Drag Input
        HandleMouseInput();
    }

    private void HandleTouchInput()
    {
        Vector2 delta = Vector2.zero;
        bool hasDelta = false;

        // Primary: Touchscreen.current
        if (Touchscreen.current != null)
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

            if (pressedCount == 1 && singleTouch != null)
            {
                Vector2 pos = singleTouch.position.ReadValue();
                int touchId = singleTouch.touchId.ReadValue();
                var phase = singleTouch.phase.ReadValue();

                if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (!IsPointerOverUI(touchId, pos))
                    {
                        isTouchLooking = true;
                        touchStartedOnUI = false;
                        lastTouchPos = pos;
                    }
                    else
                    {
                        isTouchLooking = false;
                        touchStartedOnUI = true;
                    }
                }
                else if ((phase == UnityEngine.InputSystem.TouchPhase.Moved || phase == UnityEngine.InputSystem.TouchPhase.Stationary) && isTouchLooking && !touchStartedOnUI)
                {
                    delta = pos - lastTouchPos;
                    lastTouchPos = pos;
                    hasDelta = true;
                }
                else if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    isTouchLooking = false;
                    touchStartedOnUI = false;
                }
            }
            else
            {
                isTouchLooking = false;
                touchStartedOnUI = false;
            }
        }
        // Fallback: EnhancedTouch if Touchscreen.current was not available
        else if (EnhancedTouchSupport.enabled && Touch.activeTouches.Count > 0)
        {
            var activeTouches = Touch.activeTouches;
            if (activeTouches.Count == 1)
            {
                var t = activeTouches[0];
                Vector2 pos = t.screenPosition;

                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (!IsPointerOverUI(t.touchId, pos))
                    {
                        isTouchLooking = true;
                        touchStartedOnUI = false;
                        lastTouchPos = pos;
                    }
                    else
                    {
                        isTouchLooking = false;
                        touchStartedOnUI = true;
                    }
                }
                else if (t.phase == UnityEngine.InputSystem.TouchPhase.Moved && isTouchLooking && !touchStartedOnUI)
                {
                    delta = pos - lastTouchPos;
                    lastTouchPos = pos;
                    hasDelta = true;
                }
                else if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    isTouchLooking = false;
                    touchStartedOnUI = false;
                }
            }
            else
            {
                isTouchLooking = false;
                touchStartedOnUI = false;
            }
        }
        else
        {
            isTouchLooking = false;
            touchStartedOnUI = false;
        }

        if (hasDelta && isTouchLooking && !touchStartedOnUI)
        {
            targetYaw += delta.x * swipeSensitivity;
            targetPitch -= delta.y * swipeSensitivity;
            targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
        }
    }

    private void HandleMouseInput()
    {
        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (!IsPointerOverUI(-1, mousePos))
            {
                isMouseLooking = true;
                mouseStartedOnUI = false;
                lastMousePos = mousePos;
            }
            else
            {
                isMouseLooking = false;
                mouseStartedOnUI = true;
            }
        }
        else if (Mouse.current.leftButton.isPressed)
        {
            // If the mouse button was already held down before looking was registered
            if (!isMouseLooking && !mouseStartedOnUI)
            {
                if (!IsPointerOverUI(-1, mousePos))
                {
                    isMouseLooking = true;
                    mouseStartedOnUI = false;
                    lastMousePos = mousePos;
                }
                else
                {
                    isMouseLooking = false;
                    mouseStartedOnUI = true;
                }
            }

            if (isMouseLooking && !mouseStartedOnUI)
            {
                Vector2 delta = mousePos - lastMousePos;
                lastMousePos = mousePos;

                if (delta.sqrMagnitude > 0.0001f)
                {
                    float sens = mouseSensitivity > 0f ? mouseSensitivity : swipeSensitivity;

                    // Horizontal drag = camera yaw (360 degrees)
                    targetYaw += delta.x * sens;

                    // Vertical drag = camera pitch (clamped)
                    targetPitch -= delta.y * sens;
                    targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
                }
            }
        }
        else
        {
            isMouseLooking = false;
            mouseStartedOnUI = false;
        }
    }

    private void ApplyLookRotation()
    {
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, Time.deltaTime * rotationSmoothing);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * rotationSmoothing);

        Vector3 carUp = targetCar != null ? targetCar.transform.up : Vector3.up;

        // 1. Yaw rotation around the car's up axis (360 degrees)
        Quaternion yawRot = Quaternion.AngleAxis(currentYaw, carUp);

        // 2. Pitch rotation around the camera's local right axis (clamped)
        Vector3 rightAxis = yawRot * (baseCabinRot * Vector3.right);
        Quaternion pitchRot = Quaternion.AngleAxis(currentPitch, rightAxis);

        targetCamera.transform.rotation = pitchRot * yawRot * baseCabinRot;
    }

    private bool IsPointerOverUI(int touchId, Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        // 1. Direct EventSystem check
        if (touchId >= 0)
        {
            if (EventSystem.current.IsPointerOverGameObject(touchId)) return true;
        }
        else
        {
            if (EventSystem.current.IsPointerOverGameObject()) return true;
        }

        // 2. Raycast check for Canvas graphics (buttons, panels)
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = screenPos;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var r in results)
        {
            if (r.gameObject != null && r.gameObject.GetComponentInParent<Canvas>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private Camera LocateMainCamera()
    {
        Camera cam = Camera.main;
        if (cam != null) return cam;

        GameObject camObj = GameObject.FindWithTag("MainCamera");
        if (camObj != null) return camObj.GetComponent<Camera>();

        return UnityEngine.Object.FindAnyObjectByType<Camera>();
    }

    private GameObject GetTargetCar()
    {
        if (tapToPlace == null)
        {
            tapToPlace = UnityEngine.Object.FindAnyObjectByType<TapToPlace>();
        }

        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != null) return placedCar;
        }

        // Never bind the selected Elantra to the scene Audi before placement.
        if (ElantraInterior.IsSelected) return null;
        GameObject sceneCar = GameObject.Find("AR_R8_Customizer");
        if (sceneCar != null) return sceneCar;

        CarColorChanger colorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        if (colorChanger != null) return colorChanger.gameObject;

        return null;
    }

    public bool CalculateCabinCameraPose(GameObject car, out Vector3 cameraWorldPos, out Quaternion cameraWorldRot)
    {
        cameraWorldPos = Vector3.zero;
        cameraWorldRot = Quaternion.identity;

        if (car == null) return false;

        if (car.TryGetComponent<ElantraInterior>(out var cabin))
        {
            if (!cabin.driverEyePoint || !cabin.dashboardLookTarget) return false;
            cameraWorldPos = cabin.driverEyePoint.position;
            Vector3 direction = cabin.dashboardLookTarget.position - cameraWorldPos;
            if (direction.sqrMagnitude < 1e-10f) return false;
            cameraWorldRot = Quaternion.LookRotation(direction, car.transform.up);
            return true;
        }

        Transform carTr = car.transform;

        // 1. Gather all interior renderers
        List<Renderer> interiorRenderers = new List<Renderer>();
        CarInteriorColorChanger colorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
        if (colorChanger != null)
        {
            interiorRenderers = colorChanger.GetInteriorRenderers();
        }

        if (interiorRenderers.Count == 0)
        {
            Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in allRenderers)
            {
                if (r == null) continue;
                string objName = r.gameObject.name;
                bool isKnownMesh = objName == "Mesh34" || objName == "Mesh35" || objName == "Mesh36" ||
                                   objName == "Mesh38" || objName == "Mesh39" || objName == "Mesh40";

                bool hasInteriorMat = false;
                if (r.sharedMaterials != null)
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m != null && (m.name.Contains("interior_1") || m.name.Contains("interior_2")))
                        {
                            hasInteriorMat = true;
                            break;
                        }
                    }
                }

                if (isKnownMesh || hasInteriorMat)
                {
                    interiorRenderers.Add(r);
                }
            }
        }

        // 2. Compute local bounding box of interior relative to the car transform
        Bounds localBounds = new Bounds();
        bool hasLocalBounds = false;

        foreach (Renderer r in interiorRenderers)
        {
            if (r == null) continue;
            Vector3 bMin = r.bounds.min;
            Vector3 bMax = r.bounds.max;
            Vector3[] corners = new Vector3[]
            {
                new Vector3(bMin.x, bMin.y, bMin.z),
                new Vector3(bMin.x, bMin.y, bMax.z),
                new Vector3(bMin.x, bMax.y, bMin.z),
                new Vector3(bMin.x, bMax.y, bMax.z),
                new Vector3(bMax.x, bMin.y, bMin.z),
                new Vector3(bMax.x, bMin.y, bMax.z),
                new Vector3(bMax.x, bMax.y, bMin.z),
                new Vector3(bMax.x, bMax.y, bMax.z)
            };

            foreach (Vector3 pt in corners)
            {
                Vector3 localPt = carTr.InverseTransformPoint(pt);
                if (!hasLocalBounds)
                {
                    localBounds = new Bounds(localPt, Vector3.zero);
                    hasLocalBounds = true;
                }
                else
                {
                    localBounds.Encapsulate(localPt);
                }
            }
        }

        // If no interior bounds found, fall back to car's overall bounds
        if (!hasLocalBounds)
        {
            Renderer[] allRenderers = car.GetComponentsInChildren<Renderer>(false);
            if (allRenderers.Length == 0) return false;

            Bounds overallBounds = allRenderers[0].bounds;
            for (int i = 1; i < allRenderers.Length; i++) overallBounds.Encapsulate(allRenderers[i].bounds);

            Vector3 localCenter = carTr.InverseTransformPoint(overallBounds.center);
            localBounds = new Bounds(localCenter, carTr.InverseTransformVector(overallBounds.size));
        }

        // 3. Compute optimal camera position and look target in local space
        // Position: between & slightly behind front seats, eye level, framing cockpit
        Vector3 localCamPos = localBounds.center + new Vector3(
            localBounds.extents.x * xOffsetFactor,
            localBounds.extents.y * yOffsetFactor,
            localBounds.extents.z * zOffsetFactor
        );

        // Look Target: forward into dashboard, steering wheel, and passenger area
        Vector3 localLookTarget = localBounds.center + new Vector3(
            0f,
            localBounds.extents.y * lookYFactor,
            localBounds.extents.z * lookZFactor
        );

        cameraWorldPos = carTr.TransformPoint(localCamPos);
        Vector3 lookWorldPos = carTr.TransformPoint(localLookTarget);
        cameraWorldRot = Quaternion.LookRotation((lookWorldPos - cameraWorldPos).normalized, carTr.up);

        return true;
    }

    public void EnterInteriorView()
    {
        if (!gameObject.activeInHierarchy)
        {
            CarInteriorCameraController activeCtrl = GetOrCreateActiveInstance();
            if (activeCtrl != null && activeCtrl != this)
            {
                activeCtrl.EnterInteriorView();
                return;
            }
        }

        if (IsInInteriorView && !isTransitioning) return;

        GameObject car = GetTargetCar();
        if (car == null)
        {
            Debug.LogWarning("CarInteriorCameraController: No car placed yet to enter interior view.");
            return;
        }

        targetCar = car;

        if (targetCamera == null)
        {
            targetCamera = LocateMainCamera();
        }
        if (targetCamera == null)
        {
            Debug.LogError("CarInteriorCameraController: Main Camera not found!");
            return;
        }

        if (!CalculateCabinCameraPose(targetCar, out Vector3 targetPos, out Quaternion targetRot))
        {
            Debug.LogWarning("CarInteriorCameraController: Could not calculate cabin camera pose.");
            return;
        }

        // Cache exterior state on entry
        // Reopening during an Elantra exit must retain the original AR pose.
        if (!IsInInteriorView && !hasCabinSnapshot)
        {
            hasCabinSnapshot = car.TryGetComponent<ElantraInterior>(out _);
            savedExteriorPos = targetCamera.transform.position;
            savedExteriorRot = targetCamera.transform.rotation;
            savedNearClip = targetCamera.nearClipPlane;

            if (poseDriver == null)
            {
                poseDriver = targetCamera.GetComponent<TrackedPoseDriver>();
            }
            if (poseDriver != null)
            {
                savedPoseDriverEnabled = poseDriver.enabled;
                poseDriver.enabled = false;
            }

            PauseCarInteraction(true);
        }

        savedInteriorPos = targetPos;
        baseCabinRot = targetRot;
        currentYaw = 0f;
        targetYaw = 0f;
        currentPitch = 0f;
        targetPitch = 0f;
        isTouchLooking = false;
        touchStartedOnUI = false;
        isMouseLooking = false;
        mouseStartedOnUI = false;

        // Set near clip plane small enough so interior meshes (steering wheel, seats) are not clipped
        float nearClip = Mathf.Min(savedNearClip, 0.015f);
        targetCamera.nearClipPlane = car.TryGetComponent<ElantraInterior>(out var cabin)
            ? cabin.CameraNearClip(nearClip) : nearClip;

        IsInInteriorView = true;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(AnimateTransition(
            targetCamera.transform.position,
            targetCamera.transform.rotation,
            targetPos,
            targetRot,
            () =>
            {
                Debug.Log("CarInteriorCameraController: Camera entered car cabin smoothly. 360 interactive look active.");
            }
        ));
    }

    public void ExitInteriorView()
    {
        if (!gameObject.activeInHierarchy)
        {
            CarInteriorCameraController activeCtrl = GetOrCreateActiveInstance();
            if (activeCtrl != null && activeCtrl != this)
            {
                activeCtrl.ExitInteriorView();
                return;
            }
        }

        if (!IsInInteriorView && !isTransitioning) return;

        if (targetCamera == null) targetCamera = LocateMainCamera();
        if (targetCamera == null) return;

        IsInInteriorView = false;
        isTouchLooking = false;
        touchStartedOnUI = false;
        isMouseLooking = false;
        mouseStartedOnUI = false;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(AnimateTransition(
            targetCamera.transform.position,
            targetCamera.transform.rotation,
            savedExteriorPos,
            savedExteriorRot,
            () =>
            {
                hasCabinSnapshot = false;
                // Restore near clip plane
                targetCamera.nearClipPlane = savedNearClip;

                // Re-enable AR pose driver
                if (poseDriver != null && savedPoseDriverEnabled)
                {
                    poseDriver.enabled = true;
                }

                // Resume car drag & pinch scale
                PauseCarInteraction(false);

                currentYaw = 0f;
                targetYaw = 0f;
                currentPitch = 0f;
                targetPitch = 0f;

                Debug.Log("CarInteriorCameraController: Camera returned to exterior AR view smoothly.");
            }
        ));
    }

    /// <summary>
    /// Immediately exits Interior View without animation lag, restoring TrackedPoseDriver,
    /// exterior camera pose, near clip, and car drag/scale interactions. Used during Master Reset.
    /// </summary>
    public void ExitInteriorViewImmediate()
    {
        if (!gameObject.activeInHierarchy)
        {
            CarInteriorCameraController activeCtrl = GetOrCreateActiveInstance();
            if (activeCtrl != null && activeCtrl != this)
            {
                activeCtrl.ExitInteriorViewImmediate();
                return;
            }
        }

        if (!hasCabinSnapshot && ElantraInterior.IsSelected) return;

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        isTransitioning = false;
        IsInInteriorView = false;
        isTouchLooking = false;
        touchStartedOnUI = false;
        isMouseLooking = false;
        mouseStartedOnUI = false;

        if (targetCamera == null) targetCamera = LocateMainCamera();
        if (targetCamera != null)
        {
            if (hasCabinSnapshot || savedExteriorPos != Vector3.zero)
            {
                targetCamera.transform.position = savedExteriorPos;
                targetCamera.transform.rotation = savedExteriorRot;
            }
            targetCamera.nearClipPlane = savedNearClip;
        }

        if (poseDriver == null && targetCamera != null)
        {
            poseDriver = targetCamera.GetComponent<TrackedPoseDriver>();
        }
        if (poseDriver != null)
        {
            poseDriver.enabled = !hasCabinSnapshot || savedPoseDriverEnabled;
        }
        hasCabinSnapshot = false;

        PauseCarInteraction(false);

        currentYaw = 0f;
        targetYaw = 0f;
        currentPitch = 0f;
        targetPitch = 0f;

        Debug.Log("CarInteriorCameraController: Camera immediately returned to exterior AR view.");
    }

    public void ToggleInteriorView()
    {
        if (!gameObject.activeInHierarchy)
        {
            CarInteriorCameraController activeCtrl = GetOrCreateActiveInstance();
            if (activeCtrl != null && activeCtrl != this)
            {
                activeCtrl.ToggleInteriorView();
                return;
            }
        }

        if (IsInInteriorView)
        {
            ExitInteriorView();
        }
        else
        {
            EnterInteriorView();
        }
    }

    private IEnumerator AnimateTransition(Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot, Action onComplete)
    {
        isTransitioning = true;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            targetCamera.transform.position = Vector3.Lerp(fromPos, toPos, smoothT);
            targetCamera.transform.rotation = Quaternion.Slerp(fromRot, toRot, smoothT);

            yield return null;
        }

        targetCamera.transform.position = toPos;
        targetCamera.transform.rotation = toRot;
        isTransitioning = false;

        onComplete?.Invoke();
    }

    private void PauseCarInteraction(bool pause)
    {
        ARCarDragController dragCtrl = UnityEngine.Object.FindAnyObjectByType<ARCarDragController>();
        if (dragCtrl != null) dragCtrl.enabled = !pause;

        ARCarPinchScale pinchCtrl = UnityEngine.Object.FindAnyObjectByType<ARCarPinchScale>();
        if (pinchCtrl != null) pinchCtrl.enabled = !pause;
    }
}
