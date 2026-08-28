using UnityEngine;

public class WheelCustomizer : MonoBehaviour
{
    [Header("Original / Default Rims")]
    public GameObject[] defaultRims;

    [Header("Replacement Rim Styles")]
    public GameObject[] rimStyles;

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log(
            "WheelCustomizer: Started. Default Rims = " +
            defaultRims.Length +
            " | Rim Styles = " +
            rimStyles.Length
        );

        // Start with Style 1
        ShowStyle1();
    }

    // =========================================================
    // STYLE 1
    // =========================================================

    public void ShowStyle1()
    {
        Debug.Log(
            "WheelCustomizer: SHOW STYLE 1"
        );

        // Show original wheels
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

        Debug.Log(
            "WheelCustomizer: Style 1 applied."
        );
    }

    // =========================================================
    // STYLE 2
    // =========================================================

    public void ShowStyle2()
    {
        Debug.Log(
            "WheelCustomizer: SHOW STYLE 2"
        );

        // Hide original wheels
        for (int i = 0; i < defaultRims.Length; i++)
        {
            if (defaultRims[i] != null)
            {
                defaultRims[i].SetActive(false);
            }
        }

        // Hide every replacement style
        for (int i = 0; i < rimStyles.Length; i++)
        {
            if (rimStyles[i] != null)
            {
                rimStyles[i].SetActive(false);
            }
        }

        // Show RimStyle2
        if (rimStyles.Length > 1 &&
            rimStyles[1] != null)
        {
            rimStyles[1].SetActive(true);

            Debug.Log(
                "WheelCustomizer: RimStyle2 activated."
            );
        }
        else
        {
            Debug.LogError(
                "WheelCustomizer: RimStyle2 is NOT assigned!"
            );
        }

        Debug.Log(
            "WheelCustomizer: Style 2 applied."
        );
    }

    // =========================================================
    // OLD NAMES
    // =========================================================

    public void Style1()
    {
        ShowStyle1();
    }

    public void Style2()
    {
        ShowStyle2();
    }
}