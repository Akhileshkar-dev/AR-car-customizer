using UnityEngine;

public class RimStyleButtonBinder : MonoBehaviour
{
    private WheelStyleUI wheelStyleUI;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        wheelStyleUI =
            FindAnyObjectByType<WheelStyleUI>();

        if (wheelStyleUI == null)
        {
            Debug.LogError(
                "RimStyleButtonBinder: WheelStyleUI NOT FOUND!"
            );
        }
        else
        {
            Debug.Log(
                "RimStyleButtonBinder: WheelStyleUI FOUND!"
            );
        }
    }


    // =========================================================
    // STYLE 1
    // =========================================================

    public void SelectStyle1()
    {
        Debug.Log(
            "RimStyleButtonBinder: STYLE 1 BUTTON PRESSED"
        );

        if (wheelStyleUI == null)
        {
            wheelStyleUI =
                FindAnyObjectByType<WheelStyleUI>();
        }

        if (wheelStyleUI == null)
        {
            Debug.LogError(
                "RimStyleButtonBinder: WheelStyleUI NOT FOUND!"
            );

            return;
        }

        wheelStyleUI.SelectStyle1();
    }


    // =========================================================
    // STYLE 2
    // =========================================================

    public void SelectStyle2()
    {
        Debug.Log(
            "RimStyleButtonBinder: STYLE 2 BUTTON PRESSED"
        );

        if (wheelStyleUI == null)
        {
            wheelStyleUI =
                FindAnyObjectByType<WheelStyleUI>();
        }

        if (wheelStyleUI == null)
        {
            Debug.LogError(
                "RimStyleButtonBinder: WheelStyleUI NOT FOUND!"
            );

            return;
        }

        wheelStyleUI.SelectStyle2();
    }
}