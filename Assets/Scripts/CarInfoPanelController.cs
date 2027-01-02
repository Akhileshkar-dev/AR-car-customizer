using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarInfoPanelController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject carInfoPanel;
    public Button infoButton;

    [Header("Panel Manager Reference")]
    public PanelManager panelManager;

    void Awake()
    {
        InitializeController();
    }

    void Start()
    {
        InitializeController();
    }

    void OnEnable()
    {
        BindInfoButton();
    }

    public void InitializeController()
    {
        if (panelManager == null)
        {
            panelManager = UnityEngine.Object.FindAnyObjectByType<PanelManager>();
        }

        AutoFindCarInfoPanel();
        BindInfoButton();
    }

    private void AutoFindCarInfoPanel()
    {
        if (panelManager != null && panelManager.carInfoPanel != null)
        {
            carInfoPanel = panelManager.carInfoPanel;
            return;
        }

        if (carInfoPanel == null)
        {
            carInfoPanel = GameObject.Find("CarInfoPanel");
        }

        if (carInfoPanel != null)
        {
            Transform textTr = carInfoPanel.transform.Find("ScrollView/Viewport/Content/InfoContentText");
            if (textTr != null)
            {
                UnityEngine.Object.Destroy(carInfoPanel);
                carInfoPanel = null;
            }
        }

        if (carInfoPanel == null && panelManager != null)
        {
            carInfoPanel = panelManager.CreateCarInfoPanelRuntime();
        }

        if (carInfoPanel == null)
        {
            carInfoPanel = CreateInfoPanelRuntime();
        }

        if (panelManager != null && panelManager.carInfoPanel == null)
        {
            panelManager.carInfoPanel = carInfoPanel;
        }
    }

    private void BindInfoButton()
    {
        if (infoButton == null) infoButton = FindButtonInScene("InfoButton");
        if (infoButton == null) infoButton = FindButtonInScene("BodyButton");

        if (infoButton != null)
        {
            if (panelManager == null) panelManager = UnityEngine.Object.FindAnyObjectByType<PanelManager>();

            infoButton.onClick.RemoveListener(OpenInfoPanel);
            infoButton.onClick.RemoveListener(ToggleInfoPanel);

            if (panelManager != null)
            {
                // PanelManager owns the Inspector callback and its runtime fallback.
                panelManager.BindPanelButton(infoButton, panelManager.OpenInfoPanel);
            }
            else
            {
                infoButton.onClick.AddListener(ToggleInfoPanel);
            }

            Text btnText = infoButton.GetComponentInChildren<Text>();
            if (btnText != null && (btnText.text.Equals("Body", StringComparison.OrdinalIgnoreCase) || btnText.text.Equals("BODY", StringComparison.OrdinalIgnoreCase)))
            {
                btnText.text = "INFO";
            }
        }
    }

    private Button FindButtonInScene(string buttonName)
    {
        GameObject btnObj = GameObject.Find(buttonName);
        if (btnObj != null) return btnObj.GetComponent<Button>();

        Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button b in allButtons)
        {
            if (b != null && b.gameObject != null && b.gameObject.name == buttonName)
            {
                return b;
            }
        }
        return null;
    }

    public void OpenInfoPanel()
    {
        if (panelManager != null)
        {
            panelManager.OpenInfoPanel();
            return;
        }

        ToggleInfoPanelInternal();
    }

    public void CloseInfoPanel()
    {
        if (carInfoPanel == null && panelManager != null)
        {
            carInfoPanel = panelManager.carInfoPanel;
        }

        if (carInfoPanel != null)
        {
            carInfoPanel.SetActive(false);
        }
    }

    public void ToggleInfoPanel()
    {
        if (panelManager != null)
        {
            panelManager.OpenInfoPanel();
            return;
        }

        ToggleInfoPanelInternal();
    }

    private void ToggleInfoPanelInternal()
    {
        AutoFindCarInfoPanel();
        if (carInfoPanel == null) return;

        bool currentlyOpen = carInfoPanel.activeSelf;

        if (currentlyOpen)
        {
            carInfoPanel.SetActive(false);
            Debug.Log("InfoPanel: Closed");
            return;
        }

        CloseOtherPanelsInScene();
        carInfoPanel.SetActive(true);
        carInfoPanel.transform.SetAsLastSibling();

        GameObject bottomMenu = GameObject.Find("BottomMenu");
        if (bottomMenu != null)
        {
            bottomMenu.transform.SetAsLastSibling();
        }

        Debug.Log("InfoPanel: Opened");
    }

    private void CloseOtherPanelsInScene()
    {
        string[] otherPanelNames = new string[] { "ColorPanel", "RimPanel", "TexturePanel", "SpoilerPanel", "FrontBumperPanel", "RearBumperPanel", "BodyPanel", "RearDiffuserPanel", "SideSkirtsPanel", "HoodPanel", "ExhaustPanel" };
        foreach (string pName in otherPanelNames)
        {
            GameObject pObj = GameObject.Find(pName);
            if (pObj != null) pObj.SetActive(false);
        }
    }

    public GameObject CreateInfoPanelRuntime() => PanelManager.BuildInfoPanel();
}
