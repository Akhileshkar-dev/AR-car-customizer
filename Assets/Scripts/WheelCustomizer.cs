using System.Collections;
using UnityEngine;

public class WheelCustomizer : MonoBehaviour
{
    [Header("Original / Default Rims")]
    public GameObject[] defaultRims;

    [Header("Replacement Rim Styles")]
    public GameObject[] rimStyles;

    [Header("Animation Settings")]
    public float animationDuration = 0.35f;
    public float moveInsideDistance = 0.08f;

    private bool isAnimating = false;
    private int currentStyle = 1;

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("WheelCustomizer: STARTED");

        // Make sure Style 1 is active at start
        ShowStyle1Instant();
    }

    // =========================================================
    // STYLE 1 = DEFAULT WHEELS
    // =========================================================

    public void ShowStyle1()
    {
        Debug.Log("WheelCustomizer: Style 1 selected — Factory Silver");
        ChangeStyle(1);
    }

    // =========================================================
    // STYLE 2
    // =========================================================

    public void ShowStyle2()
    {
        Debug.Log("WheelCustomizer: Style 2 selected — Gunmetal");
        ChangeStyle(2);
    }

    // =========================================================
    // STYLE 3
    // =========================================================

    public void ShowStyle3()
    {
        Debug.Log("WheelCustomizer: Style 3 selected — Chrome");
        ChangeStyle(3);
    }

    // =========================================================
    // STYLE 4
    // =========================================================

    public void ShowStyle4()
    {
        Debug.Log("WheelCustomizer: Style 4 selected — Burgundy");
        ChangeStyle(4);
    }

    // =========================================================
    // STYLE 5
    // =========================================================

    public void ShowStyle5()
    {
        Debug.Log("WheelCustomizer: Style 5 selected — Navy Blue");
        ChangeStyle(5);
    }

    // =========================================================
    // STYLE 6
    // =========================================================

    public void ShowStyle6()
    {
        Debug.Log("WheelCustomizer: Style 6 selected — Light Silver");
        ChangeStyle(6);
    }

    // =========================================================
    // CHANGE STYLE
    // =========================================================

    private void ChangeStyle(int styleNumber)
    {
        Debug.Log(
            "WheelCustomizer: CHANGE STYLE " + styleNumber
        );

        if (isAnimating)
        {
            Debug.Log(
                "WheelCustomizer: Animation already running."
            );

            return;
        }

        if (styleNumber == currentStyle)
        {
            Debug.Log(
                "WheelCustomizer: Style already selected."
            );

            return;
        }

        StartCoroutine(
            AnimateStyleChange(styleNumber)
        );
    }

    // =========================================================
    // ANIMATE STYLE CHANGE
    // =========================================================

    private IEnumerator AnimateStyleChange(int newStyle)
    {
        isAnimating = true;

        Debug.Log(
            "WheelCustomizer: Animating to Style " +
            newStyle
        );

        // -----------------------------------------------------
        // GET OLD WHEELS
        // -----------------------------------------------------

        GameObject[] oldObjects;

        if (currentStyle == 1)
        {
            oldObjects = defaultRims;
        }
        else
        {
            int oldIndex = currentStyle - 2;

            if (oldIndex >= 0 &&
                oldIndex < rimStyles.Length &&
                rimStyles[oldIndex] != null)
            {
                oldObjects = new GameObject[]
                {
                    rimStyles[oldIndex]
                };
            }
            else
            {
                oldObjects = new GameObject[0];
            }
        }

        // -----------------------------------------------------
        // GET NEW WHEELS
        // -----------------------------------------------------

        GameObject[] newObjects;

        if (newStyle == 1)
        {
            newObjects = defaultRims;
        }
        else
        {
            int newIndex = newStyle - 2;

            if (newIndex >= 0 &&
                newIndex < rimStyles.Length &&
                rimStyles[newIndex] != null)
            {
                newObjects = new GameObject[]
                {
                    rimStyles[newIndex]
                };
            }
            else
            {
                Debug.LogError(
                    "WheelCustomizer: RimStyle" +
                    newStyle +
                    " is NOT assigned!"
                );

                isAnimating = false;
                yield break;
            }
        }

        // -----------------------------------------------------
        // SAVE ORIGINAL POSITIONS
        // -----------------------------------------------------

        Vector3[] oldPositions =
            new Vector3[oldObjects.Length];

        for (int i = 0; i < oldObjects.Length; i++)
        {
            if (oldObjects[i] != null)
            {
                oldPositions[i] =
                    oldObjects[i].transform.localPosition;
            }
        }

        // -----------------------------------------------------
        // PREPARE NEW STYLE
        // -----------------------------------------------------

        for (int i = 0; i < newObjects.Length; i++)
        {
            if (newObjects[i] != null)
            {
                newObjects[i].SetActive(true);
            }
        }

        // -----------------------------------------------------
        // ANIMATION
        // -----------------------------------------------------

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / animationDuration
                );

            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );

            // OLD WHEELS MOVE INSIDE
            for (int i = 0; i < oldObjects.Length; i++)
            {
                if (oldObjects[i] != null)
                {
                    Vector3 start =
                        oldPositions[i];

                    Vector3 end =
                        start +
                        Vector3.forward *
                        moveInsideDistance;

                    oldObjects[i]
                        .transform
                        .localPosition =
                        Vector3.Lerp(
                            start,
                            end,
                            t
                        );
                }
            }

            yield return null;
        }

        // -----------------------------------------------------
        // HIDE OLD STYLE
        // -----------------------------------------------------

        for (int i = 0; i < oldObjects.Length; i++)
        {
            if (oldObjects[i] != null)
            {
                oldObjects[i].SetActive(false);
            }
        }

        // -----------------------------------------------------
        // SHOW NEW STYLE
        // -----------------------------------------------------

        for (int i = 0; i < newObjects.Length; i++)
        {
            if (newObjects[i] != null)
            {
                newObjects[i].SetActive(true);
            }
        }

        currentStyle = newStyle;

        isAnimating = false;

        Debug.Log(
            "WheelCustomizer: STYLE " +
            newStyle +
            " APPLIED"
        );
    }

    // =========================================================
    // STYLE 1 WITHOUT ANIMATION
    // =========================================================

    private void ShowStyle1Instant()
    {
        // Show default wheels

        for (int i = 0; i < defaultRims.Length; i++)
        {
            if (defaultRims[i] != null)
            {
                defaultRims[i].SetActive(true);
            }
        }

        // Hide all replacement styles

        for (int i = 0; i < rimStyles.Length; i++)
        {
            if (rimStyles[i] != null)
            {
                rimStyles[i].SetActive(false);
            }
        }

        currentStyle = 1;
    }

    // =========================================================
    // OLD METHOD NAMES
    // =========================================================

    public void Style1()
    {
        ShowStyle1();
    }

    public void Style2()
    {
        ShowStyle2();
    }

    public void Style3()
    {
        ShowStyle3();
    }

    public void Style4()
    {
        ShowStyle4();
    }

    public void Style5()
    {
        ShowStyle5();
    }

    public void Style6()
    {
        ShowStyle6();
    }
}