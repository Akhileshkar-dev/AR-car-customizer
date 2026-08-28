using System.Collections;
using UnityEngine;

public class ARCarRotationButton : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float rotationAmount = 30f;
    public float rotationDuration = 0.4f;

    private bool isRotating = false;


    // =========================================================
    // ROTATE CURRENT CAR
    // =========================================================

    public void RotateCurrentCar()
    {
        Debug.Log(
            "ARCarRotationButton: RotateCurrentCar()"
        );

        TapToPlace tapToPlace =
            FindAnyObjectByType<TapToPlace>();

        if (tapToPlace == null)
        {
            Debug.LogError(
                "ARCarRotationButton: TapToPlace NOT found!"
            );

            return;
        }


        // Get showroom pivot
        GameObject rotationPivot =
            tapToPlace.GetRotationPivot();

        if (rotationPivot == null)
        {
            Debug.LogWarning(
                "ARCarRotationButton: Rotation pivot not found!"
            );

            return;
        }


        // Check car
        GameObject car =
            tapToPlace.GetPlacedCar();

        if (car == null)
        {
            Debug.LogWarning(
                "ARCarRotationButton: No car placed!"
            );

            return;
        }


        if (isRotating)
        {
            Debug.Log(
                "ARCarRotationButton: Already rotating!"
            );

            return;
        }


        Debug.Log(
            "ARCarRotationButton: Rotating SHOWROOM PIVOT"
        );


        StartCoroutine(
            SmoothRotate(
                rotationPivot.transform
            )
        );
    }


    // =========================================================
    // SMOOTH ROTATION
    // =========================================================

    private IEnumerator SmoothRotate(
        Transform pivot
    )
    {
        isRotating = true;


        Quaternion startRotation =
            pivot.rotation;


        Quaternion targetRotation =
            startRotation *
            Quaternion.Euler(
                0f,
                rotationAmount,
                0f
            );


        float elapsed = 0f;


        while (elapsed < rotationDuration)
        {
            elapsed += Time.deltaTime;


            float t =
                elapsed / rotationDuration;


            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );


            pivot.rotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );


            yield return null;
        }


        pivot.rotation =
            targetRotation;


        isRotating = false;


        Debug.Log(
            "ARCarRotationButton: SHOWROOM ROTATION COMPLETE"
        );
    }
}