using UnityEngine;
using UnityEngine.UI;

public class RimStyleButtonBinder : MonoBehaviour
{
    [Header("Rim Buttons")]
    public Button[] rimButtons;

    [Header("Wheel Style UI")]
    public WheelStyleUI wheelStyleUI;

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        Debug.Log(
            "RimStyleButtonBinder: STARTED"
        );

        FindWheelStyleUI();
        FindButtons();

        BindButtons();
    }

    // =========================================================
    // FIND WHEEL STYLE UI
    // =========================================================

    private void FindWheelStyleUI()
    {
        if (wheelStyleUI == null)
        {
            wheelStyleUI =
                FindAnyObjectByType<WheelStyleUI>();
        }

        if (wheelStyleUI != null)
        {
            Debug.Log(
                "RimStyleButtonBinder: WheelStyleUI found!"
            );
        }
        else
        {
            Debug.LogError(
                "RimStyleButtonBinder: WheelStyleUI NOT found!"
            );
        }
    }

    // =========================================================
    // FIND BUTTONS AUTOMATICALLY
    // =========================================================

    private void FindButtons()
    {
        if (rimButtons != null &&
            rimButtons.Length >= 6)
        {
            return;
        }

        rimButtons =
            new Button[6];

        Button[] allButtons =
            GetComponentsInChildren<Button>(
                true
            );

        for (int i = 0; i < allButtons.Length; i++)
        {
            string buttonName =
                allButtons[i].gameObject.name;

            if (buttonName.Contains("Rim1"))
            {
                rimButtons[0] =
                    allButtons[i];
            }
            else if (buttonName.Contains("Rim2"))
            {
                rimButtons[1] =
                    allButtons[i];
            }
            else if (buttonName.Contains("Rim3"))
            {
                rimButtons[2] =
                    allButtons[i];
            }
            else if (buttonName.Contains("Rim4"))
            {
                rimButtons[3] =
                    allButtons[i];
            }
            else if (buttonName.Contains("Rim5"))
            {
                rimButtons[4] =
                    allButtons[i];
            }
            else if (buttonName.Contains("Rim6"))
            {
                rimButtons[5] =
                    allButtons[i];
            }
        }
    }

    // =========================================================
    // BIND BUTTONS
    // =========================================================

    private void BindButtons()
    {
        if (wheelStyleUI == null)
        {
            Debug.LogError(
                "RimStyleButtonBinder: Cannot bind!"
            );

            return;
        }

        for (int i = 0; i < rimButtons.Length; i++)
        {
            if (rimButtons[i] == null)
            {
                Debug.LogWarning(
                    "RimStyleButtonBinder: " +
                    "Rim" +
                    (i + 1) +
                    "Button NOT found!"
                );

                continue;
            }

            int styleNumber = i + 1;

            rimButtons[i].onClick.RemoveAllListeners();

            rimButtons[i]
                .onClick
                .AddListener(
                    () =>
                    {
                        wheelStyleUI
                            .SelectStyle(
                                styleNumber
                            );
                    }
                );

            Debug.Log(
                "RimStyleButtonBinder: Rim" +
                styleNumber +
                "Button → Style " +
                styleNumber
            );
        }
    }
}