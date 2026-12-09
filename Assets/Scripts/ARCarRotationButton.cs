using System.Collections;
using UnityEngine;

public class ARCarRotationButton : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float rotationAmount = 30f;
    public float rotationDuration = 0.4f;

    private bool isRotating = false;
    public bool IsRotating => isRotating;


    // =========================================================
    // ROTATE CURRENT CAR
    // =========================================================
    

    public void RotateCurrentCar()
    {
        Debug.Log(
            "ARCarRotationButton: RotateCurrentCar()"
        );

        ARCarDragController dragCtrl = FindAnyObjectByType<ARCarDragController>();
        if (dragCtrl != null && dragCtrl.IsDragging)
        {
            Debug.Log("ARCarRotationButton: Drag is active, rotation blocked.");
            return;
        }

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

        if (pivot == null)
        {
            isRotating = false;
            yield break;
        }

        float startY = pivot.localEulerAngles.y;
        float targetY = startY + rotationAmount;

        float elapsed = 0f;

        while (elapsed < rotationDuration)
        {
            if (pivot == null)
            {
                isRotating = false;
                yield break;
            }

            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(0f, 1f, elapsed / rotationDuration);
            float currentY = Mathf.LerpAngle(startY, targetY, t);

            pivot.localRotation = Quaternion.Euler(0f, currentY, 0f);

            yield return null;
        }

        if (pivot != null)
        {
            pivot.localRotation = Quaternion.Euler(0f, targetY, 0f);
        }

        isRotating = false;

        Debug.Log(
            "ARCarRotationButton: SHOWROOM ROTATION COMPLETE"
        );
    }

    public void StopRotation()
    {
        StopAllCoroutines();
        isRotating = false;
    }
}