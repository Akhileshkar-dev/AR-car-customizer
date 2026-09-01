using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WheelStyleAnimator : MonoBehaviour
{
    [Header("Animation")]
    public float duration = 0.45f;
    public float moveDistance = 0.2f;

    // =========================================================
    // PARENTS
    // =========================================================

    private Transform defaultParent;

    private Transform rimStyle1Parent;
    private Transform rimStyle2Parent;
    private Transform rimStyle3Parent;
    private Transform rimStyle4Parent;
    private Transform rimStyle5Parent;

    private Transform currentParent;

    // =========================================================
    // WHEELS
    // =========================================================

    private Transform[] defaultWheels;

    private Transform[] style2Wheels;
    private Transform[] style3Wheels;
    private Transform[] style4Wheels;
    private Transform[] style5Wheels;
    private Transform[] style6Wheels;

    private Transform[] currentWheels;

    private bool isAnimating = false;
    private Coroutine activeAnimationCoroutine;

    private Dictionary<Transform, Vector3> originalPositions =
        new Dictionary<Transform, Vector3>();

    private Dictionary<Transform, Vector3> originalScales =
        new Dictionary<Transform, Vector3>();


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("========================================");
        Debug.Log("       WHEEL STYLE SYSTEM START");
        Debug.Log("========================================");

        // Find all wheel objects
        FindAllWheels();

        // Save original positions and scales
        SaveOriginalPositionsAndScales();

        // IMPORTANT:
        // Hide ONLY the replacement rim styles
        // Do NOT hide the default wheels.

        if (rimStyle1Parent != null)
            rimStyle1Parent.gameObject.SetActive(false);

        if (rimStyle2Parent != null)
            rimStyle2Parent.gameObject.SetActive(false);

        if (rimStyle3Parent != null)
            rimStyle3Parent.gameObject.SetActive(false);

        if (rimStyle4Parent != null)
            rimStyle4Parent.gameObject.SetActive(false);

        if (rimStyle5Parent != null)
            rimStyle5Parent.gameObject.SetActive(false);

        // Make sure DEFAULT wheels are visible
        if (defaultParent != null)
        {
            defaultParent.gameObject.SetActive(true);
            SetChildrenActive(defaultParent, true);
            RestoreOriginalScales(defaultWheels);
        }

        // Current wheels & parent = default wheels
        currentWheels = defaultWheels;
        currentParent = defaultParent;

        Debug.Log("DEFAULT WHEELS ACTIVE");
        Debug.Log("ALL REPLACEMENT RIM STYLES HIDDEN");
    }

    // =========================================================
    // FIND ALL WHEELS
    // =========================================================

    private void FindAllWheels()
    {
        defaultParent =
            FindDeepChild(transform, "DefaultWheels");

        Transform rimStylesParent =
            FindDeepChild(transform, "RimStyles");


        // DEFAULT
        if (defaultParent != null)
        {
            defaultWheels =
                GetWheelChildren(defaultParent);

            Debug.Log(
                "DEFAULT WHEELS FOUND = " +
                CountValid(defaultWheels)
            );
        }
        else
        {
            Debug.LogError(
                "DefaultWheels NOT FOUND!"
            );

            defaultWheels = new Transform[4];
        }


        // RIM STYLES
        if (rimStylesParent == null)
        {
            Debug.LogError(
                "RimStyles NOT FOUND!"
            );

            return;
        }


        // STYLE 2
        rimStyle1Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle1"
            );

        if (rimStyle1Parent != null)
        {
            style2Wheels =
                GetWheelChildren(
                    rimStyle1Parent
                );
        }


        // STYLE 3
        rimStyle2Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle2"
            );

        if (rimStyle2Parent != null)
        {
            style3Wheels =
                GetWheelChildren(
                    rimStyle2Parent
                );
        }


        // STYLE 4
        rimStyle3Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle3"
            );

        if (rimStyle3Parent != null)
        {
            style4Wheels =
                GetWheelChildren(
                    rimStyle3Parent
                );
        }


        // STYLE 5
        rimStyle4Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle4"
            );

        if (rimStyle4Parent != null)
        {
            style5Wheels =
                GetWheelChildren(
                    rimStyle4Parent
                );
        }


        // STYLE 6
        rimStyle5Parent =
            FindDirectChild(
                rimStylesParent,
                "RimStyle5"
            );

        if (rimStyle5Parent != null)
        {
            style6Wheels =
                GetWheelChildren(
                    rimStyle5Parent
                );
        }


        Debug.Log(
            "STYLE 2 WHEELS = " +
            CountValid(style2Wheels)
        );

        Debug.Log(
            "STYLE 3 WHEELS = " +
            CountValid(style3Wheels)
        );

        Debug.Log(
            "STYLE 4 WHEELS = " +
            CountValid(style4Wheels)
        );

        Debug.Log(
            "STYLE 5 WHEELS = " +
            CountValid(style5Wheels)
        );

        Debug.Log(
            "STYLE 6 WHEELS = " +
            CountValid(style6Wheels)
        );
    }


    // =========================================================
    // GET WHEEL CHILDREN
    // =========================================================

    private Transform[] GetWheelChildren(
        Transform parent)
    {
        Transform[] result =
            new Transform[4];

        if (parent == null)
            return result;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            string name =
                child.name;

            Debug.Log(
                "Wheel found: " +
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
    // FIND DEEP CHILD
    // =========================================================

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
                FindDeepChild(
                    child,
                    childName
                );

            if (result != null)
                return result;
        }

        return null;
    }


    // =========================================================
    // FIND DIRECT CHILD
    // =========================================================

    private Transform FindDirectChild(
        Transform parent,
        string childName)
    {
        if (parent == null)
            return null;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            if (child.name == childName)
                return child;
        }

        return null;
    }


    // =========================================================
    // SAVE ORIGINAL POSITIONS AND SCALES
    // =========================================================

    private void SaveOriginalPositionsAndScales()
    {
        originalPositions.Clear();
        originalScales.Clear();

        SavePositionsAndScales(defaultWheels);
        SavePositionsAndScales(style2Wheels);
        SavePositionsAndScales(style3Wheels);
        SavePositionsAndScales(style4Wheels);
        SavePositionsAndScales(style5Wheels);
        SavePositionsAndScales(style6Wheels);
    }


    private void SavePositionsAndScales(
        Transform[] wheels)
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

            if (!originalScales.ContainsKey(wheel))
            {
                originalScales.Add(
                    wheel,
                    wheel.localScale
                );
            }
        }
    }


    // =========================================================
    // PUBLIC STYLE SELECTION METHODS
    // =========================================================

    public void SelectStyle1()
    {
        Debug.Log("STYLE 1 SELECTED (DEFAULT WHEELS)");

        ChangeStyle(
            defaultWheels,
            defaultParent,
            "STYLE 1"
        );
    }


    public void SelectStyle2()
    {
        Debug.Log("STYLE 2 SELECTED (RIM STYLE 1)");

        ChangeStyle(
            style2Wheels,
            rimStyle1Parent,
            "STYLE 2"
        );
    }


    public void SelectStyle3()
    {
        Debug.Log("STYLE 3 SELECTED (RIM STYLE 2)");

        ChangeStyle(
            style3Wheels,
            rimStyle2Parent,
            "STYLE 3"
        );
    }


    public void SelectStyle4()
    {
        Debug.Log("STYLE 4 SELECTED (RIM STYLE 3)");

        ChangeStyle(
            style4Wheels,
            rimStyle3Parent,
            "STYLE 4"
        );
    }


    public void SelectStyle5()
    {
        Debug.Log("STYLE 5 SELECTED (RIM STYLE 4)");

        ChangeStyle(
            style5Wheels,
            rimStyle4Parent,
            "STYLE 5"
        );
    }


    public void SelectStyle6()
    {
        Debug.Log("STYLE 6 SELECTED (RIM STYLE 5)");

        ChangeStyle(
            style6Wheels,
            rimStyle5Parent,
            "STYLE 6"
        );
    }


    // =========================================================
    // CHANGE STYLE
    // =========================================================

    private void ChangeStyle(
        Transform[] newWheels,
        Transform newParent,
        string styleName)
    {
        if (newParent == null)
        {
            Debug.LogError(
                styleName +
                " PARENT NOT FOUND!"
            );

            return;
        }

        if (newWheels == null ||
            CountValid(newWheels) == 0)
        {
            Debug.LogError(
                styleName +
                " WHEELS NOT FOUND!"
            );

            return;
        }

        if (newWheels == currentWheels && !isAnimating)
        {
            Debug.Log(
                styleName +
                " ALREADY ACTIVE"
            );

            return;
        }

        // Interrupt any ongoing animation safely before starting new one
        if (activeAnimationCoroutine != null)
        {
            StopCoroutine(activeAnimationCoroutine);
            activeAnimationCoroutine = null;
        }

        activeAnimationCoroutine = StartCoroutine(
            SqueezeChangeStyleRoutine(
                newWheels,
                newParent,
                styleName
            )
        );
    }


    // =========================================================
    // SQUEEZE CHANGE ROUTINE
    // =========================================================

    private IEnumerator SqueezeChangeStyleRoutine(
        Transform[] newWheels,
        Transform newParent,
        string styleName)
    {
        isAnimating = true;

        Debug.Log("SQUEEZE ANIMATION START -> " + styleName);

        Transform[] outgoingWheels = currentWheels;
        Transform outgoingParent = currentParent;

        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);

        // -----------------------------------------------------
        // STEP 1: SQUEEZE IN OUTGOING WHEELS
        // -----------------------------------------------------
        if (outgoingWheels != null && outgoingParent != null && outgoingParent != newParent && outgoingParent.gameObject.activeSelf)
        {
            float elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);

                // Smooth ease-in curve for squeeze
                float easeInFactor = 1f - (t * t);

                foreach (Transform wheel in outgoingWheels)
                {
                    if (wheel != null)
                    {
                        Vector3 baseScale = GetOriginalScale(wheel);
                        wheel.localScale = baseScale * easeInFactor;
                    }
                }

                yield return null;
            }

            // Ensure outgoing is completely squeezed out
            foreach (Transform wheel in outgoingWheels)
            {
                if (wheel != null)
                {
                    wheel.localScale = Vector3.zero;
                }
            }
        }

        // Hide all wheel parents immediately after squeeze-in completes
        ForceHideEverything();

        // Restore outgoing wheels scale secretly while hidden
        RestoreOriginalScales(outgoingWheels);
        RestoreOriginalPositions(outgoingWheels);

        // -----------------------------------------------------
        // STEP 2: PREPARE AND SQUEEZE OUT INCOMING WHEELS
        // -----------------------------------------------------
        RestoreOriginalPositions(newWheels);

        // Start incoming wheels at zero scale
        foreach (Transform wheel in newWheels)
        {
            if (wheel != null)
            {
                wheel.localScale = Vector3.zero;
            }
        }

        // Activate new parent
        newParent.gameObject.SetActive(true);
        SetChildrenActive(newParent, true);

        float squeezeOutElapsed = 0f;

        while (squeezeOutElapsed < halfDuration)
        {
            squeezeOutElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(squeezeOutElapsed / halfDuration);

            // Smooth ease-out curve for expansion
            float easeOutFactor = 1f - (1f - t) * (1f - t);

            foreach (Transform wheel in newWheels)
            {
                if (wheel != null)
                {
                    Vector3 baseScale = GetOriginalScale(wheel);
                    wheel.localScale = baseScale * easeOutFactor;
                }
            }

            yield return null;
        }

        // -----------------------------------------------------
        // STEP 3: FINAL SAFETY LOCK
        // -----------------------------------------------------
        RestoreOriginalScales(newWheels);
        RestoreOriginalPositions(newWheels);

        currentWheels = newWheels;
        currentParent = newParent;

        // Force cleanup to ensure ONLY new parent is active
        ForceHideEverythingExcept(newParent);
        newParent.gameObject.SetActive(true);
        SetChildrenActive(newParent, true);
        RestoreOriginalScales(currentWheels);
        RestoreOriginalPositions(currentWheels);

        isAnimating = false;
        activeAnimationCoroutine = null;

        Debug.Log("========================================");
        Debug.Log(styleName + " SQUEEZE TRANSITION COMPLETE");
        Debug.Log("========================================");
    }


    // =========================================================
    // FORCE HIDE EVERYTHING
    // =========================================================

    private void ForceHideEverything()
    {
        Debug.Log("FORCE HIDING ALL WHEELS");

        Transform[] parents = new Transform[]
        {
            defaultParent,
            rimStyle1Parent,
            rimStyle2Parent,
            rimStyle3Parent,
            rimStyle4Parent,
            rimStyle5Parent
        };

        foreach (Transform parent in parents)
        {
            if (parent != null)
            {
                parent.gameObject.SetActive(false);
                SetChildrenActive(parent, false);
            }
        }
    }


    private void ForceHideEverythingExcept(Transform activeParent)
    {
        Transform[] parents = new Transform[]
        {
            defaultParent,
            rimStyle1Parent,
            rimStyle2Parent,
            rimStyle3Parent,
            rimStyle4Parent,
            rimStyle5Parent
        };

        foreach (Transform parent in parents)
        {
            if (parent != null && parent != activeParent)
            {
                parent.gameObject.SetActive(false);
                SetChildrenActive(parent, false);
            }
        }
    }


    // =========================================================
    // SET CHILDREN ACTIVE
    // =========================================================

    private void SetChildrenActive(
        Transform parent,
        bool active)
    {
        if (parent == null)
            return;

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform child =
                parent.GetChild(i);

            child.gameObject.SetActive(active);

            SetChildrenActive(
                child,
                active
            );
        }
    }


    // =========================================================
    // SCALE & POSITION HELPERS
    // =========================================================

    private Vector3 GetOriginalScale(Transform wheel)
    {
        if (wheel == null)
            return Vector3.one;

        if (originalScales.ContainsKey(wheel))
        {
            return originalScales[wheel];
        }

        originalScales.Add(wheel, wheel.localScale);
        return wheel.localScale;
    }


    private void RestoreOriginalScales(Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            wheel.localScale = GetOriginalScale(wheel);
        }
    }


    private Vector3 GetOriginalPosition(Transform wheel)
    {
        if (wheel == null)
            return Vector3.zero;

        if (originalPositions.ContainsKey(wheel))
        {
            return originalPositions[wheel];
        }

        originalPositions.Add(wheel, wheel.localPosition);
        return wheel.localPosition;
    }


    private void RestoreOriginalPositions(Transform[] wheels)
    {
        if (wheels == null)
            return;

        foreach (Transform wheel in wheels)
        {
            if (wheel == null)
                continue;

            if (originalPositions.ContainsKey(wheel))
            {
                wheel.localPosition = originalPositions[wheel];
            }
        }
    }


    // =========================================================
    // COUNT VALID
    // =========================================================

    private int CountValid(Transform[] wheels)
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


    // =========================================================
    // RESET
    // =========================================================

    public void ResetWheelStyle()
    {
        if (activeAnimationCoroutine != null)
        {
            StopCoroutine(activeAnimationCoroutine);
            activeAnimationCoroutine = null;
        }

        isAnimating = false;

        if (defaultParent != null && defaultWheels != null && currentWheels != defaultWheels)
        {
            ChangeStyle(defaultWheels, defaultParent, "DEFAULT RESET");
            return;
        }

        ForceHideEverything();
        RestoreOriginalPositions(defaultWheels);
        RestoreOriginalScales(defaultWheels);

        if (defaultParent != null)
        {
            defaultParent.gameObject.SetActive(true);
            SetChildrenActive(defaultParent, true);
        }

        currentWheels = defaultWheels;
        currentParent = defaultParent;

        Debug.Log("WHEEL RESET -> DEFAULT ONLY");
    }
}