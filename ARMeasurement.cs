using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARMeasurement : MonoBehaviour
{
    public GameObject pointPrefab;

    private ARRaycastManager raycastManager;

    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private GameObject pointA;
    private GameObject pointB;

    private bool measuring = false;

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
    }

    public void StartMeasurement()
    {
        measuring = true;

        if (pointA != null)
            Destroy(pointA);

        if (pointB != null)
            Destroy(pointB);

        pointA = null;
        pointB = null;

        Debug.Log("Measurement started");
    }

    void Update()
    {
        if (!measuring)
            return;

        if (Touchscreen.current == null)
            return;

        if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            PlaceMeasurementPoint(touchPosition);
        }
    }

    void PlaceMeasurementPoint(Vector2 screenPosition)
    {
        if (raycastManager.Raycast(
            screenPosition,
            hits,
            TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            if (pointA == null)
            {
                pointA = Instantiate(
                    pointPrefab,
                    hitPose.position,
                    Quaternion.identity
                );

                Debug.Log("Point A placed");
            }
            else if (pointB == null)
            {
                pointB = Instantiate(
                    pointPrefab,
                    hitPose.position,
                    Quaternion.identity
                );

                measuring = false;

                float distance = Vector3.Distance(
                    pointA.transform.position,
                    pointB.transform.position
                );

                Debug.Log("Distance: " + distance + " meters");
            }
        }
    }
}