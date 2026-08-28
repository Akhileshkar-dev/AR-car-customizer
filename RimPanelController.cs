using UnityEngine;

public class RimPanelController : MonoBehaviour
{
    public GameObject rimPanel;
    public WheelStyleUI wheelStyleUI;

    public void OpenRimPanel()
    {
        Debug.Log("========== RIM BUTTON PRESSED ==========");

        if (rimPanel == null)
        {
            Debug.LogError("RIM PANEL IS NULL!");
            return;
        }

        Debug.Log("Before: RimPanel active = " + rimPanel.activeSelf);

        // FORCE OPEN
        rimPanel.SetActive(true);

        Debug.Log("After: RimPanel active = " + rimPanel.activeSelf);

        // Connect wheel system
        if (wheelStyleUI != null)
        {
            wheelStyleUI.ConnectToCurrentWheelAnimator();
        }
    }

    public void CloseRimPanel()
    {
        if (rimPanel != null)
        {
            rimPanel.SetActive(false);
        }
    }
}