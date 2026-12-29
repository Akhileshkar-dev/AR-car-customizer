using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CarSelectionManager : MonoBehaviour
{
    private int currentSelectedCarIndex = -1;
    private bool isLaunching;
    private CarSelectionCard[] spawnedCards;

    [Header("Car Database (10 Slots)")]
    [SerializeField] private CarData[] carDatabase = new CarData[10];

    [Header("UI & Preview References")]
    [Tooltip("Assign the Content transform containing the CarCards")]
    [SerializeField] private Transform contentContainer;
    [SerializeField] private CarPreviewController previewController;
    [SerializeField] private Button confirmLaunchButton;
    [SerializeField] private TMP_Text selectedCarTitleText;

    private void Start()
    {
        SelectedCarSession.Clear();
        if (confirmLaunchButton != null)
        {
            confirmLaunchButton.onClick.RemoveListener(ConfirmAndLaunchAR);
            confirmLaunchButton.onClick.AddListener(ConfirmAndLaunchAR);
            confirmLaunchButton.interactable = false;
        }

        InitializeCards();
        SelectDefaultAvailableCar();
    }

    private void InitializeCards()
    {
        if (contentContainer == null)
        {
            Debug.LogWarning("CarSelectionManager: Content container is not assigned.");
            return;
        }

        spawnedCards = contentContainer.GetComponentsInChildren<CarSelectionCard>(true);

        for (int i = 0; i < spawnedCards.Length; i++)
        {
            CarData data = (carDatabase != null && i < carDatabase.Length) ? carDatabase[i] : null;
            spawnedCards[i].Initialize(i, data, this);
        }
    }

    private void SelectDefaultAvailableCar()
    {
        if (carDatabase == null)
            return;

        for (int i = 0; i < carDatabase.Length; i++)
        {
            CarData data = carDatabase[i];
            if (data != null && data.IsAvailable && data.CarPrefab != null)
            {
                SelectCar(i);
                return;
            }
        }
    }

    public void SelectCar(int carIndex)
    {
        if (isLaunching) return;
        if (carDatabase == null || carIndex < 0 || carIndex >= carDatabase.Length)
            return;

        CarData selectedData = carDatabase[carIndex];
        if (selectedData == null || !selectedData.IsAvailable || selectedData.CarPrefab == null)
        {
            Debug.Log($"CarSelectionManager: Slot {carIndex} is Coming Soon and cannot be selected.");
            return;
        }

        currentSelectedCarIndex = carIndex;
        SelectedCarSession.SetSelectedCar(selectedData);

        if (spawnedCards != null)
        {
            for (int i = 0; i < spawnedCards.Length; i++)
            {
                if (spawnedCards[i] != null)
                {
                    spawnedCards[i].SetSelected(i == carIndex);
                }
            }
        }

        if (previewController != null)
        {
            previewController.ShowCar(selectedData);
        }

        if (selectedCarTitleText != null)
        {
            selectedCarTitleText.text = selectedData.CarName.ToUpperInvariant();
        }

        if (confirmLaunchButton != null)
        {
            confirmLaunchButton.interactable = true;
        }

        Debug.Log($"CarSelectionManager: Selected [{carIndex}] {selectedData.CarName}");
    }

    public void ConfirmAndLaunchAR()
    {
        if (isLaunching) return;
        if (carDatabase == null || currentSelectedCarIndex < 0 || currentSelectedCarIndex >= carDatabase.Length)
        {
            Debug.LogWarning("CarSelectionManager: No valid car selected to launch AR.");
            return;
        }

        CarData selectedData = carDatabase[currentSelectedCarIndex];
        if (selectedData == null || !selectedData.IsAvailable || selectedData.CarPrefab == null)
        {
            Debug.LogWarning("CarSelectionManager: Selected car is unavailable.");
            return;
        }

        string targetScene = !string.IsNullOrEmpty(selectedData.CustomizationSceneName)
            ? selectedData.CustomizationSceneName
            : "MainScene";

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"CarSelectionManager: Cannot load '{targetScene}'. Check Build Profiles.", this);
            return;
        }

        isLaunching = true;
        if (confirmLaunchButton != null) confirmLaunchButton.interactable = false;
        SelectedCarSession.SetSelectedCar(selectedData);
        Debug.Log($"CarSelectionManager: Launching '{targetScene}' with '{selectedData.CarName}'");
        SceneManager.LoadScene(targetScene);
    }
}
