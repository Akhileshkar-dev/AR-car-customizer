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
    private Quaternion initialPivotLocalRotation = Quaternion.identity;
    private float initialPlacementScale = 0.03f;
    private Vector3 initialCarLocalPosition = Vector3.zero;
    private Quaternion initialCarLocalRotation = Quaternion.identity;
    private Vector3 initialCarLocalScale = Vector3.one * 0.03f;

    private Vector3 originalPlacementPosition = Vector3.zero;
    private Quaternion originalPlacementRotation = Quaternion.identity;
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

    private static List<ARRaycastHit> hits =
        new List<ARRaycastHit>();


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("TapToPlace: STARTED");

        if (GetComponent<ARCarPinchScale>() == null)
        {
            gameObject.AddComponent<ARCarPinchScale>();
        }

        if (GetComponent<ARCarDragController>() == null)
        {
            gameObject.AddComponent<ARCarDragController>();
        }

        if (arRaycastManager == null)
            Debug.LogError("TapToPlace: Raycast Manager missing!");

        if (arPlaneManager == null)
            Debug.LogError("TapToPlace: Plane Manager missing!");

        if (arAnchorManager == null)
            Debug.LogError("TapToPlace: Anchor Manager missing!");

        if (pointPrefab == null)
            Debug.LogError("TapToPlace: Car Prefab missing!");

        // Show detection message initially
        if (detectionPanel != null)
            detectionPanel.SetActive(true);

        if (instructionText != null)
        {
            instructionText.text =
                "Move your phone slowly\nto detect a flat surface";
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (carPlaced)
            return;

        CheckForPlane();

        if (!planeDetected)
            return;

        CheckForTouch();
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
            if (plane.trackingState == TrackingState.Tracking)
            {
                if (!planeDetected)
                {
                    planeDetected = true;

                    Debug.Log(
                        "TapToPlace: PLANE DETECTED!"
                    );

                    if (instructionText != null)
                    {
                        instructionText.text =
                            "PLANE DETECTED!\n\nTAP TO PLACE CAR";
                    }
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

        Pose hitPose = hits[0].pose;

        ARPlane hitPlane =
            hits[0].trackable as ARPlane;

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
        // CREATE ANCHOR
        // =====================================================

        placedAnchor = null;

        if (arAnchorManager != null &&
            arAnchorManager.descriptor != null &&
            arAnchorManager.descriptor.supportsTrackableAttachments)
        {
            placedAnchor =
                arAnchorManager.AttachAnchor(
                    hitPlane,
                    hitPose
                );

            Debug.Log(
                "TapToPlace: PLANE ATTACHED ANCHOR CREATED"
            );
        }

        if (placedAnchor == null)
        {
            Debug.LogWarning(
                "TapToPlace: Could not attach anchor to plane."
            );

            return;
        }

        Debug.Log(
            "TapToPlace: ANCHOR POSITION = " +
            placedAnchor.transform.position
        );



        // =====================================================
        // CREATE CAR & APPLY SCALE AND ROTATION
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
        // CREATE SHOWROOM PIVOT & COMPLETE HIERARCHY FIRST
        // =====================================================

        CreateShowroomPivot(hitPose.position.y);


        // =====================================================
        // FINAL GROUNDING BASED ON ACTIVE DEFAULT WHEEL GEOMETRY
        // =====================================================

        PerformFinalGrounding(hitPose.position.y);


        // =====================================================
        // CAPTURE PERSISTENT INITIAL PLACEMENT SNAPSHOT (FIRST TAP ONLY)
        // =====================================================

        if (!hasCapturedInitialSnapshot)
        {
            if (rotationPivot != null)
            {
                initialPlacementPosition = rotationPivot.transform.position;
                initialPlacementRotation = rotationPivot.transform.rotation;
                initialPivotLocalRotation = rotationPivot.transform.localRotation;
            }
            else if (placedCar != null)
            {
                initialPlacementPosition = placedCar.transform.position;
                initialPlacementRotation = placedCar.transform.rotation;
                initialPivotLocalRotation = Quaternion.identity;
            }

            originalPlacementPosition = initialPlacementPosition;
            originalPlacementRotation = initialPlacementRotation;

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

            // Log captured baseline ONCE when the first placement occurs
            Debug.Log($"[Initial State] Position captured: {initialPlacementPosition}");
            Debug.Log($"[Initial State] Rotation captured: {initialPlacementRotation.eulerAngles}");
            Debug.Log($"[Initial State] Scale captured: {initialCarLocalScale}");
        }


        // =====================================================
        // PLACEMENT COMPLETE & STABILIZE
        // =====================================================

        carPlaced = true;

        Debug.Log(
            "TapToPlace: CAR PLACEMENT COMPLETE"
        );


        // =====================================================
        // HIDE DETECTION PANEL & AR PLANES
        // =====================================================

        if (detectionPanel != null)
        {
            detectionPanel.SetActive(false);
        }

        if (planeHider != null)
        {
            planeHider.HidePlanes();
        }

        if (arPlaneManager != null)
        {
            arPlaneManager.enabled = false;
        }


        // =====================================================
        // CONNECT WHEEL UI
        // =====================================================

        if (wheelStyleUI != null)
        {
            wheelStyleUI.ConnectToCurrentWheelAnimator();
        }
    }


    // =========================================================
    // FINAL EXACT GROUNDING (DEFAULT WHEELS GEOMETRY BASED)
    // =========================================================

    private void PerformFinalGrounding(float targetGroundY)
    {
        if (placedCar == null)
            return;

        // Force Unity engine scene transform & bounds update
        Physics.SyncTransforms();

        // Locate the four active Default wheel objects
        Transform defaultFront = FindDeepChild(placedCar.transform, "Default_Front");
        Transform defaultFrontOther = FindDeepChild(placedCar.transform, "Default_Front_OtherSide");
        Transform defaultRear = FindDeepChild(placedCar.transform, "Default_Rear");
        Transform defaultRearOther = FindDeepChild(placedCar.transform, "Default_Rear_OtherSide");

        Transform[] wheelTransforms = new Transform[]
        {
            defaultFront,
            defaultFrontOther,
            defaultRear,
            defaultRearOther
        };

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

        // Move the FINAL CAR ROOT/PIVOT vertically by exactly that offset
        if (rotationPivot != null)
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

    private Transform FindDeepChild(Transform parent, string childName)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform result = FindDeepChild(child, childName);
            if (result != null) return result;
        }
        return null;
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

        if (placedAnchor != null)
        {
            rotationPivot.transform.SetParent(
                placedAnchor.transform,
                true
            );
        }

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
            dragCtrl.StopDrag();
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

        // 7. Restore Initial Position (from first placement snapshot)
        if (hasCapturedInitialSnapshot)
        {
            if (rotationPivot != null)
            {
                rotationPivot.transform.position = initialPlacementPosition;
            }
            if (placedCar != null)
            {
                placedCar.transform.localPosition = initialCarLocalPosition;
            }
        }
        Debug.Log("[Reset] Restored initial position");

        // 8. Restore Initial Rotation (exact first placement rotation / normal 180°)
        if (hasCapturedInitialSnapshot)
        {
            if (rotationPivot != null)
            {
                rotationPivot.transform.localRotation = initialPivotLocalRotation;
            }
            if (placedCar != null)
            {
                placedCar.transform.localRotation = initialCarLocalRotation;
            }
        }
        Debug.Log("[Reset] Restored initial rotation");

        // 9. Restore Initial Scale (from first placement snapshot)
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
        CarSpoilerCustomizer spoilerCustomizer = placedCar.GetComponentInChildren<CarSpoilerCustomizer>(true);
        if (spoilerCustomizer == null)
            spoilerCustomizer = UnityEngine.Object.FindAnyObjectByType<CarSpoilerCustomizer>();
        if (spoilerCustomizer != null)
        {
            spoilerCustomizer.ResetSpoilerToDefault();
        }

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

        // 11. Restore Camera: Exit Interior View immediately if active
        CarInteriorCameraController interiorCam = CarInteriorCameraController.GetOrCreateActiveInstance();
        if (interiorCam != null)
        {
            interiorCam.ExitInteriorViewImmediate();
        }
        Debug.Log("[Reset] Exited interior camera");

        Debug.Log("[Reset] Complete initial-state reset finished");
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