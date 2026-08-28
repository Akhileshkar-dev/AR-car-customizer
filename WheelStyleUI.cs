using UnityEngine;

public class WheelStyleUI : MonoBehaviour
{
    [Header("Wheel Panel")]
    public GameObject wheelPanel;

    [Header("Wheel Customizer")]
    public WheelCustomizer wheelCustomizer;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("WheelStyleUI: STARTED");

        // Hide panel when game starts
        if (wheelPanel != null)
        {
            wheelPanel.SetActive(false);
        }

        FindWheelCustomizer();
    }


    // =========================================================
    // FIND WHEEL CUSTOMIZER
    // =========================================================

    private void FindWheelCustomizer()
    {
        if (wheelCustomizer != null)
        {
            Debug.Log("WheelStyleUI: WheelCustomizer already assigned.");
            return;
        }

        wheelCustomizer = FindAnyObjectByType<WheelCustomizer>();

        if (wheelCustomizer != null)
        {
            Debug.Log("WheelStyleUI: WheelCustomizer found!");
        }
        else
        {
            Debug.LogWarning("WheelStyleUI: WheelCustomizer NOT found!");
        }
    }


    // =========================================================
    // COMPATIBILITY METHOD
    // =========================================================
    // RimPanelController and TapToPlace still call this method.
    // Keep it here so those scripts compile.

    public void ConnectToCurrentWheelAnimator()
    {
        Debug.Log(
            "WheelStyleUI: ConnectToCurrentWheelAnimator() called."
        );

        FindWheelCustomizer();
    }


    // =========================================================
    // CONNECT TO CURRENT CAR
    // =========================================================

    public void ConnectToCurrentCar()
    {
        Debug.Log(
            "WheelStyleUI: Connecting to current car..."
        );

        TapToPlace tapToPlace =
            FindAnyObjectByType<TapToPlace>();

        if (tapToPlace != null)
        {
            GameObject car =
                tapToPlace.GetPlacedCar();

            if (car != null)
            {
                WheelCustomizer carCustomizer =
                    car.GetComponentInChildren<WheelCustomizer>(true);

                if (carCustomizer != null)
                {
                    wheelCustomizer = carCustomizer;

                    Debug.Log(
                        "WheelStyleUI: Connected to car WheelCustomizer!"
                    );

                    return;
                }
            }
        }

        FindWheelCustomizer();
    }


    // =========================================================
    // OPEN WHEEL PANEL
    // =========================================================

    public void OpenWheelPanel()
    {
        Debug.Log(
            "WheelStyleUI: OpenWheelPanel()"
        );

        if (wheelPanel != null)
        {
            wheelPanel.SetActive(true);
        }

        ConnectToCurrentCar();
    }


    // =========================================================
    // CLOSE WHEEL PANEL
    // =========================================================

    public void CloseWheelPanel()
    {
        Debug.Log(
            "WheelStyleUI: CloseWheelPanel()"
        );

        if (wheelPanel != null)
        {
            wheelPanel.SetActive(false);
        }
    }


    // =========================================================
    // SELECT STYLE 1
    // =========================================================

    public void SelectStyle1()
    {
        Debug.Log(
            "WheelStyleUI: SelectStyle1()"
        );

        if (wheelCustomizer == null)
        {
            FindWheelCustomizer();
        }

        if (wheelCustomizer == null)
        {
            Debug.LogError(
                "WheelStyleUI: WheelCustomizer NOT FOUND!"
            );

            return;
        }

        wheelCustomizer.ShowStyle1();

        Debug.Log(
            "WheelStyleUI: Style 1 selected."
        );
    }


    // =========================================================
    // SELECT STYLE 2
    // =========================================================

    public void SelectStyle2()
    {
        Debug.Log(
            "WheelStyleUI: SelectStyle2()"
        );

        if (wheelCustomizer == null)
        {
            FindWheelCustomizer();
        }

        if (wheelCustomizer == null)
        {
            Debug.LogError(
                "WheelStyleUI: WheelCustomizer NOT FOUND!"
            );

            return;
        }

        wheelCustomizer.ShowStyle2();

        Debug.Log(
            "WheelStyleUI: Style 2 selected."
        );
    }


    // =========================================================
    // OLD BUTTON NAMES
    // =========================================================

    public void Style1()
    {
        SelectStyle1();
    }


    public void Style2()
    {
        SelectStyle2();
    }
}