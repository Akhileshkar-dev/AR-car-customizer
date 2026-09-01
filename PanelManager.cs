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
        if (colorPanel == null) return;

        // If Color Panel is already open, close it
        if (colorPanel.activeSelf)
        {
            colorPanel.SetActive(false);
            return;
        }

        // Otherwise open Color Panel and close everything else
        CloseAllPanels();
        colorPanel.SetActive(true);
    }

    public void OpenRimPanel()
    {
        if (rimPanel == null) return;

        // If Rim Panel is already open, close it
        if (rimPanel.activeSelf)
        {
            rimPanel.SetActive(false);
            return;
        }

        // Otherwise open Rim Panel and close everything else
        CloseAllPanels();
        rimPanel.SetActive(true);
    }

    public void OpenBodyPanel()
    {
        if (bodyPanel == null) return;

        if (bodyPanel.activeSelf)
        {
            bodyPanel.SetActive(false);
            return;
        }

        CloseAllPanels();
        bodyPanel.SetActive(true);
    }

    public void OpenTexturePanel()
    {
        if (texturePanel == null) return;

        if (texturePanel.activeSelf)
        {
            texturePanel.SetActive(false);
            return;
        }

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