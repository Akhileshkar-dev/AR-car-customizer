using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.EventSystems;

public class TapToPlace : MonoBehaviour
{
    [Header("Detection Message")]
    public GameObject detectionPanel;
    public TMPro.TMP_Text instructionText;

    [Header("AR References")]
    public ARRaycastManager arRaycastManager;
    public ARAnchorManager arAnchorManager;
    public ARPlaneManager arPlaneManager;
    public ARSession arSession;

    [Header("Car")]
    public GameObject pointPrefab;

    [Header("Car Scale")]
    public float carScale = 0.03f;

    private float groundAnchorY = 0f;
    private Vector3 groundAnchorPosition = Vector3.zero;

    private bool hasCapturedInitialSnapshot = false;
    private Vector3 initialPlacementPosition = Vector3.zero;
    private Quaternion initialPlacementRotation = Quaternion.identity;
    private Vector3 initialPivotLocalPosition = Vector3.zero;
    private Quaternion initialPivotLocalRotation = Quaternion.identity;
    private float initialPlacementScale = 0.03f;
    private Vector3 initialCarLocalPosition = Vector3.zero;
    private Quaternion initialCarLocalRotation = Quaternion.identity;
    private Vector3 initialCarLocalScale = Vector3.one * 0.03f;

    private Vector3 originalPlacementPosition = Vector3.zero;
    private Quaternion originalPlacementRotation = Quaternion.identity;
    private Vector3 originalPivotLocalPosition = Vector3.zero;
    private float originalPlacementScale = 0.03f;
    private Vector3 originalCarLocalPosition = Vector3.zero;
    private Quaternion originalCarLocalRotation = Quaternion.identity;
    private Vector3 originalCarLocalScale = Vector3.one * 0.03f;

    [Header("Plane")]
    public HidePlaneAfterPlacement planeHider;

    [Header("Wheel Style")]
    public WheelStyleUI wheelStyleUI;

    private GameObject placedCar;
    private GameObject rotationPivot;
    private ARAnchor placedAnchor;

    private bool planeDetected = false;
    private bool carPlaced = false;

    private ARCarDragController dragController;

    // Tracking state debouncing
    private bool hasAcquiredTrackingOnce = false;
    private bool isDebouncedTrackingLost = false;
    private float trackingLostTimer = 0f;
    private float trackingRecoveredTimer = 0f;
    private const float TRACKING_LOST_DEBOUNCE_TIME = 0.35f;
    private const float TRACKING_RECOVER_DEBOUNCE_TIME = 0.20f;

    private static List<ARRaycastHit> hits =
        new List<ARRaycastHit>();


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("TapToPlace: STARTED");

        if (SelectedCarSession.HasSelectedCar)
        {
            pointPrefab = SelectedCarSession.SelectedCar.CarPrefab;
            if (SelectedCarSession.SelectedCar.DefaultARScale > 0f)
            {
                carScale = SelectedCarSession.SelectedCar.DefaultARScale;
            }
            Debug.Log($"TapToPlace: Loaded selected car '{SelectedCarSession.SelectedCar.CarName}' (scale={carScale})");
        }

        if (GetComponent<ARCarPinchScale>() == null)
        {
            gameObject.AddComponent<ARCarPinchScale>();
        }

        if (GetComponent<ARCarDragController>() == null)
        {
            gameObject.AddComponent<ARCarDragController>();
        }

        dragController = GetComponent<ARCarDragController>();
        if (dragController == null)
            dragController = FindAnyObjectByType<ARCarDragController>();

        if (arSession == null)
            arSession = FindAnyObjectByType<ARSession>();

        if (arRaycastManager == null)
            arRaycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (arRaycastManager == null)
            Debug.LogError("TapToPlace: Raycast Manager missing!");

        if (arPlaneManager == null)
            arPlaneManager = FindAnyObjectByType<ARPlaneManager>();
        if (arPlaneManager == null)
            Debug.LogError("TapToPlace: Plane Manager missing!");

        if (arAnchorManager == null)
            arAnchorManager = FindAnyObjectByType<ARAnchorManager>();
        if (arAnchorManager == null)
            Debug.LogError("TapToPlace: Anchor Manager missing!");

        if (pointPrefab == null)
            Debug.LogError("TapToPlace: Car Prefab missing!");

        // Show detection message initially
        if (detectionPanel != null)
            detectionPanel.SetActive(true);

        if (instructionText != null)
        {
            instructionText.text = "Scan the floor to detect a plane";
        }

        ButtonPressFeedback.EnsureAttachedToAllTargetButtons();
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        // 1. Update tracking state & debouncing (Read-Only)
        UpdateTrackingState();

        // 2. Update instruction message state machine (Read-Only)
        UpdateInstructionUI();

