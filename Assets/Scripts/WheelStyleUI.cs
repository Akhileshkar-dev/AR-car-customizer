using UnityEngine;

public class WheelStyleUI : MonoBehaviour
{
    [Header("Wheel Panel")]
    public GameObject wheelPanel;

    [Header("Tap To Place Reference")]
    public TapToPlace tapToPlace;

    [Header("CURRENT CAR")]
    public GameObject arR8Customizer;

    [Header("CURRENT Wheel Style Animator")]
    public WheelStyleAnimator wheelStyleAnimator;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log("========================================");
        Debug.Log("WheelStyleUI: STARTED");
        Debug.Log("========================================");

        // DO NOT disable wheelPanel here.
        // RimPanelController controls the panel.

        FindCurrentCar();
    }


    // =========================================================
    // FIND CURRENT AR R8 CUSTOMIZER
    // =========================================================

    private static bool HondaSelected => SelectedCarSession.HasSelectedCar &&
        SelectedCarSession.SelectedCar.CarPrefab.TryGetComponent<HondaWheelStyles>(out _);

    private static bool FittedRimsSelected => SelectedCarSession.HasSelectedCar &&
        SelectedCarSession.SelectedCar.CarPrefab.TryGetComponent<WheelStyleAnimator>(out var animator) &&
        animator.UsesFittedRims;

    private void FindCurrentCar()
    {
        Debug.Log("WheelStyleUI: Finding AR_R8_Customizer...");

        if (tapToPlace == null)
        {
            tapToPlace = FindAnyObjectByType<TapToPlace>();
        }

        if (tapToPlace != null)
        {
            GameObject placedCar = tapToPlace.GetPlacedCar();
            if (placedCar != null)
            {
                arR8Customizer = placedCar;
                Debug.Log("WheelStyleUI: Connected to placed AR car = " + placedCar.name);
                FindWheelAnimatorInsideCar();
                return;
            }
        }

        if (HondaSelected || FittedRimsSelected)
        {
            arR8Customizer = null;
            wheelStyleAnimator = null;
            return;
        }

        if (arR8Customizer != null)
        {
            Debug.Log(
                "WheelStyleUI: AR_R8_Customizer already assigned = "
                + arR8Customizer.name
            );

            FindWheelAnimatorInsideCar();
            return;
        }


        // Find the actual AR_R8_Customizer in the scene
        GameObject[] allObjects =
            FindObjectsByType<GameObject>(
                FindObjectsInactive.Include
            );

        foreach (GameObject obj in allObjects)
        {
            if (obj.name == "AR_R8_Customizer" ||
                obj.name.StartsWith("AR_R8_Customizer"))
            {
                arR8Customizer = obj;

                Debug.Log(
                    "WheelStyleUI: AR_R8_Customizer FOUND = "
                    + obj.name
                );

                FindWheelAnimatorInsideCar();

                return;
            }
        }

        Debug.LogWarning(
            "WheelStyleUI: AR_R8_Customizer NOT FOUND!"
        );
    }


    // =========================================================
    // FIND NEW WHEEL ANIMATOR INSIDE CURRENT CAR
    // =========================================================

    private void FindWheelAnimatorInsideCar()
    {
        if (arR8Customizer == null)
        {
            Debug.LogWarning(
                "WheelStyleUI: Cannot find animator - AR_R8_Customizer is NULL!"
            );

            return;
        }


        WheelStyleAnimator animator =
            arR8Customizer.GetComponentInChildren<WheelStyleAnimator>(true);


        if (animator != null)
        {
            wheelStyleAnimator = animator;

            Debug.Log(
                "========================================"
            );

            Debug.Log(
                "WheelStyleUI: CONNECTED TO CURRENT CAR"
            );

            Debug.Log(
                "Car = " + arR8Customizer.name
            );

            Debug.Log(
                "Animator = " + wheelStyleAnimator.name
            );

            Debug.Log(
                "========================================"
            );
        }
        else
        {
            Debug.LogError(
                "WheelStyleUI: NO WheelStyleAnimator FOUND inside AR_R8_Customizer!"
            );
        }
    }


    // =========================================================
    // CONNECT TO CURRENT CAR
    // =========================================================

    public void ConnectToCurrentCar()
    {
        Debug.Log(
            "WheelStyleUI: Connecting to AR_R8_Customizer..."
        );

        FindCurrentCar();
    }


    // =========================================================
    // COMPATIBILITY METHOD
    // =========================================================

    public void ConnectToCurrentWheelAnimator()
    {
        Debug.Log(
            "WheelStyleUI: ConnectToCurrentWheelAnimator()"
        );

        ConnectToCurrentCar();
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
    // SELECT STYLE
    // =========================================================

    public void SelectStyle(int styleNumber)
    {
        bool fitted = FittedRimsSelected;
        if (HondaSelected || fitted)
        {
            var placed = tapToPlace ? tapToPlace.GetPlacedCar() : null;
            if (!placed) return;
            if (fitted)
            {
                if (!placed.TryGetComponent<WheelStyleAnimator>(out var animator) || !animator.UsesFittedRims) return;
            }
            else if (!placed.TryGetComponent<HondaWheelStyles>(out _)) return;
            if (placed != arR8Customizer || !wheelStyleAnimator || wheelStyleAnimator.gameObject != placed)
                ConnectToCurrentCar();
            if (!wheelStyleAnimator || wheelStyleAnimator.gameObject != placed) return;
        }

        Debug.Log(
            "WheelStyleUI: SelectStyle(" +
            styleNumber +
            ")"
        );


        // Make absolutely sure we have the correct animator
        if (wheelStyleAnimator == null)
        {
            Debug.Log(
                "WheelStyleUI: Animator not connected. Connecting now..."
            );

            ConnectToCurrentCar();
        }


        if (wheelStyleAnimator == null)
        {
            Debug.LogError(
                "WheelStyleUI: CURRENT WheelStyleAnimator NOT FOUND!"
            );

            return;
        }


        Debug.Log(
            "WheelStyleUI: Using animator = "
            + wheelStyleAnimator.name
        );


        switch (styleNumber)
        {
            case 1:

                wheelStyleAnimator.SelectStyle1();

                break;


            case 2:

                wheelStyleAnimator.SelectStyle2();

                break;


            case 3:

                wheelStyleAnimator.SelectStyle3();

                break;


            case 4:

                wheelStyleAnimator.SelectStyle4();

                break;


            case 5:

                wheelStyleAnimator.SelectStyle5();

                break;


            case 6:

                wheelStyleAnimator.SelectStyle6();

                break;


            default:

                Debug.LogWarning(
                    "WheelStyleUI: Invalid style number = "
                    + styleNumber
                );

                break;
        }
    }
}
