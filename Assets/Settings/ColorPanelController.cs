using UnityEngine;

public class ColorPanelController : MonoBehaviour
{
    public GameObject colorPanel;

    public void ToggleColorPanel()
    {
        colorPanel.SetActive(!colorPanel.activeSelf);
    }

    public void CloseColorPanel()
    {
        colorPanel.SetActive(false);
    }
}