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

        Debug.Log("TapToPlace: PLANE TAP SUCCESS");


        // =====================================================
        // CREATE ANCHOR
        // =====================================================

        // =====================================================
        // CREATE FIXED WORLD ANCHOR
        // =====================================================

        // =====================================================
        // CREATE ANCHOR ATTACHED TO DETECTED PLANE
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
        // CREATE CAR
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


        // IMPORTANT:
        // Set the AR car scale
        placedCar.transform.localScale =
            Vector3.one * carScale;

        Debug.Log(
            "TapToPlace: CAR CREATED = " +
            placedCar.name
        );

        Debug.Log(
            "TapToPlace: CAR SCALE = " +
            placedCar.transform.lossyScale
        );


        // =====================================================
        // GROUND THE CAR
        // =====================================================

        GroundCar(hitPose.position.y - 0.06f);


        // =====================================================
        // PARENT CAR TO ANCHOR
        // =====================================================

        placedCar.transform.SetParent(
            placedAnchor.transform,
            true
        );


        // =====================================================
        // CREATE SHOWROOM PIVOT
        // =====================================================

        CreateShowroomPivot();


        // =====================================================
        // PLACEMENT COMPLETE
        // =====================================================

        carPlaced = true;

        Debug.Log(
            "TapToPlace: CAR PLACEMENT COMPLETE"
        );


        // =====================================================
        // HIDE DETECTION PANEL
        // =====================================================

        if (detectionPanel != null)
        {
            detectionPanel.SetActive(false);

            Debug.Log(
                "TapToPlace: DETECTION PANEL HIDDEN"
            );
        }


        // =====================================================
        // HIDE AR PLANES
        // =====================================================

        if (planeHider != null)
        {
            planeHider.HidePlanes();

            Debug.Log(
                "TapToPlace: PLANES HIDDEN"
            );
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
            Debug.Log(
                "TapToPlace: CONNECTING WHEEL UI"
            );

            wheelStyleUI.ConnectToCurrentWheelAnimator();
        }
    }


    // =========================================================
    // GROUND CAR
    // =========================================================

    private void GroundCar(float groundY)
    {
        if (placedCar == null)
            return;

        Renderer[] renderers =
            placedCar.GetComponentsInChildren<Renderer>(
                true
            );

        if (renderers.Length == 0)
            return;

        Bounds bounds =
            renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(
                renderers[i].bounds
            );
        }

        // Bottom of the actual car
        float carBottom =
            bounds.min.y;

        // Move car exactly onto detected surface
        float difference =
            groundY - carBottom;

        placedCar.transform.position +=
            new Vector3(
                0f,
                difference,
                0f
            );

        Debug.Log(
            "TapToPlace: CAR GROUNDED"
        );

        Debug.Log(
            "TapToPlace: CAR BOTTOM = " +
            bounds.min.y
        );

        Debug.Log(
            "TapToPlace: GROUND Y = " +
            groundY
        );
    }


    // =========================================================
    // SHOWROOM ROTATION PIVOT
    // =========================================================

    private void CreateShowroomPivot()
{
    if (placedCar == null)
        return;

    // ---------------------------------------------------------
    // GET ONLY ACTIVE RENDERERS
    // ---------------------------------------------------------

    Renderer[] allRenderers =
        placedCar.GetComponentsInChildren<Renderer>(false);

    if (allRenderers.Length == 0)
    {
        CreatePivotAtCarPosition();
        return;
    }


    // ---------------------------------------------------------
    // FIND VISUAL CENTER
    // ---------------------------------------------------------

    Bounds carBounds =
        allRenderers[0].bounds;

    for (int i = 1; i < allRenderers.Length; i++)
    {
        carBounds.Encapsulate(
            allRenderers[i].bounds
        );
    }


    // ---------------------------------------------------------
    // CENTER OF CAR
    // ---------------------------------------------------------

    Vector3 pivotPosition =
        carBounds.center;

    // Keep pivot at the car's grounded height
    pivotPosition.y =
        placedCar.transform.position.y;


    // ---------------------------------------------------------
    // CREATE SHOWROOM PIVOT
    // ---------------------------------------------------------

    rotationPivot =
        new GameObject(
            "ShowroomRotationPivot"
        );


    // Put pivot under the same AR anchor
    rotationPivot.transform.SetParent(
        placedAnchor.transform,
        true
    );


    // Position pivot at visual center
    rotationPivot.transform.position =
        pivotPosition;


    // Match current car rotation
    rotationPivot.transform.rotation =
        Quaternion.Euler(
            0f,
            placedCar.transform.eulerAngles.y,
            0f
        );


    // ---------------------------------------------------------
    // PARENT CAR TO PIVOT
    // ---------------------------------------------------------

    placedCar.transform.SetParent(
        rotationPivot.transform,
        true
    );


    Debug.Log(
        "TapToPlace: SHOWROOM PIVOT CREATED"
    );

    Debug.Log(
        "TapToPlace: PIVOT POSITION = " +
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


    // =========================================================
    // GET ROTATION PIVOT
    // =========================================================

    public GameObject GetRotationPivot()
    {
        return rotationPivot;
    }


    // =========================================================
    // RESET
    // =========================================================

    public void ResetPlacement()
    {
        if (placedCar != null)
        {
            Destroy(placedCar);
            placedCar = null;
        }

        if (rotationPivot != null)
        {
            Destroy(rotationPivot);
            rotationPivot = null;
        }

        if (placedAnchor != null)
        {
            Destroy(placedAnchor.gameObject);
            placedAnchor = null;
        }

        if (arPlaneManager != null)
            arPlaneManager.enabled = true;

        planeDetected = false;
        carPlaced = false;

        if (detectionPanel != null)
            detectionPanel.SetActive(true);

        if (instructionText != null)
        {
            instructionText.text =
                "Move your phone slowly\nto detect a flat surface";
        }

        Debug.Log(
            "TapToPlace: RESET COMPLETE"
        );
    }
}