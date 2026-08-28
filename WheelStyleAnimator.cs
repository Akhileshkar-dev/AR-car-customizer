using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WheelStyleAnimator : MonoBehaviour
{
    [Header("Animation")]
    public float duration = 0.45f;
    public float moveDistance = 0.2f;

    private Transform[] defaultWheels;
    private Transform[] style2Wheels;
    private Transform[] style3Wheels;
    private Transform[] style4Wheels;
    private Transform[] style5Wheels;
    private Transform[] style6Wheels;

    private Transform[] currentWheels;

    private bool isAnimating = false;

    // Stores the ORIGINAL local position of every wheel
    private Dictionary<Transform, Vector3> originalPositions =
        new Dictionary<Transform, Vector3>();


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("========================================");
        Debug.Log("       WHEEL STYLE SYSTEM START");
        Debug.Log("========================================");

        FindAllWheels();

        SaveOriginalPositions();

        currentWheels = defaultWheels;

        // Default visible
        SetActiveWheels(defaultWheels, true);

        // Other styles hidden
        SetActiveWheels(style2Wheels, false);
        SetActiveWheels(style3Wheels, false);
        SetActiveWheels(style4Wheels, false);
        SetActiveWheels(style5Wheels, false);
        SetActiveWheels(style6Wheels, false);

        Debug.Log("========================================");
        Debug.Log("FINAL WHEEL COUNTS");
        Debug.Log("Style 1 = " + CountValid(defaultWheels));
        Debug.Log("Style 2 = " + CountValid(style2Wheels));
        Debug.Log("Style 3 = " + CountValid(style3Wheels));
        Debug.Log("Style 4 = " + CountValid(style4Wheels));
        Debug.Log("Style 5 = " + CountValid(style5Wheels));
        Debug.Log("Style 6 = " + CountValid(style6Wheels));
        Debug.Log("========================================");
    }


    // =========================================================
    // FIND ALL WHEELS
    // =========================================================

    private void FindAllWheels()
    {
        Debug.Log("========================================");
        Debug.Log("       FINDING WHEELS BY PARENTS");
        Debug.Log("========================================");

        // Style 1
        Transform defaultParent =
            FindDeepChild(transform, "DefaultWheels");

        // RimStyles container
        Transform rimStylesParent =
            FindDeepChild(transform, "RimStyles");

        if (defaultParent == null)
        {
            Debug.LogError("DefaultWheels NOT FOUND!");
        }
        else
        {
            Debug.Log("DefaultWheels FOUND = " + defaultParent.name);
        }

        if (rimStylesParent == null)
        {
            Debug.LogError("RimStyles NOT FOUND!");
        }
        else
        {
            Debug.Log("RimStyles FOUND = " + rimStylesParent.name);
        }


        // ---------------------------------------------------------
        // STYLE 1
        // ---------------------------------------------------------

        defaultWheels =
            GetWheelChildren(defaultParent);


        // ---------------------------------------------------------
        // STYLE 2
        // RimStyle1 contains New_Rim2_...
        // ---------------------------------------------------------

        Transform rimStyle1 =
            FindDirectChild(rimStylesParent, "RimStyle1");

        if (rimStyle1 != null)
        {
            Debug.Log("RimStyle1 FOUND");
            style2Wheels =
                GetWheelChildren(rimStyle1);
        }
        else
        {
            Debug.LogError("RimStyle1 NOT FOUND!");
            style2Wheels = new Transform[4];
        }


        // ---------------------------------------------------------
        // STYLE 3
        // RimStyle2 contains New_Rim3_...
        // ---------------------------------------------------------

        Transform rimStyle2 =
            FindDirectChild(rimStylesParent, "RimStyle2");

        if (rimStyle2 != null)
        {
            Debug.Log("RimStyle2 FOUND");
            style3Wheels =
                GetWheelChildren(rimStyle2);
        }
        else
        {
            Debug.LogError("RimStyle2 NOT FOUND!");
            style3Wheels = new Transform[4];
        }


        // ---------------------------------------------------------
        // STYLE 4
        // RimStyle3 contains New_Rim4_...
        // ---------------------------------------------------------

        Transform rimStyle3 =
            FindDirectChild(rimStylesParent, "RimStyle3");

        if (rimStyle3 != null)
        {
            Debug.Log("RimStyle3 FOUND");
            style4Wheels =
                GetWheelChildren(rimStyle3);
        }
        else
        {
            Debug.LogError("RimStyle3 NOT FOUND!");
            style4Wheels = new Transform[4];
        }


        // ---------------------------------------------------------
        // STYLE 5
        // RimStyle4 contains New_Rim5_...
        // ---------------------------------------------------------

        Transform rimStyle4 =
            FindDirectChild(rimStylesParent, "RimStyle4");

        if (rimStyle4 != null)
        {
            Debug.Log("RimStyle4 FOUND");
            style5Wheels =
                GetWheelChildren(rimStyle4);
        }
        else
        {
            Debug.LogError("RimStyle4 NOT FOUND!");
            style5Wheels = new Transform[4];
        }


        // ---------------------------------------------------------
        // STYLE 6
        // RimStyle5 contains New_Rim6_...
        // ---------------------------------------------------------

        Transform rimStyle5 =
            FindDirectChild(rimStylesParent, "RimStyle5");

        if (rimStyle5 != null)
        {
            Debug.Log("RimStyle5 FOUND");
            style6Wheels =
                GetWheelChildren(rimStyle5);
        }
        else
        {
            Debug.LogError("RimStyle5 NOT FOUND!");
            style6Wheels = new Transform[4];
        }


        // ---------------------------------------------------------
        // FINAL COUNTS
        // ---------------------------------------------------------

        Debug.Log("========================================");
        Debug.Log("          FINAL WHEEL COUNTS");
        Debug.Log("========================================");

        Debug.Log(
            "Style 1 Wheels = " +
            CountValid(defaultWheels)
        );

        Debug.Log(
            "Style 2 Wheels = " +
            CountValid(style2Wheels)
        );

        Debug.Log(
            "Style 3 Wheels = " +
            CountValid(style3Wheels)
        );

        Debug.Log(
            "Style 4 Wheels = " +
            CountValid(style4Wheels)
        );

        Debug.Log(
            "Style 5 Wheels = " +
            CountValid(style5Wheels)
        );

        Debug.Log(
            "Style 6 Wheels = " +
            CountValid(style6Wheels)
        );

        Debug.Log("========================================");
    }


    // =========================================================
    // FIND WHEEL SET
    // =========================================================

    private Transform[] FindWheelSet(
        Transform[] all,
        string prefix)
    {
        Transform[] result = new Transform[4];

        foreach (Transform t in all)
        {
            if (!t.name.StartsWith(prefix))
                continue;

            string name = t.name;

            if (name.Contains("Front_OtherSide"))
            {
                result[1] = t;
            }
            else if (name.Contains("Front"))
            {
                result[0] = t;
            }
            else if (name.Contains("Rear_OtherSide"))
            {
                result[3] = t;
            }
            else if (name.Contains("Rear"))
            {
                result[2] = t;
            }
        }

        return result;
    }

    private Transform FindDeepChild(
    Transform parent,
    string childName)
    {
        if (parent == null)
            return null;

        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform result =
                FindDeepChild(child, childName);

            if (result != null)
                return result;
        }

        return null;
    }


    private Transform FindDirectChild(
        Transform parent,
        string childName)
    {
        if (parent == null)
            return null;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child =
                parent.GetChild(i);

            if (child.name == childName)
                return child;
        }

        return null;
    }


    private Transform[] GetWheelChildren(
        Transform parent)
    {
        Transform[] result =
            new Transform[4];

        if (parent == null)
            return result;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child =
                parent.GetChild(i);

            string name =
                child.name;

            Debug.Log(
                "Wheel found under " +
                parent.name +
                " -> " +
                name
            );

            if (name.Contains("Front_OtherSide"))
            {
                result[1] = child;
            }
            else if (name.Contains("Front"))
            {
                result[0] = child;
            }
            else if (name.Contains("Rear_OtherSide"))
            {
                result[3] = child;
            }
            else if (name.Contains("Rear"))
            {
                result[2] = child;
            }
        }

        return result;
    }
    // =========================================================
    // SAVE ORIGINAL POSITIONS
    // =========================================================

    private void SaveOriginalPositions()
    {
        originalPositions.Clear();

        SavePositions(defaultWheels);
        SavePositions(style2Wheels);
        SavePositions(style3Wheels);
        SavePositions(style4Wheels);
        SavePositions(style5Wheels);
        SavePositions(style6Wheels);

        Debug.Log(
            "Original wheel positions saved = "
            + originalPositions.Count
        );
    }


    private void SavePositions(Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            if (!originalPositions.ContainsKey(wheel))
            {
                originalPositions.Add(
                    wheel,
                    wheel.localPosition
                );
            }
        }
    }


    // =========================================================
    // SELECT STYLE
    // =========================================================

    public void SelectStyle1()
    {
        Debug.Log("STYLE 1 SELECTED");

        ChangeStyle(defaultWheels);
    }


    public void SelectStyle2()
    {
        Debug.Log("STYLE 2 SELECTED");

        if (style2Wheels == null)
        {
            Debug.LogError("STYLE 2 WHEELS = NULL!");
            return;
        }

        Debug.Log(
            "STYLE 2 WHEELS COUNT = " + style2Wheels.Length
        );

        ChangeStyle(style2Wheels);
    }


    public void SelectStyle3()
    {
        Debug.Log("STYLE 3 SELECTED");

        ChangeStyle(style3Wheels);
    }


    public void SelectStyle4()
    {
        Debug.Log("STYLE 4 SELECTED");

        ChangeStyle(style4Wheels);
    }


    public void SelectStyle5()
    {
        Debug.Log("STYLE 5 SELECTED");

        ChangeStyle(style5Wheels);
    }


    public void SelectStyle6()
    {
        Debug.Log("STYLE 6 SELECTED");

        ChangeStyle(style6Wheels);
    }


    // =========================================================
    // CHANGE STYLE
    // =========================================================

    private void ChangeStyle(Transform[] newWheels)
    {
        if (isAnimating)
            return;

        if (newWheels == null ||
            CountValid(newWheels) == 0)
        {
            Debug.LogWarning(
                "Selected wheel style has no wheels."
            );

            return;
        }

        if (newWheels == currentWheels)
            return;

        StartCoroutine(
            AnimateWheelChange(newWheels)
        );
    }


    // =========================================================
    // ANIMATION
    // =========================================================

    private IEnumerator AnimateWheelChange(
        Transform[] newWheels)
    {
        isAnimating = true;

        Transform[] oldWheels = currentWheels;


        // -----------------------------------------------------
        // RESET OLD WHEELS TO THEIR REAL POSITION
        // -----------------------------------------------------

        RestoreOriginalPositions(oldWheels);


        // -----------------------------------------------------
        // MOVE OLD WHEELS OUT
        // -----------------------------------------------------

        List<Coroutine> outAnimations =
            new List<Coroutine>();

        if (oldWheels != null)
        {
            foreach (Transform wheel in oldWheels)
            {
                if (wheel != null)
                {
                    outAnimations.Add(
                        StartCoroutine(
                            MoveWheelOut(wheel)
                        )
                    );
                }
            }
        }

        yield return new WaitForSeconds(duration);


        // -----------------------------------------------------
        // HIDE OLD WHEELS
        // -----------------------------------------------------

        SetActiveWheels(
            oldWheels,
            false
        );


        // -----------------------------------------------------
        // RESTORE NEW WHEELS
        // -----------------------------------------------------

        RestoreOriginalPositions(newWheels);

        SetActiveWheels(
            newWheels,
            true
        );


        // -----------------------------------------------------
        // MOVE NEW WHEELS IN
        // -----------------------------------------------------

        foreach (Transform wheel in newWheels)
        {
            if (wheel != null)
            {
                StartCoroutine(
                    MoveWheelIn(wheel)
                );
            }
        }


        currentWheels = newWheels;


        yield return new WaitForSeconds(duration);


        // -----------------------------------------------------
        // VERY IMPORTANT
        // RESTORE EXACT ORIGINAL POSITION
        // -----------------------------------------------------

        RestoreOriginalPositions(
            currentWheels
        );


        isAnimating = false;
    }


    // =========================================================
    // MOVE OUT
    // =========================================================

    private IEnumerator MoveWheelOut(
        Transform wheel)
    {
        if (wheel == null)
            yield break;

        Vector3 originalPosition =
            GetOriginalPosition(wheel);

        Vector3 endPosition =
            originalPosition +
            Vector3.forward * moveDistance;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / duration
                );

            wheel.localPosition =
                Vector3.Lerp(
                    originalPosition,
                    endPosition,
                    t
                );

            yield return null;
        }

        wheel.localPosition =
            endPosition;
    }


    // =========================================================
    // MOVE IN
    // =========================================================

    private IEnumerator MoveWheelIn(
        Transform wheel)
    {
        if (wheel == null)
            yield break;

        Vector3 finalPosition =
            GetOriginalPosition(wheel);

        Vector3 startPosition =
            finalPosition +
            Vector3.forward * moveDistance;

        wheel.localPosition =
            startPosition;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / duration
                );

            wheel.localPosition =
                Vector3.Lerp(
                    startPosition,
                    finalPosition,
                    t
                );

            yield return null;
        }

        wheel.localPosition =
            finalPosition;
    }


    // =========================================================
    // GET ORIGINAL POSITION
    // =========================================================

    private Vector3 GetOriginalPosition(
        Transform wheel)
    {
        if (wheel == null)
            return Vector3.zero;

        if (originalPositions.ContainsKey(wheel))
        {
            return originalPositions[wheel];
        }

        // Safety fallback
        originalPositions.Add(
            wheel,
            wheel.localPosition
        );

        return wheel.localPosition;
    }


    // =========================================================
    // RESTORE ORIGINAL POSITIONS
    // =========================================================

    private void RestoreOriginalPositions(
        Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            if (originalPositions.ContainsKey(wheel))
            {
                wheel.localPosition =
                    originalPositions[wheel];
            }
        }
    }


    // =========================================================
    // SET ACTIVE
    // =========================================================

    private void SetActiveWheels(
        Transform[] wheels,
        bool active)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel != null)
            {
                wheel.gameObject.SetActive(active);
            }
        }
    }


    // =========================================================
    // COUNT
    // =========================================================

    private int CountValid(
        Transform[] wheels)
    {
        if (wheels == null)
            return 0;

        int count = 0;

        foreach (Transform wheel in wheels)
        {
            if (wheel != null)
                count++;
        }

        return count;
    }

    public void ResetWheelStyle()
    {
        StopAllCoroutines();

        isAnimating = false;

        // Hide every replacement style
        SetActiveWheels(style2Wheels, false);
        SetActiveWheels(style3Wheels, false);
        SetActiveWheels(style4Wheels, false);
        SetActiveWheels(style5Wheels, false);
        SetActiveWheels(style6Wheels, false);

        // Restore default wheels
        RestoreOriginalPositions(defaultWheels);
        SetActiveWheels(defaultWheels, true);

        // Make default wheels the current style
        currentWheels = defaultWheels;

        Debug.Log("WheelStyleAnimator: RESET TO DEFAULT");
    }
}