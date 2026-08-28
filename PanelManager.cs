using UnityEngine;

public class PanelManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject colorPanel;
    public GameObject rimPanel;
    public GameObject bodyPanel;
    public GameObject texturePanel;

    public void OpenColorPanel()
    {
        CloseAllPanels();
        colorPanel.SetActive(true);
    }

    public void OpenRimPanel()
    {
        CloseAllPanels();
        rimPanel.SetActive(true);
    }

    public void OpenBodyPanel()
    {
        CloseAllPanels();
        bodyPanel.SetActive(true);
    }

    public void OpenTexturePanel()
    {
        CloseAllPanels();
        texturePanel.SetActive(true);
    }

    public void CloseAllPanels()
    {
        if (colorPanel != null)
            colorPanel.SetActive(false);

        if (rimPanel != null)
            rimPanel.SetActive(false);

        if (bodyPanel != null)
            bodyPanel.SetActive(false);

        if (texturePanel != null)
            texturePanel.SetActive(false);
    }
}