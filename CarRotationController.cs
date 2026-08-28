using System.Collections;
using UnityEngine;

public class CarRotationController : MonoBehaviour
{
    [Header("Rotation")]
    public float rotationAmount = 30f;
    public float rotationDuration = 0.4f;

    private bool isRotating = false;

    public void RotateCar()
    {
        if (isRotating)
            return;

        StartCoroutine(RotateSmoothly());
    }

    private IEnumerator RotateSmoothly()
    {
        isRotating = true;

        Quaternion startRotation = transform.localRotation;

        Quaternion endRotation =
            startRotation *
            Quaternion.Euler(0f, rotationAmount, 0f);

        float time = 0f;

        while (time < rotationDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(
                time / rotationDuration
            );

            // Smooth ease-in-out
            float smoothT =
                t * t * (3f - 2f * t);

            transform.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    smoothT
                );

            yield return null;
        }

        transform.localRotation = endRotation;

        isRotating = false;
    }
}