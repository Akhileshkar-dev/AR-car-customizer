using UnityEngine;

public class RimPanelController : MonoBehaviour
{
    public GameObject rimPanel;
    public WheelStyleUI wheelStyleUI;

    public void OpenRimPanel()
    {
        Debug.Log("========== RIM BUTTON PRESSED ==========");

        PanelManager pm = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        if (pm != null)
        {
            pm.OpenRimPanel();
            return;
        }

        if (rimPanel == null) rimPanel = GameObject.Find("RimPanel");
        if (rimPanel == null)
        {
            Debug.LogError("RIM PANEL IS NULL!");
            return;
        }

        bool currentlyOpen = rimPanel.activeSelf;
        if (currentlyOpen)
        {
            rimPanel.SetActive(false);
            Debug.Log("PanelManager: RimPanel closed");
            return;
        }

        string[] otherPanels = new string[] { "ColorPanel", "CarInfoPanel", "TexturePanel", "BodyPanel", "SpoilerPanel", "FrontBumperPanel", "RearBumperPanel" };
        foreach (string pName in otherPanels)
        {
            GameObject pObj = GameObject.Find(pName);
            if (pObj != null) pObj.SetActive(false);
        }

        rimPanel.SetActive(true);

        if (wheelStyleUI != null)
        {
            wheelStyleUI.ConnectToCurrentWheelAnimator();
        }
        Debug.Log("PanelManager: RimPanel opened");
    }

    public void CloseRimPanel()
    {
        if (rimPanel != null)
        {
            rimPanel.SetActive(false);
        }
    }
}