        // 3. Placement logic
        if (carPlaced)
            return;

        CheckForPlane();

        if (!planeDetected)
            return;

        CheckForTouch();
    }


    // =========================================================
    // TRACKING STATE DEBOUNCE
    // =========================================================

    private void UpdateTrackingState()
    {
        bool rawTrackingLost = IsARTrackingLost();

        if (rawTrackingLost)
        {
            trackingRecoveredTimer = 0f;
            trackingLostTimer += Time.deltaTime;
            if (trackingLostTimer >= TRACKING_LOST_DEBOUNCE_TIME)
            {
                isDebouncedTrackingLost = true;
            }
        }
        else
        {
            trackingLostTimer = 0f;
            trackingRecoveredTimer += Time.deltaTime;
            if (trackingRecoveredTimer >= TRACKING_RECOVER_DEBOUNCE_TIME)
            {
                isDebouncedTrackingLost = false;
            }
        }
    }

    private bool IsARTrackingLost()
    {
        // 1. If session has not yet tracked once, it is still starting up, not lost
        if (!hasAcquiredTrackingOnce)
        {
            if (ARSession.state == ARSessionState.SessionTracking ||
                (arSession != null && arSession.subsystem != null && arSession.subsystem.trackingState == TrackingState.Tracking))
            {
                hasAcquiredTrackingOnce = true;
            }
            return false;
        }

        // 2. Query notTrackingReason from subsystem or session
        NotTrackingReason reason = ARSession.notTrackingReason;
        if (arSession != null && arSession.subsystem != null)
        {
            reason = arSession.subsystem.notTrackingReason;
        }

        if (reason == NotTrackingReason.InsufficientFeatures ||
            reason == NotTrackingReason.InsufficientLight ||
            reason == NotTrackingReason.ExcessiveMotion ||
            reason == NotTrackingReason.Relocalizing)
        {
            return true;
        }

        // 3. Query trackingState from subsystem or session
        if (arSession != null && arSession.subsystem != null)
        {
            if (arSession.subsystem.trackingState == TrackingState.None ||
                arSession.subsystem.trackingState == TrackingState.Limited)
            {
                return true;
            }
        }
        else if (ARSession.state != ARSessionState.SessionTracking)
        {
            return true;
        }

        return false;
    }


    // =========================================================
    // INSTRUCTION MESSAGE STATE MACHINE (READ-ONLY)
    // =========================================================

    private void UpdateInstructionUI()
    {
        // Cache dragController reference if needed
        if (dragController == null)
            dragController = GetComponent<ARCarDragController>();
        if (dragController == null)
            dragController = FindAnyObjectByType<ARCarDragController>();

        // 0. While user is actively dragging the car, keep messages hidden
        if (dragController != null && dragController.IsDragging)
        {
            if (detectionPanel != null && detectionPanel.activeSelf)
                detectionPanel.SetActive(false);
            return;
        }

        // 1. Tracking lost / insufficient tracking has top priority when active
        if (isDebouncedTrackingLost)
        {
            ShowInstructionMessage("Don't move the camera");
            return;
        }

        // 2. Car is placed: hide placement detection message
        if (carPlaced)
        {
            if (detectionPanel != null && detectionPanel.activeSelf)
                detectionPanel.SetActive(false);
            return;
        }

        // 3. Valid plane detected + car not placed
        if (planeDetected)
        {
            ShowInstructionMessage("Plane detected \u2014 tap to place a car");
            return;
        }

        // 4. No valid plane yet: searching for plane
        ShowInstructionMessage("Scan the floor to detect a plane");
    }

    private void ShowInstructionMessage(string message)
    {
        if (detectionPanel != null && !detectionPanel.activeSelf)
        {
            detectionPanel.SetActive(true);
        }

        if (instructionText != null && instructionText.text != message)
        {
            instructionText.text = message;
        }
    }

    // =========================================================
    // CHECK PLANE
    // =========================================================

    private void CheckForPlane()
    {
        if (arPlaneManager == null)
            return;

        foreach (ARPlane plane in arPlaneManager.trackables)
        {
            if (plane.trackingState == TrackingState.Tracking &&
                (plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.HorizontalDown))
            {
                if (!planeDetected)
                {
                    planeDetected = true;

                    Debug.Log(
                        "TapToPlace: PLANE DETECTED!"
                    );
                }

                return;
            }
        }
    }


    // =========================================================
    // TOUCH
    // =========================================================

    private void CheckForTouch()
    {
        if (Touchscreen.current == null)
            return;

        if (!Touchscreen.current.primaryTouch.press
            .wasPressedThisFrame)
            return;

        // Don't place car when touching UI
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Vector2 touchPosition =
            Touchscreen.current.primaryTouch.position.ReadValue();

        Debug.Log(
            "TapToPlace: TOUCH = " + touchPosition
        );

        PlaceCar(touchPosition);
    }


    // =========================================================
    // PLACE CAR
    // =========================================================

    private void PlaceCar(Vector2 screenPosition)
    {
        if (carPlaced)
            return;

        if (arRaycastManager == null)
            return;

        if (pointPrefab == null)
            return;

        hits.Clear();

        bool hitSomething =
            arRaycastManager.Raycast(
                screenPosition,
                hits,
                TrackableType.PlaneWithinPolygon
            );

        if (!hitSomething)
        {
            Debug.LogWarning(
                "TapToPlace: NO PLANE AT TAP POSITION"
            );

            return;
        }

        int hitIndex = 0;
        if (SelectedCarSession.HasSelectedCar && SelectedCarSession.SelectedCar.CenterOnFloorHit)
        {
            hitIndex = hits.FindIndex(hit => hit.trackable is ARPlane plane &&
                plane.alignment == PlaneAlignment.HorizontalUp);
            if (hitIndex < 0) return;
        }
        Pose hitPose = hits[hitIndex].pose;
        ARPlane hitPlane = hits[hitIndex].trackable as ARPlane;

        if (hitPlane == null)
        {
            Debug.LogWarning(
                "TapToPlace: Hit object is not an AR Plane"
            );

            return;
        }

        // Require horizontal floor plane
        if (hitPlane.alignment != PlaneAlignment.HorizontalUp &&
            hitPlane.alignment != PlaneAlignment.HorizontalDown)
        {
            Debug.LogWarning(
                "TapToPlace: Hit plane is not a horizontal floor plane!"
            );

            return;
        }

        Debug.Log("TapToPlace: PLANE TAP SUCCESS");


        // =====================================================
        // 1. CREATE CAR & APPLY SCALE AND ROTATION
        // =====================================================

        placedCar =
            Instantiate(
                pointPrefab,
                hitPose.position,
                Quaternion.Euler(
                    0f,
                    hitPose.rotation.eulerAngles.y + 180f,
                    0f
                )
            );

        groundAnchorPosition = hitPose.position;
        groundAnchorY = hitPose.position.y;

        placedCar.transform.localScale =
            Vector3.one * carScale;

        Debug.Log("AR_R8_Customizer: Placed with small compact starting scale = " + carScale);

        Debug.Log(
            "TapToPlace: CAR CREATED = " +
            placedCar.name
        );


        // =====================================================
        // 2. CREATE SHOWROOM PIVOT & GROUND CAR
        // =====================================================

        CreateShowroomPivot(hitPose.position.y);

        PerformFinalGrounding(hitPose.position.y);


        // =====================================================
        // 3. CREATE STANDALONE PERSISTENT WORLD AR ANCHOR
        // (DO NOT ATTACH OR PARENT TO ARPLANE)
        // =====================================================

        Vector3 finalGroundedPos = rotationPivot != null ? rotationPivot.transform.position : hitPose.position;
        Quaternion finalGroundedRot = rotationPivot != null ? rotationPivot.transform.rotation : hitPose.rotation;

        CommitNewAnchor(finalGroundedPos, finalGroundedRot);


        // =====================================================
        // 4. CAPTURE PERSISTENT INITIAL PLACEMENT SNAPSHOT & LOCK
        // =====================================================

        if (!hasCapturedInitialSnapshot)
        {
            initialPlacementPosition = finalGroundedPos;
            initialPlacementRotation = finalGroundedRot;

            if (rotationPivot != null)
            {
                initialPivotLocalPosition = rotationPivot.transform.localPosition;
                initialPivotLocalRotation = rotationPivot.transform.localRotation;
            }

            originalPlacementPosition = initialPlacementPosition;
            originalPlacementRotation = initialPlacementRotation;
            originalPivotLocalPosition = initialPivotLocalPosition;

            if (placedCar != null)
            {
                initialCarLocalPosition = placedCar.transform.localPosition;
                initialCarLocalRotation = placedCar.transform.localRotation;
                initialCarLocalScale = placedCar.transform.localScale;
                initialPlacementScale = placedCar.transform.localScale.x;

                originalCarLocalPosition = initialCarLocalPosition;
                originalCarLocalRotation = initialCarLocalRotation;
                originalCarLocalScale = initialCarLocalScale;
            }
            else
            {
                initialPlacementScale = carScale > 0f ? carScale : 0.03f;
                initialCarLocalScale = Vector3.one * initialPlacementScale;

                originalCarLocalPosition = Vector3.zero;
                originalCarLocalRotation = Quaternion.identity;
                originalCarLocalScale = initialCarLocalScale;
            }

            originalPlacementScale = initialPlacementScale;
            hasCapturedInitialSnapshot = true;

            // Log locked state once on first placement
            Debug.Log($"[Placement Lock] Initial world position locked: {initialPlacementPosition}");
            Debug.Log($"[Initial State] Rotation captured: {initialPlacementRotation.eulerAngles}");
            Debug.Log($"[Initial State] Scale captured: {initialCarLocalScale}");
        }


        // =====================================================
        // 5. PLACEMENT COMPLETE & ENABLE INTENTIONAL DRAG
        // =====================================================

        carPlaced = true;

        ARCarDragController dragCtrl = GetComponent<ARCarDragController>();
        if (dragCtrl == null) dragCtrl = FindAnyObjectByType<ARCarDragController>();
        if (dragCtrl != null)
        {
            dragCtrl.enabled = true;
            dragCtrl.isPositionLocked = false;
            dragCtrl.ResetDragState();
        }

        Debug.Log(
            "TapToPlace: CAR PLACEMENT COMPLETE - ANCHORED IN REAL-WORLD TRACKING SPACE"
        );


        // =====================================================
        // 6. HIDE DETECTION PANEL & AR PLANES (MAINTAIN TRACKING)
        // =====================================================

        if (detectionPanel != null)
        {
            detectionPanel.SetActive(false);
        }

        if (planeHider != null)
        {
            planeHider.HidePlanes();
        }


        // =====================================================
        // 7. CONNECT WHEEL UI
        // =====================================================

        CarData car = SelectedCarSession.SelectedCar;
        if ((car == null || car.SupportsWheels) && wheelStyleUI != null)
        {
            wheelStyleUI.ConnectToCurrentWheelAnimator();
        }
    }


    // =========================================================
    // FINAL EXACT GROUNDING (DEFAULT WHEELS GEOMETRY BASED)
    // =========================================================

    public void PerformFinalGrounding(float targetGroundY)
    {
        if (placedCar == null)
            return;

        // Force Unity engine scene transform & bounds update
        Physics.SyncTransforms();

        // Fixed tyre renderers stay at ground level while the interchangeable rims shrink.
        // Honda uses one combined tyre mesh. Audi's imported tyres have numeric names.
        Transform[] wheelTransforms = new Transform[4];
        foreach (Renderer r in placedCar.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled) continue;
            switch (r.name)
            {
                case "tyre": case "LF_Tyre": case "Mesh3": wheelTransforms[0] = r.transform; break;
                case "RF_Tyre": case "Mesh155": wheelTransforms[1] = r.transform; break;
                case "LR_Tyre": case "Mesh11": wheelTransforms[2] = r.transform; break;
                case "RR_Tyre": case "Mesh163": wheelTransforms[3] = r.transform; break;
            }
        }

        var (defaultFront, defaultFrontOther, defaultRear, defaultRearOther) =
            (wheelTransforms[0], wheelTransforms[1], wheelTransforms[2], wheelTransforms[3]);
        float frontMinY = float.MaxValue;
        float frontOtherMinY = float.MaxValue;
        float rearMinY = float.MaxValue;
        float rearOtherMinY = float.MaxValue;

        float lowestWheelY = float.MaxValue;

        // Calculate lowest Y point belonging to active default wheel renderers
        for (int i = 0; i < wheelTransforms.Length; i++)
        {
            Transform wTransform = wheelTransforms[i];
            if (wTransform == null)
                continue;

            Renderer[] wheelRenderers = wTransform.GetComponentsInChildren<Renderer>(false);
            foreach (Renderer r in wheelRenderers)
            {
                if (r != null)
                {
                    float rMinY = r.bounds.min.y;
                    if (rMinY < lowestWheelY)
                    {
                        lowestWheelY = rMinY;
                    }

                    if (i == 0 && rMinY < frontMinY) frontMinY = rMinY;
                    if (i == 1 && rMinY < frontOtherMinY) frontOtherMinY = rMinY;
                    if (i == 2 && rMinY < rearMinY) rearMinY = rMinY;
                    if (i == 3 && rMinY < rearOtherMinY) rearOtherMinY = rMinY;
                }
            }
        }

        // Fallback to active renderers under placedCar if wheel renderers were not found
        if (lowestWheelY == float.MaxValue)
        {
            Renderer[] carRenderers = placedCar.GetComponentsInChildren<Renderer>(false);
            if (carRenderers.Length > 0)
            {
                Bounds b = carRenderers[0].bounds;
                for (int i = 1; i < carRenderers.Length; i++)
                {
                    b.Encapsulate(carRenderers[i].bounds);
                }
                lowestWheelY = b.min.y;
            }
            else
            {
                lowestWheelY = placedCar.transform.position.y;
            }
        }

        // Exact vertical correction
        float verticalOffset = targetGroundY - lowestWheelY;

        // ONE-TIME PLACEMENT LOGS
        Debug.Log("[GROUND DEBUG]");
        Debug.Log("[GROUND DEBUG] Hit Pose Y: " + targetGroundY);
        Debug.Log("[GROUND DEBUG] Anchor World Y: " + (placedAnchor != null ? placedAnchor.transform.position.y.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Pivot World Y: " + (rotationPivot != null ? rotationPivot.transform.position.y.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Car Root World Y: " + placedCar.transform.position.y.ToString("F4"));
        Debug.Log("[GROUND DEBUG] Default Front World Pos: " + (defaultFront != null ? defaultFront.position.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Front OtherSide World Pos: " + (defaultFrontOther != null ? defaultFrontOther.position.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Rear World Pos: " + (defaultRear != null ? defaultRear.position.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Rear OtherSide World Pos: " + (defaultRearOther != null ? defaultRearOther.position.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Front lowest Y: " + (frontMinY != float.MaxValue ? frontMinY.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Front OtherSide lowest Y: " + (frontOtherMinY != float.MaxValue ? frontOtherMinY.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Rear lowest Y: " + (rearMinY != float.MaxValue ? rearMinY.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Default Rear OtherSide lowest Y: " + (rearOtherMinY != float.MaxValue ? rearOtherMinY.ToString("F4") : "N/A"));
        Debug.Log("[GROUND DEBUG] Actual Lowest Wheel Y: " + lowestWheelY.ToString("F4"));
        Debug.Log("[GROUND DEBUG] Ground Correction: " + verticalOffset.ToString("F4"));

        // At placement keep the scale pivot on the plane. The corrected local
        // offset then scales with the vehicle during a pinch. Drag moves the pivot.
        if (rotationPivot != null && hasCapturedInitialSnapshot)
        {
            rotationPivot.transform.position +=
                new Vector3(0f, verticalOffset, 0f);
        }
        else
        {
            placedCar.transform.position +=
                new Vector3(0f, verticalOffset, 0f);
        }

        // Force transform update after moving root/pivot
        Physics.SyncTransforms();

        // Verify final lowest wheel Y
        float finalLowestWheelY = float.MaxValue;
        for (int i = 0; i < wheelTransforms.Length; i++)
        {
            Transform wTransform = wheelTransforms[i];
            if (wTransform == null) continue;

            Renderer[] wheelRenderers = wTransform.GetComponentsInChildren<Renderer>(false);
            foreach (Renderer r in wheelRenderers)
            {
                if (r != null && r.bounds.min.y < finalLowestWheelY)
                {
                    finalLowestWheelY = r.bounds.min.y;
                }
            }
        }

        if (finalLowestWheelY != float.MaxValue)
        {
            Debug.Log("[GROUND DEBUG] Final Lowest Wheel Y: " + finalLowestWheelY.ToString("F4"));
            Debug.Log("[GROUND DEBUG] Final Ground Contact Error: " + (finalLowestWheelY - targetGroundY).ToString("F4"));
        }
    }



    // =========================================================
    // SHOWROOM ROTATION PIVOT
    // =========================================================

    private void CreateShowroomPivot(float groundY)
    {
        if (placedCar == null)
            return;

        Renderer[] allRenderers =
            placedCar.GetComponentsInChildren<Renderer>(false);

        Vector3 pivotPosition;

        if (allRenderers.Length > 0)
        {
            Bounds carBounds =
                allRenderers[0].bounds;

            for (int i = 1; i < allRenderers.Length; i++)
            {
                carBounds.Encapsulate(
                    allRenderers[i].bounds
                );
            }

            pivotPosition = carBounds.center;
            // The R8's imported origin is outside the car. Centre the tyre footprint
            // on the tap before caching the pivot, anchor and pinch/reset offsets.
            if (SelectedCarSession.HasSelectedCar && SelectedCarSession.SelectedCar.CenterOnFloorHit)
            {
                Vector3 sum = Vector3.zero;
                int count = 0;
                foreach (var r in allRenderers)
                {
                    if (!r.enabled || (r.name != "Mesh3" && r.name != "Mesh155" &&
                        r.name != "Mesh11" && r.name != "Mesh163")) continue;
                    sum += r.bounds.center;
                    count++;
                }
                pivotPosition = placedCar.transform.position;
                Vector3 offset = pivotPosition - (count == 4 ? sum / count : carBounds.center);
                placedCar.transform.position += new Vector3(offset.x, 0f, offset.z);
            }
            pivotPosition.y = groundY;
        }
        else
        {
            pivotPosition = placedCar.transform.position;
            pivotPosition.y = groundY;
        }

        rotationPivot =
            new GameObject("ShowroomRotationPivot");

        rotationPivot.transform.position =
            pivotPosition;

        rotationPivot.transform.rotation =
            Quaternion.Euler(
                0f,
                placedCar.transform.eulerAngles.y,
                0f
            );

        // Add trigger BoxCollider to rotationPivot for reliable touch/drag detection
        if (allRenderers.Length > 0)
        {
            BoxCollider col = rotationPivot.AddComponent<BoxCollider>();
            col.isTrigger = true;
            Bounds carBounds = allRenderers[0].bounds;
            for (int i = 1; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] != null && allRenderers[i].enabled && allRenderers[i].gameObject.activeInHierarchy)
                {
                    carBounds.Encapsulate(allRenderers[i].bounds);
                }
            }
            col.center = new Vector3(0f, carBounds.extents.y, 0f);
            col.size = carBounds.size * 1.15f;
        }

        placedCar.transform.SetParent(
            rotationPivot.transform,
            true
        );

        Debug.Log(
            "TapToPlace: SHOWROOM PIVOT CREATED AT = " +
            rotationPivot.transform.position
        );
    }


    // =========================================================
    // FALLBACK PIVOT
    // =========================================================

    private void CreatePivotAtCarPosition()
    {
        rotationPivot =
            new GameObject(
                "ShowroomRotationPivot"
            );

        rotationPivot.transform.SetParent(
            placedAnchor.transform,
            true
        );

        Vector3 position =
            placedCar.transform.position;

        rotationPivot.transform.position =
            position;

        rotationPivot.transform.rotation =
            Quaternion.Euler(
                0f,
                placedCar.transform
                    .rotation.eulerAngles.y,
                0f
            );

        placedCar.transform.SetParent(
            rotationPivot.transform,
            true
        );
    }


    // =========================================================
    // GET CAR
    // =========================================================

    public GameObject GetPlacedCar()
    {
        return placedCar;
    }

    public bool IsCarPlaced()
    {
        return carPlaced;
    }


    // =========================================================
    // GET ROTATION PIVOT
    // =========================================================

    public GameObject GetRotationPivot()
    {
        return rotationPivot;
    }

    public float GetGroundAnchorY()
    {
        return groundAnchorY;
    }

    public Vector3 GetGroundAnchorPosition()
    {
        return groundAnchorPosition;
    }

    public float GetCarScale()
    {
        return carScale;
    }

    public Vector3 GetOriginalPlacementPosition()
    {
        return originalPlacementPosition;
    }

    public Quaternion GetOriginalPlacementRotation()
    {
        return originalPlacementRotation;
    }

    public float GetOriginalPlacementScale()
    {
        return originalPlacementScale;
    }

    public Vector3 GetOriginalCarLocalPosition()
    {
        return originalCarLocalPosition;
    }

    public Quaternion GetOriginalCarLocalRotation()
    {
        return originalCarLocalRotation;
    }

    public Vector3 GetOriginalCarLocalScale()
    {
        return originalCarLocalScale;
    }

    public Vector3 GetOriginalPivotLocalPosition()
    {
        return originalPivotLocalPosition;
    }

    public ARAnchor GetPlacedAnchor()
    {
        return placedAnchor;
    }


    // =========================================================
    // COMPLETE RESTORE TO DEFAULT CAR STATE
    // =========================================================

    public void RestoreCarToDefault()
    {
        Debug.Log("[Reset] Starting complete initial-state reset");

        // 1. Close all customization panels
        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            pm.CloseAllPanels();
        }

        if (placedCar == null || rotationPivot == null)
        {
            Debug.LogWarning("TapToPlace: No car currently placed to restore.");
            return;
        }

        // 2. Stop any active rotation or drag
        ARCarRotationButton rotButton = UnityEngine.Object.FindAnyObjectByType<ARCarRotationButton>();
        if (rotButton != null)
        {
            rotButton.StopRotation();
        }

        ARCarDragController dragCtrl = GetComponent<ARCarDragController>();
        if (dragCtrl == null)
            dragCtrl = UnityEngine.Object.FindAnyObjectByType<ARCarDragController>();
        if (dragCtrl != null)
        {
            dragCtrl.CancelDrag();
            dragCtrl.ResetDragState();
        }

        // 3. Restore Exterior: Default Pink Body Color and material state
        CarColorChanger colorChanger = placedCar.GetComponentInChildren<CarColorChanger>(true);
        if (colorChanger == null)
        {
            colorChanger = UnityEngine.Object.FindAnyObjectByType<CarColorChanger>();
        }
        if (colorChanger != null)
        {
            colorChanger.ResetToDefaultPink();
        }
        Debug.Log("[Reset] Restored factory exterior pink");

        // 4. Restore Wheels: Default Rim Style 1 (hide all replacements, activate 4 default wheels)
        CarData car = SelectedCarSession.SelectedCar;
        if (car == null || car.SupportsWheels)
        {
            WheelStyleAnimator wheelAnimator = placedCar.GetComponentInChildren<WheelStyleAnimator>(true);
            if (wheelAnimator == null)
                wheelAnimator = UnityEngine.Object.FindAnyObjectByType<WheelStyleAnimator>();
            if (wheelAnimator != null)
            {
                wheelAnimator.RestoreDefaultWheelsImmediate();
            }

            WheelCustomizer wheelCustomizer = placedCar.GetComponentInChildren<WheelCustomizer>(true);
            if (wheelCustomizer == null)
                wheelCustomizer = UnityEngine.Object.FindAnyObjectByType<WheelCustomizer>();
            if (wheelCustomizer != null)
            {
                wheelCustomizer.ShowStyle1Instant();
            }

            if (wheelStyleUI == null)
            {
                wheelStyleUI = UnityEngine.Object.FindAnyObjectByType<WheelStyleUI>();
            }
            if (wheelStyleUI != null && wheelAnimator == null && wheelCustomizer == null)
            {
                wheelStyleUI.SelectStyle(1);
            }
            Debug.Log("[Reset] Restored default Rim Style 1");
        }

        // 5. Restore Exterior Texture to Original/Default
        CarTextureChanger textureChanger = UnityEngine.Object.FindAnyObjectByType<CarTextureChanger>();
        if (textureChanger != null)
        {
            textureChanger.Original();
        }
        if (colorChanger != null)
        {
            colorChanger.ResetToDefaultPink();
        }
        Debug.Log("[Reset] Restored default exterior texture");

        // 6. Restore Interior Materials & Colors to Factory Baseline
        if (car == null || car.SupportsInterior)
        {
            CarInteriorMaterialStyleController styleCtrl = CarInteriorMaterialStyleController.GetOrCreateActiveInstance();
            if (styleCtrl != null)
            {
                styleCtrl.RestoreAllToDefault();
                styleCtrl.ClearAllStyles();
            }

            CarInteriorColorChanger intColorChanger = placedCar.GetComponentInChildren<CarInteriorColorChanger>(true);
            if (intColorChanger == null)
            {
                intColorChanger = UnityEngine.Object.FindAnyObjectByType<CarInteriorColorChanger>();
            }
            if (intColorChanger != null)
            {
                intColorChanger.ResetToDefault();
            }

            CarInteriorMaterialController intMatCtrl = CarInteriorMaterialController.GetOrCreateActiveInstance();
            if (intMatCtrl != null)
            {
                intMatCtrl.SelectCategory(InteriorMaterialCategory.Seats);
            }
            Debug.Log("[Reset] Restored factory interior");
        }

        // 7. Restore Initial Position & Rotation (from first placement snapshot)
        if (hasCapturedInitialSnapshot)
        {
            CommitNewAnchor(initialPlacementPosition, initialPlacementRotation);

            if (rotationPivot != null)
            {
                rotationPivot.transform.localPosition = initialPivotLocalPosition;
                rotationPivot.transform.localRotation = initialPivotLocalRotation;
            }
            if (placedCar != null)
            {
                placedCar.transform.localPosition = initialCarLocalPosition;
                placedCar.transform.localRotation = initialCarLocalRotation;
            }
        }
        Debug.Log("[Reset] Restored initial position and rotation at standalone anchor");

        // 8. Restore Initial Scale (from first placement snapshot)
        if (hasCapturedInitialSnapshot && placedCar != null)
        {
            placedCar.transform.localScale = initialCarLocalScale;
        }
        ARCarPinchScale pinchScale = GetComponent<ARCarPinchScale>();
        if (pinchScale == null)
            pinchScale = UnityEngine.Object.FindAnyObjectByType<ARCarPinchScale>();
        if (pinchScale != null)
        {
            pinchScale.ResetScale();
            if (hasCapturedInitialSnapshot)
            {
                pinchScale.UpdateHorizontalAnchor(initialPlacementPosition.x, initialPlacementPosition.z, groundAnchorY);
            }
        }
        Debug.Log("[Reset] Restored initial scale");

        // 10. Restore Body Customizations (Spoiler & Bumpers)
        if (car == null || car.SupportsSpoiler)
        {
            CarSpoilerCustomizer spoilerCustomizer = placedCar.GetComponentInChildren<CarSpoilerCustomizer>(true);
            if (spoilerCustomizer == null)
                spoilerCustomizer = UnityEngine.Object.FindAnyObjectByType<CarSpoilerCustomizer>();
            if (spoilerCustomizer != null)
            {
                spoilerCustomizer.ResetSpoilerToDefault();
            }
        }

        if (car == null || car.SupportsBumpers)
        {
            CarFrontBumperCustomizer frontBumperCustomizer = placedCar.GetComponentInChildren<CarFrontBumperCustomizer>(true);
            if (frontBumperCustomizer == null)
                frontBumperCustomizer = UnityEngine.Object.FindAnyObjectByType<CarFrontBumperCustomizer>();
            if (frontBumperCustomizer != null)
            {
                frontBumperCustomizer.ResetBumperToDefault();
            }

            CarRearBumperCustomizer rearBumperCustomizer = placedCar.GetComponentInChildren<CarRearBumperCustomizer>(true);
            if (rearBumperCustomizer == null)
                rearBumperCustomizer = UnityEngine.Object.FindAnyObjectByType<CarRearBumperCustomizer>();
            if (rearBumperCustomizer != null)
            {
                rearBumperCustomizer.ResetBumperToDefault();
            }
        }

        // 11. Restore Camera: Exit Interior View immediately if active
        if (car == null || car.SupportsInterior)
        {
            CarInteriorCameraController interiorCam = CarInteriorCameraController.GetOrCreateActiveInstance();
            if (interiorCam != null)
            {
                interiorCam.ExitInteriorViewImmediate();
            }
            Debug.Log("[Reset] Exited interior camera");
        }

        // 12. Re-arm ARCarDragController after complete reset
        if (dragCtrl == null)
            dragCtrl = GetComponent<ARCarDragController>();
        if (dragCtrl == null)
            dragCtrl = UnityEngine.Object.FindAnyObjectByType<ARCarDragController>();
        if (dragCtrl != null)
        {
            dragCtrl.enabled = true;
            dragCtrl.isPositionLocked = false;
            dragCtrl.ResetDragState();
            Debug.Log("[Reset] Drag controller re-armed");
        }

        Debug.Log("[Reset] Complete initial-state reset finished");
    }

    // =========================================================
    // COMMIT STANDALONE AR ANCHOR
    // =========================================================

    public void CommitNewAnchor(Vector3 worldPos, Quaternion worldRot)
    {
        if (arAnchorManager == null)
        {
            arAnchorManager = FindAnyObjectByType<ARAnchorManager>();
        }

        // 1. Keep track of previous anchor
        ARAnchor oldAnchor = placedAnchor;

        // 2. Create NEW dedicated standalone Anchor GameObject at exact grounded world pose
        // (Decoupled completely from ARPlane trackables)
        GameObject anchorObj = new GameObject("AR_CarAnchor");
        anchorObj.transform.SetPositionAndRotation(worldPos, worldRot);

        ARAnchor newAnchor = null;
        if (arAnchorManager != null && arAnchorManager.enabled)
        {
            newAnchor = anchorObj.AddComponent<ARAnchor>();
        }

        Transform newAnchorTransform = newAnchor != null ? newAnchor.transform : anchorObj.transform;

        // 3. Parent ShowroomRotationPivot to the NEW anchor using worldPositionStays = true
        if (rotationPivot != null)
        {
            rotationPivot.transform.SetParent(newAnchorTransform, true);
        }

        // 4. Update placedAnchor reference
        placedAnchor = newAnchor;

        // Keep ground anchor tracking variables synchronized with this anchor
        groundAnchorPosition = worldPos;
        groundAnchorY = worldPos.y;

        // 5. Only then destroy / retire the OLD anchor
        if (oldAnchor != null && oldAnchor != newAnchor)
        {
            Destroy(oldAnchor.gameObject);
        }

        Debug.Log($"[AR STABILITY] Standalone AR Anchor committed at: {worldPos} (Decoupled from ARPlane)");
    }

    // =========================================================
    // RESTORE PREVIOUS ANCHORED RELATIONSHIP (DRAG CANCELLED)
    // =========================================================

    public void RestorePreviousAnchor(Vector3 previousPos, Quaternion previousRot)
    {
        if (rotationPivot != null)
        {
            Transform anchorTransform = placedAnchor != null ? placedAnchor.transform : null;
            if (anchorTransform == null)
            {
                GameObject existing = GameObject.Find("AR_CarAnchor");
                if (existing != null) anchorTransform = existing.transform;
            }

            if (anchorTransform != null)
            {
                rotationPivot.transform.SetParent(anchorTransform, true);
            }
            rotationPivot.transform.position = previousPos;
            rotationPivot.transform.rotation = previousRot;
        }

        Debug.Log($"[AR STABILITY] Drag cancelled: ShowroomRotationPivot restored to existing anchor at {previousPos}");
    }

    // =========================================================
    // RESET METHODS (FORWARD TO RESTORE)
    // =========================================================

    public void ResetPlacement()
    {
        RestoreCarToDefault();
    }

    public void ResetARExperience()
    {
        RestoreCarToDefault();
    }
}
